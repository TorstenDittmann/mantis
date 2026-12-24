using System.Numerics;
using Mantis.Core;

namespace MantisProject;

internal enum Zone { Hall, Library, Dining, Kitchen, Drawing, Bedroom, Nursery, Cabinet, Study, Outside }

/// <summary>A hole in a wall, measured along the wall and from the ground up.</summary>
internal readonly record struct Hole(string Name, float At, float Width, float Bottom, float Top, bool Window)
{
    public float From => At - Width / 2;
    public float To => At + Width / 2;
}

/// <summary>A straight wall. It stands at <paramref name="Line"/> on X when it runs along Z, and on Z otherwise.</summary>
/// <param name="Low">The room on the side of smaller coordinates.</param>
internal sealed record Wall(bool AlongZ, float Line, float From, float To, float Bottom, float Top, Zone Low, Zone High, params Hole[] Holes)
{
    public const float Thick = .3f;

    public Vector3 Point(float along, float height, float off = 0) => AlongZ ? new(Line + off, height, along) : new(along, height, Line + off);

    /// <summary>The rectangles that are left around the holes. Collision, light and the picture all use these.</summary>
    public IEnumerable<(float From, float To, float Bottom, float Top)> Parts()
    {
        float at = From;
        foreach (var hole in Holes.OrderBy(h => h.At))
        {
            if (hole.From > at) yield return (at, hole.From, Bottom, Top);
            if (hole.Bottom > Bottom) yield return (hole.From, hole.To, Bottom, hole.Bottom);
            if (hole.Top < Top) yield return (hole.From, hole.To, hole.Top, Top);
            at = hole.To;
        }
        if (at < To) yield return (at, To, Bottom, Top);
    }

    public PhysicsBox Box(float from, float to, float bottom, float top, float thick = Thick) =>
        PhysicsBox.FromBounds(Point(from, bottom, -thick / 2), Point(to, top, thick / 2));
}

/// <summary>
/// The plan of the house in meters. X points east and Z south. One list of walls with holes stops the feet, the light
/// and the sound, and is what the picture shows.
/// </summary>
internal static class House
{
    public const float West = -14, East = 14, North = -7, South = 7, Side = 5, Inner = 3.4f;
    public const float Ceiling = 3.9f, Upper = 4.3f, Attic = 7.7f, Roof = 8.4f, Landing = 2.6f, StairFoot = 2, StairTop = -3.4f, Gallery = 5.2f;
    /// <summary>The narrow stair of the servants from the kitchen to the cabinet.</summary>
    public const float BackWest = 12.6f, BackFoot = -1.55f, BackTop = -6.05f;
    /// <summary>Where the top of the chandelier hangs, and where its rope is tied to the gallery.</summary>
    public static readonly Vector3 Chandelier = new(0, 7.3f, 3.1f), Cleat = new(-3.4f, 5.05f, 3.3f);
    /// <summary>The way to the moon.</summary>
    public static readonly Vector3 Moon = new(-.4504f, .6005f, -.6606f);

    public static readonly (Zone Zone, string Title, Vector3 Min, Vector3 Max)[] Rooms =
    [
        (Zone.Hall, "hall", new(-Side, 0, North), new(Side, Roof, South)),
        (Zone.Library, "library", new(West, 0, North), new(-Side, Ceiling, 1)), (Zone.Dining, "dining room", new(West, 0, 1), new(-Side, Ceiling, South)),
        (Zone.Kitchen, "kitchen", new(Side, 0, North), new(East, Ceiling, -1)), (Zone.Drawing, "drawing room", new(Side, 0, -1), new(East, Ceiling, South)),
        (Zone.Bedroom, "bedroom", new(West, Upper, North), new(-Side, Attic, 2)), (Zone.Nursery, "nursery", new(West, Upper, 2), new(-Side, Attic, South)),
        (Zone.Cabinet, "trophy room", new(Side, Upper, North), new(East, Attic, 2)), (Zone.Study, "study", new(Side, Upper, 2), new(East, Attic, South)),
    ];

