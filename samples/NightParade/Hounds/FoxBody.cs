using System.Numerics;
using Mantis.Rendering;
using static System.MathF;
using static MantisProject.Hounds.Grain;

namespace MantisProject.Hounds;

using Bone = Mantis.Rendering.Bone;

/// <summary>
/// A vixen in her winter coat, two hands high at the shoulder and half of that is hair. Her legs are thin and her ears are large, for she hunts by what she hears under the snow. One cast serves
/// a white one and a red one, see <see cref="Paint"/>. She looks north (-Z).
/// </summary>
internal static class FoxBody
{
    public const int Pelvis = 0, Loin = 1, Waist = 2, Chest = 3, Neck = 4, Skull = 5, Jaw = 6, Ear = 7, Lid = 9, Eye = 11, Tail = 13, Arm = 18, Leg = 26, Bones = 34;

    /// <summary>The joints of the back from the rump to the nose.</summary>
    public static readonly Vector3[] Spine = [new(0, .346f, .232f), new(0, .358f, .130f), new(0, .360f, .022f), new(0, .357f, -.078f), new(0, .362f, -.166f), new(0, .448f, -.254f), new(0, .450f, -.424f)];
    public static readonly Vector3 Hinge = new(0, .4430f, -.3000f), Chin = new(0, .4385f, -.4020f), EarAt = new(.0320f, .4990f, -.2740f), EyeAt = new(.0225f, .4765f, -.3390f), Nose = new(0, .4560f, -.4225f);
    public static readonly Vector3[] Tails = [new(0, .342f, .246f), new(0, .318f, .324f), new(0, .284f, .398f), new(0, .250f, .474f), new(0, .224f, .552f), new(0, .210f, .630f)];
    /// <summary>The right foreleg: shoulder, elbow, wrist, knuckles, toes. The right hind leg: hip, knee, hock, knuckles, toes.</summary>
    public static readonly Vector3[] Fores = [new(.042f, .300f, -.146f), new(.046f, .212f, -.100f), new(.040f, .082f, -.124f), new(.039f, .022f, -.136f), new(.039f, .012f, -.166f)], Legs = [new(.042f, .308f, .196f), new(.054f, .210f, .124f), new(.048f, .112f, .256f), new(.046f, .022f, .226f), new(.046f, .012f, .196f)];
    public const float EyeSize = .0108f;
    private static Vector3 Side(Vector3 v, int side) => DogBody.Side(v, side);
    private static float Roll(int i, int k) => Mantis.Core.SeededNoise.At(i, k);

    public static readonly (Vector3 At, Quaternion Turn)[] Bind = Build();
    public static readonly Frame Frame = new([.. Bind.Select((b, i) => new Bone($"fox{i}", -1, b.At, b.Turn, Vector3.One))], At, p => OnTail(p) ? 1.05f : OnHead(p) ? .34f : .50f, p => p);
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

