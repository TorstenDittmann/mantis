using System.Numerics;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using Mantis.Core;
using Mantis.Rendering;
using Xunit;

namespace Mantis.Tests;

public class TerrainTests
{
    private static readonly TerrainNoise Hills = new(280, 0, new(90, 14, 4), new(40, 6, 3, Ridged: true));
    private static readonly Vector3 Half = new(.25f, .85f, .25f);

    private static Terrain Load(Func<float, float, float> height, float cell = 1, float radius = 60, float maxSlope = 1)
    {
        var terrain = new Terrain(height, cell, maxSlope: maxSlope);
        terrain.Stream(default, radius);
        return terrain;
    }

    private static byte[] Bytes(Terrain terrain) => SHA256.HashData([.. terrain.Tiles.OrderBy(t => (t.Z, t.X)).SelectMany(t =>
        MemoryMarshal.AsBytes(terrain.Samples(t)).ToArray())]);

    [Fact]
    public void ASeedGivesTheSameHeightsOnEveryRuntime()
    {
        // Recorded on Linux x64. The other platforms in CI must produce the same bits.
        Assert.Equal("A5EF7FB72F04F13C", Convert.ToHexString(Bytes(Load(Hills.Height)))[..16]);
        Assert.NotEqual(Hills.Height(3, 4), new TerrainNoise(281, 0, new(90, 14, 4), new(40, 6, 3, true)).Height(3, 4));
        Assert.Equal(5, new TerrainNoise(1, 5).Height(-3, 8));
    }

    [Fact]
    public void AlternatingSeedsAndCellsOnWorkersPreservesEveryHeight()
    {
        // A zero first octave key and another key that maps to the same slot.
        TerrainLayer layer = new(8, 2);
        TerrainNoise[] fields = [new(unchecked(0UL - 0x9E3779B97F4A7C15UL), 0, layer), new(6, 0, layer), Hills];
        float[] x = [.5f, -.5f, -8, -8.125f, .75f, 8, 8.25f];
        var expected = fields.Select(f => x.Select(v => f.Height(v, v / 2)).ToArray()).ToArray();
        Assert.NotEqual(0, expected[0][0]);
        Parallel.For(0, 32, i =>
        {
            for (int j = 0; j < x.Length; j++)
            {
                int at = (j + i) % x.Length;
                for (int k = 0; k < fields.Length; k++)
                    Assert.Equal(expected[k][at], fields[k].Height(x[at], x[at] / 2));
            }
        });
    }

    [Theory]
    [InlineData(1f)]
    [InlineData(.75f)]
    public void NeighborsStoreIdenticalSamplesAndTheSurfaceHasNoSeam(float cell)
    {
        var terrain = Load(Hills.Height, cell);
        terrain.Deform(new(32 * cell, 32 * cell), 6, 3); // Across the corner of four tiles.
        for (int z = -40; z < 40; z++)
            foreach (int border in new[] { -32, 0, 32 })
                for (int k = -1; k <= 1; k++)
                {
                    float expected = terrain.Sample(border + k, z);
                    Assert.Equal(expected, At(new((border >> 5) - 1, z >> 5), border + k, z));
                    Assert.Equal(expected, At(new(border >> 5, z >> 5), border + k, z));
                }
        var random = new Random(4);
        for (int i = 0; i < 2000; i++)
        {
            float x = random.NextSingle() * 60 - 30, z = random.NextSingle() * 60 - 30;
            Assert.True(terrain.FindSurface(x, z, out float height, out var normal));
            Assert.Equal(height, terrain.Height(x, z));
            Assert.InRange(terrain.Height(x + 1e-3f, z) - height, -.01f, .01f);
            Assert.Equal(1, normal.Length(), 5);
        }

        float At(TerrainTile tile, int x, int z) =>
            terrain.Samples(tile)[(z - tile.Z * 32 + 1) * 35 + x - tile.X * 32 + 1];
    }

    [Fact]
    public void EditsSurviveEvictionAndRestoreIntoAnotherTerrain()
    {
        var terrain = Load(Hills.Height, radius: 40);
        var original = Bytes(terrain);
        Assert.True(terrain.Deform(new(31, 1), 5, -4) > 50);
        terrain.Grade(new(-20, 3, -20), new(10, 5, -8), 2, 5);
        Assert.Equal(3, terrain.Height(-20, -20), 3);
        var edited = Bytes(terrain);
        Assert.NotEqual(original, edited);
        var saved = terrain.CaptureEdits();

        terrain.Stream(new(500, 500), 40);
        Assert.False(terrain.FindSurface(31, 1, out _, out _));
        Assert.Equal(3, terrain.Height(-20, -20), 3); // Evicted ground keeps its height.
        terrain.Set(-20, -20, 7); // It can be edited too.
        terrain.Set(-20, -20, 3);
        terrain.Stream(default, 40, maxLoads: 3);
        Assert.Equal(3, terrain.Count);
        Assert.Equal(0, terrain.Stream(default, 40));
        Assert.Equal(edited, Bytes(terrain));
        Assert.Equal(saved, terrain.CaptureEdits());

        var other = Load(Hills.Height, radius: 40);
        other.Set(0, 0, 9);
        other.RestoreEdits(saved);
        Assert.Equal(edited, Bytes(other));
        Assert.Equal(saved, other.CaptureEdits());
        other.RestoreEdits(new Terrain(Hills.Height).CaptureEdits());
        Assert.Equal(original, Bytes(other));
    }

