using System.Numerics;
using Mantis.Core;
using static MantisProject.Exact;

namespace MantisProject;

internal enum Hue : byte { Blue, Green, Amber, Violet }

/// <summary>A cluster of crystals on the wall as the cave is made.</summary>
internal readonly record struct Sprout(Vector3 At, Vector3 Out, Hue Hue, float Size, int Seed);
/// <summary>A mushroom. It is only there to be seen.</summary>
internal readonly record struct Cap(Vector3 At, Vector3 Out, float Size, int Seed);
/// <summary>A lantern on a post or a beam.</summary>
internal readonly record struct Lantern(Vector3 At, bool Hangs);

/// <summary>
/// The shape of the cave and what grows in it. Everything is a function of place in basic arithmetic, so every machine
/// gets the same cave.
/// </summary>
internal static class Cave
{
    public const byte Rock = 0, Rubble = 1, Fresh = 2, Vein = 3, Hard = 4, Bed = 5;
    public const float Cell = .375f, Top = 40, Water = -3.35f, ShaftRadius = 2.25f, Deck = .12f;

    public static readonly Vector3 Hall = new(0, 4.5f, -46), Garden = new(-31, .8f, -39), Gallery = new(29, 6, -40), Deep = new(-4, -11, -82), Lake = new(5, Water, -49), Station = new(0, 2.6f, -4.5f);
    public static readonly Vector3 PillarTop = new(12.5f, 6.2f, -37.5f), Geode = new(-4, -14.2f, -84), Pocket = new(-43.6f, .1f, -40.5f);
    /// <summary>The three hearts: behind a wall, on top of a pillar and inside a hard shell.</summary>
    public static readonly Vector3[] Hearts = [Pocket + new Vector3(0, -.2f, 0), PillarTop + new Vector3(0, .95f, 0), Geode];

    // The veins run through the rock to the hearts.
    private static readonly Sculpture Veins = Sculpture.Union(0,
        Trail(1, .30f, new(-23.5f, -1.5f, -41), new(-28, -2.4f, -44), new(-34, -2.3f, -46), new(-39.4f, -.8f, -45), new(-40.6f, .4f, -41.5f), new(-43, .3f, -40.5f)),
        Trail(2, .27f, new(-24, -2.0f, -36), new(-31, -2.3f, -31.6f), new(-37.5f, -.5f, -33.5f), new(-40.3f, 1.6f, -38.5f), new(-43, .6f, -40.5f)),
        Trail(3, .30f, new(3, -3.0f, -34), new(8.6f, -2.8f, -34.5f), new(10.9f, -.6f, -36), new(12.2f, 2.0f, -35.8f), new(14.0f, 4.2f, -37.2f), new(12.5f, 6.0f, -37.5f)),
        Trail(4, .26f, new(20, -2.6f, -42), new(14.6f, -2.9f, -40.5f), new(12.6f, -.4f, -39.4f), new(11.2f, 2.6f, -38.4f), new(12.0f, 5.8f, -37.9f)),
        Trail(5, .30f, new(7, -12.6f, -78), new(3.5f, -15.6f, -78.5f), new(-.4f, -15.9f, -81.5f), new(-2.4f, -15.4f, -83)),
        Trail(6, .28f, new(-12, -13, -76), new(-9.6f, -15.8f, -79.5f), new(-6.4f, -15.9f, -82.6f), new(-5.4f, -15.0f, -83.6f)),
        Trail(7, .28f, new(-6, -13.5f, -92.5f), new(-5.5f, -15.9f, -89), new(-4.5f, -15.8f, -86.2f), new(-4.2f, -14.6f, -85.4f)));

