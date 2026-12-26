using System.Buffers.Binary;
using System.Numerics;
using System.Reflection;
using System.Text;
using Mantis.Game;
using Mantis.Rendering;
using Xunit;

namespace Mantis.Tests;

public class AssetTests
{
    // A 2 × 5 RGBA image using filters 0..4 in order and two IDAT chunks.
    private const string Sheet =
        "iVBORw0KGgoAAAANSUhEUgAAAAIAAAAFCAYAAABvsz2cAAAABUlEQVR4nGNgEEBjomEAAAAhSURBVFaz9IkvamVUtfCO8wECJlUoYPYKiU23BAIWmAgA1ZQI6/erilwAAAAASUVORK5CYII=";

    private const string Quad = """
        # An exported plane
        o plane
        v 0 0 0
        v 1 0 0
        v 1 1 0
        v 0 1 0
        vt 0 0
        vt 1 0
        vt 1 1
        vt 0 1
        vn 0 0 2
        f -4/1/1 -3/2/1 -2/3/1 -1/4/1 # relative positions
        """;

    private sealed class Embedded : Assembly
    {
        public override string[] GetManifestResourceNames() => [@"Assets\manifest.json", @"Assets\models\plane.obj"];

        public override Stream? GetManifestResourceStream(string name) => name switch
        {
            @"Assets\manifest.json" => Text("""{"meshes":{"stage":"models/plane.obj"}}"""),
            @"Assets\models\plane.obj" => Text(Quad),
            _ => null
        };
    }

    [Fact]
    public void EmbeddedModelsAreIndexedNormalizedAndSharedAcrossSessions()
    {
        var project = new Embedded();
        var assets = Assets.Load(project);
        Assert.Same(assets, Assets.Load(project));
        var mesh = assets.Mesh("stage");
        Assert.Same(mesh, assets.Mesh("stage"));
        Assert.Equal(new AssetInfo("mesh", "stage", "models/plane.obj", Vertices: 4, Triangles: 2),
            Assert.Single(assets.Metadata));
        Assert.Equal(new uint[] { 0, 1, 2, 0, 2, 3 }, mesh.Indices);
        Assert.All(mesh.Vertices, vertex => Assert.Equal(Vector3.UnitZ, vertex.Normal));
        Assert.Equal(new Vector2(0, 1), mesh.Vertices[0].UV);
        Assert.Equal(new Vector2(1, 0), mesh.Vertices[2].UV);
        Assert.Throws<InvalidDataException>(() => assets.Mesh("Stage"));
    }

    [Fact]
    public void MissingNormalsUseFlatFaceNormalsAndSplitSharpEdges()
    {
        const string model = "v 0 0 0\nv 1 0 0\nv 0 1 0\nv 0 0 1\nf 1 2 3\nf 1 4 2";
        var mesh = Load("""{"meshes":{"corner":"file.obj"}}""", _ => Text(model)).Mesh("corner");
        Assert.Equal(6, mesh.Vertices.Length);
        Assert.Equal(Vector3.UnitZ, mesh.Vertices[0].Normal);
        Assert.Equal(Vector3.UnitY, mesh.Vertices[3].Normal);
    }

    [Fact]
    public void FontsLoadFromTheManifestAndReportBadFiles()
    {
        byte[] ttf = File.ReadAllBytes(Path.Combine(FontTests.Fixtures, "NotoSans-Regular.ttf"));
        var assets = Load("""{"fonts":{"body":"fonts/body.ttf"}}""", _ => new MemoryStream(ttf));
        Assert.Equal("Noto Sans", assets.Font("body").Family);
        Assert.Contains(assets.Metadata, m => m is { Kind: "font", Id: "body", Source: "fonts/body.ttf" });
        Assert.Throws<InvalidDataException>(() => assets.Font("title"));
        var error = Assert.Throws<InvalidDataException>(() => Load("""{"fonts":{"body":"body.ttf"}}""", _ => Text("not a font")));
        Assert.Contains("Asset 'body' (Assets/body.ttf) failed to load.", error.Message);
        Assert.Throws<InvalidDataException>(() => Load("""{"fonts":{"body":"body.png"}}""", _ => new MemoryStream(ttf)));
    }

