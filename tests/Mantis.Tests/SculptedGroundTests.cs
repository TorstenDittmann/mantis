using System.Numerics;
using Mantis.Core;
using Mantis.Rendering;
using Xunit;

namespace Mantis.Tests;

// Sculpted ground: closed surfaces at every pair of levels, streaming, digging and saves.
public class SculptedGroundTests
{
    // Caves with thin walls, islands and noise that crosses chunk borders in every direction.
    private static Sculpture Caves(uint seed = 3) => Sculpture.Everything.As(1).Carve(
        Sculpture.Union(1.5f, Sculpture.Sphere(6), Sculpture.Capsule(new(-14, 1, 2), new(13, -3, -5), 2.5f), Sculpture.Capsule(new(2, -13, 3), new(-4, 14, -2), 1.7f, 3),
            Sculpture.Torus(9, 1.6f).Turn(new(.3f, .1f, .2f, .9f))), .5f).Rough(1.1f, 4, 3, seed).Join(Sculpture.Sphere(1.3f).Move(new(.5f, 1, -.5f)).As(2)).Paint(Sculpture.Box(new(40, 1.5f, 40)), 3);

    // Each edge of a closed surface runs once in each direction for every pair of faces beside it. Edges on the outside of the loaded region are open.
    private static void AssertClosed(IEnumerable<(Vector3 A, Vector3 B, Vector3 C)> triangles, Func<Vector3, bool> border, string what)
    {
        var edges = new Dictionary<(Vector3, Vector3), int>();
        int count = 0;
        foreach (var (a, b, c) in triangles)
        {
            count++;
            foreach (var (from, to) in new[] { (a, b), (b, c), (c, a) })
            {
                edges[(from, to)] = edges.GetValueOrDefault((from, to)) + 1;
                edges[(to, from)] = edges.GetValueOrDefault((to, from)) - 1;
            }
        }
        Assert.True(count > 0, what);
        foreach (var ((from, to), sum) in edges)
            Assert.True(sum == 0 || border(from) && border(to), $"{what}: open edge from {from} to {to}");
    }

    private static IEnumerable<(Vector3, Vector3, Vector3)> Triangles(Mesh mesh, Vector3 origin)
    {
        for (int i = 0; i < mesh.Indices.Length; i += 3)
            yield return (mesh.Vertices[mesh.Indices[i]].Position + origin, mesh.Vertices[mesh.Indices[i + 1]].Position + origin, mesh.Vertices[mesh.Indices[i + 2]].Position + origin);
    }

    private static SculptedGround Block(Sculpture shape, int from, int to, float cell = .5f)
    {
        var ground = new SculptedGround(shape, cell);
        for (int z = from; z < to; z++)
            for (int y = from; y < to; y++)
                for (int x = from; x < to; x++) ground.Load(new(x, y, z));
        return ground;
    }

    private static Func<Vector3, bool> Outside(float low, float high) => p =>
        p.X == low || p.Y == low || p.Z == low || p.X == high || p.Y == high || p.Z == high;

    // The levels around a chunk when every chunk of the block has one of its own.
    private static Mesh Build(SculptedGeometry geometry, GroundChunk chunk, Func<GroundChunk, int> level)
    {
        Span<int> levels = stackalloc int[27];
        for (int i = 0; i < 27; i++) levels[i] = level(new(chunk.X + i % 3 - 1, chunk.Y + i / 3 % 3 - 1, chunk.Z + i / 9 - 1));
        return geometry.Build(chunk, levels);
    }

    [Fact]
    public void BordersAreClosedAtEveryPairOfLevels()
    {
        var ground = Block(Caves(), -2, 2);
        using var pairs = new SculptedGeometry(ground);
        for (int axis = 0; axis < 3; axis++)
            for (int a = 0; a < SculptedGeometry.Levels; a++)
                for (int b = 0; b < SculptedGeometry.Levels; b++)
                {
                    int Level(GroundChunk c) => (axis == 0 ? c.X : axis == 1 ? c.Y : c.Z) < 0 ? a : b;
                    AssertClosed(ground.Chunks.Where(c => ground.Look(c).Distances != null).SelectMany(c => Triangles(Build(pairs, c, Level), ground.Origin(c))), Outside(-16, 16), $"axis {axis}, {a} to {b}");
                }
    }

    // The check above would see a crack: a chunk that believes its neighbors have its own level leaves one.
    [Fact]
    public void AChunkThatIgnoresItsNeighborsLeavesCracks()
    {
        var ground = Block(Caves(), -2, 2);
        using var geometry = new SculptedGeometry(ground);
        Assert.ThrowsAny<Xunit.Sdk.XunitException>(() => AssertClosed(ground.Chunks.Where(c => ground.Look(c).Distances != null).SelectMany(c => Triangles(Build(geometry, c, _ => c.X < 0 ? 0 : 1), ground.Origin(c))), Outside(-16, 16), "ignored"));
    }

