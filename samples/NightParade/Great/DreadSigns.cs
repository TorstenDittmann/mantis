using System.Numerics;
using Mantis.Rendering;
using MantisProject.Homes;
using static System.MathF;

namespace MantisProject.Great;

/// <summary>
/// What each of the great beasts has left along the last hundred metres of its way, see <see cref="Dread"/>. The one in the wind breaks trees and loses feathers. The lord went home on feet of ice. The nurse grows out to meet you, and children have
/// left their sandals. The one under the bell crept over the land, blind. The god of the monkeys reaches higher on every trunk. The sixth has left nothing but your own feet.
/// </summary>
internal static class DreadSigns
{
    private static float Dice(int k, uint salt = 0) => Maker.Dice(k, 9100 + salt);
    private static readonly Look Bark = new("cedar", new Wear(.6f, .3f, .15f) { Uneven = 1, Relief = 1.6f, Tint = new(.27f, .20f, .17f, .85f) }), Fresh = new("cedar", new Wear(.2f, 0) { Tint = new(1.25f, .92f, .58f, .8f) }), Dead = new("cedar", new Wear(.5f, .2f) { Uneven = 1, Relief = 1.4f, Tint = new(.95f, .90f, .84f, .85f) }),
        Mud = new("loam", new Wear(.6f, 0) { Uneven = 1, Relief = 1.5f, Wet = .75f, Tint = new(.66f, .52f, .36f, .7f) }), Quill = new("canvas", new Wear(.05f, .2f) { Both = true, Tint = new(.035f, .040f, .060f, .9f) }), Red = new("canvas", new Wear(.1f, 0) { Both = true, Uneven = .4f, Tint = new(.62f, .030f, .018f, .9f) }),
        Wets = new("ash", default) { Plain = new(new(.36f, .45f, .56f, 1), .92f, .07f) }, Root = new("cedar", new Wear(.4f, .3f, .25f) { Uneven = 1, Relief = 1.6f, Tint = new(.62f, .44f, .34f, .8f) });

    /// <summary>A tree that was broken: where it stood, to what side it fell, how high it broke, how far its head lies from its foot, how thick it is.</summary>
    private readonly record struct Fell(Dread.Way Way, float Before, float Side, float Turn, float High, float Long, float Thick)
    {
        public Vector3 Foot => Way.On(Before, Side);
        /// <summary>Straight back along the way, and turned a little from it.</summary>
        public Vector3 To { get { var back = Exact.Unit(Exact.Flat(Way.On(Before + 5) - Way.On(Before))); var (s, c) = Exact.SinCos(Turn); return Exact.Scale(back, c) + Exact.Scale(Exact.Right(back), s); } }
        public Vector3 At(float t) { Vector3 a = Foot + new Vector3(0, High, 0), b = Ground.On(Foot + Exact.Scale(To, Long), Thick * .5f); var p = Exact.Mix(a, b, t); float low = Ground.Height(p.X, p.Z) + Thick * (1 - .6f * t); return p.Y < low ? p with { Y = low } : p; }
    }
    private static readonly Fell[] Trees =
    [
        new(Dread.Tengu, 66, -4.6f, .10f, 3.6f, 9.0f, 0.32f), new(Dread.Tengu, 57, 5.2f, -.12f, 5.0f, 10.5f, 0.41f), new(Dread.Tengu, 47, -5.4f, .06f, 2.6f, 9.5f, 0.36f), new(Dread.Tengu, 38, 4.4f, -.05f, 4.2f, 10.0f, 0.43f), new(Dread.Tengu, 31, -4.2f, .16f, 1.7f, 8.5f, 0.34f),
        new(Dread.Temple, 74, 4.6f, 2.7f, .55f, 8.0f, 0.30f), new(Dread.Temple, 60, -5.4f, -2.5f, .8f, 9.0f, 0.35f), new(Dread.Temple, 41, -5.2f, -2.9f, .45f, 7.5f, 0.28f),
        new(Dread.Lord, 50, 4.8f, -.7f, 2.2f, 7.5f, 0.35f), new(Dread.Lord, 34, -4.8f, .9f, 1.4f, 7.0f, 0.32f),
    ];
    /// <summary>The bare trunks with its hands: how far before the shrine, on which side, and how high the highest hand is.</summary>
    private static readonly (float Before, float Side, float High)[] Bare_ = [(52, 3.2f, .7f), (43, -3.4f, 1.1f), (32, 3.1f, 1.5f), (22, 3.0f, 2.1f), (13, -3.2f, 2.9f), (5, 3.3f, 3.9f)];

