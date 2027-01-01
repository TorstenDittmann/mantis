namespace MantisProject.Sites;

internal static partial class All
{
    /// <summary>The hall behind the orchard after its god is gone: the dance without an end, or the baskets that nobody fetches.</summary>
    private static readonly Site ThirdStep = new("thirdstep") { At = () => Great.Shrine.Middle, Reach = 90, Ahead = 200, Tick = Great.ThirdStep.Tick, Forget = Great.ThirdStep.Forget, Handles = Great.ThirdStep.Handles, Draw = Great.ThirdStep.Draw, Parts = Great.ThirdStep.Parts, Stage = Great.ThirdStep.Stage };
}
