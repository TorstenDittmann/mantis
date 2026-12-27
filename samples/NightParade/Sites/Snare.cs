namespace MantisProject.Sites;

internal static partial class All
{
    /// <summary>A fox in a noose, off the road to the coast. Hounds.</summary>
    private static readonly Site Snare = new("snare")
    {
        At = () => Hounds.Astray.Snare.To, Reach = 290, Tick = Hounds.Snare.Tick, Handles = Hounds.Snare.Handles, Forget = Hounds.Snare.Forget, Draw = Hounds.Snare.Draw, Parts = Hounds.Snare.Parts, Open = Hounds.Astray.Tended, Bare = Hounds.Astray.Tended, Stage = Hounds.Snare.Stage,
    };
}
