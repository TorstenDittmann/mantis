namespace MantisProject.Sites;

internal static partial class All
{
    /// <summary>What the two old men leave on the boards of the teahouse on the morning on which they go home. Stage cups.</summary>
    private static readonly Site Cups = new("cups") { At = () => Isle.Of("momiji").At, Reach = 200, Tick = Homes.TwoCups.Tick, Handles = Homes.TwoCups.Handles, Draw = Homes.TwoCups.Draw, Parts = Homes.TwoCups.Parts, Stage = Homes.TwoCups.Stage };
}
