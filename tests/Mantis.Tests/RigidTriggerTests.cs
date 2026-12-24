using System.Numerics;
using Mantis.Core;
using Xunit;

namespace Mantis.Tests;

// PHYS-06. Triggers, layers, and what a save keeps of them.
public class RigidTriggerTests
{
    private static readonly RigidShape Unit = RigidShape.Box(new(.5f));

    [Fact]
    public void ATriggerReportsEachVisitOnce()
    {
        var world = new RigidWorld(Vector3.Zero);
        int area = world.AddTrigger([RigidShape.Box(new(1))], default);
        int wall = world.Add(RigidMotion.Static, [Unit], default);
        int crate = world.Add(RigidMotion.Dynamic, [Unit], new(-4, 0, 0));
        int cart = world.Add(RigidMotion.Kinematic, [Unit], new(0, 0, 4));
        world.Ignore(wall, crate);
        world.Ignore(cart, crate);
        world.SetVelocity(crate, new(3, 0, 0));
        world.SetVelocity(cart, new(0, 0, -3));
        var log = new List<(long, RigidTriggerEvent)>();
        for (int i = 0; i < 200; i++)
        {
            world.Step();
            foreach (var e in world.TriggerEvents) log.Add((world.Tick, e));
        }
        // 2.5 units at 3 units a second, past the slop, and 5.5 to the far side.
        Assert.Equal([(51, new(area, crate, true)), (51, new(area, cart, true)), (110, new(area, crate, false)), (110, new(area, cart, false))], log);
        // It stopped nothing.
        Assert.Equal(new Vector3(3, 0, 0), world[crate].Velocity);
        Assert.True(world[area].Trigger);
        Assert.Equal(0, world.ContactCount);
    }

    [Fact]
    public void AFastBodyCannotSkipAThinBeam()
    {
        for (int i = 0; i < 40; i++)
        {
            var world = new RigidWorld(Vector3.Zero);
            int beam = world.AddTrigger([RigidShape.Capsule(5, .01f)], default);
            int bullet = world.Add(RigidMotion.Dynamic, [RigidShape.Sphere(.03f)], new(-20 - i * .13f, 1, 0));
            int miss = world.Add(RigidMotion.Dynamic, [RigidShape.Sphere(.03f)], new(-20 - i * .13f, 1, .05f));
            world.SetVelocity(bullet, new(400, 0, 0));
            world.SetVelocity(miss, new(400, 0, 0));
            var log = new List<RigidTriggerEvent>();
            for (int t = 0; t < 12; t++)
            {
                world.Step();
                log.AddRange(world.TriggerEvents);
            }
            Assert.Equal([new(beam, bullet, true), new(beam, bullet, false)], log);
        }
    }

    [Fact]
    public void RemovingAndDisablingLeaves()
    {
        var world = new RigidWorld(Vector3.Zero);
        int area = world.AddTrigger([RigidShape.Sphere(2)], default);
        int a = world.Add(RigidMotion.Dynamic, [Unit], default), b = world.Add(RigidMotion.Dynamic, [Unit], new(0, 1.2f, 0)), c = world.Add(RigidMotion.Dynamic, [Unit], new(0, -1.2f, 0));
        var inside = new List<int>();
        world.Step();
        Assert.Equal(3, world.Inside(area, inside));
        Assert.Equal([a, b, c], inside);
        for (int i = 0; i < 60; i++) world.Step();
        Assert.True(world[a].Sleeping && world.IsInside(area, a) && world.TriggerEvents.IsEmpty);
        world.Remove(a);
        world.SetEnabled(b, false);
        Assert.False(world.IsInside(area, a));
        int d = world.Add(RigidMotion.Dynamic, [Unit], default);
        Assert.Equal(a, d);
        world.Step();
        // The old body leaves, and the new one in its slot enters.
        Assert.Equal([new(area, a, false), new(area, d, true), new(area, b, false)], world.TriggerEvents.ToArray());
        world.SetPose(area, new(50, 0, 0), Quaternion.Identity);
        world.Step();
        Assert.Equal([new(area, d, false), new(area, c, false)], world.TriggerEvents.ToArray());
        Assert.Throws<ArgumentException>(() => world.AddTrigger([Unit], default, motion: RigidMotion.Dynamic));
        Assert.Throws<InvalidOperationException>(() => world.SetMotion(area, RigidMotion.Dynamic));
    }

    [Fact]
    public void LayersDecideWhatTouches()
    {
        var world = new RigidWorld();
        world.SetLayersMeet(1, 2, false);
        int floor = world.Add(RigidMotion.Static, [RigidShape.Box(new(5, .5f, 5))], new(0, -.5f, 0), layer: 1);
        world.Add(RigidMotion.Static, [RigidShape.Box(new(5, .5f, 5))], new(0, -5.5f, 0));
        int solid = world.Add(RigidMotion.Dynamic, [Unit], new(-2, .5f, 0));
        int ghost = world.Add(RigidMotion.Dynamic, [Unit], new(2, .5f, 0), layer: 2);
        int area = world.AddTrigger([RigidShape.Box(new(5, 1, 5))], new(0, .5f, 0), layer: 1);
        for (int i = 0; i < 200; i++) world.Step();
        Assert.Equal(.5f, world[solid].Position.Y, .01f);
        Assert.Equal(-4.5f, world[ghost].Position.Y, .01f);
        Assert.True(world.IsInside(area, solid) && !world.IsInside(area, ghost));
        Assert.True(world[solid].Sleeping);
        // It falls once it changes its layer, and also when the layers stop meeting.
        world.SetLayer(solid, 2);
        for (int i = 0; i < 200; i++) world.Step();
        Assert.Equal(-4.5f, world[solid].Position.Y, .01f);
        world.SetLayersMeet(0, 2, false);
        for (int i = 0; i < 20; i++) world.Step();
        Assert.True(world[solid].Position.Y < -4.6f && world[ghost].Position.Y < -4.6f);
        Assert.Equal((1, 2), (world[floor].Layer, world[solid].Layer));
        Assert.Throws<ArgumentOutOfRangeException>(() => world.SetLayer(solid, 32));
    }

