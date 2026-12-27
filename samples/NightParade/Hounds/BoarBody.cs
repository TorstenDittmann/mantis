using System.Numerics;
using Mantis.Rendering;
using static System.MathF;
using static MantisProject.Hounds.Grain;

namespace MantisProject.Hounds;

using Bone = Mantis.Rendering.Bone;

/// <summary>
/// A wild sow of the mountains: a wedge on short legs. All her weight is in front, the head has no neck, and a crest of bristles stands on her hump, and the tusks are the palest thing on her. She walks on the bones of a hind, with shorter legs and
/// with the head in another place, see <see cref="Take"/>. She looks north (-Z). Her young wear the same body, smaller and with stripes.
/// </summary>
internal static class BoarBody
{
    /// <summary>How much lower she is than a hind, and where her head begins.</summary>
    private const float Lower = .275f; public static readonly Vector3 Nape = new(0, .430f, -.470f), Snout = new(0, .318f, -.862f);
    private static readonly Vector3 Hinge = new(0, .345f, -.560f), Chin = new(0, .292f, -.780f), TailAt = new(0, .478f, .478f), EarAt = new(.060f, .505f, -.520f), EyeAt = new(.0560f, .428f, -.6280f); private const float EyeSize = .0115f;
    private static Vector3 Side(Vector3 v, int side) => DogBody.Side(v, side);
    /// <summary>The legs are pushed together, and the body comes down with them.</summary>
    private static Vector3 Sunk(Vector3 p, int pair) => p with { Y = p.Y * (1 - Lower / HindBody.Joints[pair][0].Y) };
    public static readonly Vector3[][] Joints = [.. HindBody.Joints.Select((j, pair) => j.Select(p => Sunk(p, pair) with { X = p.X * 1.10f }).ToArray())];
    private static bool OnSkull(int b) => b is >= HindBody.Skull and < HindBody.Tail;

    public static readonly (Vector3 At, Quaternion Turn)[] Bind = Build();
    public static readonly Frame Frame = new([.. Bind.Select((b, i) => new Bone($"boar{i}", -1, b.At, b.Turn, Vector3.One))], At, _ => .46f, p => p);
    public static Matrix4x4 At(int bone) => Matrix4x4.CreateFromQuaternion(Bind[bone].Turn) * Matrix4x4.CreateTranslation(Bind[bone].At);
    private static (Vector3, Quaternion)[] Build()
    {
        var x = Vector3.UnitX; var b = HindBody.Bind.Select(h => (h.At - new Vector3(0, Lower, 0), h.Turn)).ToArray(); b[HindBody.Skull] = DogBody.Frame(Nape, Snout, x); b[HindBody.Jaw] = DogBody.Frame(Hinge, Chin, x); b[HindBody.Tail] = (TailAt, Quaternion.Identity); b[HindBody.Throat] = b[HindBody.Neck] = (new(0, .440f, -.330f), Quaternion.Identity);
        for (int s = 0; s < 2; s++) { b[HindBody.Ear + s] = (Side(EarAt, s), Quaternion.Identity); b[HindBody.Lid + s] = b[HindBody.Eye + s] = (Side(EyeAt, s), Quaternion.Identity); }
        for (int l = 0; l < 4; l++) for (int k = 0; k < 4; k++) b[HindBody.Leg + l * 4 + k] = DogBody.Frame(Side(Joints[l / 2][k], l % 2), Side(Joints[l / 2][k + 1], l % 2), x); return b;
    }

