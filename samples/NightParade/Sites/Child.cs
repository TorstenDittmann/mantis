using MantisProject.Island;

namespace MantisProject.Sites;

internal static partial class All
{
    /// <summary>A child's sandal and two sets of prints near the marsh. The village is a part of it, so it is always asked. Hounds.</summary>
    private static readonly Site Child = new("child") { At = () => Isle.Of("fireflies").At, Reach = 420, Dig = Hounds.Lost.Dig, Bare = Hounds.Lost.Bare, Tick = Hounds.Lost.Tick, Handles = Hounds.Lost.Handles, Forget = Hounds.Lost.Forget, Draw = Hounds.Lost.Draw, Parts = Hounds.Lost.Parts, Stage = Hounds.Lost.Stage };
}
