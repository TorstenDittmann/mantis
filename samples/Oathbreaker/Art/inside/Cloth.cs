using System.Numerics;
using static System.MathF;
using static Shape;

/// <summary>
/// The lord's red cloth: banners on poles beside the pillars, and a carpet from the door to the throne. The picture comes from Weave.cs, here is
/// only how it hangs, lies and has been torn. A banner's top is at zero, a carpet lies at zero.
/// </summary>
static class Cloth
{
    static float Length(float x, float y) => Sqrt(x * x + y * y);

    /// <summary>A sheet stands where the first function says, for metres across and along, and is there wherever the second one is negative.</summary>
    internal record Sheet(float West, float East, float From, float To, Func<float, float, Vector3> At, Func<float, float, float> Lost);

    /// <summary>A banner 1.3 metres wide and 5.2 long, with a forked end that has frayed.</summary>
    static Sheet Banner(int seed)
    {
        uint s = (uint)seed * 83 + 5; float a0 = 1.7f * seed, torn = seed == 1 ? 1 : .35f;
        return new(-.70f, .70f, .034f, 5.36f, (x, h) =>
        {
            float sag = Smooth(.05f, 1.7f, h), z = sag * (.042f * Sin(x * 9.2f + .7f * Sin(h * .8f + a0) + a0) + .018f * Sin(x * 19 + .5f * h + 2 * a0) + .060f * Noise(new(x * .6f, h * .55f, 0), s)) + (1 - sag) * .010f * Sin(x * 24);
            return new(x * (1 - .035f * sag), -h, z + .030f * Smooth(3, 5.2f, h) * Sin(x * 5 + h * 1.3f + a0) + .004f * Noise(new(x * 9, h * 7, 5), s));
        }, (x, h) =>
        {
            // The edges have frayed, most of all below, and moths and blades have been at it.
            float d = Abs(x) - .645f + Noise(new(x * 7, h * 3, 1), s) * .013f + Noise(new(x * 30, h * 23, 2), s) * .007f; d = Max(d, h - 5.16f + .52f * (1 - Abs(x) / .65f) + .10f * torn * Noise(new(x * 9, 0, 3), s) + .06f * Noise(new(x * 57, h * 2, 4), s));
            float bite = Noise(new(x * 2.3f, h * 1.5f, 7), s) + .35f * Noise(new(x * 9, h * 8, 8), s) + .10f * Noise(new(x * 31, h * 27, 9), s) + .16f * Smooth(2.4f, 5.2f, h) * torn; d = Max(d, (bite - .72f + .10f * torn) * .2f);
            if (seed != 1) return d; float v = h - 3.1f, cut = Abs(x - .16f - .13f * v - .012f * Noise(new(v * 9, 0, 0), s)); return Max(d, .022f * Smooth(.62f, .1f, Abs(v)) - cut);
        });
    }
    /// <summary>A banner that has come down and lies in a heap.</summary>
    static Sheet Heap(int seed)
    {
        uint s = (uint)seed * 83 + 5; float Rim(float x, float z) => Length(x / .95f, z / .66f) - .86f - .22f * Noise(new(x * 2.1f, 1, z * 2.1f), s) - .05f * Noise(new(x * 9, 1, z * 9), s);
        return new(-1.15f, 1.15f, -.85f, .85f, (x, z) =>
        {
            var p = new Vector3(x, 0, z); var q = p + .18f * new Vector3(Noise(p * 1.9f, s + 1), 0, Noise(p * 1.9f, s + 2)); float ridge = 1 - Abs(Noise(new(q.X * 3.1f + q.Z * 1.2f, 0, q.Z * 5.4f), s + 3)) * 1.6f, small = 1 - Abs(Noise(new(q.X * 8, 3, q.Z * 6), s + 4)) * 1.8f, edge = Rim(x, z);
            return new(x, .004f + Smooth(0, -.14f, edge) * .03f + Smooth(.05f, -.60f, edge) * (.10f + .15f * Max(0, ridge) + .045f * small), z);
        }, (x, z) => Rim(x, z) * .5f);
    }

