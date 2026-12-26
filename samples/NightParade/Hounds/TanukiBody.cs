using System.Numerics;
using Mantis.Rendering;
using static System.MathF;
using static MantisProject.Hounds.FoxBody;
using static MantisProject.Hounds.Grain;

namespace MantisProject.Hounds;

using Bone = Mantis.Rendering.Bone;

/// <summary>
/// A tanuki in autumn, when it is as wide as it is long. It has the bones of <see cref="FoxBody"/> and moves by them, and everything on them is its own: a drum of a belly, short dark legs, a mask, round ears.
/// Art/hounds/bake.cs casts it. It looks north (-Z).
/// </summary>
internal static class TanukiBody
{
    public static readonly Vector3 Nose = Short(FoxBody.Nose);
    private static Vector3 Side(Vector3 v, int side) => DogBody.Side(v, side);
    private static float Roll(int i, int k) => Mantis.Core.SeededNoise.At(i, k);
    /// <summary>The muzzle is a fox's, pushed in by a fifth. Long is the way back.</summary>
    private static Vector3 Short(Vector3 p) => p.Z < -.36f ? p with { Z = -.36f + (p.Z + .36f) * .80f } : p; private static Vector3 Long(Vector3 p) => p.Z < -.36f ? p with { Z = -.36f + (p.Z + .36f) / .80f } : p;
    public static readonly Frame Frame = new([.. FoxBody.Frame.Rest], At, p => OnTail(p) ? 1.05f : OnHead(p) ? .34f : .50f, p => p);

    // ---------------------------------------------------------------- the clay

