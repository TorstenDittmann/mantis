using System.Numerics;
using Mantis.Rendering;
using static System.MathF;

namespace MantisProject;

/// <summary>
/// The body of the orca that <see cref="Orca"/> moves: a bull of 7.5 metres, nose toward -Z, made after the proportions of real ones. The skin is one
/// surface from the nose to the flukes that is cut open along the mouth, so that the jaw opens like a jaw and the cheek stretches behind it. The vertex
/// color says where a point lies on the resting body, so that black and white are drawn sharp however near one is.
/// </summary>
internal static class OrcaBody
{
    /// <summary>The spine runs from the head to the flukes, one bone behind the other.</summary>
    public const int Spine = 9, Jaw = Spine, Flipper = Jaw + 1, FlipperTip = Flipper + 2, Fluke = FlipperTip + 2, Fin = Fluke + 2, FinTip = Fin + 1, Eye = FinTip + 1, Bones = Eye + 2;
    /// <summary>Which bone of the spine everything else hangs from: the chest.</summary>
    public const int Chest = 2, Tail = Spine - 1;
    public static readonly float[] Along_ = [-2.55f, -1.80f, -.95f, -.05f, .85f, 1.65f, 2.30f, 2.82f, 3.22f];
    private const float Nose = -3.72f, End = 3.42f, Corner = -2.74f;
    public static readonly Vector3 EyeAt = new(.560f, -.030f, -2.565f), Hinge = new(0, -.02f, -2.45f), Blow = new(-.03f, .575f, -2.42f);
    private static readonly Vector3 Shoulder = new(.60f, -.44f, -1.80f), Arm = Vector3.Normalize(new Vector3(.62f, -.50f, .58f)) * 1.50f;
    public static readonly Vector3[] Joint = Joints();
    private static Vector3[] Joints()
    {
        var j = new Vector3[Bones]; for (int i = 0; i < Spine; i++) j[i] = new(0, Core(Along_[i]), Along_[i]); j[Jaw] = Hinge; j[Fin] = new(0, .82f, -.10f); j[FinTip] = new(0, 1.70f, .35f);
        for (int s = 0; s < 2; s++) { j[Flipper + s] = Side(Shoulder, s); j[FlipperTip + s] = Side(Shoulder + Arm * .80f, s); j[Fluke + s] = Side(new(.55f, .02f, 3.36f), s); j[Eye + s] = Side(EyeAt, s); } return j;
    }
    public static readonly Bone[] Rest = [.. Joint.Select((j, i) => new Bone($"o{i}", -1, j, Quaternion.Identity, Vector3.One))];
    private static Vector3 Side(Vector3 v, int side) => side == 0 ? v with { X = -v.X } : v;
    private static float Core(float z) => Grain.Smooth(1.2f, 3.2f, z) * .04f;

    // ---- The outline

    // Over the root of the way from the nose, so that the nose is round: its top, its underside, half its width. In metres.
    private static readonly Vector4[] Shape = [.. (((float From, float Top, float Low, float Wide)[])
    [
        (0, -.075f, -.075f, 0), (.02f, .035f, -.160f, .115f), (.08f, .138f, -.222f, .222f), (.20f, .245f, -.283f, .330f), (.40f, .352f, -.342f, .422f), (.70f, .458f, -.402f, .500f), (1.0f, .535f, -.450f, .540f), (1.35f, .610f, -.520f, .600f), (1.75f, .695f, -.610f, .668f), (2.25f, .790f, -.720f, .745f),
        (2.8f, .860f, -.810f, .800f), (3.35f, .885f, -.850f, .805f), (4.0f, .850f, -.835f, .735f), (4.6f, .755f, -.745f, .610f), (5.2f, .610f, -.590f, .455f), (5.8f, .450f, -.420f, .300f), (6.3f, .330f, -.290f, .185f), (6.75f, .235f, -.190f, .100f), (7.14f, .150f, -.105f, .050f),
    ]).Select(k => new Vector4(Sqrt(k.From), k.Top, k.Low, k.Wide))];
    /// <summary>A smooth line through points whose X grows.</summary>
    public static Vector4 Along(Vector4[] shape, float z)
    {
        int i = 0; while (i < shape.Length - 2 && z > shape[i + 1].X) i++; float t = Math.Clamp((z - shape[i].X) / (shape[i + 1].X - shape[i].X), 0, 1); Vector4 Slope(int k) => k == 0 || k == shape.Length - 1 ? (k == 0 ? (shape[1] - shape[0]) / (shape[1].X - shape[0].X) : (shape[^1] - shape[^2]) / (shape[^1].X - shape[^2].X)) : (shape[k + 1] - shape[k - 1]) / (shape[k + 1].X - shape[k - 1].X);
        float h = shape[i + 1].X - shape[i].X, q = t * t, c = q * t; return (2 * c - 3 * q + 1) * shape[i] + (c - 2 * q + t) * h * Slope(i) + (3 * q - 2 * c) * shape[i + 1] + (c - q) * h * Slope(i + 1);
    }
    private static Vector4 Ring(float z) => Along(Shape, Sqrt(Max(0, z - Nose)));
    /// <summary>The line of the mouth: nearly straight, a little lower in the middle, and it turns up at its corner.</summary>
    private static float Lips(float z) { float t = Math.Clamp((z - Nose) / (Corner - Nose), 0, 1.4f); return -.098f - .115f * Sin(Min(t, 1) * PI * .62f) + .045f * Grain.Smooth(.72f, 1.05f, t); }