    [Fact]
    public void BadSavesAndEditsChangeNothing()
    {
        var terrain = new Terrain(Hills.Height, capacity: 9, editCapacity: 10);
        terrain.Load(default);
        terrain.Set(1, 1, 50);
        var saved = terrain.CaptureEdits();
        var before = Bytes(terrain);
        Assert.Throws<InvalidOperationException>(() => terrain.Deform(new(8, 8), 4, 1));
        Assert.Throws<ArgumentOutOfRangeException>(() => terrain.Set(2, 2, float.NaN));
        Assert.Throws<InvalidDataException>(() => terrain.RestoreEdits(saved.AsSpan(..^1)));
        Assert.Throws<InvalidDataException>(() => new Terrain((_, _) => 0).RestoreEdits(saved));
        Assert.Throws<ArgumentException>(() => terrain.Stream(default, 100));
        Assert.Throws<ArgumentOutOfRangeException>(() => new Terrain(Hills.Height, .3f));
        Assert.Throws<InvalidDataException>(() => new Terrain((_, _) => float.NaN).Load(default));
        Assert.Equal(before, Bytes(terrain));
        Assert.Equal(saved, terrain.CaptureEdits());
        // Returning a sample to its source releases its slot.
        terrain.Set(1, 1, Hills.Height(1, 1));
        Assert.Equal(0, terrain.EditCount);
        Assert.Equal(1, terrain.Count);
    }

    [Fact]
    public void StreamingMatchesAFullDiscScanInOrder()
    {
        var terrain = new Terrain((_, _) => 0, cellSize: .75f);
        var changes = new List<TerrainTile>();
        terrain.Changed += area => changes.Add(TerrainTile.FromQuad(area.X0, area.Z0));
        Check(default, 72);
        Check(default, 48); // The low edge touches tiles that were already resident.
        Check(default, 0);
        Check(new(-24, 48), 0);
        Check(new(-24, 48), 90);
        terrain.Unload(new(-1, 2));
        terrain.Load(new(10, -12));
        Check(new(-24, 48), 90, 0);
        Check(new(-24, 48), 90);
        Check(new(300, 100), 80, 2);
        Check(new(300, 100), 80, 3);
        Check(new(304, 98), 80);
        for (int i = 0; i < 100; i++)
            Check(new(304 - i * 3.125f, 98 - i * 2), 80 + i % 7, i % 4 == 0 ? 1 : int.MaxValue);

        void Check(Vector2 center, float radius, int budget = int.MaxValue)
        {
            double size = terrain.TileSize, square = (double)radius * radius;
            int Floor(double value) => (int)Math.Floor(value / size);
            double Distance(TerrainTile tile)
            {
                double x = Math.Clamp((double)center.X, tile.X * size, (tile.X + 1) * size) - center.X;
                double z = Math.Clamp((double)center.Y, tile.Z * size, (tile.Z + 1) * size) - center.Y;
                return x * x + z * z;
            }

            var evict = terrain.Tiles.Where(t => Distance(t) > square).OrderBy(t => (t.Z, t.X)).ToArray();
            var wanted = new List<TerrainTile>();
            for (int z = Floor(center.Y - radius); z <= Floor(center.Y + radius); z++)
                for (int x = Floor(center.X - radius); x <= Floor(center.X + radius); x++)
                    if (Distance(new(x, z)) <= square && !terrain.Contains(new(x, z))) wanted.Add(new(x, z));
            var load = wanted.OrderBy(t => (Distance(t), t.Z, t.X)).Take(budget).ToArray();
            var expected = terrain.Tiles.Except(evict).Concat(load).ToHashSet();
            changes.Clear();
            Assert.Equal(wanted.Count - load.Length, terrain.Stream(center, radius, budget));
            Assert.Equal(evict.Concat(load), changes);
            Assert.True(expected.SetEquals(terrain.Tiles));
        }
    }

    [Fact]
    public void RaysFollowChangesToTheResidentAreaAndItsHighestPoint()
    {
        var terrain = new Terrain((_, _) => 0);
        terrain.Load(default);
        var origin = new Vector3(-48, 10, 8);
        bool Hit(float distance) => terrain.Raycast(origin, -Vector3.UnitY, distance, out _);
        Assert.False(Hit(12));
        terrain.Load(new(-2, 0));
        Assert.True(Hit(12));
        Assert.False(Hit(3));
        terrain.Set(-48, 8, 8);
        Assert.True(Hit(3));
        var raised = terrain.CaptureEdits();
        terrain.Set(-48, 8, 0);
        Assert.False(Hit(3));
        terrain.RestoreEdits(raised);
        Assert.True(Hit(3));
        terrain.Unload(new(-2, 0));
        Assert.False(Hit(12));
        terrain.Load(new(-2, 0));
        Assert.True(Hit(3));
    }

    [Fact]
    public void RaysHitTheTrianglesAndStopAtTheirDistance()
    {
        var terrain = Load(Hills.Height, .5f, 30);
        var random = new Random(7);
        int hits = 0;
        for (int i = 0; i < 3000; i++)
        {
            var origin = new Vector3(random.NextSingle() * 40 - 20, 30, random.NextSingle() * 40 - 20);
            var direction = new Vector3(random.NextSingle() - .5f, -.1f - random.NextSingle(), random.NextSingle() - .5f);
            if (i % 5 == 0) direction = new(0, -2, 0);
            if (!terrain.Raycast(origin, direction, 500, out var hit)) continue;
            hits++;
            Assert.Equal(terrain.Height(hit.Position.X, hit.Position.Z), hit.Position.Y, 2);
            Assert.True(Vector3.Dot(hit.Normal, direction) < 0);
            // Nothing earlier along the ray was below the ground.
            var unit = Vector3.Normalize(direction);
            for (float t = 0; t < hit.Distance - .01f; t += .3f)
            {
                var p = origin + unit * t;
                if (terrain.FindSurface(p.X, p.Z, out float height, out _)) Assert.True(p.Y > height - .01f);
            }
            Assert.False(terrain.Raycast(origin, direction, hit.Distance - .05f, out _));
        }
        Assert.InRange(hits, 2000, 3000);
        Assert.True(terrain.Raycast(new(0, -100, 0), Vector3.UnitX, 5, out var inside));
        Assert.Equal((0f, Vector3.Zero), (inside.Distance, inside.Normal));
        Assert.False(terrain.Raycast(new(0, 100, 0), Vector3.UnitY, 1e9f, out _));
        Assert.False(terrain.Raycast(new(1e6f, 100, 0), Vector3.UnitZ, 1e30f, out _));
    }

