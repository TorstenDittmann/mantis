using System.Numerics;
using Mantis.Core;
using static MantisProject.Exact;

namespace MantisProject;

/// <summary>Fixed: a tool on its peg or a nailed board. Hanging: a board on its last nail. Returning: on its way home.</summary>
internal enum Status { Fixed, Loose, Held, Hanging, Returning }

internal readonly record struct Pose(Vector3 At, Quaternion Turn)
{
    public Matrix4x4 Matrix => Matrix4x4.CreateFromQuaternion(Turn) * Matrix4x4.CreateTranslation(At);
    public static Pose Lerp(Pose a, Pose b, float t) => new(Exact.Lerp(a.At, b.At, t), Exact.Lerp(a.Turn, b.Turn, t));
}

/// <summary>Something to pick up: a tool, a stool or one board of the wall.</summary>
internal sealed class Thing(string name, string title, Pose home, bool pegged, RigidShape[] shapes)
{
    public readonly string Name = name, Title = title;
    public readonly Pose Home = home;
    /// <summary>Whether it stays where it belongs without support, on a peg or on nails.</summary>
    public readonly bool Pegged = pegged;
    public readonly RigidShape[] Shapes = shapes;
    /// <summary>How it lies in the hand: a turn in the frame of the view and the point that is held.</summary>
    public Quaternion Grip = Quaternion.Identity;
    public Vector3 Held;
    public int Board = -1;
    /// <summary>Whether a blow with it can loosen a board.</summary>
    public bool Strikes;

    public int Body, Hinge = -1, Since, Quiet;
    public Status Status;
    public Pose Now, Before, From;

    /// <summary>How much of its gap in the wall a board leaves open, from 0 to 1.</summary>
    public float Gap;

    /// <summary>Distance along a ray to the thing with a margin around it, or infinity.</summary>
    public float Hit(Vector3 eye, Vector3 along, float margin)
    {
        var back = Back(Now.Turn);
        Vector3 from = Rotate(eye - Now.At, back), to = Rotate(along, back);
        float best = float.PositiveInfinity;
        foreach (var shape in Shapes)
        {
            Vector3 min = default, max = default;
            foreach (var p in shape.Hull!.Points) (min, max) = (Vector3.Min(min, p), Vector3.Max(max, p));
            best = MathF.Min(best, Ray(from - shape.Position, to, min - new Vector3(margin), max + new Vector3(margin)));
        }
        return best;
    }

    public static float Ray(Vector3 from, Vector3 along, Vector3 min, Vector3 max)
    {
        float near = 0, far = float.PositiveInfinity;
        for (int i = 0; i < 3; i++)
        {
            if (MathF.Abs(along[i]) < 1e-7f)
            {
                if (from[i] < min[i] || from[i] > max[i]) return float.PositiveInfinity;
                continue;
            }
            float a = (min[i] - from[i]) / along[i], b = (max[i] - from[i]) / along[i];
            near = MathF.Max(near, MathF.Min(a, b));
            far = MathF.Min(far, MathF.Max(a, b));
        }
        return near <= far ? near : float.PositiveInfinity;
    }

    private const double Quarter = Math.PI / 2;
    private static readonly Vector3 X = Vector3.UnitX, Y = Vector3.UnitY, Z = Vector3.UnitZ;
    private static RigidShape Box(float x, float y, float z, float hx, float hy, float hz, float density) => RigidShape.Box(new(hx, hy, hz), new(x, y, z), density: density);

