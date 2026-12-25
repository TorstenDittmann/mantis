using System.Numerics;
using Mantis.Rendering;
using static System.MathF;
using static MantisProject.Hounds.Grain;

namespace MantisProject.Hounds;

using Bone = Mantis.Rendering.Bone;

/// <summary>
/// A cat of the village, a hand and a half high at the shoulder. Most here have a tail like a pompon, as in the prints of Kuniyoshi: people say that a cat whose tail grows long and old
/// learns to stand up and to speak. One cast serves all of them. The coat is painted when the game begins, see <see cref="Paint"/>. She looks north (-Z).
/// </summary>
internal static class CatBody
{
    public const int Pelvis = 0, Loin = 1, Waist = 2, Chest = 3, Neck = 4, Skull = 5, Jaw = 6, Ear = 7, Lid = 9, Eye = 11, Tail = 13, Arm = 18, Leg = 26, Bones = 34;

    /// <summary>The joints of the back from the rump to the nose.</summary>
    public static readonly Vector3[] Spine = [new(0, .222f, .168f), new(0, .231f, .092f), new(0, .233f, .018f), new(0, .233f, -.052f), new(0, .238f, -.118f), new(0, .284f, -.170f), new(0, .290f, -.256f)];
    public static readonly Vector3 Hinge = new(0, .2840f, -.2080f), Chin = new(0, .2760f, -.2480f), EarAt = new(.0245f, .3280f, -.1900f), EyeAt = new(.0190f, .3035f, -.2243f), Nose = new(0, .2932f, -.2555f);
    /// <summary>A long tail. A short one is the same with every piece made smaller, see <see cref="CatMotion"/>.</summary>
    public static readonly Vector3[] Tails = [new(0, .222f, .176f), new(0, .214f, .232f), new(0, .204f, .288f), new(0, .194f, .344f), new(0, .184f, .400f), new(0, .174f, .452f)];
    /// <summary>The right foreleg: shoulder, elbow, wrist, knuckles, toes. The right hind leg: hip, knee, hock, knuckles, toes.</summary>
    public static readonly Vector3[] Fores = [new(.034f, .196f, -.104f), new(.040f, .130f, -.072f), new(.036f, .048f, -.094f), new(.036f, .017f, -.106f), new(.036f, .010f, -.130f)], Legs = [new(.034f, .206f, .140f), new(.046f, .132f, .086f), new(.042f, .066f, .182f), new(.042f, .016f, .152f), new(.042f, .010f, .124f)];
    public const float EyeSize = .0112f;
    private static Vector3 Side(Vector3 v, int side) => DogBody.Side(v, side);
    private static float Roll(int i, int k) => Mantis.Core.SeededNoise.At(i, k);

    public static readonly (Vector3 At, Quaternion Turn)[] Bind = Build();
    public static readonly Frame Frame = new([.. Bind.Select((b, i) => new Bone($"cat{i}", -1, b.At, b.Turn, Vector3.One))], At, p => p.Z < -.165f ? .30f : .36f, p => p);
    public static Matrix4x4 At(int bone) => Matrix4x4.CreateFromQuaternion(Bind[bone].Turn) * Matrix4x4.CreateTranslation(Bind[bone].At);
    private static (Vector3, Quaternion)[] Build()
    {
        var x = Vector3.UnitX; var b = new (Vector3, Quaternion)[Bones]; for (int k = 0; k < 6; k++) b[k] = DogBody.Frame(Spine[k], Spine[k + 1], x); b[Jaw] = DogBody.Frame(Hinge, Chin, x); for (int k = 0; k < 5; k++) b[Tail + k] = DogBody.Frame(Tails[k], Tails[k + 1], x);
        for (int s = 0; s < 2; s++)
        {
            b[Ear + s] = (Side(EarAt, s), Quaternion.Identity); b[Lid + s] = b[Eye + s] = (Side(EyeAt, s), Quaternion.Identity);
            for (int k = 0; k < 4; k++) { b[Arm + s * 4 + k] = DogBody.Frame(Side(Fores[k], s), Side(Fores[k + 1], s), x); b[Leg + s * 4 + k] = DogBody.Frame(Side(Legs[k], s), Side(Legs[k + 1], s), x); }
        }
        return b;
    }

    // ---------------------------------------------------------------- the clay

