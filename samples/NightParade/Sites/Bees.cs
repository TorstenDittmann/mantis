namespace MantisProject.Sites;

internal static partial class All
{
    /// <summary>The humming tree, in the white wood. Hounds. Stages bees:close, :smoke with the leaves lit, :still with a hand in it, :angry, :half on the way.</summary>
    private static readonly Site Bees = new("bees")
    {
        At = () => Hounds.Astray.Bees.To, Reach = 260, Dig = Hounds.Bees.Dig, Bare = Hounds.Bees.Bare, Tick = Hounds.Bees.Tick, Forget = Hounds.Bees.Forget, Handles = Hounds.Bees.Handles, Draw = Hounds.Bees.Draw, Parts = Hounds.Bees.Parts, Stage = Hounds.Bees.Stage,
    };
}