    /// <summary>
    /// The carpet, 2.6 metres wide, in lengths of four metres. The first is only trodden, the second has slipped into a fold, and the third is the end
    /// at the door, where most boots have gone over it.
    /// </summary>
    static Sheet Runner(int which)
    {
        uint s = (uint)which * 59 + 11; float still(float z) => Smooth(2, 1.45f, Abs(z));
        float Lost(float x, float z)
        {
            float d = Abs(x) - 1.29f + .010f * still(z) * Noise(new(x, 0, z * 9), s) + .007f * Noise(new(x * 20, 0, z * 33), s), walked = Smooth(1.0f, .2f, Abs(x));
            float hole = Noise(new(x * 1.7f, 5, z * 1.2f), s) + .40f * Noise(new(x * 7, 6, z * 5), s) + .12f * Noise(new(x * 29, 7, z * 25), s) + .12f * walked; d = Max(d, (hole - (which == 0 ? .88f : .72f)) * .22f - .2f * (1 - still(z)));
            return which == 2 ? Max(d, (z - 1.42f + .32f * Noise(new(x * 1.9f, 0, 2), s) + .10f * Noise(new(x * 13, 0, 3), s) + .04f * Noise(new(x * 51, 0, 4), s)) * .8f) : d;
        }
        return new(-1.32f, 1.32f, -2, 2, (x, z) =>
        {
            float y = .012f + still(z) * .010f * (1 + Noise(new(x * 1.4f, 0, z * 1.1f), s)) + .008f * Smooth(1.05f, 1.28f, Abs(x)) * (1 + Sin(z * 11 + 3 * Noise(new(0, 0, z), s))) * still(z);
            if (which == 1) { float at = z - .35f - .30f * x - .12f * Sin(x * 2.3f), side = Smooth(-1.1f, .5f, x); y += side * .052f * Bell(at, .085f) + side * .022f * Bell(at - .27f, .06f); } return new(x, .003f + (y - .003f) * Smooth(.004f, -.022f, Lost(x, z)), z);
        }, Lost);
    }
    /// <summary>The carpet over the three steps and on to the foot of the throne. The lowest step's edge is at zero, and it climbs along -Z.</summary>
    static Sheet Steps()
    {
        const uint s = 401; Vector2[] way = [new(2.8f, .012f), new(.10f, .012f), new(.050f, .05f), new(.034f, .37f), new(-.010f, .415f), new(-.915f, .415f), new(-.955f, .45f), new(-.966f, .77f), new(-1.010f, .815f), new(-1.915f, .815f), new(-1.955f, .85f), new(-1.966f, 1.17f), new(-2.010f, 1.215f), new(-4.80f, 1.215f)];
        float Lost(float x, float l) => Max(Max(Abs(x) - 1.29f + .009f * Noise(new(x, 0, l * 9), s) * Smooth(0, .5f, l) + .007f * Noise(new(x * 20, 0, l * 33), s), (Noise(new(x * 2.1f, 0, l * 1.5f), s) + .4f * Noise(new(x * 7, 0, l * 6), s) + .12f * Noise(new(x * 29, 7, l * 25), s) - .80f) * .22f - .2f * Smooth(.5f, 0, l)), l - 8.45f + .10f * Noise(new(x * 6, 0, 9), s) + .03f * Noise(new(x * 47, 0, 9), s));
        return new(-1.32f, 1.32f, 0, 8.6f, (x, l) =>
        {
            float left = l; int i = 0; while (i + 2 < way.Length && left > Vector2.Distance(way[i], way[i + 1])) { left -= Vector2.Distance(way[i], way[i + 1]); i++; } var a = way[i]; var t = Vector2.Normalize(way[i + 1] - a); var at = a + t * left; var up = new Vector2(t.Y, -t.X);
            at += up * (.009f * (1 + Noise(new(x * 1.5f, 0, l * 1.3f), s)) * Smooth(0, .4f, l) - .009f * Smooth(-.022f, .004f, Lost(x, l))); return new(x, at.Y, at.X);
        }, Lost);
    }

    /// <summary>The triangles of a sheet, cut off along the line where it ends.</summary>
    internal static Solid Cut(string name, Sheet c, float cell)
    {
        int nu = (int)Ceiling((c.East - c.West) / cell), nv = (int)Ceiling((c.To - c.From) / cell), w = nu + 1; float du = (c.East - c.West) / nu, dv = (c.To - c.From) / nv; var lost = new float[w * (nv + 1)]; Parallel.For(0, nv + 1, j => { for (int i = 0; i <= nu; i++) lost[j * w + i] = c.Lost(c.West + i * du, c.From + j * dv); });
        var at = new List<Vector2>(); var index = new List<int>(); var own = new Dictionary<int, int>(); var between = new Dictionary<(int, int), int>(); Vector2 Of(int k) => new(c.West + k % w * du, c.From + k / w * dv);
        int Corner(int k) { if (!own.TryGetValue(k, out int v)) { own[k] = v = at.Count; at.Add(Of(k)); } return v; }
        int Cross(int a, int b) { var key = (Math.Min(a, b), Math.Max(a, b)); if (!between.TryGetValue(key, out int v)) { between[key] = v = at.Count; at.Add(Vector2.Lerp(Of(a), Of(b), Math.Clamp(lost[a] / (lost[a] - lost[b]), .06f, .94f))); } return v; }
        void Three(int a, int b, int d)
        {
            Span<int> k = [a, b, d]; var some = new List<int>(4); for (int i = 0; i < 3; i++) { int p = k[i], q = k[(i + 1) % 3]; if (lost[p] < 0) some.Add(Corner(p)); if (lost[p] < 0 != lost[q] < 0) some.Add(Cross(p, q)); }
            for (int i = 2; i < some.Count; i++) index.AddRange([some[0], some[i - 1], some[i]]);
        }
        for (int j = 0; j < nv; j++) for (int i = 0; i < nu; i++) { int a = j * w + i, b = a + 1, d = a + w, e = d + 1; if ((i + j & 1) == 0) { Three(a, b, e); Three(a, e, d); } else { Three(a, b, d); Three(b, e, d); } }
        const float e0 = .004f; var out_ = at.Select(p => { var n = Vector3.Cross(c.At(p.X + e0, p.Y) - c.At(p.X - e0, p.Y), c.At(p.X, p.Y + e0) - c.At(p.X, p.Y - e0)); return n.LengthSquared() > 1e-16f ? Vector3.Normalize(n) : Vector3.UnitY; }).ToArray();
        return new() { Name = name, At = [.. at.Select(p => c.At(p.X, p.Y))], Out = out_, Index = [.. index], Edge = [.. at.Select(p => .5f + .5f * Smooth(-.035f, 0, c.Lost(p.X, p.Y)))], Id = [.. at.Select(_ => (byte)1)], Mix = new byte[at.Count] };
    }
    static Solid Turned(Solid s) { s.Out = [.. s.Out.Select(o => -o)]; for (int t = 0; t < s.Index.Length; t += 3) (s.Index[t + 1], s.Index[t + 2]) = (s.Index[t + 2], s.Index[t + 1]); return s; }

