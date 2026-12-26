using System.Numerics;
using Mantis.Core;
using Mantis.Rendering;
using MantisProject.Homes;
using MantisProject.Island;
using static System.MathF;

namespace MantisProject.Coast;

/// <summary>
/// The drowned temple: a round basin in the land, a straight stair of sixty steps down from the road, and a hall on its bottom. It was sunk on purpose. While the basin is full one sees only the
/// top of a gate and the upper half of a roof. Its numbers: Y from the bottom of the basin up, Z from the middle of the hall to the stair and the road (east), X to the right of whoever comes down (north).
/// </summary>
internal static class Sunken
{
    public static readonly Vector3 Middle = new(-582, -7.6f, 722);
    public const float Brim = 15, Full = 7, Low = .10f, Terrace = 1.2f, Floor = 1.5f, StairTop = 37.4f, StairFoot = 11.9f, Bottom = 22.5f; public const int Steps = 60;
    public static Vector3 On(float x, float y, float z) => new(Middle.X + z, Middle.Y + y, Middle.Z - x);
    /// <summary>The numbers of the basin for a point of the island.</summary>
    public static Vector3 In(Vector3 p) => new(Middle.Z - p.Z, p.Y - Middle.Y, p.X - Middle.X);
    public static Matrix4x4 Place(Vector3 at, float turn = 0) => Matrix4x4.CreateRotationY(turn) * Matrix4x4.CreateTranslation(at) * All;
    public static readonly Matrix4x4 All = Matrix4x4.CreateRotationY(PI / 2) * Matrix4x4.CreateTranslation(Middle);
    private static float Dice(int k) => Maker.Dice(k, 1270);
    private static float Soft(float x) => Easing.Smooth(Math.Clamp(x, 0, 1));

    // ---------------------------------------------------------------- the land

    private static float Wild(float x, float z) { float a = Atan2(z, x); return 1.5f * Maker.Wave(Cos(a) * 2.4f, Sin(a) * 2.4f, 1271) + .6f * Maker.Wave(Cos(a) * 9, Sin(a) * 9, 1272); }
    private static float Stair(float z) => Math.Clamp((z - StairFoot) / (StairTop - StairFoot), 0, 1) * Brim;
    public static float Dig(float x, float z, float land)
    {
        float lz = x - Middle.X, lx = Middle.Z - z, far = Sqrt(lx * lx + lz * lz), front = Sqrt((lz - 44) * (lz - 44) + lx * lx); if (far > 70 && front > 40) return land;
        float y = float.Lerp(Brim, land - Middle.Y, Math.Min(Soft((far - 41) / 24), Soft((front - 13) / 24)));
        if (far < 41)
        {
            // From the flat bottom a bank rises to the edge of the water, and above it stands a wall of rock.
            float r = far - Wild(lx, lz) * Soft((far - 21) / 5), bank = Bottom + .5f, wall = 30.2f; float dug = r < bank ? 0 : r < wall ? 7.5f * Pow((r - bank) / (wall - bank), 1.15f) : 7.5f + 8.2f * Soft((r - wall) / 5.6f); if (r < bank) dug = -.24f * Soft((Maker.Wave(lx * .13f, lz * .13f, 1273) - .22f) * 4) * Soft((far - 11) / 3) * Soft((21 - far) / 3); y = Min(y, dug);
        }
        // The stair has a way of its own through the rock, and further down a dam.
        if (lz > 8 && lz < 42) { float side = Soft((Abs(lx) - 3.5f) / (lz > 26 ? .8f : 2.4f)); if (side < 1) y = float.Lerp(Stair(lz) - .22f, y, side); }
        return y + Middle.Y;
    }
    /// <summary>Metres from what the water has kept bare of grass.</summary>
    public static float Mud(float x, float z) { float lz = x - Middle.X, lx = Middle.Z - z, far = Sqrt(lx * lx + lz * lz); return Max(0, far - Wild(lx, lz) - 30.6f); }
    public static bool Near(Vector3 p) => Abs(p.X - Middle.X) < 62 && Abs(p.Z - Middle.Z) < 50;
    public static float Off(Vector3 p) { var l = In(p); return Sqrt(l.X * l.X + l.Z * l.Z); }
    public static bool Open(Vector3 p) { if (!Near(p)) return false; var l = In(p); return Off(p) < 38.5f || l.X is > -15 and < 7 && l.Z is > 30 and < 62; }
    public static bool Bare(Vector3 p) { if (!Near(p)) return false; var l = In(p); return Off(p) < 31 || Abs(l.X) < 4.2f && l.Z is > 8 and < 42; }

    // ---------------------------------------------------------------- what stands where

    public static readonly Vector3 Bell = new(0, Floor, -.1f), Seat = new(0, Floor, -4.35f), Drum = new(-.10f, Floor, -3.28f), Board = new(4.6f, Brim, 40.4f), Word = new(-3.9f, Brim, 40.2f), Knot = new(1.62f, Floor + .12f, -1.72f), Tablets = new(0, Floor + 1.75f, -5.46f), Frame = new(-10.2f, Brim, 43.6f);
    public const int Voices = 24;
    /// <summary>They sit in a ring that is open to the stair. The first place, at the back, is empty.</summary>
    public static (Vector3 At, float Turn) Kneels(int i) { float a = i == 0 ? 0 : (i % 2 == 0 ? -1 : 1) * ((i + 1) / 2) * .218f; var at = new Vector3(5.0f * Sin(a), Floor, -.15f - 4.2f * Cos(a)); return (at, Atan2(-at.X, -.1f - at.Z)); }
    /// <summary>Stone lanterns stand on both sides of the stair and on the terrace. Those that are always under water burn.</summary>
    public static readonly Vector3[] Lanterns = [.. Enumerable.Range(0, 7).SelectMany(i => new[] { -1, 1 }.Select(s => { float z = 13.6f + i * 3.7f; return new Vector3(s * 3.35f, Stair(z) - .1f, z); })), new(-7.6f, Terrace, 6.4f), new(7.6f, Terrace, 6.4f)];
    public static bool Burns(int i) => Lanterns[i].Y < Full - 1.2f;

