using System.Numerics;
using Mantis.Rendering;
using static System.MathF;
using static MantisProject.Hounds.Grain;

namespace MantisProject.Hounds;

using Bone = Mantis.Rendering.Bone;

/// <summary>
/// The body of the dog: an old kind of Japanese hunting dog, 53 centimetres at the withers, with a broad brow, small ears that lean forward
/// and a tail curled over the back. Ivory with red on the ears, the back and the tail. It looks north (-Z), its left side is at -X.
/// </summary>
internal static class DogBody
{
    public const int Pelvis = 0, Loin = 1, Chest = 2, Neck = 3, Skull = 4, Jaw = 5, Ear = 6, Lid = 8, Eye = 10, Tongue = 12, Tag = 13, Leg = 14, Tail = 30, TailCount = 8, Brow = 38, Scapula = 40, Bones = 42;

    /// <summary>The joints of the back, the neck and the head.</summary>
    public static readonly Vector3 Root = new(0, .478f, .272f), Middle = new(0, .462f, .06f), Heart = new(0, .455f, -.10f), Withers = new(0, .470f, -.215f), Nape = new(0, .628f, -.318f),
        Snout = new(0, .636f, -.4956f), Hinge = new(0, .628f, -.395f), Chin = new(0, .619f, -.476f), EarAt = new(.0370f, .7020f, -.362f), EyeAt = new(.0258f, .6815f, -.4155f), BrowAt = new(.0255f, .6965f, -.4120f), BladeAt = new(.046f, .462f, -.185f), Knot = new(0, .452f, -.3760f);
    /// <summary>The joints of the right legs, forelegs first: shoulder or hip, elbow or knee, wrist or hock, paw, toes.</summary>
    public static readonly Vector3[][] Joints =
    [
        [new(.064f, .362f, -.255f), new(.067f, .278f, -.160f), new(.064f, .100f, -.182f), new(.064f, .030f, -.190f), new(.064f, .015f, -.226f)],
        [new(.058f, .435f, .215f), new(.086f, .300f, .125f), new(.072f, .160f, .290f), new(.072f, .032f, .262f), new(.072f, .017f, .218f)]
    ];
    /// <summary>The head is built at this share of its size and grows with its bones.</summary>
    public const float HeadSize = 1.16f;
    public const float EyeSize = .0096f, TailPiece = .042f;
    /// <summary>The tail is built straight, up and back. Only a pose curls it.</summary>
    public static readonly Vector3 TailWay = Vector3.Normalize(new(0, .75f, .66f));
    public static Vector3 Side(Vector3 v, int side) => side == 0 ? v with { X = -v.X } : v;

    /// <summary>A bone from one joint to the next, with the right side of the dog as its X.</summary>
    public static (Vector3 At, Quaternion Turn) Frame(Vector3 from, Vector3 to, Vector3 right)
    {
        var y = Vector3.Normalize(to - from); var x = right - y * Vector3.Dot(right, y);
        x = x.LengthSquared() < 1e-6f ? Vector3.UnitX : Vector3.Normalize(x); var z = Vector3.Cross(x, y);
        return (from, Quaternion.CreateFromRotationMatrix(new(x.X, x.Y, x.Z, 0, y.X, y.Y, y.Z, 0, z.X, z.Y, z.Z, 0, 0, 0, 0, 1)));
    }

    /// <summary>Where each bone is as the dog was built.</summary>
    public static readonly (Vector3 At, Quaternion Turn)[] Bind = Build();
    public static readonly Bone[] Rest = [.. Bind.Select((b, i) => new Bone($"hound{i}", -1, b.At, b.Turn, Vector3.One))];
    public static Matrix4x4 At(int bone) => Matrix4x4.CreateFromQuaternion(Bind[bone].Turn) * Matrix4x4.CreateTranslation(Bind[bone].At);

    private static (Vector3, Quaternion)[] Build()
    {
        var x = Vector3.UnitX; var b = new (Vector3, Quaternion)[Bones];
        b[Pelvis] = Frame(Middle, Root, x); b[Loin] = Frame(Middle, Heart, x); b[Chest] = Frame(Heart, Withers, x); b[Neck] = Frame(Withers, Nape, x);
        b[Skull] = Frame(Nape, Snout, x); b[Jaw] = Frame(Hinge, Chin, x); b[Tongue] = (Mould(new(0, .6380f, -.46f)), Quaternion.Identity); b[Tag] = (Knot, Quaternion.Identity);
        for (int s = 0; s < 2; s++) { b[Ear + s] = (Side(EarAt, s), Quaternion.Identity); b[Brow + s] = (Side(BrowAt, s), Quaternion.Identity); b[Scapula + s] = Frame(Side(BladeAt, s), Side(Joints[0][0], s), x); b[Lid + s] = b[Eye + s] = (Side(EyeAt, s), Quaternion.Identity); }
        for (int k = 0; k < TailCount; k++) b[Tail + k] = Frame(Root + TailWay * TailPiece * k, Root + TailWay * TailPiece * (k + 1), x);
        for (int l = 0; l < 4; l++) for (int k = 0; k < 4; k++) b[Leg + l * 4 + k] = Frame(Side(Joints[l / 2][k], l % 2), Side(Joints[l / 2][k + 1], l % 2), x);
        return b;
    }

    // ---- The clay

    private static readonly Vector3 Back = Vector3.Normalize(new(0, -.30f, 1)), Down = Vector3.Normalize(new(0, -1, .25f));

