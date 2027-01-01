namespace MantisProject.Sites;

internal static partial class All
{
    /// <summary>The carps of cloth over the road to the ropeway, and the cat below them.</summary>
    private static readonly Site Carps = new("carps") { At = () => Coast.Carps.At, Reach = 310, Ahead = 420, Open = Coast.Carps.Open, Bare = Coast.Carps.Bare, Tick = Coast.Carps.Tick, Forget = Coast.Carps.Forget, Handles = Coast.Carps.Handles, Draw = Coast.Carps.Draw, Stage = Coast.Carps.Stage, Parts = Coast.Carps.Parts };
}
