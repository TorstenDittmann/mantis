namespace MantisProject.Sites;

internal static partial class All
{
    /// <summary>The island of birds in the bay of Amagaura, straight out from the pier.</summary>
    private static readonly Site Birds = new("birds") { At = () => Coast.Birds.Middle, Solids = Coast.Birds.Solids, Dig = Coast.Birds.Dig, Reach = 440, Ahead = 480, Open = Coast.Birds.Open, Bare = Coast.Birds.Bare, Tick = Coast.Birds.Tick, Forget = Coast.Birds.Forget, Handles = Coast.Birds.Handles, Draw = Coast.Birds.Draw, Stage = Coast.Birds.Stage, Parts = Coast.Birds.Parts };
}