    private static readonly Vector3 Back = Vector3.Normalize(new(0, -.25f, 1)), Down = Vector3.Normalize(new(0, -1, .25f));
    private static Clay Trunk()
    {
        var c = new Clay { Loose = p => p.Z > .185f ? .016f : float.Lerp(.008f, .024f, Smooth(.12f, .19f, p.Y)) };
        c.Egg(Pelvis, new(0, .198f, .138f), new(.043f, .048f, .054f), .05f, Back).Rod(Loin, new(0, .196f, .100f), new(0, .190f, .030f), .046f, .048f, .98f, .05f, Back).Rod(Waist, new(0, .188f, .025f), new(0, .186f, -.040f), .049f, .050f, .96f, .05f, Back)
         .Egg(Chest, new(0, .186f, -.076f), new(.044f, .058f, .062f), .05f, Back).Rod(Neck, new(0, .222f, -.122f), new(0, .282f, -.168f), .040f, .034f, 1, .04f, Back);
        for (int k = 0; k < 5; k++) c.Rod(Tail + k, Tails[k], Tails[k + 1], .0135f - .0012f * k, .0123f - .0012f * k, 1, .012f, Vector3.UnitZ);
        for (int s = 0; s < 2; s++)
        {
            Vector3 A(int k) => Side(Fores[k], s); Vector3 L(int k) => Side(Legs[k], s); int arm = Arm + s * 4, leg = Leg + s * 4;
            // The blades of its shoulders stand above the back when it goes.
            c.Egg(Chest, Side(new(.024f, .214f, -.098f), s), new(.016f, .030f, .026f), .022f, Down).Egg(arm, Side(new(.033f, .182f, -.096f), s), new(.019f, .034f, .026f), .022f, Down).Rod(arm, A(0), A(1), .0200f, .0160f, .85f, .016f, Down).Rod(arm + 1, A(1), A(2), .0150f, .0098f, .95f, .010f, Down)
             .Egg(leg, Side(new(.032f, .176f, .124f), s), new(.021f, .046f, .042f), .030f, Down).Rod(leg, L(0), L(1), .030f, .0205f, .78f, .024f, Down).Rod(leg + 1, L(1), L(2), .0195f, .0092f, .82f, .014f, Down).Rod(leg + 2, L(2), Vector3.Lerp(L(2), L(3), .8f), .0088f, .0090f, 1, .008f, Down);
        }
        return c;
    }
    private static Clay Paws()
    {
        var c = new Clay { Loose = _ => .006f };
        for (int s = 0; s < 2; s++) foreach (bool fore in (bool[])[true, false])
        {
            Vector3 J(int k) => Side(fore ? Fores[k] : Legs[k], s); int b = (fore ? Arm : Leg) + s * 4; float to = s == 0 ? -1 : 1, big = fore ? 1.08f : 1; var flow = -Vector3.UnitZ;
            if (fore) c.Rod(b + 1, Vector3.Lerp(J(1), J(2), .72f), J(2), .0112f, .0100f, 1, .008f, Down).Rod(b + 2, J(2), J(3), .0100f, .0108f, 1.1f, .010f, Down); else c.Rod(b + 2, Vector3.Lerp(J(2), J(3), .45f), J(3), .0090f, .0104f, 1.1f, .010f, Down);
            c.Egg(b + 3, Vector3.Lerp(J(3), J(4), .35f) + new Vector3(0, .001f, 0), new Vector3(.0140f, .0105f, .0150f) * big, .010f, flow);
            for (int t = 0; t < 4; t++) { float a = (t - 1.5f) / 1.5f; c.Egg(b + 3, J(4) + new Vector3(a * .0112f * big + to * .0008f, -.0008f, .0040f * a * a), new Vector3(.0054f, .0074f, .0088f) * big, .0032f, flow); }
        }
        return c;
    }
    private static Clay Head()
    {
        var c = new Clay { Loose = _ => .010f }; var flow = Vector3.UnitZ;
        // Round as an apple, with a short muzzle and two pads for the whiskers.
        c.Rod(Neck, new(0, .235f, -.130f), new(0, .284f, -.170f), .037f, .034f, 1, .03f, Back).Egg(Skull, new(0, .3040f, -.1975f), new(.0385f, .0325f, .0410f), .02f, flow).Rod(Skull, new(0, .3110f, -.2200f), new(0, .2985f, -.2445f), .0165f, .0078f, 1.15f, .016f, flow);
        for (int e = 0; e < 2; e++)
        {
            Vector3 S(float x, float y, float z) => Side(new(x, y, z), e); float to = e == 0 ? -1 : 1;
            c.Egg(Skull, S(.0250f, .2870f, -.2050f), new(.0180f, .0190f, .0240f), .022f, Vector3.Normalize(new(to * .6f, -.3f, 1))).Egg(Skull, S(.0086f, .2838f, -.2462f), new(.0114f, .0092f, .0114f), .006f, Vector3.Normalize(new(to, -.25f, .5f)))
             .Rod(Skull, S(.0110f, .3150f, -.2310f), S(.0300f, .3150f, -.2160f), .0050f, .0055f, 1, .010f, flow).Rod(Skull, S(.0170f, .2915f, -.2330f), S(.0310f, .2940f, -.2160f), .0050f, .0070f, 1, .010f, flow);
        }
        c.Egg(Skull, Nose - new Vector3(0, 0, -.0025f), new(.0050f, .0034f, .0036f), .004f, flow);
        for (int e = 0; e < 2; e++) c.Cut(Side(EyeAt + new Vector3(.001f, 0, -.004f), e), Side(EyeAt + new Vector3(.007f, .001f, -.014f), e), .0088f, .0110f, .005f)
             // The mouth is a small anchor under the nose.
             .Cut(Side(new(.0010f, .2800f, -.2560f), e), Side(new(.0125f, .2755f, -.2470f), e), .0012f, .0012f, .003f).Cut(Side(new(.0125f, .2755f, -.2470f), e), Side(new(.0205f, .2785f, -.2350f), e), .0012f, .0007f, .003f).Cut(Side(new(.0030f, .2918f, -.2600f), e), Side(new(.0046f, .2925f, -.2570f), e), .0009f, .0007f, .0012f);
        c.Cut(new(0, .2900f, -.2600f), new(0, .2800f, -.2560f), .0008f, .0009f, .0025f);
        return c;
    }
    private static Clay Chops()
    {
        var c = new Clay { Loose = _ => .010f }; var flow = Vector3.Normalize(new(0, -.3f, 1));
        c.Rod(Jaw, new(0, .2735f, -.2120f), new(0, .2752f, -.2445f), .0125f, .0080f, 1.25f, .010f, flow); for (int e = 0; e < 2; e++) c.Rod(Jaw, Side(new(.0150f, .2760f, -.2080f), e), Side(new(.0040f, .2738f, -.2440f), e), .0090f, .0060f, 1, .010f, flow);
        return c;
    }

