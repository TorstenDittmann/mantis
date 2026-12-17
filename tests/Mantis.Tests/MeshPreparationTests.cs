using System.Numerics;
using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Text.Json.Nodes;
using Mantis.Cli;
using Mantis.Game;
using Xunit;

namespace Mantis.Tests;

public sealed class MeshPreparationTests : IDisposable
{
    private readonly DirectoryInfo _root = Directory.CreateTempSubdirectory("mantis-mesh-");
    private string At(string path) => Path.Combine(_root.FullName, path);
    private void Recipe(string text) => File.WriteAllText(At("Art/prepare.json"), text);
    private JsonNode Read(string path) => JsonNode.Parse(File.ReadAllBytes(At("Assets/" + path)))!;

    public MeshPreparationTests()
    {
        _root.CreateSubdirectory("Art");
        File.WriteAllText(At("Game.csproj"), "<Project/>");
        // The two triangles share positions and UVs on the diagonal, with opposite UV handedness.
        File.WriteAllText(At("Art/tile.obj"), """
            v 0 0 0
            v 1 0 0
            v 1 1 0
            v 0 1 0
            vt 0 0
            vt 1 0
            vt 1 1
            f 1/1 2/2 3/3
            f 1/1 3/3 4/2
            """);
    }

    public void Dispose() => _root.Delete(true);

    private JsonNode Run(int expected = 0, params string[] options)
    {
        using var output = new StringWriter();
        Assert.Equal(expected, AssetPrep.Execute(_root.FullName, options, output));
        return JsonNode.Parse(output.ToString())!;
    }

    private Assets Load()
    {
        using var manifest = File.OpenRead(At("Assets/manifest.json"));
        return Assets.Load(manifest, path => File.OpenRead(At("Assets/" + path)));
    }

    [Fact]
    public void AliasesShareTheBakeAndMirroredFramesSurviveTheRoundTrip()
    {
        File.Copy(At("Art/tile.obj"), At("Art/copy.obj"));
        Recipe("""
            {"meshes":{"tile":{"source":"tile.obj","collision":true},"raw":"tile.obj",
                       "alias":{"collision":true,"source":"copy.obj","lod":[]}}}
            """);
        Assert.Equal("stale", (string?)Run(1, "--check")["status"]);
        Assert.False(Directory.Exists(At("Assets/Prepared")));
        Assert.Equal("alias", (string?)Assert.Single(Run()["meshesBaked"]!.AsArray()));
        var files = Read("manifest.json")["meshes"]!;
        Assert.EndsWith(".obj", (string?)files["raw"]);
        Assert.EndsWith(".mlod", (string?)files["tile"]);
        Assert.Equal((string?)files["tile"], (string?)files["alias"]);
        var assets = Load();
        Assert.Equal(4, assets.Mesh("raw").Vertices.Length);
        Assert.Throws<InvalidDataException>(() => assets.Details("raw"));
        Assert.Null(assets.Metadata.Single(m => m.Id == "raw").Levels);
        var info = assets.Metadata.Single(m => m.Id == "tile");
        Assert.Equal(new MeshLevelInfo(6, 2, 6), Assert.Single(info.Levels!));
        Assert.Equal(2, info.CollisionTriangles);
        var details = assets.Details("tile");
        Assert.Same(details, assets.Details("alias"));
        var level = Assert.Single(details.Levels);
        Assert.Same(level.Mesh, assets.Mesh("tile"));
        Assert.Equal(6, level.Mesh.Vertices.Length);
        Assert.Equal(6, level.Tangents.Length);
        for (int i = 0; i < 6; i++)
            Assert.Equal(i < 3 ? -1f : 1f, level.Tangents.Span[(int)level.Mesh.Indices[i]].W);
        Assert.Equal(2, details.Collider!.TriangleCount);
        Assert.True(details.Collider.Raycast(new(.25f, .75f, 1), -Vector3.UnitZ, 2, out var hit));
        Assert.Equal(1, hit.Triangle);
        Assert.True((bool)Run(0, "--check")["cached"]!);
    }

