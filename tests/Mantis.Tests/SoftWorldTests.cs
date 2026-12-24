using System.Numerics;
using Mantis.Core;
using Xunit;
using Xunit.Abstractions;

namespace Mantis.Tests;

public sealed class SoftWorldTests(ITestOutputHelper output)
{
    private static readonly SoftDesign Ball = SoftDesign.Ball(.5f, .22f), Block = SoftDesign.Box(new(.5f), .25f);

    private static (RigidWorld World, SoftWorld Soft) Floor(Vector3? gravity = null)
    {
        var world = new RigidWorld(gravity);
        world.Add(RigidMotion.Static, [RigidShape.Box(new(20, .5f, 20))], new(0, -.5f, 0));
        return (world, new(world));
    }

    private static void Step(RigidWorld world, SoftWorld soft, int ticks = 1, Action? each = null)
    {
        for (int i = 0; i < ticks; i++)
        {
            soft.Step();
            world.Step();
            each?.Invoke();
        }
    }

    private static float Share(SoftWorld soft, int id) => soft[id].Volume / soft.Design(id).Volume;

    [Fact]
    public void DesignsFillTheirShapeWithSoundTetrahedra()
    {
        var hull = ConvexHull.Ellipsoid(new(.6f, .4f, .5f));
        var corners = new List<int>();
        for (int f = 0; f < hull.FaceCount; f++)
        {
            var face = hull.Face(f, out _);
            for (int i = 1; i + 1 < face.Length; i++) corners.AddRange([face[0], face[i], face[i + 1]]);
        }
        var mesh = SoftDesign.FromMesh(hull.Points, [.. corners], .2f);
        Assert.Equal(hull.Volume, mesh.Volume, 1e-3f);
        foreach (var design in new[] { Ball, Block, SoftDesign.Capsule(.6f, .3f, .15f), mesh, SoftDesign.Box(new(1, .1f, .5f), .3f) })
        {
            var points = design.Points;
            var tetrahedra = design.Tetrahedra;
            float sum = 0;
            for (int t = 0; t < tetrahedra.Length; t += 4)
            {
                Vector3 a = points[tetrahedra[t]], ab = points[tetrahedra[t + 1]] - a, ac = points[tetrahedra[t + 2]] - a, ad = points[tetrahedra[t + 3]] - a;
                float size = Vector3.Dot(ab, Vector3.Cross(ac, ad)) / 6;
                Assert.True(size > 1e-6f, $"{size}");
                sum += size;
            }
            // The surface is closed: each edge runs once in both directions, and it holds the same volume.
            var edges = new HashSet<(int, int)>();
            var triangles = design.Triangles;
            float inside = 0;
            for (int i = 0; i < triangles.Length; i++) Assert.True(edges.Add((triangles[i], triangles[i - i % 3 + (i + 1) % 3])));
            foreach (var (a, b) in edges) Assert.Contains((b, a), edges);
            for (int i = 0; i < triangles.Length; i += 3) inside += Vector3.Dot(points[triangles[i]], Vector3.Cross(points[triangles[i + 1]], points[triangles[i + 2]])) / 6;
            Assert.Equal(sum, inside, 1e-4f);
            Assert.InRange(sum / design.Volume, .55f, 1);
        }
        foreach (int i in Ball.Surface) Assert.InRange(Ball.Points[i].Length(), .44f, .5f);
    }

    [Theory]
    [InlineData(2f)]
    [InlineData(10f)]
    [InlineData(100f)]
    public void BodiesKeepTheirVolumeAndComeToRest(float firmness)
    {
        foreach (var design in new[] { Ball, Block })
        {
            var (world, soft) = Floor();
            int id = soft.Add(design, new(0, 2, 0), Quaternion.CreateFromYawPitchRoll(.3f, .2f, .4f), new() { Firmness = firmness });
            float least = 1, most = 1;
            Step(world, soft, 1200, () => (least, most) = (MathF.Min(least, Share(soft, id)), MathF.Max(most, Share(soft, id))));
            var end = soft[id];
            output.WriteLine($"{firmness} {least} {most} {end}");
            Assert.InRange(least, .97f, 1);
            Assert.InRange(most, 1, 1.01f);
            Assert.True(end.Sleeping);
            Assert.InRange(end.Min.Y, -.002f, .002f);
            // It sinks as far as the guide says.
            if (design == Block && firmness <= 10) Assert.InRange(1 - (end.Max.Y - end.Min.Y), .5f / firmness * .5f, .5f / firmness * 1.3f);
        }
    }

