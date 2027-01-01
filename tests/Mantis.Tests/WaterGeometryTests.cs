using System.Numerics;
using Mantis.Core;
using Mantis.Rendering;
using Xunit;

namespace Mantis.Tests;

public sealed class WaterGeometryTests
{
    // Seen from high above, so nothing is outside the view.
    private static Scene Look(Vector3 eye, Matrix4x4? camera = null) => new()
    {
        ViewProjection = camera ?? Matrix4x4.CreateLookAt(new(eye.X, 5000, eye.Z), eye, Vector3.UnitZ) * Matrix4x4.CreateOrthographic(9000, 9000, 1, 9000),
        Lighting = new(Matrix4x4.Identity, new(eye, 0), new(0, 1, 0, 1), default, default)
    };

    private static IEnumerable<Batch> Tiles(Scene scene) => scene.Batches.Where(b => b.Mesh.Shading!.Shader.Name == "sea");

    [Theory]
    [InlineData(0, 2, 0)]
    [InlineData(13.7f, 40, -91.3f)]
    [InlineData(-300.2f, 1, 77)]
    public void SeaTilesMeetInTheSameVerticesAndCoverTheSea(float x, float y, float z)
    {
        var eye = new Vector3(x, y, z);
        var scene = Look(eye);
        new WaterGeometry(new Water(0, new WaterWaves(Vector2.UnitX, 20, 1))) { Distance = 600 }.Append(scene);
        var tiles = new List<(Vector2 Corner, float Size, HashSet<Vector2> Edge)>();
        double area = 0;
        foreach (var batch in Tiles(scene))
            foreach (var instance in batch.Instances)
            {
                float size = instance.Model.M11;
                // The audit rejects a size of zero, so empty places only have a tiny one.
                Assert.NotEqual(0, instance.Model.GetDeterminant());
                if (size < 1) continue;
                var corner = new Vector2(instance.Model.M41, instance.Model.M43);
                var edge = new HashSet<Vector2>();
                foreach (uint index in batch.Mesh.Indices)
                {
                    var p = batch.Mesh.Vertices[index].Position;
                    if (p.X is 0 or 1 || p.Z is 0 or 1) edge.Add(corner + size * new Vector2(p.X, p.Z));
                }
                tiles.Add((corner, size, edge));
                area += size * size;
                float distance = Vector3.Distance(eye, new(Math.Clamp(x, corner.X, corner.X + size), 0, Math.Clamp(z, corner.Y, corner.Y + size)));
                // The vertex program fades waves by this rule.
                Assert.True(size == 8 || size / 32 <= distance / 48 + 1e-4f, $"{size} at {distance}");
            }
        Assert.True(area > Math.PI * 550 * 550, area.ToString());
        foreach (var (corner, size, edge) in tiles)
            foreach (var (other, side, points) in tiles)
            {
                if (corner == other && size == side) continue;
                Assert.False(corner.X < other.X + side && other.X < corner.X + size && corner.Y < other.Y + side && other.Y < corner.Y + size, "tiles overlap");
                foreach (var p in edge)
                    if (p.X >= other.X && p.X <= other.X + side && p.Y >= other.Y && p.Y <= other.Y + side)
                        Assert.True(points.Contains(p), $"{p} of the tile at {corner} is missing in the one at {other}");
            }
    }

    [Fact]
    public void LandAndWhatIsOutsideTheViewHaveNoTiles()
    {
        var bed = new WaterBed(new(-128, -128), 256, (x, _) => x < 0 ? 5 : -5, 129);
        var geometry = new WaterGeometry(new Water(0, bed: bed)) { Distance = 100 };
        var scene = Look(new(0, 2, 0));
        geometry.Append(scene);
        var placed = Tiles(scene).SelectMany(b => b.Instances).Where(i => i.Model.M11 >= 1).ToArray();
        Assert.NotEmpty(placed);
        // The bed is tested in blocks of eight samples, which are 16 units here.
        Assert.All(placed, i => Assert.True(i.Model.M41 + i.Model.M11 > -17, $"{i.Model.M41}"));

        var ahead = Look(new(0, 2, 0), new CameraPose(new(0, 2, 0), new(10, 1, 0), 1).ViewProjection(1.6f));
        geometry.Append(ahead);
        Assert.True(Tiles(ahead).SelectMany(b => b.Instances).Count(i => i.Model.M11 >= 1) < placed.Length);
    }

