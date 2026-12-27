namespace MantisProject.Sites;

internal static partial class All
{
    /// <summary>The fire of the charcoal burner. What stands there is drawn by the homestead, the hunt is Great.</summary>
    private static readonly Site Charcoal = new("charcoal") { Tick = Great.Fireside.Step, Forget = Great.Fireside.Forget, Lid = Great.Fireside.Lid, Handles = w => Great.Fireside.Found(w).Concat(Great.Repairs.AtKiln(w)), Thought = Great.Fireside.Thought };
}
