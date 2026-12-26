using System.Numerics;
using Mantis.Core;
using Mantis.Rendering;
using MantisProject.Homes;
using static System.MathF;

namespace MantisProject.Coast;

/// <summary>
/// The salt pans: two fields of sand side by side, two huts with an iron pan in each, and a row of stones between them. Everything is there twice. The lines of the rake run
/// from one field into the other as if there were no stones. Behind one hut vegetables grow. Behind the other nothing has grown for years, because somebody salted the ground.
/// Its numbers: Z out to the water, X along the shore away from the village, Y from the ground up. Suga is at X below zero, Masa above.
/// </summary>
internal static class SaltYard
{
    public const float Top = .20f, Half = 8.1f, Back = -4.6f, Front = 5.0f, HutX = 4.9f, HutZ = -8.6f, Rim = .62f, Step = .28f, Eave = 2.15f;
    public static readonly Vector3 Ahead = Exact.Unit(new Vector3(-.2f, 0, .98f)); public static readonly float Turn = Atan2(Ahead.X, Ahead.Z);
    private static readonly Vector3 Zero = Ground.On(Island.Isle.Of("salt").At);
    public static Vector3 On(float x, float y, float z) => Zero + new Vector3(Ahead.Z * x + Ahead.X * z, y, -Ahead.X * x + Ahead.Z * z);
    public static Matrix4x4 Place(Vector3 at, float turn = 0) => Matrix4x4.CreateRotationY(turn + Turn) * Matrix4x4.CreateTranslation(On(at.X, at.Y, at.Z));
    /// <summary>How high the land lies there.</summary>
    public static float Low(float x, float z) { var p = On(x, 0, z); return Ground.Height(p.X, p.Z) - Zero.Y; }
    /// <summary>Where feet stand: on the sand, or on the land.</summary>
    public static Vector3 Feet(float x, float z) => On(x, Abs(x) < Half && z is > Back and < Front ? Top : Low(x, z) + (OnStep(x, z) ? Step : 0), z);
    /// <summary>On both sides of a pan lies a step of boards, so that one can lean over the brine.</summary>
    private static bool OnStep(float x, float z) => Abs(z - HutZ - .02f) < .55f && Abs(Abs(Abs(x) - HutX) - Beside) < .30f;
    public const float Beside = 1.44f;

    /// <summary>The flat stone in the middle of the row, between the huts, and its upper side.</summary>
    public static readonly Vector3 Stone = new(0, .47f, -6.35f);
    /// <summary>The opening of the furnace, and the middle of the pan, in the numbers of a hut.</summary>
    public static readonly Vector3 Mouth = new(0, .30f, 1.02f), Pan = new(0, Rim, -.10f), Heap = new(1.72f, 0, .92f);
    public static Vector3 Hut(int side, Vector3 p) => new(side * HutX + p.X * -side, p.Y, HutZ + p.Z);

    // ---------------------------------------------------------------- what it is made of

    private static readonly Look Sand = new("ash", new Wear(.05f, 0) { Uneven = .5f, Tint = new(1.02f, .92f, .79f, .35f) }, 1, true), Salt = new("lime", new Wear(0, 0) { Uneven = .2f, Tint = new(1.25f, 1.26f, 1.28f, .1f) }, .35f, true), Crust = new("clay", new Wear(.1f, 0) { Uneven = .9f, Relief = 1.4f, Tint = new(1.25f, 1.22f, 1.18f, .3f) }, .8f, true);
    private static readonly Look Plank = new("cedar", new Wear(.6f, .45f, .10f, .5f) { Uneven = 1, Tint = new(.80f, .74f, .66f, 1) }), Post = new("cedar", new Wear(.6f, .5f, .15f, .4f) { Uneven = 1, Relief = 1.3f, Tint = new(.62f, .55f, .47f, 1) }), Baked = new("clay", new Wear(.6f, .35f) { Uneven = 1, Tint = new(.72f, .56f, .44f, 1) });
    private static readonly Look Pot = new("castiron", new Wear(.3f, .3f) { Uneven = .8f }), Brine = new("ash", default) { Plain = new(new(.34f, .37f, .37f, 1), 0, .30f) }, Leaf = new("washi", new Wear(.2f, 0) { Uneven = .4f, Both = true, Tint = new(.10f, .19f, .045f, .3f) });
    private static readonly ThatchRoof Reed = new() { Long = 5.9f, Deep = 5.1f, Eave = 4.3f, Ridge = 8.3f, Gable = 7.1f, Top = 3.4f, Thick = .8f, Straw = Shed.Salted };
    private static float Dice(int k) => Maker.Dice(k, 1040);

    // ---------------------------------------------------------------- the shapes

    internal static IEnumerable<Action> Parts() { foreach (var house in (House[])[Fields, .. Huts, Sacks, Boils, Cold, Full, Eaten, Seats]) yield return () => { while (house.Ahead()) { } }; }
    public static readonly House Fields = new("salt-fields", (m, fine, _) => { Raked(m); Borders(m, fine); Garden(m, fine); }, 13) { Plain = 60, Casts = 0b0011 };
    public static readonly House[] Huts = [new("salt-hut-suga", (m, fine, _) => Shelter(m, fine, -1), 5) { Plain = 45 }, new("salt-hut-masa", (m, fine, _) => Shelter(m, fine, 1), 5) { Plain = 45 }];
    /// <summary>The brine in a pan, and the grate below it when there is no fire: for the pan that is in use, and for the one that is not used any more.</summary>
    public static readonly House Boils = new("salt-boils", (m, _, _) => Liquid(m), 1.4f), Cold = new("salt-cold", (m, _, _) => Lid(m), 1.4f) { Plain = 20 };
    public static readonly House Sacks = new("salt-sacks", (m, _, _) => Wall(m), 9) { Plain = 45 };
    public static readonly House Full = new("salt-bowl", (m, _, _) => Supper(m, false), .3f), Eaten = new("salt-eaten", (m, _, _) => Supper(m, true), .3f), Seats = new("salt-seats", (m, _, _) => { foreach (int s in (int[])[-1, 1]) Things.Put(m, new(s * .95f, .02f, 0), s * .4f, Things.Seat); }, 1.4f) { Plain = 20 };

