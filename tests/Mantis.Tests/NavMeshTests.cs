using System.Numerics;
using Mantis.Core;
using Xunit;

namespace Mantis.Tests;

public class NavMeshTests
{
    private static readonly NavBody Body = new(new(.3f, .9f, .3f), .3f);
    private static PhysicsBox Box(float x0, float y0, float z0, float x1, float y1, float z1) =>
        PhysicsBox.FromBounds(new(x0, y0, z0), new(x1, y1, z1));
    private static PhysicsBox Floor(float half) => Box(-half, -1, -half, half, 0, half);

    private static bool Overlaps(PhysicsBox solid, Vector3 feet, Vector3 half, float slack = 1e-3f)
    {
        var center = feet + Vector3.UnitY * half.Y;
        var gap = Vector3.Abs(center - solid.Center) - solid.HalfSize - half;
        return gap.X < -slack && gap.Y < -slack && gap.Z < -slack;
    }

    [Fact]
    public void ThePathTouchesTheCornersOfAWallGrownByTheBody()
    {
        var mesh = new NavMesh(Body, [Floor(10), Box(-1, 0, -4, 1, 2, 4)]);
        var path = mesh.FindPath(new(-5, 0, 1), new(5, 0, 1))!;
        Assert.True(path.Complete);
        Assert.Equal([new(-5, 0, 1), new(-1.3f, 0, 4.3f), new(1.3f, 0, 4.3f), new(5, 0, 1)], path.Points);
        Assert.Equal(2 * MathF.Sqrt(3.7f * 3.7f + 3.3f * 3.3f) + 2.6f, path.Length, 4);
        Assert.False(mesh.Walkable(new(-5, 0, 1), new(5, 0, 1)));
        Assert.True(mesh.Walkable(new(-5, 0, 4.3f), new(5, 0, 4.3f)));
    }

    [Theory]
    [InlineData(1.79f, false)]
    [InlineData(1.8f, true)]
    public void ALowBeamBlocksABodyThatDoesNotFitUnderIt(float clearance, bool open)
    {
        var mesh = new NavMesh(Body, [Floor(4), Box(-1, clearance, -5, 1, 3, 5)]);
        Assert.Equal(open, mesh.FindPath(new(-3, 0, 0), new(3, 0, 0))!.Complete);
    }

    [Fact]
    public void ANarrowGapFitsOnlyASmallerBody()
    {
        PhysicsBox[] solids = [Floor(5), Box(-.1f, 0, -6, .1f, 2, -.35f), Box(-.1f, 0, .35f, .1f, 2, 6)];
        Assert.True(new NavMesh(Body, solids).FindPath(new(-3, 0, 2), new(3, 0, 2))!.Complete);
        var blocked = new NavMesh(new(new(.4f, .9f, .4f)), solids).FindPath(new(-3, 0, 2), new(3, 0, 2))!;
        Assert.False(blocked.Complete);
        // The route ends as close to the goal as the body can stand.
        Assert.Equal(new(-.5f, 0, 2), blocked.Points[^1]);
    }

    [Fact]
    public void StairsAndRampsConnectFloorsWithinTheStepHeight()
    {
        // Two floors: stairs up at one end, a ramp at the other. The upper floor also covers the lower one.
        PhysicsBox[] solids = [Floor(12), Box(0, 2.2f, -4, 6, 2.4f, 4),
            .. Enumerable.Range(1, 8).Select(i => Box(-3 + i * .3f, 0, -1, 6, i * .3f, 1))];
        var mesh = new NavMesh(Body, solids[..2]);
        Assert.False(mesh.FindPath(new(-6, 0, 0), new(3, 2.4f, 3))!.Complete);
        mesh = new(Body, solids);
        var stairs = mesh.FindPath(new(-6, 0, 0), new(3, 2.4f, 3))!;
        Assert.True(stairs.Complete);
        Assert.Equal(2.4f, stairs.Points[^1].Y);
        // Below the upper floor there is another place with the same X and Z.
        Assert.Equal(0, mesh.FindPath(new(-6, 0, 3), new(3, 0, 3))!.Points[^1].Y);
        Assert.False(new NavMesh(new(Body.HalfSize, .25f), solids).FindPath(new(-6, 0, 0), new(3, 2.4f, 3))!.Complete);

        WalkRamp[] ramps = [new(new(-5, 2), new(0, 4), 0, new(.48f, 0))];
        var ramped = new NavMesh(Body, solids[..2], ramps).FindPath(new(-6, 0, 3), new(3, 2.4f, 3))!;
        Assert.True(ramped.Complete);
        // The side of the ramp is not an entrance.
        Assert.Contains(new NavMesh(Body, solids[..2], ramps).FindPath(new(-1, 0, 0), new(3, 2.4f, 3))!.Points, p => p.X <= -4.9f);
    }