    private static readonly Vector3 Back = Vector3.Normalize(new(0, -.30f, 1)), Down = Vector3.Normalize(new(0, -1, .25f));
    private static Clay Trunk()
    {
        var c = new Clay { Loose = p => p.Z > .262f ? .026f : float.Lerp(.012f, .036f, Smooth(.19f, .30f, p.Y)) };
        // Under the hair it is fat as well. That is the drum.
        c.Egg(Pelvis, new(0, .272f, .176f), new(.124f, .118f, .116f), .06f, Back).Rod(Loin, new(0, .262f, .130f), new(0, .238f, .040f), .134f, .158f, .98f, .06f, Back).Rod(Waist, new(0, .238f, .030f), new(0, .246f, -.060f), .160f, .108f, .98f, .06f, Back)
         .Egg(Chest, new(0, .266f, -.110f), new(.086f, .098f, .100f), .06f, Back).Rod(Neck, new(0, .326f, -.165f), new(0, .430f, -.244f), .092f, .078f, 1, .05f, Back);
        // A short thick tail. The last bone has nothing on it.
        for (int k = 0; k < 4; k++) { var to = k == 3 ? Vector3.Lerp(Tails[3], Tails[4], .35f) : Tails[k + 1]; c.Rod(Tail + k, Tails[k], to, .0480f + .0130f * Min(k, 2), .0600f + .0110f * Min(k, 2) - (k == 3 ? .010f : 0), 1, .022f, Vector3.Normalize(to - Tails[k])); }
        for (int s = 0; s < 2; s++)
        {
            Vector3 A(int k) => Side(Fores[k], s); Vector3 L(int k) => Side(Legs[k], s); int arm = Arm + s * 4, leg = Leg + s * 4;
            c.Egg(Chest, Side(new(.028f, .322f, -.138f), s), new(.019f, .040f, .036f), .030f, Down).Egg(Chest, Side(new(.040f, .276f, -.134f), s), new(.022f, .046f, .036f), .030f, Down).Rod(arm, Vector3.Lerp(A(0), A(1), .55f), A(1), .0400f, .0330f, .90f, .024f, Down).Rod(arm + 1, A(1), A(2), .0310f, .0225f, .95f, .014f, Down)
             .Egg(Pelvis, Side(new(.040f, .270f, .176f), s), new(.025f, .064f, .058f), .040f, Down).Rod(leg, Vector3.Lerp(L(0), L(1), .45f), L(1), .048f, .0320f, .80f, .034f, Down).Rod(leg + 1, L(1), L(2), .0300f, .0170f, .86f, .020f, Down).Rod(leg + 2, L(2), Vector3.Lerp(L(2), L(3), .8f), .0165f, .0155f, 1, .012f, Down);
        }
        return c;
    }
    private static Clay Paws()
    {
        var c = new Clay { Loose = _ => .008f };
        for (int s = 0; s < 2; s++) foreach (bool fore in (bool[])[true, false])
        {
            Vector3 J(int k) => Side(fore ? Fores[k] : Legs[k], s); int b = (fore ? Arm : Leg) + s * 4; float to = s == 0 ? -1 : 1, big = fore ? 1.42f : 1.36f; var flow = -Vector3.UnitZ;
            if (fore) c.Rod(b + 1, Vector3.Lerp(J(1), J(2), .78f), J(2), .0175f, .0165f, 1, .010f, Down).Rod(b + 2, J(2), J(3), .0160f, .0160f, 1.1f, .012f, Down); else c.Rod(b + 2, Vector3.Lerp(J(2), J(3), .45f), J(3), .0155f, .0158f, 1.1f, .012f, Down);
            c.Egg(b + 3, Vector3.Lerp(J(3), J(4), .35f) + new Vector3(0, .001f, 0), new Vector3(.0136f, .0110f, .0180f) * big, .012f, flow);
            for (int t = 0; t < 4; t++) { float a = (t - 1.5f) / 1.5f; c.Egg(b + 3, J(4) + new Vector3(a * .0108f * big + to * .0008f, -.0004f, .0080f * a * a), new Vector3(.0056f, .0078f, .0115f) * big, .0034f, flow); }
        }
        return c;
    }
    private static Clay Head()
    {
        var c = new Clay { Loose = _ => .013f }; var flow = Vector3.UnitZ;
        // A round skull, a short muzzle, and cheeks that are wider than the shoulders of a cat.
        c.Rod(Neck, new(0, .385f, -.200f), new(0, .446f, -.256f), .086f, .074f, 1, .04f, Back).Egg(Skull, new(0, .4740f, -.2900f), new(.0640f, .0440f, .0560f), .024f, flow).Rod(Skull, new(0, .4790f, -.3240f), new(0, .4640f, -.3600f), .0300f, .0200f, 1.08f, .022f, flow).Rod(Skull, new(0, .4620f, -.3560f), Short(new(0, .4550f, -.4110f)), .0190f, .0125f, 1.02f, .014f, flow);
        for (int e = 0; e < 2; e++)
        {
            Vector3 S(float x, float y, float z) => Side(new(x, y, z), e); float to = e == 0 ? -1 : 1;
            c.Egg(Skull, S(.0500f, .4500f, -.2820f), new(.0360f, .0330f, .0360f), .026f, Vector3.Normalize(new(to * .7f, -.35f, 1))).Rod(Skull, S(.0100f, .4500f, -.3540f), S(.0068f, .4488f, -.3965f), .0125f, .0090f, 1, .010f, Vector3.Normalize(new(to * .4f, -.2f, 1)))
             .Rod(Skull, S(.0120f, .4880f, -.3490f), S(.0310f, .4905f, -.3230f), .0052f, .0060f, 1, .012f, flow).Rod(Skull, S(.0165f, .4640f, -.3520f), S(.0330f, .4680f, -.3260f), .0056f, .0080f, 1, .012f, flow);
        }
        c.Egg(Skull, Nose - new Vector3(0, 0, -.0030f), new(.0092f, .0074f, .0074f), .004f, flow);
        for (int e = 0; e < 2; e++) c.Cut(Side(EyeAt + new Vector3(.001f, 0, -.003f), e), Side(EyeAt + new Vector3(.010f, .002f, -.013f), e), .0084f, .0104f, .005f)
             // The line of its mouth turns up at the end, whatever it has done.
             .Cut(Short(Side(new(.0030f, .4440f, -.4220f), e)), Short(Side(new(.0145f, .4420f, -.3860f), e)), .0014f, .0014f, .003f).Cut(Short(Side(new(.0145f, .4420f, -.3860f), e)), Side(new(.0300f, .4450f, -.3380f), e), .0014f, .0009f, .003f).Cut(Short(Side(new(.0045f, .4558f, -.4320f), e)), Short(Side(new(.0085f, .4568f, -.4260f), e)), .0015f, .0011f, .0016f);
        c.Cut(Short(new(0, .4530f, -.4320f)), Short(new(0, .4440f, -.4230f)), .0009f, .0009f, .0025f);
        return c;
    }
    private static Clay Chops()
    {
        var c = new Clay { Loose = _ => .012f }; var flow = Vector3.Normalize(new(0, -.3f, 1));
        c.Rod(Jaw, new(0, .4340f, -.3060f), Short(new(0, .4385f, -.3980f)), .0180f, .0092f, 1.05f, .012f, flow); for (int e = 0; e < 2; e++) c.Rod(Jaw, Side(new(.0135f, .4385f, -.3050f), e), Short(Side(new(.0050f, .4380f, -.3960f), e)), .0125f, .0072f, 1, .012f, flow);
        return c;
    }