    public static void Solids(Plan plan)
    {
        void Box(float x, float z, float wide, float deep, float low, float high) => plan.Box(On(x, low, z), new(deep, high - low, wide), 0, default); void Post(float x, float z, float r, float low, float high) => plan.Post(On(x, low, z), r, high);
        float run = (StairTop - StairFoot) / Steps; for (int i = 0; i < Steps; i++) { float y = (i + 1) * Brim / Steps; Box(0, StairFoot + (i + .5f) * run, 5.4f, run + .02f, y - .9f, y); }
        Box(Frame.X, Frame.Z, 4.4f, 4.4f, Brim - .4f, Brim + .55f); Box(Frame.X, Frame.Z + 2.4f, 1.5f, .6f, Brim - .4f, Brim + .27f); foreach (int x in (int[])[-1, 1]) foreach (int z in (int[])[-1, 1]) Post(Frame.X + x * 1.55f, Frame.Z + z * 1.55f, .2f, Brim, 4.5f); Box(0, 0, 18, 15.4f, -1, Terrace); for (int i = 0; i < 4; i++) Box(0, 7.98f + i * .56f, 5.2f, .58f, -1, .92f - i * .28f); Box(0, 0, 13.6f, 11.6f, 0, Floor); Box(0, -5.55f, 12.6f, .2f, 0, 5);
        foreach (int x in Columns) foreach (float z in Rows) if (!(z == 0 && Abs(x) < 6)) Post(x, z, .24f, Floor, 4); foreach (int s in (int[])[-1, 1]) { Post(s * 3.35f, 22.2f, .28f, Stair(22.2f) - .5f, 6); Post(Board.X + s * .9f, Board.Z, .14f, Brim - .3f, 2); } foreach (var l in Lanterns) Post(l.X, l.Z, .28f, l.Y - .3f, 2); Post(Word.X, Word.Z, .30f, Brim - .3f, 1.6f);
    }
    private static readonly int[] Columns = [-6, -2, 2, 6]; private static readonly float[] Rows = [-5.1f, 0, 5.1f];

    // ---------------------------------------------------------------- what it is made of

    private static readonly Look Slimed = new("granite", new Wear(.55f, .25f, .75f, .8f) { Uneven = 1, Tint = new(.50f, .56f, .44f, 1) }, 1, true), Dry = new("granite", new Wear(.4f, .5f, .5f) { Uneven = 1, Tint = new(.80f, .80f, .74f, 1) }, 1, true), Sodden = new("cedar", new Wear(.85f, .25f, .45f, 1) { Uneven = 1, Relief = 1.4f, Tint = new(.30f, .30f, .22f, 1) }), Silver = new("cedar", new Wear(.7f, .5f, .35f) { Uneven = 1, Relief = 1.3f, Tint = new(.36f, .42f, .44f, 1) });
    private static readonly Look Tile = new("tile", new Wear(.5f, .5f, .50f) { Uneven = 1, Tint = new(.62f, .66f, .62f, 1) }), Bronze = new("castiron", new Wear(.5f, .35f, .25f, .6f) { Uneven = 1, Tint = new(.46f, .86f, .66f, .85f) }), Cloth = new("canvas", new Wear(.35f, 0, .10f, .5f) { Both = true, Uneven = .7f, Tint = new(.74f, .76f, .68f, .8f), Thin = new(.10f, .15f, .12f) }), Weed = new("washi", new Wear(.3f, 0, 0, .8f) { Both = true, Uneven = .6f, Tint = new(.050f, .095f, .035f, .2f), Thin = new(.10f, .22f, .05f) });
    /// <summary>Wood and stone have been below the water for longer than anybody remembers, and are black and green up to its edge.</summary>
    private static Look Wood(float y) => y < Full + .2f ? Sodden : Silver;
    private static Look Rock(float y) => y < Full + .2f ? Slimed : Dry;
    private static float Wet(float y) => .55f + .45f * Soft((y - Full + .3f) / .8f);

    public static readonly House Way = new("temple-stair", (m, fine, _) =>
    {
        float run = (StairTop - StairFoot) / Steps, up = Brim / Steps;
        for (int i = 0; i < Steps; i++)
        {
            // The lower thirty are worn hollow in the middle, the others have kept their edges.
            float y = (i + 1) * up, z = StairFoot + (i + .5f) * run, worn = .085f * Soft((31 - i) / 8f); int parts = 2 + i % 2; float x = -2.7f; for (int k = 0; k < parts; k++) { float w = k == parts - 1 ? 2.7f - x : 5.4f / parts * (.85f + .3f * Dice(i * 3 + k)), mid = x + w / 2; x += w; m.Slab(Rock(y), new(mid, y - .16f, z + .02f), new(w - .012f, .32f, run + .10f), 0, Vector3.One * (.72f + .30f * Dice(i * 3 + k + 200)) * Wet(y), 7, q => worn * Exp(-Pow(mid + q.X, 2) * .55f), m.Coarse ? 6 : 12); }
        }
        // Low walls on both sides. Where the stair cuts through the rock they are high.
        foreach (int s in (int[])[-1, 1])
        {
            for (int i = 0; i < 29; i++) { float z = StairFoot + .1f + i * .90f, y = Stair(z + .4f); for (int row = 0; row < (z > 26 ? 6 : 2); row++) { float at = y + .02f + row * .40f; if (at > Brim - .1f) break; int k = i * 7 + row + (s + 1) * 400; m.Slab(Rock(at), new(s * (3.10f + .06f * row + .05f * Dice(k)), at, z + .45f * (row % 2)), new(.62f, .46f, .80f + .18f * Dice(k + 1)), k, Vector3.One * (.58f + .4f * Dice(k + 3)) * Wet(at), 7, null, m.Coarse ? 5 : 9); } }
        }
        foreach (var l in Lanterns) Lantern(m, l);
        // The gate: two trunks, two beams, a thick rope. Its upper beam is the first thing that one sees over the water.
        float foot = Stair(22.2f), top = 10.6f; foreach (int s in (int[])[-1, 1]) { m.Slab(Slimed, new(s * 3.35f, foot + .05f, 22.2f), new(.95f, .7f, .95f), 0, new(.7f), 6); m.Log(Sodden, new(s * 3.42f, foot, 22.2f), new(s * 3.28f, Full + .15f, 22.2f), .27f, .25f, default, null, .02f, 18); m.Log(Silver, new(s * 3.28f, Full + .1f, 22.2f), new(s * 3.18f, top, 22.2f), .25f, .23f, default, null, .02f, 18); m.Turned(Weed, new(s * 3.28f, Full - .25f, 22.2f), [new(.262f, 0), new(.275f, .15f), new(.262f, .34f)], null, 20); }
        m.Box(Silver, new(7.6f, .30f, .26f), new Vector3(0, top - 1.0f, 22.2f), new(.9f, .88f, .84f), .02f); foreach (float o in (float[])[0, .30f]) for (int k = -5; k < 5; k++) { float a = (k - .06f) / 5f, b = (k + 1.06f) / 5f; m.Timber(Silver, new(a * (4.7f + o), top + .15f + o + .32f * Pow(Abs(a), 3), 22.2f), new(b * (4.7f + o), top + .15f + o + .32f * Pow(Abs(b), 3), 22.2f), .30f, o > 0 ? .46f : .34f, Vector3.UnitY, o > 0 ? new(.7f) : null, .012f); }
        m.Tube(Looks.Rope, [.. Enumerable.Range(0, 17).Select(i => { float t = i / 8f - 1; return new Vector3(t * 3.2f, top - 1.25f - .55f * (1 - t * t), 22.45f); })], t => .05f + .07f * (1 - Pow(Abs(t * 2 - 1), 2)), new(.8f, .82f, .7f), 10); for (int i = 0; i < 4; i++) { float t = -.6f + .4f * i; fine.Sheet(Looks.Sheet, (u, v) => new(t * 3.2f + (u - .5f) * .16f + .06f * Floor_(v * 3.99f), top - 1.35f - .55f * (1 - t * t) - v * .55f, 22.47f + .03f * Sin(v * 6)), 2, 12, Vector3.UnitZ, (u, v) => new(u * .16f, v * .5f), (_, v) => new(new Vector3(.8f, .82f, .72f) * (1 - .3f * v), 1)); }
        // Weed that hangs from it like hair.
        for (int i = 0; i < 40; i++) { bool post = i % 2 == 0; int s = i % 4 < 2 ? -1 : 1; float y = post ? foot + 1 + 4.6f * Dice(i + 600) : 0; if (post && y < Full) Strand(fine, new(s * 3.35f + .24f * Cos(i * 2.4f), y, 22.2f + .24f * Sin(i * 2.4f)), .5f + .9f * Dice(i + 640), i); }
    }, 24) { Plain = 70 };
    private static float Floor_(float x) => MathF.Floor(x);
    private static void Strand(Maker m, Vector3 at, float l, int k) { float a = Dice(k + 700) * Tau; m.Sheet(Weed, (u, v) => at + new Vector3(Cos(a) * (u - .5f) * .07f * (1 - v * .7f) + .05f * Sin(v * 5 + k) * v, -l * v, Sin(a) * (u - .5f) * .07f * (1 - v * .7f) + .05f * Cos(v * 4 + k) * v), 2, 6, new(-Sin(a), 0, Cos(a)), (u, v) => new(u * .1f, v * l), (_, v) => new(Vector3.One * (.7f + .7f * v), 1)); }

