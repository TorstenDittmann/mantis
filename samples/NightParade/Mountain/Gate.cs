using System.Numerics;
using Mantis.Rendering;
using MantisProject.Homes;
using MantisProject.Island;
using static System.MathF;
using static MantisProject.Homes.Things;

namespace MantisProject.Mountain;

/// <summary>
/// The first gate of the dark mountain. Its posts are alive: two cedars stood beside a gate, and in a few hundred years they have swallowed the beams. The rope is tied from the mountain side.
/// Nobody lives here. People come alone, hang up a tablet, and ask that it should be the others. Behind the tree hangs what they wrote in earlier years, sorted and read.
/// X runs to the right of whoever comes up, Z down the road to them, and Y is 0 on the ground between the trees.
/// </summary>
internal static class Gate
{
    private const float Tree = 3.5f, Thick = 1.25f, Low = 3.85f, High = 5.05f;
    private static readonly Vector3 At = new(-800, 0, 480); private const float Turn = -.30f;
    private static readonly Vector3 Rack = new(3.95f, 0, 4.7f), Shelf = new(-3.75f, 0, 3.7f), Kept = new(-3.7f, 0, -3.0f); private const float RackTurn = -.55f, ShelfTurn = .42f, KeptTurn = PI + .12f;

    public static Vector3 On(float x, float y, float z) { var (s, c) = SinCos(Turn); return Ground.On(At) + new Vector3(x * c + z * s, y, -x * s + z * c); }
    private static Matrix4x4 Place => Matrix4x4.CreateRotationY(Turn) * Matrix4x4.CreateTranslation(On(0, 0, 0));
    /// <summary>The land under a point, seen from the middle.</summary>
    private static float Land(float x, float z) { var p = On(x, 0, z); return Ground.Height(p.X, p.Z) - On(0, 0, 0).Y; }
    private static (float X, float Z) Local(float x, float z) { var (s, c) = SinCos(Turn); float a = x - At.X, b = z - At.Z; return (a * c - b * s, a * s + b * c); }
    private static float Dice(int k) => Maker.Dice(k, 2210);
    private static float Smooth(float a, float b, float x) { x = Math.Clamp((x - a) / (b - a), 0, 1); return x * x * (3 - 2 * x); }
    /// <summary>A point of something that stands turned at a place of its own.</summary>
    private static Vector3 Of(Vector3 of, float turn, float x, float y, float z) { var (s, c) = SinCos(turn); float a = of.X + x * c + z * s, b = of.Z - x * s + z * c; return new(a, Land(of.X, of.Z) + y, b); }

    /// <summary>Nothing grows where people stand and hang up their tablets.</summary>
    public static bool Tended(Vector3 p) { var (x, z) = Local(p.X, p.Z); return Abs(x) < 5.6f && z is > -5.2f and < 6.6f || Abs(x) < 1.5f && Abs(z) < 11; }
    /// <summary>Moss lies between the roots and on the shady side.</summary>
    public static float Moss(float x, float z) { var (a, b) = Local(x, z); float far = Sqrt(a * a + b * b); return far > 16 ? 0 : 1.1f * Smooth(15, 6, far) * Smooth(1.0f, 2.2f, Abs(a)); }

    private static readonly Look Black = new("cedar", new Wear(.5f, .35f, .30f) { Uneven = 1, Relief = 1.8f, Tint = new(.150f, .092f, .080f, 1) }), Post = new("cedar", new Wear(.6f, .5f, .25f) { Uneven = 1, Relief = 1.2f, Tint = new(.56f, .51f, .46f, 1) }), Pale = new("hinoki", new Wear(.28f, .4f) { Uneven = .8f, Tint = new(.82f, .70f, .52f, .15f) }), Fresh = new("hinoki", new Wear(.04f, .1f) { Uneven = .3f, Tint = new(1.05f, .96f, .76f, .15f) }), Weathered = new("cedar", new Wear(.6f, .5f, .15f) { Uneven = 1, Tint = new(.62f, .66f, .74f, .6f) }),
        Straw = new("rope", new Wear(.18f, .3f) { Uneven = .5f, Tint = new(1.15f, .98f, .62f, .25f) }), Mossy = new("fieldstone", new Wear(.4f, .4f, .75f) { Uneven = 1 }, 1, true), Wax = new("washi", new Wear(.05f, 0) { Uneven = .3f, Relief = .2f, Tint = new(1.05f, .95f, .78f, .4f), Thin = new(.30f, .20f, .10f) }), Ink = new("ash", default) { Plain = new(new(.36f, .018f, .010f, 1), 0, .75f) }, Wet = new("ash", default) { Plain = new(new(.24f, .008f, .006f, 1), 0, .08f) }, Red = new("canvas", new Wear(.2f, .2f) { Both = true, Tint = new(.62f, .06f, .035f, .3f) }),
        Bark = new("bark", default) { Own = Woods.OldBark };

    // ---------------------------------------------------------------- the seal of the headman

    /// <summary>A round seal in red: a leaf of the maple is left out of it. It stands on every contract of Momiji, and on one tablet up here. It lies on Z = 0 and looks along Z.</summary>
    public static void Seal(Maker m, Vector3 at, float r, bool back = false)
    {
        static float Leaf(float a) { float best = .20f; foreach (var (where, far, wide) in ((float, float, float)[])[(0, .80f, .20f), (.80f, .76f, .19f), (-.80f, .76f, .19f), (1.62f, .62f, .19f), (-1.62f, .62f, .19f), (2.36f, .42f, .17f), (-2.36f, .42f, .17f), (PI, .74f, .045f), (-PI, .74f, .045f)]) best = Max(best, far * Exp(-Pow((a - where) / wide, 2))); return best; }
        float s = back ? -1 : 1; m.Sheet(Ink, (u, v) => { float a = (u * 2 - 1) * PI, w = r * float.Lerp(Leaf(a), 1 + .018f * Maker.Wave(a * 3, 1, 2211), v); return at + new Vector3(s * Sin(a) * w, Cos(a) * w, 0); }, 132, 3, new(0, 0, s), (u, v) => new(u * .3f, v * .05f), (u, v) => new(Vector3.One * (.75f + .35f * Maker.Wave(u * 21, v * 3, 2212)), 1));
    }
    private static Mesh[]? _seal;
    /// <summary>The seal alone, for the papers on the board in Momiji.</summary>
    public static Mesh[] Stamp { get { if (_seal != null) return _seal; var m = new Maker(); Seal(m, default, .024f, true); return _seal = m.Done(); } }

    // ---------------------------------------------------------------- tablets