    [Fact]
    public void AWalkerStaysOnTheGroundUphillDownhillAndAcrossSeams()
    {
        var terrain = Load(Hills.Height, radius: 90, maxSlope: 100);
        var random = new Random(11);
        foreach (float speed in new[] { 1.5f, 6, 40 })
            for (int run = 0; run < 12; run++)
            {
                float x = random.NextSingle() * 40 - 20, z = random.NextSingle() * 40 - 20;
                var walker = new CharacterMotor(new(x, terrain.Height(x, z) + .5f, z), Half);
                float angle = random.NextSingle() * MathF.Tau;
                var go = new Vector2(MathF.Cos(angle), MathF.Sin(angle)) * speed;
                for (int tick = 0; tick < 90; tick++)
                {
                    bool landed = walker.Grounded;
                    var from = walker.Feet;
                    walker.Traverse(go, [], terrain: terrain, acceleration: 1e6f);
                    if (!landed) continue;
                    Assert.True(walker.Grounded);
                    Assert.Equal(terrain.Height(walker.Feet.X, walker.Feet.Z), walker.Feet.Y, .001f);
                    Assert.Equal(speed / 60, Vector2.Distance(new(from.X, from.Z), new(walker.Feet.X, walker.Feet.Z)), .001f);
                }
                Assert.True(walker.Grounded);
            }
    }

    [Fact]
    public void SteepGroundStopsTheClimbAndLetsTheBodySlide()
    {
        // Flat, then a 60 degree bank from x = 4 to x = 10, then flat again.
        var terrain = Load((x, _) => 1.75f * Math.Clamp(x - 4, 0, 6));
        var walker = new CharacterMotor(new(0, 0, .3f), Half);
        for (int tick = 0; tick < 240; tick++) walker.Traverse(new(4, 1), [], terrain: terrain);
        Assert.Equal(4, walker.Feet.X, 2);
        Assert.Equal(0, walker.Feet.Y, 2);
        Assert.InRange(walker.Feet.Z, 3, 5); // Free along the bank.
        Assert.True(walker.Grounded);

        walker = new(new(8, 12, 0), Half);
        for (int tick = 0; tick < 60; tick++)
        {
            Assert.False(walker.Grounded && walker.Feet.X > 4.1f);
            walker.Traverse(new(4, 0), [], terrain: terrain, jumpSpeed: 5);
        }
        for (int tick = 0; tick < 1200; tick++) walker.Traverse(default, [], terrain: terrain);
        Assert.Equal(0, walker.Feet.Y, 2);
        Assert.True(walker.Grounded);
    }

    [Fact]
    public void JumpsLandingsEditsAndSolidsShareTheGround()
    {
        var terrain = Load((x, _) => .3f * x);
        // A slab whose top the slope passes through at x = 5, and a wall on it.
        PhysicsBox[] solids = [PhysicsBox.FromBounds(new(2, 0, -2), new(8, 1.5f, 2)), PhysicsBox.FromBounds(new(9, 0, -2), new(9.5f, 6, 2))];
        var walker = new CharacterMotor(new(-1, 0, 0), Half);
        bool onSlab = false;
        for (int tick = 0; tick < 400; tick++)
        {
            walker.Traverse(new(3, 0), solids, terrain: terrain, stepHeight: 1);
            onSlab |= MathF.Abs(walker.Feet.Y - 1.5f) < 1e-4f && walker.Feet.X is > 2 and < 5;
        }
        Assert.True(onSlab);
        Assert.Equal(8.75f, walker.Feet.X, 3);
        Assert.Equal(.3f * 8.75f, walker.Feet.Y, 3);

        float ground = walker.Feet.Y;
        walker.Traverse(default, solids, jumpSpeed: 5, terrain: terrain);
        Assert.False(walker.Grounded);
        Assert.True(walker.Feet.Y > ground);
        for (int tick = 0; tick < 80; tick++) walker.Traverse(default, solids, terrain: terrain);
        Assert.True(walker.Grounded);
        Assert.Equal(terrain.Height(walker.Feet.X, walker.Feet.Z), walker.Feet.Y, .001f);

        // Raised ground lifts the feet, and lowered ground lets them fall.
        terrain.Deform(new(walker.Feet.X, walker.Feet.Z), 6, 2);
        walker.Traverse(default, solids, terrain: terrain);
        Assert.Equal(terrain.Height(walker.Feet.X, walker.Feet.Z), walker.Feet.Y, .001f);
        Assert.True(Physics3D.FindGround(walker.Feet, .1f, .1f, [], [], [], out var hit, terrain));
        Assert.Equal(walker.Feet.Y, hit.Height, 3);
        Assert.False(Physics3D.FindGround(walker.Feet, .1f, .1f, [], [], [], out _));
        // Without resident ground there is nothing to stand on.
        terrain.Stream(new(1000, 0), 1);
        walker.Traverse(default, [], terrain: terrain);
        Assert.False(walker.Grounded);
    }

