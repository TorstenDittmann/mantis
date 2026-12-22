using System.Numerics;
using System.Runtime.InteropServices;
using Mantis.Core;
using Mantis.Rendering;
using Xunit;

namespace Mantis.Tests;

public sealed class ImpostorTests
{
    private static readonly PbrMaterial Red = new(new(.5f, 0, 0, 1), .25f, .75f);
    private static readonly ImpostorOptions Small = new() { Columns = 4, Rows = 2, Elevation = 1, Size = 32, Samples = 2 };

    // Two units wide, four high and one deep, standing on the origin.
    private static Mesh Box(PbrMaterial material) =>
        new([.. Geometry.Cube.Vertices.Select(v => v with { Position = new(v.Position.X * 2, v.Position.Y * 4 + 2, v.Position.Z), Color = Vector4.One })],
            Geometry.Cube.Indices) { Material = material };

    private static (byte R, byte G, byte B, byte A) Texel(Atlas atlas, int x, int y)
    {
        int at = 4 * (y * atlas.Width + x);
        return (atlas.Pixels[at], atlas.Pixels[at + 1], atlas.Pixels[at + 2], atlas.Pixels[at + 3]);
    }

    [Fact]
    public void ViewsHoldColorNormalDepthAndMaterial()
    {
        var impostor = Impostor.Bake([Box(Red)], Small);
        // The box is higher than wide, so a view is half as wide as high.
        Assert.Equal((16, 32), (impostor.TileWidth, impostor.TileHeight));
        Assert.Equal((64, 64), (impostor.Color.Width, impostor.Color.Height));
        Assert.Equal((32, 32), (impostor.Material.Width, impostor.Material.Height));
        // The middle of the first view looks at the front face: linear .5 is 188 in sRGB.
        Assert.Equal((188, 0, 0, 255), Texel(impostor.Color, 8, 16));
        var front = Texel(impostor.Surface, 8, 16);
        Assert.Equal((128, 128, 0), (front.R, front.G, front.A));
        float radius = MathF.Sqrt(1.25f) * 1.04f;
        Assert.InRange(front.B / 255f * 2 - 1, .5f / radius - .01f, .5f / radius + .01f);
        Assert.Equal((255, 191, 64, 255), Texel(impostor.Material, 4, 8));
        // A corner of the tile stays empty but carries the color for filtering.
        var empty = Texel(impostor.Color, 0, 0);
        Assert.Equal((188, 0), (empty.R, empty.A));
        // From the side the box looks half as wide.
        Assert.Equal(0, Texel(impostor.Color, 16 + 2, 16).A);
        Assert.Equal(255, Texel(impostor.Color, 2, 16).A);
    }

    [Fact]
    public void EqualInputsGiveEqualBytes()
    {
        Impostor a = Impostor.Bake([Box(Red)], Small), b = Impostor.Bake([Box(Red)], Small);
        Assert.Equal(a.Color.Prepared!.Fallback.Data, b.Color.Prepared!.Fallback.Data);
        Assert.Equal(a.Surface.Prepared!.Fallback.Data, b.Surface.Prepared!.Fallback.Data);
        Assert.Equal(a.Mesh.Vertices, b.Mesh.Vertices);
    }

    [Fact]
    public void ThinnessFollowsEachMeshAndShadeCanChangeIt()
    {
        Mesh leaf = Box(Red with { Translucency = new(.4f, .8f, .4f), TranslucencyDepth = 1 }), wood = Box(Red);
        for (int i = 0; i < wood.Vertices.Length; i++) wood.Vertices[i] = wood.Vertices[i] with { Position = wood.Vertices[i].Position + new Vector3(0, 0, 3) };
        var impostor = Impostor.Bake([leaf, wood], Small);
        Assert.Equal(new Vector3(.4f, .8f, .4f), impostor.Mesh.Material!.Value.Translucency);
        Assert.Equal(1, impostor.Mesh.Material!.Value.TranslucencyDepth);
        // The wood stands in front of the first view and behind the third.
        Assert.Equal(0, Texel(impostor.Surface, impostor.TileWidth / 2, impostor.TileHeight / 2).A);
        Assert.Equal(255, Texel(impostor.Surface, impostor.TileWidth * 5 / 2, impostor.TileHeight / 2).A);

        var shaded = Impostor.Bake([leaf], Small with
        {
            Shade = static (Mesh _, ref ImpostorSample s) => { s.BaseColor = Vector3.UnitZ; s.Occlusion = .2f; s.Covered = s.Position.Y < 3; }
        });
        Assert.Equal((0, 0, 255, 255), Texel(shaded.Color, 8, 16));
        Assert.Equal(51, Texel(shaded.Material, 4, 8).R);
        Assert.Equal(0, Texel(shaded.Color, 8, 4).A);
    }

