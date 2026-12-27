using System.Numerics;
using Mantis.Core;
using Mantis.Game;
using static MantisProject.Exact;

namespace MantisProject.Blade;

/// <summary>Somebody who meets the three. "past" goes round them and does not take the eyes off them, "turn" shows them the back, "win" beats the blade aside twice, "kill" strikes, "dark" cuts the lantern and stands still, "rice" shares, "draw" raises the blade and waits.</summary>
internal sealed class AskGuide(string how, float skill = .9f, int seed = 1)
{
    private readonly SeededRandom _dice = new(seed, 77); private bool _held, _parries, _off; private int _seen = -1, _cut, _wait; private double _look, _pitch; private float _s = -1;
    private double Aim(Hunter h, Vector3 at) { double most = Show.Stage != null ? .05 : .10, share = Show.Stage != null ? .10 : .18; var to = at - h.Eyes; double turn = Math.IEEERemainder(Math.Atan2(-to.X, -to.Z) - h.Yaw, Math.Tau); _look = -Math.Clamp(turn * share, -most, most); _pitch = Math.Clamp((Math.Atan2(to.Y, Math.Sqrt(to.X * to.X + to.Z * to.Z)) - h.Pitch) * share, -most, most); return Math.Abs(turn); }
    public PlayerCommand Press(ProjectGame w)
    {
        var h = w.Hunter; var t = Nights.Of(w).Three; (_look, _pitch) = (0, 0); double x = 0, y = 0; PlayerButtons press = 0, hold = 0; if (h.Act == Act.Down || t.Mood == Asks.Away) return default; if (_cut > 0) _cut--; var one = t.Men[0]; float far = Far(h.Feet, one.Feet); var (s, side) = Hounds.Roadside.Along(t.Road, h.Feet); if (_s < 0) _s = s;
        void To(Vector3 at, float fast = 1) { var d = Flat(at - h.Feet); if (Length(d) < .3f) return; var u = Scale(Unit(d), fast); (x, y) = (Dot(u, Right(h.Ahead)), Dot(u, h.Ahead)); }
        void Cuts(Vector3 at, float reach) { if (Aim(h, at) < .4 && Far(h.Feet, at) < reach && _cut == 0) { press = PlayerButtons.Fire; _cut = 34; } }
        void Parries() { foreach (var m in t.Men) if (m.Strikes) { int key = m.Age - m.Ticks; if (key != _seen) { _seen = key; _parries = _dice.Chance(skill); } Aim(h, m.Heart); int left = m.Now.Winds + 3 - m.Ticks; if (m.Feints ? !_parries && left is <= 5 and > 0 : _parries && left is <= 5 and > -14) hold |= PlayerButtons.Aim; } }
        switch (t.Mood)
        {
            case Asks.Waits: Aim(h, one.Heart); if (far > 3.2f) y = .8; break;
            case Asks.Asks or Asks.Lets or Asks.Ready:
                if (how == "past" || t.Mood == Asks.Lets) { Aim(h, one.Heart); if (t.Ticks > 120 || t.Mood == Asks.Lets) { bool beyond = (s - _s) > 3.4f; To(Hounds.Roadside.On(t.Road, s + 3, beyond ? 0 : 2.6f), .8f); } }
                else if (how == "turn") { if (t.Ticks < 110) Aim(h, one.Heart); else { Aim(h, Hounds.Roadside.On(t.Road, s - 6) with { Y = h.Eyes.Y }); y = .5; } }
                else if (how == "rice") { if (t.Ticks < 200) Aim(h, one.Heart); else { Aim(h, w.Offer?.Id == "three.rice" ? w.Offer.At : one.Feet + new Vector3(0, 1.1f, 0)); if (far > 2.2f) y = .6; if (w.Offer?.Id == "three.rice" && w.Tick % 20 == 0) press = PlayerButtons.Interact; } }
                else if (t.Ticks > 130 || t.Mood == Asks.Ready) { if (how == "dark") { var l = t.Men[1].Paper; if (Far(h.Feet, l) > 1.5f) To(l); Cuts(l, 2.1f); } else { Aim(h, one.Heart); if (t.Mood == Asks.Asks || _wait++ < 200) hold |= PlayerButtons.Aim; else { if (far > 1.7f) y = .8; Cuts(one.Heart, 2.1f); } } } else Aim(h, one.Heart); break;
            case Asks.Fights:
                if (how == "dark" && !t.Lit) { if (h.Lamp.Lit && h.Lamp.Yours) { if (!_off) press = HandLamp.Key; _off = !_off; break; } if (t.Ticks < 170 && h.Feet is var f) To(f + Scale(Unit(Flat(h.Feet - one.Feet)), 3), .5f); Parries(); break; }
                if (how == "dark") { var l = t.Men[1].Paper; Parries(); if (hold == 0) { if (Far(h.Feet, l) > 1.5f) To(l, .8f); Cuts(l, 2.1f); } break; }
                Aim(h, one.Heart); if (how is "kill" or "draw") { bool danger = false; foreach (var m in t.Men) if (m.Strikes) danger = true; if (danger) Parries(); else { if (far > 1.6f) y = .8; Cuts(one.Heart, 2.2f); } } else { if (far > 3.2f) y = .5; else if (far < 1.9f) y = -.4; Parries(); } break;
            case Asks.Shares: Aim(h, t.Cloth); if (t.Ticks > 420 && w.Offer?.Id == "three.fourth" && w.Tick % 20 == 0) press = PlayerButtons.Interact; if (t.Ticks > 460) { Aim(h, Hounds.Roadside.On(t.Road, s + 6) with { Y = h.Eyes.Y }); y = .8; } break;
            default: Aim(h, one.Lies ? one.Feet : one.Heart); if (t.Ticks > 420) { Aim(h, Hounds.Roadside.On(t.Road, s + 6) with { Y = h.Eyes.Y }); y = .8; } break;
        }
        var pressed = _held ? 0 : press; _held = press != 0; return new(MoveX: x, MoveY: y, LookX: _look, LookY: _pitch, Held: press | hold, Pressed: pressed);
    }
}
