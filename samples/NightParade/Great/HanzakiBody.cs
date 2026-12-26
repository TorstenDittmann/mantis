using System.Numerics;
using static System.MathF;
using static MantisProject.Great.Grain;
using B = MantisProject.Great.HanzakiBones;

namespace MantisProject.Great;

/// <summary>
/// The giant salamander, drawn with few lines: a head like a flat stone and wider than the body, with one pale lip from side to side, two small lights far apart, a skirt of loose skin along each flank, the hands of a child, and a tail like a torn sail. Behind its head stand six red gills, which lie hidden as long as it wears the bell. Round its neck hangs what is left of the rope with which it was once bound.
/// Vertex color: x how far to the tip, or on the skin where the eyes throw their dark stripe, y how open to the light, z how pale: the belly, the lips and the edges, w what it is: 1 skin, 2 the inside of the mouth, 3 teeth, 4 eyes, 5 rope, 6 gills. The coordinates are metres, along the body first. Made ahead by Art/great/hanzaki.cs.
/// </summary>
internal static class HanzakiBody
{
    public const int Skin = 1, Mouth = 2, Tooth = 3, Eye = 4, Rope = 5, Gill = 6; private static Vector3 V(float x, float y, float z) => new(x, y, z); private static float D(int i, int k) => At(V(i * 5.17f + .3f, k * 7.7f + .4f, i * .31f + k));

    /// <param name="fine">1 up close, 2 across the hall and 4 far away.</param>
    public static Cast[] Build(float fine)
    {
        var skin = new Flesh(); Trunk(skin, fine); Head(skin, fine); Collar(skin, fine); Turn(skin); for (int k = 0; k < 4; k++) Limb(skin, k, fine); for (int s = -1; s < 2; s += 2) Skirt(skin, s, fine); Sail(skin, fine); Knobs(skin, fine); var rest = new Flesh(); Within(rest, fine); Bound(rest, fine); for (int k = 0; k < 2; k++) Gills(rest, k, fine);
        var shade = new Flesh(); Trunk(shade, 4); Head(shade, 4); for (int k = 0; k < 4; k++) Limb(shade, k, 4); for (int s = -1; s < 2; s += 2) Skirt(shade, s, 4); Sail(shade, 4); return [skin.Part("skin"), rest.Part("rest"), shade.Part("shade").Less(6000)];
    }
    /// <summary>The strokes run along the first coordinate, so the length of the body has to be the first.</summary>
    private static void Turn(Flesh f, int from = 0) { for (int i = from; i < f.Vertices.Count; i++) f.Vertices[i] = f.Vertices[i] with { UV = new(f.Vertices[i].UV.Y, f.Vertices[i].UV.X) }; }
    /// <summary>How much higher than its bones its back stands: a strong hump over the shoulders and a low one over the hips.</summary>
    private static float Hump(float z) => .17f * Hill(z + 1.15f, .75f) + .07f * Hill(z - 1.35f, .5f);
    private static int Few(float n, float fine, int least = 4) => Math.Max(least, (int)(n / fine));
    private static float Pull(float x, float p) => Sign(x) * Pow(Abs(x), p);
    private static Hold OnSpine(float z) { float at = Math.Clamp((z - B.First) / B.Each, 0, B.Pieces - 1.001f); int i = (int)at; float f = Smooth(0, 1, at - i); return new(i, 1 - f, i + 1, f); }

