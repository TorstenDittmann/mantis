using System.Numerics;
using Mantis.Core;
using Mantis.Game;
using static MantisProject.Exact;

namespace MantisProject.Blade;

/// <summary>Deep water. Whoever leaps, falls or is thrown into the sea or the lagoon goes under, and comes to himself where he last stood. Feet never stay on the bottom of the sea: <see cref="Ground.Walk"/> does not let them take a step there.</summary>
internal sealed partial class Hunter
{
    private const int Fades = 34, Below = 30, Clears = 60;
    private Vector3? _ashore; private int _sinks = -1;
    /// <summary>How dark it is in front of the eyes under water, from 0 to 1.</summary>
    public float Lid => _sinks < 0 ? 0 : Easing.Smooth(Math.Clamp(_sinks < Fades + Below ? _sinks / (float)Fades : 1 - (_sinks - Fades - Below) / (float)Clears, 0, 1));

    /// <summary>True while the water has you.</summary>
    private bool Overboard()
    {
        // Whoever has the long breath swims, wherever a place tells of its water.
        if (Deck != null || Seated || Swims || _sinks < 0 && Hands.Has(game, "breath") && MantisProject.Blade.Deep.Level(game, Feet) != null) { _sinks = -1; return false; }
        if (_sinks < 0)
        {
            if (!Ground.Deep(Feet)) { if (_air < 0 && _grips < 0 && Act == Act.Ready) _ashore = Feet; return false; }
            // In the air above it one only falls.
            if (_air >= 0 && Feet.Y > Isle.Sea - .5f && Feet.Y > Ground.Floor(Feet) + .1f) return false;
            (_sinks, _air, _grips, Guarding, _dodge, _wantStep) = (0, -1, -1, false, 0, 0); _push = _slide = default; Bow.Drop(); game.Cue("splash", Feet, 1.4f); Noise = 1;
        }
        _sinks++; if (_sinks < Fades + Below) { Eye = Mix(Eye, .9f, .1f); Wind = MathF.Max(0, Wind - .08f); return true; }
        if (_sinks == Fades + Below)
        {
            // Whoever opens a game in which he already lies there has no last place, and wakes up on the nearest road.
            Feet = FeetBefore = _ashore ?? Ground.On(Isle.Beds.SelectMany(b => b).Where(p => !Ground.Deep(Ground.On(p))).MinBy(p => Far(p, Feet)));
            Go(Act.Thrown); Ticks = Flies + Lies / 2; Eye = EyeBefore = .36f; Wet = 1; Guard = MathF.Min(Guard, 30); game.Cue("splash", Feet, .5f); game.Cue("cloth", Feet, .8f);
        }
        if (_sinks > Fades + Below + Clears) _sinks = -1; return false;
    }
}