    // ---------------------------------------------------------------- the coat

    private static float Snub(Vector3 p) => ((p - Nose) / new Vector3(.0082f, .0070f, .0095f)).Length();
    private static bool OnTail(Vector3 p) => p.Z > .268f && p.Y > .175f;
    private static float FromPaws(Vector3 p) => Min(Max(0, p.Y - .062f) + Max(0, p.Z + .02f) * 9, Max(0, p.Y - .062f) + Max(0, .13f - p.Z) * 9);
    private static bool OnHead(Vector3 p) => p.Z < -.246f && p.Y > .375f;
    private static float Fur(Vector3 p, Vector3 n)
    {
        if (OnHead(p))
        {
            float eye = Vector3.Distance(p, Side(EyeAt, p.X > 0 ? 1 : 0)), cheek = Smooth(-.335f, -.290f, p.Z) * Smooth(.492f, .462f, p.Y);
            return (.0042f + .0075f * Smooth(-.350f, -.285f, p.Z) + .0400f * cheek * Max(Smooth(.010f, .034f, Abs(p.X)), Smooth(.440f, .415f, p.Y)) + .0190f * Smooth(-.290f, -.250f, p.Z)) * Smooth(1.05f, 1.35f, Snub(p)) * Smooth(.0108f, .0130f, eye);
        }
        if (OnTail(p)) return .040f + .030f * Smooth(.262f, .33f, p.Z);
        // The belly is short, because it is beaten so often.
        float leg = Smooth(.10f, .20f, p.Y), ruff = Smooth(-.10f, -.19f, p.Z) * Smooth(.24f, .33f, p.Y) * .020f, belly = Smooth(-.35f, -.85f, n.Y) * Smooth(.12f, .18f, p.Y) * .016f; return float.Lerp(p.Y < .05f ? .0060f : .0110f, .0380f, leg) + ruff - belly;
    }

    public static readonly (string Name, DogBody.Detail Detail)[] Levels =
    [
        ("near", new(.0125f, .0045f, .0135f, .0052f, .0060f, 9, 6500, .0012f)),
        ("middle", new(.0180f, .0090f, .0200f, .0095f, .0110f, 6, 1800, .0024f, 2)),
        ("shade", new(.0230f, .0160f, .0230f, .0140f, 0, 0, 0, 0, 2))
    ];

    /// <summary>A round ear, from its root (v 0) to its rim.</summary>
    private static Vector3 Shell(int side, float u, float v, int inside)
    {
        float x = u * 2 - 1, half = .0360f * Sqrt(Max(0, 1 - v * v)) + .0008f, cup = (1 - x * x) * .0150f * (1 - .60f * v) - (inside == 1 ? .0011f : 0);
        var p = new Vector3(x * half, -.016f + v * .0560f - x * x * .005f * (1 - v), cup); return Side(EarAt + Vector3.Transform(p, Quaternion.CreateFromYawPitchRoll(-.40f, -.08f, -.34f)), side);
    }

