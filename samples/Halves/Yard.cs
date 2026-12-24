using System.Numerics;
using Mantis.Core;

namespace MantisProject;

/// <summary>
/// One of the three places the walk stops at. The camera there never moves in the simulation, so a point on the screen
/// is always the same ray.
/// </summary>
internal sealed record Course(string Name, string Goal, Vector3 Eye, Vector3 Target, float Near, float Far, int Time)
{
    /// <summary>Half the height of the picture at a distance of one.</summary>
    public const float View = .43f;
    public readonly Vector3 Ahead = Shapes.Unit(Target - Eye);

    private Vector3 Right => Shapes.Unit(Shapes.Cross(Ahead, Vector3.UnitY));

    public Vector3 Ray(Vector2 aim)
    {
        var right = Right;
        return Ahead + right * aim.X + Shapes.Cross(right, Ahead) * aim.Y;
    }

    /// <summary>Where a point of the world is on the plane of <see cref="Ray"/>.</summary>
    public Vector2 Seen(Vector3 point)
    {
        var right = Right;
        var way = point - Eye;
        float depth = Shapes.Dot(way, Ahead);
        return new(Shapes.Dot(way, right) / depth, Shapes.Dot(way, Shapes.Cross(right, Ahead)) / depth);
    }
}

internal sealed record Fruit(string Name, Vector3 Radii)
{
    public readonly RigidShape Shape = RigidShape.Convex(ConvexHull.Ellipsoid(Radii));
}

/// <summary>A fruit thrown up from behind the trough, some ticks after the start.</summary>
internal readonly record struct Toss(int Step, int Fruit, float X, float Up, float Aside);

internal static class Yard
{
    public static readonly Course[] Courses =
    [
        new("fruit", "Cut the fruit in half", new(0, 1.85f, 5), new(0, 2.32f, 0), 3.4f, 6.8f, 0),
        new("statues", "Cut the statues in half", new(0, 2.1f, -5.2f), new(0, 1.85f, -12), 5, 9.5f, 1500),
        new("gate", "Cut the pillars in half", new(0, 2.5f, -16.5f), new(0, 3, -26), 7, 12.5f, 1200)
    ];

    public const float Plinth = .72f, StatueZ = -12, GateZ = -26, Step = .36f;
    public static readonly float[] StatueX = [-3.3f, -1.1f, 1.1f, 3.3f], PillarX = [-3.45f, -1.15f, 1.15f, 3.45f];

    /// <summary>Everything of stone, in the order in which it joins the world.</summary>
    public static readonly (string Name, Part[] Parts, Vector3 At, int Course)[] Stones =
    [
        ("guard", Shapes.Guard(), new(StatueX[0], Plinth, StatueZ), 1),
        ("jar", Shapes.Jar(), new(StatueX[1], Plinth, StatueZ), 1),
        ("cat", Shapes.Cat(), new(StatueX[2], Plinth, StatueZ), 1),
        ("bearer", Shapes.Bearer(), new(StatueX[3], Plinth, StatueZ), 1),
        .. PillarX.Select(x => ("pillar", Shapes.Pillar(), new Vector3(x, Step, GateZ), 2)),
        .. new[] { -1, 0, 1 }.Select(i => ("beam", Shapes.Beam(2.29f), new Vector3(2.3f * i, Step + Shapes.PillarHeight + .235f, GateZ), 2)),
        ("gable", Shapes.Gable(7.3f, 1.15f), new(0, Step + Shapes.PillarHeight + .47f + .58f, GateZ), 2)
    ];

    public static readonly Fruit[] Fruits =
    [
        new("melon", new(.36f, .34f, .42f)), new("orange", new(.23f, .225f, .23f)), new("apple", new(.235f, .22f, .235f)),
        new("kiwi", new(.18f, .175f, .235f)), new("lemon", new(.17f, .17f, .235f)), new("dragonfruit", new(.24f, .24f, .32f))
    ];

    public static readonly Toss[] Tosses =
    [
        new(60, 0, 0, 6.43f, 0),
        new(200, 1, -1.6f, 6.52f, .8f), new(320, 2, 1.7f, 6.43f, -.9f),
        new(450, 3, -.7f, 6.52f, 0), new(458, 4, .7f, 6.52f, 0),
        new(600, 5, 0, 6.7f, .3f),
        new(730, 1, -1.5f, 6.61f, .2f), new(734, 2, 0, 6.61f, 0), new(738, 1, 1.5f, 6.61f, -.2f),
        new(890, 0, -2.2f, 6.52f, 1.3f), new(940, 0, 2.2f, 6.52f, -1.3f),
        new(1080, 4, -2.2f, 6.43f, .3f), new(1083, 3, -1.1f, 6.43f, .15f), new(1086, 4, 0, 6.43f, 0), new(1089, 3, 1.1f, 6.43f, -.15f), new(1092, 4, 2.2f, 6.43f, -.3f),
        new(1260, 5, -1.3f, 6.7f, .5f), new(1266, 5, 1.3f, 6.7f, -.5f),
        new(1420, 0, -2, 6.52f, .3f), new(1424, 1, -.7f, 6.52f, .1f), new(1428, 2, .7f, 6.52f, -.1f), new(1432, 0, 2, 6.52f, -.3f)
    ];

    /// <summary>All there is to cut in one run.</summary>
    public static readonly int Count = Tosses.Length + StatueX.Length + PillarX.Length;

    /// <summary>The fixed parts: the ground, the trough in front of the fruit, the plinths and the steps of the gate.</summary>
    public static void Build(RigidWorld world)
    {
        void Box(Vector3 center, Vector3 size) => world.Add(RigidMotion.Static, [RigidShape.Box(size / 2)], center, friction: .8f);
        Box(new(0, -.5f, -15), new(60, 1, 60));
        Box(Trough, TroughSize);
        foreach (float x in StatueX) Box(new(x, Plinth / 2, StatueZ), new(1.1f, Plinth, 1.2f));
        Box(new(0, Step / 4, GateZ), new(9.2f, Step / 2, 2.6f));
        Box(new(0, Step * .75f, GateZ), new(8.6f, Step / 2, 1.8f));
    }

    public static readonly Vector3 Trough = new(0, .28f, .95f), TroughSize = new(6.2f, .56f, .5f);
}
