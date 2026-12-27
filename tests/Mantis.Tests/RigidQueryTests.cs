using System.Numerics;
using Mantis.Core;
using Mantis.TestSupport;
using Xunit;

namespace Mantis.Tests;

// PHYS-06. Queries against searches that share no code with them, on random worlds.
public class RigidQueryTests
{
    private const float Slop = RigidWorld.LinearSlop;

    private static float Next(Random random, float min, float max) => min + (max - min) * random.NextSingle();
    private static Vector3 Place(Random random, float half) => new(Next(random, -half, half), Next(random, -half, half), Next(random, -half, half));
    private static Quaternion Turn(Random random) =>
        Quaternion.Normalize(new(Next(random, -1, 1), Next(random, -1, 1), Next(random, -1, 1), Next(random, -1, 1)));

    private static ConvexHull Stone(Random random)
    {
        while (true)
        {
            var cloud = new Vector3[12];
            for (int i = 0; i < cloud.Length; i++) cloud[i] = Place(random, .8f);
            // The hull builder gives up on a few clouds with nearly flat corners.
            try { return ConvexHull.FromPoints(cloud); }
            catch (ArgumentException) { }
        }
    }

    private static RigidShape Shape(Random random, Vector3 at = default)
    {
        float Size() => Next(random, .15f, .8f);
        switch (random.Next(5))
        {
            case 0: return RigidShape.Sphere(Size(), at);
            case 1: return RigidShape.Capsule(Size(), Next(random, .1f, .5f), at, Turn(random));
            case 2: return RigidShape.Cylinder(Size(), Size(), at, Turn(random));
            case 3: return RigidShape.Box(new(Size(), Size(), Size()), at, Turn(random));
            default:
                return RigidShape.Convex(Stone(random), at, Turn(random));
        }
    }

    private sealed record Item(RigidMotion Motion, RigidShape[] Shapes, Vector3 Position, Quaternion Rotation, int Layer);

    private static Item[] Items(Random random, int count, float half) => [.. Enumerable.Range(0, count).Select(i => new Item(
        (RigidMotion)random.Next(3), i % 4 == 0 ? [Shape(random), Shape(random, Place(random, .6f))] : [Shape(random)],
        Place(random, half), Turn(random), random.Next(4)))];

    private static RigidWorld World(params Item[] items)
    {
        var world = new RigidWorld(Vector3.Zero);
        foreach (var i in items) world.Add(i.Motion, i.Shapes, i.Position, i.Rotation, layer: i.Layer);
        return world;
    }

    // The farthest a shape reaches along a direction, and how deep a point lies inside it.
    private static float Support(in RigidShape s, Vector3 position, Quaternion rotation, Vector3 direction)
    {
        var turn = rotation * s.Rotation;
        var local = Vector3.Transform(direction, Quaternion.Conjugate(turn));
        float most = s.Hull is null ? s.HalfLength * MathF.Abs(local.Y) : float.NegativeInfinity;
        if (s.Hull is not null)
            foreach (var p in s.Hull.Points) most = MathF.Max(most, Vector3.Dot(p, local));
        return most + s.Radius + Vector3.Dot(position + Vector3.Transform(s.Position, rotation), direction);
    }

    private static float Depth(in RigidShape s, Vector3 position, Quaternion rotation, Vector3 point)
    {
        var p = Vector3.Transform(point - position - Vector3.Transform(s.Position, rotation), Quaternion.Conjugate(rotation * s.Rotation));
        if (s.Hull is null) return s.Radius - Vector3.Distance(p, new(0, Math.Clamp(p.Y, -s.HalfLength, s.HalfLength), 0));
        float depth = float.PositiveInfinity;
        for (int f = 0; f < s.Hull.FaceCount; f++)
        {
            var face = s.Hull.Face(f, out var normal);
            depth = MathF.Min(depth, Vector3.Dot(normal, s.Hull.Points[face[0]] - p));
        }
        return depth;
    }

