using System.Numerics;
using System.Reflection;
using System.Text;
using Mantis.Game;
using Mantis.Rendering;
using Xunit;

namespace Mantis.Tests;

public sealed class EnvironmentAssetTests
{
    private const string Manifest = """{"environments":{"loft":"Prepared/loft.mibl"}}""";
    private static MemoryStream Text(string json) => new(Encoding.UTF8.GetBytes(json));

    private static byte[] Bake()
    {
        using var bytes = new MemoryStream();
        EnvironmentMap.Bake(1, 1, [new Vector3(3, .5f, 1)], size: 2, samples: 4).Save(bytes);
        return bytes.ToArray();
    }

    [Fact]
    public void AliasesShareTheDecodedAtlasAndEachExposeItsPackedDimensions()
    {
        using var manifest = Text("""
            {"environments":{"loft":"Prepared/loft.mibl","studio":"Prepared/loft.mibl"}}
            """);
        var resource = new MemoryStream(Bake());
        int reads = 0;
        var assets = Assets.Load(manifest, path =>
        {
            Assert.Equal("Prepared/loft.mibl", path);
            reads++;
            return resource;
        });

        Assert.Equal(1, reads);
        Assert.False(resource.CanRead);
        Assert.True(manifest.CanRead);
        var map = assets.Environment("loft");
        Assert.Same(map, assets.Environment("studio"));
        Assert.Equal((Half)3, map.Pixels[0]);
        Assert.Equal((24, 32), (map.Width, map.Height));
        Assert.Collection(assets.Metadata,
            entry => Assert.Equal(new AssetInfo("environment", "loft", "Prepared/loft.mibl", Width: 24, Height: 32), entry),
            entry => Assert.Equal(new AssetInfo("environment", "studio", "Prepared/loft.mibl", Width: 24, Height: 32), entry));
        var missing = Assert.Throws<InvalidDataException>(() => assets.Environment("Loft"));
        Assert.Contains("Unknown environment 'Loft'", missing.Message);
    }

    private sealed class Embedded : Assembly
    {
        public override string[] GetManifestResourceNames() => [@"Assets\manifest.json", @"Assets\Prepared\loft.mibl"];

        public override Stream? GetManifestResourceStream(string name) => name switch
        {
            @"Assets\manifest.json" => Text(Manifest),
            @"Assets\Prepared\loft.mibl" => new MemoryStream(Bake()),
            _ => null
        };
    }

    [Fact]
    public void EmbeddedMapsCanBeUsedByScenesAndSharedAcrossSessions()
    {
        var project = new Embedded();
        var scene = new Scene { Environment = new EnvironmentLighting(Assets.Load(project).Environment("loft")) };
        Assert.Same(Assets.Load(project).Environment("loft"), scene.Environment.GetValueOrDefault().Map);
    }

    [Theory]
    [InlineData("""{"environments":[]}""", "environments")]
    [InlineData("""{"environments":{"bad id":"loft.mibl"}}""", "bad id")]
    [InlineData("""{"environments":{"loft":"../loft.mibl"}}""", "relative")]
    [InlineData("""{"environments":{"loft":"loft.hdr"}}""", ".mibl")]
    [InlineData("""{"environments":{"loft":null}}""", ".mibl")]
    [InlineData("""{"environments":{"loft":"a.mibl","loft":"b.mibl"}}""", "manifest.json")]
    public void InvalidDeclarationsFailBeforeOpeningResources(string json, string detail)
    {
        using var manifest = Text(json);
        var error = Assert.Throws<InvalidDataException>(() =>
            Assets.Load(manifest, _ => throw new InvalidOperationException("Unexpected resource access.")));
        Assert.Contains(detail, error.Message);
    }

    [Fact]
    public void PreflightIdentifiesTheEnvironmentAndPathOnMissingTruncatedOrCorruptData()
    {
        byte[] corrupt = Bake();
        corrupt[^1] ^= 1;
        foreach (var (bytes, detail) in new (byte[]?, string)[]
                 { (null, "missing"), (corrupt[..4], "Truncated"), (corrupt, "checksum") })
        {
            using var manifest = Text(Manifest);
            var error = Assert.Throws<InvalidDataException>(() =>
                Assets.Load(manifest, _ => bytes == null ? null : new MemoryStream(bytes)));
            Assert.Contains("'loft'", error.GetBaseException().Message);
            Assert.Contains("Assets/Prepared/loft.mibl", error.Message);
            Assert.Contains(detail, error.Message);
        }
    }
}
