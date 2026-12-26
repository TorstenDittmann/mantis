using System.Numerics;
using Mantis.Rendering;
using static System.MathF;

namespace MantisProject.Homes;

/// <summary>
/// The two leaves of paper beside the open door of the hut. The wind has torn them. One pulls the old paper off, brushes on paste, lays a new sheet on and sprays it, and it tightens while one looks.
/// By night one then sees on it who comes by with a light, before one opens: only the shadow, since nobody stands there.
/// </summary>
internal static class OwnDoor
{
    private const float Ken = Mountain.Hermit.Ken, Z = Mountain.Hermit.Z, F = Mountain.Hermit.F, High = Mountain.Hermit.Lintel - F - .07f, Wide = .885f, Board = .34f, Foot = F + .028f + Board, Rise = High - .045f - Board; public const int Steps = 8;
    private static float Dice(int k) => Maker.Dice(k, 2570);
    private static (float X, float Z) Leaf(int k) => k == 0 ? (.03f, .03f) : (.885f, -.015f); private static Farmhouse.Bay Front => Farmhouse.Front(.5f * Ken, Z);
    /// <summary>The middle of a leaf, from which it is drawn.</summary>
    public static Vector3 Middle(int k) => Front.On(Leaf(k).X + Wide / 2, Foot + Rise / 2, Leaf(k).Z);

    private static readonly Look White = new("washi", new Wear(.03f, 0) { Uneven = .15f, Thin = new(.62f, .56f, .46f), Both = true, Tint = new(1.18f, 1.17f, 1.12f, .5f) });
    private static void Moved(Maker m, int k, Action make) { m.At = Matrix4x4.CreateTranslation(-Middle(k)); make(); m.At = Matrix4x4.Identity; }
    private static House[] Two(string id, Action<Maker, int> make) => [.. Enumerable.Range(0, 2).Select(k => new House(id + k, (m, _, _) => Moved(m, k, () => make(m, k)), 1))];

