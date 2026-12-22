using System.Numerics;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using Mantis.Core;
using Mantis.Rendering;
using Xunit;

namespace Mantis.Tests;

public class TerrainFoliageTests
{
    private static readonly TerrainNoise Hills = new(282, 0, new TerrainLayer(60, 5, 3));

    private static Terrain Load(float radius = 100)
    {
        var terrain = new Terrain(Hills.Height);
        terrain.Stream(default, radius);
        return terrain;
    }

    private static List<ScatterPoint> Collect(TerrainScatter scatter, Terrain terrain, IEnumerable<TerrainTile> tiles)
    {
        var points = new List<ScatterPoint>();
        foreach (var tile in tiles) scatter.Collect(terrain, tile, points);
        return points;
    }

    [Theory]
    [InlineData(1.7f)] // Cells that cross tile borders.
    [InlineData(4f)]
    [InlineData(50f)] // Cells larger than a tile.
    public void EachPlantBelongsToOneTileInAnyOrder(float spacing)
    {
        var scatter = new TerrainScatter(5, spacing, (p, slope) => slope < .5f ? .7f : 0) { MinScale = .5f, MaxScale = 2 };
        var terrain = Load();
        var tiles = Enumerable.Range(-3, 6).SelectMany(z => Enumerable.Range(-3, 6).Select(x => new TerrainTile(x, z))).ToArray();
        var points = Collect(scatter, terrain, tiles);
        Assert.True(points.Count > (spacing > 32 ? 3 : 100));
        Assert.Equal(points.Count, points.Select(p => p.Position).Distinct().Count());
        // Any rectangle, other orders and evicted ground give the same plants.
        var whole = new List<ScatterPoint>();
        scatter.Collect(terrain, new Vector2(-96), new Vector2(96), whole);
        Assert.Equal(points.ToHashSet(), whole.ToHashSet());
        Assert.Equal(points.ToHashSet(), Collect(scatter, new Terrain(Hills.Height), tiles.Reverse()).ToHashSet());
        Assert.All(points, p =>
        {
            Assert.Equal(terrain.Height(p.Position.X, p.Position.Z), p.Position.Y);
            Assert.InRange(p.Scale, .5f, 2);
            Assert.InRange(p.Turn, 0, 1);
            Assert.InRange(p.Rank, 0, 1);
            Assert.Equal(1, p.Normal.Length(), 4);
        });
    }

    [Fact]
    public void DensityExclusionAndSpacingHold()
    {
        var terrain = Load();
        var road = new TerrainPath([new(-90, 0, 5), new(90, 0, -5)], 4, 2);
        var half = new TerrainScatter(1, 2, (p, _) => road.Coverage(p.X, p.Z) > 0 ? 0 : .5f);
        var full = new TerrainScatter(1, 2) { Jitter = .5f };
        List<ScatterPoint> some = [], all = [];
        half.Collect(terrain, new Vector2(-80), new Vector2(80), some);
        full.Collect(terrain, new Vector2(-80), new Vector2(80), all);
        Assert.InRange(some.Count, 6400 * .47 * .9, 6400 * .5);
        Assert.All(some, p => Assert.False(road.Nearest(p.Position.X, p.Position.Z, out _, out _)));
        Assert.Equal(6400, all.Count);
        var cells = all.ToDictionary(p => ((int)MathF.Floor(p.Position.X / 2), (int)MathF.Floor(p.Position.Z / 2)));
        foreach (var ((x, z), p) in cells)
            if (cells.TryGetValue((x + 1, z), out var next))
                Assert.True(Vector2.Distance(new(p.Position.X, p.Position.Z), new(next.Position.X, next.Position.Z)) >= .999f);
        // Recorded on Linux x64. The other platforms in CI must produce the same bits.
        Assert.Equal("35261AE69B1A1BAF", Convert.ToHexString(SHA256.HashData(MemoryMarshal.AsBytes(CollectionsMarshal.AsSpan(some))))[..16]);
        Assert.NotEqual(some[0], CollectFirst(new TerrainScatter(2, 2)));

        ScatterPoint CollectFirst(TerrainScatter scatter)
        {
            var points = new List<ScatterPoint>();
            scatter.Collect(terrain, new Vector2(-80), new Vector2(80), points);
            return points[0];
        }
    }

    private static readonly Mesh Fine = new(Geometry.Cube.Vertices, Geometry.Cube.Indices) { Material = new PbrMaterial(Vector4.One, 0, 1) };
    private static readonly Mesh Coarse = new(Geometry.Cube.Vertices, Geometry.Cube.Indices[..18]) { Material = new PbrMaterial(Vector4.One, 0, 1) };

    private static Scene View(float x) => new() { Lighting = new(Matrix4x4.Identity, new(x, 5, 0, 0), new(0, 1, 0, 1), default, default) };

