using System.Numerics;
using Mantis.Core;
using Mantis.Rendering;
using MantisProject.Homes;
using static System.MathF;

namespace MantisProject.Pass;

/// <summary>What the castle in the ice is made of: walls of stone, plaster and board, roofs of tile under snow, and the ice that has run down over all of it.</summary>
internal static partial class Castle
{
    private static Matrix4x4 Side(int k) => Matrix4x4.CreateRotationY(k * PI / 2);
    /// <summary>What it makes stands there: x along, y up, z out.</summary>
    private static void In(Maker m, Matrix4x4 at, Action make) { var was = m.At; m.At = at * was; make(); m.At = was; }

    /// <summary>How broad a row of tiles is and how high it stands. One sees the roof from the road, so its rows are as broad as a brush.</summary>
    private const float Tiles = .92f, Rise_ = .12f;
    /// <summary>A bar or a board of which one sees three sides, or all but the ends.</summary>
    private static void Bar(Maker m, Look look, Vector3 a, Vector3 b, float wide, float deep, Vector3 out_, float tone, bool back = false)
    {
        var side = Vector3.Normalize(Vector3.Cross(b - a, out_)) * (wide / 2); var front = out_ * (deep / 2); float l = Vector3.Distance(a, b); void Q(Vector3 n, Vector3 p, Vector3 q, float w, float t) => m.Quad(look, a + p, a + q, b + q, b + p, n, new(t, t, t, 1), new(0, 0), new(0, w), new(l, w), new(l, 0));
        Q(out_, front - side, front + side, wide, tone); Q(side, front + side, side - front, deep, tone * .75f); Q(-side, front - side, -side - front, deep, tone * .75f); if (back) Q(-out_, -front - side, side - front, wide, tone * .6f);
    }

    /// <summary>A wall of stones without mortar. Its foot runs from a to b, it looks to <paramref name="out_"/>, and it leans back the more the lower one looks, as such walls do.</summary>
    private static void Dry(Maker m, Vector2 a, Vector2 b, Vector2 out_, Func<Vector2, float> foot, float from, float top, float lean, int seed, float big = 1)
    {
        var way = b - a; float length = way.Length(); way /= length; Vector3 At(float s, float y, float push)
        {
            float q = (y - from) / (top - from), back = q > 0 ? lean * (1 - Pow(Max(0, 1 - q), 1.6f)) : q * lean * 1.9f; var p = a + way * s + out_ * (push - back); return new(p.X, y, p.Y);
        }
        float low = Min(foot(a), Min(foot(b), foot((a + b) / 2))) - .4f; big *= 1.7f; int rows = Math.Max(2, (int)((top - low) / (.66f * big))); float high = (top - low) / rows; if (m.Coarse) { rows = 2; high = (top - low) / rows; } int many = m.Coarse ? Math.Max(1, (int)(length / 5)) : Math.Max(2, (int)(length / (1.02f * big))); float wide = length / many;
        for (int j = 0; j < rows; j++) for (int i = 0; i <= many; i++)
        {
            float half = j % 2 == 0 ? 0 : .5f; Vector2 G(int di, int dj) { int row = j + dj, k = seed * 7919 + row * 613 + (i + di) * 2 + (dj == 1 ? j % 2 : j % 2); float s = Math.Clamp((i + di - half + (m.Coarse ? 0 : .26f * (Dice(seed * 977 + j * 389 + i + di, 11) - .5f))) * wide, 0, length); float y = low + row * high + (row == 0 || row == rows || m.Coarse ? 0 : .62f * high * Maker.Wave(s * .42f, row * 3.7f + seed, 3210)); return new(s, y); }
            Vector2 p = G(0, 0), q = G(1, 0), r = G(1, 1), t = G(0, 1); if (q.X - p.X < .05f) continue; if (Max(p.Y, t.Y) < foot(a + way * p.X) - .9f && Max(q.Y, r.Y) < foot(a + way * q.X) - .9f) continue;
            int d = seed * 1543 + j * 241 + i; var shift = new Vector2(Dice(d, 12), Dice(d, 13)) * 6; float tone = .55f + .55f * Dice(d, 14); var color = new Vector4(new Vector3(tone * (.96f + .08f * Dice(d, 15)), tone, tone * (1 + .07f * Dice(d, 16))), 1); var out3 = new Vector3(out_.X, .25f, out_.Y);
            if (m.Coarse) { m.Quad(Stones, At(p.X, p.Y, .05f), At(q.X, q.Y, .05f), At(r.X, r.Y, .05f), At(t.X, t.Y, .05f), out3, color, p + shift, q + shift, r + shift, t + shift); continue; }
            var mid = (p + q + r + t) / 4; Vector2 I(Vector2 c) => c + Vector2.Normalize(mid - c) * Min(.13f, .3f * Vector2.Distance(mid, c)); float push = .06f + .16f * Dice(d, 17); float N(int k) => push + .07f * (Dice(d * 4 + k, 18) - .5f);
            Vector2 pi = I(p), qi = I(q), ri = I(r), ti = I(t); Vector3 A = At(pi.X, pi.Y, N(0)), B = At(qi.X, qi.Y, N(1)), C = At(ri.X, ri.Y, N(2)), D = At(ti.X, ti.Y, N(3)), a0 = At(p.X, p.Y, -.07f), b0 = At(q.X, q.Y, -.07f), c0 = At(r.X, r.Y, -.07f), d0 = At(t.X, t.Y, -.07f);
            m.Quad(Stones, A, B, C, D, out3, color, pi + shift, qi + shift, ri + shift, ti + shift); var dark = color * new Vector4(.62f, .62f, .62f, 1); var side = new Vector3(way.X, 0, way.Y);
            m.Quad(Stones, a0, b0, B, A, out3 * .3f - Vector3.UnitY, dark, p + shift, q + shift, qi + shift, pi + shift); m.Quad(Stones, d0, c0, C, D, out3 * .3f + Vector3.UnitY, color, t + shift, r + shift, ri + shift, ti + shift);
            m.Quad(Stones, a0, d0, D, A, out3 * .3f - side, dark, p + shift, t + shift, ti + shift, pi + shift); m.Quad(Stones, b0, c0, C, B, out3 * .3f + side, dark, q + shift, r + shift, ri + shift, qi + shift);
        }
    }