    public static void Solids(Plan plan)
    {
        void Box(float x, float z, float wide, float deep, float low, float high) => plan.Box(On(x, low, z), new(wide, high - low, deep), Turn, default);
        Box(0, (Back + Front) / 2, 2 * Half + .3f, Front - Back + .3f, -.6f, Top); Box(Stone.X, Stone.Z, .95f, .62f, -.4f, Stone.Y);
        foreach (var (at, size, _, _) in Row()) if (size.Y > .5f) plan.Post(On(at.X, at.Y - .2f, at.Z), .2f, size.Y); foreach (int s in (int[])[-1, 1]) { var p = Broken(s); Box(p.X * 1.2f, p.Z, 1.4f, 1.4f, p.Y - .3f, p.Y + 3); foreach (var h in Heaps) plan.Post(On(s * h.X, 0, h.Z), h.Wide * .72f, h.High * .8f); }
        foreach (int s in (int[])[-1, 1])
        {
            void In(float x, float z, float wide, float deep, float high, float low = -.4f) { var p = Hut(s, new(x, 0, z)); Box(p.X, p.Z, wide, deep, low, high); }
            In(0, -.10f, 2.3f, 2.1f, Rim + .1f); foreach (int x in (int[])[-1, 1]) In(x * Beside, .02f, .54f, 1.10f, Step + .10f); In(0, -2.15f, 5.0f, .16f, 2.3f); In(-2.42f, -.55f, .16f, 3.3f, 2.3f); foreach (int x in (int[])[-1, 1]) { var p = Hut(s, new(x * 2.4f, -.5f, 1.95f)); plan.Post(On(p.X, p.Y, p.Z), .11f, 3); }
            In(1.80f, -1.35f, 1.0f, 1.2f, 1.0f); In(Heap.X, Heap.Z, .62f, .62f, .5f); Box(s * 6.4f, Front + 1.15f, 1.7f, 1.2f, -.5f, 1.05f); Box(s * 4.75f, Front + 1.15f, .55f, .55f, -.4f, .5f);
        }
    }

    /// <summary>
    /// The lines of the rake. One formula for both fields: they come to the row of stones and go on behind it at the same height, and nobody has told the two of them.
    /// </summary>
    private static float Line(float x, float z) => z + .52f * Sin(x * .62f + .5f) + .12f * Sin(x * 1.5f + 1.2f);
    /// <summary>At the edges the rake turns and goes once round along the border. The strip along the stones is left alone, on both sides: neither of them goes near it.</summary>
    private static float Comb(float x, float z)
    {
        float rim = Min(Half - Abs(x), Min(z - Back, Front - z)), t = (rim < Border ? rim : Line(x, z)) / Broad; t -= Floor(t); float seam = Soft(Abs(rim - Border) / .07f), alone = Soft((Abs(x) - .42f - .10f * Sin(z * 2.3f)) / .22f);
        return float.Lerp(.42f, Pow(Abs(2 * t - 1), 1.3f), alone * (.3f + .7f * seam));
    }
    private const float Border = 1.04f, Broad = .52f, Deep = .085f;
    private static void Raked(Maker m)
    {
        foreach (int s in (int[])[-1, 1])
        {
            // Most of the columns lie where the lines run along them.
            int rows = m.Coarse ? 24 : 170, columns = m.Coarse ? 10 : 44; float From(float u) { float far = u < .6f ? u / .6f * (Half - Border - .05f) : Half - (1 - u) / .4f * (Border + .05f); return s * far; } float At(float u) => s < 0 ? From(1 - u) : From(u);
            m.Sheet(Sand, (u, v) => { float x = At(u), z = float.Lerp(Back, Front, v), edge = Min(Min(x + Half, Half - x), Min(z - Back, Front - z)), deep = Soft(edge / .22f); return new(x, Top - .012f + deep * (Deep * (Comb(x, z) - .6f) - .012f + .018f * Maker.Wave(x * .7f, z * .7f, 1041)), z); }, columns, rows, Vector3.UnitY, (u, v) => new(At(u), float.Lerp(Back, Front, v)),
                (u, v) => { float x = At(u), z = float.Lerp(Back, Front, v), comb = Comb(x, z), dry = Soft((.62f + 1.1f * Maker.Wave(x * .27f, z * .27f, 1042) + .30f * (comb - .5f)) / .22f - 1.6f), white = Soft((Maker.Wave(x * .5f + 7, z * .9f, 1070) + .35f * comb - .52f) / .12f) * dry; return new(Vector3.Lerp(Vector3.Lerp(new(.40f, .36f, .42f), new(1.16f, 1.08f, .96f), dry), new(1.75f, 1.74f, 1.70f), white * .75f) * (.62f + .46f * comb), 1); });
        }
    }
    private static float Soft(float x) => Easing.Smooth(Math.Clamp(x, 0, 1));