    private const float Wide = .176f, Tall = .112f; internal const float Broad = Wide * 1.3f;
    /// <summary>A wish: a small board with a roof, on a red cord. It hangs from the point (0, 0, 0) and its writing looks along Z.</summary>
    private static void Tablet(Maker m, int seed, Look look, bool written = true, float size = 1, bool cord = true, int covered = 9)
    {
        float w = Wide * size, h = Tall * size, top = -.078f * size, foot = top - h, t = .011f; float tone = .78f + .36f * Dice(seed);
        m.Timber(look, new(-w / 2, top - h / 2, 0), new(w / 2, top - h / 2, 0), h, t, Vector3.UnitY, new(tone), .0006f, default, .0012f);
        foreach (int s in (int[])[-1, 1]) { m.Quad(look, new(-w / 2, top, s * t / 2), new(w / 2, top, s * t / 2), new(0, top + h * .30f, s * t / 2), new(0, top + h * .30f, s * t / 2), new(0, 0, s), new(tone, tone, tone, 1), new(0, 0), new(w, 0), new(w / 2, h * .3f), new(w / 2, h * .3f)); if (!m.Coarse) m.Timber(Post, new(s * (w / 2 + .010f), top - .006f, 0), new(0, top + h * .33f, 0), .010f, t + .008f, Vector3.UnitY, new(.8f), .0004f); }
        if (m.Coarse) return; if (cord) foreach (int s in (int[])[-1, 1]) m.Tube(Red, [new(s * .012f, top + h * .20f, t / 2), new(s * .009f, top * .4f, .003f), new(0, 0, 0)], _ => .0016f, new(1.1f, .9f, .8f), 4);
        if (written) { int lines = 3 + (int)(Dice(seed + 1) * 2.9f); float u = h / 7.4f; for (int k = 0; k < lines; k++) Brushed.Scrawl(m, new((.5f * lines - k - .62f) * u * 1.62f, top - h * .08f - (k == lines - 1 ? h * .16f : 0), t / 2 + .0004f), new(u, 0, 0), new(0, -u, 0), seed * 5 + k, Math.Min(covered, k == lines - 1 ? 3 : 4 + (int)(Dice(seed + k + 2) * 1.99f)), .22f); }
    }

    /// <summary>Where the four that one can turn hang: before the others, on a rail of their own.</summary>
    private static Vector3 Nail(int i) => Of(Rack, RackTurn, -.66f + i * .44f, 1.36f, .085f);
    private static void Written(Maker m, int which)
    {
        // The plain side looks at the road. Whoever hung it did not want to be read.
        Tablet(m, 70 + which, which == 3 ? Fresh : which == 2 ? Fresh : Pale, false, 1.30f); var was = m.At; m.At = Matrix4x4.CreateRotationY(which == 3 ? 0 : PI) * was; float w = Wide * 1.3f, h = Tall * 1.3f, top = -.078f * 1.3f, u = h / 7.0f;
        int lines = which switch { 0 => 5, 1 => 3, 2 => 2, _ => 3 }; for (int k = 0; k < lines; k++) Brushed.Scrawl(m, new((.5f * lines - k - .60f) * u * 1.7f + (which == 2 ? .022f : 0), top - h * .07f, .0062f), new(u, 0, 0), new(0, -u, 0), 900 + which * 40 + k, which == 2 ? 5 - 2 * k : 5, .15f);
        if (which == 2) Seal(m, new(-w * .30f, top - h * .66f, .0064f), .0235f); m.At = was;
    }

    /// <summary>Two posts with a narrow roof, three rails, and tablets in layers.</summary>
    private static void Stand(Maker m, Maker fine)
    {
        Put(m, new Vector3(Rack.X, Land(Rack.X, Rack.Z), Rack.Z), RackTurn, q =>
        {
            foreach (int s in (int[])[-1, 1]) { q.Stone(Mossy, new(s * 1.06f, .02f, 0), new(.36f, .24f, .32f), s, .6f, new(.72f), 12); q.Timber(Post, new(s * 1.06f, .06f, 0), new(s * 1.05f, 2.02f, 0), .095f, .095f, Vector3.UnitX, null, .005f, new(0, 0, .012f), .008f); q.Timber(Post, new(s * 1.05f, 1.98f, -.26f), new(s * 1.05f, 1.98f, .26f), .06f, .05f, Vector3.UnitY, null, .003f); }
            foreach (float y in (float[])[1.76f, 1.38f, .98f]) q.Timber(Post, new(-1.16f, y, 0), new(1.16f, y, 0), .055f, .045f, Vector3.UnitY, new(1.1f, 1.06f, 1), .003f, new(0, -.012f, 0), .005f);
            q.Timber(Post, new(-1.36f, 2.14f, 0), new(1.36f, 2.14f, 0), .07f, .07f, Vector3.UnitY, null, .004f);
            foreach (int s in (int[])[-1, 1]) for (int k = 0; k < 3; k++) q.Timber(Weathered, new(-1.42f + .02f * Dice(k), 2.165f - k * .058f, s * (.065f + k * .125f)), new(1.42f - .03f * Dice(k + 3), 2.165f - k * .058f, s * (.065f + k * .125f)), .15f, .022f, new(0, -.42f, s), new Vector3(.62f, .62f, .58f) * (.75f + .4f * Dice(k + s + 9)), .006f, new(0, -.02f, 0), .008f);
            for (int k = 0; k < 22; k++) { int s = k % 2 * 2 - 1; float d = Dice(k + 50) * .30f; q.Stone(Green, new(-1.35f + 2.7f * Dice(k + 70), 2.195f - d * .46f, s * (.03f + d)), new(.12f + .2f * Dice(k + 90), .035f, .10f), Dice(k) * 6, .2f, new(.5f + .4f * Dice(k + 110)), 9); }
        });
        Rows(fine, 0, 3);
    }
    private static void Rows(Maker fine, int from, int to) => Put(fine, new Vector3(Rack.X, Land(Rack.X, Rack.Z), Rack.Z), RackTurn, q =>
    {
        foreach (int rail in (int[])[0, 1]) for (int layer = from; layer < to; layer++) for (int k = 0; k < 9; k++)
        {
            int seed = 100 + rail * 200 + layer * 40 + k; if (Dice(seed + 7) < .20f) continue; float x = -.88f + k * .222f + .10f * (Dice(seed + 8) - .5f) + (layer % 2) * .09f; if (Abs(x) > .93f) continue;
            Put(q, new(x, (rail == 0 ? 1.735f : .955f) - .028f * layer * Dice(seed + 12), .030f + layer * .017f), .20f * (Dice(seed + 9) - .5f), p => Tablet(p, seed, layer == 0 || Dice(seed + 10) > .85f ? Weathered : Dice(seed + 10) < .3f ? Fresh : Pale, layer > 0, 1.42f), .03f, .34f * (Dice(seed + 11) - .5f));
        }
    });

    // ---------------------------------------------------------------- the gate

