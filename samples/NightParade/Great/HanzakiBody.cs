using System.Numerics;
using static System.MathF;
using static MantisProject.Great.Grain;
using B = MantisProject.Great.HanzakiBones;

namespace MantisProject.Great;

/// <summary>
/// The giant salamander: skin that is much too large for it and lies in folds, a head like a flat stone with a mouth from one side to the other, eyes like seeds, four hands of a child, and a tail like an oar. Round its neck hangs what is left of the rope with which it was once bound.
/// Vertex color: x how rough with warts a place is, or how far to the tip, y how open to the light, z how pale: the belly and the ends, w what it is: 1 skin, 2 the inside of the mouth, 3 teeth, 4 eyes, 5 rope. Made ahead by Art/great/hanzaki.cs.
/// </summary>
internal static class HanzakiBody
{
    public const int Skin = 1, Mouth = 2, Tooth = 3, Eye = 4, Rope = 5; private static Vector3 V(float x, float y, float z) => new(x, y, z); private static float D(int i, int k) => At(V(i * 5.17f + .3f, k * 7.7f + .4f, i * .31f + k));

    /// <param name="fine">1 up close, 2 across the hall and 4 far away.</param>
    public static Cast[] Build(float fine)
    {
        var skin = new Flesh(); Trunk(skin, fine); Head(skin, fine); for (int k = 0; k < 4; k++) Limb(skin, k, fine); Collar(skin, fine); var rest = new Flesh(); Within(rest, fine); Bound(rest, fine);
        var shade = new Flesh(); Trunk(shade, 4); Head(shade, 4); for (int k = 0; k < 4; k++) Limb(shade, k, 4); return [skin.Part("skin"), rest.Part("rest"), shade.Part("shade").Less(9000)];
    }
    private static int Few(float n, float fine, int least = 4) => Math.Max(least, (int)(n / fine));
    private static float Pull(float x, float p) => Sign(x) * Pow(Abs(x), p);
    private static Hold OnSpine(float z) { float at = Math.Clamp((z - B.First) / B.Each, 0, B.Pieces - 1.001f); int i = (int)at; float f = Smooth(0, 1, at - i); return new(i, 1 - f, i + 1, f); }

    private static void Trunk(Flesh f, float fine)
    {
        const float from = -2.95f, whole = 7.69f;
        Vector3 On(float u, float v)
        {
            // More rows lie where the folds are.
            float z = from + whole * v, a = u * Tau - PI; var r = B.Row(z); var (sin, cos) = SinCos(a); float side = Abs(sin), low = Smooth(.1f, -.5f, cos), tail = Smooth(1.6f, 2.8f, z), x = r.Z * Pull(sin, .88f), y = r.Y + r.W * (cos > 0 ? Pull(cos, .95f) : Pull(cos, .75f) * .98f); var n = Vector3.Normalize(V(sin / Max(r.Z, .02f), cos / Max(r.W, .02f), 0));
            float s = sin < 0 ? 1 : 2, wave = At(V(z * 1.7f, s * 5, 2)), out_ = 0;
            // The long fold down each flank, wavy as the edge of a cloth, and a second one over it.
            float along = Smooth(-2.9f, -2.2f, z) * Smooth(1.9f, 1.0f, z), angle = Abs(a); out_ += along * .27f * (.55f + .45f * Sin(z * 8.5f + 4 * wave + s)) * Hill(angle - 1.86f - .10f * Sin(z * 4 + s), .20f) + along * .12f * (.6f + .4f * Sin(z * 11 + 7 * wave)) * Hill(angle - 1.32f - .12f * Sin(z * 3.1f + s * 2), .15f);
            // Folds round the body: deep ones between the ribs, and many small ones where the skin is loose.
            float ribs = Abs(Sin((z + .06f * Sin(angle * 3)) * PI / .43f)); out_ -= .050f * Pow(1 - ribs, 3) * Smooth(.25f, .7f, angle / PI + .1f) * Smooth(1.9f, 1.2f, z) * (1 - low * .5f); out_ += .021f * Sin(z * 27 + 6 * At(V(z * 2.1f, a * 1.3f, s)) + 2 * a) * (.35f + .65f * side) * (1 - .6f * tail) + .013f * (Cloud(V(x * 5, y * 5, z * 5), 2) - .5f) * 2;
            float neck = Smooth(-2.1f, -2.7f, z); out_ += neck * .045f * Sin(z * 21 + 3 * wave) * (1 - .4f * cos); // A furrow down the back.
            out_ -= .035f * Hill(a, .10f) * Smooth(2.4f, 1.4f, z) * Smooth(-2.8f, -2.0f, z); out_ *= Min(1, r.Z / .14f) * (1 - .5f * tail); return V(x, y, z) + n * out_ * (1 - .65f * low);
        }
        Vector4 Paint(float u, float v) { float z = from + whole * v, a = u * Tau - PI, cos = Cos(a), ribs = Abs(Sin((z + .06f * Sin(Abs(a) * 3)) * PI / .43f)); return new(.35f + .4f * Smooth(-1.6f, -2.6f, z), (.55f + .45f * Smooth(0, .5f, ribs)) * (.55f + .45f * Smooth(-1, .3f, cos)) * Smooth(0, .035f, v), Smooth(-.35f, -.85f, cos) * .9f + .25f * Smooth(4.0f, 4.7f, z), Skin); }
        f.Sheet(Few(150, fine, 18), Few(290, fine, 34), true, On, (_, v) => { float z = from + whole * v; float head = Smooth(-2.35f, -2.85f, z) * .8f; if (head <= 0) return OnSpine(z); return new(B.Skull, head, 0, 1 - head); }, Paint, new(5.4f, whole), false);
    }

