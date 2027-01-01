using System.Numerics;
using Mantis.Core;
using MantisProject.Island;
using static MantisProject.Exact;

namespace MantisProject.Sounds;

/// <summary>
/// The ape is heard long before it is seen. The street behind the bride goes quiet, and something calls behind the ridge. It calls once more, much nearer, and the
/// bearers put her down and run. Later, on its trail, one hears it go ahead through the wood: branches, a trunk that gives, a few heavy steps. It gets nearer, and then it stops.
/// </summary>
internal sealed class Before
{
    public readonly List<(string Cue, Vector3 At, float Strength)> Now = [];
    private SeededRandom _dice = new(11, 3); private int _quiet = -1, _next, _steps, _which; private Vector3 _on;
    /// <summary>The street has gone quiet: no hen, no broom, no bird, until the litter is lifted.</summary>
    public bool Quiet => _quiet >= 0;

    public void Reset() { Now.Clear(); _dice = new(11, 3); (_quiet, _next, _steps, _which) = (-1, 420, 0, 0); }

    public void Tick(ProjectGame w)
    {
        Now.Clear();
        if (w.Chapter == Chapter.Free) { if (_quiet < 0 && w.VoiceTicks > 0 && w.Voice.StartsWith("Behind you the street has gone quiet", StringComparison.Ordinal)) _quiet = 0; else if (_quiet >= 0 && ++_quiet > 60 * 60) _quiet = -1; if (_quiet == 215) Now.Add(("ape-before", Toward(w, Valley.Den, 170), 1)); }
        else _quiet = -1;
        if (w.Chapter != Chapter.Trail || w.Rival != null) { (_next, _steps) = (420, 0); return; }
        // Where it shows itself it is not somewhere else at the same time.
        if (w.Told.Any(t => t.StartsWith("tread ", StringComparison.Ordinal) || t.StartsWith("laugh ", StringComparison.Ordinal))) (_next, _steps) = (480, 0);
        // Three or four steps belong to one another, each a little further on.
        if (_steps > 0 && --_next % 34 == 0) { _steps--; _on += Scale(Unit(Flat(_on - w.Hunter.Feet)), 1.4f); Now.Add(("quarry-tread", _on, _dice.Range(.7f, 1))); if (_steps == 0) _next = _dice.Next(420, 720); return; }
        if (_steps > 0 || --_next > 0) return;
        // It goes to its hiding place first, and home after that. Whoever is near hears nothing more of it, and should wonder why.
        var goal = w.Trail.Trick.Read ? Valley.Den : Valley.DeadEnd; float far = Far(goal, w.Hunter.Feet); if (far < 42 || w.VoiceTicks > 0) { _next = 200; return; }
        _on = Toward(w, goal, MathF.Min(far, 120)); if (_which++ % 2 == 0) { Now.Add(("quarry-breaks", _on, 1)); _next = _dice.Next(420, 720); } else (_steps, _next) = (4, 34 * 40);
    }
    private static Vector3 Toward(ProjectGame w, Vector3 goal, float far) => Ground.On(w.Hunter.Feet + Scale(Unit(Flat(goal - w.Hunter.Feet)), far), 1.5f);
}
