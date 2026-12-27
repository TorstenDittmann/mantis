using MantisProject.Homes;

namespace MantisProject.Sites;

internal static partial class All
{
    /// <summary>The second rabbit of snow, in the house of the fishers in Yunomori.</summary>
    private static readonly Site Hares = new("hares")
    {
        At = () => Pass.Yunomori.Fishers.At.At, Reach = 45, Tick = TwoHares.Tick, Forget = TwoHares.Forget, Handles = TwoHares.Handles, Mouth = TwoHares.Mouth, Stage = TwoHares.Stage, Draw = TwoHares.Hand,
    };
}
