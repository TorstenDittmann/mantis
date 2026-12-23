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
        Ward.Walls(level); Curtain.Solids(level);
        BellTower.Solids(level);
        if (_walls.Count == 0) _walls.AddRange([.. level.Solids, Mantis.Core.PhysicsBox.FromBounds(new(-10, 0, -40), new(10, 19, -12)), Mantis.Core.PhysicsBox.FromBounds(new(-16, 0, -100), new(16, 24, -48))]);
        Breach.Solids(level); PassThings.Solids(level); Stakes.Solids(level); Ward.Solids(level); Siege.Solids(level); Stable.Solids(level); BellTower.Things(level); Sanctuary.Solids(level);
    }
}
