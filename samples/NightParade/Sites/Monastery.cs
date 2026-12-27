using MantisProject.Homes;

namespace MantisProject.Sites;

internal static partial class All
{
    /// <summary>The monastery of the long wind. Homes and Tale. Its trees and its smoke are seen from the road.</summary>
    private static readonly Site Monastery = new("monastery")
    {
        Reach = 460, Solids = LongWind.Solids, Tick = LongWind.Step, Draw = LongWind.Draw, Forget = LongWind.Forget, Handles = LongWind.Handles, Mouth = LongWind.Voice,
        Asks = LongWind.Asks, Choices = LongWind.Choices, Hands = LongWind.Hands, Open = LongWind.Tended, Bare = LongWind.Tended,
    };
}
