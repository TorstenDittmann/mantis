using System.Numerics;
using Mantis.Core;
using Xunit;

namespace Mantis.Tests;

// Rigid bodies on heightmap terrain: support, sliding over seams, edits, streaming, saves and fast impacts.
public class RigidTerrainTests
{
    private static readonly RigidShape[] Unit = [RigidShape.Box(new(.5f))];
    private static readonly TerrainNoise Hills = new(77, 2, new TerrainLayer(40, 8, 3), new TerrainLayer(5, .8f, 2));

    private static (RigidWorld World, Terrain Terrain, int Ground) Land(Func<float, float, float> height, float cell = 1, float friction = .6f, bool resident = true)
    {
        var terrain = new Terrain(height, cell);
        if (resident) terrain.Stream(Vector2.Zero, 40);
        var world = new RigidWorld();
        return (world, terrain, world.AddTerrain(terrain, friction));
    }

    private static int Drop(RigidWorld world, RigidShape shape, Vector3 at, Quaternion? turn = null) => world.Add(RigidMotion.Dynamic, [shape], at, turn);

    private static void Run(RigidWorld world, int ticks)
    {
        for (int i = 0; i < ticks; i++) world.Step();
    }

    // The deepest that any corner of a hull or the bottom of a sphere lies below the surface.
    private static float Depth(RigidWorld world, int id, ReadOnlySpan<RigidShape> shapes, Terrain terrain)
    {
        var body = world[id];
        float deepest = float.NegativeInfinity;
        foreach (var shape in shapes)
        {
            if (shape.Hull is null)
            {
                var c = body.Position + Vector3.Transform(shape.Position, body.Orientation);
                deepest = MathF.Max(deepest, terrain.Height(c.X, c.Z) - c.Y);
                continue;
            }
            foreach (var v in shape.Hull.Points)
            {
                var p = body.Position + Vector3.Transform(shape.Position + Vector3.Transform(v, shape.Rotation), body.Orientation);
                deepest = MathF.Max(deepest, terrain.Height(p.X, p.Z) - p.Y);
            }
        }
        return deepest;
    }

    [Theory]
    [InlineData(1, 0)]
    [InlineData(.25f, .3f)]
    [InlineData(4, .7f)]
    public void FlatGroundHoldsLikeABox(float cell, float yaw)
    {
        var (world, _, ground) = Land((_, _) => 3, cell);
        var turn = Quaternion.CreateFromAxisAngle(Vector3.UnitY, yaw);
        int box = Drop(world, Unit[0], new(.3f, 4, .2f), turn), ball = Drop(world, RigidShape.Sphere(.5f), new(5.2f, 4, .1f));
        int[] stack = [.. Enumerable.Range(0, 6).Select(i => Drop(world, Unit[0], new(-5.1f, 3.5f + i, .4f), turn))];
        Run(world, 200);
        Assert.InRange(world[box].Position.Y, 3.49f, 3.505f);
        Assert.InRange(world[ball].Position.Y, 3.49f, 3.505f);
        Assert.InRange(world[stack[5]].Position.Y, 8.47f, 8.51f);
        Assert.All(stack.Append(box).Append(ball), id => Assert.True(world[id].Sleeping));
        Assert.True(Vector3.Distance(world[box].Position with { Y = 0 }, new(.3f, 0, .2f)) < .01f);
        Assert.Contains(Enumerable.Range(0, world.ContactCount).Select(world.Contact), c => c.BodyA == ground && c.BodyB == box && c.Normal.Y > .999f);
    }

    // Seams between triangles must not trip a sliding body, so it stops where friction says.
    [Theory]
    [InlineData(1, 0)]
    [InlineData(.25f, .2f)]
    [InlineData(.5f, .785f)]
    public void SeamsDoNotTripASlidingBox(float cell, float yaw)
    {
        var (world, _, _) = Land((_, _) => 0, cell);
        int box = Drop(world, RigidShape.Box(new(.5f, .25f, .5f)), new(-12, .25f, .13f), Quaternion.CreateFromAxisAngle(Vector3.UnitY, yaw));
        world.SetVelocity(box, new(12, 0, 0));
        float high = 0, tilt = 0;
        for (int i = 0; i < 240; i++)
        {
            world.Step();
            high = MathF.Max(high, world[box].Position.Y);
            tilt = MathF.Max(tilt, 1 - Vector3.Transform(Vector3.UnitY, world[box].Orientation).Y);
        }
        float expected = 12 * 12 / (2 * .6f * 9.81f);
        Assert.InRange(world[box].Position.X + 12, expected * .97f, expected * 1.03f);
        Assert.InRange(high, .2f, .256f);
        Assert.InRange(tilt, 0, 1e-4f);
    }

