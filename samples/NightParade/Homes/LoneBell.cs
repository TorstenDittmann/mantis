using System.Numerics;
using Mantis.Rendering;
using MantisProject.Island;
using static System.MathF;
using static MantisProject.Homes.Things;

namespace MantisProject.Homes;

/// <summary>
/// The bell that rings by itself, on a terrace of stones above the road to the monastery. The beam that struck it has lain in the moss for thirty years. In the evening it rings once for
/// everybody who will be forgotten this year, and once more for each one that the hunter has killed. Whoever crouches and goes in under it finds names, and can add one: then it rings once less.
/// X runs down the road and Z toward the road, in metres from the middle of the terrace. Heights are counted from the land below that middle.
/// </summary>
internal static class LoneBell
{
    private const float West = -3.0f, East = 4.0f, South = 2.5f, North = -4.8f, Top = 2.5f, Mid = .5f, Back = -1.25f, Floor = Top + .34f, Rim = Floor + 1.22f, Beam = Floor + 3.12f, Eave = Floor + 2.94f;
    public static readonly Homestead Home = new() { House = null!, At = Isle.Of("bell").At + new Vector3(-4.4f, 0, -4.4f), Turn = PI / 4 };
    private static float Dice(int k) => Maker.Dice(k, 2510);
    private static Vector3 G(float x, float z, float up = 0) { var p = Home.On(x, 0, z); return new(x, Ground.Height(p.X, p.Z) - Ground.On(Home.At).Y + up, z); }
    private static readonly Vector3 Hung = new(Mid, Rim, Back);

    private static readonly Look Mossed = new("fieldstone", new Wear(.5f, .25f, .62f), 1, true), Hewn = new("granite", new Wear(.45f, .4f, .40f), 1, true), Wood = new("cedar", new Wear(.6f, .3f, .16f) { Uneven = 1, Tint = new(.40f, .37f, .34f, .6f) }, .9f), Rotten = new("cedar", new Wear(.7f, .1f, .85f) { Uneven = 1, Tint = new(.34f, .29f, .24f, .6f) }, .9f),
        Bark = new("cedar", new Wear(.55f, .1f, .50f) { Uneven = 1, Relief = 1.4f, Tint = new(.40f, .34f, .29f, .5f) }), Under = new("cedar", new Wear(.5f, .1f) { Tint = new(.24f, .21f, .18f, .6f) }),
        Bronze = new("castiron", new Wear(.35f, .55f) { Uneven = 1, Tint = new(1.75f, 2.35f, 1.90f, .8f) }), Hollow = new("castiron", new Wear(.1f, .1f) { Uneven = .8f, Tint = new(3.0f, 2.35f, 1.5f, .7f) }), Struck = new("ash", default) { Plain = new(new(.60f, .38f, .17f, 1), .7f, .34f) },
        Old = new("rope", new Wear(.6f, 0) { Tint = new(.40f, .36f, .31f, 1) }), Scratch = new("ash", default) { Plain = new(new(.62f, .41f, .20f, 1), .5f, .42f) }, Fresh = new("ash", default) { Plain = new(new(.95f, .60f, .27f, 1), .6f, .30f) }, Clear = new("ash", default) { Plain = new(new(.012f, .016f, .014f, 1), 0, .04f) };

    // ---------------------------------------------------------------- the terrace