    // ---------------------------------------------------------------- the head

    private static readonly Vector4[] Flat = [new(-2.30f, .84f, .36f, .31f), new(-2.75f, 1.05f, .38f, .35f), new(-3.25f, 1.17f, .33f, .33f), new(-3.75f, 1.14f, .27f, .27f), new(-4.12f, .99f, .215f, .20f), new(-4.38f, .68f, .15f, .13f), new(-4.52f, .012f, .05f, .04f)];
    /// <summary>For a place along the head from 0 at the nape to 1 at the snout: where it is, half its width, how high the skull is over the mouth and how deep the jaw below it.</summary>
    private static Vector4 Wide(float t) { t = Math.Clamp(t, 0, 1) * (Flat.Length - 1); int i = Math.Min(Flat.Length - 2, (int)t); float f = t - i; Vector4 a = Flat[Math.Max(0, i - 1)], b = Flat[i], c = Flat[i + 1], d = Flat[Math.Min(Flat.Length - 1, i + 2)]; var r = .5f * (2 * b + (c - a) * f + (2 * a - 5 * b + 4 * c - d) * (f * f) + (3 * b - a - 3 * c + d) * (f * f * f)); r.Y = Max(r.Y, .008f); r.Z = Max(r.Z, .04f); r.W = Max(r.W, .04f); return r; }
    /// <summary>How high the edge of the mouth is: low in front, and far behind the eyes it turns up.</summary>
    private static float Edge(float t) => B.Lip + .17f * Smooth(.46f, .08f, t) - .045f * Smooth(.55f, .95f, t);
    /// <summary>Warts in pairs on the head and round the mouth.</summary>
    private static readonly (float X, float Z, float R)[] Warts = [.. Enumerable.Range(0, 120).Select(i => { int row = i % 4; float k = (i / 4 + .5f) / 30, t = row == 3 ? .12f + .8f * D(i, 1) : .16f + .80f * k, e = row == 0 ? .95f : row == 1 ? .80f - .10f * Sin(k * PI) : row == 2 ? .46f : D(i, 2); var w = Wide(t); return (w.Y * e, w.X, .018f + .028f * D(i, 3) * (row == 0 ? 1.15f : row == 3 ? .6f : .9f)); })];
    private static float Wart(float x, float z) { float h = 0; foreach (var (wx, wz, r) in Warts) foreach (float o in (float[])[-.75f, .75f]) { float dx = Abs(x) - wx - o * r, dz = z - wz - o * r * .5f, d = dx * dx + dz * dz; if (d < r * r * 4) h = Max(h, r * .85f * Exp(-d / (r * r * .55f))); } return h; }
    private static Vector3 Top(float u, float v)
    {
        var w = Wide(v); float a = u * Tau - PI; var (sin, cos) = SinCos(a); float x = w.Y * Pull(sin, .80f); if (cos <= 0) return V(x * .985f, Edge(v) + .010f + Min(.115f, .72f * w.Z) * Pow(-cos, .8f) * Min(1, w.Y / .5f), w.X + .02f * (cos < 0 ? 1 : 0) * Smooth(.9f, 1, v));
        float y = Edge(v) + w.Z * Pow(cos, .90f), z = w.X; var n = Vector3.Normalize(V(sin * .7f, cos, -.35f * Smooth(.6f, 1, v))); // Two low swellings over the eyes and a hollow between them, folds behind the jaw.
        float out_ = .050f * Hill(Abs(x) - .84f, .11f) * Hill(z + 4.05f, .13f) * 1.3f + .032f * Hill(cos - .10f, .09f) * Smooth(.05f, .3f, v) - .035f * Hill(x, .20f) * Hill(z + 3.5f, .5f) + Wart(x, z) * Smooth(.02f, .15f, cos) + .010f * Sin(z * 34 + 5 * At(V(x * 3, z * 2, 1))) * Smooth(.30f, .0f, v) + .012f * (Cloud(V(x * 7, 3, z * 7), 2) - .5f) * 2 - .030f * Hill(Abs(x) - .15f, .030f) * Hill(z + 4.33f, .035f); return V(x, y, z) + n * out_;
    }
    private static Vector3 Under(float u, float v)
    {
        var w = Wide(v); float a = u * Tau - PI; var (sin, cos) = SinCos(a); float x = (w.Y * (1 - .035f * Smooth(.1f, .4f, v))) * Pull(sin, .80f); if (cos >= 0) { float tongue = .15f * Smooth(.80f, .48f, v) * Smooth(1.0f, .2f, Abs(x) / Max(.05f, w.Y * .72f)); return V(x * .985f, Edge(v) - .018f - Min(.17f, .70f * w.W) * Pow(cos, .7f) * Min(1, w.Y / .5f) + tongue * cos, w.X + .05f * v); }
        float y = Edge(v) - .012f - w.W * Pow(-cos, .85f), z = w.X + .05f * v; var n = Vector3.Normalize(V(sin * .7f, cos, -.3f * Smooth(.6f, 1, v))); float out_ = .016f * Sin(z * 25 + 4 * At(V(x * 2, z, 3))) * Smooth(.55f, .1f, v) + (.030f * Sin(z * 13 + 3 * At(V(x * 2, z, 5))) + .045f * (.5f + .5f * Sin(z * 9 + 6 * Abs(x)))) * Hill(cos + .42f, .22f) * Smooth(.85f, .45f, v) + .5f * Wart(x, z) * Smooth(.5f, .05f, -cos) + .012f * (Cloud(V(x * 6, 8, z * 6), 2) - .5f) * 2; return V(x, y, z) + n * out_;
    }
    private static void Head(Flesh f, float fine)
    {
        int c = Few(130, fine, 18), r = Few(96, fine, 12); Hold Skull(float z) { float k = Smooth(-2.30f, -2.70f, z); return new(B.Skull, .35f + .65f * k, 0, .65f * (1 - k)); }
        f.Sheet(c, r, true, Top, (_, v) => Skull(Wide(v).X), (u, v) => { float a = u * Tau - PI, cos = Cos(a); bool in_ = cos < -.06f; float scar = Hill(Wide(v).X + 3.42f + .03f * Sin(a * 9), .045f) * Smooth(0, .3f, cos); return new(in_ ? .1f : 1, in_ ? .12f + .5f * v * v : .95f, in_ ? 1 : .20f * Smooth(.12f, 0, cos) + .85f * scar, in_ ? Mouth : Skin); }, new(4.2f, 2.3f), true);
        f.Sheet(c, r, true, Under, (_, v) => { float k = Smooth(-2.35f, -2.75f, Wide(v).X); return new(B.Jaw, .25f + .75f * k, 0, .75f * (1 - k)); }, (u, v) => { float a = u * Tau - PI, cos = Cos(a); bool in_ = cos > .06f; return new(in_ ? .1f + .85f * Smooth(.80f, .62f, v) * Smooth(1.0f, .7f, Abs(Pull(Sin(a), .80f)) / .72f) : .7f, in_ ? .16f + .55f * v * v : .75f, in_ ? 1 : .20f + .75f * Smooth(.1f, .6f, -cos), in_ ? Mouth : Skin); }, new(4.2f, 2.3f), true);
        // The corner of the mouth: skin that stretches when it opens.
        for (int s = 0; s < 2; s++) { float side = s == 0 ? -1 : 1; int bone = s; f.Sheet(Few(12, fine, 3), Few(14, fine, 3), false, (u, v) => { float t = .02f + .26f * v, x = Wide(t).Y * (.99f - .05f * Sin(u * PI)) * side; return V(x, Edge(t) + .05f - .11f * u, Wide(t).X); }, (u, _) => new(B.Skull, 1 - u, B.Jaw, u), (u, v) => new(.4f, .5f, .5f, v > .8f ? Mouth : Skin), new(.2f, .5f), s == 0); }
    }

