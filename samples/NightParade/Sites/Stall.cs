namespace MantisProject.Sites;

internal static partial class All
{
    /// <summary>Where the charcoal burner sells beside the road without standing there.</summary>
    private static readonly Site Stall = new("stall")
    {
        At = () => Homes.Stall.Middle, Reach = 260, Solids = Homes.Stall.Solids, Draw = Homes.Stall.Draw, Parts = Homes.Stall.Parts, Stage = Homes.Stall.Stage,
        Open = p => Homes.Stall.Stands(p, 1), Bare = p => Homes.Stall.Stands(p, -.2f),
    };
}
