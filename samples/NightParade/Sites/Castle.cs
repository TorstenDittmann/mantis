namespace MantisProject.Sites;

internal static partial class All
{
    /// <summary>The castle in the ice. Pass.</summary>
    private static readonly Site Castle = new("castle")
    {
        Solids = Pass.Castle.Solids, Tick = Pass.Castle.Tick, Forget = Pass.Castle.Forget, Handles = Pass.Castle.Handles, Draw = Pass.Castle.Draw, Mouth = (w, text) => Great.Enough.Voice(w, text) ?? Pass.Castle.Mouth(w, text), Thought = Pass.Castle.Thought,
        Open = p => Pass.Castle.Stands(p.X, p.Z, 1.4f), Bare = p => Pass.Castle.Stands(p.X, p.Z, .35f), Warm = Pass.Castle.Warm, Lid = Great.Enough.Lid, Parts = () => [.. Pass.Castle.Parts(), .. Great.LordLook.Parts(), .. Great.IceStroke.Parts()],
    };
}
