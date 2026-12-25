using System.Numerics;
using Mantis.Rendering;
using static System.MathF;
using static MantisProject.Hounds.Grain;

namespace MantisProject.Hounds;

using Bone = Mantis.Rendering.Bone;

/// <summary>
/// A hind of the Japanese deer in her autumn coat, 80 centimetres at the withers: a deep chest on thin legs, a long neck, ears like spoons and
/// large dark eyes. Grey brown, with a pale throat and a white mirror behind. She looks north (-Z), her left side is at -X.
/// </summary>
internal static class HindBody
{
    public const int Pelvis = 0, Loin = 1, Chest = 2, Neck = 3, Throat = 4, Skull = 5, Jaw = 6, Ear = 7, Lid = 9, Eye = 11, Tail = 13, Leg = 14, Bones = 30;

    public static readonly Vector3 Root = new(0, .765f, .420f), Middle = new(0, .735f, .10f), Heart = new(0, .705f, -.14f), Withers = new(0, .745f, -.310f), Bend = new(0, .935f, -.455f), Nape = new(0, 1.130f, -.520f),
        Snout = new(0, 1.085f, -.745f), Hinge = new(0, 1.095f, -.560f), Chin = new(0, 1.052f, -.715f), EarAt = new(.046f, 1.172f, -.522f), EyeAt = new(.0415f, 1.135f, -.6120f), TailAt = new(0, .790f, .470f);
    /// <summary>The joints of the right legs, forelegs first: shoulder or hip, elbow or knee, wrist or hock, fetlock, tip of the hoof.</summary>
    public static readonly Vector3[][] Joints =
    [
        [new(.078f, .600f, -.325f), new(.082f, .490f, -.215f), new(.070f, .275f, -.245f), new(.066f, .078f, -.240f), new(.066f, .008f, -.285f)],
        [new(.075f, .680f, .340f), new(.108f, .510f, .225f), new(.076f, .345f, .455f), new(.070f, .080f, .410f), new(.070f, .008f, .365f)]
    ];
    private static float Roll(int i, int k) => Mantis.Core.SeededNoise.At(i, k);
    public const float EyeSize = .0165f;
    private static Vector3 Side(Vector3 v, int side) => DogBody.Side(v, side);

    public static readonly (Vector3 At, Quaternion Turn)[] Bind = Build();
    public static readonly Frame Frame = new([.. Bind.Select((b, i) => new Bone($"hind{i}", -1, b.At, b.Turn, Vector3.One))], At, _ => .34f, p => p);
    public static Matrix4x4 At(int bone) => Matrix4x4.CreateFromQuaternion(Bind[bone].Turn) * Matrix4x4.CreateTranslation(Bind[bone].At);

    private static (Vector3, Quaternion)[] Build()
    {
        var x = Vector3.UnitX; var b = new (Vector3, Quaternion)[Bones];
        b[Pelvis] = DogBody.Frame(Middle, Root, x); b[Loin] = DogBody.Frame(Middle, Heart, x); b[Chest] = DogBody.Frame(Heart, Withers, x); b[Neck] = DogBody.Frame(Withers, Bend, x); b[Throat] = DogBody.Frame(Bend, Nape, x); b[Skull] = DogBody.Frame(Nape, Snout, x); b[Jaw] = DogBody.Frame(Hinge, Chin, x); b[Tail] = (TailAt, Quaternion.Identity);
        for (int s = 0; s < 2; s++) { b[Ear + s] = (Side(EarAt, s), Quaternion.Identity); b[Lid + s] = b[Eye + s] = (Side(EyeAt, s), Quaternion.Identity); }
        for (int l = 0; l < 4; l++) for (int k = 0; k < 4; k++) b[Leg + l * 4 + k] = DogBody.Frame(Side(Joints[l / 2][k], l % 2), Side(Joints[l / 2][k + 1], l % 2), x);
        return b;
    }

    private static readonly Vector3 Back = Vector3.Normalize(new(0, -.22f, 1)), Down = new(0, -1, .1f);

