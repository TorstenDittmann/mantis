namespace MantisProject.Sites;

internal static partial class All
{
    /// <summary>An old hunter in the snow with a paper on which one stroke is missing, off the road over the pass. Hounds.</summary>
    private static readonly Site Paper = new("paper")
    {
        At = () => Hounds.Astray.Paper.To, Reach = 290, Tick = Hounds.Kihachi.Tick, Handles = Hounds.Kihachi.Handles, Forget = Hounds.Kihachi.Forget, Draw = Hounds.Kihachi.Draw, Parts = Hounds.Kihachi.Parts, Stage = Hounds.Kihachi.Stage,
    };
}
