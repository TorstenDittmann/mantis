using System.Numerics;
using static System.MathF;

namespace MantisProject;

/// <summary>Measures of the crypt that the quarry and the game share. Heights count from the crypt's floor.</summary>
internal static class CryptPlan
{
    /// <summary>The top of the low pillars, where the vault begins, and how far it rises to its crown.</summary>
    public const float Spring = 1.9f, Rise = 2.7f;
    /// <summary>Half a bay across, and half of the two kinds of bay along the crypt. Bays of other widths stretch these a little.</summary>
    public const float HalfX = 3, Short = 3, Long = 4;
    /// <summary>How far the vault starts from a pillar's middle, and the flat arches under it: half their width, and how far they hang below the shell.</summary>
    public const float Corner = .36f, BandHalf = .30f, BandDeep = .16f;
    /// <summary>Walls are built from pieces two metres wide. Steps are a third of a metre deep and half as tall.</summary>
    public const float Module = 2, Storey = 2.4f, Tread = 1 / 3f, Riser = 1 / 6f;

    /// <summary>How high the shell stands over a point of the bay, counted from the floor. Two barrels cross, and the higher one counts.</summary>
    public static float Ceiling(float x, float z, float halfX, float halfZ) => Spring + Rise * Max(Arc(x / (halfX - Corner)), Arc(z / (halfZ - Corner)));
    private static float Arc(float u) => Sqrt(Max(0, 1 - u * u));

    /// <summary>The burial niches in a wall piece: their sills, and half the width, height and depth of each.</summary>
    public static readonly float[] Shelves = [.34f, 1.10f, 1.86f];
    public const float ShelfHalf = .83f, ShelfTall = .52f, ShelfDeep = .60f;
    /// <summary>The walls beside the free steps: half their length, and their height at the foot.</summary>
    public const float CheekHalf = 2, CheekLow = .55f;
    /// <summary>The doorway from the stairs.</summary>
    public const float DoorHalf = 1.3f, DoorSpring = 1.75f;
}