    /// <summary>How an eave swings up to its corners.</summary>
    private static float Swing(float a) => 2.1f * Pow(Abs(a), 4.5f);
    private static float Falls(float v) => 1 - Pow(Max(0, 1 - v), 1.38f);
    /// <summary>A roof that goes round a storey on four sides, from the wall above it to the eaves. Its corners rise.</summary>
    /// <param name="over">How far the eaves stand out over the wall below.</param>
    private static void Skirt(Maker m, Maker ice, Snow? snow, Vector2 inner, float top, Vector2 outer, float low, float over, float lift, int seed, float icicles = 1.1f)
    {
        for (int k = 0; k < 4; k++)
        {
            int side = k; float il = k % 2 == 0 ? inner.X : inner.Y, id = k % 2 == 0 ? inner.Y : inner.X, ol = k % 2 == 0 ? outer.X : outer.Y, od = k % 2 == 0 ? outer.Y : outer.X;
            Vector3 P(float u, float v) { float a = u * 2 - 1; return new(a * float.Lerp(il, ol, v), float.Lerp(top, low, Falls(v)) + lift * Swing(a) * v * v, float.Lerp(id, od, v)); }
            int ribs = (int)(2 * ol / Tiles), across = m.Coarse ? 24 : ribs * 2; float Rib(float u) => m.Coarse ? 0 : Rise_ * Abs(Cos(PI * u * ribs)); float slant = Vector3.Distance(P(.5f, 0), P(.5f, 1));
            In(m, Side(k), () =>
            {
                m.Sheet(Tile, (u, v) => P(u, v) + new Vector3(0, Rib(u), 0), across, m.Coarse ? 6 : 2, new(0, 1, .5f), (u, v) => new(u * 2 * ol, v * slant), (u, v) => new(new Vector3(.75f + .5f * Dice((int)(u * ribs) + seed * 100 + side * 300, 20)) * (.55f + .45f * Rib(u) / Rise_), 1));
                m.Sheet(Plaster, (u, v) => P(u, 1) + new Vector3(0, Rib(u) * (1 - v) - .34f * v, -.02f * v), across, 1, Vector3.UnitZ, (u, v) => new(u * 2 * ol, v * .3f), (u, v) => new(.13f, .15f, .22f, 1));
                int rafters = (int)(2 * ol / 1.05f); m.Sheet(Plaster, (u, v) => { float a = u * 2 - 1, z = od - .02f - over * v; return new(a * (ol - over * v), P(u, 1).Y - .34f + .16f * v + (m.Coarse ? 0 : -.12f * Smooth(.45f, .55f, Abs(Sin(PI * u * rafters)))), z); }, m.Coarse ? 12 : rafters * 4, 1, -Vector3.UnitY, (u, v) => new(u * 2 * ol, v * over), (u, v) => new(new Vector3(.50f, .57f, .74f) * (1 - .35f * v), 1));
                m.Tube(Tile, [.. Enumerable.Range(0, 6).Select(i => P(1, i / 5f) + new Vector3(0, .13f, 0))], t => .15f + .02f * t, new(.8f), 8, null, seed, true); m.Stone(Tile, P(1, 1) + new Vector3(0, .24f, 0), new(.34f, .52f, .34f), PI / 4, .4f, new(.8f), 10);
            });
            if (!m.Coarse) In(ice, Side(k), () => { if (icicles > 0 && (k != 2 || seed >= 80)) for (int i = 0; i < 6; i++) Snow.Icicles(ice, P(.04f + .15f * i, 1) - new Vector3(0, .20f, .05f), P(.19f + .15f * i, 1) - new Vector3(0, .20f, .05f), icicles * (.8f + .9f * Dice(seed * 9 + k * 6 + i, 21)), seed * 37 + k * 6 + i, 1.5f); });
            if (snow == null) continue; var was = snow.At; snow.At = Side(k) * m.At; float Lies(float u, float v) => Smooth(.62f, .10f, Maker.Wave(u * ol * .32f + side * 9, v * 1.5f + seed, 3220) - .55f * Smooth(.55f, 1, v) - .25f * Smooth(.25f, 0, v));
            snow.Sheet(Math.Clamp((int)(ol * 4.2f), 18, 84), 11, (u, v0) => { float v = 1 - Pow(1 - v0, 1.4f); float edge = Sqrt(Max(0, 1 - Pow(v0, 9))), l = Lies(u, v); var p = P(u, 1.012f * v); return p + new Vector3(0, -.04f * (1 - l) + l * (.10f + .30f * edge * (1 + .40f * Maker.Wave(u * ol * .6f, v * 3 + seed, 3221))) - .10f * (1 - edge), .06f * Maker.Wave(u * ol, side + seed, 3222) * v); }, null, (u, v) => Lies(u, 1 - Pow(1 - v, 1.4f)) < .04f); snow.At = was;
        }
    }

