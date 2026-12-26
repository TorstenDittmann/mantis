namespace MantisProject.Sites;

internal static partial class All
{
    /// <summary>A crack in the hill beside the road over the pass, a roof of snow over it, and the sled of the winter post below. Hounds.</summary>
    private static readonly Site Sled = new("sled") { At = () => Hounds.Slot.Middle, Reach = 300, Dig = Hounds.Slot.Dig, Open = Hounds.Slot.Open, Bare = Hounds.Slot.Tended, Tick = Hounds.Thin.Tick, Forget = Hounds.Thin.Forget, Handles = Hounds.Thin.Handles, Parts = Hounds.Thin.Parts, Draw = Hounds.Thin.Draw, Stage = Hounds.Thin.Stage };
}