    [Fact]
    public void AliasesShareAResourceAndTheCallerKeepsTheManifest()
    {
        using var manifest = Text("""{"meshes":{"a":"box.obj","b":"box.obj"}}""");
        int reads = 0;
        var assets = Assets.Load(manifest, _ => { reads++; return Text(Quad); });
        Assert.Equal(1, reads);
        Assert.True(manifest.CanRead);
        Assert.Same(assets.Mesh("a"), assets.Mesh("b"));
    }

    [Fact]
    public void PngFiltersPreserveAlphaAndSpritesAddressTopLeftPixels()
    {
        const string manifest = """
            {"sprites":{"face":[1,0,1,2]},"materials":{"teal":"#00FF80","glass":"#ff000040"},"atlas":"face.png"}
            """;
        var assets = Load(manifest, _ => new MemoryStream(Convert.FromBase64String(Sheet)));
        var atlas = assets.Atlas;
        Assert.Equal((2, 5), (atlas.Width, atlas.Height));
        for (int i = 0; i < 40; i++)
            Assert.Equal((byte)(((i % 8) * 19 + (i / 8) * 37) % 256), atlas.Pixels[i]);
        Assert.Equal(new Vector4(0, 1, 128f / 255, 1), assets.Material("teal"));
        Assert.Equal(new Vector4(1, 0, 0, 64f / 255), assets.Material("glass"));
        var sprite = assets.Sprite("face");
        Assert.Equal(new Vector2(.5f, 0), sprite.Vertices[0].UV);
        Assert.Equal(new Vector2(1, .4f), sprite.Vertices[2].UV);
        Assert.All(sprite.Vertices, vertex => Assert.Equal(Vector3.Zero, vertex.Normal));
        Assert.Contains(new AssetInfo("sprite", "face", "face.png", 1, 0, 1, 2, 4, 2), assets.Metadata);
    }

    [Fact]
    public void RgbBecomesOpaqueAndEmptyManifestUsesTheWhiteAtlas()
    {
        const string rgb = "iVBORw0KGgoAAAANSUhEUgAAAAIAAAABCAIAAAB7QOjdAAAABUlEQVR4nGNgEEBjomEAAAAKSURBVFaz9IkHAAKgAR4O7cnFAAAAAElFTkSuQmCC";
        var assets = Load("""{"atlas":"rgb.png"}""", _ => new MemoryStream(Convert.FromBase64String(rgb)));
        Assert.Equal(new byte[] { 0, 19, 38, 255, 57, 76, 95, 255 }, assets.Atlas.Pixels);
        Assert.Same(Atlas.White, Load("{}").Atlas);
    }

    [Theory]
    [InlineData("""{"audio":{"theme":"song.wav"}}""", "audio")]
    [InlineData("""{"meshes":{"test":"model.glb"}}""", "model.glb")]
    [InlineData("""{"meshes":{"foo":"../file.obj"}}""", "foo")]
    [InlineData("""{"materials":{"iron":"#ffgg00"}}""", "iron")]
    [InlineData("""{"materials":{"a":"#222222","a":"#333333"}}""", "manifest.json")]
    [InlineData("""{"sprites":{"leaf":[0,0,1,1]}}""", "leaf")]
    [InlineData("""{"sprites":{"leaf":[0,0,3,8]},"atlas":"art.png"}""", "leaf")]
    [InlineData("""{"sprites":{"leaf":[1,1,1.2,1]},"atlas":"art.png"}""", "leaf")]
    [InlineData("""{"meshes":{"bad id":"model.obj"}}""", "bad id")]
    [InlineData("""{"meshes":{"unused":"missing.obj"}}""", "missing.obj")]
    public void PreflightRejectsMissingOrUnsupportedAssetsEvenWhenUnused(string manifest, string detail)
    {
        var error = Assert.Throws<InvalidDataException>(() =>
            Load(manifest, path => path == "art.png" ? new MemoryStream(Convert.FromBase64String(Sheet)) : null));
        Assert.Contains(detail, error.Message);
    }

    [Theory]
    [InlineData("v NaN 0 0")]
    [InlineData("v 1 2 Infinity")]
    [InlineData("mtllib test.mtl")]
    [InlineData("f 1 2 3 4 1")]
    [InlineData("f 1 2 0")]
    [InlineData("f 1 2 -9")]
    [InlineData("f 1 2 2")]
    [InlineData("f 1/2 2/3 3/4")]
    public void ObjErrorsIdentifyTheIdSourceAndLine(string invalid)
    {
        var error = Assert.Throws<InvalidDataException>(() => Load("""{"meshes":{"rock":"stone.obj"}}""",
            _ => Text($"v 0 0 0\nv 0 0 1\nv 0 1 0\n{invalid}")));
        Assert.Contains("rock", error.Message);
        Assert.Contains("stone.obj", error.Message);
        Assert.Contains("line 4", error.Message);
    }