    [Fact]
    public void BreakingAWallAndClosingAGateReroutes()
    {
        PhysicsBox floor = Floor(20), wall = Box(-.2f, 0, -20, .2f, 3, 10), panel = Box(-.2f, 0, -12, .2f, 3, -10);
        PhysicsBox end = Box(-.2f, 0, 12, .2f, 3, 20), gate = Box(-.2f, 0, 10, .2f, 3, 12);
        PhysicsBox low = Box(-.2f, 0, -20, .2f, 3, -12), high = Box(-.2f, 0, -10, .2f, 3, 10);
        var mesh = new NavMesh(Body, [floor, wall, end], tileSize: 5);
        int built = mesh.TilesBuilt, version = mesh.Version;
        Vector3 from = new(-8, 0, -11), to = new(8, 0, -11);
        var before = mesh.FindPath(from, to)!;
        Assert.Contains(before.Points, p => p.Z >= 10.3f);

        mesh.Update(panel, [floor, low, high, end]);
        var shortcut = mesh.FindPath(from, to)!;
        Assert.Equal(16, shortcut.Length, 4);
        Assert.NotEqual(version, mesh.Version);
        Assert.InRange(mesh.TilesBuilt - built, 1, 4); // Of 81.

        int door = mesh.AddObstacle(gate);
        Assert.Equal(16, mesh.FindPath(from, to)!.Length, 4);
        int hole = mesh.AddObstacle(panel);
        Assert.False(mesh.FindPath(from, to)!.Complete);
        mesh.RemoveObstacle(door);
        Assert.Equal(before.Points, mesh.FindPath(from, to)!.Points);
        mesh.MoveObstacle(hole, gate);
        Assert.Equal(shortcut.Points, mesh.FindPath(from, to)!.Points);
        version = mesh.Version;
        mesh.MoveObstacle(hole, gate);
        mesh.Update(panel, [floor, low, high, end]);
        Assert.Equal(version, mesh.Version);
    }

    [Fact]
    public void AStartInsideAnObstacleLeavesAtTheNearestEdge()
    {
        var mesh = new NavMesh(Body, [Floor(5)]);
        mesh.AddObstacle(Box(-1, 0, -1, 1, 3, 1));
        Assert.Equal(new(1.3f, 0, 0), mesh.FindPath(new(.9f, 0, 0), new(4, 0, 0))!.Points[0]);
        Assert.Null(mesh.FindPath(new(40, 0, 0), new(4, 0, 0)));
    }

    [Fact]
    public void ABrokenVoxelWallOpensAPath()
    {
        var world = new VoxelWorld(.5f);
        for (int z = -8; z < 8; z++)
            for (int x = -8; x < 8; x++)
            {
                world.Set(x, -1, z, 1);
                for (int y = 0; x == 0 && y < 5; y++) world.Set(x, y, z, 1);
            }
        var solids = new List<PhysicsBox>();
        world.Query(new(Vector3.Zero, new(20)), solids);
        var mesh = new NavMesh(Body, solids.ToArray(), tileSize: 4);
        Assert.False(mesh.FindPath(new(-3, 0, 0), new(3, 0, 0))!.Complete);
        for (int z = 1; z < 4; z++)
            for (int y = 0; y < 4; y++) world.Set(0, y, z, 0);
        var changed = Box(0, 0, .5f, .5f, 2, 2);
        var (min, max) = mesh.UpdateBounds(changed);
        solids.Clear();
        world.Query(Box(min.X, -5, min.Y, max.X, 5, max.Y), solids);
        mesh.Update(changed, solids.ToArray());
        Assert.True(mesh.FindPath(new(-3, 0, 0), new(3, 0, 0))!.Complete);
    }

