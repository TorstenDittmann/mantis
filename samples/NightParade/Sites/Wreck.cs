using MantisProject.Island;

namespace MantisProject.Sites;

internal static partial class All
{
    /// <summary>The guest from far away. The ship can be seen from the hill that called it, and it lies 120 m from there.</summary>
    private static readonly Site Wreck = new("wreck")
    {
        Reach = 780, Solids = Stranger.Solids, Open = Stranger.Open, Bare = Stranger.Tended, Tick = Stranger.Tick, Handles = Stranger.Handles, Draw = Stranger.Draw,
        Mouth = Stranger.Mouth, Stage = Stranger.Stage,
    };
}
