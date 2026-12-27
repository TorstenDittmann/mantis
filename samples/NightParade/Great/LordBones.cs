using System.Numerics;
using static MantisProject.Great.ApeBones;
using S = MantisProject.Great.SatoriBones;
using T = MantisProject.Great.TenguBones;

namespace MantisProject.Great;

/// <summary>
/// The skeleton of the lord of the castle in the ice: a broad man in armour, built as tall as you and drawn <see cref="Size"/> times as large, because the winter has grown on him for as long as he has sat there.
/// The bones are those of the abbot in the same order, so his armour can hang on the same chains: the eight round the belt carry the eight plates of the skirt.
/// </summary>
internal static class LordBones
{
    public const float Size = 1.60f, Grip = 1.18f, Belt = .975f, HemPiece = .128f;
    public static readonly Vector3 Top = new(0, 1.345f, .020f), Head = new(0, 1.555f, -.030f), Middle = new(0, 0, .040f);
    public static readonly Vector3 Shoulder = new(.215f, 1.330f, .015f), Elbow = Shoulder + Vector3.Normalize(new(.36f, -.92f, .06f)) * .325f, Wrist = Elbow + Vector3.Normalize(new(.16f, -.95f, -.26f)) * .300f;
    /// <summary>His head is built like that of a man and then made larger from the neck up, so that the helmet is the first thing one sees of him.</summary>
    public const float Helmet = 1.20f; public static readonly Vector3 EyeOnMan = new(.0400f, .0040f, -.0860f);
    public static Vector3 Larger(Vector3 p) { var neck = Head + new Vector3(0, -.115f, .020f); return neck + (p - neck) * Helmet; }
    public static readonly Vector3 Hip = new(.105f, .905f, .045f), Knee = new(.130f, .500f, .000f), Ankle = new(.135f, .090f, .060f);
    public static Vector3 Out(float round, float t) { var (sin, cos) = MathF.SinCos(round); return new(sin * float.Lerp(.178f, .345f, t), 0, -cos * float.Lerp(.142f, .300f, t)); }
    public static Vector3 OnHem(float round, float t) => new Vector3(0, Belt - t * HemPiece * T.Pieces, Middle.Z) + Out(round, t);

    public static readonly Physique Body = new()
    {
        Hips = new(0, .905f, .045f), Back = new(0, 1.110f, .055f), Top = Top, Head = Head, Hinge = Head + new Vector3(0, -.030f, -.004f), EyeAt = Larger(Head + EyeOnMan) - Head, EarAt = new(.0720f, -.004f, .010f), Open = .20f,
        Shoulder = Shoulder, Elbow = Elbow, Wrist = Wrist, Hip = Hip, Knee = Knee, Ankle = Ankle, Fingers = [.. S.Fingers.Select(f => f.Select(p => p * Grip).ToArray())],
        // He has no loose sleeves. Their chains stay with the forearm and carry nothing.
        More = [.. Enumerable.Range(0, T.SleeveChains * T.Pieces).Select(i => { int c = i / T.Pieces, k = i % T.Pieces; Vector3 On(int n) => Side(Vector3.Lerp(Elbow, Wrist, c % 2 == 0 ? .1f : .84f) + T.Hangs * (.035f + n * T.SleevePiece), c / 2); return (On(k), On(k + 1)); }), .. Enumerable.Range(0, T.HemChains * T.Pieces).Select(i => { float a = T.Round(i / T.Pieces); int k = i % T.Pieces; return (OnHem(a, k / 3f), OnHem(a, (k + 1) / 3f)); })]
    };
    public static Matrix4x4 At(int i) => Matrix4x4.CreateFromQuaternion(Body.Bind[i].Turn) * Matrix4x4.CreateTranslation(Body.Bind[i].At);

    // ---- The sword. It lies across the palm and looks out beside the thumb.
    public const float Blade = 1.36f, Hilt = .46f, Bow = .085f;
    /// <summary>A point of the sword in the right hand as it was built: <paramref name="along"/> from the guard to the point, 0 to 1, and below 0 on the hilt.</summary>
    public static Vector3 OnBlade(float along) { float l = along > 0 ? along * Blade : along * Hilt; return Body.OnHand(new Vector3(.075f + l, .085f, .030f)) - Body.Along * (along > 0 ? Bow * along * along : 0); }
}
