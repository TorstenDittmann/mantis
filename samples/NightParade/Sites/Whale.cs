using MantisProject.Hounds;

namespace MantisProject.Sites;

internal static partial class All
{
    /// <summary>The whale shrine, the rock below it and the bay. Hounds.</summary>
    private static readonly Site Whale = new("whale")
    {
        Solids = WhaleShrine.Solids, Open = WhaleShrine.Open, Bare = WhaleShrine.Swept, Tick = WhaleShrine.Step, Forget = w => { WhaleShrine.Forget(w); Hounds.Whale.Forget(w); },
        Handles = WhaleShrine.Handles, Asks = WhaleShrine.Asks, Choices = WhaleShrine.Choices, Hands = WhaleShrine.Hands, Mouth = WhaleShrine.Mouth, Draw = WhaleShrine.Draw,
    };
}