    /// <summary>How thick the trees are at a height. Below, the roots begin.</summary>
    private static float Body(float y) => Thick * (1.04f * Pow(1 - y / 37, .82f) + .012f) * (1 + .95f * Exp(-y / (Thick * 1.15f)));
    /// <summary>Roots that run out from both trees, over each other and into the ground. Where the road goes they are polished.</summary>
    private static void Roots(Maker m)
    {
        foreach (int s in (int[])[-1, 1]) for (int k = 0; k < 7; k++)
        {
            int seed = 2300 + (s + 1) * 60 + k * 5; float a = (k + .7f * Dice(seed)) * Tau / 7, l = 2.3f + 1.9f * Dice(seed + 1), bend = 1.7f * (Dice(seed + 2) - .5f), r0 = .40f + .20f * Dice(seed + 3); float inward = -s * Cos(a); if (inward > .55f) l *= .52f;
            Vector2 Way(float t) { float b = a + bend * t * t; return new Vector2(s * Tree, 0) + new Vector2(Cos(b), Sin(b)) * (1.05f + l * t); }
            float High(float t) => Land(Way(t).X, Way(t).Y) + (.90f * Pow(1 - t, 2.1f) - .01f - .16f * t * t) + .11f * Sin(t * 7 + seed) * (1 - t); float Fat(float t) => r0 * Pow(1 - t, .75f) + .035f;
            Vector3 P(float u, float v) { float t = v, q = (u - .5f) * PI * 1.5f; var c = Way(t); var d = Vector2.Normalize(Way(t + .02f) - Way(t - .02f)); float r = Fat(t) * (1 + .16f * Abs(Cos(q * 1.5f + v * 2.2f + seed)) - .08f + .12f * Maker.Wave(u * 3 + seed, v * 4, 2214)); return new(c.X - d.Y * Sin(q) * r, High(t) + (Cos(q) - .15f) * r * .85f, c.Y + d.X * Sin(q) * r); }
            bool trodden = inward > .4f; m.Sheet(Bark, P, 12, 18, Vector3.UnitY, (u, v) => new((u - .5f) * 1.5f * r0 * 2.2f + seed * .37f, -v * l / 2.25f), (u, v) => new(Math.Clamp(.45f + .6f * Sin(u * PI), .3f, 1), trodden ? .15f : .62f + .3f * Dice(seed + 4), .05f, 1), (u, v, n) => { var c = Way(v); var o = P(u, v) - new Vector3(c.X, High(v) - .1f, c.Y); return Vector3.Dot(n, o) < 0 ? -n : n; });
        }
    }

    /// <summary>Moss between the roots.</summary>
    private static void Rooted(Maker fine) { for (int k = 0; k < 46; k++) { int s = k % 2 * 2 - 1; float a = Dice(k + 2700) * Tau, r = 1.7f + 1.5f * Dice(k + 2750), x = s * Tree + Cos(a) * r, z = Sin(a) * r; if (Abs(x) < 1.5f) continue; fine.Stone(Green, new(x, Land(x, z) + .01f, z), new(.30f + .35f * Dice(k + 2800), .09f, .26f), a, .3f, new(.5f + .3f * Dice(k + 2850)), 11); } }
    /// <summary>The bark that has grown since the gate was built. Trees shrink before they are gone, and the fourth number says at what distance.</summary>
    private static readonly Lazy<Mesh[]> Grown = new(() => { var m = new Maker(); foreach (int s in (int[])[-1, 1]) { Lip(m, s * Tree, -s, Low, .44f, .32f); Lip(m, s * Tree, -s, High + .12f, .92f, .60f); Lip(m, s * Tree, s, High + .12f, .92f, .60f); } Roots(m); return m.Done(); });

    /// <summary>How the bark has closed round a beam: it swells like a lip, and its fibres flow round the wood as water does round a stone.</summary>
    private static void Lip(Maker m, float tree, float side, float y, float high, float deep)
    {
        float R = Body(y) * .975f; Vector3 P(float u, float v)
        {
            float a = u * Tau, ca = Cos(a), sa = Sin(a), square = 1 / Pow(Pow(Abs(ca), 5) + Pow(Abs(sa), 5), .2f), reach = v * (1 + .16f * Maker.Wave(ca * 1.6f + tree, sa * 1.6f + y, 2213));
            float dz = sa * (deep / 2 * square * .97f + reach * .46f), dy = ca * (high / 2 * square * .97f + reach * (ca > 0 ? .80f : 1.05f)); float swell = .36f * Pow(Max(0, 1 - v), 1.35f) * Smooth(-.02f, .13f, v + .02f) + .030f * Exp(-v * 5) * Sin(a * 7 + y * 3) * v * 4 - .060f * v * v;
            float body = Sqrt(Max(.01f, R * R - dz * dz)); return new(tree + side * (body + swell - (v < .04f ? .10f : 0)), y + dy, dz * (1 + swell * .3f));
        }
        m.Sheet(Bark, P, 60, 16, new(side, 0, 0), (u, v) => { var p = P(u, v); float dy = (p.Y - y) / 1.25f, dz = p.Z, r2 = dy * dy + dz * dz, c2 = high * high * .19f; return new((dz * (1 - Min(.96f, c2 / Max(r2, .001f))) + tree) / 1.12f, -(p.Y + .1f * dy) / 2.25f); }, (_, v) => new(.25f + .75f * Smooth(0, .28f, v), 0, .12f, 1));
    }

    /// <summary>How far the middle of the upper beam hangs below its ends.</summary>
    private const float Sag = -.80f;
    private static void Beams(Maker m, Maker fine)
    {
        // The upper beam comes out on the far sides of both trees. It was cut for a gate without them.
        m.Timber(Black, new(-6.1f, High + .52f, 0), new(6.1f, High + .52f, 0), .62f, .50f, Vector3.UnitY, null, .012f, new(0, Sag, 0), .03f); m.Timber(Black, new(-6.45f, High + .94f, 0), new(6.45f, High + .94f, 0), .26f, .84f, Vector3.UnitY, new(1.35f, 1.25f, 1.2f), .010f, new(0, Sag, 0), .02f);
        m.Timber(Black, new(-Tree, Low, 0), new(Tree, Low, 0), .44f, .32f, Vector3.UnitY, null, .012f, new(0, -.03f, 0), .025f);
        // Between the beams the board with the name of a god. Somebody has scraped it off.
        m.Timber(Black, new(0, Low + .16f, .02f), new(0, High - .16f, .02f), .80f, .07f, Vector3.UnitX, new(1.2f), .006f); foreach (int s in (int[])[-1, 1]) { m.Timber(Black, new(s * .43f, Low + .14f, .05f), new(s * .43f, High - .14f, .05f), .10f, .13f, Vector3.UnitX, null, .004f); m.Timber(Black, new(-.52f, (s < 0 ? Low + .20f : High - .16f), .055f), new(.52f, (s < 0 ? Low + .20f : High - .22f), .055f), .10f, .14f, Vector3.UnitY, null, .004f); }
        for (int k = 0; k < 46; k++) { float x = .52f * (Dice(k + 500) - .5f), y = float.Lerp(Low + .36f, High - .32f, Dice(k + 540)), l = .07f + .16f * Dice(k + 580), a = PI / 2 + .9f * (Dice(k + 620) - .5f); fine.Timber(Weathered, new(x - Cos(a) * l / 2, y - Sin(a) * l / 2, .0565f), new(x + Cos(a) * l / 2, y + Sin(a) * l / 2, .0565f), .010f + .018f * Dice(k + 660), .003f, new Vector3(-Sin(a), Cos(a), 0), new(.22f + .22f * Dice(k + 700)), .0006f); }
        // Moss and needles have the upper beam for themselves.
        for (int k = 0; k < 26; k++) { float x = -6.2f + 12.4f * Dice(k + 740), t = x / 6.45f; if (Abs(Abs(x) - Tree) < 1.3f) continue; (k % 3 == 0 ? m : fine).Stone(Green, new(x, High + 1.07f + Sag * (1 - t * t), .56f * (Dice(k + 780) - .5f)), new(.34f + .46f * Dice(k + 820), .075f, .20f + .18f * Dice(k + 860)), Dice(k) * 6, .2f, new(.5f + .4f * Dice(k + 900)), 10); }
        // The sill: one long stone, hollowed in the middle by those who turned round here.
        m.Slab(Mossy, new(0, -.07f, .05f), new(2.5f, .40f, .80f), .02f, new(.86f, .85f, .82f), 7, p => .20f * Exp(-Pow(p.X * 2.1f, 2) - Pow((p.Z - .20f) * 2.2f, 2)), 48);
    }
    private static readonly Look Green = new("fieldstone", new Wear(.3f, 0, 1) { Tint = new(.40f, .52f, .22f, .5f) }, .4f, true);