    private static void Trunk(Flesh f, float fine)
    {
        const float from = -2.80f, whole = 7.54f;
        Vector3 On(float u, float v)
        {
            float z = from + whole * v, a = u * Tau - PI; var r = B.Row(z); var (sin, cos) = SinCos(a); float low = Smooth(.1f, -.5f, cos), tail = Smooth(1.6f, 2.8f, z), x = r.Z * Pull(sin, .88f), y = r.Y + r.W * (cos > 0 ? Pull(cos, .95f) : Pull(cos, .75f) * .98f); var n = Vector3.Normalize(V(sin / Max(r.Z, .02f), cos / Max(r.W, .02f), 0));
            // Few and deep folds round the body, two heavy rolls at the neck, and a furrow down the back.
            float out_ = Hump(z) * Max(0, cos) * Max(0, cos) - .125f * Fold(z, a) * (1 - .6f * low) * (1 - .75f * tail) + .055f * Smooth(-2.0f, -2.5f, z) * Sin(z * 13) * (1 - low);
            out_ -= .05f * Hill(a, .13f) * Smooth(1.2f, .4f, z) * Smooth(-2.8f, -2.0f, z); out_ *= Min(1, r.Z / .14f); var p = V(x, y, z) + n * out_ * (1 - .65f * low); float inside = Smooth(-2.28f, -2.62f, z); if (inside <= 0) return p;
            // In front it lies between the outer and the inner skin of the head, so that no gap opens when the head turns.
            float t = (-2.30f - z) / 2.7f; var h = Wide(t); return Vector3.Lerp(p, V(h.Y * .992f * Pull(sin, .80f), Edge(t) + (cos > 0 ? .335f : -.27f) * Pow(Abs(cos), .5f), z), inside);
        }
        static float Fold(float z, float a) => Pow(1 - Abs(Sin((z + .10f * Sin(Abs(a) * 2.4f)) * PI / .64f)), 2.4f) * Smooth(.12f, .55f, Abs(a) / PI + .05f) * Smooth(2.4f, 1.4f, z);
        Vector4 Paint(float u, float v) { float z = from + whole * v, a = u * Tau - PI, cos = Cos(a); return new(0, (1 - .85f * Smooth(-2.50f, -2.72f, z)) * (1 - .62f * Fold(z, a)) * (.45f + .55f * Smooth(-1, .2f, cos)), Smooth(-.10f, -.55f, cos), Skin); }
        f.Sheet(Few(56, fine, 16), Few(130, fine, 30), true, On, (u, v) => { float z = from + whole * v, head = Smooth(-2.25f, -2.55f, z); if (head <= 0) return OnSpine(z); float jaw = Smooth(.12f, -.12f, Cos(u * Tau - PI)); return new(B.Skull, head * (1 - jaw), B.Jaw, head * jaw, 0, 1 - head); }, Paint, new(5.4f, whole), false);
    }

    // ---------------------------------------------------------------- the head

