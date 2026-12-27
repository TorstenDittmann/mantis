namespace MantisProject.Sites;

internal static partial class All
{
    /// <summary>The tenth fan, which falls out of the sky on a road and belongs on a peg of the monastery. Great. Stages: fan:falls, fan:road (walk on), fan:back (at the pegs).</summary>
    private static readonly Site Fan = new("fan") { At = () => Island.Isle.Of("monastery").At, Tick = Great.Tenth.Step, Forget = Great.Tenth.Forget, Handles = Great.Tenth.Handles, Lid = Great.Tenth.Lid, Draw = Great.Tenth.Draw, Stage = Great.Tenth.Stage };
}