    private static readonly Sculpture Shell = Sculpture.Sphere(2.7f).Stretch(new(1.15f, .95f, 1)).Rough(.75f, 2.4f, 2, 77).Move(Geode);
    private static readonly Sculpture Outside = Sculpture.Everything.Carve(Sculpture.Union(0, Sculpture.Box(new(112, 62, 118), 8).Move(new(-6, 10, -46)), Sculpture.Cylinder(4.5f, 100).Move(new(0, 40, 0))));
    // Under the lowest hall there is nothing to find, and a blast should not leave a pit that is hard to get out of.
    private static readonly Sculpture DeepBed = Sculpture.Box(new(38, 12, 36), .5f).Move(new(-2, -22.95f, -82));
    private static readonly Sculpture Bowl = Sculpture.Sphere(1).Stretch(new(13.5f, 1.75f, 12.5f)).Move(new(Lake.X, -2.85f, Lake.Z));

    /// <summary>The ground under the lake. No pick can dig it.</summary>
    public static float LakeBed(float x, float z)
    {
        float a = (x - Lake.X) / 13.5f, b = (z - Lake.Z) / 12.5f, inside = 1 - a * a - b * b;
        return inside <= 0 ? -2.6f : -2.85f - 1.75f * MathF.Sqrt(inside);
    }

    public static readonly Sculpture Shape = Make();

    private static float Noise(float x, float z, float size, uint seed) => SeededNoise.Value(new Vector2(x / size, z / size), seed) * 2 - 1;

    private static Sculpture Trail(uint seed, float radius, params Vector3[] points)
    {
        var way = new List<Vector3>();
        for (int i = 0; i + 1 < points.Length; i++)
            for (int k = 0; k < 4; k++)
            {
                var p = Lerp(points[i], points[i + 1], k / 4f);
                float a = SeededNoise.At(i, k, 0, seed) - .5f, b = SeededNoise.At(i, k, 1, seed) - .5f, c = SeededNoise.At(i, k, 2, seed) - .5f, most = i == 0 && k == 0 ? 0 : .8f;
                way.Add(p + new Vector3(a, b, c) * most);
            }
        way.Add(points[^1]);
        var radii = new float[way.Count];
        for (int i = 0; i < radii.Length; i++) radii[i] = radius * (.7f + .7f * SeededNoise.At(i, 9, 0, seed));
        return Sculpture.Path([.. way], radii);
    }

    /// <summary>A hall with an uneven floor.</summary>
    private static Sculpture Room(Vector3 center, Vector3 radii, float floor, float rough, uint seed) =>
        Sculpture.Sphere(1).Stretch(radii).Move(center).Carve(Sculpture.Below((x, z) => floor + rough * (.6f * Noise(x, z, 6.5f, seed) + .3f * Noise(x, z, 2.6f, seed + 1)), 1.4f), 1.4f);