    private static readonly Vector3 Back = Vector3.Normalize(new(0, -.30f, 1)), Down = Vector3.Normalize(new(0, -1, .25f));
    private static Clay Trunk()
    {
        var c = new Clay { Loose = p => p.Z > .262f ? .026f : float.Lerp(.012f, .036f, Smooth(.19f, .30f, p.Y)) };
        // Under the hair she is thin: a deep narrow chest and hardly any belly.
        c.Egg(Pelvis, new(0, .312f, .190f), new(.050f, .054f, .070f), .06f, Back).Rod(Loin, new(0, .312f, .138f), new(0, .306f, .040f), .049f, .053f, .92f, .06f, Back).Rod(Waist, new(0, .304f, .030f), new(0, .294f, -.060f), .055f, .062f, .90f, .06f, Back)
         .Egg(Chest, new(0, .288f, -.112f), new(.053f, .076f, .086f), .06f, Back).Rod(Neck, new(0, .334f, -.170f), new(0, .432f, -.248f), .054f, .042f, 1, .05f, Back);
        for (int k = 0; k < 5; k++) c.Rod(Tail + k, Tails[k], Tails[k + 1], .0190f - .0010f * k, .0180f - .0014f * k, 1, .018f, Vector3.Normalize(Tails[k + 1] - Tails[k]));
        for (int s = 0; s < 2; s++)
        {
            Vector3 A(int k) => Side(Fores[k], s); Vector3 L(int k) => Side(Legs[k], s); int arm = Arm + s * 4, leg = Leg + s * 4;
            c.Egg(Chest, Side(new(.028f, .322f, -.138f), s), new(.019f, .040f, .036f), .030f, Down).Egg(arm, Side(new(.040f, .276f, -.134f), s), new(.022f, .046f, .036f), .030f, Down).Rod(arm, A(0), A(1), .0240f, .0185f, .82f, .022f, Down).Rod(arm + 1, A(1), A(2), .0178f, .0122f, .92f, .012f, Down)
             .Egg(leg, Side(new(.040f, .270f, .176f), s), new(.025f, .064f, .058f), .040f, Down).Rod(leg, L(0), L(1), .038f, .0245f, .72f, .032f, Down).Rod(leg + 1, L(1), L(2), .0236f, .0118f, .80f, .018f, Down).Rod(leg + 2, L(2), Vector3.Lerp(L(2), L(3), .8f), .0114f, .0110f, 1, .010f, Down);
        }
        return c;
    }
    private static Clay Paws()
    {
        var c = new Clay { Loose = _ => .008f };
        for (int s = 0; s < 2; s++) foreach (bool fore in (bool[])[true, false])
        {
            Vector3 J(int k) => Side(fore ? Fores[k] : Legs[k], s); int b = (fore ? Arm : Leg) + s * 4; float to = s == 0 ? -1 : 1, big = fore ? 1.16f : 1.06f; var flow = -Vector3.UnitZ;
            if (fore) c.Rod(b + 1, Vector3.Lerp(J(1), J(2), .78f), J(2), .0130f, .0122f, 1, .008f, Down).Rod(b + 2, J(2), J(3), .0120f, .0124f, 1.1f, .010f, Down); else c.Rod(b + 2, Vector3.Lerp(J(2), J(3), .45f), J(3), .0112f, .0122f, 1.1f, .010f, Down);
            c.Egg(b + 3, Vector3.Lerp(J(3), J(4), .35f) + new Vector3(0, .001f, 0), new Vector3(.0136f, .0110f, .0180f) * big, .012f, flow);
            for (int t = 0; t < 4; t++) { float a = (t - 1.5f) / 1.5f; c.Egg(b + 3, J(4) + new Vector3(a * .0108f * big + to * .0008f, -.0004f, .0080f * a * a), new Vector3(.0056f, .0078f, .0115f) * big, .0034f, flow); }
        }
        return c;
    }
    private static Clay Head()
    {
        var c = new Clay { Loose = _ => .013f }; var flow = Vector3.UnitZ;
        // A flat brow, a muzzle as narrow as two fingers, and cheeks that are mostly hair.
        c.Rod(Neck, new(0, .385f, -.200f), new(0, .446f, -.256f), .044f, .040f, 1, .04f, Back).Egg(Skull, new(0, .4760f, -.2920f), new(.0420f, .0345f, .0520f), .024f, flow).Rod(Skull, new(0, .4790f, -.3240f), new(0, .4640f, -.3600f), .0255f, .0160f, 1.08f, .022f, flow).Rod(Skull, new(0, .4620f, -.3600f), new(0, .4545f, -.4110f), .0150f, .0092f, 1.02f, .014f, flow);
        for (int e = 0; e < 2; e++)
        {
            Vector3 S(float x, float y, float z) => Side(new(x, y, z), e); float to = e == 0 ? -1 : 1;
            c.Egg(Skull, S(.0300f, .4560f, -.2920f), new(.0190f, .0230f, .0330f), .026f, Vector3.Normalize(new(to * .7f, -.35f, 1))).Rod(Skull, S(.0085f, .4500f, -.3560f), S(.0055f, .4488f, -.4080f), .0105f, .0070f, 1, .010f, Vector3.Normalize(new(to * .4f, -.2f, 1)))
             .Rod(Skull, S(.0120f, .4880f, -.3490f), S(.0310f, .4905f, -.3230f), .0052f, .0060f, 1, .012f, flow).Rod(Skull, S(.0165f, .4640f, -.3520f), S(.0330f, .4680f, -.3260f), .0056f, .0080f, 1, .012f, flow);
        }
        c.Egg(Skull, Nose - new Vector3(0, 0, -.0030f), new(.0074f, .0062f, .0066f), .004f, flow);
        for (int e = 0; e < 2; e++) c.Cut(Side(EyeAt + new Vector3(.001f, 0, -.003f), e), Side(EyeAt + new Vector3(.010f, .002f, -.013f), e), .0084f, .0104f, .005f)
             // The line of her mouth runs far back and turns up a little at its end. That is why people think she smiles.
             .Cut(Side(new(.0030f, .4440f, -.4220f), e), Side(new(.0125f, .4420f, -.3860f), e), .0014f, .0014f, .003f).Cut(Side(new(.0125f, .4420f, -.3860f), e), Side(new(.0255f, .4450f, -.3380f), e), .0014f, .0009f, .003f).Cut(Side(new(.0040f, .4558f, -.4300f), e), Side(new(.0070f, .4568f, -.4250f), e), .0015f, .0011f, .0016f);
        c.Cut(new(0, .4530f, -.4300f), new(0, .4440f, -.4230f), .0009f, .0009f, .0025f);
        return c;
    }
    private static Clay Chops()
    {
        var c = new Clay { Loose = _ => .012f }; var flow = Vector3.Normalize(new(0, -.3f, 1));
        c.Rod(Jaw, new(0, .4340f, -.3060f), new(0, .4385f, -.3980f), .0145f, .0070f, 1.05f, .012f, flow); for (int e = 0; e < 2; e++) c.Rod(Jaw, Side(new(.0135f, .4385f, -.3050f), e), Side(new(.0040f, .4380f, -.3960f), e), .0100f, .0056f, 1, .012f, flow);
        return c;
    }