    // Shortest route over the corners of the grown boxes, checked pair by pair.
    private static float Oracle(PhysicsBox[] walls, Vector2 from, Vector2 to, float half)
    {
        const float inset = 1e-4f;
        var grown = walls.Select(w => (Min: new Vector2(w.Min.X, w.Min.Z) - new Vector2(.3f), Max: new Vector2(w.Max.X, w.Max.Z) + new Vector2(.3f))).ToArray();
        bool Free(Vector2 p) => MathF.Abs(p.X) <= half && MathF.Abs(p.Y) <= half &&
            !grown.Any(g => p.X > g.Min.X + inset && p.X < g.Max.X - inset && p.Y > g.Min.Y + inset && p.Y < g.Max.Y - inset);
        List<Vector2> points = [from, to, .. grown.SelectMany(g => new[] { g.Min, g.Max, new(g.Min.X, g.Max.Y), new(g.Max.X, g.Min.Y) }).Where(Free)];
        bool Clear(Vector2 a, Vector2 b)
        {
            foreach (var g in grown)
            {
                double t0 = 0, t1 = 1;
                bool miss = false;
                for (int axis = 0; axis < 2 && !miss; axis++)
                {
                    double d = (double)b[axis] - a[axis], lo = g.Min[axis] + inset - (double)a[axis], hi = g.Max[axis] - inset - (double)a[axis];
                    if (Math.Abs(d) < 1e-9) miss = lo >= 0 || hi <= 0;
                    else (t0, t1) = (Math.Max(t0, Math.Min(lo / d, hi / d)), Math.Min(t1, Math.Max(lo / d, hi / d)));
                }
                if (!miss && t0 < t1) return false;
            }
            return true;
        }
        var cost = points.Select(_ => float.PositiveInfinity).ToArray();
        var done = new bool[points.Count];
        cost[0] = 0;
        while (true)
        {
            int n = -1;
            for (int i = 0; i < cost.Length; i++)
                if (!done[i] && float.IsFinite(cost[i]) && (n < 0 || cost[i] < cost[n])) n = i;
            if (n is -1 or 1) return cost[1];
            done[n] = true;
            for (int i = 0; i < cost.Length; i++)
                if (!done[i] && cost[n] + Vector2.Distance(points[n], points[i]) is var c && c < cost[i] && Clear(points[n], points[i])) cost[i] = c;
        }
    }

    private static PhysicsBox[] Clutter(Random random, int count, bool grid) => [.. Enumerable.Range(0, count).Select(_ =>
    {
        // Half of the worlds align to a grid, where many corners lie on one line and many routes tie.
        float Next(float min, float max) => grid ? MathF.Round(min + random.NextSingle() * (max - min)) : min + random.NextSingle() * (max - min);
        float x = Next(-9, 9), z = Next(-9, 9);
        return Box(x, 0, z, x + Next(1, 5), 3, z + Next(1, 5));
    })];

    [Fact]
    public void PathsMatchAnExhaustiveSearchInRandomWorlds()
    {
        int reached = 0;
        for (int seed = 0; seed < 120; seed++)
        {
            var random = new Random(seed);
            var walls = Clutter(random, 4 + seed % 16, seed % 2 == 0);
            var mesh = new NavMesh(Body, [Floor(9.7f), .. walls], tileSize: 3 + seed % 5);
            for (int i = 0; i < 6; i++)
            {
                Vector3 from = new(random.NextSingle() * 18 - 9, 0, random.NextSingle() * 18 - 9), to = new(random.NextSingle() * 18 - 9, 0, random.NextSingle() * 18 - 9);
                if (walls.Any(w => Overlaps(w, from, Body.HalfSize, 0) || Overlaps(w, to, Body.HalfSize, 0))) continue;
                var path = mesh.FindPath(from, to)!;
                float expected = Oracle(walls, new(from.X, from.Z), new(to.X, to.Z), 10);
                Assert.True(path.Complete == float.IsFinite(expected), $"seed {seed} pair {i}: {path} expected {expected}");
                if (!path.Complete) continue;
                reached++;
                Assert.True(MathF.Abs(path.Length - expected) < .002f, $"seed {seed} pair {i}: {path.Length} expected {expected}");
                Assert.Equal(path.Length, path.Points.Zip(path.Points.Skip(1), Vector3.Distance).Sum(), .001f);
                for (int p = 1; p < path.Points.Count; p++) Assert.True(mesh.Walkable(path.Points[p - 1], path.Points[p]), $"seed {seed}");
            }
        }
        Assert.True(reached > 300, $"{reached}");
    }