    private static Sculpture Make()
    {
        var rooms = new List<Sculpture>
        {
            Room(Station, new(7.2f, 5.2f, 8.2f), 0, .18f, 11),
            Room(Hall, new(21.5f, 14.5f, 18.5f), -2.75f, .85f, 12).Join(Room(new(8, 1, -55), new(13, 7, 10), -2.75f, .5f, 19), 3).Join(Room(new(-13, 2, -40), new(10, 7, 9), -2.4f, .5f, 20), 3),
            Room(Garden, new(9.6f, 6.2f, 9), -2.2f, .5f, 13),
            Room(Gallery, new(6.2f, 5, 14), 3.1f, .4f, 14),
            Room(Deep, new(12.5f, 7.2f, 11.5f), -16, .4f, 15),
            Sculpture.Path([new(0, 1.7f, -11), new(2.6f, 1.5f, -17), new(.6f, .4f, -23.5f), new(0, -.4f, -31)], [2.2f, 1.75f, 2.1f, 2.6f], .8f),
            Sculpture.Path([new(-17, -.6f, -42), new(-21, -.3f, -39.5f), new(-26, -.3f, -39)], [2.3f, 1.8f, 2.2f], .8f),
            Sculpture.Path([new(15.5f, -.8f, -30.5f), new(20.5f, 1.2f, -28.5f), new(25.5f, 3.6f, -30), new(28.5f, 5, -34)], [2.4f, 2f, 1.9f, 2.4f], .8f),
            Sculpture.Path([new(4, -1.2f, -60), new(11, -2.6f, -66.5f), new(14.5f, -5.4f, -73), new(11, -8.8f, -79), new(4.5f, -12.2f, -81)], [2.5f, 2, 2, 2.1f, 2.6f], .8f),
            // A chimney from the garden to the hall, high up, and an old blind working behind the station.
            Sculpture.Path([new(-25, 4, -45), new(-20, 7.5f, -49), new(-14, 8, -50)], [1.6f, 1.5f, 2.2f], .8f),
            Sculpture.Path([new(5.5f, 1.4f, -4), new(9.5f, 1.5f, -2.5f), new(12.5f, 1.4f, -4.5f)], [1.6f, 1.45f, 1.7f], .8f),
            Bowl,
            Sculpture.Sphere(1.75f).Rough(.4f, 1.4f, 2, 5).Move(Pocket + new Vector3(0, .5f, 0)),
        };
        // Layers of rock stand out by turns.
        static float Layers(Vector3 p)
        {
            float t = p.Y * .62f + p.X * .06f - p.Z * .045f + .7f * Noise(p.X, p.Z, 11, 41);
            t -= MathF.Floor(t);
            float ledge = t < .72f ? t / .72f : (1 - t) / .28f;
            return .5f * (ledge - .5f);
        }
        var rock = Sculpture.Everything.Carve(Sculpture.Union(2.2f, [.. rooms])).Shift(Layers, .26f).Rough(.85f, 4.6f, 3, 554);

        // Stone that hangs, stands and joins.
        var stone = new List<Sculpture>();
        void Drip(float x, float z, float top, float length, float radius)
        {
            var tip = new Vector3(x + .5f * (SeededNoise.At((int)(x * 8), (int)(z * 8), 1, 61) - .5f), top - length, z);
            stone.Add(Sculpture.Capsule(new(x, top + 1.5f, z), Lerp(new(x, top, z), tip, .55f), radius * 1.25f, radius * .45f).Join(Sculpture.Capsule(Lerp(new(x, top, z), tip, .5f), tip, radius * .5f, .07f), .3f));
        }
        for (int i = 0; i < 46; i++)
        {
            float a = SeededNoise.At(i, 0, 0, 62) * 2 - 1, b = SeededNoise.At(i, 1, 0, 62) * 2 - 1, c = SeededNoise.At(i, 2, 0, 62);
            if (a * a + b * b > .92f) continue;
            float roof = Hall.Y + 14.5f * MathF.Sqrt(1 - a * a * .96f - b * b * .96f);
            Drip(Hall.X + a * 20, Hall.Z + b * 17, roof - .4f, 1.6f + 5.2f * c * c, .34f + .4f * c);
        }
        for (int i = 0; i < 16; i++)
        {
            float a = SeededNoise.At(i, 3, 0, 63) * 2 - 1, b = SeededNoise.At(i, 4, 0, 63) * 2 - 1, c = SeededNoise.At(i, 5, 0, 63);
            if (a * a + b * b > .8f) continue;
            var (center, high, wide) = i % 2 == 0 ? (Garden, 6.2f, 8f) : (Deep, 7.2f, 10f);
            Drip(center.X + a * wide, center.Z + b * wide, center.Y + high * MathF.Sqrt(1 - a * a * .95f - b * b * .95f) - .3f, 1 + 2.4f * c, .25f + .25f * c);
        }
        void Stand(float x, float z, float floor, float height, float radius) => stone.Add(Sculpture.Capsule(new(x, floor - 1, z), new(x, floor + height, z), radius, radius * .3f));
        foreach (var (x, z, h, r) in ((float, float, float, float)[])[(-9, -31, 2.1f, .8f), (-10.6f, -32, 1.1f, .6f), (18, -52, 2.6f, .9f), (16.6f, -53.6f, 1.2f, .55f), (-16.5f, -51, 3.4f, 1), (-15, -53, 1.5f, .6f), (-4, -61, 2.2f, .8f), (-6.2f, -33, .8f, .45f)]) Stand(x, z, -2.9f, h, r);
        foreach (var (x, z, h, r) in ((float, float, float, float)[])[(-36, -34, 1.6f, .6f), (-26, -45, 1.2f, .5f)]) Stand(x, z, -2.4f, h, r);
        foreach (var (x, z, h, r) in ((float, float, float, float)[])[(-12, -87, 2.6f, .8f), (4, -88, 1.9f, .7f), (-10, -75.5f, 1.4f, .6f)]) Stand(x, z, -16, h, r);
        // The great column, and the pillar with a heart on top.
        stone.Add(Sculpture.Path([new(-7.5f, -5, -52), new(-7, 0, -52.5f), new(-6.8f, 6, -52), new(-7.6f, 13, -51.5f), new(-7.8f, 20, -51)], [3.6f, 2.0f, 1.45f, 1.9f, 4.2f], 1.5f));
        var pillar = Sculpture.Capsule(new(12.5f, -5, -37.5f), new(12.5f, 4.4f, -37.5f), 1.9f, 1.25f).Join(Sculpture.Cylinder(2.5f, 1.3f, .4f).Move(PillarTop - new Vector3(0, .55f, 0)), 1.6f);
        rock = rock.Join(Sculpture.Union(0, [.. stone]).Rough(.2f, 1.5f, 1, 66), 1.1f).Join(pillar.Rough(.3f, 2, 2, 67).Carve(Sculpture.Cylinder(9, 6).Move(PillarTop + new Vector3(0, 3.1f, 0)), .3f), .8f);
        // The shaft has straight walls, and the lift needs a level floor.
        rock = rock.Carve(Sculpture.Cylinder(ShaftRadius, 60).Move(new(0, 30, 0)).Rough(.18f, 1.6f, 1, 68), .3f);
        rock = rock.Join(Shell.As(Hard).Carve(Sculpture.Sphere(1.55f).Move(Geode)));
        return rock.Paint(Outside, Bed).Paint(DeepBed, Bed).Paint(Bowl.Grow(.9f), Bed).Paint(Sculpture.Cylinder(ShaftRadius + 1.6f, 70).Move(new(0, 28, 0)), Bed).Paint(Veins, Vein);
    }

