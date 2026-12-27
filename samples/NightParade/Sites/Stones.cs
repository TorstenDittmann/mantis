namespace MantisProject.Sites;

internal static partial class All
{
    /// <summary>The parasol of somebody who is one day ahead, and the game under it. Tale. It stands somewhere else each time, so it is asked everywhere.</summary>
    private static readonly Site Stones = new("stones") { At = () => default, Open = Tale.Stones.Open, Bare = Tale.Stones.Bare, Tick = Tale.Stones.Tick, Forget = Tale.Stones.Forget, Handles = Tale.Stones.Handles, Draw = Tale.Stones.Draw, Parts = Tale.Stones.Parts, Ahead = 9999, Stage = Tale.Stones.Stage };
}
