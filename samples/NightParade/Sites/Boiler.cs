namespace MantisProject.Sites;

internal static partial class All
{
    /// <summary>The great barrel behind the bath of Yunomori. Its solids stand in the plan of the village, and its steam rises with that of the bath.</summary>
    private static readonly Site Boiler = new("barrel") { At = () => Isle.Of("yunomori").At, Reach = 700, Ahead = 420, Open = Homes.Boiler.Open, Bare = Homes.Boiler.Bare, Draw = Homes.Boiler.Draw, Parts = Homes.Boiler.Parts };
}
