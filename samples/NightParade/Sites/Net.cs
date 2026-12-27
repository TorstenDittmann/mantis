namespace MantisProject.Sites;

internal static partial class All
{
    /// <summary>The net in the narrows that somebody pulls at from beneath. Stages: net:row, net:take, net:haul, net:hand, net:cut and net:fish.</summary>
    private static readonly Site Net = new("net") { At = () => Coast.Caught.Middle, Ahead = 300, Parts = Coast.Caught.Parts, Tick = Coast.Caught.Tick, Forget = Coast.Caught.Forget, Handles = Coast.Caught.Handles, Draw = Coast.Caught.Draw, Stage = Coast.Caught.Stage };
}
