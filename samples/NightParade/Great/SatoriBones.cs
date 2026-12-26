using System.Numerics;
using Mantis.Rendering;
using static MantisProject.Great.ApeBones;

namespace MantisProject.Great;

using Bone = Mantis.Rendering.Bone;

/// <summary>
/// The skeleton of Satori as it was built: as tall as you, thin and old, with a bent back, a neck that comes forward and hands that hang to the knee.
/// It looks north (-Z) and its right side is at +X. Until the toes the numbers are those of the ape.
/// </summary>
internal static class SatoriBones
{
    public const int Pelvis = 0, Loin = 1, Chest = 2, Neck = 3, Skull = 4, Jaw = 5, Lid = 6, Eye = 10, Ear = 12, Collar = 14, Arm = 16, Fore = 18, Hand = 20, Thigh = 22, Shin = 24, Foot = 26, Toes = 28,
        // Left thumb then right one, two pieces each. Then four fingers of the left hand with three pieces each, and those of the right.
        Thumb = 30, Finger = 34, Count = 58;

    public static readonly Vector3 Hips = new(0, .900f, .050f), Back = new(0, 1.110f, .070f), Top = new(0, 1.325f, .000f);
    /// <summary>The middle of the head, between the ears. The face is measured from here.</summary>
    public static readonly Vector3 Head = new(0, 1.500f, -.120f), Hinge = Head + new Vector3(0, -.030f, -.004f), EyeAt = new(.0315f, .0088f, -.0622f), EarAt = new(.0700f, -.004f, .010f);
    /// <summary>How far the mouth stands open in the built pose, in radians.</summary>
    public const float Open = .20f;
    public static readonly Vector3 Shoulder = new(.168f, 1.318f, -.020f), Elbow = Shoulder + Vector3.Normalize(new(.36f, -.92f, .10f)) * .325f, Wrist = Elbow + Vector3.Normalize(new(.20f, -.95f, -.22f)) * .315f;
    public static readonly Vector3 Hip = new(.085f, .885f, .045f), Knee = new(.105f, .475f, -.020f), Ankle = new(.110f, .085f, .060f);
    public const float UpperArm = .325f, LowerArm = .315f;

    public static readonly Vector3 Along = Vector3.Normalize(Wrist - Elbow), Across = Vector3.Normalize(Vector3.Cross(Vector3.Cross(Along, new(-.55f, 0, -.85f)), Along)), Palm = Vector3.Normalize(Vector3.Cross(Across, Along));
    public static Vector3 OnHand(float across, float along, float out_) => Wrist + Across * across + Along * along + Palm * out_;
    public static Vector3 OnHand(Vector3 p) => OnHand(p.X, p.Y, p.Z);
    /// <summary>The joints of the fingers from the index to the little one, then of the thumb: knuckle, two joints and the tip.</summary>
    public static readonly Vector3[][] Fingers =
    [
        [new(.0270f, .0940f, -.0010f), new(.0300f, .1430f, .0040f), new(.0305f, .1760f, .0110f), new(.0300f, .2060f, .0200f)], [new(.0085f, .0980f, -.0030f), new(.0092f, .1530f, .0020f), new(.0092f, .1900f, .0090f), new(.0088f, .2230f, .0190f)],
        [new(-.0100f, .0950f, -.0020f), new(-.0118f, .1460f, .0030f), new(-.0122f, .1810f, .0100f), new(-.0122f, .2120f, .0195f)], [new(-.0265f, .0860f, .0010f), new(-.0310f, .1240f, .0055f), new(-.0326f, .1500f, .0115f), new(-.0332f, .1750f, .0190f)],
        [new(.0290f, .0320f, .0100f), new(.0520f, .0700f, .0250f), new(.0620f, .1080f, .0330f)]
    ];

    /// <summary>The measures of one body, for whatever is built and hung up as Satori is.</summary>
    public static readonly Physique Body = new() { Hips = Hips, Back = Back, Top = Top, Head = Head, Hinge = Hinge, EyeAt = EyeAt, EarAt = EarAt, Open = Open, Shoulder = Shoulder, Elbow = Elbow, Wrist = Wrist, Hip = Hip, Knee = Knee, Ankle = Ankle, Fingers = Fingers, HeadSize = 1.34f, HandSize = 1.24f, EarSize = 1.75f };
    public static readonly (Vector3 At, Quaternion Turn)[] Bind = Body.Bind;
    public static readonly Bone[] Rest = Body.Rest;
    public static Matrix4x4 At(int i) => Matrix4x4.CreateFromQuaternion(Bind[i].Turn) * Matrix4x4.CreateTranslation(Bind[i].At);
    /// <summary>The bone of a piece of a finger. The fourth finger is the thumb.</summary>
    public static int Piece(int side, int finger, int piece) => finger == 4 ? Thumb + side * 2 + piece : Finger + side * 12 + finger * 3 + piece;
}

