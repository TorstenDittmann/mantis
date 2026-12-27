namespace MantisProject.Sites;

internal static partial class All
{
    /// <summary>Snow people, a rack of worn shoes and a heap of stones, beside three stretches of the winter roads.</summary>
    private static readonly Site Wayside = new("wayside")
    {
        At = () => Pass.Wayside.Middle, Reach = 700, Solids = Pass.Wayside.Solids, Tick = Pass.Wayside.Tick, Forget = Pass.Wayside.Forget, Handles = Pass.Wayside.Handles, Draw = Pass.Wayside.Draw, Parts = Pass.Wayside.Parts, Stage = Pass.Wayside.Stage,
        Open = p => Pass.Wayside.Stands(p, 1.0f), Bare = p => Pass.Wayside.Stands(p, .1f),
    };
}
