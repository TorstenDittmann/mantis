using System.Numerics;
using Mantis.Core;

namespace MantisProject;

/// <summary>Where everything stands: the seabed, the headland, the moles, the buoys and the timber pier that comes apart.</summary>
public static class Harbour
{
    public const float SeaBed = -7, DeckTop = 4.3f, PierZ = -9, PierHalf = 2.4f, Bay = 6;
    /// <summary>The pier runs along X from its head in the sea to the headland.</summary>
    public const float Head = 62, Root = Head + Bay * Bays;
    public const int Bays = 11;
    /// <summary>The boat is home once it passes this line between the two harbour lights.</summary>
    public const float Mouth = 178, NorthLight = -9, SouthLight = 17;

    /// <summary>Stores of lamp oil on the pier. The fire reaches them one after the other.</summary>
    public static readonly Vector3[] Stores = [new(69, DeckTop, PierZ), new(93, DeckTop, PierZ), new(117, DeckTop, PierZ)];
    public static readonly Vector3 Crane = new(Head + 1.2f, DeckTop, PierZ + .6f), CraneTop = Crane + new Vector3(0, 10.4f, 0);

    public static readonly Vector2[] Buoys = [new(12, -7), new(12, 13), new(44, 12), new(84, 13), new(122, 13), new(152, 14), new(152, -6)];

    /// <summary>Boulders in the water: X, Z and radius.</summary>
    public static readonly Vector3[] Rocks =
        [new(100, 27, 2.6f), new(104, 30, 3.4f), new(134, 29, 3), new(139, 26, 2.2f), new(26, -24, 3.2f), new(30, -27, 2.4f), new(142, -11, 2), new(150, -13, 2.4f)];

    /// <summary>Height of the ground. It uses only basic arithmetic, so the simulation reads the same bed everywhere.</summary>
    public static float Ground(float x, float z)
    {
        // The headland closes in on the pier from the north and meets it at its root.
        float edge = x < 60 ? -62 - (60 - x) * .5f : x < 128 ? -62 + (x - 60) * .62f : x < 142 ? -19.8f + (x - 128) * .55f : -12;
        if (x > 186) edge += (x - 186) * .9f;
        float inland = edge - z + 7 * (Noise(x * .07f, z * .07f) - .5f) + 2.4f * (Noise(x * .31f, z * .31f) - .5f);
        if (inland < 0) return MathF.Max(SeaBed, -1.2f + inland * .75f);
        float top = 11 + 12 * Noise(x * .021f + 7, z * .021f), rise = inland * (1.1f + 1.5f * Noise(x * .12f + 3, z * .12f));
        return rise < top ? rise - 1.2f : top - 1.2f + 2 * (Noise(x * .09f, z * .09f) - .5f) + (inland - 10) * .07f;
    }

    /// <summary>Smooth noise from 0 to 1 on a lattice of whole numbers.</summary>
    public static float Noise(float x, float y)
    {
        int i = (int)MathF.Floor(x), j = (int)MathF.Floor(y);
        float u = x - i, v = y - j;
        (u, v) = (u * u * (3 - 2 * u), v * v * (3 - 2 * v));
        float a = Chance(i, j), b = Chance(i + 1, j), c = Chance(i, j + 1), d = Chance(i + 1, j + 1);
        float low = a + (b - a) * u, high = c + (d - c) * u;
        return low + (high - low) * v;
    }

    /// <summary>A number from 0 to 1 that depends on two integers alone.</summary>
    public static float Chance(int i, int j)
    {
        uint h = (uint)i * 0x9E3779B1u ^ (uint)j * 0x85EBCA77u;
        h = (h ^ h >> 15) * 0x2C1B3C6Du;
        h = (h ^ h >> 12) * 0x297A2D39u;
        return ((h ^ h >> 15) >> 8) / 16777216f;
    }

    // The pier

    public enum Part { Pile, Beam, Deck, Wall, Roof, Iron }

    private static readonly List<Part> Kinds = [];
    /// <summary>What each piece of <see cref="Pier"/> is, for its look.</summary>
    public static IReadOnlyList<Part> Parts => Kinds;
    public static readonly PhysicsBox Bed = PhysicsBox.FromBounds(new(-140, SeaBed - 1, -90), new(320, SeaBed, 150));
    public static StructureDesign Pier { get; } = Build();
    /// <summary>The first piece of the crane's tower.</summary>
    public static int CraneFoot { get; private set; }