    /// <summary>The rope hangs behind the beam, goes round both trees and is tied where only the mountain sees it.</summary>
    private static Vector3 Hangs(float t) => new(t * 2.55f, 3.46f - .52f * (1 - t * t), -.60f - .10f * (1 - t * t));
    /// <summary>A rope of three strands that run round each other, each in a straw of its own.</summary>
    private static void Laid(Maker m, Func<float, Vector3> way, Func<float, float> fat, float turns, int steps)
    {
        if (m.Coarse) { m.Tube(Straw, [.. Enumerable.Range(0, 17).Select(i => way(i / 16f))], t => fat(t), new(.86f, .82f, .80f), 5); return; } // From afar, and for its shadow, it is one strand.
        for (int k = 0; k < 3; k++)
        {
            int own = k; m.Tube(Straw, [.. Enumerable.Range(0, steps + 1).Select(i =>
            {
                float t = i / (float)steps, a = t * turns * Tau + own * Tau / 3; var on = Vector3.Normalize(way(t + .004f) - way(t - .004f)); var aside = Vector3.Normalize(Vector3.Cross(on, Vector3.UnitY)); var up = Vector3.Cross(aside, on);
                return way(t) + (aside * Cos(a) + up * Sin(a)) * fat(t) * .50f;
            })], t => fat(t) * .58f, own switch { 0 => new(1.10f, 1.06f, 1.0f), 1 => new(.86f, .82f, .80f), _ => new(.66f, .60f, .62f) }, 9);
        }
    }
    private static void Rope(Maker m, Maker fine)
    {
        float Fat(float t) => .090f + .185f * Pow(Max(0, Sin(PI * t)), .7f); Laid(m, t => Hangs(t * 2 - 1), Fat, 5, 60);
        for (int k = 0; k < 90; k++) { float t = Dice(k + 300) * 2 - 1, a = k * 2.4f, r = Fat(t / 2 + .5f) * .96f; var o = new Vector3(0, Cos(a), Sin(a)); var p = Hangs(t) + o * r; fine.Stalk(Looks.Straw, p, p + o * (.06f + .09f * Dice(k + 720)) + new Vector3(.16f * (Dice(k + 1140) - .3f), -.04f, 0), .010f, new(1.05f, .90f, .58f)); }
        foreach (int s in (int[])[-1, 1])
        {
            for (int turn = 0; turn < 2; turn++) { float r = Body(3.35f) + .09f; int k = turn; Laid(m, t => { float a = t * Tau; return new Vector3(s * Tree + Sin(a) * r, 3.26f + k * .21f + .05f * Cos(a) * (k * 2 - 1), -Cos(a) * r); }, _ => .125f, 11, 66); }
            // The knot, with two ends that nobody has cut.
            var knot = new Vector3(s * (Tree - .25f), 3.36f, -Thick * 1.0f - .13f); for (int k = 0; k < 3; k++) { float tilt = -.7f + .7f * k; m.Tube(Straw, [.. Enumerable.Range(0, 19).Select(i => { float a = i / 18f * Tau; return knot + new Vector3(Cos(a) * .22f * Cos(tilt), Sin(a) * .25f, -.07f + .07f * Sin(a * 2 + k) + Cos(a) * .22f * Sin(tilt)); })], _ => .075f, null, 10, (t, q) => 1 + .15f * Sin(q * 3 + t * 30)); }
            foreach (float x in (float[])[-.09f, .10f]) { m.Tube(Straw, [knot + new Vector3(x * .5f, -.08f, -.06f), knot + new Vector3(x, -.42f, -.10f), knot + new Vector3(x * 1.4f, -.80f - x, -.05f)], t => .070f - .010f * t, null, 10, (t, q) => 1 + .15f * Sin(q * 3 + t * 40)); for (int k = 0; k < 26; k++) { var end = knot + new Vector3(x * 1.4f, -.78f - x, -.05f); fine.Stalk(Looks.Straw, end + new Vector3(.03f * (Dice(k) - .5f), 0, .03f * (Dice(k + 30) - .5f)), end + new Vector3(.14f * (Dice(k + 60) - .5f), -.22f - .12f * Dice(k + 90), .14f * (Dice(k + 120) - .5f)), .004f, new(.9f, .82f, .62f)); } }
        }
        foreach (float t in (float[])[-.55f, 0, .55f]) { var top = Hangs(t) - new Vector3(0, Fat(t / 2 + .5f) * .8f, 0); for (int k = 0; k < 34; k++) { float a = k * 2.4f, r = .085f * Sqrt(Dice(k + 200)); fine.Stalk(Looks.Straw, top + new Vector3(Cos(a) * r * .6f, 0, Sin(a) * r * .6f), top + new Vector3(Cos(a) * r * 2.3f, -.50f - .14f * Dice(k + 280), Sin(a) * r * 2.3f), .017f, new Vector3(1.0f, .86f, .56f) * (.78f + .4f * Dice(k + 240)), new(0, -.01f, 0)); } m.Lash(Straw, top - new Vector3(0, .09f, 0), Vector3.UnitY, .072f, .020f, 3); }
    }
    private static readonly Look Torn = new("washi", new Wear(.35f, .2f) { Uneven = .7f, Both = true, Tint = new(1.12f, 1.14f, 1.12f, .2f), Thin = new(.40f, .38f, .33f) });
    private static readonly House Strip = new("gate-paper", (m, _, _) => { const float w = .25f; for (int k = 0; k < 4; k++) { float x = (k % 2 - .5f) * w * .62f; int own = k; m.Sheet(Torn, (u, v) => new(x + (u - .5f) * w * (1 - (own == 3 ? .35f * v * u : 0)), -k * w * .98f - v * w * 1.12f, .012f * k * (k % 2 * 2 - 1) + .020f * Sin(u * 3 + k) * v), 5, 5, Vector3.UnitZ, (u, v) => new(u * w + k, v * w), (_, v) => new(Vector3.One * (1.02f - .10f * v), 1)); } }, 1) { Casts = 1 };