    /// <summary>For hundreds of years its head has been in the bell, and its skin has grown into it: folds that fill the mouth of the bell from the rim to the jaws. Without the bell they are not there, see <see cref="HanzakiMotion"/>.</summary>
    private static void Collar(Flesh f, float fine)
    {
        var c = V(0, B.Nape.Y + .02f, B.Nape.Z - 1.52f); var in_ = V(0, .3624f, .9320f); var over = V(0, .9320f, -.3624f);
        Vector3 On(float u, float v)
        {
            var (sn, cs) = SinCos(u * Tau); var from = new Vector2(cs, sn) * 1.158f; var to = new Vector2(cs * .85f, sn * .19f - .115f); float gap = Vector2.Distance(from, to), t = Pow(v, .85f), own = At(V(cs * 2.1f, sn * 2.1f, 4)); var p = Vector2.Lerp(from, to, t);
            float roll = .5f - .5f * Cos((v * (1.4f + 1.9f * gap) + .12f * own) * Tau), deep = .20f * Pow(1 - v, 5) + .24f * v * v - .085f * roll * Smooth(0, .1f, v) * Smooth(1, .75f, v) - .05f * Hill(v - .10f, .08f);
            deep += (.017f * Sin(u * Tau * 23 + 9 * own + v * 4) * (.4f + At(V(cs * 4, sn * 4, v * 3)))) * Smooth(0, .25f, v) * (.4f + .6f * v) + .014f * (Cloud(V(p.X * 5, p.Y * 5, 3), 2) - .5f) * 2; return c + in_ * (deep + .03f) + V(p.X, 0, 0) + over * p.Y;
        }
        f.Sheet(Few(260, fine, 40), Few(56, fine, 12), true, On, (_, _) => new(B.Collar, 1), (u, v) => { var (sn, cs) = SinCos(u * Tau); float gap = Vector2.Distance(new Vector2(cs, sn) * 1.158f, new(cs * .85f, sn * .19f - .115f)), roll = .5f - .5f * Cos((v * (1.4f + 1.9f * gap) + .12f * At(V(cs * 2.1f, sn * 2.1f, 4))) * Tau); return new(.55f, (.18f + .82f * roll) * Smooth(1.02f, .8f, v), .25f + .35f * Smooth(.3f, -.6f, sn) + .5f * Hill(v - .06f, .05f), Skin); }, new(7.3f, .9f), false);
    }

