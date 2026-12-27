using System.Numerics;
using Mantis.Rendering;
using MantisProject.Homes;
using MantisProject.Hounds;
using MantisProject.Island;
using static System.MathF;

namespace MantisProject.Yokai;

/// <summary>
/// Six stone figures beside the road, a little past the stall of the charcoal burner. Somebody has sewn a red bib for each of them. On some evenings there are seven.
/// The shapes that the seventh one takes afterwards are made here too, and none of them is quite right: a signpost that points at itself, a tea kettle in the middle of the road, a stump that breathes.
/// </summary>
internal static class SixStones
{
    public const int Road = 3, Six = 6; public const float First = 366, Apart = 1.7f, Beside = 2.65f;
    /// <summary>Where the false things stand, along the road and to its right.</summary>
    public static readonly (float S, float Side) Post = (412, 2.1f), Kettle = (437, .35f), Stump = (453, -5.6f);
    public static Vector3 On(float s, float side = 0) => Ground.On(Roadside.On(Road, s, side));
    /// <summary>The place of a figure in the row. Before the first and behind the last there is room for one more.</summary>
    public static Vector3 At(int i) => On(First + i * Apart, Beside + .10f * (i % 2));
    /// <summary>The way a figure looks: across the road.</summary>
    public static Vector3 Looks_(float s) => Exact.Unit(Exact.Flat(Roadside.On(Road, s) - Roadside.On(Road, s, 2)));
    public static Vector3 Looks_(int i) => Looks_(First + i * Apart);
    private static float Dice(int i, uint k) => Maker.Dice(i, 6100 + k);

    // ---------------------------------------------------------------- the figures

