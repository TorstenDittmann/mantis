using System.Numerics;
using static Forms;
using static System.MathF;

/// <summary>
/// The second hand on a face: the bone under it. Measured points alone make a face as soft as wet clay, so here come the edges where one plane turns into the next,
/// and the hollows between them. Millimetres, and always both sides alike.
/// </summary>
static class Bones
{
    static Who Is => Who.Is;
    /// <summary>A place near the skin, laid on it.</summary>
    static Vector3 On(Clay c, Vector3 p)
    {
        const float E = .0006f; p /= 1000; for (int i = 0; i < 8; i++) { float d = c.At(p); if (Abs(d) < 2e-5f) break; var g = new Vector3(c.At(p + new Vector3(E, 0, 0)) - c.At(p - new Vector3(E, 0, 0)), c.At(p + new Vector3(0, E, 0)) - c.At(p - new Vector3(0, E, 0)), c.At(p + new Vector3(0, 0, E)) - c.At(p - new Vector3(0, 0, E))); if (g.LengthSquared() < 1e-12f) break; p -= Vector3.Normalize(g) * d; } return p;
    }
    /// <summary>Two planes that meet along a line. High is how far the edge stands out, wide how far the planes reach, and crisp from 1, a round back, to 0, a knife. Each point has its own share of the height.</summary>
    static void Edge(Clay c, float high, float wide, float crisp, params Vector4[] line)
    {
        if (Abs(high) < .05f) return; Head.Both(s =>
        {
            var on = line.Select(q => new Vector4(On(c, new(q.X * s, q.Y, q.Z)), q.W)).ToArray(); var p = Tube.Spline(on, 24); var low = p.Select(q => q.AsVector3()).Aggregate(Vector3.Min); var top = p.Select(q => q.AsVector3()).Aggregate(Vector3.Max); float w = wide / 1000, h = high / 1000, o = crisp * .5f, all = Pow(1 - o, 2);
            c.Press(new Free((low + top) / 2, Vector3.Distance(low, top) / 2 + w, q =>
            {
                float best = 1e9f, k = 0; for (int i = 0; i + 1 < p.Length; i++) { var a = p[i].AsVector3(); var ab = p[i + 1].AsVector3() - a; float t = Clamp01(Vector3.Dot(q - a, ab) / Max(ab.LengthSquared(), 1e-12f)), d = Vector3.DistanceSquared(q, a + ab * t); if (d < best) (best, k) = (d, Mix(p[i].W, p[i + 1].W, t)); }
                float r = Sqrt(best) / w; r = Sqrt(r * r + o * o); return r >= 1 ? 0 : h * k * (1 - r) * (1 - r) / all;
            }));
        });
    }
    /// <summary>Flesh laid on or taken away in a soft oval.</summary>
    static void Push(Clay c, Vector3 at, Vector3 round, float high) { if (Abs(high) > .05f) Head.Both(s => { var m = On(c, at with { X = at.X * s }); if (at.X == 0) { if (s < 0) return; } var r = round / 1000; c.Press(new Free(m, Max(r.X, Max(r.Y, r.Z)), q => { float d = ((q - m) / r).LengthSquared(); return d >= 1 ? 0 : high / 1000 * (1 - d) * (1 - d); })); }); }
    static Vector4 K(float x, float y, float z, float w = 1) => new(x, y, z, w);