    private static void Terrace(Maker m, Maker fine)
    {
        // Four walls of field stones that lean inward as they rise. At the corners long ones lie crosswise.
        (Vector2 A, Vector2 B, Vector2 Out)[] walls = [(new(East, South), new(East, North), new(1, 0)), (new(West, South), new(East, South), new(0, 1)), (new(East, North), new(West, North), new(0, -1)), (new(West, North), new(West, South), new(-1, 0))]; int k = 0;
        foreach (var (a, b, out_) in walls)
        {
            float l = Vector2.Distance(a, b); var way = (b - a) / l; Vector3 P(float s, float y, float off = 0) { var q = a + way * s + out_ * ((Top - y) * .15f + off); return new(q.X, y, q.Y); }
            float Foot(float s, float y) { var p = P(s, y); return G(p.X, p.Z).Y; }
            m.Sheet(Looks.Dark, (u, v) => { float y = Top - .12f - v * 7.0f; return P(u * l, y, -.22f); }, 2, 2, new(out_.X, 0, out_.Y), (u, v) => new(u, v));
            float y1 = Top; for (int row = 0; y1 > Top - 7.2f; row++)
            {
                float high = (row == 0 ? .26f : .36f + .16f * Min(1, row / 9f)) * (.92f + .16f * Dice(row + 60)), y = y1 - high / 2, lean = (Top - y) * .15f; y1 -= high * .93f;
                for (float s = -lean + .30f; s < l + lean - .25f;)
                {
                    float wide = high * (.95f + 1.05f * Dice(++k + 100)), at = s + wide / 2; s += wide * .95f; if (Foot(at, y) > y + high * .55f) continue; bool level = row == 0;
                    var size = new Vector3(wide * 1.10f, high * 1.16f, .52f + .16f * Dice(k + 900)); var p = P(at, y + (level ? 0 : .05f * (Dice(k + 1500) - .5f)), -.20f + .07f * Dice(k + 2100)); float turn = Atan2(out_.X, out_.Y) + .16f * (Dice(k + 2700) - .5f); var tint = Vector3.One * (.60f + .34f * Dice(k + 3300));
                    if (level || k % 5 < 2) m.Slab(Mossed, p, size with { Z = .56f }, turn, tint, level ? 6 : 4, null, m.Coarse ? 6 : 10); else m.Stone(Mossed, p, size with { Z = size.Z * 1.2f }, turn, .92f, tint, m.Coarse ? 5 : 9);
                }
            }
        }
        foreach (var (x, z) in ((float, float)[])[(East, South), (East, North), (West, North), (West, South)])
        {
            float y1 = Top - .26f; for (int row = 0; y1 > Top - 7; row++) { float high = .44f + .07f * Dice(row + 4000), y = y1 - high / 2, lean = (Top - y) * .15f; y1 -= high * .97f; var p = new Vector3(x + Sign(x - Mid) * (lean - .30f), y, z + Sign(z + 1) * (lean - .30f)); if (G(p.X, p.Z).Y > y + high * .5f) continue; bool cross = row % 2 == 0; m.Slab(Hewn, p + new Vector3(cross ? -Sign(x - Mid) * .16f : 0, 0, cross ? 0 : -Sign(z + 1) * .16f), new(cross ? 1.05f : .70f, high * 1.03f, cross ? .70f : 1.05f), 0, Vector3.One * (.62f + .2f * Dice(row + 4100)), 8, null, m.Coarse ? 6 : 12); }
        }
        // Its floor: earth that has been swept for a long time and then no longer, and flat stones from the road to the bell.
        m.Sheet(Looks.Loam, (u, v) => { float x = float.Lerp(West + .15f, East - .15f, u), z = float.Lerp(North + .15f, South - .15f, v); return new(x, Top - .035f + .030f * Maker.Wave(x * .9f, z * .9f, 2511) + .010f * Maker.Wave(x * 4, z * 4, 2512), z); }, 34, 34, Vector3.UnitY, (u, v) => new(u * 7, v * 7), (u, v) => { float moss = .5f + .5f * Maker.Wave(u * 5, v * 5, 2513), edge = Min(Min(u, 1 - u), Min(v, 1 - v)); moss = Math.Clamp(moss * 1.3f - edge * 1.2f, 0, 1); return new(Vector3.Lerp(new(.86f, .80f, .74f), new(.46f, .56f, .26f), moss), 1); });
        for (int i = 0; i < 9; i++) { float t = i / 8f; var p = new Vector3(float.Lerp(-2.15f, -.9f, t * t) + .10f * (Dice(i + 4200) - .5f), 0, float.Lerp(4.5f, .35f, t)); float y = p.Z > South ? G(p.X, p.Z, .02f).Y : Top; if (p.Z > South) y = Max(y, Top - .22f); m.Slab(Mossed, p with { Y = y - .02f }, new(.74f + .14f * Dice(i + 4210), .16f, .50f + .10f * Dice(i + 4220)), .5f * (Dice(i + 4230) - .5f), Vector3.One * (.78f + .2f * Dice(i + 4240)), 5, null, m.Coarse ? 6 : 11); }
        // Tufts between the stones, and leaves.
        for (int i = 0; i < 26; i++) { float along = Dice(i + 4300); bool side = i % 2 == 0; var at = new Vector3(side ? (i % 4 == 0 ? East - .16f : West + .2f) : float.Lerp(West, East, along), Top - .02f, side ? float.Lerp(North, South, along) : i % 4 == 1 ? North + .16f : South - .15f); for (int n = 0; n < 11; n++) { float a = Dice(i * 13 + n + 4400) * Tau, h = .10f + .20f * Dice(i * 13 + n + 4800); fine.Stalk(Looks.Straw, at + new Vector3(Cos(a), 0, Sin(a)) * .05f, at + new Vector3(Cos(a) * h * .55f, h, Sin(a) * h * .55f), .007f, i % 3 == 0 ? new(.62f, .50f, .24f) : new(.30f, .40f, .13f), new(0, -.02f, 0)); } }
        for (int i = 0; i < 150; i++) { float x = float.Lerp(West + .3f, East - .3f, Dice(i + 5200)), z = float.Lerp(North + .3f, South - .2f, Dice(i + 5400)); if (Abs(x - Mid) < 1.9f && Abs(z - Back) < 1.9f) continue; Ruin.Leaf(fine, new(x, Top + .02f, z), Dice(i + 5600) * Tau, .045f + .02f * Dice(i + 5800), i + 6000); }
        // A rail along the drop. One length of it is gone, on the side where one falls furthest.
        Vector3[] posts = [new(East - .28f, Top, South - .5f), new(East - .28f, Top, .2f), new(East - .28f, Top, -2.2f), new(East - .28f, Top, North + .28f), new(1.6f, Top, North + .28f), new(-.8f, Top, North + .28f), new(West + .28f, Top, North + .28f)];
        for (int i = 0; i < posts.Length; i++) { var p = posts[i]; m.Timber(Wood, p - new Vector3(0, .1f, 0), p + new Vector3(.03f * (Dice(i + 6200) - .5f), .84f, .03f * (Dice(i + 6210) - .5f)), .11f, .11f, Vector3.UnitZ, new(.95f, .92f, .88f), .004f); if (i + 1 == posts.Length || i == 3) continue; foreach (float y in (float[])[.38f, .70f]) m.Log(Wood, p + new Vector3(0, y, 0), posts[i + 1] + new Vector3(0, y - .03f * Dice(i + 6220), 0), .036f, .030f, new(0, -.02f, 0), new(.9f, .87f, .82f), .03f, 8); }
        m.Log(Wood, posts[3] + new Vector3(-.05f, .70f, 0), posts[3] + new Vector3(-.95f, .16f, -.10f), .034f, .028f, default, new(.72f, .66f, .58f), .05f, 8);
        // Red cord, tied twice: somebody hopes that one comes back.
        for (int i = 0; i < 2; i++) { m.Lash(Looks.Thread, posts[1] + new Vector3(.0f, .50f + i * .05f, 0), Vector3.UnitY, .078f, .005f, 2); }
    }