    /// <summary>The back of the mouth: a bag that hangs between skull and jaw and goes back into the dark.</summary>
    private static void Gullet(Flesh f, float fine) => f.Sheet(Few(26, fine, 6), Few(20, fine, 5), false, (u, v) => { float q = u * 2 - 1, deep = (1 - q * q) * Sin(v * PI), t = .05f + .22f * Abs(q) * Abs(q); var w = Wide(t); return V(q * w.Y * .97f, Edge(t) + .06f - .14f * v, w.X + .62f * Sqrt(Max(0, deep)) + .012f * Sin(u * 60) * deep); }, (_, v) => new(B.Skull, 1 - Smooth(0, 1, v), B.Jaw, Smooth(0, 1, v)), (u, v) => new(.1f, .18f * (1 - (1 - Pow(u * 2 - 1, 2)) * Sin(v * PI)), 1, Mouth), new(1.6f, .8f), false);

    /// <summary>What is in the mouth, and the eyes.</summary>
    private static void Within(Flesh f, float fine)
    {
        Gullet(f, fine); if (fine < 3) for (int row = 0; row < 2; row++) for (int i = 0; i < (fine > 1.5f ? 60 : 120); i++)
        {
            int k = i; float q = (i + .5f) / (fine > 1.5f ? 60 : 120) * 2 - 1, t = 1 - Pow(Abs(q), 1.5f) * .74f - .015f; var w = Wide(t); float x = Sign(q) * w.Y * (row == 0 ? .925f : .90f), z = w.X + .05f * (1 - q * q) + .012f * D(i, 7), l = .010f + .022f * D(i, 5 + row) * D(i, 9 + row), y = Edge(t) + (row == 0 ? .02f : -.035f); int bone = row == 0 ? B.Skull : B.Jaw; float way = row == 0 ? -1 : 1;
            f.Sheet(5, 3, true, (u, v) => { var (sn, cs) = SinCos(u * Tau); float r = .0095f * (1.05f - v); return V(x + cs * r - Sign(q) * .012f * v * v, y + way * l * v, z + sn * r + .014f * v * v); }, (_, _) => new(bone, 1), (_, v) => new(v, .9f, 0, Tooth), new(.05f, .05f), row == 0);
        }
        for (int s = 0; s < 2; s++) { float side = s == 0 ? -1 : 1; Vector3 at = Vector3.Zero; for (float u = .5f; u < .75f; u += .004f) { var p = Top(u, .655f); if (p.X > .84f) { at = p; break; } } at.X *= side; var out_ = Vector3.Normalize(V(side * .75f, .8f, -.25f)); at += out_ * .006f; f.Sheet(Few(18, fine, 6), Few(12, fine, 4), true, (u, v) => { var (sn, cs) = SinCos(u * Tau); var (up, r) = SinCos((v - .5f) * PI); return at + V(cs * r, up, sn * r) * .036f - out_ * .012f; }, (_, _) => new(B.Skull, 1), (_, v) => new(v, 1, 0, Eye), new(.1f, .1f), true); }
    }

