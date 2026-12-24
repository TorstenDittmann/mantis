using System.Numerics;
using Mantis.Core;
using Mantis.Rendering;
using Xunit;

namespace Mantis.Tests;

// Drawing loose ground: which tiles it replaces, how fine, and that near and far squares meet the terrain.
public class LooseGeometryTests
{
    private static readonly TerrainNoise Dunes = new(12, 3, new TerrainLayer(60, 4, 2));

    private static Scene Look(Vector3 eye, Vector3 at) => new()
    {
        LodPixelError = 2,
        ViewProjection = Matrix4x4.CreateLookAt(eye, at, Vector3.UnitZ) * Matrix4x4.CreatePerspectiveFieldOfView(1, 1, .1f, 5000)
    };

    [Fact]
    public void OnlyTouchedTilesAreReplacedAndOnlyWhereRutsShow()
    {
        var terrain = new Terrain(Dunes.Height);
        terrain.Stream(default, 100);
        var loose = new LooseGround(terrain, new LooseMaterial("sand"), (_, _) => 1);
        using var tiles = new TerrainGeometry(terrain, (_, _) => Vector4.One);
        using var geometry = new LooseGeometry(loose, tiles);
        geometry.AppendVisible(Look(new(16, 30, 16), new(16, 0, 16)), 800, 800);
        Assert.Equal(0, geometry.Squares);

        loose.Dig(new(16, 16), 1, .5f);
        while (loose.Settling) loose.Step();
        geometry.AppendVisible(Look(new(16, 30, 16), new(16, 0, 16)), 800, 800);
        int near = geometry.Squares;
        geometry.AppendVisible(Look(new(16, 150, 16), new(16, 0, 16)), 800, 800);
        int far = geometry.Squares;
        geometry.AppendVisible(Look(new(16, 4000, 16), new(16, 0, 16)), 800, 800);
        Assert.True(near > far && far > 0 && geometry.Squares == 0, $"{near} squares near, {far} far, {geometry.Squares} from the sky");
    }

    [Fact]
    public void AnEdgeBesideTheTerrainHasExactlyItsVertices()
    {
        var terrain = new Terrain(Dunes.Height);
        terrain.Stream(default, 100);
        var loose = new LooseGround(terrain, new LooseMaterial("mud") { Cohesion = 1 }, (_, _) => 1);
        using var tiles = new TerrainGeometry(terrain, (_, _) => Vector4.One);
        using var geometry = new LooseGeometry(loose, tiles) { Sharpness = 50 };
        // The rut ends 1 unit before the border, so the tile beyond it is drawn as terrain.
        loose.Dig(new(30, 16), 1, .5f);
        while (loose.Settling) loose.Step();
        var scene = Look(new(30, 12, 16), new(30, 0, 16));
        geometry.AppendVisible(scene, 800, 800);
        Assert.True(geometry.Squares > 0);
        int edges = 0;
        foreach (var batch in scene.Batches.TakeLast(geometry.Squares))
            foreach (var vertex in batch.Mesh.Vertices.Take(33 * 33))
            {
                if (vertex.Position.X != 32) continue;
                edges++;
                float z = vertex.Position.Z;
                Assert.Equal(MathF.Round(z), z);
                Assert.Equal(terrain.Sample(32, (int)z), vertex.Position.Y);
            }
        Assert.True(edges > 30);
        // The triangles between those vertices are folded flat for as long as the tile beyond is a coarse one. That is no mistake.
        Assert.DoesNotContain(GeometryAudit.Inspect(scene, 800, 800).Issues, i => i.Code == "degenerateTriangle");
    }

    [Fact]
    public void TheTintSeesWhatLiesThere()
    {
        var terrain = new Terrain((_, _) => 0);
        terrain.Stream(default, 40);
        var loose = new LooseGround(terrain, new LooseMaterial("snow") { Cohesion = 1, Packing = .5f }, (_, _) => 1);
        using var tiles = new TerrainGeometry(terrain, (_, _) => new(.5f, .5f, .5f, 1));
        using var geometry = new LooseGeometry(loose, tiles, (color, spot) => color with { X = spot.Pressed });
        loose.Press(new(8, 0, 8), new(8, 0, 8.2f), .3f, 20_000);
        while (loose.Settling) loose.Step();
        var scene = Look(new(8, 10, 8), new(8, 0, 8));
        geometry.AppendVisible(scene, 800, 800);
        float deepest = scene.Batches.TakeLast(geometry.Squares).SelectMany(b => b.Mesh.Vertices.Take(33 * 33)).Max(v => v.Color.X);
        Assert.True(deepest > .02f, $"{deepest}");
        Assert.Equal(loose.At(8, 8.1f).Pressed, deepest, .02f);
    }

    [Fact]
    public void RenewingPartOfASquareGivesWhatReadingAllOfItGives()
    {
        var terrain = new Terrain(Dunes.Height);
        terrain.Stream(default, 100);
        var loose = new LooseGround(terrain, new LooseMaterial("mud") { Flow = .3f }, (_, _) => 1);
        using var tiles = new TerrainGeometry(terrain, (_, _) => Vector4.One);
        Vector4 Tint(Vector4 color, LooseSpot spot) => new(spot.Pressed, spot.Loosened, spot.Rise, 1);
        using var kept = new LooseGeometry(loose, tiles, Tint);
        loose.Dig(new(31, 15), 1, .4f);
        for (int tick = 0; tick < 90; tick++)
        {
            // A wheel goes across the borders of squares and of a tile, and what it leaves flows on behind it.
            var wheel = new Vector3(24 + tick * .15f, terrain.Height(24 + tick * .15f, 15.7f), 15.7f);
            loose.Press(wheel, wheel + new Vector3(.15f, 0, 0), .3f, 9_000);
            loose.Step();
            // From high above in some of the pictures, so that coarse grids are kept as well.
            float height = (tick / 10 % 3) switch { 0 => 6, 1 => 30, _ => 90 };
            var one = Look(new(31, height, 15), new(31, 0, 15));
            kept.AppendVisible(one, 800, 800);
            if (tick % 3 != 0) continue;
            using var fresh = new LooseGeometry(loose, tiles, Tint);
            var two = Look(new(31, height, 15), new(31, 0, 15));
            fresh.AppendVisible(two, 800, 800);
            Assert.True(kept.Squares > 0);
            Assert.Equal(fresh.Squares, kept.Squares);
            var grids = one.Batches.TakeLast(kept.Squares).ToDictionary(Key, b => b.Mesh.Vertices);
            foreach (var batch in two.Batches.TakeLast(fresh.Squares)) Assert.Equal(batch.Mesh.Vertices, grids[Key(batch)]);
        }

        static (Matrix4x4, float, float, float) Key(Batch batch) =>
            (batch.Instances[0].Model, batch.Mesh.Vertices[0].Position.X, batch.Mesh.Vertices[0].Position.Z, batch.Mesh.Vertices[1].Position.X);
    }
}
