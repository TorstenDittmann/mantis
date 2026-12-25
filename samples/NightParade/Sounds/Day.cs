using System.Numerics;
using Mantis.Core;
using Mantis.Game;
using MantisProject.Island;
using MantisProject.Skies;
using static MantisProject.Exact;

namespace MantisProject.Sounds;

/// <summary>
/// The red forest between morning and evening. Every voice in it sits somewhere: a woodpecker has its tree and stays there while one walks past,
/// crows answer each other over the road, a kite turns above the fields, tits move on before one is under them. Towards the mill pond
/// they become fewer, and at the water nobody says anything until somebody has settled what lives in it.
/// </summary>
internal sealed class Day
{
    private const float Cell = 95;
    public readonly List<(string Cue, Vector3 At, float Strength)> Now = [];
    private SeededRandom _dice = new(41, 9); private int _peck, _kite, _tits, _acorn, _bulbul, _calls, _crow, _gulp; private Vector3 _perch, _other, _flock, _hop; private float _there, _hush = 1, _hops; private int _tick;

    public void Reset() { Now.Clear(); _dice = new(41, 9); (_peck, _kite, _tits, _acorn, _bulbul, _calls, _crow, _gulp, _tick) = (260, 700, 200, 150, 900, 0, 420, 500, 0); (_perch, _other, _flock, _hop) = (default, default, default, default); (_there, _hush, _hops) = (0, 1, 0); }

    /// <summary>How much of the day there is here, from 0 to 1.</summary>
    private static float Light(ProjectGame w) => Easing.Smooth((w.Hour - 5.6f) / .9f) * (1 - Easing.Smooth((w.Hour - 16.9f) / .9f)) * (1 - .9f * Air.Over(w, w.Hunter.Feet).Rain);

    /// <summary>What the birds know about the pond: nothing from 95 m on, everything at 40.</summary>
    internal static float Pond(ProjectGame w, Vector3 at) => w.Fact("hunt.mill") is "settled" or "killed" or "bound" ? 1 : Easing.Smooth((Far(at, Yokai.MillPond.Middle) - 40) / 55);

    /// <summary>The tree of the woodpecker in this part of the forest. It does not move, so one can walk by it.</summary>
    private static Vector3? Tree(Vector3 feet)
    {
        int a = (int)MathF.Floor(feet.X / Cell), b = (int)MathF.Floor(feet.Z / Cell); Vector3? best = null; float near = 85;
        for (int i = -1; i <= 1; i++) for (int j = -1; j <= 1; j++)
        {
            if (SeededNoise.At(a + i, b + j, 733) > .55f) continue;
            var at = new Vector3((a + i + .15f + .7f * SeededNoise.At(a + i, b + j, 734)) * Cell, 0, (b + j + .15f + .7f * SeededNoise.At(a + i, b + j, 735)) * Cell);
            if (Far(at, feet) is var far && far < near && Fields.In(at.X, at.Z) <= 0 && !Isle.Places.Any(p => p.Kind is "town" or "village" && Far(p.At, at) < p.Radius + 25)) (best, near) = (Ground.On(at, 9), far);
        }
        return best;
    }

    private Vector3 Around(Vector3 feet, float from, float to, float up) { var (s, c) = SinCos(_dice.Range(0, 6.283f)); float far = _dice.Range(from, to); return Ground.On(feet + new Vector3(s * far, 0, c * far), up); }