    // ---------------------------------------------------------------- the coat

    private static float Snub(Vector3 p) => ((p - Nose) / new Vector3(.0056f, .0040f, .0060f)).Length();
    private static bool OnTail(Vector3 p) => p.Z > .192f && p.Y > .14f;
    private static float FromPaws(Vector3 p) => Min(Max(0, p.Y - .044f) + Max(0, p.Z + .02f) * 9, Max(0, p.Y - .044f) + Max(0, .09f - p.Z) * 9);
    private static bool OnHead(Vector3 p) => p.Z < -.166f && p.Y > .235f;
    private static float Fur(Vector3 p, Vector3 n)
    {
        if (OnHead(p))
        {
            float eye = Vector3.Distance(p, Side(EyeAt, p.X > 0 ? 1 : 0)), cheek = Smooth(-.222f, -.196f, p.Z) * Smooth(.312f, .290f, p.Y);
            return (.0034f + .0034f * Smooth(-.232f, -.190f, p.Z) + .0062f * cheek + .0050f * Smooth(-.186f, -.162f, p.Z)) * Smooth(1.05f, 1.35f, Snub(p)) * Smooth(.0112f, .0126f, eye);
        }
        if (OnTail(p)) return .0125f + .0035f * Smooth(.19f, .25f, p.Z);
        float leg = Smooth(.07f, .16f, p.Y), ruff = Smooth(-.09f, -.14f, p.Z) * Smooth(.15f, .20f, p.Y) * .0040f, belly = Smooth(-.4f, -.9f, n.Y) * Smooth(.12f, .15f, p.Y) * .0035f; return float.Lerp(p.Y < .035f ? .0040f : .0054f, .0112f, leg) + ruff + belly;
    }

