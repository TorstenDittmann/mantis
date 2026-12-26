using System.Numerics;
using Mantis.Rendering;
using static System.MathF;
using static MantisProject.Great.ApeBones;
using static MantisProject.Great.Grain;
using S = MantisProject.Great.SatoriBones;
using B = MantisProject.Great.TenguBones;

namespace MantisProject.Great;

/// <summary>The head of the abbot: a bald old man down to the eyes, and from there a crow. Points of the face are measured from the middle of the head and grow by <see cref="B.Broad"/>.</summary>
internal static class TenguFace
{
    public const int Skin = 0, Horn = 1, EyeBall = 2, Claw = 3, Scale = 4, Tongue = 5;
    private const float EyeSize = .0128f, Turned = .30f, Beak = .172f;
    public static Vector3 In(Vector3 p) => (p - B.Head) / B.Broad;
    public static Vector3 Out(Vector3 q) => B.Head + q * B.Broad;
    private static readonly Vector3 Hinge = (B.Body.Hinge - B.Head) / B.Broad, Eye = B.Body.EyeAt / B.Broad;
    public static Vector3 Dropped(Vector3 q) => Vector3.Transform(q - Hinge, Quaternion.CreateFromAxisAngle(Vector3.UnitX, -B.Body.Open)) + Hinge;

    /// <summary>The shapes have the names and the order of those of Satori. A beak cannot smile. What does it instead are the brow, the cheek and the corner behind the beak.</summary>
    public static Vector3 Move(string shape, Vector3 p)
    {
        float x = Abs(p.X), side = p.X < 0 ? -1 : 1, middle = Smooth(0, .005f, x); float Near(float ax, float ay, float az, float wide) => Hill((new Vector3(x, p.Y, p.Z) - new Vector3(ax, ay, az)).Length(), wide);
        Vector3 To(float ox, float oy, float oz, float much) => new Vector3(ox * side * middle, oy, oz) * much * .001f;
        return shape switch
        {
            "brow" => To(-2.8f, -6.0f, -1.6f, Near(.016f, .034f, -.064f, .014f)) + To(-.8f, -4.0f, -.8f, Near(.036f, .036f, -.056f, .014f)), "lift" => To(0, 8.0f, .8f, Near(.034f, .037f, -.056f, .019f)) + To(0, 6.0f, .8f, Near(.012f, .037f, -.064f, .017f)) + To(0, 4.0f, 1.0f, Near(.02f, .058f, -.044f, .024f)),
            "worry" => To(-2.0f, 8.0f, -.4f, Near(.012f, .034f, -.064f, .013f)) + To(1.0f, -3.4f, 0, Near(.048f, .029f, -.042f, .015f)), "smile" => To(1.0f, 5.0f, -2.6f, Near(.045f, -.016f, -.046f, .017f)) + To(2.0f, 5.5f, 3.0f, Near(.028f, -.034f, -.046f, .012f)),
            "sulk" => To(1.0f, -4.0f, 1.0f, Near(.028f, -.036f, -.046f, .013f)) + To(0, -3.0f, 0, Near(.044f, -.020f, -.044f, .016f)), "squint" => To(-.6f, 5.0f, -1.2f, Near(.036f, -.006f, -.056f, .012f)) + To(-.5f, -2.6f, -.8f, Near(.034f, .031f, -.060f, .012f)),
            "purse" => To(-2.0f, 0, 0, Near(.030f, -.036f, -.040f, .014f)), "bare" => To(1.4f, 3.0f, .8f, Near(.030f, -.026f, -.050f, .014f)), _ => default
        };
    }
    public static MorphTarget[] Bend(Hide skin) => [.. SatoriFace.Shapes.Select(s => new MorphTarget(s, [.. skin.At.Select(p => { var m = Move(s, In(p)); return m.Length() < .00008f ? default : m * B.Broad; })]))];

