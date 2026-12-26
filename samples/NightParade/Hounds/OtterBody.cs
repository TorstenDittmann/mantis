using System.Numerics;
using Mantis.Rendering;
using static System.MathF;
using static MantisProject.Hounds.Grain;

namespace MantisProject.Hounds;

using Bone = Mantis.Rendering.Bone;

/// <summary>
/// A river otter that has just left the water and stands up, 60 centimetres high: a long body like a hose, a neck as wide as the head, a flat skull with
/// small ears far down its sides, cheeks that can be full, and a tail as thick as an arm. Its wet hair hangs in points. She looks north (-Z).
/// </summary>
internal static class OtterBody
{
    public const int Pelvis = 0, Loin = 1, Chest = 2, Neck = 3, Skull = 4, Jaw = 5, Cheek = 6, Ear = 8, Lid = 10, Eye = 12, Tail = 14, Arm = 18, Leg = 26, Bones = 32;

    public static readonly Vector3 Root = new(0, .085f, .046f), Middle = new(0, .200f, .024f), Heart = new(0, .330f, .008f), Withers = new(0, .440f, .000f), Nape = new(0, .536f, -.010f), Snout = new(0, .546f, -.128f),
        Hinge = new(0, .530f, -.050f), Chin = new(0, .521f, -.114f), CheekAt = new(.030f, .533f, -.060f), EarAt = new(.0480f, .5650f, -.0190f), EyeAt = new(.0262f, .5640f, -.0815f);
    /// <summary>The joints of the tail from its root to its tip.</summary>
    public static readonly Vector3[] Tails = [new(0, .066f, .070f), new(0, .038f, .170f), new(0, .024f, .285f), new(0, .015f, .390f), new(0, .011f, .490f)];
    /// <summary>The right arm: shoulder, elbow, wrist, knuckles, fingertips. The right leg: hip, knee, heel, toes.</summary>
    public static readonly Vector3[] Fores = [new(.044f, .408f, -.012f), new(.084f, .336f, -.028f), new(.076f, .298f, -.084f), new(.074f, .288f, -.102f), new(.073f, .276f, -.125f)], Legs = [new(.044f, .125f, .026f), new(.080f, .102f, -.046f), new(.066f, .020f, .008f), new(.080f, .010f, -.094f)];
    public const float EyeSize = .0088f;
    private static Vector3 Side(Vector3 v, int side) => DogBody.Side(v, side);
    private static float Roll(int i, int k) => Mantis.Core.SeededNoise.At(i, k);

    public static readonly (Vector3 At, Quaternion Turn)[] Bind = Build();
    public static readonly Frame Frame = new([.. Bind.Select((b, i) => new Bone($"otter{i}", -1, b.At, b.Turn, Vector3.One))], At, _ => .16f, p => p);
    public static Matrix4x4 At(int bone) => Matrix4x4.CreateFromQuaternion(Bind[bone].Turn) * Matrix4x4.CreateTranslation(Bind[bone].At);
    private static (Vector3, Quaternion)[] Build()
    {
        var x = Vector3.UnitX; var b = new (Vector3, Quaternion)[Bones];
        b[Pelvis] = DogBody.Frame(Root, Middle, x); b[Loin] = DogBody.Frame(Middle, Heart, x); b[Chest] = DogBody.Frame(Heart, Withers, x); b[Neck] = DogBody.Frame(Withers, Nape, x); b[Skull] = DogBody.Frame(Nape, Snout, x); b[Jaw] = DogBody.Frame(Hinge, Chin, x);
        for (int s = 0; s < 2; s++)
        {
            b[Cheek + s] = (Side(CheekAt, s), Quaternion.Identity); b[Ear + s] = (Side(EarAt, s), Quaternion.Identity); b[Lid + s] = b[Eye + s] = (Side(EyeAt, s), Quaternion.Identity);
            for (int k = 0; k < 4; k++) b[Arm + s * 4 + k] = DogBody.Frame(Side(Fores[k], s), Side(Fores[k + 1], s), x); for (int k = 0; k < 3; k++) b[Leg + s * 3 + k] = DogBody.Frame(Side(Legs[k], s), Side(Legs[k + 1], s), x);
        }
        for (int k = 0; k < 4; k++) b[Tail + k] = DogBody.Frame(Tails[k], Tails[k + 1], x);
        return b;
    }

