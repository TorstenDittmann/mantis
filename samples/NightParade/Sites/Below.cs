using MantisProject.Island;

namespace MantisProject.Sites;

internal static partial class All
{
    /// <summary>The hold of the stranger's ship: the marks on its mast, and the pump.</summary>
    private static readonly Site Below = new("below") { At = () => Stranger.In(0, 0, 0), Reach = 60, Ahead = 160, Tick = ShipsBelow.Tick, Forget = ShipsBelow.Forget, Handles = ShipsBelow.Handles, Draw = ShipsBelow.Draw, Stage = ShipsBelow.Stage, Parts = ShipsBelow.Parts };
}