    [Fact]
    public void LocalUpdatesEqualAFreshBuild()
    {
        for (int seed = 0; seed < 30; seed++)
        {
            var random = new Random(seed);
            var walls = Clutter(random, 14, seed % 2 == 0).ToList();
            var mesh = new NavMesh(Body, [Floor(14), .. walls], tileSize: 4);
            for (int i = 0; i < 6; i++)
            {
                var old = walls[i];
                if (i % 2 == 0) walls.RemoveAt(i);
                else old = walls[i] = old with { Center = old.Center + new Vector3(0, .1f, 0) };
                mesh.Update(old with { HalfSize = old.HalfSize + new Vector3(.2f) }, [Floor(14), .. walls]);
                var fresh = new NavMesh(Body, [Floor(14), .. walls], tileSize: 4);
                Assert.Equal(fresh.Surfaces, mesh.Surfaces);
                // The searches of earlier rounds left their knowledge of corners behind.
                for (int n = 0; n < 6; n++)
                {
                    Vector3 from = new(-13, 0, random.NextSingle() * 26 - 13), to = new(random.NextSingle() * 26 - 13, 0, 13);
                    Assert.Equal(fresh.FindPath(from, to)!.Points, mesh.FindPath(from, to)!.Points);
                }
            }
        }
    }

    [Fact]
    public void AMotorDrivenByACrowdCanWalkEveryPath()
    {
        int walked = 0, climbed = 0;
        for (int seed = 0; seed < 60; seed++)
        {
            // Walls, blocks to step on, a platform with a ramp and a beam overhead.
            var random = new Random(seed);
            float Next(float min, float max) => min + random.NextSingle() * (max - min);
            var solids = new List<PhysicsBox> { Floor(10), Box(3, 0, 2, 6, 1.5f, 5), Box(-9, 1.9f, -2, 0, 2.1f, -1),
                Box(-11, 0, -11, 11, 3, -10), Box(-11, 0, 10, 11, 3, 11), Box(-11, 0, -10, -10, 3, 10), Box(10, 0, -10, 11, 3, 10) };
            for (int i = 0; i < 9; i++)
            {
                // Half of the levels align to a grid, where the edges of several steps can coincide.
                float Edge(float min, float max) => seed % 2 == 0 ? MathF.Round(Next(min, max), 1) : Next(min, max);
                float x = Edge(-9, 7), z = Edge(-9, 7);
                var block = Box(x, 0, z, x + Edge(.5f, 4), Next(.05f, .6f), z + Edge(.5f, 4));
                // Leave the ramp clear. A block that sticks out of it by a hair has no usable entrance.
                if (block.Max.X < -1 || block.Min.X > 3.5f || block.Max.Z < 2 || block.Min.Z > 5.5f) solids.Add(block);
            }
            for (int i = 0; i < 4; i++)
            {
                float x = Next(-9, 7), z = Next(-9, 7);
                solids.Add(Box(x, 0, z, x + Next(.3f, 3), 3, z + Next(.3f, 3)));
            }
            var level = solids.ToArray();
            WalkRamp[] ramps = [new(new(0, 3), new(3, 4.5f), 0, new(.5f, 0))];
            // A mesh body slightly wider than the motor keeps rounding at corners from catching it.
            var mesh = new NavMesh(new(Body.HalfSize + new Vector3(.01f, 0, .01f), Body.StepHeight), level, ramps, 4);
            for (int i = 0; i < 6; i++)
            {
                var from = new Vector3(Next(-9, 9), 0, Next(-9, 9));
                var goal = i % 2 == 0 ? new Vector3(4.5f, 1.5f, 3.5f) : new Vector3(Next(-9, 9), 0, Next(-9, 9));
                if (!mesh.Nearest(from, .5f, out from)) continue;
                Assert.True(mesh.FindPath(from, goal)!.Points.Count > 1, $"seed {seed} pair {i}: no route");
                var crowd = new NavCrowd(mesh);
                int id = crowd.Add(from, 2);
                crowd.SetGoal(id, goal);
                var motor = new CharacterMotor(from, Body.HalfSize);
                int tick = 0;
                for (; tick < 1500 && !crowd[id].Arrived; tick++)
                {
                    crowd.Step();
                    if (tick == 0 && !crowd[id].Path!.Complete) break;
                    var v = crowd[id].Velocity;
                    motor.Traverse(new(v.X, v.Z), level, ramps: ramps, stepHeight: Body.StepHeight, acceleration: 1000);
                    crowd.Place(id, motor.Feet);
                }
                if (!crowd[id].Path!.Complete) continue;
                Assert.True(crowd[id].Arrived, $"seed {seed} pair {i}: stuck at {motor.Feet} on {string.Join(" ", crowd[id].Path!.Points)}");
                walked++;
                if (motor.Feet.Y > 1.4f) climbed++;
            }
        }
        Assert.True(walked > 150 && climbed > 40, $"{walked} {climbed}");
    }