    // ---------------------------------------------------------------- what people bring

    /// <summary>The candles: where each stands on the shelf, and how far it has burnt down.</summary>
    private static readonly (float X, float Y, float Z, float Left)[] Candles = [(-1.02f, .60f, -.42f, .9f), (-.74f, .60f, -.50f, .35f), (.36f, .60f, -.46f, .6f), (.95f, .60f, -.38f, .2f), (-.42f, .34f, .16f, .75f), (.62f, .34f, .10f, .5f), (1.12f, .34f, .20f, .95f), (-1.16f, .34f, .14f, .15f), (.12f, .12f, .74f, .55f), (-.70f, .12f, .70f, .3f)];
    private static Vector3 Flame(int i) { var c = Candles[i]; return Of(Shelf, ShelfTurn, c.X, c.Y + .022f + .13f * c.Left, c.Z); }
    private static Matrix4x4 Shelved => Matrix4x4.CreateRotationY(ShelfTurn) * Matrix4x4.CreateTranslation(Shelf with { Y = Land(Shelf.X, Shelf.Z) });

    private static void Steps(Maker m, Maker fine)
    {
        var keep = m.At; var old = fine.At; m.At = Shelved * keep; fine.At = Shelved * old;
        // Three steps of field stone, laid by many people who each brought one.
        void Row(float y, float z, float deep, int seed) { float x = -1.42f; for (int k = 0; x < 1.36f; k++) { float w = .68f + .46f * Dice(seed + k); if (x + w > 1.05f) w = 1.42f - x; m.Slab(Mossy, new(x + w / 2, y - .13f, z + .03f * (Dice(seed + k + 20) - .5f)), new(w - .012f, .26f, deep), .03f * (Dice(seed + k + 40) - .5f), new Vector3(.94f, .98f, 1.10f) * (.62f + .40f * Dice(seed + k + 60)), 9, p => .02f * Exp(-p.X * p.X * 5) + .05f * Maker.Wave(p.X * 3 + k * 7, p.Z * 3 + seed, 2215), 22); x += w; } }
        Row(.60f, -.44f, .50f, 1000); Row(.34f, -.44f, .52f, 1040); Row(.34f, .10f, .54f, 1080); Row(.12f, .66f, .52f, 1120); Row(.10f, .12f, .52f, 1160);
        for (int k = 0; k < Candles.Length; k++) { var c = Candles[k]; float l = .13f * c.Left; fine.Turned(Wax, new(c.X, c.Y, c.Z), [new(0, 0), new(.046f + .02f * (1 - c.Left), .001f), new(.034f, .007f), new(.017f, .012f), new(.0145f, .012f + l * .5f), new(.0155f, .010f + l), new(.009f, .004f + l), new(0, .003f + l)], null, 16, null, .02f); fine.Tube(Looks.Brush, [new(c.X, c.Y + .003f + l, c.Z), new(c.X + .002f, c.Y + .020f + l, c.Z)], _ => .0013f, null, 4); }
        // Old wax has run together under the candles and over the edges, year upon year.
        for (int k = 0; k < Candles.Length; k++) { var c = Candles[k]; float r = .070f + .035f * Dice(k + 1200); fine.Turned(Wax, new(c.X + .015f * (Dice(k + 1220) - .5f), c.Y - .003f, c.Z + .012f), [new(0, 0), new(r, 0), new(r * .97f, .006f), new(r * .72f, .009f), new(r * .5f, .013f), new(0, .014f)], new(.74f, .68f, .58f), 30, null, .012f); }
        for (int k = 0; k < 5; k++) { float x = -1.2f + 2.4f * Dice(k + 1270); bool up = k % 2 == 0; float z = up ? -.188f : .372f, y = up ? .60f : .34f, l = .05f + .10f * Dice(k + 1240); fine.Sheet(Wax, (u, v) => { float w = (.045f * (1 - v) + .009f + .012f * Exp(-Pow((v - .94f) * 9, 2))) * (u * 2 - 1), h = v * (l + .07f); return new(x + w + .010f * Sin(v * 5 + k), h < .06f ? y + .004f : y - (h - .06f), (h < .06f ? z - .055f + h : z + .012f) + .009f * (1 - Pow(u * 2 - 1, 2))); }, 6, 14, new(0, .4f, 1), (u, v) => new(u * .05f, v * .2f), (_, _) => new(.26f, .23f, .18f, 1)); }
        Put(fine, new(-.98f, .60f, -.26f), .3f, q => Rice(q, false)); Put(fine, new(-.30f, .60f, -.40f), 1.3f, q => Rice(q, false)); Put(fine, new(.66f, .60f, -.42f), 0, q => Flask(q, .20f)); Put(fine, new(.56f, .60f, -.28f), 0, q => Cup(q)); Put(fine, new(-.06f, .60f, -.32f), .4f, q => Flask(q, .15f, Looks.Celadon));
        // Shoes: a pair for each child that somebody does not want to lose. None of them has been worn.
        for (int k = 0; k < 3; k++) for (int side = 0; side < 2; side++) Put(fine, new(-.92f + k * .30f + side * .072f, .345f, .20f + .02f * side + .03f * Dice(k + 1300)), PI / 2 + .25f * (Dice(k + 1310) - .5f), q => Sandal(q, .13f + .02f * k));
        foreach (var (x, y, z, r) in ((float, float, float, float)[])[(.22f, .34f, .12f, .034f), (.30f, .34f, .17f, .031f), (.25f, .34f, .22f, .033f), (.262f, .392f, .168f, .030f), (.80f, .12f, .60f, .034f)]) { fine.Stone(Looks.Fruit, new(x, y + r * .8f, z), new(r * 2.1f, r * 1.75f, r * 2.1f), x * 30, 0, new(1.0f, .55f, .20f), 16); fine.Stone(Looks.Leafy, new(x, y + r * 1.62f, z), new(r * 1.1f, r * .2f, r * 1.1f), x * 9, .6f, new(.9f), 8); }
        for (int k = 0; k < 64; k++) { float x = 1.2f * (Dice(k + 1400) * 2 - 1), z = Dice(k + 1470) < .5f ? .30f - .35f * Dice(k + 1540) : .50f + .34f * Dice(k + 1540); fine.Turned(Looks.Brass, new(x, z > .4f ? .122f : .343f, z), [new(.0035f, .0014f), new(.0115f, .0016f), new(.0125f, .0008f), new(.0115f, 0), new(.0035f, 0)], new Vector3(1.15f, .92f, .62f) * (.6f + .7f * Dice(k + 1610)), 12, Quaternion.CreateFromYawPitchRoll(k, .16f * (Dice(k + 1680) - .5f), 0)); }
        Doll(fine, new(1.10f, .60f, -.50f), -.2f, 0); Doll(fine, new(-.55f, .60f, -.60f), .2f, 1); m.At = keep; fine.At = old;
        // Whoever found no room has used the roots of the other tree.
        void Beside(float x, float z, Action<Maker> make, float turn = 0) => Put(fine, new(x, Land(x, z) + .012f, z), turn, make); Beside(1.75f, 2.35f, q => Rice(q, false)); Beside(1.98f, 2.52f, q => Flask(q, .16f)); Beside(5.55f, 2.1f, q => Bowl(q, Looks.Red, .054f, .055f)); Doll(fine, new(2.05f, Land(2.05f, 2.2f), 2.2f), .3f, 2);
    }
    /// <summary>A figure of straw with a strip of cloth, to be taken instead of somebody.</summary>
    private static void Doll(Maker m, Vector3 at, float turn, int kind) => Put(m, at, turn, q =>
    {
        for (int k = 0; k < 54; k++) { float a = k * 2.4f, r = .024f * Sqrt(Dice(k + 1750)); q.Stalk(Looks.Straw, new(Cos(a) * r, .25f + .012f * Dice(k), Sin(a) * r), new(Cos(a) * r * (1.6f + .8f * Dice(k + 1800)) + (k % 2 - .5f) * .035f, .002f, Sin(a) * r * 1.5f), .0046f, new(.96f, .86f, .62f), new(0, 0, .002f)); } for (int k = 0; k < 24; k++) { float a = k * 2.4f, r = .010f * Sqrt(Dice(k + 1850)); q.Stalk(Looks.Straw, new(-.085f - .01f * Dice(k), .155f + Cos(a) * r, Sin(a) * r), new(.085f + .01f * Dice(k + 9), .155f + Cos(a) * r, Sin(a) * r), .0042f, new(.96f, .86f, .62f)); }
        foreach (float y in (float[])[.205f, .115f]) q.Lash(Looks.Rope, new(0, y, 0), Vector3.UnitY, .019f, .0036f, 4); foreach (int s in (int[])[-1, 1]) q.Lash(Looks.Rope, new(s * .072f, .155f, 0), Vector3.UnitX, .011f, .0028f, 3);
        q.Sheet(kind switch { 0 => Looks.Dyed, 1 => Looks.Indigo, _ => Looks.Persimmon }, (u, v) => { float a = (u - .5f) * 4.6f, r = .024f + .012f * v; return new(Sin(a) * r, .172f - .085f * v, Cos(a) * r); }, 18, 6, Vector3.UnitZ, (u, v) => new(u * .11f, v * .08f), null, (u, _, n) => { float a = (u - .5f) * 4.6f; return Vector3.Dot(n, new(Sin(a), 0, Cos(a))) < 0 ? -n : n; });
    }, -.10f);

