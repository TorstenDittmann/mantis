using System.Numerics;
using static MantisProject.Great.ApeBones;
using S = MantisProject.Great.SatoriBones;

namespace MantisProject.Great;

/// <summary>
/// The skeleton of the abbot of the long wind: a narrow old man with a neck that comes forward, long arms, the shanks of a bird, and behind those the chains on which his habit hangs.
/// It is built at the size of a man and drawn <see cref="Size"/> times as large. The wings are a skeleton of their own, see <see cref="Wings"/>, and sit at <see cref="Yoke"/>.
/// </summary>
internal static class TenguBones
{
    public const float Size = 1.62f, Broad = 1.42f, Grip = 1.34f;
    public static readonly Vector3 Top = new(0, 1.300f, .030f), Head = new(0, 1.500f, -.150f);
    public static readonly Vector3 Shoulder = new(.172f, 1.288f, .000f), Elbow = Shoulder + Vector3.Normalize(new(.36f, -.92f, .10f)) * .355f, Wrist = Elbow + Vector3.Normalize(new(.20f, -.95f, -.22f)) * .345f;
    public static readonly Vector3 Hip = new(.080f, .885f, .050f), Knee = new(.100f, .500f, -.045f), Ankle = new(.105f, .078f, .050f);
    /// <summary>The middle between the wings, between the shoulder blades.</summary>
    public static readonly Vector3 Yoke = new(0, 1.290f, .125f);

    // ---- What hangs, as on Sarugami: two chains on each sleeve, first left then right, and eight round the hem, with three pieces each.
    public const int Sleeve = S.Count, Pieces = 3, SleeveChains = 4, HemChains = 8, Hem = Sleeve + SleeveChains * Pieces, Count = Hem + HemChains * Pieces;
    public static readonly Vector3 Hangs = Vector3.Normalize(Vector3.Cross(Vector3.Normalize(Wrist - Elbow), Vector3.Cross(new(.25f, 0, 1), Vector3.Normalize(Wrist - Elbow))));
    public const float ByElbow = .10f, ByCuff = .84f, SleevePiece = .088f, HemPiece = .262f, Belt = .960f;
    public static float Round(int chain) => (chain + .5f) / HemChains * MathF.Tau;
    public static Vector3 Out(float round, float t) { var (sin, cos) = MathF.SinCos(round); return new(sin * float.Lerp(.130f, .330f, t), 0, -cos * float.Lerp(.108f, .290f, t)); }
    public static Vector3 OnHem(float round, float t) => new Vector3(0, Belt - t * HemPiece * Pieces, .058f) + Out(round, t);
    public static Vector3 OnSleeve(int side, float along, float down) => Side(Vector3.Lerp(Elbow, Wrist, along) + Hangs * (.035f + down), side);

    public static readonly Physique Body = new()
    {
        Hips = new(0, .885f, .050f), Back = new(0, 1.095f, .085f), Top = Top, Head = Head, Hinge = Head + new Vector3(0, -.030f, -.012f) * Broad, EyeAt = new Vector3(.0345f, .0130f, -.0500f) * Broad, EarAt = new Vector3(.0690f, -.002f, .012f) * Broad, Open = .22f,
        Shoulder = Shoulder, Elbow = Elbow, Wrist = Wrist, Hip = Hip, Knee = Knee, Ankle = Ankle, Fingers = [.. S.Fingers.Select(f => f.Select(p => p * Grip).ToArray())],
        More = [.. Enumerable.Range(0, SleeveChains * Pieces).Select(i => { int c = i / Pieces, k = i % Pieces; float along = c % 2 == 0 ? ByElbow : ByCuff; return (OnSleeve(c / 2, along, k * SleevePiece), OnSleeve(c / 2, along, (k + 1) * SleevePiece)); }), .. Enumerable.Range(0, HemChains * Pieces).Select(i => { float a = Round(i / Pieces); int k = i % Pieces; return (OnHem(a, k / 3f), OnHem(a, (k + 1) / 3f)); })]
    };
    public static Matrix4x4 At(int i) => Matrix4x4.CreateFromQuaternion(Body.Bind[i].Turn) * Matrix4x4.CreateTranslation(Body.Bind[i].At);
}
