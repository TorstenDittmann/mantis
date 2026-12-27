using System.Numerics;
using Mantis.Core;
using Mantis.Game;
using MantisProject.Homes;
using MantisProject.Yokai;
using static MantisProject.Exact;

namespace MantisProject.Sounds;

/// <summary>
/// The wheel of the mill, which one hears long before one sees it. Sixteen blades, and one of them is missing, so the wheel limps. By day the
/// stream is dry and there is no water in the sound. Whoever comes near hears it slow down and stop, and finds a wheel that stands.
/// </summary>
internal sealed class Wheel
{
    /// <summary>By day it stops before one can see it, and it begins again only when one has gone far away.</summary>
    private const float Shy = 62, Again = 120, Range = 150; private const int Missing = 5;
    public readonly List<(string Cue, Vector3 At, float Strength)> Now = [];
    private readonly SeededRandom _dice = new(41, 3); private float _turn, _speed; private int _beat = int.MinValue; private bool _seen, _asleep = true, _back; private float _risen, _swell;

    public void Reset() { Now.Clear(); (_turn, _speed, _beat, _seen, _asleep, _back, _risen, _swell) = (0, 0, int.MinValue, false, true, false, 0, 0); }

    public void Tick(ProjectGame w)
    {
        Now.Clear(); var hub = Watermill.Hub; float far = Vector3.Distance(hub, w.Hunter.Eyes); if (far > Range || w.Fact("hunt.wake") == "wake") { _asleep = true; _seen = false; return; }
        // The pond is let go: first one heave, then water that comes from everywhere, as long as it rises and as long as it stands.
        float risen = w.Foes.OfType<Kappa>().Select(k => k.Risen).DefaultIfEmpty(0).Max(); if (risen > 0 && _risen <= 0) Now.Add(("flood", MillPond.Middle with { Y = MillPond.Level }, 1));
        _swell += Math.Clamp((risen <= 0 ? 0 : risen > _risen ? 1 : risen < _risen ? .55f : .4f) - _swell, -.006f, .012f); _risen = risen;
        string how = w.Fact("hunt.mill"); bool back = Watermill.Backward(w); if (_back && !back) _speed = 0; _back = back; bool sight = Watermill.Turns(w), dry = !sight && how is not ("killed" or "bound" or "settled") && !w.Foes.Any(f => f is Kappa);
        _seen = far < Shy || _seen && far < Again; float want = sight || dry && !_seen ? 1 : 0; if (_asleep) { _asleep = false; _speed = want; }
        // It needs three blades to stop. Nothing so heavy stops at once.
        _speed = Math.Clamp(_speed + (want > _speed ? .006f : -.0034f), 0, 1); if (sight && _speed > .98f) _turn = w.Clock / 60f * Watermill.Speed * (back ? -2.6f : 1); else _turn += _speed * Watermill.Speed / 60;
        int beat = (int)MathF.Floor(_turn / MathF.Tau * Watermill.Blades + .5f); if (beat == _beat || _speed < .04f) return; bool first = _beat == int.MinValue; _beat = beat; if (first) return; int blade = (beat % Watermill.Blades + Watermill.Blades) % Watermill.Blades;
        // The ear gets used to it. Near by it must leave room for words and for whatever comes out of the pond.
        float loud = (.45f + .55f * _speed) * (.3f + .7f * Math.Clamp((far - 10) / 60, 0, 1)) * (w.Rival != null ? .7f : 1); 
        // The wrong way round every arm is bent against its grain. It groans, and it must be found with the ears while something leaps at one.
        if (back) { if (blade % 5 == 1) Now.Add(("wheel-back", hub, _dice.Range(.85f, 1))); if (blade == Missing) return; Now.Add(("wheel-blade", hub - new Vector3(0, 1.2f, 0), .55f * _dice.Range(.8f, 1))); if (blade % 4 == 0) Now.Add(("wheel-water", hub - new Vector3(0, 1.4f, 0), .6f)); return; }
        if (blade == 0) Now.Add(("wheel-axle", hub, loud * _dice.Range(.8f, 1)));
        if (blade == Missing) return; Now.Add(("wheel-blade", hub - new Vector3(0, 1.2f, 0), loud * _dice.Range(.8f, 1))); if (sight && far < 90) Now.Add(("wheel-water", hub - new Vector3(0, 1.4f, 0), loud));
    }

    public void Loops(ProjectGame w, Action<string, Vector3, float, float, float> at)
    {
        // It has no edge that one could point at. It comes from the pond, and it is already round one's feet.
        if (_swell > .01f) { var edge = Vector3.Lerp(MillPond.Middle, w.Hunter.Feet, .6f); at("bed_flood", edge with { Y = MillPond.Level + _risen }, .6f * _swell, 5, 70); }
        if (_speed > .1f && Far(w.Hunter.Feet, Watermill.Hub) < 120 && Watermill.Turns(w)) at("bed_wheel", Watermill.Hub - new Vector3(0, 1.4f, 0), .6f * _speed, 5, 90);
    }
}