    private static readonly Vector4[] Flat = [new(-2.30f, .84f, .38f, .31f), new(-2.75f, 1.09f, .42f, .37f), new(-3.25f, 1.29f, .37f, .37f), new(-3.75f, 1.30f, .29f, .31f), new(-4.12f, 1.14f, .23f, .23f), new(-4.40f, .78f, .16f, .15f), new(-4.56f, .012f, .10f, .09f)];
    /// <summary>For a place along the head from 0 at the nape to 1 at the snout: where it is, half its width, how high the skull is over the mouth and how deep the jaw below it.</summary>
    private static Vector4 Wide(float t) { t = Math.Clamp(t, 0, 1) * (Flat.Length - 1); int i = Math.Min(Flat.Length - 2, (int)t); float f = t - i; Vector4 a = Flat[Math.Max(0, i - 1)], b = Flat[i], c = Flat[i + 1], d = Flat[Math.Min(Flat.Length - 1, i + 2)]; var r = .5f * (2 * b + (c - a) * f + (2 * a - 5 * b + 4 * c - d) * (f * f) + (3 * b - a - 3 * c + d) * (f * f * f)); r.Y = Max(r.Y, .008f); r.Z = Max(r.Z, .04f); r.W = Max(r.W, .04f); return r; }
    /// <summary>How high the edge of the mouth is: low in front, and far behind the eyes it turns up.</summary>
    private static float Edge(float t) => B.Lip + .17f * Smooth(.46f, .08f, t) - .045f * Smooth(.55f, .95f, t);
    private const float EyeX = .93f, EyeZ = -3.98f;
    private static Vector3 Top(float u, float v)
    {
        if (v > .999f) return V(0, B.Lip - .06f, Flat[^1].X + .02f);
        var w = Wide(v); float a = u * Tau - PI; var (sin, cos) = SinCos(a); float x = w.Y * Pull(sin, .80f); if (cos <= 0) return V(x * .985f, Edge(v) + .010f + Min(.115f, .72f * w.Z) * Pow(-cos, .8f) * Min(1, w.Y / .5f), w.X + .02f * (cos < 0 ? 1 : 0) * Smooth(.9f, 1, v));
        float y = Edge(v) + w.Z * Pow(cos, .90f) - .045f * Hill(cos, .12f) * Smooth(.1f, .3f, v), z = w.X; var n = Vector3.Normalize(V(sin * .7f, cos, -.35f * Smooth(.6f, 1, v)));
        // Two hills for the eyes with a wide hollow between them, a lip as thick as an arm, and two folds behind the jaw.
        float out_ = .13f * Hill(Abs(x) - EyeX, .15f) * Hill(z - EyeZ, .19f) + .055f * Hill(cos - .10f, .11f) * Smooth(.05f, .3f, v) - .06f * Hill(x, .32f) * Hill(z + 3.5f, .55f) + .035f * Sin(z * 17) * Smooth(.34f, .05f, v) - .035f * Hill(Abs(x) - .17f, .05f) * Hill(z + 4.36f, .05f); return V(x, y, z) + n * out_ * Smooth(.0f, .35f, w.Y);
    }
    private static Vector3 Under(float u, float v)
    {
        if (v > .999f) return V(0, B.Lip - .06f, Flat[^1].X + .02f);
        var w = Wide(v); float a = u * Tau - PI; var (sin, cos) = SinCos(a); float x = (w.Y * (1 - .035f * Smooth(.1f, .4f, v))) * Pull(sin, .80f); if (cos >= 0) { float tongue = .15f * Smooth(.80f, .48f, v) * Smooth(1.0f, .2f, Abs(x) / Max(.05f, w.Y * .72f)); return V(x * .985f, Edge(v) - .018f - Min(.17f, .70f * w.W) * Pow(cos, .7f) * Min(1, w.Y / .5f) + tongue * cos, w.X + .05f * v); }
        float y = Edge(v) - .012f + .02f * Hill(cos, .12f) * Smooth(.1f, .3f, v) - w.W * Pow(-cos, .85f), z = w.X + .05f * v; var n = Vector3.Normalize(V(sin * .7f, cos, -.3f * Smooth(.6f, 1, v))) * Smooth(0, .35f, w.Y); float out_ = .05f * Sin(z * 11 + 3 * Abs(x)) * Smooth(.1f, .6f, -cos) * Smooth(.85f, .3f, v) + .045f * Hill(cos + .14f, .13f) * Smooth(.05f, .3f, v); return V(x, y, z) + n * out_;
    }
    private static void Head(Flesh f, float fine)
    {
        int c = Few(72, fine, 18), r = Few(44, fine, 12); Hold Skull(float z) { float k = Smooth(-2.30f, -2.70f, z); return new(B.Skull, .35f + .65f * k, 0, .65f * (1 - k)); }
        f.Sheet(c, r, true, Top, (_, v) => Skull(Wide(v).X), (u, v) => { float a = u * Tau - PI, cos = Cos(a); bool in_ = cos < -.06f; var p = Top(u, v); float stripe = Hill(Abs(p.X) - EyeX - .22f * (p.Z - EyeZ), .13f) * Smooth(-4.45f, -4.2f, p.Z) * Smooth(-2.6f, -3.5f, p.Z); return new(in_ ? .1f : stripe, in_ ? .12f + .5f * v * v : 1 - .5f * Hill(p.X, .3f) * Hill(p.Z + 3.4f, .5f) * .5f, in_ ? 1 : Smooth(.30f, .17f, cos) * Smooth(.02f, .2f, v), in_ && v < .99f ? Mouth : Skin); }, new(4.2f, 2.3f), true);
        f.Sheet(c, r, true, Under, (_, v) => { float k = Smooth(-2.35f, -2.75f, Wide(v).X); return new(B.Jaw, .25f + .75f * k, 0, .75f * (1 - k)); }, (u, v) => { float a = u * Tau - PI, cos = Cos(a); bool in_ = cos > .06f; return new(in_ ? .1f + .85f * Smooth(.80f, .62f, v) * Smooth(1.0f, .7f, Abs(Pull(Sin(a), .80f)) / .72f) : 0, in_ ? .16f + .55f * v * v : .85f, 1, in_ ? Mouth : Skin); }, new(4.2f, 2.3f), true);
        // The corner of the mouth: skin that stretches when it opens.
        for (int s = 0; s < 2; s++) { float side = s == 0 ? -1 : 1; int bone = s; f.Sheet(Few(12, fine, 3), Few(14, fine, 3), false, (u, v) => { float t = .02f + .26f * v, x = Wide(t).Y * (.99f - .05f * Sin(u * PI)) * side; return V(x, Edge(t) + .05f - .11f * u, Wide(t).X); }, (u, _) => new(B.Skull, 1 - u, B.Jaw, u), (u, v) => new(0, .5f, .9f, v > .8f ? Mouth : Skin), new(.2f, .5f), s == 0); }
    }