    [Theory]
    [InlineData(1.5f, false)]
    [InlineData(.3f, true)]
    [InlineData(-2, true)]
    public void TheViewFromBelowDrawsOnlyNearOrUnderTheSurface(float y, bool expected)
    {
        var eye = new Vector3(30, y, 0);
        var scene = Look(eye, new CameraPose(eye, eye + Vector3.UnitX, 1).ViewProjection(1.6f));
        var water = new Water(0, new WaterWaves(Vector2.UnitX, 12, .5f), new WaterBed(new(-64), 128, (x, _) => x < 0 ? 5 : -5, 129));
        new WaterGeometry(water).Append(scene);
        Assert.Equal(expected, scene.Batches.Any(b => b.Mesh.Shading!.Shader.Name == "below"));
    }

    [Fact]
    public void HillsHideTheSeaBehindThemAndNothingThatOneSees()
    {
        // A valley on an island, with a gap in the hills toward +X.
        static float Ground(float x, float z)
        {
            float far = MathF.Sqrt(x * x + z * z), hill = 60 * MathF.Exp(-MathF.Pow((far - 260) / 70, 2)), gap = MathF.Exp(-MathF.Pow(MathF.Atan2(z, x) / .35f, 2));
            return far > 420 ? -12 : 6 + hill * (1 - gap) - 18 * Math.Clamp((far - 330) / 90, 0, 1);
        }
        var bed = new WaterBed(new(-700, -700), 1400, Ground, 512);
        var water = new Water(0, default, bed);
        var (all, some) = (new WaterGeometry(water), new WaterGeometry(water) { HiddenByGround = true });
        int dropped = 0;
        foreach (var eye in new Vector3[] { new(0, 9, 0), new(90, 12, -60), new(-215, 50, 0), new(0, 120, 0), new(0, 2, 0) })
        {
            Scene before = Look(eye), after = Look(eye);
            all.Append(before);
            some.Append(after);
            var (every, kept) = (Places(before), Places(after));
            Assert.Subset(every, kept);
            dropped += every.Count - kept.Count;
            // Below the ground nothing is known.
            if (eye.Y < Ground(eye.X, eye.Z)) Assert.Equal(every.Count, kept.Count);
            foreach (var tile in every.Except(kept))
                for (int i = 0; i <= 24; i++)
                    for (int k = 0; k <= 24; k++)
                    {
                        var at = new Vector3(tile.X + tile.Size * i / 24, 0, tile.Z + tile.Size * k / 24);
                        Assert.Contains(Enumerable.Range(1, 1200), n => Vector3.Lerp(eye, at, n / 1201f) is var p && MathF.Abs(p.X) < 700 && MathF.Abs(p.Z) < 700 && Ground(p.X, p.Z) > p.Y);
                    }
        }
        Assert.True(dropped > 40, $"{dropped}");

        static HashSet<(float X, float Z, float Size)> Places(Scene scene) => [.. Tiles(scene).SelectMany(b => b.Instances).Where(i => i.Model.M11 > 1).Select(i => (i.Model.M41, i.Model.M43, i.Model.M11))];
    }

    [Fact]
    public void ACameraInAPitBelowTheSeaStaysDry()
    {
        var eye = new Vector3(-30, -3, 0);
        var scene = Look(eye, new CameraPose(eye, eye + Vector3.UnitX, 1).ViewProjection(1.6f));
        new WaterGeometry(new Water(0, bed: new WaterBed(new(-64), 128, (x, _) => x < 0 ? 5 : -5, 129))).Append(scene);
        Assert.DoesNotContain(scene.Batches, b => b.Mesh.Shading!.Shader.Name == "below");
    }

    private static Batch[] Streams(Scene scene) => [.. scene.Batches.Where(b => b.Mesh.Shading!.Shader.Name == "river")];

