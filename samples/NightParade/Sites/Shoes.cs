namespace MantisProject.Sites;

internal static partial class All
{
    /// <summary>The sandals that Chiyo has put out, and who wears them by night. Tale. The street and the road before the gate, so it is asked everywhere.</summary>
    private static readonly Site Shoes = new("shoes") { At = () => default, Tick = Tale.Shoes.Tick, Forget = Tale.Shoes.Forget, Handles = Tale.Shoes.Handles, Draw = Tale.Shoes.Draw, Stage = Tale.Shoes.Stage };
}
