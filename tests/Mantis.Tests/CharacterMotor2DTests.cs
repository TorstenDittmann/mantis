using System.Numerics;
using Mantis.Core;
using Xunit;

namespace Mantis.Tests;

public sealed class CharacterMotor2DTests
{
    private static World2D WorldOf(params string[] rows)
    {
        var world = new World2D();
        world.AddTiles(World2DTests.Level(rows));
        return world;
    }

    private static void Walk(World2D world, CharacterMotor2D hero, int ticks, Walk2D want, Action? check = null)
    {
        for (int i = 0; i < ticks; i++)
        {
            world.Step();
            hero.Step(world, want);
            check?.Invoke();
        }
    }

    [Fact]
    public void StandsExactlyOnTheFloorAndStopsAtAWall()
    {
        var world = WorldOf("        ", "        ", "      # ", "########");
        var hero = new CharacterMotor2D(new(20, 30), 10, 14);
        Walk(world, hero, 60, default);
        Assert.True(hero.Grounded);
        Assert.Equal(48, hero.Feet.Y, .02f);
        Walk(world, hero, 120, new(100), () => Assert.True(hero.Grounded));
        Assert.Equal(91, hero.Feet.X, .02f);
        Assert.Equal((1, 0f), (hero.OnWall, hero.Velocity.X));
        Walk(world, hero, 1, new(-100));
        Assert.True(hero.Feet.X < 91);
    }

    [Fact]
    public void WalksUpAndDownRampsAtOneSpeed()
    {
        var world = WorldOf("                    ", "                    ", "      /##\\          ", "     /####\\         ", "####################");
        var hero = new CharacterMotor2D(new(20, 64), 10, 14);
        Walk(world, hero, 20, new(90));
        float x = hero.Feet.X, top = 100, drawn = hero.DrawnFeet.Y;
        Walk(world, hero, 150, new(90), () =>
        {
            Assert.True(hero.Grounded, $"in the air at {hero.Feet}");
            Assert.Equal(1.5f, hero.Feet.X - x, .01f);
            Assert.True(MathF.Abs(hero.DrawnFeet.Y - drawn) < 1.6f, $"jumped at {hero.Feet}");
            // The middle of the feet is on the surface.
            float ground = hero.Feet.X switch { < 80 => 64, < 112 => 64 - (hero.Feet.X - 80), < 144 => 32, < 176 => 32 + hero.Feet.X - 144, _ => 64 };
            Assert.Equal(ground, hero.DrawnFeet.Y, .05f);
            (x, drawn, top) = (hero.Feet.X, hero.DrawnFeet.Y, MathF.Min(top, hero.Feet.Y));
        });
        Assert.Equal(32, top, .05f);
        Walk(world, hero, 150, new(-90), () => Assert.True(hero.Grounded));
    }

    [Fact]
    public void DoesNotSlideOnARamp()
    {
        var world = WorldOf("    ", "  / ", " /# ", "####");
        var hero = new CharacterMotor2D(new(30, 20), 8, 12);
        Walk(world, hero, 60, default);
        var rest = hero.Feet;
        Walk(world, hero, 60, default);
        Assert.Equal(rest.X, hero.Feet.X, 1e-3f);
        Assert.True(hero.Grounded);
    }

    [Fact]
    public void JumpsThroughALedgeAndDropsAgain()
    {
        var world = WorldOf("     ", "     ", "     ", "-----", "     ", "#####");
        var hero = new CharacterMotor2D(new(40, 80), 10, 14);
        Walk(world, hero, 5, default);
        Walk(world, hero, 1, new(0, true, true));
        Assert.True(hero.Jumped);
        Walk(world, hero, 90, new(0, false, true));
        Assert.Equal((true, 48f), (hero.Grounded, MathF.Round(hero.Feet.Y, 1)));
        Walk(world, hero, 1, new(0, Drop: true));
        Walk(world, hero, 60, default);
        Assert.Equal(80, hero.Feet.Y, .02f);
    }

    [Fact]
    public void AShortPressMakesALowJump()
    {
        float Height(int held)
        {
            var world = WorldOf("     ", "     ", "     ", "     ", "     ", "#####");
            var hero = new CharacterMotor2D(new(40, 80), 10, 14);
            Walk(world, hero, 5, default);
            float top = 80;
            for (int i = 0; i < 60; i++) Walk(world, hero, 1, new(0, i == 0, i < held), () => top = MathF.Min(top, hero.Feet.Y));
            return 80 - top;
        }
        Assert.InRange(Height(60), 36, 42);
        Assert.InRange(Height(3), 10, 22);
    }