    [Fact]
    public void ARollingBallKeepsItsSpeedAcrossSeams()
    {
        var terrain = new Terrain((_, _) => 0, .5f);
        var world = new RigidWorld { RollingResistance = 0, AngularDamping = 0 };
        world.AddTerrain(terrain);
        int ball = Drop(world, RigidShape.Sphere(.3f), new(0, .3f, .2f));
        world.SetVelocity(ball, new(10, 0, 3), new(3 / .3f, 0, -10 / .3f));
        for (int i = 0; i < 120; i++)
        {
            world.Step();
            Assert.InRange(world[ball].Position.Y, .29f, .306f);
        }
        Assert.InRange(world[ball].Position.X, 19.8f, 20.05f);
        Assert.InRange(world[ball].Position.Z, 6.1f, 6.3f);
    }

    [Theory]
    [InlineData(.3f, .2f, 0)]
    [InlineData(.5f, .3f, 1)]
    public void ASlopeHoldsOrLetsSlideByFriction(float slope, float friction, float across)
    {
        float Height(float x, float z) => slope * (x + across * z);
        float rise = slope * MathF.Sqrt(1 + across * across), angle = MathF.Atan(rise);
        var normal = Vector3.Normalize(new(-slope, 1, -slope * across));
        var turn = Quaternion.CreateFromAxisAngle(Vector3.Normalize(Vector3.Cross(Vector3.UnitY, normal)), angle);
        foreach (bool slides in (bool[])[false, true])
        {
            var (world, terrain, _) = Land(Height);
            // Friction of the pair is the root of the product.
            float mu = slides ? friction : .9f;
            int box = world.Add(RigidMotion.Dynamic, Unit, normal * .5f, turn, friction: mu * mu / .6f);
            Run(world, 90);
            float travel = Vector3.Distance(world[box].Position, normal * .5f), seconds = 1.5f;
            float expected = slides ? .5f * 9.81f * (MathF.Sin(angle) - mu * MathF.Cos(angle)) * seconds * seconds : 0;
            Assert.InRange(travel, expected * .96f - .001f, expected * 1.04f + .01f);
            Assert.InRange(Depth(world, box, Unit, terrain), -.01f, .01f);
        }
    }

    [Fact]
    public void CrestsPeaksAndValleysCarryABody()
    {
        // A 90° ridge along Z, one pyramid and a 90° trench, all sharper than the bodies.
        var (world, terrain, _) = Land((x, z) => x switch
        {
            < -10 => MathF.Max(0, 3 - MathF.Abs(x + 20)),
            < 10 => MathF.Max(0, 3 - MathF.Max(MathF.Abs(x), MathF.Abs(z))),
            _ => MathF.Min(3, MathF.Abs(x - 20))
        });
        int plank = Drop(world, RigidShape.Box(new(1, .1f, .5f)), new(-20, 3.1f, .5f));
        int tray = Drop(world, RigidShape.Box(new(1, .1f, 1)), new(0, 3.1f, 0));
        int ball = Drop(world, RigidShape.Sphere(.5f), new(20.3f, 3, .3f));
        Run(world, 30);
        // Balanced on an edge and on a point: neither falls through nor gets pushed aside.
        Assert.InRange(world[plank].Position.Y, 3.08f, 3.105f);
        Assert.InRange(world[tray].Position.Y, 3.08f, 3.105f);
        Run(world, 270);
        Assert.InRange(world[ball].Position.Y, .5f * MathF.Sqrt(2) - .02f, .5f * MathF.Sqrt(2) + .005f);
        Assert.InRange(world[ball].Position.X, 19.98f, 20.02f);
        Assert.True(world[ball].Sleeping);
    }