    /// <summary>Trunk, neck, legs and tail.</summary>
    private static Clay Trunk(bool wolf)
    {
        var c = new Clay();
        // A wolf is a wedge: all its weight lies in the shoulders and the neck, and behind them the back falls to narrow hips.
        if (wolf) c.Egg(Chest, new(0, .462f, -.160f), new(.060f, .082f, .118f), .06f, Back).Egg(Chest, new(0, .372f, -.130f), new(.066f, .150f, .130f), .05f, Back).Rod(Neck, new(0, .470f, -.200f), new(0, .610f, -.320f), .112f, .078f, .84f, .06f, Vector3.Normalize(new(0, -.75f, .5f)));
        c.Egg(Chest, new(0, .380f, -.116f), new(.084f, .130f, .142f), .05f, Back).Egg(Chest, new(0, .388f, -.238f), new(.064f, .084f, .058f), .05f, Vector3.Normalize(new(0, -1, .1f)))
         // The ribs end, and from there the belly is drawn up to the loins.
         .Egg(Chest, new(0, .408f, -.010f), new(.068f, .086f, .104f), .05f, Back).Egg(Loin, new(0, .448f, .100f), new(.047f, .046f, .150f), .06f, Back).Egg(Pelvis, new(0, .436f, .205f), new(.058f, .066f, .092f), .05f, Back)
         .Rod(Chest, new(0, .478f, -.20f), new(0, .478f, -.06f), .034f, .030f, 1, .06f, Back).Rod(Loin, new(0, .478f, -.06f), new(0, .482f, .12f), .030f, .030f, 1.1f, .06f, Back).Rod(Pelvis, new(0, .482f, .12f), new(0, .478f, .26f), .032f, .028f, 1.1f, .06f, Back)
         .Rod(Neck, new(0, .440f, -.218f), new(0, .618f, -.326f), .100f, .080f, .92f, .06f, Vector3.Normalize(new(0, -.75f, .5f)));
        for (int e = 0; e < 2; e++)
        {
            for (int l = 0; l < 2; l++)
            {
                var j = Joints[l]; int bone = Leg + (l * 2 + e) * 4; Vector3 J(int k) => Side(j[k], e);
                if (l == 0)
                    c.Rod(Scapula + e, Side(BladeAt, e), J(0), .038f, .050f, .8f, .030f, Down).Rod(bone, J(0), J(1), .050f, .034f, .80f, .026f, Down)
                     .Egg(bone, Side(new(.067f, .326f, -.164f), e), new(.022f, .052f, .032f), .024f, Down)
                     .Rod(bone + 1, J(1), Vector3.Lerp(J(1), J(2), .45f), .0345f, .0250f, .85f, .016f, Down).Rod(bone + 1, Vector3.Lerp(J(1), J(2), .45f), J(2), .0250f, .0172f, 1, .012f, Down).Egg(bone + 1, J(2), new(.0196f, .0196f, .0200f), .010f, Down).Egg(bone + 1, J(1) + new Vector3(0, .010f, .016f), new(.0110f, .019f, .0130f), .014f, Down);
                else
                    c.Rod(bone, J(0) + new Vector3(0, -.005f, .012f), J(1), wolf ? .062f : .082f, wolf ? .036f : .044f, .60f, .036f, Down).Egg(bone, Side(new(.064f, .366f, .205f), e), wolf ? new(.028f, .076f, .058f) : new(.040f, .090f, .074f), .036f, Down).Egg(Pelvis, Side(new(.046f, .400f, .165f), e), new(.036f, .066f, .072f), .045f, Down)
                     .Rod(bone + 1, J(1), Vector3.Lerp(J(1), J(2), .55f), .0450f, .0262f, .85f, .022f, Down).Rod(bone + 1, Vector3.Lerp(J(1), J(2), .55f), J(2), .0262f, .0158f, .85f, .012f, Down).Egg(bone + 1, J(2) + new Vector3(0, .004f, .0045f), new(.0125f, .021f, .0140f), .018f, Down);
                c.Rod(bone + 2, J(2), J(3), wolf ? .0150f : .0168f, wolf ? .0190f : .0205f, 1, .012f, Down);
                // Four toes, the middle ones ahead of the others.
                for (int t = 0; t < 4; t++)
                {
                    float out_ = (t - 1.5f) * .0170f, ahead = t is 1 or 2 ? -.010f : .008f;
                    var knuckle = J(3) + new Vector3(out_ * .88f, .0015f, -.018f + ahead * .6f); c.Rod(bone + 3, J(3) + new Vector3(out_ * .60f, -.002f, .002f), knuckle, .0168f, .0162f, .90f, .0060f, new(0, -.3f, -1)).Rod(bone + 3, knuckle, J(4) + new Vector3(out_ * .98f, -.0035f, ahead), .0162f, .0146f, .90f, .0028f, new(0, -.3f, -1));
                }
            }
        }
        for (int k = 0; k < TailCount; k++) c.Rod(Tail + k, Root + TailWay * TailPiece * k, Root + TailWay * TailPiece * (k + 1), (wolf ? .036f : .030f) - .0016f * Abs(k - 3), (wolf ? .036f : .030f) - .0016f * Abs(k - 2), 1, .014f, TailWay);
        return c;
    }