    private static void Borders(Maker m, Maker fine)
    {
        // Boards on edge hold the sand, with stakes before them.
        void Edge(Vector3 a, Vector3 b, Vector3 out_, int seed)
        {
            float far = Vector3.Distance(a, b); int n = (int)(far / 2.1f) + 1; for (int i = 0; i < n; i++)
            {
                Vector3 p = Vector3.Lerp(a, b, i / (float)n), q = Vector3.Lerp(a, b, (i + 1) / (float)n); float low = Min(Low(p.X, p.Z), Low(q.X, q.Z)) - .22f, y = (Top + .035f + low) / 2; float off = .012f * (Dice(seed + i) - .5f); m.Timber(Plank, p with { Y = y + off }, q with { Y = y - off }, Top + .035f - low, .042f, Vector3.UnitY, Vector3.One * (.75f + .45f * Dice(seed + i + 40)), .004f, default, .01f);
                m.Log(Post, p + out_ * .055f + new Vector3(0, low - .2f, 0), p + out_ * .055f + new Vector3(.05f * (Dice(seed + i + 85) - .5f), Top + .20f + .16f * Dice(seed + i + 80), .05f * (Dice(seed + i + 86) - .5f)), .075f, .060f, default, new Vector3(1.3f, 1.2f, 1.1f) * (.7f + .4f * Dice(seed + i + 90)), .06f, 8);
            }
        }
        float w = Half + .02f, z0 = Back - .02f, z1 = Front + .02f; Edge(new(-w, 0, z1), new(w, 0, z1), Vector3.UnitZ, 0); Edge(new(-w, 0, z0), new(w, 0, z0), -Vector3.UnitZ, 200); Edge(new(-w, 0, z0), new(-w, 0, z1), -Vector3.UnitX, 400); Edge(new(w, 0, z0), new(w, 0, z1), Vector3.UnitX, 600);
        // The row between them: each has put her stones there, from her side.
        foreach (var (at, size, turn, i) in Row()) { var lean = Quaternion.CreateFromAxisAngle(Vector3.UnitY, turn) * Quaternion.CreateFromAxisAngle(Vector3.UnitX, .5f * (Dice(i + 730) - .5f)) * Quaternion.CreateFromAxisAngle(Vector3.UnitZ, .7f * (Dice(i + 740) - .5f)); Rock(m, at - new Vector3(0, .10f, 0), size, lean, i + 760, .04f, .8f + .4f * Dice(i + 720)); }
        foreach (int s in (int[])[-1, 1]) Rock(m, Broken(s) - new Vector3(0, .6f, 0), Whole, Quaternion.CreateFromAxisAngle(Vector3.UnitZ, -s * .11f) * Quaternion.CreateFromAxisAngle(Vector3.UnitY, s * .14f), 790 + s, .11f, 1);
        // The stone on which nothing stands by day. Its middle is polished.
        float foot = Low(0, Stone.Z); m.Slab(Looks.Granite, new(0, (Stone.Y + foot - .2f) / 2, Stone.Z), new(.92f, Stone.Y - foot + .2f, .60f), .06f, new(.80f, .78f, .74f), 5, p => .012f * Exp(-(p.X * p.X + p.Z * p.Z) * 30), sides: 12);
        foreach (int s in (int[])[-1, 1])
        {
            // The box in which the sea water runs through the sand, on legs, with a spout into the tub below.
            float x = s * 6.4f, z = Front + 1.15f, g = Low(x, z); foreach (int a in (int[])[-1, 1]) foreach (int b in (int[])[-1, 1]) m.Log(Post, new(x + a * .72f, g - .4f, z + b * .46f), new(x + a * .70f, 1.0f, z + b * .44f), .052f, .046f, default, new(1.3f, 1.2f, 1.05f), .06f, 9);
            foreach (int b in (int[])[-1, 1]) { for (int k = 0; k < 2; k++) m.Timber(Plank, new(x - .84f, .50f + k * .245f, z + b * .52f), new(x + .84f, .50f + k * .245f, z + b * .52f), .24f, .04f, Vector3.UnitY, Vector3.One * (.75f + .4f * Dice(k + b * 5 + s + 800)), .003f, default, .008f); for (int k = 0; k < 2; k++) m.Timber(Plank, new(x + b * .74f, .50f + k * .245f, z - .5f), new(x + b * .74f, .50f + k * .245f, z + .5f), .24f, .04f, Vector3.UnitY, Vector3.One * (.75f + .4f * Dice(k + b * 5 + s + 830)), .003f, default, .008f); }
            m.Sheet(Sand, (u, v) => new(x + (u - .5f) * 1.46f, .74f + .035f * Maker.Wave(u * 3, v * 3, 1043) - .04f * Exp(-((u - .5f) * (u - .5f) + (v - .5f) * (v - .5f)) * 16), z + (v - .5f) * 1.0f), 14, 10, Vector3.UnitY, (u, v) => new(u * 1.46f, v), (_, _) => new(.42f, .40f, .38f, 1)); m.Flat(Plank, new(x - .72f, .40f, z - .5f), new(1.44f, 0, 0), new(0, 0, 1), -Vector3.UnitY, new(.5f, .5f, .5f));
            m.Bamboo(Looks.Bamboo, new(x - s * .60f, .43f, z), new(x - s * 1.52f, .38f, z), .030f); float tub = Low(s * 4.75f, z); Things.Put(m, new(s * 4.75f, tub - .01f, z), .3f, q => Things.Tub(q, .24f, .36f, false, .55f)); fine.Tube(Looks.Water, [new(x - s * 1.53f, .372f, z), new(x - s * 1.56f, .30f, z), new(x - s * 1.565f, tub + .20f, z)], t => .0045f - .002f * t, null, 6);
            // Two buckets on a yoke, set down where the way to the water begins. Hers and hers stand alike.
            foreach (int b in (int[])[-1, 1]) { float bx = s * 2.4f + b * .55f, bz = Front + .95f, by = Low(bx, bz); Things.Put(m, new(bx, by - .01f, bz), 1.57f, q => Things.Tub(q, .165f, .27f, true, b * s > 0 ? .6f : 0)); fine.Cord(Looks.Rope, .006f, new Vector3(bx, by + .36f, bz), new Vector3(bx + .05f, by + .37f, bz + .12f), new Vector3(bx - .02f, by + .02f, bz + .20f)); }
            float yz = Front + 1.32f; m.Tube(Looks.Rubbed, [new(s * 2.4f - .8f, Low(s * 2.4f - .8f, yz) + .03f, yz), new(s * 2.4f, Low(s * 2.4f, yz) + .06f, yz + .02f), new(s * 2.4f + .8f, Low(s * 2.4f + .8f, yz) + .03f, yz)], t => .024f - .010f * Abs(t * 2 - 1), new(.8f, .7f, .6f), 9, null, 0, true);
        }
        // What the two of them have boiled this summer, on mats, where the sun dries it. Heaps of the same height, on both sides.
        foreach (int s in (int[])[-1, 1]) foreach (var (x, z, wide, high) in Heaps)
        {
            float low = Max(Top, Low(s * x, z)) + .02f; m.Sheet(Shed.Salted, (u, v) => new(s * x + (u - .5f) * 2.35f * wide, low + .015f + .02f * Maker.Wave(u * 5, v * 5, 1071), z + (v - .5f) * 2.15f * wide), 8, 8, Vector3.UnitY, (u, v) => new(u * 2.3f, v * 2.1f)); Cone(m, new(s * x, low, z), wide, high, s * 3 + x);
            if (high > 1.2f) { m.Log(Looks.Rubbed, new(s * (x - .42f), low + high * .42f, z + .38f), new(s * (x - 1.12f), low + high * .42f + .95f, z + .80f), .026f, .022f, default, new(.9f, .75f, .6f), .02f, 8); }
        }
    }

