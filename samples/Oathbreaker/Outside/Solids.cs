using static MantisProject.Layout;

namespace MantisProject;

internal sealed partial class Outside
{
    // The solids that keep the sky away from corners.
    private readonly List<Mantis.Core.PhysicsBox> _walls = [];

    private void LaySolids(Level level)
    {
        PassThings.Walls(level);
        Crossing.Solids(level); _gate.Solids(level);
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
        if (_walls.Count == 0) _walls.AddRange([.. level.Solids, Mantis.Core.PhysicsBox.FromBounds(new(-10, 0, -40), new(10, 19, -12)), Mantis.Core.PhysicsBox.FromBounds(new(-16, 0, -100), new(16, 24, -48))]);
        PassThings.Solids(level);
    }
}