    private static Clay Trunk()
    {
        var c = new Clay { Loose = p => float.Lerp(.014f, .050f, Smooth(.42f, .60f, p.Y)) };
        // A deep narrow chest, a belly that rises behind, and a round croup.
        c.Egg(Chest, new(0, .610f, -.150f), new(.106f, .156f, .235f), .06f, Back).Egg(Chest, new(0, .620f, -.320f), new(.078f, .118f, .080f), .07f, Down).Egg(Loin, new(0, .655f, .10f), new(.108f, .128f, .235f), .08f, Back).Egg(Pelvis, new(0, .695f, .340f), new(.112f, .112f, .146f), .07f, Back)
         .Rod(Chest, new(0, .755f, -.280f), new(0, .735f, -.10f), .044f, .042f, .9f, .07f, Back).Rod(Loin, new(0, .735f, -.10f), new(0, .752f, .16f), .042f, .044f, .9f, .07f, Back).Rod(Pelvis, new(0, .752f, .16f), new(0, .765f, .38f), .044f, .040f, .95f, .07f, Back)
         .Rod(Neck, new(0, .690f, -.300f), Bend + new Vector3(0, -.012f, .012f), .112f, .066f, .70f, .08f, Vector3.Normalize(new(0, -.8f, .4f))).Rod(Throat, Bend + new Vector3(0, -.012f, .012f), Nape + new Vector3(0, -.015f, -.010f), .064f, .048f, .82f, .05f, Vector3.Normalize(new(0, -.95f, .3f)));
        for (int e = 0; e < 2; e++) for (int l = 0; l < 2; l++)
        {
            var j = Joints[l]; int bone = Leg + (l * 2 + e) * 4; Vector3 J(int k) => Side(j[k], e);
            if (l == 0) c.Rod(Chest, Side(new(.062f, .730f, -.250f), e), J(0), .046f, .060f, .62f, .06f, Down).Rod(bone, J(0), J(1), .056f, .040f, .72f, .05f, Down).Egg(bone, Side(new(.080f, .560f, -.205f), e), new(.030f, .066f, .044f), .05f, Down)
                .Rod(bone + 1, J(1), Vector3.Lerp(J(1), J(2), .55f), .0450f, .0235f, .85f, .04f, Down).Rod(bone + 1, Vector3.Lerp(J(1), J(2), .55f), J(2), .0235f, .0190f, 1, .015f, Down).Egg(bone + 1, J(2), new(.0205f, .029f, .0215f), .014f, Down);
            else c.Rod(Pelvis, J(0), Vector3.Lerp(J(0), J(1), .3f), .098f, .088f, .60f, .08f, Down).Egg(Pelvis, Side(new(.074f, .640f, .365f), e), new(.046f, .085f, .085f), .07f, Down).Rod(bone, Vector3.Lerp(J(0), J(1), .5f), J(1), .078f, .052f, .60f, .08f, Down).Egg(bone, Side(new(.078f, .555f, .325f), e), new(.042f, .085f, .085f), .07f, Down).Rod(bone, Side(new(.080f, .560f, .395f), e), Side(new(.080f, .440f, .425f), e), .044f, .022f, .66f, .06f, Down).Rod(bone + 1, J(1), Vector3.Lerp(J(1), J(2), .5f), .062f, .0370f, .74f, .05f, Down).Rod(bone + 1, Vector3.Lerp(J(1), J(2), .5f), J(2), .0370f, .0195f, .76f, .03f, Down)
                .Egg(bone + 1, J(2) + new Vector3(0, .004f, .006f), new(.0180f, .030f, .0245f), .014f, Down);
            // The cannon bone with its tendon behind, the fetlock, and two hooves.
            c.Rod(bone + 2, J(2), J(3), .0165f, .0140f, .90f, .012f, Down).Rod(bone + 2, J(2) + new Vector3(0, -.03f, .014f), J(3) + new Vector3(0, .02f, .012f), .0095f, .0090f, .8f, .010f, Down).Egg(bone + 2, J(3), new(.0175f, .0200f, .0190f), .012f, Down);
            for (int t = -1; t < 2; t += 2) c.Rod(bone + 3, J(3) + new Vector3(t * .008f, -.008f, -.002f), J(4) + new Vector3(t * .0105f, .020f, .012f), .0135f, .0130f, .85f, .006f, Down).Egg(bone + 2, J(3) + new Vector3(t * .010f, -.014f, .018f), new(.0050f, .0095f, .0060f), .005f, Down);
        }
        return c;
    }

