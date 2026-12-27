using System.Numerics;
using Mantis.Core;
using MantisProject.Great;
using MantisProject.Homes;
using MantisProject.Island;
using static MantisProject.Exact;

namespace MantisProject.Sounds;

/// <summary>
/// What a place says of itself while nothing happens, so that one knows with closed eyes where one stands. In the monastery it is the wind: the tall
/// fans turn on their poles, and the bell answers if somebody has given it back its tongue. On the driftwood shore the surf knocks logs together.
/// The wheel that stands still drips into its pond, the ice of the harp tightens in the cold, and in the inn of Momiji somebody is awake for a long time.
/// </summary>
internal sealed class Resting
{
    public readonly List<(string Cue, Vector3 At, float Strength)> Now = []; private SeededRandom _dice = new(61, 5); private int _wait, _more, _bell; private Vector3 _at;
    /// <summary>How near the monastery and the open shore are, from 0 to 1. Up there and out there fewer crickets sing.</summary>
    public float Wind { get; private set; }
    public float Surf { get; private set; }

    public void Reset() { Now.Clear(); _dice = new(61, 5); (_wait, _more, _bell, _at, Wind, Surf) = (240, 0, 600, default, 0, 0); }

    private static float Near(ProjectGame w, Vector3 at, float full, float gone) => 1 - Easing.Smooth((Far(w.Hunter.Feet, at) - full) / (gone - full));

    public void Tick(ProjectGame w, Vector3 sea)
    {
        Now.Clear(); (Wind, Surf) = (Near(w, LongWind.Home.At, 34, 70), Near(w, Isle.Of("northshore").At, 30, 90)); if (w.Rival != null || w.Hushed > .3f) return;
        if (Wind > .1f && Repairs.Rings(w) && --_bell <= 0) { _bell = _dice.Next(900, 2100); Now.Add(("eaves-stirs", Repairs.Bell, _dice.Range(.5f, 1))); }
        if (_wait-- > 0) return; _wait = 60;
        if (Wind > .1f) { var fan = LongYard.Tall[_dice.Next(0, 3)]; _wait = _dice.Next(260, 620); Now.Add(("fan-stirs", LongWind.Home.On(fan.X, LongYard.TallY, fan.Z), _dice.Range(.45f, 1))); }
        else if (Surf > .1f && sea != default)
        {
            // A wave lifts them, and they fall against each other two or three times.
            if (_more <= 0) { _more = _dice.Next(2, 5); var side = Unit(Flat(sea - w.Hunter.Feet)); _at = w.Hunter.Feet + side * MathF.Min(16, Far(sea, w.Hunter.Feet)) + Right(side) * _dice.Range(-9, 9); }
            Now.Add(("drift-knocks", _at, _dice.Range(.4f, 1))); _wait = --_more > 0 ? _dice.Next(18, 55) : _dice.Next(280, 640);
        }
        else if (Far(w.Hunter.Feet, Watermill.Hub) < 60 && !Watermill.Turns(w))
        {
            if (_more-- <= 0) { _more = _dice.Next(6, 14); Now.Add(("wheel-stands", Watermill.Hub, _dice.Range(.5f, 1))); }
            Now.Add(("wheel-drips", Watermill.Hub + new Vector3(_dice.Range(-1, 1), -1.4f, _dice.Range(-1, 1)), _dice.Range(.5f, 1))); _wait = _dice.Next(35, 170);
        }
        else if (Skies.Air.Dark(w) && Far(w.Hunter.Feet, Isle.Of("icefall").At) < 40) { _wait = _dice.Next(420, 1100); Now.Add(("ice-tightens", Isle.Of("icefall").At + new Vector3(_dice.Range(-9, 9), _dice.Range(3, 9), -14.6f), _dice.Range(.4f, 1))); }
        else if (w.Hour is > 19.5f or < 1.5f && Far(w.Hunter.Feet, Isle.Of("momiji").At) < 45 && w.Fact("hunt.wake") != "wake")
        {
            // Two cups, a door, somebody laughs. It comes always from the same house.
            _wait = _dice.Next(200, 700); Now.Add((_dice.Next(0, 10) switch { < 5 => "inn-cup", < 8 => "inn-door", _ => "inn-laughs" }, Homes.Momiji.On(Street.Wake + 7, 5.5f) + new Vector3(0, 1.2f, 0), _dice.Range(.5f, 1)));
        }
    }

    /// <param name="at">Plays a recording at a point: name, where, volume, near, far.</param>
    public void Loops(ProjectGame w, Vector3 sea, Action<string, Vector3, float, float, float> at)
    {
        if (Surf > .02f && sea != default) { var side = Unit(Flat(sea - w.Hunter.Feet)); at("bed_rocks", w.Hunter.Feet + side * MathF.Min(14, Far(sea, w.Hunter.Feet)), .6f * Surf, 9, 120); }
    }
}