    // ---------------------------------------------------------------- the tower

    private const float Wide = 2.95f, Deep = 2.85f, Peak = 2.25f, Ridge = .55f;
    private static Vector3 Cover(int side, float t, float d)
    {
        // It hangs like a cloth between the ridge and the eaves, and lifts at the corners.
        float half = float.Lerp(side < 2 ? Wide : Deep, side < 2 ? Ridge : 0, d), off = float.Lerp(side < 2 ? Deep : Wide, side < 2 ? 0 : Ridge, d), y = Eave + Peak * (.52f * d + .48f * d * d) + .30f * Pow(Abs(t), 5) * (1 - d) * (1 - d); int s = side % 2 == 0 ? 1 : -1;
        return side < 2 ? new(Mid + t * half, y, Back + s * off) : new(Mid + s * off, y, Back + t * half);
    }
    private static void Tower(Maker m, Maker fine)
    {
        // A step of hewn stone, worn where one goes up.
        for (int side = 0; side < 4; side++) for (int i = 0; i < 3; i++) { float t = (i - 1) * 1.22f; bool x = side < 2; int s = side % 2 == 0 ? 1 : -1; var p = x ? new Vector3(Mid + t, Floor - .19f, Back + s * 1.62f) : new Vector3(Mid + s * 1.62f, Floor - .19f, Back + t * .74f); m.Slab(Hewn, p, x ? new(1.20f, .40f, .44f) : new(.44f, .40f, .90f), 0, Vector3.One * (.70f + .16f * Dice(side * 3 + i + 6300)), 11, side == 0 && i == 0 ? q => .10f * Exp(-(q.X * q.X + q.Z * q.Z) * 2) : null, m.Coarse ? 8 : 14); }
        m.Slab(Hewn, new(Mid - .4f, Top + .08f, Back + 2.02f), new(1.15f, .26f, .42f), 0, new(.72f), 8, q => .16f * Exp(-q.X * q.X * 3), 30);
        for (int i = 0; i < 3; i++) for (int k = 0; k < 3; k++) m.Slab(Hewn, new(Mid + (i - 1) * .95f, Floor - .11f, Back + (k - 1) * .95f), new(.94f, .20f, .94f), 0, Vector3.One * (.62f + .16f * Dice(i * 3 + k + 6340)), 12, i == 1 && k == 1 ? q => .10f * Exp(-(q.X * q.X + q.Z * q.Z) * 5) : null, m.Coarse ? 8 : 14);
        // Four posts lean toward each other, as four people do who carry something heavy.
        const float foot = 1.36f, head = 1.12f; Vector3 Post(int x, int z, float h) { float w = float.Lerp(foot, head, h / 3); return new(Mid + x * w, Floor + h, Back + z * w); }
        foreach (int x in (int[])[-1, 1]) foreach (int z in (int[])[-1, 1])
        {
            m.Slab(Hewn, Post(x, z, .06f), new(.46f, .22f, .46f), 0, new(.74f), 7, null, 24); m.Log(Wood, Post(x, z, .12f), Post(x, z, 2.86f), .135f, .120f, default, new(.96f, .90f, .84f), .012f, 18); m.Box(Wood, new(.30f, .12f, .30f), Post(x, z, 2.84f), new(.8f, .76f, .7f), .012f);
        }
        foreach (int s in (int[])[-1, 1])
        {
            // Two beams go through each pair of posts and are held by wedges.
            foreach (float h in (float[])[2.12f, 2.62f]) { float w = float.Lerp(foot, head, h / 3), o = w + .34f; float dx = h > 2.5f ? 0 : .10f; m.Timber(Wood, new(Mid - o, Floor + h, Back + s * w), new(Mid + o, Floor + h, Back + s * w), .17f, .085f, Vector3.UnitY, new(.9f, .85f, .8f), .003f); m.Timber(Wood, new(Mid + s * w, Floor + h - dx, Back - o), new(Mid + s * w, Floor + h - dx, Back + o), .17f, .085f, Vector3.UnitY, new(.9f, .85f, .8f), .003f); foreach (int e in (int[])[-1, 1]) m.Box(Wood, new(.05f, .05f, .24f), new Vector3(Mid + e * (w + .17f), Floor + h + .06f, Back + s * w), new(.7f, .64f, .58f), .008f); }
            m.Timber(Wood, new(Mid - 1.75f, Floor + 2.98f, Back + s * head), new(Mid + 1.75f, Floor + 2.98f, Back + s * head), .20f, .18f, Vector3.UnitY, new(.85f, .8f, .74f), .004f); m.Timber(Wood, new(Mid + s * head, Floor + 3.02f, Back - 1.70f), new(Mid + s * head, Floor + 3.02f, Back + 1.70f), .18f, .16f, Vector3.UnitY, new(.85f, .8f, .74f), .004f);
        }
        // The one that carries the bell: a whole trunk.
        m.Log(Wood, new(Mid - 1.42f, Beam, Back), new(Mid + 1.42f, Beam + .02f, Back), .175f, .155f, new(0, -.03f, 0), new(.82f, .75f, .68f), .03f, 20); m.Tube(Looks.Iron, [new(Mid, Beam - .20f, Back - .11f), new(Mid, Beam + .02f, Back - .20f), new(Mid, Beam + .19f, Back), new(Mid, Beam + .02f, Back + .20f), new(Mid, Beam - .20f, Back + .11f), new(Mid, Beam - .285f, Back)], _ => .022f, new(.8f), 9);
        // The roof: bark in many thin rows, thick at the edge, under it boards and rafters.
        for (int side = 0; side < 4; side++)
        {
            int q = side; var out_ = side < 2 ? new Vector3(0, 1, side % 2 == 0 ? 1 : -1) : new Vector3(side % 2 == 0 ? 1 : -1, 1, 0); float long_ = side < 2 ? Wide : Deep, run = side < 2 ? Deep : Wide;
            m.Sheet(Bark, (u, v) => { float c = v * 11; return Cover(q, u * 2 - 1, v) + new Vector3(0, .062f * (1 - (c - Floor_(c))) * Min(1, (1 - v) * 12) + .022f * Maker.Wave(u * 7 + q * 3, v * 5, 2520), 0); }, m.Coarse ? 10 : 24, m.Coarse ? 11 : 44, out_, (u, v) => new((u * 2 - 1) * float.Lerp(long_, Ridge, v), (1 - v) * run * 1.25f), (u, v) => { float old = .5f + .5f * Maker.Wave(u * 4 + q * 5, v * 4, 2521); return new(Vector3.Lerp(new(.80f, .74f, .68f), new(.62f, .72f, .42f), old * old) * (q % 2 == 0 ? 1 : .8f), .3f + .7f * old); });
            m.Sheet(Looks.Ends, (u, v) => Cover(q, u * 2 - 1, 0) + new Vector3(0, .03f - v * .21f, 0) - (out_ with { Y = 0 }) * (.09f * v * v), 40, 5, out_ with { Y = 0 }, (u, v) => new((u * 2 - 1) * long_, v * .2f), (u, v) => new(new Vector3(.62f, .52f, .43f) * (v < .25f ? 1 : .55f + .4f * (v * 5 % 1)), 1));
            m.Sheet(Under, (u, v) => Cover(q, u * 2 - 1, .012f + v * .988f) - new Vector3(0, .17f, 0), 18, 12, -out_, (u, v) => new((u * 2 - 1) * long_, v * run), (_, _) => new(.95f, .9f, .85f, 1));
            for (int i = 0; i < 19; i++) { float t = (i - 9) / 9.4f, d = Math.Min(1 - (Abs(t) * long_ - Ridge) / (long_ - Ridge) + .02f, .80f); if (d < .06f) continue; float At(float e) => t * long_ / Max(.001f, float.Lerp(long_, side_(q), e)); Vector3 R(float e) => Cover(q, Math.Clamp(At(e), -1, 1), e) - new Vector3(0, .215f, 0); m.Timber(Under, R(.035f), R(d * .5f), .055f, .075f, Vector3.UnitY, new(1.25f, 1.15f, 1.05f), .002f); m.Timber(Under, R(d * .5f), R(d), .055f, .075f, Vector3.UnitY, new(1.2f, 1.1f, 1.0f), .002f); }
        }
        foreach (int x in (int[])[-1, 1]) foreach (int z in (int[])[-1, 1]) { int q = z > 0 ? 0 : 1; Vector3 H(float d) => Cover(q, x, d) - new Vector3(0, .24f, 0); m.Timber(Under, H(.02f), H(.35f), .11f, .10f, Vector3.UnitY, new(1.3f, 1.2f, 1.1f), .003f); m.Timber(Under, H(.35f), H(.9f), .11f, .10f, Vector3.UnitY, new(1.2f, 1.1f, 1), .003f); }
        m.Box(Wood, new(1.42f, .20f, .30f), new Vector3(Mid, Eave + Peak + .06f, Back), new(.8f, .74f, .68f), .02f); m.Timber(Wood, new(Mid - .82f, Eave + Peak + .19f, Back), new(Mid + .82f, Eave + Peak + .19f, Back), .40f, .055f, Vector3.UnitZ, new(.72f, .68f, .62f), .004f);
        // What is left of the ropes. They are rotten through, not cut.
        foreach (float x in (float[])[1.62f, 2.30f]) { float y = Eave + .16f + (2.95f - x) * .3f; float l = x < 2 ? .95f : .42f; m.Cord(Old, .013f, new(Mid + x, y, Back), new(Mid + x + .01f, y - l * .5f, Back + .01f), new(Mid + x - .01f, y - l, Back + .03f)); for (int i = 0; i < 7; i++) { float a = i * .9f; fine.Tube(Old, [new(Mid + x - .01f, y - l, Back + .03f), new(Mid + x - .01f + Cos(a) * .020f, y - l - .05f, Back + .03f + Sin(a) * .020f), new(Mid + x - .01f + Cos(a) * .018f, y - l - .10f - .04f * Dice(i + 6400), Back + .03f + Sin(a) * .022f)], _ => .0022f, null, 4); } }
        // The beam that struck it: down for thirty years, half in the ground.
        var fell = new Vector3(2.72f, Top + .07f, -1.15f); var end = new Vector3(3.10f, Top + .10f, 1.15f); m.Log(Rotten, fell, end, .125f, .115f, new(.03f, 0, 0), new(.95f, 1, .8f), .09f, 18); for (int i = 0; i < 16; i++) { float t = Dice(i + 6500); var p = Vector3.Lerp(fell, end, t) + new Vector3(.10f * (Dice(i + 6520) - .5f), .095f, 0); m.Stone(Mossed, p, new Vector3(.20f, .07f, .24f) * (.5f + .7f * Dice(i + 6540)), i, .1f, new(.55f, .74f, .26f), 10); }
        for (int i = 0; i < 5; i++) { var p = Vector3.Lerp(fell, end, .15f + .17f * i) + new Vector3(-.10f, .05f, 0); fine.Turned(Looks.Clay, p, [new(.004f, -.02f), new(.005f, .012f), new(.022f + .012f * Dice(i + 6560), .016f), new(.012f, .034f), new(0, .038f)], new(1.1f, .70f, .42f), 12); }
        // A cup, filled to the brim, on the corner of the step: a promise, and somebody keeps it. Beside it lies a nail.
        Put(fine, new(Mid - 1.52f, Floor + .012f, Back + 1.50f), 0, q => { Bowl(q, Looks.Celadon, .040f, .046f); q.Turned(Clear, new(0, .0445f, 0), [new(0, 0), new(.0385f, 0), new(.0385f, .0008f), new(0, .0010f)], null, 20); }); fine.Tube(Looks.Iron, [new(Mid - 1.36f, Floor + .018f, Back + 1.56f), new(Mid - 1.27f, Floor + .018f, Back + 1.51f)], t => .0045f - .003f * t, new(1.6f, 1.5f, 1.4f), 6, null, 0, true);
    }
    private static float Floor_(float x) => MathF.Floor(x);
    private static float side_(int side) => side < 2 ? Ridge : 0;