    private const float Tall = .98f, Neck = .705f;
    private static readonly Look Rock = Looks.Granite, Moss = new("fieldstone", new Wear(.2f, .2f, .9f), 1, true) { };
    /// <summary>No two were made by the same hand: how wide, how high, how far each leans to the side and forward, and how large its head is. The last line is the seventh.</summary>
    private static readonly (float Wide, float High, float Side, float Fore, float Head)[] Hands = [(1.34f, .88f, .05f, .02f, 1.22f), (.94f, 1.30f, -.09f, .03f, 1.02f), (.98f, .74f, .13f, -.04f, 1.16f), (1.26f, 1.36f, .02f, .06f, 1.34f), (.88f, 1.06f, -.05f, -.10f, .98f), (1.20f, .84f, -.12f, .10f, 1.12f), (1.08f, 1.08f, .03f, .02f, 1.14f)];
    private static (float Wide, float High, float Side, float Fore, float Head) Hand(int i) => Hands[i is >= 0 and < Six ? i : Six];
    /// <summary>What a figure is before it is set down in its place.</summary>
    public static Matrix4x4 Own(int i) { var h = Hand(i); return Matrix4x4.CreateScale(h.Wide, h.High, h.Wide) * Matrix4x4.CreateRotationX(h.Fore) * Matrix4x4.CreateRotationZ(h.Side); }
    private static void Figure(Maker m, Maker fine)
    {
        // Rain comes from one side, so the moss does too, and it ends with an edge.
        static Vector3 Stone(Vector3 p, float light) { float green = p.X * 1.6f - p.Y * .9f + .35f * Maker.Wave(p.X * 9 + p.Y * 5, p.Z * 9, 6200); return light * (green > .02f ? new Vector3(.52f, .66f, .30f) : green > -.10f ? new Vector3(.82f, .84f, .66f) : new Vector3(1.10f, 1.03f, .98f)); }
        m.Slab(Rock, new(.01f, .04f, 0), new(.60f, .32f, .50f), .14f, new(.62f, .66f, .58f), 4, null, 14); m.Slab(Rock, new(0, .235f, 0), new(.45f, .11f, .38f), -.09f, new(.92f, .90f, .88f), 3.4f, null, 14);
        // A robe like a bell with six deep folds, wide sleeves, and two hands before the chest.
        m.Sheet(Rock, (u, v) =>
        {
            float a = u * Tau, b = a > PI ? a - Tau : a, y = .26f + v * (Neck - .26f), r = float.Lerp(.205f, .118f, Pow(v, .75f)) + .030f * Sin(PI * Clamp01((v - .40f) / .6f)); r *= 1 - .50f * Pow(v, 9); float fold = .016f * (Abs((a * 7 / Tau + .5f) % 1 - .5f) * 4 - 1) * (1 - v) * (1 - v);
            float hands = .062f * Exp(-Pow(b / .30f, 2) - Pow((v - .42f) / .10f, 2)), sleeve = .046f * Exp(-Pow((Abs(b) - .95f) / .34f, 2) - Pow((v - .34f) / .17f, 2)); r += fold + hands + sleeve; return new(Sin(a) * r, y, Cos(a) * r * .86f);
        }, 42, 16, Vector3.UnitY, (u, v) => new(u * .9f, v * .45f), (u, v) => { float a = u * Tau, deep = Abs((a * 7 / Tau + .5f) % 1 - .5f) * 2; return new(Stone(new(Sin(a) * .2f, .26f + v * .45f, Cos(a) * .2f), deep < .30f && v < .55f ? .52f : .78f + .22f * v), 1); }, (u, v, n) => { float a = u * Tau; return Vector3.Dot(n, new(Sin(a), .05f, Cos(a))) < 0 ? -n : n; });
        // The bib was red once.
        var red = new Vector3(1.45f, 2.1f, 2.2f); fine.Sheet(Looks.Dyed, (u, v) => { float a = (u - .5f) * 3.1f, r = .104f + .100f * Pow(v, .45f) + .008f * Sin(a * 6) * v; return new(Sin(a) * r, Neck - .012f - v * (.215f - .045f * a * a), Cos(a) * r * .95f + .030f * v * Max(0, Cos(a))); }, 18, 7, Vector3.UnitZ, (u, v) => new(u * .4f, v * .2f), (u, v) => new(red * (v > .86f ? .55f : Abs(u - .3f) < .1f ? .74f : 1), 1), (u, _, n) => { float a = (u - .5f) * 3.1f; return Vector3.Dot(n, new(Sin(a), .2f, Cos(a))) < 0 ? -n : n; });
        fine.Tube(Looks.Dyed, [.. Enumerable.Range(0, 15).Select(i => { float a = i * Tau / 14; return new Vector3(Sin(a) * .098f, Neck - .010f, Cos(a) * .092f); })], _ => .0110f, red * .8f, 5);
        for (int i = 0; i < 3; i++) fine.Stone(Rock, new(-.10f + .09f * i, .305f + .004f * i, .175f + .012f * (i % 2)), new(.055f - .010f * i, .030f, .045f), i, .5f, new(.7f), 8);
    }
    private static float Clamp01(float x) => Math.Clamp(x, 0, 1);
    /// <summary>The head lies loose on the neck, as it does on most of them. Its middle is at zero.</summary>
    private static void Head(Maker m) => m.Sheet(Rock, (u, v) =>
    {
        float a = (u - .5f) * Tau, b = (v - .5f) * PI; var d = new Vector3(Cos(b) * Sin(a), Sin(b), Cos(b) * Cos(a)); var p = d * new Vector3(.098f, .124f, .104f); float x = Abs(d.X), front = Clamp01(d.Z * 2 - .5f); if (d.Y < -.7f) p.Y = Max(p.Y, -.104f);
        float G(float cx, float cy, float w, float h) => Exp(-Pow((x - cx) / w, 2) - Pow((d.Y - cy) / h, 2)); // Closed eyes, a nose, a mouth that nearly smiles, and long ears.
        float eyes = .0090f * G(.38f, .02f, .20f, .11f) + .0080f * G(.36f, .24f, .24f, .06f), nose = .0240f * G(0, -.10f, .12f, .19f), mouth = .0070f * G(0, -.50f, .20f, .08f); p += d * (front * (eyes + nose + mouth)); float ear = Exp(-Pow((d.Z + .02f) / .16f, 2) - Pow((d.Y + .05f) / .38f, 2)) * Clamp01((x - .7f) * 4); p.X += Sign(p.X) * .026f * ear; return p;
    }, m.Coarse ? 30 : 76, m.Coarse ? 20 : 60, Vector3.UnitY, (u, v) => new(u * .6f, v * .38f), (u, v) =>
    {
        // Lids, brows and mouth are lines of shade, as wide as a finger. Moss sits on the crown like a cap.
        float a = (u - .5f) * Tau, b = (v - .5f) * PI, dx = Abs(Cos(b) * Sin(a)), dy = Sin(b), dz = Cos(b) * Cos(a); bool line = dz > .2f && (dx is > .16f and < .60f && Abs(dy + .02f - 2.2f * (dx - .38f) * (dx - .38f)) < .042f || dx < .24f && Abs(dy + .38f - dx * dx * 1.6f) < .032f);
        float moss = dy + .5f * Sin(a) + .30f * Maker.Wave(a * 2, b * 3, 6201); return new(line ? new Vector3(.20f, .17f, .22f) : moss > .92f ? new Vector3(.52f, .66f, .30f) : new Vector3(1.10f, 1.04f, .99f) * (dz > 0 ? 1 : .8f), 1);
    }, (u, v, n) => { float a = (u - .5f) * Tau, b = (v - .5f) * PI; return Vector3.Dot(n, new(Cos(b) * Sin(a), Sin(b), Cos(b) * Cos(a))) < 0 ? -n : n; });