/// <summary>
/// The measures of a body with the bones of Satori: a thin old spirit, or a god four metres tall. Whoever has more bones hangs them behind these and says where they are.
/// </summary>
internal sealed class Physique
{
    public required Vector3 Hips, Back, Top, Head, Hinge, EyeAt, EarAt, Shoulder, Elbow, Wrist, Hip, Knee, Ankle; public required float Open; public required Vector3[][] Fingers;
    /// <summary>How much larger head, hands and feet are than they were built, and the ears once more.</summary>
    public float HeadSize = 1, HandSize = 1, EarSize = 1;
    public float Size(int bone) => bone is >= SatoriBones.Ear and < SatoriBones.Ear + 2 ? HeadSize * EarSize : bone is >= SatoriBones.Skull and < SatoriBones.Ear ? HeadSize : bone is >= SatoriBones.Hand and < SatoriBones.Hand + 2 or >= SatoriBones.Foot and < SatoriBones.Count ? HandSize : 1;
    /// <summary>What hangs on this body besides: each bone from one point to the next.</summary>
    public (Vector3 From, Vector3 To)[] More = [];
    public Vector3 Along => Vector3.Normalize(Wrist - Elbow);
    public Vector3 Across => Vector3.Normalize(Vector3.Cross(Vector3.Cross(Along, new(-.55f, 0, -.85f)), Along));
    public Vector3 Palm => Vector3.Normalize(Vector3.Cross(Across, Along));
    public Vector3 OnHand(Vector3 p) => Wrist + Across * p.X + Along * p.Y + Palm * p.Z;
    public float UpperArm => Vector3.Distance(Shoulder, Elbow);
    public float LowerArm => Vector3.Distance(Elbow, Wrist);
    public (Vector3 At, Quaternion Turn)[] Bind => field ??= Build();
    public Bone[] Rest => field ??= [.. Bind.Select((b, i) => new Bone($"s{i}", -1, b.At, b.Turn, Vector3.One))];

    private (Vector3, Quaternion)[] Build()
    {
        var x = Vector3.UnitX; var b = new (Vector3, Quaternion)[SatoriBones.Count + More.Length];
        b[SatoriBones.Pelvis] = Frame(Hips, Back, x); b[SatoriBones.Loin] = Frame(Back, Top, x); b[SatoriBones.Chest] = Frame(Top, Top + new Vector3(0, 1, -.2f), x); b[SatoriBones.Neck] = Frame(Top, Head, x); b[SatoriBones.Skull] = (Head, Quaternion.Identity); b[SatoriBones.Jaw] = (Hinge, Quaternion.Identity);
        for (int s = 0; s < 2; s++)
        {
            int side = s; Vector3 S(Vector3 v) => Side(v, side);
            b[SatoriBones.Lid + s * 2] = b[SatoriBones.Lid + s * 2 + 1] = b[SatoriBones.Eye + s] = (Head + S(EyeAt), Quaternion.Identity); b[SatoriBones.Ear + s] = (Head + S(EarAt), Quaternion.Identity);
            b[SatoriBones.Collar + s] = Frame(S(new(.025f, Top.Y, Top.Z - .070f)), S(Shoulder), Vector3.UnitZ); b[SatoriBones.Arm + s] = Frame(S(Shoulder), S(Elbow), S(Across)); b[SatoriBones.Fore + s] = Frame(S(Elbow), S(Wrist), S(Across)); b[SatoriBones.Hand + s] = Frame(S(Wrist), S(Wrist + Along), S(Across));
            b[SatoriBones.Thigh + s] = Frame(S(Hip), S(Knee), x); b[SatoriBones.Shin + s] = Frame(S(Knee), S(Ankle), x); b[SatoriBones.Foot + s] = (S(Ankle), Quaternion.Identity); b[SatoriBones.Toes + s] = (S(new(Ankle.X + .008f, .022f, Ankle.Z - .135f)), Quaternion.Identity);
            for (int f = 0; f < 5; f++) for (int k = 0; k < Fingers[f].Length - 1; k++) b[SatoriBones.Piece(s, f, k)] = Frame(S(OnHand(Fingers[f][k])), S(OnHand(Fingers[f][k + 1])), S(Across));
        }
        for (int i = 0; i < More.Length; i++) b[SatoriBones.Count + i] = Frame(More[i].From, More[i].To, x); return b;
    }
}