    /// <summary>What comes on top when a great hunt is near: more bowls, more light, and a third layer of tablets.</summary>
    private static readonly House More = new("gate-more", (_, fine, _) =>
    {
        Rows(fine, 3, 5); var old = fine.At; fine.At = Shelved * old; for (int k = 0; k < 5; k++) Put(fine, new(-1.05f + k * .46f + .1f * Dice(k + 1900), .12f, .62f + .12f * Dice(k + 1910)), k, q => { if (k % 2 == 0) Rice(q, false); else Flask(q, .14f + .05f * Dice(k)); }); Put(fine, new(1.75f, 0, .55f), .4f, q => Bale(q)); Doll(fine, new(.98f, .12f, .55f), 0, 1); Doll(fine, new(.18f, .60f, -.58f), 0, 0); fine.At = old;
    }, 8) { Plain = 14 };

    // ---------------------------------------------------------------- what somebody keeps behind the tree

    private static readonly int[] Many = [9, 24, 13, 4, 17], Struck = [1, 7, 2, 0, 1];
    /// <summary>A pole on two forks. One cord for each village, one tablet under the other, and a stroke of red on those that were heard. The last cord ends in a comb.</summary>
    private static void Sorted(Maker m, Maker fine)
    {
        var at = Kept with { Y = Land(Kept.X, Kept.Z) };
        Put(m, at, KeptTurn, q =>
        {
            foreach (int s in (int[])[-1, 1]) { q.Log(Post, new(s * 1.28f, -.3f, 0), new(s * 1.24f, 1.86f, 0), .052f, .040f, new(.03f, 0, .02f), null, .08f, 10); q.Log(Post, new(s * 1.245f, 1.70f, 0), new(s * 1.36f, 2.08f, .03f), .034f, .022f, default, null, .08f, 8); q.Log(Post, new(s * 1.245f, 1.70f, 0), new(s * 1.14f, 2.06f, -.03f), .030f, .020f, default, null, .08f, 8); }
            q.Log(Post, new(-1.62f, 1.93f, 0), new(1.62f, 1.96f, 0), .042f, .032f, new(0, -.04f, 0), new(1.15f, 1.1f, 1.05f), .07f, 10);
            // Somebody sits here: a stone, polished, with room for a brush.
            q.Slab(Looks.Granite, new(1.0f, .10f, 1.12f), new(.62f, .42f, .46f), .3f, new(.80f), 3.2f, p => .16f * Exp(-p.X * p.X * 8 - p.Z * p.Z * 10), 34);
        });
        Put(fine, at, KeptTurn, q =>
        {
            for (int c = 0; c < 5; c++)
            {
                float x = -1.02f + c * .51f, y = 1.90f; int n = Many[c], red = 0; q.Lash(Looks.Rope, new(x, 1.925f, 0), Vector3.UnitX, .042f, .005f, 3); q.Tube(Looks.Rope, [new(x, y, .040f), new(x, y - .30f - n * .040f, .046f)], _ => .0036f, null, 5);
                // The head of the cord says which village: leaf, wave, peak, snow, bamboo. Momiji has the longest.
                q.Timber(Post, new(x - .075f, y - .13f, .052f), new(x + .075f, y - .13f, .052f), .15f, .018f, Vector3.UnitY, new(1.5f, 1.3f, 1.1f), .001f, default, .002f); Mark(q, new(x, y - .13f, .0625f), c);
                for (int k = 0; k < n; k++) { int seed = 1300 + c * 50 + k; float down = y - .19f - k * .040f; int own = k; Put(q, new(x + .010f * (Dice(seed + 3) - .5f), down, .060f + .0030f * (k % 2) + .010f * Dice(seed + 4)), .06f * (Dice(seed + 5) - .5f), p => { Tablet(p, seed, k < n / 3 ? Weathered : Pale, true, .92f, false, k < n - 1 ? 2 : 9); }, -.10f, .05f * (Dice(seed + 6) - .5f)); bool heard = Struck[c] > 0 && k % Math.Max(1, n / Math.Max(1, Struck[c])) == n / Math.Max(1, Struck[c]) / 2 && red < Struck[c]; if (heard) { red++; float w = Wide * .92f; q.Timber(Ink, new(x - w * .46f, down - .168f, .0815f), new(x + w * .44f, down - .150f, .0815f), .013f, .0016f, Vector3.UnitY, null, .0004f); } }
                if (c == 1) Put(q, new(x, y - .19f - n * .040f - .22f, .055f), 0, p => Hairpiece(p, .105f, new(.8f, .24f, .16f)));
            }
            // The dish of red is not dry.
            q.Turned(Looks.Celadon, new(.36f, .015f, 1.18f), [new(0, .004f), new(.04f, 0), new(.055f, .012f), new(.060f, .024f), new(.056f, .024f), new(.045f, .010f), new(0, .008f)], null, 26); q.Turned(Wet, new(.36f, .015f, 1.18f), [new(0, .010f), new(.047f, .010f), new(.050f, .016f), new(0, .016f)], null, 24); q.Tube(Looks.Bamboo, [new(.31f, .046f, 1.14f), new(.48f, .036f, 1.27f)], _ => .0048f, new(.8f, .7f, .6f), 8, null, 0, true); q.Tube(Ink, [new(.31f, .046f, 1.14f), new(.288f, .040f, 1.123f), new(.270f, .030f, 1.110f)], t => .0062f * (1 - t * .85f), null, 8);
        });
    }
    private static void Mark(Maker m, Vector3 at, int which)
    {
        void Line(params Vector3[] p) => m.Tube(Ink, [.. p.Select(q => at + q)], _ => .0042f, null, 5, null, 0, true); switch (which)
        {
            case 1: Seal(m, at, .052f); break; case 0: for (int k = 0; k < 3; k++) { int row = k; Line([.. Enumerable.Range(0, 13).Select(i => new Vector3(-.05f + i * .0083f, .030f - row * .028f + .009f * Sin(i * 1.05f), 0))]); } break;
            case 2: Line(new(-.052f, -.034f, 0), new(-.012f, .038f, 0), new(.008f, .006f, 0), new(.024f, .026f, 0), new(.052f, -.034f, 0)); break; case 3: for (int k = 0; k < 3; k++) { var (s, c) = SinCos(k * PI / 3 + .52f); Line(new(-c * .046f, -s * .046f, 0), new(c * .046f, s * .046f, 0)); } break;
            default: Line(new(-.018f, -.050f, 0), new(-.012f, .050f, 0)); Line(new(-.013f, .020f, 0), new(.036f, .042f, 0)); Line(new(-.015f, -.006f, 0), new(.040f, .008f, 0)); break;
        }
    }