    /// <summary>The head without its jaw.</summary>
    private static Clay Head()
    {
        var c = new Clay(); var flow = Vector3.Normalize(new(0, .1f, 1));
        // The case of the brain, low and long, and the neck that carries it.
        c.Egg(Skull, new(0, .6720f, -.3680f), new(.0540f, .0460f, .0580f), .02f, flow).Rod(Neck, new(0, .600f, -.300f), new(0, .640f, -.345f), .078f, .062f, .95f, .05f, Vector3.Normalize(new(0, -.5f, .8f)));
        // The bridge of the nose, straight and level.
        c.Rod(Skull, new(0, .6672f, -.432f), new(0, .6618f, -.4796f), .0140f, .0112f, 1.15f, .010f, flow).Rod(Skull, new(0, .7000f, -.340f), new(0, .7045f, -.390f), .0240f, .0170f, 1, .018f, flow);
        for (int e = 0; e < 2; e++)
        {
            Vector3 S(float x, float y, float z) => Side(new(x, y, z), e);
            // A flat forehead of two plates with a furrow between them, which ends in the stop.
            c.Rod(Skull, S(.0225f, .6935f, -.3480f), S(.0180f, .7005f, -.3990f), .0290f, .0215f, 1.05f, .016f, flow)
            // Cheekbones, the muscle of the jaw behind them, and the ridge over the eye that can move.
             .Rod(Skull, S(.0235f, .6650f, -.4380f), S(.0500f, .6650f, -.3850f), .0100f, .0105f, 1, .016f, flow).Egg(Skull, S(.0365f, .6480f, -.3790f), new(.0265f, .0290f, .0400f), .026f, Vector3.Normalize(S(.45f, -.25f, 1)))
             .Rod(Brow + e, S(.0140f, .7010f, -.4160f), S(.0370f, .6985f, -.3990f), .0050f, .0046f, 1, .016f, flow)
            // The muzzle is a wedge with flat sides, and the lips hang over the jaw.
             .Rod(Skull, S(.0150f, .6575f, -.4240f), S(.0082f, .6540f, -.4775f), .0178f, .0124f, 1, .009f, flow).Rod(Skull, S(.0205f, .6490f, -.4220f), S(.0088f, .6478f, -.4750f), .0112f, .0092f, .9f, .007f, Vector3.Normalize(S(.2f, -.25f, 1)));
        }
        // The furrow between the brows, the sockets and the nose with its nostrils.
        c.Cut(new(0, .7290f, -.360f), new(0, .7090f, -.4380f), .0014f, .0030f, .016f);
        for (int e = 0; e < 2; e++) c.Cut(Side(EyeAt, e), Side(EyeAt + new Vector3(.008f, .001f, -.016f), e), .0066f, .0108f, .008f);
        c.Egg(Skull, new(0, .6592f, -.4862f), new(.0120f, .0090f, .0098f), .004f, flow);
        for (int e = 0; e < 2; e++) c.Cut(Side(new(.0060f, .6590f, -.4988f), e), Side(new(.0056f, .6600f, -.4908f), e), .0030f, .0021f, .003f).Cut(Side(new(.0068f, .6585f, -.4952f), e), Side(new(.0125f, .6560f, -.4888f), e), .0016f, .0008f, .002f);
        c.Cut(new(0, .6545f, -.4980f), new(0, .6390f, -.4892f), .0011f, .0011f, .003f);
        return c;
    }
    /// <summary>The lower jaw: two thin straight bones that meet under the lip.</summary>
    private static Clay Chops()
    {
        var c = new Clay(); var flow = Vector3.Normalize(new(0, -.2f, 1));
        c.Rod(Jaw, new(0, .6300f, -.4000f), new(0, .6315f, -.4700f), .0080f, .0066f, 1.2f, .008f, flow);
        for (int e = 0; e < 2; e++) c.Rod(Jaw, Side(new(.0200f, .6350f, -.4020f), e), Side(new(.0062f, .6365f, -.4716f), e), .0080f, .0058f, .9f, .006f, flow);
        return c;
    }

    // ---- The coat

    /// <summary>How high the lips meet.</summary>
    private const float Lips = .6388f;
    /// <summary>Where one sees them meet: toward the corners the line rises a little, and that is why he seems to smile.</summary>
    private static float Lip(Vector3 p) => Lips + .0055f * Smooth(-.450f, -.424f, p.Z);
    /// <summary>A last push of the thumb: the muzzle is modelled long, where there is room for lips and teeth, and pressed blunt and deep at the end.</summary>
    public static Vector3 Mould(Vector3 p)
    {
        if (p.Z > -.424f || p.Y < .56f) return p;
        float far = -.424f - p.Z, on = Smooth(0, .030f, far); return new(p.X * (1 + .20f * on), .653f + (p.Y - .653f) * (1 + .15f * on), -.424f - far * (1 - .27f * on));
    }
    /// <summary>What makes a dog look like a child, the short nose and the high brow, a wolf does not have. Mould has pushed the nose in before.</summary>
    private static Vector3 Gaunt(Vector3 p)
    {
        if (p.Z < -.424f && p.Y > .56f) { float far = -.424f - p.Z, on = Smooth(0, .022f, far) * Smooth(.013f, .026f, Vector3.Distance(p with { X = Abs(p.X) }, Mould(EyeAt))); return new(p.X * (1 - .04f * on), .653f + (p.Y - .653f) * (1 - .06f * on), -.424f - far * (1 + .52f * on)); }
        // Its ears are small against the head, and its flanks are drawn in.
        if (p.Y > .712f && p.Z is < -.30f and > -.42f && Abs(p.X) > .012f) return p with { Y = .712f + (p.Y - .712f) * .82f };
        float flank = Smooth(.05f, .16f, p.Z) * Smooth(.34f, .24f, p.Z) * Smooth(.44f, .36f, p.Y) * Smooth(.26f, .30f, p.Y); return p with { X = p.X * (p.Y > .30f ? .92f : 1), Y = p.Y + .035f * flank };
    }
    /// <summary>The coat of a wolf in the same three numbers: x from pale to grey, y from grey to the near black of the ridge and the mask.</summary>
    private static Vector3 Grey(Vector3 p)
    {
        var c = Coat(p); float n = Cloud(p * 13) - .5f;
        if (OnHead(p)) { float high = Smooth(.652f, .668f, p.Y + n * .018f), bridge = Smooth(.640f, .654f, p.Y) * Smooth(-.40f, -.43f, p.Z); return new(Max(high, bridge), Max(Smooth(.684f, .700f, p.Y + n * .02f), bridge * .75f * Smooth(.016f, .008f, Abs(p.X))), c.Z); }
        if (OnTail(p)) { float t = Vector3.Dot(p - Root, TailWay) / (TailPiece * TailCount); return new(1, Smooth(.55f, .75f, t + n * .2f), 1); }
        // A dark saddle that comes down over the shoulders with an edge, grey flanks, and pale only below.
        float ridge = p.Y + n * .05f + .05f * Smooth(-.02f, -.16f, p.Z); return new(Max(Smooth(.30f, .37f, p.Y + n * .07f) * (1 - Smooth(-.25f, -.29f, p.Z) * Smooth(.055f, .035f, Abs(p.X)) * Smooth(.56f, .50f, p.Y)), .55f * Smooth(.10f, .16f, p.Y) * Smooth(-.02f, .02f, n)), Smooth(.485f, .515f, ridge), 1);
    }
    private static bool OnHead(Vector3 p) => p.Y > .60f && p.Z < -.30f;
    private static bool OnTail(Vector3 p) => Vector3.Dot(p - Root, TailWay) > -.005f && p.Z > .25f && p.Y > .47f;

