using System.Numerics;

namespace MantisProject;

/// <summary>
/// The measures of the castle in metres, shared by everyone who builds, lights or fights in it. Y is up. The player walks
/// north, toward -Z, and east is +X. The courtyard lies at height zero.
/// </summary>
internal static class Layout
{
    // The pass: a road up the gorge, cliff on the left and a drop on the right.
    public const float RoadStart = 168, RoadTurn = 165.7f, RoadLow = -16, RoadHigh = -4, RoadFoot = 160, RoadTop = 84, RoadHalf = 3.6f;
    // The bridge over the gorge. The middle has fallen and one beam still lies across.
    public const float BridgeSouth = 84, BridgeNorth = 50, BridgeHeight = -4, BridgeHalf = 2.6f, GapSouth = 69, GapNorth = 65.5f, BeamHalf = .55f, GorgeFloor = -120;
    // The gatehouse and its passage. The portcullis falls behind the player.
    public const float GateSouth = 42, GateNorth = 32, GateHalf = 2.2f, GateTall = 5.2f, Portcullis = 40, GateTop = 15, GateTowerX = 9, GateTowerTop = 19, GateTowerRadius = 4.5f;
    // The ward: the courtyard of the first duel. Curtain walls carry a walkway.
    public const float WardNorth = -12, WardSouth = 32, WardHalf = 22, WallThick = 3, Walk = 8, Parapet = 9.2f;
    public static readonly Vector3 Well = new(-12, 0, -4);
    // Way up: ledges on the inner face of the west wall, between these two Z, lead to the walkway.
    public const float ClimbNorth = 2, ClimbSouth = 10; public static readonly float[] Ledges = [2.9f, 5.6f, 8];
    // The bell tower at the north end of the walkway, and the roof bridge from it to the chapel's gallery.
    public const float TowerWest = -29, TowerEast = -21, TowerNorth = -20, TowerSouth = -12, BellFloor = 15, TowerTop = 26, RoofBridgeZ = -16, RoofBridgeHalf = 1.1f;
    // Way down: stairs from the ward into the crypt, which runs north and comes up in the chapel.
    public const float StairWest = 14, StairEast = 17, StairSouth = 4, StairNorth = -8, CryptFloor = -6, CryptCeiling = -1.2f,
        CryptWest = 2, CryptEast = 20, CryptNorth = -36, VaultWest = -9, VaultSouth = -20;
    public static readonly Vector3 CryptExit = new(7, 0, -36);
    // The chapel. Its south door is barred from the inside, so the player comes in from above or from below.
    public const float ChapelHalf = 9, ChapelSouth = -12, ChapelNorth = -40, ChapelTall = 15, Gallery = 8, GalleryDeep = 2;
    // The stairs up to the great hall.
    public const float AnteHalf = 5, AnteNorth = -48;
    // The great hall: ten pillars in two rows, the throne under a rose window. Dawn comes through that window.
    public const float HallHalf = 15, HallSouth = -48, HallNorth = -100, HallFloor = 2, HallTall = 20, PillarX = 8, PillarHalf = .75f, DaisSouth = -92, DaisHeight = 3.2f;
    public static readonly float[] PillarZ = [-56, -64, -72, -80, -88];
    public static readonly Vector3 Throne = new(0, DaisHeight, -97), RoseWindow = new(0, 14, HallNorth); public const float RoseRadius = 4.5f;
    // The castle above it all, which nobody can enter: a figure seated on a throne of rock, seen from the pass.
    public const float KeepTop = 95;

    /// <summary>Braziers to rest at: the foot of each on the floor. The knight kneels a metre and a half in front, toward Yaw.</summary>
    public static readonly (string Name, Vector3 At, float Yaw)[] Braziers =
    [
        ("gate", new(1.45f, 0, 33.6f), 0), ("tower", new(-27.4f, Walk, -13.6f), -MathF.PI / 2),
        ("crypt", new(-7.6f, CryptFloor, -21.6f), -MathF.PI / 2), ("chapel", new(-4.2f, 0, -38.2f), MathF.PI),
    ];

    /// <summary>Where the light comes from. The moon hangs low behind the castle, and the sun rises beside it at the end.</summary>
    public static readonly Vector3 ToMoon = Vector3.Normalize(new(.2995f, .2840f, -.9109f)), ToDawn = Vector3.Normalize(new(.16f, .24f, -.96f));

    /// <summary>Places to start from while building. Set OATH_STAGE to one of these names.</summary>
    public static readonly (string Name, Vector3 Feet, float Yaw)[] Stages =
    [
        ("pass", new(0, RoadLow, 165), MathF.PI), ("bridge", new(0, BridgeHeight, 82), MathF.PI), ("ward", new(0, 0, 27), MathF.PI), ("walls", new(-23.5f, Walk, 12), MathF.PI),
        ("tower", new(-23.5f, Walk, -10), MathF.PI), ("crypt", new(15.5f, CryptFloor, -10), MathF.PI), ("chapel", new(0, 0, -15), MathF.PI), ("hall", new(0, HallFloor, -50), MathF.PI),
    ];
}
