using System.Numerics;
using Mantis.Core;
using MantisProject.Blade;
using MantisProject.Island;
using static MantisProject.Exact;

namespace MantisProject.Hounds;

/// <summary>
/// A sow with four or five striped young, who root under the leaves. She does not flee at once. She looks, her young run to her, and she blows. Whoever goes back now is let go. Whoever comes nearer, or stands between her and one of them, has her on him,
/// in one straight line that one can step out of. Then she takes them away.
/// </summary>
internal sealed class Boars : Wary.Band
{
    internal enum Does { Root, Look, Warn, Charge, Brake, Leave }
    public Does Now { get; private set; } public readonly Creature Sow; private readonly Creature[] _young; private readonly Vector3[] _spots; private Vector3 _what, _line, _away; private int _since, _calm, _charges; private bool _hit; private float _fear;
    public Boars(Wary.Ground_ home) : base(home)
    {
        Sow = new(Kin.Boar, home.Seed); Sow.Place(home.Spot, Right(home.Side)); _young = [.. Enumerable.Range(0, 4 + (int)(Dice(0, 5) * 1.99f)).Select(i => new Creature(Kin.Shoat, home.Seed + i))]; _spots = new Vector3[_young.Length];
        for (int i = 0; i < _young.Length; i++) { _spots[i] = Near(i, 0); _young[i].Place(_spots[i], new(Dice(i, 6) - .5f, 0, Dice(i, 7) - .5f)); }
    }
    public override Vector3 Middle => Sow.Feet;
    private Vector3 Near(int i, int turn) { var (s, c) = SinCos(6.28 * Dice(i, 100 + turn * 2)); return Ground.On(Sow.Feet + new Vector3((float)s, 0, (float)c) * (1.3f + 3.6f * Dice(i, 101 + turn * 2))); }
    private void To(Does now) => (Now, _since) = (now, 0);