    /// <summary>The bones of a hind that moves as those of a boar. The head follows only a part of what the long neck does.</summary>
    public static void Take(Bone[] from, Bone[] to)
    {
        var drop = new Vector3(0, Lower, 0); Quaternion Turned(int b) => Quaternion.Normalize(from[b].Rotation * Quaternion.Conjugate(HindBody.Bind[b].Turn));
        for (int b = 0; b < HindBody.Neck; b++) to[b] = from[b] with { Translation = from[b].Translation - drop };
        var chest = Turned(HindBody.Chest); Vector3 Hung(int by, Vector3 at) => to[by].Translation + Vector3.Transform(at - Bind[by].At, chest);
        // The neck takes a fifth of it and the head less than half, or she would swallow herself.
        var neck = Quaternion.Slerp(chest, Turned(HindBody.Neck), .16f); var root = Hung(HindBody.Chest, Bind[HindBody.Neck].At); to[HindBody.Neck] = to[HindBody.Throat] = new(from[HindBody.Neck].Name, -1, root, neck, Vector3.One);
        var turn = Quaternion.Slerp(neck, Turned(HindBody.Skull), .42f); var nape = root + Vector3.Transform(Nape - Bind[HindBody.Neck].At, neck); var back = Quaternion.Normalize(turn * Quaternion.Conjugate(Turned(HindBody.Skull)));
        for (int b = HindBody.Skull; b < HindBody.Tail; b++) to[b] = from[b] with { Translation = nape + Vector3.Transform(Bind[b].At - Nape, turn), Rotation = b == HindBody.Skull ? Quaternion.Normalize(turn * Bind[b].Turn) : b == HindBody.Jaw ? Quaternion.Normalize(back * from[b].Rotation * Quaternion.Conjugate(HindBody.Bind[b].Turn) * Bind[b].Turn) : Quaternion.Normalize(back * from[b].Rotation) };
        var rump = Turned(HindBody.Pelvis); to[HindBody.Tail] = from[HindBody.Tail] with { Translation = to[HindBody.Pelvis].Translation + Vector3.Transform(TailAt - Bind[HindBody.Pelvis].At, rump), Scale = Vector3.One };
        Span<Vector3> at = stackalloc Vector3[5]; for (int l = 0; l < 4; l++)
        {
            int pair = l / 2, first = HindBody.Leg + l * 4; for (int k = 0; k < 4; k++) at[k] = Sunk(from[first + k].Translation, pair); float low = Vector3.Distance(HindBody.Joints[pair][3], HindBody.Joints[pair][4]); at[4] = Sunk(from[first + 3].Translation + Vector3.Transform(Vector3.UnitY, from[first + 3].Rotation) * low, pair);
            for (int k = 0; k < 4; k++) { float wide = (l % 2 == 0 ? -1 : 1) * HindBody.Joints[pair][k].X * .10f; at[k].X += wide; if (k == 3) at[4].X += wide; }
            for (int k = 0; k < 4; k++) { var (p, q) = DogBody.Frame(at[k], at[k + 1], Vector3.UnitX); to[first + k] = new(from[first + k].Name, -1, p, q, new(1, Vector3.Distance(at[k], at[k + 1]) / Vector3.Distance(Joints[pair][k], Joints[pair][k + 1]), 1)); }
        }
    }

    // ---------------------------------------------------------------- the clay