    public static readonly House Body = new("six-body", (m, fine, _) => Figure(m, fine), 1) { Plain = 20, Casts = 0b0011 }, Skull = new("six-head", (m, _, _) => Head(m), 1) { Casts = 0b0011 };
    /// <summary>In the tale an old man could not sell his straw hats before the new year and gave them to six stones in the snow. He was one short, and the last of them got the cloth from his own head.</summary>
    public static readonly House Hat = new("six-hat", (m, _, _) =>
    {
        m.Sheet(Looks.Straw, (u, v) => { float a = u * Tau, r = v * (.265f + .010f * Sin(a * 5) + .006f * Sin(a * 13)); return new(Cos(a) * r, .205f - .165f * Pow(v, .85f) + .008f * Sin(a * 3) * v, Sin(a) * r); }, 26, 5, Vector3.UnitY, (u, v) => new(u * .8f, v * .25f), (u, v) => new(((int)(u * 13) % 2 == 0 ? new Vector3(1.55f, 1.20f, .66f) : new Vector3(1.20f, .84f, .44f)) * (v > .95f ? .6f : 1), 1), (_, _, n) => n.Y < 0 ? -n : n);
        foreach (int s in (int[])[-1, 1]) m.Tube(Looks.Dyed, [new(s * .15f, .115f, .01f), new(s * .118f, -.02f, .03f), new(s * .05f, -.125f, .07f), new(0, -.132f, .075f)], _ => .008f, new(1.3f, 1.8f, 1.9f), 5);
    }, .6f) { Casts = 0b0011 }, Towel = new("six-towel", (m, _, _) =>
    {
        m.Sheet(Looks.Linen, (u, v) => { float a = (u - .5f) * 4.6f + PI, b = v * 1.25f; return new(Sin(a) * .116f * Cos(b), .022f + .122f * Sin(b), Cos(a) * .122f * Cos(b)); }, 18, 6, Vector3.UnitY, (u, v) => new(u * .5f, v * .2f), (u, _) => new((int)(u * 9) % 3 == 0 ? new Vector3(.22f, .32f, .62f) : new Vector3(1), 1), (u, v, n) => { float a = (u - .5f) * 4.6f + PI; return Vector3.Dot(n, new(Sin(a), .4f, Cos(a))) < 0 ? -n : n; });
        foreach (int s in (int[])[-1, 1]) m.Sheet(Looks.Linen, (u, v) => new(s * (.092f - .055f * v) + (u - .5f) * .055f, .030f - .150f * v, .060f + .045f * Sin(v * PI * .6f)), 3, 5, Vector3.UnitZ, (u, v) => new(u * .06f, v * .15f), (_, _) => new(.86f, .86f, .9f, 1)); m.Stone(Looks.Linen, new(0, -.120f, .110f), new(.055f, .040f, .035f), 0, .3f, new(.9f), 8);
    }, .4f) { Casts = 0b0011 };
    /// <summary>What a figure has on its head, and how it wears it.</summary>
    public static (House? What, Matrix4x4 At) Wears(int i) => i switch { 0 => (Hat, Matrix4x4.CreateRotationZ(.14f)), 1 => (Hat, Matrix4x4.CreateRotationX(.24f)), 3 => (Hat, Matrix4x4.CreateScale(1.14f) * Matrix4x4.CreateRotationX(-.12f)), 4 => (Hat, Matrix4x4.CreateRotationZ(-.30f)), 5 => (Towel, Matrix4x4.Identity), _ => (null, default) };
    /// <summary>Where the head sits on the body, and where it lies when somebody has knocked too hard.</summary>
    public static Matrix4x4 Place(Vector3 at, Vector3 ahead) => Matrix4x4.CreateRotationY(Atan2(ahead.X, ahead.Z)) * Matrix4x4.CreateTranslation(at);
    public static Matrix4x4 Sits(Vector3 at, Vector3 ahead, int i) { var h = Hand(i); return Matrix4x4.CreateFromYawPitchRoll(.5f * (Dice(i, 1) - .5f), .10f * Dice(i, 2), .30f * (Dice(i, 3) - .5f)) * Matrix4x4.CreateScale(h.Head / h.Wide, h.Head / h.High, h.Head / h.Wide) * Matrix4x4.CreateTranslation(0, Neck + .090f * h.Head / h.High, .006f) * Own(i) * Place(at, ahead); }
    public static Vector3 Lies(int i) { var to = Looks_(i); var p = At(i) + to * .50f + Exact.Right(to) * (.10f * (i % 3 - 1)); return Ground.On(p) + new Vector3(0, .088f, 0); }
    public static Matrix4x4 Fallen(int i) => Matrix4x4.CreateFromYawPitchRoll(.9f * i, 1.2f, .5f + i) * Matrix4x4.CreateTranslation(Lies(i));

