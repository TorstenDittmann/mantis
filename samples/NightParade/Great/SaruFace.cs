using System.Numerics;
using Mantis.Rendering;
using static System.MathF;
using static MantisProject.Great.ApeBones;
using static MantisProject.Great.Grain;
using S = MantisProject.Great.SatoriBones;
using B = MantisProject.Great.SaruBones;

namespace MantisProject.Great;

/// <summary>What moves in the face of Sarugami, and its eyes, lids, ears and teeth. Points of the face are given in the measures of SaruClay.</summary>
internal static class SaruFace
{
    /// <summary>What a vertex is, in the blue of its color.</summary>
    public const int Skin = 0, Horn = 1, EyeBall = 2, Tooth = 3, Wet = 4, Tongue = 5, Lacquer = 6, Gold = 7;
    private const float SmallEye = .0116f, LargeEye = .0162f;
    private static readonly Vector3 SmallAt = B.Body.EyeAt / B.Broad, LargeAt = SmallAt + new Vector3(.0010f, 0, .0045f);

    /// <summary>The shapes have the names and the order of those of Satori.</summary>
    public static Vector3 Move(string shape, Vector3 p)
    {
        float x = Abs(p.X), side = p.X < 0 ? -1 : 1, middle = Smooth(0, .005f, x);
        float Near(float ax, float ay, float az, float wide) => Hill((new Vector3(x, p.Y, p.Z) - new Vector3(ax, ay, az)).Length(), wide);
        Vector3 To(float ox, float oy, float oz, float much) => new Vector3(ox * side * middle, oy, oz) * much * .001f; float lip = Smooth(.024f, .007f, Abs(p.Y + .066f)) * Smooth(-.05f, -.08f, p.Z);
        return shape switch
        {
            "brow" => To(-2.6f, -6.0f, -1.6f, Near(.012f, .032f, -.080f, .014f)) + To(-.8f, -4.0f, -.8f, Near(.030f, .034f, -.078f, .014f)), "lift" => To(0, 7.5f, .8f, Near(.028f, .036f, -.074f, .019f)) + To(0, 6.0f, .8f, Near(.008f, .036f, -.078f, .017f)) + To(0, 4.0f, 1.0f, Near(.02f, .056f, -.060f, .024f)),
            "worry" => To(-2.0f, 7.5f, -.4f, Near(.009f, .033f, -.080f, .013f)) + To(1.0f, -3.0f, 0, Near(.040f, .028f, -.064f, .015f)), "smile" => To(6.5f, 6.5f, 5.0f, Near(.039f, -.070f, -.066f, .014f)) + To(2.6f, 4.4f, -1.8f, Near(.044f, -.028f, -.068f, .018f)),
            "sulk" => To(1.2f, -7.0f, 1.4f, Near(.039f, -.071f, -.066f, .014f)) + To(0, 2.4f, -2.0f, Near(0, -.076f, -.116f, .014f)), "squint" => To(-.6f, 4.2f, -1.2f, Near(.028f, -.006f, -.076f, .012f)) + To(-.5f, -2.4f, -.8f, Near(.026f, .030f, -.080f, .011f)),
            "purse" => To(-7.5f, 0, -6.0f, Near(.034f, -.066f, -.084f, .017f)) + new Vector3(0, 0, -.0100f) * Near(0, -.066f, -.116f, .019f), "bare" => To(3.5f, 3.0f, 3.5f, Near(.038f, -.068f, -.066f, .014f)) + To(.6f, p.Y > -.066f ? 8.5f : -5.6f, 2.4f, lip * Smooth(.044f, .026f, x)) + To(1.4f, 4.0f, .4f, Near(.014f, -.032f, -.106f, .012f)),
            _ => default
        };
    }
    public static MorphTarget[] Bend(Hide skin) => [.. SatoriFace.Shapes.Select(s => new MorphTarget(s, [.. skin.At.Select(p => { var m = Move(s, SaruClay.In(p)); return m.Length() < .00008f ? default : m * B.Broad; })]))];