    /// <summary>The boards from west to east, then the tools. Densities are in kilograms per cubic meter.</summary>
    public static Thing[] All()
    {
        // Tools on the rack hang flat against the west wall, a hand's breadth above the bench.
        const float rack = Room.West + .065f;
        var flat = Turn(Y, Quarter);
        var list = new List<Thing>();
        for (int i = 0; i < Room.Boards; i++)
            list.Add(new($"board-{i + 1}", "board", new(new(Room.BoardX(i), Room.BoardFoot + Room.BoardHeight / 2, Room.BoardZ), Quaternion.Identity), true,
                [RigidShape.Box(new(Room.BoardWidth / 2 - .004f, Room.BoardHeight / 2, Room.BoardThick / 2), density: 420)])
            { Board = i, Grip = Turn(Z, .12) });
        list.AddRange(
        [
            new("hammer", "hammer", new(new(rack, 1.62f, -.2f), flat), true, [Box(.002f, .135f, 0, .056f, .018f, .012f, 4500), Box(0, 0, 0, .013f, .12f, .011f, 700)])
                { Strikes = true, Grip = Mul(Turn(Y, Quarter), Turn(Z, -.35)), Held = new(0, -.06f, 0) },
            new("small-hammer", "small hammer", new(new(rack, 1.62f, .06f), flat), true, [Box(.005f, .155f, 0, .05f, .016f, .012f, 4500), Box(0, .01f, 0, .013f, .13f, .011f, 700)])
                { Strikes = true, Grip = Mul(Turn(Y, Quarter), Turn(Z, -.35)), Held = new(0, -.06f, 0) },
            new("saw", "saw", new(new(rack, 1.86f, -.55f), Turn(X, Quarter)), true, [Box(0, 0, -.015f, .016f, .08f, .07f, 500), Box(0, .01f, .3f, .005f, .05f, .24f, 2600)])
                { Grip = Turn(Y, Math.PI - .5) },
            new("axe", "axe", new(new(rack, 1.58f, .38f), Quaternion.Identity), true, [Box(0, .08f, 0, .014f, .3f, .018f, 700), Box(0, .34f, .045f, .018f, .055f, .06f, 4000)])
                { Strikes = true, Grip = Turn(X, -.4), Held = new(0, -.05f, 0) },
            new("drill", "hand drill", new(new(rack + .03f, 1.68f, -.86f), flat), true, [Box(0, 0, 0, .03f, .24f, .03f, 900), Box(0, 0, .045f, .055f, .04f, .018f, 2000)])
                { Grip = Turn(X, 1.2) },
            new("plane", "plane", new(new(-2.5f, Room.BenchTop, -1.25f), Turn(Y, Quarter)), false, [Box(.02f, .02f, -.008f, .165f, .02f, .04f, 3500), Box(.03f, .08f, -.008f, .12f, .05f, .025f, 1500)])
                { Grip = Turn(Y, Quarter + .4), Held = new(0, .08f, 0) },
            new("torch", "blowtorch", new(new(-2.82f, Room.BenchTop, .3f), Turn(Y, .7)), false, [Box(0, .075f, 0, .058f, .075f, .058f, 1500), Box(0, .18f, .03f, .025f, .025f, .1f, 1500)])
                { Grip = Turn(Y, 2.4), Held = new(0, .1f, 0) },
            new("oil-can", "oil can", new(new(-2.8f, Room.BenchTop, -1.55f), Turn(Y, .4)), false, [Box(0, .06f, 0, .05f, .06f, .05f, 1000), Box(.11f, .17f, 0, .05f, .02f, .01f, 500)])
                { Grip = Turn(Y, 1.1), Held = new(0, .08f, 0) },
            new("ukulele", "ukulele", new(new(-2.52f, Room.BenchTop + .026f, .1f), Mul(Turn(Y, .35), Turn(X, -Quarter))), false, [Box(0, .11f, 0, .085f, .11f, .025f, 400), Box(0, .37f, 0, .02f, .15f, .014f, 700)])
                { Grip = Mul(Turn(Y, Math.PI + .5), Turn(Z, .9)), Held = new(0, .2f, 0) },
            new("stool", "stool", new(new(-1.45f, 0, .55f), Turn(Y, .5)), false,
                [Box(0, .405f, 0, .19f, .03f, .19f, 500), Box(.15f, .19f, .15f, .02f, .19f, .02f, 600), Box(-.15f, .19f, .15f, .02f, .19f, .02f, 600), Box(.15f, .19f, -.15f, .02f, .19f, .02f, 600), Box(-.15f, .19f, -.15f, .02f, .19f, .02f, 600)])
                { Held = new(0, .3f, 0) },
            new("bucket", "bucket", new(new(-1.55f, 0, -2.1f), Turn(Y, .3)), false, [Box(0, .175f, 0, .13f, .175f, .13f, 220)]) { Held = new(0, .3f, 0) },
        ]);
        return [.. list];
    }
}