    // A box that rests on a plateau must not be pushed off by the cliff under its overhang, even where the plateau leans inward.
    [Theory]
    [InlineData(0, 0)]
    [InlineData(.05f, 0)]
    [InlineData(.05f, .6f)]
    public void AnOverhangRestsOnItsLedge(float lean, float yaw)
    {
        var (world, terrain, _) = Land((x, _) => x > 0 ? -6 * MathF.Min(1, x) : -lean * -x);
        var turn = Quaternion.CreateFromAxisAngle(Vector3.UnitY, yaw);
        int box = Drop(world, Unit[0], new(-.15f, .52f, .37f), turn);
        Run(world, 240);
        Assert.True(world[box].Sleeping);
        Assert.InRange(world[box].Position.X, -.2f, -.1f);
        Assert.InRange(world[box].Position.Y, .46f, .51f);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(.25f)]
    [InlineData(3)]
    public void AMixedPileComesToRestOnRoughGround(float cell)
    {
        var (world, terrain, _) = Land(Hills.Height, cell);
        var random = new Random(5);
        float Next(float low, float high) => low + (high - low) * random.NextSingle();
        var rock = new Vector3[12];
        for (int i = 0; i < rock.Length; i++) rock[i] = new(Next(-.6f, .6f), Next(-.4f, .4f), Next(-.5f, .5f));
        RigidShape[][] kinds =
        [
            [RigidShape.Box(new(.4f))], [RigidShape.Sphere(.35f)], [RigidShape.Convex(ConvexHull.FromPoints(rock))], [RigidShape.Box(new(1.4f, .1f, .3f))],
            [RigidShape.Box(new(.5f, .1f, .15f)), RigidShape.Box(new(.1f, .35f, .15f), new(-.4f, .45f, 0))]
        ];
        var bodies = new List<(int Id, RigidShape[] Shapes)>();
        for (int i = 0; i < 100; i++)
        {
            Vector3 at = new(i % 10 * 3 - 14, 0, i / 10 * 3 - 14);
            at.Y = terrain.Height(at.X, at.Z) + 3;
            var turn = Quaternion.Normalize(new(Next(-1, 1), Next(-1, 1), Next(-1, 1), Next(-1, 1)));
            bodies.Add((world.Add(RigidMotion.Dynamic, kinds[i % kinds.Length], at, turn, friction: .8f), kinds[i % kinds.Length]));
        }
        float deepest = 0;
        for (int i = 0; i < 2000; i++)
        {
            world.Step();
            deepest = MathF.Max(deepest, world.Stats.MaxPenetration);
            foreach (var (id, _) in bodies) Assert.True(world[id].CenterOfMass is var p && p.Y > terrain.Height(p.X, p.Z), $"{id} sank at {i}");
        }
        // A ball may still be on its way down a long slope.
        int awake = bodies.Count(b => b.Shapes[0].Hull is not null && !world[b.Id].Sleeping);
        float rest = bodies.Max(b => Depth(world, b.Id, b.Shapes, terrain));
        Assert.True(awake == 0 && rest < .03f && deepest < .25f, $"awake {awake}, resting depth {rest}, deepest {deepest}");
    }

    [Fact]
    public void FastBodiesDoNotTunnel()
    {
        var (world, terrain, _) = Land(Hills.Height);
        world.Gravity = Vector3.Zero;
        var bodies = new List<int>();
        RigidShape[] shapes = [RigidShape.Sphere(.05f), RigidShape.Box(new(.05f)), RigidShape.Box(new(.4f, .02f, .05f))];
        for (int i = 0; i < 60; i++)
        {
            Vector3 aim = new(i % 10 * 5 - 22, 0, i / 10 * 6 - 15), direction = Vector3.Normalize(new(MathF.Cos(i), -.25f - i % 7 * .3f, MathF.Sin(i)));
            aim.Y = terrain.Height(aim.X, aim.Z);
            int id = Drop(world, shapes[i % 3], aim - direction * (12 + i * .37f));
            // A ridge in the way would bury the start.
            if (world[id].Position is var p && p.Y < terrain.Height(p.X, p.Z) + .5f) world.SetPose(id, p with { Y = terrain.Height(p.X, p.Z) + 1 }, Quaternion.Identity);
            world.SetVelocity(id, direction * (i % 5) switch { 0 => 60, 1 => 150, 2 => 400, 3 => 900, _ => 1800 }, i % 3 == 2 ? new(0, 80, 40) : default);
            bodies.Add(id);
        }
        for (int i = 0; i < 90; i++)
        {
            world.Step();
            foreach (int id in bodies)
                Assert.True(world[id].CenterOfMass is var p && p.Y > terrain.Height(p.X, p.Z) - .01f, $"{id} went through at {i}: {p.Y - terrain.Height(p.X, p.Z)}");
        }
    }