    // ---------------------------------------------------------------- the coat

    private static float Snub(Vector3 p) => ((p - Nose) / new Vector3(.0082f, .0070f, .0095f)).Length();
    public static bool OnTail(Vector3 p) => p.Z > .268f && p.Y > .175f;
    private static float FromPaws(Vector3 p) => Min(Max(0, p.Y - .062f) + Max(0, p.Z + .02f) * 9, Max(0, p.Y - .062f) + Max(0, .13f - p.Z) * 9);
    private static bool OnHead(Vector3 p) => p.Z < -.246f && p.Y > .375f;
    private static float Fur(Vector3 p, Vector3 n)
    {
        if (OnHead(p))
        {
            float eye = Vector3.Distance(p, Side(EyeAt, p.X > 0 ? 1 : 0)), cheek = Smooth(-.330f, -.285f, p.Z) * Smooth(.488f, .458f, p.Y);
            return (.0032f + .0050f * Smooth(-.350f, -.280f, p.Z) + .0330f * cheek * Max(Smooth(.004f, .024f, Abs(p.X)), Smooth(.440f, .415f, p.Y)) + .0160f * Smooth(-.290f, -.250f, p.Z)) * Smooth(1.05f, 1.35f, Snub(p)) * Smooth(.0108f, .0126f, eye);
        }
        // The brush is longest in the middle and ends in a tip.
        if (OnTail(p)) return .026f + .042f * Smooth(.262f, .37f, p.Z) - .010f * Smooth(.58f, .65f, p.Z);
        float leg = Smooth(.13f, .25f, p.Y), ruff = Smooth(-.10f, -.19f, p.Z) * Smooth(.24f, .33f, p.Y) * .024f, belly = Smooth(-.4f, -.9f, n.Y) * Smooth(.20f, .24f, p.Y) * .009f; return float.Lerp(p.Y < .05f ? .0065f : .0100f, .0310f, leg) + ruff + belly;
    }

    public static readonly (string Name, DogBody.Detail Detail)[] Levels =
    [
        ("near", new(.0105f, .0042f, .0110f, .0044f, 0, 1, 0, 0, 1, 7000)),
        ("middle", new(.0170f, .0085f, .0180f, .0090f, 0, 1, 0, 0, 2, 4500)),
        ("shade", new(.0215f, .0190f, .0215f, .0140f, 0, 0, 0, 0, 4, 3000))
    ];

