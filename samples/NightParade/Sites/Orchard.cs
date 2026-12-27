namespace MantisProject.Sites;

internal static partial class All
{
    /// <summary>The orchard without fruit. Its trees are drawn by the woods. The old hall behind it belongs to it.</summary>
    private static readonly Site Orchard = new("orchard")
    {
        Solids = p => { Island.Orchard.Solids(p); Great.Shrine.Solids(p); }, Tick = w => { Island.Orchard.Step(w); Great.Offering.Step(w); }, Forget = Great.Offering.Forget, Lid = Great.Offering.Lid, Thought = Great.Offering.Thought, Handles = w => Island.Orchard.Handles(w).Concat(Great.Offering.Found(w)).Concat(Great.Repairs.AtShrine(w)), Draw = Island.Orchard.Draw, Mouth = Island.Orchard.Mouth, Open = Island.Orchard.Mown, Bare = Island.Orchard.Bare,
    };
}
