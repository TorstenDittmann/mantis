namespace MantisProject.Sites;

internal static partial class All
{
    /// <summary>The last watchman and his fire.</summary>
    private static readonly Site Watch = new("watch")
    {
        Solids = Pass.Watch.Solids, Tick = Pass.Watch.Tick, Forget = Pass.Watch.Forget, Handles = Pass.Watch.Handles, Draw = Pass.Watch.Draw, Mouth = Pass.Watch.Mouth, Thought = Pass.Watch.Thought,
        Open = p => Pass.Watch.Stands(p.X, p.Z, 1.4f), Bare = p => Pass.Watch.Stands(p.X, p.Z, .35f),
        Warm = Pass.Watch.Warm, Asks = Pass.Watch.Asks, Choices = Pass.Watch.Choices, Hands = Pass.Watch.Hands, Parts = Pass.Watch.Parts,
    };
}
