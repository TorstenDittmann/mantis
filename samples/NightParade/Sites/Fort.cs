namespace MantisProject.Sites;

internal static partial class All
{
    /// <summary>The children's castle in the wood north of Momiji. Hounds. Stages fort:close before the gate, :fire, :court inside, :kitchen behind, :half on the way.</summary>
    private static readonly Site Fort = new("fort")
    {
        At = () => Hounds.Astray.Fort.To, Reach = 260, Dig = Hounds.Fort.Dig, Bare = Hounds.Fort.Bare, Tick = Hounds.Fort.Tick, Forget = Hounds.Fort.Forget, Handles = Hounds.Fort.Handles, Asks = Hounds.Fort.Asks, Choices = Hounds.Fort.Choices, Hands = Hounds.Fort.Hands, Mouth = Hounds.Fort.Mouth,
        Draw = Hounds.Fort.Draw, Parts = Hounds.FortShape.Parts, Stage = Hounds.Fort.Stage,
    };
}
