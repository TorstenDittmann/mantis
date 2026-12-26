using MantisProject.Blade;

namespace MantisProject.Sites;

internal static partial class All
{
    /// <summary>The saddle in the wind, north of the shut gate. Blade. saddle@hour stands at its east end with the guard of the lord, saddle:road at the gate, saddle:man in his lee, saddle:before and saddle:last (two gusts are over) in front of him, saddle:west beyond it, with :held when he has let go, and :taken, :bound or :none for how one has the guard.</summary>
    private static readonly Site Saddle_ = new("saddle")
    {
        At = () => Saddle.Middle, Reach = 130, Dig = Saddle.Dig, Open = Saddle.Open, Bare = Saddle.Bare, Solids = Saddle.Solids, Tick = Saddle.Tick, Forget = Saddle.Forget, Handles = Saddle.Handles, Draw = Saddle.Draw, Parts = Saddle.Parts, Stage = Saddle.Stage,
    };
}