    /// <summary>What lies under everything else, before nose, eyes and mouth are set in.</summary>
    public static void Under(Clay c)
    {
        float k = Is.Bony, old = Is.Hollow, deep = k * k;
        // Temples and cheeks fall in with the years, and the socket above the lid with them.
        Push(c, new(60, 26, -40), new(24, 34, 36), -2.4f * old); Push(c, new(53, -50, -30), new(26, 32, 36), -3.0f * old);
        Push(c, new(18, 9, 1), new(15, 11, 14), -1.8f * deep); Push(c, new(33, 10, 1), new(20, 6.5f, 14), -1.6f * deep);
        // The edge of the socket: the bone over the eye, down its outer side, and softly below.
        Edge(c, 2.2f * deep, 10, .5f, K(9, 17, 8, .4f), K(17, 18.5f, 8, 1), K(28, 20.5f, 7, 1), K(38, 19, 2, 1.1f), K(46, 13, -7, 1.1f), K(50, 4, -14, .8f), K(50, -6, -17, .2f));
        // Where the brow turns to the side.
        Edge(c, 1.5f * k, 15, .5f, K(46, 14, -7, .5f), K(50, 28, -12), K(52, 44, -16, .9f), K(50, 60, -26, .3f));
        // The cheekbone, from below the eye to the ear.
        Edge(c, 2.4f * k, 13, .45f, K(33, -25, 3, .2f), K(42, -23, -1, .9f), K(52, -20, -14, 1.1f), K(60, -17, -32), K(65, -14, -55, .6f), K(67, -12, -75, 0));
        // The jaw: the corner of the chin, along the edge, round the corner, and up to the ear.
        Edge(c, 2.4f * k, 13, .45f, K(9, -104, 4, .3f), K(18, -103, -3, .9f), K(30, -100, -17, .8f), K(41, -94, -37, .9f), K(49, -84, -58, 1.2f), K(54, -70, -72, 1), K(58, -52, -80, .3f));
        Edge(c, 1.2f * k, 9, .5f, K(10, -90, 7, .2f), K(13, -98, 6, 1), K(11, -105, 2, .4f));
        // The frame of the mouth: what the teeth push forward, and where it ends.
        Push(c, new(0, -92, 7), new(13, 5, 12), -.8f * k);
    }

    /// <summary>How much further back the holes lie in a small nose, so that they look down and never break through its front.</summary>
    static float Out => .5f + .5f * Is.NoseWide;
    public static float Small => (Is.Tip - 1) * 9 + Min(0, Is.Bridge) * .5f;
    public static void Nose(Clay c)
    {
        float w = Is.NoseWide, t = Is.Tip, l = Is.Lift, b = Is.Bridge, u = Head.Short; static Vector4 M(float x, float y, float z, float r) => new Vector4(x, y, z, r) / 1000;
        c.Add(new Tube([M(0, 14, .4f + b * .5f, 5.4f), M(0, 3, -1.6f + b, 5.2f), M(0, -10, 2.6f + b, 5), M(0, -22 + l * .4f, 7.6f + b * .8f, 5), M(0, -32 + u * .5f + l * .8f, 11.4f + b * .3f, 5.4f * t)], 12), .012f);
        // The tip: two small domes side by side, with a plane between them.
        Head.Both(s => c.Add(new Egg(new Vector3(s * 2.7f * t, -37 + u * .7f + l, 15.2f) / 1000, new Vector3(5.0f, 4.9f, 5.4f) * t / 1000), .005f));
        c.Add(new Tube([M(0, -41 + u + l * .5f, 16.4f, 2.7f), M(0, -44.6f + u + l * .2f, 13, 2.5f), M(0, -47.8f + u, 7.6f, 3.2f)], 5), .0040f);
        Head.Both(s =>
        {
            c.Add(new Tube([M(s * w * 5.4f, -35.6f + u + l * .5f, 13.4f, 3.4f), M(s * w * 10.2f, -36.6f + u, 9.6f, 3.6f), M(s * w * 13.0f, -40.4f + u, 6.2f, 3.6f), M(s * w * 12.0f, -44.8f + u, 5.6f, 2.8f), M(s * w * 8.6f, -46.8f + u, 7.2f, 1.9f)], 6), .0055f);
        });
        // The back of the nose is a plane of its own, and so are its sides.
        Edge(c, .9f * Is.Bony, 6, .35f, K(5.2f, 8, 5, .2f), K(4.4f, 0, 4 + b, .8f), K(4.6f, -10, 8 + b, 1), K(5.0f, -20, 12 + b, 1), K(5.2f, -29 + l * .7f, 16, .6f), K(5.2f, -36 + l, 19, .2f));
        Push(c, new(13, -19, 4), new(11, 22, 15), -.9f * Is.Bony);
        Head.Both(s =>
        {
            // The wing sets itself off from tip and cheek.
            c.Press(Head.Line(1.0f, 2.4f, 0, Vector3.UnitY, [Head.Front(c, s * w * 7.6f, -31.5f + u), Head.Front(c, s * w * 12.6f, -33 + u), Head.Front(c, s * w * 16.6f, -38 + u), Head.Front(c, s * w * 16.8f, -44 + u)], .75f, 1.1f));
            c.Press(Head.Line(.6f, 1.5f, 0, Vector3.UnitX, [Head.Front(c, s * w * 6.2f, -33 + u + l * .5f), Head.Front(c, s * w * 7.8f, -37 + u + l * .3f), Head.Front(c, s * w * 7.4f, -41.5f + u)], .5f));
            c.Cut(new Tube([M(s * Out * 6.7f, -50.4f + u, 8.2f + Small, 1.5f), M(s * Out * 6.5f, -47.6f + u, 7.0f + Small, 2.0f), M(s * Out * 5.6f, -44.5f + u, 5.0f + Small, 1.8f)], 3, Vector3.Normalize(new(1, 0, s * .5f)), .78f), .0016f);
        });
    }

