using System.Numerics;
using Mantis.Game;
using Mantis.Rendering;
using MantisProject.Homes;
using MantisProject.Island;
using static System.MathF;
using static MantisProject.Homes.Things;

namespace MantisProject.Great;

/// <summary>
/// The hall below the orchard without fruit, where somebody dances every spring. It is open on all sides, its floor is worn bright in a ring, and under the dark roof lie beams on which something large can sit.
/// On the wall behind the altar hangs a board from which somebody has cut the name. X is east and Z is south, in metres from the middle of the floor. One comes from the north.
/// </summary>
internal static class Shrine
{
    private static float Dice(int k) => Maker.Dice(k, 870);
    private static float Smooth(float a, float b, float x) { x = Math.Clamp((x - a) / (b - a), 0, 1); return x * x * (3 - 2 * x); }
    private const float X0 = -1372, Z0 = 712, Land = 4.1f;
    /// <summary>How high the floor lies over the ground, half its length and depth, how high the beams lie, and the ring in which they dance.</summary>
    public const float Up = .44f, Long = 4.7f, Deep = 4.2f, Beam = 3.60f, Ring = 2.55f;
    /// <summary>The middle of the floor.</summary>
    public static Vector3 Middle => new(X0, Land + Up, Z0);
    public static Vector3 On(float x, float z, float up = 0) => Middle + new Vector3(x, up, z);
    /// <summary>Where the chest stands, and where one kneels beside it.</summary>
    public static Vector3 Chest => On(0, .15f);
    public static Vector3 Seat => On(-.10f, 1.32f);
    private static Vector3 P(float x, float z, float up = 0) => new(x, Ground.Height(X0 + x, Z0 + z) - Middle.Y + up, z);

    /// <summary>The ground on which it was built, dug level. The island asks for it.</summary>
    public static float Level(float x, float z, float land)
    {
        float dx = (x - X0) / 6.6f, dz = (z - Z0 + 1.2f) / 7.2f, far = Sqrt(dx * dx + dz * dz); return far >= 2 ? land : Land + (land - Land) * Smooth(1, 2, far);
    }
    /// <summary>Nothing tall grows here: round the hall, on the ground before it, and on the way from the orchard.</summary>
    public static bool Tended(Vector3 p) { float x = p.X - X0, z = p.Z - Z0; if (x * x + z * z > 900) return false; return Abs(x) < 7.4f && Abs(z) < 7 || x * x + (z + 11) * (z + 11) < 9.6f * 9.6f || Abs(x) < 1.6f && z is < 0 and > -27; }

    private static readonly Look Worn = new("hinoki", new Wear(.14f, .55f) { Uneven = .7f, Tint = new(.50f, .40f, .32f, 1) }), Post = new("smoked", new Wear(.30f, .60f, .04f) { Uneven = .9f, Tint = new(2.3f, 1.95f, 1.65f, 1) }), Dark = new("smoked", new Wear(.25f, .3f) { Tint = new(1.25f, 1.15f, 1.05f, 1) }),
        Flaked = new("lacquer", new Wear(.75f, .75f) { Uneven = 1, Tint = new(.42f, .062f, .035f, 1) }), Raw = new("hinoki", new Wear(.05f, .1f) { Uneven = .4f, Tint = new(1.02f, .92f, .78f, 1) }), Straw = new("straw", new Wear(.35f, 0) { Uneven = .7f, Both = true, Tint = new(.80f, .72f, .56f, .8f) }), Petal = new("washi", new Wear(.05f, 0) { Uneven = .3f, Both = true, Tint = new(1.25f, .98f, 1.02f, .3f), Thin = new(.30f, .20f, .22f) });

    private static readonly ThatchRoof Roof = new() { Long = 6.7f, Deep = 6.2f, Eave = 3.72f, Ridge = 8.1f, Gable = 6.6f, Top = 2.6f, Thick = .55f };
    private static readonly House Built = new("shrine", (m, fine, _) => { Frame(m, fine); Floor(m); Roof.Build(m, fine, 5200); Altar(m, fine); Around(m, fine); }, 10) { Plain = 45 };