    private static void Lantern(Maker m, Vector3 at)
    {
        var look = Rock(at.Y + 1); var tint = Vector3.One * (.66f + .25f * Dice((int)(at.Z * 9) + (at.X > 0 ? 1 : 0))) * Wet(at.Y + 1); m.Slab(look, at + new Vector3(0, .12f, 0), new(.62f, .34f, .62f), 0, tint, 5); m.Turned(look, at + new Vector3(0, .26f, 0), [new(.17f, 0), new(.14f, .08f), new(.125f, .40f), new(.14f, .70f), new(.18f, .76f)], tint, 14); m.Slab(look, at + new Vector3(0, 1.08f, 0), new(.54f, .14f, .54f), 0, tint, 5);
        foreach (int x in (int[])[-1, 1]) foreach (int z in (int[])[-1, 1]) m.Box(look, new(.09f, .34f, .09f), at + new Vector3(x * .165f, 1.31f, z * .165f), tint, .012f); m.Turned(look, at + new Vector3(0, 1.47f, 0), [new(0, 0), new(.40f, .01f), new(.42f, .07f), new(.24f, .20f), new(.09f, .28f), new(.10f, .33f), new(.07f, .42f), new(0, .47f)], tint * .9f, 6);
    }
    /// <summary>What burns in them. It has no flame, and it burns below the water.</summary>
    public static readonly House Glow = new("temple-glow", (m, _, _) => m.Turned(Looks.Lit, default, [new(0, -.13f), new(.07f, -.09f), new(.10f, 0), new(.07f, .09f), new(0, .13f)], new(1.1f, 4.6f, 7.5f), 12), .3f) { Layers = 1 << 5 };