    /// <summary>A short leg, soft as a sack, and a hand with four fingers, or a foot with five toes.</summary>
    private static void Limb(Flesh f, int k, float fine)
    {
        var (a, b, c) = B.Limb(k); int bone = B.Leg + k * 3; float side = k % 2 == 0 ? -1 : 1, big = k < 2 ? 1 : 1.08f; var root = a - V(side * .30f, .02f, 0); float one = Vector3.Distance(root, b), two = Vector3.Distance(b, c), whole = one + two;
        Vector3 Axis(float v) { float d = v * whole; var p = d < one ? Vector3.Lerp(root, b, d / one) : Vector3.Lerp(b, c, (d - one) / two); float near = Hill(d - one, .16f); return p + (Vector3.Lerp(root, c, v) - p) * .30f * near; }
        f.Sheet(Few(44, fine, 8), Few(48, fine, 8), true, (u, v) => { var p = Axis(v); var way = Vector3.Normalize(Axis(Min(1, v + .03f)) - Axis(Max(0, v - .03f))); var x = Vector3.Normalize(Vector3.Cross(way, Vector3.UnitZ)); var y = Vector3.Cross(x, way); var (sn, cs) = SinCos(u * Tau); float r = float.Lerp(.29f, .155f, Smooth(0, .75f, v)) * big + .020f * Hill(v - .93f, .08f) + .016f * Sin(v * 34 + 4 * At(V(u * 3, v * 5, k))) + .014f * (Cloud(p * 6 + V(cs, sn, 0), 2) - .5f) * 2; return p + (x * cs + y * sn * 1.10f) * r; },
            (_, v) => { float d = v * whole, q = Smooth(one - .16f, one + .16f, d), body = Smooth(.34f, .06f, d), foot = Smooth(whole - .14f, whole - .02f, d); if (body > .01f) { int i = (int)Math.Round((a.Z - B.First) / B.Each); return new(i, body, bone, 1 - body); } return foot > 0 ? new(bone + 1, 1 - foot, bone + 2, foot) : new(bone, 1 - q, bone + 1, q); }, (u, v) => new(.3f, .60f + .35f * v, .04f + .22f * Smooth(.1f, -.8f, Sin(u * Tau)), Skin), new(1.1f, whole), side > 0);
        // The palm, and fingers as thick as a child's arm, with pale ends.
        var palm = c + V(side * .03f, -.005f, -.05f); f.Sheet(Few(30, fine, 7), Few(16, fine, 5), true, (u, v) => { var (sn, cs) = SinCos(u * Tau); var (up, r) = SinCos((v - .5f) * PI); float x = cs * r * .185f * big, z = sn * r * .21f * big, y = up * .072f; return palm + V(x, Max(y, -.060f) + .006f * Sin(x * 40), z); }, (_, _) => new(bone + 2, 1), (_, v) => new(.3f, .5f + .5f * v, .6f * Smooth(.4f, .1f, v), Skin), new(.8f, .4f), true);
        int many = k < 2 ? 4 : 5; for (int i = 0; i < many; i++)
        {
            float turn = (float.Lerp(-.85f, 1.05f, i / (many - 1f)) + .1f * (D(i, k) - .5f)) * side, l = .27f + .07f * D(i, k + 4) - .05f * Abs(i - 1.5f) * .5f; var way = V(Sin(turn), 0, -Cos(turn)); var from = palm + way * .12f; float r0 = .066f; f.Sheet(Few(18, fine, 5), Few(16, fine, 4), true, (u, v) => { var (sn, cs) = SinCos(u * Tau); float t = Min(v / .9f, 1), end = v > .9f ? Sqrt(Max(0, 1 - Pow((v - .9f) / .1f, 2))) : 1, r = float.Lerp(r0, .040f, t) * (1 + .10f * Hill(t - .55f, .15f) + .05f * Sin(t * 40)) * end; var x = Vector3.Cross(way, Vector3.UnitY); return from + way * (l * v) + V(0, .012f * Sin(t * PI) - .012f * t, 0) + (x * cs + V(0, sn * .80f, 0)) * r; }, (_, _) => new(bone + 2, 1), (_, v) => new(.2f, .85f, (.75f * Smooth(.55f, .98f, v)), Skin), new(.36f, l), false);
        }
    }