    /// <summary>What a cut shows: pale stone, with the veins and the shell where they are.</summary>
    public static Sculpture Inside(Sculpture brush) => brush.As(Fresh).Paint(Shell, Hard).Paint(Veins, Vein);

    /// <summary>The way from a point in the open to the rock.</summary>
    public static bool Find(Vector3 from, Vector3 along, float reach, out Vector3 at, out Vector3 normal)
    {
        float far = 0;
        at = from;
        normal = Vector3.UnitY;
        while (far < reach)
        {
            float d = Shape.Distance(at);
            if (d < .02f)
            {
                const float e = .15f;
                var n = new Vector3(Shape.Distance(at + new Vector3(e, 0, 0)) - Shape.Distance(at - new Vector3(e, 0, 0)), Shape.Distance(at + new Vector3(0, e, 0)) - Shape.Distance(at - new Vector3(0, e, 0)),
                    Shape.Distance(at + new Vector3(0, 0, e)) - Shape.Distance(at - new Vector3(0, 0, e)));
                normal = Scale(n, 1 / MathF.Max(1e-5f, Length(n)));
                return far > .3f;
            }
            far += MathF.Max(.03f, d * .7f);
            at = from + Scale(along, far);
        }
        return false;
    }

    private static Vector3 Ray(SeededRandom dice)
    {
        while (true)
        {
            var v = new Vector3(dice.Range(-1, 1), dice.Range(-1, 1), dice.Range(-1, 1));
            if (Dot(v, v) is > .05f and < 1 and var l) return Scale(v, 1 / MathF.Sqrt(l));
        }
    }

    private static readonly Lazy<(Sprout[] Sprouts, Cap[] Caps)> Grown = new(Grow);
    public static Sprout[] Sprouts => Grown.Value.Sprouts;
    public static Cap[] Caps => Grown.Value.Caps;