    public static readonly House Hall = new("temple-hall", (m, fine, inside) =>
    {
        // A terrace of hewn stone.
        for (int side = 0; side < 4; side++) { bool wide = side < 2; int s = side % 2 == 0 ? 1 : -1; float half = wide ? 9 : 7.7f, off = wide ? 7.7f : 9; for (int row = 0; row < 3; row++) for (float t = -half; t < half - .05f;) { int k = side * 90 + row * 30 + (int)(t * 5) + 900; float w = Min(.9f + .8f * Dice(k), half - t), mid = t + w / 2; t += w; var p = wide ? new Vector3(mid, .2f + row * .40f, s * off) : new Vector3(s * off, .2f + row * .40f, mid); m.Slab(Slimed, p, wide ? new(w - .02f, .41f, .6f) : new(.6f, .41f, w - .02f), 0, Vector3.One * (.6f + .35f * Dice(k + 1)), 6, null, m.Coarse ? 6 : 12); } }
        for (int i = 0; i < 9; i++) for (int k = 0; k < 8; k++) { float x = -8 + i * 2, z = -6.75f + k * 1.93f; if (Abs(x) < 6 && Abs(z) < 5) continue; m.Slab(Slimed, new(x, Terrace - .07f, z), new(1.98f, .16f, 1.91f), 0, Vector3.One * (.55f + .3f * Dice(i * 9 + k + 1300)), 8, null, m.Coarse ? 4 : 10); } for (int i = 0; i < 4; i++) for (int k = -1; k < 2; k++) m.Slab(Slimed, new(k * 1.74f, .72f - i * .28f, 7.98f + i * .56f), new(1.72f, .42f, .66f), 0, Vector3.One * (.62f + .2f * Dice(k + 1340 + i * 5)), 7, q => .06f * Exp(-Pow(k * 1.74f + q.X, 2) * .5f), 14);
        // Boards with gaps, black, and columns that small shells have climbed.
        for (int i = 0; i < 46; i++) { float x = -6.66f + i * .296f; if (Abs(x) < 1.3f) { float hole = Sqrt(Max(0, 1.56f - x * x)); foreach (int s in (int[])[-1, 1]) m.Timber(Sodden, new(x, Floor - .05f, Bell.Z + s * hole), new(x, Floor - .05f, s * 5.75f), .285f, .10f, Vector3.UnitX, Vector3.One * (.7f + .5f * Dice(i + 1400)), .008f, default, .01f); continue; } m.Timber(Sodden, new(x, Floor - .05f - .02f * Dice(i + 1450), -5.75f), new(x, Floor - .05f, 5.75f), .285f, .10f, Vector3.UnitX, Vector3.One * (.7f + .5f * Dice(i + 1400)), .008f, default, .01f); }
        foreach (int s in (int[])[-1, 1]) { m.Timber(Sodden, new(-6.8f, Floor - .16f, s * 5.75f), new(6.8f, Floor - .16f, s * 5.75f), .26f, .12f, Vector3.UnitY); m.Timber(Sodden, new(s * 6.75f, Floor - .16f, -5.75f), new(s * 6.75f, Floor - .16f, 5.75f), .26f, .12f, Vector3.UnitY); }
        foreach (int x in Columns) foreach (float z in Rows) { if (z == 0 && Abs(x) < 6) continue; m.Slab(Slimed, new(x, Floor - .02f, z), new(.72f, .24f, .72f), 0, new(.7f), 6); m.Log(Sodden, new(x, Floor + .05f, z), new(x, 5.25f, z), .22f, .205f, default, new(.95f, .9f, .85f), .015f, 18); m.Box(Sodden, new(.52f, .20f, .52f), new Vector3(x, 5.2f, z), new(.8f), .02f); m.Box(Sodden, new(1.3f, .18f, .20f), new Vector3(x, 5.38f, z), new(.75f), .02f); m.Box(Sodden, new(.20f, .18f, 1.3f), new Vector3(x, 5.38f, z), new(.75f), .02f); if (!m.Coarse) for (int i = 0; i < 26; i++) { int k = x * 40 + (int)(z * 7) + i + 2400; float a = Dice(k) * Tau, y = Floor + .15f + 1.6f * Pow(Dice(k + 1), 1.8f); fine.Stone(Dry, new(x + .215f * Cos(a), y, z + .215f * Sin(a)), new(.028f, .020f, .028f), a, .2f, new(1.2f, 1.2f, 1.1f), 6); } for (int i = 0; i < 3; i++) Strand(fine, new(x + .25f * Cos(i * 2.1f), 5.2f, z + .25f * Sin(i * 2.1f)), .5f + 1.3f * Dice(i + x * 5 + (int)z + 1500), i + x * 7 + (int)z * 3 + 90); }
        foreach (float z in Rows) if (z != 0) m.Timber(Sodden, new(-7.4f, 5.60f, z), new(7.4f, 5.60f, z), .30f, .24f, Vector3.UnitY, null, .015f); foreach (int x in Columns) m.Timber(Sodden, new(x, 5.82f, -6.4f), new(x, 5.82f, 6.4f), .30f, .24f, Vector3.UnitY, null, .015f); foreach (int s in (int[])[-1, 1]) foreach (float y in (float[])[4.45f]) m.Timber(Sodden, new(s * 6, y, -5.1f), new(s * 6, y, 5.1f), .22f, .12f, Vector3.UnitY); m.Timber(Sodden, new(-6, 4.45f, 5.1f), new(6, 4.45f, 5.1f), .24f, .13f, Vector3.UnitY); foreach (int x in (int[])[-2, 2]) m.Log(Sodden, new(x, 6.0f, 0), new(x, 8.9f, 0), .13f, .12f);
        // The wall behind has kept its boards, and on it hang the tablets with their names.
        for (int i = 0; i < 40; i++) { float x = -5.9f + i * .3f; m.Timber(Sodden, new(x, Floor, -5.52f), new(x, 4.9f - .25f * Dice(i + 1600), -5.52f), .292f, .05f, Vector3.UnitX, Vector3.One * (.55f + .4f * Dice(i + 1640)), .004f); }
        m.Timber(Sodden, new(-3.2f, Tablets.Y + .42f, -5.44f), new(3.2f, Tablets.Y + .42f, -5.44f), .08f, .06f, Vector3.UnitY); for (int i = 0; i < Voices; i++) { float x = -2.88f + i * .25f; bool last = i == Voices - 1; var at = new Vector3(x, Tablets.Y + .04f * (Dice(i + 1700) - .5f), -5.445f); inside.Box(last ? Looks.Hinoki : Silver, new(.105f, .56f, .022f), at, last ? new(.72f, .70f, .62f) : new Vector3(.8f, .8f, .72f) * (.75f + .3f * Dice(i + 1720)), .003f); if (!last && !m.Coarse) for (int k = 0; k < 4; k++) for (int j = 0; j < 4; j++) { int n = i * 17 + k * 5 + j + 1800; float px = x + .062f * (Dice(n) - .5f), py = at.Y + .19f - k * .125f + .07f * (Dice(n + 1) - .5f); bool flat = j % 2 == 0; inside.Tube(Looks.Brush, [new(px - (flat ? .028f : 0), py + (flat ? 0 : .034f), -5.431f), new(px + (flat ? .028f : .006f), py + (flat ? .004f : -.034f), -5.431f)], t => .0042f * (1 - .5f * t), null, 4); } }
        // Rings of iron in the floor for the ropes, and the cushion of the empty place.
        foreach (int x in (int[])[-1, 1]) foreach (int z in (int[])[-1, 1]) fine.Tube(Looks.Iron, [.. Enumerable.Range(0, 13).Select(i => { float a = i * Tau / 12; return new Vector3(x * 1.62f + .07f * Cos(a), Floor + .06f + .07f * Sin(a), Bell.Z + z * 1.62f); })], _ => .014f, null, 6);
        inside.Stone(Cloth, Seat + new Vector3(0, .035f, 0), new(.34f, .05f, .32f), 0, .1f, new(.42f, .24f, .20f), 18);
    }, 12) { Plain = 60 };