    [Fact]
    public void CorruptOrTruncatedTextureReportsItsPath()
    {
        var bytes = Convert.FromBase64String(Sheet);
        bytes[50] ^= 1;
        foreach (var data in new[] { bytes, bytes[..14] })
        {
            var error = Assert.Throws<InvalidDataException>(() =>
                Load("""{"atlas":"moss.png"}""", _ => new MemoryStream(data)));
            Assert.Contains("moss.png", error.Message);
        }
    }

    [Fact]
    public void ADamagedPngDoesNotTakeMemoryForItsClaim()
    {
        var bytes = Convert.FromBase64String(Sheet);
        for (int length = 0; length < bytes.Length; length++)
            Assert.Throws<InvalidDataException>(() => Assets.ReadPng(new MemoryStream(bytes[..length])));

        // The header claims 4,096 by 4,096 pixels, and its checksum is right.
        BinaryPrimitives.WriteInt32BigEndian(bytes.AsSpan(16), 4096);
        BinaryPrimitives.WriteInt32BigEndian(bytes.AsSpan(20), 4096);
        uint crc = uint.MaxValue;
        foreach (byte b in bytes.AsSpan(12, 17))
        {
            crc ^= b;
            for (int i = 0; i < 8; i++) crc = (crc >> 1) ^ (crc & 1) * 0xedb88320;
        }
        BinaryPrimitives.WriteUInt32BigEndian(bytes.AsSpan(29), ~crc);
        long before = GC.GetAllocatedBytesForCurrentThread();
        var error = Assert.Throws<InvalidDataException>(() => Assets.ReadPng(new MemoryStream(bytes)));
        Assert.Contains("too little data", error.Message);
        Assert.InRange(GC.GetAllocatedBytesForCurrentThread() - before, 0, 1 << 20);
    }

    [Theory]
    [InlineData("iVBORw0KGgoAAAANSUhEUgAAAAIAAAABCAAAAADRSSBWAAAABUlEQVR4nGNgEEBjomEAAAAGSURBVAYAABYAFOTe8WIAAAAASUVORK5CYII=", "8-bit RGB")]
    [InlineData("iVBORw0KGgoAAAANSUhEUgAAAAIAAAABCAYAAAD0In+KAAAABUlEQVR4nGNjEGtO8aIAAAAKSURBVFaz9AECAAW9Aak59dJWAAAAAElFTkSuQmCC", "filter 6")]
    public void UnsupportedPngVariantsFailBeforeADraw(string image, string detail)
    {
        var error = Assert.Throws<InvalidDataException>(() =>
            Load("""{"atlas":"art.png"}""", _ => new MemoryStream(Convert.FromBase64String(image))));
        Assert.Contains(detail, error.GetBaseException().Message);
        Assert.Contains("art.png", error.GetBaseException().Message);
    }

    private static MemoryStream Text(string value) => new(Encoding.UTF8.GetBytes(value));

    [Fact]
    public void EveryBrokenAssetIsNamedAtOnce()
    {
        var error = Assert.Throws<InvalidDataException>(() => Load("""
            {"atlas":"art.png","sprites":{"leaf":[0,0,1,1]},"scenes":{"a":"a.glb","b":"b.glb"},
             "meshes":{"good":"good.obj","wrong":"wrong.txt"},"materials":{"red":"red"},"prefabs":{"yard":"yard.json"}}
            """, path => path == "good.obj" ? Text(Quad) : Text("broken")));
        string[] lines = error.Message.Split(Environment.NewLine);
        Assert.Equal(5, lines.Length);
        Assert.StartsWith("Asset 'atlas' (Assets/art.png) failed to load.", lines[0]);
        Assert.StartsWith("Asset 'a' (Assets/a.glb) failed to load.", lines[1]);
        Assert.StartsWith("Asset 'b' (Assets/b.glb) failed to load.", lines[2]);
        Assert.StartsWith("Asset 'wrong' needs a relative", lines[3]);
        Assert.StartsWith("Material 'red' needs", lines[4]);
    }

    private static Assets Load(string manifest, Func<string, Stream?>? open = null)
    {
        using var stream = Text(manifest);
        return Assets.Load(stream, open ?? (_ => null));
    }
}