    public static SkinPart[] Cast(DogBody.Detail d)
    {
        var trunk = Trunk(); var head = Head(); var chops = Chops(); var paws = Paws(); var body = new Flesh { At = At, Thin = d.Thin }; bool shade = d.Shells == 0; const float collar = -.232f;
        bool Body(Vector3 p) => (p.Z > collar - .030f || p.Y < .400f) && FromPaws(p) > .003f; bool Front(Vector3 p) => p.Z < collar + .014f && p.Y > .365f;
        var hide = trunk.Skin(shade ? d.Cell : d.Coat, p => (p.Z > collar - .036f || p.Y < .404f) && FromPaws(p) > 0); var face = head.Skin(d.Face, Front); var chin = chops.Skin(d.Face); var foot = paws.Skin(d.Paw);
        // The shade has no hair, so its skin stands where the hair would end.
        body.Clay(trunk, shade ? Puffed(hide) : Deep(hide, .0014f), (_, _) => new(0, 0, 0, 1)); body.Clay(paws, Deep(foot, .0005f), (p, n) => new(0, 0, p.Y < .007f && n.Y < -.5f ? 1 : 0, .45f + .55f * Smooth(.001f, .010f, p.Y)));
        body.Clay(head, Deep(face, shade ? 0 : .0005f), (p, _) =>
        {
            float eye = Vector3.Distance(p, Side(EyeAt, p.X > 0 ? 1 : 0)), nose = Snub(p), lip = Smooth(.0006f, .0030f, Mouth(p)); return new(0, 0, nose < 1.10f ? 1 : 0, (nose < 1.10f ? 1 : (.25f + .75f * lip)) * (.25f + .75f * Smooth(.0100f, .0128f, eye)));
        }, p => new(p.X, p.Y + p.Z * .7f));
        body.Clay(chops, Deep(chin, .0005f), (p, n) => new(0, 0, n.Y > .55f && Abs(p.X) < .016f && p.Z < -.310f ? 5 : 0, 1));
        if (!shade)
        {
            var tongue = new Clay(); tongue.Rod(Jaw, new(0, .4440f, -.3200f), Short(new(0, .4445f, -.3960f)), .0070f, .0050f, 1.25f, .004f); body.Clay(tongue, tongue.Skin(.0030f), (_, _) => new(0, 0, 3, 1));
            for (int i = 0; i < 4; i++) { bool under = i >= 2; float to = i % 2 == 0 ? -1 : 1, long_ = under ? .0060f : .0085f; var at = Short(new Vector3(to * (under ? .0058f : .0074f), under ? .4425f : .4450f, under ? -.3960f : -.4000f)); float down = under ? 1 : -1; body.Sheet(7, 4, true, (u, v) => { var (sn, cs) = SinCos(u * Tau); return at + new Vector3(cs * .0016f * (1 - v), down * long_ * v, sn * .0016f * (1 - v) + .0020f * v * v); }, (_, _) => new(under ? Jaw : Skull, 1), (_, _, _) => new(0, 0, 4, 1), under); }
        }
        if (shade) return [body.Part("body", null!)];
        for (int s = 0; s < 2; s++)
        {
            int side = s; float to = s == 0 ? -1 : 1; var eye = Side(EyeAt, side); var out_ = Vector3.Normalize(new Vector3(to * .74f, .12f, -1)); var x = Vector3.Normalize(Vector3.Cross(Vector3.UnitY, out_)); var y = Vector3.Cross(out_, x);
            body.Sheet(24, 16, true, (u, v) => { var (sn, cs) = SinCos(-u * Tau); var (b, a) = SinCos(v * PI); return eye + (x * cs * b + y * sn * b + out_ * a) * EyeSize; }, (_, _) => new(Eye + side, 1), (u, v, p) => new(Vector3.Dot(p - eye, x) / EyeSize * .5f + .5f, Vector3.Dot(p - eye, y) / EyeSize * .5f + .5f, 2, Vector3.Dot(p - eye, out_) > 0 ? 1 : 0));
            body.Sheet(32, 6, true, (u, v) =>
            {
                // Round, and always a little surprised.
                var (sn, cs) = SinCos(u * Tau * -to); float ex = .0098f * cs, ey = (sn > 0 ? .0078f : .0064f) * sn * (1 - .20f * cs * cs) + .10f * ex * (x.X * to > 0 ? 1 : -1), wide = 1 + v * .62f; var flat = x * ex * wide + y * ey * wide; float r = EyeSize * 1.04f; var on = eye + flat + out_ * Sqrt(Max(0, r * r - flat.LengthSquared() * (1 - v * .6f)));
                if (v < .01f) return on; var skinned = head.Onto(on); var lid = Vector3.Lerp(on + out_ * .0006f * Sin(v * PI), skinned - out_ * .0004f, Smooth(.3f, 1, v)) - eye; float deep = lid.Length() / (EyeSize * 1.05f); return eye + (deep < 1 ? lid / deep : lid);
            }, (_, _) => new(Skull, 1), (u, v, p) => new(0, 0, 0, .02f + .28f * Smooth(.30f, .7f, v) + .70f * Smooth(.55f, 1, v)), false);
            body.Sheet(18, 12, false, (u, v) => { var (sn, cs) = SinCos(PI * u); var (up, flat) = SinCos(v * PI * .92f); return eye + (x * cs * flat * to + y * up + out_ * sn * flat) * EyeSize * 1.025f; }, (_, _) => new(Lid + side, 1), (u, v, p) => new(0, 0, 0, .15f + .75f * Smooth(.02f, .16f, v)), side == 1);
            for (int f = 0; f < 2; f++) { int inner = f; body.Sheet(16, 18, false, (u, v) => Shell(side, u, v, inner), (_, _) => new(Ear + side, 1), (u, v, p) => new(0, 0, inner == 0 ? 0 : 9, inner == 0 ? 1 : .35f + .65f * Smooth(0, .35f, v)), (side == 0) != (inner == 0)); }
        }
        return [body.Part("body", null!), Pelt("coat", trunk, trunk.Skin(d.Coat, Body)), Pelt("paws", paws, foot), Pelt("face", head, head.Skin(d.FaceFur, p => p.Z < collar + .016f && p.Y > .365f)), Pelt("chin", chops, chops.Skin(d.FaceFur)), Hairs()];

        static float Mouth(Vector3 p) { p = Long(p); float x = Abs(p.X); return p.Z > -.334f ? 1 : Min(Abs(p.Y - (p.Z < -.386f ? float.Lerp(.4440f, .4420f, Smooth(-.422f, -.386f, p.Z)) : float.Lerp(.4420f, .4450f, Smooth(-.386f, -.338f, p.Z)))), p.Z < -.418f && p.Y is > .442f and < .453f ? x : 1); }
        static Hide Deep(Hide h, float by) => new([.. h.At.Select((p, i) => p - h.Normal[i] * by)], h.Normal, h.Faces);
        static Hide Puffed(Hide h) => new([.. h.At.Select((p, i) => p + h.Normal[i] * Fur(p, h.Normal[i]) * .42f)], h.Normal, h.Faces);
        static Vector3 Lie(Vector3 p, Vector3 n, Vector3 flow)
        {
            // On the face the hair runs away from the nose.
            if (OnHead(p)) flow = p - new Vector3(0, .462f, -.440f); var lie = flow - n * Vector3.Dot(flow, n); return lie.LengthSquared() < 1e-9f ? default : Vector3.Normalize(lie) * (OnTail(p) ? .62f : .84f);
        }
        SkinPart Pelt(string name, Clay clay, Hide on)
        {
            var from = new Flesh { At = At }; var v = new Vertex[on.At.Length]; var weights = new SkinWeights[v.Length];
            for (int i = 0; i < v.Length; i++) { var (p, n) = (on.At[i], on.Normal[i]); var (hold, flow) = clay.At(p); weights[i] = from.Weigh(hold); float l = name == "chin" ? .0040f * Smooth(.4420f, .4390f, p.Y) + .010f * Smooth(-.340f, -.300f, p.Z) : name == "paws" ? (.0046f * Smooth(.000f, .010f, p.Y)) + .0022f * Smooth(.04f, .07f, p.Y) : Fur(p, n) * (name == "face" ? Smooth(.0004f, .0030f, Mouth(p)) : 1); v[i] = new(p, n, new(0, 0, 1, Min(1, l * (.80f + .4f * Cloud(p * 34)) / DogCoat.Longest)), DogCoat.Flat(Lie(p, n, flow), n)); }
            return from.Part(name, new Mesh(v, on.Faces), weights);
        }
        SkinPart Hairs()
        {
            var from = new Flesh { At = At }; var points = new List<Vertex>(); var holds = new List<SkinWeights>();
            // x and y of the color stay free for the paint. Whiskers say so with y at 1.
            void One(Vector3 a, Vector3 b, Vector3 c, Vector3 n, float dice, float width, Hold hold, float dark = 0, float white = 0) { var w = from.Weigh(hold); foreach (var p in (Vector3[])[a, b, c]) { points.Add(new(p, n, new(white, dark, dice, width / DogCoat.Widest), default)); holds.Add(w); } }
            foreach (var (clay, on, many) in ((Clay, Hide, int)[])[(trunk, hide, d.Hairs * 5 / 6), (head, face, d.Hairs / 6)])
                foreach (var root in HairStrands.Scatter(new Mesh([.. on.At.Select((p, i) => new Vertex(p, on.Normal[i], Vector4.One, default))], on.Faces), many))
                {
                    var p = root.Position; var n = Vector3.Normalize(root.Normal); float dice = root.Random, length = Min(Fur(p, n), OnTail(p) ? 1 : .037f) * (1.05f + .50f * dice); if (length < .0045f || p.Y < .09f) continue; var (hold, flow) = clay.At(p); var lie = Lie(p, n, flow); if (lie == default) continue; lie = Vector3.Normalize(lie + Vector3.Cross(n, lie) * (dice * 7.3f % 1 - .5f) * 1.1f); float up = OnTail(p) ? .56f : .40f;
                    One(p - n * .001f, p + lie * length * .48f + n * length * up * .8f, p + lie * length * .95f + n * length * (up + .15f * (dice * 3.1f % 1)), n, dice * 17.3f % 1, d.Width, hold);
                }
            for (int s = 0; s < 2; s++) for (int i = 0; i < 20; i++)
            {
                int row = i % 4, at = i / 4; float dice = Roll(i, 7), to = s == 0 ? -1 : 1; var p = head.Onto(Short(Side(new(.0125f + .0014f * at, .4475f + .0026f * row, -.4020f + .0060f * at), s))); var way = Vector3.Normalize(new Vector3(to, -.22f + .13f * row, .05f + .16f * at)); float length = .046f + .034f * dice;
                One(p, p + way * length * .55f + new Vector3(0, .002f, 0), p + way * length + new Vector3(0, -.010f - .006f * dice, .006f), Vector3.UnitY, .9f, d.Width * .50f, new(Skull, 1), 1);
            }
            // Pale tufts in the ears, and a soft edge.
            for (int s = 0; s < 2; s++) for (int i = 0; i < d.Hairs / 9; i++) { float to = s == 0 ? -1 : 1, u = Roll(i, 1), v = Roll(i, 2) * .94f; bool deep = i % 3 == 0; if (deep) (u, v) = (.05f + .42f * u, .04f + .50f * v); var p = Shell(s, u, v, deep ? 1 : 0); var up = Vector3.Normalize(Shell(s, u, Min(1, v + .05f), 0) - Shell(s, u, v, 0)); var way = deep ? Vector3.Normalize(up + new Vector3(to * .55f, 0, -.40f)) : Vector3.Normalize(up + new Vector3(to * .10f, 0, .22f)); float l = deep ? .026f : .0085f; One(p, p + way * l * .5f, p + way * l, deep ? -Vector3.UnitZ : Vector3.UnitZ, .3f + .6f * Roll(i, 5), d.Width * (deep ? .6f : .7f), new(Ear + s, 1), 0, deep ? 1 : 0); }
            return from.Part("hairs", new Mesh([.. points], [.. Enumerable.Range(0, points.Count).Select(i => (uint)i)]), [.. holds]);
        }
    }