    private static Hole Door(string name, float at, float floor) => new(name, at, 1.1f, floor, floor + 2.2f, false);
    private static Hole Window(float at, float floor, float width = 1.2f) => new("window", at, width, floor + .7f, floor + 2.95f, true);

    public static readonly Wall[] Walls =
    [
        // Ground floor, outside.
        new(false, North, West, -Side, 0, Upper, Zone.Outside, Zone.Library, Window(-11.5f, 0), Window(-7.5f, 0)),
        new(false, North, -Side, Side, 0, Roof, Zone.Outside, Zone.Hall, new Hole("window", 0, 3.2f, 3.5f, 7.7f, true)),
        new(false, North, Side, East, 0, Upper, Zone.Outside, Zone.Kitchen, Window(7.5f, 0), Window(10.5f, 0)),
        new(true, West, North, 1, 0, Upper, Zone.Outside, Zone.Library, Window(-4.6f, 0), Window(-1.2f, 0)),
        new(true, West, 1, South, 0, Upper, Zone.Outside, Zone.Dining, Window(2.8f, 0), Window(5.2f, 0)),
        new(true, East, North, -1, 0, Upper, Zone.Kitchen, Zone.Outside),
        new(true, East, -1, South, 0, Upper, Zone.Drawing, Zone.Outside, Window(1, 0), Window(4.5f, 0)),
        new(false, South, West, -Side, 0, Upper, Zone.Dining, Zone.Outside, Window(-9.5f, 0)),
        new(false, South, -Side, Side, 0, Roof, Zone.Hall, Zone.Outside, new Hole("front", 0, 2, 0, 2.8f, false)),
        new(false, South, Side, East, 0, Upper, Zone.Drawing, Zone.Outside, Window(8, 0), Window(11, 0)),
        // Ground floor, inside.
        new(true, -Side, North, 1, 0, Upper, Zone.Library, Zone.Hall, Door("library", -1.5f, 0)),
        new(true, -Side, 1, South, 0, Upper, Zone.Dining, Zone.Hall, Door("dining", 3.6f, 0)),
        new(true, Side, North, -1, 0, Upper, Zone.Hall, Zone.Kitchen, Door("kitchen", -2.6f, 0)),
        new(true, Side, -1, South, 0, Upper, Zone.Hall, Zone.Drawing, Door("drawing", 3.6f, 0)),
        new(false, 1, West, -Side, 0, Ceiling, Zone.Library, Zone.Dining, Door("pantry", -10.4f, 0)),
        new(false, -1, Side, East, 0, Ceiling, Zone.Kitchen, Zone.Drawing, Door("service", 9, 0)),
        // Upper floor, outside.
        new(false, North, West, -Side, Upper, Roof, Zone.Outside, Zone.Bedroom, Window(-11.5f, Upper), Window(-7.5f, Upper)),
        new(false, North, Side, East, Upper, Roof, Zone.Outside, Zone.Cabinet, Window(7.5f, Upper), Window(10.5f, Upper)),
        new(true, West, North, 2, Upper, Roof, Zone.Outside, Zone.Bedroom, Window(-4.6f, Upper), Window(-.6f, Upper)),
        new(true, West, 2, South, Upper, Roof, Zone.Outside, Zone.Nursery, Window(4.5f, Upper)),
        new(true, East, North, 2, Upper, Roof, Zone.Cabinet, Zone.Outside),
        new(true, East, 2, South, Upper, Roof, Zone.Study, Zone.Outside, Window(4.5f, Upper)),
        new(false, South, West, -Side, Upper, Roof, Zone.Nursery, Zone.Outside, Window(-9.5f, Upper)),
        new(false, South, Side, East, Upper, Roof, Zone.Study, Zone.Outside, Window(8, Upper), Window(11, Upper)),
        // Upper floor, inside.
        new(true, -Side, North, 2, Upper, Roof, Zone.Bedroom, Zone.Hall, Door("bedroom", .95f, Upper)),
        new(true, -Side, 2, South, Upper, Roof, Zone.Nursery, Zone.Hall, Door("nursery", 4.6f, Upper)),
        new(true, Side, North, 2, Upper, Roof, Zone.Hall, Zone.Cabinet, Door("cabinet", .95f, Upper)),
        new(true, Side, 2, South, Upper, Roof, Zone.Hall, Zone.Study, Door("study", 4.6f, Upper)),
        new(false, 2, West, -Side, Upper, Attic, Zone.Bedroom, Zone.Nursery, Door("dressing", -10.5f, Upper)),
        new(false, 2, Side, East, Upper, Attic, Zone.Cabinet, Zone.Study, Door("archive", 10.5f, Upper)),
        // The stairhead of the servants, boarded off from the trophy room.
        new(true, BackWest, North, BackFoot + .2f, Upper, Attic, Zone.Cabinet, Zone.Kitchen, new Hole("stairhead", -6.44f, .8f, Upper, Upper + 2.1f, false)),
        new(false, BackFoot + .2f, BackWest, East, Upper, Attic, Zone.Kitchen, Zone.Cabinet),
    ];

