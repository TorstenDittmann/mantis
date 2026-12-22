using System.Numerics;

namespace MantisProject;

/// <summary>The measures of the chapel that its stones, its solids and its glass share. Heights count from its floor.</summary>
internal static class ChapelPlan
{
    /// <summary>The arcades under the galleries: columns every so many metres, this far from the middle, and the arch between them.</summary>
    public const float Bay = 3.5f, ArcadeX = 7, Thick = .24f, Spring = 4.9f, ArchHalf = 1.51f, ArchBend = 1.95f;
    /// <summary>The windows above the galleries, one in every second bay.</summary>
    public const float WindowHalf = .8f, WindowSill = 9.6f, WindowSpring = 12.2f, WindowBend = 1.9f;
    public static readonly float[] Windows = [-15.5f, -22.5f, -29.5f, -36.5f];
    /// <summary>The south door and the shattered window above it, the door to the hall's stairs, and the way in from the roof bridge.</summary>
    public const float DoorHalf = 1.5f, DoorSpring = 2.7f, DoorBend = 2.513f, GreatHalf = 1.9f, GreatSill = 6.2f, GreatSpring = 10, GreatBend = 3.056f, NorthHalf = 1.5f, NorthSpring = 2.4f, NorthBend = 1.603f, BridgeHalf = 1.1f, BridgeSpring = 9.9f, BridgeBend = 1.318f;
    /// <summary>The walls end here and the roof begins.</summary>
    public const float Eaves = 15.5f, Ridge = 26.4f;
    /// <summary>The eastern gallery has burnt through and fallen north of this line, where the crypt's stairs come up.</summary>
    public const float FallenSouth = -27.3f;
    /// <summary>A piece of the roof has come down across the western gallery's broken rail. One can walk down on it.</summary>
    public const float SlideWest = -6.75f, SlideEast = -5.25f, SlideTop = -17.6f, SlideFoot = -29.4f;
    /// <summary>The organ stands on a loft above the northern door.</summary>
    public const float Loft = 5.25f, LoftHalf = 3.3f, LoftDeep = 2.2f;

    /// <summary>The wall paintings on the stairs, from the chapel's side to the hall's, counted from the wall's middle. They begin this far above the rail's foot.</summary>
    public const float PaintFrom = -2.80f, PaintTo = 1.70f, PaintTall = 4.4f, PaintFoot = 1.12f;
    /// <summary>How far the stairs have climbed at a place along their wall, counted from its middle toward the hall.</summary>
    public static float Climb(float x) => Math.Clamp((x + 2.5f) / 3, 0, 2);

    /// <summary>Height of a pointed arch above its spring, this far from its middle.</summary>
    public static float Rise(float x, float half, float bend) { float inward = MathF.Abs(x) + bend - half; return MathF.Sqrt(MathF.Max(0, bend * bend - inward * inward)); }
}
