using System.Numerics;
using MantisProject.Folk;
using static MantisProject.Exact;

namespace MantisProject.Sounds;

/// <summary>
/// Those who are on the way by day, as one hears them on the road: their steps in the rhythm in which their feet move, the bell and the breath of the runner,
/// the straps under the salt, and the widow who counts. The runner is heard long before he is seen, everybody else only when they are close.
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
    private readonly float[] _gone = new float[Travellers.All.Length]; private float _runs; private int _count, _waits;

    public void Reset() { Now.Clear(); Array.Clear(_gone); (_runs, _count, _waits) = (0, 0, 0); }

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
        }
        _runs += (runs - _runs) * .03f;
        var ine = Travellers.Of(w, "ine"); bool counts = ine.There && ine.Pace > .5f && w.VoiceTicks <= 0 && Far(ine.Feet, w.Hunter.Feet) < 14;
        if (!counts) _waits = Math.Max(_waits, 100); else if (_waits == 0) { Now.Add((Voices.Family(Counts[_count]), ine.Mouth, .5f)); _count = (_count + 1) % Counts.Length; _waits = 330; }
    }

    public void Loops(ProjectGame w, Action<string, Vector3, float, float, float> at) { var a = Travellers.Of(w, "matahachi"); if (a.There && _runs > .05f && !(a.Text != "" && w.VoiceTicks > 0)) at("runner_breath", a.Mouth, .55f * _runs, 1.8f, 30); }
}
