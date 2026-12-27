using MantisProject.Island;

namespace MantisProject.Sites;

internal static partial class All
{
    /// <summary>Deer on the slopes, crows on the fields and frogs in the wet: they live all over the island and are always asked. Hounds.</summary>
    private static readonly Site Wary = new("wary") { At = () => Isle.Middle, Tick = w => Hounds.Wary.Of(w).Tick(w), Dig = Hounds.Banks.Dig, Open = p => Hounds.Wary.Glade(p) > .3f || Hounds.Banks.Lane(p) || Hounds.Wary.Snagged(p), Solids = plan => { foreach (var g in Hounds.Wary.Snags.Value) plan.Post(g.Spot, .24f, 3); }, Forget = Hounds.Wary.Forget, Draw = (canvas, w) => Hounds.Wary.Of(w).Draw(canvas, w), Stage = Hounds.Wary.Stage };
}