    [Fact]
    public void BordersAreClosedWhereManyLevelsMeet()
    {
        for (uint seed = 0; seed < 40; seed++)
        {
            var ground = Block(Caves(seed), -2, 2);
            using var geometry = new SculptedGeometry(ground);
            int Level(GroundChunk c) => (int)(SeededNoise.Hash(c.X, c.Y, c.Z, seed) >> 30);
            AssertClosed(ground.Chunks.Where(c => ground.Look(c).Distances != null).SelectMany(c => Triangles(Build(geometry, c, Level), ground.Origin(c))), Outside(-16, 16), $"seed {seed}");
        }
    }

    [Fact]
    public void TheNearestLevelIsTheSurfaceThatThingsCollideWith()
    {
        var ground = Block(Caves(), -2, 2);
        using var geometry = new SculptedGeometry(ground);
        int count = 0;
        foreach (var chunk in ground.Chunks)
        {
            var solid = ground.Triangles(chunk);
            if (ground.Look(chunk).Distances == null)
            {
                Assert.Empty(solid);
                continue;
            }
            // Collision leaves out slivers.
            var drawn = Triangles(Build(geometry, chunk, _ => 0), ground.Origin(chunk)).ToHashSet();
            Assert.All(solid, t => Assert.Contains(t, drawn));
            Assert.InRange(solid.Length, drawn.Count - 4, drawn.Count);
            count += solid.Length;
        }
        Assert.True(count > 5000);
        AssertClosed(ground.Chunks.SelectMany(c => ground.Triangles(c)), Outside(-16, 16), "collision");
    }

    [Fact]
    public void TrianglesLieOnTheSurfaceAndFaceOut()
    {
        var shape = Sculpture.Sphere(6.3f).Move(new(.7f, .2f, -.4f));
        var ground = Block(shape, -2, 2);
        using var geometry = new SculptedGeometry(ground);
        for (int level = 0; level < SculptedGeometry.Levels; level++)
            foreach (var chunk in ground.Chunks.Where(c => ground.Look(c).Distances != null))
            {
                var mesh = Build(geometry, chunk, _ => level);
                float allowed = .5f * (1 << 2 * level) * .06f;
                foreach (var v in mesh.Vertices)
                {
                    var p = v.Position + ground.Origin(chunk);
                    Assert.InRange(shape.Distance(p), -allowed, allowed);
                    Assert.True(Vector3.Dot(v.Normal, Vector3.Normalize(p - new Vector3(.7f, .2f, -.4f))) > .99f);
                }
                foreach (var (a, b, c) in Triangles(mesh, ground.Origin(chunk)))
                    Assert.True(Vector3.Dot(Vector3.Cross(b - a, c - a), a - new Vector3(.7f, .2f, -.4f)) > -1e-5f);
            }
    }

    [Fact]
    public void AFlatFloorIsFlat()
    {
        var ground = Block(Sculpture.Below(3.3f), -1, 1);
        foreach (var (a, b, c) in ground.Triangles(new(0, 0, 0))) Assert.All(new[] { a, b, c }, p => Assert.Equal(3.3f, p.Y, 3e-4f));
    }

    [Fact]
    public void StreamingKeepsTheNearestChunksAndSkipsSolidOnes()
    {
        var ground = new SculptedGround(Sculpture.Below(0), .5f, 200);
        int missing = ground.Stream(default, 20, 3);
        // Three with a surface, and everything above and below on the way.
        Assert.Equal(3, ground.Chunks.Count(c => ground.Look(c).Distances != null));
        Assert.True(missing > 0);
        while (missing > 0)
        {
            int next = ground.Stream(default, 20, 3);
            Assert.True(next < missing);
            missing = next;
        }
        Assert.Contains(new GroundChunk(2, -1, 0), ground.Chunks);
        ground.Stream(new(100, 0, 0), 20);
        Assert.DoesNotContain(new GroundChunk(0, 0, 0), ground.Chunks);
        Assert.Throws<ArgumentException>(() => ground.Stream(default, 500));
    }