    [Fact]
    public void CollisionsKeepMomentum()
    {
        var world = new RigidWorld(Vector3.Zero);
        var soft = new SoftWorld(world);
        int a = soft.Add(Ball, new(-1, 0, 0)), b = soft.Add(Block, new(1, .2f, 0)), crate = world.Add(RigidMotion.Dynamic, [RigidShape.Box(new(.3f))], new(3, .1f, .1f));
        soft.SetVelocity(a, new(5, 0, 0));
        Vector3 Momentum() => soft[a].Velocity * soft[a].Mass + soft[b].Velocity * soft[b].Mass + world[crate].Velocity * world[crate].Mass;
        var before = Momentum();
        Step(world, soft, 180, () => Assert.True(Vector3.Distance(before, Momentum()) < 2e-3f * before.Length(), $"{before} {Momentum()}"));
        Assert.True(world[crate].Velocity.X > .5f);
        Assert.True(soft[b].Velocity.X > soft[a].Velocity.X);
    }

    [Fact]
    public void AStackOfSoftAndRigidBodiesComesToRest()
    {
        var (world, soft) = Floor();
        int a = soft.Add(Block, new(0, .5f, 0), null, new() { Firmness = 20 }), crate = world.Add(RigidMotion.Dynamic, [RigidShape.Box(new(.4f))], new(0, 1.5f, 0));
        int b = soft.Add(Block, new(0, 2.5f, 0), null, new() { Firmness = 20 }), top = world.Add(RigidMotion.Dynamic, [RigidShape.Box(new(.4f))], new(0, 3.6f, 0));
        Step(world, soft, 1200);
        output.WriteLine($"{soft[a]} {world[crate]} {soft[b]} {world[top]}");
        Assert.True(soft[a].Sleeping && soft[b].Sleeping && world[crate].Sleeping && world[top].Sleeping);
        Assert.InRange(world[top].Position.Y, 2.9f, 3.35f);
        Assert.InRange(new Vector2(world[top].Position.X, world[top].Position.Z).Length(), 0, .25f);
        // The weight of all that lies above passes through each body.
        float weight = 0;
        foreach (var c in soft.Contacts)
            if (c is { Body: 0, Other: 0, Soft: false }) weight = c.Impulse * 60 / 9.81f;
        Assert.Equal(soft[a].Mass + soft[b].Mass + world[crate].Mass + world[top].Mass, weight, .1f);

        // Taking the lowest one away wakes the rest.
        soft.Remove(a);
        Step(world, soft, 60);
        Assert.True(world[crate].Position.Y < .6f);
        Assert.False(soft.Contains(a));
    }

    [Theory]
    [InlineData(.1f)]
    [InlineData(.3f)]
    public void SmallAndFastBodiesDoNotGetInside(float radius)
    {
        var (world, soft) = Floor();
        int id = soft.Add(Block, new(0, .5f, 0), null, new() { Firmness = 30 });
        int slow = world.Add(RigidMotion.Dynamic, [RigidShape.Sphere(radius)], new(.06f, 1.4f, .07f));
        Step(world, soft, 400);
        Assert.InRange(world[slow].Position.Y, .9f + radius, 1.02f + radius);
        int fast = world.Add(RigidMotion.Dynamic, [RigidShape.Sphere(radius, density: .5f)], new(-6, .5f, 0));
        world.SetVelocity(fast, new(40, 0, 0));
        Step(world, soft, 60, () => Assert.True(world[fast].Position.X < soft[id].Center.X, $"{world[fast].Position} {soft[id].Center}"));
        Assert.InRange(Share(soft, id), .97f, 1.03f);
    }

    [Fact]
    public void AFastSoftBodyStopsAtAThinWallAndAMesh()
    {
        foreach (bool mesh in new[] { false, true })
        {
            var (world, soft) = Floor();
            if (mesh) world.Add(RigidMotion.Static, [RigidShape.Triangles(new([new(0, -1, -5), new(0, -1, 5), new(0, 5, 5), new(0, 5, -5)], [0, 1, 2, 0, 2, 3]))], default);
            else world.Add(RigidMotion.Static, [RigidShape.Box(new(.02f, 3, 5))], new(.02f, 2, 0));
            int id = soft.Add(Ball, new(-3, 1, 0), null, new() { Firmness = 20 });
            soft.SetVelocity(id, new(30, 0, 0));
            Step(world, soft, 120, () => Assert.True(soft[id].Max.X < .03f, $"{mesh} {soft[id]}"));
            Assert.InRange(Share(soft, id), .96f, 1.03f);
        }
    }