    [Fact]
    public void SlidingStaysOnTheMesh()
    {
        for (int seed = 0; seed < 20; seed++)
        {
            var random = new Random(seed);
            var walls = Clutter(random, 12, seed % 2 == 0);
            var mesh = new NavMesh(Body, [Floor(10), .. walls], tileSize: 4);
            if (!mesh.Nearest(default, 10, out var at) || at.Y != 0) continue;
            for (int i = 0; i < 2000; i++)
            {
                float angle = i * .003f * (seed + 1);
                at = mesh.Slide(at, new Vector2(MathF.Cos(angle), MathF.Sin(angle)) * .08f);
                Assert.DoesNotContain(walls, w => Overlaps(w, at, Body.HalfSize, 1e-5f));
            }
        }
    }

    // ---- Terrain.

    private static readonly TerrainNoise Rough = new(17, 0, new(24, 5, 3), new(18, 4, 2, Ridged: true));

    [Fact]
    public void EditingTerrainOpensARouteAndEvictionClosesIt()
    {
        // A steep ridge along Z. Its only pass is far to the north.
        var terrain = new Terrain((x, z) => 6 * Math.Max(0, 1 - MathF.Abs(x) / 4) * Math.Clamp((z + 40) / 6, 0, 1));
        terrain.Stream(default, 70);
        var mesh = new NavMesh(Body, [], terrain: terrain);
        Vector3 from = new(-10, 0, 10), to = new(10, 0, 10);
        var around = mesh.FindPath(from, to)!;
        Assert.True(around.Complete);
        Assert.True(around.Length > 90);
        int version = mesh.Version, built = mesh.TilesBuilt;

        terrain.Grade(new(-6, 0, 10), new(6, 0, 10), 2, 4);
        Assert.Equal(20, mesh.FindPath(from, to)!.Length, 3);
        Assert.NotEqual(version, mesh.Version);
        Assert.InRange(mesh.TilesBuilt - built, 1, 9);
        // A wall across the cut and a door in it work as on any floor.
        var wall = Box(-.5f, -1, -99, .5f, 9, 99);
        mesh.Update(wall, [wall]);
        Assert.False(mesh.FindPath(from, to)!.Complete);
        mesh.Update(wall, []);
        int door = mesh.AddObstacle(Box(-.5f, 0, 5, .5f, 3, 15));
        Assert.True(mesh.FindPath(from, to)!.Length > 90);
        mesh.RemoveObstacle(door);

        terrain.Stream(new(1000, 0), 40);
        Assert.DoesNotContain(mesh.Surfaces, s => s.Min.X < 900);
        Assert.Null(mesh.FindPath(from, to));
        terrain.Stream(default, 70);
        Assert.Equal(20, mesh.FindPath(from, to)!.Length, 3);

        built = mesh.TilesBuilt;
        mesh.Dispose();
        terrain.Deform(new(0, 10), 4, 9);
        Assert.Equal(built, mesh.TilesBuilt);
    }

    [Fact]
    public void TerrainUpdatesEqualAFreshBuild()
    {
        var random = new Random(5);
        var terrain = new Terrain(Rough.Height);
        var solids = Clutter(random, 14, false);
        for (int i = 0; i < solids.Length; i++)
            solids[i] = solids[i] with { Center = solids[i].Center + Vector3.UnitY * terrain.Height(solids[i].Center.X, solids[i].Center.Z) };
        var mesh = new NavMesh(Body, solids, terrain: terrain);
        for (int step = 0; step < 12; step++)
        {
            terrain.Stream(new(step * 9 - 40, step * 4 - 20), 24, maxLoads: 3);
            terrain.Deform(new(random.NextSingle() * 24 - 12, random.NextSingle() * 24 - 12), 3, random.NextSingle() * 6 - 3);
            var fresh = new NavMesh(Body, solids, terrain: terrain);
            Assert.Equal(fresh.Surfaces, mesh.Surfaces);
            for (int i = 0; i < 6; i++)
            {
                Vector3 At(float x, float z) => new(x, terrain.Height(x, z), z);
                var from = At(random.NextSingle() * 24 - 12, random.NextSingle() * 24 - 12);
                var to = At(random.NextSingle() * 24 - 12, random.NextSingle() * 24 - 12);
                Assert.Equal(fresh.FindPath(from, to)?.Points, mesh.FindPath(from, to)?.Points);
            }
        }
    }