    /// <summary>How red the skin is. All of the face is, and it is darkest round eyes and mouth.</summary>
    public static float Red(Vector3 q) => .85f * (1 - Ink(q));
    /// <summary>The black that priests have painted on it: round the eyes and out to the temples, down the folds of the cheeks, between the lips.</summary>
    private static float Ink(Vector3 q)
    {
        float x = Abs(q.X), front = Smooth(-.02f, -.05f, q.Z); Vector2 p = new(x, q.Y);
        float Line(Vector2 a, Vector2 b, float ra, float rb) { var w = b - a; float t = Math.Clamp(Vector2.Dot(p - a, w) / w.LengthSquared(), 0, 1), r = ra + (rb - ra) * t; return Smooth(r + .0025f, r - .0025f, (p - a - w * t).Length()); }
        float eye = Smooth(1.55f, 1.30f, ((p - new Vector2(.0260f, .0116f)) / new Vector2(.0165f, .0125f)).Length()), tail = Line(new(.040f, .016f), new(.068f, .034f), .0070f, .0020f), fold = Line(new(.0185f, -.020f), new(.043f, -.052f), .0022f, .0052f), brow = Line(new(.006f, .020f), new(.006f, .050f), .0030f, .0012f), lips = Smooth(.0058f, .0030f, Abs(q.Y + .0655f + 3.8f * x * x)) * Smooth(.046f, .040f, x);
        return front * Max(Max(eye, tail), Max(Max(fold, brow), lips));
    }
    /// <summary>Where the bare face ends and the coat begins.</summary>
    public static float Hairy(Vector3 q)
    {
        float x = Abs(q.X), n = .010f * (At(q * 40) - .5f), top = Smooth(.040f, .056f, q.Y - .45f * x + .25f * Max(0, q.Z + .05f) + n), side = Smooth(-.044f, -.020f, q.Z + .20f * Max(0, -.01f - q.Y) + n) * Smooth(.042f, .056f, x + .3f * Max(0, q.Z)), chin = Smooth(-.096f, -.108f, q.Y + n) * Smooth(-.110f, -.080f, q.Z); return Math.Clamp(Max(Max(top, side), Max(chin, Smooth(.00f, .02f, q.Z))), 0, 1);
    }

