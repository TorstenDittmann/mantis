using System.Numerics;
using Mantis.Game;
using static MantisProject.Exact;

namespace MantisProject.Blade;

/// <summary>Somebody who runs to the edge and goes from stone to stone across <see cref="WindStones"/>, and looks where to go down.</summary>
internal sealed class LeapGuide
{
    private bool _was, _held, _began; private float _high; private int _ticks;
    /// <summary>The stone that comes next, how often this one was in the air and at an edge, and what every landing was like.</summary>
    public int On { get; private set; } = -1; public int Leaps { get; private set; } public int Grips { get; private set; } public string Way { get; private set; } = "";

    public PlayerCommand Press(ProjectGame w)
    {
        var h = w.Hunter; if (!_began) { _began = true; for (int i = 0; i < 3; i++) if (Far(h.Feet, WindStones.Spot(i)) < 1.5f) On = i + 1; }
        if (h.Leaping && !_was) { Leaps++; _high = h.Feet.Y; } if (h.Grips && !_held) Grips++; _held = h.Grips;
        if (_was && !h.Leaping && On is >= 0 and < 5) { Way += $" {_high - h.Feet.Y:0.0}m/{h.Health:0}"; if (MathF.Abs(h.Feet.Y - WindStones.Spot(On).Y) < 1 && Far(h.Feet, WindStones.Spot(On)) < 3.6f) On++; } _was = h.Leaping;
        if (On >= 5) return default; if (On < 0 && Far(h.Feet, WindStones.Spot(-1)) < 1.2f) On = 0; _ticks++;
        var to = WindStones.Spot(On) - h.Feet; double yaw = Math.IEEERemainder(Math.Atan2(-to.X, -to.Z) - h.Yaw, Math.Tau), pitch = Math.Clamp(Math.Atan2(to.Y - 1.6f, Length(Flat(to))), -.6, .1) - h.Pitch; bool runs = Math.Abs(yaw) < .25;
        var edge = h.Feet + Scale(h.Ahead, .9f); bool jump = runs && On >= 0 && !h.Leaping && Ground.Floor(edge) < h.Feet.Y - 1.2f && _ticks % 3 == 0;
        return new(MoveY: h.Leaping ? Length(Flat(to)) < 2.4f ? -1 : 1 : runs ? 1 : 0, LookX: -Math.Clamp(yaw * .2, -.08, .08), LookY: Math.Clamp(pitch * .05, -.02, .02), Held: PlayerButtons.Sprint | (jump ? PlayerButtons.Jump : 0), Pressed: jump ? PlayerButtons.Jump : 0);
    }
}
