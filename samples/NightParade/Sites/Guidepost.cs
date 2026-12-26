namespace MantisProject.Sites;

internal static partial class All
{
    /// <summary>The posts where the roads part. There are five, so their place is where the nearest of them is.</summary>
    private static readonly Site Guidepost = new("guidepost")
    {
        At = () => Homes.Guidepost.First, Draw = Homes.Guidepost.Draw, Parts = Homes.Guidepost.Parts, Ahead = 9999, Handles = Homes.Guidepost.Handles, Stage = Homes.Guidepost.Stage,
        Open = p => Homes.Guidepost.Stands(p, 1), Bare = p => Homes.Guidepost.Stands(p, -.2f),
    };
}