    /// <summary>The floors: their edges and the room under or on them.</summary>
    public static readonly PhysicsBox[] Slabs =
    [
        Box(West, -.3f, North, East, 0, South), Box(-30, -.6f, South, 30, -.3f, 60), Box(-2.2f, -.3f, South, 2.2f, 0, South + 2), Box(West, Ceiling, North, -Side, Upper, South),
        Box(Side, Ceiling, North, BackWest, Upper, South), Box(BackWest, Ceiling, BackFoot + .2f, East, Upper, South), Box(BackWest, Ceiling, North, East, Upper, BackTop),
        Box(-Side, Ceiling, 0, -Inner, Upper, South), Box(Inner, Ceiling, 0, Side, Upper, South), Box(-Inner, Ceiling, Gallery, Inner, Upper, South),
        Box(-Side, Landing - .3f, North, Side, Landing, StairTop),
        // What closes the rooms above.
        Box(West, Attic, North, -Side, Roof, South), Box(Side, Attic, North, East, Roof, South), Box(-Side, Roof, North, Side, Roof + .3f, South),
    ];

    public static readonly WalkRamp[] Ramps =
    [
        new(new(-1.7f, StairTop), new(1.7f, StairFoot), Landing, new(0, -Landing / (StairFoot - StairTop))),
        new(new(-Side, StairTop), new(-Inner, 0), Landing, new(0, (Upper - Landing) / -StairTop)),
        new(new(Inner, StairTop), new(Side, 0), Landing, new(0, (Upper - Landing) / -StairTop)),
        new(new(BackWest, BackTop), new(East, BackFoot), Upper, new(0, -Upper / (BackFoot - BackTop))),
    ];

    /// <summary>Banisters and what fills the space below the great stair. They stop feet but hardly any light.</summary>
    public static readonly PhysicsBox[] Rails = [.. MakeRails()];
    /// <summary>The solid parts of the walls.</summary>
    public static readonly PhysicsBox[] Masonry = [.. Walls.SelectMany(w => w.Parts().Select(p => w.Box(p.From, p.To, p.Bottom, p.Top)))];
    /// <summary>Panes stop hands and feet, and light passes.</summary>
    public static readonly PhysicsBox[] Panes = [.. Walls.SelectMany(w => w.Holes.Where(h => h.Window).Select(h => w.Box(h.From, h.To, h.Bottom, h.Top, .1f)))];

    private static PhysicsBox Box(float x0, float y0, float z0, float x1, float y1, float z1) => PhysicsBox.FromBounds(new(x0, y0, z0), new(x1, y1, z1));