    private static readonly float[] Posts = [-Long + .2f, -1.55f, 1.55f, Long - .2f], Rows = [-Deep + .2f, -1.35f, 1.35f, Deep - .2f];

    private static void Frame(Maker m, Maker fine)
    {
        foreach (float x in Posts) foreach (float z in Rows)
        {
            if (Abs(x) < 2 && Abs(z) < 2) continue; int k = (int)(x * 10 + z * 33); m.Stone(Looks.Field, P(x, z, .04f), new Vector3(.62f, .30f, .58f) * (.92f + .2f * Dice(k)), k, .7f, new(.62f, .60f, .56f)); m.Log(Post, new(x, -Up + .12f, z), new(x, Beam + .1f, z), .150f, .142f, default, new(.9f + .25f * Dice(k + 9)), .012f, 10);
            // It was painted once, three hundred years ago. Where no hand reaches there is some of it left.
            m.Log(Flaked, new(x, 2.45f, z), new(x, Beam - .10f, z), .1485f, .1455f, default, new(.55f + .3f * Dice(k + 19)), .012f, 10);
        }
        void Plate(Vector3 a, Vector3 b, float high, float wide) => m.Timber(Dark, a, b, high, wide, Vector3.UnitY, new(1.25f, 1.1f, 1), .006f);
        foreach (float z in (float[])[Rows[0], Rows[3]]) { Plate(new(-Long - .35f, Beam + .06f, z), new(Long + .35f, Beam + .06f, z), .30f, .20f); Plate(new(-Long + .1f, 2.92f, z), new(Long - .1f, 2.92f, z), .17f, .10f); }
        foreach (float x in (float[])[Posts[0], Posts[3]]) { Plate(new(x, Beam + .07f, -Deep - .3f), new(x, Beam + .07f, Deep + .3f), .30f, .20f); Plate(new(x, 2.92f, -Deep + .1f), new(x, 2.92f, Deep - .1f), .17f, .10f); }
        // Two whole trunks lie across the room, crooked as they grew, and their upper side is polished: something sits there.
        foreach (int s in (int[])[-1, 1]) m.Log(Dark, new(-Long - .2f, Beam + .22f, s * 1.35f), new(Long + .2f, Beam + .24f, s * 1.35f), .225f, .185f, new(0, .30f, s * .10f), new(1.35f, 1.15f, 1), .05f, 12);
        foreach (int s in (int[])[-1, 1]) m.Log(Dark, new(s * 1.55f, Beam + .60f, -Deep), new(s * 1.55f, Beam + .60f, Deep), .15f, .13f, new(0, .16f, 0), new(1.2f, 1.05f, .95f), .05f, 9);
        foreach (int s in (int[])[-1, 1]) m.Log(Dark, new(s * 1.55f, Beam + .7f, 0), new(s * 1.1f, 7.2f, 0), .10f, .09f, default, null, .04f, 8); m.Log(Dark, new(-2.7f, 7.15f, 0), new(2.7f, 7.15f, 0), .13f, .12f, default, null, .03f, 8);
        for (int i = 0; i < 19; i++) { float x = -Long - .6f + i * (2 * Long + 1.2f) / 18; if (Abs(x) > 3.4f) continue; foreach (int s in (int[])[-1, 1]) m.Log(Dark, new(x, Roof.Under(x, s * 5.6f) - .06f, s * 5.6f), new(x * .92f, 7.22f, s * .1f), .055f, .045f, default, new(.8f + .4f * Dice(i + 40)), .06f, 6); }
        // A rope as thick as a leg over the way in, and white paper in it that somebody still renews.
        Rope(m, new(-1.62f, 2.74f, Rows[0] - .20f), new(1.62f, 2.74f, Rows[0] - .20f), .30f, .105f); for (int i = 0; i < 4; i++) Put(fine, new(-1.05f + i * .70f, 2.42f - .10f * Sin((i + .5f) / 4 * PI), Rows[0] - .26f), PI, q => Strip(q, .46f), 0, .04f * (i - 1.5f));
        for (int i = 0; i < 3; i++) { var at = new Vector3(-.70f + i * .70f, 2.43f - .11f * Sin((i + 1) / 4f * PI), Rows[0] - .20f); for (int k = 0; k < 34; k++) { float a = Dice(k + i * 150 + 300) * Tau, r = .055f * Sqrt(Dice(k + i * 150 + 800)); var o = new Vector3(Cos(a) * r, 0, Sin(a) * r); fine.Stalk(Straw, at + o * .7f, at + o * 1.9f - new Vector3(0, .38f + .08f * Dice(k + 1300), 0), .0085f, new Vector3(.95f, .84f, .62f) * (.7f + .5f * Dice(k + 1500))); } }
        // A rail on three sides, low enough to sit on.
        void Rail(Vector3 a, Vector3 b) { m.Timber(Post, a + new Vector3(0, .74f, 0), b + new Vector3(0, .74f, 0), .085f, .105f, Vector3.UnitY, null, .003f); m.Timber(Post, a + new Vector3(0, .40f, 0), b + new Vector3(0, .40f, 0), .07f, .045f, Vector3.UnitY, null, .003f); int n = (int)(Vector3.Distance(a, b) / .72f); for (int i = 1; i < n; i++) { var p = Vector3.Lerp(a, b, i / (float)n); m.Timber(Post, p, p + new Vector3(0, .70f, 0), .055f, .055f); } }
        for (int i = 0; i < 3; i++) { Rail(new(Posts[0], 0, Rows[i] + .15f), new(Posts[0], 0, Rows[i + 1] - .15f)); Rail(new(Posts[3], 0, Rows[i] + .15f), new(Posts[3], 0, Rows[i + 1] - .15f)); if (i != 1) { Rail(new(Posts[i] + .15f, 0, Rows[0]), new(Posts[i + 1] - .15f, 0, Rows[0])); Rail(new(Posts[i] + .15f, 0, Rows[3]), new(Posts[i + 1] - .15f, 0, Rows[3])); } }
        // Three steps, each one beam.
        for (int i = 0; i < 2; i++) m.Timber(Post, new(-1.45f, -.14f - .15f * i, -Deep - .26f - .30f * i), new(1.45f, -.14f - .15f * i, -Deep - .26f - .30f * i), .34f, .15f, Vector3.UnitZ, new(1.15f), .006f);
    }
    private static void Rope(Maker m, Vector3 a, Vector3 b, float sag, float thick)
    {
        // Three strands that run round each other, thick in the middle.
        for (int s = 0; s < 3; s++) { int n = 48; var way = new Vector3[n + 1]; for (int i = 0; i <= n; i++) { float t = i / (float)n, r = thick * (.55f + .45f * Sin(t * PI)), turn = s * Tau / 3 + t * 16; way[i] = Vector3.Lerp(a, b, t) - new Vector3(0, sag * Sin(t * PI), 0) + new Vector3(0, Cos(turn), Sin(turn)) * r * .52f; } m.Tube(Straw, way, t => thick * (.55f + .45f * Sin(t * PI)) * .60f, new Vector3(.95f, .86f, .66f), 7); }
        for (int i = 0; i < 50; i++) { float t = Dice(i + 1700), q = Dice(i + 1980) * Tau, r = thick * (.55f + .45f * Sin(t * PI)); var o = new Vector3(0, Cos(q), Sin(q)); var p = Vector3.Lerp(a, b, t) - new Vector3(0, sag * Sin(t * PI), 0) + o * r * .95f; m.Stalk(Straw, p, p + o * .03f + new Vector3(.10f * (Dice(i + 2300) - .2f), -.02f, 0), .0065f, new(1, .9f, .68f)); }
    }