    [Fact]
    public void AClimberUsesTerrainAsItsFloor()
    {
        var terrain = Load((x, _) => .1f * x);
        PhysicsBox[] solids = [PhysicsBox.FromBounds(new(1, -1, -3), new(3, 8, 3))];
        var climber = new CharacterMotor(default, Half);
        for (int tick = 0; tick < 60; tick++) climber.Move(new(new(3, 0), Grab: tick > 40), solids, terrain: terrain);
        Assert.Equal(TraversalMode.Climbing, climber.Mode);
        TraversalStep step = default;
        for (int tick = 0; tick < 200 && climber.Mode == TraversalMode.Climbing; tick++) step = climber.Move(new(new(-1, 0)), solids, terrain: terrain);
        Assert.Equal(TraversalEvent.Released, step.Event);
        Assert.Equal(terrain.Height(climber.Feet.X, 0), climber.Feet.Y, .001f);
    }
}

public class TerrainGeometryTests
{
    private static readonly TerrainNoise Hills = new(280, 0, new(90, 14, 4), new(40, 6, 3, Ridged: true));

    private static LodProjection Camera(Vector3 eye, Vector3 target, float pixels = 1)
    {
        var view = Matrix4x4.CreateLookAt(eye, target, Vector3.UnitY) * Matrix4x4.CreatePerspectiveFieldOfView(1, 16 / 9f, .1f, 2000);
        return LodProjection.Create(view, 1920, 1080, pixels);
    }

    // The border of a tile in world space, counting only edges that belong to a single triangle.
    private static HashSet<(Vertex, Vertex)> Border(Batch batch, int side, float size, out float area)
    {
        var edges = new HashSet<(uint, uint)>();
        area = 0;
        var v = batch.Mesh.Vertices;
        var origin = batch.Instances[0].Model.Translation;
        for (int i = 0; i < batch.Mesh.Indices.Length; i += 3)
        {
            uint a = batch.Mesh.Indices[i], b = batch.Mesh.Indices[i + 1], c = batch.Mesh.Indices[i + 2];
            var normal = Vector3.Cross(v[b].Position - v[a].Position, v[c].Position - v[a].Position);
            Assert.True(normal.Y > 0); // Never folded, always facing up.
            area += normal.Y / 2;
            foreach (var edge in new[] { (a, b), (b, c), (c, a) })
                if (!edges.Remove((edge.Item2, edge.Item1))) Assert.True(edges.Add(edge));
        }
        var result = new HashSet<(Vertex, Vertex)>();
        foreach (var (a, b) in edges)
        {
            Vector3 p = v[a].Position, q = v[b].Position;
            bool on = side switch { 0 => p.X == 0 && q.X == 0, 1 => p.X == size && q.X == size, 2 => p.Z == 0 && q.Z == 0, _ => p.Z == size && q.Z == size };
            Assert.True(p.X == 0 && q.X == 0 || p.X == size && q.X == size || p.Z == 0 && q.Z == 0 || p.Z == size && q.Z == size);
            if (!on) continue;
            Vertex World(uint i) => v[i] with { Position = v[i].Position + origin };
            result.Add(side is 1 or 2 ? (World(a), World(b)) : (World(b), World(a)));
        }
        return result;
    }

    [Fact]
    public void TilesOfEveryLevelMeetInTheSameVertices()
    {
        // Rough ground beside flat ground puts very different levels next to each other.
        var terrain = new Terrain((x, z) => Hills.Height(x, z) * Math.Clamp(x / 40, 0, 1), .5f);
        terrain.Stream(default, 90);
        terrain.Deform(new(16, 16), 5, 4);
        using var geometry = new TerrainGeometry(terrain, (p, n) => new(p, n.Y));
        var random = new Random(3);
        var pairs = new HashSet<int>();
        for (int view = 0; view < 25; view++)
        {
            var eye = new Vector3(random.NextSingle() * 120 - 60, 30, random.NextSingle() * 120 - 60);
            var camera = Camera(eye, eye + new Vector3(random.NextSingle() - .5f, -.4f, random.NextSingle() - .5f), 1 + view);
            foreach (var tile in terrain.Tiles)
            {
                int level = geometry.Level(tile, camera);
                foreach (var (side, other) in new[] { (1, new TerrainTile(tile.X + 1, tile.Z)), (3, new TerrainTile(tile.X, tile.Z + 1)) })
                {
                    var edge = Border(geometry.Get(tile, camera), side, terrain.TileSize, out float area);
                    Assert.Equal(terrain.TileSize * terrain.TileSize, area, .01f);
                    if (!terrain.Contains(other)) continue;
                    int second = geometry.Level(other, camera);
                    pairs.Add(Math.Abs(level - second));
                    // Same positions, normals, colors and texture coordinates.
                    Assert.Equal(32 >> Math.Max(level, second), edge.Count);
                    Assert.Subset(edge, Border(geometry.Get(other, camera), side - 1, terrain.TileSize, out _));
                }
            }
        }
        Assert.True(pairs.Count >= 5, string.Join(" ", pairs));
    }

    [Fact]
    public void LevelsStayWithinThePixelErrorAndTheNearestIsTheCollisionSurface()
    {
        var terrain = new Terrain(Hills.Height);
        terrain.Stream(default, 200);
        using var geometry = new TerrainGeometry(terrain, (_, _) => Vector4.One);
        var camera = Camera(new(0, 30, 0), new(0, 0, 60));
        Assert.Contains(0, terrain.Tiles.Select(t => geometry.Level(t, camera)));
        var coarse = Camera(new(0, 30, 0), new(0, 0, 60), 30);
        Assert.All(terrain.Tiles, t => Assert.True(geometry.Level(t, coarse) >= geometry.Level(t, camera)));
        Assert.Contains(terrain.Tiles, t => geometry.Level(t, coarse) >= 3);
        Assert.All(terrain.Tiles, t => Assert.Equal(0, geometry.Level(t, default)));

        var random = new Random(1);
        foreach (var tile in terrain.Tiles.Where(t => Math.Abs(t.X) < 3 && Math.Abs(t.Z) < 3))
        {
            var batch = geometry.Get(tile, default);
            var collider = MeshCollider.Build(batch.Mesh);
            var origin = batch.Instances[0].Model.Translation;
            for (int i = 0; i < 40; i++)
            {
                float x = random.NextSingle() * 32, z = random.NextSingle() * 32;
                Assert.True(collider.Raycast(new(x, 100, z), -Vector3.UnitY, 300, out var hit));
                Assert.Equal(terrain.Height(x + origin.X, z + origin.Z), hit.Position.Y, .001f);
            }
        }
    }