    private static Clay Head()
    {
        var c = new Clay { Loose = _ => .016f }; var flow = Vector3.Normalize(new(0, .12f, 1));
        c.Egg(Skull, new(0, 1.142f, -.552f), new(.0530f, .0500f, .0720f), .02f, flow).Rod(Throat, new(0, 1.055f, -.505f), Nape + new Vector3(0, -.015f, -.010f), .054f, .048f, .85f, .05f, Vector3.Normalize(new(0, -.9f, .4f)))
        // A long straight bridge, that narrows and ends in a broad soft nose.
         .Rod(Skull, new(0, 1.146f, -.610f), new(0, 1.100f, -.735f), .0270f, .0170f, 1.05f, .02f, flow).Rod(Skull, new(0, 1.108f, -.600f), new(0, 1.083f, -.730f), .0330f, .0185f, .80f, .02f, flow);
        for (int e = 0; e < 2; e++)
        {
            Vector3 S(float x, float y, float z) => Side(new(x, y, z), e);
            c.Egg(Skull, S(.0300f, 1.103f, -.5720f), new(.0200f, .0420f, .0480f), .03f, Vector3.Normalize(S(.3f, -.3f, 1))).Rod(Skull, S(.0400f, 1.156f, -.6260f), S(.0480f, 1.154f, -.5850f), .0070f, .0070f, 1, .018f, flow).Rod(Skull, S(.0300f, 1.116f, -.6500f), S(.0460f, 1.114f, -.5900f), .0090f, .0110f, 1, .018f, flow)
             .Egg(Skull, S(.0105f, 1.0900f, -.7400f), new(.0130f, .0140f, .0150f), .010f, flow)
             // The upper lip hangs over the lower one.
             .Rod(Skull, S(.0210f, 1.0850f, -.6300f), S(.0110f, 1.0775f, -.7380f), .0120f, .0105f, 1, .012f, flow);
        }
        for (int e = 0; e < 2; e++) c.Cut(Side(EyeAt + new Vector3(.004f, 0, 0), e), Side(EyeAt + new Vector3(.018f, .001f, -.010f), e), .0125f, .0175f, .010f).Cut(Side(new(.0105f, 1.0935f, -.7610f), e), Side(new(.0135f, 1.0960f, -.7480f), e), .0042f, .0030f, .004f).Cut(Side(new(.034f, 1.118f, -.655f), e), Side(new(.037f, 1.124f, -.640f), e), .0030f, .0020f, .006f);
        c.Cut(new(0, 1.0865f, -.7580f), new(0, 1.0720f, -.7520f), .0014f, .0012f, .004f);
        return c;
    }
    private static Clay Chops()
    {
        var c = new Clay { Loose = _ => .016f }; var flow = Vector3.Normalize(new(0, -.1f, 1));
        c.Rod(Jaw, new(0, 1.0630f, -.600f), new(0, 1.0600f, -.7280f), .0150f, .0100f, 1.0f, .012f, flow); for (int e = 0; e < 2; e++) c.Rod(Jaw, Side(new(.0170f, 1.0720f, -.575f), e), Side(new(.0050f, 1.0600f, -.7250f), e), .0125f, .0085f, .8f, .012f, flow);
        return c;
    }

