using System.Numerics;
using System.Text.Json;
using Mantis.Cli;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;
using Xunit;

namespace Mantis.Tests;

public sealed class SplatAssetTests : IDisposable
{
    private readonly DirectoryInfo _project = Directory.CreateTempSubdirectory("mantis-splats-");
    private string At(string relative) => Path.Combine(_project.FullName, relative);

    public SplatAssetTests()
    {
        File.WriteAllText(At("Game.csproj"), "<Project/>");
        _project.CreateSubdirectory("Art/town");
        using var file = File.Create(At("Art/town.ply"));
        Source.WritePly(file);
    }

    public void Dispose() => _project.Delete(recursive: true);

    private static readonly SplatSource Source = SplatTests.Scatter(20_000, 2);
    private const string Credit = """{ "title": "Old town", "author": "A. Surveyor", "license": "CC0-1.0", "source": "https://example.com/town" }""";

    private (int Code, JsonElement Report) Prepare(params string[] args)
    {
        var text = new StringWriter();
        int code = AssetPrep.Execute(_project.FullName, args, text);
        return (code, JsonDocument.Parse(text.ToString()).RootElement);
    }

    private void Recipe(string splats, string file = "town.ply", string more = "") => File.WriteAllText(At("Art/prepare.json"),
        $$"""{ {{more}} "splats": { {{splats}} }, "licenses": { "{{file}}": {{Credit}} } }""");

    private string Failure() => Assert.Throws<InvalidDataException>(() => Prepare()).Message;

    [Fact]
    public void PreparedSplatsLoadWithTheirPlaceCollidersAndCredit()
    {
        Recipe("""
            "plain": "town.ply",
            "town": { "source": "town.ply", "degree": 1, "scale": 2, "turn": [0, 90, 0], "move": [10, 0, 0],
              "crop": { "min": [0, -100, -100], "max": [100, 100, 100] },
              "colliders": [ { "center": [10, 1, 0], "size": [4, 2, 6], "turn": [0, 90, 0] }, { "center": [0, 0, 0], "size": [1, 1, 1], "turn": [0, 30, 0] } ] }
            """);
        var (code, report) = Prepare();
        Assert.Equal(0, code);
        var cost = report.GetProperty("splats").GetProperty("town");
        Assert.Equal((20_000, 1, 2), (cost.GetProperty("sourceSplats").GetInt32(), cost.GetProperty("degree").GetInt32(), cost.GetProperty("colliders").GetInt32()));
        Assert.Equal(0, Prepare("--check").Code);

        var assets = Assets.LoadDirectory(At("Assets"));
        var town = assets.Splats("town");
        Assert.Equal(2, assets.Splats("plain").Degree);
        Assert.Equal(cost.GetProperty("levels")[0].GetProperty("splats").GetInt32(), town.Count);
        Assert.Equal(town.Detail.Select(static l => l.Splats), assets.Metadata.Single(static m => m.Id == "town").Splats);
        // Scale first, then the turn, then the move, and only then the crop.
        var model = Matrix4x4.CreateScale(2) * Matrix4x4.CreateRotationY(MathF.PI / 2) * Matrix4x4.CreateTranslation(10, 0, 0);
        int expected = Enumerable.Range(0, Source.Count).Count(i => Source.Opacities[i] >= .005f && Vector3.Transform(Source.Positions[i], model).X is >= 0 and <= 100);
        Assert.InRange(town.Count, expected - 2, expected + 2);
        Assert.True(town.Count < Source.Count);

        var box = town.Colliders[0].Solid();
        Assert.True(Vector3.Distance(new(10, 1, 0), box.Center) < 1e-4f && Vector3.Distance(new(3, 1, 2), box.HalfSize) < 1e-4f);
        Assert.Throws<InvalidOperationException>(() => town.Colliders[1].Solid());
        var credit = Assert.Single(assets.Credits);
        Assert.Equal("Old town by A. Surveyor, CC0-1.0", credit.ToString());
        Assert.Contains("simplified", credit.Changes);

        // Exported games read the same cloud from a pack.
        AssetPacks.Write(At("Assets"), At("Packs"));
        Assert.Equal(town.Splats, Assets.LoadPacks(At("Packs")).Splats("town").Splats);
    }

