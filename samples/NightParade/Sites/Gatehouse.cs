using MantisProject.Pass;

namespace MantisProject.Sites;

internal static partial class All
{
    /// <summary>The gate that asks for a word before it opens the pass.</summary>
    private static readonly Site Gatehouse = new("gatehouse")
    {
        Solids = ShutGate.Solids, Tick = ShutGate.Tick, Forget = ShutGate.Forget, Handles = ShutGate.Handles, Draw = ShutGate.Draw, Mouth = ShutGate.Mouth, Thought = ShutGate.Thought,
        Open = p => ShutGate.Stands(p.X, p.Z, 1.4f), Bare = p => ShutGate.Stands(p.X, p.Z, .35f),
        Warm = ShutGate.Warm, Parts = ShutGate.Parts,
    };
}