    private static bool OnHead(Vector3 p) => p.Y > 1.02f && p.Z < -.50f;
    private static float Snub(Vector3 p) => ((p - new Vector3(0, 1.0925f, -.7520f)) / new Vector3(.0235f, .0160f, .0130f)).Length();
    /// <summary>x: brown to pale. y: dark tips. z: clean and dry.</summary>
    private static Vector3 Coat(Vector3 p)
    {
        float n = Cloud(p * 9) - .5f, fine = Cloud(p * 40 + new Vector3(3)) - .5f, brown, tips;
        if (OnHead(p))
        {
            // Pale round the mouth, under the jaw and around the eyes, dark down the nose.
            float eye = Vector3.Distance(p, Side(EyeAt, p.X > 0 ? 1 : 0)); brown = Smooth(1.066f, 1.092f, p.Y + n * .02f + Smooth(-.74f, -.62f, p.Z) * .018f) * Smooth(-.752f, -.728f, p.Z + fine * .01f); brown *= 1 - .16f * Smooth(.036f, .024f, eye + fine * .006f); brown = Max(brown, .85f * Smooth(-.690f, -.625f, p.Z + n * .02f) * Smooth(.008f, .020f, Abs(p.X))); tips = Smooth(.020f, .006f, Abs(p.X)) * Smooth(1.10f, 1.13f, p.Y) * .55f;
            return new(Math.Clamp(brown, 0, 1), tips, Smooth(.0165f, .0225f, eye));
        }
        // The belly and the inside of the legs are pale, a dark line runs down the back, and faint rows of spots are left from summer.
        float under = Smooth(.560f, .490f, p.Y + n * .05f) * Smooth(-.27f, -.20f, p.Z) * Smooth(.21f, .13f, p.Z), inner = Smooth(.60f, .52f, p.Y) * Smooth(.078f, .056f, Abs(p.X) + n * .02f); brown = 1 - Max(under * Smooth(.100f, .070f, Abs(p.X) + n * .02f), inner * .85f); if (p.Z < -.33f) brown = Max(brown, Smooth(.02f, .06f, Abs(p.X)) * .8f + .2f);
        float throat = p.Z < -.38f && p.Y > .86f ? Smooth(.0f, .05f, -(p.Z + .455f - (p.Y - .935f) * -.33f) - .015f + n * .02f) * Smooth(.05f, .02f, Abs(p.X)) : 0; brown *= 1 - .75f * throat;
        // The mirror: white, with a dark edge above it.
        float mirror = Smooth(.395f, .440f, p.Z + Max(0, .72f - p.Y) * .12f + n * .02f) * Smooth(.50f, .56f, p.Y) * Smooth(.105f, .075f, Abs(p.X) + n * .02f), edge = Smooth(.360f, .395f, p.Z + n * .02f) * (1 - mirror) * Smooth(.60f, .70f, p.Y) * Smooth(.12f, .09f, Abs(p.X)); brown *= 1 - mirror;
        float spine = Smooth(.030f, .010f, Abs(p.X) + n * .015f) * Smooth(.70f, .74f, p.Y); tips = Max(Max(spine * .75f, edge), .22f * Smooth(.60f, .72f, p.Y)) * (1 - mirror);
        if (p.Y > .58f && p.Z is > -.25f and < .36f) { var q = new Vector2(p.Z * 13 + p.Y * 3, p.Y * 17); var cell = new Vector2(Floor(q.X), Floor(q.Y)); float d = (q - cell - new Vector2(.5f + .4f * (Dice(cell, 1) - .5f), .5f + .4f * (Dice(cell, 2) - .5f))).Length(); brown *= 1 - .30f * Smooth(.26f, .12f, d) * Smooth(.06f, .09f, Abs(p.X)); }
        return new(Math.Clamp(brown, 0, 1), Math.Clamp(tips, 0, 1), 1);
        static float Dice(Vector2 c, int k) => Grain.At(new(c.X * 1.37f + .3f, c.Y * 2.11f + .6f, k * 5.7f));
    }
    private static float Fur(Vector3 p, Vector3 n)
    {
        if (OnHead(p)) { float eye = Vector3.Distance(p, Side(EyeAt, p.X > 0 ? 1 : 0)); return (.0045f + .0055f * Smooth(-.66f, -.54f, p.Z)) * Smooth(1.0f, 1.10f, Snub(p)) * Smooth(.0155f, .0200f, eye); }
        if (p.Y < .035f) return 0;
        float body = float.Lerp(.0050f, .0165f, Smooth(.34f, .58f, p.Y)), neck = Smooth(-.32f, -.42f, p.Z) * Smooth(.70f, .84f, p.Y) * .0065f, mirror = Smooth(.38f, .44f, p.Z) * Smooth(.52f, .60f, p.Y) * .011f, belly = Smooth(-.6f, -.95f, n.Y) * -.003f; return body + neck + mirror + belly;
    }
    private static Vector3 Lie(Vector3 p, Vector3 n, Vector3 flow)
    {
        if (OnHead(p)) flow = p - new Vector3(0, 1.09f, -.83f) + new Vector3(p.X, 0, .02f);
        var lie = flow - n * Vector3.Dot(flow, n); float share = lie.Length() / Max(1e-6f, flow.Length()); return share < 1e-4f ? default : lie / lie.Length() * Smooth(0, .5f, share);
    }