    public static readonly (string Name, DogBody.Detail Detail)[] Levels =
    [
        ("near", new(.0075f, .0030f, .0085f, .0036f, .0042f, 8, 9000, .00060f)),
        ("middle", new(.0130f, .0070f, .0150f, .0075f, .0085f, 5, 1500, .0018f, 2)),
        ("shade", new(.0170f, .0120f, .0170f, .0110f, 0, 0, 0, 0, 2))
    ];

    /// <summary>How the ear is bent, from its root (v 0) to its tip.</summary>
    private static Vector3 Shell(int side, float u, float v, int inside)
    {
        float x = u * 2 - 1, half = .0215f * Pow(Max(0, 1 - v), .72f) * (1 - .10f * v) + .0008f, cup = (1 - x * x) * .0085f * (1 - .55f * v) - (inside == 1 ? .0009f : 0);
        var p = new Vector3(x * half, -.008f + v * .0410f - x * x * .003f * (1 - v), cup); return Side(EarAt + Vector3.Transform(p, Quaternion.CreateFromYawPitchRoll(-.42f, -.12f, -.26f)), side);
    }

    public static SkinPart[] Cast(DogBody.Detail d)
    {
        var trunk = Trunk(); var head = Head(); var chops = Chops(); var paws = Paws(); var body = new Flesh { At = At, Thin = d.Thin }; bool shade = d.Shells == 0; const float collar = -.158f;
        bool Body(Vector3 p) => p.Z > collar - .026f && FromPaws(p) > .002f; bool Front(Vector3 p) => p.Z < collar + .010f && p.Y > .225f;
        var hide = trunk.Skin(shade ? d.Cell : d.Coat, p => p.Z > collar - .030f && FromPaws(p) > 0); var face = head.Skin(d.Face, Front); var chin = chops.Skin(d.Face); var foot = paws.Skin(d.Paw);
        body.Clay(trunk, Deep(hide, shade ? .003f : .0010f), (_, _) => new(0, 0, 0, 1)); body.Clay(paws, Deep(foot, .0004f), (p, n) => new(0, 0, p.Y < .006f && n.Y < -.5f ? 1 : 0, .45f + .55f * Smooth(.001f, .009f, p.Y)));
        body.Clay(head, Deep(face, shade ? .002f : .0004f), (p, _) =>
        {
            float eye = Vector3.Distance(p, Side(EyeAt, p.X > 0 ? 1 : 0)), nose = Snub(p), lip = Smooth(.0004f, .0022f, Mouth(p)); return new(0, 0, nose < 1.10f ? 1 : 0, (nose < 1.10f ? 1 : (.35f + .65f * lip)) * (.45f + .55f * Smooth(.0098f, .0118f, eye)));
        }, p => new(p.X, p.Y + p.Z * .7f));
        body.Clay(chops, Deep(chin, .0004f), (p, n) => new(0, 0, n.Y > .55f && Abs(p.X) < .012f && p.Z < -.215f ? 5 : 0, 1));
        if (!shade)
        {
            var tongue = new Clay(); tongue.Rod(Jaw, new(0, .2785f, -.2140f), new(0, .2800f, -.2440f), .0055f, .0045f, 1.35f, .003f); body.Clay(tongue, tongue.Skin(.0022f), (_, _) => new(0, 0, 3, 1));
            for (int i = 0; i < 4; i++) { bool under = i >= 2; float to = i % 2 == 0 ? -1 : 1, long_ = under ? .0034f : .0050f; var at = new Vector3(to * (under ? .0050f : .0068f), under ? .2790f : .2810f, under ? -.2415f : -.2435f); float down = under ? 1 : -1; body.Sheet(7, 4, true, (u, v) => { var (sn, cs) = SinCos(u * Tau); return at + new Vector3(cs * .0012f * (1 - v), down * long_ * v, sn * .0012f * (1 - v) + .0012f * v * v); }, (_, _) => new(under ? Jaw : Skull, 1), (_, _, _) => new(0, 0, 4, 1), under); }
        }
        if (shade) return [body.Part("body", null!)];
        for (int s = 0; s < 2; s++)
        {
            int side = s; float to = s == 0 ? -1 : 1; var eye = Side(EyeAt, side); var out_ = Vector3.Normalize(new Vector3(to * .46f, .05f, -1)); var x = Vector3.Normalize(Vector3.Cross(Vector3.UnitY, out_)); var y = Vector3.Cross(out_, x);
            body.Sheet(24, 16, true, (u, v) => { var (sn, cs) = SinCos(-u * Tau); var (b, a) = SinCos(v * PI); return eye + (x * cs * b + y * sn * b + out_ * a) * EyeSize; }, (_, _) => new(Eye + side, 1), (u, v, p) => new(Vector3.Dot(p - eye, x) / EyeSize * .5f + .5f, Vector3.Dot(p - eye, y) / EyeSize * .5f + .5f, 2, Vector3.Dot(p - eye, out_) > 0 ? 1 : 0));
            body.Sheet(32, 6, true, (u, v) =>
            {
                // Almost round, a little pointed toward the nose, and the outer corner stands higher.
                var (sn, cs) = SinCos(u * Tau * -to); float ex = .0088f * cs, ey = (sn > 0 ? .0058f : .0054f) * sn * (1 - .20f * cs * cs) + .20f * ex * (x.X * to > 0 ? 1 : -1), wide = 1 + v * .42f; var flat = x * ex * wide + y * ey * wide; float r = EyeSize * 1.04f; var on = eye + flat + out_ * Sqrt(Max(0, r * r - flat.LengthSquared() * (1 - v * .6f)));
                if (v < .01f) return on; var skinned = head.Onto(on); var lid = Vector3.Lerp(on + out_ * .0006f * Sin(v * PI), skinned - out_ * .0004f, Smooth(.3f, 1, v)) - eye; float deep = lid.Length() / (EyeSize * 1.05f); return eye + (deep < 1 ? lid / deep : lid);
            }, (_, _) => new(Skull, 1), (u, v, p) => new(0, 0, 0, .28f + .42f * Smooth(.02f, .5f, v) + .30f * Smooth(.55f, 1, v)), false);
            body.Sheet(18, 12, false, (u, v) => { var (sn, cs) = SinCos(PI * u); var (up, flat) = SinCos(v * PI * .92f); return eye + (x * cs * flat * to + y * up + out_ * sn * flat) * EyeSize * 1.025f; }, (_, _) => new(Lid + side, 1), (u, v, p) => new(0, 0, 0, .25f + .70f * Smooth(.01f, .10f, v)), side == 1);
            for (int f = 0; f < 2; f++) { int inner = f; body.Sheet(14, 14, false, (u, v) => Shell(side, u, v, inner), (_, _) => new(Ear + side, 1), (u, v, p) => new(0, 0, inner == 0 ? 0 : 9, inner == 0 ? 1 : .35f + .65f * Smooth(0, .35f, v)), (side == 0) != (inner == 0)); }
        }
        return [body.Part("body", null!), Pelt("coat", trunk, trunk.Skin(d.Coat, Body)), Pelt("paws", paws, foot), Pelt("face", head, head.Skin(d.FaceFur, p => p.Z < collar + .012f && p.Y > .225f)), Pelt("chin", chops, chops.Skin(d.FaceFur)), Hairs()];

        static float Mouth(Vector3 p) { float x = Abs(p.X); return p.Z > -.232f ? 1 : Min(Abs(p.Y - float.Lerp(.2800f, .2755f, Smooth(0, .0125f, x)) - Max(0, x - .0125f) * .4f), p.Y is > .279f and < .291f ? x : 1); }
        static Hide Deep(Hide h, float by) => new([.. h.At.Select((p, i) => p - h.Normal[i] * by)], h.Normal, h.Faces);
        static Vector3 Lie(Vector3 p, Vector3 n, Vector3 flow)
        {
            // On the face the hair runs away from the nose.
            if (OnHead(p)) flow = p - new Vector3(0, .296f, -.262f); var lie = flow - n * Vector3.Dot(flow, n); return lie.LengthSquared() < 1e-9f ? default : Vector3.Normalize(lie) * .86f;
        }
        SkinPart Pelt(string name, Clay clay, Hide on)
        {
            var from = new Flesh { At = At }; var v = new Vertex[on.At.Length]; var weights = new SkinWeights[v.Length];
            for (int i = 0; i < v.Length; i++) { var (p, n) = (on.At[i], on.Normal[i]); var (hold, flow) = clay.At(p); weights[i] = from.Weigh(hold); float l = name == "chin" ? .0026f * Smooth(.2790f, .2770f, p.Y) : name == "paws" ? (.0036f * Smooth(.000f, .008f, p.Y)) + .0018f * Smooth(.03f, .05f, p.Y) : Fur(p, n) * (name == "face" ? Smooth(.0002f, .0022f, Mouth(p)) : 1); v[i] = new(p, n, new(0, 0, 1, l * (.85f + .3f * Cloud(p * 60)) / DogCoat.Longest), DogCoat.Flat(Lie(p, n, flow), n)); }
            return from.Part(name, new Mesh(v, on.Faces), weights);
        }
        SkinPart Hairs()
        {
            var from = new Flesh { At = At }; var points = new List<Vertex>(); var holds = new List<SkinWeights>();
            // x and y of the color stay free for the paint. Whiskers say so with x at 1.
            void One(Vector3 a, Vector3 b, Vector3 c, Vector3 n, float dice, float width, Hold hold, float white = 0) { var w = from.Weigh(hold); foreach (var p in (Vector3[])[a, b, c]) { points.Add(new(p, n, new(white, 0, dice, width / DogCoat.Widest), default)); holds.Add(w); } }
            foreach (var (clay, on, many) in ((Clay, Hide, int)[])[(trunk, hide, d.Hairs * 4 / 5), (head, face, d.Hairs / 5)])
                foreach (var root in HairStrands.Scatter(new Mesh([.. on.At.Select((p, i) => new Vertex(p, on.Normal[i], Vector4.One, default))], on.Faces), many))
                {
                    var p = root.Position; var n = Vector3.Normalize(root.Normal); float dice = root.Random, length = Fur(p, n) * (1.10f + .75f * dice); if (length < .0035f || p.Y < .06f) continue; var (hold, flow) = clay.At(p); var lie = Lie(p, n, flow); if (lie == default) continue; lie = Vector3.Normalize(lie + Vector3.Cross(n, lie) * (dice * 7.3f % 1 - .5f) * .5f);
                    One(p - n * .0008f, p + lie * length * .5f + n * length * .30f, p + lie * length * .95f + n * length * (.32f + .15f * (dice * 3.1f % 1)), n, dice * 17.3f % 1, d.Width, hold);
                }
            // Whiskers, and the hairs over the eyes, which feel a mouse in the dark.
            for (int s = 0; s < 2; s++) for (int i = 0; i < 24; i++)
            {
                int row = i % 4, at = i / 4; float dice = Roll(i, 7), to = s == 0 ? -1 : 1; var p = head.Onto(Side(new(.0125f + .0018f * at, .2815f + .0022f * row, -.2500f + .0030f * at), s)); var way = Vector3.Normalize(new Vector3(to, -.10f + .13f * row, -.22f + .12f * at)); float length = .034f + .032f * dice;
                One(p, p + way * length * .55f + new Vector3(0, .002f, 0), p + way * length + new Vector3(0, -.007f - .005f * dice, .003f), Vector3.UnitY, .9f, d.Width * .62f, new(Skull, 1), 1);
            }
            for (int s = 0; s < 2; s++) for (int i = 0; i < 6; i++) { float to = s == 0 ? -1 : 1; var p = head.Onto(Side(new(.0150f + .0025f * i, .3190f, -.2260f + .002f * i), s)); One(p, p + new Vector3(to * .006f, .011f, -.003f), p + new Vector3(to * .016f, .021f, .001f), Vector3.UnitZ, .8f, d.Width * .5f, new(Skull, 1), 1); }
            // Tufts in the ears that point outward, and a soft edge.
            for (int s = 0; s < 2; s++) for (int i = 0; i < d.Hairs / 12; i++) { float to = s == 0 ? -1 : 1, u = Roll(i, 1), v = Roll(i, 2) * .92f; bool deep = i % 7 == 0; if (deep) (u, v) = (.12f + .22f * u, .06f + .30f * v); var p = Shell(s, u, v, deep ? 1 : 0); var up = Vector3.Normalize(Shell(s, u, Min(1, v + .05f), 0) - Shell(s, u, v, 0)); var way = deep ? Vector3.Normalize(up + new Vector3(-to * .7f, 0, -.5f)) : Vector3.Normalize(up + new Vector3(to * .10f, 0, .22f)); float l = deep ? .013f : .0062f; One(p, p + way * l * .5f, p + way * l, deep ? -Vector3.UnitZ : Vector3.UnitZ, .3f + .6f * Roll(i, 5), d.Width * (deep ? .8f : .7f), new(Ear + s, 1), deep ? 1 : 0); }
            return from.Part("hairs", new Mesh([.. points], [.. Enumerable.Range(0, points.Count).Select(i => (uint)i)]), [.. holds]);
        }
    }