    public static Clay HeadClay()
    {
        const float W = B.Broad; var c = new Clay(); var down = -Vector3.UnitY; var behind = Vector3.Normalize(new(0, -.5f, 1)); var open = Quaternion.CreateFromAxisAngle(Vector3.UnitX, -B.Body.Open);
        void Egg(float x, float y, float z, float a, float b, float d, float soft = .012f, int bone = S.Skull, Quaternion? turn = null, bool cut = false) { for (int s = x == 0 ? 1 : 0; s < 2; s++) { var p = Side(new(x, y, z), s); var q = turn ?? Quaternion.Identity; if (s == 0) q = new(q.X, -q.Y, -q.Z, q.W); if (bone == S.Jaw) (p, q) = (Dropped(p), open * q); c.Egg(bone, Out(p), new Vector3(a, b, d) * W, soft * W, behind, q, cut); } }
        void Rod(Vector3 a, Vector3 b, float ra, float rb, float soft = .010f, int bone = S.Skull, bool cut = false) { for (int s = a.X == 0 && b.X == 0 ? 1 : 0; s < 2; s++) { int side = s; Vector3 P(Vector3 v) => Out(bone == S.Jaw ? Dropped(Side(v, side)) : Side(v, side)); c.Rod(bone, P(a), P(b), ra * W, rb * W, soft * W, behind, cut: cut); } }

        // A high bald skull, long to the back, with hollow temples.
        Egg(0, .030f, .022f, .0640f, .0620f, .0800f, .02f); Egg(0, .040f, -.016f, .0560f, .0480f, .0480f, .025f); Egg(0, .002f, .030f, .0580f, .0500f, .0580f, .03f); Egg(0, .000f, -.020f, .0500f, .0420f, .0420f, .02f); Egg(.0660f, .0220f, -.0200f, .0150f, .0200f, .0240f, .016f, cut: true);
        // Heavy brows over deep eyes, a sharp bone in the cheek, and hollows under it.
        Rod(new(.0060f, .0300f, -.0600f), new(.0300f, .0345f, -.0600f), .0070f, .0092f, .012f); Rod(new(.0300f, .0345f, -.0600f), new(.0560f, .0230f, -.0330f), .0092f, .0070f, .014f); Rod(new(.0290f, -.0130f, -.0560f), new(.0560f, -.0060f, -.0260f), .0085f, .0095f, .012f); Egg(.0560f, -.0330f, -.0220f, .0140f, .0190f, .0200f, .014f, cut: true);
        // Where the horn begins the skin swells round it, and behind its corner lies a fold that is naked and soft.
        Egg(0, .0020f, -.0560f, .0300f, .0220f, .0200f, .014f); Egg(0, -.0180f, -.0480f, .0330f, .0180f, .0230f, .012f); Rod(new(.0275f, -.0220f, -.0520f), new(.0350f, -.0330f, -.0300f), .0050f, .0060f, .008f); Egg(0, -.0460f, -.0330f, .0290f, .0130f, .0300f, .012f, S.Jaw); Rod(new(.0240f, -.0480f, -.0420f), new(.0480f, -.0360f, .0060f), .0085f, .0110f, .014f, S.Jaw);
        Egg(0, -.0340f, -.0520f, .0245f, .0055f, .0330f, .003f, cut: true);
        // The holes of the eyes, looking a little to the side as those of a bird do, with a rim and two heavy bags.
        var turned = Quaternion.CreateFromAxisAngle(Vector3.UnitY, -Turned); Egg(.0365f, .0125f, -.0660f, .0142f, .0112f, .0160f, .008f, turn: turned, cut: true);
        for (int i = 0; i < 12; i++) { Vector3 R(int k) { var (sin, cos) = SinCos(k / 12f * Tau); return Eye + Vector3.Transform(new Vector3(cos * .0148f, sin * .0122f - .0004f, -.0078f + .0034f * Abs(cos) * (cos > 0 ? 1.5f : .3f)), turned); } float r = .0030f + .0016f * Max(0, -Sin((i + .5f) / 12f * Tau)); Rod(R(i), R(i + 1), r, r, .005f); }
        Rod(new(.0230f, -.0080f, -.0640f), new(.0510f, -.0040f, -.0440f), .0032f, .0032f, .006f); Rod(new(.0270f, -.0150f, -.0610f), new(.0520f, -.0120f, -.0420f), .0026f, .0028f, .006f);
        // An ear is a hole with a rim, half grown over.
        Egg(.0600f, -.0020f, .0200f, .0100f, .0150f, .0110f, .006f); Egg(.0690f, -.0020f, .0180f, .0060f, .0080f, .0055f, .003f, cut: true);
        Egg(.0340f, -.0420f, .0100f, .0240f, .0260f, .0240f, .016f, S.Neck);
        // The neck is thin, and two cords stand out in it.
        c.Rod(S.Neck, Out(new(0, -.010f, .040f)), B.Top + new Vector3(0, .03f, .000f), .0440f, .0560f, .03f, down).Rod(S.Neck, B.Top + new Vector3(0, .03f, .000f), B.Top + new Vector3(0, -.05f, .01f), .0560f, .0800f, .03f, down).Rod(S.Neck, Out(new(0, -.055f, -.004f)), B.Top + new Vector3(0, .000f, -.050f), .0200f, .0240f, .02f, down);
        for (int s = 0; s < 2; s++) c.Rod(S.Neck, Out(Side(new(.030f, -.036f, .020f), s)), B.Top + Side(new(.018f, -.010f, -.070f), s), .0085f, .0075f, .008f, down);

        c.Relief = (at, d) =>
        {
            if (Abs(d) > .016f) return d; var q = In(at); float x = Abs(q.X), skin = Smooth(.016f, .002f, Abs(d)), front = Smooth(.0f, -.030f, q.Z);
            float bend = q.Y - 5f * x * x + .0050f * (At(q * 40) - .5f); d += skin * front * .0015f * Smooth(.044f, .050f, q.Y) * Smooth(.084f, .066f, q.Y) * Smooth(.054f, .034f, x) * Pow(.5f + .5f * Cos(bend * 700), 3); d += skin * front * .0018f * (Hill(x - .0070f, .0019f) + .6f * Hill(x, .0016f)) * Smooth(.016f, .024f, q.Y) * Smooth(.050f, .038f, q.Y);
            var eye = new Vector2(x - .0540f, q.Y - .0120f); float far = eye.Length(), way = Atan2(eye.Y, eye.X); d += skin * .0012f * Smooth(.002f, .008f, far) * Smooth(.032f, .014f, far) * Smooth(1.5f, .8f, Abs(way + .10f)) * Pow(.5f + .5f * Cos(way * 9 + 2 * At(q * 60)), 2);
            // Rings round a neck that has turned after everything that moved.
            float neck = Smooth(-.050f, -.080f, q.Y + .3f * Max(0, q.Z)); d += skin * .0020f * neck * Pow(.5f + .5f * Cos(at.Y * 330 + 5 * At(at * 22)), 3); return d + skin * .0018f * (At(q * 46) - .5f) + skin * .0012f * (At(q * 110) - .5f);
        };
        return c;
    }