    // ---------------------------------------------------------------- the bell, in metres from the middle of its rim

    private const float High = 1.42f;
    private static readonly Vector2[] Outer = [new(.505f, 0), new(.545f, .004f), new(.560f, .025f), new(.560f, .085f), new(.540f, .112f), new(.532f, .20f), new(.522f, .40f), new(.510f, .62f), new(.496f, .84f), new(.478f, 1.04f), new(.455f, 1.18f), new(.410f, 1.29f), new(.330f, 1.365f), new(.20f, 1.405f), new(0, High)];
    private static readonly Vector2[] Inner = [new(.506f, 0), new(.482f, .06f), new(.470f, .30f), new(.460f, .60f), new(.445f, .90f), new(.42f, 1.08f), new(.35f, 1.22f), new(.20f, 1.30f), new(0, 1.32f)];
    private static float Wall(Vector2[] line, float y) { for (int i = 0; i + 1 < line.Length; i++) if (y <= line[i + 1].Y) return float.Lerp(line[i].X, line[i + 1].X, Math.Clamp((y - line[i].Y) / Max(1e-4f, line[i + 1].Y - line[i].Y), 0, 1)); return 0; }
    private static Vector3 Around(float a, float r, float y) => new(Cos(a) * r, y, Sin(a) * r);