    [Fact]
    public void BodiesLieOnTerrainAndNoticeWhenItIsDug()
    {
        var terrain = new Terrain((x, z) => .15f * MathF.Abs(x), .5f);
        var world = new RigidWorld();
        world.AddTerrain(terrain);
        var soft = new SoftWorld(world);
        int id = soft.Add(Ball, new(.4f, 1.2f, .1f), null, new() { Firmness = 8 });
        Step(world, soft, 900);
        output.WriteLine($"{soft[id]}");
        Assert.True(soft[id].Sleeping);
        Assert.InRange(soft[id].Center.Y, .35f, .6f);
        terrain.Grade(new(0, -2, 0), new(0, -2, 0), 3, 5);
        Step(world, soft, 1);
        Assert.False(soft[id].Sleeping);
        Step(world, soft, 200);
        Assert.InRange(soft[id].Center.Y, -1.7f, -1.3f);
    }

    [Fact]
    public void BodiesLieInACaveAndNoticeWhenItIsDug()
    {
        var ground = new SculptedGround(Sculpture.Everything.Carve(Sculpture.Capsule(new(-6, 0, 0), new(6, 0, 0), 2)), .25f);
        var world = new RigidWorld();
        world.AddGround(ground);
        var soft = new SoftWorld(world);
        int id = soft.Add(Ball, new(.4f, 0, .3f), null, new() { Firmness = 8 });
        Step(world, soft, 900, () => Assert.True(soft[id].Min.Y > -2.05f, $"{soft[id]}"));
        Assert.True(soft[id].Sleeping);
        Assert.InRange(soft[id].Center.Y, -1.7f, -1.4f);
        ground.Dig(Sculpture.Sphere(2).Move(new(.4f, -2, 0)));
        Step(world, soft, 1);
        Assert.False(soft[id].Sleeping);
        Step(world, soft, 300, () => Assert.True(soft[id].Min.Y > -4.1f, $"{soft[id]}"));
        Assert.InRange(soft[id].Center.Y, -3.7f, -3.4f);
    }

    [Fact]
    public void ALoosePileComesToRest()
    {
        var (world, soft) = Floor();
        for (int i = 0; i < 12; i++) soft.Add(i % 2 == 0 ? Ball : Block, new(i % 2 * 1.05f, .6f + i / 4 * 1.1f, i / 2 % 2 * 1.05f), Quaternion.CreateFromYawPitchRoll(i, .5f * i, 0));
        Step(world, soft, 1200);
        Assert.Equal(12, soft.Stats.Sleeping);
        for (int i = 0; i < 12; i++) Assert.InRange(Share(soft, i), .98f, 1.01f);
    }

    [Fact]
    public void ABodySqueezesThroughAGapHalfItsSize()
    {
        var world = new RigidWorld(Vector3.Zero);
        // A square funnel from 1.4 to .6 and a duct behind it.
        foreach (int side in new[] { -1, 1 })
        {
            world.Add(RigidMotion.Static, [RigidShape.Convex(ConvexHull.FromPoints([new(-1, .75f, -2), new(1, .3f, -2), new(4, .3f, -2), new(-1, 2, -2), new(4, 2, -2), new(-1, .75f, 2), new(1, .3f, 2), new(4, .3f, 2), new(-1, 2, 2), new(4, 2, 2)]))],
                default, side > 0 ? Quaternion.Identity : new Quaternion(1, 0, 0, 0), friction: .05f);
            world.Add(RigidMotion.Static, [RigidShape.Convex(ConvexHull.FromPoints([new(-1, .75f, -2), new(1, .3f, -2), new(4, .3f, -2), new(-1, 2, -2), new(4, 2, -2), new(-1, .75f, 2), new(1, .3f, 2), new(4, .3f, 2), new(-1, 2, 2), new(4, 2, 2)]))],
                default, new Quaternion(side * .70710678f, 0, 0, .70710678f), friction: .05f);
        }
        var soft = new SoftWorld(world);
        int id = soft.Add(Ball, new(-1, 0, 0), null, new() { Firmness = 2, Friction = .1f });
        float least = 1, most = 1;
        int through = -1;
        Step(world, soft, 900, () =>
        {
            if (soft[id].Min.X > 4 && through < 0) through = (int)soft.Tick;
            if (through < 0) soft.Accelerate(id, new(MathF.Min(30, 8 * (3 - soft[id].Velocity.X)), 0, 0));
            (least, most) = (MathF.Min(least, Share(soft, id)), MathF.Max(most, Share(soft, id)));
        });
        output.WriteLine($"through {through} volume {least} {most} {soft[id]}");
        Assert.True(through > 0);
        Assert.InRange(least, .95f, 1);
        Assert.InRange(most, 1, 1.02f);
        // It is round again.
        var size = soft[id].Max - soft[id].Min;
        Assert.InRange(MathF.Max(size.X, MathF.Max(size.Y, size.Z)) / MathF.Min(size.X, MathF.Min(size.Y, size.Z)), 1, 1.1f);
    }

