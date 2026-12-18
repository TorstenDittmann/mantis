using System.Numerics;
using Mantis.Cli;
using Mantis.Game;
using Mantis.Rendering;
using Xunit;

namespace Mantis.Tests;

public sealed class FinishTests
{
    private const string Recipe = """
        { "size": 4096, "finishes": { "brass": { "pattern": "hammered", "seed": 3, "relief": 0.8 } } }
        """;

    [Fact]
    public void DesktopBakesFourKBcAndWebBakesTwoKBcAndAstc()
    {
        var desktop = Mantis.Cli.Finishes.Read(Recipe, "desktop");
        Assert.Equal(4096, desktop.Size);
        Assert.Equal(["bc"], desktop.Formats);
        var web = Mantis.Cli.Finishes.Read(Recipe, "web");
        Assert.Equal(1024, web.Size);
        Assert.Equal(["bc", "astc"], web.Formats);
        Assert.Equal(512, Mantis.Cli.Finishes.Read(Recipe, "web", 512).Size);
        var custom = Mantis.Cli.Finishes.Read("""{ "finishes": { "a": { "pattern": "stone" } }, "web": { "size": 1024, "formats": ["etc2"] } }""", "web");
        Assert.Equal((1024, "etc2"), (custom.Size, custom.Formats.Single()));
    }

    [Theory]
    [InlineData("""{ "finishes": { "a": { "pattern": "velvet" } } }""")]
    [InlineData("""{ "finishes": { "Brass": { "pattern": "cast" } } }""")]
    [InlineData("""{ "size": 3000, "finishes": { "a": { "pattern": "cast" } } }""")]
    [InlineData("""{ "finishes": { "a": { "pattern": "cast", "relief": 9 } } }""")]
    [InlineData("""{ "finishes": {} }""")]
    [InlineData("""{ "formats": ["bc"], "finishes": { "a": { "pattern": "cast" } } }""")]
    public void RejectsInvalidRecipes(string json) =>
        Assert.Throws<ArgumentException>(() => Mantis.Cli.Finishes.Read(json));

    [Fact]
    public void EveryPatternIsDeterministicAndTilesSeamlessly()
    {
        const int size = 128;
        foreach (string pattern in Mantis.Cli.Finishes.Patterns)
        {
            var finish = new Mantis.Cli.Finishes.Finish(pattern, 4, 1, 1, .5f);
            var a = Mantis.Cli.Finishes.Synthesize(finish, size, default);
            var b = Mantis.Cli.Finishes.Synthesize(finish, size, default);
            Assert.Equal(a.Color, b.Color);
            Assert.Equal(a.Normal, b.Normal);
            Assert.Equal(a.Orm, b.Orm);
            Assert.Equal(size * size * 4, a.Color.Length);
            // The wrap seam may differ no more than neighbouring texels inside the tile do.
            Assert.True(Seam(a.Orm, size) <= Interior(a.Orm, size) * 2 + 4, pattern);
            Assert.True(Seam(a.Color, size) <= Interior(a.Color, size) * 2 + 4, pattern);
            Assert.Contains(a.Normal.Where((_, i) => i % 4 == 0), x => x != 128);
        }
    }

    // Mean absolute green difference across the vertical wrap seam and between two interior columns.
    private static double Seam(byte[] rgba, int size) => Columns(rgba, size, size - 1, 0);
    private static double Interior(byte[] rgba, int size) => Columns(rgba, size, size / 2, size / 2 + 1);

    private static double Columns(byte[] rgba, int size, int left, int right) =>
        Enumerable.Range(0, size).Average(y => Math.Abs(rgba[(y * size + left) * 4 + 1] - rgba[(y * size + right) * 4 + 1]));

    [Fact]
    public void ApplySplitsVerticesByProjectionAxisAndKeepsTheMaterial()
    {
        var cube = Geometry.Cube;
        var source = new Mesh(cube.Vertices, cube.Indices) { Material = new PbrMaterial(Vector4.One, .5f, .4f) };
        Assert.Same(source, Mantis.Game.Finishes.Apply(source, null, 1));

        var image = new Atlas(1, 1, [255, 255, 255, 255]);
        var maps = new SurfaceMaps(BaseColor: new TextureMap(image, TexCoord: 1));
        var dressed = Mantis.Game.Finishes.Apply(source, maps, .5f);
        Assert.Equal(source.Indices.Length, dressed.Indices.Length);
        Assert.Equal(dressed.Vertices.Length, dressed.Uv1!.Length);
        Assert.Same(maps.BaseColor, dressed.Maps!.BaseColor);
        Assert.Equal(source.Material, dressed.Material);
        for (int t = 0; t < dressed.Indices.Length; t += 3)
        {
            // Every triangle of an axis-aligned face projects without stretching: UV spans equal edge length / tile.
            var p = Enumerable.Range(0, 3).Select(k => dressed.Vertices[dressed.Indices[t + k]].Position).ToArray();
            var uv = Enumerable.Range(0, 3).Select(k => dressed.Uv1[dressed.Indices[t + k]]).ToArray();
            Assert.Equal((p[1] - p[0]).Length() / .5f, (uv[1] - uv[0]).Length(), 3);
        }
    }
}