    /// <summary>Where the dog was shut in it wanted out. The paper above the marks of its claws was new once, and closed with a blossom.</summary>
    private static void Blossom(Maker m, int k) { if (k > 0) return; m.Sheet(Looks.Sheet, (u, v) => Front.On(.045f + u * .79f, F + .39f + v * .17f, .010f - .012f), 8, 3, -Front.Out, (u, v) => new(u * .8f, v * .2f), (_, _) => new(1.35f, 1.33f, 1.26f, 1)); m.Sheet(Looks.Sheet, (u, v) => { float a = u * Tau, r = v * .046f * (1 + .30f * Cos(a * 5)); return Front.On(.40f + r * Cos(a), F + .485f + r * Sin(a), -.0045f); }, 40, 2, -Front.Out, (u, v) => new(u * .1f, v * .1f), (_, _) => new(1.7f, 1.62f, 1.5f, 1)); }
    /// <summary>The frames of thin bars. They stay.</summary>
    public static readonly House[] Frames = Two("own-frame-", (m, k) => Farmhouse.Paper(m, Front, Leaf(k).X, F + .028f, Wide, High, Leaf(k).Z, 3, 6, Board, 1820 + k, 1)),
        Old = Two("own-paper-", (m, k) => { Farmhouse.Paper(m, Front, Leaf(k).X, F + .028f, Wide, High, Leaf(k).Z, 3, 6, Board, 1820 + k, 2); Blossom(m, k); }),
        // Whole fields are gone, and from others the paper hangs down in strips.
        Torn = Two("own-torn-", (m, k) =>
        {
            Blossom(m, k); Vector3 On(float x, float y, float o) => Front.On(Leaf(k).X + .032f + x * (Wide - .064f), Foot + y * Rise, Leaf(k).Z + o); int Of(float u, float v) => (int)(Math.Min(u, .999f) * 4) + 4 * (int)(Math.Min(v, .999f) * 7); bool Hole(int c) => Dice(c + k * 40 + 1) < .34f; bool Hangs(int c) => Hole(c) && Dice(c + k * 40 + 90) < .6f;
            m.Sheet(Looks.Paper, (u, v) => On(u, v, -.006f + .004f * Maker.Wave(u * 6, v * 9 + k, 2571)), 64, 112, -Front.Out, (u, v) => new(u * Wide + k, v * Rise), (u, v) => new(new Vector3(.86f, .78f, .62f) * (1 - .22f * Maker.Wave(u * 3 + k, v * 4, 2572)), 1), null,
                (u, v) => { int c = Of(u, v); if (!Hole(c)) return false; float x = u * 4 % 1 - .5f, y = v * 7 % 1 - .5f; return MathF.Max(Abs(x), Abs(y)) < .44f + .07f * Maker.Wave(u * 50, v * 50 + k, 2573); });
            for (int c = 0; c < 28; c++) if (Hangs(c))
            {
                int q = c; float x0 = (c % 4 + .12f) / 4, y0 = (c / 4 + .96f) / 7, w = .10f + .09f * Dice(c + 150 + k * 40), l = .06f + .09f * Dice(c + 200 + k * 40);
                m.Sheet(Looks.Paper, (u, v) => On(x0 + u * w * (1 - .5f * v * Dice(q + 250)), y0 - v * l, -.008f - .05f * v * v * (.4f + Dice(q + 300)) - .012f * Sin(u * 5 + q)), 6, 10, -Front.Out, (u, v) => new(u * .15f, v * .15f), (_, _) => new(.80f, .72f, .57f, 1));
            }
        }),
        // It sags between the bars as long as it is wet with paste. Drawn flatter and flatter it becomes tight.
        New = Two("own-new-", (m, k) => m.Sheet(White, (u, v) => { float x = u * 4 % 1, y = v * 7 % 1, sag = Pow(Max(0, Sin(PI * x) * Sin(PI * y)), .7f) * (.6f + .4f * Dice((int)(u * 3.99f) + 4 * (int)(v * 6.99f) + 400)) + .5f * Maker.Wave(u * 9, v * 14 + k, 2574) * Sin(PI * u) * Sin(PI * v); return Front.On(Leaf(k).X + .032f + u * (Wide - .064f), Foot + v * Rise, Leaf(k).Z - .006f - .020f * sag); }, 48, 84, -Front.Out, (u, v) => new(u * Wide + k * .7f, v * Rise), (_, _) => Vector4.One));
    /// <summary>What one has bought: a roll of paper, a pot of paste and a brush, on the boards before the door.</summary>
    public static readonly House Things_ = new("own-roll", (m, _, _) =>
    {
        m.Tube(White, [new(-.44f, .034f, 0), new(.44f, .034f, .02f)], _ => .032f, null, 20, null, 0, true); m.Lash(Looks.Dyed, new(-.1f, .034f, .008f), Vector3.UnitX, .033f, .002f, 2, false); m.Turned(Looks.Jar, new(.18f, 0, .20f), [new(0, .012f), new(.050f, .014f), new(.066f, .060f), new(.070f, .060f), new(.056f, 0), new(0, 0)], null, 24); m.Sheet(Looks.Sheet, (u, v) => new Vector3(.18f + Cos(u * Tau) * v * .060f, .046f + .003f * Sin(u * 20), .20f + Sin(u * Tau) * v * .060f), 24, 4, Vector3.UnitY, (u, v) => new(u * .1f, v * .1f), (_, _) => new(1.1f, 1.04f, .9f, 1));
        m.Box(Looks.Hinoki, new(.15f, .010f, .028f), Matrix4x4.CreateRotationZ(.35f) * Matrix4x4.CreateTranslation(.26f, .078f, .20f), new(.8f)); for (int i = 0; i < 60; i++) { var p = new Vector3(.16f + .03f * Dice(i + 500), .052f, .186f + .028f * Dice(i + 560)); m.Stalk(Looks.Hemp, p + new Vector3(.02f, .012f, 0), p, .0016f, new(.7f), new(0, 0, 0)); }
    }, .5f), Rolls = new("own-paper-stall", (m, _, _) =>
    {
        foreach (int s in (int[])[-1, 1]) foreach (int d in (int[])[-1, 1]) m.Timber(Looks.Cedar, new(s * .30f, 0, d * .14f), new(s * .28f, .42f, d * .13f), .035f, .035f, Vector3.UnitX, new(.7f)); m.Timber(Looks.Cedar, new(-.36f, .43f, 0), new(.36f, .43f, 0), .34f, .028f, Vector3.UnitZ, new(.85f, .78f, .7f)); for (int i = 0; i < 5; i++) { float y = i < 3 ? .478f : .535f, z = i < 3 ? -.07f + i * .07f : -.035f + (i - 3) * .07f, o = .02f * (Dice(i + 620) - .5f); m.Tube(White, [new(-.31f + o, y, z), new(.31f + o, y, z)], _ => .033f, null, 18, null, 0, true); m.Lash(Looks.Dyed, new(o, y, z), Vector3.UnitX, .034f, .002f, 2, false); }
        Priced(m, new(.46f, 0, -.05f), "八文");
    }, 1);
    internal static void Priced(Maker m, Vector3 at, string price) { m.Log(Looks.Cedar, at - new Vector3(0, .2f, 0), at + new Vector3(0, 1.02f, 0), .018f, .015f, default, new(.8f), .05f, 8); m.Timber(Looks.Hinoki, at + new Vector3(0, 1.0f - Max(.34f, price.Length * .115f + .05f), .024f), at + new Vector3(0, 1.0f, .024f), .17f, .014f, Vector3.UnitX, new(1.05f, .95f, .8f), .002f); Brushed.Write(m, price, at + new Vector3(0, .91f, .033f), new(.085f, 0, 0), new(0, -.10f, 0), .13f); }

