using System.Numerics;
using static MantisProject.Layout;

namespace MantisProject;

/// <summary>
/// The rooms of the castle and the openings between them, as sound knows them. The Sound piece lets the player hear by them, and the Foes piece
/// lets the vampires hear by them, so both hear the same house. Null stands for the open air.
/// </summary>
internal static class Chambers
{
    public static readonly (string Name, Vector3 Min, Vector3 Max)[] Rooms =
    [
        ("gate", new(-GateHalf - 1, -5, GateNorth), new(GateHalf + 1, GateTall + 1, GateSouth)),
        // The yard reaches up over the walkway, so that a duel below is heard from the wall.
        ("ward", new(-WardHalf - 4, -1.1f, WardNorth), new(WardHalf + 4, 16, WardSouth)),
        ("tower", new(TowerWest, 0, TowerNorth), new(TowerEast, TowerTop, TowerSouth)),
        ("stair", new(StairWest - 1, CryptFloor - 1, StairNorth), new(StairEast + 1, -1.1f, StairSouth)),
        ("crypt", new(CryptWest, CryptFloor - 1, CryptNorth), new(CryptEast, CryptCeiling + .1f, StairNorth)),
        ("vault", new(VaultWest, CryptFloor - 1, CryptNorth), new(CryptWest, CryptCeiling + .1f, VaultSouth)),
        ("chapel", new(-ChapelHalf, CryptCeiling + .1f, ChapelNorth), new(ChapelHalf, ChapelTall, ChapelSouth)),
        ("ante", new(-AnteHalf, -.6f, AnteNorth), new(AnteHalf, 12, ChapelNorth)),
        ("hall", new(-HallHalf, 0, HallNorth), new(HallHalf, HallTall + 4, HallSouth)),
    ];

    /// <summary>Doors, stairs and holes: how far each stands open, and the fact of the story that opens one that is shut.</summary>
    public static readonly (string Name, Vector3 At, string Room, string? Other, float Open, string? Fact)[] Ways =
    [
        ("gate-south", new(0, 1, GateSouth), "gate", null, 1, null), ("gate-north", new(0, 1, GateNorth), "gate", "ward", 1, null),
        ("sky", new(0, 14, 10), "ward", null, .7f, null), ("tower-door", new(-23.5f, Walk + 1.5f, TowerSouth), "tower", "ward", 1, null), ("belfry", new(-25, 20, -16), "tower", null, .9f, null),
        ("stair-top", new(15.5f, 0, StairSouth), "stair", "ward", 1, null), ("stair-foot", new(15.5f, CryptFloor + 1.5f, StairNorth), "crypt", "stair", 1, null), ("vault", new(CryptWest, CryptFloor + 1.5f, -28), "vault", "crypt", 1, null),
        ("crypt-exit", CryptExit, "crypt", "chapel", 1, null), ("gallery", new(-ChapelHalf, Gallery + 1.5f, RoofBridgeZ), "chapel", "tower", .8f, null),
        ("chapel-door", new(0, 2, ChapelSouth), "chapel", "ward", 0, "chapel-open"), ("ante-door", new(0, 2, ChapelNorth), "ante", "chapel", 0, "hall-open"),
        ("hall-door", new(0, HallFloor + 2, HallSouth), "hall", "ante", 1, null), ("roof", new(0, HallTall, -80), "hall", null, 0, "roof-open"),
    ];
}
