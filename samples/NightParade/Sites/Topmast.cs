namespace MantisProject.Sites;

internal static partial class All
{
    /// <summary>The top of the stranger's mast, where the way to his ship leaves the road.</summary>
    private static readonly Site Topmast = new("topmast") { At = () => Coast.Topmast.At, Reach = 330, Ahead = 420, Open = Coast.Topmast.Open, Bare = Coast.Topmast.Bare, Tick = Coast.Topmast.Tick, Forget = Coast.Topmast.Forget, Handles = Coast.Topmast.Handles, Draw = Coast.Topmast.Draw, Stage = Coast.Topmast.Stage, Parts = Coast.Topmast.Parts };
}
