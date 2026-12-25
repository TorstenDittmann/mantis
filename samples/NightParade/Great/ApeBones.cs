using System.Numerics;
using Mantis.Rendering;

namespace MantisProject.Great;

using Bone = Mantis.Rendering.Bone;

/// <summary>The skeleton of the giant ape as it was built: it looks north (-Z), its right side is at +X, and it stands with bent knees and hanging arms.</summary>
internal static class ApeBones
{
    public const int Pelvis = 0, Loin = 1, Chest = 2, Neck = 3, Skull = 4, Jaw = 5, Lid = 6, Eye = 10, Ear = 12,
        // Two of each from here on, left first.
        Collar = 14, Arm = 16, Fore = 18, Hand = 20, Thigh = 22, Shin = 24, Foot = 26, Toes = 28, Thumb = 30,
        // Left hand then right hand: thumb, then four fingers with two pieces each.
        Finger = 34, Mane = 50, ManeChains = 9, Count = Mane + ManeChains * 2;

    public static readonly Vector3 Hips = new(0, 1.04f, .12f), Up = Vector3.Normalize(new(0, .963f, -.27f)), Back = Hips + Up * .39f, Top = Hips + Up * .78f;
    /// <summary>The middle of the head. Everything about the face is measured from here.</summary>
    public static readonly Vector3 Head = Top + new Vector3(0, .325f, -.41f);
    public static readonly Vector3 Hinge = Head + new Vector3(0, -.050f, .035f), EyeAt = new(.0640f, .0130f, -.1485f), EarAt = new(.172f, .015f, .045f);
    /// <summary>How far the mouth stands open in the built pose, in radians.</summary>
    public const float Open = .36f;
    public static readonly Vector3 Shoulder = new(.50f, 1.89f, -.09f), Elbow = Shoulder + Vector3.Normalize(new(.371f, -.639f, .045f)) * .74f, Fist = Elbow + Vector3.Normalize(new(.176f, -.743f, -.24f)) * .8f, Wrist = Vector3.Lerp(Elbow, Fist, .80f);
    public static readonly Vector3 Hip = new(.24f, 1.04f, .12f), Knee = Hip + Vector3.Normalize(new(.12f, -.83f, -.54f)) * .56f, Ankle = Knee + Vector3.Normalize(new(.02f, -.80f, .60f)) * .56f;

    public static Vector3 Side(Vector3 v, int side) => side == 0 ? v with { X = -v.X } : v;

    /// <summary>The way from the wrist to the fingers, across the palm to the thumb, and out of the palm, for the right hand as it was built.</summary>
    public static readonly Vector3 Along = Vector3.Normalize(Fist - Elbow), Across = Vector3.Normalize(Vector3.Cross(Vector3.Cross(Along, new(-.55f, 0, -.85f)), Along)), Palm = Vector3.Normalize(Vector3.Cross(Across, Along));
    /// <summary>A point of the right hand: across to the thumb, along the fingers and out of the palm, from the wrist.</summary>
    public static Vector3 OnHand(float across, float along, float out_) => Wrist + Across * across + Along * along + Palm * out_;
    /// <summary>The joints of the fingers from the index to the little one, then of the thumb, as points of the hand.</summary>
    public static readonly Vector3[][] Fingers =
    [
        [new(.066f, .165f, -.004f), new(.072f, .262f, .010f), new(.070f, .372f, .044f)], [new(.022f, .176f, -.008f), new(.024f, .284f, .006f), new(.022f, .402f, .044f)],
        [new(-.022f, .172f, -.006f), new(-.026f, .276f, .008f), new(-.028f, .390f, .044f)], [new(-.062f, .156f, .000f), new(-.072f, .240f, .012f), new(-.076f, .336f, .042f)],
        [new(.070f, .050f, .022f), new(.118f, .118f, .052f), new(.138f, .196f, .074f)]
    ];

