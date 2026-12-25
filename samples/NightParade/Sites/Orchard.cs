namespace MantisProject.Sites;

internal static partial class All
{
    /// <summary>The orchard without fruit. Its trees are drawn by the woods.</summary>
    private static readonly Site Orchard = new("orchard")
    {
        Solids = Island.Orchard.Solids, Tick = Island.Orchard.Step, Handles = Island.Orchard.Handles, Draw = Island.Orchard.Draw, Mouth = Island.Orchard.Mouth, Open = Island.Orchard.Mown, Bare = Island.Orchard.Bare,
    };
}