    private static readonly Lazy<(Vector3 At, float Round)[]> Clear = new(() => [.. Trees.SelectMany(t => Enumerable.Range(0, 7).Select(i => (t.At(i / 6f), i < 2 ? 1.6f : 2.2f))), .. Bare_.Select(b => (Dread.Monkey.On(b.Before, b.Side), 1.8f)),
        .. Enumerable.Range(0, 30).Select(i => (Dread.Satori.On(8 + i * 1.6f), 1.5f)), .. Track!.Value.Select(p => (p, 2.0f))]);
    /// <summary>The way that the blind one took: over the road, beside it, and over it once more.</summary>
    private static readonly Lazy<Vector3[]> Track = new(() => [.. new (float, float)[] { (92, 9), (87, 4), (82, -1), (76, -3.6f), (68, -3.2f), (60, -3.9f), (51, -3.1f), (44, -3.5f), (38, -1), (33, 3.2f), (27, 4.2f), (20, 7) }.Select(q => Dread.Temple.On(q.Item1, q.Item2))]);
    /// <summary>No tree and no bush stands where one of these lies.</summary>
    public static bool Open(Vector3 p) { foreach (var way in Dread.Ways) if (Exact.Far(p, way.Middle()) < 125) { foreach (var (at, round) in Clear.Value) if (MathF.Abs(at.X - p.X) < round && Exact.Far(p, at) < round) return true; return false; } return false; }
    /// <summary>Nor does any grass where it crept, and on the path to the fire.</summary>
    public static bool Bare(Vector3 p)
    {
        if (Exact.Far(p, Dread.Temple.Middle()) < 110) { var by = Track.Value; for (int i = 0; i + 1 < by.Length; i++) if (Ground.SegmentFar(p, by[i], by[i + 1]) < 1.75f) return true; return false; }
        if (Exact.Far(p, Dread.Satori.Middle()) > 56) return false; foreach (var at in Path.Value) if (Exact.Far(p, at) < .95f) return true; return false;
    }
    private static readonly Lazy<Vector3[]> Path = new(() => [.. Enumerable.Range(0, 48).Select(i => Dread.Satori.On(7 + i))]);
    /// <summary>Whoever walks into a trunk is stopped by it, and also by one that lies.</summary>
    public static IEnumerable<Pillar> Solids()
    {
        foreach (var t in Trees) { yield return new(t.Foot, t.Thick * 1.05f, t.High, Pillar.Post); for (float s = .30f; s < .99f; s += .45f / t.Long) { var p = t.At(s); float up = p.Y - Ground.Height(p.X, p.Z), thick = t.Thick * (1 - .7f * s); if (up < 2.0f) yield return new(Ground.On(p), thick, up + thick, Pillar.Post); } }
        foreach (var (before, side, _) in Bare_) yield return new(Dread.Monkey.On(before, side), .24f, 5, Pillar.Post);
    }

    // ---------------------------------------------------------------- shapes

    /// <summary>Everything of one way lies in one house, with its shapes counted from this point of the land.</summary>
    private sealed record Part(Dread.Way Way, Vector3 Middle, House House);
    private static readonly Lazy<Part[]> Parts_ = new(() => [Made(Dread.Tengu, 48, 34, Wind), Made(Dread.Lord, 45, 40, Iron), Made(Dread.Roots, 44, 40, Grown), Made(Dread.Temple, 56, 44, Crept), Made(Dread.Monkey, 28, 34, Hands)]);
    private static Part Made(Dread.Way way, float before, float radius, Action<Maker, Maker, Func<Vector3, Vector3>> build)
    {
        var middle = way.On(before); return new(way, middle, new("great-dread-" + way.Id, (m, fine, _) => { build(m, fine, p => p - middle); foreach (var (t, i) in Trees.Select((t, i) => (t, i))) if (t.Way == way) Broken(m, fine, p => p - middle, t, i); }, radius) { Plain = 70 });
    }
    public static void Draw(Canvas canvas, ProjectGame w)
    {
        foreach (var p in Parts_.Value) if (Vector3.Distance(canvas.Eye, p.Middle) < 330) p.House.Draw(canvas, Matrix4x4.CreateTranslation(p.Middle));
    }