    [Fact]
    public void AMotorCanWalkEveryPathOverTerrainAndSolids()
    {
        int walked = 0, detours = 0;
        for (int seed = 0; seed < 40; seed++)
        {
            var random = new Random(seed);
            float Next(float min, float max) => min + random.NextSingle() * (max - min);
            var noise = new TerrainNoise((ulong)seed, 0, new(24, 4, 3), new(18, 3, 2, Ridged: true));
            var terrain = new Terrain(noise.Height, seed % 2 == 0 ? 1 : .75f);
            terrain.Stream(default, 40);
            var solids = new List<PhysicsBox>();
            for (int i = 0; i < 24; i++)
            {
                // Slabs that the ground cuts through, walls and beams.
                float x = Next(-16, 14), z = Next(-16, 14), w = Next(.5f, 5), d = Next(.5f, 5), y = terrain.Height(x + w / 2, z + d / 2);
                solids.Add(i % 3 == 0 ? Box(x, y - 2, z, x + w, y + 3, z + d) : i % 5 == 0 ? Box(x, y + 1.8f, z, x + w, y + 2.2f, z + d)
                    : Box(x, y - 2, z, x + w, y + Next(-.3f, .5f), z + d));
            }
            var level = solids.ToArray();
            var mesh = new NavMesh(new(Body.HalfSize + new Vector3(.01f, 0, .01f), Body.StepHeight), level, terrain: terrain);
            for (int i = 0; i < 6; i++)
            {
                Vector3 At() { float x = Next(-16, 16), z = Next(-16, 16); return new(x, terrain.Height(x, z), z); }
                Vector3 from = At(), goal = At();
                if (!mesh.Nearest(from, .5f, out from) || !mesh.Nearest(goal, .5f, out goal)) continue;
                var crowd = new NavCrowd(mesh);
                int id = crowd.Add(from, 2);
                crowd.SetGoal(id, goal);
                var motor = new CharacterMotor(from + new Vector3(0, .3f, 0), Body.HalfSize);
                for (int settle = 0; settle < 30; settle++) motor.Traverse(default, level, terrain: terrain);
                crowd.Place(id, motor.Feet);
                for (int tick = 0; tick < 2400 && !crowd[id].Arrived; tick++)
                {
                    crowd.Step();
                    if (tick == 0 && !crowd[id].Path!.Complete) break;
                    var v = crowd[id].Velocity;
                    motor.Traverse(new(v.X, v.Z), level, stepHeight: Body.StepHeight, acceleration: 1000, terrain: terrain);
                    crowd.Place(id, motor.Feet);
                }
                if (!crowd[id].Path!.Complete) continue;
                Assert.True(crowd[id].Arrived, $"seed {seed} pair {i}: stuck at {motor.Feet} on {string.Join(" ", crowd[id].Path!.Points)}");
                walked++;
                if (mesh.FindPath(from, goal)!.Points.Count > 2) detours++;
            }
        }
        Assert.True(walked > 100 && detours > 60, $"{walked} {detours}");
    }

    // ---- Crowds.

    [Fact]
    public void EquallyCloseNeighborsAreChosenByIdEvenAcrossCells()
    {
        static Vector3 Step(params float[] ends)
        {
            using var mesh = new NavMesh(Body, [Floor(5), Box(-5, 3, -5, 5, 4, 5)]);
            var crowd = new NavCrowd(mesh);
            int walker = crowd.Add(default, 1, .05f);
            crowd.SetGoal(walker, new(3, 0, 0));
            crowd.Add(new(0, 4, 0), 0, .05f); // Closer in the grid but on another floor.
            for (int i = -4; i <= 4; i++) crowd.Add(new(i * .05f, 0, .5f), 0, .05f);
            // The last place in the nearest ten goes to the first of these, even if found later.
            foreach (float x in ends) crowd.Add(new(x, 0, 0), 0, .05f);
            crowd.Step();
            return crowd[walker].Velocity;
        }

        const float ahead = .625f, behind = -.625f;
        var slow = Step(ahead);
        var fast = Step(behind);
        Assert.True(slow.X < fast.X);
        Assert.Equal(slow, Step(ahead, behind));
        Assert.Equal(fast, Step(behind, ahead));
    }

