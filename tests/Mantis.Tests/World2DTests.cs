using System.Numerics;
using Mantis.Core;
using Xunit;

namespace Mantis.Tests;

public sealed class World2DTests
{
    // '#' solid, '-' ledge, '/' and '\' ramps.
    internal static TileCollider Level(params string[] rows) => new(0, 0, rows.Max(r => r.Length), rows.Length, 16, 16, (x, y) =>
        (x < rows[y].Length ? rows[y][x] : ' ') switch
        {
            '#' => TileShape.Solid,
            '-' => TileShape.Ledge,
            '/' => TileShape.RampUp,
            '\\' => TileShape.RampDown,
            _ => null
        });

    private static void Run(World2D world, int ticks)
    {
        for (int i = 0; i < ticks; i++) world.Step();
    }

    [Fact]
    public void ABoxRestsOnTilesAndSleeps()
    {
        var world = new World2D();
        world.AddTiles(Level("        ", "        ", "        ", "########"));
        int box = world.Add(RigidMotion.Dynamic, Shape2D.Box(8, 8), new(64, 10));
        Run(world, 180);
        Assert.InRange(world[box].Position.Y, 39.9f, 40.2f);
        Assert.InRange(world[box].Position.X, 63.9f, 64.1f);
        Assert.True(world[box].Sleeping);
    }

    [Fact]
    public void ABoxSlidesOverTheSeamsBetweenTiles()
    {
        var world = new World2D();
        world.AddTiles(Level(new string(' ', 60), new string(' ', 60), new string('#', 60)), friction: 0);
        int box = world.Add(RigidMotion.Dynamic, Shape2D.Box(6, 6), new(20, 26), friction: 0);
        world.SetVelocity(box, new(300, 0));
        for (int i = 0; i < 120; i++)
        {
            world.Step();
            Assert.InRange(world[box].Velocity.X, 299.9f, 300.1f);
            Assert.InRange(world[box].Velocity.Y, -1f, 16f);
            Assert.True(MathF.Abs(world[box].AngularVelocity) < .01f);
        }
    }

    [Fact]
    public void AStackOfBoxesStands()
    {
        var world = new World2D();
        world.Add(RigidMotion.Static, Shape2D.Box(200, 10), new(0, 10));
        var ids = Enumerable.Range(0, 10).Select(i => world.Add(RigidMotion.Dynamic, Shape2D.Box(8, 8), new(0, -8 - 16 * i))).ToArray();
        Run(world, 300);
        for (int i = 0; i < ids.Length; i++)
        {
            Assert.InRange(world[ids[i]].Position.X, -.5f, .5f);
            Assert.InRange(world[ids[i]].Position.Y, -8 - 16 * i - .1f, -8 - 16 * i + 1.5f);
        }
        Assert.All(ids, id => Assert.True(world[id].Sleeping));
    }

    [Fact]
    public void ABallRollsDownARampOntoTheFloor()
    {
        var world = new World2D();
        world.AddTiles(Level("       ", "\\                    ", "#\\", "##\\", "####################"));
        int ball = world.Add(RigidMotion.Dynamic, Shape2D.Circle(5), new(8, 10));
        Run(world, 90);
        var state = world[ball];
        Assert.True(state.Position.X > 60, $"{state}");
        Assert.InRange(state.Position.Y, 58, 59.5f);
        Assert.True(state.AngularVelocity > 5);
    }

    [Fact]
    public void ThingsPassALedgeFromBelowAndLandOnIt()
    {
        var world = new World2D();
        world.AddTiles(Level("     ", "     ", "     ", "-----", "     ", "     ", "     ", "#####"));
        foreach (var shape in new[] { Shape2D.Box(5, 5), Shape2D.Circle(5), Shape2D.Capsule(new(-3, 0), new(3, 0), 4) })
        {
            int id = world.Add(RigidMotion.Dynamic, shape, new(40, 100));
            world.SetVelocity(id, new(0, -420));
            float top = float.MaxValue;
            for (int i = 0; i < 180; i++)
            {
                world.Step();
                top = MathF.Min(top, world[id].Position.Y);
            }
            Assert.True(top < 30, $"rose to {top}");
            Assert.InRange(world[id].Position.Y, 42, 44.5f);
            world.Remove(id);
        }
    }

    [Theory]
    [InlineData(3000)]
    [InlineData(20000)]
    public void AFastBulletStopsAtOneTile(float speed)
    {
        var world = new World2D(Vector2.Zero);
        world.AddTiles(Level("                #", "                #", "                #"));
        world.Add(RigidMotion.Static, Shape2D.Box(1, 100), new(-100, 0));
        int right = world.Add(RigidMotion.Dynamic, Shape2D.Circle(2), new(20, 24));
        int left = world.Add(RigidMotion.Dynamic, Shape2D.Circle(2), new(20, 40));
        world.SetVelocity(right, new(speed, 0));
        world.SetVelocity(left, new(-speed, 0));
        Run(world, 60);
        Assert.InRange(world[right].Position.X, 0, 255);
        Assert.InRange(world[left].Position.X, -99, 200);
    }