    /// <summary>The heaps of salt of one side: where, how wide from the middle, how high.</summary>
    private static readonly (float X, float Z, float Wide, float High)[] Heaps = [(7.9f, -4.35f, 1.25f, 1.60f), (4.9f, -5.05f, .66f, .72f)];
    /// <summary>A heap as tall as a person: a cone with a blunt head and a few broad slides, white to the light and blue away from it.</summary>
    private static void Cone(Maker m, Vector3 at, float r, float high, float own)
    {
        float Slides(float a) => .5f + .5f * Sin(a * 5 + own) * Sin(a * 2 + own * 1.7f); m.Sheet(Salt, (u, v) => { float a = u * Tau, w = r * v * (1 + (.13f * Slides(a) - .04f) * v); float up = Sqrt(v * v + .05f) - .2236f, slope = 1 - up / .8011f; Vector2 on = new(Cos(a) * w, Sin(a) * w), aside = new(Cos(own * 2.3f) * r * .52f, Sin(own * 2.3f) * r * .52f); float second = .56f * (1 - (Sqrt((on - aside).LengthSquared() / (r * r) + .02f) - .14f) / .60f); return at + new Vector3(on.X, high * Max(slope * (.80f + .20f * slope), Min(second, 1.6f * (1 - v))), on.Y); }, m.Coarse ? 14 : 44, m.Coarse ? 6 : 18, Vector3.UnitY, (u, v) => new Vector2(Cos(u * Tau), Sin(u * Tau)) * v * r, (u, v) => { float edge = Soft((Slides(u * Tau) - .55f) / .12f); return new(Vector3.Lerp(new(.92f, 1.0f, 1.14f), new(1.30f, 1.27f, 1.20f), edge) * (.80f + .24f * Soft((1 - v) * 4)), 1); });
    }

    /// <summary>The row between the fields: where a stone stands, how large it is, how it is turned, and which one it is.</summary>
    private static IEnumerable<(Vector3 At, Vector3 Size, float Turn, int Own)> Row()
    {
        for (int i = 0; i < 19; i++) { float z = Back - .80f + i * .60f + .10f * Dice(i + 700), big = Dice(i + 710) * (z > Front - .2f ? .3f : 1), x = .09f * (i % 2 * 2 - 1); yield return (new(x, z is > Back and < Front ? Top : Low(x, z), z), new(.34f + .22f * big, .34f + .38f * big * big, .30f + .16f * Dice(i + 750)), i * 1.7f, i); }
    }
    /// <summary>Behind the flat stone stands a rock that broke in two. Each hut has one half of it.</summary>
    private static readonly Vector3 Whole = new(1.28f, 4.3f, 1.45f); private static Vector3 Broken(int s) => new(s * .68f, Low(s * .68f, -9.0f), -9.0f);
    private static void Rock(Maker m, Vector3 foot, Vector3 size, Quaternion lean, int own, float edge, float tone) => Crag.Cut(m, Ledges.Reef, Crag.Slab(foot, size, lean, own), edge, (_, n, rim) => new(Ledges.Lit(n, rim) * tone * 1.15f, 1));

    /// <summary>Behind Suga's hut radish and beans. Behind Masa's the same beds, white, with last year's stalks and one new row that somebody has planted all the same.</summary>
    private static void Garden(Maker m, Maker fine)
    {
        foreach (int s in (int[])[-1, 1])
        {
            float x0 = s * 10.9f; bool dead = s > 0; m.Sheet(dead ? Crust : Looks.Loam, (u, v) => { float x = x0 + (u - .5f) * 5.6f, z = -7.2f + (v - .5f) * 6.6f, e = Min(Min(u, 1 - u) * 5.6f, Min(v, 1 - v) * 6.6f) - .55f - .35f * Maker.Wave(u * 6, v * 7, 1061) - .16f * Maker.Wave(u * 19, v * 23, 1062), bed = Pow(.5f + .5f * Cos((v - .5f) * 6.6f * Tau / .93f), 1.4f); return new(x, Low(x, z) + (-.09f + .11f * Soft(e / .9f + .35f) + .09f * bed * Soft(e / 1.1f)) + .012f * Maker.Wave(x * 4, z * 4, 1045), z); }, 44, 72, Vector3.UnitY, (u, v) => new(u * 5.6f, v * 6.6f),
                (u, v) => { float w = .5f + .5f * Maker.Wave(u * 9, v * 11, 1046) + .55f * Maker.Wave(u * 31, v * 37, 1047) + .3f * Maker.Wave(u * 70, v * 84, 1063), e = Soft(Min(Min(u, 1 - u), Min(v, 1 - v)) * 7); return new(dead ? Vector3.Lerp(new(.36f, .34f, .32f), new(1.25f, 1.26f, 1.28f), Math.Clamp(w * 1.5f * e, 0, 1)) : new Vector3(.62f, .56f, .50f) * (.7f + .4f * w), 1); });
            if (m.Coarse) continue; for (int row = 0; row < 5; row++) for (int i = 0; i < 11; i++)
            {
                int k = row * 20 + i + s * 200 + 1000; float x = x0 - 2.0f + i * .40f + .10f * Dice(k), z = -7.2f + (row - 2) * .93f + .06f * (Dice(k + 1) - .5f), y = Low(x, z) + .10f; bool fresh = dead && row == 1;
                if (!dead || fresh) { int leaves = fresh ? 3 : 8; float size = fresh ? .055f : .20f + .10f * Dice(k + 2); for (int l = 0; l < leaves; l++) { float a = l * 2.4f + k; var to = new Vector3(Cos(a), 0, Sin(a)) * size; m.Stalk(Leaf, new(x, y - .01f, z), new Vector3(x, y + size * (.75f + .5f * Dice(k + l + 3)), z) + to * .75f, size * .30f, new Vector3(.9f, 1, .8f) * (.7f + .6f * Dice(k + l + 9)), to * .25f + new Vector3(0, size * .25f, 0)); } }
                else if (Dice(k + 5) > .45f) fine.Stalk(Looks.Straw, new(x, y - .03f, z), new(x + .08f * (Dice(k + 6) - .5f), y + .06f + .10f * Dice(k + 7), z + .08f * (Dice(k + 8) - .5f)), .006f, new(1.1f, 1.05f, .95f));
            }
        }
    }

