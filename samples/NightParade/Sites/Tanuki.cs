using MantisProject.Yokai;

namespace MantisProject.Sites;

internal static partial class All
{
    /// <summary>The seller at the charcoal stall, the six stone figures behind it, and whoever pays with leaves. Yokai. No place of its own on the map. It is asked everywhere, because money becomes leaves wherever one is.</summary>
    private static readonly Site Tanuki = new("tanuki")
    {
        At = () => SixStones.On(405), Solids = SixStones.Solids, Open = SixStones.Clear, Bare = SixStones.Trodden, Tick = w => { PaidInLeaves.Morning(w); if (Exact.Far(w.Hunter.Feet, SixStones.On(405)) < 320 || w.Running is PaidInLeaves) PaidInLeaves.Step(w); }, Forget = PaidInLeaves.Forget,
        Handles = w => Exact.Far(w.Hunter.Feet, SixStones.On(405)) < 80 ? PaidInLeaves.Handles_(w) : [], Stage = PaidInLeaves.Stage, Draw = LeavesPicture.Draw, Parts = LeavesPicture.Parts,
    };
}
