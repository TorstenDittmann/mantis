using System.Numerics;
using Mantis.Core;
using Xunit;

namespace Mantis.Tests;

// PHYS-06. Capsules, cylinders and triangle meshes.
public class RigidShapeTests
{
    private static void Run(RigidWorld world, int ticks)
    {
        for (int i = 0; i < ticks; i++) world.Step();
    }

    // A flat grid of triangles around the origin, at a height given by a function.
    private static TriangleMesh Grid(int half, float cell, Func<float, float, float> height)
    {
        var vertices = new List<Vector3>();
        var indices = new List<int>();
        int width = 2 * half + 1;
        for (int z = -half; z <= half; z++)
            for (int x = -half; x <= half; x++) vertices.Add(new(x * cell, height(x * cell, z * cell), z * cell));
        for (int z = 0; z < width - 1; z++)
            for (int x = 0; x < width - 1; x++)
            {
                int a = z * width + x, b = a + 1, c = a + width, d = c + 1;
                indices.AddRange((x + z) % 2 == 0 ? [a, c, b, b, c, d] : [a, c, d, a, d, b]);
            }
        return new(vertices.ToArray(), indices.ToArray());
    }

    // The outside of a box.
    private static TriangleMesh Box(Vector3 half)
    {
        var hull = ConvexHull.Box(half);
        var indices = new List<int>();
        for (int f = 0; f < hull.FaceCount; f++)
        {
            var face = hull.Face(f, out _);
            for (int i = 1; i + 1 < face.Length; i++) indices.AddRange([face[0], face[i], face[i + 1]]);
        }
        return new(hull.Points, indices.ToArray());
    }

