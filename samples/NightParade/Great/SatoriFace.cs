using System.Numerics;
using Mantis.Rendering;
using static System.MathF;
using static MantisProject.Great.ApeBones;
using static MantisProject.Great.Grain;
using B = MantisProject.Great.SatoriBones;

namespace MantisProject.Great;

/// <summary>What moves in the face of Satori, and what is made of sheets: blind eyes, lids, few teeth, and large thin ears that are stuffed with moss.</summary>
internal static class SatoriFace
{
    /// <summary>brow: down and together. lift: up. worry: up in the middle only. smile, sulk: the corners go up or down. squint: the cheeks press on the eyes. purse: the lips go forward. bare: they draw back from the teeth.</summary>
    public static readonly string[] Shapes = ["brow", "lift", "worry", "smile", "sulk", "squint", "purse", "bare"];

    /// <summary>What a vertex is, in the blue of its color.</summary>
    public const int Skin = 0, Horn = 1, EyeBall = 2, Tooth = 3, Wet = 4, Tongue = 5, Moss = 6;
    public const float EyeSize = .0126f;

    /// <summary>How far a point of the face moves in a shape, measured from the middle of the head.</summary>
    public static Vector3 Move(string shape, Vector3 p)
    {
        float x = Abs(p.X), side = p.X < 0 ? -1 : 1, middle = Smooth(0, .005f, x);
        float Near(float ax, float ay, float az, float wide) => Hill((new Vector3(x, p.Y, p.Z) - new Vector3(ax, ay, az)).Length(), wide);
        Vector3 To(float ox, float oy, float oz, float much) => new Vector3(ox * side * middle, oy, oz) * much * .001f;
        float lip = Smooth(.020f, .006f, Abs(p.Y + .058f)) * Smooth(-.04f, -.07f, p.Z);
        return shape switch
        {
            "brow" => To(-3.4f, -5.2f, -1.4f, Near(.014f, .031f, -.084f, .014f)) + To(-1.0f, -3.4f, -.6f, Near(.034f, .034f, -.080f, .014f)),
            "lift" => To(0, 6.0f, .6f, Near(.034f, .035f, -.078f, .019f)) + To(0, 4.5f, .6f, Near(.012f, .036f, -.082f, .017f)) + To(0, 3.0f, .8f, Near(.02f, .060f, -.070f, .024f)),
            "worry" => To(-2.6f, 7.0f, -.4f, Near(.011f, .031f, -.084f, .014f)) + To(1.0f, -3.0f, 0, Near(.045f, .029f, -.068f, .015f)) + To(0, 3.0f, .5f, Near(.008f, .055f, -.078f, .018f)),
            "smile" => To(5.5f, 6.5f, 5.0f, Near(.030f, -.059f, -.072f, .013f)) + To(2.6f, 4.2f, -1.6f, Near(.042f, -.024f, -.074f, .017f)) + To(1.6f, 1.8f, 1.6f, Near(.018f, -.057f, -.090f, .012f)),
            "sulk" => To(1.2f, -6.0f, 1.2f, Near(.030f, -.060f, -.072f, .013f)) + To(0, 2.0f, -1.6f, Near(0, -.066f, -.098f, .012f)) + To(0, -2.0f, 0, Near(.040f, -.040f, -.066f, .017f)),
            "squint" => To(-.6f, 4.2f, -1.2f, Near(.034f, -.012f, -.076f, .013f)) + To(-.5f, -1.8f, -.6f, Near(.034f, .026f, -.080f, .012f)),
            "purse" => To(-5.5f, 0, -4.5f, Near(.028f, -.058f, -.074f, .015f)) + new Vector3(0, 0, -.0062f) * Near(0, -.058f, -.098f, .016f),
            "bare" => To(3.5f, 2.2f, 3.5f, Near(.030f, -.058f, -.072f, .013f)) + To(.6f, p.Y > -.058f ? 4.6f : -3.6f, 1.6f, lip * Smooth(.034f, .020f, x)) + To(1.0f, 3.2f, .4f, Near(.012f, -.026f, -.100f, .010f)),
            _ => default
        };
    }
    public static MorphTarget[] Bend(Hide skin) => [.. Shapes.Select(s => new MorphTarget(s, [.. skin.At.Select(p => { var m = Move(s, p - B.Head); return m.Length() < .00008f ? default : m; })]))];

