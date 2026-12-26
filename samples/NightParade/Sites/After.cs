namespace MantisProject.Sites;

internal static partial class All
{
    /// <summary>What is different on the island after the last night. Tale. It lies in several places, and looks itself who is near.</summary>
    private static readonly Site After = new("after") { At = () => default, Tick = Tale.After.Tick, Forget = Tale.After.Forget, Handles = Tale.After.Handles, Draw = Tale.After.Draw };
}