    /// <summary>A roof of reeds over a furnace of clay. Three walls keep the wind out. The front is open, and each of the two can see into the hut of the other from the corner of her eye.</summary>
    private static void Shelter(Maker m, Maker fine, int side)
    {
        // Written for Masa's. Suga's is the same one in a mirror: X goes away from the other hut.
        float g(float x, float z) => Low(side * HutX + x, HutZ + z); int seed = 1500 + side * 100; float o = side; Vector3 P(float x, float y, float z) => new(-o * x, y, z);
        var small = Matrix4x4.CreateScale(.5f); m.At = fine.At = small; Reed.Build(m, fine, m.Coarse ? 0 : 160); m.At = fine.At = Matrix4x4.Identity;
        foreach (int x in (int[])[-1, 0, 1]) foreach (int z in (int[])[-1, 1]) { if (x == 0 && z > 0) continue; float px = x * 2.4f, pz = z * 1.95f; m.Log(Post, new(px, g(px, pz) - .4f, pz), new(px * .99f, Eave + .02f, pz * .99f), .085f, .072f, new(.02f, 0, .02f), new Vector3(1.2f, 1.1f, 1) * (.8f + .4f * Dice(seed + x + z * 3)), .08f, 11); }
        foreach (int z in (int[])[-1, 1]) m.Log(Post, new(-2.8f, Eave + .04f, z * 1.93f), new(2.8f, Eave + .04f, z * 1.93f), .078f, .066f, default, new(1.05f, .95f, .85f), .07f, 10); foreach (int x in (int[])[-1, 1]) m.Log(Post, new(x * 2.38f, Eave + .12f, -2.4f), new(x * 2.38f, Eave + .12f, 2.4f), .07f, .06f, default, new(1, .9f, .8f), .07f, 10); foreach (float x in (float[])[-.8f, .8f]) m.Log(Post, new(x, Eave + .14f, -2.2f), new(x, Eave + .14f, 2.2f), .055f, .05f, default, new(.6f, .52f, .45f), .06f, 9);
        // Mats hang on the back and on the outer side.
        void Mats(Vector3 a, Vector3 b, Vector3 out_, float high, int k)
        {
            foreach (int f in (int[])[-1, 1]) m.Sheet(Shed.Salted, (u, v) => { var p = Vector3.Lerp(a, b, u); float low = g(p.X, p.Z) + .05f + .07f * Dice((int)(u * 28) + k); return p with { Y = float.Lerp(low, high, v) } + out_ * (f * .028f + .012f * Sin(u * 80) + .02f * Maker.Wave(u * 8, v * 2, (uint)(1048 + k))); }, 44, 6, out_ * f, (u, v) => new(u * Vector3.Distance(a, b) * 1.3f, v * high), (u, v) => new(new Vector3(.62f, .56f, .47f) * (.55f + .3f * Maker.Wave(u * 24, v, 1049) + .30f * v), 1));
            foreach (float h in (float[])[.6f, 1.25f, 1.9f]) foreach (int f in (int[])[-1, 1]) m.Bamboo(Looks.Cane, a with { Y = h } + out_ * f * .05f, b with { Y = h + .01f } + out_ * f * .05f, .013f, null, 7);
        }
        Mats(new(-2.45f, 0, -2.0f), new(2.45f, 0, -2.0f), -Vector3.UnitZ, Eave, 0); Mats(P(-2.42f, 0, -1.95f), P(-2.42f, 0, 1.05f), new(o, 0, 0), Eave, 40);
        Furnace(m, fine, g(0, .5f));
        foreach (int s in (int[])[-1, 1]) { float x = s * Beside, y = g(x, 0) + Step; for (int i = 0; i < 3; i++) m.Timber(Plank, new(x - .175f + i * .175f, y - .02f, -.53f), new(x - .175f + i * .175f, y - .02f, .57f), .17f, .04f, Vector3.UnitX, Vector3.One * (.8f + .4f * Dice(seed + i + s * 7 + 30)), .004f, default, .008f); foreach (float z in (float[])[-.38f, .42f]) m.Log(Post, new(x - .24f, y - .14f, z), new(x + .24f, y - .14f, z), .10f, .10f, default, new(.9f, .8f, .7f), .06f, 9); }
        // Wood for the night, salt that drips in a basket on a trough, and sacks.
        Things.Put(m, P(1.80f, g(-o * 1.8f, -1.35f) - .02f, -1.35f), side * .05f, q => Things.Firewood(q, .95f, .95f, .7f)); if (!m.Coarse) Things.Put(fine, P(-1.72f, g(o * 1.72f, .95f), .95f), .5f, q => Things.Firewood(q, .5f, .22f, .34f));
        var heap = P(Heap.X, g(-o * Heap.X, Heap.Z), Heap.Z); m.Turned(Looks.Jar, heap, [new(0, 0), new(.24f, 0), new(.28f, .10f), new(.27f, .20f), new(.25f, .20f), new(.24f, .16f)], null, 24); foreach (float d in (float[])[-.1f, .1f]) m.Timber(Plank, heap + new Vector3(-.34f, .215f, d), heap + new Vector3(.34f, .215f, d), .05f, .025f, Vector3.UnitZ); Things.Put(m, heap + new Vector3(0, .23f, 0), 0, q => Woven(q, .25f, .20f)); Heaped(m, heap + new Vector3(0, .37f, 0), .235f, .20f);
        Things.Put(m, P(-1.75f, g(o * 1.75f, -1.2f), -1.2f), 1.45f, q => Sack(q, 50)); if (side > 0) Things.Put(m, P(-1.78f, g(o * 1.78f, -1.2f) + .55f, -1.18f), 1.62f, q => Sack(q, 57));
        // Her straw hat, her other pair of sandals, the scoop. Masa keeps hers in order.
        Things.Put(fine, P(2.32f, 1.55f, -1.4f), o * PI / 2, Things.Hat); Things.Put(fine, P(1.0f, Rim + .16f, -.9f), .4f * side, Things.Ladle); foreach (int s in (int[])[-1, 1]) Things.Put(fine, P(2.05f + (side < 0 ? .06f * s : 0), g(-o * 2.05f, 1.55f) + .004f, 1.55f + s * .06f), PI / 2 + (side < 0 ? .35f * s : 0), q => Things.Sandal(q, .225f));
        // The rake against the front post, when nobody uses it.
        m.Tube(Looks.Rubbed, [P(-2.28f, g(o * 2.28f, 2.3f) + .06f, 2.35f), P(-2.30f, 2.05f, 2.02f)], _ => .015f, new(.8f, .7f, .6f), 8, null, 0, true); m.Timber(Plank, P(-2.62f, g(o * 2.6f, 2.35f) + .07f, 2.36f), P(-1.95f, g(o * 2.0f, 2.35f) + .07f, 2.36f), .07f, .035f, Vector3.UnitY); for (int i = 0; i < 9; i++) { float x = -2.60f + i * .078f; fine.Timber(Looks.Bamboo, P(x, g(-o * x, 2.35f) + .05f, 2.37f), P(x, g(-o * x, 2.35f) + .01f, 2.43f), .014f, .008f, Vector3.UnitX); }
    }
    /// <summary>A heap of salt: steep, with a rounded head, and grains around it.</summary>
    private static void Heaped(Maker m, Vector3 at, float r, float high) => m.Sheet(Salt, (u, v) => { float a = u * Tau, w = r * v * (1 + .05f * Sin(a * 3 + 1) * v); return at + new Vector3(Cos(a) * w, high * (Pow(1 - v, 1.1f) * .92f + .08f * (1 - v * v)) + .008f * Maker.Wave(Cos(a) * v * 6, Sin(a) * v * 6, 1050), Sin(a) * w); }, 30, 12, Vector3.UnitY, (u, v) => new Vector2(Cos(u * Tau), Sin(u * Tau)) * v * r, (u, v) => new(Vector3.One * (.86f + .16f * Maker.Wave(u * 20, v * 9, 1051)), 1));