    public override void Tick(ProjectGame w, Wary all)
    {
        _since++; var h = w.Hunter; var worst = all.Most(Sow.Feet, .85f); float near = Far(h.Feet, Sow.Feet); foreach (var y in _young) { near = MathF.Min(near, Far(h.Feet, y.Feet)); if (all.Most(y.Feet, .85f) is var m && m.Much > worst.Much) worst = m; }
        _fear = Mix(_fear, worst.Much, worst.Much > _fear ? .10f : .012f); foreach (var c in (Creature[])[Sow, .. _young]) { c.Begin(); c.Graze = c.Alert = c.Flight = 0; c.Watch = null; } bool gathers = Now != Does.Root;
        switch (Now)
        {
            case Does.Root:
                if (_fear > .55f) { _what = worst.At; To(Does.Look); w.Cue("boar-huff", Sow.Head, .7f); break; }
                long t = w.Tick + Home.Seed * 97; if (t % 640 == 0) { var (s, c) = SinCos(6.28 * SeededNoise.At((int)(t / 640), Home.Seed, 0, 9391)); _line = Ground.On(Home.Spot + new Vector3((float)s, 0, (float)c) * 5); }
                if (_line != default && Far(Sow.Feet, _line) > .5f) { Sow.Walk(_line, .6f, .03f); Sow.Graze = .6f; } else { Sow.Halt(); Sow.Graze = 1; }
                for (int i = 0; i < _young.Length; i++)
                {
                    // They root beside her, and now and then two of them chase each other round her.
                    var y = _young[i]; long own = t + i * 211; if (own % 330 == 0) _spots[i] = Near(i, (int)(own / 330 % 50)); bool play = i < 2 && t % 2300 < 420; if (play) { var (s, c) = SinCos(t * .045 - i * .7); y.Walk(Ground.On(Sow.Feet + new Vector3((float)s, 0, (float)c) * 3.1f), 2.9f, .16f); }
                    else if (Far(y.Feet, _spots[i]) > .4f && own % 330 < 200) y.Walk(_spots[i], 1.0f, .08f); else { y.Halt(); y.Graze = 1; }
                }
                break;
            case Does.Look:
                if (worst.Much > .4f) _what = Mix(_what, worst.At, .15f); Sow.Halt(); Sow.Alert = 1; Sow.Watch = _what + new Vector3(0, .5f, 0); if (_since > 12) Sow.Face(_what, .035f); _calm = _fear < .42f ? _calm + 1 : 0;
                if (near < 10.5f && _since > 30) { To(Does.Warn); break; } if (_calm > 180) { To(Does.Root); break; } if (_since > 420 && _fear > .5f || _fear > 1 && !worst.Yours && _since > 60) Lead(w); break;
            case Does.Warn:
                _what = h.Feet; Sow.Halt(); Sow.Alert = 1; Sow.Graze = .22f; Sow.Watch = _what; Sow.Face(_what, .06f); if (_since is 1 or 46) w.Cue("boar-huff", Sow.Head, 1.2f); if (_since % 24 == 12) w.Cue("foot-dirt", Sow.Feet, 1.1f);
                if (near > 13.5f) { To(Does.Look); break; } if (_since > (_charges == 0 ? 88 : 56)) { To(Does.Charge); _hit = false; _charges++; _line = Unit(Flat(h.Feet - Sow.Feet)); w.Cue("boar-squeal", Sow.Head, 1.3f); } break;
            case Does.Charge:
                // Straight on. She turns a little in the first steps, and after that not at all.
                Sow.Alert = 1; if (_since < 13) _line = Exact.Turn(_line, Unit(Flat(h.Feet - Sow.Feet)), .020f); Sow.Walk(Sow.Feet + Scale(_line, 8), 8.6f, .12f); Yielding.Of(w).Touch(Sow.Feet, .5f, .9f); if (_since % 9 == 0) w.Cue("boar-hoof", Sow.Feet, 1);
                if (!_hit && _since > 8 && Far(h.Feet, Sow.Feet + Scale(Sow.Ahead, .55f)) < .95f && Sow.Pace > 3 && h.Struck(24, Sow.Feet, false, "boar") != Answer.Miss) { _hit = true; if (!h.Flying) h.Throw(Scale(Sow.Ahead, 2.8f), .45f, 0); w.Cue("boar-huff", Sow.Head, 1.2f); }
                bool past = Dot(Flat(h.Feet - Sow.Feet), _line) < -6f; if (past || _since > 150 || _since > 40 && Sow.Pace < 2) To(Does.Brake); break;
            case Does.Brake:
                Sow.Halt(); Sow.Alert = 1; if (_since > 34) Sow.Face(h.Feet, .07f); if (_since < 80) break; if (_charges < 3 && near < 6.5f) To(Does.Warn); else Lead(w); break;
            case Does.Leave:
                Sow.Walk(Sow.Feet + Scale(_away, 30), 3.4f, .04f); Sow.Flight = .6f; if (_since % 15 == 0) w.Cue("boar-hoof", Sow.Feet, .5f); if (_since > 2400 || _since > 300 && Far(Sow.Feet, h.Feet) > 95) Over = true; break;
        }
        if (gathers) for (int i = 0; i < _young.Length; i++)
        {
            // Behind her, on the side where the danger is not. When she goes they follow in a line, each at the tail of the one before.
            var y = _young[i]; if (_since < 6 + i * 7 && Now == Does.Look) { y.Halt(); y.Alert = 1; continue; } if (Now is Does.Charge or Does.Brake) { y.Halt(); y.Alert = 1; y.Watch = Sow.Feet; continue; }
            if (Now == Does.Leave) { var lead = i == 0 ? Sow : _young[i - 1]; if (Far(lead.Feet, y.Feet) > .85f) y.Walk(lead.Feet - Scale(lead.Ahead, i == 0 ? .8f : .45f), Far(lead.Feet, y.Feet) > 2 ? 4.8f : 3.4f, .14f); else y.Halt(); y.Flight = 1; continue; }
            var behind = Unit(Flat(Sow.Feet - _what)); var to = Ground.On(Sow.Feet + Scale(behind, .75f + .32f * i) + Scale(Right(behind), (i % 2 == 0 ? .26f : -.26f))); if (Far(y.Feet, to) > .35f) y.Walk(to, 3.8f, .16f); else { y.Halt(); y.Face(_what, .08f); y.Alert = 1; }
        }
        Sow.Settle(w); foreach (var y in _young) y.Settle(w, false);
    }
    private void Lead(ProjectGame w) { To(Does.Leave); _away = Unit(Unit(Flat(Sow.Feet - w.Hunter.Feet)) + Scale(Home.Side, .6f)); w.Cue("boar-huff", Sow.Head, .8f); w.Cue("leaves", Sow.Feet, .8f); }
    public override void Draw(Canvas canvas) { Sow.Draw(canvas, 150); foreach (var y in _young) y.Draw(canvas, 90); }
}
