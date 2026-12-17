using System.Numerics;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Mantis.Cli;
using Mantis.Game;
using Xunit;

namespace Mantis.Tests;

public sealed class PrefabTests
{
    private const string Triangle = "v 0 0 0\nv 1 0 0\nv 0 1 0\nf 1 2 3";
    private const string Recipe = """
        {
          "prefabs": { "court":"court.json", "door":"door.json", "entry":"entry.json" },
          "materials": { "oak":"#805530", "red":"#ff0000", "blue":"#0000ff", "brass":"#ffcc33" },
          "meshes": { "board":"board.obj" }
        }
        """;
    private const string Court = """
        { "nodes": [
          { "id":"west", "prefab":"entry", "translation":[-4,0,0], "overrides":{"door/panel":"red"} },
          { "id":"east", "prefab":"entry", "translation":[4,0,0], "overrides":{"door/panel":"blue"} }
        ] }
        """;
    private const string Entry = """
        { "nodes":[{ "id":"door", "prefab":"door", "scale":[2,1,1], "overrides":{"panel":"brass"} }] }
        """;
    private const string Door = """
        { "nodes":[{ "id":"panel", "mesh":"board", "material":"oak", "translation":[0.5,0,0] }] }
        """;

    [Fact]
    public void PreparePicksUpOnlyTheEditedDoorAndRetainsBothOverrides()
    {
        var dir = Directory.CreateTempSubdirectory("mantis-prefab-");
        string PathTo(string path) => Path.Combine(dir.FullName, path);
        string Run(int expected, params string[] options)
        {
            using var output = new StringWriter();
            using var error = new StringWriter();
            int code = Command.Execute(["prepare", "--project", dir.FullName, .. options], output, error);
            Assert.True(code == expected, $"Expected {expected}, got {code}. {output} {error}");
            return code == 2 ? error.ToString() : output.ToString();
        }
        Assets LoadPrepared()
        {
            using var manifest = File.OpenRead(PathTo("Assets/manifest.json"));
            return Assets.Load(manifest, path => File.OpenRead(PathTo("Assets/" + path)));
        }

        try
        {
            dir.CreateSubdirectory("Art");
            File.WriteAllText(PathTo("Game.csproj"), "<Project/>");
            File.WriteAllText(PathTo("Art/prepare.json"), Recipe);
            File.WriteAllText(PathTo("Art/board.obj"), Triangle);
            File.WriteAllText(PathTo("Art/court.json"), Court);
            File.WriteAllText(PathTo("Art/entry.json"), Entry);
            File.WriteAllText(PathTo("Art/door.json"), Door);
            var initial = JsonNode.Parse(Run(0))!;
            Assert.Equal(3, (int)initial["prefabs"]!);
            Assert.Contains("current", Run(0, "--check"));
            var first = LoadPrepared();
            Assert.Equal("oak", first.Prefab("door")["panel"].MaterialId);
            Assert.Equal("brass", first.Prefab("entry")["door/panel"].MaterialId);
            CheckDoors(first, 1);

            // Insert a handle before the existing panel. No other file changes.
            File.WriteAllText(PathTo("Art/door.json"), """
                { "nodes":[
                    { "id":"handle", "mesh":"board", "material":"brass" },
                    { "id":"panel", "mesh":"board", "material":"oak", "translation":[1,0,0] }
                ] }
                """);
            var stale = JsonNode.Parse(Run(1, "--check"))!;
            Assert.Equal("door.json", (string?)Assert.Single(stale["changed"]!.AsArray()));
            CheckDoors(LoadPrepared(), 1);
            var update = JsonNode.Parse(Run(0))!;
            Assert.Equal((string?)stale["fingerprint"], (string?)update["fingerprint"]);
            Assert.NotEqual((string?)initial["fingerprint"], (string?)update["fingerprint"]);
            Assert.Equal("door.json", (string?)Assert.Single(update["changed"]!.AsArray()));
            Assert.True((bool)JsonNode.Parse(Run(0, "--check"))!["cached"]!);
            var second = LoadPrepared();
            CheckDoors(second, 2);
            CheckDoors(first, 1);
            var house = second.Prefab("court");
            Assert.Equal("brass", house["east/door/handle"].MaterialId);
            Assert.Equal("brass", house["west/door/handle"].MaterialId);
            Assert.Equal(first.Metadata.Single(m => m.Id == "court"), second.Metadata.Single(m => m.Id == "court"));
            Assert.NotEqual(first.Metadata.Single(m => m.Id == "door"), second.Metadata.Single(m => m.Id == "door"));
            var batch = Assert.Single(house.Instantiate(Matrix4x4.CreateTranslation(0, 0, 7)));
            Assert.Same(second.Mesh("board"), batch.Mesh);
            Assert.Equal(4, batch.Instances.Length);
            Assert.Equal(new Vector3(-2, 0, 7), batch.Instances[1].Model.Translation);
            Assert.Equal(second.Material("red"), batch.Instances[1].Color);
            Assert.Equal(second.Material("blue"), batch.Instances[3].Color);

            File.WriteAllText(PathTo("Art/door.json"), """{"nodes":[{"id":"loop","prefab":"entry"}]}""");
            string error = Run(2);
            Assert.Contains("entry -> door -> entry", error);
            Assert.Contains("Art/door.json", error);
            Assert.Contains("Art/entry.json", error);
            Assert.Contains("nodes[0] 'loop'", error);
            Assert.DoesNotContain("Assets/Prepared", error);
            CheckDoors(LoadPrepared(), 2);
        }
        finally { dir.Delete(recursive: true); }

        static void CheckDoors(Assets assets, float offset)
        {
            var court = assets.Prefab("court");
            var west = court["west/door/panel"];
            var east = court["east/door/panel"];
            Assert.Equal(-4 + offset, west.Transform.Translation.X);
            Assert.Equal(4 + offset, east.Transform.Translation.X);
            Assert.Equal("red", west.MaterialId);
            Assert.Equal("blue", east.MaterialId);
            Assert.Equal(assets.Material("red"), west.Tint);
            Assert.Equal(assets.Material("blue"), east.Tint);
            Assert.Same(west.Mesh, east.Mesh);
        }
    }