    /// <summary>An ear like a shell, 15 centimetres long: rolled up to a tube where it begins, open and thin above.</summary>
    private static Vector3 Leaf(int side, float u, float v, int inside)
    {
        float half = .0330f * Pow(Sin(PI * Pow(Min(1, v * .915f + .075f), .86f)), .66f), wrap = float.Lerp(2.25f, .80f, Smooth(0, .62f, v)), r = half / Sin(Min(wrap, 1.35f)) * (wrap > 1.35f ? .92f : 1); var (sn, cs) = SinCos((u * 2 - 1) * wrap); float thin = inside == 1 ? .0026f * Smooth(1, .93f, v) * Smooth(0, .06f, Min(u, 1 - u)) : 0;
        var p = new Vector3((r - thin) * sn, -.014f + v * .150f, (r - thin) * cs - r * .55f + .010f * v * v - .010f * v); p = Vector3.Transform(p, Quaternion.CreateFromAxisAngle(Vector3.UnitY, -.50f)); return Side(EarAt + p, side);
    }

    public static readonly (string Name, DogBody.Detail Detail)[] Levels =
    [
        ("near", new(.0170f, .0060f, .0270f, .0170f, .0090f, 9, 9000, .0014f)),
        ("middle", new(.0220f, .0120f, .0360f, .0220f, .0120f, 6, 2400, .0030f, 2)),
        ("shade", new(.0280f, .0240f, .0420f, 0, 0, 0, 0, 0))
    ];

