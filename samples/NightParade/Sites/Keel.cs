namespace MantisProject.Sites;

internal static partial class All
{
    /// <summary>The boat that somebody has carried up from the sea, on the road to the reed ferry. Stage: keel:road.</summary>
    private static readonly Site Keel = new("keel")
    {
        At = () => Coast.Keel.At, Ahead = 200, Parts = Coast.Keel.Parts, Solids = Coast.Keel.Solids, Tick = Coast.Keel.Tick, Forget = Coast.Keel.Forget, Handles = Coast.Keel.Handles, Draw = Coast.Keel.Draw, Stage = Coast.Keel.Stage,
        Open = p => Coast.Keel.Stands(p, 1.2f), Bare = p => Coast.Keel.Stands(p, .1f),
    };
}