    /// <summary>For hundreds of years its head has been in the bell, and its skin has grown into it: folds that fill the mouth of the bell from the rim to the jaws. Without the bell they are not there, see <see cref="HanzakiMotion"/>.</summary>
    private static void Collar(Flesh f, float fine)
    {
        var c = V(0, B.Nape.Y + .02f, B.Nape.Z - 1.52f); var in_ = V(0, .3624f, .9320f); var over = V(0, .9320f, -.3624f);
        Vector3 On(float u, float v)
        {
            var (sn, cs) = SinCos(u * Tau); var from = new Vector2(cs, sn) * 1.158f; var to = new Vector2(cs * .85f, sn * .19f - .115f); float gap = Vector2.Distance(from, to), t = Pow(v, .85f), own = At(V(cs * 2.1f, sn * 2.1f, 4)); var p = Vector2.Lerp(from, to, t);
            float roll = .5f - .5f * Cos((v * (1.4f + 1.9f * gap) + .12f * own) * Tau), deep = .20f * Pow(1 - v, 5) + .24f * v * v - .085f * roll * Smooth(0, .1f, v) * Smooth(1, .75f, v) - .05f * Hill(v - .10f, .08f);
            return c + in_ * (deep + .03f) + V(p.X, 0, 0) + over * p.Y;
        }
        f.Sheet(Few(96, fine, 32), Few(26, fine, 10), true, On, (_, _) => new(B.Collar, 1), (u, v) => { var (sn, cs) = SinCos(u * Tau); float gap = Vector2.Distance(new Vector2(cs, sn) * 1.158f, new(cs * .85f, sn * .19f - .115f)), roll = .5f - .5f * Cos((v * (1.4f + 1.9f * gap) + .12f * At(V(cs * 2.1f, sn * 2.1f, 4))) * Tau); return new(0, (.18f + .82f * roll) * Smooth(1.02f, .8f, v), .25f + .35f * Smooth(.3f, -.6f, sn) + .5f * Hill(v - .06f, .05f), Skin); }, new(7.3f, .9f), false);
    }

    /// <summary>The back of the mouth: a bag that hangs between skull and jaw and goes back into the dark.</summary>
    private static void Gullet(Flesh f, float fine) => f.Sheet(Few(26, fine, 6), Few(20, fine, 5), false, (u, v) => { float q = u * 2 - 1, deep = (1 - q * q) * Sin(v * PI), t = .05f + .22f * Abs(q) * Abs(q); var w = Wide(t); return V(q * w.Y * .97f, Edge(t) + .12f - .30f * v - .16f * deep, w.X + .30f * Sqrt(Max(0, deep))); }, (_, v) => new(B.Skull, 1 - Smooth(0, 1, v), B.Jaw, Smooth(0, 1, v)), (u, v) => new(.1f, .18f * (1 - (1 - Pow(u * 2 - 1, 2)) * Sin(v * PI)), 1, Mouth), new(1.6f, .8f), false);