    /// <summary>The upper part of a roof with a ridge along X, whose ends are gables.</summary>
    private static void Ridge(Maker m, Maker ice, Snow? snow, float half, float deep, float low, float top, int seed, bool fish)
    {
        Vector3 P(float u, float v, int s, float more) => new((u * 2 - 1) * (half + more), float.Lerp(top, low, Falls(v)), s * deep * v);
        foreach (int s in (int[])[-1, 1])
        {
            int side = s; int ribs = (int)(2 * half / Tiles); float Rib(float u) => m.Coarse ? 0 : Rise_ * Abs(Cos(PI * u * ribs)); m.Sheet(Tile, (u, v) => P(u, v, side, .5f) + new Vector3(0, Rib(u), 0), m.Coarse ? 16 : ribs * 2, m.Coarse ? 6 : 3, new(0, 1, s * .5f), (u, v) => new(u * 2 * half, v * deep), (u, v) => new(new Vector3(.75f + .5f * Dice((int)(u * ribs) + seed * 100 + side * 300, 23)) * (.55f + .45f * Rib(u) / Rise_), 1));
            snow?.Sheet(Math.Clamp((int)(half * 4.2f), 14, 60), 9, (u, v) => { float edge = Sqrt(Max(0, 1 - Pow(Abs(u * 2 - 1), 14))), thick = .12f + .28f * (1 + .4f * Maker.Wave(u * half * .6f, v * 3 + side, 3224)); return P(u, .06f + .94f * v, side, .52f) + new Vector3(0, thick * edge - .08f * (1 - edge) - .30f * Pow(v, 8) * 0, 0); });
            // The gable: plaster behind two curved boards, and what hangs from their peak.
            m.Sheet(Plaster, (u, v) => { float q = u * 2 - 1, y = float.Lerp(top, low, Falls(Abs(q))); return new(side * (half - .25f), float.Lerp(low - .1f, y - .12f, v), q * deep); }, m.Coarse ? 6 : 14, 1, new(s, 0, 0), (u, v) => new(u * 2 * deep, v * 2), (u, v) => new(new Vector3(.62f + .2f * v), 1));
            foreach (int e in (int[])[-1, 1]) { int end = e; m.Sheet(Tarred, (u, v) => { var p = P(end < 0 ? 0 : 1, u, side, .48f); return p + new Vector3(0, .02f - .42f * v, 0); }, 8, 1, new(e, 0, 0), (u, v) => new(u * deep, v * .4f), (_, _) => new(.9f, .85f, .8f, 1)); m.Tube(Tile, [.. Enumerable.Range(0, 6).Select(i => P(end < 0 ? 0 : 1, i / 5f, side, .42f) + new Vector3(0, .10f, 0))], _ => .12f, new(.8f), 7, null, seed, true); }
        }
        foreach (int e in (int[])[-1, 1]) { m.Box(Gilt, new(.05f, .62f, .46f), new Vector3(e * (half + .52f), top - .45f, 0), new(.8f), .02f); }
        m.Box(Tile, new(2 * half + 1.1f, .55f, .42f), new Vector3(0, top + .16f, 0), new(.72f), .05f); m.Box(Tile, new(2 * half + 1.2f, .12f, .56f), new Vector3(0, top + .46f, 0), new(.9f), .05f);
        if (snow != null) { var s = snow; s.Sheet(50, 10, (u, v) => { float x = (u * 2 - 1) * (half + .62f), z = (v * 2 - 1) * .30f, e = Sqrt(Max(0, 1 - Pow(Abs(v * 2 - 1), 4))) * Sqrt(Max(0, 1 - Pow(Abs(u * 2 - 1), 30))); return new(x, top + .50f + .26f * e * (1 + .35f * Maker.Wave(x * .7f, 3, 3226)), z); }); }
        if (!fish) return;
        foreach (int e in (int[])[-1, 1])
        {
            // A fish with the head of a tiger, that stands on its chin and calls the rain. It has called something else.
            float x = e * (half + .05f), y = top + .52f; var spine = Curve.Through([new(x - e * .10f, y + .18f, 0), new(x + e * .34f, y + .30f, 0), new(x + e * .52f, y + .85f, 0), new(x + e * .22f, y + 1.40f, 0), new(x - e * .22f, y + 1.72f, 0)]);
            m.Tube(Gilt, [.. Enumerable.Range(0, 9).Select(i => spine.At(spine.Length * i / 8f).Position)], t => .30f * Pow(Sin(PI * (.16f + .80f * t)), .8f) * (1.15f - .55f * t) + .02f, null, 8, (t, a) => 1 + .06f * Sin(t * 60) * Sin(a * 5), seed, true);
            foreach (float fan in (float[])[-.55f, 0, .55f]) m.Tube(Gilt, [new(x - e * .15f, y + 1.62f, 0), new(x - e * .42f, y + 2.02f, fan * .5f), new(x - e * .30f, y + 2.45f, fan)], t => .12f * (1 - t) + .02f, null, 6); for (int i = 0; i < 6; i++) { var at = spine.At(spine.Length * (.18f + .11f * i)).Position; m.Tube(Gilt, [at + new Vector3(e * .15f, 0, 0), at + new Vector3(e * .46f, .16f, 0)], t => .06f * (1 - t) + .01f, null, 5); }
        }
    }

    /// <summary>A small gable that looks out of a roof, for the eyes of whoever comes up the road.</summary>
    private static void Peak(Maker m, Maker ice, Snow? snow, Vector3 at, float turn, float wide, float high, float deep, int seed)
    {
        var here = Matrix4x4.CreateRotationY(turn) * Matrix4x4.CreateTranslation(at); Vector3 P(float w, float v, int s) => new(s * wide * v, high * (1 - Falls(v)) + .18f * Pow(v, 6), .35f - w * deep);
        In(m, here, () =>
        {
            foreach (int s in (int[])[-1, 1]) { int side = s; int ribs = (int)(deep / Tiles) + 1; float Rib(float w) => m.Coarse ? 0 : Rise_ * Abs(Cos(PI * w * ribs)); m.Sheet(Tile, (w, v) => P(w, v, side) + new Vector3(0, Rib(w), 0), m.Coarse ? 2 : ribs * 2, m.Coarse ? 4 : 4, new(s * .5f, 1, 0), (w, v) => new(w * deep, v * wide), (w, v) => new(new Vector3(.8f) * (.55f + .45f * Rib(w) / Rise_), 1)); m.Sheet(Tarred, (u, v) => P(0, u, side) + new Vector3(0, .04f - .36f * v, .01f), 8, 1, Vector3.UnitZ, (u, v) => new(u * wide, v * .4f), (_, _) => new(.9f, .85f, .8f, 1)); m.Tube(Tile, [.. Enumerable.Range(0, 6).Select(i => P(0, i / 5f, side) + new Vector3(0, .10f, -.10f))], _ => .10f, new(.8f), 7, null, seed, true); }
            m.Sheet(Plaster, (u, v) => { float q = u * 2 - 1; return new(q * wide, float.Lerp(-.2f, high * (1 - Falls(Abs(q))) - .1f, v), -.25f); }, m.Coarse ? 6 : 14, 1, Vector3.UnitZ, (u, v) => new(u * 2 * wide, v * high), (u, v) => new(new Vector3(.55f + .28f * v), 1)); m.Box(Gilt, new(.40f, .50f, .05f), new Vector3(0, high - .48f, .38f), new(.8f), .02f);
            if (!m.Coarse) for (int i = -1; i <= 1; i++) Bar(m, Tarred, new(i * .36f, high * .07f, -.22f), new(i * .36f, high * .41f, -.22f), .15f, .10f, Vector3.UnitZ, .8f); m.Box(Tile, new(.34f, .36f, deep), new Vector3(0, high + .14f, .35f - deep / 2), new(.75f), .05f);
        });
        if (snow == null) return; var was = snow.At; snow.At = here * m.At; foreach (int s in (int[])[-1, 1]) { int side = s; snow.Sheet(14, 12, (w, v) => { float e = Sqrt(Max(0, 1 - Pow(Abs(w * 2 - 1), 12))); return P(w, .05f + .95f * v, side) + new Vector3(0, .08f + .24f * e * (1 + .4f * Maker.Wave(w * 3 + seed, v * 3 + side, 3227)) - .16f * (1 - e), .06f * (.5f - w)); }); } snow.Sheet(5, 14, (u, v) => new((u - .5f) * .44f, high + .30f + .18f * Sqrt(Max(0, 1 - Pow(Abs(u * 2 - 1), 4))), .42f - v * deep)); snow.At = was;
    }