    // The height of the drawn surface over a grid of points inside a tile.
    private static float[] Surface(Batch batch)
    {
        const int Count = 24;
        var collider = MeshCollider.Build(batch.Mesh);
        var heights = new float[Count * Count];
        for (int i = 0; i < heights.Length; i++)
        {
            Assert.True(collider.Raycast(new((i % Count + .37f) * 32 / Count, 200, (i / Count + .61f) * 32 / Count), -Vector3.UnitY, 400, out var hit));
            heights[i] = hit.Position.Y;
        }
        return heights;
    }

    [Fact]
    public void AMovingTileWritesIntoTheMeshOfAnEarlierPictureOnly()
    {
        var terrain = new Terrain(Hills.Height);
        terrain.Stream(default, 100);
        using var used = new TerrainGeometry(terrain, (p, n) => new(p, n.Y));
        using var fresh = new TerrainGeometry(terrain, (p, n) => new(p, n.Y));
        var tile = new TerrainTile(0, 0);
        int again = 0, joined = 0;
        Mesh? last = null;
        for (float distance = 100; distance < 1200; distance *= 1.01f)
        {
            var first = used.Get(tile, Away(distance));
            var shown = first.Mesh.Vertices.ToArray();
            // A second view of the same picture must not change what the first one shows.
            var second = used.Get(tile, Away(distance * 1.02f)).Mesh;
            Assert.Equal(shown, first.Mesh.Vertices);
            Assert.Equal(fresh.Get(tile, Away(distance)).Mesh.Vertices, first.Mesh.Vertices);
            if (first.Mesh == last) again++;
            // Where only a neighbor took another grid, the edge gets other triangles over the same vertices.
            else if (first.Mesh.Vertices == last?.Vertices) joined++;
            InstanceBlocks.EndPicture();
            last = second;
        }
        Assert.InRange(again, 1, 1000);
        Assert.InRange(joined, 1, 1000);

        static LodProjection Away(float distance)
        {
            var eye = new Vector3(16, 30, 16 - distance);
            return LodProjection.Create(Matrix4x4.CreateLookAt(eye, eye + Vector3.UnitZ, Vector3.UnitY) *
                Matrix4x4.CreatePerspectiveFieldOfView(1, 16 / 9f, .1f, 100000), 1920, 1080, 1);
        }
    }

    [Fact]
    public void TheSurfaceMovesInSmallStepsAcrossEveryLevel()
    {
        var terrain = new Terrain(Hills.Height);
        terrain.Stream(default, 100);
        using var geometry = new TerrainGeometry(terrain, (p, n) => new(p, n.Y));
        var tile = new TerrainTile(0, 0);
        var truth = Surface(geometry.Get(tile, default));
        float[]? last = null;
        var levels = new HashSet<int>();
        var meshes = new HashSet<Mesh>();
        // Back away while the allowed error grows by at most one percent a step.
        for (float distance = 20; distance < 40000; distance *= 1.01f)
        {
            var eye = new Vector3(16, 30, 16 - distance);
            var camera = LodProjection.Create(Matrix4x4.CreateLookAt(eye, eye + Vector3.UnitZ, Vector3.UnitY) *
                Matrix4x4.CreatePerspectiveFieldOfView(1, 16 / 9f, .1f, 100000), 1920, 1080, 1);
            float allowed = camera.AllowedError(new(new(0, terrain.Range(tile).Low, 0), new(32, terrain.Range(tile).High, 32)));
            levels.Add(geometry.Level(tile, camera));
            var batch = geometry.Get(tile, camera);
            meshes.Add(batch.Mesh);
            var heights = Surface(batch);
            for (int i = 0; i < heights.Length; i++)
            {
                // Farther neighbors pull on the edges a little more.
                Assert.InRange(MathF.Abs(heights[i] - truth[i]), 0, allowed * 1.1f + .001f);
                // A whole level at once would move by up to the allowed error.
                if (last != null) Assert.InRange(MathF.Abs(heights[i] - last[i]), 0, allowed * .2f + .001f);
            }
            last = heights;
        }
        Assert.Equal(TerrainGeometry.Levels, levels.Count);
        Assert.InRange(meshes.Count, 40, 300);
    }

    [Fact]
    public void NormalsKeepTheirLengthBetweenTwoGrids()
    {
        var terrain = new Terrain(Hills.Height);
        terrain.Stream(default, 100);
        using var geometry = new TerrainGeometry(terrain);
        for (float distance = 20; distance < 40000; distance *= 1.05f)
        {
            var eye = new Vector3(16, 30, 16 - distance);
            var camera = LodProjection.Create(Matrix4x4.CreateLookAt(eye, eye + Vector3.UnitZ, Vector3.UnitY) *
                Matrix4x4.CreatePerspectiveFieldOfView(1, 16 / 9f, .1f, 100000), 1920, 1080, 1);
            Assert.All(geometry.Get(new(0, 0), camera).Mesh.Vertices, v => Assert.InRange(v.Normal.Length(), .999f, 1.001f));
        }
    }