    /// <summary>The pole of a banner. It reaches from a plate on the pillar, at +X, to a spear's head at -X.</summary>
    static void Pole(Vector3 p, Pile pile)
    {
        pile.Add(Max(Length(p.Y, p.Z) - .019f - .0012f * Sin(p.X * 60), Max(-.80f - p.X, p.X - 1.12f)), Part.Iron); foreach (float x in (float[])[-.76f, -.70f, .74f]) pile.Melt(Torus(new(p.Y, p.X - x, p.Z), .020f, .010f), Part.Iron, .006f);
        var t = new Vector2(p.X + .80f, Length(p.Y, p.Z * 2.6f)); float spear = Max(t.Y - .055f * Smooth(-.24f, -.07f, t.X) * Smooth(.01f, -.05f, t.X) - .004f, Max(-.24f - t.X, t.X)); pile.Melt(spear * .6f, Part.Gold, .008f);
        // The banner's loops.
        { float k = Math.Clamp(Round(p.X / .30f), -2, 2) * .30f, ring = Length(p.Y + .010f, p.Z) - .030f; pile.Add(Max(Abs(ring) - .004f, Abs(p.X - k) - .045f), Part.Velvet); }
        // A scroll under it takes the weight.
        var c = new Vector2(p.X, p.Y); float curl = 99; Vector2 from = default; for (int i = 0; i <= 26; i++) { float u = i / 26f, a = -.3f + 5.6f * u * u, r = .10f * (1 - .72f * u); var at = u < .5f ? new Vector2(1.10f - .62f * u * 2, -.62f + .50f * Pow(u * 2, 1.7f)) : new Vector2(.48f - .085f + .085f * Cos((u - .5f) * 9), -.12f + .085f * (1 - (u - .5f) * .9f) * Sin((u - .5f) * 9)); if (i > 0) curl = Min(curl, Segment(c, from, at)); from = at; }
        pile.Melt(Max(curl - .011f, Abs(p.Z) - .015f), Part.Iron + 1, .006f); pile.Melt(Box(p - new Vector3(1.115f, -.28f, 0), new(.012f, .46f, .055f), .004f), Part.Iron + 1, .006f); foreach (float y in (float[])[.10f, -.28f, -.66f]) pile.Melt(Ellipsoid(p - new Vector3(1.10f, y, 0), new(.016f, .022f, .022f)), Part.Iron + 2, .003f);
    }

    public static void Hang(Yard yard)
    {
        for (int i = 0; i < 3; i++) { int k = i; yard.Lay($"banner{k}", () => Turned(Cut($"banner{k}", Banner(k), .0125f)), [6000, 1700, 420], .5f, .004f); }
        for (int i = 0; i < 2; i++) { int k = i; yard.Lay($"heap{k}", () => Turned(Cut($"heap{k}", Heap(k + 1), .0125f)), [4500, 1300, 320], .4f); }
        for (int i = 0; i < 3; i++) { int k = i; yard.Lay($"runner{k}", () => Turned(Cut($"runner{k}", Runner(k), .0125f)), [k == 0 ? 4200 : 5600, 1200, 280], .3f); }
        yard.Lay("runner_steps", () => Cut("runner_steps", Steps(), .0125f), [8000, 2200, 500], .4f);
        yard.Cut("pole", Fittings.Of(Pole), new(-1.08f, -.78f, -.08f), new(1.14f, .20f, .08f), .0062f, [7000, 1900, 400], far: .3f, edge: .008f);
        yard.Pack("cloth"); yard.Show();
    }
}