    private const int Chest = HindBody.Chest, Loin = HindBody.Loin, Pelvis = HindBody.Pelvis, Neck = HindBody.Neck, Skull = HindBody.Skull, Jaw = HindBody.Jaw, Leg = HindBody.Leg;
    private static readonly Vector3 Back = Vector3.Normalize(new(0, -.30f, 1)), Down = new(0, -1, .15f);
    private static Clay Trunk()
    {
        var c = new Clay { Loose = p => float.Lerp(.012f, .060f, Smooth(.20f, .34f, p.Y)) };
        c.Egg(Chest, new(0, .392f, -.150f), new(.124f, .170f, .250f), .08f, Back).Egg(Chest, new(0, .478f, -.262f), new(.100f, .172f, .180f), .10f, Back).Egg(Loin, new(0, .392f, .090f), new(.106f, .134f, .250f), .10f, Back).Egg(Pelvis, new(0, .400f, .325f), new(.102f, .120f, .150f), .09f, Back)
         .Rod(Chest, new(0, .632f, -.275f), new(0, .548f, -.05f), .040f, .036f, .8f, .09f, Back).Rod(Loin, new(0, .548f, -.05f), new(0, .500f, .18f), .036f, .036f, .9f, .09f, Back).Rod(Pelvis, new(0, .500f, .18f), new(0, .470f, .40f), .036f, .034f, .95f, .08f, Back)
         .Rod(Neck, new(0, .448f, -.310f), new(0, .425f, -.470f), .158f, .122f, .80f, .10f, Back).Egg(Neck, new(0, .335f, -.400f), new(.080f, .085f, .130f), .09f, Back);
        for (int e = 0; e < 2; e++) for (int l = 0; l < 2; l++)
        {
            var j = Joints[l]; int bone = Leg + (l * 2 + e) * 4; Vector3 J(int k) => Side(j[k], e);
            if (l == 0) c.Egg(Chest, Side(new(.080f, .400f, -.290f), e), new(.052f, .120f, .100f), .08f, Down).Rod(bone, J(0), J(1), .072f, .056f, .70f, .06f, Down).Rod(bone + 1, J(1), Vector3.Lerp(J(1), J(2), .6f), .0520f, .0320f, .85f, .04f, Down).Rod(bone + 1, Vector3.Lerp(J(1), J(2), .6f), J(2), .0320f, .0250f, 1, .016f, Down).Egg(bone + 1, J(2), new(.0255f, .026f, .0260f), .014f, Down);
            else c.Egg(Pelvis, Side(new(.076f, .375f, .345f), e), new(.056f, .115f, .110f), .08f, Down).Rod(bone, J(0), J(1), .092f, .062f, .62f, .08f, Down).Rod(bone + 1, J(1), Vector3.Lerp(J(1), J(2), .55f), .068f, .0400f, .74f, .05f, Down).Rod(bone + 1, Vector3.Lerp(J(1), J(2), .55f), J(2), .0400f, .0235f, .80f, .03f, Down).Egg(bone + 1, J(2) + new Vector3(0, .003f, .006f), new(.0215f, .026f, .0270f), .014f, Down);
            c.Rod(bone + 2, J(2), J(3), .0225f, .0190f, .92f, .012f, Down).Egg(bone + 2, J(3), new(.0220f, .0190f, .0230f), .012f, Down);
            for (int t = -1; t < 2; t += 2) c.Rod(bone + 3, J(3) + new Vector3(t * .010f, -.008f, -.002f), J(4) + new Vector3(t * .0130f, .015f, .014f), .0175f, .0180f, .85f, .006f, Down).Egg(bone + 2, J(3) + new Vector3(t * .017f, -.008f, .022f), new(.0065f, .0120f, .0075f), .005f, Down);
        }
        return c;
    }
    private static float Snub(Vector3 p) => ((p - new Vector3(0, .3170f, -.8620f)) / new Vector3(.0400f, .0400f, .0260f)).Length();
    private static Clay Head()
    {
        var c = new Clay { Loose = _ => .022f }; var flow = Vector3.Normalize(new(0, .20f, 1));
        c.Rod(Neck, new(0, .425f, -.420f), new(0, .420f, -.485f), .114f, .100f, .82f, .06f, flow).Rod(Neck, new(0, .345f, -.420f), new(0, .345f, -.545f), .095f, .066f, .85f, .06f, flow).Egg(Skull, new(0, .430f, -.535f), new(.0760f, .0800f, .1050f), .04f, flow)
         // A long straight face that ends in a round flat disc.
         .Rod(Skull, new(0, .452f, -.560f), new(0, .347f, -.830f), .0440f, .0270f, 1.10f, .03f, flow).Rod(Skull, new(0, .388f, -.560f), new(0, .324f, -.830f), .0600f, .0300f, .92f, .03f, flow).Egg(Skull, new(0, .3180f, -.8500f), new(.0370f, .0365f, .0170f), .012f, flow);
        for (int e = 0; e < 2; e++)
        {
            Vector3 S(float x, float y, float z) => Side(new(x, y, z), e);
            c.Egg(Skull, S(.0480f, .378f, -.5650f), new(.0330f, .0680f, .0780f), .05f, Vector3.Normalize(S(.3f, -.35f, 1))).Rod(Skull, S(.0440f, .447f, -.6500f), S(.0580f, .455f, -.5950f), .0110f, .0140f, 1, .026f, flow).Rod(Skull, S(.0400f, .402f, -.6700f), S(.0600f, .402f, -.6050f), .0120f, .0170f, 1, .024f, flow)
             // The lip bulges over the tusk.
             .Rod(Skull, S(.0330f, .328f, -.7000f), S(.0270f, .303f, -.8200f), .0170f, .0130f, 1, .016f, flow).Egg(Skull, S(.0330f, .3170f, -.7650f), new(.0130f, .0130f, .0230f), .012f, flow);
        }
        for (int e = 0; e < 2; e++) c.Cut(Side(EyeAt + new Vector3(.003f, 0, 0), e), Side(EyeAt + new Vector3(.018f, .001f, -.012f), e), .0088f, .0120f, .008f).Cut(Side(new(.0135f, .3200f, -.8900f), e), Side(new(.0120f, .3215f, -.8480f), e), .0088f, .0066f, .003f);
        return c;
    }
    private static Clay Chops()
    {
        var c = new Clay { Loose = _ => .022f }; var flow = Vector3.Normalize(new(0, -.1f, 1)); c.Rod(Jaw, new(0, .3180f, -.580f), new(0, .2860f, -.8050f), .0400f, .0170f, 1.0f, .02f, flow); for (int e = 0; e < 2; e++) c.Rod(Jaw, Side(new(.0360f, .3350f, -.560f), e), Side(new(.0120f, .2900f, -.8000f), e), .0280f, .0130f, .8f, .02f, flow); return c;
    }