    /// <summary>A point of the closed skin. An angle of 0 is the back, a quarter of a turn the right flank, a half the underside.</summary>
    private static Vector3 Hull(float angle, float z)
    {
        var o = Ring(z); float head = 1 - Grain.Smooth(-2.9f, -2.0f, z), keel = Grain.Smooth(1.0f, 2.9f, z); var (s, c) = SinCos(angle); float mid = float.Lerp(o.Z, o.Y, .50f - .06f * head);
        // Under the chin it is broad and flat, over the tail it is a blade that stands upright.
        float round = c < 0 ? 1 - .22f * head : 1 - .05f * head; float x = Sign(s) * Pow(Abs(s), round + .75f * keel), y = mid + (c > 0 ? (o.Y - mid) * c : (mid - o.Z) * c);
        var p = new Vector3(x * o.W, y, z);
        // The melon stands out over the upper lip, a shallow dip lies behind it at the blowhole, and the cheek swells behind the corner of the mouth.
        float side = Abs(p.X); p.Y += .022f * Exp(-Sq((z + 3.30f) / .26f)) * Max(0, c) - .020f * Exp(-Sq((z + 2.44f) / .16f)) * Exp(-Sq(p.X / .16f)) * Max(0, c); float cheek = .022f * Exp(-Sq((z + 2.52f) / .16f) - Sq((p.Y + .24f) / .13f)); p.X += Sign(p.X) * cheek;
        // The eye lies in a low ring of folds.
        float r = Vector2.Distance(new(p.Z, p.Y), new(EyeAt.Z, EyeAt.Y)); if (side > .2f) p.X += Sign(p.X) * (.022f * Exp(-Sq((r - .062f) / .030f)) - .016f * Exp(-Sq(r / .034f)));
        return p;
    }
    private static float Sq(float x) => x * x;
    // The angle at which the skin crosses the line of the mouth.
    private static float Cut(float z) { var (at, cut) = _cut; if (at == z) return cut; cut = Search(z); _cut = (z, cut); return cut; }
    // A row of the skin asks for the same place again and again.
    [ThreadStatic] private static (float Z, float Cut) _cut;
    private static float Search(float z) { float y = Lips(Min(z, Corner + .5f)), low = .6f, high = 3.0f; for (int i = 0; i < 18; i++) { float at = (low + high) * .5f; if (Hull(at, z).Y > y) low = at; else high = at; } return low; }

    // ---- Which bones hold it

    private static ElderFlesh.Hold Held(float z) { int i = 0; while (i < Spine - 2 && z > Along_[i + 1]) i++; float t = Grain.Smooth(0, 1, (z - Along_[i]) / (Along_[i + 1] - Along_[i])); return new(i, 1 - t, i + 1, t); }
    // The lower lip belongs to the jaw, the upper one does not, and behind the corner one becomes the other.
    private static ElderFlesh.Hold Cheek(float angle, float z, bool lower)
    {
        var h = Held(z); if (z > Corner + .95f) return h; float cut = Cut(z), off = (Abs(angle) - cut) * Ring(z).W, soft = Grain.Smooth(-.30f, .34f, off), join = Grain.Smooth(Corner - .32f, Corner, z), side = float.Lerp(lower ? 1 : 0, soft, join), jaw = side * (1 - Grain.Smooth(Corner - .10f, Corner + .95f, z)); return new(h.A, h.a * (1 - jaw), h.B, h.b * (1 - jaw), Jaw, jaw);
    }

    // ---- The fins