    [Fact]
    public void RaysFindWhatAMarchAlongThemFinds()
    {
        var random = new Random(548);
        int hits = 0;
        for (int round = 0; round < 1500; round++)
        {
            var item = Items(random, 2, 0)[1] with { Position = Place(random, 1) };
            var world = World(item);
            var from = Place(random, 4);
            var to = from + 1.6f * (item.Position + Place(random, .7f) - from);
            const int steps = 2000;
            if (Depth(item.Shapes[0], item.Position, item.Rotation, from) > -.01f) continue;
            float first = -1, most = float.NegativeInfinity;
            for (int i = 0; i <= steps && first < 0; i++)
            {
                float depth = Depth(item.Shapes[0], item.Position, item.Rotation, Vector3.Lerp(from, to, (float)i / steps));
                most = MathF.Max(most, depth);
                if (depth >= 0) first = (float)i / steps;
            }
            bool found = world.CastRay(from, to, out var hit);
            if (first < 0)
            {
                // A ray may graze a shape between two steps.
                Assert.True(!found || most > -.01f, $"{round}: {hit} but the march stays {most} away");
                continue;
            }
            hits++;
            Assert.True(found, $"{round}: missed at {first}");
            Assert.InRange(hit.Fraction, first - 1.1f / steps, first + 1e-4f);
            Assert.InRange(Depth(item.Shapes[0], item.Position, item.Rotation, hit.Point), -1e-3f, 1e-3f);
            Assert.True(Vector3.Dot(hit.Normal, to - from) <= 0);
            Assert.Equal(1, hit.Normal.Length(), 4);
        }
        Assert.True(hits > 200, $"{hits}");
    }

    [Fact]
    public void OverlapsAgreeWithSampledPointsAndSeparatingDirections()
    {
        var random = new Random(549);
        int overlaps = 0, apart = 0;
        for (int round = 0; round < 3000; round++)
        {
            var item = Items(random, 2, 0)[1];
            var asked = Shape(random);
            var at = Place(random, 1.4f);
            var turn = Turn(random);
            var shape = item.Shapes[0];
            bool found = World(item).Overlaps(asked, at, turn);

            // The gap in the best of many directions, polished around the best one.
            float gap = float.NegativeInfinity;
            var best = Vector3.UnitY;
            for (int i = 0; i < 900; i++)
            {
                float spread = i < 300 ? 0 : .5f * MathF.Pow(.99f, i - 300);
                var way = Vector3.Normalize(i < 300 ? Place(random, 1) : best + Place(random, spread));
                float g = -Support(asked, at, turn, -way) - Support(shape, item.Position, item.Rotation, way);
                if (g > gap) (gap, best) = (g, way);
            }
            // The search only finds lower bounds of the gap, so near the threshold it proves nothing.
            if (gap > -Slop + 1e-4f)
            {
                Assert.False(found, $"{round}: reported an overlap across a gap of {gap}");
                apart++;
            }
            else if (gap < -.03f)
            {
                Assert.True(found, $"{round}: missed an overlap of {gap}, {shape.Kind} and {asked.Kind}");
                overlaps++;
            }
        }
        Assert.True(overlaps > 500 && apart > 500, $"{overlaps} {apart}");
    }

    [Fact]
    public void MovingShapesStopWhereTheyStartToOverlap()
    {
        var random = new Random(550);
        int hits = 0;
        for (int round = 0; round < 1500; round++)
        {
            var world = World(Items(random, 2, 0)[1]);
            var asked = Shape(random);
            Vector3 from = Place(random, 4), to = Place(random, 1.5f) * 1.5f;
            var turn = Turn(random);
            if (world.Overlaps(asked, from, turn)) continue;
            bool found = world.CastShape(asked, from, to, out var hit, turn);
            int first = -1;
            for (int i = 0; i <= 400 && first < 0; i++)
                if (world.Overlaps(asked, Vector3.Lerp(from, to, i / 400f), turn)) first = i;
            if (first >= 0)
            {
                hits++;
                Assert.True(found, $"{round}: missed at {first}");
                Assert.True(hit.Fraction <= first / 400f, $"{round}: {hit.Fraction} after {first / 400f}");
            }
            if (!found) continue;
            // Free all the way there, and touching on arrival.
            Assert.False(world.Overlaps(asked, Vector3.Lerp(from, to, hit.Fraction), turn), $"{round}");
            var item = world[0];
            var on = Vector3.Lerp(from, to, hit.Fraction);
            Assert.InRange(Depth(asked, on, turn, hit.Point), -2e-3f, 2e-3f);
            Assert.InRange(-Support(asked, on, turn, -hit.Normal) - Vector3.Dot(hit.Point, hit.Normal), -1e-3f, 1e-3f);
        }
        Assert.True(hits > 300, $"{hits}");
    }