    /// <summary>A name inside, scratched with a nail: where around, how high its first sign, and how large a sign is.</summary>
    private static void Name(Maker m, string name, float a, float y, float size, Look ink, float brush)
    {
        for (int i = 0; i < name.Length; i++)
        {
            float at = y - i * size * 1.10f, r = Wall(Inner, at) - .0025f; Vector3 right = new Vector3(-Sin(a), .10f * (Dice(name[i] + i * 7) - .5f), Cos(a)) * size, down = new Vector3(-Cos(a) * .035f, -1, -Sin(a) * .035f) * size;
            Brushed.Write(m, name[i].ToString(), Around(a, r, at) - right / 2, right, down, brush, ink);
        }
    }
    // Real ones, all of people whom nobody in the valley could tell you about.
    private static readonly string[] Names = ["美代", "千春", "寒月", "八千代", "二三", "正", "千鳥", "三七", "丸", "五月", "一", "月", "千代", "七", "春", "八十", "真美", "正一", "千月", "四", "真七", "美春", "大", "三千代", "九十九", "実", "百", "千", "鳥", "真",
        "美月", "三春", "春月", "大八", "千丸", "正春", "七美", "月代", "代", "年", "真月", "鳥美", "一春", "二千", "正七", "美鳥", "寒", "春代", "三月", "大月", "千七", "八", "真代", "春美", "丸一", "十", "月春", "正月", "美千代", "千美"];
    private static readonly House Hanging = new("lone-bell", (m, fine, inside) =>
    {
        m.Turned(Bronze, default, Outer, new(.80f, .92f, .84f), 72);
        // Rings and bands divide it into fields. In the upper ones stand sixty studs.
        foreach (var (y, r) in ((float, float)[])[(.135f, .007f), (.158f, .004f), (.40f, .004f), (.425f, .007f), (.450f, .004f), (.80f, .004f), (.822f, .006f), (1.075f, .004f), (1.098f, .007f), (1.12f, .004f)]) m.Tube(Bronze, [.. Enumerable.Range(0, 73).Select(i => Around(i * Tau / 72, Wall(Outer, y) + .001f, y))], _ => r, new(.9f, .98f, .88f), 6);
        for (int k = 0; k < 4; k++) { float a0 = PI / 4 + k * PI / 2; foreach (float o in (float[])[-.115f, -.085f, .085f, .115f]) m.Tube(Bronze, [.. Enumerable.Range(0, 13).Select(i => { float y = .165f + i / 12f * .90f; return Around(a0 + o, Wall(Outer, y) + .001f, y); })], _ => .0048f, new(.9f, .98f, .88f), 5); }
        for (int k = 0; k < 4; k++) for (int i = 0; i < 5; i++) for (int j = 0; j < 3; j++) { float a = k * PI / 2 + (i - 2) * .235f, y = .872f + j * .078f; var n = new Vector3(Cos(a), .07f, Sin(a)); m.Turned(Bronze, Around(a, Wall(Outer, y) - .004f, y), [new(.019f, 0), new(.020f, .010f), new(.013f, .017f), new(.014f, .027f), new(.008f, .036f), new(0, .038f)], new(1.0f, 1.02f, .9f), 9, Quaternion.CreateFromRotationMatrix(Matrix4x4.CreateRotationZ(-PI / 2 + .07f) * Matrix4x4.CreateRotationY(-a))); }
        // Where the beam struck, a lotus. It is green all over, and it stands out as if something had pushed from the other side.
        foreach (int s in (int[])[0, 1]) { float a = s * PI; var lean = Quaternion.CreateFromRotationMatrix(Matrix4x4.CreateRotationZ(-PI / 2) * Matrix4x4.CreateRotationY(-a)); var at = Around(a, Wall(Outer, .30f) - .006f, .30f); m.Turned(Bronze, at, s == 0 ? [new(.094f, 0), new(.092f, .014f), new(.060f, .034f), new(.030f, .046f), new(0, .050f)] : [new(.090f, 0), new(.090f, .010f), new(.040f, .013f), new(0, .012f)], new(.86f, 1.06f, .94f), 28, lean); for (int i = 0; i < 8; i++) { float b = i * Tau / 8; var p = at + new Vector3(Cos(a) * .012f, Cos(b) * .074f, Sin(b) * .074f); m.Stone(Bronze, p, new(.022f, .046f, .046f), 0, .1f, new(1.0f, 1.12f, .98f), 10); } }
        // A dragon with two heads holds it on the hook.
        foreach (int s in (int[])[-1, 1]) { m.Tube(Bronze, [new(s * .17f, High - .03f, 0), new(s * .185f, High + .06f, 0), new(s * .13f, High + .15f, 0), new(s * .05f, High + .185f, 0), new(0, High + .19f, 0)], t => .036f - .008f * t, new(.85f, .95f, .85f), 10); m.Stone(Bronze, new(s * .185f, High + .015f, 0), new(.13f, .10f, .10f), 0, .4f, new(.9f, 1, .9f), 14); foreach (int e in (int[])[-1, 1]) { m.Tube(Bronze, [new(s * .17f, High + .05f, e * .03f), new(s * .12f, High + .10f, e * .055f), new(s * .07f, High + .12f, e * .05f)], t => .011f * (1 - .8f * t), null, 6); m.Tube(Bronze, [new(s * .235f, High + .01f, e * .025f), new(s * .27f, High + .035f, e * .05f), new(s * .255f, High + .07f, e * .06f)], t => .005f * (1 - .6f * t), null, 5); } }
        // Inside it is dark and brown, as bronze stays that no rain has touched. Across from the lotus it shines: there it is struck.
        m.Sheet(Hollow, (u, v) => { float y = v * 1.32f, r = y > 1.319f ? 0 : Wall(Inner, y), a = u * Tau; float dent = .012f * Exp(-(Pow(IEEERemainder(a, Tau) * .47f, 2) + Pow(y - .30f, 2)) / .006f); return Around(a, r + dent, y); }, 72, 30, Vector3.UnitY, (u, v) => new(u * 3, v * 1.3f), (u, v) => new(Vector3.One * (.9f - .35f * v), 1), (u, v, n) => { var d = new Vector3(-Cos(u * Tau), 0, -Sin(u * Tau)); return v > .97f ? new(0, -1, 0) : Vector3.Dot(n, d) < 0 && v < .8f || n.Y > 0 && v > .8f ? -n : n; });
        m.Sheet(Struck, (u, v) => { float b = u * Tau, r = .052f * v * (1 + .16f * Maker.Wave(Cos(b) * 1.7f, Sin(b) * 1.7f, 2530)), y = .30f + Cos(b) * r, a = Sin(b) * r / .47f; float dent = .012f * Exp(-(Pow(a * .47f, 2) + Pow(y - .30f, 2)) / .006f); return Around(a, Wall(Inner, y) + dent - .002f, y); }, 20, 5, -Vector3.UnitX, (u, v) => new(u * .2f, v * .06f), (_, v) => new(Vector3.One * (1.1f - .75f * v * v), 1));
        // Three rows of them, each in another year and with another hand.
        for (int i = 0; i < Names.Length; i++) { int ring = i % 3, many = Names.Length / 3; float a = .52f + (i / 3 + ring * .33f) * (Tau - .98f) / many + .05f * (Dice(i + 6600) - .5f), size = .046f + .022f * Dice(i + 6620); Name(fine, Names[i], a, ring switch { 0 => .93f, 1 => .66f, _ => .39f } + .05f * (Dice(i + 6640) - .5f), size, Scratch, .075f); }
    }, 1.3f) { Plain = 26 };

