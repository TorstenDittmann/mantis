namespace MantisProject.Sites;

internal static partial class All
{
    /// <summary>The litter that nobody carries, at nine places. Stages: empty:momiji and the other places, empty:sit, empty:ride, empty:come.</summary>
    private static readonly Site Empty = new("empty")
    {
        At = () => Isle.Of("momiji").At, Open = Island.EmptyLitter.Open, Bare = Island.EmptyLitter.Bare, Tick = Island.EmptyLitter.Tick, Forget = Island.EmptyLitter.Forget, Handles = Island.EmptyLitter.Handles, Asks = Island.EmptyLitter.Asks,
        Choices = Island.EmptyLitter.Choices, Hands = Island.EmptyLitter.Hands, Lid = Island.EmptyLitter.Lid, Draw = Island.EmptyLitter.Draw, Stage = Island.EmptyLitter.Stage,
    };
}
