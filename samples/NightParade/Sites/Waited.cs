namespace MantisProject.Sites;

internal static partial class All
{
    /// <summary>Seven fires of people who waited below the shut gate, each a little nearer to it.</summary>
    private static readonly Site Waited = new("waited")
    {
        At = () => Pass.Waited.Middle, Reach = 260, Solids = Pass.Waited.Solids, Draw = Pass.Waited.Draw, Parts = Pass.Waited.Parts, Stage = Pass.Waited.Stage, Warm = Pass.Waited.Warm,
        Open = p => Pass.Waited.Stands(p, 1.7f), Bare = p => Pass.Waited.Stands(p, .3f),
    };
}