    // ---------------------------------------------------------------- the clay

    private static readonly Vector3 Down = Vector3.Normalize(new(0, -1, .12f));
    private static Clay Trunk()
    {
        var c = new Clay { Loose = p => p.Z > .10f ? .030f : float.Lerp(.024f, .007f, Smooth(.058f, .072f, Abs(p.X)) * Smooth(.26f, .30f, p.Y) * Smooth(.40f, .37f, p.Y)) };
        c.Egg(Pelvis, new(0, .118f, .026f), new(.074f, .078f, .066f), .05f, Down).Egg(Loin, new(0, .205f, .008f), new(.073f, .100f, .066f), .06f, Down).Rod(Loin, new(0, .24f, .010f), new(0, .335f, .004f), .062f, .058f, 1.05f, .05f, Down)
         .Rod(Chest, new(0, .335f, .004f), new(0, .430f, .000f), .058f, .049f, 1.06f, .05f, Down).Rod(Neck, new(0, .435f, .000f), Nape + new Vector3(0, .004f, .002f), .047f, .043f, 1.05f, .04f, Down).Egg(Skull, new(0, .554f, -.034f), new(.050f, .037f, .054f), .02f, Down);
        // A tail as thick as an arm where it begins, flat below.
        float[] thick = [.052f, .042f, .031f, .019f, .0065f]; for (int k = 0; k < 4; k++) c.Rod(Tail + k, Tails[k], Tails[k + 1], thick[k], thick[k + 1], 1.12f, .035f, Vector3.UnitZ);
        for (int s = 0; s < 2; s++)
        {
            Vector3 A(int k) => Side(Fores[k], s); Vector3 L(int k) => Side(Legs[k], s); int arm = Arm + s * 4, leg = Leg + s * 3;
            c.Egg(Chest, Side(new(.036f, .400f, -.006f), s), new(.026f, .040f, .034f), .04f, Down).Rod(arm, A(0), A(1), .0265f, .0195f, .95f, .020f, Down).Rod(arm + 1, A(1), Vector3.Lerp(A(1), A(2), .5f), .0200f, .0180f, .95f, .010f, Vector3.Normalize(new(0, -.8f, -.6f))).Rod(arm + 1, Vector3.Lerp(A(1), A(2), .5f), A(2), .0175f, .0125f, 1.05f, .010f, Vector3.Normalize(new(0, -.6f, -.8f)))
             .Egg(leg, Side(new(.058f, .112f, -.004f), s), new(.034f, .044f, .054f), .04f, Down).Rod(leg, L(0), L(1), .042f, .030f, .85f, .035f, Down).Rod(leg + 1, L(1), L(2), .029f, .0165f, .95f, .020f, Down).Rod(leg + 2, L(2), Vector3.Lerp(L(2), L(3), .5f), .0150f, .0125f, 1.2f, .012f, -Vector3.UnitZ);
        }
        return c;
    }

