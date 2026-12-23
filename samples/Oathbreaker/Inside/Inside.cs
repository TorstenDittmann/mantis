using System.Numerics;
using Mantis.Rendering;
using static MantisProject.Layout;

namespace MantisProject;

/// <summary>The crypt, the chapel, the stairs and the great hall.</summary>
internal sealed class Inside : Place
{
    public override void Lay(Level level)
    {
        Crypt.Lay(level); _coffins.Lay(level);
        _chapel.Lay(level); _pews.Lay(level);
        // Stairs up to the hall.
        level.Box(-AnteHalf, AnteHalf, -1, 0, AnteNorth, ChapelNorth); level.Slope(-AnteHalf, AnteHalf, AnteNorth, ChapelNorth - 2, HallFloor, 0); foreach (int side in (int[])[-1, 1]) level.Box(side < 0 ? -AnteHalf : 2.5f, side < 0 ? -2.5f : AnteHalf, HallFloor, 9, HallSouth, HallSouth + 1.15f);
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

    private readonly Ruin _ruin = new(); private readonly Crypt _crypt = new(); private readonly Chapel _chapel = new(); 
    private readonly Wreck _pews = new(ChapelStones.Brittle, [], new(-ChapelHalf, -.2f, ChapelNorth), new(ChapelHalf, 3, ChapelSouth)), _coffins = new(CryptStones.Brittle, CryptStones.Kicked, new(VaultWest, CryptFloor - .2f, CryptNorth), new(CryptEast, CryptFloor + 3, StairNorth));
    /// <summary>The state of the great hall, for a mind that wants to know which pillars still stand.</summary>
    public Ruin Ruin => _ruin;
    /// <summary>The pews of the chapel, and the coffins and skulls of the crypt.</summary>
    public Wreck Pews => _pews; public Wreck Coffins => _coffins;
    public override void Reset() { _ruin.Reset(); _crypt.Reset(); _chapel.Reset(); }
    public override void Tick(World world) { _ruin.Tick(world); _crypt.Tick(world); _chapel.Tick(world); _pews.Tick(world); _coffins.Tick(world); }
    public override bool Strike(World world, Vector3 at, Vector3 direction, float force) => _pews.Smash(world, at, direction) || _coffins.Smash(world, at, direction) || _ruin.Smash(world, at, direction) || _ruin.Strike(world, at, direction, force);
    public override bool Smash(World world, Vector3 at, Vector3 direction) => _pews.Smash(world, at, direction) || _coffins.Smash(world, at, direction) || _ruin.Smash(world, at, direction);

    public override string? Offer(World world, Vector3 feet, float yaw) => _chapel.Offer(feet);
    public override void Use(World world, Vector3 feet, float yaw) => _chapel.Use(world, feet);

    private GreatHall? _hall;
    public override void Draw(Scene scene, World world, in Sight sight)
    {
        if (Crypt.Sees(sight.Eye)) _crypt.Draw(scene, world, _coffins, sight); if (Chapel.Sees(sight.Eye) && !_chapel.Hidden(sight.Eye)) _chapel.Draw(scene, world, _pews, sight);
        if (sight.Eye.Z < HallSouth + 8 || _chapel.Through(sight.Eye)) (_hall ??= new(_ruin)).Draw(scene, world, sight);
    }
}