    /// <summary>How much feet have polished a place: a ring, and the way in.</summary>
    private static float Trodden(float x, float z) { float r = Sqrt(x * x + z * z), ring = Exp(-Pow((r - Ring) / .52f, 2)), way = z < -Ring ? Exp(-Pow(x / .8f, 2)) : 0; return Min(1, Max(ring, .8f * way) * (.82f + .30f * Maker.Wave(x * 1.7f, z * 1.7f, 873))); }
    private static void Floor(Maker m)
    {
        // Broad boards of one tree. Between them runs a dark joint, and in the ring they are hollow.
        const int rows = 26; const float wide = 2 * Deep / rows;
        for (int k = 0; k < rows; k++)
        {
            float z0 = -Deep + k * wide, cut = -1.6f + 3.2f * Dice(k + 50); foreach (var (a, b, part) in ((float, float, int)[])[(-Long, cut, 0), (cut, Long, 1)])
            {
                int seed = k * 2 + part; float tone = .74f + .40f * Dice(seed + 90), lift = .004f * (Dice(seed + 150) - .5f), shift = Dice(seed + 210) * 6, l = b - a;
                m.Sheet(Worn, (u, v) => { float x = a + .002f + u * (l - .004f), z = z0 + .0022f + v * (wide - .0044f), edge = Min(Min(v, 1 - v) * wide, Min(u, 1 - u) * l); return new(x, lift - .011f * Trodden(x, z) - .012f * Exp(-edge / .02f) + .0016f * Maker.Wave(x * 1.3f + seed, z * 9, 874), z); }, Math.Max(3, (int)(l / .55f)), 3, Vector3.UnitY, (u, v) => new(u * l + shift, v * wide + shift), (u, v) => { float x = a + u * l, z = z0 + v * wide, t = Trodden(x, z), side = Smooth(3.6f, 4.6f, Max(Abs(x), Abs(z) + .4f)); return new(Vector3.Lerp(new Vector3(.36f, .32f, .30f), new Vector3(1.35f, 1.22f, 1.05f), t) * tone * (1 - .35f * side), 1); });
            }
        }
        m.Flat(Looks.Dark, new(-Long, -.03f, -Deep), new(2 * Long, 0, 0), new(0, 0, 2 * Deep), Vector3.UnitY);
        foreach (int s in (int[])[-1, 1]) { m.Timber(Dark, new(-Long, -.11f, s * Deep), new(Long, -.11f, s * Deep), .19f, .10f, Vector3.UnitY, new(1.5f), .004f); m.Timber(Dark, new(s * Long, -.11f, -Deep), new(s * Long, -.11f, Deep), .19f, .10f, Vector3.UnitY, new(1.5f), .004f); }
    }

