using System.Numerics;
using Mantis.Rendering;
using static System.MathF;
using static MantisProject.Hounds.Grain;

namespace MantisProject.Hounds;

using Bone = Mantis.Rendering.Bone;

/// <summary>
/// A hind of the Japanese deer in her autumn coat, 80 centimetres at the withers: a deep chest on thin legs, a long neck, ears like spoons and
/// large dark eyes. Red brown with pale dabs in rows, a pale throat and a white mirror behind. She looks north (-Z), her left side is at -X.
/// A serow stands on the same bones with a shorter neck, but has a body of its own: a shaggy block with a pale ruff and two horns.
/// A goat of a farm has the short neck of a serow, and is the opposite of it: white and bony, all belly, with thin horns, ears that stand out to the sides and a beard.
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
        c.Egg(Chest, new(0, .610f, -.150f), new(.114f, .168f, .235f), .06f, Back).Egg(Chest, new(0, .620f, -.320f), new(.078f, .118f, .080f), .07f, Down).Egg(Loin, new(0, .655f, .10f), new(.096f, .112f, .235f), .08f, Back).Egg(Pelvis, new(0, .695f, .340f), new(.116f, .120f, .150f), .07f, Back)
         .Rod(Chest, new(0, .755f, -.280f), new(0, .735f, -.10f), .044f, .042f, .9f, .07f, Back).Rod(Loin, new(0, .735f, -.10f), new(0, .752f, .16f), .042f, .044f, .9f, .07f, Back).Rod(Pelvis, new(0, .752f, .16f), new(0, .765f, .38f), .044f, .040f, .95f, .07f, Back)
         .Rod(Neck, new(0, .690f, -.300f), Bend + new Vector3(0, -.012f, .012f), .108f, .060f, .70f, .08f, Vector3.Normalize(new(0, -.8f, .4f))).Rod(Throat, Bend + new Vector3(0, -.012f, .012f), Nape + new Vector3(0, -.015f, -.010f), .058f, .046f, .82f, .05f, Vector3.Normalize(new(0, -.95f, .3f)));
        for (int e = 0; e < 2; e++) for (int l = 0; l < 2; l++)
        {
            var j = Joints[l]; int bone = Leg + (l * 2 + e) * 4; Vector3 J(int k) => Side(j[k], e);
            if (l == 0) c.Rod(Chest, Side(new(.062f, .730f, -.250f), e), J(0), .046f, .060f, .62f, .06f, Down).Rod(bone, J(0), J(1), .056f, .040f, .72f, .05f, Down).Egg(bone, Side(new(.080f, .560f, -.205f), e), new(.030f, .066f, .044f), .05f, Down)
                .Rod(bone + 1, J(1), Vector3.Lerp(J(1), J(2), .55f), .0450f, .0235f, .85f, .04f, Down).Rod(bone + 1, Vector3.Lerp(J(1), J(2), .55f), J(2), .0235f, .0190f, 1, .015f, Down).Egg(bone + 1, J(2), new(.0230f, .031f, .0240f), .014f, Down);
            else c.Rod(Pelvis, J(0), Vector3.Lerp(J(0), J(1), .3f), .098f, .088f, .60f, .08f, Down).Egg(Pelvis, Side(new(.074f, .640f, .365f), e), new(.046f, .085f, .085f), .07f, Down).Rod(bone, Vector3.Lerp(J(0), J(1), .5f), J(1), .078f, .052f, .60f, .08f, Down).Egg(bone, Side(new(.078f, .555f, .325f), e), new(.042f, .085f, .085f), .07f, Down).Rod(bone, Side(new(.080f, .560f, .395f), e), Side(new(.080f, .440f, .425f), e), .044f, .022f, .66f, .06f, Down).Rod(bone + 1, J(1), Vector3.Lerp(J(1), J(2), .5f), .062f, .0370f, .74f, .05f, Down).Rod(bone + 1, Vector3.Lerp(J(1), J(2), .5f), J(2), .0370f, .0195f, .76f, .03f, Down)
                .Egg(bone + 1, J(2) + new Vector3(0, .004f, .006f), new(.0180f, .030f, .0245f), .014f, Down);
            // The cannon bone with its tendon behind, the fetlock, and two hooves.
            c.Rod(bone + 2, J(2), J(3), .0150f, .0130f, .90f, .012f, Down).Rod(bone + 2, J(2) + new Vector3(0, -.03f, .014f), J(3) + new Vector3(0, .02f, .012f), .0095f, .0090f, .8f, .010f, Down).Egg(bone + 2, J(3), new(.0195f, .0220f, .0215f), .012f, Down);
            for (int t = -1; t < 2; t += 2) c.Rod(bone + 3, J(3) + new Vector3(t * .008f, -.008f, -.002f), J(4) + new Vector3(t * .0105f, .020f, .012f), .0155f, .0165f, .85f, .006f, Down).Egg(bone + 2, J(3) + new Vector3(t * .010f, -.014f, .018f), new(.0050f, .0095f, .0060f), .005f, Down);
        }
        return c;
    }

    private static Clay Head(float fat)
    {
        var c = new Clay { Loose = _ => .016f }; var flow = Vector3.Normalize(new(0, .12f, 1));
        c.Egg(Skull, new(0, 1.142f, -.552f), new(.0530f, .0500f, .0720f), .02f, flow).Rod(Throat, new(0, 1.055f, -.505f), Nape + new Vector3(0, -.015f, -.010f), .054f, .048f, .85f, .05f, Vector3.Normalize(new(0, -.9f, .4f)))
        // A long straight bridge, that narrows and ends in a broad soft nose.
         .Rod(Skull, new(0, 1.146f, -.610f), new(0, 1.100f, -.735f), .0270f, .0170f * fat, 1.05f, .02f, flow).Rod(Skull, new(0, 1.108f, -.600f), new(0, 1.083f, -.730f), .0330f * (1 + (fat - 1) * .4f), .0185f * fat, .80f, .02f, flow);
        for (int e = 0; e < 2; e++)
        {
            Vector3 S(float x, float y, float z) => Side(new(x, y, z), e);
            c.Egg(Skull, S(.0300f, 1.103f, -.5720f), new(.0200f, .0420f, .0480f), .03f, Vector3.Normalize(S(.3f, -.3f, 1))).Rod(Skull, S(.0350f, 1.149f, -.6300f), S(.0450f, 1.150f, -.5850f), .0070f, .0080f, 1, .034f, flow).Rod(Skull, S(.0300f, 1.116f, -.6500f), S(.0460f, 1.114f, -.5900f), .0090f, .0110f, 1, .018f, flow)
             .Egg(Skull, S(.0105f, 1.0900f, -.7400f), new(.0130f, .0140f, .0150f), .010f, flow)
             // The upper lip hangs over the lower one.
             .Rod(Skull, S(.0210f, 1.0850f, -.6300f), S(.0110f, 1.0775f, -.7380f), .0120f, .0105f, 1, .012f, flow);
        }
        for (int e = 0; e < 2; e++) c.Cut(Side(EyeAt + new Vector3(.004f, 0, 0), e), Side(EyeAt + new Vector3(.018f, .001f, -.010f), e), .0118f, .0150f, .010f).Cut(Side(new(.0105f, 1.0935f, -.7610f), e), Side(new(.0135f, 1.0960f, -.7480f), e), .0042f, .0030f, .004f);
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
            float eye = Vector3.Distance(p, Side(EyeAt, p.X > 0 ? 1 : 0)); brown = Smooth(1.066f, 1.092f, p.Y + n * .02f + Smooth(-.74f, -.62f, p.Z) * .018f) * Smooth(-.752f, -.728f, p.Z + fine * .01f); brown *= 1 - .16f * Smooth(.036f, .024f, eye + fine * .006f); brown = Max(brown, Smooth(-.690f, -.625f, p.Z + n * .02f) * Smooth(.008f, .020f, Abs(p.X))); tips = Smooth(.020f, .006f, Abs(p.X)) * Smooth(1.10f, 1.13f, p.Y) * .55f;
            return new(Math.Clamp(brown, 0, 1), tips, Smooth(.0165f, .0225f, eye));
        }
        // The belly and the inside of the legs are pale, a dark line runs down the back.
        float under = Smooth(.555f, .515f, p.Y + n * .03f) * Smooth(-.27f, -.20f, p.Z) * Smooth(.21f, .13f, p.Z), inner = Smooth(.60f, .52f, p.Y) * Smooth(.078f, .056f, Abs(p.X) + n * .02f); brown = 1 - Max(under, inner * .85f); if (p.Z < -.33f) brown = Max(brown, Smooth(.02f, .06f, Abs(p.X)) * .8f + .2f);
        float throat = p.Z < -.38f && p.Y > .86f ? Smooth(.0f, .05f, -(p.Z + .455f - (p.Y - .935f) * -.33f) - .015f + n * .02f) * Smooth(.05f, .02f, Abs(p.X)) : 0; brown *= 1 - throat;
        // The mirror: white, with a dark edge above it.
        float mirror = Smooth(.400f, .425f, p.Z + Max(0, .72f - p.Y) * .12f + n * .02f) * Smooth(.50f, .54f, p.Y) * Smooth(.115f, .090f, Abs(p.X) + n * .02f), edge = Smooth(.360f, .385f, p.Z + n * .02f) * (1 - mirror) * Smooth(.60f, .68f, p.Y) * Smooth(.13f, .10f, Abs(p.X)); brown *= 1 - mirror;
        float spine = Smooth(.034f, .020f, Abs(p.X) + n * .012f) * Smooth(.70f, .74f, p.Y) * (p.Z > -.32f ? 1 : Smooth(-.02f, .01f, p.Z - (p.Y < .935f ? -.310f - (p.Y - .745f) * .76f : -.455f - (p.Y - .935f) * .33f))); tips = Max(spine, edge) * (1 - mirror); if (p.Y < .30f) tips = Max(tips, .55f * Smooth(.30f, .26f, p.Y) * brown);
        return new(Math.Clamp(brown, 0, 1), Math.Clamp(tips, 0, 1), 1);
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
    private static Vector3 Leaf(int side, float u, float v, int inside, bool serow = false, bool goat = false)
    {
        float large = goat ? .92f : serow ? .70f : 1.24f, half = .0330f * Pow(Sin(PI * Pow(Min(1, v * .915f + .075f), .86f)), .66f), wrap = float.Lerp(2.25f, .80f, Smooth(0, .62f, v)), r = half / Sin(Min(wrap, 1.35f)) * (wrap > 1.35f ? .92f : 1); var (sn, cs) = SinCos((u * 2 - 1) * wrap); float thin = inside == 1 ? .0026f * Smooth(1, .93f, v) * Smooth(0, .06f, Min(u, 1 - u)) : 0;
        var p = new Vector3((r - thin) * sn, -.014f + v * .150f, (r - thin) * cs - r * .55f + .010f * v * v - .010f * v); p = Vector3.Transform(p, Quaternion.CreateFromAxisAngle(Vector3.UnitY, -.50f)) * large; if (goat) p = Vector3.Transform(p, Quaternion.CreateFromAxisAngle(Vector3.UnitZ, -.62f)); return Side(EarAt + p + (serow ? new Vector3(.012f, -.010f, .006f) : default), side);
    }

    // ---- The serow: neither goat nor deer. A block on short legs, nearly black below, with a pale ruff and two horns

    /// <summary>Its neck is not much more than half as long as that of a hind: the head sits lower and further back.</summary>
    private const float Shorter = .46f; private static readonly Vector3 Up = Nape - Withers, Low = Up * -Shorter;
    private static bool OnSkull(int bone) => bone is >= Skull and < Tail;
    public static Vector3 Shrunk(int bone) => bone == Throat ? Low * (Vector3.Dot(Bend - Withers, Up) / Up.LengthSquared()) : OnSkull(bone) ? Low : default;
    public static readonly Frame Short = new(Frame.Rest, b => At(b) * Matrix4x4.CreateTranslation(Shrunk(b)), _ => .30f, p => p);
    /// <summary>The bones of a hind as those of a serow.</summary>
    /// <param name="reach">How much of the lost length a goat finds again when it stretches its neck down to the grass.</param>
    public static void Shorten(Bone[] from, Bone[] to, float reach = 0)
    {
        Quaternion Turned(int b) => from[b].Rotation * Quaternion.Conjugate(Bind[b].Turn); float keep = 1 - reach, tall = (1 - Shorter * keep) / (1 - Shorter); var low = Vector3.Transform(Shrunk(Throat), Turned(Neck)) * keep; var high = low + Vector3.Transform(Shrunk(Skull) - Shrunk(Throat), Turned(Throat)) * keep;
        for (int b = 0; b < from.Length; b++) to[b] = b == Throat ? from[b] with { Translation = from[b].Translation + low } : OnSkull(b) ? from[b] with { Translation = from[b].Translation + high } : from[b];
        if (reach > 0) foreach (int b in (int[])[Neck, Throat]) to[b] = to[b] with { Scale = to[b].Scale * new Vector3(1, tall, 1) };
    }

    private static Clay Block()
    {
        var c = new Clay { Loose = p => float.Lerp(.016f, .060f, Smooth(.42f, .60f, p.Y)) }; Vector3 bend = Bend + Shrunk(Throat), nape = Nape + Low;
        // All of it lies in front: the shoulders are the highest and the widest place, and the neck goes ahead rather than up.
        c.Egg(Chest, new(0, .615f, -.170f), new(.146f, .186f, .230f), .06f, Back).Egg(Chest, new(0, .640f, -.320f), new(.108f, .150f, .096f), .07f, Down).Egg(Loin, new(0, .630f, .10f), new(.140f, .158f, .240f), .08f, Back).Egg(Pelvis, new(0, .650f, .320f), new(.134f, .144f, .150f), .07f, Back)
         .Rod(Chest, new(0, .775f, -.270f), new(0, .760f, -.10f), .058f, .052f, 1, .07f, Back).Rod(Loin, new(0, .760f, -.10f), new(0, .735f, .16f), .052f, .050f, 1, .07f, Back).Rod(Pelvis, new(0, .735f, .16f), new(0, .725f, .36f), .050f, .046f, 1, .07f, Back)
         .Rod(Neck, new(0, .690f, -.270f), bend, .148f, .106f, .84f, .08f, Vector3.Normalize(new(0, -.8f, .5f))).Rod(Throat, bend, nape + new Vector3(0, -.015f, -.010f), .106f, .074f, .86f, .05f, Vector3.Normalize(new(0, -.95f, .3f)));
        for (int e = 0; e < 2; e++) for (int l = 0; l < 2; l++)
        {
            var j = Joints[l]; int bone = Leg + (l * 2 + e) * 4; Vector3 J(int k) => Side(j[k] + new Vector3(.010f, 0, 0), e);
            if (l == 0) c.Rod(Chest, Side(new(.086f, .730f, -.250f), e), J(0), .060f, .074f, .66f, .06f, Down).Rod(bone, J(0), J(1), .070f, .054f, .76f, .05f, Down).Rod(bone + 1, J(1), J(2), .0560f, .0300f, .90f, .04f, Down);
            else c.Rod(Pelvis, J(0), Vector3.Lerp(J(0), J(1), .4f), .108f, .098f, .66f, .08f, Down).Rod(bone, Vector3.Lerp(J(0), J(1), .4f), J(1), .092f, .066f, .66f, .08f, Down).Rod(bone, Side(new(.088f, .580f, .390f), e), Side(new(.088f, .440f, .420f), e), .050f, .036f, .8f, .07f, Down).Rod(bone + 1, J(1), J(2), .0580f, .0290f, .85f, .05f, Down);
            // Knees like knots, and broad hooves that spread on rock.
            c.Egg(bone + 1, J(2), new(.0310f, .040f, .0330f), .018f, Down).Rod(bone + 2, J(2), J(3), .0235f, .0225f, .95f, .014f, Down).Egg(bone + 2, J(3), new(.0285f, .0280f, .0290f), .014f, Down);
            for (int t = -1; t < 2; t += 2) c.Rod(bone + 3, J(3) + new Vector3(t * .010f, -.010f, -.002f), J(4) + new Vector3(t * .0145f, .022f, .008f), .0190f, .0215f, .85f, .006f, Down);
        }
        return c;
    }
    // ---- The goat: a barrel hung between narrow shoulders and hips that one sees

    private static Clay Nanny()
    {
        var c = new Clay { Loose = p => float.Lerp(.012f, .034f, Smooth(.42f, .60f, p.Y)) }; Vector3 bend = Bend + Shrunk(Throat), nape = Nape + Low;
        // The belly is the lowest and the widest place, and the back runs level to a croup that falls.
        c.Egg(Chest, new(0, .610f, -.180f), new(.106f, .165f, .215f), .06f, Back).Egg(Chest, new(0, .610f, -.320f), new(.074f, .112f, .078f), .06f, Down).Egg(Loin, new(0, .595f, .075f), new(.142f, .158f, .215f), .08f, Back).Egg(Pelvis, new(0, .670f, .320f), new(.108f, .110f, .145f), .07f, Back)
         .Rod(Chest, new(0, .765f, -.290f), new(0, .745f, -.10f), .036f, .030f, .8f, .06f, Back).Rod(Loin, new(0, .745f, -.10f), new(0, .745f, .16f), .030f, .032f, .8f, .06f, Back).Rod(Pelvis, new(0, .745f, .16f), new(0, .735f, .36f), .034f, .032f, .9f, .06f, Back)
         .Rod(Neck, new(0, .675f, -.285f), bend, .104f, .064f, .66f, .07f, Vector3.Normalize(new(0, -.8f, .5f))).Rod(Throat, bend, nape + new Vector3(0, -.015f, -.010f), .064f, .050f, .78f, .05f, Vector3.Normalize(new(0, -.95f, .3f)));
        for (int e = 0; e < 2; e++) for (int l = 0; l < 2; l++)
        {
            var j = Joints[l]; int bone = Leg + (l * 2 + e) * 4; Vector3 J(int k) => Side(j[k], e);
            if (l == 0) c.Rod(Chest, Side(new(.066f, .735f, -.255f), e), J(0), .044f, .056f, .58f, .05f, Down).Rod(bone, J(0), J(1), .054f, .042f, .70f, .05f, Down).Rod(bone + 1, J(1), J(2), .0440f, .0230f, .88f, .035f, Down);
            // The bone of the hip stands out under the skin, and the thigh is flat.
            else c.Egg(Pelvis, Side(new(.080f, .728f, .235f), e), new(.022f, .022f, .030f), .035f, Down).Rod(Pelvis, J(0), Vector3.Lerp(J(0), J(1), .4f), .090f, .078f, .54f, .07f, Down).Rod(bone, Vector3.Lerp(J(0), J(1), .4f), J(1), .074f, .050f, .56f, .07f, Down).Rod(bone + 1, J(1), J(2), .0500f, .0225f, .78f, .04f, Down);
            // Knees like knots on thin legs.
            c.Egg(bone + 1, J(2), new(.0265f, .034f, .0280f), .014f, Down).Rod(bone + 2, J(2), J(3), .0180f, .0170f, .95f, .012f, Down).Egg(bone + 2, J(3), new(.0230f, .0240f, .0250f), .012f, Down);
            for (int t = -1; t < 2; t += 2) c.Rod(bone + 3, J(3) + new Vector3(t * .009f, -.010f, -.002f), J(4) + new Vector3(t * .0125f, .021f, .010f), .0170f, .0190f, .85f, .006f, Down);
        }
        return c;
    }
    /// <summary>x: from white to brown. y: dark, for the line down the nose only. One large patch over the back that hangs lower on the left, and one over an ear: whoever has one goat knows it by these.</summary>
    private static Vector3 Patched(Vector3 p)
    {
        float n = Cloud(p * 7) - .5f; var q = p - Low;
        if (SerowHead(p)) return new(Smooth(.62f, .38f, Vector3.Distance(q * new Vector3(1, .8f, .8f), new Vector3(.055f, 1.160f, -.540f) * new Vector3(1, .8f, .8f)) / .105f + n * .5f), 0, 1);
        float back = new Vector2((p.Z - .10f) / .215f, (p.Y - .790f) / (p.X < 0 ? .225f : .120f)).Length() + n * .55f; return new(Smooth(1.04f, .96f, back), 0, 1);
    }
    private static float Short_(Vector3 p, Vector3 n) => SerowHead(p) ? Fur(p - Low, n) : p.Y < .045f ? 0 : float.Lerp(.005f, .013f, Smooth(.36f, .56f, p.Y));

    private static bool SerowHead(Vector3 p) => OnHead(p - Low);
    /// <summary>x: from bone to smoke. y: soot, along the back, on the legs and over the face.</summary>
    private static Vector3 Smoke(Vector3 p)
    {
        float n = Cloud(p * 9) - .5f; var q = p - Low;
        if (SerowHead(p)) { float cheek = Smooth(1.112f, 1.100f, q.Y + n * .02f) * Smooth(-.645f, -.625f, q.Z + n * .02f), lip = Smooth(1.082f, 1.074f, q.Y) * Smooth(-.68f, -.70f, q.Z); return new(1 - Max(cheek, lip), Smooth(.022f, .012f, Abs(q.X) + n * .01f) * Smooth(1.10f, 1.115f, q.Y) * (1 - cheek), 1); }
        // The ruff runs from cheek to cheek round the throat like a scarf, and the legs stand in black boots.
        float ruff = Smooth(-.335f, -.360f, p.Z + n * .04f + Max(0, p.Y - .80f) * .45f) * Smooth(.690f, .725f, p.Y + n * .04f), ridge = Smooth(.735f, .760f, p.Y + n * .06f) * Smooth(.085f, .060f, Abs(p.X) + n * .03f), boot = Smooth(.455f, .425f, p.Y + n * .05f);
        return new(1 - ruff, Math.Clamp(Max(ridge, boot) * (1 - ruff), 0, 1), 1);
    }
    private static float Shag(Vector3 p, Vector3 n)
    {
        if (SerowHead(p)) return Fur(p - Low, n) * (1 + .9f * Smooth(-.63f, -.56f, p.Z - Low.Z)); if (p.Y < .045f) return 0;
        return float.Lerp(.008f, .026f, Smooth(.36f, .56f, p.Y));
    }

    public static readonly (string Name, DogBody.Detail Detail)[] Levels =
    [
        ("near", new(.0150f, .0060f, .0170f, .0100f, 0, 1, 0, 0, 1, 7000)),
        ("middle", new(.0200f, .0110f, .0230f, .0140f, 0, 1, 0, 0, 1.8f, 5000)),
        ("far", new(.0280f, .0200f, .0330f, .0220f, 0, 1, 0, 0, 3.4f, 3000)),
        ("shade", new(.0280f, .0240f, .0420f, 0, 0, 0, 0, 0))
    ];

    public static SkinPart[] Cast(DogBody.Detail d, bool serow = false, bool goat = false)
    {
        serow |= goat; // Both stand on the short bones and have horns.
        // The head is made where a hind has hers. The trunk of a serow is made where it stands, and its head comes down to it.
        var low_ = serow ? Low : default; var trunk = goat ? Nanny() : serow ? Block() : Trunk(); var head = Head(goat ? 1.12f : serow ? 1.30f : 1).Move(low_); var chops = Chops().Move(low_); bool shade = d.Shells == 0; const float knee = .45f; bool Front(Vector3 p) => p.Y - low_.Y > 1.045f && p.Z - low_.Z < -.485f;
        // Everything of the head is known by where it lies in a hind, so that both have their eyes, lips and nose in one place.
        Vector3 Down_(Vector3 p) => p + low_; // Across a slope a small head on a thin neck is lost, so there both are larger than they are.
        Vector3 Broad(Vector3 p) => !serow ? d.Thin < 3 ? p : (p with { X = p.X * (1 + .30f * Smooth(.80f, .92f, p.Y)) }) + (p - Nape) * .22f * Smooth(1.02f, 1.10f, p.Y) : goat ? p : p.Y > .84f && p.Z < -.36f ? p with { X = p.X * (1 + .16f * Smooth(-.385f, -.45f, p.Z)) } : p;
        var body = new Flesh { At = At, Thin = d.Thin, Last = Broad }; Func<Vector3, Vector3> coat = goat ? Patched : serow ? Smoke : Coat; Func<Vector3, Vector3, float> fur = goat ? Short_ : serow ? Shag : Fur;
        var high = trunk.Skin(d.Coat, p => p.Y > knee - d.Coat * 1.6f); var low = trunk.Skin(d.Paw > 0 ? d.Paw : d.Cell, p => p.Y < knee); var face = head.Skin(d.Face, Front); var chin = chops.Skin(d.Face);
        Vector4 Painted_(Vector3 p, Vector3 n) { var c = coat(p); return new(c.X, c.Y, p.Y < (serow ? .052f : .044f) ? 6 : 0, 1); }
        if (shade) { foreach (var piece in (Hide[])[high, low]) body.Clay(trunk, Painted.Wide(piece, .4f, fur), Painted_); body.Clay(head, face, Painted_); for (int s = 0; s < 2; s++) { int side = s; body.Sheet(4, 4, false, (u, v) => Down_(Leaf(side, u, v, 0, serow, goat)), (_, _) => new(Ear + side, 1), (_, _, _) => new(1, serow ? .5f : 0, 0, 1)); if (serow) Horn(s); } return [body.Part("body", null!)]; }
        foreach (var (piece, share) in ((Hide, float)[])[(high, .62f), (low, .5f)]) body.Hung(trunk, Painted.Wide(piece, share, fur), piece.At, Painted_, Painted.Metres);
        body.Hung(head, Painted.Wide(face, .5f, fur), face.At, (p, n) => { var c = coat(p); p -= low_; float eye = Vector3.Distance(p, Side(EyeAt, p.X > 0 ? 1 : 0)); return new(c.X, c.Y, Smooth(1.06f, .98f, Snub(p)), (.25f + .75f * Smooth(1.00f, 1.08f, Snub(p))) * (.12f + .88f * Smooth(.0180f, .0215f, eye)) * (1 - .8f * Smooth(1.0740f, 1.0710f, p.Y) * Smooth(-.660f, -.680f, p.Z))); }, p => new(p.X, p.Y + p.Z * .7f));
        body.Clay(chops, chin, (p, n) => new(coat(p).X, 0, 0, 1 - .8f * Smooth(1.0690f, 1.0720f, p.Y - low_.Y)));
        for (int s = 0; s < 2; s++)
        {
            int side = s; float to = s == 0 ? -1 : 1; var eye = Down_(Side(EyeAt, side)); var out_ = Vector3.Normalize(new Vector3(to, .05f, -.42f));
            // A dark eye with a long pupil that lies level. Its color holds the way from its middle, seen from the side.
            var x = Vector3.Normalize(Vector3.Cross(Vector3.UnitY, out_)); var y = Vector3.Cross(out_, x);
            body.Sheet(20, 14, true, (u, v) => { var (sn, cs) = SinCos(-u * Tau); var (b, a) = SinCos(v * PI); return eye + (x * cs * b + y * sn * b + out_ * a) * EyeSize; }, (_, _) => new(Eye + side, 1), (u, v, p) => new(Vector3.Dot(p - eye, x) / EyeSize * .5f * .62f + .5f, Vector3.Dot(p - eye, y) / EyeSize * .5f * .80f + .5f, 2, Vector3.Dot(p - eye, out_) > 0 ? 1 : 0));
            body.Sheet(28, 5, true, (u, v) =>
            {
                var (sn, cs) = SinCos(u * Tau * -to); float ex = .0138f * cs, ey = (sn > 0 ? .0098f : .0080f) * sn * (1 - .30f * cs * cs), wide = 1 + v * .85f; var flat = x * ex * wide + y * ey * wide; float r = EyeSize * 1.045f; var on = eye + flat + out_ * Sqrt(Max(0, r * r - flat.LengthSquared() * (1 - v * .6f)));
                if (v < .01f) return on; var skinned = head.Onto(on); var off = skinned - on; if (off.Length() > .0045f) skinned = on + off * (.0045f / off.Length()); var lid = Vector3.Lerp(on + out_ * .0014f * Sin(v * PI), skinned - out_ * .0008f, Smooth(.3f, 1, v)) - eye; float deep = lid.Length() / (EyeSize * 1.06f); return eye + (deep < 1 ? lid / deep : lid);
            }, (_, _) => new(Skull, 1), (u, v, p) => new(goat ? side : .95f, goat ? 0 : .3f, 0, .12f + .88f * Smooth(.12f, .75f, v)), false);
            body.Sheet(16, 12, false, (u, v) => { var (sn, cs) = SinCos(PI * u); var (up, flat) = SinCos(v * PI * .92f); return eye + (x * cs * flat * to + y * up + out_ * sn * flat) * EyeSize * 1.028f; }, (_, _) => new(Lid + side, 1), (u, v, p) => new(goat ? side : .8f, 0, 0, .30f + .62f * Smooth(.01f, .09f, v)), side == 1);
            for (int f = 0; f < 2; f++) { int inner = f; body.Sheet(14, 12, false, (u, v) => Down_(Leaf(side, u, v, inner, serow, goat)), (_, _) => new(Ear + side, 1), (u, v, p) => goat ? new(side, 0, inner == 0 ? 0 : 9, inner == 0 ? 1 : .50f + .50f * Smooth(.05f, .55f, v)) : new(inner == 0 || Abs(u - .5f) > .40f ? 1 : 0, inner == 0 && v > .72f ? .8f : 0, 0, inner == 0 ? 1 : .50f + .50f * Smooth(.05f, .55f, v)), (side == 0) == (inner == 0)); }
            if (serow) Horn(s);
        }
        var taken = new List<(Vector3 At, float Room)>(); Vector3 Along(Vector3 p, Vector3 n, Vector3 flow) => Lie(p - low_, n, flow);
        new Painted.Tufts(goat ? Fringe : serow ? Mane : Tuft, fur, Along, coat).Grow(body, trunk, high, d.Locks * (serow ? 2 : 1), .34f, taken); if (goat) Chin_(); else if (serow) new Painted.Tufts(Beard, fur, Along, coat).Grow(body, head, face, d.Locks, .3f, taken);
        // Dabs in three rows are left from summer, each one touch of a small brush.
        if (!serow) for (int e = 0; e < 2; e++) for (int row = 0; row < 3; row++) for (int k = 0; k < 8 - row; k++)
        {
            float a = Mantis.Core.SeededNoise.At(k, row + 3), b = Mantis.Core.SeededNoise.At(k + 40, row); var on = trunk.Onto(Side(new(.14f, .715f - row * .050f + .014f * a, -.235f + row * .035f + k * .076f + .028f * b), e)); var n = trunk.Normal(on); var (hold, flow) = trunk.At(on); var lie = Vector3.Normalize(flow - n * Vector3.Dot(flow, n));
            Painted.Stroke(body, on + n * (fur(on, n) * .62f - .006f), lie, n, .040f + .012f * a, .024f + .005f * b, 0, .002f, hold, new(.42f, 0, 0), .5f + .4f * a);
        }
        // The tail is five strokes: white below, dark above. That of a serow is a dark stub, and a goat carries hers up.
        if (goat) for (int t = 0; t < 5; t++) { float a = (t - 2) * .30f; var way = Vector3.Normalize(new Vector3(Sin(a) * .6f, .80f - .10f * Abs(t - 2), .62f)); var out_ = Vector3.Normalize(Vector3.Cross(way, Vector3.UnitX)); if (out_.Z < 0) out_ = -out_; Painted.Stroke(body, TailAt + new Vector3(Sin(a) * .012f, -.050f, -.006f), way, out_, .120f, .040f, .10f, .012f, new(Tail, 1), default, t * .19f); }
        else
        for (int t = 0; t < 5; t++)
        {
            float a = (t - 2) * .42f; bool top = t == 2; float length = serow ? .085f : top ? .135f : .120f; var way = Vector3.Normalize(new Vector3(Sin(a) * .55f, -1, .30f - .10f * Abs(t - 2)));
            var out_ = Vector3.Normalize(new Vector3(Sin(a), .25f, Cos(a))); out_ = Vector3.Normalize(out_ - way * Vector3.Dot(out_, way)); Painted.Stroke(body, TailAt + new Vector3(Sin(a) * .014f, serow ? -.045f : -.002f, top ? .012f : .002f), way, out_, length, serow ? .040f : .036f, .12f, .010f, new(Tail, 1), serow ? new(1, 1, 0) : top ? new(1, .6f, 0) : default, t * .19f);
        }
        return [body.Part("body", null!)];

        // How long a tuft is, how broad, and how far its point stands away. A hind is a line: only throat, breast, belly and mirror break it.
        static (float, float, float) Tuft(Vector3 p, Vector3 n)
        {
            float x = Abs(p.X);
            if (p.Z > .385f && p.Y is > .55f and < .78f && x > .045f && x < .125f && n.Z > .1f) return (.060f, .032f, .24f);
            if (p.Z < -.36f && p.Y is > .74f and < .96f && n.Z < -.35f && x < .045f) return (.056f, .030f, .12f);
            if (p.Z < -.28f && p.Y is > .50f and < .74f && n.Z < -.35f && x < .070f) return (.064f, .036f, .16f);
            if (n.Y < -.75f && p.Y > .44f && x < .035f && p.Z is > -.28f and < .20f) return (.050f, .030f, .14f);
            if (p.Y > .74f && x < .026f && p.Z is > -.36f and < .34f) return (.056f, .032f, .05f);
            return default;
        }
        // A serow is all coat: a mane, a breast, a skirt that hides where the legs begin, and breeches.
        static (float, float, float) Mane(Vector3 p, Vector3 n)
        {
            float x = Abs(p.X);
            if (p.Z < -.30f && p.Y > .70f) return p.Z < -.455f ? default : (.112f, .050f, .20f);
            if (p.Z < -.24f && p.Y > .46f && n.Z < -.25f) return (.104f, .048f, .18f);
            if (p.Y is > .455f and < .565f && n.Y < .15f && p.Z is > -.36f and < .30f) return (.098f, .046f, .10f);
            if (p.Z > .30f && p.Y is > .46f and < .72f && n.Z > .15f) return (.092f, .044f, .22f);
            if (p.Y > .765f && x < .060f) return (.090f, .044f, .10f);
            return default;
        }
        // A goat is smooth. Only the breast, the ridge, the edge of the belly and the breeches break her outline.
        static (float, float, float) Fringe(Vector3 p, Vector3 n)
        {
            float x = Abs(p.X);
            if (p.Z < -.28f && p.Y is > .48f and < .76f && n.Z < -.35f && x < .045f) return (.050f, .032f, .07f);
            if (p.Y > .745f && x < .030f && p.Z is > -.36f and < .36f) return (.064f, .034f, .12f);
            if (n.Y < -.55f && p.Y > .40f && x < .090f && p.Z is > -.24f and < .24f) return (.060f, .034f, .16f);
            if (p.Z > .33f && p.Y is > .48f and < .66f && n.Z > .25f) return (.062f, .034f, .20f);
            return default;
        }
        // The beard hangs on the jaw and goes up and down while she chews.
        void Chin_()
        {
            for (int k = 0; k < 5; k++)
            {
                float a = (k - 2) * .5f; var way = Vector3.Normalize(new Vector3(Sin(a) * .22f, -1, .16f + .10f * (k % 2))); var out_ = Vector3.Normalize(new Vector3(Sin(a), 0, -Cos(a))); out_ = Vector3.Normalize(out_ - way * Vector3.Dot(out_, way));
                Painted.Stroke(body, new Vector3(Sin(a) * .008f, 1.062f, -.676f + .010f * (k % 2)) + low_, way, out_, .128f - .018f * Abs(k - 2), .030f, .06f, .006f, new(Jaw, 1), default, k * .23f);
            }
        }
        static (float, float, float) Beard(Vector3 p, Vector3 n)
        {
            p -= Low; float x = Abs(p.X); if (p.Y > 1.170f && x < .030f && p.Z > -.610f) return (.050f, .028f, .20f);
            return p.Y < 1.112f && p.Z > -.635f && x > .020f ? (.078f, .036f, .26f) : default;
        }
        // Two horns a little longer than they are, bent back, with rings where they begin. They are the outline of a serow.
        void Horn(int s)
        {
            float to = s == 0 ? -1 : 1; Vector3 Core(float t) => (goat ? new Vector3(to * (.022f + .034f * t + .020f * t * t), 1.170f + .215f * t - .050f * t * t, -.580f + .030f * t + .150f * t * t) : new Vector3(to * (.026f + .020f * t), 1.172f + .168f * t, -.578f + .030f * t + .072f * t * t)) + low_;
            body.Sheet(9, 12, true, (u, v) =>
            {
                var up = Vector3.Normalize(Core(v + .01f) - Core(v - .01f)); var x = Vector3.Normalize(Vector3.Cross(up, Vector3.UnitZ)); var y = Vector3.Cross(x, up); var (sn, cs) = SinCos(u * Tau); float r = ((goat ? .0165f : .0235f) * Pow(1 - v, .75f) + .0010f) * (1 + .10f * Sin(v * 34) * (1 - v)); return Core(v) + (x * cs + y * sn) * r;
            }, (_, _) => new(Skull, 1), (_, _, _) => new(0, 0, 6, 1));
        }
    }
}