    /// <summary>The height of the floor of a ramp at a place.</summary>
    public static float Height(in WalkRamp ramp, float x, float z) => ramp.BaseHeight + (x - ramp.Min.X) * ramp.Gradient.X + (z - ramp.Min.Y) * ramp.Gradient.Y;

    private static IEnumerable<PhysicsBox> MakeRails()
    {
        const float rail = .95f;
        // The great stair is closed below and has a banister on both sides.
        for (int i = 0; i < 12; i++)
        {
            float z0 = StairTop + (StairFoot - StairTop) * i / 12, z1 = StairTop + (StairFoot - StairTop) * (i + 1) / 12, low = Height(Ramps[0], 0, z1), high = Height(Ramps[0], 0, z0);
            if (low > .12f) yield return Box(-1.7f, 0, z0, 1.7f, low - .05f, z1);
            foreach (int side in (int[])[-1, 1]) yield return Box(MathF.Min(1.7f * side, 1.82f * side), 0, z0, MathF.Max(1.7f * side, 1.82f * side), high + rail, z1);
        }
        for (int i = 0; i < 8; i++)
        {
            float z0 = StairTop * (i + 1) / 8, z1 = StairTop * i / 8, high = Height(Ramps[1], -4, z1), low = Height(Ramps[1], -4, z0);
            foreach (int side in (int[])[-1, 1]) yield return Box(MathF.Min(3.28f * side, 3.4f * side), low - .25f, z0, MathF.Max(3.28f * side, 3.4f * side), high + rail, z1);
        }
        foreach (int side in (int[])[-1, 1])
        {
            yield return Box(MathF.Min(1.7f * side, 3.4f * side), Landing - .3f, StairTop - .06f, MathF.Max(1.7f * side, 3.4f * side), Landing + rail, StairTop + .06f);
            yield return Box(MathF.Min(3.28f * side, 3.4f * side), Ceiling, 0, MathF.Max(3.28f * side, 3.4f * side), Upper + rail, Gallery + .06f);
        }
        yield return Box(-3.4f, Ceiling, Gallery - .06f, 3.4f, Upper + rail, Gallery + .06f);
        // Around the back stair, below and above.
        for (int i = 0; i < 9; i++)
        {
            float z0 = BackTop + (BackFoot - BackTop) * i / 10, z1 = BackTop + (BackFoot - BackTop) * (i + 1) / 10, high = MathF.Min(Ceiling, Height(Ramps[3], 13, z0) + .9f);
            yield return Box(BackWest - .1f, 0, z0, BackWest, high, z1);
        }
        for (int i = 0; i < 20; i++)
        {
            float z0 = BackTop + (BackFoot - BackTop) * i / 20, z1 = BackTop + (BackFoot - BackTop) * (i + 1) / 20, low = Height(Ramps[3], 13, z1) - .04f;
            if (low > .05f) yield return Box(BackWest, 0, z0, East, low, z1);
        }
    }

    public static Zone At(Vector3 p)
    {
        foreach (var (zone, _, min, max) in Rooms)
            if (p.X >= min.X && p.X <= max.X && p.Y >= min.Y - .35f && p.Y <= max.Y + .1f && p.Z >= min.Z && p.Z <= max.Z) return zone;
        return Zone.Outside;
    }
    public static string Title(Zone zone) => zone == Zone.Outside ? "garden" : Rooms[(int)zone].Title;

    /// <summary>Whether a straight line meets nothing in any of the boxes.</summary>
    public static bool Clear(Vector3 from, Vector3 to, ReadOnlySpan<PhysicsBox> boxes)
    {
        var way = to - from;
        foreach (ref readonly var box in boxes)
            if (Ray(from, way, box.Min, box.Max) < 1) return false;
        return true;
    }

    /// <summary>How far along a ray a box begins, in lengths of the direction, or infinity.</summary>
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
}
