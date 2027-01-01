namespace MantisProject.Sites;

internal static partial class All
{
    /// <summary>The red nets on the beach of Amagaura, and the heron beside them.</summary>
    private static readonly Site Nets = new("nets") { At = () => Coast.Nets.At, Solids = Coast.Nets.Solids, Reach = 320, Ahead = 420, Open = Coast.Nets.Open, Bare = Coast.Nets.Bare, Tick = Coast.Nets.Tick, Forget = Coast.Nets.Forget, Handles = Coast.Nets.Handles, Draw = Coast.Nets.Draw, Stage = Coast.Nets.Stage, Parts = Coast.Nets.Parts };
}