    [Fact]
    public void ChunksThatAreSkippedReallyHaveNoSurface()
    {
        var ground = new SculptedGround(Caves(), .5f);
        ground.Stream(default, 24);
        Assert.Contains(ground.Chunks, c => ground.Look(c).Distances == null);
        foreach (var chunk in ground.Chunks.Where(c => ground.Look(c).Distances == null))
            for (int i = 0; i < 17 * 17 * 17; i += 3)
            {
                var (distance, _) = ground.Sample(chunk.X * 16 + i % 17, chunk.Y * 16 + i / 17 % 17, chunk.Z * 16 + i / 289);
                Assert.Equal(ground.Look(chunk).Solid, distance < 0);
            }
    }

    [Fact]
    public void DigsReportWhatTheyRemoved()
    {
        var ground = Block(Sculpture.Below(0).As(1).Paint(Sculpture.Below(-3), 2), -2, 2);
        var dig = ground.Dig(Sculpture.Sphere(2).Move(new(0, -3, 0)));
        // A ball of radius 2 between two materials. The samples exactly on the border belong to the upper one.
        Assert.InRange(dig.Removed, 32.5f, 34.5f);
        Assert.InRange(dig.Of(2), 13, 17);
        Assert.Equal(dig.Removed, dig.Of(1) + dig.Of(2), 1e-2f);
        Assert.Equal([1, 2], dig.Materials);
        Assert.Equal(0, dig.Added);
        Assert.False(ground.IsSolid(new(0, -3, 0)));
        Assert.Equal((byte?)2, ground.MaterialAt(new(0, -5.2f, 0)));
        Assert.Equal(0, ground.Dig(Sculpture.Sphere(1.9f).Move(new(0, -3, 0))).Removed);

        var fill = ground.Fill(Sculpture.Sphere(1).Move(new(0, 4, 0)).As(5));
        Assert.InRange(fill.Added, 3.9f, 4.5f);
        Assert.Equal((byte?)5, ground.MaterialAt(new(0, 4.8f, 0)));
        AssertClosed(ground.Chunks.SelectMany(c => ground.Triangles(c)), Outside(-16, 16), "dug");

        // Bedrock stays.
        var hard = ground.Dig(Sculpture.Box(new(3, 20, 3)).Move(new(8, -4, 8)), yields: m => m != 2);
        Assert.Equal([1], hard.Materials);
        Assert.True(ground.IsSolid(new(8, -4, 8)) && !ground.IsSolid(new(8, -2, 8)));
        ground.Paint(Sculpture.Sphere(1).Move(new(-8, 0, -8)).As(9));
        Assert.Equal((byte?)9, ground.MaterialAt(new(-8, -.3f, -8)));
    }

    // Samples lie exactly on the walls of this box.
    [Fact]
    public void FillingAHoleAgainLeavesNoSlit()
    {
        var ground = Block(Sculpture.Below(3.2f), -1, 1);
        var hole = Sculpture.Box(new(4, 4, 4)).Move(new(0, -1, 0));
        ground.Dig(hole);
        Assert.Contains(ground.Chunks.SelectMany(c => ground.Triangles(c)), t => t.A.Y < 2);
        ground.Fill(hole);
        Assert.All(ground.Chunks.SelectMany(c => ground.Triangles(c)), t => Assert.Equal(3.2f, t.A.Y, 1e-3f));
    }

    [Fact]
    public void SmoothingTakesSpikesAway()
    {
        var ground = Block(Sculpture.Below(0).Join(Sculpture.Box(new(1, 3, 1))), -1, 1);
        float before = ground.Distance(new(0, 1, 0));
        for (int i = 0; i < 10; i++) ground.Smooth(Sculpture.Sphere(4));
        Assert.True(before < 0 && ground.Distance(new(0, 1, 0)) > 0);
        Assert.True(ground.IsSolid(new(0, -1, 0)));
    }

