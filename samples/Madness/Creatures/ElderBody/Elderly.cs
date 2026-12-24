using System.Numerics;
using Mantis.Rendering;
using static System.MathF;

namespace MantisProject;

/// <summary>
/// The measures and the bones of an Old One, as Lake wrote them down: a barrel six feet long with five ridges, arms on the ridges, wings in the
/// furrows, a starfish for a head and another one to stand on. In metres, standing at the origin. Side 0 looks north (-Z), and the others follow
/// clockwise when seen from above.
/// </summary>
internal static class Elderly
{
    public const int Sides = 5;
    // From the bottom of the barrel to its top, and the points above it.
    public const float Low = .46f, High = 2.16f, Neck = 2.33f, Crown = 2.375f, Belt = 1.36f;

    // ---- Bones. All hang from nothing.
    public const int SpineCount = 6, Spine = 0, Throat = Spine + SpineCount, Skull = Throat + 1;
    /// <summary>Two for each point of the head.</summary>
    public const int Point = Skull + 1;
    /// <summary>For each side three of the stalk, the globe, and two lids.</summary>
    public const int Eye = Point + 2 * Sides, EyeCount = 6;
    public const int Mouth = Eye + EyeCount * Sides, MouthCount = 3;
    public const int Hip = Mouth + MouthCount * Sides;
    public const int Leg = Hip + 1, LegCount = 7, Paddle = Leg + LegCount * Sides, PaddleCount = 2;
    public const int Root = Paddle + PaddleCount * Sides, RootCount = 2;
    /// <summary>For each side the stalk, five branches of two, and twenty-five tendrils of four.</summary>
    public const int Arm = Root + RootCount * Sides, StalkCount = 4, BranchCount = 2, TendrilCount = 4, ArmCount = StalkCount + 5 * BranchCount + 25 * TendrilCount;
    public const int Wing = Arm + ArmCount * Sides, Rods = 7, RodCount = 4, WingCount = Rods * RodCount;
    public const int Bones = Wing + WingCount * Sides;

    public const float SpinePiece = (High - Low) / (SpineCount - 1), EyePiece = .036f, EyeBall = .031f, MouthPiece = .052f, LegPiece = .165f, PaddlePiece = .115f, RootPiece = .13f, StalkPiece = .062f, BranchPiece = .10f, TendrilPiece = .088f;

    /// <summary>Radians clockwise from north.</summary>
    public static float Way(int side) => side * Tau / Sides;
    public static Vector3 Out(float way) => new(Sin(way), 0, -Cos(way));

    // ---- The barrel

    private static float Smooth(float a, float b, float x) => Grain.Smooth(a, b, x);
    /// <summary>Half as wide as the barrel is at a height, over the ridges.</summary>
    public static float Wide(float y) { float t = Math.Clamp((y - Low) / (High - Low), 0, 1), x = Abs(2 * t - 1); return .165f + .345f * Pow(1 - Pow(x, 2.25f), .82f) * (1 + .05f * (t - .5f)); }
    /// <summary>1 at the bottom of a furrow and 0 on a ridge.</summary>
    public static float Furrow(float way) { float a = Abs(way * Sides / Tau - Round(way * Sides / Tau)) * 2; return Pow(a, 5.5f); }
    /// <summary>How deep a furrow is, as a share of the width.</summary>
    private static float Deep(float y) { float t = (y - Low) / (High - Low); return .30f * Smooth(0, .16f, t) * Smooth(1.03f, .90f, t) + .06f; }
    /// <summary>The smooth barrel, without its wrinkles.</summary>
    public static float Round5(float way, float y)
    {
        float a = Abs(way * Sides / Tau - Round(way * Sides / Tau)) * 2, stave = .055f * (1 - a) * (1 - a) - .035f * a * a; return Wide(y) * (1 + stave - Deep(y) * Pow(a, 5.5f));
    }
    /// <summary>The path of a furrow, from the hinge of a wing down.</summary>
    public static Vector2 Groove(float y) => new(Round5(PI / Sides, y) + .035f, y);
    /// <summary>Where a wing hangs.</summary>
    public const float Hinge = 1.93f;

    // ---- Where the bones are in the bind pose. Chains go straight up from the origin, wings lie spread in the plane of X and Y.

    public static readonly float[] Spread = [1.18f, .80f, .42f, .04f, -.36f, -.78f, -1.22f];
    public static readonly float[] Rod = [1.62f, 1.98f, 2.12f, 2.04f, 1.84f, 1.56f, 1.36f];
    public static Vector3 SpineAt(int i) => new(0, Low + SpinePiece * i, 0);
    public static Vector3 PointAt(int side, int i) => new Vector3(0, Crown - .008f * i, 0) + Out(Way(side)) * (.115f + .095f * i);

    private static readonly Matrix4x4[] Bound = Make();
    public static Matrix4x4 Bind(int bone) => Bound[bone];
    private static Matrix4x4[] Make()
    {
        var all = new Matrix4x4[Bones]; Array.Fill(all, Matrix4x4.Identity); void Chain(int first, int count, float piece) { for (int i = 0; i < count; i++) all[first + i] = Matrix4x4.CreateTranslation(0, i * piece, 0); }
        for (int i = 0; i < SpineCount; i++) all[Spine + i] = Matrix4x4.CreateTranslation(SpineAt(i)); all[Throat] = Matrix4x4.CreateTranslation(0, High + .07f, 0); all[Skull] = Matrix4x4.CreateTranslation(0, Crown, 0); all[Hip] = Matrix4x4.CreateTranslation(0, Low - .03f, 0);
        for (int s = 0; s < Sides; s++)
        {
            for (int i = 0; i < 2; i++) all[Point + s * 2 + i] = Matrix4x4.CreateRotationY(-Way(s)) * Matrix4x4.CreateTranslation(PointAt(s, i));
            Chain(Eye + s * EyeCount, 3, EyePiece); Chain(Mouth + s * MouthCount, MouthCount, MouthPiece); Chain(Leg + s * LegCount, LegCount, LegPiece); Chain(Paddle + s * PaddleCount, PaddleCount, PaddlePiece); Chain(Root + s * RootCount, RootCount, RootPiece);
            int arm = Arm + s * ArmCount; Chain(arm, StalkCount, StalkPiece); for (int b = 0; b < 5; b++) Chain(arm + StalkCount + b * BranchCount, BranchCount, BranchPiece); for (int t = 0; t < 25; t++) Chain(arm + StalkCount + 5 * BranchCount + t * TendrilCount, TendrilCount, TendrilPiece);
            for (int r = 0; r < Rods; r++) for (int k = 0; k < RodCount; k++) all[Wing + s * WingCount + r * RodCount + k] = RodBind(r, k);
        }
        return all;
    }
    /// <summary>A rod's Y runs along it, its Z stands on the sail.</summary>
    private static Matrix4x4 RodBind(int rod, int k) { var (s, c) = SinCos(Spread[rod]); var y = new Vector3(c, s, 0); var z = Vector3.UnitZ; var x = Vector3.Cross(y, z); var at = y * (Rod[rod] / RodCount * k); return new(x.X, x.Y, x.Z, 0, y.X, y.Y, y.Z, 0, z.X, z.Y, z.Z, 0, at.X, at.Y, at.Z, 1); }
}
