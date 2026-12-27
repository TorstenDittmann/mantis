namespace MantisProject.Sites;

internal static partial class All
{
    /// <summary>The tower, the huts and the flags of Amagaura, for whoever comes over the rise. What they stop stands in the plan of the village, so that the smoke of the evening finds their roofs.</summary>
    private static readonly Site Harbour = new("harbour") { At = () => Isle.Of("amagaura").At, Reach = 700, Ahead = 420, Open = Homes.Harbour.Open, Bare = Homes.Harbour.Bare, Draw = Homes.Harbour.Draw, Parts = Homes.Harbour.Parts };
}