    // A hole across a corner of eight chunks, with every chunk evicted and loaded again in another order.
    [Fact]
    public void EditsSurviveEvictionReloadAndSaves()
    {
        var ground = Block(Caves(), -2, 2);
        ground.Dig(Sculpture.Sphere(2.2f).Rough(.4f, 1.5f), .3f);
        ground.Fill(Sculpture.Capsule(new(-7, -7, -7), new(-9, -9, -9), 1).As(6), .5f);
        // Deep in solid rock, where no chunk had samples.
        ground.Dig(Sculpture.Sphere(1).Move(new(100, 3, 3)));
        string Look(SculptedGround g) => string.Join(' ', g.Chunks.OrderBy(c => c.Order).SelectMany(c => g.Triangles(c)).Select(t => $"{t.A:R}{t.B:R}{t.C:R}"));
        var before = Look(ground);
        var save = ground.CaptureEdits();
        ground.Stream(new(500, 0, 0), 5);
        foreach (var chunk in ground.Chunks.ToArray()) ground.Unload(chunk);
        for (int i = 63; i >= 0; i--) ground.Load(new(i % 4 - 2, i / 4 % 4 - 2, i / 16 - 2));
        Assert.Equal(before, Look(ground));
        Assert.Equal(save, ground.CaptureEdits());

        // Into chunks that are resident already, and before loading them.
        var second = Block(Caves(), -2, 2);
        second.Dig(Sculpture.Sphere(3).Move(new(5, 5, 5)));
        second.RestoreEdits(save);
        Assert.Equal(before, Look(second));
        var third = new SculptedGround(Caves(), .5f);
        third.RestoreEdits(save);
        Assert.False(third.IsSolid(new(100, 3, 3)));
        for (int i = 0; i < 64; i++) third.Load(new(i % 4 - 2, i / 4 % 4 - 2, i / 16 - 2));
        Assert.Equal(before, Look(third));

        // A save of other ground changes nothing.
        var other = Block(Caves(4), -2, 2);
        var unchanged = Look(other);
        Assert.Throws<InvalidDataException>(() => other.RestoreEdits(save));
        Assert.Throws<InvalidDataException>(() => new SculptedGround(Caves(), .25f).RestoreEdits(save));
        Assert.Throws<InvalidDataException>(() => second.RestoreEdits(save.AsSpan(0, save.Length - 1)));
        Assert.Equal(unchanged, Look(other));
        Assert.Equal(before, Look(second));
    }

    [Fact]
    public void AnEditBeyondTheCapacityChangesNothing()
    {
        var ground = new SculptedGround(Sculpture.Below(0), .5f, editCapacity: 1);
        Assert.Throws<InvalidOperationException>(() => ground.Dig(Sculpture.Sphere(2)));
        Assert.Equal(0, ground.EditCount);
        ground.Dig(Sculpture.Sphere(.6f).Move(new(4, -4, 4)));
        Assert.Equal(1, ground.EditedChunks);
        Assert.Throws<ArgumentException>(() => ground.Dig(Sculpture.Everything));
        Assert.Throws<ArgumentException>(() => ground.Dig(Sculpture.Sphere(60)));
    }

    [Fact]
    public void RaysMeetTheSurface()
    {
        var ground = Block(Caves(), -2, 2);
        var random = new SeededRandom(9);
        int hits = 0;
        for (int i = 0; i < 500; i++)
        {
            var way = Vector3.Normalize(new(random.Value() - .5f, random.Value() - .5f, random.Value() - .5f));
            var from = new Vector3(3.5f, 0, 0);
            Assert.False(ground.IsSolid(from));
            if (!ground.Raycast(from, way, 40, out var hit)) continue;
            hits++;
            Assert.InRange(ground.Distance(hit.Position), -.2f, .2f);
            Assert.True(Vector3.Dot(hit.Normal, way) < 0);
            Assert.Contains(hit.Material, new byte[] { 1, 2, 3 });
            // Nothing solid before it.
            for (float t = 0; t < hit.Distance - .5f; t += .25f) Assert.True(ground.Distance(from + way * t) > -.12f);
        }
        Assert.True(hits > 450);
    }

    [Fact]
    public void FarChunksUseCoarserMeshes()
    {
        var ground = new SculptedGround(Sculpture.Below(0).Rough(.6f, 9, 2), .5f, 4000);
        ground.Stream(default, 60);
        using var geometry = new SculptedGeometry(ground);
        var scene = new Scene { LodPixelError = 2, ViewProjection = Matrix4x4.CreateLookAt(new(0, 3, 0), new(10, 2, 0), Vector3.UnitY) * Matrix4x4.CreatePerspectiveFieldOfView(1, 1.6f, .1f, 200) };
        int triangles = geometry.AppendVisible(scene, 1280, 800);
        var full = new Scene { LodPixelError = 0, ViewProjection = scene.ViewProjection };
        Assert.InRange(triangles, 1, geometry.AppendVisible(full, 1280, 800) / 2);
        // A still camera keeps its meshes.
        var again = new Scene { LodPixelError = 0, ViewProjection = scene.ViewProjection };
        geometry.AppendVisible(again, 1280, 800);
        Assert.Equal(full.Batches.Select(b => b.Mesh), again.Batches.Select(b => b.Mesh));
        ground.Dig(Sculpture.Sphere(1).Move(new(6, 0, 0)));
        var dug = new Scene { LodPixelError = 0, ViewProjection = scene.ViewProjection };
        geometry.AppendVisible(dug, 1280, 800);
        Assert.InRange(dug.Batches.Count(b => !full.Batches.Any(f => f.Mesh == b.Mesh)), 1, 8);
    }
}