    /// <summary>x: how red the coat is here. y: how many hairs have black tips. z: a little shade that differs from place to place.</summary>
    public static Vector3 Coat(Vector3 p)
    {
        float n = Cloud(p * 13) - .5f, fine = Cloud(p * 47 + new Vector3(3)) - .5f, red, tips;
        if (OnHead(p))
        {
            // Red on the crown, in a blaze down the bridge and along the outside of the cheek. The rest of the face is cream, and the border between them is as sharp as a brush makes it.
            var brow = Side(EyeAt, p.X > 0 ? 1 : 0) + new Vector3(p.X > 0 ? -.0048f : .0048f, .0162f, .002f); float x = Abs(p.X), rag = n * .010f + fine * .008f, near = Smooth(-.452f, -.418f, p.Z);
            float line = float.Lerp(.6655f, .6700f + .0100f * Smooth(.012f, .030f, x) - .025f * Smooth(.036f, .058f, x), near); red = Smooth(line - .0028f, line + .0028f, p.Y + rag) * Smooth(.0068f, .0084f, ((p - brow + new Vector3(0, .34f * (Abs(p.X) - Abs(brow.X)), 0)) * new Vector3(.80f, 1, .5f)).Length() + rag * .15f);
            red *= 1 - (1 - near) * Smooth(.0060f, .0105f, x + rag * .4f); red *= Smooth(-.484f, -.470f, p.Z + fine * .01f); red = Max(red, Smooth(-.368f, -.346f, p.Z + rag * 2) * Smooth(.628f, .650f, p.Y + rag * 2)); tips = red * .12f;
        }
        else if (OnTail(p))
        {
            // Red on what is the outside of the curl, ivory within and at the tip.
            float t = Vector3.Dot(p - Root, TailWay) / (TailPiece * TailCount), outside = Vector3.Dot(p - Root, Vector3.Normalize(new(0, .66f, -.75f)));
            red = Smooth(.012f, -.014f, outside + n * .02f) * (1 - Smooth(.68f, .86f, t + n * .2f));
            // At its root it has the color of the back.
            red = Max(red, 1 - Smooth(.10f, .26f, t + n * .1f)); tips = red * .8f;
        }
        else
        {
            // Red comes down over the shoulders, the thighs and the outside of the legs. Breast, belly and paws stay ivory.
            float high = p.Y + n * .075f - Max(0, -.20f - p.Z) * .75f;
            float leg = Smooth(.12f, .30f, p.Y + n * .1f) * Smooth(.046f, .082f, Abs(p.X) + n * .02f) * .85f, breast = Smooth(-.215f, -.265f, p.Z + n * .03f) * Smooth(.075f, .045f, Abs(p.X)) * Smooth(.47f, .42f, p.Y); if (p.Z < -.2f) breast = Max(breast, Smooth(.030f, .052f, -.218f - (p.Y - .44f) * .607f - p.Z + n * .04f) * Smooth(.40f, .44f, p.Y));
            red = Max(Smooth(.350f, .480f, high), leg) * (1 - breast); tips = Smooth(.470f, .515f, high);
        }
        // The short hair at the lips and in the corners of the eyes is damp, and darker for it.
        float clean = OnHead(p) ? Smooth(.0006f, .0036f, Abs(p.Y - Lip(p)) * 1.2f + Max(0, p.Z + .424f) * .6f + fine * .002f) * (.25f + .75f * Smooth(1.05f, 1.45f, Snub(p) + fine * .2f)) * Smooth(.0085f, .0165f, Vector3.Distance(p, Side(EyeAt + new Vector3(-.003f, -.002f, 0), p.X > 0 ? 1 : 0)) + fine * .004f) : 1;
        return new(Math.Clamp(red, 0, 1), Math.Clamp(tips, 0, 1), clean);
    }

    /// <summary>How far a point is from the bare nose, which ends at 1.</summary>
    private static float Snub(Vector3 p) => ((p - new Vector3(0, .6588f, -.4866f)) / new Vector3(.0131f, .0100f, .0120f)).Length();

    /// <summary>How long the coat is, in metres.</summary>
    private static float Fur(Vector3 p, Vector3 n)
    {
        if (OnHead(p))
        {
            float back = Smooth(-.455f, -.345f, p.Z), cheek = Smooth(-.420f, -.365f, p.Z) * (1 - Smooth(.665f, .695f, p.Y)), eye = Vector3.Distance(p, Side(EyeAt, p.X > 0 ? 1 : 0));
            float muzzle = Smooth(1.0f, 1.16f, Snub(p));
            return (.0030f + .0085f * back + .0290f * cheek * Smooth(-.400f, -.350f, p.Z) + .0060f * cheek) * muzzle * float.Lerp(1, Smooth(.0002f, .0014f, Abs(p.Y - Lip(p))), Smooth(-.422f, -.436f, p.Z)) * (.25f + .75f * Smooth(.010f, .018f, eye)) * Smooth(.0066f, .0080f, eye);
        }
        if (OnTail(p)) return .034f + .030f * Smooth(0, .06f, Vector3.Dot(p - Root, TailWay));
        float leg = Smooth(.24f, .37f, p.Y), breeches = Smooth(.215f, .275f, p.Z) * Smooth(.21f, .32f, p.Y) * .026f, ruff = Smooth(-.19f, -.26f, p.Z) * Smooth(.345f, .47f, p.Y) * .022f, belly = Smooth(-.5f, -.95f, n.Y) * leg * -.008f;
        float feather = p.Z < 0 && p.Y < .30f ? Smooth(.10f, .22f, p.Y) * Smooth(.2f, .8f, n.Z) * .010f : 0;
        // The rope presses the ruff down.
        float rope = p.Z < -.20f && p.Y > .42f ? float.Lerp(.10f, Vector3.Dot(p - Collar, CollarWay) > 0 ? .30f : 1, Smooth(.010f, .032f, Abs(Vector3.Dot(p - Collar, CollarWay)))) : 1;
        return (float.Lerp(p.Y < .035f ? .0038f : .0070f, .0290f, leg) + breeches + ruff + .006f * OnNeck(p) * Smooth(.52f, .59f, p.Y) + belly + feather) * rope;
    }