    /// <summary>Four walls of a storey: tarred boards below, plaster above, and windows with bars.</summary>
    private static void Storey(Maker m, float hx, float hz, float low, float top, float boards, float every, float sill, int seed, Func<int, float, bool>? skip = null)
    {
        for (int k = 0; k < 4; k++)
        {
            int side = k; float half = k % 2 == 0 ? hx : hz, out_ = k % 2 == 0 ? hz : hx, seam = low + boards; In(m, Side(k), () =>
            {
                int planks = (int)(2 * half / .95f); // The great door is a hole in the front of the first storey.
                bool door = seed == 1 && side == 0; float half0 = half; foreach (var (from, to) in door ? new[] { (0f, .5f - .8f / half0), (.5f + .8f / half0, 1f) } : [(0f, 1f)]) { if (boards <= 0) break; int all = m.Coarse ? 1 : Math.Max(1, (int)(planks * 2 * (to - from))); float U(float u) => float.Lerp(from, to, u); m.Sheet(Tarred, (u, v) => new((U(u) * 2 - 1) * (half + .05f), float.Lerp(low, seam, v), out_ + .05f + (m.Coarse ? 0 : .07f * Smooth(.40f, .60f, Fract(U(u) * planks + .001f)))), all, 1, Vector3.UnitZ, (u, v) => new(v * boards, U(u) * 2 * half), (u, v) => new(new Vector3((.7f + .6f * Dice((int)(U(u) * planks * .9999f) + seed * 50 + side * 200, 24)) * (.75f + .25f * v)), 1)); }
                if (boards > 0) m.Box(Tarred, new(2 * half + .24f, .12f, .20f), new Vector3(0, seam, out_ + .04f), new(.8f), .02f);
                m.Sheet(Plaster, (u, v) => new((u * 2 - 1) * half, float.Lerp(seam, top, v), out_ + (m.Coarse ? 0 : .02f * Maker.Wave(u * half, v * 2 + seed, 3230))), m.Coarse && !door ? 1 : door ? (int)(half * 2) : (int)(half * .8f) + 1, m.Coarse && !door ? 1 : door ? 4 : 2, Vector3.UnitZ, (u, v) => new(u * 2 * half, v * (top - seam)), (u, v) => { float streak = Smooth(.5f, .85f, .5f + .5f * Maker.Wave(u * half * 3.1f, seed, 3231)) * (1 - .5f * v); return new(Vector3.Lerp(new Vector3(.95f, .94f, .92f) * (1 - .16f * streak), new(.44f, .50f, .66f), .85f * Smooth(.45f, 1, v)), 1); }, null, (u, v) => door && Abs(u * 2 - 1) * half < 1.7f && v < .65f);
                int many = Math.Max(1, (int)(2 * half / every)); for (int i = 0; i < many; i++) { float x = (i + .5f) / many * 2 * half - half; if (skip?.Invoke(side, x) == true) continue; Window(m, new(x, sill, out_), i + seed * 20 + k * 7); }
            });
        }
    }
    private static float Fract(float x) => x - Floor(x);
    private static void Window(Maker m, Vector3 at, int seed)
    {
        const float w = .74f, h = .70f; float dice = Dice(seed, 39);
        // Frost behind the bars, thick in the corners. Before some of them a shutter hangs, and before one in nine it hangs by one hinge.
        if (Lamp(seed)) { m.Sheet(Alight, (u, v) => at + new Vector3((u * 2 - 1) * w, (v * 2 - 1) * h, .04f), 1, 1, Vector3.UnitZ, (u, v) => new(u, v), (_, _) => new(1.25f, .58f, .17f, 1)); dice = 0; } else
        m.Sheet(Looks.Lime, (u, v) => at + new Vector3((u * 2 - 1) * w, (v * 2 - 1) * h, .04f), m.Coarse ? 2 : 4, m.Coarse ? 2 : 4, Vector3.UnitZ, (u, v) => new(u, v), (u, v) => { float e = 1 - 4 * Min(Min(u, 1 - u) + .06f, .5f) * Min(Min(v, 1 - v) + .06f, .5f), frost = Smooth(.35f, 1.0f, e + .45f * Maker.Wave(u * 3 + seed, v * 3, 3243)); return new(Vector3.Lerp(new(.03f, .04f, .07f), new(.42f, .52f, .64f), .75f * frost), 1); });
        if (dice > .66f)
        {
            bool slips = dice > .89f; float open = slips ? .20f : .55f + .5f * Dice(seed, 48); In(m, (slips ? Matrix4x4.CreateRotationZ(.42f) : Matrix4x4.Identity) * Matrix4x4.CreateRotationX(-open) * Matrix4x4.CreateTranslation(at + new Vector3(slips ? .10f : 0, h + .12f, .20f)), () =>
            {
                int boards = m.Coarse ? 1 : 2; for (int i = 0; i < boards; i++) { float x = m.Coarse ? 0 : -.36f + .72f * i; Bar(m, Tarred, new(x, 0, 0), new(x, -1.32f - .07f * Dice(seed + i, 50), 0), m.Coarse ? 1.4f : .69f, .06f, Vector3.UnitZ, 1.3f + .5f * Dice(seed + i, 49), true); }
                if (!m.Coarse) Bar(m, Tarred, new(-.74f, -.30f, .05f), new(.74f, -.24f, .05f), .15f, .06f, Vector3.UnitZ, 1.1f);
            });
        }
        for (int i = 0; i < 3; i++) { float x = at.X - w + (i + 1) * 2 * w / 4; Bar(m, Plaster, new(x, at.Y - h, at.Z + .09f), new(x, at.Y + h, at.Z + .09f), .17f, .12f, Vector3.UnitZ, .8f); } if (m.Coarse) return;
        foreach (int s in (int[])[-1, 1]) { Bar(m, Tarred, at + new Vector3(s * w, -h - .1f, .07f), at + new Vector3(s * w, h + .1f, .07f), .17f, .20f, Vector3.UnitZ, .95f); Bar(m, Tarred, at + new Vector3(-w - .2f, s * h, .08f), at + new Vector3(w + .2f, s * h, .08f), .18f, .26f, Vector3.UnitZ, 1.05f); }
    }

