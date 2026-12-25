using MantisProject.White;

namespace MantisProject.Sites;

internal static partial class All
{
    /// <summary>The tea hut, and the host who waits.</summary>
    private static readonly Site Tea = new("tea")
    {
        Solids = TeaHut.Solids, Tick = TeaHut.Tick, Forget = TeaHut.Forget, Handles = TeaHut.Handles, Draw = TeaHut.Draw, Mouth = TeaHut.Mouth, Thought = TeaHut.Thought,
        Open = p => TeaHut.Stands(p.X, p.Z, 1.4f), Bare = p => TeaHut.Stands(p.X, p.Z, .35f),
        Asks = TeaHut.Asks, Choices = TeaHut.Choices, Hands = TeaHut.Hands, Lid = TeaHut.Lid,
    };
}
