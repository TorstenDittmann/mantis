namespace MantisProject.Sites;

internal static partial class All
{
    /// <summary>The last hundred metres to each of the great beasts. Great. No place on the map. Stages: dread:tengu:80, also lord, roots, temple, sarugami, satori, and so many metres before the end of the way.</summary>
    private static readonly Site Dreaded = new("dread") { At = () => Island.Isle.Middle, Tick = Great.Dread.Step, Forget = Great.Dread.Forget, Handles = Great.Dread.Handles, Open = Great.DreadSigns.Open, Bare = Great.DreadSigns.Bare, Draw = Great.DreadSigns.Draw, Stage = Great.Dread.Stage };
}
