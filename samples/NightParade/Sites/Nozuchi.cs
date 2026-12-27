using MantisProject.Hounds;

namespace MantisProject.Sites;

internal static partial class All
{
    /// <summary>The broken spout on the inland road, and what listens there. Hounds.</summary>
    private static readonly Site Listener = new("nozuchi")
    {
        Reach = 270, Solids = NozuchiPlace.Solids, Open = NozuchiPlace.Open, Bare = NozuchiPlace.Bare, Tick = Hounds.Nozuchi.Step, Forget = Hounds.Nozuchi.Forget, Handles = NozuchiPlace.Handles, Draw = NozuchiPlace.Draw, Stage = NozuchiPlace.Stage,
    };
}