    private static HashSet<Vector3> Places(Scene scene, RenderPass pass) =>
        [.. scene.Batches.Where(b => b.Passes == pass).SelectMany(b => b.Instances).Select(i => i.Model.Translation)];

    [Fact]
    public void TilesComeGoAndFollowEdits()
    {
        var terrain = Load();
        var scatter = new TerrainScatter(3, 4, (_, slope) => slope < 1 ? 1 : 0);
        using var foliage = new TerrainFoliage(terrain, new FoliageLayer(scatter, new FoliageLevel(0, Fine), new FoliageLevel(.1f, Coarse))
            { Reach = 60, Shadow = Coarse, ShadowReach = 30 });
        Scene Draw(float x, int budget = int.MaxValue)
        {
            var scene = View(x);
            foliage.Append(scene, budget);
            return scene;
        }
        // A budget places the nearest tiles first.
        Draw(0, 1);
        Assert.Equal(64, foliage.Plants);
        var scene = Draw(0);
        var expected = Collect(scatter, terrain, terrain.Tiles).Select(p => p.Position).ToHashSet();
        var placed = Places(scene, RenderPass.Color);
        Assert.Subset(expected, placed);
        Assert.Equal(expected.Count(p => Vector3.Distance(p, new(0, 5, 0)) < 60), placed.Count(p => Vector3.Distance(p, new(0, 5, 0)) < 60));
        Assert.Equal(foliage.Plants, placed.Count);
        var casters = Places(scene, RenderPass.Shadow);
        Assert.Subset(placed, casters);
        Assert.InRange(casters.Count, 1, placed.Count - 1);

        // Nothing changes: the same buffers. Moving on: other tiles.
        Assert.All(scene.Batches.Zip(Draw(0).Batches), p => Assert.Same(p.First.Instances, p.Second.Instances));
        Assert.NotEqual(placed, Places(Draw(70), RenderPass.Color));
        // Tiles just outside the reach stay a little longer.
        Assert.Subset(Places(Draw(0), RenderPass.Color), placed);

        // Plants fall into a crater, and none grow on its steep wall, even without a budget.
        terrain.Deform(new(16, 16), 6, -12);
        placed = Places(Draw(0, 0), RenderPass.Color);
        Assert.Equal(Collect(scatter, terrain, [default]).Select(p => p.Position).ToHashSet(),
            placed.Where(p => p.X is >= 0 and < 32 && p.Z is >= 0 and < 32).ToHashSet());
        Assert.True(Collect(scatter, terrain, [default]).Count < 64);

        terrain.Stream(new(900, 0), 40);
        Assert.Equal(0, foliage.Plants);
        Assert.Empty(Draw(0).Batches);
        Assert.Equal(0, foliage.InstanceBytes);
    }

    [Fact]
    public void PlantsKeepTheirShapeAndDisappearByRank()
    {
        var shader = new SurfaceShader("plant", [], [], "@fragment fn main() {}", "void surface(inout Surface s, SurfaceInput i) {}");
        var shaded = new Mesh(Geometry.Cube.Vertices, Geometry.Cube.Indices) { Shading = shader.CreateMaterial(new PbrMaterial(Vector4.One, 0, 1)) };
        var terrain = Load();
        var scatter = new TerrainScatter(3, 1) { MinScale = .5f, MaxScale = 2 };
        using var foliage = new TerrainFoliage(terrain, new FoliageLayer(scatter, new FoliageLevel(0, shaded))
            { Reach = 50, Dense = .4f, Tilt = 1, Tint = p => new(p.Turn, 1, 0) });
        var scene = View(0);
        foliage.Append(scene);
        var points = Collect(scatter, terrain, terrain.Tiles).ToDictionary(p => p.Position);
        int count = 0;
        foreach (var instance in scene.Batches.SelectMany(b => b.Instances))
        {
            var point = points[instance.Model.Translation];
            Assert.Equal(point.Scale * point.Scale * point.Scale, instance.Model.GetDeterminant(), .001f);
            Assert.Equal(point.Scale, Vector3.Dot(Vector3.TransformNormal(Vector3.UnitY, instance.Model), point.Normal), .001f);
            Assert.Equal(new Vector4(point.Turn, 1, 0, 50 * (.4f + .6f * point.Rank)), instance.Color);
            count++;
        }
        Assert.Equal(foliage.Plants, count);
        Assert.Throws<ArgumentException>(() => new TerrainFoliage(terrain, new FoliageLayer(scatter)));
        Assert.Throws<ArgumentException>(() => new TerrainFoliage(terrain, new FoliageLayer(scatter, new FoliageLevel(1, Fine))));
        Assert.Throws<ArgumentException>(() => new TerrainFoliage(terrain, new FoliageLayer(scatter, new FoliageLevel(0, Fine)) { Dense = 2 }));
    }
}