    /// <summary>A fall that has frozen on its way from an eave: a thick root that clings to the edge, and below it a few heavy tongues, each of another width and length. Those that reach the ground stand on a broad foot, the others end in a point.</summary>
    internal static void Curtain(Maker m, Vector3 a, Vector3 b, Vector3 out_, float down, float flare, int seed, float floor = Court, float root = 1)
    {
        float mean = (a.Y + b.Y) / 2; bool stands = mean - down < floor + .4f; float wide = Vector3.Distance(a, b); var along = Vector3.Normalize(b - a); int many = Math.Max(3, (int)Round_(wide / (stands ? 1.55f : 1.15f))); var parts = Enumerable.Range(0, many).Select(i => .45f + 1.1f * Dice(seed * 50 + i, 25)).ToArray(); float all = parts.Sum(), at = 0; int most = 1 + (int)(Dice(seed, 26) * (many - 2)); var ice = new Vector3(.8f, .001f, 0);
        Limb(m, Snow.Ice, a - along * .25f + out_ * .05f, b + along * .25f + out_ * .05f, out_, t => root * new Vector2(.24f, .34f) * (.55f + .45f * Smooth(0, .15f, Min(t, 1 - t))) * (1 + .28f * Sin(t * wide * 1.9f + seed)), ice, 7, Math.Clamp((int)(wide * 1.2f), 5, 16));
        for (int i = 0; i < many; i++)
        {
            float w = parts[i] / all * wide, x = at + w / 2; at += w; int k = seed * 50 + i; float edge = Smooth(0, .22f, Min(x, wide - x) / wide), l = down * (i == most ? 1.05f : stands ? .72f + .30f * Dice(k, 27) * edge : (.24f + .50f * Dice(k, 27)) * (.55f + .45f * edge)); bool foot = stands && l > down * .80f; if (foot) l = down + (a + along * x).Y - mean;
            var from = a + along * x + new Vector3(0, .12f * root, 0); float phase = Dice(k, 28) * 6; Vector3 way(float v) => from - new Vector3(0, l * v, 0) + out_ * (.12f * root + flare * Pow(v * l / down, 2.2f)) + along * (.10f * w * Sin(v * 3 + phase));
            // The surface follows the bent line, and what is below bulges where water has run over it.
            Vector2 Size(float v) => (foot ? new Vector2(.70f - .30f * Sin(Min(1, v * 1.25f) * PI) + .35f * Pow(v, 5), .52f - .18f * Sin(v * PI) + .45f * Pow(v, 5)) : new Vector2(.60f, .44f) * Pow(Max(0, 1 - v), .95f)) * w * (1 + .10f * Sin(v * l * 2.3f + phase)); int rows = Math.Clamp((int)(l * 1.8f), 5, 13);
            m.Sheet(Snow.Ice, (u, v) => { var r = Size(v); float t = u * Tau; return way(v) + along * (Sin(t) * r.X) + out_ * (Cos(t) * r.Y * (1 + .22f * Cos(t * 3 + phase))); }, 9, rows, out_, (u, v) => new(u * w * 2, v * l), (_, v) => new(ice * (1.1f - .25f * v), 1), (u, _, _) => { float t = u * Tau; return Vector3.Normalize(along * Sin(t) + out_ * Cos(t) - new Vector3(0, foot ? -.05f : .22f, 0)); });
            // One small point beside each, never as long as its neighbour.
            { var p = a + along * (at - .02f) + out_ * (.22f + .1f * Dice(k, 36)); float s = l * (.22f + .30f * Dice(k, 37)); if (i < many - 1) m.Tube(Snow.Ice, [p, p - new Vector3(0, s * .3f, 0) + out_ * .02f, p - new Vector3(0, s * .65f, 0) + out_ * (.03f + flare * .1f), p - new Vector3(0, s, 0) + out_ * (.03f + flare * .15f)], t => (.10f + .06f * w) * Pow(1.0f - t, .8f) + .002f, ice, 6); }
        }
    }
    private static float Round_(float x) => MathF.Round(x);

    // ---------------------------------------------------------------- the keep

