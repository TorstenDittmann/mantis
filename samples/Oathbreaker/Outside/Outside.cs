using Mantis.Rendering;
using static MantisProject.Layout;

namespace MantisProject;

/// <summary>The pass, the bridge, the gatehouse, the ward, the walls and the bell tower. So far only plain solids.</summary>
internal sealed class Outside : Place
{
    public override void Lay(Level level)
    {
        // The pass.
        level.Box(-60, -RoadHalf, -30, 12, 50, 175); level.Box(-60, 20, -30, 2, RoadStart, 180);
        level.Box(-RoadHalf, RoadHalf + 1, -30, RoadLow, RoadFoot, RoadStart);
        level.Slope(-RoadHalf, RoadHalf + 1, RoadTop, RoadFoot, RoadHigh, RoadLow);
        for (int i = 0; i < 38; i++) { float z = RoadTop + 2 * i; level.Box(-RoadHalf, RoadHalf + 1, -40, RoadHigh + (RoadLow - RoadHigh) * (2 * i + 2) / (RoadFoot - RoadTop) - .02f, z, z + 2); }
        // The bridge, its gap and the beam.
        level.Box(-BridgeHalf, BridgeHalf, BridgeHeight - 1, BridgeHeight, GapSouth, BridgeSouth);
        level.Box(-BridgeHalf, BridgeHalf, BridgeHeight - 1, BridgeHeight, BridgeNorth, GapNorth);
        level.Box(-1.2f - BeamHalf, -1.2f + BeamHalf, BridgeHeight - .5f, BridgeHeight, GapNorth, GapSouth);
        level.Box(-BridgeHalf - 4, BridgeHalf + 4, BridgeHeight - 6, BridgeHeight, GateSouth, BridgeNorth);
        level.Slope(-BridgeHalf - 4, BridgeHalf + 4, GateSouth, BridgeNorth, 0, BridgeHeight);
        // The gatehouse: two flanks and a block over the passage.
        level.Box(-13.5f, -GateHalf, -8, GateTop, GateNorth, GateSouth); level.Box(GateHalf, 13.5f, -8, GateTop, GateNorth, GateSouth);
        level.Box(-GateHalf, GateHalf, GateTall, GateTop, GateNorth, GateSouth); level.Box(-GateHalf, GateHalf, -1, 0, GateNorth, GateSouth);
        // The ward, with a hole for the stairs to the crypt.
        level.Box(-WardHalf, StairWest, -1, 0, WardNorth, WardSouth); level.Box(StairEast, WardHalf, -1, 0, WardNorth, WardSouth); level.Box(StairWest, StairEast, -1, 0, StairSouth, WardSouth);
        level.Box(-WardHalf, -GateHalf, 0, Walk, WardSouth, WardSouth + WallThick); level.Box(GateHalf, WardHalf, 0, Walk, WardSouth, WardSouth + WallThick);
        level.Box(-WardHalf - WallThick, -WardHalf, -8, Walk, TowerSouth, WardSouth + WallThick); level.Box(WardHalf, WardHalf + WallThick, -8, Walk, WardNorth, WardSouth + WallThick);
        level.Box(-WardHalf - WallThick, -WardHalf - WallThick + .5f, Walk, Parapet, TowerSouth, WardSouth + WallThick);
        level.Box(-WardHalf, -ChapelHalf - 1, 0, 12, WardNorth - 2, WardNorth); level.Box(ChapelHalf + 1, WardHalf, 0, 12, WardNorth - 2, WardNorth);
        for (int i = 0; i < Ledges.Length - 1; i++) level.Box(-WardHalf, -WardHalf + .8f, Ledges[i] - .3f, Ledges[i], ClimbNorth, ClimbSouth);
        level.Box(Well.X - 1, Well.X + 1, 0, .9f, Well.Z - 1, Well.Z + 1);
        // The bell tower's foot and floor, and the roof bridge.
        level.Box(TowerWest, TowerEast, -8, Walk, TowerNorth, TowerSouth);
        level.Box(TowerEast, -ChapelHalf - 1, Walk - .6f, Walk, RoofBridgeZ - RoofBridgeHalf, RoofBridgeZ + RoofBridgeHalf);
    }

    public override void Draw(Scene scene, World world, in Sight sight) { }
}