    [Fact]
    public void SweptBoxesIncludeEveryContactAlongTheWay()
    {
        var random = new Random(4321);
        for (int i = 0; i < 10000; i++)
        {
            Vector3 from = Place(random, 500), delta = Place(random, 1000);
            var size = Vector3.Abs(Place(random, 4));
            float t = i % 3 == 0 ? 0 : i % 3 == 1 ? 1 : random.NextSingle();
            // The moving upper corner touches the stationary lower corner.
            var corner = from + size + t * delta;
            var path = BoxSweep.Move(from - size, from + size, delta, Slop);
            Assert.False(path.Misses(corner, corner + Vector3.One));
        }
        var diagonal = BoxSweep.Move(-Vector3.One, Vector3.One, new(100, 0, 100), Slop);
        Assert.True(diagonal.Misses(new(90, 0, 10), new(91, 1, 11)));
    }

    [Fact]
    public void ObliqueCastsFollowARotatedMeshAllTheWayToItsEdges()
    {
        const int side = 32;
        var vertices = new Vector3[(side + 1) * (side + 1)];
        var indices = new List<int>();
        for (int z = 0; z <= side; z++)
        for (int x = 0; x <= side; x++)
        {
            int a = z * (side + 1) + x, b = a + side + 1;
            vertices[a] = new(x, 0, z);
            if (x < side && z < side) indices.AddRange([a, b, a + 1, a + 1, b, b + 1]);
        }
        var world = new RigidWorld();
        var rotation = Quaternion.CreateFromYawPitchRoll(.75f, -.4f, .2f);
        var origin = new Vector3(-11, 5, 30);
        world.Add(RigidMotion.Static, [RigidShape.Triangles(new(vertices, [.. indices]))], origin, rotation);
        var offset = new Vector3(.25f, .5f, -1);
        var ball = RigidShape.Sphere(.5f, offset);
        Vector3 Place(Vector3 v) => origin + Vector3.Transform(v, rotation) - offset;
        for (int i = 0; i < side; i++)
        {
            var point = new Vector3(.1f + i, 0, side - i - .1f);
            var from = Place(point + new Vector3(-20, 5.5f, 14));
            var to = Place(point + new Vector3(20, -4.5f, -14));
            Assert.True(world.CastShape(ball, from, to, out var hit));
            Assert.InRange(hit.Fraction, .4999f, .5001f);
            Assert.InRange(Vector3.Distance(Place(point) + offset, hit.Point), 0, .002f);
        }
    }

