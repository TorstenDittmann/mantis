namespace MantisProject.Sites;

internal static partial class All
{
    /// <summary>The monk's box in the hollow tree, in the white wood, and the other half of what lies in it, in the yard of the monastery. Hounds. Stages slats:close, :two with two slats pushed, :open, :other and :hung in the monastery.</summary>
    private static readonly Site Slats = new("slats")
    {
        At = () => Hounds.Astray.Slats.To, Dig = Hounds.Slats.Dig, Bare = Hounds.Slats.Bare, Tick = Hounds.Slats.Tick, Forget = Hounds.Slats.Forget, Handles = Hounds.Slats.Handles, Draw = Hounds.Slats.Draw, Parts = Hounds.Slats.Parts, Stage = Hounds.Slats.Stage,
    };
}