    private static void Keep(Maker m, Maker ice, Snow? snow)
    {
        // The foot. It is hollow, and Great's hall lies in it on one level with the door.
        float c = Court, f = c + Rise; Vector2 S(float x, float z) => new(x, z); float bx = Wide + .9f, bz = Deep + .9f; Func<Vector2, float> on = _ => c - .1f;
        Dry(m, S(-bx, bz), S(-3.4f, bz), S(0, 1), on, c, f, .8f, 1, 1.2f); Dry(m, S(3.4f, bz), S(bx, bz), S(0, 1), on, c, f, .8f, 2, 1.2f); Dry(m, S(bx, bz), S(bx, -bz), S(1, 0), on, c, f, .8f, 3, 1.2f); Dry(m, S(bx, -bz), S(-bx, -bz), S(0, -1), on, c, f, .8f, 4, 1.2f); Dry(m, S(-bx, -bz), S(-bx, bz), S(-1, 0), on, c, f, .8f, 5, 1.2f);
        for (int k = 0; k < 4; k++) { float half = k % 2 == 0 ? Wide : Deep, out_ = k % 2 == 0 ? Deep : Wide; In(m, Side(k), () => m.Sheet(Stones, (u, v) => new((u * 2 - 1) * (half + .15f), f, out_ - .1f + .30f * v), 8, 1, Vector3.UnitY, (u, v) => new(u * 2 * half, v * .3f), (_, _) => new(.6f, .6f, .62f, 1))); }
        // Eight steps, wide enough for four who carry somebody.
        for (int i = 0; i < Steps; i++) { float y = c + Rise * (i + 1) / Steps, z = Deep + 1.0f + (Steps - i) * .38f; if (m.Coarse) m.Box(Stones, new(6.4f, Rise / Steps, .4f), new Vector3(0, y - Rise / Steps / 2, z - .19f), new(.8f), .01f); else for (int k = 0; k < 4; k++) m.Slab(Stones, new(-2.4f + 1.6f * k + .06f * (Dice(i * 4 + k, 30) - .5f), y - .12f, z - .19f), new(1.58f, .26f, .46f), 0, new(.72f + .2f * Dice(i * 4 + k, 31)), 9, null, 16); }
        foreach (int s in (int[])[-1, 1]) m.Box(Stones, new(.55f, Rise + .1f, Steps * .38f + .6f), new Vector3(s * 3.45f, c + Rise / 2 + .02f, Deep + Steps * .19f + 1.05f), new(.72f), .06f);
        // First storey, in two halves with a roof between them, so that nobody outside guesses how high the hall is.
        Storey(m, Wide, Deep, f, f + 5.2f, 3.0f, 4.1f, f + 4.05f, 1, (k, x) => k == 0 && Abs(x) < 4.2f); Skirt(m, ice, snow, new(Wide, Deep), f + 7.0f, new(Wide + 1.9f, Deep + 1.9f), f + 5.3f, 1.9f, .75f, 1);
        Storey(m, Wide - .3f, Deep - .3f, f + 6.6f, f + 9.6f, .9f, 3.4f, f + 8.55f, 2); Skirt(m, ice, snow, new(Second.X, Second.Y), f + 12.8f, new(Wide + 1.8f, Deep + 1.8f), f + 9.8f, 2.1f, .85f, 2);
        float g = f + 12.2f; Storey(m, Second.X, Second.Y, g, g + 3.9f, 1.5f, 3.2f, g + 2.75f, 3); Skirt(m, ice, snow, new(Third.X, Third.Y), g + 6.9f, new(Second.X + 1.7f, Second.Y + 1.7f), g + 4.1f, 1.7f, .8f, 3);
        float h = g + 6.4f; Storey(m, Third.X, Third.Y, h, h + 3.4f, 1.2f, 3.0f, h + 2.35f, 4); Skirt(m, ice, snow, new(Fourth.X + .9f, Fourth.Y + .9f), h + 5.6f, new(Third.X + 1.6f, Third.Y + 1.6f), h + 3.6f, 1.6f, .75f, 4);
        float t = h + 5.5f; Top(m, t); Skirt(m, ice, snow, new(Fourth.X - .6f, Fourth.Y - 2.2f), t + 5.7f, new(Fourth.X + 2.1f, Fourth.Y + 2.1f), t + 3.5f, 2.1f, .85f, 5); Ridge(m, ice, snow, Fourth.X - .6f, Fourth.Y - 1.9f, t + 5.55f, t + 8.3f, 6, true);
        // Gables over the door and to the west, where the road comes from.
        Peak(m, ice, snow, new(0, f + 10.4f, Deep + 1.2f), 0, 6.2f, 4.2f, 6.5f, 1); Peak(m, ice, snow, new(-Wide - 1.2f, f + 10.4f, 6), -PI / 2, 5.2f, 3.6f, 6, 2); Peak(m, ice, snow, new(-Wide - 1.2f, f + 10.4f, -8), -PI / 2, 5.2f, 3.6f, 6, 3); Peak(m, ice, snow, new(Wide + 1.2f, f + 10.4f, 0), PI / 2, 6, 4.0f, 6, 4); Peak(m, ice, snow, new(0, g + 4.6f, Second.Y + 1.2f), 0, 3.8f, 2.7f, 5, 5); Peak(m, ice, snow, new(-Second.X - 1.2f, g + 4.6f, 0), -PI / 2, 4.2f, 2.9f, 5, 6);
        Porch(m, f);
    }
    private static void Top(Maker m, float y)
    {
        // The room from which one sees whether somebody comes. It has a gallery, and one of its windows has light.
        float x = Fourth.X, z = Fourth.Y; Storey(m, x, z, y, y + 3.6f, 1.1f, 2.6f, y + 1.95f, 7, (k, q) => k == 3 && Abs(q) < 1.6f); m.Box(Beam, new(2 * x + 2, .16f, 2 * z + 2), new Vector3(0, y + .12f, 0), new(.8f), .03f);
        for (int k = 0; k < 4; k++) { float half = k % 2 == 0 ? x : z, out_ = k % 2 == 0 ? z : x; In(m, Side(k), () => { float r = half + .9f; m.Timber(Beam, new(-r - .3f, y + 1.05f, out_ + .9f), new(r + .3f, y + 1.05f, out_ + .9f), .11f, .11f, null, new(.9f)); if (m.Coarse) return; m.Timber(Beam, new(-r, y + .62f, out_ + .9f), new(r, y + .62f, out_ + .9f), .07f, .07f, null, new(.9f), 0); int n = (int)(2 * r / 1.7f); for (int i = 0; i <= n; i++) { float a = -r + i * 2 * r / n; Bar(m, Beam, new(a, y + .15f, out_ + .9f), new(a, y + 1.02f, out_ + .9f), .16f, .16f, Vector3.UnitZ, .8f, true); } }); }
    }
    /// <summary>The frame of the door. Its leaves are a thing of their own, since they will open one day.</summary>
    private static void Porch(Maker m, float f)
    {
        foreach (int s in (int[])[-1, 1]) { m.Box(Beam, new(.62f, 4.7f, .62f), new Vector3(s * 1.95f, f + 2.35f, Deep + .12f), new(.8f), .04f); m.Box(Beam, new(.40f, .40f, 1.7f), new Vector3(s * 1.95f, f + 4.55f, Deep + .75f), new(.7f), .03f); m.Box(Rust, new(.66f, .22f, .66f), new Vector3(s * 1.95f, f + .5f, Deep + .12f), new(.8f), .02f); }
        m.Box(Beam, new(5.4f, .70f, .55f), new Vector3(0, f + 4.78f, Deep + .16f), new(.85f), .04f); m.Box(Beam, new(3.4f, .18f, .7f), new Vector3(0, f + .02f, Deep + .1f), new(.7f), .02f);
        // His sign over the door: a ring, and in it three needles of a pine.
        In(m, Matrix4x4.CreateTranslation(0, f + 4.80f, Deep + .47f), () => { m.Tube(Gilt, [.. Enumerable.Range(0, 25).Select(i => new Vector3(.26f * Cos(i * Tau / 24), .26f * Sin(i * Tau / 24), 0))], _ => .028f, null, 6); for (int i = -1; i <= 1; i++) m.Tube(Gilt, [new(0, -.17f, .01f), new(i * .13f, .17f - .02f * Abs(i), .01f)], t => .024f * (1 - .7f * t), null, 5); });
    }
    private static readonly House Leaves = new("pass-castle-leaves", (m, fine, _) =>
    {
        foreach (int s in (int[])[-1, 1])
        {
            for (int i = 0; i < 5; i++) m.Timber(Beam, new(s * (.16f + .32f * i), .06f, 0), new(s * (.16f + .32f * i), 4.36f, 0), .315f, .12f, Vector3.UnitX, new Vector3(.62f + .3f * Dice(i + s * 9 + 20, 33)), .004f); foreach (float y in (float[])[.55f, 1.95f, 3.65f]) { m.Box(Rust, new(1.56f, .16f, .03f), new Vector3(s * .80f, y, .075f), null, .008f); for (int i = 0; i < 6; i++) fine.Stone(Rust, new(s * (.14f + .26f * i), y, .10f), new(.09f, .09f, .06f), 0, .1f, null, 8); }
            m.Tube(Rust, [.. Enumerable.Range(0, 17).Select(i => new Vector3(s * .22f + .11f * Sin(i * Tau / 16), 1.55f - .11f * Cos(i * Tau / 16), .10f))], _ => .016f, null, 6);
        }
    }, 3.2f);
    private static readonly House Seam = new("pass-castle-seam", (m, _, _) =>
    {
        // Clear ice has run out between them from inside, and it is the thickest where the hands were.
        foreach (int s in (int[])[-1, 1]) m.Sheet(Snow.Ice, (u, v) => { float y = 4.3f * v, w = .20f + .30f * Exp(-Pow((y - 1.4f) / .7f, 2)) + .5f * Exp(-y * 1.6f) + .10f * Maker.Wave(y * 2, s, 3250); return new(s * u * w, y, .07f + (.10f + .10f * Exp(-Pow((y - 1.4f) / .8f, 2)) + .35f * Exp(-y * 1.8f)) * Sqrt(Max(0, 1 - u * u)) + .02f * Maker.Wave(y * 6, u * 4, 3251)); }, 8, 30, Vector3.UnitZ, (u, v) => new(u, v * 4), (_, _) => new(.7f, .001f, 0, .25f));
    }, 3.2f);