    public static Hold Holds(Clay head, Vector3 at)
    {
        var q = In(at); if (q.Z > .012f || q.Y > -.024f) return head.At(at, .012f).Hold; float jaw = Smooth(-.031f, -.040f, q.Y + .10f * q.Z + .003f) * Smooth(.014f, -.020f, q.Z), throat = Smooth(-.056f, -.080f, q.Y); return new(S.Skull, (1 - jaw) * (1 - throat), S.Jaw, jaw * (1 - throat), S.Neck, throat);
    }

    /// <summary>The upper edge of the horn, its lower one and half its width, from the root (0) to the point (1). It bends down at the end and is chipped where three hundred years of arguments have used it.</summary>
    private static (float Up, float Low, float Wide, float Z) Horned(float t)
    {
        float up = .0150f - .0060f * t - .0620f * Pow(t, 2.7f), low = -.0330f + .0050f * Sin(t * PI) - .0190f * Pow(t, 5) + .0011f * (At(new Vector3(t * 34, 3, 1)) - .5f) * Smooth(.12f, .3f, t); return (up, Min(low, up - .0006f), .0275f * Pow(Max(0, 1 - t), .72f) + .0010f, -.0480f - Beak * t + .010f * Pow(t, 6));
    }
    public static void Parts(Flesh flesh, float fine)
    {
        int F(int n) => Math.Max(5, (int)(n / fine));
        flesh.Sheet(F(56), F(46), true, (u, v) =>
        {
            float t = Pow(v, .85f); var (up, low, wide, z) = Horned(t); Vector3 q;
            if (u < .70f) { float a = PI * u / .70f; var (sin, cos) = SinCos(a); q = new(wide * Sign(cos) * Pow(Abs(cos), .80f), low + (up - low) * Pow(sin, 1.10f), z); }
            else { float k = (u - .70f) / .30f * 2 - 1; q = new(wide * k * .97f, low + (up - low) * .34f * (1 - k * k) * Smooth(1, .8f, t), z); }
            // Two holes under the bristles, and long shallow scratches.
            float hole = Hill((new Vector2(q.Z + .066f, q.Y - .0010f) * new Vector2(.6f, 1)).Length(), .0042f); q.X *= 1 - .22f * hole; q.X += .0006f * (At(q * 70) - .5f); return Out(q);
        }, (_, v) => new(S.Skull, 1), (u, v) => { float edge = u < .70f ? Smooth(.10f, 0, Min(u, .70f - u) / .70f) : 1; return new(.10f + .85f * v, u < .70f ? .45f + .55f * Smooth(0, .10f, v) : .15f, Horn, edge); }, new(.09f, .19f), true);
        flesh.Sheet(F(44), F(36), true, (u, v) =>
        {
            float t = v; var (_, low, wide, z) = Horned(t * .955f); float deep = .0175f * Pow(1 - t, .60f) + .0006f; wide *= .93f; low -= .0006f; Vector3 q;
            if (u < .66f) { var (sin, cos) = SinCos(PI * u / .66f); q = new(wide * Sign(cos) * Pow(Abs(cos), .85f), low - deep * Pow(sin, .9f), z); } else { float k = (u - .66f) / .34f * 2 - 1; q = new(wide * k * .95f, low - deep * .45f * (1 - k * k), z); }
            return Out(Dropped(q));
        }, (_, _) => new(S.Jaw, 1), (u, v) => new(.10f + .75f * v, u < .66f ? .85f : .15f, Horn, u < .66f ? Smooth(.10f, 0, Min(u, .66f - u) / .66f) : 1), new(.08f, .18f), false);
        flesh.Sheet(F(16), F(16), true, (u, v) => { var (n, c) = SinCos(u * Tau); float w = Pow(Sin(Min(1, v * .96f + .04f) * PI * .94f), .5f); return Out(Dropped(new(c * .0110f * w * (1 - .6f * v), -.0385f + n * .0030f * w + .004f * v, -.030f - v * .105f))); }, (_, _) => new(S.Jaw, 1), (u, v) => new(v, Smooth(-.6f, .8f, Sin(u * Tau)), Tongue, 0), new(.05f, .10f), true);
        var turned = Quaternion.CreateFromAxisAngle(Vector3.UnitY, -Turned);
        for (int s = 0; s < 2; s++)
        {
            int side = s; Vector3 P(Vector3 v) => Out(Side(Eye + Vector3.Transform(v, turned), side));
            flesh.Sheet(F(40), F(26), true, (u, v) => { var (a, b) = SinCos((side == 1 ? -u : u) * Tau); var (r, z) = SinCos(PI * v * (.35f + .65f * v)); float bulge = 1 + .07f * Smooth(.55f, .10f, v * (.35f + .65f * v) * PI); return P(new Vector3(b * r, a * r, -z) * EyeSize * bulge); }, (_, _) => new(S.Eye + side, 1), (u, v) => { var (a, b) = SinCos((side == 1 ? -u : u) * Tau); var (r, z) = SinCos(PI * v * (.35f + .65f * v)); return new(b * r * .5f + .5f, a * r * .5f + .5f, EyeBall, z); }, new(.04f, .04f), side == 1);
            for (int l = 0; l < 2; l++)
            {
                int low = l; flesh.Sheet(F(26), F(12), false, (u, v) => { var (sin, cos) = SinCos(PI * (u * 1.02f - .01f)); var (up, front) = SinCos(v * PI * .62f); float thick = 1.045f + .070f * Smooth(0, .20f, v) - .03f * Smooth(.4f, 1, v) + .016f * Hill(v - .36f, .05f) - .016f * Hill(v - .50f, .05f); return P(new Vector3(cos * 1.05f, sin * up * (low == 0 ? 1 : -1), -sin * front) * EyeSize * thick); }, (_, _) => new(S.Lid + side * 2 + low, 1), (u, v) => new(.55f, .55f + .45f * Smooth(0, .25f, v), Skin, 0), new(.03f, .02f), low == 0 == (side == 1));
            }
        }
    }

