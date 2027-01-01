using MantisProject.Homes;

namespace MantisProject.Sites;

internal static partial class All
{
    /// <summary>The house of snow in the field of Yunomori. Its solids stand in the plan of the village.</summary>
    private static readonly Site Kamakura = new("snowhouse") { At = () => SnowHouse.Middle, Reach = 220, Handles = SnowHouse.Handles, Warm = SnowHouse.Warm, Draw = SnowHouse.Draw, Parts = SnowHouse.Parts, Stage = SnowHouse.Stage };
}
