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

    [Fact]
    public void PlantsThatSwayAreStillTestedOneByOne()
    {
        var mesh = new Mesh([new(default, Vector3.UnitY, Vector4.One, default), new(Vector3.UnitX, Vector3.UnitY, Vector4.One, default), new(Vector3.UnitY, Vector3.UnitY, Vector4.One, default)], [0, 1, 2]);
        using var foliage = new TerrainFoliage(Load(), new FoliageLayer(new TerrainScatter(5, 3), new FoliageLevel(0, mesh)) { Sway = .7f, Layers = 4 });
        var scene = new Scene { Lighting = new Lighting() };
        foliage.Append(scene);
        Assert.NotEmpty(scene.Batches);
        Assert.All(scene.Batches, batch => Assert.True(batch is { Layers: 4, Resident: { Refine: true, Slack: .7f } }));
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
        Assert.Equal("35261AE69B1A1BAF", Convert.ToHexString(SHA256.HashData(MemoryMarshal.AsBytes(Numbers(some).AsSpan())))[..16]);
        Assert.NotEqual(some[0], CollectFirst(new TerrainScatter(2, 2)));

        static float[] Numbers(List<ScatterPoint> points) => [.. points.SelectMany(p => new[]
            { p.Position.X, p.Position.Y, p.Position.Z, p.Normal.X, p.Normal.Y, p.Normal.Z, p.Turn, p.Scale, p.Rank })];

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
    public void ACutTakesTheNearestTilesFromEveryProcessor()
    {
        // The workers have begun with the tiles around one place when the camera is suddenly at another one that shares some.
        List<Vector3> Draw(bool background)
        {
            using var foliage = new TerrainFoliage(Load(200), new FoliageLayer(new TerrainScatter(5, 3), Levels) { Reach = 80 }) { Background = background };
            if (background) foliage.Append(View(0, new DetailStream { Loads = 2 }), 1);
            var scene = View(100);
            foliage.Append(scene, 12);
            return [.. scene.Batches.SelectMany(b => b.Instances).Select(i => i.Model.Translation).Where(p => MathF.Abs(p.X - 100) < 32 && MathF.Abs(p.Z) < 32).Distinct().OrderBy(p => (p.X, p.Z))];
        }
        var plain = Draw(false);
        Assert.NotEmpty(plain);
        Assert.Equal(plain, Draw(true));
    }

    [Fact]
    public void FinishedTilesOfALayerComeTogether()
    {
        var terrain = Load(150);
        FoliageLayer Layer(ulong seed) => new(new TerrainScatter(seed, 4), Levels) { Reach = 60 };
        using var foliage = new TerrainFoliage(terrain, Layer(3), Layer(4)) { Background = true };
        var details = new DetailStream { Loads = 16, Ahead = 0 };
        foliage.Append(View(0, details), 0);
        int all = foliage.Waiting, left = all, most = 0;
        // Let the workers get ahead of the calls that take over their tiles. A busy machine may need more than one try.
        var clock = System.Diagnostics.Stopwatch.StartNew();
        while (left > 0 && clock.Elapsed < TimeSpan.FromSeconds(60))
        {
            for (int i = 0; i < 10; i++)
            {
                foliage.Append(View(0, details), 0);
                Assert.Equal(left, foliage.Waiting);
                Thread.Sleep(2);
            }
            foliage.Append(View(0, details), 1);
            most = Math.Max(most, left - foliage.Waiting);
            left = foliage.Waiting;
        }
        Assert.Equal(0, left);
        Assert.InRange(most, 2, 8);
        // Those that leave go together too: not at the first step out of their reach, but soon.
        details.Wait = true;
        foliage.Append(View(0, details));
        int steps = 0, changes = 0, plants = foliage.Plants;
        for (float x = 0; x <= 64; x += .5f, steps++)
        {
            foliage.Append(View(x, details));
            if (foliage.Plants != plants) changes++;
            plants = foliage.Plants;
        }
        Assert.InRange(changes, 1, steps / 3);
        using var direct = new TerrainFoliage(terrain, Layer(3), Layer(4));
        direct.Append(View(64));
        Assert.InRange(foliage.Plants, direct.Plants, direct.Plants * 3);
    }

    [Fact]
    public void WaitingForNewTilesPreservesOrderAndPropagatesErrors()
    {
        var terrain = Load();
        var layer = new FoliageLayer(new TerrainScatter(3, 1.5f), Levels) { Reach = 60, Shadow = Coarse };
        using var direct = new TerrainFoliage(terrain, layer);
        using var workers = new TerrainFoliage(terrain, layer) { Background = true };
        var details = new DetailStream { Wait = true, Loads = 3, Ahead = 0 };
        foreach (float x in new[] { 0f, 70, -40 })
        {
            Scene expected = View(x), actual = View(x, details);
            direct.Append(expected);
            workers.Append(actual, 0);
            Assert.Equal(0, workers.Waiting);
            Assert.Equal(expected.Batches.Count, actual.Batches.Count);
            foreach (var (a, b) in expected.Batches.Zip(actual.Batches))
            {
                Assert.Same(a.Mesh, b.Mesh);
                Assert.Equal(a.Instances, b.Instances);
                Assert.Equal(a.Resident!.Reaches, b.Resident!.Reaches);
            }
        }

        // On level ground four tiles tie for nearest. Their order is Z then X.
        var flat = new Terrain((_, _) => 0);
        flat.Stream(default, 60);
        var brokenLayer = new FoliageLayer(new TerrainScatter(3, 4), Levels)
        {
            Tint = p => p.Position.Z >= 0 ? throw new InvalidDataException("south") :
                p.Position.X >= 0 ? throw new InvalidDataException("east") : Vector3.One,
        };
        using var broken = new TerrainFoliage(flat, brokenLayer) { Background = true };
        Assert.Equal("east", Assert.Throws<InvalidDataException>(() => broken.Append(View(0, details))).Message);
        Assert.Equal(64, broken.Plants);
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

    [Fact]
    public void ARefusedTileReservesItsCostOnlyOnceDuringPartialLoads()
    {
        var terrain = new Terrain(static (_, _) => 0);
        for (int x = 0; x < 6; x++) terrain.Load(new(x, 0));
        // The third tile costs twice as much as its neighbors.
        var plants = new PlacedPlants([new(16, 16), new(48, 16), new(72, 16), new(88, 16), new(112, 16), new(144, 16), new(176, 16)]);
        using var foliage = new TerrainFoliage(terrain, new FoliageLayer(plants, new FoliageLevel(0, Fine)) { Reach = 200 });
        const int bytes = 84; // One transform, tint and reach.

        void Draw(float eye, int loads, int waiting, params float[] expected)
        {
            var scene = View(eye);
            foliage.Append(scene, loads);
            Assert.Equal(waiting, foliage.Waiting);
            Assert.Equal(expected.Length * (long)bytes, foliage.InstanceBytes);
            Assert.Equal(expected, Places(scene, RenderPass.Color).Select(p => p.X).Order().ToArray());
        }

        // Discover the cost of the third tile. No cheaper tile beyond it may take its place.
        foliage.MaxInstanceBytes = 3 * bytes;
        Draw(16, 1, 5, 16);
        Draw(16, 2, 0, 16, 48);
        Draw(16, 6, 0, 16, 48);

        // Exactly enough for the remembered tile. The next three still have unknown costs.
        foliage.MaxInstanceBytes = 4 * bytes;
        Draw(16, 1, 3, 16, 48, 72, 88);
        Draw(16, 1, 0, 16, 48, 72, 88);

        // Moving across the row evicts old residents while some nearer tiles still await placement.
        foliage.MaxInstanceBytes = 2 * bytes;
        Draw(176, 1, 2, 176);
        Draw(176, 1, 0, 144, 176);
        Draw(16, 6, 0, 16, 48);
    }

    [Fact]
    public void AWorkerFinishingOutOfOrderLeavesTheNearestTileInTheQueue()
    {
        var terrain = new Terrain(static (_, _) => 0);
        for (int x = 0; x < 3; x++) terrain.Load(new(x, 0));
        using var gate = new ManualResetEventSlim();
        var scatter = new TerrainScatter(1, 32, (p, _) =>
        {
            if (p.X < 32) gate.Wait();
            return 1;
        }) { Jitter = 0 };
        using var foliage = new TerrainFoliage(terrain, new FoliageLayer(scatter, new FoliageLevel(0, Fine)))
            { Background = true, MaxInstanceBytes = 84 };
        var details = new DetailStream { Loads = 3 };
        var scene = View(16, details);
        try
        {
            // Only the two farther workers can finish. Of those, just the nearer one fits.
            foliage.Append(scene);
            var clock = System.Diagnostics.Stopwatch.StartNew();
            while (foliage.Waiting != 1)
            {
                Assert.True(clock.Elapsed < TimeSpan.FromSeconds(30));
                Thread.Sleep(1);
                scene = View(16, details);
                foliage.Append(scene);
            }
            Assert.Equal(new Vector3(48, 0, 16), Assert.Single(Places(scene, RenderPass.Color)));
        }
        finally { gate.Set(); }

        details.Wait = true;
        scene = View(16, details);
        foliage.Append(scene);
        Assert.Equal(0, foliage.Waiting);
        Assert.Equal(new Vector3(16, 0, 16), Assert.Single(Places(scene, RenderPass.Color)));
    }

    private static PlacedPlant[] Bushes(int count)
    {
        var random = new Random(5);
        return [.. Enumerable.Range(0, count).Select(i => new PlacedPlant(random.NextSingle() * 160 - 80, random.NextSingle() * 160 - 80)
        {
            Turn = random.NextSingle(), Scale = .5f + random.NextSingle(), Stretch = .5f + random.NextSingle(),
            Tint = new(random.NextSingle(), 1, 0), Value = i % 7 - 3, Height = i % 5 == 0 ? 20 : null
        })];
    }

    [Fact]
    public void PlacedPlantsStandWhereTheMapPutsThem()
    {
        var terrain = Load();
        var bushes = Bushes(500);
        // Two at one place, right on the border of two tiles.
        bushes[1] = bushes[2] = new(32, 0) { Value = 9 };
        var placed = new PlacedPlants(bushes);
        var points = new List<ScatterPoint>();
        foreach (var tile in terrain.Tiles) placed.Collect(terrain, tile, points);
        Assert.Equal((500, 500), (placed.Count, points.Count));
        var expected = bushes.Select(b => (b.X, b.Height ?? terrain.Height(b.X, b.Z), b.Z, b.Turn, b.Scale, b.Stretch, b.Tint, b.Value)).ToHashSet();
        Assert.Equal(expected, points.Select(p => (p.Position.X, p.Position.Y, p.Position.Z, p.Turn, p.Scale, p.Stretch, p.Tint, p.Value)).ToHashSet());
        Assert.InRange(points.Average(p => p.Rank), .45, .55);
        List<ScatterPoint> whole = [], copy = [], one = [];
        placed.Collect(terrain, new Vector2(-1e6f), new Vector2(1e6f), whole);
        Assert.Equal(points.ToHashSet(), whole.ToHashSet());
        placed.Collect(terrain.Samples(new(-1, 0)).ToArray(), new(-1, 0), 1, copy);
        placed.Collect(terrain, new TerrainTile(-1, 0), one);
        Assert.Equal(one, copy);
        foreach (var wrong in new PlacedPlant[] { new(float.NaN, 0), new(1e9f, 0), new(0, 0) { Scale = 0 }, new(0, 0) { Stretch = -1 }, new(0, 0) { Rank = 2 },
            new(0, 0) { Height = float.PositiveInfinity }, new(0, 0) { Value = float.NaN }, new(0, 0) { Depth = 0 }, new(0, 0) { Rotation = default(Quaternion) } })
            Assert.Throws<ArgumentException>(() => new PlacedPlants([wrong]));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void PlacedPlantsAreDrawnWithTheirOwnShapeAndValue(bool background)
    {
        var terrain = Load();
        var bushes = Bushes(400);
        using var foliage = new TerrainFoliage(terrain, new FoliageLayer(new PlacedPlants(bushes), Levels) { Reach = 200, Shadow = Coarse, ShadowReach = 200 }) { Background = background };
        var details = background ? new DetailStream { Wait = true } : null;
        var scene = View(0);
        scene.Details = details;
        foliage.Append(scene);
        var byPlace = bushes.ToDictionary(b => (b.X, b.Z));
        foreach (var pass in new[] { RenderPass.Color, RenderPass.Shadow })
        {
            var drawn = scene.Batches.Where(b => b.Passes == pass && (pass == RenderPass.Shadow || b.Mesh == Fine)).SelectMany(b => b.Instances).ToArray();
            Assert.Equal(400, drawn.Length);
            foreach (var plant in drawn)
            {
                var (m, b) = (plant.Model, byPlace[(plant.Model.M41, plant.Model.M43)]);
                Assert.Equal(b.Value, m.M44);
                Assert.Equal(b.Scale, new Vector3(m.M11, m.M12, m.M13).Length(), 4);
                Assert.Equal(b.Scale * b.Stretch, new Vector3(m.M21, m.M22, m.M23).Length(), 4);
                Assert.Equal(b.Tint, plant.Color.AsVector3());
            }
        }
        // The free number leaves the audit and picking alone.
        scene.ViewProjection = Matrix4x4.CreateLookAt(new(0, 60, 60), default, Vector3.UnitY) * Matrix4x4.CreatePerspectiveFieldOfView(1, 1, .1f, 400);
        var ordinary = new Scene { Lighting = scene.Lighting, ViewProjection = scene.ViewProjection };
        var plain = scene.Batches.Where(b => b.Passes == RenderPass.Color && b.Mesh == Fine).SelectMany(b => b.Instances)
            .Select(i => { var m = i.Model; m.M44 = 1; return i with { Model = m }; }).ToArray();
        ordinary.Batches.Add(new(Fine, plain));
        Assert.DoesNotContain(GeometryAudit.Inspect(scene, 128, 128).Issues, i => i.Code == "invalidTransform");
        scene.LodPixelError = 0;
        int hits = 0;
        for (int y = 4; y < 128; y += 9)
            for (int x = 4; x < 128; x += 9)
            {
                var a = ScenePicker.Pick(scene, 128, 128, x, y);
                var b = ScenePicker.Pick(ordinary, 128, 128, x, y);
                Assert.Equal(b.Point?.Position, a.Point?.Position);
                if (a.Hit != null) hits++;
            }
        Assert.True(hits > 3);
        // Dug-up ground takes the plants with it, except those with a height of their own.
        terrain.Deform(default, 60, -8);
        foliage.Append(scene = View(0));
        Assert.All(scene.Batches.Where(b => b.Mesh == Fine).SelectMany(b => b.Instances), i =>
            Assert.Equal(byPlace[(i.Model.M41, i.Model.M43)].Height ?? terrain.Height(i.Model.M41, i.Model.M43), i.Model.M42));
    }

    [Fact]
    public void PlacedPlantsHaveADepthAndALeanOfTheirOwn()
    {
        var terrain = Load();
        var lean = Quaternion.CreateFromYawPitchRoll(.7f, .4f, -.2f);
        using var foliage = new TerrainFoliage(terrain, new FoliageLayer(new PlacedPlants([
            new(3, 4) { Scale = 2, Stretch = 1.5f, Depth = .25f, Rotation = lean, Turn = .3f }, new(9, 4) { Scale = 2, Depth = 3, Turn = .25f }]), Levels) { Reach = 200, Tilt = 1 });
        var scene = View(0);
        foliage.Append(scene);
        var drawn = scene.Batches.Where(b => b.Mesh == Fine).SelectMany(b => b.Instances).ToDictionary(i => i.Model.M41, i => i.Model);
        // As a node of a map would stand: sized first, then rotated and moved.
        var expected = Matrix4x4.CreateScale(2, 3, .5f) * Matrix4x4.CreateFromQuaternion(lean) * Matrix4x4.CreateTranslation(3, terrain.Height(3, 4), 4);
        for (int i = 0; i < 16; i++) Assert.Equal(expected[i / 4, i % 4], drawn[3][i / 4, i % 4], 5);
        Assert.Equal(2, new Vector3(drawn[9].M11, drawn[9].M12, drawn[9].M13).Length(), 4);
        Assert.Equal(6, new Vector3(drawn[9].M31, drawn[9].M32, drawn[9].M33).Length(), 4);
        // Without a rotation it follows the ground.
        var points = new List<ScatterPoint>();
        new PlacedPlants([new(9, 4)]).Collect(terrain, default(TerrainTile), points);
        Assert.Equal(1, Vector3.Dot(points[0].Normal, Vector3.Normalize(new(drawn[9].M21, drawn[9].M22, drawn[9].M23))), 5);
    }

    [Fact]
    public void InterruptedScatterKeepsListResultsButPublishesNoPartialTile()
    {
        var terrain = new Terrain(static (_, _) => 0);
        terrain.Load(default);
        bool interrupt = true;
        var scatter = new TerrainScatter(3, 1, (p, _) =>
        {
            if (interrupt && p.Z > 4) throw new OperationCanceledException();
            return interrupt || p.Z < 1 ? 1 : 0;
        }) { Jitter = 0 };

        List<ScatterPoint> points = [default];
        Assert.Throws<OperationCanceledException>(() => scatter.Collect(terrain, default, points));
        Assert.Equal(1 + 4 * 32, points.Count);
        using var foliage = new TerrainFoliage(terrain, new FoliageLayer(scatter, new FoliageLevel(0, Fine)));
        Assert.Throws<OperationCanceledException>(() => foliage.Append(View(0)));
        Assert.Equal(0, foliage.Plants);

        // A retry with fewer plants must only see the newly written part of the buffer.
        interrupt = false;
        var scene = View(0);
        foliage.Append(scene);
        var batch = Assert.Single(scene.Batches);
        Assert.Equal(points.Skip(1).Take(32).Select(p => p.Position), batch.Instances.Select(i => i.Model.Translation));
    }

    [Fact]
    public void DensePlantsKeepScatterOrderWithinEachQuarterAndRankTier()
    {
        var terrain = new Terrain(static (_, _) => 0);
        terrain.Load(default);
        float[] ranks = [1, .375f, .75f, .125f, .625f, .25f, .5f, 0];
        var scatter = new TerrainScatter(3, 1) { Jitter = 0, Adjust = p => p with { Rank = ranks[(int)p.Position.X % ranks.Length] } };
        var tinted = new List<Vector3>();
        using var foliage = new TerrainFoliage(terrain, new FoliageLayer(scatter, new FoliageLevel(0, Fine))
        {
            Reach = 80, Dense = .5f, Tint = p => { tinted.Add(p.Position); return new(p.Turn, p.Rank, 1); },
        });
        var scene = View(0);
        foliage.Append(scene);

        var points = Collect(scatter, terrain, [default]);
        Assert.Equal(points.Select(p => p.Position), tinted);
        // A 32 by 32 grid fills all four tiers in each quarter. The last tier includes rank 1.
        var expected = points.OrderBy(p => p.Position.Z >= 16).ThenBy(p => p.Position.X >= 16)
            .ThenBy(p => Math.Min((int)(p.Rank * 4), 3)).ToArray();
        var batch = Assert.Single(scene.Batches);
        Assert.Equal(expected.Select(p => p.Position), batch.Instances.Select(i => i.Model.Translation));
        Assert.Equal(expected.Select(p => new Vector4(p.Turn, p.Rank, 1, 1)), batch.Instances.Select(i => i.Color));
        Assert.Equal(expected.Select(p => 80 * (.5f + .5f * p.Rank)), MemoryMarshal.Cast<Vector4, float>(batch.Resident!.Reaches.AsSpan()).ToArray());
    }

    [Fact]
    public void OneDenseBucketSpillsOntoAnotherPageInOrder()
    {
        var terrain = new Terrain(static (_, _) => 0);
        terrain.Load(default);
        var plants = new PlacedPlant[ResidentScene.PageCapacity + 3];
        for (int i = 0; i < plants.Length; i++) plants[i] = new(25, 25) { Rank = 1, Value = i };
        using var foliage = new TerrainFoliage(terrain, new FoliageLayer(new PlacedPlants(plants), new FoliageLevel(0, Fine))
            { PlantsPerDraw = ResidentScene.PageCapacity });
        var scene = View(0);
        foliage.Append(scene);
        Assert.Equal(new[] { ResidentScene.PageCapacity, 3 }, scene.Batches.Select(b => b.Instances.Length));
        Assert.Equal(plants.Select(p => p.Value), scene.Batches.SelectMany(b => b.Instances).Select(i => i.Model.M44));
        Assert.Equal(plants.Length * 84L, foliage.InstanceBytes);
    }

    [Fact]
    public void SparsePlantsShareOneDrawPerLevel()
    {
        var terrain = Load();
        var layers = Enumerable.Range(0, 3).Select(i => new FoliageLayer(new TerrainScatter((ulong)i, 5), Levels) { Reach = 90 }).ToArray();
        using var foliage = new TerrainFoliage(terrain, layers);
        var scene = View(0);
        foliage.Append(scene);
        Assert.True(foliage.Plants > 1000);
        Assert.Equal(layers.Length * Levels.Length, scene.Batches.Count);
        // Dense ones keep pages of a size that is quick to write again when a tile changes.
        using var meadow = new TerrainFoliage(terrain, new FoliageLayer(new TerrainScatter(9, .5f), Levels) { Reach = 60 });
        meadow.Append(scene = View(0));
        int counted = scene.Batches.Sum(b => b.Instances.Length);
        Assert.Equal(meadow.Plants * Levels.Length, counted);
        Assert.All(scene.Batches, b => Assert.InRange(b.Instances.Length, 1, 4096));
        Assert.InRange(scene.Batches.Count, counted / 4096, counted / 1024);
    }

    [Fact]
    public void ALayerChoosesHowManyPlantsShareADraw()
    {
        var terrain = Load();
        var layer = new FoliageLayer(new TerrainScatter(9, .5f), Levels) { Reach = 60 };
        var usual = Draws(layer);
        var large = Draws(layer with { PlantsPerDraw = ResidentScene.PageCapacity });
        Assert.InRange(usual.Count, 4 * large.Count, 1000);
        Assert.Contains(large, b => b.Instances.Length > 4096);
        Assert.Equal(Places(usual), Places(large));
        Assert.All(Draws(layer with { PlantsPerDraw = 1000 }), b => Assert.InRange(b.Instances.Length, 1, 1000));
        foreach (int wrong in new[] { 63, ResidentScene.PageCapacity + 1 })
            Assert.Throws<ArgumentException>(() => new TerrainFoliage(terrain, layer with { PlantsPerDraw = wrong }));

        List<Batch> Draws(FoliageLayer layer)
        {
            using var foliage = new TerrainFoliage(terrain, layer);
            var scene = View(0);
            foliage.Append(scene);
            // An edit writes the plants of its tiles again and keeps the others.
            foliage.Invalidate(new(3), new(4));
            scene.Batches.Clear();
            foliage.Append(scene);
            return scene.Batches;
        }

        static HashSet<(Mesh, Matrix4x4)> Places(List<Batch> draws) => [.. draws.SelectMany(b => b.Instances.Select(i => (b.Mesh, i.Model)))];
    }

    [Fact]
    public void AdjustChangesPlantsForGameplayAndDrawing()
    {
        var terrain = Load();
        var plain = new TerrainScatter(3, 4);
        var changed = new TerrainScatter(3, 4) { Adjust = p => p with { Position = default, Stretch = 2, Scale = 1 + p.Turn, Value = p.Rank, Tint = new(0, p.Turn, 0) } };
        var before = Collect(plain, terrain, terrain.Tiles);
        var after = Collect(changed, terrain, terrain.Tiles);
        Assert.Equal(before.Select(p => p with { Stretch = 2, Scale = 1 + p.Turn, Value = p.Rank, Tint = new(0, p.Turn, 0) }), after);
        Assert.Throws<InvalidDataException>(() => Collect(new TerrainScatter(3, 4) { Adjust = p => p with { Stretch = 0 } }, terrain, [default]));
    }

    [Theory]
    [InlineData(8, false)]
    [InlineData(8, true)]
    [InlineData(16.5f, false)]
    public void PlantsOnAHeightFunctionMatchThoseOnATerrain(float size, bool background)
    {
        float dug = 0;
        float Height(float x, float z) => Hills.Height(x, z) - (x * x + z * z < 100 ? dug : 0);
        var terrain = new Terrain(Hills.Height, size / 32, 4096);
        terrain.Stream(default, 180);
        FoliageLayer[] layers = [new(new TerrainScatter(3, 2, (_, slope) => slope < 1 ? .8f : 0), Levels) { Reach = 40 }, new(new PlacedPlants(Bushes(300)), Levels) { Reach = 60 }];
        using var alone = new TerrainFoliage(Height, size, layers) { Background = background };
        using var direct = new TerrainFoliage(terrain, layers);
        var details = background ? new DetailStream { Wait = true, Ahead = 5 } : null;
        foreach (float x in new[] { 0f, 1.5f, 30, 90, 0 })
        {
            Scene scene = View(x), expected = View(x);
            scene.Details = details;
            alone.Append(scene);
            direct.Append(expected);
            Assert.Equal(0, alone.Waiting);
            Assert.Equal(Near(expected), Near(scene));
            HashSet<Vector3> Near(Scene s) => [.. Places(s, RenderPass.Color).Where(p => Vector3.Distance(p, new(x, 5, 0)) < 40)];
        }
        // A crater takes its plants along at once, whatever the budget.
        dug = 3;
        alone.Invalidate(new Vector2(-10), new Vector2(10));
        var after = View(0);
        after.Details = details;
        alone.Append(after, 0);
        Assert.All(Places(after, RenderPass.Color).Where(p => p.X * p.X + p.Z * p.Z < 80 && p.Y != 20), p => Assert.InRange(p.Y, Hills.Height(p.X, p.Z) - 3.2f, Hills.Height(p.X, p.Z) - 2.8f));
        Assert.Contains(Places(after, RenderPass.Color), p => p.X * p.X + p.Z * p.Z < 80);
        Assert.Throws<ArgumentOutOfRangeException>(() => new TerrainFoliage(Height, 8.3f, layers));
        Assert.Throws<ArgumentException>(() => alone.Invalidate(Vector2.One, Vector2.Zero));
    }

    [Fact]
    public void AHeightFunctionIsReadALittleAtATime()
    {
        int reads = 0;
        using var foliage = new TerrainFoliage((x, z) => { reads++; return 0; }, 8, new FoliageLayer(new TerrainScatter(3, 2), Levels) { Reach = 40 });
        foliage.Append(View(0), 1);
        Assert.Equal((35 * 35, 16), (reads, foliage.Plants));
        Assert.True(foliage.Waiting > 50);
        for (int i = 0; i < 400 && foliage.Waiting > 0; i++) foliage.Append(View(0), 1);
        Assert.Equal(0, foliage.Waiting);
        reads = 0;
        foliage.Append(View(.5f), 1);
        Assert.Equal(0, reads);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void IncrementalPlacementResumesInOrderAndRetainsTheLastCompletePatch(bool placed)
    {
        var terrain = new Terrain(static (_, _) => 0);
        terrain.Load(default);
        int calls = 0;
        var owner = Thread.CurrentThread;
        ScatterSource source = placed ? new PlacedPlants([.. Enumerable.Range(0, 400).Select(i => new PlacedPlant(i % 20 + .5f, i / 20 + .5f))])
            : new TerrainScatter(3, 1, (_, _) => { calls++; return 1; });
        var layer = new FoliageLayer(source, new FoliageLevel(0, Fine))
        {
            Shadow = Coarse, ShadowReach = 100,
            Tint = p => { calls++; Assert.Same(owner, Thread.CurrentThread); return p.Tint; }
        };
        using var live = new TerrainFoliage(terrain, layer) { Background = true, Incremental = true };
        var stream = new DetailStream { TerrainSamples = 61, TerrainUploadBytes = 1 };
        Scene Draw()
        {
            calls = 0;
            var scene = View(0, stream);
            live.Append(scene);
            if (!stream.Wait) Assert.InRange(calls, 0, stream.TerrainSamples);
            return scene;
        }

        Assert.Empty(Draw().Batches);
        Assert.True(live.Waiting > 0);
        terrain.Set(4, 4, 3);
        Draw();
        terrain.Unload(default);
        Assert.Empty(Draw().Batches);
        Assert.Equal(0, live.Waiting);
        terrain.Load(default);
        var scene = Draw();
        bool split = false;
        for (int n = 0; live.Waiting > 0; n++)
        {
            Assert.True(n < 100);
            scene = Draw();
            if (scene.Batches.Count == 1) split = true;
        }
        Assert.True(split);
        using var direct = new TerrainFoliage(terrain, layer);
        var expected = View(0);
        direct.Append(expected);
        Assert.Equal(direct.Plants, live.Plants);
        Assert.Equal(expected.Batches.SelectMany(b => b.Instances), scene.Batches.SelectMany(b => b.Instances));
        terrain.Deform(new(8, 8), 6, -4);
        Assert.Equal(scene.Batches.Select(b => b.Instances), Draw().Batches.Select(b => b.Instances));
        stream.Wait = true;
        var complete = Draw();
        Assert.Equal(0, live.Waiting);
        Assert.Equal(Places(complete, RenderPass.Color), Places(complete, RenderPass.Shadow));
        Assert.All(Places(complete, RenderPass.Color), p => Assert.Equal(terrain.Height(p.X, p.Z), p.Y));
        live.MaxInstanceBytes = 0;
        Assert.Empty(Draw().Batches);
        Assert.Equal(0, live.InstanceBytes);
    }

    [Fact]
    public void StationaryQueueTracksTheNextCameraNewTilesAndMemoryChanges()
    {
        var terrain = new Terrain(static (_, _) => 0);
        terrain.Load(new(1, 0));
        terrain.Load(new(2, 0));
        var points = new PlacedPlants([new(4, 2), new(34, 2), new(66, 2)]);
        using var foliage = new TerrainFoliage(terrain, new FoliageLayer(points, new FoliageLevel(0, Fine)) { Reach = 24 })
            { Background = true, Incremental = true };
        var stream = new DetailStream { Ahead = 0 };
        void Draw(int count)
        {
            foliage.Append(View(0, stream));
            Assert.Equal(count, foliage.Plants);
        }
        Draw(0);
        stream.TerrainPrefetch = View(60);
        Draw(1); // Tile 2 would be visible there but lies outside the retention band.
        terrain.Load(default);
        Draw(2);
        Draw(2);
        foliage.MaxInstanceBytes = 0;
        Draw(0);
        foliage.MaxInstanceBytes = long.MaxValue;
        Draw(2);
        terrain.Unload(default);
        Draw(1);
    }

    [Fact]
    public void IncrementalPrefetchCanFinishBeyondTheWalkingMargin()
    {
        var terrain = new Terrain(static (_, _) => 0);
        terrain.Load(new(1, 0));
        var points = new PlacedPlants([.. Enumerable.Range(0, 200).Select(i => new PlacedPlant(34 + i % 10, i / 10))]);
        using var foliage = new TerrainFoliage(terrain, new FoliageLayer(points, new FoliageLevel(0, Fine)) { Reach = 24 })
            { Background = true, Incremental = true };
        var stream = new DetailStream { Ahead = 0, TerrainSamples = 23, TerrainPrefetch = View(45) };
        for (int i = 0; i < 40; i++)
        {
            foliage.Append(View(i * .01f, stream));
            Assert.Equal(0, foliage.Waiting);
        }
        Assert.Equal(200, foliage.Plants);
        var cut = View(45, stream);
        foliage.Append(cut);
        Assert.Equal(200, Places(cut, RenderPass.Color).Count);
        Assert.Equal(0, foliage.Waiting);
    }
}