    private static void Altar(Maker m, Maker fine)
    {
        // The wall behind the altar is the only one. In its middle the board: broad, black, with a frame, and where the name stood somebody has gone over it with a hoe.
        float z = Deep - .34f; for (int i = 0; i < 11; i++) m.Timber(Dark, new(-1.42f + i * .284f, .05f, z + .06f), new(-1.42f + i * .284f, 2.86f, z + .06f), .272f, .030f, Vector3.UnitX, new Vector3(1.5f, 1.35f, 1.2f) * (.8f + .4f * Dice(i + 400)), .004f);
        Put(m, new(0, 2.20f, z - .06f), PI, q =>
        {
            q.Box(Post, new(1.55f, .62f, .055f), Vector3.Zero, new(.42f, .36f, .32f), .01f); foreach (int s in (int[])[-1, 1]) { q.Timber(Flaked, new(-.84f, s * .335f, .02f), new(.84f, s * .335f, .02f), .085f, .075f, Vector3.UnitY, null, .004f); q.Timber(Flaked, new(s * .80f, -.36f, .02f), new(s * .80f, .36f, .02f), .085f, .075f, Vector3.UnitX, null, .004f); }
            Brushed.Write(q, "明", new(.10f, .23f, .0295f), new(.46f, 0, 0), new(0, -.46f, 0), .10f, Looks.Leaf); Brushed.Write(q, "神", new(-.58f, .23f, .0295f), new(.46f, 0, 0), new(0, -.46f, 0), .10f, Looks.Leaf);
            for (int i = 0; i < 34; i++) { float x = -.58f + 1.10f * Dice(i + 420), y = .20f - .42f * Dice(i + 460), a = -.7f + .5f * (Dice(i + 500) - .5f), l = .10f + .16f * Dice(i + 540); var d = new Vector3(Cos(a), Sin(a), 0) * l; q.Timber(Raw, new Vector3(x, y, .0285f) - d / 2, new Vector3(x, y, .0285f) + d / 2, .022f + .016f * Dice(i + 580), .008f, new Vector3(-d.Y, d.X, 0), new Vector3(.62f, .50f, .38f) * (.7f + .5f * Dice(i + 620)), .002f); }
        }, .12f);
        // The table for what is brought. A tray, two jars for wine, a mirror gone blind, and nine baskets one in the other: the tenth is what this is about.
        m.Box(Post, new(2.3f, .06f, .62f), new Vector3(0, .84f, z - .46f), new(1.2f), .008f); foreach (int x in (int[])[-1, 1]) foreach (int k in (int[])[-1, 1]) m.Timber(Post, new(x * 1.02f, 0, z - .46f + k * .23f), new(x * 1.02f, .82f, z - .46f + k * .23f), .07f, .07f); m.Timber(Post, new(-1.02f, .30f, z - .46f), new(1.02f, .30f, z - .46f), .06f, .04f, Vector3.UnitY);
        foreach (int s in (int[])[-1, 1]) Put(fine, new(s * .62f, .87f, z - .44f), s, q => q.Turned(Looks.Bowl, default, [new(0, 0), new(.045f, 0), new(.075f, .05f), new(.082f, .10f), new(.060f, .15f), new(.022f, .185f), new(.020f, .24f), new(.034f, .262f), new(.030f, .262f), new(.016f, .24f)], new(1.5f, 1.5f, 1.45f), 26));
        fine.Turned(Looks.Dented, new(0, 1.12f, z - .40f), [new(0, .012f), new(.150f, .010f), new(.172f, .016f), new(.178f, 0), new(.17f, -.012f), new(0, -.014f)], new(1.5f), 40, Quaternion.CreateFromAxisAngle(Vector3.UnitX, -PI / 2 + .12f)); foreach (int s in (int[])[-1, 1]) fine.Timber(Looks.Black, new(s * .12f, .87f, z - .32f), new(s * .15f, 1.10f, z - .37f), .02f, .02f);
        for (int i = 0; i < 9; i++) { var at = new Vector3(-2.75f + .02f * Dice(i), .012f + i * .062f, Deep - .85f + .02f * Dice(i + 5)); if (i == 8) Put(fine, at, i * .7f, q => Basket(q, .27f, .22f), -.03f); else { m.Tube(Looks.Straw, [.. Enumerable.Range(0, 17).Select(k => { float a = k * Tau / 16; return at + new Vector3(Cos(a) * .262f, .20f + .006f * Sin(a * 3 + i), Sin(a) * .262f); })], _ => .017f, new Vector3(.95f, .80f, .56f) * (.75f + .4f * Dice(i + 9)), 5); m.Tube(Looks.Straw, [at, at + new Vector3(0, .19f, 0)], t => .20f + .05f * t, new Vector3(.62f, .50f, .34f), 14); } }
        for (int i = 0; i < 5; i++) Put(fine, new(2.35f + i * .30f, .01f, Deep - .72f + .05f * (i % 2)), i, q => Jar(q, .42f + .08f * (i % 3)));
    }