    // ---------------------------------------------------------------- what he turns into

    /// <summary>He never remembers the tail. It hangs from zero, backwards along -Z, and its tip is black.</summary>
    public static readonly House Brush = new("tanuki-tail", (m, _, _) =>
    {
        Vector3 Way(float t) => new(.030f * Sin(t * 4), .010f - .16f * t + .19f * t * t * t, -.34f * t); int many = m.Coarse ? 60 : 170; m.Tube(Looks.Grey, [.. Enumerable.Range(0, 9).Select(i => Way(i / 9f))], t => .034f * Sin(PI * Min(1, .25f + t * .75f)) + .012f, new(.40f, .31f, .22f), 10, null, 3, true);
        for (int i = 0; i < many; i++) { float t = Dice(i, 11) * .97f, a = Dice(i, 12) * Tau, r = .046f * Sin(PI * Min(1, .22f + t * .72f)); var p = Way(t); var out_ = new Vector3(Cos(a), Sin(a), 0); var tint = t > .70f + .12f * (Dice(i, 13) - .5f) ? new Vector3(.055f, .046f, .040f) : new Vector3(.50f, .39f, .27f) * (.55f + .8f * Dice(i, 14)); m.Stalk(Looks.Grey, p + out_ * r * .5f, p + out_ * (r + .020f) + new Vector3(0, -.006f, -.075f - .04f * Dice(i, 15)), .0085f, tint); }
    }, 1) { Casts = 0b0001 };
    /// <summary>A leaf of a maple would be too small. It is one of an oak, a hand long.</summary>
    public static readonly House Leaf = new("tanuki-leaf", (m, _, _) => { m.Sheet(Looks.Leafy, (u, v) => { float t = v, w = .036f * Pow(Sin(PI * Pow(t, .8f)), .8f) * (1 + .16f * Sin(t * 34)), x = u * 2 - 1; return new(x * w, .010f * x * x + .012f * Sin(t * 3), (t - .5f) * .135f); }, 14, 36, Vector3.UnitY, (u, v) => new(u * .07f, v * .13f), (u, v) => new(new Vector3(1.9f, 1.0f, .35f) * (.75f + .35f * Abs(Sin(v * 40 + Abs(u - .5f) * 9))), 1)); m.Tube(Looks.Cedar, [new(0, .004f, -.10f), new(0, .006f, -.06f), new(0, .012f, 0), new(0, .004f, .064f)], t => .0021f - .0014f * t, new(.5f, .3f, .15f), 6); }, .3f) { Throws = false };