    private static (RigidWorld, SoftWorld, int[]) Scene()
    {
        var (world, soft) = Floor();
        world.Add(RigidMotion.Kinematic, [RigidShape.Capsule(1, .2f, default, new Quaternion(.70710678f, 0, 0, .70710678f))], new(-3, .4f, 0));
        world.SetVelocity(1, new(.5f, 0, 0), new(0, .3f, 0));
        int a = soft.Add(Ball, new(0, 1, 0)), b = soft.Add(Block, new(.2f, 2.4f, .1f), new Quaternion(.1f, .2f, .3f, 1), new() { Firmness = 25, Density = 2 }), c = soft.Add(Ball, new(3, 2, 0), null, new() { Firmness = 4 });
        int crate = world.Add(RigidMotion.Dynamic, [RigidShape.Box(new(.3f, .2f, .3f))], new(0, 4, 0)), hub = world.Add(RigidMotion.Dynamic, [RigidShape.Sphere(.2f)], new(3, 3.2f, 0));
        int top = 0;
        for (int i = 0; i < Ball.Points.Length; i++)
            if (Ball.Points[i].Y > Ball.Points[top].Y) top = i;
        soft.Attach(c, top, hub);
        int hold = soft.Attach(a, top, soft.Point(a, top));
        return (world, soft, [a, b, c, crate, hub, hold]);
    }

    private static void Drive(SoftWorld soft, int tick, int hold)
    {
        if (tick < 60) soft.MoveHold(hold, new(0, 1.5f + tick * .01f, 0));
        if (tick == 60) soft.Detach(hold);
        if (tick == 100) soft.ApplyImpulse(1, new(1, 2, 0), new(.2f, 1, 0), .4f);
        if (tick == 130) soft.SetMaterial(2, soft.Material(2) with { Firmness = 12 });
    }

    [Fact]
    public void SaveAndRestoreContinueBitForBit()
    {
        var (world, soft, ids) = Scene();
        var saves = new Dictionary<int, (byte[] World, byte[] Soft)>();
        var digests = new List<(ulong, ulong)>();
        for (int tick = 0; tick < 700; tick++)
        {
            if (tick is 0 or 30 or 100 or 250 or 600) saves[tick] = (world.Save(), soft.Save());
            Drive(soft, tick, ids[5]);
            Step(world, soft);
            digests.Add((world.Digest(), soft.Digest()));
        }
        foreach (var (from, save) in saves)
        {
            var (again, other, _) = Scene();
            again.Restore(save.World);
            other.Restore(save.Soft);
            Assert.Equal(save.Soft, other.Save());
            for (int tick = from; tick < 700; tick++)
            {
                Drive(other, tick, ids[5]);
                Step(again, other);
                Assert.True(digests[tick] == (again.Digest(), other.Digest()), $"From {from} at {tick}");
            }
        }
        output.WriteLine($"{digests[^1].Item1:x16} {digests[^1].Item2:x16} {soft.Stats}");
        var damaged = saves[30].Soft.ToArray();
        damaged[100] ^= 1;
        ulong before = soft.Digest();
        Assert.Throws<InvalidDataException>(() => soft.Restore(damaged));
        Assert.Throws<InvalidDataException>(() => new SoftWorld(world).Restore(saves[30].Soft));
        Assert.Equal(before, soft.Digest());
    }