    [Fact]
    public void ABouncyBallKeepsItsHeight()
    {
        var world = new World2D();
        world.Add(RigidMotion.Static, Shape2D.Box(100, 10), new(0, 110));
        int ball = world.Add(RigidMotion.Dynamic, Shape2D.Circle(5), new(0, 0), restitution: .8f);
        float top = float.MaxValue;
        bool hit = false;
        for (int i = 0; i < 90; i++)
        {
            world.Step();
            hit |= world[ball].Velocity.Y < -10;
            if (hit) top = MathF.Min(top, world[ball].Position.Y);
        }
        // 95 pixels times the square of the restitution.
        Assert.InRange(95 - top, 53, 68);
    }

    [Fact]
    public void APlatformCarriesABoxAndArrivesExactly()
    {
        var world = new World2D();
        int platform = world.Add(RigidMotion.Kinematic, Shape2D.Box(20, 3), new(50.3f, 50.7f));
        int box = world.Add(RigidMotion.Dynamic, Shape2D.Box(5, 5), new(50, 42));
        Run(world, 60);
        for (int i = 1; i <= 120; i++)
        {
            var target = new Vector2(50.3f + i * .5f, 50.7f);
            world.MoveTo(platform, target);
            world.Step();
            Assert.Equal(target, world[platform].Position);
        }
        Assert.InRange(world[box].Position.X, 105, 112);
        world.Step();
        Assert.Equal(new Vector2(110.3f, 50.7f), world[platform].Position);
    }

    [Fact]
    public void ALineOfTilesHasNoGhostCorners()
    {
        // Slide many shapes over floors with ramps, and look for sudden stops.
        var world = new World2D(new(0, 900));
        world.AddTiles(Level(new string(' ', 40), new string(' ', 40), new string(' ', 40), "          /\\         /##\\               ", new string('#', 40)), friction: 0);
        int ball = world.Add(RigidMotion.Dynamic, Shape2D.Circle(6), new(10, 57), friction: 0);
        world.SetVelocity(ball, new(400, 0));
        for (int i = 0; i < 85; i++)
        {
            world.Step();
            Assert.True(world[ball].Velocity.X > 100, $"tick {i}: {world[ball]}");
        }
    }

    [Fact]
    public void CompoundTriggersMergeChangesInIdOrderAfterRestore()
    {
        var world = new World2D(Vector2.Zero);
        Shape2D[] area = [Shape2D.Box(8, 6), Shape2D.Box(8, 6, new(2, 0))];
        Shape2D[] parts = [Shape2D.Circle(1), Shape2D.Circle(1, new(1, 0))];
        int first = world.AddTrigger(area, default);
        int a = world.Add(RigidMotion.Kinematic, parts, new(1, 0));
        int second = world.AddTrigger(area, default);
        int b = world.Add(RigidMotion.Kinematic, parts, new(30, 0));
        int c = world.Add(RigidMotion.Kinematic, parts, new(-2, 0));
        world.Step();
        Assert.Equal([new(first, a, true), new(first, c, true), new(second, a, true), new(second, c, true)], world.TriggerEvents.ToArray());
        var save = world.Save();
        for (int pass = 0; pass < 2; pass++)
        {
            if (pass == 1)
            {
                world.Remove(first);
                world.Restore(save);
            }
            world.SetEnabled(a, false);
            world.SetPose(b, default);
            world.SetEnabled(second, false);
            world.Step();
            Assert.Equal([new(first, a, false), new(first, b, true), new(second, a, false), new(second, c, false)], world.TriggerEvents.ToArray());
            Assert.True(world.IsInside(first, b));
            Assert.True(world.IsInside(first, c));
            world.Step();
            Assert.True(world.TriggerEvents.IsEmpty);
        }
    }

    [Fact]
    public void TriggersReportWhoEntersAndLeaves()
    {
        var world = new World2D(Vector2.Zero);
        int area = world.AddTrigger([Shape2D.Box(10, 10)], new(50, 0)), thin = world.AddTrigger([Shape2D.Box(.5f, 10)], new(100, 0));
        int ball = world.Add(RigidMotion.Dynamic, Shape2D.Circle(2), default);
        world.SetVelocity(ball, new(600, 0));
        var events = new List<RigidTriggerEvent>();
        for (int i = 0; i < 20; i++)
        {
            world.Step();
            events.AddRange(world.TriggerEvents);
        }
        Assert.Equal([new(area, ball, true), new(area, ball, false), new(thin, ball, true), new(thin, ball, false)], events);
    }