    /// <summary>How the ear is bent, from its root (v 0) to its tip.</summary>
    private static Vector3 Shell(int side, float u, float v, int inside)
    {
        float x = u * 2 - 1, half = .0380f * Pow(Max(0, 1 - v), .70f) * (1 - .10f * (1 - v) * (1 - v)) + .0010f, cup = (1 - x * x) * .0190f * (1 - .60f * v) - (inside == 1 ? .0011f : 0);
        var p = new Vector3(x * half, -.014f + v * .0930f - x * x * .006f * (1 - v), cup); return Side(EarAt + Vector3.Transform(p, Quaternion.CreateFromYawPitchRoll(-.40f, -.08f, -.34f)), side);
    }

    public static SkinPart[] Cast(DogBody.Detail d)
    {
        var trunk = Trunk(); var head = Head(); var chops = Chops(); var paws = Paws(); var body = new Flesh { At = At, Thin = d.Thin }; bool shade = d.Shells == 0; const float collar = -.232f;
        bool Front(Vector3 p) => p.Z < collar + .014f && p.Y > .365f;
        var hide = trunk.Skin(shade ? d.Cell : d.Coat, p => p.Z > collar - .036f && FromPaws(p) > 0); var face = head.Skin(d.Face, Front); var chin = chops.Skin(d.Face); var foot = paws.Skin(d.Paw);
        // The shade has no hair, so its skin stands where the hair would end.
        body.Hung(trunk, Painted.Wide(hide, shade ? .42f : .55f, Fur), hide.At, (_, _) => new(0, 0, 0, 1), Painted.Metres); body.Clay(paws, Painted.Wide(foot, 1, (p, _) => .0030f * Smooth(.004f, .016f, p.Y)), (p, n) => new(0, 0, p.Y < .007f && n.Y < -.5f ? 1 : 0, .45f + .55f * Smooth(.001f, .010f, p.Y)));
        body.Hung(head, Painted.Wide(face, .5f, Skin), face.At, (p, _) =>
        {
            float eye = Vector3.Distance(p, Side(EyeAt, p.X > 0 ? 1 : 0)), nose = Snub(p), lip = Smooth(.0006f, .0030f, Mouth(p)); return new(0, 0, nose < 1.10f ? 1 : 0, (nose < 1.10f ? 1 : (.25f + .75f * lip)) * (.25f + .75f * Smooth(.0100f, .0128f, eye)));
        }, p => new(p.X, p.Y + p.Z * .7f));
        body.Clay(chops, Painted.Wide(chin, .5f, (p, _) => .0040f * Smooth(.4420f, .4390f, p.Y) + .010f * Smooth(-.340f, -.300f, p.Z)), (p, n) => new(0, 0, n.Y > .55f && Abs(p.X) < .016f && p.Z < -.310f ? 5 : 0, 1));
        if (!shade)
        {
            var tongue = new Clay(); tongue.Rod(Jaw, new(0, .4440f, -.3200f), new(0, .4445f, -.3960f), .0070f, .0050f, 1.25f, .004f); body.Clay(tongue, tongue.Skin(.0030f), (_, _) => new(0, 0, 3, 1));
            for (int i = 0; i < 4; i++) { bool under = i >= 2; float to = i % 2 == 0 ? -1 : 1, long_ = under ? .0060f : .0085f; var at = new Vector3(to * (under ? .0052f : .0066f), under ? .4425f : .4450f, under ? -.3960f : -.4000f); float down = under ? 1 : -1; body.Sheet(7, 4, true, (u, v) => { var (sn, cs) = SinCos(u * Tau); return at + new Vector3(cs * .0016f * (1 - v), down * long_ * v, sn * .0016f * (1 - v) + .0020f * v * v); }, (_, _) => new(under ? Jaw : Skull, 1), (_, _, _) => new(0, 0, 4, 1), under); }
        }
        // Ears and the longest tufts make the outline, also far away and in the shadow.
        if (shade)
        {
            for (int s = 0; s < 2; s++) { int side = s; body.Sheet(4, 4, false, (u, v) => Shell(side, u, v, 0), (_, _) => new(Ear + side, 1), (_, _, _) => new(0, 0, 0, 1), side != 0); body.Sheet(4, 4, false, (u, v) => Shell(side, u, v, 1), (_, _) => new(Ear + side, 1), (_, _, _) => new(0, 0, 9, .7f), side == 0); }
            Grow(); return [body.Part("body", null!)];
        }
        for (int s = 0; s < 2; s++)
        {
            int side = s; float to = s == 0 ? -1 : 1; var eye = Side(EyeAt, side); var out_ = Vector3.Normalize(new Vector3(to * .74f, .12f, -1)); var x = Vector3.Normalize(Vector3.Cross(Vector3.UnitY, out_)); var y = Vector3.Cross(out_, x);
            body.Sheet(24, 16, true, (u, v) => { var (sn, cs) = SinCos(-u * Tau); var (b, a) = SinCos(v * PI); return eye + (x * cs * b + y * sn * b + out_ * a) * EyeSize; }, (_, _) => new(Eye + side, 1), (u, v, p) => new(Vector3.Dot(p - eye, x) / EyeSize * .5f + .5f, Vector3.Dot(p - eye, y) / EyeSize * .5f + .5f, 2, Vector3.Dot(p - eye, out_) > 0 ? 1 : 0));
            body.Sheet(32, 6, true, (u, v) =>
            {
                // Long and slanted: the inner corner points down to the nose, the outer one up to the ear.
                var (sn, cs) = SinCos(u * Tau * -to); float ex = .0082f * cs, ey = (sn > 0 ? .0036f : .0032f) * sn * (1 - .34f * cs * cs) + .34f * ex * (x.X * to > 0 ? 1 : -1), wide = 1 + v * .62f; var flat = x * ex * wide + y * ey * wide; float r = EyeSize * 1.04f; var on = eye + flat + out_ * Sqrt(Max(0, r * r - flat.LengthSquared() * (1 - v * .6f)));
                if (v < .01f) return on; var skinned = head.Onto(on); var lid = Vector3.Lerp(on + out_ * .0006f * Sin(v * PI), skinned - out_ * .0004f, Smooth(.3f, 1, v)) - eye; float deep = lid.Length() / (EyeSize * 1.05f); return eye + (deep < 1 ? lid / deep : lid);
            }, (_, _) => new(Skull, 1), (u, v, p) => new(0, 0, 0, .02f + .28f * Smooth(.30f, .7f, v) + .70f * Smooth(.55f, 1, v)), false);
            body.Sheet(18, 12, false, (u, v) => { var (sn, cs) = SinCos(PI * u); var (up, flat) = SinCos(v * PI * .92f); return eye + (x * cs * flat * to + y * up + out_ * sn * flat) * EyeSize * 1.025f; }, (_, _) => new(Lid + side, 1), (u, v, p) => new(0, 0, 0, .15f + .75f * Smooth(.02f, .16f, v)), side == 1);
            for (int f = 0; f < 2; f++) { int inner = f; body.Sheet(16, 18, false, (u, v) => Shell(side, u, v, inner), (_, _) => new(Ear + side, 1), (u, v, p) => new(0, 0, inner == 0 ? 0 : 9, inner == 0 ? 1 : .35f + .65f * Smooth(0, .35f, v)), (side == 0) != (inner == 0)); }
        }
        Grow();
        Painted.Whiskers(body, Skull, i => { int s = i % 2; float to = s == 0 ? -1 : 1; return (head.Onto(Side(new(.0115f, .4480f + .0030f * (i / 2), -.3960f + .006f * (i / 2)), s)), new(to, -.12f + .16f * (i / 2), .22f)); }, 6, .050f, .0005f);
        return [body.Part("body", null!)];

        void Grow() { var taken = new List<(Vector3 At, float Room)>(); var tufts = new Painted.Tufts(Tuft, Fur, Lie, _ => default); tufts.Grow(body, trunk, hide, d.Locks, .34f, taken); tufts.Grow(body, head, face, d.Locks / 2, .30f, taken); }
        float Skin(Vector3 p, Vector3 n) => Fur(p, n) * Smooth(.0004f, .0030f, Mouth(p));
        // How long a tuft is, how broad, and how far its point stands away: cheeks, breast, breeches, and a brush as thick as she is.
        static (float, float, float) Tuft(Vector3 p, Vector3 n)
        {
            float x = Abs(p.X);
            if (OnHead(p)) return p.Y < .476f && p.Z > -.328f && x > .020f ? (.050f, .023f, .34f) : p.Z > -.268f && p.Y > .480f ? (.044f, .024f, .12f) : default;
            if (OnTail(p)) return (.084f, .036f, .18f);
            if (p.Z < -.12f && p.Y is > .235f and < .41f && n.Z < -.05f) return (.054f, .027f, .22f);
            if (p.Z > .165f && p.Y is > .19f and < .33f && n.Z > .2f) return (.052f, .026f, .22f);
            if (n.Y < -.6f && p.Y > .20f && x < .030f) return (.038f, .021f, .14f);
            return p.Y > .345f && x < .022f ? (.046f, .025f, .05f) : default;
        }
        static float Mouth(Vector3 p) { float x = Abs(p.X); return p.Z > -.336f ? 1 : Min(Abs(p.Y - (p.Z < -.386f ? float.Lerp(.4440f, .4420f, Smooth(-.422f, -.386f, p.Z)) : float.Lerp(.4420f, .4450f, Smooth(-.386f, -.338f, p.Z)))), p.Z < -.418f && p.Y is > .442f and < .453f ? x : 1); }
        static Vector3 Lie(Vector3 p, Vector3 n, Vector3 flow)
        {
            // On the face the hair runs away from the nose.
            if (OnHead(p)) flow = p - new Vector3(0, .462f, -.440f); var lie = flow - n * Vector3.Dot(flow, n); return lie.LengthSquared() < 1e-9f ? default : Vector3.Normalize(lie) * (OnTail(p) ? .62f : .84f);
        }
    }