    /// <summary>What still grows on the head: bristles over the root of the beak, long white feathers as brows, and a thin beard of them under the chin.</summary>
    public static void Tufts(Flesh plumes, float fine)
    {
        var dice = new Random(31); float R(float a, float b) => a + (b - a) * dice.NextSingle(); int Few(int n) => Math.Max(2, (int)(n / fine));
        for (int s = 0; s < 2; s++)
        {
            Vector3 M(Vector3 v) => Side(v, s); Vector3 P(Vector3 v) => Out(M(v));
            for (int i = 0; i < Few(26); i++) { float a = R(-.1f, 1.45f), w = .0245f; var root = P(new(w * Cos(a) + .002f, -.010f + .024f * Sin(a), R(-.044f, -.056f))); var way = M(Vector3.Normalize(new(.10f * Cos(a), .05f + .16f * Sin(a) - .12f, -1))); WingBody.Quill(plumes, root, way, M(Vector3.Normalize(new(Cos(a), Sin(a), .1f))), M(new(.3f, 1, 0)), R(.026f, .044f), .0046f, .5f, 0, .10f, .5f, 2, 4, _ => new(S.Skull, 1), _ => 1, 2, R(.05f, .4f), .0004f); }
            // The brows are as long as a finger, soft, and hang down over the temples.
            for (int i = 0; i < Few(110); i++) { float t = Math.Clamp(i / (Few(110) - 1f) + R(-.03f, .03f), 0, 1); var root = P(new(float.Lerp(.0120f, .0560f, t), .0350f - .013f * t * t + R(-.0035f, .0040f), float.Lerp(-.0660f, -.0360f, t))); var way = M(Vector3.Normalize(new(.55f + .4f * t, float.Lerp(.55f, .20f, t) + R(-.22f, .22f), -.55f + .20f * t + R(-.12f, .12f)))); WingBody.Quill(plumes, root, way, M(Vector3.Normalize(new(.15f, 1, -.5f))), M(Vector3.UnitX), R(.024f, .040f) + .066f * t * R(.5f, 1), R(.0032f, .0058f), .5f, 0, .75f + 1.0f * t, .3f, 2, 8, _ => new(S.Skull, 1), _ => 1, 2, .945f, .0002f); }
        }
        for (int i = 0; i < Few(120); i++) { float x = R(-.017f, .017f); var root = Out(Dropped(new(x, -.0560f + .2f * Abs(x), R(-.060f, -.018f)))); var way = Vector3.Normalize(new Vector3(x * 7, -1, R(-.30f, .05f))); WingBody.Quill(plumes, root, way, Vector3.Normalize(new(x * 20, .1f, -1)), Vector3.UnitX, R(.07f, .14f) * (1 - 14 * Abs(x) * .5f), .0050f, .5f, 0, -.18f, .4f, 2, 7, t => new(S.Jaw, 1 - .55f * t, S.Neck, .55f * t), _ => 1, 2, .945f, .0004f); }
    }
}