    [Fact]
    public void QueriesFindTilesAndBodies()
    {
        var world = new World2D();
        int tiles = world.AddTiles(Level("    ", "  # ", "####"));
        int box = world.Add(RigidMotion.Static, Shape2D.Box(4, 4), new(8, 28));
        Assert.True(world.CastRay(new(0, 28), new(60, 28), out var hit));
        Assert.Equal((box, new Vector2(4, 28), new Vector2(-1, 0)), (hit.Body, hit.Point, hit.Normal));
        Assert.True(world.CastRay(new(0, 28), new(60, 28), out hit, new() { Except = box }));
        Assert.Equal((tiles, new Vector2(32, 28)), (hit.Body, hit.Point));
        Assert.False(world.CastRay(new(0, 4), new(60, 4), out _));
        Assert.True(world.CastShape(Shape2D.Circle(3), new(40, -20), new(40, 40), out hit));
        Assert.Equal(tiles, hit.Body);
        Assert.InRange(-20 + hit.Fraction * 60, 12.99f, 13.01f);
        // Along the floor it touches.
        Assert.False(world.CastShape(Shape2D.Box(3, 3), new(55, 29), new(58, 29), out _));
        var found = new List<int>();
        Assert.Equal(2, world.Overlap(Shape2D.Circle(6), new(8, 30), found));
        Assert.Equal([tiles, box], found);
        Assert.False(world.Overlaps(Shape2D.Box(4, 4), new(24, 28)));
    }

    [Fact]
    public void ChangedTilesDropWhatRestedOnThem()
    {
        var layer = new TileLayer("ground", 5, 4, 16, 16);
        var solid = new Tile(0);
        for (int x = 0; x < 5; x++) layer[x, 3] = solid;
        var world = new World2D();
        world.AddTiles(new TileCollider([layer], (l, x, y) => l[x, y] == default ? null : TileShape.Solid));
        int box = world.Add(RigidMotion.Dynamic, Shape2D.Box(6, 6), new(40, 41));
        Run(world, 120);
        Assert.True(world[box].Sleeping);
        layer[2, 3] = default;
        Run(world, 60);
        Assert.True(world[box].Position.Y > 100);
    }

    [Fact]
    public void ASaveContinuesBitForBit()
    {
        World2D Build()
        {
            var world = new World2D();
            world.AddTiles(Level("              ", "              ", "   ---        ", "         /##  ", "##############"));
            world.Add(RigidMotion.Static, [Shape2D.Box(10, 600, new(-10, 0)), Shape2D.Box(10, 600, new(234, 0))], default);
            for (int i = 0; i < 24; i++)
            {
                var at = new Vector2(20 + i * 7 % 180, -20 - 14 * i);
                world.Add(RigidMotion.Dynamic, (i % 4) switch
                {
                    0 => Shape2D.Box(5, 4),
                    1 => Shape2D.Circle(5),
                    2 => Shape2D.Capsule(new(-4, 0), new(4, 0), 3),
                    _ => Shape2D.Convex([new(-5, 4), new(0, -6), new(6, 4)])
                }, at, Rotation2D.FromAngle(i));
            }
            world.AddTrigger([Shape2D.Box(30, 30)], new(100, 40));
            return world;
        }
        var first = Build();
        Run(first, 100);
        byte[] save = first.Save();
        Run(first, 200);
        var second = Build();
        second.Restore(save);
        Assert.Equal(save, second.Save());
        Run(second, 200);
        Assert.Equal(first.Digest(), second.Digest());
        for (int i = 2; i <= 25; i++) Assert.InRange(first[i].Position.Y, -300, 65);
        save[40] ^= 1;
        Assert.Throws<InvalidDataException>(() => second.Restore(save));
    }

    [Fact]
    public void AnglesSurviveTheRoundTrip()
    {
        for (float a = -3.1f; a < 3.1f; a += .01f)
        {
            var turn = Rotation2D.FromAngle(a);
            Assert.Equal(MathF.Cos(a), turn.Cos, 1e-6f);
            Assert.Equal(MathF.Sin(a), turn.Sin, 1e-6f);
            Assert.Equal(a, turn.Angle, 2e-4f);
        }
        Assert.Equal(new(0, 1), Rotation2D.FromDegrees(90));
    }

    [Theory]
    [InlineData(1)]
    [InlineData(4)]
    public void MassFollowsTheShape(float density)
    {
        var world = new World2D(Vector2.Zero);
        int box = world.Add(RigidMotion.Dynamic, Shape2D.Convex([new(0, 0), new(10, 0), new(10, 4), new(0, 4)], density), default);
        Assert.Equal(40 * density, world[box].Mass, 1e-3f);
        // Inertia m(w² + h²) / 12 about the center (5, 2).
        world.ApplyImpulse(box, new(0, 100), new(10, 2));
        Assert.Equal(100 * 5 / (40 * density * (100 + 16) / 12), world[box].AngularVelocity, 1e-3f);
    }
}