    private static float Dice(int i, int k) { float n = At(new Vector3(i * 1.37f + .31f, k * 2.17f + .71f, 5.3f)) * 97.31f + i * .618034f; return n - Floor(n); }
    /// <param name="small">For somebody whose face is as large as a hand: fewer corners, and nobody will ever see a tooth.</param>
    /// <param name="wide">With the large eyes of the god and its monkeys, for which SaruClay leaves room.</param>
    public static void Parts(Flesh flesh, bool small = false, bool wide = false)
    {
        float eyeSize = wide ? LargeEye : SmallEye; var eye = wide ? LargeAt : SmallAt;
        int F(int n) => Math.Max(4, small ? n / 4 : n / 2);
        for (int s = 0; s < 2; s++)
        {
            int side = s; Vector3 P(Vector3 v) => SaruClay.Out(Side(v, side));
            flesh.Sheet(F(40), F(26), true, (u, v) => { var (a, b) = SinCos(-u * Tau); var (r, z) = SinCos(PI * v * (.35f + .65f * v)); float bulge = 1 + .07f * Smooth(.55f, .10f, v * (.35f + .65f * v) * PI); return P(eye + new Vector3(0, 0, 0)) + new Vector3(b * r, a * r, -z) * eyeSize * B.Broad * bulge; }, (_, _) => new(S.Eye + side, 1),
                (u, v) => { var (a, b) = SinCos(-u * Tau); var (r, z) = SinCos(PI * v * (.35f + .65f * v)); return new(b * r * .5f + .5f, a * r * .5f + .5f, EyeBall, z); }, new(.04f, .04f), true);
            for (int l = 0; l < 2; l++)
            {
                int low = l; flesh.Sheet(F(26), F(12), false, (u, v) =>
                {
                    var (sin, cos) = SinCos(PI * (u * 1.02f - .01f)); var (up, front) = SinCos(v * PI * .62f); float thick = 1.045f + .070f * Smooth(0, .20f, v) - .03f * Smooth(.4f, 1, v) + .016f * Hill(v - .36f, .05f) - .016f * Hill(v - .50f, .05f);
                    return P(eye) + new Vector3(cos * 1.05f, sin * up * (low == 0 ? 1 : -1), -sin * front) * eyeSize * B.Broad * thick;
                }, (_, _) => new(S.Lid + side * 2 + low, 1), (u, v) => new(wide ? .02f : .80f, .55f + .45f * Smooth(0, .25f, v), Skin, 0), new(.03f, .02f), low == 0);
            }
            // The ear is a bare leaf that lies close, with a point at the top.
            for (int f = 0; f < 2; f++)
            {
                bool behind = f == 1; flesh.Sheet(F(44), F(20), true, (u, v) =>
                {
                    float r = Max(v, .002f), a = u * Tau; var (n, c) = SinCos(a); float high = .0330f * (1 + .22f * Pow(Max(0, n), 6)), wide = .0215f; float deep = -.0110f * Pow(1 - r, 1.6f) + .0050f * Smooth(.78f, .92f, r) - .0030f * Smooth(.94f, 1, r) + .0030f * Hill(r - .55f, .09f); if (behind) deep -= .0018f + .0012f * (1 - r);
                    return P(B.Body.EarAt / B.Broad + new Vector3(.0125f, .010f, .004f) + Vector3.Transform(new Vector3(wide * r * c, high * r * n, deep), Quaternion.CreateFromAxisAngle(Vector3.UnitY, PI - 1.02f)));
                }, (_, _) => new(S.Ear + side, 1), (u, v) => new(.62f - .2f * v, behind ? .9f : .25f + .75f * Smooth(.15f, .75f, v), Skin, 0), new(.08f, .03f), (side == 1) == behind);
            }
            // All its teeth, brown at the root, and the long ones that nobody sees while it is polite.
            for (int t = 0; t < (small ? 0 : 14); t++)
            {
                bool lower = t >= 7; int k = t % 7; if (wide && k > 3) continue; float a = k switch { 0 => .105f, 1 => .33f, 2 => .62f, 3 => .88f, 4 => 1.05f, 5 => 1.18f, _ => 1.30f }; bool fang = k == 2; float high = fang ? lower ? .0150f : .0215f : k > 2 ? .0068f : .0088f, size = fang ? .0052f : k > 2 ? .0046f : .0043f, lean = .12f * (Dice(t, s) - .5f);
                var foot = lower ? new Vector3(.0310f * Sin(a), -.0755f, -.0500f - .0560f * Cos(a)) : new Vector3((wide ? .0290f : .0335f) * Sin(a), -.0565f, -.0500f - .0590f * Cos(a)); int bone = lower ? S.Jaw : S.Skull;
                flesh.Sheet(6, 5, true, (u, v) =>
                {
                    var (n, c) = SinCos(-u * Tau); float r = v >= 1 ? 0 : size * (fang ? 1 - .86f * Pow(v, 1.5f) : Sqrt(Max(0, 1 - Pow(v, 6))) * (1 - .10f * v)); var front = new Vector3(Sin(a), 0, -Cos(a)); var right = new Vector3(Cos(a), 0, Sin(a));
                    var p = foot + right * (c * r + lean * v * high) + front * (n * r * .70f - (fang ? .0050f * v * v : 0)) + new Vector3(0, v * high * (lower ? 1 : -1), 0); return P(lower ? SaruClay.Dropped(p) : p);
                }, (_, _) => new(bone, 1), (u, v) => new(v, 0, Tooth, Dice(t, 4)), new(.016f, .016f), lower != (side == 1));
            }
        }
        if (!small) flesh.Sheet(9, 7, true, (u, v) => { var (n, c) = SinCos(u * Tau); float w = Pow(Sin(Min(1, v * .96f + .04f) * PI * .94f), .45f); return SaruClay.Out(SaruClay.Dropped(new(c * .0215f * w * (1 - .25f * v), -.0745f + n * .0050f * w, -.018f - v * .080f))); }, (_, _) => new(S.Jaw, 1), (u, v) => new(v, Smooth(-.6f, .8f, Sin(u * Tau)), Tongue, 0), new(.05f, .10f), true);
    }
}
