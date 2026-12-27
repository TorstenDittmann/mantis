namespace MantisProject.Sites;

internal static partial class All
{
    /// <summary>What the stranger flies over the hills, so that somebody on the water sees where he is.</summary>
    private static readonly Site Kite = new("kite") { At = () => Island.Stranger.Ring, Reach = 960, Handles = Coast.Kite.Handles, Draw = Coast.Kite.Draw };
}