    private static Clay Head()
    {
        var c = new Clay { Loose = _ => .014f }; var flow = Vector3.UnitZ;
        // A skull like a flat stone, a short broad muzzle, and pads as thick as thumbs for the whiskers.
        c.Rod(Neck, new(0, .470f, .000f), Nape + new Vector3(0, .004f, .002f), .046f, .043f, 1.05f, .04f, Down).Egg(Skull, new(0, .554f, -.034f), new(.050f, .0365f, .054f), .02f, flow).Rod(Skull, new(0, .562f, -.060f), new(0, .553f, -.108f), .0265f, .0165f, 1.25f, .022f, flow);
        for (int e = 0; e < 2; e++)
        {
            Vector3 S(float x, float y, float z) => Side(new(x, y, z), e); float to = e == 0 ? -1 : 1;
            c.Egg(Skull, S(.0135f, .5405f, -.1090f), new(.0165f, .0135f, .0175f), .008f, Vector3.Normalize(new(to * .8f, -.2f, .7f))).Egg(Cheek + e, S(.0300f, .5330f, -.0640f), new(.0265f, .0235f, .0310f), .022f, Vector3.Normalize(new(to * .3f, -.4f, 1)))
             // The bone over the eye and the one below it.
             .Rod(Skull, S(.0185f, .5735f, -.0860f), S(.0350f, .5735f, -.0600f), .0058f, .0070f, 1, .012f, flow).Rod(Skull, S(.0240f, .5535f, -.0920f), S(.0400f, .5535f, -.0600f), .0065f, .0085f, 1, .014f, flow).Egg(Skull, S(.0440f, .5600f, -.0170f), new(.0080f, .0100f, .0100f), .012f, flow);
        }
        for (int e = 0; e < 2; e++) c.Cut(Side(EyeAt + new Vector3(.002f, 0, -.002f), e), Side(EyeAt + new Vector3(.010f, .001f, -.010f), e), .0062f, .0090f, .005f)
             // Where the lips end they go up a little. That is why it looks as if it knew nothing.
             .Cut(Side(new(.0060f, .5265f, -.1230f), e), Side(new(.0230f, .5270f, -.1040f), e), .0016f, .0016f, .004f).Cut(Side(new(.0230f, .5270f, -.1040f), e), Side(new(.0350f, .5345f, -.0860f), e), .0016f, .0010f, .004f);
        c.Cut(new(0, .5460f, -.1310f), new(0, .5260f, -.1260f), .0011f, .0014f, .003f);
        return c;
    }
    private static Clay Chops()
    {
        var c = new Clay { Loose = _ => .014f }; var flow = Vector3.Normalize(new(0, -.2f, 1));
        c.Rod(Jaw, new(0, .5175f, -.060f), new(0, .5235f, -.1090f), .0170f, .0110f, 1.25f, .012f, flow); for (int e = 0; e < 2; e++) c.Rod(Jaw, Side(new(.0200f, .5190f, -.050f), e), Side(new(.0070f, .5210f, -.1080f), e), .0130f, .0085f, 1, .012f, flow);
        return c;
    }
    /// <summary>Hands and feet: five toes with a web between them, and short claws.</summary>
    private static Clay Paws(bool hand) { var c = new Clay { Loose = _ => .006f }; for (int s = 0; s < 2; s++) Paw(c, s, hand); return c; }
    private static void Paw(Clay c, int s, bool hand)
    {
        Vector3 J(int k) => Side(hand ? Fores[k] : Legs[k], s); int bone = hand ? Arm + s * 4 : Leg + s * 3; float to = s == 0 ? -1 : 1;
        var (from, end) = hand ? (J(2), J(4)) : (J(2), J(3)); var way = Vector3.Normalize(end - from); var up = Vector3.Normalize(Vector3.Cross(Vector3.UnitX, way)); if (up.Y < 0) up = -up; var wide = Vector3.Normalize(Vector3.Cross(way, up)) * to; if (wide.X * to < 0) wide = -wide; float long_ = Vector3.Distance(from, end);
        if (hand) c.Rod(bone + 1, Vector3.Lerp(J(1), J(2), .82f), J(2), .0128f, .0120f, 1.05f, .010f); else c.Rod(bone + 1, Vector3.Lerp(J(1), J(2), .8f), J(2), .0165f, .0150f, 1, .012f).Rod(bone + 2, J(2), Vector3.Lerp(from, end, .35f), .0145f, .0120f, 1.25f, .010f);
        for (int t = 0; t < 5; t++)
        {
            float a = t / 2f - 1, reach = 1 - .16f * a * a - (t == 0 ? .10f : 0), palm = hand ? .42f : .50f, size = hand ? .0058f : .0070f, open = hand ? .0165f : .0270f, near = hand ? .0082f : .0110f; int tip = hand ? bone + 3 : bone + 2, hold = hand ? bone + 2 : bone + 2;
            var root = from + way * long_ * (hand ? .02f : .20f) + wide * a * near * .7f; var knuckle = from + way * long_ * palm * reach + wide * a * near + up * (hand ? .001f : .002f); var middle = Vector3.Lerp(knuckle, end + wide * a * open - way * long_ * (1 - reach), .55f) + up * size * .9f; var last = end + wide * a * open - way * long_ * (1 - reach);
            c.Rod(hold, root, knuckle, size * 1.55f, size * 1.35f, 1, .006f).Rod(tip, knuckle, middle, size * 1.15f, size * 1.10f, 1, .0035f).Rod(tip, middle, last, size * 1.12f, size * .92f, 1, .0030f).Rod(tip, last + up * size * .3f, last + way * size * 1.9f - up * size * .4f, size * .42f, size * .14f, 1, .0012f);
            // The web hangs a little lower than the toes.
            if (t < 4) { float b = a + .25f; var w = from + way * long_ * (palm + .16f) + wide * b * (near + open) * .5f - up * size * .2f; c.Rod(tip, from + way * long_ * palm + wide * b * near, w + way * long_ * .10f, size * .60f, size * .34f, 1, .0055f); }
        }
    }