    /// <summary>What is left of a rope as thick as an arm, laid round it when it was smaller. The skin has grown over it on both sides.</summary>
    private static void Bound(Flesh f, float fine)
    {
        const float z = -1.42f; var r = B.Row(z); int turns = 26; for (int k = 0; k < 3; k++) { int n = k; Vector3 On(float t) { float a = t * Tau; var (sn, cs) = SinCos(a); var mid = V(Pull(sn, .88f) * (r.Z + .035f), r.Y + (cs > 0 ? Pull(cs, .95f) : Pull(cs, .75f) * .98f) * (r.W + .025f), z + .05f * Sin(a * 2 + 1)); var out_ = Vector3.Normalize(V(sn, cs, 0)); var (s2, c2) = SinCos(t * turns * Tau + n * Tau / 3); return mid + out_ * (c2 * .034f) + V(0, 0, s2 * .034f); }
            f.Sheet(Few(9, fine, 4), Few(420, fine, 60), true, (u, v) => { var p = On(v); var way = Vector3.Normalize(On(v + .0012f) - On(v - .0012f)); var x = Vector3.Normalize(Vector3.Cross(way, Vector3.UnitZ + V(.01f, .02f, 0))); var y = Vector3.Cross(x, way); var (sn, cs) = SinCos(u * Tau); return p + (x * cs + y * sn) * .035f; }, (_, _) => OnSpine(z), (u, _) => new(.4f, .75f, 0, Rope), new(.22f, 6.2f), false); }
    }
}