    /// <summary>What is in the mouth, and the eyes.</summary>
    private static void Within(Flesh f, float fine)
    {
        Gullet(f, fine); int many = fine < 1.5f ? 34 : 24; for (int row = 0; row < 2; row++) for (int i = 0; i < many; i++)
        {
            // Two rows of thin needles that lean inwards, long ones between short ones.
            float q = (i + .5f + .3f * (D(i, row) - .5f)) / many * 2 - 1, t = 1 - Pow(Abs(q), 1.5f) * .74f - .015f; var w = Wide(t); float x = Sign(q) * w.Y * (row == 0 ? .935f : .90f), z = w.X + .05f * (1 - q * q), l = (.055f + .075f * D(i, 5 + row)) * (row == 0 ? 1 : .8f), y = Edge(t) + (row == 0 ? .02f : -.035f), way = row == 0 ? -1 : 1; int bone = row == 0 ? B.Skull : B.Jaw;
            f.Sheet(4, 2, true, (u, v) => { var (sn, cs) = SinCos(u * Tau); float r = .019f * (1.02f - v); return V(x + cs * r - Sign(q) * .05f * v * v, y + way * l * v, z + sn * r + .035f * v * v); }, (_, _) => new(bone, 1), (_, v) => new(v, .9f, 0, Tooth), new(.05f, .05f), row == 0);
        }
        for (int s = 0; s < 2; s++)
        {
            // A small light on each hill, half under a heavy lid.
            float side = s == 0 ? -1 : 1, best = 9; Vector3 at = default; for (float u = .5f; u < .75f; u += .005f) for (float v = .5f; v < .9f; v += .01f) { var p = Top(u, v); float d = Abs(p.X - EyeX) + Abs(p.Z - EyeZ); if (d < best) (best, at) = (d, p); }
            at.X *= side; var out_ = Vector3.Normalize(V(side * .55f, .55f, -.65f)); at += out_ * .02f + V(0, -.02f, 0); var right = Vector3.Normalize(Vector3.Cross(Vector3.UnitY, out_)); var over = Vector3.Cross(out_, right); int c = Few(16, fine, 8), r = Few(10, fine, 5);
            f.Sheet(c, r, true, (u, v) => { var (sn, cs) = SinCos(u * Tau); var (dn, up) = SinCos(v * PI * .6f); return at + (right * cs * dn + over * sn * dn + out_ * up) * .070f; }, (_, _) => new(B.Skull, 1), (_, v) => new(v, 1, 0, Eye), new(.1f, .1f), false);
        }
    }

    /// <summary>Loose skin along the flank: a skirt that hangs out in large waves, pale at its edge.</summary>
    private static void Skirt(Flesh f, float side, float fine)
    {
        const float from = -1.28f, whole = 2.62f; int first = f.Vertices.Count;
        (Vector3 P, float T) On(float u, float v)
        {
            float z = from + whole * v, a = u * Tau, t = .5f - .5f * Cos(a), wave = z * PI / .56f + side * .5f, ends = Smooth(0, .12f, v) * Smooth(1, .84f, v), wide = (.30f + .22f * Abs(Sin(wave)) + .06f * Sin(z * 5.1f + side)) * ends; var r = B.Row(z); var root = V(side * r.Z * .97f, r.Y - .05f, z);
            float x = wide * t, y = -.20f * t * t * ends + .11f * Sin(wave * 2) * t * ends + (1 - .75f * t) * .075f * Sin(a); return (root + V(side * (x - .04f), y, .10f * t), t);
        }
        f.Sheet(Few(10, fine, 6), Few(72, fine, 22), true, (u, v) => On(u, v).P, (_, v) => OnSpine(from + whole * v), (u, v) => { float t = On(u, v).T, under = Smooth(.45f, .75f, u); return new(0, .5f + .5f * t - .25f * under, Max(Smooth(.72f, .95f, t), .85f * under), Skin); }, new(.9f, whole), side < 0); Turn(f, first);
    }

    /// <summary>The tail: a sail of skin that begins low on the back and ends torn.</summary>
    private static void Sail(Flesh f, float fine)
    {
        const float from = .35f, whole = 4.75f; int first = f.Vertices.Count;
        static float High(float z) { float lobe = Abs(Sin(z * PI / .74f)); return (.10f * Smooth(.35f, 1.2f, z) + .50f * Smooth(1.3f, 3.2f, z)) * (1 - .55f * Smooth(4.1f, 5.1f, z)) * (.72f + .28f * Pow(lobe, .6f)); }
        (Vector3 P, float T) On(float u, float v) { float z = from + whole * v, a = u * Tau, t = .5f - .5f * Cos(a); var r = B.Row(Min(z, 4.66f)); float foot = r.Y + r.W * .86f; return (V((1 - .88f * t) * .085f * Sin(a) + .05f * Sin(z * 5) * t, foot + (r.W * .10f + High(z)) * t, Min(z, 4.66f + .3f * v) + .26f * t * Smooth(1, 3, z)), t); }
        f.Sheet(Few(10, fine, 6), Few(80, fine, 24), true, (u, v) => On(u, v).P, (_, v) => OnSpine(from + whole * v), (u, v) => { float t = On(u, v).T; return new(0, .55f + .45f * t, .9f * Smooth(.70f, .95f, t) * Smooth(1, 2.4f, from + whole * v), Skin); }, new(.8f, whole), true); Turn(f, first);
    }