    private static readonly House Place_ = new("bell-tower", (m, fine, _) => { Terrace(m, fine); Tower(m, fine); }, 7) { Plain = 44 };

    // ---------------------------------------------------------------- who is added

    /// <summary>Whom the hunter can write down: the contract, what one says, and what one scratches. The last three places beside the bright spot are free.</summary>
    private static readonly (string Hunt, string Sign)[] Others = [("ape", "ヒヒ"), ("mill", "カッパ"), ("lantern", "リン"), ("water", "ツララ")];
    private static readonly House[] Added = [.. Others.Select((o, i) => new House("bell-name-" + o.Hunt, (m, _, _) => Name(m, o.Sign, -.27f + (i + (i > 1 ? 1 : 0)) * .135f, .68f, .058f, Fresh, .085f), 1))];
    private static string Called(ProjectGame w, string hunt) => Tale.Leaves.Ended(w).Where(e => e.Hunt == hunt).Select(e => e.Name).FirstOrDefault() ?? "";
    private static int Killed(ProjectGame w) => Others.Count(o => w.Fact("hunt." + o.Hunt) == "killed" && !Tale.Quiet.Fell(w, o.Hunt));
    private static int Written(ProjectGame w) => Others.Count(o => w.Fact("bell.name." + o.Hunt) != "");
    /// <summary>How often it rings in the evening.</summary>
    public static int Strokes(ProjectGame w) => 4 + Killed(w) - Written(w);