    [Fact]
    public void PinnedTilesKeepTheirFullGrid()
    {
        var terrain = new Terrain(Hills.Height);
        terrain.Stream(default, 100);
        using var geometry = new TerrainGeometry(terrain);
        var far = LodProjection.Create(Matrix4x4.CreateLookAt(new(16, 30, -20000), new(16, 30, 0), Vector3.UnitY) *
            Matrix4x4.CreatePerspectiveFieldOfView(1, 16 / 9f, .1f, 100000), 1920, 1080, 1);
        TerrainTile tile = new(0, 0), next = new(1, 0);
        Assert.Equal(TerrainGeometry.Levels - 1, geometry.Level(tile, far));
        var coarse = geometry.Get(tile, far);
        geometry.Pin(tile);
        geometry.Pin(next);
        Assert.Equal(0, geometry.Level(tile, far));
        Assert.True(geometry.Level(new(0, 1), far) > 0);

        // Inside the tile and on the edge between two pinned ones, the picture is the ground itself.
        var collider = MeshCollider.Build(geometry.Get(tile, far).Mesh);
        for (float z = 1.5f; z < 31; z += 1.7f)
            foreach (float x in (ReadOnlySpan<float>)[1.3f, 17.6f, 31.99f])
            {
                Assert.True(collider.Raycast(new(x, 200, z), -Vector3.UnitY, 400, out var hit));
                Assert.Equal(terrain.Height(x, z), hit.Position.Y, .001f);
            }

        // The pin outlives the cached mesh and the tile itself.
        geometry.Clear();
        terrain.Unload(tile);
        terrain.Load(tile);
        Assert.Equal(0, geometry.Level(tile, far));
        geometry.Pin(tile, false);
        geometry.Pin(next, false);
        Assert.Equal(coarse.Mesh.Vertices, geometry.Get(tile, far).Mesh.Vertices);
    }

    [Fact]
    public void ShadowsDoNotDependOnTheCamera()
    {
        var terrain = new Terrain(Hills.Height);
        terrain.Stream(default, 200);
        using var geometry = new TerrainGeometry(terrain, (_, _) => Vector4.One);
        Dictionary<Vector3, Batch> Casters(Vector3 eye)
        {
            var scene = new Scene
            {
                ViewProjection = Matrix4x4.CreateLookAt(eye, eye + new Vector3(0, -.3f, 1), Vector3.UnitY) *
                    Matrix4x4.CreatePerspectiveFieldOfView(1, 16 / 9f, .1f, 2000),
                Lighting = new(Lighting.DirectionalShadow(default, Vector3.Normalize(new(.4f, 1, .2f)), 150), new(eye, 0),
                    new(Vector3.Normalize(new(.4f, 1, .2f)), 1), default, default),
            };
            geometry.AppendVisible(scene, 1920, 1080);
            Assert.All(scene.Batches, b => Assert.NotEqual(RenderPass.Both, b.Passes));
            Assert.All(scene.Batches.Where(b => b.Passes == RenderPass.Shadow), b => Assert.True(b.StaticShadow));
            return scene.Batches.Where(b => b.Passes == RenderPass.Shadow).ToDictionary(b => b.Instances[0].Model.Translation);
        }
        var first = Casters(new(0, 30, -20));
        var second = Casters(new(60, 90, -300));
        Assert.InRange(first.Count, 9, terrain.Count);
        Assert.Equal(first.Count, second.Count);
        Assert.All(first, c => Assert.Same(c.Value.Mesh, second[c.Key].Mesh));

        int fine = first.Values.Sum(b => b.Mesh.IndexCount);
        geometry.ShadowError = 1;
        int coarse = Casters(default).Values.Sum(b => b.Mesh.IndexCount);
        Assert.True(coarse < fine / 2, $"{coarse} {fine} {first.Count}");
        Assert.Throws<ArgumentOutOfRangeException>(() => geometry.ShadowError = -1);
    }

    [Fact]
    public void MeshesAreReusedUntilTheirGroundChanges()
    {
        var terrain = new Terrain(Hills.Height);
        terrain.Stream(default, 80);
        using var geometry = new TerrainGeometry(terrain, (_, _) => Vector4.One) { Material = new PbrMaterial(Vector4.One, 0, .9f) };
        var scene = new Scene { ViewProjection = Matrix4x4.CreateLookAt(new(0, 40, 0), new(0, 0, 60), Vector3.UnitY) *
            Matrix4x4.CreatePerspectiveFieldOfView(1, 16 / 9f, .1f, 500) };
        Batch[] Draw()
        {
            scene.Batches.Clear();
            int triangles = geometry.AppendVisible(scene, 1920, 1080);
            Assert.Equal(triangles, scene.Batches.Where(b => (b.Passes & RenderPass.Color) != 0).Sum(b => b.Mesh.Indices.Length / 3));
            return [.. scene.Batches];
        }
        var first = Draw();
        Assert.InRange(first.Count(b => (b.Passes & RenderPass.Color) != 0), 1, terrain.Count - 1);
        Assert.All(first.Zip(Draw()), p => Assert.True(p.First.Mesh == p.Second.Mesh && p.First.Instances == p.Second.Instances));

        // An edit inside one tile replaces only that tile, and one at a corner replaces four.
        Assert.Equal(1, Replaced(() => terrain.Set(48, 48, 5)));
        Assert.Equal(4, Replaced(() => terrain.Set(32, 32, 5)));
        Assert.Equal(2, Replaced(() => terrain.Set(48, 33, 5))); // The neighbor's normals.
        Assert.Equal(1, Replaced(() => { terrain.Unload(default); terrain.Load(default); }));
        var before = geometry.Get(default, default);
        var vertices = before.Mesh.Vertices.ToArray();
        terrain.Stream(new(900, 0), 40);
        Assert.True(geometry.CachedTiles <= terrain.Count);
        terrain.Stream(default, 80);
        Assert.Equal(vertices, geometry.Get(default, default).Mesh.Vertices);

        int Replaced(Action edit)
        {
            var old = terrain.Tiles.ToDictionary(t => t, t => geometry.Get(t, default).Mesh.Vertices);
            edit();
            return terrain.Tiles.Count(t => geometry.Get(t, default).Mesh.Vertices != old[t]);
        }
    }