    /// <summary>A few large warts in rows: behind the eyes, over the lip and along the back.</summary>
    private static void Knobs(Flesh f, float fine)
    {
        if (fine > 3) return; void Knob(Vector3 at, Vector3 n, float r, Hold hold)
        {
            var x = Vector3.Normalize(Vector3.Cross(n, V(.1f, .2f, 1))); var y = Vector3.Cross(n, x); f.Sheet(fine < 1.5f ? 7 : 5, 2, true, (u, v) => { var (sn, cs) = SinCos(u * Tau); float w = Cos(v * PI * .5f); return at + (x * cs + y * sn) * r * w * (1.12f - .12f * v) + n * (r * .55f * Sin(v * PI * .5f) - r * .10f); }, (_, _) => hold, (_, v) => new(0, .55f + .45f * v, 0, Skin), new(r * 5, r), true); for (int i = f.Vertices.Count - 1, m = i - 3 * ((fine < 1.5f ? 7 : 5) + 1); i > m; i--) f.Vertices[i] = f.Vertices[i] with { UV = new(at.Z * .9f + 5, at.X * 1.3f + 4) };
        }
        for (int s = -1; s < 2; s += 2)
        {
            for (int i = 0; i < 12; i++)
            {
                bool lip = i < 5; float v = lip ? .28f + .13f * i + .08f * D(i, 2) : .14f + .5f * D(i, 6), u = lip ? .665f + .03f * D(i, 3) : .54f + .10f * D(i, 3); var p = Top(u, v); var n = Vector3.Normalize(Vector3.Cross(Top(u, v + .01f) - p, Top(u + .01f, v) - p)); if (n.Y < 0) n = -n; p.X *= s; n.X *= s; Knob(p, n, .030f + .055f * D(i, 7) * D(i, 9), new(B.Skull, 1));
            }
            for (int i = 0; i < 16; i++) { float z = -1.95f + .25f * i + .3f * D(i, 1), a = .35f + .85f * D(i, 4); var r = B.Row(z); var (sin, cos) = SinCos(a); var p = V(r.Z * Pull(sin, .88f), r.Y + r.W * Pull(cos, .95f), z); var n = Vector3.Normalize(V(sin / r.Z, cos / r.W, 0)); p += n * Hump(z) * cos * cos; p.X *= s; n.X *= s; Knob(p, n, (.035f + .075f * D(i, 8) * D(i, 5)) * Smooth(3.2f, 1.6f, z) + .02f, OnSpine(z)); }
        }
    }