    // ---------------------------------------------------------------- around the court

    /// <summary>A low wall with a roof of its own, that stands on the edge, with holes for arrows and for guns.</summary>
    private static void Parapet(Maker m, Snow? snow, Vector2 a, Vector2 b, Vector2 out_, int seed)
    {
        var way = b - a; float length = way.Length(), turn = Atan2(out_.X, out_.Y); var mid = (a + b) / 2; var at = Matrix4x4.CreateRotationY(turn) * Matrix4x4.CreateTranslation(mid.X, Court, mid.Y); float half = length / 2;
        In(m, at, () =>
        {
            foreach (int s in (int[])[-1, 1]) { int side = s; m.Sheet(Plaster, (u, v) => new((u * 2 - 1) * half, .55f + 1.25f * v, side * .17f), m.Coarse ? 1 : (int)length, 1, new(0, 0, s), (u, v) => new(u * length, v * 1.3f), (u, v) => new(new Vector3(.80f, .81f, .83f) * (.75f + .22f * v) * (1 - .25f * Smooth(.55f, .9f, .5f + .5f * Maker.Wave(u * length * 1.3f, seed, 3232))), 1)); m.Sheet(Tarred, (u, v) => new((u * 2 - 1) * half, -.1f + .72f * v, side * .20f), 1, 1, new(0, 0, s), (u, v) => new(v * .7f, u * length), (_, _) => new(.8f, .8f, .8f, 1)); }
            foreach (int e in (int[])[-1, 1]) m.Box(Plaster, new(.02f, 1.9f, .36f), new Vector3(e * half, .9f, 0), new(.75f), .005f);
            foreach (int s in (int[])[-1, 1]) { int side = s, ribs = (int)(length / .8f); float Rib(float u) => m.Coarse ? 0 : .08f * Abs(Cos(PI * u * ribs)); m.Sheet(Tile, (u, v) => new((u * 2 - 1) * (half + .1f), 2.12f - .30f * v + Rib(u), side * .52f * v), m.Coarse ? 1 : ribs * 2, 1, new(0, 1, s * .3f), (u, v) => new(u * length, v * .6f), (u, v) => new(new Vector3(.75f + .4f * Dice((int)(u * ribs) + seed * 70, 34)) * (.55f + .45f * Rib(u) / .08f), 1)); m.Sheet(Plaster, (u, v) => new((u * 2 - 1) * (half + .1f), 1.82f - .10f * v, side * (.52f - .34f * v)), 1, 1, new(0, -1, s), (u, v) => new(u * length, v * .3f), (_, _) => new(.6f, .6f, .6f, 1)); }
            m.Box(Tile, new(length + .3f, .17f, .20f), new Vector3(0, 2.17f, 0), new(.8f), .03f); if (m.Coarse) return;
            // A round one for the gun, a square one for the bow, as his carpenters had it from their fathers.
            int n = (int)(length / 2.3f); for (int i = 0; i < n; i++) foreach (int s in (int[])[-1, 1]) { float x = -half + (i + .5f) * length / n, w = i % 2 == 0 ? .12f : .10f, h = i % 2 == 0 ? .12f : .26f; void Hole(Look look, float a, float c, float z, Vector4 tone) => m.Quad(look, new(x - a, 1.16f - c, z), new(x + a, 1.16f - c, z), new(x + a, 1.16f + c, z), new(x - a, 1.16f + c, z), new(0, 0, s), tone, default, new(a * 2, 0), new(a * 2, c * 2), new(0, c * 2)); Hole(Plaster, w + .05f, h + .05f, s * .197f, new(.55f, .55f, .55f, 1)); Hole(Looks.Dark, w, h, s * .207f, Vector4.One); }
        });
        if (snow == null) return; var was = snow.At; snow.At = at * m.At; snow.Sheet(Math.Clamp((int)(length * 2.6f), 8, 90), 10, (u, v) => { float x = (u * 2 - 1) * (half + .12f), q = v * 2 - 1, e = Sqrt(Max(0, 1 - Pow(Abs(q), 4))) * Sqrt(Max(0, 1 - Pow(Abs(u * 2 - 1), 40))); return new(x, 2.14f - .28f * Abs(q) + (.10f + .22f * (1 + .5f * Maker.Wave(x * .6f + seed, 1, 3233))) * e, q * .55f); }); snow.At = was;
    }

