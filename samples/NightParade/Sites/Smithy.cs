using MantisProject.Homes;

namespace MantisProject.Sites;

internal static partial class All
{
    /// <summary>The cold smithy, with the blades under its eaves.</summary>
    private static readonly Site Smithy = new("smithy")
    {
        Solids = ColdSmithy.Solids, Tick = ColdSmithy.Step, Draw = ColdSmithy.Draw, Mouth = ColdSmithy.Voice, Open = ColdSmithy.Tended, Bare = ColdSmithy.Tended,
    };
}
