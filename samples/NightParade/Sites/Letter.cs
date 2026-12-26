namespace MantisProject.Sites;

internal static partial class All
{
    /// <summary>The runner with a letter, for whoever does not go up to the hut by themselves. Tale. He finds one on any road.</summary>
    private static readonly Site Letter = new("letter") { At = () => default, Tick = Tale.Letter.Tick, Forget = Tale.Letter.Forget, Handles = Tale.Letter.Handles, Draw = Tale.Letter.Draw, Mouth = Tale.Letter.Mouth };
}
