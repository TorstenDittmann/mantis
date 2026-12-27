using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Nodes;
using Mantis.Cli;
using Xunit;

namespace Mantis.Tests;

public sealed class AssetTargetTests : IDisposable
{
    private readonly DirectoryInfo _root = Directory.CreateTempSubdirectory("mantis-targets-");
    private string At(string name) => Path.Combine(_root.FullName, name);
    private const string Recipe = """
        {
          "sprites": {"sign": "normal.png"}, "materials": {"trim":"#ffffff"},
          "licenses": {"normal.png":"full credit", "small.png":"compact credit"},
          "targets":{
            "web":{"sprites":{"sign":"small.png"},"padding":0},
            "desktop":{"materials":{"trim":"#0000ff"}}
          }
        }
        """;

    public AssetTargetTests()
    {
        _root.CreateSubdirectory("Art");
        File.WriteAllText(At("Game.csproj"), "<Project/>");
        File.WriteAllText(At("Art/prepare.json"), Recipe);
        File.WriteAllBytes(At("Art/normal.png"), AssetPrep.Png(3, 2, new byte[24]));
        File.WriteAllBytes(At("Art/small.png"), AssetPrep.Png(1, 1, [1, 2, 3, 4]));
    }

    public void Dispose() => _root.Delete(true);

    private JsonNode Run(int expected, params string[] options)
    {
        using var output = new StringWriter();
        Assert.Equal(expected, AssetPrep.Execute(_root.FullName, options, output));
        return JsonNode.Parse(output.ToString())!;
    }

    private JsonNode Read(string path) => JsonNode.Parse(File.ReadAllBytes(At("Assets/" + path)))!;

    [Fact]
    public void OverridesOnlyReadTheirOwnSourcesAndIgnoreUnselectedEdits()
    {
        File.Delete(At("Art/normal.png"));
        var first = Run(0, "--target", "web");
        Assert.Equal("web", (string?)first["target"]);
        Assert.Empty(first["missingLicenses"]!.AsArray());
        var metadata = Read("Prepared/metadata.json");
        Assert.Equal("web", (string?)metadata["target"]);
        Assert.Equal(0, (int)metadata["atlas"]!["padding"]!);
        Assert.Equal("compact credit", (string?)metadata["dependencies"]!["small.png"]!["license"]);
        Assert.Null(metadata["dependencies"]!["normal.png"]);
        Assert.Equal(1, (int)Read("manifest.json")["sprites"]!["sign"]![2]!);
        File.WriteAllText(At("Art/prepare.json"), Recipe.Replace("#0000ff", "#000001"));
        var current = Run(0, "--check", "--target", "web");
        Assert.Equal((string?)first["fingerprint"], (string?)current["fingerprint"]);
        Assert.Empty(current["outputs"]!["written"]!.AsArray());
        Assert.Equal(2, current["outputs"]!["reused"]!.AsArray().Count);
        Assert.Throws<InvalidDataException>(() => Run(0, "--target", "desktop"));
        Assert.True((bool)Run(0, "--target", "web", "--check")["cached"]!);
    }

    [Fact]
    public void TargetChangesInvalidateTheReceiptWhileReusingIdenticalContent()
    {
        var first = Run(0);
        Assert.Equal("universal", (string?)first["target"]);
        var next = Run(1, "--check", "--target", "desktop");
        Assert.NotEqual((string?)first["fingerprint"], (string?)next["fingerprint"]);
        Assert.Equal("manifest.json", (string?)Assert.Single(next["outputs"]!["written"]!.AsArray()));
        Assert.Equal("Prepared/atlas.png", (string?)Assert.Single(next["outputs"]!["reused"]!.AsArray()));
        Assert.Equal("universal", (string?)Read("Prepared/metadata.json")["target"]);
        var applied = Run(0, "--target", "desktop");
        Assert.True(JsonNode.DeepEquals(next["outputs"], applied["outputs"]));
        Assert.Equal("#0000ff", (string?)Read("manifest.json")["materials"]!["trim"]);
        Assert.Throws<InvalidDataException>(() => AssetPrep.CheckExport(_root.FullName, "web", default));
        AssetPrep.CheckExport(_root.FullName, "desktop", default);
        File.WriteAllBytes(At("Art/normal.png"), AssetPrep.Png(1, 1, [1, 2, 3, 4]));
        Assert.Throws<InvalidDataException>(() => AssetPrep.CheckExport(_root.FullName, "desktop", default));
    }

    [Fact]
    public void ExportChecksTheReceiptWhenOnlyThePreparedOutputsAreAvailable()
    {
        Assert.Throws<InvalidDataException>(() => AssetPrep.CheckExport(_root.FullName, "web", default));
        Run(0);
        Directory.Move(At("Art"), At("detached"));
        AssetPrep.CheckExport(_root.FullName, "web", default);
        AssetPrep.CheckExport(_root.FullName, "desktop", default);
        File.Delete(At("Assets/Prepared/metadata.sha256"));
        Assert.Throws<InvalidDataException>(() => AssetPrep.CheckExport(_root.FullName, "web", default));
    }

    [Fact]
    public void OldToolReceiptsAreReadableAndRequireARefresh()
    {
        var first = Run(0);
        var metadata = Read("Prepared/metadata.json").AsObject();
        string? version = (string?)metadata["toolVersion"];
        Assert.False(string.IsNullOrEmpty(version));
        Assert.Equal(version, (string?)first["toolVersion"]);
        Assert.Matches(@"^\d+\.\d+$", version);
        Assert.StartsWith(version + ".", Command.PackageVersion);
        metadata.Remove("target");
        metadata.Remove("toolVersion");
        var bytes = Encoding.UTF8.GetBytes(metadata.ToJsonString());
        File.WriteAllBytes(At("Assets/Prepared/metadata.json"), bytes);
        File.WriteAllText(At("Assets/Prepared/metadata.sha256"), Convert.ToHexStringLower(SHA256.HashData(bytes)) + "\n");
        Assert.False((bool)Run(1, "--check")["atlasReused"]!);
        var result = Run(0);
        Assert.False((bool)result["cached"]!);
        Assert.Equal(version, (string?)Read("Prepared/metadata.json")["toolVersion"]);
        Assert.True((bool)Run(0, "--check")["cached"]!);
    }

    [Theory]
    [InlineData("--target")]
    [InlineData("--target mobile")]
    [InlineData("--check --check")]
    [InlineData("--target web --target desktop")]
    public void RejectsUnknownAndRepeatedOptions(string args) =>
        Assert.Throws<ArgumentException>(() => Run(0, args.Split(' ')));

    [Theory]
    [InlineData("""{"ios":{}}""")]
    [InlineData("""{"web":false}""")]
    [InlineData("""{"desktop":{"padding":9}}""")]
    [InlineData("""{"web":{"sprties":{}}}""")]
    [InlineData("""{"web":{"sprites":{"sign":null}}}""")]
    public void RejectsMalformedVariantsBeforePublishing(string variants)
    {
        File.WriteAllText(At("Art/prepare.json"), """{"materials":{"trim":"#ffffff"},"targets":""" + variants + "}");
        Assert.Throws<InvalidDataException>(() => Run(0, "--target", "web"));
        Assert.False(Directory.Exists(At("Assets")));
    }
}
