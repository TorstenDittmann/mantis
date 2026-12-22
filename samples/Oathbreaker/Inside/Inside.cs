using System.Numerics;
using Mantis.Rendering;
using static MantisProject.Layout;

namespace MantisProject;

/// <summary>The crypt, the chapel, the stairs and the great hall. So far only plain solids.</summary>
internal sealed class Inside : Place
{
    public override void Lay(Level level)
    {
        // Stairs down from the ward, then the crypt.
        level.Slope(StairWest, StairEast, StairNorth, StairSouth, CryptFloor, 0);
        level.Box(StairWest - .5f, StairWest, CryptFloor, 0, StairNorth, StairSouth); level.Box(StairEast, StairEast + .5f, CryptFloor, 0, StairNorth, StairSouth);
        level.Box(VaultWest - 1, CryptEast + 1, CryptFloor - 1, CryptFloor, CryptNorth - 6, StairSouth);
        level.Box(CryptEast, CryptEast + 1, CryptFloor, CryptCeiling, CryptNorth, StairNorth); level.Box(VaultWest, CryptEast, CryptFloor, CryptCeiling, CryptNorth - 1, CryptNorth);
        level.Box(CryptWest, StairWest, CryptFloor, CryptCeiling, StairNorth, StairNorth + 1); level.Box(StairEast, CryptEast, CryptFloor, CryptCeiling, StairNorth, StairNorth + 1);
        level.Box(CryptWest - 1, CryptWest, CryptFloor, CryptCeiling, VaultSouth, StairNorth); level.Box(VaultWest, CryptWest, CryptFloor, CryptCeiling, VaultSouth, VaultSouth + 1);
        level.Box(VaultWest - 1, VaultWest, CryptFloor, CryptCeiling, CryptNorth, VaultSouth);
        // Up into the chapel along its east wall.
        level.Slope(CryptExit.X - 1, CryptExit.X + 1, CryptNorth, CryptNorth + 12, 0, CryptFloor);
        // The chapel: floor with a hole for those stairs, walls, galleries.
        level.Box(-ChapelHalf, CryptExit.X - 1, CryptCeiling, 0, ChapelNorth, ChapelSouth); level.Box(CryptExit.X + 1, ChapelHalf, CryptCeiling, 0, ChapelNorth, ChapelSouth);
        level.Box(CryptExit.X - 1, CryptExit.X + 1, CryptCeiling, 0, CryptNorth + 12, ChapelSouth); level.Box(CryptExit.X - 1, CryptExit.X + 1, CryptCeiling, 0, ChapelNorth, CryptNorth);
        level.Box(-ChapelHalf - 1, -ChapelHalf, 0, Gallery, ChapelNorth, ChapelSouth); level.Box(-ChapelHalf - 1, -ChapelHalf, Gallery + 3, ChapelTall, ChapelNorth, ChapelSouth);
        level.Box(-ChapelHalf - 1, -ChapelHalf, Gallery, Gallery + 3, ChapelNorth, RoofBridgeZ - RoofBridgeHalf); level.Box(-ChapelHalf - 1, -ChapelHalf, Gallery, Gallery + 3, RoofBridgeZ + RoofBridgeHalf, ChapelSouth);
        level.Box(ChapelHalf, ChapelHalf + 1, 0, ChapelTall, ChapelNorth, ChapelSouth);
        level.Box(-ChapelHalf, -1.5f, 0, ChapelTall, ChapelSouth, ChapelSouth + 1); level.Box(1.5f, ChapelHalf, 0, ChapelTall, ChapelSouth, ChapelSouth + 1); level.Box(-1.5f, 1.5f, 0, ChapelTall, ChapelSouth + .3f, ChapelSouth + .7f);
        level.Box(-ChapelHalf, -ChapelHalf + GalleryDeep, Gallery - .4f, Gallery, ChapelNorth, ChapelSouth); level.Box(ChapelHalf - GalleryDeep, ChapelHalf, Gallery - .4f, Gallery, ChapelNorth, ChapelSouth);
        level.Box(-ChapelHalf, -1.5f, 0, ChapelTall, ChapelNorth - 1, ChapelNorth); level.Box(1.5f, ChapelHalf, 0, ChapelTall, ChapelNorth - 1, ChapelNorth); level.Box(-1.5f, 1.5f, 4, ChapelTall, ChapelNorth - 1, ChapelNorth);
        // Stairs up to the hall.
        level.Box(-AnteHalf, AnteHalf, -1, 0, AnteNorth, ChapelNorth); level.Slope(-AnteHalf, AnteHalf, AnteNorth, ChapelNorth - 2, HallFloor, 0);
        level.Box(-AnteHalf - 1, -AnteHalf, 0, 9, AnteNorth, ChapelNorth); level.Box(AnteHalf, AnteHalf + 1, 0, 9, AnteNorth, ChapelNorth);
        // The great hall.
        level.Box(-HallHalf, HallHalf, HallFloor - 1, HallFloor, HallNorth, HallSouth); level.Box(-HallHalf - 1, -HallHalf, HallFloor, HallTall, HallNorth, HallSouth); level.Box(HallHalf, HallHalf + 1, HallFloor, HallTall, HallNorth, HallSouth);
        level.Box(-HallHalf, HallHalf, HallFloor, HallTall, HallNorth - 1, HallNorth); 
        // The great door narrows in steps, as its arch does.
        foreach (int side in (int[])[-1, 1]) foreach (var (at, back) in ((float, float)[])[(2.5f, .62f), (3.02f, .37f), (3.36f, .10f), (3.55f, 0)]) level.Box(side < 0 ? -HallHalf : at, side < 0 ? -at : HallHalf, HallFloor, HallTall, HallSouth + back, HallSouth + .9f);
        level.Box(-2.5f, 2.5f, 9, HallTall, HallSouth, HallSouth + .9f);
        level.Box(-6, 6, HallFloor, HallFloor + .4f, HallNorth, DaisSouth); level.Box(-5, 5, HallFloor + .4f, HallFloor + .8f, HallNorth, DaisSouth - 1); level.Box(-4, 4, HallFloor + .8f, DaisHeight, HallNorth, DaisSouth - 2);
        GreatHall.Lay(level); _ruin.Lay(level);
    }

    private readonly Ruin _ruin = new();
    /// <summary>The state of the great hall, for a mind that wants to know which pillars still stand.</summary>
    public Ruin Ruin => _ruin;
    public override void Reset() => _ruin.Reset();
    public override void Tick(World world) => _ruin.Tick(world);
    public override bool Strike(World world, Vector3 at, Vector3 direction, float force) => _ruin.Strike(world, at, direction, force);

    private GreatHall? _hall;
    public override void Draw(Scene scene, World world, in Sight sight)
    {
        if (sight.Eye.Z < HallSouth + 14) (_hall ??= new(_ruin)).Draw(scene, world, sight);
    }
}