    private static void Broken(Maker m, Maker fine, Func<Vector3, Vector3> L, Fell t, int id)
    {
        var foot = L(t.Foot); var top = foot + new Vector3(0, t.High, 0); var to = t.To; bool frozen = t.Way == Dread.Lord; int sides = m.Coarse ? 7 : 12;
        // The stump stands on its roots, a little bent by what came, and ends in long splinters of pale wood.
        m.Tube(Bark, [foot + new Vector3(0, -.4f, 0), foot + new Vector3(0, .15f, 0), foot + new Vector3(0, t.High * .5f, 0) - to * .05f, top + to * .06f], u => t.Thick * (1.45f - .75f * Pow(u, .35f) + .12f * Sin(u * 9)), null, sides, null, id);
        for (int k = 0; k < 6; k++) { var (s, c) = SinCos(k * Tau / 6 + id); var out_ = new Vector3(s, 0, c); m.Tube(Bark, [foot + out_ * t.Thick * .5f + new Vector3(0, .38f, 0), foot + out_ * t.Thick * 1.5f + new Vector3(0, .10f, 0), foot + out_ * t.Thick * 2.8f + new Vector3(0, -.16f, 0)], u => t.Thick * (.42f - .30f * u), null, m.Coarse ? 4 : 7); }
        for (int k = 0; k < 22; k++) { float a = k * 2.4f, r = t.Thick * .74f * Sqrt((k + .5f) / 22); var (s, c) = SinCos(a); var o = top + new Vector3(s * r, -.14f, c * r); float up = (.30f + .95f * Dice(k + id * 20, 1)) * (Vector3.Dot(new(s, 0, c), to) > 0 ? .45f : 1.2f); m.Timber(Fresh, o, o + new Vector3(0, up, 0) + to * (.22f * up), .105f * (t.Thick / .32f), .040f, Vector3.Normalize(new(c, 0, -s)), null, .001f); }
        // The rest hangs from it by a strip of bark, and its head lies on the ground.
        var line = Enumerable.Range(0, 9).Select(i => L(t.At(i == 0 ? .075f : i / 8f))).ToArray(); m.Tube(Bark, line, u => t.Thick * (.92f - .74f * u + .05f * Sin(u * 23)), null, sides, null, id + 5, true);
        for (int k = 0; k < 16; k++) { var o = line[0] + new Vector3(Dice(k + id * 9, 3) - .5f, Dice(k + id * 9, 4) - .3f, Dice(k + id * 9, 5) - .5f) * t.Thick * 1.4f; m.Timber(Fresh, o, o - to * (.25f + .65f * Dice(k + id * 9, 6)) + new Vector3(0, -.05f, 0), .095f, .034f, Vector3.UnitY, null, .001f); }
        for (int k = 0; k < 7; k++) { float u = .05f + .05f * k; var p = L(t.At(u)); var way = Vector3.Normalize(line[1] - line[0]); var side = Vector3.Normalize(Vector3.Cross(way, Vector3.UnitY)); var (s, c) = SinCos(k * 2.4f + id); var out_ = side * c + Vector3.Cross(side, way) * s; m.Tube(Bark, [p, p + out_ * t.Thick * 1.3f, p + out_ * (t.Thick * 1.3f + .35f * Dice(k + id * 9, 11)) + way * .12f], q => .055f * (1.1f - .6f * q), null, 6, null, k, true); }
        int many = m.Coarse ? 24 : 52; for (int k = 0; k < many; k++)
        {
            // Boughs stand off to both sides and upward, and what was under the trunk is pressed flat.
            float u = .30f + .68f * k / many; var p = L(t.At(u)); var way = Vector3.Normalize(line[Min8(u) + 1] - line[Min8(u)]); var side = Vector3.Normalize(Vector3.Cross(way, Vector3.UnitY)); float a = k * 2.4f; var (s, c) = SinCos(a); var out_ = Vector3.Normalize(side * c + Vector3.Cross(side, way) * Abs(s) * .9f + way * .75f); float l = (2.7f - 2.1f * u) * (.70f + .6f * Dice(k + id * 50, 7));
            var tip = p + out_ * l + new Vector3(0, -.18f * l, 0); var mid = (p + tip) * .5f + new Vector3(0, .10f * l, 0); m.Tube(Bark, [p, mid, tip], q => .036f * (1.1f - u) * (1.1f - .85f * q) + .006f, new(.8f), m.Coarse ? 4 : 5); if (frozen) { for (int j = 0; j < 4; j++) { var at = Vector3.Lerp(mid, tip, j / 3f); m.Tube(Pass.Snow.Ice, [at, at + new Vector3(0, -.12f - .22f * Dice(k * 4 + j, 8), 0)], q => .020f * (1.05f - q), null, 5); } continue; }
            int leaves = m.Coarse ? 9 : 20; for (int j = 0; j < leaves; j++) { float q = .18f + .82f * j / leaves; var at = q < .5f ? Vector3.Lerp(p, mid, q * 2) : Vector3.Lerp(mid, tip, q * 2 - 1); int z = j % 2 * 2 - 1; var across = Vector3.Normalize(Vector3.Cross(out_, Vector3.UnitY)) * z; var end = at + (across * .75f + out_ * .7f) * l * .30f * (1.15f - .6f * q) + new Vector3(0, -.07f, 0); (m.Coarse ? m : fine).Stalk(Looks.Leafy, at, end, m.Coarse ? .13f : .070f, new Vector3(.50f, .86f, .44f) * (.65f + .55f * Dice(j + k * 31, 9))); }
        }
        static int Min8(float u) => Math.Min(7, (int)(u * 8));
    }