    /// <param name="torn">Whether the wind has been here.</param>
    /// <param name="tight">From 1 for a sheet that was just laid on to 0 when it has dried.</param>
    public static void Draw(Canvas canvas, Matrix4x4 here, int done, bool torn, float tight)
    {
        for (int k = 0; k < 2; k++)
        {
            int one = Math.Clamp(done - k * 4, 0, 4); var at = Matrix4x4.CreateTranslation(Middle(k)) * here; Frames[k].Draw(canvas, at); if (one == 0) (torn ? Torn : Old)[k].Draw(canvas, at); if (one >= 3) New[k].Draw(canvas, Matrix4x4.CreateScale(1, 1, one == 3 ? 1 : done == k * 4 + 4 ? float.Lerp(.05f, 1, tight) : .05f) * at, moves: one < 4 || tight > 0);
        }
    }
    /// <summary>Whether a lamp in the room shines on paper there, or through an empty frame.</summary>
    public static bool Papered(int done, int k) => done < k * 4 + 1 || done >= k * 4 + 3;

    // ---------------------------------------------------------------- who comes by

    /// <summary>An outline out of simple shapes. A lamp throws it, so its edge is soft, and one sheet with a grid holds how dark each place is.</summary>
    private sealed class Ink
    {
        private readonly List<Func<Vector2, float>> _shapes = [];
        public void Lump(float x, float y, float w, float h, float turn = 0) { float c = Cos(turn), s = Sin(turn); _shapes.Add(p => { p -= new Vector2(x, y); var q = new Vector2(p.X * c + p.Y * s, p.Y * c - p.X * s) / new Vector2(w / 2, h / 2); float l = q.Length(); return (l - 1) * MathF.Min(w, h) / 2; }); }
        public void Limb(float r0, float r1, params (float X, float Y)[] way) { for (int i = 0; i + 1 < way.Length; i++) { Vector2 a = new(way[i].X, way[i].Y), d = new Vector2(way[i + 1].X, way[i + 1].Y) - a; float t0 = i / (way.Length - 1f), t1 = (i + 1) / (way.Length - 1f); _shapes.Add(p => { float t = Math.Clamp(Vector2.Dot(p - a, d) / d.LengthSquared(), 0, 1); return Vector2.Distance(p, a + d * t) - float.Lerp(r0, r1, float.Lerp(t0, t1, t)); }); } }
        public void Hair(int n, float x, float y, float w, float h, float l, int seed) { for (int i = 0; i < n; i++) { float a = Dice(i + seed) * Tau; Limb(.006f, .001f, (x + Cos(a) * w, y + Sin(a) * h), (x + Cos(a) * (w + l * .7f), y + Sin(a) * (h + l * .5f) - l * .5f)); } }
        public void Box(float x, float y, float w, float h) => _shapes.Add(p => MathF.Max(Abs(p.X - x) - w / 2, Abs(p.Y - y) - h / 2));
        /// <summary>Something turned round an upright line: half its width at each height, from below.</summary>
        public void Turned(float x, float y, params (float R, float Y)[] rows) => _shapes.Add(p => { p -= new Vector2(x, y); if (p.Y < rows[0].Y) return rows[0].Y - p.Y; if (p.Y > rows[^1].Y) return p.Y - rows[^1].Y; for (int i = 0; i + 1 < rows.Length; i++) if (p.Y <= rows[i + 1].Y) return Abs(p.X) - float.Lerp(rows[i].R, rows[i + 1].R, (p.Y - rows[i].Y) / MathF.Max(1e-4f, rows[i + 1].Y - rows[i].Y)); return 1; });
        /// <summary>A closed line that bends softly from one point to the next.</summary>
        public void Drawn(params (float X, float Y)[] corners)
        {
            var line = new List<Vector2>(); int n = corners.Length; Vector2 C(int i) { var (x, y) = corners[(i + n) % n]; return new(x, y); }
            for (int i = 0; i < n; i++) for (int k = 0; k < 7; k++) { float t = k / 7f; Vector2 a = C(i - 1), b = C(i), c = C(i + 1), d = C(i + 2); line.Add(.5f * (2 * b + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t * t + (3 * b - a - 3 * c + d) * t * t * t)); }
            _shapes.Add(p => { float near = 9, side = 1; for (int i = 0, j = line.Count - 1; i < line.Count; j = i++) { Vector2 e = line[j] - line[i], w = p - line[i], o = w - e * Math.Clamp(Vector2.Dot(w, e) / MathF.Max(1e-9f, e.LengthSquared()), 0, 1); near = MathF.Min(near, o.LengthSquared()); bool a = p.Y >= line[i].Y, b = p.Y < line[j].Y, c = e.X * w.Y > e.Y * w.X; if (a == b && b == c) side = -side; } return side * Sqrt(near); });
        }
        /// <summary>Where two shapes meet they run into each other, as a neck into its shoulders.</summary>
        public float At(Vector2 p) { float d = 1; foreach (var shape in _shapes) { float e = shape(p), h = Max(.030f - Abs(d - e), 0) / .030f; d = MathF.Min(d, e) - h * h * .0075f; } return d; }
    }
    private static Lazy<Mesh> Shade(Action<Ink> make) => new(() =>
    {
        const int w = 112, h = 124; const float x0 = -.62f, x1 = .62f, y0 = -.04f, y1 = 1.40f; var ink = new Ink(); make(ink); var points = new List<Vertex>(); var faces = new List<uint>();
        for (int j = 0; j <= h; j++) for (int i = 0; i <= w; i++) { var p = new Vector2(float.Lerp(x0, x1, i / (float)w), float.Lerp(y0, y1, j / (float)h)); float soft = .011f + .010f * p.Y, dark = .90f * Smooth(soft, -soft, ink.At(p)); points.Add(new(new(p, 0), -Vector3.UnitZ, new(.030f, .018f, .012f, dark), default)); }
        for (int j = 0; j < h; j++) for (int i = 0; i < w; i++) { uint a = (uint)(j * (w + 1) + i), b = a + w + 1; if (points[(int)a].Color.W + points[(int)a + 1].Color.W + points[(int)b].Color.W + points[(int)b + 1].Color.W < .004f) continue; faces.AddRange([a, b, b + 1, a, b + 1, a + 1, a, b + 1, b, a, a + 1, b + 1]); }
        return new Mesh([.. points], [.. faces]) { Material = new PbrMaterial(Vector4.One, 0, 1) };
    });
    private static float Smooth(float a, float b, float x) { x = Math.Clamp((x - a) / (b - a), 0, 1); return x * x * (3 - 2 * x); }
    /// <summary>They look to the left. Each is only an outline, a little smaller than it is, since the light stands behind it on the ground.</summary>
    private static readonly Dictionary<string, Lazy<Mesh>> Shades = new()
    {
        ["ape"] = Shade(m => { m.Drawn((-.16f, .84f), (.02f, .90f), (.22f, .82f), (.37f, .60f), (.38f, .36f), (.28f, .20f), (.12f, .20f), (0, .32f), (-.14f, .44f), (-.24f, .62f)); m.Limb(.15f, .11f, (-.10f, .74f), (-.25f, .82f)); m.Lump(-.29f, .85f, .24f, .27f); m.Lump(-.385f, .80f, .14f, .13f); m.Lump(-.33f, .895f, .18f, .055f, -.15f); m.Lump(-.24f, .97f, .12f, .08f, .5f); m.Limb(.10f, .058f, (-.12f, .72f), (-.33f, .46f), (-.33f, .22f), (-.29f, .06f)); m.Lump(-.33f, .045f, .17f, .10f); m.Limb(.105f, .065f, (.24f, .38f), (.08f, .26f), (.18f, .06f)); m.Lump(.12f, .03f, .22f, .07f); m.Hair(330, .08f, .56f, .27f, .28f, .13f, 700); m.Hair(120, -.27f, .87f, .10f, .11f, .07f, 720); m.Hair(120, -.30f, .36f, .07f, .20f, .09f, 740); }),
        ["mill"] = Shade(m => { m.Drawn((.10f, .70f), (.24f, .62f), (.30f, .44f), (.25f, .26f), (.14f, .19f), (.09f, .30f), (.08f, .50f)); m.Drawn((-.02f, .70f), (.08f, .66f), (.12f, .48f), (.10f, .26f), (.02f, .20f), (-.08f, .23f), (-.13f, .36f), (-.12f, .54f), (-.07f, .66f)); m.Limb(.055f, .05f, (0, .66f), (-.04f, .76f));
            m.Lump(-.06f, .80f, .20f, .18f); m.Drawn((-.12f, .84f), (-.20f, .815f), (-.285f, .765f), (-.27f, .745f), (-.19f, .745f), (-.12f, .75f)); m.Drawn((-.17f, .885f), (-.06f, .905f), (.05f, .885f), (.03f, .865f), (-.15f, .865f)); for (int i = 0; i < 26; i++) { float x = -.15f + .19f * i / 25f; m.Limb(.009f, .002f, (x, .875f), (x + (x + .055f) * .55f, .83f), (x + (x + .055f) * 1.0f, .765f - .02f * Dice(i + 60))); }
            m.Limb(.036f, .024f, (-.08f, .60f), (-.17f, .47f), (-.27f, .50f)); for (int i = -1; i < 2; i++) m.Limb(.011f, .004f, (-.27f, .50f), (-.335f, .515f + .035f * i)); foreach (float x in (float[])[-.05f, .07f]) { m.Limb(.052f, .032f, (x, .26f), (x - .035f, .15f), (x + .01f, .04f)); m.Drawn((x + .04f, .05f), (x - .03f, .05f), (x - .13f, .012f), (x - .10f, -.005f), (x + .05f, -.005f)); } }),
        ["lantern"] = Shade(m => { m.Drawn((-.09f, .42f), (.09f, .42f), (.10f, .455f), (.175f, .52f), (.195f, .64f), (.175f, .76f), (.10f, .825f), (.09f, .86f), (-.09f, .86f), (-.10f, .825f), (-.175f, .76f), (-.195f, .64f), (-.175f, .52f), (-.10f, .455f)); for (int i = 0; i < 9; i++) { float y = .50f + i * .035f, r = .197f * Sqrt(1 - Pow((y - .64f) / .235f, 2)); m.Limb(.0055f, .0055f, (-r, y), (r, y)); } m.Limb(.007f, .007f, (-.08f, .86f), (-.075f, .97f), (0, 1.02f), (.075f, .97f), (.08f, .86f)); m.Drawn((-.10f, .56f), (-.20f, .55f), (-.27f, .47f), (-.265f, .33f), (-.235f, .27f), (-.205f, .34f), (-.20f, .43f), (-.15f, .48f)); for (int i = 0; i < 12; i++) m.Limb(.006f, .001f, (-.11f + .02f * i, .80f), (-.13f + .024f * i, .90f)); }),
        ["water"] = Shade(m => { m.Drawn((-.02f, .86f), (.07f, .84f), (.13f, .74f), (.12f, .60f), (.13f, .42f), (.17f, .18f), (.24f, .01f), (.05f, -.02f), (-.17f, 0), (-.15f, .18f), (-.13f, .42f), (-.12f, .60f), (-.12f, .76f)); m.Lump(.13f, .62f, .10f, .16f); m.Limb(.038f, .034f, (0, .84f), (-.015f, .92f)); m.Lump(-.025f, .985f, .145f, .185f); m.Lump(.015f, 1.01f, .17f, .17f); m.Limb(.010f, .006f, (-.085f, .965f), (-.108f, .955f));
            m.Drawn((-.02f, 1.09f), (.08f, 1.05f), (.12f, .90f), (.15f, .66f), (.19f, .40f), (.17f, .20f), (.11f, .22f), (.07f, .50f), (.03f, .80f)); for (int i = 0; i < 46; i++) { float x = .03f + .14f * Dice(i + 800); m.Limb(.006f, .001f, (x, .50f), (x + .035f, .26f), (x + .02f + .06f * (Dice(i + 880) - .3f), .06f + .16f * Dice(i + 960))); }
            m.Limb(.040f, .022f, (-.06f, .76f), (-.17f, .70f), (-.16f, .86f)); m.Drawn((-.08f, .77f), (-.19f, .74f), (-.21f, .62f), (-.20f, .50f), (-.12f, .49f), (-.09f, .62f)); m.Drawn((-.20f, .93f), (-.15f, .955f), (-.10f, .93f), (-.10f, .895f), (-.20f, .895f)); for (int i = 0; i < 9; i++) m.Limb(.0035f, .0025f, (-.193f + i * .0115f, .90f), (-.193f + i * .0115f, .865f)); }),
        ["tengu"] = Shade(m => { m.Drawn((-.05f, .93f), (.06f, .92f), (.15f, .84f), (.17f, .66f), (.13f, .52f), (.20f, .34f), (.19f, .22f), (.06f, .20f), (.02f, .30f), (-.03f, .20f), (-.15f, .21f), (-.17f, .34f), (-.10f, .52f), (-.14f, .68f), (-.12f, .85f)); m.Lump(-.03f, 1.00f, .165f, .19f); m.Drawn((-.09f, 1.03f), (-.18f, 1.030f), (-.30f, 1.045f), (-.325f, 1.025f), (-.29f, 1.005f), (-.18f, .990f), (-.10f, .985f)); m.Hair(60, 0, .98f, .06f, .08f, .11f, 1500); m.Drawn((-.09f, .93f), (-.10f, .84f), (-.06f, .76f), (-.03f, .90f));
            m.Drawn((-.075f, 1.085f), (-.07f, 1.145f), (.005f, 1.15f), (.01f, 1.09f)); foreach (float x in (float[])[-.09f, .11f]) { m.Limb(.032f, .026f, (x, .24f), (x, .12f)); m.Box(x - .015f, .108f, .19f, .022f); foreach (float t in (float[])[-.055f, .035f]) m.Box(x - .015f + t, .05f, .022f, .10f); }
            for (int i = 0; i < 11; i++) { float t = i / 10f, a = 1.05f - 2.35f * t, l = .30f + .16f * Sin(t * 2.6f); Vector2 root = new(.13f + .03f * t, .84f - .16f * t), tip = root + new Vector2(Cos(a), Sin(a)) * l + new Vector2(.06f, 0); m.Limb(.034f, .008f, (root.X, root.Y), ((root.X + tip.X) / 2 + .02f, (root.Y + tip.Y) / 2 + .03f * (1 - t)), (tip.X, tip.Y)); } m.Limb(.045f, .026f, (-.08f, .80f), (-.20f, .66f), (-.15f, .56f)); m.Limb(.011f, .011f, (-.15f, .02f), (-.155f, .95f)); }),
        ["lord"] = Shade(m => { m.Drawn((-.09f, .86f), (.09f, .86f), (.17f, .78f), (.15f, .60f), (.12f, .52f), (.21f, .36f), (.24f, .26f), (.10f, .24f), (0, .28f), (-.10f, .24f), (-.24f, .26f), (-.21f, .36f), (-.12f, .52f), (-.15f, .60f), (-.17f, .78f)); foreach (int q in (int[])[-1, 1]) { m.Drawn((q * .13f, .86f), (q * .25f, .83f), (q * .295f, .60f), (q * .275f, .575f), (q * .17f, .60f)); m.Drawn((q * .05f, .28f), (q * .18f, .28f), (q * .17f, .14f), (q * .20f, .0f), (q * .06f, .0f), (q * .08f, .14f)); }
            m.Lump(0, .95f, .19f, .20f); m.Drawn((0, 1.135f), (.10f, 1.10f), (.135f, 1.02f), (.23f, .93f), (.24f, .885f), (.13f, .90f), (0, .94f), (-.13f, .90f), (-.24f, .885f), (-.23f, .93f), (-.135f, 1.02f), (-.10f, 1.10f)); foreach (int q in (int[])[-1, 1]) m.Drawn((q * .02f, 1.045f), (q * .10f, 1.09f), (q * .165f, 1.19f), (q * .165f, 1.34f), (q * .145f, 1.20f), (q * .085f, 1.125f), (q * .01f, 1.09f)); m.Limb(.008f, .003f, (0, 1.13f), (0, 1.17f)); m.Limb(.012f, .009f, (.44f, .33f), (.20f, .40f), (-.14f, .53f), (-.24f, .58f)); m.Lump(-.10f, .515f, .02f, .075f, .35f); }),
        ["satori"] = Shade(m => { m.Drawn((-.10f, .74f), (.04f, .76f), (.18f, .66f), (.25f, .46f), (.23f, .24f), (.12f, .14f), (-.04f, .14f), (-.13f, .26f), (-.17f, .46f)); m.Limb(.10f, .09f, (-.02f, .68f), (-.13f, .79f)); m.Lump(-.15f, .82f, .23f, .25f); m.Lump(-.24f, .775f, .12f, .11f); m.Lump(-.10f, .90f, .07f, .09f, .4f); m.Limb(.055f, .030f, (-.10f, .60f), (-.27f, .40f), (-.25f, .20f), (-.29f, .13f)); foreach (float x in (float[])[-.04f, .13f]) { m.Limb(.065f, .050f, (x, .22f), (x - .03f, .05f)); m.Lump(x - .07f, .025f, .15f, .06f); } m.Hair(260, .03f, .45f, .19f, .29f, .13f, 1100); m.Hair(110, -.14f, .83f, .10f, .11f, .08f, 1300); m.Hair(60, -.20f, .42f, .07f, .16f, .07f, 1400); }),
        ["sarugami"] = Shade(m => { m.Drawn((-.08f, .72f), (.05f, .70f), (.17f, .56f), (.22f, .36f), (.17f, .24f), (.04f, .24f), (-.05f, .34f), (-.10f, .52f)); m.Limb(.075f, .07f, (-.03f, .66f), (-.13f, .76f)); m.Lump(-.16f, .80f, .20f, .22f); m.Lump(-.255f, .755f, .11f, .09f); m.Lump(-.11f, .80f, .05f, .075f); m.Lump(-.21f, .86f, .12f, .04f, -.15f); m.Limb(.046f, .024f, (-.05f, .60f), (-.24f, .46f), (-.31f, .28f), (-.35f, .24f)); foreach (float x in (float[])[0, .15f]) { m.Limb(.062f, .038f, (x, .30f), (x - .10f, .16f), (x - .02f, .04f)); m.Lump(x - .07f, .02f, .15f, .05f); } m.Limb(.024f, .012f, (.18f, .30f), (.36f, .27f), (.46f, .42f), (.42f, .58f), (.36f, .60f)); m.Hair(150, .05f, .47f, .11f, .21f, .08f, 1600); m.Hair(70, -.15f, .80f, .09f, .10f, .06f, 1700); }),
    };
    /// <summary>Somebody with a hat of straw, for all others.</summary>
    private static readonly Lazy<Mesh> Somebody = Shade(m => { m.Drawn((-.04f, .88f), (.05f, .87f), (.14f, .76f), (.14f, .56f), (.17f, .34f), (.20f, .16f), (.02f, .13f), (-.16f, .16f), (-.14f, .36f), (-.12f, .58f), (-.12f, .76f)); m.Lump(-.01f, .93f, .15f, .17f); m.Drawn((0, 1.10f), (.14f, 1.02f), (.27f, .915f), (.26f, .895f), (0, .925f), (-.26f, .895f), (-.27f, .915f), (-.14f, 1.02f)); m.Limb(.045f, .03f, (-.05f, .74f), (-.17f, .60f), (-.19f, .66f)); m.Drawn((-.06f, .76f), (-.17f, .66f), (-.18f, .50f), (-.10f, .46f), (-.06f, .56f)); m.Limb(.010f, .010f, (-.19f, .0f), (-.19f, 1.02f)); foreach (float x in (float[])[-.07f, .08f]) { m.Limb(.036f, .028f, (x, .17f), (x, .03f)); m.Lump(x - .03f, .015f, .13f, .04f); } });
    public static House[] Pieces => [.. Frames, .. Old, .. Torn, .. New, Things_, Rolls, Shine];

