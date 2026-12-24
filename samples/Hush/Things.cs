using System.Numerics;
using Mantis.Core;
using static MantisProject.Exact;

namespace MantisProject;

internal readonly record struct Pose(Vector3 At, Quaternion Turn)
{
    public Matrix4x4 Matrix => Matrix4x4.CreateFromQuaternion(Turn) * Matrix4x4.CreateTranslation(At);
    public static Pose Lerp(Pose a, Pose b, float t) => new(Exact.Lerp(a.At, b.At, t), Exact.Lerp(a.Turn, b.Turn, t));
}

/// <summary>A door in a wall. It opens into the room, away from the hall.</summary>
internal sealed class Door
{
    public const float Wide = 1.35f;
    public required string Name { get; init; }
    public required Wall Wall { get; init; }
    public required Hole Hole { get; init; }
    /// <summary>1 if it swings toward larger coordinates, and -1 otherwise.</summary>
    public required int Way { get; init; }
    public PhysicsBox Closed { get; private init; }
    public Vector3 Middle => Closed.Center;
    public int Body;
    /// <summary>From 0, closed, to 1.</summary>
    public float Open, Before, Goal, Speed = .03f, Jolt;
    public bool Bolted, Broken;
    /// <summary>The key that opens it, or -1 if it is not locked.</summary>
    public int Need = -1;
    public int Health = 3, FellAt;
    /// <summary>Which way it was knocked down.</summary>
    public int Fell;
    public bool Front => Name == "front";
    public bool Blocks => !Broken && Open < .55f;

    /// <summary>The hinge at the floor, and the turn of an open leaf.</summary>
    public Vector3 Hinge => Wall.Point(Hole.From, Hole.Bottom);
    /// <summary>The place of the leaf: at the hinge, along the wall, Y up and Z through the wall.</summary>
    public Pose Leaf(float open)
    {
        // Along the wall the leaf points to X, or to Z when the wall runs along Z.
        double shut = Wall.AlongZ ? -Math.PI / 2 : 0, wide = open * Wide * (Wall.AlongZ ? 1 : -1) * Way;
        return new(Hinge, Turn(Vector3.UnitY, shut + wide));
    }

    public static Door[] All(RigidWorld world)
    {
        var doors = new List<Door>();
        foreach (var wall in House.Walls)
            foreach (var hole in wall.Holes)
            {
                if (hole.Window) continue;
                // Away from the hall. Between two rooms, toward the larger one.
                int way = wall.Low == Zone.Hall ? 1 : wall.High == Zone.Hall ? -1 : hole.Name is "pantry" or "dressing" or "stairhead" ? -1 : 1;
                if (hole.Name == "front") way = -1;
                var door = new Door { Name = hole.Name, Wall = wall, Hole = hole, Way = way, Closed = wall.Box(hole.From, hole.To, hole.Bottom, hole.Top, .06f) };
                door.Open = door.Before = door.Goal = hole.Name is "library" or "service" or "archive" ? .9f : 0;
                door.Need = hole.Name switch { "bedroom" or "nursery" => 0, "cabinet" or "study" or "stairhead" => 1, _ => -1 };
                door.Body = world.Add(RigidMotion.Kinematic, [RigidShape.Box(door.Closed.HalfSize)], door.Closed.Center, friction: .5f);
                world.SetEnabled(door.Body, door.Open < .1f);
                doors.Add(door);
            }
        return [.. doors];
    }
}

internal sealed class Lamp(LampPlan plan)
{
    public readonly LampPlan Plan = plan;
    public Vector3 Flame = plan.Flame, Shards = plan.At;
    public bool Lit = true, Broken;
    /// <summary>What it gives now, from 0 to 1, with its flicker.</summary>
    public float Glow = 1;
    public int Changed = -1000;
    /// <summary>A gust or something close by makes the flame shrink.</summary>
    public float Fear;

    public bool Fixed => Plan.Name is "chandelier" or "fire";

    public void Step(int tick)
    {
        float goal = Lit ? 1 - .75f * Fear : 0;
        Glow += (goal - Glow) * (Lit ? .09f : .25f);
        if (Glow < .004f) Glow = 0;
        Fear *= .97f;
    }
}