    // ---------------------------------------------------------------- the place

    public static bool Tended(Vector3 p) { var o = p - Home.At; var (s, c) = MathF.SinCos(Home.Turn); float x = o.X * c - o.Z * s, z = o.X * s + o.Z * c; return x is > West - .9f and < East + 1.3f && z is > North - 1.4f and < South + .8f || Abs(x + 2.1f) < .8f && z is > 2 and < 5; }
    private static int Number(ProjectGame w, string fact) => int.TryParse(w.Fact(fact), out int n) ? n : 0;
    private static Vector3 Middle => Home.On(Mid, Rim + .5f, Back);
    private static bool Inside(ProjectGame w) => Exact.Far(w.Hunter.Feet, Middle) < .50f;

    public static void Solids(Plan plan)
    {
        void Solid(float x, float z, float wide, float deep, float low, float high) => Home.Solid(plan, x, z, wide, deep, low, high);
        Solid((West + East) / 2, (North + South) / 2, East - West + .1f, South - North + .1f, -5, Top); Solid(-2.1f, 3.35f, .95f, 1.9f, 0, Top - .10f); Solid(Mid, Back, 3.66f, 3.66f, Top, Floor); Solid(Mid - .4f, Back + 2.02f, 1.15f, .42f, Top, Top + .2f);
        foreach (int x in (int[])[-1, 1]) foreach (int z in (int[])[-1, 1]) Solid(Mid + x * 1.32f, Back + z * 1.32f, .28f, .28f, Floor, Floor + 3);
        Solid(East - .28f, -1.0f, .14f, 7.0f, Top, Top + .9f); Solid(1.6f, North + .28f, 4.4f, .14f, Top, Top + .9f); Solid(-1.8f, North + .28f, 2.1f, .14f, Top, Top + .9f); Solid(2.9f, 0, .34f, 2.3f, Top, Top + .25f);
        var rim = Home.On(Mid, Rim + .05f, Back + .5f); var beam = Home.On(2.9f, Top + .2f, 0); var lotus = Home.On(Mid + .56f, Rim + .30f, Back); var cup = Home.On(Mid - 1.42f, Floor + .05f, Back + 1.52f); var wall = Home.On(Mid + .40f, Rim + .55f, Back);
        plan.Handles.Add(new("bell.beam", beam, "Look at the beam", g => { g.Facts["bell.beam"] = "1"; g.Cue("rub", beam, .5f); g.Tell("The beam that struck the bell. Its ropes have rotted through, and moss has grown over it for thirty years.", 380); }) { Reach = 2.2f, When = g => g.Fact("bell.beam") == "" });
        plan.Handles.Add(new("bell.lotus", lotus, "Feel the place where it was struck", g => { g.Facts["bell.lotus"] = "1"; g.Cue("rub", lotus, .4f); g.Tell("Green all over. Nothing has touched it. But it stands out, as if somebody had struck from the other side.", 380); }) { Reach = 1.7f, When = g => g.Fact("bell.lotus") == "" && !Inside(g) });
        plan.Handles.Add(new("bell.cup", cup, "Look at the cup", g => { g.Facts["bell.cup"] = "1"; g.Tell("Water, up to the brim, from this morning. Beside it lies a nail, worn as short as a tooth.", 320); }) { Reach = 1.9f, When = g => g.Fact("bell.cup") == "" });
        plan.Handles.Add(new("bell.rim", rim, "Look under the rim", g => { g.Facts["bell.rim"] = "1"; g.Tell("The floor is worn hollow under it. Whoever crouches can go in.", 320); }) { Reach = 1.9f, When = g => g.Fact("bell.rim") == "" && !Inside(g) });
        plan.Handles.Add(new("bell.names", wall, "Read the names", g => { g.Facts["bell.names"] = "1"; g.Tell("Miyo. Chiharu. Kangetsu. Sixty names, scratched with a nail. You have never heard one of them, and now you have.", 460); }) { Reach = 2.2f, When = g => g.Fact("bell.names") == "" && Inside(g) });
        foreach (var (hunt, _) in Others) plan.Handles.Add(new("bell.name." + hunt, wall, "Scratch one more name", g => { g.Facts["bell.name." + hunt] = "1"; g.Cue("scratch-bronze", wall, 1); g.Tell($"{Called(g, hunt)}. The nail slips twice. Tonight it will ring once less.", 380); }) { Reach = 2.2f, When = g => g.Fact("bell.names") != "" && Inside(g) && g.Fact("hunt." + hunt) == "killed" && g.Fact("bell.name." + hunt) == "" && Others.TakeWhile(o => o.Hunt != hunt).All(o => g.Fact("hunt." + o.Hunt) != "killed" || g.Fact("bell.name." + o.Hunt) != "") });
    }