    /// <summary>How much of the length of the coat is wool below the locks.</summary>
    private const float Wool = .52f;
    /// <summary>One amount of detail.</summary>
    /// <param name="Cell">How wide the triangles of the trunk are, of the face, and of what the fur grows on: on the trunk, on paws and tail, and on the face.</param>
    /// <param name="Locks">Locks of many hairs that lie along the body, and how broad each is.</param>
    /// <param name="Hairs">Long single hairs over the fur, and how wide each is.</param>
    public readonly record struct Detail(float Cell, float Face, float Coat, float Paw, float FaceFur, int Shells, int Hairs, float Width, float Thin = 1, int Locks = 0, float Broad = 0, int Plush = 0);
    /// <summary>For a dog one can touch, for one beside you, across a clearing and far off, and one that only casts the shadow.</summary>
    public static readonly (string Name, Detail Detail)[] Levels =
    [
        ("touch", new(.0125f, .0034f, .0125f, .0080f, .0034f, 1, 0, 0, 1, 9000)),
        ("near", new(.0150f, .0055f, .0150f, .0100f, .0055f, 1, 0, 0, 1, 9000)),
        ("middle", new(.0200f, .0095f, .0200f, .0140f, .0095f, 1, 0, 0, 1.7f, 6000)),
        ("far", new(.0280f, .0160f, .0280f, .0200f, .0160f, 1, 0, 0, 3, 4000)),
        ("shade", new(.0300f, .0240f, .0420f, 0, 0, 0, 0, 0))
    ];

