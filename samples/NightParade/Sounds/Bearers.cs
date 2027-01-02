using System.Numerics;
using Mantis.Core;
using MantisProject.Island;
using static MantisProject.Exact;

namespace MantisProject.Sounds;

/// <summary>
/// The first seconds of the game. Four men put the litter down harder than they wanted to, and run. One of them loses a sandal on the ninth step,
/// and from there on every second step of his is a bare foot. His strip hangs on the board in Momiji: one sandal, left.
/// </summary>
internal sealed class Bearers
{
    private const int Down = 92, Last = 460;
    public readonly List<(string Cue, Vector3 At, float Strength)> Now = [];
    private SeededRandom _dice = new(5, 77); private int _since = -1; private Vector3 _from, _way; private readonly int[] _next = new int[4], _steps = new int[4]; private readonly float[] _far = new float[4];

    public void Reset() { Now.Clear(); _dice = new(5, 77); _since = -1; }

    public void Tick(ProjectGame w)
    {
        Now.Clear(); if (_since < 0) { if (w.Chapter != Chapter.Litter || !w.Told.Any(t => t.StartsWith("says") && t.Contains("a bearer"))) return; _since = 0; _from = w.Hunter.Feet; _way = Unit(Flat(_from - w.Ape.Feet)); }
        if (++_since > Last || w.Chapter != Chapter.Litter) return;
        if (_since == Down) { Now.Add(("litter-down", w.Hunter.Eyes - new Vector3(0, .8f, 0) + Scale(w.Hunter.Ahead, .5f), 1)); for (int i = 0; i < 4; i++) (_next[i], _steps[i], _far[i]) = (Down + 14 + i * 7, 0, 1.4f); }
        // Before that it is dark for a second and a half, and one learns the whole way with the ears: four men lift, and walk under it.
        if (_since == 1) Now.Add(("litter-up", w.Hunter.Eyes + new Vector3(0, .5f, 0), 1));
        if (_since < Down) for (int i = 0; i < 4; i++)
        {
            var at = Ground.On(_from + Scale(_way, i < 2 ? 1.7f : -1.7f) + Scale(Right(_way), i % 2 == 0 ? .45f : -.45f), .05f);
            if (_since == 9 + i * 2) Now.Add(("heave", at + new Vector3(0, 1.4f, 0), _dice.Range(.6f, 1)));
            // Who carries in front and who carries behind do not walk in step, or it would swing.
            int beat = _since - 30 - (i switch { 0 => 0, 3 => 3, 1 => 13, _ => 16 }); if (beat >= 0 && beat % 26 == 0) { Now.Add(("carry", at, _dice.Range(.75f, 1.05f))); if (i == 0 && beat > 0) Now.Add(("pole", w.Hunter.Eyes + new Vector3(0, .6f, 0), .7f)); }
        }
        // Why they do it: it calls a second time, and now it is on this side of the ridge.
        if (_since == Down - 40) Now.Add(("ape-before", Ground.On(_from - Scale(_way, 60), 2), .8f));
        if (_since <= Down) return;
        for (int i = 0; i < 4; i++)
        {
            if (_since < _next[i]) continue; int step = _steps[i]++; _far[i] += .95f + .12f * i; _next[i] = _since + 17 + i % 3 + (step == 9 && i == 2 ? 13 : _dice.Next(0, 2)); if (_far[i] > 34) continue;
            var side = Scale(Right(_way), (i - 1.5f) * (1 + _far[i] * .11f)); var at = Ground.On(_from + Scale(_way, _far[i]) + side, .05f);
            if (i == 2 && step == 9) Now.Add(("sandal", at, 1)); Now.Add((i == 2 && step > 9 && step % 2 == 0 ? "run-bare" : "run", at, _dice.Range(.8f, 1.1f)));
        }
    }
}