    // ---------------------------------------------------------------- the coat

    private static float Snub(Vector3 p) => ((p - new Vector3(0, .5530f, -.1280f)) / new Vector3(.0140f, .0088f, .0090f)).Length();
    private static float FromPaws(Vector3 p)
    {
        int s = p.X > 0 ? 1 : 0; return Min(Line(Side(Fores[2], s), Side(Fores[4], s)) + Max(0, p.Z + .066f) * 4, Line(Side(Legs[2], s) - new Vector3(0, .01f, 0), Side(Legs[3], s)));
        float Line(Vector3 a, Vector3 b) { var w = b - a; float t = Math.Clamp(Vector3.Dot(p - a, w) / w.LengthSquared(), 0, 1); return Vector3.Distance(p, a + w * t); }
    }
    /// <summary>x: brown to pale. y: dark tips. z: clean and dry.</summary>
    private static Vector3 Coat(Vector3 p, bool head)
    {
        float n = Cloud(p * 22) - .5f, fine = Cloud(p * 90 + new Vector3(3)) - .5f;
        if (head && p.Y > .508f)
        {
            // Brown to below the eye and the ear, then pale lips, cheeks and throat.
            float eye = Vector3.Distance(p, Side(EyeAt, p.X > 0 ? 1 : 0)), line = .5445f + .006f * Smooth(-.09f, -.02f, p.Z) + .012f * Smooth(-.02f, .03f, p.Z);
            // Behind the ears the neck is brown all round.
            float nape = Smooth(-.030f, .012f, p.Z + n * .02f);
            return new(Max(nape, Smooth(line - .010f, line + .006f, p.Y + n * .010f + fine * .006f)), .35f * Smooth(.55f, .58f, p.Y), Smooth(.0090f, .0135f, eye));
        }
        float round = Atan2(Abs(p.X), -(p.Z - .010f)), front = p.Z > .09f ? 0 : 1 - Smooth(.98f, 1.12f, round + n * .22f + .30f * Smooth(.42f, .20f, p.Y)); front *= Smooth(.06f, .14f, p.Y); float below = p.Z > .09f ? Smooth(.004f, -.004f, p.Y - .02f) * .3f : 0;
        return new(1 - Max(below, front * float.Lerp(.72f, 1, Smooth(.20f, .36f, p.Y))) * (1 - .8f * Smooth(.040f, .025f, FromPaws(p))), Min(1, .95f * (1 - front)), 1);
    }
    private static float Fur(Vector3 p, bool head)
    {
        if (head && p.Y > .508f) { float eye = Vector3.Distance(p, Side(EyeAt, p.X > 0 ? 1 : 0)); return (.0034f + .0052f * Smooth(-.100f, -.030f, p.Z)) * Smooth(1.0f, 1.12f, Snub(p)) * Smooth(.0080f, .0115f, eye); }
        return (p.Z > .09f ? float.Lerp(.0105f, .0075f, Smooth(.1f, .45f, p.Z)) : float.Lerp(.0125f, .0095f, Smooth(.40f, .52f, p.Y))) * Smooth(.0120f, .0260f, FromPaws(p));
    }
    /// <summary>Wet hair sticks together: all of one lock leans to one tip.</summary>
    private static (Vector3 Lie, float Tip) Lie(Vector3 p, Vector3 n, Vector3 flow, bool head)
    {
        if (head && p.Y > .508f) flow = p - new Vector3(0, .540f, -.150f) + new Vector3(p.X * .6f, 0, .01f); var lie = flow - n * Vector3.Dot(flow, n); if (lie.LengthSquared() < 1e-9f) return default; lie = Vector3.Normalize(lie);
        // Locks are three times as long as they are wide.
        float size = head ? .0105f : .0165f; var across = Vector3.Cross(n, lie); var q = p / size; var cell = new Vector3(Floor(q.X), Floor(q.Y), Floor(q.Z)); float near = 1e9f, second = 1e9f; var to = Vector3.Zero;
        for (int x = -1; x < 2; x++) for (int y = -1; y < 2; y++) for (int z = -1; z < 2; z++) { var k = cell + new Vector3(x, y, z); int id = (int)(k.X * 73 + k.Y * 179 + k.Z * 283); var o = k + new Vector3(Roll(id, 1), Roll(id, 2), Roll(id, 3)); var d = o - q; d -= n * Vector3.Dot(d, n) * .5f; float l = d.Length(); if (l < near) { second = near; near = l; to = d; } else second = Min(second, l); }
        var pull = across * Vector3.Dot(to, across) * 1.25f + lie * Vector3.Dot(to, lie) * .35f; var bent = lie + pull; return (Vector3.Normalize(bent) * .97f, Smooth(.02f, .45f, second - near));
    }
    private static Vector3 Shell(int side, float u, float v, int inside)
    {
        float x = u * 2 - 1, half = .0128f * Pow(Sin(PI * Min(1, v * .86f + .10f)), .55f), cup = -(1 - x * x) * .0038f * (inside == 1 ? 1.5f : 1) - v * .0015f; var p = new Vector3(cup * -1, -.004f + v * .0225f, x * half); return Side(EarAt + Vector3.Transform(p, Quaternion.CreateFromYawPitchRoll(.55f, 0, -.35f)), side);
    }