    public static SkinPart[] Cast(DogBody.Detail d)
    {
        var trunk = Trunk(); var head = Head(); var chops = Chops(); var body = new Flesh { At = At, Thin = d.Thin }; bool shade = d.Shells == 0;
        const float knee = .45f; static bool Front(Vector3 p) => p.Y > 1.045f && p.Z < -.485f;
        var high = trunk.Skin(d.Coat, p => p.Y > knee - d.Coat * 1.6f); var low = trunk.Skin(d.Cell, p => p.Y < knee); var face = head.Skin(d.Face, Front); var chin = chops.Skin(d.Face);
        Vector4 Hide(Vector3 p, Vector3 n) { var c = Coat(p); return new(c.X, c.Y, p.Y < .040f ? 6 : 0, 1); }
        if (shade) { foreach (var piece in (Hide[])[high, low]) body.Clay(trunk, Sunk(piece), Hide); body.Clay(head, Sunk(face), Hide); for (int s = 0; s < 2; s++) { int side = s; body.Sheet(4, 4, false, (u, v) => Leaf(side, u, v, 0), (_, _) => new(Ear + side, 1), (_, _, _) => Vector4.One); } return [body.Part("body", null!)]; }
        foreach (var piece in (Hide[])[high, low]) body.Clay(trunk, Deep(piece, .0012f), Hide);
        body.Clay(head, Deep(face, .0012f), (p, n) => { var c = Coat(p); float eye = Vector3.Distance(p, Side(EyeAt, p.X > 0 ? 1 : 0)); return new(c.X, c.Y, Smooth(1.06f, .98f, Snub(p)), (.25f + .75f * Smooth(1.00f, 1.08f, Snub(p))) * (.12f + .88f * Smooth(.0180f, .0215f, eye)) * (1 - .8f * Smooth(1.0740f, 1.0710f, p.Y) * Smooth(-.660f, -.680f, p.Z))); }, p => new(p.X, p.Y + p.Z * .7f));
        body.Clay(chops, Deep(chin, .0010f), (p, n) => new(Coat(p).X, 0, 0, 1 - .8f * Smooth(1.0690f, 1.0720f, p.Y)));
        for (int s = 0; s < 2; s++)
        {
            int side = s; float to = s == 0 ? -1 : 1; var eye = Side(EyeAt, side); var out_ = Vector3.Normalize(new Vector3(to, .05f, -.42f));
            // A dark eye with a long pupil that lies level. Its color holds the way from its middle, seen from the side.
            var x = Vector3.Normalize(Vector3.Cross(Vector3.UnitY, out_)); var y = Vector3.Cross(out_, x);
            body.Sheet(20, 14, true, (u, v) => { var (sn, cs) = SinCos(-u * Tau); var (b, a) = SinCos(v * PI); return eye + (x * cs * b + y * sn * b + out_ * a) * EyeSize; }, (_, _) => new(Eye + side, 1), (u, v, p) => new(Vector3.Dot(p - eye, x) / EyeSize * .5f * .62f + .5f, Vector3.Dot(p - eye, y) / EyeSize * .5f * .80f + .5f, 2, Vector3.Dot(p - eye, out_) > 0 ? 1 : 0));
            body.Sheet(28, 5, true, (u, v) =>
            {
                var (sn, cs) = SinCos(u * Tau * -to); float ex = .0148f * cs, ey = (sn > 0 ? .0098f : .0080f) * sn * (1 - .30f * cs * cs), wide = 1 + v * .62f; var flat = x * ex * wide + y * ey * wide; float r = EyeSize * 1.045f; var on = eye + flat + out_ * Sqrt(Max(0, r * r - flat.LengthSquared() * (1 - v * .6f)));
                if (v < .01f) return on; var skinned = head.Onto(on); var lid = Vector3.Lerp(on + out_ * .0014f * Sin(v * PI), skinned - out_ * .0008f, Smooth(.3f, 1, v)) - eye; float deep = lid.Length() / (EyeSize * 1.06f); return eye + (deep < 1 ? lid / deep : lid);
            }, (_, _) => new(Skull, 1), (u, v, p) => new(.95f, .3f, 0, Smooth(.35f, 1.1f, v)), false);
            body.Sheet(16, 12, false, (u, v) => { var (sn, cs) = SinCos(PI * u); var (up, flat) = SinCos(v * PI * .92f); return eye + (x * cs * flat * to + y * up + out_ * sn * flat) * EyeSize * 1.028f; }, (_, _) => new(Lid + side, 1), (u, v, p) => new(.8f, 0, 0, .30f + .62f * Smooth(.01f, .09f, v)), side == 1);
            for (int f = 0; f < 2; f++) { int inner = f; body.Sheet(20, 18, false, (u, v) => Leaf(side, u, v, inner), (_, _) => new(Ear + side, 1), (u, v, p) => new(inner == 0 ? .95f : .45f, inner == 0 ? .35f : 0, 9, inner == 0 ? 1 : .40f + .60f * Smooth(.05f, .55f, v)), (side == 0) == (inner == 0)); }
        }
        // From the corner of the eye a wet line runs down to the muzzle.
        for (int s = 0; s < 2; s++)
        {
            int side = s; Vector3 On(float t) { var p = Side(Vector3.Lerp(new(.0400f, 1.1290f, -.6270f), new(.0372f, 1.1215f, -.6470f), t) + new Vector3(0, -.0015f * Sin(t * PI), 0), side); return head.Onto(p); }
            body.Sheet(4, 10, false, (u, v) => { var p = On(v); var way = Vector3.Normalize(On(Min(1, v + .05f)) - On(Max(0, v - .05f))); var n = head.Normal(p); float x = u * 2 - 1, wide = float.Lerp(.0030f, .0010f, Smooth(.05f, 1, v)); return p + Vector3.Cross(way, n) * x * wide + n * (.0036f - .0016f * x * x) * Smooth(0, .12f, v) * Smooth(1.05f, .75f, v); }, (_, _) => new(Skull, 1), (_, _, _) => new(.9f, .5f, 0, 0), side == 0);
        }
        // A short tail, dark above and white below.
        Vector3 Brush(float u, float v) { var (sn, cs) = SinCos(u * Tau); float r = .0125f * Pow(Sin(PI * Min(1, v * .86f + .12f)), .6f); return TailAt + new Vector3(cs * r * 1.3f, -.105f * v + sn * r * .3f, .012f + .030f * Sin(v * 2) + sn * r * .7f); }
        body.Sheet(12, 8, true, Brush, (_, _) => new(Tail, 1), (u, v, _) => new(u < .5f ? .8f : 0, u < .5f ? .5f : 0, 0, 1), true);

        SkinPart[] parts = [body.Part("body", null!), Pelt("coat", trunk, high), Pelt("paws", trunk, trunk.Skin(d.Paw, p => p.Y < knee && p.Y > .030f)), Pelt("face", head, head.Skin(d.FaceFur, Front)), Pelt("chin", chops, chops.Skin(d.FaceFur))];
        return d.Hairs > 0 ? [.. parts, Hairs()] : parts;

        // The shadow is cast from a little under the skin, so that the coat does not lie in it.
        Hide Sunk(Hide h) => new([.. h.At.Select((p, i) => p - h.Normal[i] * (p.Y < knee ? .003f : OnHead(p) ? .009f : .010f))], h.Normal, h.Faces);
        Hide Deep(Hide h, float by) => new([.. h.At.Select((p, i) => p - h.Normal[i] * by * Smooth(.0010f, .0030f, Fur(p, h.Normal[i])))], h.Normal, h.Faces);
        SkinPart Pelt(string name, Clay clay, Hide on)
        {
            var from = new Flesh { At = At }; var v = new Vertex[on.At.Length]; var weights = new SkinWeights[v.Length];
            for (int i = 0; i < v.Length; i++) { var (p, n) = (on.At[i], on.Normal[i]); var (hold, flow) = clay.At(p); weights[i] = from.Weigh(hold); v[i] = new(p, n, new(Coat(p), Fur(p, n) * (name == "chin" ? .8f * Smooth(1.0720f, 1.0690f, p.Y) : 1) / DogCoat.Longest), DogCoat.Flat(Lie(p, n, flow), n)); }
            return from.Part(name, new Mesh(v, on.Faces), weights);
        }
        SkinPart Hairs()
        {
            var from = new Flesh { At = At }; var points = new List<Vertex>(); var holds = new List<SkinWeights>();
            void One(Vector3 a, Vector3 b, Vector3 c, Vector3 n, Vector3 color, float width, Hold hold) { var w = from.Weigh(hold); foreach (var p in (Vector3[])[a, b, c]) { points.Add(new(p, n, new(color, width / DogCoat.Widest), default)); holds.Add(w); } }
            foreach (var (clay, on, many, thin) in ((Clay, Hide, int, float)[])[(trunk, high, d.Hairs * 3 / 4, 1), (trunk, low, d.Hairs / 5, .8f), (head, face, d.Hairs / 3, .60f)])
                foreach (var root in HairStrands.Scatter(new Mesh([.. on.At.Select((p, i) => new Vertex(p, on.Normal[i], Vector4.One, default))], on.Faces), many))
                {
                    var p = root.Position; var n = Vector3.Normalize(root.Normal); float length = Fur(p, n) * 1.25f, dice = root.Random; if (length < (OnHead(p) ? .0030f : .0045f)) continue; var (hold, flow) = clay.At(p); var lie = Lie(p, n, flow); var stray = new Vector3(dice - .5f, dice * 7.3f % 1 - .5f, dice * 31.7f % 1 - .5f) * .35f;
                    var one = Vector3.Normalize(lie + n * .55f + stray); var mid = p + one * length * .45f; One(p - n * .001f, mid, mid + Vector3.Normalize(lie + n * .15f + stray) * length * .65f, n, Coat(p) with { Z = dice }, d.Width * thin, hold);
                }
            // The ears are full of long pale hair, and the tail is a brush.
            for (int s = 0; s < 2; s++) for (int i = 0; i < d.Hairs / 9; i++)
            {
                float u = Roll(i, 1), v = Roll(i, 2), dice = Roll(i, 3); int inside = i % 2; if (i % 5 < 2) u = i % 5 == 0 ? .02f * dice : 1 - .02f * dice; var p = Leaf(s, u, v * .96f, inside); var up = Vector3.Normalize(Leaf(s, u, Min(1, v * .96f + .06f), inside) - Leaf(s, u, v * .96f - .02f, inside)); var way = new Vector3((.5f - u) * .7f * (s == 0 ? -1 : 1), 0, inside == 1 ? -.7f : .3f);
                float length = inside == 1 ? .012f + .020f * (1 - v) * dice : .008f; var one = Vector3.Normalize(up + way * .8f + new Vector3(dice - .5f, 0, dice * 9 % 1 - .5f) * .3f); One(p, p + one * length * .5f, p + Vector3.Normalize(one + up * .4f) * length, inside == 1 ? -Vector3.UnitZ : Vector3.UnitZ, inside == 1 ? new(.02f, 0, dice) : new(.95f, .35f, dice), d.Width * .7f, new(Ear + s, 1));
            }
            for (int i = 0; i < d.Hairs / 20; i++) { float u = Roll(i, 4), v = Roll(i, 5), dice = Roll(i, 6); var p = Brush(u, v); var out_ = Vector3.Normalize(p - TailAt - new Vector3(0, -.105f * v, .012f + .030f * Sin(v * 2)) + new Vector3(0, 0, 1e-5f)); var way = Vector3.Normalize(new Vector3(0, -1, .25f) + out_ * .35f); float length = .022f + .020f * dice; One(p, p + way * length * .5f, p + way * length + new Vector3(0, -.004f, 0), out_, new(u < .5f ? .85f : 0, u < .5f ? .5f : 0, dice), d.Width, new(Tail, 1)); }
            return from.Part("hairs", new Mesh([.. points], [.. Enumerable.Range(0, points.Count).Select(i => (uint)i)]), [.. holds]);
        }
    }
}