/// <summary>Something that fits a hand. It breaks on what it hits, or rings on the floor and stays.</summary>
internal sealed class Item
{
    public readonly ItemPlan Plan;
    public readonly string Name, Title;
    public readonly bool Fragile;
    public readonly Vector3 Middle;
    public readonly int Body;
    public Pose Now, Before;
    public bool Broken, Thrown;
    public int Quiet;

    public Item(ItemPlan plan, int number, RigidWorld world)
    {
        Plan = plan;
        Name = $"{plan.Model}-{number}";
        (Title, Fragile) = plan.Model switch
        {
            "vase" or "whitevase" => ("vase", true), "jug" => ("jug", true), "bottle" => ("bottle", true), "cup" => ("cup", true), "goblet" => ("goblet", false),
            "urn" => ("brass urn", false), "pot" => ("pot", false), "pan" => ("pan", false), _ => ("book", false)
        };
        var size = Model.All[plan.Model];
        Middle = (size.Min + size.Max) / 2;
        var half = (size.Max - size.Min) / 2 * .92f;
        half = Vector3.Max(half, new(.02f));
        Now = Before = new(plan.At, Turn(Vector3.UnitY, plan.Yaw * Math.PI / 180));
        // A book lies on its side.
        if (plan.Model == "book") Now = Before = new(plan.At + new Vector3(0, .02f, 0), Mul(Now.Turn, Turn(Vector3.UnitZ, Math.PI / 2)));
        Body = world.Add(RigidMotion.Dynamic, [RigidShape.Box(half, Middle, density: 420)], Now.At, Now.Turn, .6f, .12f);
        world.Sleep(Body);
    }
}

internal sealed class Key(int number, string title)
{
    public readonly int Number = number;
    public readonly string Title = title;
    public Vector3 At;
    public bool Taken;
}

/// <summary>It hangs over the hall on a rope that ends at the gallery.</summary>
internal sealed class Chandelier
{
    /// <summary>Its top once it lies on the floor, its size, and how far its candles are below the top.</summary>
    public const float Rest = 2.2f, Scale = 2.2f, Candles = 1.5f;
    public float Y = House.Chandelier.Y, Before = House.Chandelier.Y, Speed;
    public bool Cut, Down;
}

/// <summary>Rain, lightning and the thunder after it. The light gives everything away, and the thunder covers it again.</summary>
internal sealed class Storm
{
    private static readonly Vector3[] Ways = [House.Moon, Vector3.Normalize(new(.62f, .5f, .6f)), Vector3.Normalize(new(-.75f, .42f, .5f)), Vector3.Normalize(new(.2f, .55f, -.81f))];
    private int _next = 340, _strike = -9999, _way, _delay, _length;
    public float Flash { get; private set; }
    public float Rumble { get; private set; }
    /// <summary>Where the light outdoors comes from now.</summary>
    public Vector3 Light => Flash > .02f ? Ways[_way] : House.Moon;
    /// <summary>Ticks until the thunder of the last lightning, or a negative number once it rolls.</summary>
    public int Until => _strike + _delay;

    public void Call(int tick, int way) => (_next, _way) = (tick, way);

    public void Step(ProjectGame game)
    {
        int tick = game.Tick;
        if (tick == _next)
        {
            var dice = game.Dice;
            _strike = tick;
            _way = _way > 0 && _strike < 700 ? _way : dice.Next(Ways.Length);
            _delay = 40 + dice.Next(110);
            _length = 240 + dice.Next(150);
            _next = tick + 900 + dice.Next(1500);
            game.Say("lightning", "sky", game.Eye);
        }
        int t = tick - _strike;
        // Two or three strokes in half a second.
        Flash = t switch { < 0 => 0, < 5 => 1, < 9 => .25f, < 14 => .9f, < 22 => .3f, < 26 => .7f, < 60 => .5f * (60 - t) / 34, _ => 0 };
        if (t == _delay) game.Say("thunder", "sky", game.Eye);
        int r = t - _delay;
        Rumble = r < 0 || r > _length ? 0 : MathF.Min(1, r / 12f) * MathF.Min(1, (_length - r) / 90f);
    }
}