    /// <summary>A roof of tiles that is steep above and flat at the eaves. Grass grows on the part that looks out of the water, and below that it is black.</summary>
    public static readonly House Roof = new("temple-roof", (m, fine, _) =>
    {
        const float ridge = 9.75f, eave = 5.05f, top = 4.4f; for (int side = 0; side < 4; side++)
        {
            bool wide = side % 2 == 0; float ol = wide ? 9.6f : 8.5f, od = wide ? 8.5f : 9.6f, il = wide ? top : .02f, id = wide ? .02f : top; int ribs = (int)(2 * ol / .34f), across = m.Coarse ? 24 : ribs * 4; float Falls(float v) => v + .36f * v * (1 - v);
            Vector3 P(float u, float v) { float a = u * 2 - 1; return new(a * float.Lerp(il, ol, v), float.Lerp(ridge, eave, Falls(v)) + .75f * Pow(Abs(a), 6) * v * v, float.Lerp(id, od, v)); }
            float Rib(float u) => m.Coarse ? 0 : .050f * Abs(Cos(PI * u * ribs)); var was = m.At; m.At = Matrix4x4.CreateRotationY(side * PI / 2) * was; var wasF = fine.At; fine.At = m.At;
            m.Sheet(Tile, (u, v) => P(u, v) + new Vector3(0, Rib(u) + (m.Coarse ? 0 : .022f * (1 - (v * 22 - Floor_(v * 22)))), 0), across, m.Coarse ? 8 : 44, new(0, 1, .6f), (u, v) => new(u * 2 * ol, v * 9), (u, v) => { float y = P(u, v).Y; int k = (int)(u * ribs) * 31 + (int)(v * 22) * 7 + side * 900; return new(Vector3.Lerp(new Vector3(.34f, .40f, .30f), new(1.0f, .98f, .92f), Soft((y - Full + .15f) / .35f)) * (.70f + .45f * Dice(k)) * (.6f + 8 * Rib(u) * .9f), 1); });
            m.Sheet(Sodden, (u, v) => P(u, 1) + new Vector3(0, Rib(u) * (1 - v) - .24f * v, -.03f * v), across / 2, 1, Vector3.UnitZ, (u, v) => new(u * 2 * ol, v * .2f), (_, _) => new(.6f, .6f, .6f, 1)); m.Sheet(Sodden, (u, v) => P(u, v) - new Vector3(0, .22f, 0), 24, 8, -Vector3.UnitY, (u, v) => new(u * 2 * ol, v * 9), (_, _) => new(.55f, .55f, .55f, 1)); if (!m.Coarse) for (int i = 0; i <= 44; i++) { float u = i / 44f; m.Timber(Sodden, P(u, 1) - new Vector3(0, .30f, .10f), P(float.Lerp(.5f, u, .74f), .55f) - new Vector3(0, .30f, 0), .09f, .10f, Vector3.UnitX, new(.8f), .004f); }
            m.Tube(Tile, [.. Enumerable.Range(0, 9).Select(i => P(1, i / 8f) + new Vector3(0, .10f, 0))], t => .15f, new(.7f, .72f, .66f), 9, null, 0, true); m.Stone(Tile, P(1, 1) + new Vector3(0, .22f, 0), new(.20f, .34f, .22f), PI / 4, .3f, new(.6f), 10); if (!m.Coarse) for (int i = 0; i < 16; i++) Strand(fine, P(Dice(i + side * 20 + 2000), 1) - new Vector3(0, .2f, 0), .3f + 1.0f * Dice(i + side * 20 + 2100), i + side * 30);
            // Grass and small ferns between the tiles that are dry.
            if (!m.Coarse) for (int i = 0; i < 70; i++) { int k = i * 3 + side * 300 + 2200; float v = .5f * Dice(k), u = Dice(k + 1); var p = P(u, v); if (p.Y < Full + .25f) continue; for (int b = 0; b < 5; b++) { float a = Dice(k + b + 7) * Tau, l = .10f + .22f * Dice(k + b + 9); fine.Tube(Looks.Leafy, [p, p + new Vector3(.04f * Cos(a), l * .7f, .04f * Sin(a)), p + new Vector3(.12f * Cos(a), l, .12f * Sin(a))], t => .007f * (1 - .85f * t), new Vector3(1.6f, 1.9f, 1.1f) * (.7f + .5f * Dice(k + b)), 3); } }
            m.At = was; fine.At = wasF;
        }
        m.Box(Tile, new(2 * top + .5f, .46f, .40f), new Vector3(0, ridge + .14f, 0), new(.75f, .77f, .72f), .03f); for (int i = 0; i < 5; i++) m.Box(Tile, new(2 * top + .56f, .03f, .46f), new Vector3(0, ridge - .02f + i * .085f, 0), Vector3.One * (.6f + .1f * (i % 2)), .008f); m.Tube(Tile, [new(-top - .3f, ridge + .40f, 0), new(top + .3f, ridge + .40f, 0)], _ => .14f, new(.8f, .8f, .74f), 12, null, 0, true);
        // At both ends a fish of clay stands on its head. It was to keep fire away. One of them has lost its tail.
        foreach (int s in (int[])[-1, 1]) { Vector3 F(float t) => new(s * (top + .12f - .28f * Sin(t * 2.6f)), ridge + .42f + 1.25f * t, 0); int last = s > 0 ? 8 : 6; m.Tube(Tile, [.. Enumerable.Range(0, last + 1).Select(i => F(i / 8f))], t => (.25f - .16f * t * last / 8) * (1 + .04f * Sin(t * 60)), new(.85f, .87f, .78f), 14, null, 0, true); foreach (int e in (int[])[-1, 1]) { fine.Stone(Tile, F(.10f) + new Vector3(s * .10f, 0, e * .20f), new(.07f, .07f, .05f), 0, .1f, new(1.1f), 10); m.Sheet(Tile, (u, v) => F(.30f + .2f * u) + new Vector3(0, .12f * v, e * (.14f + .26f * v)), 5, 3, new(0, 0, e), (u, v) => new(u, v)); if (s > 0) foreach (int f in (int[])[-1, 1]) m.Sheet(Tile, (u, v) => F(1) + new Vector3(s * .10f * v * f, .42f * v - .10f * u, e * (.05f + .34f * u) * v), 5, 5, new(f, 0, 0), (u, v) => new(u * .4f, v * .4f)); } }
    }, 13) { Plain = 60 };

