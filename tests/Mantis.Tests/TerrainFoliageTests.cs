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

    [Fact]
    public void ACopyOfTheSamplesGivesTheSamePlants()
    {
        var terrain = new Terrain(Hills.Height, .5f);
        terrain.Load(new(-2, 1));
        terrain.Deform(new(-20, 20), 6, -4);
        var scatter = new TerrainScatter(5, .7f, (p, slope) => slope < .5f ? .7f : 0) { MinScale = .5f, MaxScale = 2 };
        List<ScatterPoint> copy = [], ground = [];
        scatter.Collect(terrain.Samples(new(-2, 1)).ToArray(), new(-2, 1), .5f, copy);
        // This path reads the terrain itself.
        scatter.Collect(terrain, new Vector2(-32, 16), new Vector2(-16, 32), ground);
        Assert.True(copy.Count > 100);
        Assert.Equal(ground, copy);
        Assert.Throws<ArgumentException>(() => scatter.Collect(new float[32 * 32], default, 1, copy));
        Assert.Throws<OperationCanceledException>(() => scatter.Collect(new float[35 * 35], default, 1, copy, new(true)));
    }

    private static Scene View(float x, DetailStream details)
    {
        var scene = View(x);
        scene.Details = details;
        return scene;
    }

    private static readonly FoliageLevel[] Levels = [new(0, Fine), new(.1f, Coarse)];

    [Fact]
    public void WorkersPlaceTheSamePlantsWithoutHoldingUpAFrame()
    {
        var terrain = Load(150);
        using var gate = new ManualResetEventSlim();
        int calls = 0;
        // Nothing gets done before the gate opens.
        var held = new TerrainScatter(3, 4, (_, _) => { Interlocked.Increment(ref calls); gate.Wait(); return 1; });
        var free = new TerrainScatter(3, 4);
        using var foliage = new TerrainFoliage(terrain, new FoliageLayer(held, Levels) { Reach = 60 }) { Background = true };
        using var direct = new TerrainFoliage(terrain, new FoliageLayer(free, Levels) { Reach = 60 });
        var details = new DetailStream { Loads = 2, Ahead = 10 };
        var scene = View(0, details);
        foliage.Append(scene);
        Assert.Empty(scene.Batches);
        int all = foliage.Waiting;
        Assert.True(all > 8);
        foliage.Append(View(0, details));
        Assert.Equal(all, foliage.Waiting);
        Assert.InRange(calls, 0, 2);

        gate.Set();
        var clock = System.Diagnostics.Stopwatch.StartNew();
        while (foliage.Waiting > 0)
        {
            Assert.True(clock.Elapsed < TimeSpan.FromSeconds(30));
            foliage.Append(View(0, details));
            Thread.Sleep(1);
        }
        Scene expected = View(0);
        scene = View(0, details);
        direct.Append(expected);
        foliage.Append(scene);
        var near = Places(expected, RenderPass.Color);
        Assert.Subset(Places(scene, RenderPass.Color), near);
        // Tiles that are about to come into reach follow without a gap.
        while (foliage.Plants == direct.Plants && clock.Elapsed < TimeSpan.FromSeconds(30))
        {
            foliage.Append(View(0, details));
            Thread.Sleep(1);
        }
        Assert.True(foliage.Plants > direct.Plants);
    }

    [Fact]
    public void AFrameThatWaitsHasAllItsPlants()
    {
        var terrain = Load(150);
        var layer = new FoliageLayer(new TerrainScatter(3, 4, (_, slope) => slope < 1 ? 1 : 0), Levels) { Reach = 60, Shadow = Coarse, ShadowReach = 30 };
        using var foliage = new TerrainFoliage(terrain, layer) { Background = true };
        using var direct = new TerrainFoliage(terrain, layer);
        var details = new DetailStream { Ahead = 0 };
        foreach (float x in new[] { 0f, 25, 80, 5 })
        {
            // Some tiles are on their way when the waiting frame comes.
            details.Wait = false;
            foliage.Append(View(x, details));
            details.Wait = true;
            Scene scene = View(x, details), expected = View(x);
            foliage.Append(scene, 0);
            direct.Append(expected);
            Assert.Equal(0, foliage.Waiting);
            foreach (var pass in new[] { RenderPass.Color, RenderPass.Shadow })
                Assert.Equal(Near(expected, pass), Near(scene, pass));

            HashSet<Vector3> Near(Scene s, RenderPass pass) => [.. Places(s, pass).Where(p => Vector3.Distance(p, new(x, 5, 0)) < (pass == RenderPass.Color ? 60 : 30))];
        }
    }

    [Fact]
    public void JobsForOldGroundAreDropped()
    {
        var terrain = Load();
        using var gate = new ManualResetEventSlim();
        int main = Environment.CurrentManagedThreadId;
        var scatter = new TerrainScatter(3, 4, (_, _) => { if (Environment.CurrentManagedThreadId != main) gate.Wait(); return 1; });
        using var foliage = new TerrainFoliage(terrain, new FoliageLayer(scatter, Levels) { Reach = 60 }) { Background = true };
        var details = new DetailStream { Loads = 16 };
        foliage.Append(View(0, details));
        int waiting = foliage.Waiting;
        // The edited tile does not wait for a worker.
        terrain.Deform(new(16, 16), 6, -12);
        var scene = View(0, details);
        foliage.Append(scene);
        Assert.Equal(waiting - 1, foliage.Waiting);
        Assert.Equal(Collect(scatter, terrain, [default]).Select(p => p.Position).ToHashSet(), Places(scene, RenderPass.Color));
        // Tiles that left take their jobs with them.
        terrain.Stream(new(900, 0), 40);
        gate.Set();
        details.Wait = true;
        foliage.Append(View(0, details));
        Assert.Equal((0, 0), (foliage.Plants, foliage.Waiting));
        terrain.Stream(default, 100);
        foliage.Append(View(0, details));
        Assert.All(Places(View2(), RenderPass.Color), p => Assert.Equal(terrain.Height(p.X, p.Z), p.Y));

        Scene View2()
        {
            var next = View(0, details);
            foliage.Append(next);
            return next;
        }
    }

    [Fact]
    public void AFailingDensityReachesTheCaller()
    {
        using var foliage = new TerrainFoliage(Load(), new FoliageLayer(new TerrainScatter(3, 4, (_, _) => throw new InvalidDataException("moss")), Levels)) { Background = true };
        var details = new DetailStream();
        var clock = System.Diagnostics.Stopwatch.StartNew();
        Assert.Equal("moss", Assert.Throws<InvalidDataException>(() =>
        {
            while (clock.Elapsed < TimeSpan.FromSeconds(30)) foliage.Append(View(0, details));
        }).Message);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void PlantsStayWithinTheirMemory(bool background)
    {
        var terrain = Load(200);
        var scatter = new TerrainScatter(3, 4);
        FoliageLayer[] layers = [new(scatter, Levels) { Reach = 60 }, new(new TerrainScatter(4, 8), Levels) { Reach = 150 }];
        using var foliage = new TerrainFoliage(terrain, layers) { Background = background, MaxInstanceBytes = 200_000 };
        var details = background ? new DetailStream { Wait = true } : null;
        HashSet<Vector3> Draw(float x)
        {
            var scene = View(x);
            scene.Details = details;
            foliage.Append(scene);
            Assert.InRange(foliage.InstanceBytes, 150_000, 200_000);
            Assert.Equal(0, foliage.Waiting);
            return Places(scene, RenderPass.Color);
        }
        var first = Draw(0);
        Assert.Contains(first, p => p.Length() < 10);
        Assert.DoesNotContain(first, p => p.Length() > 140);
        // Nothing alternates while the camera holds still, and a waiting frame does not depend on earlier ones.
        Assert.Equal(first, Draw(0));
        Draw(90);
        if (background) Assert.Equal(first, Draw(0));
        foliage.MaxInstanceBytes = long.MaxValue;
        foliage.Append(View(0));
        Assert.True(foliage.InstanceBytes > 200_000);
        foliage.MaxInstanceBytes = 0;
        foliage.Append(View(0));
        Assert.Equal(0, foliage.Plants);
    }
}