    /// <param name="calm">0 while something hunts near by.</param>
    public void Tick(ProjectGame w, float calm)
    {
        Now.Clear(); _tick++; var feet = w.Hunter.Feet; if (_tick % 30 == 1) _there = Drift.Turned(Isle.At(feet), w.Season) == Region.Red ? Light(w) : 0;
        // The pond itself is not quite silent. Whoever looks at it hears nothing. Whoever turns his back does.
        if (Pond(w, feet) < .5f && w.Rival == null && w.Foes.Count == 0 && Far(feet, Yokai.MillPond.Middle) is < 60 and var off && --_gulp <= 0)
        {
            if (Dot(Unit(Flat(Yokai.MillPond.Middle - feet)), w.Hunter.Ahead) > .35f) _gulp = 40; else { _gulp = _dice.Next(1000, 2700); Now.Add(("gulp", Yokai.MillPond.Middle with { Y = Yokai.MillPond.Level }, off < 25 ? .7f : 1)); }
        }
        // They stop at once, and one after another they begin again.
        float want = _there * calm * Pond(w, feet) * (1 - w.Hushed); _hush += Math.Clamp(want - _hush, -.02f, .0008f); if (_hush < .12f || w.Rival != null) { _hops = 0; return; }
        bool town = w.Here?.Kind is "town" or "village", field = Fields.In(feet.X, feet.Z) > 0; float rest = 1 / MathF.Max(.3f, _hush);
        int Next(int from, int to) => (int)(_dice.Next(from, to) * rest);
        // Three to five calls from one tree. Now and then somebody else has an opinion about it, from the other side.
        if (--_crow <= 0)
        {
            if (_calls <= 0) { bool answer = _perch != default && Far(_perch, feet) < 160 && _dice.Value() < .4f && _other == default; var old = _perch; _perch = answer ? Ground.On(feet - Scale(Unit(Flat(_perch - feet)), _dice.Range(60, 110)), 13) : Around(feet, 28, 75, 12); _other = answer ? old : default; _calls = _dice.Next(3, 6); }
            Now.Add(("crow", _perch, _dice.Range(.75f, 1))); _crow = --_calls > 0 ? _dice.Next(44, 58) : _other == default && _dice.Value() < .35f ? _dice.Next(70, 150) : Next(1500, 3600);
        }
        if (!town && --_peck <= 0) { _peck = Next(330, 900); if (Tree(feet) is { } tree && Far(tree, feet) > 13) Now.Add(("woodpecker", tree, _dice.Range(.8f, 1))); }
        if (w.Hour is > 8 and < 16.5f && --_kite <= 0) { _kite = Next(1500, 3600); Now.Add(("kite", Around(feet, 25, 70, 55), 1)); }
        // A family of tits goes through the branches. It goes on when one comes closer.
        if (!town && --_tits <= 0)
        {
            if (_flock == default || Far(_flock, feet) > 60) _flock = Around(feet, 20, 32, 7); else if (Far(_flock, feet) < 13) _flock = Ground.On(_flock + Scale(Unit(Flat(_flock - feet)), 14), 7); else _flock = Ground.On(_flock + new Vector3(_dice.Range(-5, 5), 0, _dice.Range(-5, 5)), _dice.Range(5, 9));
            Now.Add(("tit", _flock, _dice.Range(.6f, 1))); _tits = _dice.Value() < .22f ? Next(700, 1500) : _dice.Next(50, 230);
        }
        if (--_bulbul <= 0) { _bulbul = Next(900, 2200); Now.Add(("bulbul", Around(feet, 18, 45, 8), _dice.Range(.7f, 1))); }
        if (!town && !field && --_acorn <= 0) { _acorn = _dice.Value() < .3f ? _dice.Next(25, 70) : Next(260, 760); Now.Add(("acorn", Around(feet, 3, 13, .1f), _dice.Range(.4f, 1))); }
        // Grasshoppers in the stubble. The one next to the path holds still until one has gone by.
        if (_tick % 90 == 0 && w.Hour is > 8.5f and < 16.8f && (_hop == default || Far(_hop, feet) > 32)) { _hop = default; for (int i = 0; i < 6 && _hop == default; i++) { var at = Around(feet, 8, 26, .2f); if (Fields.In(at.X, at.Z) > .5f) _hop = at; } }
        float sings = _hop != default && Far(_hop, feet) > 5.5f ? _hush : 0; _hops += Math.Clamp(sings - _hops, -.08f, .004f);
    }

    public void Loops(Action<string, float> bed, Action<string, Vector3, float, float, float> at, ProjectGame w)
    {
        if (_hop != default) at("bed_hoppers", _hop, .5f * _hops, 2.5f, 26);
        bed("bed_leaves", w.Here?.Kind is "town" or "village" || w.Rival != null ? 0 : .5f * _hush * (1 - Fields.In(w.Hunter.Feet.X, w.Hunter.Feet.Z)));
    }
}