    /// <summary>The shell of an ear: a rim that rolls in, a second ridge inside it, and a hollow that goes down to the hole. r goes from the hole to the rim.</summary>
    public static Vector3 Shell(float r, float a, bool behind)
    {
        var (n, c) = SinCos(a); float high = .0455f * (1 + .10f * n) * (n < 0 ? .92f : 1), wide = .0290f * (1 - .10f * n + .05f * c); float lobe = Smooth(-.55f, -1, n);
        // The hollow is deep in the middle and flat near the rim, which stands up and turns over.
        float deep = -.0150f * Pow(1 - r, 1.7f) - .0030f * r + .0058f * Smooth(.80f, .93f, r) * (1 - .8f * lobe) - .0030f * Smooth(.94f, 1, r) + .0042f * Hill(r - .58f - .06f * n, .085f) * Smooth(-.45f, .1f, n + .5f * c) + .0009f * (At(new Vector3(c * 3, n * 3, r * 4)) - .5f) * 2;
        float roll = 1 - .045f * Smooth(.93f, 1, r); float worn = 1 - .055f * Hill(a - .95f, .10f) * Smooth(.8f, 1, r) + .10f * (At(new Vector3(c * 2.3f, n * 2.3f, 4)) - .5f) * r; high *= worn; wide *= worn; var p = new Vector3(wide * r * c * roll + .0040f * n, high * r * n * roll, 0); if (behind) deep -= .0016f + .0014f * (1 - r);
        // It stands off the head and opens to the side and forward.
        return Vector3.Transform(p + new Vector3(0, 0, deep), Quaternion.CreateFromAxisAngle(Vector3.UnitY, Facing) * Quaternion.CreateFromAxisAngle(Vector3.UnitX, .10f));
    }
    private const float Facing = PI - .80f;

    public static void Parts(Flesh flesh)
    {
        for (int s = 0; s < 2; s++)
        {
            int side = s; Vector3 S(Vector3 v) => B.Head + Side(v, side);
            // The color says where on the ball a point is. The shader paints iris and veil there.
            flesh.Sheet(18, 10, true, (u, v) => { var (a, b) = SinCos(-u * Tau); var (r, z) = SinCos(PI * v * (.35f + .65f * v)); float bulge = 1 + .05f * Smooth(.55f, .15f, v * (.35f + .65f * v) * PI); return S(B.EyeAt) + new Vector3(b * r, a * r, -z) * EyeSize * bulge; }, (_, _) => new(B.Eye + side, 1),
                (u, v) => { var (a, b) = SinCos(-u * Tau); var (r, z) = SinCos(PI * v * (.35f + .65f * v)); return new(b * r * .5f + .5f, a * r * .5f + .5f, EyeBall, z); }, new(.04f, .04f), true);
            for (int l = 0; l < 2; l++)
            {
                int low = l; flesh.Sheet(14, 6, false, (u, v) =>
                {
                    var (sin, cos) = SinCos(PI * (u * 1.02f - .01f)); float over = v * PI * .62f; var (up, front) = SinCos(over); float thick = 1.035f + .050f * Smooth(0, .20f, v) - .03f * Smooth(.4f, 1, v) + .012f * Hill(v - .38f, .05f) - .012f * Hill(v - .50f, .05f);
                    return S(B.EyeAt) + new Vector3(cos * 1.04f, sin * up * (low == 0 ? 1 : -1), -sin * front) * EyeSize * thick;
                }, (_, _) => new(B.Lid + side * 2 + low, 1), (u, v) => new(.42f - .2f * v, .62f + .38f * Smooth(0, .25f, v), Skin, 0), new(.03f, .02f), low == 0);
            }
            // The ear, in front and behind, and the moss in it.
            for (int f = 0; f < 2; f++) { bool behind = f == 1; flesh.Sheet(26, 9, true, (u, v) => S(B.EarAt + new Vector3(.0230f, .012f, .002f) + Shell(Max(v, .002f), u * Tau, behind)), (_, _) => new(B.Ear + side, 1), (u, v) => new(behind ? -.2f : -.19f + .12f * Smooth(.80f, .3f, v), behind ? .7f : .15f + .75f * Smooth(.10f, .85f, v), Skin, 0), new(.10f, .03f), (side == 1) == behind); }
            var hole = B.EarAt + new Vector3(.0230f, .012f, .002f) + Shell(.02f, 0, false); var way = Vector3.Normalize(Shell(.02f, 0, false) - Shell(.02f, 0, true));
            for (int k = 0; k < 60; k++)
            {
                float D(int n) => SeededNoise(k, n + side * 9); float a = D(1) * Tau, r = Sqrt(D(2)); var x = Vector3.Normalize(Vector3.Cross(way, Vector3.UnitY)); var y = Vector3.Cross(x, way); var off = x * (Cos(a) * r) + y * (Sin(a) * r * 1.25f); var from = hole + off * .0085f + way * (.0035f * (1 - r)); var to = Vector3.Normalize(way + off * 1.1f + new Vector3(D(3) - .5f, D(4) - .8f, D(5) - .5f) * .9f) * (.0050f + .0080f * D(6)); var across = Vector3.Normalize(Vector3.Cross(to, new(D(7) - .5f, D(3) - .5f, D(1) - .5f))) * .0018f;
                flesh.Sheet(1, 3, false, (u, v) => S(from + to * v + new Vector3(0, -.0030f * v * v, 0) + across * ((u * 2 - 1) * (1 - v * .85f))), (_, _) => new(B.Ear + side, 1), (_, v) => new(v, D(2), Moss, D(5)), new(.004f, .010f), side == 1);
            }
            // Few teeth are left, long and worn, and each of them leans its own way.
            foreach (var (at, high, lower) in ((float, float, bool)[])(s == 1 ? [(.13f, .0085f, false), (.42f, .0080f, false), (.90f, .0062f, false), (.16f, .0080f, true), (.60f, .0066f, true)] : [(.14f, .0092f, false), (.74f, .0110f, false), (.36f, .0084f, true), (.66f, .0070f, true), (1.0f, .0060f, true)]))
            {
                float a = at * 1.3f, lean = .22f * (SeededNoise((int)(at * 100), s) - .5f); var foot = lower ? new Vector3(.0258f * Sin(a), -.0655f, -.0540f - .0375f * Cos(a)) : new Vector3(.0268f * Sin(a), -.0500f, -.0550f - .0385f * Cos(a)); int bone = lower ? B.Jaw : B.Skull;
                flesh.Sheet(6, 4, true, (u, v) =>
                {
                    var (n, c) = SinCos(-u * Tau); float r = .0031f * Sqrt(Max(0, 1 - Pow(v, 6))) * (1 - .15f * v); if (v >= 1) r = 0; var front = new Vector3(Sin(a), 0, -Cos(a)); var right = new Vector3(Cos(a), 0, Sin(a)); float y = v * high * (lower ? 1 : -1);
                    var p = foot + right * (c * r + lean * v * high) + front * (n * r * .62f) + new Vector3(0, y, 0); return S(lower ? SatoriClay.Dropped(p) : p);
                }, (_, _) => new(bone, 1), (u, v) => new(v, 0, Tooth, SeededNoise((int)(at * 90), 4)), new(.012f, .012f), lower != (side == 1));
            }
        }
        flesh.Sheet(9, 7, true, (u, v) => { var (n, c) = SinCos(u * Tau); float w = Pow(Sin(Min(1, v * .96f + .04f) * PI * .94f), .45f); return B.Head + SatoriClay.Dropped(new(c * .0165f * w * (1 - .25f * v), -.0640f + n * .0046f * w, -.018f - v * .066f)); }, (_, _) => new(B.Jaw, 1), (u, v) => new(v, Smooth(-.6f, .8f, Sin(u * Tau)), Tongue, 0), new(.04f, .07f), true);
    }
    private static float SeededNoise(int i, int k) => At(new Vector3(i * 1.37f + .31f, k * 2.17f + .71f, 3.3f)) is var n ? Frac(n * 97.31f + i * .618034f) : 0;
    private static float Frac(float v) => v - Floor(v);