    public static readonly (string Name, DogBody.Detail Detail)[] Levels =
    [
        ("near", new(.0095f, .0038f, .0100f, .0028f, .0052f, 7, 15000, .00062f)),
        ("middle", new(.0150f, .0080f, .0180f, .0050f, .0110f, 5, 3000, .0018f, 2)),
        ("shade", new(.0200f, .0140f, .0200f, .0100f, 0, 0, 0, 0, 2))
    ];

    public static SkinPart[] Cast(DogBody.Detail d)
    {
        var trunk = Trunk(); var head = Head(); var chops = Chops(); var body = new Flesh { At = At, Thin = d.Thin }; bool shade = d.Shells == 0; const float collar = .507f;
        var hide = trunk.Skin(shade ? d.Cell : d.Coat, p => p.Y < collar + d.Coat * 1.5f && FromPaws(p) > (p.Y < .06f ? .0085f : .0075f)); var face = head.Skin(d.Face, p => p.Y > collar - d.Face); var chin = chops.Skin(d.Face);
        body.Clay(trunk, Deep(hide, shade ? .004f : .0010f), (p, _) => new(Coat(p, false) with { Z = 0 }, 1));
        body.Clay(head, Deep(face, shade ? .003f : .0006f), (p, _) => { float eye = Vector3.Distance(p, Side(EyeAt, p.X > 0 ? 1 : 0)), mouth = Smooth(.5262f, .5290f, p.Y) + Smooth(-.080f, -.070f, p.Z); return new(Coat(p, true).X, .3f, 0, (.12f + .88f * Smooth(1.00f, 1.10f, Snub(p))) * (.15f + .85f * Smooth(.0092f, .0122f, eye)) * (.35f + .65f * Math.Clamp(mouth, 0, 1))); }, p => new(p.X, p.Y + p.Z * .7f));
        body.Clay(chops, Deep(chin, .0004f), (p, n) => new(.2f, 0, 0, Smooth(.5290f, .5265f, p.Y)));
        if (!shade)
        {
            // A tongue, and small pointed teeth.
            var tongue = new Clay(); tongue.Rod(Jaw, new(0, .5235f, -.066f), new(0, .5275f, -.1060f), .0085f, .0070f, 1.35f, .004f); body.Clay(tongue, tongue.Skin(.0030f), (_, _) => new(0, 0, 3, 1));
            for (int i = 0; i < 16; i++)
            {
                bool under = i >= 8; float a = (i % 8 - 3.5f) / 3.5f, long_ = Abs(Abs(a) - .72f) < .2f ? .0062f : .0030f; var foot = under ? new Vector3(a * .0135f, .5290f, -.1130f + a * a * .010f) : new(a * .0155f, .5310f, -.1165f + a * a * .012f); float down = under ? 1 : -1;
                body.Sheet(6, 3, true, (u, v) => { var (sn, cs) = SinCos(u * Tau); return foot + new Vector3(cs * .0015f * (1 - v), down * long_ * v, sn * .0014f * (1 - v)); }, (_, _) => new(under ? Jaw : Skull, 1), (_, _, _) => new(0, 0, 4, 1), under);
            }
        }
        foreach (bool hand in (bool[])[true, false])
        {
            var paw = Paws(hand); var end = hand ? Fores[4] : Legs[3]; var start = hand ? Fores[2] : Legs[2]; var way = Vector3.Normalize(end - start);
            // Bare and dark, with hair between the knuckles that ends where the toes begin.
            body.Clay(paw, paw.Skin(d.Paw), (p, n) => { float along = Vector3.Dot(p with { X = Abs(p.X) } - start, way) / Vector3.Distance(start, end); return new(.95f, .2f, 0, .35f + .65f * Smooth(.30f, .05f, along)); });
        }
        if (shade) return [body.Part("body", null!)];
        for (int s = 0; s < 2; s++)
        {
            int side = s; float to = s == 0 ? -1 : 1; var eye = Side(EyeAt, side); var out_ = Vector3.Normalize(new Vector3(to * .80f, .22f, -.62f)); var x = Vector3.Normalize(Vector3.Cross(Vector3.UnitY, out_)); var y = Vector3.Cross(out_, x);
            body.Sheet(20, 14, true, (u, v) => { var (sn, cs) = SinCos(-u * Tau); var (b, a) = SinCos(v * PI); return eye + (x * cs * b + y * sn * b + out_ * a) * EyeSize; }, (_, _) => new(Eye + side, 1), (u, v, p) => new(Vector3.Dot(p - eye, x) / EyeSize * .5f * .62f + .5f, Vector3.Dot(p - eye, y) / EyeSize * .5f * .70f + .5f, 2, Vector3.Dot(p - eye, out_) > 0 ? 1 : 0));
            body.Sheet(26, 5, true, (u, v) =>
            {
                var (sn, cs) = SinCos(u * Tau * -to); float ex = .0074f * cs, ey = (sn > 0 ? .0060f : .0050f) * sn * (1 - .22f * cs * cs), wide = 1 + v * .60f; var flat = x * ex * wide + y * ey * wide; float r = EyeSize * 1.05f; var on = eye + flat + out_ * Sqrt(Max(0, r * r - flat.LengthSquared() * (1 - v * .6f)));
                if (v < .01f) return on; var skinned = head.Onto(on); var lid = Vector3.Lerp(on + out_ * .0008f * Sin(v * PI), skinned - out_ * .0005f, Smooth(.3f, 1, v)) - eye; float deep = lid.Length() / (EyeSize * 1.06f); return eye + (deep < 1 ? lid / deep : lid);
            }, (_, _) => new(Skull, 1), (u, v, p) => new(.95f, .3f, 0, .7f * Smooth(.45f, 1.1f, v)), false);
            body.Sheet(16, 12, false, (u, v) => { var (sn, cs) = SinCos(PI * u); var (up, flat) = SinCos(v * PI * .92f); return eye + (x * cs * flat * to + y * up + out_ * sn * flat) * EyeSize * 1.03f; }, (_, _) => new(Lid + side, 1), (u, v, p) => new(.85f, 0, 0, .30f + .62f * Smooth(.01f, .09f, v)), side == 1);
            for (int f = 0; f < 2; f++) { int inner = f; body.Sheet(12, 10, false, (u, v) => Shell(side, u, v, inner), (_, _) => new(Ear + side, 1), (u, v, p) => new(.95f, .3f, 0, inner == 0 ? 1 : .35f + .5f * Smooth(.15f, .5f, Abs(u - .5f))), (side == 0) != (inner == 0)); }
        }
        SkinPart[] parts = [body.Part("body", null!), Pelt("coat", trunk, trunk.Skin(d.Coat, p => p.Y < collar + .016f && FromPaws(p) > .0125f), false), Pelt("face", head, head.Skin(d.FaceFur, p => p.Y > collar - .004f), true), Pelt("chin", chops, chops.Skin(d.FaceFur), true)];
        return [.. parts, Hairs()];

        static Hide Deep(Hide h, float by) => new([.. h.At.Select((p, i) => p - h.Normal[i] * by)], h.Normal, h.Faces);
        SkinPart Pelt(string name, Clay clay, Hide on, bool head)
        {
            var from = new Flesh { At = At }; var v = new Vertex[on.At.Length]; var weights = new SkinWeights[v.Length];
            for (int i = 0; i < v.Length; i++) { var (p, n) = (on.At[i], on.Normal[i]); var (hold, flow) = clay.At(p); weights[i] = from.Weigh(hold); var (lie, tip) = Lie(p, n, flow, head); v[i] = new(p, n, new(Coat(p, head) with { Z = name == "chin" ? 1 : float.Lerp(.45f, 1, tip) * Coat(p, head).Z }, name == "chin" ? .0032f * Smooth(.5290f, .5270f, p.Y) / DogCoat.Longest : Fur(p, head) * (.62f + .38f * tip) / DogCoat.Longest), DogCoat.Flat(lie, n)); }
            return from.Part(name, new Mesh(v, on.Faces), weights);
        }
        SkinPart Hairs()
        {
            var from = new Flesh { At = At }; var points = new List<Vertex>(); var holds = new List<SkinWeights>();
            void One(Vector3 a, Vector3 b, Vector3 c, Vector3 n, Vector3 color, float width, Hold hold) { var w = from.Weigh(hold); foreach (var p in (Vector3[])[a, b, c]) { points.Add(new(p, n, new(color, width / DogCoat.Widest), default)); holds.Add(w); } }
            // Seven hairs begin apart and end in one point: that is what water does to a coat.
            foreach (var (clay, on, many, top) in ((Clay, Hide, int, bool)[])[(trunk, hide, d.Hairs * 5 / 6 / 7, false), (head, face, d.Hairs / 6 / 7, true)])
                foreach (var root in HairStrands.Scatter(new Mesh([.. on.At.Select((p, i) => new Vertex(p, on.Normal[i], Vector4.One, default))], on.Faces), many))
                {
                    var p = root.Position; var n = Vector3.Normalize(root.Normal); float dice = root.Random, length = Fur(p, top) * (1.45f + .9f * dice); if (length < .0045f) continue; var (hold, flow) = clay.At(p); var (lie, _) = Lie(p, n, flow, top); if (lie == default) continue; var across = Vector3.Cross(n, lie);
                    lie = Vector3.Normalize(lie + across * (dice * 7.3f % 1 - .5f) * .45f); var tip = p + lie * length + n * length * (.10f + .20f * (dice * 3.1f % 1));
                    for (int k = 0; k < 7; k++) { float a = Roll(k + (int)(dice * 9999) * 7, 1) - .5f, b = Roll(k + (int)(dice * 9999) * 7, 2); var start = p + across * a * length * .42f - lie * b * length * .30f; var end = tip + across * a * .0008f - lie * b * .0020f; One(start - n * .0008f, Vector3.Lerp(start, end, .55f) + n * length * .10f, end, Vector3.Normalize(n + across * a * .8f), Coat(p, top) with { Z = (dice * 17.3f + k * .05f) % 1 }, d.Width * (top ? .75f : 1), hold); }
                }
            // Whiskers, long and stiff, that droop with their drops.
            for (int s = 0; s < 2; s++) for (int i = 0; i < 26; i++)
            {
                int row = i % 4, at = i / 4; float dice = Roll(i, 7), to = s == 0 ? -1 : 1; var p = head.Onto(Side(new(.0205f + .0040f * (at % 3), .5340f + .0040f * row, -.1200f + .0042f * at), s)); var way = Vector3.Normalize(new Vector3(to, -.22f + .13f * row, -.38f + .16f * at)); float length = .030f + .034f * dice;
                One(p, p + way * length * .55f, p + way * length + new Vector3(0, -.010f - .010f * dice, .004f), Vector3.UnitY, new(0, 0, .9f), d.Width * .55f, new(Skull, 1));
            }
            for (int s = 0; s < 2; s++) for (int i = 0; i < 5; i++) { float to = s == 0 ? -1 : 1; var p = head.Onto(Side(new(.022f + .003f * i, .5745f, -.082f + .004f * i), s)); One(p, p + new Vector3(to * .010f, .010f, -.002f), p + new Vector3(to * .024f, .013f, .004f), Vector3.UnitZ, new(.2f, 0, .8f), d.Width * .45f, new(Skull, 1)); }
            // Hair at the edge of the small ears.
            for (int s = 0; s < 2; s++) for (int i = 0; i < d.Hairs / 80; i++) { float u = Roll(i, 1), v = Roll(i, 2), dice = Roll(i, 3); var p = Shell(s, u, v, i % 2); var up = Vector3.Normalize(Shell(s, u, Min(1, v + .05f), i % 2) - Shell(s, u, v - .05f, i % 2)); var way = Vector3.Normalize(up + new Vector3((s == 0 ? -1 : 1) * (i % 2 == 1 ? .5f : -.3f), 0, .5f + dice - .5f)); One(p, p + way * .003f, p + way * .006f + up * .001f, Vector3.UnitZ, new(i % 2 == 1 ? .6f : .95f, .3f, dice), d.Width * .6f, new(Ear + s, 1)); }
            return from.Part("hairs", new Mesh([.. points], [.. Enumerable.Range(0, points.Count).Select(i => (uint)i)]), [.. holds]);
        }
    }
}