    [Fact]
    public void DiggingDropsAndRaisingLiftsWhatRestsThere()
    {
        var (world, terrain, _) = Land((_, _) => 0);
        int near = Drop(world, Unit[0], new(0, .5f, 0)), top = Drop(world, Unit[0], new(0, 1.5f, 0)), far = Drop(world, Unit[0], new(15, .5f, 0));
        Run(world, 120);
        Assert.True(world[near].Sleeping && world[top].Sleeping && world[far].Sleeping);
        terrain.Grade(default(Vector3) with { Y = -3 }, default(Vector3) with { Y = -3 }, 3, 5);
        world.Step();
        Assert.False(world[near].Sleeping || world[top].Sleeping);
        Assert.True(world[far].Sleeping);
        Run(world, 300);
        Assert.InRange(world[near].Position.Y, -2.505f, -2.49f);
        Assert.InRange(world[top].Position.Y, -1.51f, -1.48f);
        Assert.True(world[near].Sleeping);
        // Bury them. The ground is solid all the way down, so they come up again.
        terrain.Grade(default(Vector3) with { Y = 1 }, default(Vector3) with { Y = 1 }, 3, 5);
        Run(world, 400);
        Assert.InRange(world[near].Position.Y, 1.48f, 2.6f);
        Assert.InRange(Depth(world, near, Unit, terrain), -2, .02f);
        Assert.InRange(Depth(world, top, Unit, terrain), -2, .02f);
        Assert.True(world[near].Sleeping && world[far].Sleeping);
    }

    // The ground is a function and its edits, so the set of loaded tiles must not show in any bit.
    [Fact]
    public void StreamingNeverChangesASimulation()
    {
        ulong Digest(int mode)
        {
            var (world, terrain, _) = Land(Hills.Height, resident: mode != 1);
            terrain.Deform(new(3, 2), 6, -3);
            var ids = Enumerable.Range(0, 12).Select(i => Drop(world, i % 3 == 0 ? RigidShape.Sphere(.4f) : Unit[0], new(i * 2.7f - 14, 14, i % 4 * 2.1f))).ToArray();
            for (int i = 0; i < 700; i++)
            {
                if (mode == 2 && i % 50 == 0) terrain.Stream(new(i % 100 == 0 ? 0 : 500, 0), 40);
                if (i == 400) terrain.Deform(new(-6, 2), 5, -2);
                world.Step();
            }
            // The balls may still roll.
            var resting = ids.Where((_, i) => i % 3 != 0).ToArray();
            Assert.All(resting, id => Assert.True(world[id].Sleeping));
            // Nothing wakes when ground comes back as it was.
            if (mode == 2)
            {
                terrain.Stream(new(500, 0), 40);
                terrain.Stream(Vector2.Zero, 40);
                world.Step();
                Assert.All(resting, id => Assert.True(world[id].Sleeping));
            }
            else world.Step();
            return world.Digest();
        }
        ulong expected = Digest(0);
        Assert.Equal(expected, Digest(1));
        Assert.Equal(expected, Digest(2));
    }

