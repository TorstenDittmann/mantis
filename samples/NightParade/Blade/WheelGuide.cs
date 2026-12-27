using System.Numerics;
using Mantis.Core;
using Mantis.Game;
using static MantisProject.Exact;

namespace MantisProject.Blade;

/// <summary>Somebody on the pass road when the wheel comes. "up" fells it and puts it up again, "out" cuts what lies there, "aside" steps off the road, "steps" only gets out of its way and cuts, "none" stands there.</summary>
internal sealed class WheelGuide(string how, float skill = .9f, int seed = 1)
{
    private readonly SeededRandom _dice = new(seed, 73); private bool _held, _parries; private Rolls _was; private int _cut, _side; private double _look, _pitch;
    private double Aim(Hunter h, Vector3 at) { double most = Show.Stage != null ? .05 : .10, share = Show.Stage != null ? .10 : .18; var to = at - h.Eyes; double turn = Math.IEEERemainder(Math.Atan2(-to.X, -to.Z) - h.Yaw, Math.Tau); _look = -Math.Clamp(turn * share, -most, most); _pitch = Math.Clamp((Math.Atan2(to.Y, Math.Sqrt(to.X * to.X + to.Z * to.Z)) - h.Pitch) * share, -most, most); return Math.Abs(turn); }
    public PlayerCommand Press(ProjectGame w)
    {
        var h = w.Hunter; var m = Nights.Of(w).Wheel; (_look, _pitch) = (0, 0); double x = 0, y = 0; PlayerButtons press = 0, hold = 0; if (h.Act == Act.Down || !m.Stands) return default; if (_cut > 0) _cut--; float far = Far(h.Feet, m.Feet);
        if (m.Mood == Rolls.Comes && _was != Rolls.Comes) { _parries = how is not ("steps" or "aside" or "none") && _dice.Chance(skill); _side = _dice.Chance(.5f) ? 1 : -1; } _was = m.Mood; double off = Aim(h, m.Pose.Hub); float s = Hounds.Roadside.Along(Hounds.Roadside.Pass, h.Feet).S, soon = m.Speed > 1 ? (far - .9f) / m.Speed * 60 : 999;
        void To(Vector3 at) { var d = Flat(at - h.Feet); if (Length(d) < .5f) return; var u = Unit(d); (x, y) = (Dot(u, Right(h.Ahead)), Dot(u, h.Ahead)); }
        if (how == "aside") To(Hounds.Roadside.On(Hounds.Roadside.Pass, s, 5.2f));
        else if (how == "none") { }
        else if (m.Mood == Rolls.Comes) { if (_parries) { if (soon < 6) hold |= PlayerButtons.Aim; } else if (soon < 45 && Dot(Unit(Flat(h.Feet - m.Feet)), m.Ahead) > .5f) x = _side; }
        else if (m.Mood is Rolls.Passes or Rolls.Turns) { if (far > 1.7f) y = 1; if (far < 2.5f && off < .5 && _cut == 0) { press = PlayerButtons.Fire; _cut = 30; } }
        else if (m.Mood == Rolls.Lies && m.Ticks > (Show.Stage != null ? 200 : 60)) { if (far > 1.35f) y = .6; if (how == "out") { if (off < .3 && _cut == 0) { press = PlayerButtons.Fire; _cut = 40; } } else if (m.Ticks > (Show.Stage != null ? 620 : 60) && w.Offer?.Id == "wheel" && w.Tick % 20 == 0) press = PlayerButtons.Interact; }
        var pressed = _held ? 0 : press; _held = press != 0; return new(MoveX: x, MoveY: y, LookX: _look, LookY: _pitch, Held: press | hold, Pressed: pressed);
    }
}