    private static Assets Load(Dictionary<string, string> files)
    {
        var json = JsonSerializer.Serialize(new
        {
            prefabs = files.Keys.ToDictionary(k => k, k => k + ".json"),
            meshes = new { board = "board.obj" },
            materials = new { red = "#ff0000" }
        });
        using var manifest = new MemoryStream(Encoding.UTF8.GetBytes(json));
        return Assets.Load(manifest, name => new MemoryStream(Encoding.UTF8.GetBytes(
            name == "board.obj" ? Triangle : files[Path.GetFileNameWithoutExtension(name)])));
    }

    [Fact]
    public void MixedSpritesAndMeshesKeepAuthoredOrderAndReuseOnlyAdjacentDraws()
    {
        const string png = "iVBORw0KGgoAAAANSUhEUgAAAAIAAAABCAIAAAB7QOjdAAAABUlEQVR4nGNgEEBjomEAAAAKSURBVFaz9IkHAAKgAR4O7cnFAAAAAElFTkSuQmCC";
        const string definition = """
            {"nodes":[
                {"id":"w","sprite":"sign"}, {"id":"e","sprite":"sign"},
                {"id":"center","mesh":"board"}, {"id":"n","sprite":"sign"}
            ]}
            """;
        using var manifest = new MemoryStream("""
            {"prefabs":{"room":"room.json"},"atlas":"sheet.png","sprites":{"sign":[0,0,2,1]},"meshes":{"board":"board.obj"}}
            """u8.ToArray());
        var assets = Assets.Load(manifest, file => file switch
        {
            "sheet.png" => new MemoryStream(Convert.FromBase64String(png)),
            "room.json" => new MemoryStream(Encoding.UTF8.GetBytes(definition)),
            "board.obj" => new MemoryStream(Encoding.UTF8.GetBytes(Triangle)),
            _ => null
        });
        var room = assets.Prefab("room");
        Assert.Equal("sprite", room["w"].Kind);
        Assert.Equal("board", room["center"].AssetId);
        var batches = room.Instantiate();
        Assert.Equal(3, batches.Length);
        Assert.Equal(2, batches[0].Instances.Length);
        Assert.Same(assets.Sprite("sign"), batches[0].Mesh);
        Assert.Same(assets.Mesh("board"), batches[1].Mesh);
        Assert.Same(batches[0].Mesh, batches[2].Mesh);
    }

    [Fact]
    public void LocalMatrixTimesParentRotationTimesPlacementUsesRowVectors()
    {
        var assets = Load(new()
        {
            ["hall"] = """{"nodes":[{"id":"a","prefab":"door","rotation":[0,0,1,0],"translation":[1,2,3]}]}""",
            ["door"] = """{"nodes":[{"id":"p","mesh":"board","matrix":[1,0,0,0,0,1,0,0,0,0,1,0,4,5,6,1]}]}"""
        });
        var hall = assets.Prefab("hall");
        Assert.Same(hall, assets.Prefab("hall"));
        var leaf = hall["a/p"];
        Assert.Equal(new Vector3(-3, -3, 9), leaf.Transform.Translation);
        Assert.Equal(Vector4.One, leaf.Tint);
        var batches = hall.Instantiate(Matrix4x4.CreateScale(3));
        Assert.Equal(new Vector3(-9, -9, 27), batches[0].Instances[0].Model.Translation);
        Assert.Throws<ArgumentException>(() => hall.Instantiate(new Matrix4x4()));
        Assert.Throws<InvalidDataException>(() => hall["p"]);
    }