    [Theory]
    [InlineData("crate.glb")]
    [InlineData("spitfire.vox")]
    public void FlattenedSampleMeshesPreserveEveryCornerAndTint(string name)
    {
        static string Crossing([CallerFilePath] string source = "") =>
            Path.Combine(Path.GetDirectoryName(source)!, "..", "..", "samples", "Crossing", "Assets");
        File.Copy(Path.Combine(Crossing(), name), At("Art/" + name));
        Recipe(JsonSerializer.Serialize(new { meshes = new { raw = name, baked = new { source = name } } }));
        Run();
        var assets = Load();
        var raw = assets.Mesh("raw");
        var baked = Assert.Single(assets.Details("baked").Levels);
        Assert.Equal(raw.Indices.Length, baked.Mesh.Indices.Length);
        Assert.Equal(baked.Mesh.Vertices.Length, baked.Tangents.Length);
        for (int i = 0; i < raw.Indices.Length; i++)
            Assert.Equal(raw.Vertices[raw.Indices[i]], baked.Mesh.Vertices[baked.Mesh.Indices[i]]);
    }

    [Fact]
    public void OnlyChangedSettingsRebuildAndFailedImportsKeepTheWorkingReceipt()
    {
        const string recipe = """
            {"meshes":{"a":{"source":"tile.obj"},"b":{"source":"tile.obj","lod":[0.5],"collision":true}}}
            """;
        Recipe(recipe);
        Assert.Equal(2, Run()["meshesBaked"]!.AsArray().Count);
        var first = Load();
        Assert.Null(first.Details("a").Collider);
        Assert.Single(first.Details("b").Levels); // Both triangles touch a boundary and a mirrored seam.
        var initial = Read("Prepared/metadata.json");
        Recipe(recipe.Replace("0.5", "0.3"));
        var preview = Run(1, "--check");
        Assert.True(JsonNode.DeepEquals(initial, Read("Prepared/metadata.json")));
        var applied = Run();
        Assert.Equal("b", (string?)Assert.Single(applied["meshesBaked"]!.AsArray()));
        Assert.True(JsonNode.DeepEquals(preview["outputs"], applied["outputs"]));
        Recipe(recipe.Replace("0.5", "0.3").Replace("true", "false"));
        Assert.Equal("b", (string?)Assert.Single(Run()["meshesBaked"]!.AsArray()));
        Assert.Null(Load().Details("b").Collider);

        var receipt = File.ReadAllBytes(At("Assets/Prepared/metadata.sha256"));
        File.WriteAllText(At("Art/tile.obj"), "bad input");
        Assert.Contains("Art/tile.obj", Assert.Throws<InvalidDataException>(() => Run()).Message);
        Assert.Equal(receipt, File.ReadAllBytes(At("Assets/Prepared/metadata.sha256")));
        Assert.Equal(6, Load().Mesh("b").Vertices.Length);
    }

    [Fact]
    public void ProjectMcpReplacesWholeMeshRecipesForTheSelectedTarget()
    {
        Recipe("""
            {"meshes":{"tile":{"source":"missing.obj","collision":true}},
             "targets":{"web":{"meshes":{"tile":{"source":"tile.obj"}}},
                        "desktop":{"meshes":{"tile":{"source":"tile.obj","collision":true}}}},
             "licenses":{"missing.obj":"full", "tile.obj":"compact"}}
            """);
        var tools = new AgentTools(_root.FullName, project: true);
        var web = tools.Call("prepare", new() { ["target"] = "web" });
        Assert.False(web.IsError);
        Assert.Equal("tile", (string?)Assert.Single(web.Data["meshesBaked"]!.AsArray()));
        Assert.Null(Read("Prepared/metadata.json")["dependencies"]!["missing.obj"]);
        Assert.Null(Load().Details("tile").Collider);
        Assert.False(tools.Call("prepare", new() { ["target"] = "desktop" }).IsError);
        Assert.NotNull(Load().Details("tile").Collider);
    }

    [Theory]
    [InlineData("{}", "source")]
    [InlineData("""{"source":"tile.obj","lod":0.2}""", "lod")]
    [InlineData("""{"source":"tile.obj","lod":[1]}""", "lod")]
    [InlineData("""{"source":"tile.obj","lod":[0]}""", "lod")]
    [InlineData("""{"source":"tile.obj","lod":[0.2,0.3]}""", "lod")]
    [InlineData("""{"source":"tile.obj","lod":[0.5,0.5]}""", "lod")]
    [InlineData("""{"source":"tile.obj","lod":[0.8,0.6,0.4,0.2,0.1]}""", "lod")]
    [InlineData("""{"source":"tile.obj","collision":1}""", "collision")]
    [InlineData("""{"source":"tile.obj","typo":false}""", "typo")]
    public void InvalidMeshRecipesFailBeforePublication(string entry, string field)
    {
        Recipe("{\"meshes\":{\"tile\":" + entry + "}}");
        Assert.Contains(field, Assert.Throws<InvalidDataException>(() => Run()).Message);
        Assert.False(Directory.Exists(At("Assets/Prepared")));
    }
}
