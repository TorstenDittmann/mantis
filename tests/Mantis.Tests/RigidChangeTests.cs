using System.Numerics;
using Mantis.Core;
using Xunit;

namespace Mantis.Tests;

/// <summary>Bodies that change type, leave the world and come back, and the contacts they report.</summary>
public sealed class RigidChangeTests
{
    private static readonly RigidShape Unit = RigidShape.Box(new(.5f));

    // A floor, a shelf and a crate at rest on the shelf.
    private static (RigidWorld World, int Shelf, int Crate) Shelf()
    {
        var world = new RigidWorld();
        world.Add(RigidMotion.Static, [RigidShape.Box(new(10, .5f, 10))], new(0, -.5f, 0));
        int shelf = world.Add(RigidMotion.Static, [RigidShape.Box(new(1, .1f, 1))], new(0, 3, 0));
        int crate = world.Add(RigidMotion.Dynamic, [Unit], new(0, 3.6f, 0));
        Run(world, 60);
        Assert.True(world[crate].Sleeping);
        return (world, shelf, crate);
    }

    private static void Run(RigidWorld world, int ticks)
    {
        for (int i = 0; i < ticks; i++) world.Step();
    }

    [Fact]
    public void ALooseShelfFallsWithWhatItCarries()
    {
        var (world, shelf, crate) = Shelf();
        world.SetMotion(shelf, RigidMotion.Dynamic);
        Assert.False(world[crate].Sleeping);
        Run(world, 200);
        Assert.InRange(world[shelf].Position.Y, .09f, .11f);
        Assert.InRange(world[crate].Position.Y, .69f, .71f);
        world.SetMotion(shelf, RigidMotion.Static);
        world.SetVelocity(shelf, new(0, 9, 0));
        Run(world, 30);
        Assert.InRange(world[shelf].Position.Y, .09f, .11f);
    }

    [Fact]
    public void ARemovedShelfDropsTheCrateAndFreesItsSlot()
    {
        var (world, shelf, crate) = Shelf();
        int rope = world.AddRope(shelf, crate, new(0, 3, 0), new(0, 3.6f, 0), 10);
        world.Remove(shelf);
        Assert.False(world.Contains(shelf));
        Assert.Throws<ArgumentOutOfRangeException>(() => world[shelf]);
        Assert.Throws<ArgumentOutOfRangeException>(() => world.Joint(rope));
        Run(world, 120);
        Assert.InRange(world[crate].Position.Y, .49f, .51f);
        // A compound body does not fit the slot. A single shape does.
        Assert.Equal(3, world.Add(RigidMotion.Dynamic, [Unit, RigidShape.Sphere(.5f, new(1, 0, 0))], new(5, 3, 0)));
        Assert.Equal(shelf, world.Add(RigidMotion.Dynamic, [Unit], new(0, 3, 0)));
        Assert.Equal(rope, world.AddRope(shelf, crate, new(0, 3, 0), new(0, .5f, 0), 10));
        Run(world, 200);
        Assert.InRange(world[shelf].Position.Y, 1.49f, 1.51f);
    }

    [Fact]
    public void ContactsTellImpactFromRest()
    {
        var world = new RigidWorld();
        int floor = world.Add(RigidMotion.Static, [RigidShape.Box(new(10, .5f, 10))], new(0, -.5f, 0));
        int crate = world.Add(RigidMotion.Dynamic, [Unit], new(2, 2.5f, 1));
        float speed = 0, impulse = 0;
        for (int i = 0; i < 100; i++)
        {
            world.Step();
            if (world.ContactCount == 0) continue;
            var c = world.Contact(0);
            Assert.Equal((floor, crate), (c.BodyA, c.BodyB));
            Assert.Equal(1, c.Normal.Y, 1e-3f);
            speed = MathF.Max(speed, c.Speed);
            impulse = MathF.Max(impulse, c.Impulse);
        }
        // Two units of fall. The momentum of one unit of mass stops within a tick or two.
        Assert.InRange(speed, 6, 6.5f);
        Assert.InRange(impulse, 3, 7);
        var rest = world.Contact(0);
        Assert.Equal(9.81f / 60, rest.Impulse, 1e-3f);
        Assert.InRange(rest.Speed, 0, .05f);
        Assert.True((rest.Point - new Vector3(2, 0, 1)).Length() < .01f);
    }

