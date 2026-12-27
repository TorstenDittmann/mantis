namespace MantisProject.Sites;

internal static partial class All
{
    /// <summary>The hollow cedar by the road to the coast, in which animals wait for the end of the rain. Hounds. Stages refuge:close, :door, :in, :near, :empty, :less, :bolt.</summary>
    private static readonly Site Refuge = new("refuge")
    {
        At = () => Hounds.Astray.Refuge.To, Dig = Hounds.Refuge.Dig, Bare = Hounds.Refuge.Bare, Open = Hounds.Refuge.Open, Tick = Hounds.Refuge.Tick, Forget = Hounds.Refuge.Forget, Handles = Hounds.Refuge.Handles, Draw = Hounds.Refuge.Draw, Parts = Hounds.Refuge.Parts, Stage = Hounds.Refuge.Stage,
    };
}