    private static void Around(Maker m, Maker fine)
    {
        // Stones from the road, sunk in, and one lantern of stone that nobody lights.
        for (int i = 0; i < 14; i++) m.Slab(Looks.Field, P(.12f * Sin(i * 2.1f), -Deep - 1.15f - i * .78f, .015f), new Vector3(.78f, .14f, .56f) * (.85f + .3f * Dice(i + 700)), .3f * (Dice(i + 720) - .5f), new(.60f, .59f, .55f));
        // What the wind has carried in lies in the corners. In the ring lies nothing.
        for (int i = 0; i < 760; i++)
        {
            float x = (2 * Dice(i + 5000) - 1) * (Long - .1f), z = (2 * Dice(i + 8000) - 1) * (Deep - .1f), r = Sqrt(x * x + z * z), much = .16f + 1.3f * Smooth(3.0f, 4.7f, Max(Abs(x), Abs(z) + .4f)) + .55f * Smooth(1.5f, .4f, r); much *= .5f + Maker.Wave(x * 1.1f, z * 1.1f, 875) + .5f * Maker.Wave(x * 3.1f, z * 3.1f, 876); if (Dice(i + 11000) > much) continue; Blossom(fine, new(x, .004f, z), i);
        }
        for (int i = 0; i < 760; i++) { float a = Dice(i + 14000) * Tau, r = 5.3f + 3.6f * Dice(i + 17000), x = Cos(a) * r * 1.06f, z = Sin(a) * r; if (Abs(x) < Long + .1f && Abs(z) < Deep + .1f) continue; Blossom(fine, P(x, z, .015f), i + 20000); }
    }
    /// <summary>A petal, notched and a little cupped.</summary>
    private static void Blossom(Maker m, Vector3 at, int seed, float large = 1.8f)
    {
        float a = Dice(seed + 31000) * Tau, s = (.0125f + .0060f * Dice(seed + 34000)) * large, lift = .3f + .6f * Dice(seed + 37000); var x = new Vector3(Cos(a), 0, Sin(a)) * s; var y = new Vector3(-Sin(a), 0, Cos(a)) * s; var tone = new Vector4(Vector3.Lerp(new(1, .78f, .82f), new(1, .96f, .96f), Dice(seed + 40000)), 1);
        m.Quad(Petal, at, at + x + y * .9f + new Vector3(0, s * lift, 0), at + y * 1.7f + new Vector3(0, s * .3f, 0), at - x + y * .9f + new Vector3(0, s * lift, 0), Vector3.UnitY, tone, default, new(.01f, 0), new(.01f, .01f), new(0, .01f));
    }