    // ---------------------------------------------------------------- the paint

    /// <summary>x: from straw to the brown of wet leaves. y: black.</summary>
    public static Vector2 Paint(Vector3 p)
    {
        float n = Cloud(p * 18 + new Vector3(1.7f)) - .5f, x = Abs(p.X);
        if (OnHead(p))
        {
            // The mask goes from the nose over each eye and down into the cheek. Between them and above them it is pale.
            var e = EyeAt; float down = (e.Y + .001f - p.Y), out_ = x - e.X, mask = Smooth(.0290f, .0215f, new Vector2(out_ - Max(0, down) * .55f, down * (down > 0 ? .55f : 1.35f)).Length() + n * .006f) * Smooth(.0060f, .0130f, x) * Smooth(-.225f, -.262f, p.Z);
            float ear = Smooth(.512f, .528f, p.Y) * Smooth(.018f, .030f, x), brow = Smooth(.4840f, .4920f, p.Y - .2f * x + n * .01f) * Smooth(.5130f, .5050f, p.Y) * Smooth(-.250f, -.285f, p.Z), crown = Smooth(.490f, .512f, p.Y) * (1 - brow) * .8f, back = Smooth(-.285f, -.245f, p.Z) * .75f, muzzle = Smooth(.4640f, .4560f, p.Y) * .15f;
            return new(Math.Clamp(Max(crown, back) + .25f - muzzle - .25f * brow, 0, 1), Max(ear * .85f, mask));
        }
        if (OnTail(p)) return new(.80f + n * .3f, Smooth(.420f, .470f, p.Z + n * .03f) * .9f);
        // Dark legs, a dark yoke over the shoulders, and a belly like an old drum skin.
        float legs = Smooth(.056f, .036f, Min(Off(Fores[1], Fores[2]), Off(Legs[1], Legs[2])) + n * .014f), yoke = Smooth(.085f, .055f, Abs(p.Z + .115f + (p.Y - .33f) * .3f) + n * .02f) * Smooth(.20f, .28f, p.Y) * .75f, throat = p.Z < -.15f ? Smooth(.36f, .33f, p.Y) * Smooth(.07f, .03f, x) * .6f : 0, belly = Smooth(.215f, .185f, p.Y + n * .015f) * Smooth(.150f, .125f, x) * Smooth(-.14f, -.10f, p.Z) * Smooth(.215f, .170f, p.Z);
        legs = Max(legs, Smooth(.105f, .085f, p.Y)) * (1 - Smooth(-.095f, -.070f, p.Z) * Smooth(.172f, .152f, p.Z)); /* the drum hangs between them */ float Off(Vector3 a, Vector3 b) { var q = p with { X = x }; if (q.Y < b.Y) return 0; float t = Math.Clamp(Vector3.Dot(q - a, b - a) / (b - a).LengthSquared(), 0, 1); return Vector3.Distance(q, Vector3.Lerp(a, b, t)); }
        return new(Math.Clamp(.95f + n * .4f - 1.1f * belly, 0, 1), Math.Clamp(Max(Max(legs, yoke), throat) + .22f * Smooth(.32f, .37f, p.Y), 0, 1));
    }
}