    // How wide it is before and behind the line through it, over its length.
    private static readonly Vector4[] Paddle = [new(-.12f, .30f, .34f, .16f), new(0, .245f, .27f, .115f), new(.15f, .255f, .31f, .090f), new(.38f, .335f, .43f, .072f), new(.62f, .385f, .50f, .052f), new(.82f, .335f, .47f, .035f), new(.94f, .215f, .36f, .021f), new(1, .04f, .16f, .004f)];
    private static readonly Vector4[] Sail = [new(-.10f, -.95f, 1.15f, .20f), new(0, -.62f, .84f, .105f), new(.12f, -.40f, .70f, .078f), new(.35f, -.10f, .66f, .062f), new(.6f, .20f, .71f, .046f), new(.82f, .44f, .79f, .031f), new(.94f, .585f, .83f, .020f), new(1, .73f, .80f, .004f)];
    private static readonly Vector4[] Blade = [new(-.05f, -.62f, .40f, .20f), new(.06f, -.52f, .36f, .135f), new(.18f, -.38f, .355f, .092f), new(.4f, -.155f, .385f, .062f), new(.65f, .10f, .435f, .042f), new(.86f, .335f, .50f, .026f), new(.96f, .47f, .555f, .015f), new(1, .565f, .60f, .003f)];
    // A section like a wing: round in front, thin behind.
    private static (float Along, float Thick) Wing(float u) { var (a, b) = SinCos(-u * Tau); return (b, a * (.80f - .42f * b) * Sqrt(Max(0, 1 - Pow(Max(0, b), 6)))); }

    private static readonly SkinnedModel?[] _models = new SkinnedModel?[2];
    private static ShaderMaterial Skin => field ??= Stock.Core.Surface("creatures_orca").CreateMaterial(new PbrMaterial(Vector4.One, 0, .2f), new MaterialState { Blend = MaterialBlend.Opaque });
    /// <summary>The one for near, and the one for those that swim further away.</summary>
    public static SkinnedModel Model(bool near) => _models[near ? 0 : 1] ??= Build(near ? 1 : .42f).Last()!.Drawn();
    public static void Forget() => Array.Clear(_models);
    public static IEnumerable<bool> Load() { for (int i = 0; i < 2; i++) if (_models[i] == null) foreach (var made in Build(i == 0 ? 1 : .42f)) { if (made != null) _models[i] = made.Drawn(); yield return true; } }

