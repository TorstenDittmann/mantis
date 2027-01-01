using MantisProject.Blade;

namespace MantisProject.Sites;

internal static partial class All
{
    /// <summary>The stones in the wind, below the east rim of the monastery. Blade. They stand in the land itself. windstones:rim@hour, :tip, :first and :last stand on them, with :taken, :bound or :none for what the hands have learnt.</summary>
    private static readonly Site WindStonesSite = new("windstones")
    {
        At = () => WindStones.Middle, Reach = 420, Dig = WindStones.Dig, Open = p => WindStones.From(p) < 2.2f, Bare = p => WindStones.From(p) < .4f, Tick = WindStones.Tick, Handles = WindStones.Handles, Draw = WindStones.Draw, Parts = WindStones.Parts, Stage = WindStones.Stage,
    };
}
