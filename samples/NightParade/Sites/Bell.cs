using MantisProject.Homes;

namespace MantisProject.Sites;

internal static partial class All
{
    /// <summary>The bell that rings by itself. Homes. It has no reach: when an evil thing dies anywhere on the island, it rings.</summary>
    private static readonly Site Bell = new("bell") { Solids = LoneBell.Solids, Tick = LoneBell.Step, Draw = LoneBell.Draw, Open = LoneBell.Tended, Bare = LoneBell.Tended };
}