    /// <summary>From one side to the paper, down to the step, up again, and back. Ticks.</summary>
    public const int Comes = 250, Bends = 330, Lays = 370, Rises = 430, Goes = 700; private static float Ease(float a, float b, float t) { t = Math.Clamp((t - a) / (b - a), 0, 1); return t * t * (3 - 2 * t); }
    public static Vector3 Stands(float t) => new(.5f * Ken + .80f + 2.6f * (1 - Ease(0, Comes, t) + Ease(Rises + 20, Goes, t)), F - .06f, Z + .66f);
    /// <summary>The light of a lamp that stands outside, as it comes through the paper into the room. The bars before the paper keep some of it.</summary>
    private static readonly House Shine = new("own-shine", (m, _, _) => { for (int k = 0; k < 2; k++) { int one = k; m.Sheet(Looks.Lit, (u, v) => Front.On(Leaf(one).X + .032f + u * (Wide - .064f), Foot + v * Rise, Leaf(one).Z - .0085f) - Middle(0), 72, 84, -Front.Out, (u, v) => new(u * Wide, v * Rise), (u, v) => { float x = Leaf(one).X + .032f + u * (Wide - .064f) - .86f, y = v * Rise - .20f, bars = 1 - .34f * Exp(-Pow((Abs(u * 4 - Round(u * 4))) / .055f, 2)) * (u is > .1f and < .9f ? 1 : 0) - .34f * Exp(-Pow((Abs(v * 7 - Round(v * 7))) / .065f, 2)) * (v is > .05f and < .95f ? 1 : 0); return new(new Vector3(1, .62f, .30f) * (bars * (.10f + 1.0f * Exp(-(x * x + y * y) * 1.5f)) * (1 - .10f * Maker.Wave(u * 7 + one, v * 9, 2575))), 1); }); } }, 1.4f) { Throws = false, Layers = 1 << 5 };
    public static void Night(Canvas canvas, Matrix4x4 here, string who, float t)
    {
        var p = Stands(t); float bow = Ease(Bends - 50, Lays - 20, t) * (1 - Ease(Lays + 20, Rises, t)), walks = Math.Clamp(Ease(0, 40, t) * (1 - Ease(Comes - 30, Comes, t)) + Ease(Rises + 20, Rises + 60, t), 0, 1), flicker = 1 + .05f * Sin(canvas.Time * 8.3f) + .03f * Sin(canvas.Time * 19), shines = Ease(0, 70, t) * (1 - Ease(Goes - 90, Goes, t));
        Shine.Draw(canvas, Matrix4x4.CreateTranslation(Middle(0)) * here, RenderPass.Color, light: Homestead.Glow(canvas) * 1.1f * flicker * shines); canvas.Lights.Add(LocalLight.Point(Vector3.Transform(new Vector3(.5f * Ken + .86f, F + .8f, Z - .45f), here), new Vector3(1, .60f, .28f) * (.16f * flicker * shines), 4) with { Scatter = 0 });
        // Outside the lamp stands on the ground, and nobody beside it.
        canvas.Lights.Add(LocalLight.Point(Vector3.Transform(p + new Vector3(.10f, .30f, 1.75f), here), new Vector3(1, .62f, .30f) * (.55f * flicker * shines), 5) with { Scatter = .5f }); if (Vector3.Transform(canvas.Eye, Undo(here)).Z > Z) return;
        // It turns its face back to where it came from when it goes. The nearer to the paper, the smaller and sharper: this one walks close by.
        float turn = t > Rises + 10 ? PI : 0, large = 1.18f; var pose = Matrix4x4.CreateScale(large * (1 + .06f * bow), large * (1 - .20f * bow), 1) * Matrix4x4.CreateRotationZ(.42f * bow + .035f * walks * Sin(t * .16f)) * Matrix4x4.CreateRotationY(turn) * Matrix4x4.CreateTranslation(p.X, F + .02f + .03f * walks * Abs(Sin(t * .16f)), Z - .032f);
        canvas.Scene.Batches.Add(new(Shades.GetValueOrDefault(who, Somebody).Value, [new(pose * here, new(1, 1, 1, shines))]) { Id = "own-shade", Passes = RenderPass.Transparent });
    }
    private static Matrix4x4 Undo(Matrix4x4 m) => Matrix4x4.Invert(m, out var back) ? back : Matrix4x4.Identity;
}
