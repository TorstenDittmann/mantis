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

    public static readonly (Vector3 At, Quaternion Turn)[] Bind = Build();
    public static readonly Bone[] Rest = [.. Bind.Select((b, i) => new Bone($"s{i}", -1, b.At, b.Turn, Vector3.One))];
    public static Matrix4x4 At(int i) => Matrix4x4.CreateFromQuaternion(Bind[i].Turn) * Matrix4x4.CreateTranslation(Bind[i].At);
    /// <summary>The bone of a piece of a finger. The fourth finger is the thumb.</summary>
    public static int Piece(int side, int finger, int piece) => finger == 4 ? Thumb + side * 2 + piece : Finger + side * 12 + finger * 3 + piece;

    private static (Vector3, Quaternion)[] Build()
    {
        var x = Vector3.UnitX; var b = new (Vector3, Quaternion)[Count];
        b[Pelvis] = Frame(Hips, Back, x); b[Loin] = Frame(Back, Top, x); b[Chest] = Frame(Top, Top + new Vector3(0, 1, -.2f), x); b[Neck] = Frame(Top, Head, x); b[Skull] = (Head, Quaternion.Identity); b[Jaw] = (Hinge, Quaternion.Identity);
        for (int s = 0; s < 2; s++)
        {
            int side = s; Vector3 S(Vector3 v) => Side(v, side);
            b[Lid + s * 2] = b[Lid + s * 2 + 1] = b[Eye + s] = (Head + S(EyeAt), Quaternion.Identity); b[Ear + s] = (Head + S(EarAt), Quaternion.Identity);
            b[Collar + s] = Frame(S(new(.025f, 1.325f, -.070f)), S(Shoulder), Vector3.UnitZ); b[Arm + s] = Frame(S(Shoulder), S(Elbow), S(Across)); b[Fore + s] = Frame(S(Elbow), S(Wrist), S(Across)); b[Hand + s] = Frame(S(Wrist), S(Wrist + Along), S(Across));
            b[Thigh + s] = Frame(S(Hip), S(Knee), x); b[Shin + s] = Frame(S(Knee), S(Ankle), x); b[Foot + s] = (S(Ankle), Quaternion.Identity); b[Toes + s] = (S(new(Ankle.X + .008f, .022f, Ankle.Z - .135f)), Quaternion.Identity);
            for (int f = 0; f < 5; f++) for (int k = 0; k < Fingers[f].Length - 1; k++) b[Piece(s, f, k)] = Frame(S(OnHand(Fingers[f][k])), S(OnHand(Fingers[f][k + 1])), S(Across));
        }
        return b;
    }
}