    private static (Sprout[], Cap[]) Grow()
    {
        var dice = new SeededRandom(554, 2);
        var sprouts = new List<Sprout>();
        void Many(Vector3 center, Vector3 spread, int count, Hue hue, float small, float large)
        {
            for (int tries = 0, made = 0; made < count && tries < count * 14; tries++)
            {
                var from = center + new Vector3(dice.Range(-1, 1) * spread.X, dice.Range(-1, 1) * spread.Y, dice.Range(-1, 1) * spread.Z);
                float share = dice.Value();
                float size = small + (large - small) * share * share;
                if (Shape.Distance(from) < .6f || !Find(from, Ray(dice), 24, out var at, out var normal)) continue;
                if (sprouts.Any(s => Length(s.At - at) < 1.5f + (s.Size + size) * 1.1f) || at.Y < Water + .1f || Hearts.Any(h => Length(h - at) < 3.4f) || Length(at with { Y = 0 }) < 4 && at.Y < 8) continue;
                sprouts.Add(new(at, normal, hue, size, dice.Next(1 << 20)));
                made++;
            }
        }
        // Two giants light the hall from both ends of the lake.
        foreach (var (from, way, size, hue) in ((Vector3, Vector3, float, Hue)[])[(new(4, 3, -56), new(.1f, -.45f, -1), 2.9f, Hue.Blue), (new(-12, 1, -46), new(-1, -.35f, -.25f), 2.4f, Hue.Blue), (new(-31, 1, -39), new(-.2f, -.3f, 1), 1.7f, Hue.Green), (new(29, 6, -47), new(.2f, -.3f, -1), 1.9f, Hue.Amber), (new(3, -12, -86), new(1, -.35f, -.4f), 2.0f, Hue.Violet)])
            if (Find(from, Scale(way, 1 / Length(way)), 30, out var at, out var normal)) sprouts.Add(new(at, normal, hue, size, dice.Next(1 << 20)));
        Many(Hall + new Vector3(0, -3, 0), new(14, 4, 11), 24, Hue.Blue, .55f, 1.5f);
        Many(Garden, new(5, 2, 5), 9, Hue.Green, .5f, 1.1f);
        Many(Gallery, new(3, 2, 10), 12, Hue.Amber, .5f, 1.3f);
        Many(Deep, new(8, 2, 7), 12, Hue.Violet, .5f, 1.4f);
        Many(new(1.2f, 1, -20), new(.6f, .4f, 5), 3, Hue.Blue, .4f, .6f);
        Many(new(12, -5.5f, -72), new(1, .5f, 5), 4, Hue.Violet, .4f, .8f);
        Many(new(22, 2, -29), new(3, .5f, 1), 2, Hue.Amber, .4f, .7f);

        var caps = new List<Cap>();
        void Grove(Vector3 center, float spread, int count, float most)
        {
            for (int i = 0; i < count * 3 && count > 0; i++)
            {
                var from = center + new Vector3(dice.Range(-1, 1) * spread, 0, dice.Range(-1, 1) * spread);
                float share = dice.Value(), size = .16f + (most - .16f) * share * share * share;
                if (Shape.Distance(from) < .3f || !Find(from, new(dice.Range(-.5f, .5f), -1, dice.Range(-.5f, .5f)), 9, out var at, out var normal) || normal.Y < .35f || at.Y < Water + .15f) continue;
                if (caps.Any(c => Length(c.At - at) < (c.Size + size) * .62f) || sprouts.Any(s => Length(s.At - at) < s.Size * .8f)) continue;
                caps.Add(new(at, normal, size, dice.Next(1 << 20)));
                count--;
            }
        }
        for (int i = 0; i < 9; i++) Grove(Garden + new Vector3(dice.Range(-6, 6), 0, dice.Range(-6, 6)), 1.7f, 11, 1.5f);
        for (int i = 0; i < 6; i++) Grove(new(dice.Range(-16, -8), 1, dice.Range(-50, -34)), 1.4f, 7, .7f);
        for (int i = 0; i < 4; i++) Grove(new(dice.Range(-2, 16), 0, dice.Range(-61, -57)), 1.6f, 6, .6f);
        Grove(new(1.5f, 1, -20), 1.4f, 6, .4f);
        Grove(new(-9, -12, -80), 3, 8, .6f);
        return ([.. sprouts], [.. caps]);
    }
}