    /// <summary>One petal by itself, for whoever lets some fly.</summary>
    public static Mesh Leaf => field ??= Single(); private static Mesh Single() { var m = new Maker(); Blossom(m, default, 3, 1); return m.Done()[0]; }

    // ---------------------------------------------------------------- the chest

    /// <summary>Half the length, the depth and the height of the chest, inside.</summary>
    public const float Wide = .62f, Broad = .40f, High = .60f;
    /// <summary>New wood, still white, pegged and not nailed: one makes a new one every year. In front, at the height of a nose, two boards do not quite meet.</summary>
    private static readonly House Box = new("shrine-chest", (m, _, _) =>
    {
        for (int i = 0; i < 4; i++) { float y = .075f + i * .148f; foreach (int s in (int[])[-1, 1]) { m.Timber(Raw, new(-Wide - .03f, y, s * (Broad + .014f)), new(Wide + .03f, y, s * (Broad + .014f)), .145f, .026f, Vector3.UnitY, null, .0012f); m.Timber(Raw, new(s * (Wide + .014f), y, -Broad), new(s * (Wide + .014f), y, Broad), .145f, .026f, Vector3.UnitY, null, .0012f); } }
        m.Box(Raw, new(2 * Wide, .02f, 2 * Broad), new Vector3(0, .012f, 0)); foreach (int x in (int[])[-1, 1]) foreach (int z in (int[])[-1, 1]) { m.Timber(Raw, new(x * (Wide + .035f), -.0f, z * (Broad + .035f)), new(x * (Wide + .035f), .61f, z * (Broad + .035f)), .055f, .055f, null, new(.92f), .001f); for (int i = 0; i < 4; i++) m.Turned(Looks.Bamboo, new(x * (Wide + .035f), .075f + i * .148f, z * (Broad + .063f)), [new(0, .004f), new(.007f, .003f), new(.008f, 0)], new(.8f, .66f, .5f), 8, Quaternion.CreateFromAxisAngle(Vector3.UnitX, z * PI / 2)); }
        for (int i = 0; i < 130; i++) { float x = (2 * Dice(i + 900) - 1) * (Wide - .1f), z = (2 * Dice(i + 1030) - 1) * (Broad - .06f), a = Dice(i + 1160) * Tau, l = .10f + .14f * Dice(i + 1290); m.Stalk(Straw, new(x, .03f + .05f * Dice(i), z), new(Math.Clamp(x + Cos(a) * l, -Wide + .02f, Wide - .02f), .04f + .07f * Dice(i + 7), Math.Clamp(z + Sin(a) * l, -Broad + .02f, Broad - .02f)), .004f, new(.95f, .85f, .62f)); }
    }, 1);
    /// <summary>It lies on top, with a rope to carry it.</summary>
    private static readonly House Lid = new("shrine-lid", (m, _, _) =>
    {
        for (int i = 0; i < 4; i++) m.Timber(Raw, new(-Wide - .075f, 0, -.345f + i * .230f), new(Wide + .075f, 0, -.345f + i * .230f), .228f, .026f, Vector3.UnitZ, null, .0012f); foreach (int s in (int[])[-1, 1]) m.Timber(Raw, new(s * .42f, .026f, -Broad - .04f), new(s * .42f, .026f, Broad + .04f), .06f, .028f, Vector3.UnitX, new(.9f), .001f);
    }, 1);