    /// <summary>Where the locks of the mane hang from the chest: over the shoulders and down the back, and two in front.</summary>
    public static readonly (Vector3 At, Vector3 Way)[] Locks = [.. Enumerable.Range(0, ManeChains).Select(i =>
    {
        float a = (i - (ManeChains - 1) / 2f) / ((ManeChains - 1) / 2f) * 2.55f; var (s, c) = MathF.SinCos(a);
        // 0 is straight back, 2.55 is in front beside the throat.
        return (Top + new Vector3(s * .33f, .12f - .10f * MathF.Abs(a) / 2.55f, .02f + c * .20f), Vector3.Normalize(new Vector3(s * .55f, -1, c * .55f)));
    })];
    public const float LockPiece = .27f;

    /// <summary>A bone from one joint to the next, with a direction that its X follows.</summary>
    public static (Vector3 At, Quaternion Turn) Frame(Vector3 from, Vector3 to, Vector3 right)
    {
        var y = to - from; y = y.LengthSquared() < 1e-10f ? Vector3.UnitY : Vector3.Normalize(y); var x = right - y * Vector3.Dot(right, y);
        x = x.LengthSquared() < 1e-6f ? Vector3.Normalize(Vector3.Cross(y, MathF.Abs(y.Z) < .8f ? Vector3.UnitZ : Vector3.UnitX)) : Vector3.Normalize(x); var z = Vector3.Cross(x, y);
        return (from, Quaternion.CreateFromRotationMatrix(new(x.X, x.Y, x.Z, 0, y.X, y.Y, y.Z, 0, z.X, z.Y, z.Z, 0, 0, 0, 0, 1)));
    }

    /// <summary>Where each bone is as the ape was built.</summary>
    public static readonly (Vector3 At, Quaternion Turn)[] Bind = Build();
    public static readonly Bone[] Rest = [.. Bind.Select((b, i) => new Bone($"a{i}", -1, b.At, b.Turn, Vector3.One))];
    public static Matrix4x4 At(int i) => Matrix4x4.CreateFromQuaternion(Bind[i].Turn) * Matrix4x4.CreateTranslation(Bind[i].At);

    private static (Vector3, Quaternion)[] Build()
    {
        var x = Vector3.UnitX; var b = new (Vector3, Quaternion)[Count];
        b[Pelvis] = Frame(Hips, Back, x); b[Loin] = Frame(Back, Top, x); b[Chest] = Frame(Top, Top + Up, x); b[Neck] = Frame(Top, Head, x); b[Skull] = (Head, Quaternion.Identity); b[Jaw] = (Hinge, Quaternion.Identity);
        for (int s = 0; s < 2; s++)
        {
            Vector3 S(Vector3 v) => Side(v, s);
            b[Lid + s * 2] = b[Lid + s * 2 + 1] = b[Eye + s] = (Head + S(EyeAt), Quaternion.Identity); b[Ear + s] = (Head + S(EarAt), Quaternion.Identity);
            b[Collar + s] = Frame(S(new(.12f, 1.86f, -.10f)), S(Shoulder), Vector3.UnitZ); b[Arm + s] = Frame(S(Shoulder), S(Elbow), S(Across)); b[Fore + s] = Frame(S(Elbow), S(Wrist), S(Across)); b[Hand + s] = Frame(S(Wrist), S(Fist), S(Across));
            b[Thigh + s] = Frame(S(Hip), S(Knee), x); b[Shin + s] = Frame(S(Knee), S(Ankle), x); b[Foot + s] = (S(Ankle), Quaternion.Identity); b[Toes + s] = (S(new(Ankle.X + .015f, .045f, Ankle.Z - .20f)), Quaternion.Identity);
            for (int f = 0; f < 5; f++) for (int k = 0; k < 2; k++) { Vector3 J(int n) { var p = Fingers[f][n]; return S(OnHand(p.X, p.Y, p.Z)); } b[f == 4 ? Thumb + s * 2 + k : Finger + s * 8 + f * 2 + k] = Frame(J(k), J(k + 1), S(Across)); }
        }
        for (int i = 0; i < ManeChains; i++) for (int k = 0; k < 2; k++) b[Mane + i * 2 + k] = Frame(Locks[i].At + Locks[i].Way * LockPiece * k, Locks[i].At + Locks[i].Way * LockPiece * (k + 1), x);
        return b;
    }
}