    /// <summary>Clay that was burnt red and black around the opening, and an iron pan on it, white at the rim.</summary>
    private static void Furnace(Maker m, Maker fine, float low)
    {
        const float x = 1.10f, z0 = -1.08f, z1 = .98f; const float mouth = .34f, arch = .43f;
        Vector4 Burnt(Vector3 p) { float d = Vector2.Distance(new(p.X, p.Y), new(0, .22f)), soot = Exp(-Pow(Max(0, d - .30f) / .20f, 2)) * (p.Z > .5f ? 1 : 0), red = Exp(-Pow(Max(0, d - .5f) / .35f, 2)); return new(Vector3.Lerp(Vector3.Lerp(new(1, .97f, .92f), new(1.25f, .78f, .55f), .6f * red), new(.16f, .13f, .12f), .92f * soot) * (.85f + .3f * Maker.Wave(p.X * 3 + p.Z * 2, p.Y * 4, 1052)), 1); }
        // The front leans in a little, with the hole in it.
        m.Sheet(Baked, (u, v) => { float px = (u - .5f) * 2 * x, py = float.Lerp(low - .2f, Rim, v); return new(px, py, z1 - .10f * v + .02f * Maker.Wave(px * 3, py * 3, 1053)); }, 40, 22, Vector3.UnitZ, (u, v) => new(u * 2 * x, v), (u, v) => Burnt(new((u - .5f) * 2 * x, float.Lerp(low - .2f, Rim, v), 1)), null, (u, v) => { float px = (u - .5f) * 2 * x, py = float.Lerp(low - .2f, Rim, v); return Abs(px) < mouth && py < arch - .5f * px * px && py > low - .1f; });
        foreach (int s in (int[])[-1, 1]) { m.Sheet(Baked, (u, v) => new(s * (x - .07f * v + .02f * Maker.Wave(u * 6, v * 3, 1054)), float.Lerp(low - .2f, Rim, v), float.Lerp(z0, z1 - .10f * v, u)), 16, 8, new(s, 0, 0), (u, v) => new(u * 2, v), (u, v) => Burnt(new(s * x, v, 0))); m.Sheet(Looks.Sooty, (u, v) => new(s * mouth, float.Lerp(low - .1f, arch, v), float.Lerp(z1 - .03f, -.8f, u)), 8, 4, new(-s, 0, 0), (u, v) => new(u * 1.7f, v), (u, _) => new(Vector3.One * .35f, 1)); }
        m.Sheet(Baked, (u, v) => new((u - .5f) * 2 * x, float.Lerp(low - .2f, Rim, v), z0 + .06f * v), 10, 6, -Vector3.UnitZ, (u, v) => new(u * 2 * x, v)); m.Sheet(Looks.Sooty, (u, v) => new((u - .5f) * 2 * mouth, arch - .01f, float.Lerp(z1 - .05f, -.8f, v)), 6, 6, -Vector3.UnitY, (u, v) => new(u, v), (_, _) => new(Vector3.One * .3f, 1)); m.Sheet(Looks.Sooty, (u, v) => new((u - .5f) * 2 * mouth, float.Lerp(low - .1f, arch, v), -.8f), 4, 4, Vector3.UnitZ, (u, v) => new(u, v), (_, _) => new(Vector3.One * .3f, 1));
        m.Sheet(Looks.Ash, (u, v) => new((u - .5f) * .80f, low + .03f + .05f * Maker.Wave(u * 4, v * 6, 1055) + .05f * Sin(u * PI), float.Lerp(z1 + .22f, -.8f, v)), 12, 16, Vector3.UnitY, (u, v) => new(u * .7f, v * 1.8f), (_, v) => new(Vector3.One * (v < .2f ? 1.3f : .7f), 1));
        m.Sheet(Baked, (u, v) => new((u - .5f) * 2.08f, Rim - .012f, float.Lerp(z0 + .04f, z1 - .08f, v)), 8, 8, Vector3.UnitY, (u, v) => new(u * 2, v * 2), (_, _) => new(.55f, .48f, .44f, 1));
        // The pan: four sides that lean out, white from salt that has boiled over.
        float a = .93f, b = .82f, mid = Pan.Z; foreach (int face in (int[])[0, 1, 2, 3]) foreach (int f in (int[])[-1, 1]) { var out_ = face switch { 0 => Vector3.UnitX, 1 => -Vector3.UnitX, 2 => Vector3.UnitZ, _ => -Vector3.UnitZ }; float far = face < 2 ? a : b, wide = face < 2 ? b : a; var along = new Vector3(out_.Z, 0, out_.X); m.Sheet(Pot, (u, v) => new Vector3(0, Rim - .02f + .20f * v, mid) + out_ * (far + .06f * v + f * .007f) + along * (u * 2 - 1) * (wide + .06f * v), 24, 5, out_ * f, (u, v) => new(u * 2, v * .2f), (u, v) => new(Vector3.Lerp(new(.75f, .72f, .70f), new(5.5f, 5.5f, 5.6f), Math.Clamp((v - .60f + .45f * Maker.Wave(u * 13, face * 3 + v * 2, 1056)) * 2.4f, 0, 1)), 1)); }
        m.Box(Pot, new(1.96f, .03f, 1.74f), new Vector3(0, Rim, mid), null, .004f); foreach (int s in (int[])[-1, 1]) fine.Tube(Pot, [new(s * .99f, Rim + .12f, mid - .10f), new(s * 1.08f, Rim + .15f, mid - .08f), new(s * 1.08f, Rim + .15f, mid + .08f), new(s * .99f, Rim + .12f, mid + .10f)], _ => .012f, null, 7);
        // Wood that waits before the opening, and one that sticks out of it.
        for (int i = 0; i < 3; i++) m.Log(Post, new(-.16f + i * .15f, low + .08f + .04f * (i % 2), .10f), new(-.20f + i * .19f, low + .07f, 1.12f + .16f * Dice(i + 1700)), .036f, .030f, default, new Vector3(1.1f, 1, .9f) * (i == 1 ? .5f : 1), .1f, 8);
    }