    /// <summary>
    /// Casts the dog, which takes seconds: Art/hounds/bake.cs does it ahead, and <see cref="DogCoat"/> lets the fur grow when the game begins.
    /// The body is ready. The hides hold the lie of the hair in their UV and its length in the color, and each hair is one triangle: root, middle and tip.
    /// </summary>
    public static SkinPart[] Cast(Detail detail, bool wolf = false)
    {
        var skin = (ShaderMaterial?)null; bool shade = detail.Shells == 0;
        var trunk = Trunk(wolf); Func<Vector3, Vector3> last = wolf ? p => Gaunt(Mould(p)) : Mould; Func<Vector3, Vector3> Coat = wolf ? Grey : DogBody.Coat; var head = Head(); var chops = Chops(); var body = new Flesh { Last = last, Thin = detail.Thin };
        // The paws are made finer than the trunk, and both meet at the knee.
        const float knee = .125f; bool Low(Vector3 p) => p.Y < knee; var hide = trunk.Skin(detail.Cell); var chin = chops.Skin(detail.Face);
        // The clay of the neck in the head ends inside the ruff.
        static bool Front(Vector3 p) => p.Z < -.318f || p.Y > .655f;
        var face = head.Skin(detail.Face, Front);

        // z of the color says what it is: 0 skin under fur, 1 nose and pads, 2 eye, 3 tongue, 4 teeth, 5 mouth, 6 claw, 7 rope, 8 brass. w at 0 is the dark rim of eyes and lips.
        // What one sees is the coat itself, in a few large planes: the skin is pushed out by most of the length of the hair.
        static Hide Wide(Hide on, float share)
        {
            Vector3[] at = [.. on.At.Select((p, i) => p + on.Normal[i] * share * Fur(p, on.Normal[i]))]; var normal = new Vector3[at.Length];
            for (int i = 0; i < on.Faces.Length; i += 3) { var (a, b, c) = (on.Faces[i], on.Faces[i + 1], on.Faces[i + 2]); var n = Vector3.Cross(at[b] - at[a], at[c] - at[a]); normal[a] += n; normal[b] += n; normal[c] += n; }
            return new(at, [.. normal.Select((n, i) => n.LengthSquared() < 1e-16f ? on.Normal[i] : Vector3.Normalize(n) * (Vector3.Dot(n, on.Normal[i]) < 0 ? -1 : 1))], on.Faces);
        }
        // Metres along the body, for the brush: also a breast and a back get some of both.
        static Vector2 Metres(Vector3 p) => new(p.Z + .7f * Abs(p.X), p.Y - .7f * Abs(p.X));
        if (!shade) foreach (var (piece, share) in ((Hide, float)[])[(trunk.Skin(detail.Cell, p => p.Y > knee - detail.Cell * 1.6f), .62f), (trunk.Skin(detail.Paw, Low), .5f)])
        {
            var wide = Wide(piece, share); body.Hung(trunk, wide, piece.At, (p, n) => { var c = Coat(p); return new(c.X, c.Y, p.Y < .010f && n.Y < -.4f ? 1 : 0, 1 - .42f * Smooth(-.300f, -.345f, p.Z) * Smooth(.530f, .585f, p.Y)); }, Metres);
        }
        var under = shade ? face : Wide(face, .55f);
        body.Hung(head, under, face.At, (p, n) =>
        {
            bool nose = Snub(p) < 1.05f, inside = n.Y < -.80f && p.Z is < -.425f and > -.478f && p.Y < .6455f && Abs(p.X) < .0110f;
            float lip = 1 - Smooth(.0026f, .0008f, Abs(p.Y - Lip(p))) * Smooth(-.420f, -.434f, p.Z), eye = .30f + .70f * Smooth(.0060f, .0085f, Vector3.Distance(p, Side(EyeAt, p.X > 0 ? 1 : 0)));
            var c = Coat(p); return new(c.X, c.Y, inside && !nose ? 5 : Smooth(1.24f, .82f, Snub(p)), lip * eye * (.14f + .86f * Smooth(1.06f, 1.42f, Snub(p))) * (1 - .40f * Smooth(.638f, .620f, p.Y) * Smooth(-.40f, -.36f, p.Z) * Smooth(.055f, .035f, Abs(p.X))));
        }, p => new(p.X * (1 + (p.Z + .51f) * 50), p.Y + p.Z * .7f));
        body.Clay(chops, chin, (p, n) => new(0, 0, n.Y > .60f && Abs(p.X) < .0110f && p.Z < -.41f ? 5 : 0, 1 - Smooth(.6340f, .6375f, p.Y) * Smooth(-.428f, -.440f, p.Z)));

        for (int s = 0; s < 2; s++)
        {
            int side = s; float to = s == 0 ? -1 : 1; Vector3 S(Vector3 v) => Side(v, side); var eye = S(EyeAt);
            // The ball turns on its own bone. Its color holds the way from its middle.
            body.Sheet(20, 14, true, (u, v) => { var (sn, cs) = SinCos(-u * Tau); var (b, a) = SinCos(v * PI); return eye + new Vector3(cs * b, sn * b, -a) * EyeSize; }, (_, _) => new(Eye + side, 1), (u, v, p) => new((p.X - eye.X) / EyeSize * .5f + .5f, (p.Y - eye.Y) / EyeSize * .5f + .5f, 2, p.Z < eye.Z ? 1 : 0));
            // Lids: an almond around the eye that rises to its outer corner, and runs out into the face.
            var out_ = Vector3.Normalize(new Vector3(to * .50f, .06f, -1)); var x = Vector3.Normalize(Vector3.Cross(Vector3.UnitY, -out_)) * -to; var y = Vector3.Normalize(Vector3.Cross(x, out_)); if (y.Y < 0) y = -y;
            body.Sheet(28, 5, true, (u, v) =>
            {
                var (sn, cs) = SinCos(u * Tau); float a = .0090f, b = sn > 0 ? .0070f : .0042f; float ex = a * cs, ey = b * sn * (1 - .30f * cs * cs) + .045f * ex;
                // The skin around it never lies inside the ball.
                float wide = 1 + v * (sn > 0 ? .95f : .95f + 1.75f * -sn); var flat = x * ex * (1 + v * (.55f - .40f * cs * cs)) + y * ey * wide;
                float r = EyeSize * 1.045f; var on = eye + flat + out_ * Sqrt(Max(0, r * r - flat.LengthSquared() * (1 - v * .6f)));
                if (v < .01f) return on; var skinned = head.Onto(on); var lid = Vector3.Lerp(on + out_ * .0009f * Sin(v * PI), skinned - out_ * (.0004f + .0022f * cs * cs * v), Smooth(.3f, 1, v)) - eye; float deep = lid.Length() / (EyeSize * 1.06f); return eye + (deep < 1 ? lid / deep : lid);
            }, (_, _) => new(Skull, 1), (u, v, p) => new(Max(.18f, Coat(p).X), 0, 0, Sin(u * Tau) > .1f ? Smooth(.20f, .95f, v) : Smooth(.12f, .44f, v)), side == 1);
            // The lid that shuts is a shell inside that almond.
            body.Sheet(16, 12, false, (u, v) => { var (sn, cs) = SinCos(PI * u); var (up, flat) = SinCos(v * PI * .92f); return eye + new Vector3(cs * flat * to, up, -sn * flat) * EyeSize * 1.028f; }, (_, _) => new(Lid + side, 1), (u, v, p) => new(1, .15f, 0, .26f + .20f * Smooth(.01f, .09f, v)), side == 1);
            // Ears: a thick cupped leaf with a back and an inside.
            for (int f = 0; f < 2; f++) { int inner = f; body.Sheet(12, 12, false, (u, v) => Leaf(side, u, v, inner), (_, _) => new(Ear + side, 1), (u, v, p) => new(inner == 0 || Abs(u - .5f) > .40f || v > .90f ? 1 : wolf ? .55f : .10f, wolf ? inner == 0 || Abs(u - .5f) > .34f || v > .8f ? 1 : 0 : inner == 0 ? .3f : 0, 0, inner == 0 ? 1 : .55f + .45f * v), (side == 0) == (inner == 0)); }
            for (int t = 0; t < 6; t++)
            {
                float z = -.4760f + t * .0088f, xx = .0080f + t * .0012f, big = t == 1 ? .0066f : .0030f;
                Tooth(S(new(xx, .6452f, z)), -big, Skull); Tooth(S(new(xx - .0030f, .6350f, z + .0045f)), big * .60f, Jaw);
            }
            for (int l = 0; l < 2; l++) for (int t = 0; t < 4; t++)
            {
                var j = Side(Joints[l][4], s); float across = (t - 1.5f) * .0167f, ahead = t is 1 or 2 ? -.010f : .008f; int bone = Leg + (l * 2 + s) * 4 + 3;
                var root = j + new Vector3(across, .0010f, ahead - .0125f); var tip = root + new Vector3(0, -.0095f, -.0115f);
                body.Sheet(6, 3, true, (u, v) => { var (sn, cs) = SinCos(u * Tau); float r = .0036f * (1 - v * v); return Vector3.Lerp(root, tip, v) + new Vector3(0, .0016f * Sin(v * PI), 0) + new Vector3(cs * r, sn * r, 0); }, (_, _) => new(bone, 1), (_, _, _) => new(0, 0, 6, 1), true);
            }
        }
        // The tongue hangs on the jaw, and its front half on a bone of its own.
        body.Sheet(12, 12, true, (u, v) =>
        {
            var (sn, cs) = SinCos(u * Tau); float w = Pow(Sin(Min(1, v * .93f + .06f) * PI), .55f);
            return new(cs * .0098f * w, .6400f + sn * .0026f * w + (Abs(cs) - .4f) * .0016f * w, -.408f - v * .062f);
        }, (_, v) => { float t = Smooth(.35f, .75f, v); return t <= 0 ? new(Jaw, 1) : new(Jaw, 1 - t + .001f, Tongue, t); }, (_, _, _) => new(0, 0, 3, 1), true);
        if (!wolf) { Rope(body, trunk); Charm(body); }

        // A shadow is as wide as the fur.
        if (shade) { var wide = new Flesh { Last = last }; wide.Clay(trunk, new([.. hide.At.Select((p, i) => p + hide.Normal[i] * Fur(p, hide.Normal[i]) * .55f)], hide.Normal, hide.Faces), (_, _) => Vector4.One); wide.Clay(head, new([.. face.At.Select((p, i) => p + face.Normal[i] * Fur(p, face.Normal[i]) * .4f)], face.Normal, face.Faces), (_, _) => Vector4.One); for (int s = 0; s < 2; s++) { int side = s; wide.Sheet(4, 3, false, (u, v) => Leaf(side, u, v, 0), (_, _) => new(Ear + side, 1), (_, _, _) => Vector4.One); } return [wide.Part("body", skin!)]; }

        Tufts(); return [body.Part("body", skin!)];

        // Large locks where the outline of a dog like this breaks: cheeks, ruff, breast, breeches and tail. Each is one solid piece with a point, as one stroke of a loaded brush would leave it.
        void Tufts()
        {
            var taken = new List<(Vector3 At, float Room)>(); float few = Sqrt(detail.Thin), large = 1 + .16f * (detail.Thin - 1);
            foreach (var (clay, on, part) in ((Clay, Hide, int)[])[(trunk, hide, 0), (head, face, 1)])
                foreach (var root in HairStrands.Scatter(new Mesh([.. on.At.Select((p, i) => new Vertex(p, on.Normal[i], Vector4.One, default))], on.Faces), detail.Locks / (part == 1 ? 3 : 1) * (wolf ? 2 : 1)))
                {
                    var p = root.Position; var n = Vector3.Normalize(root.Normal); float dice = root.Random; var (length, broad, lift) = wolf ? Mane(p, n, part == 1) : Lock(p, n, part == 1); if (length < .01f) continue; float room = broad * 1.02f * few; if (taken.Any(t => Vector3.DistanceSquared(t.At, p) < (t.Room + room) * (t.Room + room) * .25f)) continue; taken.Add((p, room));
                    var (hold, flow) = clay.At(p); var lie = Lie(p, n, flow); if (lie.LengthSquared() < .04f) continue; lie = Vector3.Normalize(lie + Vector3.Cross(n, lie) * (dice - .5f) * .5f + new Vector3(0, -.12f, 0)); lie = Vector3.Normalize(lie - n * Vector3.Dot(lie, n)); var side = Vector3.Normalize(Vector3.Cross(lie, n)); length *= (.8f + .45f * (dice * 13.7f % 1)) * large; broad *= (.85f + .3f * (dice * 7.3f % 1)) * large;
                    var from = p + n * Fur(p, n) * (part == 1 ? .30f : .34f) - lie * length * .22f; var c = Coat(p + lie * length * .25f); var turn = new Vector2(dice * 3, dice * 17 % 5);
                    body.Sheet(6, 4, true, (u, v) =>
                    {
                        // Broad soon after its root, then narrowing to a point that turns away from the body.
                        var (sn, cs) = SinCos(u * Tau); float wide = broad * .5f * Pow(Max(.004f, Sin(PI * Pow(.10f + .90f * v, .62f))), .8f), thick = wide * .62f; var core = from + lie * length * v + n * (Fur(p, n) * .45f * Sin(v * PI * .75f) + length * lift * v * v); return core + side * cs * wide + n * sn * thick;
                    }, (_, _) => hold, (_, _, _) => new(c.X, c.Y, 0, 1), uv: (u, v) => turn + new Vector2(length * v, (u - .5f) * broad));
                }
        }
        // The mane of a wolf stands from the brow to behind the shoulders, points backwards, and is what one knows him by in the fog.
        static (float Long, float Broad, float Lift) Mane(Vector3 p, Vector3 n, bool head)
        {
            float x = Abs(p.X);
            if (head) return p.Z > -.400f && p.Z < -.325f && x > .034f && p.Y is > .608f and < .678f ? (.052f, .032f, .06f) : p.Z > -.350f && p.Y > .68f ? (.070f, .034f, .30f) : default;
            if (OnTail(p)) return Vector3.Dot(p - Root, TailWay) > .04f ? (.090f, .040f, .14f) : default;
            if (p.Z < -.06f && p.Y > .50f && x < .050f) return (.105f, .044f, .30f);
            if (p.Z < -.17f && p.Y > .44f) return p.Z < -.33f && p.Y > .53f ? default : (.092f, .044f, .20f);
            if (p.Z < -.19f && p.Y > .32f && x < .062f && n.Z < -.2f) return (.090f, .040f, .22f);
            if (n.Y < -.6f && p.Y > .28f && x < .036f && p.Z < .06f) return (.070f, .034f, .22f);
            if (p.Y > .49f && x < .032f) return (.064f, .036f, .08f);
            if (p.Z > .205f && p.Y is > .25f and < .43f && n.Z > .25f) return (.066f, .032f, .26f);
            if (p.Z < -.10f && p.Y is > .16f and < .30f && n.Z > .45f) return (.056f, .024f, .26f);
            return default;
        }
        // How long a lock is here, how broad, and how far its point stands away from the body. Most of the body has none and stays calm.
        static (float Long, float Broad, float Lift) Lock(Vector3 p, Vector3 n, bool head)
        {
            float x = Abs(p.X);
            if (head) return p.Z > -.402f && p.Z < -.330f && x > .034f && p.Y is > .612f and < .668f ? (.050f, .028f, .26f) : default;
            if (OnTail(p)) return Vector3.Dot(p - Root, TailWay) > .03f ? (.082f, .036f, .26f) : default;
            if (p.Z < -.12f && p.Y > .40f && Vector3.Dot(p - Collar, CollarWay) > -.030f) return default;
            if (p.Z < -.185f && p.Y > .485f) return (.056f, .038f, n.Z < -.2f ? .16f : .08f);
            if (p.Z < -.20f && p.Y > .335f && x < .062f && n.Z < -.25f) return (.060f, .040f, .16f);
            if (p.Z > .205f && p.Y is > .27f and < .43f && n.Z > .25f) return (.072f, .036f, .26f);
            if (p.Z < -.10f && p.Y is > .15f and < .29f && n.Z > .45f) return (.050f, .022f, .24f);
            if (p.Y > .49f && x < .035f && p.Z < .10f) return (.056f, .034f, .05f);
            if (n.Y < -.7f && p.Y > .30f && x < .03f && p.Z < .04f) return (.050f, .030f, .16f);
            return default;
        }
                void Tooth(Vector3 at, float high, int bone) => body.Sheet(6, 3, true, (u, v) => { var (sn, cs) = SinCos(-u * Tau); float r = .0026f * (1 - v * v); return at + new Vector3(cs * r, v * high, sn * r + v * v * .0015f); }, (_, _) => new(bone, 1), (_, _, _) => new(0, 0, 4, 1), high < 0);
    }