    [Fact]
    public void AWalkNeverMovesVerticesThatSomethingElseShows()
    {
        var terrain = new Terrain(Hills.Height);
        terrain.Stream(default, 260);
        using var geometry = new TerrainGeometry(terrain, (p, n) => new(p, n.Y));
        static void Look(Scene scene, float at) => scene.ViewProjection = Matrix4x4.CreateLookAt(new(0, 30, at), new(0, 10, at + 60), Vector3.UnitY) *
            Matrix4x4.CreatePerspectiveFieldOfView(1, 16 / 9f, .1f, 800);
        void Fill(Scene scene, float at, bool clear = true)
        {
            if (clear) scene.Batches.Clear();
            Look(scene, at);
            geometry.AppendVisible(scene, 1920, 1080);
        }
        static (Vertex[] Vertices, uint[] Indices)[] Copy(Scene scene) => [.. scene.Batches.Select(b => (b.Mesh.Vertices.ToArray(), b.Mesh.Indices))];
        static void Same((Vertex[] Vertices, uint[] Indices)[] kept, IEnumerable<Batch> batches) =>
            Assert.All(kept.Zip(batches), p => Assert.True(p.First.Vertices.AsSpan().SequenceEqual(p.Second.Mesh.Vertices) && p.First.Indices.AsSpan().SequenceEqual(p.Second.Mesh.Indices)));

        // Every picture of a walk shows what a geometry without a past shows there.
        Scene walk = new() { LodPixelError = 1.5f }, fresh = new() { LodPixelError = 1.5f };
        for (int i = 0; i < 60; i++)
        {
            Fill(walk, i * .5f);
            fresh.Batches.Clear();
            Look(fresh, i * .5f);
            using var other = new TerrainGeometry(terrain, (p, n) => new(p, n.Y));
            other.AppendVisible(fresh, 1920, 1080);
            Assert.Equal(fresh.Batches.Count, walk.Batches.Count);
            Same(Copy(fresh), walk.Batches);
            // No two tiles share an array.
            Assert.Equal(walk.Batches.Count, walk.Batches.Select(static b => b.Mesh.Vertices).Distinct(ReferenceEqualityComparer.Instance).Count());
        }

        // Two cameras in turn, a scene that is filled twice, and a mesh from Get all keep what they have.
        Scene left = new() { LodPixelError = 1.5f }, right = new() { LodPixelError = 1.5f };
        for (int i = 0; i < 4; i++)
        {
            Fill(left, 40 + i);
            var seen = Copy(left);
            Fill(right, 60 - i);
            Same(seen, left.Batches);
        }
        Fill(left, 50);
        Fill(left, 51);
        var twice = Copy(left);
        Fill(left, 53, clear: false);
        Same(twice, left.Batches.Take(twice.Length));
        Fill(left, 54);
        Fill(left, 55);
        var held = terrain.Tiles.Select(t => geometry.Get(t, LodProjection.Create(left.ViewProjection, 1920, 1080, left.LodPixelError))).ToArray();
        var before = held.Select(static b => (b.Mesh.Vertices.ToArray(), b.Mesh.Indices)).ToArray();
        for (int i = 0; i < 5; i++) Fill(left, 56 + i);
        Same(before, held);
    }

    // Fine ground around the origin, then coarser and coarser. One tile in the middle is coarse too.
    private static int Rings(TerrainTile t) => t == new TerrainTile(1, 0) ? 8 : Math.Max(Math.Abs(t.X), Math.Abs(t.Z)) switch { 0 => 1, 1 => 2, 2 => 4, _ => 32 };

    [Fact]
    public void CoarseTilesReadFewSamplesAndMeetTheirNeighbors()
    {
        int reads = 0;
        var terrain = new Terrain((x, z) => { reads++; return Hills.Height(x, z); }, .5f, coarseness: Rings);
        terrain.Load(new(4, 4));
        Assert.InRange(reads, 4, 40);
        for (int z = -3; z <= 3; z++)
            for (int x = -3; x <= 3; x++)
            {
                terrain.Load(new(x, z));
                var tile = new TerrainTile(x, z);
                var samples = terrain.Samples(tile);
                // A copy of the border agrees with the neighbor that owns it, and with a tile that is not resident.
                for (int j = 0; j < TerrainTile.Stride; j++)
                    for (int i = 0; i < TerrainTile.Stride; i++)
                    {
                        int sx = x * 32 + i - 1, sz = z * 32 + j - 1;
                        Assert.Equal(terrain.Sample(sx, sz), samples[j * TerrainTile.Stride + i]);
                        if (((sx | sz) & 31) == 0) Assert.Equal(Hills.Height(sx * .5f, sz * .5f), terrain.Sample(sx, sz));
                    }
                // Flat between the samples it takes, away from edges with longer lines.
                int n = Rings(tile);
                for (int j = n; j + n < 32; j++)
                    for (int i = n; i + n < 32; i++)
                    {
                        int sx = x * 32 + i, sz = z * 32 + j, u = i % n, v = j % n;
                        float At(int dx, int dz) => Hills.Height((sx - u + dx) * .5f, (sz - v + dz) * .5f);
                        float middle = u >= v ? At(n, 0) : At(0, n);
                        Assert.Equal(At(0, 0) + (Math.Max(u, v) * (middle - At(0, 0)) + Math.Min(u, v) * (At(n, n) - middle)) / n, terrain.Sample(sx, sz), 1e-4f);
                    }
            }
        // The edge follows the coarser side: a straight line over 8 cells beside the coarse tile in the middle.
        for (int z = 0; z < 32; z++)
        {
            int low = z & -8;
            Assert.Equal(float.Lerp(terrain.Sample(32, low), terrain.Sample(32, low + 8), (z - low) / 8f), terrain.Sample(32, z), 1e-4f);
        }
        Assert.Throws<InvalidDataException>(() => new Terrain(Hills.Height, coarseness: _ => 3).Load(default));
    }