    /// <summary>Feathers as long as an arm, in the trunks and in the road.</summary>
    private static void Wind(Maker m, Maker fine, Func<Vector3, Vector3> L)
    {
        void Feather(Vector3 tip, Vector3 up, float l, float turn)
        {
            up = Vector3.Normalize(up); var side = Vector3.Normalize(Vector3.Cross(up, Exact.SinCos(turn) is var (s, c) ? new Vector3(s, .2f, c) : default)); var bend = Vector3.Cross(side, up); Vector3 On(float t) => tip + up * (l * (t - .12f)) + bend * (l * .16f * t * t);
            m.Sheet(Quill, (u, v) => { float x = u * 2 - 1, wide = .15f * l * Pow(Sin(PI * Math.Clamp(.10f + .90f * v, 0, 1)), .55f) * (x < 0 ? .62f : 1.15f), torn = v > .3f ? .16f * Max(0, Sin(v * 31 + x * 2)) * Abs(x) : 0; return On(.22f + .80f * v) + side * (x * wide * (1 - torn)) - up * (Abs(x) * wide * .9f) + bend * (Abs(x) * wide * .25f); }, 8, 22, bend, (u, v) => new(u * .3f, v), (u, v) => new(Vector3.Lerp(new(1, 1, 1.1f), new(4.2f, 5.4f, 8.5f), Pow(Abs(u * 2 - 1), 3) * .8f + .2f * v), 1));
            m.Tube(Looks.Straw, [On(0), On(.3f), On(.6f), On(1.0f)], t => .017f * l * (1.1f - t), null, 6);
        }
        var w = Dread.Tengu; { var t = Trees[1]; var road = Exact.Unit(Exact.Flat(w.On(t.Before + 4) - t.Foot)); Feather(L(t.Foot) + new Vector3(0, t.High + .15f, 0) + road * t.Thick * 1.6f, new Vector3(0, -1, 0) + road * .42f, 3.1f, Atan2(t.To.X, t.To.Z) + PI); } Feather(L(w.On(44, 2.3f)) + new Vector3(0, .05f, 0), new(.25f, 1, .1f), 1.7f, 2.3f); Feather(L(w.On(71, -1.9f)) + new Vector3(0, .05f, 0), new(-.4f, 1, .3f), 1.5f, 2.3f); Feather(L(w.On(36, -2.2f)) + new Vector3(0, .05f, 0), new(.1f, 1, -.5f), 1.05f, 4.0f); Feather(L(w.On(28, 1.8f)) + new Vector3(0, .05f, 0), new(-.2f, 1, -.2f), 1.25f, 5.2f);
        foreach (var (i, high) in ((int, float)[])[(0, 1.7f), (1, 2.3f), (3, 2.0f), (3, 2.9f)]) { var t = Trees[i]; var toward = Exact.Unit(Exact.Flat(w.On(t.Before) - t.Foot)); Feather(L(t.Foot) + new Vector3(0, high, 0) + toward * t.Thick * .7f, toward + new Vector3(0, .35f, 0) - t.To * .5f, 1.0f, i + high); }
    }