    // ---------------------------------------------------------------- the coat

    private static bool OnHead(Vector3 p) => p.Z < -.535f && p.Y > .23f;
    /// <summary>x: pale to brown. y: black tips. z: clean and dry.</summary>
    private static Vector3 Coat(Vector3 p)
    {
        float n = Cloud(p * 8) - .5f, fine = Cloud(p * 36 + new Vector3(3)) - .5f, x = Abs(p.X);
        // Rust on the flanks, soot on legs, snout and crest, and one pale streak from the mouth over the cheek.
        if (OnHead(p)) { float cheek = Smooth(.030f, .045f, x + n * .02f) * Smooth(.342f, .356f, p.Y + n * .02f) * Smooth(.418f, .404f, p.Y + n * .02f) * Smooth(-.80f, -.77f, p.Z); return new(1 - cheek, Max(Smooth(-.735f, -.765f, p.Z + fine * .02f), Smooth(.030f, .018f, x + n * .02f) * Smooth(.38f, .40f, p.Y)) * (1 - cheek), 1); }
        float legs = Smooth(.235f, .205f, p.Y + n * .05f), crest = Smooth(.060f, .042f, x + n * .03f) * Smooth(.46f, .49f, p.Y), mane = Smooth(-.300f, -.330f, p.Z + n * .08f + (p.Y - .45f) * .3f); return new(1 - .55f * Smooth(.31f, .28f, p.Y + n * .04f) * Smooth(.12f, .10f, x), Max(Max(legs, crest), mane), 1);
    }
    private static float Fur(Vector3 p, Vector3 n)
    {
        if (OnHead(p)) { float eye = Vector3.Distance(p, Side(EyeAt, p.X > 0 ? 1 : 0)); return (.0055f + .0240f * Smooth(-.70f, -.545f, p.Z)) * Smooth(1.0f, 1.12f, Snub(p)) * Smooth(.0125f, .0170f, eye); } if (p.Y < .020f) return 0;
        float body = float.Lerp(.0070f, .0300f, Smooth(.15f, .32f, p.Y)), crest = Smooth(.055f, .010f, Abs(p.X)) * Smooth(.45f, .53f, p.Y) * float.Lerp(.030f, .012f, Smooth(-.30f, .30f, p.Z)), mane = Smooth(-.25f, -.42f, p.Z) * .008f; return body + crest + mane;
    }
    private static Vector3 Lie(Vector3 p, Vector3 n, Vector3 flow)
    {
        if (OnHead(p)) flow = p - new Vector3(0, .33f, -.95f); var lie = flow - n * Vector3.Dot(flow, n); if (lie.LengthSquared() < 1e-9f) return default; float up = Smooth(.055f, .010f, Abs(p.X)) * Smooth(.45f, .53f, p.Y); return Vector3.Normalize(lie) * (.82f - .32f * up);
    }
    /// <summary>A small upright ear, open to the front.</summary>
    private static Vector3 Leaf(int side, float u, float v, int inside)
    {
        float a = u * 2 - 1, half = .0370f * Pow(Max(0, 1 - Pow(Max(0, v), 1.7f)), .62f) * (.80f + .35f * v) + .001f, cup = (1 - a * a) * .0200f * (1 - .5f * v) - (inside == 1 ? .0020f : 0); return Side(EarAt + Vector3.Transform(new(a * half, -.012f + v * .098f, cup), Quaternion.CreateFromYawPitchRoll(-.55f, .30f, -.42f)) * 1.50f + new Vector3(.006f, .010f, -.022f), side);
    }