    [Theory]
    [InlineData("""{"id":"a","prefab":"door","overrides":{"missing":"red"}}""", "Unknown part 'missing'")]
    [InlineData("""{"id":"a","prefab":"door","overrides":{"panel":"typo"}}""", "Unknown material 'typo'")]
    [InlineData("""{"id":"a","prefab":"door","material":"red"}""", "overrides")]
    [InlineData("""{"id":"a","mesh":"board","overrides":{}}""", "overrides")]
    [InlineData("""{"id":"a","mesh":"board","sprite":"icon"}""", "exactly one")]
    [InlineData("""{"id":"a","mesh":"board"},{"id":"a","mesh":"board"}""", "Duplicate node")]
    [InlineData("""{"id":"a/b","mesh":"board"}""", "valid 'id'")]
    [InlineData("""{"id":"a","prefab":"unknown"}""", "Unknown prefab")]
    [InlineData("""{"id":"a","mesh":"bad"}""", "Unknown mesh")]
    [InlineData("""{"id":"a","mesh":"board","translations":[]}""", "Unknown property")]
    [InlineData("""{"id":"a","mesh":"board","rotation":[0,0,0,0]}""", "quaternion")]
    [InlineData("""{"id":"a","mesh":"board","matrix":[],"scale":[1,1,1]}""", "either matrix")]
    [InlineData("""{"id":"a","mesh":"board","matrix":[1,0,0,1,0,1,0,0,0,0,1,0,0,0,0,1]}""", "affine")]
    [InlineData("""{"id":"a","mesh":"board","translation":[1e400,0,0]}""", "finite")]
    [InlineData("""{"id":"a","mesh":"board","mesh":"bad"}""", "Invalid prefab JSON")]
    [InlineData("""{"id":"a","prefab":"hall"}""", "hall -> hall")]
    public void BadNodesIdentifyTheSource(string nodes, string message)
    {
        var e = Assert.Throws<InvalidDataException>(() => Load(new()
        {
            ["hall"] = "{\"nodes\":[" + nodes + "]}",
            ["door"] = """{"nodes":[{"id":"panel","mesh":"board"}]}"""
        }));
        Assert.Contains("Assets/hall.json", e.Message);
        Assert.Contains(message, e.Message);
    }

    [Fact]
    public void RejectsOverflowInComposedTransformsAndOversizedDocuments()
    {
        var overflow = Assert.Throws<InvalidDataException>(() => Load(new()
        {
            ["a"] = """{"nodes":[{"id":"x","prefab":"b","scale":[1e30,1,1]}]}""",
            ["b"] = """{"nodes":[{"id":"y","mesh":"board","scale":[1e30,1,1]}]}"""
        }));
        Assert.Contains("overflow", overflow.Message);
        var large = Assert.Throws<InvalidDataException>(() => Load(new() { ["a"] = new string(' ', 1048577) }));
        Assert.Contains("1 MiB", large.Message);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void DepthIncludesPreviouslyCompiledDefinitions(bool leafFirst)
    {
        var chain = new Dictionary<string, string> { ["p0"] = """{"nodes":[{"id":"leaf","mesh":"board"}]}""" };
        for (int i = 1; i <= 32; i++)
            chain["p" + i] = $$"""{"nodes":[{"id":"child","prefab":"p{{i - 1}}"}]}""";
        if (!leafFirst) chain = chain.Reverse().ToDictionary();
        var error = Assert.Throws<InvalidDataException>(() => Load(chain));
        Assert.Contains("depth exceeds 32", error.Message);
    }

    [Fact]
    public void RepeatedReferencesAreChargedForAllExpandedCopies()
    {
        var files = new Dictionary<string, string> { ["p0"] = """{"nodes":[{"id":"leaf","mesh":"board"}]}""" };
        for (int i = 1; i <= 25; i++)
            files["p" + i] = $$"""{"nodes":[{"id":"a","prefab":"p{{i - 1}}"},{"id":"b","prefab":"p{{i - 1}}"}]}""";
        var error = Assert.Throws<InvalidDataException>(() => Load(files));
        Assert.Contains("65536 parts", error.Message);
    }
}
