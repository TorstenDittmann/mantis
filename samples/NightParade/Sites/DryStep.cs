namespace MantisProject.Sites;

internal static partial class All
{
    /// <summary>The shrine on a rock in the bay, which only a boat reaches. Stages: dry:gate, dry:step and dry:top, and a third word for the bowl: two, up or top.</summary>
    private static readonly Site DryStep = new("dry") { At = () => Coast.DryStep.Middle, Ahead = 330, Parts = Coast.DryStep.Parts, Solids = Coast.DryStep.Solids, Tick = Coast.DryStep.Tick, Forget = Coast.DryStep.Forget, Handles = Coast.DryStep.Handles, Draw = Coast.DryStep.Draw, Stage = Coast.DryStep.Stage };
}