    // Every body alone in a world of its own, so no search structure and no order is involved.
    [Fact]
    public void AnswersMatchASearchOverEveryBody()
    {
        var random = new Random(551);
        var hits = new List<RigidRayHit>();
        var bodies = new List<int>();
        int found = 0;
        for (int round = 0; round < 8; round++)
        {
            var items = Items(random, 150, 9);
            var world = World(items);
            var alone = items.Select(i => World(i)).ToArray();
            for (int step = 0; step < 4; step++)
            {
                for (int q = 0; q < 40; q++)
                {
                    var filter = new RigidFilter { Layers = q % 3 == 0 ? RigidFilter.Only(1, 3) : uint.MaxValue, Static = q % 5 != 1, Dynamic = q % 5 != 2, Except = q % 7 == 0 ? q : -1 };
                    bool Sees(int i) => i != filter.Except && (filter.Layers >> items[i].Layer & 1) != 0 &&
                        (items[i].Motion != RigidMotion.Static || filter.Static) && (items[i].Motion != RigidMotion.Dynamic || filter.Dynamic) && world[i].Enabled;
                    Vector3 from = Place(random, 9), to = Place(random, 9);
                    var asked = Shape(random);
                    var turn = Turn(random);
                    RigidRayHit[] rays = [.. alone.SelectMany((w, i) => Sees(i) && w.CastRay(from, to, out var h) ? new[] { h with { Body = i } } : []).OrderBy(h => h.Fraction)];
                    RigidRayHit[] casts = [.. alone.SelectMany((w, i) => Sees(i) && w.CastShape(asked, from, to, out var h, turn) ? new[] { h with { Body = i } } : []).OrderBy(h => h.Fraction)];
                    int[] over = [.. Enumerable.Range(0, items.Length).Where(i => Sees(i) && alone[i].Overlaps(asked, from, turn))];
                    Assert.Equal(rays.Length, world.CastRayAll(from, to, hits, filter));
                    Assert.Equal(rays, hits);
                    Assert.Equal(rays.Length > 0, world.CastRay(from, to, out var first, filter));
                    Assert.Equal(rays.Length > 0, world.TestRay(from, to, filter));
                    if (rays.Length > 0) Assert.Equal(rays[0], first);
                    Assert.Equal(casts.Length, world.CastShapeAll(asked, from, to, hits, turn, filter));
                    Assert.Equal(casts, hits);
                    Assert.Equal(casts.Length > 0, world.CastShape(asked, from, to, out first, turn, filter));
                    Assert.Equal(casts.Length > 0, world.TestShape(asked, from, to, turn, filter));
                    if (casts.Length > 0) Assert.Equal(casts[0], first);
                    Assert.Equal(over.Length, world.Overlap(asked, from, bodies, turn, filter));
                    Assert.Equal(over.Length > 0, world.Overlaps(asked, from, turn, filter));
                    Assert.Equal(over, bodies);
                    found += rays.Length + casts.Length + over.Length;
                }
                // Move some bodies, take some away, and ask again.
                for (int k = 0; k < 30; k++)
                {
                    int id = random.Next(items.Length);
                    var (p, r) = (Place(random, 9), Turn(random));
                    world.SetPose(id, p, r);
                    alone[id].SetPose(0, p, r);
                    if (k < 5) world.SetEnabled(id, !world[id].Enabled);
                }
            }
        }
        Assert.True(found > 1500, $"{found}");
    }

    [Fact]
    public void ATestStopsAtAnyHitButACastBreaksTiesInBodyAndShapeOrder()
    {
        var world = new RigidWorld(Vector3.Zero);
        var box = RigidShape.Box(new(.5f));
        var ball = RigidShape.Sphere(.25f);
        var end = new Vector3(10, 0, 0);
        int far = world.Add(RigidMotion.Static, [box], new(8, 0, 0));
        int near = world.Add(RigidMotion.Static, [box, box], new(2, 0, 0));
        int other = world.Add(RigidMotion.Dynamic, [box], new(2, 0, 0));
        var hits = new List<RigidRayHit>();
        foreach (var from in new[] { Vector3.Zero, new Vector3(2, 0, 0) })
        {
            Assert.True(world.TestShape(ball, from, end));
            Assert.True(world.CastShape(ball, from, end, out var first));
            Assert.Equal((near, 0), (first.Body, first.Shape));
            Assert.Equal(3, world.CastShapeAll(ball, from, end, hits));
            Assert.Equal(first, hits[0]);
            Assert.Equal([near, other, far], hits.Select(h => h.Body));
        }
        // Rays skip a containing shape and a surface exactly at the end. Sweeps can start inside.
        var inside = new Vector3(2, 0, 0);
        Assert.False(world.TestRay(inside, new(7.5f, 0, 0)));
        Assert.True(world.TestRay(inside, end));
        Assert.False(world.TestRay(inside, end, new() { Except = far }));
        Assert.True(world.TestShape(ball, inside, inside));
        Assert.False(world.TestShape(ball, default, default));
        Assert.False(world.CastShape(ball, default, default, out var miss));
        Assert.Equal(new RigidRayHit(-1, 1, default, default), miss);
        Assert.Throws<ArgumentException>(() => world.TestRay(new(float.NaN), default));
        Assert.Throws<ArgumentException>(() => world.TestShape(default, default, end));
    }

