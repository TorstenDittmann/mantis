namespace MantisProject.Sites;

internal static partial class All
{
    /// <summary>What goes on in the street of Momiji by day: two who talk, and a mother with water and her daughter. Folk.</summary>
    private static readonly Site Lane = new("street") { At = () => Homes.Momiji.On(28, 0), Reach = 260, Ahead = 200, Parts = Folk.Lane.Parts, Tick = Folk.Lane.Tick, Forget = Folk.Lane.Forget, Draw = Folk.Lane.Draw, Stage = Folk.Lane.Stage };
}
