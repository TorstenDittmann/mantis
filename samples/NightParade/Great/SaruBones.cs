using System.Numerics;
using static MantisProject.Great.ApeBones;
using S = MantisProject.Great.SatoriBones;

namespace MantisProject.Great;

/// <summary>
/// The skeleton of Sarugami, the god nobody can name. It has the bones of Satori, arms twice as long as they should be, like those of the ape that reaches for the moon, hands as long as a man's arm, and behind those the chains on which its robes hang.
/// It is built at the size of a man and drawn <see cref="Size"/> times as large, which makes it four metres tall when it stands up straight.
/// </summary>
internal static class SaruBones
{
    /// <summary>How much larger it is than it was built, and how much larger its head and its hands are than those of Satori.</summary>
    public const float Size = 2.35f, Broad = 1.36f, Grip = 1.50f;
    public static readonly Vector3 Top = new(0, 1.345f, .010f), Head = new(0, 1.530f, -.165f);
    public static readonly Vector3 Shoulder = new(.205f, 1.322f, -.020f), Elbow = Shoulder + Vector3.Normalize(new(.36f, -.92f, .10f)) * .68f, Wrist = Elbow + Vector3.Normalize(new(.20f, -.95f, -.22f)) * .67f;

    // ---- What hangs. A chain has three pieces: two chains on each sleeve, first left then right, and eight round the hem.
    public const int Sleeve = S.Count, Pieces = 3, SleeveChains = 4, HemChains = 8, Hem = Sleeve + SleeveChains * Pieces, Count = Hem + HemChains * Pieces;
    /// <summary>The way in which a sleeve hangs from the forearm as it was built, on the right side: back and a little out.</summary>
    public static readonly Vector3 Hangs = Vector3.Normalize(Vector3.Cross(S.Along, Vector3.Cross(new(.25f, 0, 1), S.Along)));
    /// <summary>Where on the forearm the two chains hang, how long their pieces are, and how high the belt sits.</summary>
    public const float ByElbow = .06f, ByCuff = .60f, SleevePiece = .098f, HemPiece = .285f, Belt = .985f;
    /// <summary>The way of a hem chain, seen from above: 0 is in front, then on over the right side.</summary>
    public static float Round(int chain) => (chain + .5f) / HemChains * MathF.Tau;
    /// <summary>How far cloth lies from the middle in a direction, at the belt and at the hem.</summary>
    public static Vector3 Out(float round, float t) { var (sin, cos) = MathF.SinCos(round); return new(sin * float.Lerp(.158f, .335f, t), 0, -cos * float.Lerp(.128f, .300f, t)); }
    public static Vector3 OnHem(float round, float t) => new Vector3(0, Belt - t * HemPiece * Pieces, .058f) + Out(round, t);
    public static Vector3 OnSleeve(int side, float along, float down) => Side(Vector3.Lerp(Elbow, Wrist, along) + Hangs * (.045f + down), side);

    public static readonly Physique Body = new()
    {
        Hips = new(0, .900f, .050f), Back = new(0, 1.110f, .080f), Top = Top, Head = Head, Hinge = Head + new Vector3(0, -.030f, -.004f) * Broad, EyeAt = new Vector3(.0250f, .0120f, -.0640f) * Broad, EarAt = new Vector3(.0690f, -.002f, .012f) * Broad, Open = S.Open,
        Shoulder = Shoulder, Elbow = Elbow, Wrist = Wrist, Hip = S.Hip, Knee = S.Knee, Ankle = S.Ankle, Fingers = [.. S.Fingers.Select(f => f.Select(p => p * Grip).ToArray())], HeadSize = 1.20f, HandSize = 1.14f,
        More = [.. Enumerable.Range(0, SleeveChains * Pieces).Select(i => { int c = i / Pieces, k = i % Pieces; float along = c % 2 == 0 ? ByElbow : ByCuff; return (OnSleeve(c / 2, along, k * SleevePiece), OnSleeve(c / 2, along, (k + 1) * SleevePiece)); }), .. Enumerable.Range(0, HemChains * Pieces).Select(i => { float a = Round(i / Pieces); int k = i % Pieces; return (OnHem(a, k / 3f), OnHem(a, (k + 1) / 3f)); })]
    };
    public static Matrix4x4 At(int i) => Matrix4x4.CreateFromQuaternion(Body.Bind[i].Turn) * Matrix4x4.CreateTranslation(Body.Bind[i].At);
}