    [Fact]
    public void CoarseTilesDrawFewTrianglesAndTakeSharpEdits()
    {
        var terrain = new Terrain(Hills.Height, .5f, coarseness: Rings);
        for (int z = -3; z <= 3; z++)
            for (int x = -3; x <= 3; x++) terrain.Load(new(x, z));
        using var geometry = new TerrainGeometry(terrain);
        var near = Camera(new(0, 60, 1), Vector3.Zero, .001f);
        Assert.Equal((0, 1, 2, 3, 5), (geometry.Level(default, near), geometry.Level(new(-1, 0), near), geometry.Level(new(0, 2), near),
            geometry.Level(new(1, 0), near), geometry.Level(new(3, 3), near)));

        // One raised sample of a coarse tile stays one sample wide, and the source behind it is the flat ground.
        float before = terrain.Sample(3 * 32 + 9, 3 * 32 + 5), beside = terrain.Sample(3 * 32 + 10, 3 * 32 + 5);
        Assert.True(terrain.Set(3 * 32 + 9, 3 * 32 + 5, before + 2));
        Assert.Equal(beside, terrain.Sample(3 * 32 + 10, 3 * 32 + 5));
        Assert.Equal(0, geometry.Level(new(3, 3), near));
        var save = terrain.CaptureEdits();
        var again = new Terrain(Hills.Height, .5f, coarseness: Rings);
        again.RestoreEdits(save);
        Assert.Equal(before + 2, again.Sample(3 * 32 + 9, 3 * 32 + 5));
        Assert.Throws<InvalidDataException>(() => new Terrain(Hills.Height, .5f).RestoreEdits(save));
        Assert.True(terrain.Set(3 * 32 + 9, 3 * 32 + 5, before));
        Assert.Equal(0, terrain.EditCount);
    }

    [Fact]
    public void ColorsKeepAFinerGridWhereTheyHaveEdges()
    {
        // Level ground with a dark path across one tile.
        var terrain = new Terrain((_, _) => 0);
        terrain.Load(default);
        terrain.Load(new(1, 0));
        Vector4 Color(Vector3 at, Vector3 _) => at.X is > 9 and < 12 ? new(.04f, .04f, .04f, 1) : Vector4.One;
        using var plain = new TerrainGeometry(terrain, Color);
        using var minds = new TerrainGeometry(terrain, Color) { ColorDetail = 1 };
        int last = 0;
        foreach (float far in (float[])[20, 100, 400, 1500, 60000])
        {
            var camera = Camera(new(10, far, 1), new(10, 0, 0));
            Assert.Equal(5, plain.Level(default, camera));
            Assert.Equal(5, minds.Level(new(1, 0), camera));
            int level = minds.Level(default, camera);
            Assert.True(level >= last);
            last = level;
            if (far == 20) Assert.Equal(0, level);
        }
        Assert.Equal(5, last);

        // Heights that shelter and shade are as flat as before.
        var above = Camera(new(10, 20, 1), new(10, 0, 0));
        Assert.Equal(0, minds.Get(default, above).HeightError);
        minds.ColorDetail = 0;
        Assert.Equal(5, minds.Level(default, above));
        Assert.Throws<ArgumentOutOfRangeException>(() => minds.ColorDetail = float.NaN);
    }

    [Fact]
    public void ManySamplesAreOneEdit()
    {
        Terrain one = new(Hills.Height), many = new(Hills.Height);
        foreach (var terrain in new[] { one, many }) terrain.Stream(default, 40);
        var changes = new List<(int X, int Z, float Height)>();
        for (int z = -9; z <= 9; z++)
            for (int x = -9; x <= 9; x++)
                if (x * x + z * z < 81) changes.Add((x, z, one.Sample(x, z) - 2));
        changes.Add((3, 3, 7)); // Again, and the last one counts.
        int events = 0;
        many.Changed += _ => events++;
        foreach (var (x, z, height) in changes) one.Set(x, z, height);
        Assert.Equal(changes.Count - 1, many.Set(changes.ToArray()));
        Assert.Equal((1, 7f), (events, many.Sample(3, 3)));
        Assert.Equal(changes.Count - 1, many.EditCount);
        Assert.Equal(one.CaptureEdits(), many.CaptureEdits());
        foreach (var tile in one.Tiles) Assert.Equal(one.Samples(tile), many.Samples(tile));
        // Nothing to do, and nothing done when one of them is wrong.
        Assert.Equal(0, many.Set(changes.ToArray()));
        Assert.Equal(0, many.Set([]));
        Assert.Throws<ArgumentOutOfRangeException>(() => many.Set([(0, 0, 1), (1, 0, float.NaN)]));
        var full = new Terrain(Hills.Height, editCapacity: 1);
        Assert.Throws<InvalidOperationException>(() => full.Set([(0, 0, 50), (1, 0, 50)]));
        Assert.Equal(1, full.Set([(0, 0, 40), (0, 0, 50)]));
        Assert.Equal((1, 1), (events, full.EditCount));
        Assert.Equal(one.CaptureEdits(), many.CaptureEdits());
    }
}