    // ---------------------------------------------------------------- what is solid, and what one can do

    private static readonly string[] Lines = ["“The house by the bridge has two daughters.”", "“We gave last time.”", "“Not Momiji.”"];
    private static readonly int[] _turned = [int.MinValue / 2, int.MinValue / 2, int.MinValue / 2]; private static bool Turned(ProjectGame w, int i) => w.Fact("gate.turned." + i) != "";

    public static void Solids(Plan plan)
    {
        foreach (int s in (int[])[-1, 1]) plan.Pillars.Add(new(Ground.On(On(s * Tree, 0, 0)), Thick, 37 + 2 * s, Pillar.Trunk)); var clear = new Vector4(1, 1, 1, 0);
        void Box(Vector3 of, float turn, float x, float z, float wide, float high, float deep) { var p = Of(of, turn, x, 0, z); plan.Box(On(p.X, p.Y, p.Z), new(wide, high, deep), Turn + turn, clear); }
        Box(Rack, RackTurn, 0, 0, 2.3f, 2.1f, .28f); Box(Shelf, ShelfTurn, 0, -.44f, 2.9f, .60f, .54f); Box(Shelf, ShelfTurn, 0, .12f, 2.9f, .34f, .56f); Box(Shelf, ShelfTurn, 0, .66f, 2.9f, .12f, .52f); Box(Kept, KeptTurn, 0, 0, 2.7f, 2, .22f); Box(Kept, KeptTurn, 1.0f, 1.12f, .56f, .30f, .42f);
        void Do(string id, Vector3 at, string text, float reach, Func<ProjectGame, bool> when, Action<ProjectGame, Vector3> use) { var p = On(at.X, at.Y, at.Z); plan.Handles.Add(new("gate." + id, p, text, g => use(g, p)) { Reach = reach, When = when }); }
        for (int k = 0; k < 3; k++) { int i = k; Do("turn." + i, Nail(i) - new Vector3(0, .17f, 0), "Turn the tablet", 2.2f, g => !Turned(g, i), (g, p) => { g.Facts["gate.turned." + i] = "1"; _turned[i] = g.Tick; g.Cue("wood", p, .30f); g.Tell(Lines[i], 300); }); }
        Do("take", Nail(2) - new Vector3(0, .17f, 0), "Take it down", 2.2f, g => Turned(g, 2) && g.Tick - _turned[2] > 60 && g.Fact("gate.seal") is "" or "back", (g, p) => { g.Facts["gate.seal"] = "taken"; g.Cue("wood", p, .35f); g.Cue("cloth", p, .4f); });
        Do("hang", Nail(2) - new Vector3(0, .05f, 0), "Hang it back", 2.2f, g => g.Fact("gate.seal") == "taken" && g.Fact("seal.given") == "", (g, p) => { g.Facts["gate.seal"] = "back"; g.Cue("wood", p, .35f); });
        Do("hunter", Nail(3) - new Vector3(0, .17f, 0), "Read the new tablet", 2.2f, g => Settled(g) && g.Fact("gate.hunter") == "", (g, p) => { g.Facts["gate.hunter"] = "1"; g.Cue("wood", p, .25f); g.Tell("“The hunter is not from here.”", 330); });
        Do("sorted", Of(Kept, KeptTurn, -.35f, 1.35f, .10f), "Look at the tablets", 2.6f, g => g.Fact("gate.sorted") == "", (g, p) => { g.Facts["gate.sorted"] = "1"; g.Cue("wood", p, .30f); g.Tell("Somebody has read them.", 300); });
    }
    private static bool Settled(ProjectGame w) => w.Fact("hunt.ape") != "";
    /// <summary>The great hunt is near, and everybody knows it.</summary>
    private static bool Near(ProjectGame w) => w.Fact("ape.terms") != "" && !Settled(w);

    /// <summary>The dog does not like the rope. Tablets knock against each other when the wind comes down from the mountain.</summary>
    public static void Step(ProjectGame w)
    {
        float far = Exact.Far(w.Hunter.Feet, At); if (far > 40) return;
        if (far < 11 && w.Fact("gate.dog") == "" && w.Dog.Lent == null && Exact.Far(w.Dog.Feet, At) < 14) { w.Facts["gate.dog"] = "1"; w.Cue("whine", w.Dog.Feet, .5f); }
        if (w.Tick % 210 == 40 && (w.Tick / 210 * 7) % 5 < 2) w.Cue("wood", On(Rack.X, 1.5f, Rack.Z), .07f + .05f * (w.Tick / 210 % 3));
    }