    /// <summary>What the farmers have pasted on it: who is wanted, for how long, and what they pay. One reads it from the steps.</summary>
    private static readonly House Asks = new("shrine-asks", (m, _, _) =>
    {
        float Up(float x, float z) => .0150f + .011f * Pow(Abs(x) / .15f, 5) * (.5f + .5f * Sin(z * 21 + x * 9)) + .0014f * Sin(z * 34) * Sin(x * 27 + 1); m.Sheet(Looks.Paper, (u, v) => { float x = .30f * (u - .5f), z = .42f * (v - .5f); return new(x, Up(x, z), z); }, 18, 22, Vector3.UnitY, (u, v) => new(u * .8f, v), (u, v) => new(new Vector3(.93f, .87f, .74f) * (1 - .16f * Pow(Abs(2 * v - 1), 6) - .10f * Dice((int)(u * 9) + 40 * (int)(v * 12) + 4100)), 1));
        Brushed.Write(m, "番一人", new(.092f, .0172f, .145f), new(-.066f, 0, 0), new(0, 0, -.066f), .12f); for (int i = 0; i < 3; i++) Brushed.Scrawl(m, new(.022f - i * .045f, .0172f, .168f), new(-.036f, 0, 0), new(0, 0, -.036f), 610 + i * 17, 8 - i * 2);
    }, 1);
    private static readonly Look Shell = new("stem", default) { Plain = new(new(.105f, .030f, .012f, 1), 0, .30f) }, Husk = new("stem", default) { Plain = new(new(.36f, .24f, .13f, 1), 0, .85f) }, Ripe = new("stem", default) { Plain = new(new(.62f, .43f, .13f, 1), 0, .48f) };
    /// <summary>Thirty chestnuts in three rows. Somebody has counted them.</summary>
    private static readonly House Nuts = new("shrine-nuts", (m, _, _) =>
    {
        for (int i = 0; i < 30; i++) { var at = new Vector3(-.40f + i % 10 * .088f + .010f * (Dice(i + 60) - .5f), .092f, -.12f + i / 10 * .11f + .012f * (Dice(i + 95) - .5f)); var turn = Quaternion.CreateFromAxisAngle(Vector3.UnitY, Dice(i + 130) * Tau) * Quaternion.CreateFromAxisAngle(Vector3.UnitX, .9f); m.Turned(Shell, at, [new(0, -.013f), new(.013f, -.012f), new(.0195f, -.003f), new(.0175f, .008f), new(.009f, .0165f), new(.002f, .022f), new(0, .023f)], null, 12, turn); m.Turned(Husk, at, [new(0, -.0138f), new(.0125f, -.0126f), new(.0155f, -.0095f)], null, 12, turn); }
    }, 1);
    /// <summary>A pear on a large leaf.</summary>
    private static readonly House Fruit = new("shrine-pear", (m, _, _) =>
    {
        m.Sheet(Looks.Leafy, (u, v) => { float l = 2 * v - 1, w = .085f * Pow(Max(0, 1 - l * l), .7f), x = (2 * u - 1) * w; return new(x, .088f + .9f * x * x / .085f + .035f * l * l, .15f * l); }, 10, 16, Vector3.UnitY, (u, v) => new(u, v), (u, v) => new(new Vector3(.8f, 1.25f, .5f) * (Abs(u - .5f) < .04f ? 1.3f : 1), 1));
        m.Turned(Ripe, new(.004f, .126f, 0), [new(0, -.041f), new(.016f, -.042f), new(.033f, -.033f), new(.041f, -.014f), new(.040f, .004f), new(.031f, .023f), new(.019f, .042f), new(.010f, .050f), new(0, .049f)], null, 20, Quaternion.CreateFromAxisAngle(Vector3.UnitX, 1.25f) * Quaternion.CreateFromAxisAngle(Vector3.UnitY, .5f)); m.Tube(Looks.Cane, [new(.02f, .14f, .045f), new(.024f, .148f, .066f), new(.018f, .162f, .082f)], _ => .0022f, null, 6);
    }, 1);