    /// <summary>One line of feet in iron, toward the castle. Where each of them stood the snow has turned to ice, and it has not thawed since.</summary>
    private static void Iron(Maker m, Maker fine, Func<Vector3, Vector3> L)
    {
        int k = 0; for (float d = 84; d > 4; d -= 1.55f, k++)
        {
            float s = k % 2 * 2 - 1; Vector3 at = Dread.Lord.On(d, .55f * Sin(d * .13f) + s * .34f), on = Exact.Unit(Exact.Flat(Dread.Lord.On(d - 1, .55f * Sin((d - 1) * .13f) + s * .34f) - at)); var side = Exact.Right(on);
            // A sole in two parts, wide in front, and splinters of ice that stand up round it where the weight came down.
            void Plate(float from, float to, float wide) => m.Sheet(Pass.Snow.Ice, (u, v) => { float x = u * 2 - 1, y = v * 2 - 1, round = Sqrt(Max(0, 1 - Pow(Abs(y), 3.2f))); var p = at + on * float.Lerp(from, to, v) + side * (x * wide * round); return L(Ground.On(p, .050f - .012f * (1 - x * x) * round)); }, 6, 8, Vector3.UnitY, (u, v) => new(u, v), (_, _) => new(.16f, .34f, .52f, 1));
            Plate(-.42f, -.13f, .19f); Plate(-.08f, .48f, .26f);
            for (int i = 0; i < 9; i++) { float a = i / 9f * Tau + Dice(k * 9 + i, 20) * .5f; var (sn, cs) = SinCos(a); var p = at + side * (sn * .31f) + on * (.03f + cs * .54f); var o = L(Ground.On(p, .0f)); m.Tube(Pass.Snow.Ice, [o, o + (side * sn + on * cs) * .07f + new Vector3(0, .05f + .13f * Dice(k * 9 + i, 21), 0)], q => .030f * (1.02f - q), null, 4); }
        }
    }