    private static void Liquid(Maker m)
    {
        // Grey water in which white islands swim, thick at the edge.
        m.Sheet(Brine, (u, v) => new((u - .5f) * 1.92f, Rim + .115f, Pan.Z + (v - .5f) * 1.70f), 2, 2, Vector3.UnitY, (u, v) => new(u, v));
        m.Sheet(Salt, (u, v) => { float x = (u - .5f) * 1.94f, z = (v - .5f) * 1.72f, e = Max(Abs(x) / .97f, Abs(z) / .86f), w = Maker.Wave(x * 4.6f, z * 4.6f, 1057) + .55f * Maker.Wave(x * 13, z * 13, 1058) + 1.7f * Pow(e, 7) - .16f; return new(x, Rim + .113f + .026f * Math.Clamp(w, -.4f, 1), Pan.Z + z); }, 60, 54, Vector3.UnitY, (u, v) => new(u * 1.94f, v * 1.72f), (u, v) => new(.95f, .95f, .95f, 1));
    }
    /// <summary>The pan that is not needed any more: boards on it, and on the boards two cups upside down.</summary>
    private static void Lid(Maker m)
    {
        for (int i = 0; i < 7; i++) m.Timber(Plank, new(-1.12f, Rim + .205f, Pan.Z - .78f + i * .26f), new(1.12f, Rim + .205f, Pan.Z - .78f + i * .26f), .25f, .03f, Vector3.UnitZ, Vector3.One * (.9f + .4f * Dice(i + 1720)), .002f, default, .006f); foreach (int s in (int[])[-1, 1]) m.Turned(Looks.Bowl, new(s * .16f, Rim + .22f, .2f), [new(.040f, 0), new(.036f, .03f), new(.022f, .052f), new(.018f, .058f), new(0, .056f)], null, 20);
    }

    /// <summary>Sacks from the huts down to the water. One cannot see over them any more. At the water every layer ends half a sack earlier than the one below, so that none hangs in the air.</summary>
    private static void Wall(Maker m)
    {
        int k = 0; for (int row = 0; row < 3; row++) for (float z = Back - 2.6f + row * .31f; z < Front - .38f - row * .31f; z += .62f, k++)
        {
            float y = (z is > Back and < Front ? Top : Low(0, z)) + row * .53f + .02f; if (Dice(k + 1800) < .06f && row == 2) continue; int own = k; Things.Put(m, new(.10f * (Dice(k + 1810) - .5f), y, z), .14f * (Dice(k + 1820) - .5f), q => Sack(q, own));
        }
    }