    [Fact]
    public void HoldsCarryWeightAndKinematicBodiesPush()
    {
        var (world, soft) = Floor();
        int beam = world.Add(RigidMotion.Static, [RigidShape.Box(new(1, .1f, 1))], new(0, 5, 0));
        int top = 0;
        for (int i = 0; i < Ball.Points.Length; i++)
            if (Ball.Points[i].Y > Ball.Points[top].Y) top = i;
        int hanging = soft.Add(Ball, new(0, 4.3f, 0), null, new() { Firmness = 20 });
        soft.Attach(hanging, top, beam);
        var at = soft.Point(hanging, top);
        int pushed = soft.Add(Block, new(5, .5f, 0));
        int ram = world.Add(RigidMotion.Kinematic, [RigidShape.Box(new(.2f, .7f, 1))], new(3, .8f, 0));
        world.SetVelocity(ram, new(1, 0, 0));
        Step(world, soft, 240, () => Assert.True(Vector3.Distance(at, soft.Point(hanging, top)) < 1e-4f));
        Assert.InRange(soft[hanging].Center.Y, 3.5f, 4.35f);
        Assert.True(soft[pushed].Min.X > world[ram].Position.X + .19f, $"{soft[pushed]}");
    }

    [Fact]
    public void RaysFindTheSurfaceAndLayersPassThrough()
    {
        var (world, soft) = Floor();
        world.SetLayersMeet(0, 3, false);
        int id = soft.Add(Ball, new(0, 1, 0)), ghost = soft.Add(Ball, new(4, 1, 0), layer: 3);
        Assert.True(soft.CastRay(new(-5, 1, 0), new(5, 1, 0), out var hit));
        Assert.Equal(id, hit.Body);
        Assert.InRange(hit.Point.X, -.5f, -.4f);
        Assert.True(hit.Normal.X < -.8f && Vector3.Distance(soft.Point(id, hit.Nearest), hit.Point) < .25f);
        Assert.False(soft.CastRay(new(-5, 1.6f, 0), new(3, 1.6f, 0), out _));
        Step(world, soft, 60);
        Assert.True(soft[ghost].Center.Y < -1 && soft[id].Center.Y > .3f);
    }

    [Fact]
    public void ASleepingBodyWakesWhenItIsHitOrItsGroundGoes()
    {
        var (world, soft) = Floor();
        int table = world.Add(RigidMotion.Static, [RigidShape.Box(new(1, .1f, 1))], new(0, 1, 0));
        int id = soft.Add(Block, new(0, 1.62f, 0));
        Step(world, soft, 700);
        Assert.True(soft[id].Sleeping);
        Assert.Equal(1, soft.Contacts.Length);
        ulong digest = soft.Digest();
        Step(world, soft, 60);
        Assert.Equal(digest, soft.Digest());
        world.SetEnabled(table, false);
        Step(world, soft, 60);
        Assert.InRange(soft[id].Center.Y, .3f, .7f);
        Step(world, soft, 700);
        Assert.True(soft[id].Sleeping);
        int ball = world.Add(RigidMotion.Dynamic, [RigidShape.Sphere(.2f)], new(-3, .5f, 0));
        world.SetVelocity(ball, new(10, 0, 0));
        Step(world, soft, 60);
        Assert.False(soft[id].Sleeping);
        Assert.True(soft[id].Center.X > .02f);
    }

    [Fact]
    public void SettingsAreChecked()
    {
        var (world, soft) = Floor();
        Assert.Throws<ArgumentOutOfRangeException>(() => soft.Add(Ball, default, null, new() { Density = 0 }));
        Assert.Throws<ArgumentOutOfRangeException>(() => soft.Add(Ball, default, null, new() { Firmness = float.NaN }));
        Assert.Throws<ArgumentOutOfRangeException>(() => soft.Add(Ball, new(float.NaN)));
        Assert.Throws<ArgumentOutOfRangeException>(() => soft[0]);
        Assert.Throws<ArgumentOutOfRangeException>(() => new SoftWorld(world) { Substeps = 0 });
        Assert.Throws<ArgumentException>(() => SoftDesign.Ball(1, .01f));
        Assert.Throws<ArgumentOutOfRangeException>(() => SoftDesign.Ball(1, 0));
        Assert.Throws<ArgumentException>(() => SoftDesign.FromMesh([new(0, 0, 0), new(1, 0, 0), new(0, 1, 0)], [0, 1, 2], .1f));
        int id = soft.Add(Ball, default);
        Assert.Throws<ArgumentOutOfRangeException>(() => soft.Attach(id, 0, 99));
        Assert.Throws<ArgumentOutOfRangeException>(() => soft.Detach(0));
    }
}
