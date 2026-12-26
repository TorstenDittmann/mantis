namespace MantisProject.Sites;

internal static partial class All
{
    /// <summary>Five places under old trees where the dog has buried something, and does not want to talk about it. Hounds. Stages loot:close, :dug, :last, :gives.</summary>
    private static readonly Site Loot = new("loot") { At = () => Hounds.Astray.Loot.To, Reach = 240, Tick = Hounds.Loot.Tick, Forget = Hounds.Loot.Forget, Handles = Hounds.Loot.Handles, Draw = Hounds.Loot.Draw, Parts = Hounds.Loot.Parts, Stage = Hounds.Loot.Stage };
}