    // What the drawn mesh has at a place, or null beside it.
    private static (float Height, Vector3 Flow)? Drawn(Batch[] batches, Vector2 at)
    {
        foreach (var mesh in batches.Select(b => b.Mesh))
            for (int i = 0; i < mesh.Indices.Length; i += 3)
            {
                Vertex a = mesh.Vertices[mesh.Indices[i]], b = mesh.Vertices[mesh.Indices[i + 1]], c = mesh.Vertices[mesh.Indices[i + 2]];
                Vector2 o = new(a.Position.X, a.Position.Z), u = new Vector2(b.Position.X, b.Position.Z) - o, v = new Vector2(c.Position.X, c.Position.Z) - o, p = at - o;
                float area = u.X * v.Y - u.Y * v.X, s = (p.X * v.Y - p.Y * v.X) / area, t = (u.X * p.Y - u.Y * p.X) / area;
                if (!(s >= -1e-4f && t >= -1e-4f && s + t <= 1.0001f)) continue;
                var color = a.Color + s * (b.Color - a.Color) + t * (c.Color - a.Color);
                return (a.Position.Y + s * (b.Position.Y - a.Position.Y) + t * (c.Position.Y - a.Position.Y), new(color.X, color.Y, color.Z));
            }
        return null;
    }

    [Fact]
    public void TheRiverMeshLiesOnTheSurfaceThatGameplayReads()
    {
        var river = new River(new TerrainPath([new(0, 9, 0), new(30, 7, 10), new(70, 2, 0), new(90, 1, -20)], 6, 3, 1), 2, rocks: [new(50, 5, .8f)]);
        var water = new Water(rivers: river);
        var scene = Look(new(40, 10, 0));
        new WaterGeometry(water).Append(scene);
        var batches = Streams(scene);
        int wet = 0;
        for (float x = -1; x < 92; x += .37f)
            for (float z = -24; z < 16; z += .41f)
            {
                if (!water.Sample(x, z, out var sample) || !river.Path.Find(x, z, out var place) || MathF.Abs(place.Past) > 0) continue;
                wet++;
                var drawn = Drawn(batches, new(x, z));
                Assert.True(drawn != null, $"no water at {x}, {z}");
                // The mesh turns through bends in strips, so it differs a little from the closest point of the path.
                Assert.InRange(drawn.Value.Height, sample.Height - .14f, sample.Height + .14f);
                // Behind a rock the current changes within one quad of the fine grid.
                if (Vector2.Distance(new(x, z), new(50, 5)) < 4.5f) continue;
                Assert.InRange(Vector2.Distance(new(drawn.Value.Flow.X, drawn.Value.Flow.Y), new(sample.Current.X, sample.Current.Z)), 0, .25f);
            }
        Assert.True(wet > 2000);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ALongRiverTakesFewDrawsAndRipplesBringBackTheFineGrid(bool ripples)
    {
        var path = new TerrainPath([.. Enumerable.Range(0, 41).Select(i => new Vector3(i * 40, 60 - i, 30 * MathF.Sin(i * .3f)))], 12, 6, 1.2f);
        var water = new Water(rivers: new River(path, 1.5f)) { Ripples = ripples ? new(64) { Focus = new(800, 0) } : null };
        var geometry = new WaterGeometry(water);
        var scene = Look(new(800, 60, 0));
        int calm = geometry.Append(scene);
        var batches = Streams(scene);
        // The fine grid has 2000 rows of 22 quads and more.
        Assert.InRange(batches.Length, 5, ripples ? 14 : 6);
        Assert.InRange(calm, 100, 12_000);
        // Stretches meet in the same vertices.
        Assert.Equal(path.Length, batches.Sum(b => Length(b.Mesh)), path.Length * .01f);
        if (!ripples) return;

        Assert.True(water.Sample(800, path.Points[20].Z, out _));
        water.Ripples!.Splash(new(800, path.Points[20].Z), 1, .5f);
        water.Step();
        Assert.True(water.Ripples.Active);
        var moved = Look(new(800, 60, 0));
        int lively = geometry.Append(moved);
        Assert.InRange(lively, calm + 4_000, calm + 20_000);
        var edges = Streams(moved).Select(b => b.Mesh.Vertices.Select(v => v.Position).ToHashSet()).ToArray();
        // No gap between fine and coarse pieces: neighbors share every vertex of the row between them.
        Assert.Equal(edges.Length - 1, edges.Zip(edges.Skip(1)).Count(p => p.First.Intersect(p.Second).Count() >= 20));

        static float Length(Mesh mesh)
        {
            Vector3 Middle(IEnumerable<Vertex> row) => (row.First().Position + row.Last().Position) / 2;
            // The first vertex of a row is the only one without a neighbor at its height before it.
            var rows = new List<List<Vertex>>();
            foreach (var vertex in mesh.Vertices)
                if (rows.Count > 0 && rows[^1][^1].Position.Y == vertex.Position.Y) rows[^1].Add(vertex);
                else rows.Add([vertex]);
            return rows.Zip(rows.Skip(1), (a, b) => Vector3.Distance(Middle(a), Middle(b))).Sum();
        }
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(4)]
    public void TheMarginCarriesTheRiverMeshUnderTheBanks(float margin)
    {
        var river = new River(new TerrainPath([new(0, 5, 0), new(0, 4, 80)], 6, 6, 1), 2) { Margin = margin };
        var scene = Look(new(0, 10, 40));
        new WaterGeometry(new Water(rivers: river)).Append(scene);
        var vertices = scene.Batches.Where(b => b.Mesh.Shading!.Shader.Name == "river").SelectMany(b => b.Mesh.Vertices).ToArray();
        Assert.Equal(river.HalfWidth + margin, vertices.Max(v => MathF.Abs(v.Position.X)), 1e-3f);
        // The game's waterline stays where the bed puts it.
        Assert.False(river.Sample(river.HalfWidth + .01f, 40, out _, out _, out _));
        Assert.Throws<ArgumentOutOfRangeException>(() => new River(river.Path, 2) { Margin = -1 });
        Assert.Throws<ArgumentOutOfRangeException>(() => new River(river.Path, 2) { Margin = float.NaN });
        Assert.Equal(1, new River(river.Path, 2).Margin);
    }

    [Fact]
    public void ARiverFollowsTheWidthOfItsBed()
    {
        var path = new TerrainPath([new(0, 9, 0), new(0, 8, 40), new(0, 7, 80)], [3, 12, 5], 4, 1.2f);
        var river = new River(path, 2);
        var water = new Water(rivers: river);
        float full = MathF.Sqrt(1 - .3f / 1.2f);
        Assert.Equal(6 * full, river.HalfWidth, 4);
        foreach (var (z, width) in new[] { (10f, 5.25f), (20, 7.5f), (40, 12), (60, 8.5f), (75, 5.875f) })
        {
            float half = width / 2 * full;
            Assert.True(path.Find(0, z, out var place));
            Assert.Equal(half, river.HalfWidthAt(place), 3);
            Assert.True(water.Sample(0, z, out var middle));
            Assert.Equal(.9f, middle.Depth, 3);
            Assert.True(water.Sample(half - .01f, z, out var edge));
            Assert.InRange(edge.Depth, 0, .02f);
            Assert.InRange(edge.Current.Length(), 0, middle.Current.Length() * .2f);
            Assert.False(water.Sample(half + .01f, z, out _));
            // The bank stands above the water there.
            Assert.True(path.Shape(half + .02f, z, 20) >= middle.Height);
        }
        var scene = Look(new(0, 20, 40));
        new WaterGeometry(water).Append(scene);
        var batches = Streams(scene);
        for (float z = .5f; z < 80; z += .7f)
        {
            Assert.True(path.Find(0, z, out var place));
            float half = river.HalfWidthAt(place) + 1;
            foreach (int side in new[] { -1, 1 })
            {
                Assert.True(Drawn(batches, new(side * (half - .07f), z)) != null, $"the river is too narrow at {z}");
                Assert.True(Drawn(batches, new(side * (half + .07f), z)) == null, $"the river is too wide at {z}");
            }
        }
        Assert.Throws<ArgumentException>(() => new River(new TerrainPath([new(0, 2, 0), new(0, 1, 9)], [0, 3], 1, 1), 1));
    }

    [Fact]
    public void DrawingLeavesTheWaterAloneAndUpdatesOneRippleTexture()
    {
        var world = new RigidWorld();
        var water = new Water(0) { Ripples = new(64) };
        var floats = new Buoyancy(world, water);
        world.Add(RigidMotion.Dynamic, [RigidShape.Sphere(.5f, density: 2)], new(0, 1.5f, 0));
        var geometry = new WaterGeometry(water);
        Atlas? image = null;
        ulong revision = 0;
        for (int i = 0; i < 90; i++)
        {
            water.Step();
            floats.Step();
            world.Step();
            ulong before = water.Digest();
            var scene = Look(new(0, 5, 0));
            geometry.Append(scene, .5f);
            Assert.Equal(before, water.Digest());
            var shown = ((TextureMap)Tiles(scene).First().Mesh.Shading!.Texture("ripple")!).Image;
            Assert.Same(image ??= shown, shown);
            if (i == 89) Assert.True(shown.Revision > revision && shown.Pixels.Where((_, k) => k % 4 == 3).Distinct().Count() > 4);
            if (i == 80) revision = shown.Revision;
        }
        Assert.Throws<InvalidOperationException>(() => geometry.Append(new Scene()));
    }

    [Fact]
    public void SettingsRejectNonsense()
    {
        var geometry = new WaterGeometry(new Water(0));
        Assert.Throws<ArgumentOutOfRangeException>(() => geometry.Distance = 1);
        Assert.Throws<ArgumentOutOfRangeException>(() => geometry.Sea = WaterLook.Sea with { Foam = 2 });
        Assert.Throws<ArgumentOutOfRangeException>(() => geometry.Sea = WaterLook.Sea with { Ripple = -.1f });
        Assert.Throws<ArgumentOutOfRangeException>(() => geometry.Sea = WaterLook.Sea with { Absorption = new(-1, 0, 0) });
        Assert.Throws<ArgumentOutOfRangeException>(() => geometry.Append(Look(Vector3.UnitY), 2));
    }

    private static (Water Lake, Water Pool, Waterfall Fall) Dam()
    {
        Vector3 left = new(-2, 4, 0), right = new(2, 4, 0);
        // A basin behind a dam at Z = 0, and valleys below the level of the lake beyond the ridge around it.
        var bed = new WaterBed(new(-32, -32), 64, (x, z) => z < 1 && MathF.Abs(x) > 2.5f ? 8 : z < 0 ? -3 : MathF.Abs(x) < 8 && z < 12 ? 2 : MathF.Abs(x) < 12 && z < 16 ? 8 : 1, 129).Basin(new(0, 6), 5, (left, right));
        var lake = new Water(4.5f, null, bed);
        var pool = new Water(0);
        return (lake, pool, lake.PourInto(pool, left, right));
    }

    [Fact]
    public void ABasinKeepsALakeOutOfTheValleysBesideIt()
    {
        var (lake, _, _) = Dam();
        Assert.True(lake.Sample(0, 6, out var here));
        Assert.Equal(2.5f, here.Depth, .01f);
        foreach (var (x, z) in ((float, float)[])[(0, -6), (20, 6), (-20, 6), (0, 25)]) Assert.False(lake.Sample(x, z, out _), $"{x} {z}");
    }

    [Fact]
    public void AFallDrawsItsSheetAndFoamOnlyWhileWaterFalls()
    {
        var (lake, pool, fall) = Dam();
        var geometry = new WaterGeometry(pool) { Spray = false };
        Batch[] Named(string name)
        {
            var scene = Look(Vector3.Zero);
            geometry.Append(scene);
            return [.. scene.Batches.Where(b => b.Mesh.Shading!.Shader.Name == name)];
        }

        var sheet = Assert.Single(Named("veil"));
        Assert.Single(Named("boil"));
        // From just above the lip down to the pool, as wide as the lip, and out to the foot.
        var points = sheet.Mesh.Vertices.Select(v => v.Position).ToArray();
        Assert.InRange(points.Max(p => p.Y), 4.2f, 4.7f);
        Assert.InRange(points.Min(p => p.Y), -.8f, 0);
        Assert.Equal((-2f, 2f), (MathF.Round(points.Min(p => p.X), 1), MathF.Round(points.Max(p => p.X), 1)));
        Assert.InRange(points.Min(p => p.Z), fall.Foot.Z - .6f, fall.Foot.Z + .1f);
        Assert.All(points, p => Assert.True(float.IsFinite(p.X + p.Y + p.Z)));

        // The foam goes to the graphics card again only when the fall changes.
        ulong revision = Assert.Single(Named("boil")).Mesh.VertexRevision;
        Assert.Equal(revision, Assert.Single(Named("boil")).Mesh.VertexRevision);
        fall.Gate = .3f;
        for (int i = 0; i < 120; i++) pool.Step();
        Assert.NotEqual(revision, Assert.Single(Named("boil")).Mesh.VertexRevision);

        fall.Gate = 0;
        for (int i = 0; i < 600; i++)
        {
            lake.Step();
            pool.Step();
        }
        Assert.Empty(Named("veil"));
        Assert.Empty(Named("boil"));
    }

    [Fact]
    public void SteadyWaterFallsByItsClockAlone()
    {
        var (lake, pool, fall) = Dam();
        var geometry = new WaterGeometry(pool) { Spray = false };
        Batch After(int ticks)
        {
            for (int i = 0; i < ticks; i++)
            {
                lake.Step();
                pool.Step();
            }
            var scene = Look(Vector3.Zero);
            geometry.Append(scene);
            return Assert.Single(scene.Batches, b => b.Mesh.Shading!.Shader.Name == "veil");
        }

        var first = After(0);
        ulong revision = first.Mesh.VertexRevision;
        float clock = first.Instances[0].Color.Z;
        var second = After(30);
        Assert.Equal(revision, second.Mesh.VertexRevision);
        Assert.Equal(clock + .5f, second.Instances[0].Color.Z, .0001f);
        fall.Gate = .5f;
        Assert.NotEqual(revision, After(30).Mesh.VertexRevision);
    }

    [Fact]
    public void AHullIsDrawnWithALidPerRoomAndASurfaceWhereItHoldsWater()
    {
        var world = new RigidWorld();
        var water = new Water(0);
        var floats = new Buoyancy(world, water);
        int boat = world.Add(RigidMotion.Dynamic, [RigidShape.Box(new(1, .5f, .5f), density: .3f)], default);
        ConvexHull Room(float x) => ConvexHull.FromPoints([.. ConvexHull.Box(new(.45f, .4f, .4f)).Points.ToArray().Select(p => p + new Vector3(x, 0, 0))]);
        var hull = floats.AddHull(boat, [Room(-.5f), Room(.5f)], []);
        hull.Pour(1, .2f);
        floats.Step();
        var geometry = new WaterGeometry(water);
        var scene = Look(Vector3.Zero);
        geometry.Append(scene);
        geometry.AppendHull(scene, hull, world[boat].Position, world[boat].Orientation);
        Assert.Equal(2, scene.Batches.Count(b => b.Mesh.Shading!.Shader.Name == "lid"));
        var surface = Assert.Single(scene.Batches, b => b.Mesh.Shading!.Shader.Name == "river");
        Assert.All(surface.Mesh.Vertices, v =>
        {
            Assert.Equal(hull.LevelIn(1), v.Position.Y, .001f);
            Assert.InRange(v.Position.X, .049f, .951f);
        });
        // The sea has to come after the lids, or it would show inside.
        Assert.All(Tiles(scene), sea => Assert.All(scene.Batches.Where(b => b.Mesh.Shading!.Shader.Name == "lid"),
            lid => Assert.True(lid.Mesh.Shading!.State.Order < sea.Mesh.Shading!.State.Order)));
    }

    [Fact]
    public void ALookCanHoldEverySurfaceThatTheWaterShowsLater()
    {
        var scene = Look(new(0, 20, 0));
        var water = new WaterGeometry(new Water(0));
        water.Append(scene);
        Assert.Equal(["sea"], scene.Batches.Select(b => b.Mesh.Shading!.Shader.Name).Distinct());
        water.AppendKinds(scene);
        Assert.Contains(scene.Batches, b => b.Mesh.Shading!.Shader.Name == "below");
        Assert.DoesNotContain(scene.Batches, b => b.Mesh.Shading!.Shader.Name is "river" or "lid" or "veil");
    }
}