    // ---------------------------------------------------------------- when it rings

    private const int Apart = 520;
    public static void Step(ProjectGame w)
    {
        var h = w.Hunter; float far = Exact.Far(h.Feet, Middle);
        // For pictures: a stage may put the hunter into the bell, or beside it.
        if (w.Facts.Remove("bell.stand", out string? spot)) { h.Feet = spot == "in" ? Middle with { Y = Home.On(0, Floor, 0).Y } : Home.On(-1.9f, Top, 1.7f); far = Exact.Far(h.Feet, Middle); }
        // Its rim hangs as high as a chest. Only who crouches gets in or out.
        if (far < 2)
        {
            float level = h.Feet.Y - Home.On(0, Floor, 0).Y; if (level > -.3f && far is > .36f and < .86f && h.Eye > 1.16f) { var out_ = far < 1e-3f ? new Vector3(1, 0, 0) : Exact.Unit(Exact.Flat(h.Feet - Middle)); float to = far < .56f ? .36f : .86f; h.Feet = new(Middle.X + out_.X * to, h.Feet.Y, Middle.Z + out_.Z * to); }
        }
        if (w.Tick % 20 != 0 || w.Chapter != Chapter.Free) return; int now = (int)w.Tick, next = Number(w, "bell.next"), left = Number(w, "bell.left");
        int killed = Killed(w); if (killed > Number(w, "bell.killed") && w.Rival == null) { w.Facts["bell.killed"] = killed.ToString(); if (left == 0) { w.Facts["bell.left"] = "1"; w.Facts["bell.next"] = Math.Max(next, now + 720).ToString(); } return; }
        // The first time one steps onto the terrace, it rings, and there is nobody.
        if (w.Fact("bell.first") == "" && far < 4.2f && w.Rival == null && left == 0) { w.Facts["bell.first"] = "1"; w.Facts["bell.left"] = "1"; w.Facts["bell.next"] = Math.Max(next, now + 100).ToString(); return; }
        if (left == 0) { if (w.Hour is >= 21 and < 21.1f && (w.Fact("bell.eve") == "" || now - Number(w, "bell.eve") > 9000) && far < 460) { w.Facts["bell.eve"] = now.ToString(); w.Facts["bell.left"] = Strokes(w).ToString(); w.Facts["bell.next"] = Math.Max(next, now).ToString(); } return; }
        if (now < next || w.Rival != null) return;
        w.Facts["bell.left"] = (left - 1).ToString(); w.Facts["bell.next"] = (now + Apart).ToString(); w.Facts["bell.rang"] = now.ToString();
        // From the other end of the island it comes as if from behind the next hill.
        var from = far < 420 ? Middle : h.Eyes + Exact.Scale(Exact.Unit(Exact.Flat(Middle - h.Feet)), 400); w.Cue("lone-bell", from, 1); if (far < .6f && h.Eyes.Y > Middle.Y - .5f) h.Shake = MathF.Max(h.Shake, 1.2f);
        if (far > 60 && w.Fact("bell.heard") == "" && !Tale.Quiet.Here(w)) { w.Facts["bell.heard"] = "1"; w.Tell("Somewhere on the mountain a bell rings. In the houses somebody begins to count.", 420); }
    }

    // ---------------------------------------------------------------- the picture

    public static void Draw(Canvas canvas, ProjectGame w)
    {
        var middle = Middle; float far = Vector3.Distance(canvas.Eye, middle); if (far > 420) return; if (Show.Stage == null && !w.Wetted && (Place_.Beside() | Hanging.Beside())) return;
        var place = Home.Place; Place_.Draw(canvas, place);
        // It swings by two fingers after a stroke, for as long as it hums.
        float since = w.Fact("bell.rang") == "" ? 999 : (w.Tick - Number(w, "bell.rang") + canvas.Turns) / 60f, swing = since is >= 0 and < 20 ? .011f * Exp(-since / 6) * Sin(since * 2.9f) : 0;
        var hangs = Matrix4x4.CreateTranslation(0, -High - .19f, 0) * Matrix4x4.CreateRotationZ(swing) * Matrix4x4.CreateTranslation(Hung + new Vector3(0, High + .19f, 0)) * place; Hanging.Draw(canvas, hangs, moves: swing != 0);
        if (far > 14) return; for (int i = 0; i < Others.Length; i++) if (w.Fact("bell.name." + Others[i].Hunt) != "") Added[i].Draw(canvas, hangs, RenderPass.Color, swing != 0);
        // A little of the day comes up from the floor into the bell, once the eyes are in there.
        if (Vector2.Distance(new(canvas.Eye.X, canvas.Eye.Z), new(middle.X, middle.Z)) < .62f && canvas.Eye.Y > middle.Y - .52f && canvas.Eye.Y < middle.Y + 1) { float day = Math.Clamp(1.25f - Homestead.Glow(canvas), .06f, 1); canvas.Lights.Add(LocalLight.Point(middle + new Vector3(0, .02f, 0), new Vector3(1, .88f, .72f) * .20f * day, 1.3f, false) with { Falloff = 1.2f }); }
    }
}
