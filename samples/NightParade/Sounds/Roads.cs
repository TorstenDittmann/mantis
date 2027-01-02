using System.Numerics;
using Mantis.Core;
using MantisProject.Folk;
using static MantisProject.Exact;

namespace MantisProject.Sounds;

/// <summary>
/// Those who are on the way by day, as one hears them on the road: their steps in the rhythm in which their feet move, the bell and the breath of the runner,
/// the straps under the salt, the staff of the pilgrim, the goat, the oil and the wood, and the widow who counts. The runner is heard long before he is seen, everybody else only when they are close.
/// </summary>
internal sealed class Roads
{
    public readonly List<(string Cue, Vector3 At, float Strength)> Now = [];
    /// <summary>What Ine says to herself on the way, always further. Whoever walks beside her hears it, and it stops when anybody speaks.</summary>
    internal static readonly string[] Counts =
    [
        "“Forty-one. Forty-two. Forty-three. Forty-four.”", "“Forty-five. Forty-six. Forty-seven. Forty-eight.”", "“Forty-nine. Fifty. Fifty-one. Fifty-two.”",
        "“Fifty-three. Fifty-four. Fifty-five. Fifty-six.”", "“Fifty-seven. Fifty-eight. Fifty-nine. Sixty.”",
    ];
    private readonly float[] _gone = new float[Travellers.All.Length]; private float _runs; private int _count, _waits, _rips, _bleats = 200, _again; private SeededRandom _dice = new(71, 3);

    public void Reset() { Now.Clear(); Array.Clear(_gone); (_runs, _count, _waits, _rips, _bleats, _again, _dice) = (0, 0, 0, 0, 200, 0, new(71, 3)); }

    public void Tick(ProjectGame w)
    {
        Now.Clear(); if (_waits > 0) _waits--; float runs = 0;
        for (int i = 0; i < _gone.Length; i++)
        {
            string id = Travellers.All[i].Id; var a = Travellers.Of(w, id); if (!a.There) continue; float near = Far(a.Feet, w.Hunter.Feet), moved = Length(Flat(a.Feet - a.Was)); if (near > 100 || moved > .3f) continue;
            // As long as the drawing makes them, see Crowd in Folk/People.cs: a double step is four fifths of a metre, and whoever hurries takes longer ones.
            float quick = moved * 60, two = .82f * (1 + Math.Clamp((quick - 1.3f) * .5f, 0, quick > 3.2f ? 1.5f : .8f)), before = _gone[i]; _gone[i] += moved / two; bool runner = id == "matahachi"; if (runner) runs = Math.Clamp(quick / 4, 0, 1); if (quick < .2f) continue;
            if ((int)(before * 2) != (int)(_gone[i] * 2) && near < (runner ? 40 : 16)) Now.Add((runner ? "runner-foot" : "road-foot", a.Feet, 1));
            if ((int)before == (int)_gone[i]) continue;
            if (runner) Now.Add(("runner-bell", a.Feet + new Vector3(0, .95f, 0), quick > 2 ? 1 : .6f)); else if (id == "tazu" && near < 14) Now.Add(("salt-straps", a.Feet + new Vector3(0, 1.25f, 0), 1));
            // The pilgrim rings at every second step so that nobody is startled. The tubs of the oil seller swing against his step and the pole bends, and under the wood the frame gives.
            else if (id == "palmer" && near < 60) Now.Add(("staff-rings", a.Feet + new Vector3(0, 1.3f, 0), quick > .6f ? 1 : .6f)); else if (id == "woodman" && near < 16) Now.Add(("frame-creaks", a.Feet + new Vector3(0, 1.3f, 0), 1));
            else if (id == "oilman" && near < 30) { Now.Add(("pole-creaks", a.Feet + new Vector3(0, 1.4f, 0), 1)); if (((int)_gone[i] & 1) == 0) Now.Add(("tub-knocks", a.Feet + Scale(a.Ahead, ((int)_gone[i] & 2) == 0 ? .9f : -.9f) + new Vector3(0, .5f, 0), 1)); }
        }
        _runs += (runs - _runs) * .03f;
        // The goat says something when it has to go on, and while it eats one hears the grass.
        if (Travellers.Of(w, "goatgirl") is { There: true, Goat: { } goat } girl && Far(goat.Feet, w.Hunter.Feet) < 60)
        {
            if (girl.Eats is > 0 and < 370 && --_rips <= 0) { _rips = _dice.Next(5, 9) is var chews && _dice.Next(0, 3) == 0 ? 20 * chews : _dice.Next(42, 70); Now.Add(("goat-rips", goat.Feet + new Vector3(0, .1f, 0), _dice.Range(.7f, 1))); }
            if (--_bleats <= 0) { _bleats = _again > 0 ? _dice.Next(70, 130) : _dice.Next(900, 2100); _again = _again > 0 ? 0 : _dice.Next(0, 3) == 0 ? 1 : 0; if (girl.Eats <= 0 && w.VoiceTicks <= 0) Now.Add(("goat-bleats", goat.Feet + new Vector3(0, .7f, 0), _dice.Range(.7f, 1))); }
        }
        var ine = Travellers.Of(w, "ine"); bool counts = ine.There && ine.Pace > .5f && w.VoiceTicks <= 0 && Far(ine.Feet, w.Hunter.Feet) < 14;
        if (!counts) _waits = Math.Max(_waits, 100); else if (_waits == 0) { Now.Add((Voices.Family(Counts[_count]), ine.Mouth, .5f)); _count = (_count + 1) % Counts.Length; _waits = 330; }
    }

    public void Loops(ProjectGame w, Action<string, Vector3, float, float, float> at) { var a = Travellers.Of(w, "matahachi"); if (a.There && _runs > .05f && !(a.Text != "" && w.VoiceTicks > 0)) at("runner_breath", a.Mouth, .55f * _runs, 1.8f, 30); }
}