    /// <summary>On the brim: the board with its frame, the stone with the words, and rock.</summary>
    public static readonly House Rim = new("temple-rim", (m, fine, _) =>
    {
        foreach (int s in (int[])[-1, 1]) { m.Log(Silver, Board + new Vector3(s * .9f, -.4f, 0), Board + new Vector3(s * .86f, 1.95f, 0), .13f, .12f, default, null, .03f, 14); m.Slab(Dry, Board + new Vector3(s * .9f, .02f, 0), new(.55f, .24f, .5f), s + 2, new(.8f), 5); m.Slab(Dry, Board + new Vector3(s * .62f, .06f, -.55f), new(.35f, .42f, 1.4f), s + 5, new(.75f), 6); }
        m.Log(Silver, Board + new Vector3(-1.25f, 1.72f, 0), Board + new Vector3(1.25f, 1.72f, 0), .10f, .10f, default, null, .02f, 14); m.Log(Silver, Board + new Vector3(-1.02f, 1.05f, .02f), Board + new Vector3(1.02f, 1.05f, .02f), .085f, .085f, default, new(1.1f, 1.02f, .9f), .01f, 14); for (int i = 0; i < 9; i++) fine.Lash(Looks.Rope, Board + new Vector3(-.22f + i * .055f, 1.05f, .02f), Vector3.UnitX, .09f, .013f, 2); m.Box(Silver, new(1.05f, .06f, 1.2f), Board + new Vector3(0, .03f, -.6f), new(.5f), .01f);
        // The stone beside the stair has two lines of writing, from a time when they still had chisels.
        m.Stone(Dry, Word + new Vector3(0, .55f, 0), new(.34f, .85f, .17f), .22f, .22f, new(.95f, .95f, .9f), 22); m.Stone(Dry, Word + new Vector3(0, .02f, 0), new(.6f, .16f, .42f), .1f, .3f, new(.7f), 12);
        for (int line = 0; line < 2; line++) for (int c = 0; c < 6; c++) for (int j = 0; j < 5; j++) { int n = line * 40 + c * 6 + j + 2600; float px = -.09f + line * .17f + .08f * (Dice(n) - .5f), py = 1.10f - c * .135f + .075f * (Dice(n + 1) - .5f); bool flat = j % 2 == 0; fine.Tube(Looks.Black, [Word + new Vector3(px - (flat ? .035f : 0) - .04f, py + (flat ? 0 : .042f), .185f), Word + new Vector3(px + (flat ? .035f : .008f) - .04f, py + (flat ? .004f : -.042f), .185f)], t => .0055f, null, 4); }
        // Rock along the wall of the basin, and pieces of it on the bank.
        for (int i = 0; i < 120; i++) { int k = i * 5 + 2800; float a = Dice(k) * Tau, h = Dice(k + 1), r = 31.0f + 5.0f * h + Wild(Sin(a) * 34, Cos(a) * 34), size = .8f + 1.7f * Pow(Dice(k + 2), 2); float x = Sin(a) * r, z = Cos(a) * r; if (Abs(x) < 5.6f && z > 0) continue; float y = Ground.Height(Middle.X + z, Middle.Z - x) - Middle.Y; m.Slab(Rock(y), new(x + .60f * size * Sin(a), y - size * .05f, z + .60f * size * Cos(a)), new(size * (1.3f + .7f * Dice(k + 3)), size * (1.2f + .7f * Dice(k + 4)), size * 1.5f), k, Vector3.One * (.50f + .35f * Dice(k)) * Wet(y), 5, null, m.Coarse ? 6 : 14); }
    }, 42) { Plain = 90 };

    /// <summary>The frame in which the bell hung before it went below. Its log still hangs there. The roof is what one sees from the road.</summary>
    public static readonly House Belfry = new("temple-belfry", (m, fine, _) =>
    {
        for (int side = 0; side < 4; side++) { var was = m.At; m.At = Matrix4x4.CreateRotationY(side * PI / 2) * was; for (int row = 0; row < 2; row++) for (int k = 0; k < 3; k++) { int n = side * 20 + row * 5 + k + 4100; m.Slab(Dry, new(-1.46f + k * 1.46f + .2f * (row % 2), .05f + row * .32f, 2.0f), new(1.44f, .35f, .5f), n, Vector3.One * (.6f + .35f * Dice(n)), 6, null, m.Coarse ? 6 : 12); } m.At = was; }
        for (int i = 0; i < 9; i++) m.Slab(Dry, new(-1.42f + i % 3 * 1.42f, .46f, -1.42f + i / 3 * 1.42f), new(1.41f, .18f, 1.41f), i, Vector3.One * (.62f + .3f * Dice(i + 4190)), 8, null, m.Coarse ? 4 : 10); m.Slab(Dry, new(0, .12f, 2.45f), new(1.5f, .30f, .6f), 3, new(.8f), 6);
        foreach (int x in (int[])[-1, 1]) foreach (int z in (int[])[-1, 1]) { m.Slab(Dry, new(x * 1.60f, .60f, z * 1.60f), new(.62f, .20f, .62f), x + z * 3, new(.75f), 6); m.Log(Silver, new(x * 1.60f, .64f, z * 1.60f), new(x * 1.18f, 4.75f, z * 1.18f), .165f, .145f, default, null, .02f, 16); }
        foreach (float y in (float[])[1.35f, 3.75f, 4.55f]) { float a = float.Lerp(1.60f, 1.18f, (y - .64f) / 4.1f); foreach (int s in (int[])[-1, 1]) { m.Timber(Silver, new(-a - .32f, y, s * a), new(a + .32f, y, s * a), .20f, .11f, Vector3.UnitY, new(.92f)); m.Timber(Silver, new(s * a, y + .14f, -a - .32f), new(s * a, y + .14f, a + .32f), .20f, .11f, Vector3.UnitY, new(.88f)); } }
        // The beam that carried it, with the iron hook, and the log on two ropes.
        m.Log(Silver, new(-1.5f, 4.55f, 0), new(1.5f, 4.55f, 0), .17f, .16f, default, new(.85f), .02f, 16); fine.Tube(Looks.Iron, [.. Enumerable.Range(0, 11).Select(i => { float a = -PI / 2 + 4.4f * i / 10; return new Vector3(.12f * Cos(a), 4.18f + .13f * Sin(a), 0); })], t => .022f * (1 - .3f * t), null, 8); fine.Tube(Looks.Iron, [new(0, 4.31f, 0), new(0, 4.58f, 0)], _ => .024f, null, 8);
        m.Log(Silver, new(.05f, 2.02f, 1.02f), new(-.02f, 2.10f, 3.0f), .105f, .10f, default, new(1.05f, 1, .92f), .02f, 14); foreach (float z in (float[])[1.35f, 2.55f]) { m.Tube(Looks.Rope, [new(0, 2.12f + .02f * z, z), new(.02f, 3.4f, z - .02f), new(0, 4.62f, z > 2 ? 2.05f : 1.2f)], _ => .018f, new(.75f, .75f, .65f), 7); fine.Lash(Looks.Rope, new(.02f, 2.06f, z), Vector3.UnitZ, .115f, .015f, 3); } m.Timber(Silver, new(0, 4.68f, .9f), new(0, 4.68f, 2.6f), .14f, .12f, Vector3.UnitY); fine.Tube(Looks.Rope, [new(0, 2.0f, 1.9f), new(.03f, 1.5f, 1.95f), new(-.02f, .95f, 1.9f)], _ => .016f, new(.7f, .7f, .6f), 7);
        const float ridge = 6.75f, eave = 4.80f, top = 1.0f; for (int side = 0; side < 4; side++)
        {
            bool wide = side % 2 == 0; float ol = 3.05f, il = wide ? top : .02f, id = wide ? .02f : top; int ribs = 18; var was = m.At; m.At = Matrix4x4.CreateRotationY(side * PI / 2) * was; var wasF = fine.At; fine.At = m.At; Vector3 P(float u, float v) { float a = u * 2 - 1; return new(a * float.Lerp(il, ol, v), float.Lerp(ridge, eave, v + .34f * v * (1 - v)) + .38f * Pow(Abs(a), 5) * v * v, float.Lerp(id, ol, v)); }
            float Rib(float u) => m.Coarse ? 0 : .045f * Abs(Cos(PI * u * ribs)); m.Sheet(Tile, (u, v) => P(u, v) + new Vector3(0, Rib(u) + (m.Coarse ? 0 : .020f * (1 - (v * 9 - Floor_(v * 9)))), 0), m.Coarse ? 12 : ribs * 4, m.Coarse ? 5 : 18, new(0, 1, .6f), (u, v) => new(u * 2 * ol, v * 3.4f), (u, v) => new(new Vector3(.92f, .95f, .86f) * (.68f + .4f * Dice((int)(u * ribs) * 31 + (int)(v * 9) * 7 + side * 500 + 4300)) * (.6f + 8 * Rib(u) * .9f), 1));
            m.Sheet(Silver, (u, v) => P(u, 1) + new Vector3(0, Rib(u) * (1 - v) - .18f * v, -.03f * v), m.Coarse ? 6 : 36, 1, Vector3.UnitZ, (u, v) => new(u * 2 * ol, v * .2f), (_, _) => new(.7f, .7f, .7f, 1)); m.Sheet(Silver, (u, v) => P(u, v) - new Vector3(0, .16f, 0), 12, 6, -Vector3.UnitY, (u, v) => new(u * 2 * ol, v * 3), (_, _) => new(.6f, .6f, .6f, 1)); if (!m.Coarse) for (int i = 0; i <= 16; i++) { float u = i / 16f; m.Timber(Silver, P(u, 1) - new Vector3(0, .22f, .07f), P(float.Lerp(.5f, u, .7f), .5f) - new Vector3(0, .22f, 0), .07f, .08f, Vector3.UnitX, new(.8f), .004f); }
            m.Tube(Tile, [.. Enumerable.Range(0, 7).Select(i => P(1, i / 6f) + new Vector3(0, .07f, 0))], _ => .10f, new(.8f, .82f, .76f), 9, null, 0, true); m.At = was; fine.At = wasF;
        }
        m.Box(Tile, new(2 * top + .3f, .28f, .26f), new Vector3(0, ridge + .10f, 0), new(.8f, .82f, .76f), .02f); m.Tube(Tile, [new(-top - .2f, ridge + .27f, 0), new(top + .2f, ridge + .27f, 0)], _ => .10f, new(.85f), 10, null, 0, true);
    }, 5) { Plain = 45 };

