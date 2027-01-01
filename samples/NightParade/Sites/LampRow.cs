namespace MantisProject.Sites;

internal static partial class All
{
    /// <summary>Seven stone lanterns on the empty road between the doll bridge and the tunnel, and somebody who lights them from the other end.</summary>
    private static readonly Site LampRow = new("lamprow")
    {
        At = () => Tale.LampRow.Middle, Reach = 330, Ahead = 420, Solids = Tale.LampRow.Solids, Open = p => Tale.LampRow.Stands(p, 1.2f), Bare = p => Tale.LampRow.Stands(p, .05f),
        Tick = Tale.LampRow.Tick, Forget = Tale.LampRow.Forget, Handles = Tale.LampRow.Handles, Draw = Tale.LampRow.Draw, Parts = Tale.LampRow.Parts, Stage = Tale.LampRow.Stage,
    };
}
