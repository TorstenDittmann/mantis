using MantisProject.Pass;

namespace MantisProject.Sites;

internal static partial class All
{
    /// <summary>The harp of ice.</summary>
    private static readonly Site Icefall = new("icefall")
    {
        Solids = Harp.Solids, Tick = Harp.Tick, Forget = Harp.Forget, Handles = Harp.Handles, Draw = Harp.Draw, Mouth = Harp.Mouth, Thought = Harp.Thought,
        Open = p => Harp.Stands(p.X, p.Z, 1.4f), Bare = p => Harp.Stands(p.X, p.Z, .35f),
        Parts = Harp.Parts,
    };
}
