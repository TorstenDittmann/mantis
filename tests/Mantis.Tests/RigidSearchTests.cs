using System.Numerics;
using Mantis.Core;
using Xunit;

namespace Mantis.Tests;

// How a world finds the parts that may touch. The search may change, but not the order of the pairs, because the solver's result depends on it.
public class RigidSearchTests
{
    private static readonly RigidShape Crate = RigidShape.Box(new(.25f));

    // Stacks that sleep, balls that fall among them, a grid of scenery and thin triggers in the way.
    internal static ulong Field(string layout)
    {
        var world = new RigidWorld();
        world.Add(RigidMotion.Static, [RigidShape.Box(new(300, .5f, 300))], new(0, -.5f, 0));
        var random = new SeededRandom(7);
        Vector3 Spot(int i, float gap) => layout switch
        {
            "along x" => new(i * gap - 80, 0, 0),
            "along z" => new(0, 0, i * gap - 80),
            "tower" => new(i % 4 * gap * .5f, i / 4 * 2.6f, 0),
            _ => new(i % 16 * gap * 2 - 16, 0, i / 16 * gap * 2 - 16)
        };
        for (int i = 0; i < 200; i++)
            for (int k = 0; k < 5; k++) world.Add(RigidMotion.Dynamic, [Crate], Spot(i, .8f) + new Vector3(0, .25f + k * .501f, 0));
        for (int i = 0; i < 300; i++) world.Add(RigidMotion.Static, [RigidShape.Box(new(.2f, .1f, .2f))], new(i % 20 * 3 - 30, 6 + i % 7, i / 20 * 3 - 22));
        for (int i = 0; i < 100; i++) world.AddTrigger([RigidShape.Box(new(2, .01f, 2)), RigidShape.Box(new(.1f, 1, .1f))], new(i % 10 * 6 - 30, 4 + i % 3, i / 10 * 6 - 30));
        var balls = new List<int>();
        for (int i = 0; i < 150; i++)
            balls.Add(world.Add(RigidMotion.Dynamic, [RigidShape.Sphere(random.Range(.1f, .4f))],
                Spot((int)random.Range(0, 200), .8f) + new Vector3(random.Range(-.3f, .3f), random.Range(3f, 20), random.Range(-.3f, .3f)), restitution: .3f));
        ulong hash = 14695981039346656037;
        void Mix(ulong value) => hash = (hash ^ value) * 1099511628211;
        for (int tick = 0; tick < 150; tick++)
        {
            if (tick == 60) world.SetEnabled(balls[3], false);
            if (tick % 10 == 0) world.SetVelocity(balls[tick / 10], new(60, 5, -40));
            world.Step();
            foreach (var e in world.TriggerEvents) Mix((ulong)(uint)e.Trigger << 33 | (ulong)(uint)e.Body << 1 | (e.Entered ? 1u : 0));
            if (tick % 10 == 9) Mix(world.Digest());
            Mix((ulong)world.Stats.Pairs);
        }
        return hash;
    }

    // Recorded with the plain sweep along X that compared every pair of boxes which overlap there.
    [Theory]
    [InlineData("along x", 15950894450623025012UL)]
    [InlineData("along z", 47857807614770131UL)]
    [InlineData("field", 391966175194349806UL)]
    [InlineData("tower", 11031690878336433891UL)]
    public void PairsKeepTheOrderOfASweepAlongX(string layout, ulong digest) => Assert.Equal(digest, Field(layout));

    // Neighbors in a pile have ids that differ by one, and the default hash of such a pair is the same few numbers.
    [Fact]
    public void PairsOfNeighborsSpreadOverTheTable()
    {
        foreach (int apart in (int[])[0, 1, 2, 40, 64])
        {
            var hashes = new HashSet<int>();
            for (int i = 0; i < 10_000; i++) hashes.Add(PairHash.Shared.GetHashCode((ulong)(uint)i << 32 | (uint)(i + apart)));
            Assert.InRange(hashes.Count, 9_900, 10_000);
        }
    }