    [Fact]
    public void MassFollowsFromTheShape()
    {
        var world = new RigidWorld(Vector3.Zero);
        int capsule = world.Add(RigidMotion.Dynamic, [RigidShape.Capsule(.5f, .25f, density: 2)], default);
        Assert.Equal(2 * MathF.PI * .0625f * (1 + 4f / 3 * .25f), world[capsule].Mass, 4);
        int drum = world.Add(RigidMotion.Dynamic, [RigidShape.Cylinder(.5f, .3f)], new(5, 0, 0));
        Assert.InRange(world[drum].Mass / (MathF.PI * .09f), .985f, 1);
        // An impulse beside the center turns a capsule as fast as many small balls in its place would.
        var points = new List<Vector3>();
        var random = new Random(3);
        while (points.Count < 60000)
        {
            var p = new Vector3(random.NextSingle() * .5f - .25f, random.NextSingle() * 1.5f - .75f, random.NextSingle() * .5f - .25f);
            if (Vector3.Distance(p, new(0, Math.Clamp(p.Y, -.5f, .5f), 0)) <= .25f) points.Add(p);
        }
        float across = points.Average(p => p.Y * p.Y + p.Z * p.Z), along = points.Average(p => p.X * p.X + p.Z * p.Z), mass = world[capsule].Mass;
        world.ApplyImpulse(capsule, new(0, 0, 1), new(0, 1, 0));
        world.ApplyImpulse(capsule, new(0, 0, 1), new(1, 0, 0));
        Assert.Equal(1 / (mass * across), world[capsule].AngularVelocity.X, .05f);
        Assert.Equal(-1 / (mass * along), world[capsule].AngularVelocity.Y, .3f);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ShapesComeToRestOnAFloor(bool mesh)
    {
        var world = new RigidWorld();
        if (mesh) world.Add(RigidMotion.Static, [RigidShape.Triangles(Grid(20, .5f, (_, _) => 0))], default);
        else world.Add(RigidMotion.Static, [RigidShape.Box(new(10, .5f, 10))], new(0, -.5f, 0));
        var flat = Quaternion.CreateFromAxisAngle(Vector3.UnitZ, MathF.PI / 2);
        int lying = world.Add(RigidMotion.Dynamic, [RigidShape.Capsule(.5f, .25f)], new(0, 1, 0), flat);
        int leaning = world.Add(RigidMotion.Dynamic, [RigidShape.Capsule(.5f, .25f)], new(3, 1.2f, 0), Quaternion.CreateFromAxisAngle(Vector3.UnitZ, .4f));
        int standing = world.Add(RigidMotion.Dynamic, [RigidShape.Cylinder(.4f, .3f)], new(-3, .7f, 0));
        int drum = world.Add(RigidMotion.Dynamic, [RigidShape.Cylinder(.4f, .3f)], new(-3, 1, 3), flat);
        int crate = world.Add(RigidMotion.Dynamic, [RigidShape.Box(new(.6f, .3f, .4f))], new(3, 1, 3));
        int ball = world.Add(RigidMotion.Dynamic, [RigidShape.Sphere(.3f)], new(0, 1, 3));
        // Two capsules across each other.
        int upper = world.Add(RigidMotion.Dynamic, [RigidShape.Capsule(.5f, .25f)], new(0, 1.7f, 0), Quaternion.CreateFromAxisAngle(Vector3.UnitX, MathF.PI / 2));
        Run(world, 600);
        Assert.Equal(.25f, world[lying].Position.Y, .01f);
        Assert.Equal(.25f, world[leaning].Position.Y, .01f);
        Assert.Equal(.4f, world[standing].Position.Y, .01f);
        Assert.Equal(.3f, world[drum].Position.Y, .01f);
        Assert.Equal(.3f, world[crate].Position.Y, .01f);
        Assert.Equal(.3f, world[ball].Position.Y, .01f);
        Assert.InRange(world[upper].Position.Y, .24f, .8f);
        foreach (int id in new[] { lying, leaning, standing, drum, crate, ball, upper }) Assert.True(world[id].Sleeping, $"{id} at {world[id]}");
        Assert.True(world.Stats.MaxPenetration < .01f);
    }

    // A floor of triangles must feel like one box: the same distance and no jolt at any seam.
    [Fact]
    public void SeamsOfAFlatMeshDoNotTripAnything()
    {
        RigidShape[] shapes = [RigidShape.Box(new(.4f, .2f, .3f)), RigidShape.Sphere(.3f), RigidShape.Capsule(.4f, .2f, default, Quaternion.CreateFromAxisAngle(Vector3.UnitX, MathF.PI / 2)), RigidShape.Cylinder(.2f, .4f)];
        foreach (var shape in shapes)
            for (int angle = 0; angle < 5; angle++)
            {
                var way = Vector3.Transform(Vector3.UnitX, Quaternion.CreateFromAxisAngle(Vector3.UnitY, angle * .37f));
                var ends = new Vector3[2];
                var turns = new Quaternion[2];
                for (int mesh = 0; mesh < 2; mesh++)
                {
                    var world = new RigidWorld();
                    world.Add(RigidMotion.Static, mesh == 1 ? [RigidShape.Triangles(Grid(60, .37f, (_, _) => 0))] : [RigidShape.Box(new(25, .5f, 25), new(0, -.5f, 0))], default, friction: .3f);
                    float rest = shape.Kind switch { RigidShapeKind.Sphere => .3f, _ => .2f };
                    int id = world.Add(RigidMotion.Dynamic, [shape], new(0, rest, 0), friction: .3f);
                    world.SetVelocity(id, way * 7);
                    float highest = 0;
                    for (int i = 0; i < 240; i++)
                    {
                        world.Step();
                        highest = MathF.Max(highest, world[id].Position.Y - rest);
                    }
                    Assert.True(highest < .02f, $"{shape.Kind} {angle} {mesh} rose {highest}");
                    (ends[mesh], turns[mesh]) = (world[id].Position, world[id].Orientation);
                }
                // A drum stands on four of its many corners, and other four let it turn a little.
                Assert.True(Vector3.Distance(ends[0], ends[1]) < (shape.Hull?.Points.Length > 8 ? .4f : .15f), $"{shape.Kind} {angle}: {ends[0]} and {ends[1]}, turned {string.Join(" and ", turns)}");
            }
    }

    [Fact]
    public void ABoxOfTrianglesHoldsAPileLikeASolidOne()
    {
        var random = new Random(9);
        var world = new RigidWorld();
        world.Add(RigidMotion.Static, [RigidShape.Triangles(Grid(24, .4f, (x, z) => .06f * (x * x + z * z) + .15f * MathF.Sin(3 * x) * MathF.Cos(2.5f * z)))], default);
        // An island in the bowl, turned so that its edges stick out.
        world.Add(RigidMotion.Static, [RigidShape.Triangles(Box(new(.7f, .7f, .7f)))], new(0, .8f, 0), Quaternion.CreateFromAxisAngle(Vector3.Normalize(new(1, .3f, 1)), .7f));
        var ids = new List<int>();
        for (int i = 0; i < 70; i++)
        {
            RigidShape shape = (i % 4) switch
            {
                0 => RigidShape.Box(new(.35f, .2f, .3f)), 1 => RigidShape.Capsule(.3f, .2f), 2 => RigidShape.Cylinder(.15f, .3f), _ => RigidShape.Sphere(.25f)
            };
            ids.Add(world.Add(RigidMotion.Dynamic, [shape], new(i % 7 * .9f - 2.7f, 3 + i / 7 * .8f, i % 5 * .9f - 1.8f),
                Quaternion.CreateFromYawPitchRoll(random.NextSingle() * 6, random.NextSingle() * 6, random.NextSingle() * 6)));
        }
        float deepest = 0;
        for (int i = 0; i < 1500; i++)
        {
            world.Step();
            deepest = MathF.Max(deepest, world.Stats.MaxPenetration);
        }
        Assert.True(deepest < .15f, $"{deepest}");
        foreach (int id in ids)
        {
            var p = world[id].CenterOfMass;
            Assert.True(p.Y > .06f * (p.X * p.X + p.Z * p.Z) + .15f * MathF.Sin(3 * p.X) * MathF.Cos(2.5f * p.Z), $"{id} fell through at {p}");
        }
        Assert.True(world.Stats.Awake < 5, $"{world.Stats}");
        Assert.True(world.Stats.MaxPenetration < .03f, $"{world.Stats}");
    }

    [Fact]
    public void FastShapesDoNotPassThroughAMesh()
    {
        foreach (float speed in new[] { 60f, 300, 1500 })
            foreach (var shape in new[] { RigidShape.Sphere(.05f), RigidShape.Capsule(.2f, .03f), RigidShape.Box(new(.3f, .02f, .05f)), RigidShape.Cylinder(.02f, .1f) })
                for (int i = 0; i < 6; i++)
                {
                    var world = new RigidWorld(Vector3.Zero);
                    world.Add(RigidMotion.Static, [RigidShape.Triangles(Grid(10, .7f, (x, z) => .2f * MathF.Sin(x + z)))], default);
                    int id = world.Add(RigidMotion.Dynamic, [shape], new(i * .21f, 6 + i * .13f, i * .17f));
                    world.SetVelocity(id, new(speed * .2f * i / 6, -speed, 0), new(30, 20, 10));
                    for (int t = 0; t < 30; t++)
                    {
                        world.Step();
                        var p = world[id].CenterOfMass;
                        if (MathF.Abs(p.X) < 6 && MathF.Abs(p.Z) < 6) Assert.True(p.Y > .2f * MathF.Sin(p.X + p.Z) - .02f, $"{shape.Kind} at {speed} fell to {p}");
                    }
                }
    }

    [Fact]
    public void CapsulesRollOverTerrain()
    {
        var land = new Terrain((x, z) => .5f * MathF.Sin(x * .8f) + .5f * MathF.Cos(z * .7f) + .02f * (x * x + z * z), .5f);
        land.Stream(Vector2.Zero, 40);
        var world = new RigidWorld();
        world.AddTerrain(land);
        var ids = Enumerable.Range(0, 20).Select(i => world.Add(RigidMotion.Dynamic, [RigidShape.Capsule(.2f + i % 3 * .3f, .15f + i % 2 * .1f)],
            new(i % 5 * 2 - 4, 6, i / 5 * 2 - 3), Quaternion.CreateFromYawPitchRoll(i, i * 2, i * 3))).ToArray();
        for (int i = 0; i < 1200; i++)
        {
            world.Step();
            foreach (int id in ids)
                if (world[id].CenterOfMass is var p) Assert.True(p.Y > land.Height(p.X, p.Z), $"{id} fell through at {p} on tick {i}");
        }
        Assert.True(world.Stats.Awake < 3 && world.Stats.MaxPenetration < .03f, $"{world.Stats}");
    }

    [Fact]
    public void ACapsuleFloatsLikeTheBallAndTheDrumItIsMadeOf()
    {
        var world = new RigidWorld();
        var water = new Water(0);
        var floats = new Buoyancy(world, water);
        int id = world.Add(RigidMotion.Dynamic, [RigidShape.Capsule(.6f, .3f, density: .5f)], new(0, .2f, 0), Quaternion.CreateFromAxisAngle(Vector3.UnitZ, 1.5f));
        for (int i = 0; i < 900; i++)
        {
            water.Step();
            floats.Step();
            world.Step();
        }
        // Half as dense as water, so the axis lies in the surface.
        Assert.Equal(0, world[id].Position.Y, .02f);
        Assert.Equal(.5f, floats.Submerged(id), .03f);
    }

    [Fact]
    public void MeshesStayStaticAndRejectNonsense()
    {
        var world = new RigidWorld();
        var mesh = Grid(1, 1, (_, _) => 0);
        Assert.Equal(8, mesh.TriangleCount);
        Assert.Throws<ArgumentException>(() => world.Add(RigidMotion.Dynamic, [RigidShape.Triangles(mesh)], default));
        int id = world.Add(RigidMotion.Static, [RigidShape.Triangles(mesh)], default);
        Assert.Throws<InvalidOperationException>(() => world.SetMotion(id, RigidMotion.Dynamic));
        Assert.Throws<ArgumentException>(() => new TriangleMesh([default, Vector3.UnitX], [0, 1, 1]));
        Assert.Throws<ArgumentOutOfRangeException>(() => new TriangleMesh([default, Vector3.UnitX], [0, 1, 2]));
        Assert.Throws<ArgumentOutOfRangeException>(() => RigidShape.Capsule(0, 1));
        Assert.Throws<ArgumentOutOfRangeException>(() => RigidShape.Cylinder(1, float.NaN));
    }
}