    public static readonly (string Name, DogBody.Detail Detail)[] Levels =
    [
        ("near", new(.0150f, .0070f, .0180f, .0110f, 0, 1, 0, 0, 1, 9000)), ("middle", new(.0200f, .0120f, .0240f, .0150f, 0, 1, 0, 0, 1.8f, 6000)), ("far", new(.0300f, .0210f, .0340f, .0230f, 0, 1, 0, 0, 3.2f, 4000)), ("shade", new(.0320f, .0260f, .0420f, 0, 0, 0, 0, 0, 4))
    ];

    public static SkinPart[] Cast(DogBody.Detail d)
    {
        var trunk = Trunk(); var head = Head(); var chops = Chops(); var body = new Flesh { At = At, Thin = d.Thin }; bool shade = d.Shells == 0; const float knee = .20f; static bool Front(Vector3 p) => p.Z < -.475f; static bool Rear(Vector3 p) => p.Z > -.515f;
        var high = trunk.Skin(d.Coat, p => p.Y > knee - d.Coat * 1.6f && Rear(p)); var low = trunk.Skin(d.Paw > 0 ? d.Paw : d.Cell, p => p.Y < knee); var face = head.Skin(d.Face, Front); var chin = chops.Skin(d.Face); Vector4 Hide(Vector3 p, Vector3 n) { var c = Coat(p); return p.Y < .034f ? new(1, 1, 0, 1) : new(c.X, c.Y, 0, 1); }
        if (shade) { foreach (var piece in (Hide[])[high, low]) body.Clay(trunk, Painted.Wide(piece, .4f, Fur), Hide); body.Clay(head, face, Hide); body.Clay(chops, chin, Hide); for (int s = 0; s < 2; s++) { int side = s; body.Sheet(4, 4, false, (u, v) => Leaf(side, u, v, 0), (_, _) => new(HindBody.Ear + side, 1), (_, _, _) => new(1, .8f, 0, 1)); } new Painted.Tufts(Bristle, Fur, Lie, Coat).Grow(body, trunk, high, 3000, .34f, []); return [body.Part("body", null!)]; }
        foreach (var (piece, share) in ((Hide, float)[])[(high, .62f), (low, .5f)]) body.Hung(trunk, Painted.Wide(piece, share, Fur), piece.At, Hide, Painted.Metres);
        body.Hung(head, Painted.Wide(face, .5f, Fur), face.At, (p, n) => { var c = Coat(p); float eye = Vector3.Distance(p, Side(EyeAt, p.X > 0 ? 1 : 0)), hole = Min(1, Vector2.Distance(new(Abs(p.X), p.Y), new(.0135f, .3200f)) / .0105f); return new(c.X, c.Y, Smooth(1.06f, .98f, Snub(p)), (.18f + .82f * Smooth(.0130f, .0180f, eye)) * (p.Z < -.845f ? .10f + .90f * Smooth(.70f, 1.05f, hole) : 1)); }, p => new(p.X, p.Y + p.Z * .7f));
        body.Clay(chops, chin, (p, n) => { var c = Coat(p); return new(c.X, c.Y, 0, 1); });
        for (int s = 0; s < 2; s++)
        {
            int side = s; float to = s == 0 ? -1 : 1; var eye = Side(EyeAt, side); var out_ = Vector3.Normalize(new Vector3(to, .10f, -.50f)); var x = Vector3.Normalize(Vector3.Cross(Vector3.UnitY, out_)); var y = Vector3.Cross(out_, x);
            body.Sheet(18, 12, true, (u, v) => { var (sn, cs) = SinCos(-u * Tau); var (b, a) = SinCos(v * PI); return eye + (x * cs * b + y * sn * b + out_ * a) * EyeSize; }, (_, _) => new(HindBody.Eye + side, 1), (u, v, p) => new(Vector3.Dot(p - eye, x) / EyeSize * .31f + .5f, Vector3.Dot(p - eye, y) / EyeSize * .40f + .5f, 2, Vector3.Dot(p - eye, out_) > 0 ? 1 : 0));
            body.Sheet(24, 5, true, (u, v) =>
            {
                var (sn, cs) = SinCos(u * Tau * -to); float ex = .0095f * cs, ey = (sn > 0 ? .0056f : .0050f) * sn * (1 - .30f * cs * cs), wide = 1 + v * .95f; var flat = x * ex * wide + y * ey * wide; float r = EyeSize * 1.045f; var on = eye + flat + out_ * Sqrt(Max(0, r * r - flat.LengthSquared() * (1 - v * .6f)));
                if (v < .01f) return on; var skinned = head.Onto(on); var off = skinned - on; if (off.Length() > .0045f) skinned = on + off * (.0045f / off.Length()); var lid = Vector3.Lerp(on + out_ * .0014f * Sin(v * PI), skinned - out_ * .0008f, Smooth(.3f, 1, v)) - eye; float deep = lid.Length() / (EyeSize * 1.06f); return eye + (deep < 1 ? lid / deep : lid);
            }, (_, _) => new(Skull, 1), (u, v, p) => new(.95f, .6f, 0, .12f + .88f * Smooth(.12f, .75f, v)), false);
            body.Sheet(14, 10, false, (u, v) => { var (sn, cs) = SinCos(PI * u); var (up, flat) = SinCos(v * PI * .92f); return eye + (x * cs * flat * to + y * up + out_ * sn * flat) * EyeSize * 1.028f; }, (_, _) => new(HindBody.Lid + side, 1), (u, v, p) => new(.9f, .4f, 0, .30f + .62f * Smooth(.01f, .09f, v)), side == 1);
            for (int f = 0; f < 2; f++) { int inner = f; body.Sheet(16, 14, false, (u, v) => Leaf(side, u, v, inner), (_, _) => new(HindBody.Ear + side, 1), (u, v, p) => new(.95f, inner == 0 ? .8f : .9f, 0, inner == 0 ? 1 : .30f + .5f * Smooth(.05f, .75f, v)), (side == 0) != (inner == 0)); }
            // A tusk that turns up out of the lip and stands away from it, larger than it is: that is the end one keeps away from.
            body.Sheet(8, 6, true, (u, v) => { var (sn, cs) = SinCos(u * Tau); float r = .0115f * Pow(1 - v, .6f) + .0004f; return Side(new(.0400f + .0400f * Sin(v * 1.9f) + cs * r, .3060f + .1120f * v, -.7720f + .0300f * v * v + sn * r), side); }, (_, _) => new(Skull, 1), (_, _, _) => new(0, 0, 4, 1), side == 1);
        }
        // A thin tail with a brush at its end.
        Vector3 Tail(float u, float v) { var (sn, cs) = SinCos(u * Tau); float r = .0110f * (1 - .5f * v) * Pow(Max(.02f, Sin(PI * Min(1, v * .5f + .5f))), .4f); return TailAt + new Vector3(cs * r, -.150f * v + sn * r * .3f, .010f + .028f * Sin(v * 2) + sn * r); }
        body.Sheet(8, 8, true, Tail, (_, _) => new(HindBody.Tail, 1), (u, v, _) => new(.9f, .5f + .5f * v, 0, 1), true);
        for (int t = 0; t < 3; t++) { var way = Vector3.Normalize(new Vector3((t - 1) * .25f, -1, .1f)); Painted.Stroke(body, Tail(.25f, .80f), way, Vector3.Normalize(new Vector3((t - 1) * .5f, .1f, 1) - way * Vector3.Dot(new((t - 1) * .5f, .1f, 1), way)), .085f, .026f, .10f, .002f, new(HindBody.Tail, 1), new(1, 1, 0), t * .3f); }
        var taken = new List<(Vector3 At, float Room)>(); new Painted.Tufts(Bristle, Fur, Lie, Coat).Grow(body, trunk, high, d.Locks, .34f, taken); new Painted.Tufts(Bristle, Fur, Lie, Coat).Grow(body, head, face, d.Locks / 2, .3f, taken);
        return [body.Part("body", null!)];

        // How long a tuft is, how broad, and how far its point stands away: a crest from the brow over the hump, that says where all her weight is.
        static (float, float, float) Bristle(Vector3 p, Vector3 n)
        {
            float x = Abs(p.X);
            if (OnHead(p)) return p.Z < -.665f ? default : p.Y > .47f && x < .030f ? (.080f, .036f, .40f) : x > .045f && p.Y is > .30f and < .44f && p.Z > -.640f ? (.078f, .038f, .26f) : default;
            if (p.Y > .47f && x < .050f && n.Y > .3f) return p.Z < .10f ? (.120f, .046f, .52f) : (.084f, .040f, .26f);
            if (p.Z < -.22f && p.Y > .27f) return (.100f, .048f, .18f);
            if (n.Y < -.55f && p.Y > .22f && x < .070f) return (.070f, .038f, .14f);
            if (p.Z > .37f && p.Y is > .27f and < .46f && n.Z > .2f) return (.074f, .038f, .22f);
            return default;
        }
    }

