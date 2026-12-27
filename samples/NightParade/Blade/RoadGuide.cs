using System.Numerics;
using Mantis.Core;
using Mantis.Game;
using static MantisProject.Exact;

namespace MantisProject.Blade;

/// <summary>Somebody on the road by night, for the pictures and the tests. "teach" answers all three strokes and never strikes back, then goes on. "post" does the same and then holds the blade up. "fight" strikes, "walk" goes past.</summary>
internal sealed class RoadGuide(string how, float skill = .9f, int seed = 1)
{
    private readonly SeededRandom _dice = new(seed, 71); private bool _held, _parries; private int _seen = -1, _cut; private double _look, _pitch; private float _s = -1; public bool Taught { get; private set; }
    private double Aim(Hunter h, Vector3 at) { double most = Show.Stage != null ? .03 : .09, share = Show.Stage != null ? .08 : .16; var to = at - h.Eyes; double turn = Math.IEEERemainder(Math.Atan2(-to.X, -to.Z) - h.Yaw, Math.Tau); _look = -Math.Clamp(turn * share, -most, most); _pitch = Math.Clamp((Math.Atan2(to.Y, Math.Sqrt(to.X * to.X + to.Z * to.Z)) - h.Pitch) * share, -most, most); return Math.Abs(turn); }
    public PlayerCommand Press(ProjectGame w)
    {
        var h = w.Hunter; var m = Nights.Of(w).Lost; (_look, _pitch) = (0, 0); double x = 0, y = 0; PlayerButtons press = 0, hold = 0; if (h.Act == Act.Down) return default; float far = Far(h.Feet, m.Feet); bool there = m.Stands && far < 12; if (_cut > 0) _cut--;
        if (_s < 0) _s = Hounds.Roadside.Along(Hounds.Roadside.Coast, h.Feet).S; else _s = MathF.Max(_s, Hounds.Roadside.Along(Hounds.Roadside.Coast, h.Feet).S);
        void On(float side) { var to = Hounds.Roadside.On(Hounds.Roadside.Coast, _s + 5, side); y = Aim(h, to with { Y = h.Eyes.Y - .2f }) > 1 ? .1 : .8; }
        if (m.Mood is Alone.Listens or Alone.Follows or Alone.Posted) Taught = true;
        if (how == "home" && m.Mood is Alone.Follows or Alone.Home && Far(h.Feet, Marsh.Middle) < 95) { Aim(h, m.Mood == Alone.Home ? m.Feet + new Vector3(0, 1.4f, 0) : Marsh.Middle with { Y = h.Eyes.Y - .3f }); y = m.Mood == Alone.Home ? 0 : .7; }
        else if (!there || how == "walk") On(there || m.Mood == Alone.Drills ? 4.2f : 0);
        else if (m.Mood is Alone.Listens && how == "post") { Aim(h, m.Heart); if (m.Ticks > 60) hold |= PlayerButtons.Aim; }
        else if (m.Mood is Alone.Listens or Alone.Follows or Alone.Aids && how != "fight" || m.Mood == Alone.Posted) On(0);
        else
        {
            Aim(h, m.Heart); if (m.Longs && how == "fight") { if (m.Age - m.Ticks != _seen) { _seen = m.Age - m.Ticks; _parries = _dice.Chance(skill); } if (_parries) { if (m.Ticks > 30 && far > 1.3f) (y, hold) = (1, PlayerButtons.Sprint); } else if (m.Ticks > 50) x = 1; return new(MoveX: x, MoveY: y, LookX: _look, LookY: _pitch, Held: hold); }
            bool strikes = m.Mood is Alone.Drills or Alone.Fights; int left = m.Winds_ + 2 - m.Ticks, key = m.Age - m.Ticks; if (strikes && key != _seen) { _seen = key; _parries = _dice.Chance(skill); }
            if (strikes && _parries && left is <= 4 and > -8) hold |= PlayerButtons.Aim; if (far > 2.7f) y = far > 4 ? .8 : .35; else if (far < 2.0f && how != "fight") y = -.5;
            if (how == "fight") { if (m.Open || left > 24 || m.Mood == Alone.Drills && m.Ticks < 0) { y = far > 1.8f ? .9 : 0; if (far < 2.2f && _cut == 0) { press = PlayerButtons.Fire; _cut = 32; } } else if (far < 2.4f && left < 14 && !_parries) y = -.8; }
        }
        var pressed = _held ? 0 : press; _held = press != 0; return new(MoveX: x, MoveY: y, LookX: _look, LookY: _pitch, Held: press | hold, Pressed: pressed);
    }
}