    public static void Eyes(Clay c)
    {
        Head.Both(s =>
        {
            var e = Head.Eye with { X = Head.Eye.X * s }; Vector3 At(float x, float y, float r) { x *= s; return (e + new Vector3(x, y, Sqrt(Max(0, r * r - x * x - y * y)))) / 1000; } float h = Is.Hood, o = (Is.Open - 1) * 3.2f, tired = Is.Folds + Is.Tired;
            // The lid lies on the ball as a thin sheet.
            c.Add(new Egg(e / 1000, new((Head.Ball + 1.15f) / 1000)), .0035f);
            // Above the fold hangs a cushion that comes from the bone. It is fullest outside, and its lower edge is what one sees as the lid.
            c.Add(new Tube([new(At(-13, 5.4f + o, 11.4f), .0018f), new(At(-6, 9.4f + o, 11.2f), .0026f), new(At(2, 10.4f + o, 11.0f), .0031f), new(At(9, 8.6f + o, 11.2f), .0032f + .0004f * h), new(new Vector3(s * 45.5f, 4.6f + Is.Slant - 1.2f * h, -11.2f) / 1000, .0031f + .0004f * h), new(new Vector3(s * 50, .5f, -17) / 1000, .0022f)], 16), .0060f);
            float up(float x) => Head.Upper(x) + 2.1f - .7f * h; Vector3 F(float x, float y) => Head.Front(c, e.X + s * x, y);
            c.Press(Head.Line(.95f, .62f, .55f, Vector3.UnitY, [F(-13, up(-13) - .6f), F(-9, up(-9)), F(-3, up(-3) + .3f), F(4, up(4) + .2f), F(9.5f, up(9.5f) - .1f), F(14, up(13) - .5f), F(19, -2.6f + Is.Slant)], .45f, .45f));
            // Below: a narrow roll at the lashes, the bag, and the groove that runs from the corner by the nose over the cheek.
            c.Add(new Tube([new(At(-10, -5.6f, 12.0f), .0011f), new(At(-2, -7.6f, 12.0f), .0016f), new(At(6, -7.2f, 12.0f), .0016f), new(At(12, -4, 12.2f), .0011f)], 14), .0040f);
            c.Press(Head.Line(.25f * tired, 1.1f, .4f, Vector3.UnitY, [F(-11, -7), F(-4, -10.2f), F(4, -10.6f), F(11, -7.8f), F(16, -4)], .4f));
            c.Cut(new Free(At(0, 0, 8), .017f, p =>
            {
                var q = p * 1000 - e; q.X *= s; if (q.Z < 0) return .01f; float x = Math.Clamp(q.X, -13.2f, 13), over = q.X - x; float open = Max(q.Y - Head.Upper(x), Head.Lower(x) - q.Y) * .8f; if (over != 0) open = Max(open, 0) + Abs(over) * .9f;
                return Max(open, Max(Head.Ball - 1.4f, 0) - q.Length() + Max(0, 3.4f + 3.0f * Smooth(-8.5f, -12, q.X) + 3.4f * Smooth(9.5f, 12.6f, q.X) - q.Z) * 4) / 1000;
            }), .0007f);
            c.Add(new Egg(new Vector3(s * 17.9f, -2, -4.6f) / 1000, new Vector3(1.9f, 1.3f, 1.6f) / 1000), .001f);
        });
    }

