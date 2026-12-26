using System.Numerics;
using Mantis.Core;
using MantisProject.Coast;
using static MantisProject.Exact;

namespace MantisProject.Sounds;

/// <summary>
/// The narrows of Amagaura: gulls that mew over the red gate from first light until the lamps, the sea at the two tied rocks and the straw rope between
/// them, and the cave under the hill, into which neither wind nor rain comes.
/// </summary>
internal sealed class Narrows
{
    public readonly List<(string Cue, Vector3 At, float Strength)> Now = []; private SeededRandom _dice = new(83, 2); private int _gull = 200, _answers, _gives = 300; private Vector3 _bird;
    /// <summary>How far one is inside the hill, from 0 to 1.</summary>
    public float Cave { get; private set; }

    public void Reset() { Now.Clear(); _dice = new(83, 2); (_gull, _answers, _gives, Cave) = (200, 0, 300, 0); }

    public void Tick(ProjectGame w)
    {
        Now.Clear(); Cave += Math.Clamp((Coast.Cave.Within(w.Hunter.Eyes) ? 1 : 0) - Cave, -.02f, .02f); if (w.Rival != null) return;
        // The hours in which one sees them. One calls, and mostly another one or two answer it from somewhere else in the ring. In hard rain they sit.
        if (w.Hour is > 5.2f and < 18.4f && Far(w.Hunter.Feet, DryStep.Middle) < 320 && --_gull <= 0)
        {
            var (s, c) = SinCos(_dice.Range(0, 6.283f)); float wide = _dice.Range(17, 34); bool first = _answers <= 0; if (first) _answers = _dice.Next(1, 5); _answers--;
            _bird = DryStep.Middle + new Vector3(22 + wide * s, _dice.Range(9, 21), 34 + wide * c); _gull = _answers > 0 ? _dice.Next(40, 130) : _dice.Next(500, 1500);
            float rain = Skies.Air.Over(w, _bird).Rain; if (rain < .6f) Now.Add(("gull", _bird, (first ? 1 : _dice.Range(.45f, .85f)) * (1 - rain)));
        }
        if (Far(w.Hunter.Feet, Wedded.Middle) < 60 && --_gives <= 0) { _gives = _dice.Next(330, 860); Now.Add(("rope-wet", Wedded.Middle + new Vector3(0, 3, 0), _dice.Range(.35f, .7f))); }
    }

    /// <param name="bed">Plays a recording around the player.</param>
    /// <param name="at">Plays one at a point: name, where, volume, near, far.</param>
    public void Loops(ProjectGame w, Action<string, float> bed, Action<string, Vector3, float, float, float> at)
    {
        if (Cave > .01f) bed("bed_cave", .9f * Cave); if (Mine.Of(w).Aboard) at("bed_hull", w.Hunter.Feet, .30f + .45f * Cave, 2.5f, 20);
        if (Far(w.Hunter.Feet, Wedded.Middle) < 110) at("bed_rocks", Wedded.Middle, .55f, 7, 100);
    }
}