    [Fact]
    public void ASeasonAddsTheViewsWithoutLeaves()
    {
        // A box of leaves around a post.
        Mesh leaf = Box(Red with { Translucency = new(.4f, .8f, .4f) }), wood = Box(new(new(0, .5f, 0, 1), 0, 1));
        for (int i = 0; i < wood.Vertices.Length; i++) wood.Vertices[i] = wood.Vertices[i] with { Position = wood.Vertices[i].Position * new Vector3(.5f, 1, .2f) };
        var plain = Impostor.Bake([leaf, wood], Small);
        var falls = Impostor.Bake([leaf, wood], Small with { Season = new(new(3, 1, 1)) });
        var stays = Impostor.Bake([leaf, wood], Small with { Season = new(new(3, 1, 1), Falls: false) });
        int x = falls.TileWidth / 2, y = falls.TileHeight / 2, bare = y + Small.Rows * falls.TileHeight;
        Assert.Equal((plain.Color.Width, 2 * plain.Color.Height), (falls.Color.Width, falls.Color.Height));
        Assert.Equal(plain.Color.Height, stays.Color.Height);
        Assert.Equal(Texel(plain.Color, x, y), Texel(falls.Color, x, y));
        Assert.Equal((0, 188, 0, 255), Texel(falls.Color, x, bare));
        // Beside the post, only leaves cover the view.
        Assert.Equal((255, 0), (Texel(falls.Color, 2, y).A, Texel(falls.Color, 2, bare).A));
        Assert.Equal((255, 0), (Texel(falls.Material, x / 2, y / 2).A, Texel(falls.Material, x / 2, bare / 2).A));
        Assert.Equal((1f, 0f), (falls.Uniforms.Tile.W, stays.Uniforms.Tile.W));
        // The front and the back of the box, where the post does not hide the back.
        Assert.InRange(falls.Uniforms.Season.W, 1.2f, 2.5f);
        Assert.Equal(new Vector4(3, 1, 1, 1), stays.Uniforms.Season);
        Assert.Equal(Vector4.Zero, plain.Uniforms.Season);
        Assert.Equal(plain.Shadow.Vertices, falls.Shadow.Vertices);
        Assert.Throws<ArgumentOutOfRangeException>(() => Impostor.Bake([leaf], Small with { Season = new(new(-1, 0, 0)) }));
        Assert.Throws<ArgumentOutOfRangeException>(() => Impostor.Bake([leaf], Small with { Columns = 4, Rows = 16, Size = 512, Season = new(Vector3.One) }));
    }

    [Fact]
    public void TheCardAndTheShadowStayInTheMesh()
    {
        var impostor = Impostor.Bake([Box(Red)], Small);
        foreach (var mesh in new[] { impostor.Mesh, impostor.Shadow })
            Assert.All(mesh.Vertices, v => Assert.True(v.Position.Y is >= -.001f and <= 4.001f && new Vector2(v.Position.X, v.Position.Z).Length() < 1.2f, $"{v.Position}"));
        Assert.Equal(12, impostor.Mesh.Indices.Length / 3);
        Assert.InRange(impostor.Shadow.Indices.Length / 3, 12, 120);
        // The hull is closed: every edge belongs to two triangles in opposite directions, apart from its tip.
        var edges = new HashSet<(uint, uint)>();
        var indices = impostor.Shadow.Indices;
        for (int i = 0; i < indices.Length; i++) Assert.True(edges.Add((indices[i], indices[i % 3 == 2 ? i - 2 : i + 1])));
        Assert.InRange(impostor.Error, .1f, .2f);
    }

    [Fact]
    public void InvalidBakesAndPassesFail()
    {
        Assert.Throws<ArgumentException>(() => Impostor.Bake([]));
        Assert.Throws<ArgumentException>(() => Impostor.Bake([new Mesh(Geometry.Cube.Vertices, Geometry.Cube.Indices)]));
        foreach (var bad in new[] { Small with { Size = 48 }, Small with { Columns = 3 }, Small with { Rows = 0 }, Small with { Elevation = 2 }, Small with { Sway = new(1, 0, 1) } })
            Assert.Throws<ArgumentOutOfRangeException>(() => Impostor.Bake([Box(Red)], bad));
        var impostor = Impostor.Bake([Box(Red)], Small);
        var scene = new Scene { Lighting = new Lighting() };
        scene.Batches.Add(new(impostor.Mesh, [new(Matrix4x4.Identity, Vector4.One)]) { Passes = RenderPass.Color });
        RenderGraph.ForScene(scene);
        scene.Batches[0] = scene.Batches[0] with { Passes = RenderPass.Both };
        Assert.Throws<ArgumentException>(() => RenderGraph.ForScene(scene));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void FoliageTellsACardWhenItsPlantDisappears(bool blend)
    {
        var terrain = new Terrain((_, _) => 0);
        terrain.Stream(default, 60);
        var impostor = Impostor.Bake([Box(Red)], Small);
        using var foliage = new TerrainFoliage(terrain, new FoliageLayer(new TerrainScatter(1, 8), new FoliageLevel(0, impostor.Mesh)) { Reach = 50, Dense = .5f, Blend = blend });
        var scene = new Scene { Lighting = new Lighting() };
        foliage.Append(scene);
        Assert.NotEmpty(scene.Batches);
        // A card that dissolves does not shrink as well.
        Assert.All(scene.Batches.SelectMany(b => b.Instances), i => Assert.InRange(i.Color.W, blend ? 1 : 25, blend ? 1 : 50));
        Assert.All(scene.Batches, b => Assert.All(MemoryMarshal.Cast<Vector4, float>(b.Resident!.Reaches)[..b.Instances.Length].ToArray(),
            r => Assert.InRange(r, 25, 50)));
    }
}