    /// <summary>Roots over the road, more of them with every step, and all of them come from the hill. Between them stand small sandals.</summary>
    private static void Grown(Maker m, Maker fine, Func<Vector3, Vector3> L)
    {
        for (int k = 0; k < 30; k++)
        {
            float near = k / 29f, d = 82 - 70 * Pow(near, .8f), side = k % 2 * 2 - 1, thick = .055f + .10f * near * (.4f + .6f * Dice(k, 30)), wave = Dice(k, 31) * Tau; int n = m.Coarse ? 9 : 22; var line = new Vector3[n + 1];
            for (int i = 0; i <= n; i++) { float t = (float)i / n; var p = Dread.Roots.On(d + 11 * t - 4, side * (7.5f - 15 * t * (.55f + .45f * Dice(k, 32))) + .8f * Sin(wave + t * 8) + .30f * Sin(wave * 3 + t * 21)); line[i] = L(Ground.On(p, thick * (.05f - 1.9f * (t * 2 - 1) * (t * 2 - 1) + .60f * Sin(wave + t * 15)))); }
            m.Tube(Root, line, t => thick * (1.35f - 1.0f * t) * (1 + .30f * Pow(Abs(Sin(t * 11 + wave)), 6) + .10f * Sin(t * 47)), null, m.Coarse ? 5 : 9, null, k, true);
            for (int j = 0; j < 3; j++) { float t = .3f + .2f * j; int i = (int)(t * n); var way = Vector3.Normalize(line[i + 1] - line[i]); var out_ = Vector3.Normalize(Vector3.Cross(way, Vector3.UnitY)) * (j % 2 * 2 - 1) + way * .8f; var a = line[i]; Vector3 On(float q) { var p = a + out_ * (q * (1.0f + Dice(k * 3 + j, 33))); return L(Ground.On(p + (Ground.On(Dread.Roots.On(44)) - L(Ground.On(Dread.Roots.On(44)))), .02f - .05f * q)); } m.Tube(Root, [a, On(.35f), On(.7f), On(1)], q => thick * .42f * (1.05f - .85f * q), null, m.Coarse ? 4 : 6); }
        }
        foreach (var (before, side, i) in ((float, float, int)[])[(70, -2.2f, 0), (54, 2.5f, 1), (40, 2.4f, 2), (33, -2.3f, 3), (24, 2.2f, 4), (20, 2.6f, 5), (15, -2.4f, 6)])
        {
            // They look back along the way, as one leaves them before a house.
            var at = Dread.Roots.On(before, side); var back = Exact.Unit(Exact.Flat(Dread.Roots.On(before + 2, side) - at)); var x = Exact.Right(back); var tone = new Vector3(1.05f, .86f, .56f) * (.7f + .4f * Dice(i, 40));
            foreach (int s in (int[])[-1, 1]) { Vector3 P(float a, float b, float up) => L(Ground.On(at + x * (s * .062f + a) + back * b, .045f + up)); m.Sheet(Looks.Straw, (u, v) => { float a = u * Tau; var (sn, cs) = SinCos(a); return P(cs * .040f * v * (1 + .2f * sn), sn * .095f * v, .012f + .004f * Sin(v * 40)); }, 20, 6, Vector3.UnitY, (u, v) => new(u * 2, v), (_, _) => new(tone, 1)); foreach (int q in (int[])[-1, 1]) m.Tube(Looks.Straw, [P(0, .060f, .016f), P(q * .028f, .015f, .042f), P(q * .038f, -.045f, .014f)], _ => .0055f, new(.75f, .10f, .08f), 6); }
        }
    }