    private static StructureDesign Build()
    {
        // Wet, tired timber. It carries the pier and gives way to a blast or a falling crane.
        var timber = new StructureMaterial(Density: .62f, Compression: 9_000, Tension: 1_900, Shear: 1_200, Toughness: 5);
        var iron = new StructureMaterial(Density: 1.6f, Compression: 60_000, Tension: 9_000, Shear: 6_000, Toughness: 14);
        var design = new StructureDesign().Ground(Bed);
        void Box(Part kind, float x0, float y0, float z0, float x1, float y1, float z1)
        {
            design.Add(PhysicsBox.FromBounds(new(x0, y0, z0), new(x1, y1, z1)), kind == Part.Iron ? iron : timber);
            Kinds.Add(kind);
        }
        const float n = PierZ - PierHalf, s = PierZ + PierHalf;
        for (int i = 0; i <= Bays; i++)
        {
            float x = Head + Bay * i;
            foreach (float z in (ReadOnlySpan<float>)[n + .35f, s - .35f])
            {
                Box(Part.Pile, x - .25f, SeaBed, z - .25f, x + .25f, -1.6f, z + .25f);
                Box(Part.Pile, x - .25f, -1.6f, z - .25f, x + .25f, 1.5f, z + .25f);
                Box(Part.Pile, x - .25f, 1.5f, z - .25f, x + .25f, 3.4f, z + .25f);
            }
            // A cross brace above the water and the beam that carries the deck.
            Box(Part.Beam, x - .12f, 1.7f, n + .6f, x + .12f, 2.05f, s - .6f);
            Box(Part.Beam, x - .28f, 3.4f, n, x + .28f, 3.8f, s);
        }
        for (int i = 0; i < Bays; i++)
        {
            float x = Head + Bay * i;
            foreach (float z in (ReadOnlySpan<float>)[n + .35f, s - .35f]) Box(Part.Beam, x, 3.8f, z - .15f, x + Bay, 4.1f, z + .15f);
            for (int k = 0; k < 4; k++) Box(Part.Deck, x + Bay * k / 4, 4.1f, n - .1f, x + Bay * (k + 1) / 4, DeckTop, s + .1f);
        }
        // A shed over each store of oil.
        foreach (var store in Stores)
        {
            float w = store.X - 1.9f, e = store.X + 1.9f, b = PierZ - 1.7f, f = PierZ + 1.1f, top = DeckTop + 2.3f;
            for (int k = 0; k < 2; k++)
            {
                float a = w + 1.9f * k;
                Box(Part.Wall, a, DeckTop, b, a + 1.9f, top, b + .14f);
            }
            Box(Part.Wall, w, DeckTop, b + .14f, w + .14f, top, f - .14f);
            Box(Part.Wall, e - .14f, DeckTop, b + .14f, e, top, f - .14f);
            Box(Part.Wall, w, DeckTop, f - .14f, store.X - .6f, top, f);
            Box(Part.Wall, store.X + .6f, DeckTop, f - .14f, e, top, f);
            for (int k = 0; k < 3; k++) Box(Part.Roof, w - .25f + 1.43f * k, top, b - .25f, w - .25f + 1.43f * (k + 1), top + .13f, f + .25f);
        }
        // The crane at the head, with its jib over the channel.
        CraneFoot = design.Pieces.Count;
        for (int k = 0; k < 4; k++) Box(Part.Iron, Crane.X - .4f, DeckTop + 2.4f * k, Crane.Z - .4f, Crane.X + .4f, DeckTop + 2.4f * (k + 1), Crane.Z + .4f);
        float jib = DeckTop + 9.6f;
        Box(Part.Iron, Crane.X - .25f, jib, Crane.Z - 2.2f, Crane.X + .25f, jib + .5f, Crane.Z + 2.2f);
        Box(Part.Iron, Crane.X - .2f, jib, Crane.Z + 2.2f, Crane.X + .2f, jib + .45f, Crane.Z + 6.4f);
        return design;
    }

    // Shapes that the simulation and the drawing share.

    /// <summary>The boat's hull, 14 meters long. The bow points along X, and the waterline lies near zero.</summary>
    public static readonly ConvexHull Hull = ConvexHull.FromPoints(
    [
        new(7.1f, 2.15f, 0), new(4.6f, 1.7f, 1.55f), new(4.6f, 1.7f, -1.55f), new(0, 1.2f, 2.25f), new(0, 1.2f, -2.25f),
        new(-6.6f, 1.3f, 1.9f), new(-6.6f, 1.3f, -1.9f), new(6.1f, -.5f, 0), new(3.7f, -1.45f, .45f), new(3.7f, -1.45f, -.45f),
        new(0, -1.6f, .95f), new(0, -1.6f, -.95f), new(-6.1f, -1.15f, .85f), new(-6.1f, -1.15f, -.85f), new(0, .1f, 2.15f), new(0, .1f, -2.15f),
        new(-6.45f, .1f, 1.7f), new(-6.45f, .1f, -1.7f)
    ]);

    public static readonly ConvexHull Drum = Prism(.42f, .6f), Buoy = Prism(.75f, .45f);
    private static ConvexHull Prism(float radius, float half)
    {
        const float c = .70710678f;
        ReadOnlySpan<Vector2> ring = [new(1, 0), new(c, c), new(0, 1), new(-c, c), new(-1, 0), new(-c, -c), new(0, -1), new(c, -c)];
        var points = new Vector3[16];
        for (int i = 0; i < 16; i++) points[i] = new(ring[i % 8].X * radius, i < 8 ? -half : half, ring[i % 8].Y * radius);
        return ConvexHull.FromPoints(points);
    }

    /// <summary>An uneven boulder.</summary>
    public static ConvexHull Rock(float radius, int seed)
    {
        const float a = .577350269f, b = .356822090f, c = .934172359f;
        ReadOnlySpan<Vector3> corners =
        [
            new(a, a, a), new(a, a, -a), new(a, -a, a), new(a, -a, -a), new(-a, a, a), new(-a, a, -a), new(-a, -a, a), new(-a, -a, -a),
            new(0, b, c), new(0, b, -c), new(0, -b, c), new(0, -b, -c), new(b, c, 0), new(b, -c, 0), new(-b, c, 0), new(-b, -c, 0),
            new(c, 0, b), new(c, 0, -b), new(-c, 0, b), new(-c, 0, -b)
        ];
        var points = new Vector3[corners.Length];
        for (int i = 0; i < points.Length; i++) points[i] = corners[i] * (radius * (.74f + .4f * Chance(seed, i))) * new Vector3(1.15f, .9f, 1);
        return ConvexHull.FromPoints(points);
    }

    /// <summary>Moles on both sides of the harbour mouth.</summary>
    public static readonly PhysicsBox[] Moles =
    [
        PhysicsBox.FromBounds(new(Mouth - 5, SeaBed, NorthLight - 14), new(Mouth + 3, 2.6f, NorthLight)),
        PhysicsBox.FromBounds(new(Mouth - 5, SeaBed, SouthLight), new(Mouth + 3, 2.6f, SouthLight + 46)),
    ];
}