    private static readonly Look Ink = new("lacquer", default) { Plain = new(new(.014f, .012f, .011f, 1), 0, .8f) };
    /// <summary>A post with a board whose end bends round and points back at the post.</summary>
    public static readonly House Sign_ = new("tanuki-post", (m, fine, _) =>
    {
        m.Log(Looks.Cedar, new(0, -.3f, 0), new(.03f, 1.74f, .01f), .062f, .052f, new(.02f, 0, .01f), null, .05f, 14); m.Timber(Looks.Hinoki, new(-.16f, 1.76f, 0), new(.20f, 1.80f, .02f), .20f, .024f, Vector3.UnitZ, new(.7f));
        // The board goes out from the post and comes back in a loop, which no board does.
        Vector3 Bow(float t) { float a = -.3f + t * 4.2f; return new(.06f + .235f * Sin(a) * (1 + .5f * t) + .30f * t * (1 - t) * 2, 1.43f + .04f * t - .16f * t * t, .075f + .235f * (1 - Cos(a))); }
        m.Sheet(Looks.Hinoki, (u, v) => { float point = u > .84f ? (1 - u) / .16f : 1; var p = Bow(Min(u, .995f)); return p + new Vector3(0, (v - .5f) * (u > .84f ? .30f : .185f) * point, 0); }, 60, 8, Vector3.UnitZ, (u, v) => new(u * 1.1f, v * .19f), (_, _) => new(.92f, .86f, .78f, 1)); m.Sheet(Looks.Hinoki, (u, v) => { float point = u > .84f ? (1 - u) / .16f : 1; var p = Bow(Min(u, .995f)); var q = Bow(Min(u + .004f, .999f)) - p; var n = Vector3.Normalize(Vector3.Cross(Vector3.UnitY, q)); return p + n * .014f + new Vector3(0, (v - .5f) * (u > .84f ? .30f : .185f) * point, 0); }, 60, 8, -Vector3.UnitZ, (u, v) => new(u * 1.1f, v * .19f), (_, _) => new(.72f, .62f, .5f, 1));
        for (int side = 0; side < 2; side++) { float o = side == 0 ? -.003f : .017f; Vector3 On(float t, float y) { var p = Bow(t); var n = Vector3.Normalize(Vector3.Cross(Vector3.UnitY, Bow(t + .004f) - p)); return p + n * o + new Vector3(0, y, 0); } fine.Tube(Ink, [.. Enumerable.Range(0, 26).Select(i => On(.10f + i * .031f, .01f * Sin(i * .8f)))], t => .012f * (.5f + .5f * Sin(PI * Min(1, t + .1f))), null, 6); foreach (int s in (int[])[-1, 1]) fine.Tube(Ink, [On(.875f, 0), On(.82f, s * .04f), On(.78f, s * .066f)], t => .010f * (1 - .5f * t), null, 6); }
        fine.Tube(Looks.Iron, [new(.0f, 1.45f, .03f), new(.02f, 1.45f, .10f)], _ => .008f, null, 8, null, 0, true);
    }, 1) { Casts = 0b0011 };
    /// <summary>Much too large, and it stands on four paws.</summary>
    public static readonly House Pot = new("tanuki-kettle", (m, _, _) =>
    {
        var keep = m.At; m.At = Matrix4x4.CreateScale(2.35f) * Matrix4x4.CreateTranslation(0, .30f, 0); Things.TeaKettle(m); m.At = keep; var dark = new Vector3(.10f, .085f, .075f);
        foreach (int s in (int[])[-1, 1]) foreach (int t in (int[])[-1, 1]) { var foot = new Vector3(t * .12f, .03f, s * .11f); for (int i = 0; i < 26; i++) { float a = Dice(i, 21) * Tau, y = Dice(i, 22); var out_ = new Vector3(Cos(a), 0, Sin(a)); m.Stalk(Looks.Grey, foot + out_ * .014f + new Vector3(0, y * .09f, 0), foot + out_ * .036f + new Vector3(0, y * .09f - .035f, 0), .0085f, dark * (.6f + .8f * Dice(i, 23))); } m.Stone(Looks.Black, foot + new Vector3(t * .012f, -.012f, 0), new(.075f, .044f, .060f), 0, .1f, new(1.2f), 14); }
    }, 1) { Casts = 0b0011 };
    /// <summary>A stump with its bark and its rings. The middle ring is a little like a nose.</summary>
    public static readonly House Butt = new("tanuki-stump", (m, fine, _) =>
    {
        m.Sheet(Looks.Damp, (u, v) => { float a = u * Tau, root = Pow(1 - v, 4) * (.10f + .10f * Pow(Max(0, Sin(a * 2.5f + .7f)), 2)), r = .235f + root + .014f * Sin(a * 13) + .008f * Sin(a * 29 + v * 5); return new(Cos(a) * r, -.10f + v * .52f + .018f * Sin(a * 2), Sin(a) * r); }, 90, 18, Vector3.UnitY, (u, v) => new(u * 1.6f, v * .5f), (u, v) => new(new Vector3(.62f, .52f, .42f) * (.7f + .35f * Abs(Sin(u * Tau * 6.5f))), 1), (u, v, n) => { float a = u * Tau; return Vector3.Dot(n, new(Cos(a), .1f, Sin(a))) < 0 ? -n : n; });
        m.Sheet(Looks.Hinoki, (u, v) => { float a = u * Tau, r = v * (.240f + .014f * Sin(a * 13)); return new(Cos(a) * r, .42f + .018f * Sin(a * 2) * v + .0025f * Sin(v * 80), Sin(a) * r); }, 90, 22, Vector3.UnitY, (u, v) => new(Cos(u * Tau) * v * .24f, Sin(u * Tau) * v * .24f), (u, v) => new(new Vector3(.80f, .60f, .40f) * (.62f + .38f * Abs(Sin(v * 27 + .3f * Sin(u * 12)))), 1), (_, _, n) => n.Y < 0 ? -n : n);
        fine.Stone(Looks.Black, new(.02f, .424f, .01f), new(.052f, .020f, .040f), 0, .1f, null, 14); foreach (int s in (int[])[-1, 1]) for (int i = 0; i < 3; i++) fine.Tube(Looks.Black, [new(.02f + s * .03f, .428f, .012f * (i - 1) + .01f), new(.02f + s * .13f, .432f, .034f * (i - 1) + .01f)], _ => .0012f, null, 4);
    }, 1) { Casts = 0b0011 };
    /// <summary>What stays when he is bound: the kettle on your shelf, small and warm.</summary>
    public static void Shelf(Maker m) { var keep = m.At; m.At = Matrix4x4.CreateScale(.62f) * Matrix4x4.CreateTranslation(0, .055f, 0) * keep; Things.TeaKettle(m); m.At = keep; }

