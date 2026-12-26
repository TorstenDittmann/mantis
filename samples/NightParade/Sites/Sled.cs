namespace MantisProject.Sites;

internal static partial class All
{
    /// <summary>A crack in the hill beside the road over the pass, a roof of snow over it, and the sled of the winter post below. Hounds.</summary>
    private static readonly Site Sled = new("sled") { At = () => Hounds.Slot.Middle, Reach = 300, Dig = Hounds.Slot.Dig, Open = Hounds.Slot.Open, Bare = Hounds.Slot.Tended, Tick = Hounds.Thin.Tick, Forget = Hounds.Thin.Forget, Handles = w => [.. Hounds.Thin.Handles(w), .. Hounds.Mail.Below(w)], Parts = () => [.. Hounds.Thin.Parts(), .. Hounds.Mail.Parts()], Draw = Hounds.Thin.Draw, Stage = Hounds.Thin.Stage };
    /// <summary>What was in its box, for whom it was. Asked everywhere, because its readers live elsewhere. Hounds.</summary>
    private static readonly Site Letters = new("letters") { At = () => default, Handles = Hounds.Mail.Gives };
}
