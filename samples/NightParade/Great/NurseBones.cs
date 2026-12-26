using System.Numerics;
using static MantisProject.Great.ApeBones;
using S = MantisProject.Great.SatoriBones;
using T = MantisProject.Great.TenguBones;

namespace MantisProject.Great;

/// <summary>
/// The skeleton of her who lies in the wall: a tall, thin old woman, built at the size of a person and drawn <see cref="Size"/> times as large.
/// Two chains hang from each sleeve and eight round the hem, as on the abbot, so her white cloth follows her by its own weight. Her head is made by the makers of the people, see <see cref="NurseLook"/>.
/// </summary>
internal static class NurseBones
{
    public const float Size = 1.48f, Grip = 1.62f, HeadSize = 1.20f, Belt = .985f, SleevePiece = .125f, HemPiece = .305f;
    public static readonly Vector3 Top = new(0, 1.300f, .030f), Head = new(0, 1.470f, -.030f);
    public static readonly Vector3 Shoulder = new(.150f, 1.282f, .012f), Elbow = Shoulder + Vector3.Normalize(new(.30f, -.94f, .08f)) * .345f, Wrist = Elbow + Vector3.Normalize(new(.16f, -.95f, -.24f)) * .335f;
    public static readonly Vector3 Hip = new(.080f, .885f, .045f), Knee = new(.095f, .490f, -.010f), Ankle = new(.100f, .085f, .045f);
    public static readonly Vector3 Hangs = Vector3.Normalize(Vector3.Cross(Vector3.Normalize(Wrist - Elbow), Vector3.Cross(new(.25f, 0, 1), Vector3.Normalize(Wrist - Elbow))));
    /// <summary>Where on the forearm the two chains of a sleeve hang. The sleeve ends in the middle of it, so one sees where they have eaten.</summary>
    public const float ByElbow = .02f, ByCuff = .50f;
    public static Vector3 Out(float round, float t) { var (sin, cos) = MathF.SinCos(round); return new(sin * float.Lerp(.128f, .215f, t), 0, -cos * float.Lerp(.104f, .200f, t)); }
    public static Vector3 OnHem(float round, float t) => new Vector3(0, Belt - t * HemPiece * T.Pieces, .045f) + Out(round, t);
    public static Vector3 OnSleeve(int side, float along, float down) => Side(Vector3.Lerp(Elbow, Wrist, along) + Hangs * (.030f + down), side);

    public static readonly Physique Body = new()
    {
        Hips = new(0, .885f, .045f), Back = new(0, 1.095f, .062f), Top = Top, Head = Head, Hinge = Head + new Vector3(0, -.030f, -.004f), EyeAt = new(.0315f, .010f, -.075f), EarAt = new(.0700f, -.004f, .010f), Open = .20f,
        Shoulder = Shoulder, Elbow = Elbow, Wrist = Wrist, Hip = Hip, Knee = Knee, Ankle = Ankle, Fingers = [.. S.Fingers.Select(f => f.Select(p => p * Grip).ToArray())],
        More = [.. Enumerable.Range(0, T.SleeveChains * T.Pieces).Select(i => { int c = i / T.Pieces, k = i % T.Pieces; float along = c % 2 == 0 ? ByElbow : ByCuff; return (OnSleeve(c / 2, along, k * SleevePiece), OnSleeve(c / 2, along, (k + 1) * SleevePiece)); }), .. Enumerable.Range(0, T.HemChains * T.Pieces).Select(i => { float a = T.Round(i / T.Pieces); int k = i % T.Pieces; return (OnHem(a, k / 3f), OnHem(a, (k + 1) / 3f)); })]
    };
    public static Matrix4x4 At(int i) => Matrix4x4.CreateFromQuaternion(Body.Bind[i].Turn) * Matrix4x4.CreateTranslation(Body.Bind[i].At);

    /// <summary>Where people have eaten: on which bone, where, and how wide. The wood has closed over each of them with a smooth, pale ring. Forearms, calves and one on the neck.</summary>
    public static readonly (int Bone, Vector3 At, Vector3 Way, float Wide)[] Eaten = Bites();
    private static (int, Vector3, Vector3, float)[] Bites()
    {
        var all = new List<(int, Vector3, Vector3, float)>(); float D(int i, int k) { uint h = (uint)(i * 374761393 + k * 668265263 + 77); h = (h ^ h >> 13) * 1274126177; return ((h ^ h >> 16) & 0xffff) / 65536f; }
        for (int s = 0; s < 2; s++)
        {
            for (int i = 0; i < 7; i++) { float t = .44f + .50f * (i + .5f * D(i + s * 9, 1)) / 7, a = i * 2.4f + s; var along = Vector3.Normalize(Wrist - Elbow); var x = Vector3.Normalize(Vector3.Cross(along, Vector3.UnitZ)); var way = x * MathF.Cos(a) + Vector3.Cross(along, x) * MathF.Sin(a); all.Add((S.Fore + s, Side(Vector3.Lerp(Elbow, Wrist, t), s), Side(way, s), .013f + .010f * D(i + s * 9, 2))); }
            for (int i = 0; i < 4; i++) { float t = .25f + .55f * i / 4, a = i * 2.1f + 1 + s; all.Add((S.Shin + s, Side(Vector3.Lerp(Knee, Ankle, t), s), new(MathF.Cos(a), 0, MathF.Sin(a)), .016f + .010f * D(i + s * 5, 3))); }
        }
        all.Add((S.Neck, Vector3.Lerp(Top, Head, .32f), Vector3.Normalize(new(-.8f, 0, -.6f)), .015f)); return [.. all];
    }
}