    public static IEnumerable<House> All => [Body, Skull, Hat, Towel, Brush, Leaf, Sign_, Pot, Butt];
    public static IEnumerable<Action> Parts() { foreach (var h in All) { var one = h; yield return () => { while (one.Ahead()) { } }; } foreach (var part in TanukiSight.Parts()) yield return part; }
    public static void Solids(Plan plan) { for (int i = 0; i < Six; i++) plan.Post(At(i), .24f, 1.0f); }
    // Every plant of the island asks these two, and nearly all of them stand far away.
    private static readonly Lazy<(float X, float Z, float Far)> Round = new(() => { Vector3[] all = [.. Enumerable.Range(-1, Six + 2).Select(At), On(Post.S, Post.Side), On(Stump.S, Stump.Side), On(Stump.S, Stump.Side / 2)]; var mid = all.Aggregate((a, b) => a + b) / all.Length; return (mid.X, mid.Z, all.Max(q => Exact.Far(q, mid)) + 2.5f); });
    private static bool Away(Vector3 p) { var (mx, mz, far) = Round.Value; float x = p.X - mx, z = p.Z - mz; return x * x + z * z > far * far; }
    public static bool Clear(Vector3 p) { if (Away(p)) return false; var (s, _) = Roadside.Along(Road, p); if (s is < 355 or > 460) return false; for (int i = -1; i <= Six; i++) if (Exact.Far(p, At(i)) < 1.5f) return true; return Exact.Far(p, On(Post.S, Post.Side)) < 1.6f || Exact.Far(p, On(Stump.S, Stump.Side)) < 2.2f || Exact.Far(p, On(Stump.S, Stump.Side / 2)) < 2.4f; }
    public static bool Trodden(Vector3 p) { if (Away(p)) return false; var (s, _) = Roadside.Along(Road, p); if (s is > 448 and < 458) return Exact.Far(p, On(Stump.S, Stump.Side)) < 1.5f; if (s is < 362 or > 380) return false; for (int i = -1; i <= Six; i++) if (Exact.Far(p, At(i)) < .8f) return true; return false; }
}