    [Theory]
    [InlineData(24)]
    [InlineData(260)]
    public void PeopleFarAwayDoNotChangeHowAGroupMoves(int others)
    {
        // Neighbors are found on a grid that spans everyone, so its cells shift and grow with the others.
        static Vector3[] Walk(int others)
        {
            var crowd = new NavCrowd(new NavMesh(Body, [Floor(300)])) { PlansPerTick = 1000 };
            for (int i = 0; i < 40; i++)
            {
                float angle = i * 2.4f, away = 1.5f + .22f * i;
                Vector3 start = new(MathF.Cos(angle) * away, 0, MathF.Sin(angle) * away);
                crowd.SetGoal(crowd.Add(start, 1.2f + .01f * i, .3f), -start);
            }
            for (int i = 0; i < others; i++) crowd.Add(new(60 + i % 20 * 11.3f, 0, -250 + i / 20 * 37.7f), 1, .3f);
            for (int tick = 0; tick < 400; tick++) crowd.Step();
            return [.. Enumerable.Range(0, 40).Select(i => crowd[i].Position)];
        }
        Assert.Equal(Walk(0), Walk(others));
    }

    private static float Closest(NavCrowd crowd, int count)
    {
        float closest = float.PositiveInfinity;
        for (int a = 0; a < count; a++)
            for (int b = 0; b < a; b++) closest = MathF.Min(closest, Vector3.Distance(crowd[a].Position, crowd[b].Position));
        return closest;
    }

    [Theory]
    [InlineData(2)]
    [InlineData(12)]
    [InlineData(24)]
    public void ACircleOfAgentsSwapsSidesWithoutTouching(int count)
    {
        var crowd = new NavCrowd(new NavMesh(Body, [Floor(14)]));
        Vector3 Spot(int i) => new(MathF.Cos(i * MathF.Tau / count) * 7, 0, MathF.Sin(i * MathF.Tau / count) * 7);
        for (int i = 0; i < count; i++) crowd.SetGoal(crowd.Add(Spot(i), 2), Spot(i + count / 2));
        int tick = 0;
        for (; tick < 1800 && !Enumerable.Range(0, count).All(i => crowd[i].Arrived); tick++)
        {
            crowd.Step();
            Assert.True(Closest(crowd, count) > .57f, $"tick {tick}: {Closest(crowd, count)}");
        }
        Assert.InRange(tick, 400, 1799);
    }

    [Fact]
    public void AGroupReroutesThroughABrokenWallAndNeverCrossesGeometry()
    {
        var first = Reroute();
        Assert.Equal(first, Reroute());

        static List<Vector3> Reroute()
        {
            PhysicsBox floor = Floor(12), gate = Box(-.2f, 0, 8, .2f, 3, 12);
            PhysicsBox whole = Box(-.2f, 0, -12, .2f, 3, 8), low = Box(-.2f, 0, -12, .2f, 3, -7), high = Box(-.2f, 0, -5, .2f, 3, 8);
            List<PhysicsBox> solids = [floor, whole];
            var mesh = new NavMesh(Body, solids.ToArray());
            var crowd = new NavCrowd(mesh);
            for (int i = 0; i < 10; i++) crowd.SetGoal(crowd.Add(new(-8 + i % 2, 0, i - 5), 2.5f), new(8 - i % 2, 0, i - 5));
            var trail = new List<Vector3>();
            for (int tick = 0; tick < 1100; tick++)
            {
                if (tick == 60)
                {
                    solids = [floor, low, high];
                    mesh.Update(whole, solids.ToArray());
                }
                if (tick == 90)
                {
                    solids.Add(gate);
                    mesh.AddObstacle(gate);
                }
                crowd.Step();
                for (int i = 0; i < 10; i++)
                {
                    var at = crowd[i].Position;
                    Assert.DoesNotContain(solids, s => Overlaps(s, at, Body.HalfSize, 0));
                    trail.Add(at);
                }
                Assert.True(Closest(crowd, 10) > .5f, $"tick {tick}: {Closest(crowd, 10)}");
            }
            for (int i = 0; i < 10; i++) Assert.True(crowd[i].Arrived, $"{i} at {crowd[i].Position}");
            return trail;
        }
    }

