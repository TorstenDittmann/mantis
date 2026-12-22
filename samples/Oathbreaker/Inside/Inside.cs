using System.Numerics;
using Mantis.Rendering;
using static MantisProject.Layout;

namespace MantisProject;

/// <summary>The crypt, the chapel, the stairs and the great hall. So far only plain solids.</summary>
internal sealed class Inside : Place
{
    public override void Lay(Level level)
    {
        Crypt.Lay(level);
        // The chapel: floor with a hole for those stairs, walls, galleries.
        level.Box(-ChapelHalf, CryptExit.X - 1, CryptCeiling, 0, ChapelNorth, ChapelSouth); level.Box(CryptExit.X + 1, ChapelHalf, CryptCeiling, 0, ChapelNorth, ChapelSouth);
        level.Box(CryptExit.X - 1, CryptExit.X + 1, CryptCeiling, 0, CryptStones.ShaftSouth, ChapelSouth); level.Box(CryptExit.X - 1, CryptExit.X + 1, CryptCeiling, 0, ChapelNorth, CryptNorth);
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

    private readonly Ruin _ruin = new(); private readonly Crypt _crypt = new();
    public override void Reset() { _ruin.Reset(); _crypt.Reset(); }
    public override void Tick(World world) { _ruin.Tick(world); _crypt.Tick(world); }
    public override bool Strike(World world, Vector3 at, Vector3 direction, float force) => _ruin.Strike(world, at, direction, force);

    private GreatHall? _hall;
    public override void Draw(Scene scene, World world, in Sight sight)
    {
        if (Crypt.Sees(sight.Eye)) _crypt.Draw(scene, world, sight);
        if (sight.Eye.Z < HallSouth + 14) (_hall ??= new(_ruin)).Draw(scene, world, sight);
    }
}