    private static float OnNeck(Vector3 p) => OnHead(p) || p.Z > 0 ? 0 : Smooth(.44f, .50f, p.Y) * Smooth(-.17f, -.23f, p.Z);
    /// <summary>How far the hair stands off the skin: flat on the muzzle, full on the body.</summary>
    public static float Stand(Vector3 p) => OnNeck(p) is > 0 and var neck ? float.Lerp(.62f, .34f, neck) : OnHead(p) ? float.Lerp(.30f, .55f, Smooth(-.440f, -.360f, p.Z)) : .50f;
    /// <summary>The way the hair lies on the skin.</summary>
    private static Vector3 Lie(Vector3 p, Vector3 n, Vector3 flow)
    {
        // On the head it runs from the nose over the brow and away from the eyes. At the ruff it opens like a fan.
        if (OnHead(p)) flow = p - new Vector3(0, float.Lerp(.655f, .600f, Smooth(.665f, .690f, p.Y)), -.54f) + new Vector3(p.X * 1.2f, 0, .02f);
        var lie = flow - n * Vector3.Dot(flow, n);
        // Where the hair runs apart in all directions it stands up, or the skin would show in the middle.
        float share = lie.Length() / Max(1e-6f, flow.Length()); return share < 1e-4f ? default : lie / lie.Length() * (OnHead(p) ? Smooth(0, .55f, share) : 1);
    }