    [Fact]
    public void QueriesSeeMeshesTerrainAndTriggers()
    {
        var world = new RigidWorld();
        // A roof with its ridge along Z at height 2.
        var roof = new TriangleMesh([new(-2, 0, -3), new(-2, 0, 3), new(0, 2, 3), new(0, 2, -3), new(2, 0, 3), new(2, 0, -3)], [0, 1, 2, 0, 2, 3, 3, 2, 4, 3, 4, 5]);
        int house = world.Add(RigidMotion.Static, [RigidShape.Triangles(roof)], new(10, 0, 0));
        var land = new Terrain((x, z) => -1, 1);
        land.Stream(Vector2.Zero, 30);
        int ground = world.AddTerrain(land);
        int gate = world.AddTrigger([RigidShape.Box(new(1, 1, .01f))], new(0, 1, 0));

        Assert.True(world.CastRay(new(9, 5, .5f), new(9, -5, .5f), out var hit));
        Assert.Equal(house, hit.Body);
        Assert.Equal(1, hit.Point.Y, 4);
        Assert.Equal(-.70711f, hit.Normal.X, 4);
        // A ray on the ridge and one through the seam between two triangles.
        Assert.True(world.CastRay(new(10, 5, 1), new(10, -5, 1), out hit) && hit.Body == house && MathF.Abs(hit.Point.Y - 2) < 1e-4f);
        Assert.True(world.CastRay(new(9, 5, 0), new(9, -5, 0), out hit) && hit.Body == house);
        // From behind the mesh is open.
        Assert.False(world.CastRay(new(10, .5f, 0), new(10, 5, 0), out _));
        Assert.False(world.TestRay(new(10, .5f, 0), new(10, 5, 0)));
        Assert.True(world.TestRay(new(9, 5, 0), new(9, 0, 0)));
        Assert.True(world.TestRay(new(-5, 5, 0), new(-5, -5, 0)));
        Assert.True(world.TestShape(RigidShape.Sphere(.5f), new(10, 5, 0), new(10, 0, 0)));
        Assert.True(world.TestShape(RigidShape.Sphere(.5f), new(-5, 5, 0), new(-5, -5, 0)));
        Assert.True(world.CastRay(new(-5, 5, 0), new(-5, -5, 0), out hit) && hit.Body == ground);

        // A ball that falls onto the ridge, and one onto the slope.
        Assert.True(world.CastShape(RigidShape.Sphere(.5f), new(10, 5, 0), new(10, 0, 0), out hit));
        Assert.Equal(.5f, hit.Fraction, 3);
        Assert.Equal(1, hit.Normal.Y, 4);
        Assert.True(world.CastShape(RigidShape.Sphere(.5f), new(9, 5, 1), new(9, 0, 1), out hit));
        Assert.Equal((5 - 1 - .5f * MathF.Sqrt(2)) / 5, hit.Fraction, 3);
        // A box slides along the ground without catching on a seam, until the roof stops it.
        Assert.True(world.CastShape(RigidShape.Box(new(.5f)), new(-10.3f, -.5f, .2f), new(20, -.5f, .2f), out hit));
        Assert.Equal(house, hit.Body);
        Assert.True(world.CastShape(RigidShape.Box(new(.5f)), new(-10.3f, 3, .2f), new(-10.3f, -9, .2f), out hit));
        Assert.Equal((ground, .29166f), (hit.Body, MathF.Round(hit.Fraction, 5)), (a, b) => a.Item1 == b.Item1 && MathF.Abs(a.Item2 - b.Item2) < 1e-4f);

        Assert.False(world.Overlaps(RigidShape.Box(new(.5f)), new(-5, -.5f, 0)));
        Assert.True(world.Overlaps(RigidShape.Box(new(.5f)), new(-5, -.52f, 0)));
        Assert.True(world.Overlaps(RigidShape.Capsule(.5f, .2f), new(10, 2.5f, 0)));
        Assert.False(world.Overlaps(RigidShape.Capsule(.5f, .2f), new(10, 2.75f, 0)));

        Assert.False(world.CastRay(new(0, 1, 5), new(0, 1, -5), out _));
        Assert.True(world.CastRay(new(0, 1, 5), new(0, 1, -5), out hit, new() { Triggers = true }));
        Assert.Equal(gate, hit.Body);
        Assert.False(world.TestRay(new(0, 1, 5), new(0, 1, -5)));
        Assert.True(world.TestRay(new(0, 1, 5), new(0, 1, -5), new() { Triggers = true }));
        Assert.False(world.TestShape(RigidShape.Sphere(.5f), new(0, 1, 5), new(0, 1, -5)));
        Assert.True(world.TestShape(RigidShape.Sphere(.5f), new(0, 1, 5), new(0, 1, -5), filter: new() { Triggers = true }));
        Assert.False(world.CastRay(new(0, 1, 5), new(0, 1, -5), out _, default(RigidFilter)));
        Assert.Throws<ArgumentException>(() => world.Overlaps(RigidShape.Triangles(roof), default));
        Assert.Throws<ArgumentException>(() => world.CastRay(new(float.NaN), default, out _));
    }

