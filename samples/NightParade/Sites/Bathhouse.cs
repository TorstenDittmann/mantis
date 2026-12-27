using MantisProject.Pass;

namespace MantisProject.Sites;

internal static partial class All
{
    /// <summary>The bathhouse for nobody.</summary>
    private static readonly Site Bathhouse = new("bathhouse")
    {
        Solids = Nobody.Solids, Tick = Nobody.Tick, Forget = Nobody.Forget, Handles = Nobody.Handles, Draw = Nobody.Draw, Mouth = Nobody.Mouth, Thought = Nobody.Thought,
        Open = p => Nobody.Stands(p.X, p.Z, 1.4f), Bare = p => Nobody.Stands(p.X, p.Z, .35f),
        Warm = Nobody.Warm, Asks = Nobody.Asks, Choices = Nobody.Choices, Hands = Nobody.Hands, Lid = Nobody.Lid, Parts = Nobody.Parts,
    };
}