    /// <summary>A basket as with a wide brush: three broad bands, and a thick rim.</summary>
    internal static void Woven(Maker m, float r, float high)
    {
        for (int band = 0; band < 3; band++) { float a = band / 3f, b = (band + 1) / 3f, wide = band % 2 * .012f; float R(float t) => r * (.72f + .28f * Sqrt(t)) + wide; m.Turned(Looks.Cane, new(0, high * a, 0), [new(R(a), 0), new(R(a) + .006f, high * .16f), new(R(b), high * .34f)], Vector3.One * (band % 2 == 0 ? .82f : 1.12f), 14); }
        m.Turned(Looks.Cane, default, [new(0, .02f), new(r * .74f, .02f), new(r * .95f, high)], new(.42f, .38f, .34f), 14); m.Tube(Looks.Cane, [.. Enumerable.Range(0, 15).Select(i => new Vector3(r * Cos(i * Tau / 14), high, r * Sin(i * Tau / 14)))], _ => .020f, new(1.2f, 1.1f, .95f), 5);
    }

    /// <summary>A sack of straw matting: full, a little sunk, tied in the middle and at both ends with rope as thick as a thumb.</summary>
    private static void Sack(Maker m, int own)
    {
        const float half = .45f, r = .285f; float tone = .74f + .34f * Dice(own + 1830), sunk = .92f + .08f * Dice(own + 1840); float[] ties = [-.30f, 0, .30f];
        float Thick(float x) { float tie = 0; foreach (float at in ties) tie = Max(tie, Exp(-Pow((x - at) / .045f, 2))); float end = Abs(x) / half; return r * (1 - .13f * tie) * (end > .78f ? 1 - .62f * Pow((end - .78f) / .22f, 1.4f) : 1); }
        Vector3 At(float x, float a, float more) { float thick = Thick(x) + more, y = Cos(a); return new(x, r * sunk + thick * sunk * (y < -.80f ? -.80f : y) + .012f * Sin(x * 9 + own), thick * 1.06f * Sin(a)); }
        float[] cuts = m.Coarse ? [-half, -.34f, .34f, half] : [-half, -.40f, -.345f, -.30f, -.255f, -.15f, -.045f, 0, .045f, .15f, .255f, .30f, .345f, .40f, half]; int n = cuts.Length - 1; float Cut(float u) { float t = Math.Clamp(u, 0, 1) * n; int i = Math.Min((int)t, n - 1); return float.Lerp(cuts[i], cuts[i + 1], t - i); }
        m.Sheet(Looks.Mat, (u, v) => At(Cut(u), v * Tau, 0), m.Coarse ? n * 3 : n, m.Coarse ? 24 : 12, Vector3.UnitY, (u, v) => new(Cut(u) * 1.4f, v * 1.2f), (u, v) => { float x = Cut(u), shade = 1; foreach (float at in ties) shade -= .30f * Exp(-Pow((Abs(x - at) - .045f) / .03f, 2)); return new(new Vector3(.96f, .87f, .70f) * tone * shade * (.80f + .24f * Cos(v * Tau)), 1); }, (u, v, normal) => { float x = Cut(u); var o = At(x, v * Tau, 0) - new Vector3(x * (Abs(x) > .36f ? .55f : 1), r * sunk, 0); return Vector3.Dot(normal, o) < 0 ? -normal : normal; });
        foreach (int s in (int[])[-1, 1]) m.Sheet(Looks.Straw, (u, v) => { var p = At(s * half, u * Tau, 0); var o = new Vector3(s * half, r * sunk, 0); return Vector3.Lerp(o + new Vector3(s * -.03f, 0, 0), p, v); }, m.Coarse ? 18 : 10, 1, new(s, 0, 0), (u, v) => new(v * .2f + u * 2, u), (_, v) => new(Vector3.One * tone * (.35f + .5f * v), 1));
        if (!m.Coarse) foreach (float at in ties) m.Tube(Looks.Rope, [.. Enumerable.Range(0, 11).Select(i => At(at, i * Tau / 10, .008f))], _ => .021f, new Vector3(1.05f, .95f, .78f) * tone, 5);
    }

    /// <summary>A bowl with a lid, a cloth under it, and chopsticks across. Afterwards the lid lies beside it.</summary>
    private static void Supper(Maker m, bool eaten)
    {
        m.Sheet(Looks.Linen, (u, v) => new((u - .5f) * .25f, .004f + .003f * Maker.Wave(u * 5, v * 5, 1059), (v - .5f) * .25f), 10, 10, Vector3.UnitY, (u, v) => new(u * .25f, v * .25f)); Things.Put(m, new(0, .006f, 0), 0, q => Things.Bowl(q, Looks.Red, .072f, .062f));
        void Lid_(Vector3 at, bool turned) { var p = turned ? (Vector2[])[new(0, .010f), new(.030f, .012f), new(.060f, .028f), new(.066f, .036f), new(.063f, .036f), new(.030f, .018f), new(0, .016f)] : [new(.068f, 0), new(.062f, .014f), new(.034f, .026f), new(.026f, .027f), new(.024f, .036f), new(.018f, .034f), new(0, .030f)]; m.Turned(Looks.Red, at, p, null, 28); }
        if (!eaten) Lid_(new(0, .068f, 0), false); else { Lid_(new(.13f, .002f, .05f), true); m.Sheet(Looks.Cake, (u, v) => new(Cos(u * Tau) * v * .040f, .020f + .004f * Maker.Wave(u * 9, v * 5, 1060), Sin(u * Tau) * v * .040f), 16, 4, Vector3.UnitY, (u, v) => new(u * .1f, v * .1f), (_, _) => new(.35f, .30f, .24f, 1)); }
        foreach (float d in (float[])[-.007f, .007f]) m.Tube(Looks.Smoked, [new(-.105f, .011f, .108f + d), new(.105f, .011f, .110f + d * 1.3f)], t => .0036f - .0014f * t, null, 6, null, 0, true);
    }
}