    [Fact]
    public void AShapeOnAFloorSlidesButDoesNotSink()
    {
        var world = new RigidWorld();
        world.Add(RigidMotion.Static, [RigidShape.Box(new(10, .5f, 10))], new(0, -.5f, 0));
        int wall = world.Add(RigidMotion.Static, [RigidShape.Box(new(.5f, 2, 10))], new(5, 2, 0));
        foreach (var shape in new[] { RigidShape.Box(new(.5f)), RigidShape.Sphere(.5f), RigidShape.Capsule(.25f, .25f), RigidShape.Cylinder(.5f, .5f) })
            foreach (float sunk in new[] { 0, .003f })
            {
                Assert.True(world.CastShape(shape, new(0, .5f - sunk, 0), new(10, .5f - sunk, 0), out var hit));
                Assert.Equal(wall, hit.Body);
                Assert.InRange(hit.Fraction, .3f, .48f);
                Assert.True(world.CastShape(shape, new(0, .5f - sunk, 0), new(1, 0, 0), out hit) && hit is { Body: 0, Fraction: < .001f });
                Assert.False(world.CastShape(shape, new(0, .5f - sunk, 0), new(0, 9, 0), out _));
            }
        // Deep inside, whichever way it moves.
        Assert.True(world.CastShape(RigidShape.Box(new(.5f)), new(0, .3f, 0), new(0, 9, 0), out var inside));
        Assert.Equal((0, 0f, Vector3.UnitY), (inside.Body, inside.Fraction, inside.Normal));
    }

    [Fact]
    public void AskingChangesNothing()
    {
        RigidStress a = RigidStress.Create("hulls"), b = RigidStress.Create("hulls");
        var hits = new List<RigidRayHit>();
        for (int i = 0; i < 200; i++)
        {
            a.Step();
            b.Step();
            b.World.CastRayAll(new(-5, 1, i * .02f - 2), new(5, 1, 0), hits);
            b.World.CastShapeAll(RigidShape.Box(new(.4f)), new(0, 6, 0), new(i * .01f, 0, 0), hits);
            b.World.Overlaps(RigidShape.Capsule(1, .3f), new(0, 1, 0));
        }
        Assert.Equal(a.World.Digest(), b.World.Digest());
        Assert.Equal(a.World.Save(), b.World.Save());
    }
}