    /// <summary>A tower of two storeys for a corner.</summary>
    private static void Turret(Maker m, Maker ice, Snow? snow, Vector2 at, float turn, int seed)
    {
        var here = Matrix4x4.CreateRotationY(turn) * Matrix4x4.CreateTranslation(at.X, Court, at.Y); var was = snow?.At ?? default; if (snow != null) snow.At = here * m.At; float s0 = 0;
        In(m, here, () => { var iw = ice.At; if (!ReferenceEquals(ice, m)) ice.At = here * iw; Storey(m, 3.7f, 3.2f, s0, 3.3f, 1.7f, 2.6f, 2.5f, seed); Skirt(m, ice, snow, new(3.0f, 2.5f), 4.7f, new(4.8f, 4.3f), 3.4f, 1.1f, .45f, seed, .8f); Storey(m, 3.0f, 2.5f, 4.4f, 7.1f, 1.0f, 2.4f, 6.15f, seed + 1); Skirt(m, ice, snow, new(2.4f, 1.5f), 8.7f, new(4.2f, 3.7f), 7.2f, 1.2f, .5f, seed + 1, .8f); Ridge(m, ice, snow, 2.4f, 1.6f, 8.6f, 10.1f, seed + 2, false); if (!ReferenceEquals(ice, m)) ice.At = iw; }); if (snow != null) snow.At = was;
    }

    /// <summary>The gate to the west: two walls of stone, a room on top of them, and what was carried against it.</summary>
    private static void Gate(Maker m, Maker ice, Snow? snow)
    {
        var here = Matrix4x4.CreateRotationY(-PI / 2) * Matrix4x4.CreateTranslation(GateAt.X, Court, GateAt.Y); // x runs along the wall, z looks out to the road.
        var was = snow?.At ?? default; if (snow != null) snow.At = here * m.At; In(m, here, () =>
        {
            var iw = ice.At; if (!ReferenceEquals(ice, m)) ice.At = here * iw; Func<Vector2, float> on = _ => -.1f; Vector2 S(float x, float z) => new(x, z);
            foreach (int s in (int[])[-1, 1]) { float a = s * Through, b = s * 6.6f; Dry(m, S(a, 2.3f), S(b, 2.3f), S(0, 1), on, 0, 4.3f, .35f, 30 + s, .85f); Dry(m, S(a, -2.3f), S(b, -2.3f), S(0, -1), on, 0, 4.3f, .35f, 33 + s, .85f); Dry(m, S(a, -2.3f), S(a, 2.3f), S(-s, 0), on, 0, 4.3f, .12f, 36 + s, .85f); Dry(m, S(b, -2.3f), S(b, 2.3f), S(s, 0), on, 0, 4.3f, .35f, 39 + s, .85f); m.Box(Beam, new(.55f, 4.3f, .60f), new Vector3(s * (Through - .22f), 2.15f, .9f), new(.85f), .04f); m.Box(Rust, new(.60f, .30f, .66f), new Vector3(s * (Through - .22f), .7f, .9f), new(.8f), .02f); }
            m.Box(Beam, new(2 * Through + .6f, .62f, .62f), new Vector3(0, 4.2f, .9f), new(.8f), .04f); for (int i = -5; i <= 5; i++) m.Box(Beam, new(.24f, .30f, 5.6f), new Vector3(i * 1.2f, 4.52f, 0), new(.7f), .02f);
            In(m, Matrix4x4.CreateTranslation(0, 4.65f, 0), () => { var i2 = ice.At; if (!ReferenceEquals(ice, m)) ice.At = Matrix4x4.CreateTranslation(0, 4.65f, 0) * i2; var sw = snow?.At ?? default; if (snow != null) snow.At = Matrix4x4.CreateTranslation(0, 4.65f, 0) * sw; Storey(m, 7.0f, 2.7f, 0, 3.0f, 1.2f, 2.3f, 2.05f, 40); Skirt(m, ice, snow, new(5.9f, 1.5f), 4.9f, new(8.5f, 4.2f), 3.1f, 1.5f, .6f, 41, 1.2f); Ridge(m, ice, snow, 5.9f, 1.7f, 4.8f, 6.5f, 42, false); ice.At = ReferenceEquals(ice, m) ? ice.At : i2; if (snow != null) snow.At = sw; });
            // One leaf still hangs. The other lies where the beam has thrown it, and the beam lies on it.
            void Leaf(Maker q) { for (int i = 0; i < 6; i++) q.Timber(Beam, new(-1.15f + .46f * i, 0, 0), new(-1.15f + .46f * i, 3.8f, 0), .445f, .13f, Vector3.UnitX, new Vector3(.55f + .3f * Dice(i, 35))); foreach (float y in (float[])[.5f, 1.9f, 3.3f]) q.Box(Rust, new(2.7f, .17f, .035f), new Vector3(0, y, .085f), new(.9f), .01f); }
            Things.Put(m, new(Through - .55f, .02f, -.6f), PI / 2 - .25f, Leaf); In(m, Matrix4x4.CreateRotationX(-PI / 2 + .07f) * Matrix4x4.CreateRotationY(.35f) * Matrix4x4.CreateTranslation(-.9f, .16f, -2.6f), () => Leaf(m));
            m.Log(Beam, new(-.35f, .62f, 4.4f), new(-1.0f, .55f, -3.4f), .30f, .27f, new(0, .05f, 0), new(.75f), .05f, 14); m.Tube(Rust, [new(-.95f, .555f, -2.9f), new(-1.02f, .55f, -3.75f)], _ => .325f, new(.8f), 14, null, 0, true); foreach (float z in (float[])[3.3f, 1.6f, -.1f, -1.7f]) m.Lash(Looks.Rope, new(-.56f + .083f * (z - 1.6f), .60f, z), Vector3.UnitZ, .30f, .035f, 3);
            if (!ReferenceEquals(ice, m)) ice.At = iw;
        }); if (snow != null) snow.At = was;
    }
}