    // ---------------------------------------------------------------- the paint

    /// <summary>x: from white to the color of the coat. y: black.</summary>
    public static Vector2 Paint(CatCoat coat, Vector3 p)
    {
        float n = Cloud(p * 26 + new Vector3(1.7f)) - .5f, fine = Cloud(p * 110 + new Vector3(9)) - .5f, muzzle = Smooth(-.226f, -.240f, p.Z) * Smooth(.303f, .292f, p.Y + Abs(p.X) * .2f), low = OnTail(p) ? 0 : Smooth(.165f, .135f, p.Y - (p.Z < -.10f ? .035f : 0) + n * .03f);
        if (coat == CatCoat.Black) return new(1, 1 - .10f * Max(0, n));
        if (coat == CatCoat.Tabby)
        {
            // Rings on legs and tail, bars on the flanks that lean back, a dark line on the spine, and an M on the brow.
            float bars = Sin((p.Z + .25f * (.23f - p.Y) + n * .030f) * 260), black, x = Abs(p.X);
            if (OnHead(p) && p.Y > .336f) black = Smooth(.354f, .362f, p.Y) * .9f + .25f;
            else if (OnHead(p)) { float brow = Smooth(.312f, .318f, p.Y) * Smooth(-.150f, -.175f, p.Z); black = brow * Smooth(.15f, .75f, Cos(x * 520 + (p.Z + .2f) * 30) + n) + Smooth(.006f, .002f, Abs(p.Y - .297f + (x - .035f) * .30f + n * .006f)) * Smooth(.026f, .030f, x) * .9f; }
            else if (OnTail(p)) black = Smooth(-.1f, .5f, Sin(p.Z * 215 + n)) + Smooth(.400f, .425f, p.Z);
            else if (p.Y < .125f) black = Smooth(.1f, .7f, Sin(p.Y * 260 + n * 2)) * .8f;
            else black = Smooth(.05f, .65f, bars + n) * (1 - low) + Smooth(.020f, .008f, x + n * .012f) * Smooth(.215f, .235f, p.Y);
            // Pale below and at the toes. The legs are brown.
            if (p.Y < .16f) low = Max(Smooth(.040f, .018f, p.Y + n * .01f), Smooth(.110f, .130f, p.Y) * Smooth(.030f, .016f, Abs(p.X)) * low);
            return new(1 - .85f * Max(low * .8f, muzzle), Math.Clamp(black, 0, 1) * .92f * (1 - muzzle) + .05f + .12f * fine);
        }
        // Three colors, thrown on as if with a full brush. White where it is nearest to the ground.
        static float Spot(Vector3 p, float x, float y, float z, float r, float n) => Smooth(.0035f, -.0035f, Vector3.Distance(p, new(x, y, z)) - r + n * .045f);
        float red = Max(Max(Spot(p, .035f, .240f, .125f, .068f, n), Spot(p, -.045f, .235f, -.055f, .052f, n)), Max(Spot(p, .032f, .333f, -.196f, .036f, n * .5f), Spot(p, 0, .200f, .255f, .070f, n))), black_ = Max(Max(Spot(p, -.040f, .240f, .060f, .046f, n), Spot(p, .050f, .230f, .015f, .032f, n)), Max(Spot(p, -.034f, .336f, -.190f, .037f, n * .5f), Spot(p, .010f, .215f, .225f, .024f, n)));
        return new(red * (1 - muzzle), black_ * (1 - muzzle));
    }
}

/// <summary>How a cat is painted: three colors on white, brown with black bars, or black.</summary>
internal enum CatCoat { Three, Tabby, Black }