    // One part after the other, so that a page that loads never stands still. The last one is the whole.
    private static IEnumerable<SkinnedModel?> Build(float fine)
    {
        var body = new ElderFlesh(); int N(int n) => Math.Max(6, (int)(n * fine) & ~1); const float Lip = .016f;
        // Near the nose and the corner of the mouth the rings lie closer together.
        int rows = N(170); float mouth = .36f; float Z(float v) => v < mouth ? float.Lerp(Nose, Corner, Pow(v / mouth, 1.7f) * .55f + v / mouth * .45f) : Corner + (End - Corner) * Pow((v - mouth) / (1 - mouth), 1.25f); var cuts = Enumerable.Range(0, rows + 1).Select(r => Cut(Max(Nose + .0008f, Z(r / (float)rows)))).ToArray(); float CutAt(float v) { float r = v * rows; int i = Math.Min(rows - 1, (int)r); return float.Lerp(cuts[i], cuts[i + 1], r - i); }
        for (int half = 0; half < 2; half++)
        {
            bool lower = half == 1; float Angle(float u, float v) { float t = u * 2 - 1, cut = CutAt(v); t = 1.40f * t - .40f * t * t * t; return lower ? PI + t * (PI - cut) : t * cut; }
            // At the mouth the skin turns in, and both lips meet in a groove.
            Vector3 P(float angle, float v) { if (v <= 0) return new(0, Lips(Nose), Nose); float z = Max(Nose + .0008f, Z(v)); var p = Hull(angle, z); float off = Abs(Abs(angle > PI ? angle - Tau : angle) - CutAt(v)) * Max(.12f, Ring(z).W), much = Lip * Exp(-off / .014f) * (1 - Grain.Smooth(Corner - .02f, Corner + .10f, z)); var n = new Vector3(p.X, (p.Y + .1f) * .4f, Min(0, z + 3.45f)); return p - Vector3.Normalize(n) * much + new Vector3(0, lower ? -.35f : .35f, 0) * much; }
            float W(float a) => a > PI ? a - Tau : a;
            body.Sheet(N(76), rows, false, (u, v) => P(Angle(u, v), v), (u, v) => Cheek(W(Angle(u, v)), Z(v), lower), (_, _, p) => new(p, 0), new(5, 7.3f), true, (u, v) =>
            {
                float a = Angle(u, v), e = .012f, h = .004f, c = CutAt(v); float lo = lower ? c : -c, hi = lower ? Tau - c : c; bool free = Z(v) > Corner + .02f; float a0 = free ? a - e : Max(lo, a - e), a1 = free ? a + e : Min(hi, a + e), v0 = Max(.0005f, v - h), v1 = Min(1, v + h);
                var n = Vector3.Cross(P(a, v1) - P(a, v0), P(a1, v) - P(a0, v)); return n.LengthSquared() < 1e-16f || v < .003f ? -Vector3.UnitZ : Vector3.Normalize(n);
            });
            yield return null;
            // Inside: the palate over the teeth, the floor under the tongue, both run back into the throat.
            body.Sheet(N(20), N(34), false, (u, v) =>
            {
                float z = float.Lerp(Nose + (lower ? .014f : .035f), Corner + .55f, v), z0 = Min(z, Corner), cut = Cut(z0), x = (u * 2 - 1), deep = Grain.Smooth(Corner, Corner + .55f, z); var edge = Hull(cut, z0); float wide = (edge.X - Lip * .8f) * (1 - .55f * deep), arch = Sqrt(Max(0, 1 - Pow(Abs(x), 3))) * Grain.Smooth(0, .30f, v + .03f);
                // The floor follows the underside of the jaw, halfway down to it, so it never comes through.
                if (lower) { var under = Hull(PI - x * (PI - cut), z0); return new(under.X * (wide / Max(.001f, edge.X)) * .97f, edge.Y - .010f - Min(.12f, .52f * Max(0, edge.Y - under.Y)) * (1 - .5f * deep), z); }
                return new(x * wide, edge.Y + .014f + .115f * arch * (1 - .5f * deep), z);
            }, (u, v) => { float z = float.Lerp(Nose + .014f, Corner + .55f, v); float cut = Cut(Min(z, Corner)); return Cheek(cut, z, lower); }, (_, _, p) => new(p, 1), new(.9f, 1.3f), lower);
        }
        // The fin of a bull: as high as a man, nearly straight, with a tip that leans a little to the left.
        body.Sheet(N(30), N(46), true, (u, v) =>
        {
            float t = float.Lerp(-.10f, 1, 1 - Pow(1 - v, 1.5f)); var o = Along(Sail, t); var (b, a) = Wing(u); float y = Hull(0, .2f).Y - .03f + 1.72f * t, half = (o.Z - o.Y) * .5f, notch = (.060f * Exp(-Sq((t - .44f) / .020f)) + .035f * Exp(-Sq((t - .52f) / .014f)) + .010f * Sin(t * 41)) * Grain.Smooth(.2f, 1, b) * Grain.Smooth(.05f, .2f, t);
            return new(a * o.W - .16f * t * t * t, y, (o.Y + o.Z) * .5f + b * half - notch + .02f);
        }, (_, v) => { float t = float.Lerp(-.10f, 1, 1 - Pow(1 - v, 1.5f)), up = Grain.Smooth(-.02f, .22f, t), tip = Grain.Smooth(.30f, .80f, t) * up; var h = Held(.15f); return new(h.A, h.a * (1 - up), h.B, h.b * (1 - up), Fin, up - tip, FinTip, tip); }, (_, _, p) => new(p, 6), new(2.2f, 1.8f), true);
        for (int e = 0; e < 2; e++)
        {
            int side = e; bool right = side == 1; Vector3 S(Vector3 v) => Side(v, side);
            // A flipper like a paddle, longer than a man's arm span is half, and round at its end.
            var way = Vector3.Normalize(Arm); var fore = Vector3.Normalize(new Vector3(.30f, -.22f, -1) - way * Vector3.Dot(new(.30f, -.22f, -1), way)); var flat = Vector3.Normalize(Vector3.Cross(way, fore));
            body.Sheet(N(28), N(36), true, (u, v) => { float t = float.Lerp(-.12f, 1, 1 - Pow(1 - v, 1.6f)); var o = Along(Paddle, t); var (b, a) = Wing(u); float half = (o.Y + o.Z) * .5f, mid = (o.Z - o.Y) * .5f; return S(Shoulder + Arm * t - fore * (mid + b * half) + flat * (a * o.W) + new Vector3(0, .05f * t * t, 0)); },
                (_, v) => { float t = float.Lerp(-.12f, 1, 1 - Pow(1 - v, 1.6f)), up = Grain.Smooth(-.04f, .16f, t), tip = Grain.Smooth(.35f, .85f, t) * up; var h = Held(Shoulder.Z); return new(h.A, h.a * (1 - up), h.B, h.b * (1 - up), Flipper + side, up - tip, FlipperTip + side, tip); }, (_, _, p) => new(p, 4), new(1.4f, 1.6f), right);
            yield return null;
            // Half of the flukes: swept back, with a notch between them, and tips that an old bull carries bent down.
            body.Sheet(N(28), N(34), true, (u, v) => { float t = float.Lerp(-.05f, 1, 1 - Pow(1 - v, 1.5f)); var o = Along(Blade, t); var (b, a) = Wing(u); float x = 1.24f * t, half = (o.Z - o.Y) * .5f, notch = .13f * Exp(-Sq(x / .085f)) * Grain.Smooth(.1f, 1, b); return S(new(x, .022f + a * o.W + .05f * Sin(t * 2.6f) - .20f * t * t * t, 3.33f + (o.Y + o.Z) * .5f + b * half - notch)); },
                (_, v) => { float t = float.Lerp(-.05f, 1, 1 - Pow(1 - v, 1.5f)), tip = Grain.Smooth(.15f, .75f, t); return new(Tail, 1 - tip, Fluke + side, tip); }, (_, _, p) => new(p, 5), new(1.2f, 1.3f), !right);
            // The eye, below and before the white patch that everybody takes for it.
            var eye = S(new Vector3(Hull(EyeAngle, EyeAt.Z).X - .020f, EyeAt.Y, EyeAt.Z)); body.Sheet(N(20), N(12), true, (u, v) => { var (a, b) = SinCos(-u * Tau); var (c, d) = SinCos(v * PI); return eye + new Vector3(d, a * c, b * c) * .038f; }, (_, _) => new(Eye + side, 1), (u, v, p) => new((p - eye) / .038f * new Vector3(right ? 1 : -1, 1, 1), 3), new(.05f, .05f), true);
            yield return null;
            // Eleven teeth in each half of a jaw, as long as a finger and bent back, and those above stand between those below.
            for (int k = 0; k < 11 && fine > .8f; k++)
            {
                float z0 = -3.675f + .775f * Pow(k / 10f, 1.3f), z1 = z0 + .036f, big = .052f + .026f * Sin((k + .8f) / 11 * PI); Tooth(z0, -big, 0); Tooth(z1, big, 1);
                void Tooth(float z, float high, int low) { var lip = Hull(Cut(z), z); float ahead = Grain.Smooth(-3.42f, -3.62f, z); var at = S(new(lip.X - .054f * (1 - .3f * ahead), lip.Y + (low == 1 ? -.010f : .010f), z + .02f * ahead)); body.Sheet(9, 6, true, (u, v) => { var (a, b) = SinCos(-u * Tau); float r = .0185f * Sqrt(Max(0, 1 - v * v * .98f)) * (.85f + .3f * v * (1 - v)); return at + new Vector3(b * r, v * high, a * r * 1.25f + .020f * v * v); }, (_, _) => Cheek(low == 1 ? 3 : 0, z, low == 1), (_, v, p) => new(p.X, v, p.Z, 2), new(.03f, .06f), high < 0); }
            }
        }
        yield return null;
        // The tongue is broad and lies in the floor.
        body.Sheet(N(24), N(26), true, (u, v) => { var (a, b) = SinCos(u * Tau); float w = Sqrt(Max(0, 1 - Pow(v, 4))) * (.55f + .45f * Sin(Min(1, v * 1.3f) * PI * .5f)), z = Corner + .38f - v * 1.12f; float half = Hull(Cut(Min(z, Corner)), Min(z, Corner)).X * .62f; return new(b * half * w, Lips(Min(z, Corner)) - .095f + (a > 0 ? a * .062f * (1 - .35f * Exp(-Sq(b / .16f))) : a * .05f) * w, z); }, (_, _) => new(Jaw, 1), (_, _, p) => new(p, 7), new(.6f, 1.1f), true);
        yield return new([body.Part("orca", Skin, i => Matrix4x4.CreateTranslation(Joint[i]))], Rest, []);
    }
    // Where on the ring the eye sits.
    private static readonly float EyeAngle = FindEye();
    private static float FindEye() { float low = .3f, high = 2.8f; for (int i = 0; i < 24; i++) { float at = (low + high) * .5f; if (Hull(at, EyeAt.Z).Y > EyeAt.Y) low = at; else high = at; } return low; }
}