    [Fact]
    public void JumpsLateAndEarly()
    {
        var world = WorldOf("        ", "        ", "        ", "###     ", "        ", "        ", "        ", "########");
        var hero = new CharacterMotor2D(new(20, 48), 10, 14);
        Walk(world, hero, 3, default);
        while (hero.Grounded) Walk(world, hero, 1, new(120));
        Walk(world, hero, 3, new(120));
        Walk(world, hero, 1, new(120, true, true));
        Assert.True(hero.Jumped);
        // Asked shortly before the feet touch the ground.
        while (hero.Feet.Y < 112 - 18 || hero.Velocity.Y < 0) Walk(world, hero, 1, new(0, false, true));
        bool jumped = false;
        Walk(world, hero, 1, new(0, true, true));
        Assert.False(hero.Jumped);
        Walk(world, hero, 8, new(0, false, true), () => jumped |= hero.Jumped);
        Assert.True(jumped);
    }

    [Fact]
    public void SlipsAroundACorner()
    {
        var world = WorldOf("     ", "  #  ", "     ", "     ", "#####");
        // Two pixels of the head are under the block.
        var hero = new CharacterMotor2D(new(29, 64), 10, 14);
        Walk(world, hero, 3, default);
        Walk(world, hero, 1, new(0, true, true));
        float top = 64;
        Walk(world, hero, 30, new(0, false, true), () => top = MathF.Min(top, hero.Feet.Y));
        Assert.True(top < 30, $"{top}");
        Assert.InRange(hero.Feet.X, 26.9f, 27.1f);
    }

    [Fact]
    public void RidesPlatformsInEveryDirection()
    {
        var world = new World2D();
        int lift = world.Add(RigidMotion.Kinematic, Shape2D.Box(20, 4), new(100, 100));
        var hero = new CharacterMotor2D(new(105, 96), 10, 14);
        Walk(world, hero, 5, default);
        for (int i = 0; i < 240; i++)
        {
            var turn = Rotation2D.FromDegrees(i * 1.5f);
            world.MoveTo(lift, new Vector2(100, 100) + new Vector2(40 * (1 - turn.Cos), 40 * turn.Sin));
            world.Step();
            hero.Step(world, default);
            Assert.True(hero.Grounded, $"tick {i}");
            Assert.Equal(5, hero.Feet.X - world[lift].Position.X, .02f);
            Assert.Equal(-4, hero.Feet.Y - world[lift].Position.Y, .03f);
        }
    }

    [Fact]
    public void APlatformPushesAndCrushes()
    {
        var world = WorldOf("          ", "          ", "        # ", "##########");
        int wall = world.Add(RigidMotion.Kinematic, Shape2D.Box(8, 8), new(20, 39.5f));
        var hero = new CharacterMotor2D(new(60, 48), 10, 14);
        Walk(world, hero, 3, default);
        bool crushed = false;
        for (int i = 0; i < 100; i++)
        {
            world.MoveTo(wall, world[wall].Position + new Vector2(1, 0));
            world.Step();
            hero.Step(world, default);
            if (hero.Feet.X < 122.5f) Assert.False(hero.Crushed);
            crushed |= hero.Crushed;
            Assert.True(hero.Feet.X <= 123.02f);
        }
        Assert.True(crushed);
    }

    [Fact]
    public void PushesACrate()
    {
        var world = WorldOf("               ", "               ", "               ", "###############");
        int crate = world.Add(RigidMotion.Dynamic, Shape2D.Box(7, 7), new(60, 41), fixedRotation: true);
        var hero = new CharacterMotor2D(new(20, 48), 10, 14);
        Walk(world, hero, 120, new(80));
        Assert.True(world[crate].Position.X > 80, $"{world[crate]}");
        Assert.True(hero.Feet.X + 5 <= world[crate].Position.X - 7 + .5f);
    }

    [Fact]
    public void ALongWalkReplaysFromItsState()
    {
        var world = WorldOf("                    ", "        ---         ", "   --        /#\\    ", "          / /###\\   ", "####################");
        var hero = new CharacterMotor2D(new(20, 64), 10, 14);
        var random = new SeededRandom(4);
        Walk2D Next() => new((random.Value() - .5f) * 260, random.Value() < .1f, random.Value() < .7f, random.Value() < .05f);
        CharacterMotor2DState middle = default;
        var wants = Enumerable.Range(0, 3000).Select(_ => Next()).ToArray();
        for (int i = 0; i < wants.Length; i++)
        {
            if (i == 1000) middle = hero.State;
            Walk(world, hero, 1, wants[i / 12 * 12] with { Jump = wants[i].Jump });
            if (hero.Feet.X is < 5 or > 315) hero.Place(new(150, 0));
            Assert.True(hero.Feet.Y <= 64.02f, $"fell through at tick {i}: {hero.Feet}");
            Assert.False(world.Overlaps(Shape2D.Box(4.9f, 6.9f), hero.Center), $"inside a wall at tick {i}: {hero.Feet}");
        }
        var again = new CharacterMotor2D(default, 10, 14) { State = middle };
        for (int i = 1000; i < wants.Length; i++)
        {
            Walk(world, again, 1, wants[i / 12 * 12] with { Jump = wants[i].Jump });
            if (again.Feet.X is < 5 or > 315) again.Place(new(150, 0));
        }
        Assert.Equal(hero.State, again.State);
    }
}
