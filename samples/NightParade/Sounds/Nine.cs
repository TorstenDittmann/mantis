using System.Numerics;
using Mantis.Core;
using MantisProject.Homes;
using static MantisProject.Exact;

namespace MantisProject.Sounds;

/// <summary>
/// The nine of the monastery and the one on the roof. As long as it is there they whisper, and stop when somebody comes near, and nobody prays. Afterwards the yard says
/// how it ended. Killed: one broom, slowly, and nobody who answers it. Bound: two brooms in one beat and six men who wait. Settled: everybody is of two minds, aloud.
/// Where they stand and when they come out is in Folk/Argued.cs and Homes/LongWind.cs.
/// </summary>
internal sealed class Nine
{
    private const float Out = 5.6f, In = 17.6f;
    public readonly List<(string Cue, Vector3 At, float Strength)> Now = [];
    private SeededRandom _dice = new(67, 9); private int _tick, _beat, _beats, _next, _turn; private float _sutra; private bool _here, _open;

    public void Reset() { Now.Clear(); _dice = new(67, 9); (_tick, _beat, _beats, _next, _turn, _sutra, _here, _open) = (0, 60, 0, 90, 0, 0, false, false); }

    private static Vector3 Yard(float x, float z, float up) => LongWind.Home.On(x, up, z);

    public void Tick(ProjectGame w)
    {
        Now.Clear(); if (_tick++ % 60 == 0) _here = Far(w.Hunter.Feet, LongWind.Home.At) < 150; if (w.Rival != null) return;
        bool over = w.Fact("hunt.tengu") is "killed" or "bound" or "settled"; string end = Folk.Answers.How(w, "tengu"); Prays(w, over);
        if (!_here || w.Hour is < Out or > In || --_next > 0) return;
        if (!over) Whisper(w); else if (end == "") return; else if (end == "killed") { if (LongWind.Sweeps(w, 7) is { } one) Now.Add(("broom", one, _dice.Range(.35f, .55f))); _next = _dice.Next(0, 5) == 0 ? _dice.Next(600, 1300) : _dice.Next(170, 230); }
        else if (end == "bound") { float same = _dice.Range(.8f, .95f); if (LongWind.Sweeps(w, 0) is { } one) Now.Add(("broom", one, same)); if (LongWind.Sweeps(w, 6) is { } other) Now.Add(("broom", other, same)); _next = 96; }
        else Argue();
    }

    /// <summary>At dusk on the mats in the yard, and before it gets light behind the wall of the hall, one of them strikes the wooden fish: slowly, faster, and then as even as a heart, until the breath of the others is at its end.</summary>
    private void Prays(ProjectGame w, bool over)
    {
        bool dusk = w.Hour is > 19.5f and < 20.5f, early = w.Hour is > 3.8f and < Out, prays = _here && over && (dusk || early); if (prays) _open = dusk;
        _sutra += Math.Clamp((prays && _beats is > 0 and < 40 ? 1 : 0) - _sutra, -.006f, .003f); if (!prays || --_beat > 0) return;
        if (_beats <= 0) _beats = 46; int done = 46 - _beats; bool last = --_beats == 0;
        Now.Add(("wooden-fish", _open ? LongWind.Mat(1) + new Vector3(0, .3f, 0) : Yard(0, 0, 1.2f), last ? 1.15f : .7f + .3f * _dice.Value())); _beat = last ? _dice.Next(500, 1100) : (int)MathF.Max(41, 96 - 6 * done);
    }

    private void Whisper(ProjectGame w)
    {
        // Whoever comes nearer than this is somebody, and somebody is not told.
        var at = (_turn++ / 3 & 1) == 0 ? Yard(-3.5f, 14.2f, 1.5f) : Yard(4.3f, 11.6f, 1.5f); bool pause = _turn % 3 == 0;
        if (Far(at, w.Hunter.Feet) > 7.5f) Now.Add(("monk-whisper", at + new Vector3(_turn % 2 * .8f, 0, 0), _dice.Range(.7f, 1))); _next = pause ? _dice.Next(200, 420) : _dice.Next(105, 150);
    }

    private void Argue()
    {
        // Four places, and in each of them two who do not wait until the other has finished.
        int place = _turn % 4, man = _turn / 4 & 1; _turn++; var at = place switch { 0 => Yard(-3.3f, 15, 1.55f), 1 => Yard(3.7f, 14.2f, 1.55f), 2 => Yard(.3f, 8.6f, 1.5f), _ => .5f * (LongWind.Mat(5) + LongWind.Mat(6)) + new Vector3(0, .8f, 0) };
        Now.Add((man == 0 ? "argue-high" : "argue-low", at + new Vector3(man == 0 ? -.5f : .5f, 0, 0), _dice.Range(.65f, 1))); _next = _turn % 17 == 0 ? _dice.Next(280, 620) : 52;
        // Two have brooms and have begun on the same stones from both sides.
        if (_turn % 2 == 0) Now.Add(("broom", Yard(man == 0 ? -.6f : 1.2f, 8.6f, .1f), _dice.Range(.7f, 1)));
    }

    /// <param name="at">Plays a recording at a point: name, where, volume, near, far.</param>
    public void Loops(Action<string, Vector3, float, float, float> at)
    {
        if (_sutra < .01f) return; if (_open) at("bed_sutra_open", LongWind.Mat(6), .8f * _sutra, 9, 130); else at("bed_sutra", Yard(0, 0, 1.4f), .75f * _sutra, 14, 130);
    }
}