    /// <summary>A belly as wide as a cart, dragged over the land, and beside it the hands that pulled it: four fingers, full of water.</summary>
    private static void Crept(Maker m, Maker fine, Func<Vector3, Vector3> L)
    {
        var by = Track.Value; Vector3 On(float t) { t = Math.Clamp(t, 0, 1) * (by.Length - 1); int i = Math.Min((int)t, by.Length - 2); t -= i; Vector3 a = by[Math.Max(0, i - 1)], b = by[i], c = by[i + 1], d = by[Math.Min(by.Length - 1, i + 2)]; return .5f * (2 * b + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t * t + (3 * b - a - 3 * c + d) * t * t * t); }
        Vector3 Way(float t) => Vector3.Normalize(Exact.Flat(On(t + .008f) - On(t - .008f))); int rows = m.Coarse ? 110 : 260;
        m.Sheet(Mud, (u, v) => { var w = Way(v); float x = u * 2 - 1, wide = .95f * (1 + .22f * Maker.Wave(v * 34, u > .5f ? 2 : 7, 9140) + .30f * Maker.Wave(v * 190, u > .5f ? 3 : 9, 9142)), edge = Max(Pow(Abs(x), 6), Max(1 - Math.Clamp(v / .05f, 0, 1), Math.Clamp((v - .95f) / .05f, 0, 1))), rim = Exp(-Pow((Abs(x) - .82f) / .10f, 2)); var p = On(v) + new Vector3(-w.Z, 0, w.X) * (x * wide); return L(Ground.On(p, .050f + .07f * rim - .20f * edge + .020f * Sin(x * 15 + 2.2f * Maker.Wave(v * 22, 1, 9143)) * (1 - x * x))); }, m.Coarse ? 16 : 34, rows, Vector3.UnitY, (u, v) => { var p = On(v); var w = Way(v); p += new Vector3(-w.Z, 0, w.X) * (u * 2 - 1); return new(p.X * .8f, p.Z * .8f); }, (u, v) => new(new Vector3(1.45f, 1.55f, 1.62f) * (.85f + .30f * Maker.Wave(v * 60, u * 4, 9141) + .30f * Sin((u * 2 - 1) * 15 + 2.2f * Maker.Wave(v * 22, 1, 9143)) + .16f * Sin((u * 2 - 1) * 34 + 3 * Maker.Wave(v * 30, 2, 9144))), 1));
        for (int k = 0; k < (m.Coarse ? 700 : 2200); k++) { float t = Dice(k, 50), s = k % 2 * 2 - 1; var w = Way(t); var side = new Vector3(-w.Z, 0, w.X); var p = On(t) + side * (s * (.62f + .75f * Dice(k, 51))); var tip = p + side * (s * (.08f + .22f * Dice(k, 52))) + w * (.30f + .35f * Dice(k, 53)); if (Island.Isle.RoadOff(p.X, p.Z) < 1.6f) continue; m.Stalk(Looks.Leafy, L(Ground.On(p)), L(Ground.On(tip, .05f + .07f * Dice(k, 54))), m.Coarse ? .08f : .045f, Vector3.Lerp(new(.55f, .95f, .36f), new(1.15f, 1.15f, .50f), Dice(k, 55)) * .8f); }
        // Where the belly lay heaviest it has pressed long hollows, and water stands in them.
        for (int k = 0; k < 15; k++) { float t = .05f + .062f * k, l = .40f + .80f * Dice(k, 57), wide = .11f + .15f * Dice(k, 58), off = .35f * (Dice(k, 59) - .5f); m.Sheet(Wets, (u, v) => { var (sn, cs) = SinCos(u * Tau); float r = v * (1 + .20f * Sin(u * Tau * 2 + k) + .14f * Sin(u * Tau * 5 + k * 2)); var w = Way(t); var side = new Vector3(-w.Z, 0, w.X); var p = On(t) + w * (cs * l * r) + side * (off + sn * wide * r); return L(Ground.On(p, .092f)); }, 22, 3, Vector3.UnitY, (u, v) => new(u, v)); }
        for (int k = 0; k < 34; k++)
        {
            float t = .04f + .92f * k / 34, s = k % 2 * 2 - 1; var w = Way(t); var side = new Vector3(-w.Z, 0, w.X) * s; var at = On(t) + side * 1.5f; var ahead = Vector3.Normalize(w + side * .35f); var x = new Vector3(-ahead.Z, 0, ahead.X);
            void Pool(Vector3 mid, Vector3 along, float l, float wide) { var across = new Vector3(-along.Z, 0, along.X); m.Sheet(Mud, (u, v) => { var (sn, cs) = SinCos(u * Tau); float r = 1 + .5f * v; return L(Ground.On(mid + along * (cs * l * r) + across * (sn * wide * r), .045f - .05f * v)); }, 14, 2, Vector3.UnitY, (u, v) => new(u, v)); m.Sheet(Wets, (u, v) => { var (sn, cs) = SinCos(u * Tau); return L(Ground.On(mid + along * (cs * l * v) + across * (sn * wide * v), .048f)); }, 14, 2, Vector3.UnitY, (u, v) => new(u, v)); }
            Pool(at, ahead, .17f, .15f); for (int f = 0; f < 4; f++) { float a = -.75f + .5f * f; var (sn, cs) = SinCos(a); var out_ = ahead * cs + x * sn; Pool(at + out_ * .34f, out_, .15f, .050f); }
        }
    }