    // Everything that PHYS-06 added, in one small world.
    private static RigidWorld Machine()
    {
        var world = new RigidWorld();
        world.SetLayersMeet(1, 2, false);
        var floor = new TriangleMesh([new(-6, 0, -6), new(-6, 0, 6), new(6, 0, 6), new(6, 0, -6)], [0, 1, 2, 0, 2, 3]);
        int ground = world.Add(RigidMotion.Static, [RigidShape.Triangles(floor)], default);
        world.AddTrigger([RigidShape.Box(new(1, .5f, 6))], new(0, .5f, 0));
        world.AddTrigger([RigidShape.Capsule(2, .1f)], new(2, 1, 0), motion: RigidMotion.Kinematic, layer: 1);
        for (int i = 0; i < 12; i++)
            world.Add(RigidMotion.Dynamic, [i % 3 == 0 ? RigidShape.Capsule(.3f, .2f) : i % 3 == 1 ? RigidShape.Cylinder(.2f, .3f) : Unit],
                new(i % 4 * 1.2f - 3, .8f + i / 4 * 1.2f, i % 3 - 1), Quaternion.CreateFromAxisAngle(Vector3.UnitX, i), layer: i % 3);
        for (int i = 3; i < 15; i++) world.SetVelocity(i, new(2.5f, 0, 0));
        world.SetVelocity(2, new(-.5f, 0, 0));
        int lift = world.Add(RigidMotion.Dynamic, [RigidShape.Box(new(.6f, .1f, .6f))], new(-4, .3f, 0));
        int slide = world.AddSlider(ground, lift, new(-4, .3f, 0), Vector3.UnitY, 0, 2);
        world.RunJoint(slide, .5f, 200);
        int arm = world.Add(RigidMotion.Dynamic, [RigidShape.Box(new(.1f, .1f, .6f))], new(-4, .3f, 1.2f));
        world.AddWeld(lift, arm, new(-4, .3f, .6f), breakForce: 500);
        int probe = world.Add(RigidMotion.Dynamic, [RigidShape.Sphere(.2f)], new(4, 2, 0));
        world.MoveMotor(world.AddMotor(ground, probe, 60, 10), new(0, 2, 2));
        return world;
    }

    [Fact]
    public void ASaveKeepsTriggersLayersAndMotors()
    {
        var world = Machine();
        var log = new List<(long, RigidTriggerEvent)>();
        var saves = new List<byte[]>();
        for (int i = 0; i < 300; i++)
        {
            if (i % 37 == 0) saves.Add(world.Save());
            if (i == 100) world.SetLayer(5, 2);
            if (i == 140) world.SetLayersMeet(0, 1, false);
            world.Step();
            foreach (var e in world.TriggerEvents) log.Add((world.Tick, e));
        }
        Assert.True(log.Count > 12 && log.Any(e => !e.Item2.Entered), $"{log.Count}");
        foreach (var save in saves)
        {
            // Once into a new process, and once back in time.
            foreach (var copy in new[] { Machine(), Copy(world) })
            {
                copy.Restore(save);
                Assert.Equal(save, copy.Save());
                var again = new List<(long, RigidTriggerEvent)>();
                long from = copy.Tick;
                while (copy.Tick < 300)
                {
                    if (copy.Tick == 100) copy.SetLayer(5, 2);
                    if (copy.Tick == 140) copy.SetLayersMeet(0, 1, false);
                    copy.Step();
                    foreach (var e in copy.TriggerEvents) again.Add((copy.Tick, e));
                }
                Assert.Equal(log.Where(e => e.Item1 > from), again);
                Assert.Equal(world.Digest(), copy.Digest());
            }
        }

        static RigidWorld Copy(RigidWorld world)
        {
            var copy = Machine();
            copy.Restore(world.Save());
            return copy;
        }
    }

    [Fact]
    public void ASaveOfAnotherMeshOrTriggerIsRejected()
    {
        static RigidWorld Build(float height, bool trigger)
        {
            var world = new RigidWorld();
            world.Add(RigidMotion.Static, [RigidShape.Triangles(new([default, new(0, height, 1), Vector3.UnitX], [0, 1, 2]))], default);
            if (trigger) world.AddTrigger([Unit], default);
            else world.Add(RigidMotion.Static, [Unit], default, friction: 0);
            return world;
        }
        var save = Build(0, true).Save();
        Build(0, true).Restore(save);
        Assert.Throws<InvalidDataException>(() => Build(.1f, true).Restore(save));
        Assert.Throws<InvalidDataException>(() => Build(0, false).Restore(save));
    }
}