    private static Vector3 Leaf(int side, float u, float v, int inside)
    {
        float x = u * 2 - 1, half = .0400f * Pow(1 - Pow(v, 1.7f), .72f) * (.78f + .22f * Smooth(0, .25f, v)), round = Sqrt(Max(0, 1 - x * x)), cup = (1 - x * x) * .0120f * (1 - v * .6f) - (inside == 1 ? .0084f * round * (1 - v * .45f) * Smooth(1, .9f, v) : 0);
        var p = new Vector3(x * half + v * .003f, -.020f + v * .078f, cup - v * v * .015f);
        // The leaf looks ahead and a little to its side.
        p = Vector3.Transform(p, Quaternion.CreateFromAxisAngle(Vector3.UnitY, -.42f)); return Side(EarAt + p, side);
    }

    private static void Charm(Flesh body)
    {
        // A strip of wood on a thread, worn round at its corners.
        body.Sheet(5, 2, true, (u, v) => { var (s, c) = SinCos(u * Tau); return Knot + new Vector3(c * .0012f, -.012f * v, s * .0012f); }, (_, _) => new(Tag, 1), (_, _, _) => new(0, 0, 7, 1), true);
        body.Sheet(24, 8, true, (u, v) =>
        {
            var (s, c) = SinCos(u * Tau); float x = Pow(Abs(c), .35f) * Sign(c) * .0105f, y = Pow(Abs(s), .35f) * Sign(s) * .0180f, t = v * 2 - 1, r = Pow(1 - Pow(Abs(t), 6), .3f);
            return Knot + new Vector3(x * r, -.030f + y * r, -t * .0024f);
        }, (_, _) => new(Tag, 1), (_, _, p) => new((p.X - Knot.X) / .021f + .5f, (p.Y - Knot.Y + .030f) / .036f + .5f, 8, 1), true);
    }

    private static readonly Vector3 Collar = Vector3.Lerp(Withers, Nape, .47f) + new Vector3(0, -.012f, 0), CollarWay = Vector3.Normalize(Nape - Withers + new Vector3(0, .02f, -.06f));
    /// <summary>A twisted rope of red hemp around the neck, a knot under the throat, and a small wooden tag.</summary>
    private static void Rope(Flesh body, Clay trunk)
    {
        var middle = Collar; var axis = CollarWay; var x = Vector3.UnitX; var y = Vector3.Normalize(Vector3.Cross(axis, x));
        // It lies on the hide all the way round, in the pressed fur.
        var ring = new Vector3[133];
        for (int i = 0; i < 133; i++)
        {
            var (sn, cs) = SinCos(i / 132f * Tau); var way = x * cs + y * sn; float far = .13f;
            for (int k = 0; k < 24; k++) far -= trunk.Distance(middle + way * far) * .8f;
            ring[i] = way * (far + .0115f);
        }
        Vector3 Ring(float t) { t = (t - Floor(t)) * 132; int i = Math.Min((int)t, 131); return Vector3.Lerp(ring[i], ring[i + 1], t - i); }
        for (int strand = 0; strand < 3; strand++)
        {
            float shift = strand / 3f;
            body.Sheet(6, 132, true, (u, v) =>
            {
                Vector3 Core(float t) { var (a, b) = SinCos((t * 19 + shift) * Tau); var on = Ring(t); var out_ = Vector3.Normalize(on); return middle + on + (out_ * b + axis * a) * .0050f; }
                var at = Core(v); var way = Vector3.Normalize(Core(v + .002f) - Core(v - .002f)); var side = Vector3.Normalize(Vector3.Cross(way, axis)); var up = Vector3.Cross(side, way); var (s, c) = SinCos(u * Tau); return at + (side * c + up * s) * .0052f;
            }, (_, v) => trunk.At(middle + Ring(v)).Hold, (_, v, _) => new(v, 0, 7, 1), true);
        }
    }
}