    [Fact]
    public void SavesKeepChangedAndRemovedBodies()
    {
        RigidWorld Build()
        {
            var world = new RigidWorld();
            world.Add(RigidMotion.Static, [RigidShape.Box(new(10, .5f, 10))], new(0, -.5f, 0));
            for (int i = 0; i < 6; i++) world.Add(RigidMotion.Static, [Unit], new(0, .5f + i, 0));
            return world;
        }
        var world = Build();
        for (int i = 3; i <= 6; i++) world.SetMotion(i, RigidMotion.Dynamic);
        world.SetVelocity(6, new(2, 0, 0));
        world.Remove(2);
        for (int tick = 0; tick < 150; tick++)
        {
            if (tick % 25 == 0)
            {
                var copy = Build();
                copy.Restore(world.Save());
                Assert.Equal(world.Save(), copy.Save());
                Assert.False(copy.Contains(2));
                Assert.Equal(RigidMotion.Dynamic, copy[4].Motion);
                var ahead = Build();
                ahead.Restore(world.Save());
                for (int i = 0; i < 40; i++)
                {
                    copy.Step();
                    ahead.Step();
                }
                Assert.Equal(copy.Digest(), ahead.Digest());
            }
            world.Step();
        }
        // Back to before the removal.
        var early = Build();
        var save = early.Save();
        early.Remove(1);
        early.Restore(save);
        Assert.True(early.Contains(1));
        Assert.Equal(1, early.Add(RigidMotion.Static, [Unit], default) - 6);
    }

    [Fact]
    public void SavesFromTheFirstVersionStillLoad()
    {
        // Written by Mantis before motion types and removed slots were saved, at tick 20 of this world.
        const string save = "TVJXMQMAAADIDYwSiu5AiRQAAAAAAAAAAAAAAMP1HMEAAAAAAQAAAAEAAAAEAAAAAgAAAAAAAAAA4KM4AAAAAAAAAAAAAAC/AAAAAAAAAAAAAAAAAAAAAAAAgD8AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAKLwPbmm9v8+FtqHuUKBLTZGGSy41al4NgAAgD/+/IS2+O8wNmiNhLdtIQi4SgUZtsw6djcAzcxMPuH/EkAZ9F4/AAAAAAAAAAAAAAAAAAAAAAAAgD9mxFs/YacgwAAAAAAAAAAAAAAAAAAAAAAAAAAAAAEAAAACAAAAAAAAAAIAAAAAAABAAAAAPwAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAmpmZPwAAAAAAAAAAAAAAAAAAAAAAAIB/AACAfwH//////////wAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAQAAAAQAAAABAAAAAAAAAAAAAAABAAAAAAAAAAQAAAAAAAAAAACAPwAAAAAAAAAAAAAAAAAAgL8AAIC/AAAAAAAAAACamRk/AAAAAAAAAAA/IDAA7wgAv0r7/z7XEwC/Kfr/vlb7/77lAgC/AMCWuFmqGDzN+JE6WWcPun8gMAAh7v8+v/v/PnYOAL/rAgA/4fr/vgj7/74AIIi4fTE2PC7i5LjXCFU6vyAwAF/j/z5W+/8+FOP/PhT7/z5K+/++fAIAPwBAlbgGoBg8p6wluUZSSTr/IDAAUA4Av+H6/z5S2P8+dgIAv7/7/742+v8+AOCjuK42NjyKLF665ryHugp8eoqkh/j2";
        var world = new RigidWorld();
        world.Add(RigidMotion.Static, [RigidShape.Box(new(5, .5f, 5))], new(0, -.5f, 0));
        world.Add(RigidMotion.Dynamic, [Unit], new(0, .6f, 0));
        world.Add(RigidMotion.Dynamic, [RigidShape.Sphere(.2f)], new(2, 1, 0));
        world.Restore(Convert.FromBase64String(save));
        Assert.Equal(20, world.Tick);
        Run(world, 100);
        Assert.Equal(4915271299927088228UL, world.Digest());
    }
}