    private static readonly House Lamps = new("shrine-lamp", (m, _, _) => Lamp(m), .6f);
    private static Vector3 Lit => On(-1.30f, .30f);

    // It is made beside the game while one is still on the way, so that nobody who walks there has to stand still.
    private static bool _asked;
    /// <param name="open">How far the lid stands open, from 0 to 1. At 2 it lies on the floor beside the chest, and below 0 there is no chest.</param>
    /// <param name="lamp">How bright the lamp burns.</param>
    public static void Draw(Canvas canvas, float open, float lamp, string holds = "")
    {
        if (!_asked && Vector3.Distance(canvas.Eye, Middle) < 420) { _asked = true; if (!OperatingSystem.IsBrowser()) Backstage.Run(() => { while (Built.Ahead() || Lamps.Ahead() || Asks.Ahead() || Nuts.Ahead() || Fruit.Ahead()) { } }); }
        if (!canvas.Sees(Middle, 11, 320)) return; Built.Draw(canvas, Matrix4x4.CreateTranslation(Middle)); if (Vector3.Distance(canvas.Eye, Middle) > 60) return;
        if (open >= 0) { var at = Matrix4x4.CreateRotationY(.06f) * Matrix4x4.CreateTranslation(Chest); Box.Draw(canvas, at); if (holds == "nuts") Nuts.Draw(canvas, at); if (holds == "pear") Fruit.Draw(canvas, at); var top = open > 1 ? Matrix4x4.CreateRotationY(.34f) * Matrix4x4.CreateTranslation(1.62f, .022f, .20f) * at : Matrix4x4.CreateTranslation(0, 0, Broad + .04f) * Matrix4x4.CreateRotationX(-1.75f * open) * Matrix4x4.CreateTranslation(0, High + .018f, -Broad - .04f) * at; Lid.Draw(canvas, top, moves: open is > 0 and < 1); if (holds == "asks") Asks.Draw(canvas, top, moves: open is > 0 and < 1); }
        if (lamp > 0) Light(canvas, Lit, lamp);
    }
    /// <summary>One of its small lamps, wherever somebody has put it down.</summary>
    public static void Light(Canvas canvas, Vector3 at, float lamp)
    {
        float t = canvas.Time, flicker = 1 + .05f * Sin(t * 9.1f) + .03f * Sin(t * 23.7f), open = Math.Clamp(Pow(2, .5f * (6 - (canvas.Scene.HdrExposure ?? 0))), .5f, 1); Lamps.Draw(canvas, Matrix4x4.CreateRotationY(.4f) * Matrix4x4.CreateTranslation(at), RenderPass.Color, light: Homestead.Glow(canvas) * lamp * flicker);
        canvas.Lights.Add(LocalLight.Point(at + new Vector3(0, .40f, 0), new Vector3(1, .56f, .24f) * (.30f * lamp * flicker * open), 12, true) with { Scatter = .12f, Falloff = 1.2f });
    }

    public static void Solids(Plan plan)
    {
        var none = new Vector4(1, 1, 1, 0); plan.Box(On(0, 0, -Up - .1f), new(2 * Long, Up + .1f, 2 * Deep), 0, none); plan.Box(On(0, -Deep - .4f, -Up - .1f), new(2.9f, .32f, .7f), 0, none);
        foreach (float x in Posts) foreach (float z in Rows) if (Abs(x) > 2 || Abs(z) > 2) plan.Post(On(x, z, -Up), .17f, Beam + Up);
        foreach (int s in (int[])[-1, 1]) { plan.Box(On(s * (Long - .2f), 0), new(.14f, .8f, 2 * Deep - .4f), 0, none); plan.Box(On(s * 3.0f, -Deep + .2f), new(2.8f, .8f, .14f), 0, none); }
        plan.Box(On(0, Deep - .55f), new(2 * Long - .4f, 1.1f, .9f), 0, none);
    }
}