    [Fact]
    public void OnlyAChangeThatCanMatterMakesAnAgentPlanAgain()
    {
        PhysicsBox wall = Box(-.2f, 0, -20, .2f, 3, 4), far = Box(60, 0, 60, 61, 3, 61);
        var mesh = new NavMesh(Body, [Floor(80), wall], tileSize: 4);
        var crowd = new NavCrowd(mesh);
        int id = crowd.Add(new(-8, 0, -4), 3);
        crowd.SetGoal(id, new(8, 0, -4));
        crowd.Step();
        var path = crowd[id].Path!;
        Assert.Contains(path.Points, p => p.Z >= 4.3f);

        int door = mesh.AddObstacle(far);
        crowd.Step();
        Assert.Same(path, crowd[id].Path);
        // Many changes in a row, more than the mesh remembers one by one, still end in the right path.
        for (int i = 0; i < 300; i++)
        {
            mesh.MoveObstacle(door, Box(60, 0, 60 - i % 5, 61, 3, 61 - i % 5));
            if (i % 10 == 0) crowd.Step();
            else _ = mesh.Version;
        }
        crowd.Step();
        Assert.Same(path, crowd[id].Path);

        mesh.Update(wall, [Floor(80), Box(-.2f, 0, -20, .2f, 3, -6), Box(-.2f, 0, -2, .2f, 3, 4)]);
        crowd.Step();
        Assert.NotSame(path, crowd[id].Path);
        Assert.Equal(mesh.FindPath(crowd[id].Position, new(8, 0, -4))!.Length, crowd[id].Path!.Length, .1);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void AKeptPathIsAsShortAsANewOne(bool links)
    {
        var random = new SeededRandom(11);
        float Next(float low, float high) => random.Range(low, high);
        PhysicsBox Block() => Next(-19, 19) is var x && Next(-19, 19) is var z ? Box(x, 0, z, x + Next(.5f, 5), links ? Next(1, 5) : 3, z + Next(.5f, 5)) : default;
        var mesh = new NavMesh(Body, [Floor(24)], tileSize: 4, moves: links ? NavMoves.Default : null);
        var ids = new List<int>();
        for (int i = 0; i < 14; i++) ids.Add(mesh.AddObstacle(Block()));
        var crowd = new NavCrowd(mesh) { PlansPerTick = 100 };
        for (int i = 0; i < 24; i++) crowd.SetGoal(crowd.Add(new(Next(-20, 20), 0, Next(-20, 20)), 0), new(Next(-20, 20), 0, Next(-20, 20)));
        crowd.Step();
        int kept = 0, planned = 0;
        for (int change = 0; change < (links ? 60 : 120); change++)
        {
            var before = Enumerable.Range(0, 24).Select(i => crowd[i].Path).ToArray();
            mesh.MoveObstacle(ids[change % ids.Count], Block());
            crowd.Step();
            for (int i = 0; i < 24; i++)
            {
                if (crowd[i].Path is not { } path) continue;
                if (!ReferenceEquals(path, before[i])) { planned++; continue; }
                var now = mesh.FindPath(crowd[i].Position, crowd[i].Goal!.Value)!;
                if (!now.Complete && !path.Complete) continue;
                kept++;
                Assert.True(now.Complete && MathF.Abs(now.Length - path.Length) < .02f, $"change {change}, agent {i}: kept {path.Length}, new {now.Length}");
            }
        }
        Assert.True(kept > 100 && planned > 100, $"{kept} kept, {planned} planned");
    }

    [Fact]
    public void AnUnreachableGoalLeavesTheAgentAtTheClosestPoint()
    {
        var crowd = new NavCrowd(new NavMesh(Body, [Floor(8), Box(-.2f, 0, -9, .2f, 3, 9)]));
        int id = crowd.Add(new(-5, 0, 0), 3);
        crowd.SetGoal(id, new(5, 0, 1));
        for (int i = 0; i < 300; i++) crowd.Step();
        Assert.False(crowd[id].Arrived);
        Assert.False(crowd[id].Path!.Complete);
        Assert.True(Vector3.Distance(new(-.5f, 0, 1), crowd[id].Position) < .01f, $"{crowd[id].Position}");
        crowd.Remove(id);
        Assert.Throws<ArgumentOutOfRangeException>(() => crowd[id]);
    }
}
