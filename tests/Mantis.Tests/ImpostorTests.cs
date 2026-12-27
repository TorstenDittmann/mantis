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

    // A flat crown on top of the box, twice as wide as it.
    private static Mesh Wide(PbrMaterial material) =>
        new([.. Geometry.Cube.Vertices.Select(v => v with { Position = new(v.Position.X * 4, v.Position.Y * .8f + 3.4f, v.Position.Z * 3), Color = Vector4.One })],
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
    public void AShareOfTheSnowFollowsTheMaterials()
    {
        var plain = Impostor.Bake([Box(Red)], Small);
        Assert.Equal(0, plain.Uniforms.Sway.W);
        var impostor = Impostor.Bake([Box(Red)], Small with { Shade = static (Mesh _, ref ImpostorSample s) => s.Snow = s.Position.Y > 2 ? .2f : 1 });
        Assert.Equal(2, impostor.Uniforms.Sway.W);
        Assert.Equal((32, 64), (impostor.Material.Width, impostor.Material.Height));
        for (int y = 0; y < 32; y++)
            for (int x = 0; x < 32; x++) Assert.Equal(Texel(plain.Material, x, y), Texel(impostor.Material, x, y));
        Assert.Equal((51, 255), (Texel(impostor.Material, 4, 32 + 4).R, Texel(impostor.Material, 4, 32 + 12).R));
        // Every level holds both parts.
        var (chain, before) = (impostor.Material.Prepared!.Fallback, plain.Material.Prepared!.Fallback);
        for (int level = 0; level < 3; level++)
        {
            int half = 4 * (32 >> level) * (32 >> level);
            Assert.Equal(before.Level(level).ToArray(), chain.Level(level)[..half].ToArray());
            Assert.Equal(51, chain.Level(level)[half + 4 * ((4 >> level) * (32 >> level) + (4 >> level))]);
        }
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void TheShareOfTheHighlightTravelsBesideTheSnowAndLeavesTheImagesAlone(bool snow)
    {
        var options = Small with { Shade = snow ? static (Mesh _, ref ImpostorSample s) => s.Snow = .2f : null };
        var plain = Impostor.Bake([Box(Red)], options);
        var dull = Impostor.Bake([Box(Red)], options with { Specular = .25f });
        // impostor.glsl takes 2 for a share of the snow and the rest for the highlight that is missing.
        Assert.Equal(snow ? 2 : 0, plain.Uniforms.Sway.W);
        Assert.Equal(snow ? 2.75f : .75f, dull.Uniforms.Sway.W);
        Assert.Equal(plain.Color.Prepared!.Fallback.Data, dull.Color.Prepared!.Fallback.Data);
        Assert.Equal(plain.Material.Prepared!.Fallback.Data, dull.Material.Prepared!.Fallback.Data);
        // So a stored file stays current.
        Assert.Equal(Impostor.InputHash(new("box", [Box(Red)], options)), Impostor.InputHash(new("box", [Box(Red)], options with { Specular = .25f })));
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
    public void TheDistantCardCoversTheFullOneWithAThirdOfTheTriangles()
    {
        // A stem under a wide crown, so that the strips differ much.
        foreach (var impostor in new[] { Impostor.Bake([Box(Red)], Small), Impostor.Bake([Box(Red), Wide(Red)], Small) })
        {
            Mesh full = impostor.Mesh, coarse = impostor.Distant;
            Assert.Same(coarse, impostor.Distant);
            Assert.Same(impostor, coarse.Impostor);
            Assert.Equal(4, coarse.Indices.Length / 3);
            Assert.Equal((full.Vertices.Min(v => v.Position.Y), full.Vertices.Max(v => v.Position.Y)), (coarse.Vertices.Min(v => v.Position.Y), coarse.Vertices.Max(v => v.Position.Y)));
            for (int row = 0; row <= 6; row++)
            {
                int k = Math.Min(row / 3, 1);
                float half = float.Lerp(coarse.Vertices[2 * k + 1].UV.X, coarse.Vertices[2 * k + 3].UV.X, row / 3f - k);
                Assert.InRange(half, full.Vertices[2 * row + 1].UV.X - .0001f, 1.0001f);
            }
        }
    }

    [Fact]
    public void InvalidBakesAndPassesFail()
    {
        Assert.Throws<ArgumentException>(() => Impostor.Bake([]));
        Assert.Throws<ArgumentException>(() => Impostor.Bake([new Mesh(Geometry.Cube.Vertices, Geometry.Cube.Indices)]));
        foreach (var bad in new[] { Small with { Size = 48 }, Small with { Columns = 3 }, Small with { Rows = 0 }, Small with { Elevation = 2 }, Small with { Sway = new(1, 0, 1) }, Small with { Gleam = -.1f }, Small with { Gleam = float.NaN }, Small with { Specular = 1.1f }, Small with { Specular = float.NaN } })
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

    private static MemoryStream Saved(ImpostorBake bake)
    {
        var file = new MemoryStream();
        Impostor.Bake(bake).Save(file, bake);
        file.Position = 0;
        return file;
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void AStoredImpostorIsTheOneThatWasDrawn(bool season)
    {
        var bake = new ImpostorBake("box", [Box(Red with { Translucency = new(.1f, .2f, .3f), TranslucencyDepth = 2 })], Small with
        {
            // Leaves fall from the upper half.
            Sway = new(.5f, 4, 1), Season = season ? new(new(2, 1, .5f)) : null, Shade = static (Mesh _, ref ImpostorSample s) => s.Leaf = s.Position.Y > 2
        });
        var drawn = Impostor.Bake(bake);
        var file = Saved(bake);
        Assert.Equal(Impostor.InputHash(bake), Impostor.StoredHash(file));
        file.Position = 0;
        var read = Impostor.Load(file, bake)!;
        Assert.Equal(drawn.Uniforms, read.Uniforms);
        Assert.Equal(drawn.Error, read.Error);
        foreach (var (a, b) in new[] { (drawn.Color, read.Color), (drawn.Surface, read.Surface), (drawn.Material, read.Material) })
        {
            Assert.Equal((a.Width, a.Height, a.Prepared!.Role), (b.Width, b.Height, b.Prepared!.Role));
            Assert.Equal(a.Prepared!.Fallback.Data, b.Prepared!.Fallback.Data);
        }
        foreach (var (a, b) in new[] { (drawn.Mesh, read.Mesh), (drawn.Shadow, read.Shadow) })
        {
            Assert.Equal(a.Vertices, b.Vertices);
            Assert.Equal(a.Indices, b.Indices);
            Assert.Equal(a.Material, b.Material);
        }
        Assert.Same(read, read.Mesh.Impostor);
    }

    [Fact]
    public void AStoredImpostorOfOtherOptionsOrShapesIsNotUsed()
    {
        var bake = new ImpostorBake("box", [Box(Red)], Small);
        byte[] file = Saved(bake).ToArray();
        Impostor? Load(ImpostorBake other) => Impostor.Load(new MemoryStream(file), other);
        Assert.NotNull(Load(bake));
        Assert.Null(Load(new("box", bake.Meshes, Small with { Rows = 1 })));
        Assert.Null(Load(new("box", bake.Meshes, Small with { Sway = new(.5f, 4, 1) })));
        Assert.Null(Load(new("box", bake.Meshes, Small with { Gleam = .3f })));
        Assert.Null(Load(new("box", bake.Meshes, Small with { Season = new(Vector3.One) })));
        Assert.Null(Load(new("box", [.. bake.Meshes, Box(Red)], Small)));
        // Another machine can round differently, but a taller box is another box.
        Mesh Taller(float by) => new([.. bake.Meshes[0].Vertices.Select(v => v with { Position = v.Position * new Vector3(1, by, 1) })], bake.Meshes[0].Indices) { Material = Red };
        Assert.NotNull(Load(new("box", [Taller(1.000001f)], Small)));
        Assert.Null(Load(new("box", [Taller(1.1f)], Small)));

        file[^40] ^= 1;
        Assert.Throws<InvalidDataException>(() => Load(bake));
        Assert.Throws<InvalidDataException>(() => Impostor.StoredHash(new MemoryStream(file)));
        Assert.Throws<ArgumentException>(() => new ImpostorBake("../box", bake.Meshes));
    }

    [Fact]
    public void TheInputHashFollowsEverythingThatIsDrawn()
    {
        SurfaceMaps Maps(byte red) => new(new TextureMap(new Atlas(1, 1, [red, 0, 0, 255])));
        Mesh Mapped(byte red) => new(Geometry.Cube.Vertices, Geometry.Cube.Indices) { Material = Red, Maps = Maps(red) };
        string Hash(Mesh mesh, ImpostorOptions? options = null) => Impostor.InputHash(new("box", [mesh], options ?? Small));
        Assert.Equal(Hash(Mapped(9)), Hash(Mapped(9)));
        string[] hashes =
        [
            Hash(Box(Red)), Hash(Box(Red with { Roughness = .5f })), Hash(Mapped(9)), Hash(Mapped(10)), Hash(Box(Red), Small with { Samples = 1 }),
            Hash(Box(Red), Small with { Shade = static (Mesh _, ref ImpostorSample s) => s.Occlusion = .5f }),
            Hash(Box(Red), Small with { Shade = static (Mesh _, ref ImpostorSample s) => s.Occlusion = .4f }),
            Hash(Box(Red), Small with { Shade = static (Mesh _, ref ImpostorSample s) => s.Leaf = true }),
            Hash(Box(Red), Small with { Shade = static (Mesh _, ref ImpostorSample s) => s.Snow = .5f }),
            Hash(Box(Red), Small with { Season = new(Vector3.One) }),
        ];
        Assert.Equal(hashes.Length, hashes.Distinct().Count());
    }
}
