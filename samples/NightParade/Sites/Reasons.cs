using MantisProject.Homes;

namespace MantisProject.Sites;

internal static partial class All
{
    /// <summary>What makes it worth to go into a house, in more than one place.</summary>
    private static readonly Site Reasons = new("reasons") { Tick = Homes.Reasons.Tick, Handles = Homes.Reasons.Handles, Draw = Homes.Reasons.Draw, Stage = Homes.Reasons.Stage };
}