    /// <summary>How much blood stands in the skin: nose, ears, lids and cheekbones are red from the cold, and the rest is grey.</summary>
    public static float Red(Vector3 p)
    {
        float x = Abs(p.X); return Math.Clamp(.10f + .75f * Hill((new Vector3(x, p.Y, p.Z) - new Vector3(0, -.021f, -.104f)).Length(), .016f) + .38f * Hill((new Vector2(x, p.Y) - new Vector2(.040f, -.018f)).Length(), .018f) + .40f * Hill((new Vector2(x, p.Y) - new Vector2(.032f, .004f)).Length(), .015f) + .30f * Smooth(.007f, .002f, Abs(p.Y + .057f)) * Smooth(.032f, .024f, x) * Smooth(-.06f, -.08f, p.Z) + .30f * (Cloud(p * 34) - .5f), 0, 1);
    }

    /// <summary>Where the bare face ends and the coat begins. He is bald far up, and white hair stands round the face like a ruff.</summary>
    public static float Hairy(Vector3 p)
    {
        float x = Abs(p.X), n = .012f * (At(p * 40) - .5f); float top = Smooth(.070f, .100f, p.Y + .35f * Max(0, p.Z + .05f) + n), side = Smooth(-.040f, -.018f, p.Z + .30f * Max(0, -.01f - p.Y) + n) * Smooth(.040f, .052f, x + .3f * Max(0, p.Z)), chin = Smooth(-.084f, -.094f, p.Y + n) * Smooth(-.100f, -.080f, p.Z); return Math.Clamp(Max(Max(top, side), Max(chin, Smooth(.01f, .03f, p.Z))), 0, 1);
    }
}