    /// <summary>Three gills behind each cheek, like branches of red weed. Each has a bone of its own side, so that they fan out and lie back.</summary>
    private static void Gills(Flesh f, int k, float fine)
    {
        float side = k == 0 ? -1 : 1; int bone = B.Gill + k; var root = B.Bind[bone].At; var hold = new Hold(bone, 1);
        for (int i = 0; i < 3; i++)
        {
            float l = i == 1 ? 1.22f : i == 0 ? 1.05f : .92f; var way = Vector3.Normalize(i == 0 ? V(side * .55f, .95f, .35f) : i == 1 ? V(side * .95f, .52f, .45f) : V(side * 1f, .08f, .42f)); var from = root + V(side * (-.10f + .06f * i), .10f - .13f * i, .04f * i);
            Vector3 On(float t) => from + way * (l * t) + V(0, .10f * Sin(t * PI) - .20f * t * t, .30f * t * t); var out_ = Vector3.Normalize(Vector3.Cross(way, V(0, .3f, 1)) * side); int first = f.Vertices.Count;
            f.Sheet(Few(8, fine, 4), Few(12, fine, 4), true, (u, v) => { var p = On(v); var go = Vector3.Normalize(On(v + .02f) - On(v - .02f)); var x = Vector3.Normalize(Vector3.Cross(go, out_)); var y = Vector3.Cross(x, go); var (sn, cs) = SinCos(u * Tau); return p + (x * cs + y * sn) * .088f * Pow(1.001f - v, .7f); }, (_, _) => hold, (_, v) => new(.55f * v, .55f + .45f * v, 1, Gill), new(.4f, l), false); Turn(f, first);
            int many = fine < 1.5f ? 11 : fine < 3 ? 8 : 5; for (int j = 0; j < many; j++) for (int e = -1; e < 2; e += 2)
            {
                float t = .16f + .82f * (j + (e > 0 ? .4f : 0)) / many, dice = D(j + i * 13, e + 5 + k); var go = Vector3.Normalize(On(t + .02f) - On(t - .02f)); var across = Vector3.Normalize(Vector3.Cross(go, out_)) * e; float long_ = (.20f + .22f * Sin(Min(1, t * 1.25f) * PI * .8f)) * (.85f + .3f * dice);
                ApeCoat.Leaf(f, fine < 1.5f ? 4 : 2, On(t), out_, Vector3.Normalize(across * .85f + go * .75f), .15f, .25f, .2f, long_, .085f * fine switch { < 1.5f => 1, < 3 => 1.3f, _ => 1.9f }, dice, (more, _, at) => new(.25f + .75f * at, .75f + more, 0, Gill), hold, hold);
            }
        }
    }

    /// <summary>A short leg, soft as a sack, and a hand with four fingers, or a foot with five toes.</summary>
    private static void Limb(Flesh f, int k, float fine)
    {
        var (a, b, c) = B.Limb(k); int bone = B.Leg + k * 3; float side = k % 2 == 0 ? -1 : 1, big = k < 2 ? 1 : 1.08f; int first = f.Vertices.Count; var root = a - V(side * .30f, .02f, 0); float one = Vector3.Distance(root, b), two = Vector3.Distance(b, c), whole = one + two;
        Vector3 Axis(float v) { float d = v * whole; var p = d < one ? Vector3.Lerp(root, b, d / one) : Vector3.Lerp(b, c, (d - one) / two); float near = Hill(d - one, .16f); return p + (Vector3.Lerp(root, c, v) - p) * .30f * near; }
        f.Sheet(Few(18, fine, 8), Few(18, fine, 7), true, (u, v) => { var p = Axis(v); var way = Vector3.Normalize(Axis(Min(1, v + .03f)) - Axis(Max(0, v - .03f))); var x = Vector3.Normalize(Vector3.Cross(way, Vector3.UnitZ)); var y = Vector3.Cross(x, way); var (sn, cs) = SinCos(u * Tau); float r = float.Lerp(.29f, .155f, Smooth(0, .75f, v)) * big + .020f * Hill(v - .93f, .08f) + .028f * Sin(v * 17 + k); return p + (x * cs + y * sn * 1.10f) * r; },
            (_, v) => { float d = v * whole, q = Smooth(one - .16f, one + .16f, d), body = Smooth(.34f, .06f, d), foot = Smooth(whole - .14f, whole - .02f, d); if (body > .01f) { int i = (int)Math.Round((a.Z - B.First) / B.Each); return new(i, body, bone, 1 - body); } return foot > 0 ? new(bone + 1, 1 - foot, bone + 2, foot) : new(bone, 1 - q, bone + 1, q); }, (u, v) => new(0, .55f + .45f * v, Smooth(.1f, -.5f, Sin(u * Tau)), Skin), new(1.1f, whole), side > 0); Turn(f, first);
        // The palm, and fingers as thick as a child's arm, with pale ends.
        var palm = c + V(side * .03f, -.005f, -.05f); f.Sheet(Few(14, fine, 7), Few(8, fine, 4), true, (u, v) => { var (sn, cs) = SinCos(u * Tau); var (up, r) = SinCos((v - .5f) * PI); float x = cs * r * .215f * big, z = sn * r * .23f * big, y = up * .085f; return palm + V(x, Max(y, -.060f) + .006f * Sin(x * 40), z); }, (_, _) => new(bone + 2, 1), (_, v) => new(0, .5f + .5f * v, .6f * Smooth(.4f, .1f, v), Skin), new(.8f, .4f), true);
        int many = k < 2 ? 4 : 5; for (int i = 0; i < many; i++)
        {
            float turn = (float.Lerp(-.85f, 1.05f, i / (many - 1f)) + .1f * (D(i, k) - .5f)) * side, l = .40f + .09f * D(i, k + 4) - .05f * Abs(i - 1.5f) * .5f; var way = V(Sin(turn), 0, -Cos(turn)); var from = palm + way * .12f; float r0 = .080f; f.Sheet(Few(8, fine, 5), Few(9, fine, 4), true, (u, v) => { var (sn, cs) = SinCos(u * Tau); float t = Min(v / .9f, 1), end = v > .9f ? Sqrt(Max(0, 1 - Pow((v - .9f) / .1f, 2))) : 1, r = float.Lerp(r0, .040f, t) * (1 + .10f * Hill(t - .55f, .15f)) * end; var x = Vector3.Cross(way, Vector3.UnitY); return from + way * (l * v) + V(0, .012f * Sin(t * PI) - .012f * t, 0) + (x * cs + V(0, sn * .80f, 0)) * r; }, (_, _) => new(bone + 2, 1), (_, v) => new(.2f, .85f, (.75f * Smooth(.55f, .98f, v)), Skin), new(.36f, l), false);
        }
    }

