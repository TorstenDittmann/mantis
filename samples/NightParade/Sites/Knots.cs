namespace MantisProject.Sites;

internal static partial class All
{
    /// <summary>The rope with a hundred knots, in the dark wood. Hounds. Stages knots:begin, :join before the sixtieth knot, :over, :cleft, :end, and with :free without the fog.</summary>
    private static readonly Site Knots = new("knots")
    {
        At = () => Hounds.Astray.Knots.To, Reach = 260, Dig = Hounds.Knots.Dig, Open = Hounds.Knots.Open, Bare = Hounds.Knots.Bare, Tick = Hounds.Knots.Tick, Forget = Hounds.Knots.Forget, Handles = Hounds.Knots.Handles, Draw = Hounds.Knots.Draw, Parts = Hounds.Knots.Parts, Stage = Hounds.Knots.Stage,
    };
}