    /// <summary>Where the hunter stands for a picture, and where they look.</summary>
    internal static (Vector3 At, Vector3 To) From(string what)
    {
        var (a, b) = what switch { "rack" or "seal" or "hunter" => (Of(Rack, RackTurn, .10f, 0, 1.7f), Of(Rack, RackTurn, .10f, 1.2f, 0)), "shelf" => (Of(Shelf, ShelfTurn, .2f, 0, 2.5f), Of(Shelf, ShelfTurn, 0, .4f, 0)), "sorted" => (Of(Kept, KeptTurn, -.2f, 0, 2.0f), Of(Kept, KeptTurn, -.15f, 1.2f, 0)), "back" => (new Vector3(.9f, 0, -11), new(-.4f, 2, 0)), "beam" => (new(-.6f, 0, 3.4f), new(-2.2f, 4.2f, 0)), _ => (new Vector3(.9f, 0, 12.5f), new(0, 3, 0)) }; return (On(a.X, a.Y + .1f, a.Z), On(b.X, b.Y, b.Z));
    }

    private static readonly House Whole = new("firstgate", (m, fine, _) => { Beams(m, fine); Rooted(fine); Stand(m, fine); Steps(m, fine); Sorted(m, fine); m.Less(m.Coarse ? .7f : .4f); fine.Less(fine.Coarse ? .4f : .5f); }, 8) { Plain = 26 };
    /// <summary>The rope has a house of its own, because one night somebody unties it.</summary>
    private static readonly House Tied = new("firstgate-rope", (m, fine, _) => { Rope(m, fine); m.Less(m.Coarse ? .35f : .5f); fine.Less(fine.Coarse ? .4f : .5f); }, 5) { Plain = 26 };
    private static readonly House[] Wishes = [.. Enumerable.Range(0, 4).Select(i => new House("gate-wish-" + i, (m, _, _) => Written(m, i), 1) { Casts = 1 })];
    /// <summary>The tablet with the seal, for whoever carries it away. It hangs from (0, 0, 0), and its written side looks along -Z.</summary>
    public static House Sealed => Wishes[2];
    /// <summary>For the night on which they are read: a tablet, what it says, and where it hangs. The first three have their written side along -Z.</summary>
    internal static House Wish(int i) => Wishes[i]; internal static string Says(int i) => i < 3 ? Lines[i] : "“The hunter is not from here.”"; internal static Vector3 Hung(int i) { var p = Nail(i); return On(p.X, p.Y, p.Z); }
    /// <summary>The polished stone before the cords, the dish of red, and the cords themselves.</summary>
    internal static Vector3 Seat => Kept_(1.0f, .31f, 1.12f); internal static Vector3 Dish => Kept_(.36f, .05f, 1.18f); internal static Vector3 Cord => Kept_(-.51f, .75f, .10f); private static Vector3 Kept_(float x, float y, float z) { var p = Of(Kept, KeptTurn, x, y, z); return On(p.X, p.Y, p.Z); }
    private static readonly House[] Parts = [Whole, Tied, More, Strip, .. Wishes]; private static Task? _coming;
    private static bool Stands(Canvas canvas)
    {
        if (OperatingSystem.IsBrowser()) { foreach (var part in Parts) if (part.Ahead()) return false; _ = Grown.Value; return true; }
        _coming ??= Backstage.Run(() => { _ = Grown.Value; foreach (var part in Parts) while (part.Ahead()) { } }); if (_coming.IsFaulted) _coming.GetAwaiter().GetResult(); if (Show.Stage != null) _coming.Wait(); return _coming.IsCompleted;
    }

    public static void Draw(Canvas canvas, ProjectGame w)
    {
        float far = Vector3.Distance(canvas.Eye, On(0, 2, 0)); if (far > 320 || !Stands(canvas)) return; var here = Place; Whole.Draw(canvas, here); if (w.Fact("parade.rope") != "off") Tied.Draw(canvas, here); if (canvas.Sees(On(0, 2, 0), 9, 320)) for (int i = 0; i < Grown.Value.Length; i++) canvas.Scene.Batches.Add(new(Grown.Value[i], [new(here, new Vector4(1, 1, 1, 330))]) { StaticTransforms = true, Passes = far < 60 ? RenderPass.Both : RenderPass.Color, ShadowCascades = 0b0011, Id = "home-firstgate-bark" + i }); if (Near(w)) More.Draw(canvas, here);
        float t = w.Tick - 1 + canvas.Turns, wind = canvas.Time; if (far < 70 && w.Fact("parade.rope") != "off") for (int i = 0; i < 4; i++) { var top = Hangs(-.80f + i * .533f) - new Vector3(0, .17f, 0); float s = Sin(wind * 1.3f + i * 1.9f), own = Sin(wind * 4.1f + i * 2.7f); Strip.Draw(canvas, Matrix4x4.CreateRotationZ(.05f * own) * Matrix4x4.CreateRotationY(.35f * s + .1f * own) * Matrix4x4.CreateRotationX(.10f + .13f * s + .05f * own) * Matrix4x4.CreateTranslation(top) * here, moves: true, copy: i); }
        if (far < 40) for (int i = 0; i < 4; i++)
        {
            if (Tale.Reading.Away(w, i) || i == 2 && w.Fact("gate.seal") == "taken" || i == 3 && !Settled(w)) continue; float open = i < 3 && Turned(w, i) ? Smooth(0, 34, t - _turned[i]) : 0, after = i < 3 ? t - _turned[i] : 999, swing = after < 240 ? .22f * Exp(-after / 55) * Sin(after * .16f) : 0;
            Wishes[i].Draw(canvas, Matrix4x4.CreateRotationY(open * PI) * Matrix4x4.CreateRotationZ(swing + .018f * Sin(wind * 1.1f + i * 2)) * Matrix4x4.CreateRotationY(RackTurn) * Matrix4x4.CreateTranslation(Nail(i)) * here, moves: true);
        }
        if (w.Hour is > 6.2f and < 17.3f || far > 140) return; float lit = Smooth(17.3f, 18.2f, w.Hour < 12 ? w.Hour + 24 : w.Hour); int burning = Settled(w) ? 3 : Near(w) ? 10 : 6; Vector3 sum = default;
        for (int i = 0; i < burning; i++) { var p = Flame(i); sum += p / burning; var at = On(p.X, p.Y, p.Z); float f = wind * 9 + i * 2.1f, beat = lit * (1 + .10f * Sin(f) + .06f * Sin(f * 2.7f)); canvas.Glow(Matrix4x4.CreateScale(.0062f * beat, .020f * beat, .0062f * beat) * Matrix4x4.CreateTranslation(at + new Vector3(.0015f * Sin(f * .6f), .012f, 0))); }
        var warm = new Vector3(1, .57f, .25f) * (burning * lit * (1 + .05f * Sin(wind * 7.7f)));
        canvas.Lights.Add(LocalLight.Point(On(sum.X, sum.Y + .34f, sum.Z + .30f), warm * .045f, 9, far < 25) with { Scatter = .3f, Falloff = 1.5f }); canvas.Lights.Add(LocalLight.Point(On(sum.X + .5f, sum.Y + 1.5f, sum.Z + .9f), warm * .16f, 19) with { Scatter = .4f, Falloff = 1.4f });
    }
}