    /// <summary>Dead trunks without bark, and red hands on them. On the first they are at the height of a knee.</summary>
    private static void Hands(Maker m, Maker fine, Func<Vector3, Vector3> L)
    {
        for (int k = 0; k < Bare_.Length; k++)
        {
            var (before, side, high) = Bare_[k]; var foot = L(Dread.Monkey.On(before, side)); const float r = .21f, tall = 5.2f; float R(float y) => r * (1.25f - .55f * Pow(Math.Clamp(y / tall, 0, 1), .8f)) * (1 + .5f * Exp(-y * 4)); Vector3 Core(float y) => foot + new Vector3(.10f * Sin(y * .9f + k), y, .08f * Sin(y * .7f + k * 2));
            m.Tube(Dead, [.. Enumerable.Range(0, 12).Select(i => Core(-.3f + (tall + .3f) * i / 11f))], t => R(-.3f + (tall + .3f) * t), null, m.Coarse ? 8 : 16, null, k, true); for (int i = 0; i < 8; i++) { var (s, c) = SinCos(i * 2.4f); var o = Core(tall - .1f) + new Vector3(s, 0, c) * .09f; m.Timber(Fresh, o, o + new Vector3(s * .05f, .2f + .5f * Dice(k * 8 + i, 60), c * .05f), .07f, .024f, new(c, 0, -s), null, .001f); }
            // Every branch has been torn off close to the trunk, or hangs.
            for (int i = 0; i < 5; i++) { float y = 2.1f + .62f * i, a = i * 2.3f + k; var (s, c) = SinCos(a); var out_ = new Vector3(s, .35f, c); float l = .25f + .9f * Dice(k * 5 + i, 61); m.Tube(Dead, [Core(y), Core(y) + out_ * (R(y) + l * .5f), Core(y) + out_ * (R(y) + l) + new Vector3(0, .1f, 0)], t => .060f * (1.1f - .7f * t), null, 7, null, i, true); }
            // Whoever comes sees them: they look back along the way, and a little toward the road.
            var back = Exact.Unit(Exact.Flat(Dread.Monkey.On(before + 5) - Dread.Monkey.On(before, side))); float face = Atan2(back.X, back.Z); int many = 2 + k / 2; for (int i = 0; i < many; i++) Hand(high - i * .62f, face + (i % 2 == 0 ? -.18f : .30f) + .2f * (Dice(k * 7 + i, 62) - .5f), i % 2 == 0, i);
            void Hand(float y, float a, bool left, int own)
            {
                if (y < .35f) return; float flip = left ? -1 : 1; Vector3 On(float x, float up) { var (s, c) = SinCos(a + flip * x / (R(y) + .004f)); var core = Core(y + up); return core + new Vector3(s, 0, c) * (R(y + up) + .009f); }
                void Patch(float x0, float y0, float x1, float y1, float w0, float w1) { float dx = x1 - x0, dy = y1 - y0, l = Sqrt(dx * dx + dy * dy), nx = -dy / l, ny = dx / l; m.Sheet(Red, (u, v) => { float q = u * 2 - 1, t = v, w = float.Lerp(w0, w1, t) * Sqrt(Max(0, 1 - Pow(Abs(t * 2 - 1), 5))); return On(x0 + dx * t + nx * q * w, y0 + dy * t + ny * q * w); }, 4, 8, On(0, 0) - Core(y), (u, v) => new(u * .1f, v * .1f), (u, v) => new(Vector3.One * (.75f + .5f * Dice(own * 3 + (int)(v * 5), 63)), 1)); }
                Patch(0, -.10f, .01f, .10f, .075f, .095f); for (int f = 0; f < 4; f++) { float x = -.066f + .046f * f, lean = (f - 1.5f) * .040f, l = f is 1 or 2 ? .235f : .19f; Patch(x, .095f, x + lean, .095f + l, .019f, .016f); }
                Patch(-.085f, -.05f, -.150f, .015f, .020f, .015f); for (int f = 0; f < 3; f++) { float x = -.05f + .05f * f, l = .12f + .28f * Dice(own * 5 + f + k * 11, 64); Patch(x, -.09f, x + .004f, -.10f - l, .010f, .005f); }
            }
        }
    }
}