    // ---------------------------------------------------------------- what moves

    /// <summary>The bell. Its foot is at zero. It stands on its mouth like a lid, wider than any that ever hung.</summary>
    public static readonly House Lid = new("temple-bell", (m, fine, _) =>
    {
        Vector2[] outer = [new(1.30f, 0), new(1.31f, .06f), new(1.27f, .12f), new(1.22f, .40f), new(1.19f, .80f), new(1.13f, 1.12f), new(.98f, 1.32f), new(.70f, 1.45f), new(.30f, 1.51f), new(0, 1.52f)]; m.Turned(Bronze, default, outer, null, 64); m.Turned(Looks.Dark, default, [new(1.20f, .01f), new(1.12f, .8f), new(.9f, 1.25f), new(0, 1.40f)], null, 32); float At(float y) { for (int i = 1; i < outer.Length; i++) if (outer[i].Y >= y) return float.Lerp(outer[i - 1].X, outer[i].X, (y - outer[i - 1].Y) / Max(.001f, outer[i].Y - outer[i - 1].Y)); return 0; }
        foreach (float y in (float[])[.17f, .20f, .52f, .55f, .98f, 1.01f]) m.Tube(Bronze, [.. Enumerable.Range(0, 65).Select(i => new Vector3(Cos(i * Tau / 64) * At(y), y, Sin(i * Tau / 64) * At(y)))], _ => .010f, null, 6); for (int k = 0; k < 8; k++) for (int i = 0; i < 4; i++) for (int j = 0; j < 3; j++) { float a = k * Tau / 8 + (i - 1.5f) * .11f, y = .64f + j * .12f; fine.Stone(Bronze, new(Cos(a) * At(y), y, Sin(a) * At(y)), new(.032f, .032f, .032f), a, .05f, new(1.05f), 8); }
        foreach (int s in (int[])[-1, 1]) m.Tube(Bronze, [new(s * .30f, 1.46f, 0), new(s * .30f, 1.68f, 0), new(s * .16f, 1.84f, 0), new(0, 1.88f, 0)], _ => .075f, null, 12); for (int i = 0; i < 60; i++) { float a = Dice(i + 3900) * Tau, y = .05f + .9f * Pow(Dice(i + 3960), 2); fine.Stone(Dry, new(Cos(a) * (At(y) + .01f), y, Sin(a) * (At(y) + .01f)), new(.035f, .028f, .035f), a, .2f, new(1.1f, 1.1f, 1), 6); }
    }, 1.7f);
    /// <summary>The four ropes that hold it, at a height to which it has lifted: 0, 1 to 4 hands.</summary>
    public static readonly House[] Ropes = [.. Enumerable.Range(0, 6).Select(k => new House("temple-ropes-" + k, (m, _, _) => { foreach (int x in (int[])[-1, 1]) foreach (int z in (int[])[-1, 1]) { Vector3 a = new(x * .22f, 1.76f + k * .03f, z * .05f), b = new(x * 1.62f, .10f, z * 1.62f); float slack = .16f * (1 - k / 5f) + .01f; m.Tube(Looks.Rope, [.. Enumerable.Range(0, 11).Select(i => { float t = i / 10f; var p = Vector3.Lerp(a, b, t) + new Vector3(0, -slack * Sin(t * PI), 0); var l = new Vector2(p.X, p.Z); float hull = p.Y < 1.36f + k * .03f ? 1.36f : p.Y < 1.62f + k * .03f ? 1.05f : 0; if (l.Length() < hull && t > .12f) l = Vector2.Normalize(l) * hull; return new Vector3(l.X, p.Y, l.Y); })], _ => .032f, new(.62f, .66f, .50f), 9); } }, 2.4f))];