    [Theory]
    [InlineData(150, true)]
    [InlineData(150, false)]
    [InlineData(620, true)]
    [InlineData(620, false)]
    [InlineData(700, true)] // Dug, and nothing has stepped since.
    public void ASaveContinuesBitForBit(int at, bool terrainFirst)
    {
        static (RigidWorld, Terrain) Build()
        {
            var (world, terrain, _) = Land(Hills.Height);
            for (int i = 0; i < 12; i++) Drop(world, i % 3 == 0 ? RigidShape.Sphere(.4f) : Unit[0], new(i * 2.7f - 14, 14, i % 4 * 2.1f));
            return (world, terrain);
        }
        static void Dig(Terrain terrain, int tick)
        {
            if (tick == 100) terrain.Deform(new(3, 2), 6, -3);
            if (tick == 700) terrain.Deform(new(-6, 2), 5, -2);
        }
        var (world, terrain) = Build();
        for (int i = 0; i < at; i++)
        {
            Dig(terrain, i);
            world.Step();
        }
        Dig(terrain, at);
        byte[] save = world.Save(), edits = terrain.CaptureEdits();
        var (again, land) = Build();
        if (terrainFirst) land.RestoreEdits(edits);
        again.Restore(save);
        if (!terrainFirst) land.RestoreEdits(edits);
        Assert.Equal(save, again.Save());
        for (int i = at; i < 1000; i++)
        {
            if (i > at)
            {
                Dig(terrain, i);
                Dig(land, i);
            }
            world.Step();
            again.Step();
            Assert.Equal(world.Digest(), again.Digest());
        }
        // Rewind the running world as well.
        land.RestoreEdits(edits);
        again.Restore(save);
        Assert.Equal(save, again.Save());

        var (other, _, _) = Land(Hills.Height, .5f);
        for (int i = 0; i < 12; i++) Drop(other, i % 3 == 0 ? RigidShape.Sphere(.4f) : Unit[0], default);
        Assert.Throws<InvalidDataException>(() => other.Restore(save));
    }

    [Fact]
    public void TerrainIsAStaticBody()
    {
        var (world, terrain, ground) = Land((_, _) => 0);
        Assert.Equal(RigidMotion.Static, world[ground].Motion);
        Assert.Throws<InvalidOperationException>(() => world.SetMotion(ground, RigidMotion.Dynamic));
        Assert.Throws<InvalidOperationException>(() => world.SetPose(ground, Vector3.UnitY, Quaternion.Identity));
        int box = Drop(world, Unit[0], new(0, .5f, 0)), ghost = Drop(world, Unit[0], new(5, .5f, 0));
        int hung = Drop(world, RigidShape.Sphere(.2f), new(-5, 4, 0));
        world.AddRope(ground, hung, new(-5, 6, 0), new(-5, 4, 0));
        world.Ignore(ground, ghost);
        Run(world, 120);
        Assert.InRange(world[box].Position.Y, .49f, .505f);
        Assert.InRange(world[hung].Position.Y, 3.95f, 4.05f);
        Assert.True(world[ghost].Position.Y < -10);

        world.SetEnabled(ground, false);
        Run(world, 30);
        Assert.True(world[box].Position.Y < 0);
        world.SetPose(box, new(0, .5f, 0), Quaternion.Identity);
        world.SetVelocity(box, default);
        world.SetEnabled(ground, true);
        Run(world, 120);
        Assert.True(world[box].Sleeping);
        world.Remove(ground);
        Run(world, 30);
        Assert.True(world[box].Position.Y < 0);
        Assert.Equal(ground, world.AddTerrain(terrain));
        // A position far outside the extent has no ground, and none that overflows.
        world.SetPose(box, new(3e9f, 5, -3e9f), Quaternion.Identity);
        Run(world, 60);
        Assert.True(world[box].Position.Y < 1);
    }

    [Fact]
    public void ACastFindsTheGroundAndTheNearestBody()
    {
        var (world, terrain, ground) = Land(Hills.Height, resident: false);
        var random = new Random(9);
        for (int i = 0; i < 200; i++)
        {
            Vector3 from = new(random.NextSingle() * 60 - 30, 25, random.NextSingle() * 60 - 30), to = new(random.NextSingle() * 60 - 30, -20, random.NextSingle() * 60 - 30);
            Assert.True(world.CastStatic(from, to, out var hit));
            Assert.Equal(ground, hit.Body);
            Assert.InRange(hit.Point.Y - terrain.Height(hit.Point.X, hit.Point.Z), -.01f, .01f);
            for (float t = 0; t < hit.Fraction - .001f; t += .002f)
                Assert.True(Vector3.Lerp(from, to, t) is var p && p.Y > terrain.Height(p.X, p.Z) - .01f);
        }
        int wall = world.Add(RigidMotion.Static, Unit, new(0, 20, 0));
        Assert.True(world.CastStatic(new(0, 30, 0), new(0, -30, 0), out var top) && top.Body == wall);
        Assert.False(world.CastStatic(new(0, -20, 0), new(0, -30, 0), out _));
        Assert.False(world.CastStatic(new(0, 30, 0), new(0, 25, 0), out _));
    }
}