    public static void Mouth(Clay c)
    {
        float w = Is.MouthWide, e = Is.Corner, a = Is.UpperLip, b = Is.LowerLip, u = (a - 1) * 3.0f, v = (b - 1) * 3.6f; static Vector4 M(float x, float y, float z, float r) => new Vector4(x, y, z, r) / 1000;
        Head.Both(s =>
        {
            // The upper lip leans back towards the seam, with a small beak in the middle. The lower one is two cushions that turn outward.
            c.Add(new Tube([M(0, -63.6f, 11.6f + u, 2.9f * a), M(s * w * 5, -62.8f + u * .4f, 11.2f + u, 3.0f * a), M(s * w * 11, -63.7f, 9.0f + u * .7f, 2.6f * a), M(s * w * 18, -65.4f + e, 4.6f, 2), M(s * w * 24, -66.8f + e, -1, 1.2f)], 14), .0030f);
            c.Add(new Tube([M(0, -70.6f - v * .3f, 9.6f + v, 3.6f * b), M(s * w * 6, -70.6f - v * .3f, 9.4f + v, 3.9f * b), M(s * w * 13, -70.1f, 6.8f + v * .6f, 3.0f * b), M(s * w * 19.5f, -68.6f + e, 2.6f, 1.9f), M(s * w * 24, -67.2f + e, -1, 1.2f)], 14), .0030f);
            // The two ridges under the nose, each from its nostril to a peak of the lip.
            Vector3 F(float x, float y) => Head.Front(c, s * x, y); c.Press(Head.Line(-.55f, 2.0f, 0, Vector3.UnitX, [F(3.6f, -49), F(4.4f, -54), F(5.6f, -60)], .8f, .7f));
        });
        Push(c, new(0, -59.6f, 10), new(9, 5, 11), 1.1f + .6f * Max(0, u)); // the lip rises out of the dip without a ledge
        c.Press(Head.Line(.45f, 2.6f, 0, Vector3.UnitX, [Head.Front(c, 0, -50), Head.Front(c, 0, -55), Head.Front(c, 0, -60.5f + 9 * Max(0, a - 1))], .65f, .5f));
        // A fine raised hem where the red begins.
        foreach (float s in (float[])[1, -1]) c.Press(Head.Line(-.42f * Min(1, a), .7f, 0, Vector3.UnitY, [.. new (float X, float Y)[] { (.6f, -60.7f), (5.0f, -59.2f + u * -.1f), (11, -61.2f), (18, -64.0f + e * .8f) }.Select(q => Head.Front(c, s * w * q.X, q.Y + (a - 1) * 2))], .4f, .4f));
        // The corners lie deep, in a small pit with flesh around it.
        Push(c, new(26.5f * w, -67.2f + e, -1), new(8.5f, 9, 11), -1.1f); Push(c, new(33 * w, -69 + e, -5), new(9, 13, 12), .7f * Is.Bony);
        Push(c, new(0, -80, 8), new(17, 5.5f, 12), Is.Folds < .2f ? -.3f : -1.5f); // below a short chin the teeth lie close
        c.Cut(new Egg(new Vector3(0, -67, -17) / 1000, new Vector3(21, 13, 21) / 1000), .001f);
        c.Cut(new Free(Head.Mm(0, -67, 0), .03f, p => { float x = Abs(p.X) * 1000, y = p.Y * 1000, z = p.Z * 1000; return Max(Abs(y - Head.Seam(x)) * .95f - Gap * (1 - Pow(Min(1, x / (24 * w)), 5)) - .02f * Max(0, 4 - z), Max(x - 23.6f * w, -14 - z)) / 1000; }), .0016f);
    }
    /// <summary>Half of how far the clay lips stand apart, so that the net between them does not grow together. The finished ones are laid on each other, see Closed.</summary>
    public const float Gap = .36f;
    /// <summary>Where a place of the lips lies when the mouth is shut.</summary>
    public static Vector3 Closed(Vector3 p)
    {
        if (Is.Bony <= 0) return default; var m = p * 1000; float x = Abs(m.X), w = Is.MouthWide; if (x > 24 * w || m.Z < -3) return default; float off = m.Y - Head.Seam(x), gap = Gap * (1 - Pow(Min(1, x / (24 * w)), 5)); if (Abs(off) > 3.2f) return default;
        return new Vector3(0, -Math.Sign(off) * (gap + .02f) * Smooth(3.2f, .5f, Abs(off)), 0) / 1000;
    }
}