    /// <summary>What is left of a rope as thick as an arm, laid round it when it was smaller. The skin has grown over it on both sides.</summary>
    private static void Bound(Flesh f, float fine)
    {
        const float z = -1.42f; int first = f.Vertices.Count; var r = B.Row(z); int turns = 11; float thick = .062f; for (int k = 0; k < 3; k++) { int n = k; Vector3 On(float t) { float a = t * Tau; var (sn, cs) = SinCos(a); var mid = V(Pull(sn, .88f) * (r.Z + .035f), r.Y + (cs > 0 ? Pull(cs, .95f) : Pull(cs, .75f) * .98f) * (r.W + .03f + Hump(z) * Max(0, cs)), z + .05f * Sin(a * 2 + 1)); var out_ = Vector3.Normalize(V(sn, cs, 0)); var (s2, c2) = SinCos(t * turns * Tau + n * Tau / 3); return mid + out_ * (c2 * thick) + V(0, 0, s2 * thick); }
            f.Sheet(Few(7, fine, 4), Few(150, fine, 50), true, (u, v) => { var p = On(v); var way = Vector3.Normalize(On(v + .0012f) - On(v - .0012f)); var x = Vector3.Normalize(Vector3.Cross(way, Vector3.UnitZ + V(.01f, .02f, 0))); var y = Vector3.Cross(x, way); var (sn, cs) = SinCos(u * Tau); return p + (x * cs + y * sn) * thick * 1.03f; }, (_, _) => OnSpine(z), (u, v) => new(.4f, .55f + .45f * (.5f + .5f * Cos(v * turns * Tau + n * Tau / 3)), 0, Rope), new(.4f, 6.2f), false); } Turn(f, first);
        // Its knot, and two ends that nobody cut clean.
        var knot = V(.34f, r.Y + r.W + Hump(z) + .02f, z + .05f); f.Sheet(Few(10, fine, 5), Few(7, fine, 4), true, (u, v) => { var (sn, cs) = SinCos(u * Tau); var (up, w) = SinCos((v - .5f) * PI); return knot + V(cs * w * .19f, up * .15f, sn * w * .16f) * (1 + .10f * Sin(u * Tau * 3 + v * 5)); }, (_, _) => OnSpine(z), (_, v) => new(.4f, .5f + .5f * v, 0, Rope), new(.8f, .4f), true);
        for (int i = 0; i < 9; i++) ApeCoat.Leaf(f, fine < 2.5f ? 4 : 2, knot, V(.35f, .94f, 0), Vector3.Normalize(V(i < 5 ? .75f : .25f, .12f, (i < 5 ? .75f : -1f) + .22f * (D(i, 1) - .5f) * 2)), .10f, 1.5f, .3f * (D(i, 2) - .5f), .50f + .30f * D(i, 3), .085f, D(i, 4), (more, _, t) => new(.4f, .85f + more, 0, Rope), OnSpine(z), OnSpine(z));
    }
}