    [Fact]
    public void QueriesFollowSparseAndBulkChangesToCompoundBodies()
    {
        var world = new RigidWorld();
        RigidShape[] shapes = [Crate, RigidShape.Sphere(.25f, new(1, 0, 0))];
        for (int i = 0; i < 256; i++)
            world.Add(i % 2 == 0 ? RigidMotion.Static : RigidMotion.Kinematic, shapes, new(i * 4, 0, 0));
        var saved = world.Save();
        var hits = new List<RigidRayHit>();
        var overlap = new List<int>();
        void Check(int id, float height)
        {
            var at = new Vector3(id * 4 + 1, height, 0);
            Assert.Single(Cast(at));
            Assert.Equal((id, 1), (hits[0].Body, hits[0].Shape));
            Assert.Equal(1, world.Overlap(Crate, at, overlap));
            Assert.Equal(id, overlap[0]);
        }
        List<RigidRayHit> Cast(Vector3 at)
        {
            world.CastRayAll(at + Vector3.UnitZ, at - Vector3.UnitZ, hits);
            return hits;
        }

        Check(0, 0);
        for (int i = 0; i < 256; i++)
        {
            int id = i * 73 % 256;
            world.SetPose(id, new(id * 4, -100, 0), Quaternion.Identity);
            world.SetPose(id, new(id * 4, 100, 0), Quaternion.Identity);
            Assert.Empty(Cast(new(id * 4 + 1, 0, 0)));
            Check(id, 100);
        }
        for (int i = 0; i < 256; i++) world.SetPose(i, new(i * 4, 5, 0), Quaternion.Identity);
        for (int i = 0; i < 256; i++) Check(i, 5);
        world.SetPose(3, new(12, 7, 0), Quaternion.Identity);
        world.Restore(saved);
        for (int i = 0; i < 256; i++) Check(i, 0);
    }

    [Fact]
    public void MovingASupportAwayWakesWhatRestsOnIt()
    {
        var world = new RigidWorld();
        int shelf = world.Add(RigidMotion.Static, [RigidShape.Box(new(2, .1f, 2))], new(0, 2, 0));
        int below = world.Add(RigidMotion.Dynamic, [Crate], new(0, 2.35f, 0)), above = world.Add(RigidMotion.Dynamic, [Crate], new(0, 2.85f, 0));
        for (int i = 0; i < 120; i++) world.Step();
        Assert.True(world[below].Sleeping && world[above].Sleeping);
        world.SetPose(shelf, new(20, 2, 0), Quaternion.Identity);
        for (int i = 0; i < 30; i++) world.Step();
        Assert.InRange(world[below].Position.Y, -10, 1.6f);
        Assert.InRange(world[above].Position.Y, -10, 2.1f);
    }

    // Scenery and moving bodies have a search tree each. Whatever moves or changes sides has to show in the next answer.
    [Fact]
    public void RaysFollowBodiesThatChangeWhatTheyAre()
    {
        var world = new RigidWorld(Vector3.Zero);
        for (int i = 0; i < 50; i++) world.Add(RigidMotion.Static, [Crate], new(i * 2, 0, 0));
        int body = world.Add(RigidMotion.Static, [Crate], new(0, 5, 0));
        bool Hit(Vector3 at) => world.CastRay(at + new Vector3(0, 0, 4), at - new Vector3(0, 0, 4), out var hit) && hit.Body == body;
        Assert.True(Hit(new(0, 5, 0)));
        world.SetPose(body, new(0, 8, 0), Quaternion.Identity);
        Assert.True(Hit(new(0, 8, 0)));
        Assert.False(Hit(new(0, 5, 0)));
        world.SetMotion(body, RigidMotion.Dynamic);
        world.SetVelocity(body, new(0, 60, 0));
        world.Step();
        Assert.True(Hit(new(0, 9, 0)));
        world.SetMotion(body, RigidMotion.Static);
        world.SetPose(body, new(0, 3, 0), Quaternion.Identity);
        Assert.True(Hit(new(0, 3, 0)));
        world.SetEnabled(body, false);
        Assert.False(Hit(new(0, 3, 0)));
        world.SetEnabled(body, true);
        Assert.True(Hit(new(0, 3, 0)));
        world.Remove(body);
        Assert.False(Hit(new(0, 3, 0)));
    }

    // Two worlds may share a mesh and run on two threads, such as a server's rooms or parallel tests.
    [Fact]
    public void WorldsOnSeveralThreadsShareAMesh()
    {
        var points = new List<Vector3>();
        var triangles = new List<int>();
        for (int z = 0; z < 24; z++)
            for (int x = 0; x < 24; x++)
            {
                int at = points.Count;
                points.AddRange([new(x, (x * 7 + z * 3) % 5 * .1f, z), new(x + 1, 0, z), new(x + 1, .1f, z + 1), new(x, .2f, z + 1)]);
                triangles.AddRange([at, at + 2, at + 1, at, at + 3, at + 2]);
            }
        var mesh = new TriangleMesh([.. points], [.. triangles]);
        ulong Run(int _)
        {
            var world = new RigidWorld();
            world.Add(RigidMotion.Static, [RigidShape.Triangles(mesh)], default);
            for (int i = 0; i < 40; i++) world.Add(RigidMotion.Dynamic, [RigidShape.Sphere(.3f)], new(1 + i % 8 * 2.7f, 1.5f, 1 + i / 8 * 4.1f));
            for (int i = 0; i < 90; i++) world.Step();
            return world.Digest();
        }
        ulong alone = Run(0);
        var together = new ulong[16];
        Parallel.For(0, together.Length, new() { MaxDegreeOfParallelism = 4 }, i => together[i] = Run(i));
        Assert.All(together, digest => Assert.Equal(alone, digest));
    }
}