    // ---------------------------------------------------------------- the paint

    /// <summary>x: from white to red. y: black.</summary>
    public static Vector2 Paint(FoxCoat coat, Vector3 p)
    {
        float n = Cloud(p * 18 + new Vector3(1.7f)) - .5f, x = Abs(p.X), ear = OnHead(p) ? Smooth(.532f, .556f, p.Y) : 0;
        // The white one is ivory along her back, and has the grey of ash on ears and stockings, and a line of it over each eye.
        if (coat == FoxCoat.White) return new(OnHead(p) ? .30f * Smooth(.470f, .482f, p.Y) * Smooth(-.40f, -.36f, p.Z) : OnTail(p) ? .22f * Smooth(.55f, .52f, p.Z + n * .03f) : .34f * Smooth(.315f, .335f, p.Y + n * .03f), Max(.70f * ear, .55f * Smooth(.105f, .085f, p.Y)));
        float muzzle = Smooth(.4590f, .4530f, p.Y - .30f * Max(0, x - .010f) + .10f * (p.Z + .36f)), bib = p.Z < -.10f ? Smooth(.335f, .300f, p.Y - (p.Z + .17f) * .8f - x * .25f + n * .02f) * Smooth(.17f, .20f, p.Y) : Smooth(.265f, .245f, p.Y + n * .02f) * Smooth(.19f, .215f, p.Y) * Smooth(.050f, .030f, x);
        // The white runs from her cheeks down the throat to the breast without a break.
        if (!OnHead(p) && p.Z < -.10f && p.Y > .30f) bib = Max(bib, Smooth(-.010f, -.026f, p.Z + .17f + (p.Y - .334f) * .8f + n * .02f) * Smooth(.062f, .046f, x));
        if (OnHead(p)) return new(1 - muzzle, Max(ear, Smooth(.0065f, .0030f, Abs(x - .0150f - (p.Z + .385f) * .1f)) * Smooth(-.352f, -.364f, p.Z) * Smooth(-.402f, -.390f, p.Z) * Smooth(.450f, .456f, p.Y) * .7f));
        if (OnTail(p)) return new(1 - Smooth(.548f, .575f, p.Z + n * .03f), .30f * Smooth(0, .4f, n + .15f) * Smooth(.57f, .54f, p.Z));
        return new(1 - bib, Smooth(.175f, .130f, p.Y + n * .03f) + .08f * Smooth(.33f, .37f, p.Y));
    }
}

/// <summary>White, as she is told of, or red, as they are.</summary>
internal enum FoxCoat { White, Red }