    /// <summary>The coat of a young one: yellow brown with six pale stripes from the shoulder to the rump.</summary>
    public static Vector4 Striped(Vector4 c, Vector3 p)
    {
        if (p.Y < .034f) return c;         if (OnHead(p)) return c with { X = .30f + .62f * c.X, Y = c.Y * .45f }; float n = Cloud(p * 14) - .5f, round = Atan2(Abs(p.X), p.Y - .38f), line = Abs(Sin((round + n * .10f) * 5.2f)), on = Smooth(-.38f, -.28f, p.Z + n * .05f) * Smooth(.44f, .36f, p.Z) * Smooth(.26f, .31f, p.Y); return c with { X = Math.Clamp(float.Lerp(.66f, line > .5f ? .97f : .0f, on * Smooth(.0f, .16f, Abs(line - .5f))), 0, 1), Y = c.Y * .30f + .55f * on * Smooth(.55f, .85f, line) };
    }
    /// <summary>A young one has a large head and a short face.</summary>
    public static Vector3 Young(Vector3 p) { if (p.Z > -.42f) { float low = Smooth(.30f, -.05f, p.Z); return p with { X = p.X * .92f, Y = p.Y > .47f ? .47f + (p.Y - .47f) * float.Lerp(.85f, .42f, low) : p.Y }; } float on = Smooth(-.42f, -.50f, p.Z); var to = Nape + (p - Nape) * new Vector3(1.22f, 1.18f, p.Z < -.60f ? 1 : 1.1f); if (p.Z < -.60f) to.Z = Nape.Z + (-.60f - Nape.Z) * 1.1f + (p.Z + .60f) * .72f; return Vector3.Lerp(p, to, on); }
}
