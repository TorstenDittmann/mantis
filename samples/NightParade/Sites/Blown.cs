namespace MantisProject.Sites;

internal static partial class All
{
    /// <summary>The umbrella that the wind has taken, in the fir wood on the road to the ropeway.</summary>
    private static readonly Site Blown = new("blown") { At = () => Coast.Blown.At, Reach = 230, Ahead = 380, Open = Coast.Blown.Open, Bare = Coast.Blown.Bare, Tick = Coast.Blown.Tick, Forget = Coast.Blown.Forget, Handles = Coast.Blown.Handles, Draw = Coast.Blown.Draw, Stage = Coast.Blown.Stage, Parts = Coast.Blown.Parts };
}