    public const int Fills = 9;
    /// <summary>A robe with a hood: 0 lies on the floor and holds nothing, the last one kneels, and still there is nobody in it.</summary>
    public static readonly House[] Robes = [.. Enumerable.Range(0, Fills).Select(n => new House("temple-robe-" + n, (m, _, _) =>
    {
        float k = Soft(n / (Fills - 1f)); (float V, float X, float Z, float Y, float Off)[] body = [(0, .37f, .40f, 0, .04f), (.12f, .39f, .43f, .10f, .05f), (.30f, .31f, .32f, .30f, .03f), (.48f, .26f, .21f, .48f, 0), (.62f, .255f, .165f, .64f, 0), (.70f, .16f, .12f, .705f, .01f), (.76f, .115f, .120f, .745f, .03f), (.86f, .135f, .150f, .845f, .045f), (.95f, .100f, .115f, .945f, .035f), (1, .004f, .004f, .985f, .02f)];
        (float X, float Z, float Y, float Off) Body(float v) { for (int i = 1; i < body.Length; i++) if (v <= body[i].V) { float t = (v - body[i - 1].V) / (body[i].V - body[i - 1].V); var (a, b) = (body[i - 1], body[i]); return (float.Lerp(a.X, b.X, t), float.Lerp(a.Z, b.Z, t), float.Lerp(a.Y, b.Y, t), float.Lerp(a.Off, b.Off, t)); } return (.004f, .004f, .985f, .02f); }
        Vector3 At(float u, float v)
        {
            float a = u * Tau; var b = Body(v); float fold = 1 + (.07f * (1 - k) + .05f) * Sin(a * 9 + 3 * v) * (1 - v) + .10f * (1 - k) * Maker.Wave(Cos(a) * 2 + v * 4, Sin(a) * 2, 1290), front = Exp(-Pow(IEEERemainder(a - PI / 2, Tau) / .52f, 2)) * Exp(-Pow((v - .855f) / .062f, 2));
            var full = new Vector3(Cos(a) * b.X * fold, b.Y, Sin(a) * b.Z * fold + b.Off - .17f * front); float r = .52f * Pow(1 - v, .55f) * (1 + .42f * Maker.Wave(Cos(a) * 1.5f + 3, Sin(a) * 1.5f, 1290)); float px = Cos(a) * r * 1.18f + .06f * v, pz = Sin(a) * r * .92f + .20f * v; float crease = 1 - Abs(Maker.Wave(px * 5.5f, pz * 5.5f + 3, 1291)) * 1.9f, small = 1 - Abs(Maker.Wave(px * 13, pz * 13, 1292)) * 1.8f; var empty = new Vector3(px, .008f + Min(1, v * 5) * (.020f + .055f * crease + .018f * small + .022f * Abs(Sin(px * 9 + pz * 26 + 5 * Maker.Wave(px * 3, pz * 3, 1293))) + .06f * Exp(-Pow((v - .8f) / .16f, 2))), pz); return Vector3.Lerp(empty, full, k);
        }
        m.Sheet(Cloth, At, 60, 40, Vector3.UnitY, (u, v) => new(u * 2.2f, v), (u, v) => { float front = Exp(-Pow(IEEERemainder(u * Tau - PI / 2, Tau) / .46f, 2)) * Exp(-Pow((v - .855f) / .050f, 2)); return new(Vector3.One * (.62f + .38f * v) * (1 - .97f * Min(1, front * 1.7f)), 1); }, (u, v, normal) => Vector3.Dot(normal, Vector3.Lerp(new(0, 1, 0), new(Cos(u * Tau), .6f, Sin(u * Tau)), k)) < 0 ? -normal : normal);
        foreach (int s in (int[])[-1, 1]) { Vector3 P(float x, float y, float z) => Vector3.Lerp(new(s * (.30f + x * .5f), .06f, .10f + z * .6f), new(s * x, y, z), k); m.Tube(Cloth, [P(.21f, .62f, .01f), P(.29f, .46f, .07f), P(.25f, .33f, .17f), P(.11f, .30f, .27f), P(.02f, .31f, .30f)], t => (.055f + .045f * t) * (.45f + .55f * k), new(.82f), 12, null, 0, true); }
    }, .8f))];
    /// <summary>The small light in a hood that sings.</summary>
    public static readonly House Voice = new("temple-voice", (m, _, _) => m.Turned(Looks.Lit, default, [new(0, -.042f), new(.024f, -.02f), new(.030f, 0), new(.022f, .024f), new(0, .046f)], new(1.0f, 4.4f, 7.5f), 8), .2f) { Layers = 1 << 5 };
    public static readonly House Fish = new("temple-drum", (m, fine, _) => { m.Turned(Looks.Red, default, [new(.10f, 0), new(.17f, .03f), new(.16f, .055f), new(.08f, .06f)], new(.6f, .5f, .45f), 20); m.Stone(Looks.Red, new(0, .165f, 0), new(.165f, .125f, .150f), 0, .08f, new(1.0f, .8f, .65f), 22); m.Box(Looks.Dark, new(.25f, .016f, .06f), new Vector3(0, .16f, .125f), null, .004f); foreach (int s in (int[])[-1, 1]) { fine.Stone(Looks.Red, new(s * .10f, .215f, .085f), new(.030f, .030f, .022f), 0, .05f, new(1.3f, 1.1f, .7f), 10); m.Tube(Looks.Red, [new(s * .05f, .27f, -.02f), new(s * .07f, .315f, -.03f), new(0, .335f, -.03f)], _ => .018f, new(.9f, .7f, .55f), 8); } }, .3f);
    /// <summary>The striker, with its head at zero.</summary>
    public static readonly House Stick = new("temple-striker", (m, _, _) => { m.Stone(Looks.Hemp, default, new(.030f, .028f, .034f), 0, .1f, new(.75f, .62f, .5f), 12); m.Log(Looks.Rubbed, new(0, 0, .02f), new(0, .03f, .32f), .0085f, .0075f); }, .3f);
    /// <summary>The board, raised or down.</summary>
    public static readonly House Gate = new("temple-board", (m, _, _) => { m.Box(Silver, new(1.0f, .95f, .055f), new Vector3(0, .1f, -1.22f), new(.7f, .72f, .62f), .01f); foreach (int s in (int[])[-1, 1]) { m.Tube(Looks.Rope, [new(s * .16f, .55f, -1.22f), new(s * .16f, 1.66f, -.12f), new(s * .16f, 1.05f, .10f)], _ => .018f, new(.7f, .7f, .58f), 7); } }, 1.2f);
    public static readonly House Shaft = new("temple-shaft", (m, _, _) => { m.Turned(Looks.Dark, new(0, -.06f, 0), [new(1.24f, 0), new(1.2f, -.4f), new(0, -.5f)], null, 32); m.Tube(Slimed, [.. Enumerable.Range(0, 33).Select(i => new Vector3(Cos(i * Tau / 32) * 1.24f, -.08f, Sin(i * Tau / 32) * 1.24f))], _ => .08f, new(.5f), 8); }, 1.4f);
    public static IEnumerable<House> Pieces => [Belfry, Way, Hall, Roof, Rim, Lid, Glow, Voice, Fish, Stick, Gate, Shaft, .. Ropes, .. Robes];
}
