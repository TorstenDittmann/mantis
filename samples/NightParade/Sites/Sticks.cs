namespace MantisProject.Sites;

internal static partial class All
{
    /// <summary>Two racks for walking sticks between the first gate and the hut of your teacher: one is almost empty, and one is too full.</summary>
    private static readonly Site Sticks = new("sticks")
    {
        At = () => Mountain.Sticks.Middle, Reach = 420, Solids = Mountain.Sticks.Solids, Draw = Mountain.Sticks.Draw, Parts = Mountain.Sticks.Parts, Stage = Mountain.Sticks.Stage,
        Open = p => Mountain.Sticks.Stands(p, .8f), Bare = p => Mountain.Sticks.Stands(p, -.2f),
    };
}