    [Fact]
    public void OnlyWhatChangedIsPackedAgain()
    {
        Recipe("\"a\": \"town.ply\", \"b\": { \"source\": \"town.ply\", \"degree\": 0 }");
        Prepare();
        var before = Directory.GetFiles(At("Assets/Prepared"), "*.msplat").Order().ToArray();
        Assert.Equal(2, before.Length);
        Assert.True(Prepare().Report.GetProperty("cached").GetBoolean());
        Recipe("\"a\": \"town.ply\", \"b\": { \"source\": \"town.ply\", \"degree\": 1 }");
        Assert.Equal(1, Prepare("--check").Code);
        var outputs = Prepare().Report.GetProperty("outputs");
        Assert.Contains(outputs.GetProperty("reused").EnumerateArray(), static o => o.GetString()!.EndsWith(".msplat", StringComparison.Ordinal));
        Assert.Contains(outputs.GetProperty("written").EnumerateArray(), static o => o.GetString()!.EndsWith(".msplat", StringComparison.Ordinal));
        Assert.Single(before, File.Exists);
        // One platform can get a lighter capture.
        Recipe("\"a\": \"town.ply\"", more: "\"targets\": { \"web\": { \"splats\": { \"a\": { \"source\": \"town.ply\", \"degree\": 0 } } } },");
        Prepare("--target", "web");
        Assert.Equal(0, Assets.LoadDirectory(At("Assets")).Splats("a").Degree);
    }

    [Fact]
    public void GltfBuffersBelongToTheSource()
    {
        var (named, data) = SplatTests.Gltf(extra: ",\"uri\":\"town%20data.bin\"");
        File.WriteAllText(At("Art/town/town.gltf"), named);
        File.WriteAllBytes(At("Art/town/town data.bin"), data);
        Recipe("\"town\": \"town/town.gltf\"", "town/town.gltf");
        Assert.Equal(0, Prepare().Code);
        data[^1] ^= 1;
        File.WriteAllBytes(At("Art/town/town data.bin"), data);
        Assert.Equal(1, Prepare("--check").Code);
        File.WriteAllText(At("Art/town/town.gltf"), named.Replace("town%20data.bin", "../../Game.csproj", StringComparison.Ordinal));
        Assert.Contains("relative path", Failure());
        File.WriteAllText(At("Art/town/town.gltf"), named.Replace("town%20data.bin", "lost.bin", StringComparison.Ordinal));
        Assert.Contains("Missing source 'Art/town/lost.bin'", Failure());
    }

    [Fact]
    public void SplatsWithoutACreditAreRefused()
    {
        File.WriteAllText(At("Art/prepare.json"), """{ "splats": { "town": "town.ply" } }""");
        Assert.Contains("need an entry for 'town.ply' in 'licenses'", Failure());
        File.WriteAllText(At("Art/town.ply"), "ply\nformat ascii 1.0\nend_header\n");
        Recipe("\"town\": \"town.ply\"");
        Assert.Contains("Splats 'town' in Art/town.ply.", Failure());
    }

    [Theory]
    [InlineData("\"degree\": 4", "0 to 3 for 'splats.town.degree'")]
    [InlineData("\"scale\": 0", "positive number for 'splats.town.scale'")]
    [InlineData("\"minOpacity\": 1", "'splats.town.minOpacity'")]
    [InlineData("\"turn\": 90", "three numbers for 'splats.town.turn'")]
    [InlineData("\"move\": [1, 2, \"3\"]", "three numbers for 'splats.town.move'")]
    [InlineData("\"crop\": { \"min\": [0, 0, 0] }", "Missing 'splats.town.crop.max'")]
    [InlineData("\"crop\": { \"min\": [0, 0, 0], \"max\": [1, 0, 1] }", "'max' above 'min'")]
    [InlineData("\"crop\": { \"min\": [900, 900, 900], \"max\": [901, 901, 901] }", "No splat lies inside")]
    [InlineData("\"colliders\": {}", "'splats.town.colliders'")]
    [InlineData("\"colliders\": [ { \"center\": [0, 0, 0], \"size\": [1, 0, 1] } ]", "'splats.town.colliders[0].size'")]
    [InlineData("\"colliders\": [ { \"center\": [0, 0, 0], \"half\": [1, 1, 1] } ]", "Unknown setting 'splats.town.colliders[0].half'")]
    [InlineData("\"lod\": 3", "Unknown setting 'splats.town.lod'")]
    public void WrongSettingsAreNamed(string setting, string message)
    {
        Recipe($$"""
            "town": { "source": "town.ply", {{setting}} }
            """);
        Assert.Contains(message, Failure());
    }
}
