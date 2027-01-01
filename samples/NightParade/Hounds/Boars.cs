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
    internal enum Does { Root, Look, Warn, Charge, Brake, Dazed, Leave, Dead }
    public Does Now { get; private set; } public readonly Creature Sow; private readonly Creature[] _young; private readonly Vector3[] _spots; private Vector3 _what, _line, _away; private int _since, _calm, _charges; private bool _hit; private float _fear;
    public Boars(Wary.Ground_ home) : base(home)
    {
        Sow = new(Kin.Boar, home.Seed); Sow.Place(home.Spot, Right(home.Side)); _young = [.. Enumerable.Range(0, 4 + (int)(Dice(0, 5) * 1.99f)).Select(i => new Creature(Kin.Shoat, home.Seed + i))]; _spots = new Vector3[_young.Length];
        _hide = new(this) { Health = 52 }; for (int i = 0; i < _young.Length; i++) { _spots[i] = Near(i, 0); _young[i].Place(_spots[i], new(Dice(i, 6) - .5f, 0, Dice(i, 7) - .5f)); }
    }
    public override Vector3 Middle => Sow.Feet;
    /// <summary>What a blade and an arrow find of her. The rest of her is in <see cref="Boars"/>.</summary>
    internal sealed class Tusker(Boars all) : Foe(3)
    {
        public override bool Here => all.Now != Does.Dead && !all.Over; public override bool Hostile => Here && (all.Now is Does.Charge or Does.Brake or Does.Dazed || all.Now == Does.Warn && all._charges > 0); public override bool Open => all.Now == Does.Dazed || Unguarded > 0; public override bool Hard(int part) => part == 0 && all.Now != Does.Dazed; public override Blade.Coat Wears(int part) => Blade.Coat.Hair;
        public override Vector3 Head => all.Sow.Head; public override Vector3 Heart => Mix(Body[1].A, Body[1].B, .7f); public override bool Reachable => false; public override bool Treads => false;
        public override void Tick() { Array.Copy(Body, Before, Body.Length); Set(); }
        public void Set()
        {
            var s = all.Sow; float k = s.Size; (Feet, Ahead) = (s.Feet, s.Ahead); Vector3 At(float along, float up) => s.Feet + Scale(s.Ahead, along * k) + new Vector3(0, up * k, 0); Body[0] = new(At(.42f, .62f), s.Head + Scale(s.Ahead, .16f * k), .15f * k); Body[1] = new(At(-.36f, .52f), At(.36f, .58f), .25f * k); Body[2] = new(At(-.30f, .18f), At(.30f, .18f), .13f * k);
        }
        public override float Wound(int part, float force, Vector3 at, string how) => all.Hit(part, force * (part == 0 ? 1.2f : part == 2 ? .7f : 1), at);
    }
    private readonly Tusker _hide; private ProjectGame? _w; private bool _limps;
    private float Hit(int part, float cost, Vector3 at)
    {
        if (_w is not { } w || Now == Does.Dead) return 0; _hide.Hurt[part] += cost; _hide.Health -= cost; w.Cue("flesh", at, .8f); w.Cue("boar-squeal", Sow.Head, 1.2f); _what = w.Hunter.Feet; float far = Far(Sow.Feet, _what);
        if (_hide.Health <= 0) { w.Facts["sow." + Home.Seed] = "dead"; w.Foes.Remove(_hide); To(Does.Dead); w.Cue("leaves", Sow.Feet, 1); return cost; }
        _limps |= _hide.Health < 20; if (Now is Does.Charge or Does.Brake or Does.Dazed or Does.Warn) return cost;
        // Nobody may stand behind her. From close by she turns round, and from far away she only takes them out of there.
        if (far < 9) { _charges = Math.Min(_charges, 2); To(Does.Warn); _since = 34; } else Lead(w); return cost;
    }
    /// <summary>For a look at it: the last cut.</summary>
    public bool Falls;
    /// <summary>She stays. The young stand round her, run a few steps when somebody comes, and come back.</summary>
    private void Mourn(ProjectGame w)
    {
        var h = w.Hunter; Sow.Halt(); Sow.Fallen = MathF.Min(1, Sow.Fallen + (_since < 8 ? 0 : .045f)); if (_since == 24) w.Cue("fall", Sow.Feet, .7f); bool near = Far(h.Feet, Sow.Feet) < 5.5f;
        for (int i = 0; i < _young.Length; i++)
        {
            var y = _young[i]; var (s, c) = SinCos(6.28 * (i + .3 * Dice(i, 9)) / _young.Length); var ring = new Vector3((float)s, 0, (float)c); y.Alert = 1; y.Watch = near ? h.Feet : Sow.Feet; bool flees = near && Far(h.Feet, y.Feet) < 6; var to = flees ? Ground.On(y.Feet + Scale(Unit(Flat(y.Feet - h.Feet)), 3)) : Ground.On(Sow.Feet + Scale(ring, .75f + .2f * Dice(i, 10)));
            if (_since > 40 + i * 25 && Far(y.Feet, to) > .3f) { y.Flight = flees ? 1 : 0; y.Walk(to, flees ? 4.6f : 1.1f, .12f); } else { y.Halt(); y.Face(Sow.Feet, .08f); if ((_since + i * 170) % 700 == 500 && !near) w.Cue("boar-squeal", y.Head, .25f); }
        }
        if (_since > 600 && Far(h.Feet, Sow.Feet) > 110) Over = true;
    }
    private Vector3 Near(int i, int turn) { var (s, c) = SinCos(6.28 * Dice(i, 100 + turn * 2)); return Ground.On(Sow.Feet + new Vector3((float)s, 0, (float)c) * (1.3f + 3.6f * Dice(i, 101 + turn * 2))); }
    private void To(Does now) => (Now, _since) = (now, 0);
    private float _wet; /// <summary>For counting: how often she slid, how far in all, and how often a tree stopped her.</summary>
    public int Slid, Crashed; public float Slides;
    /// <summary>For a look at it: she is already running.</summary>
    public bool Goes; public void Runs(ProjectGame w) { To(Does.Charge); _hit = false; _charges = 1; _line = Unit(Flat(w.Hunter.Feet - Sow.Feet)); _what = w.Hunter.Feet; }
    /// <summary>From a run against a trunk or a stone. That one feels it as well: its leaves come down.</summary>
    private bool Crash(ProjectGame w)
    {
        var ahead = Sow.Feet + Scale(_line, .75f); bool stood = false; foreach (var p in Ground.Around(ahead)) stood |= p.Radius > .12f && Far(p.Foot, ahead) < p.Radius + .55f; if (!stood) return false;
        Crashed++; _hide.Health = MathF.Max(1, _hide.Health - 8); Sow.Pace = 0; w.Cue("thud", Sow.Head, 1.3f); w.Cue("leaves", ahead + new Vector3(0, 2.5f, 0), 1.2f); w.Cue("boar-huff", Sow.Head, .8f); w.Quake(Sow.Feet, .35f); To(Does.Dazed); return true;
    }

    public override void Tick(ProjectGame w, Wary all)
    {
        _since++; var h = w.Hunter; var worst = all.Most(Sow.Feet, .85f); float near = Far(h.Feet, Sow.Feet); foreach (var y in _young) { near = MathF.Min(near, Far(h.Feet, y.Feet)); if (all.Most(y.Feet, .85f) is var m && m.Much > worst.Much) worst = m; }
        _fear = Mix(_fear, worst.Much, worst.Much > _fear ? .10f : .012f); foreach (var c in (Creature[])[Sow, .. _young]) { c.Begin(); c.Graze = c.Alert = c.Flight = c.Skid = 0; c.Watch = null; } bool gathers = Now is not (Does.Root or Does.Dead); _w = w;
        if (Goes) { Goes = false; Runs(w); }
        if (Falls) { Falls = false; Hit(1, 100, Sow.Feet); } if (Now == Does.Dead) Mourn(w); else if (!w.Foes.Contains(_hide)) { _hide.Set(); w.Foes.Add(_hide); }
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
                Sow.Alert = 1; if (_since < 13) _line = Exact.Turn(_line, Unit(Flat(h.Feet - Sow.Feet)), .020f); var from = Sow.Feet; float fast = Sow.Pace; Sow.Walk(Sow.Feet + Scale(_line, 8), 8.6f, .12f); if (_since > 12 && fast > 5 && Far(from, Sow.Feet) < fast / 60 * .5f && Crash(w)) break; Yielding.Of(w).Touch(Sow.Feet, .5f, .9f); if (_since % 9 == 0) w.Cue("boar-hoof", Sow.Feet, 1);
                if (!_hit && _since > 8 && Far(h.Feet, Sow.Feet + Scale(Sow.Ahead, .55f)) < .95f && Sow.Pace > 3 && h.Struck(24, Sow.Feet, false, "boar") is not Answer.Miss and var met) { _hit = true; if (met != Answer.Hit) To(Does.Brake); else if (!h.Flying) h.Throw(Scale(Sow.Ahead, 2.8f), .45f, 0); w.Cue("boar-huff", Sow.Head, 1.2f); }
                bool past = Dot(Flat(h.Feet - Sow.Feet), _line) < -6f; if (past || _since > 150 || _since > 40 && Sow.Pace < 2) To(Does.Brake); break;
            case Does.Brake:
                // On wet ground she does not stop where she wants to: past you with stemmed legs, and her flank comes round. If a tree stands there, she finds it.
                if (_since == 1) { _wet = Sow.Pace > 4 ? Blade.Slick.At(w, Sow.Feet) : 0; if (_wet < .2f) _wet = 0; else { Slid++; w.Cue("slides", Sow.Feet, .6f + .5f * _wet); } }
                bool slips = _wet > 0 && Sow.Pace > 0; if (slips) { var on = Sow.Feet; Sow.Skid = Math.Clamp(Sow.Pace / 2, 0, 1); Sow.Ahead = Exact.Turn(Sow.Ahead, Right(_line), .014f); bool runs = Sow.Pace > 3; if (!Sow.Slide(_line, .14f - .105f * _wet) && runs && Crash(w)) break; Slides += Far(on, Sow.Feet); Yielding.Of(w).Touch(Sow.Feet, .5f, .9f); } else Sow.Halt();
                Sow.Alert = 1; int late = (int)(40 * _wet); if (_since > 34 + late) Sow.Face(h.Feet, .07f); if (_since < 80 + late) break; if (_charges < 3 && near < 6.5f && _hide.Health > 14) To(Does.Warn); else Lead(w); break;
            case Does.Dazed:
                Sow.Skid = _since < 120 ? .8f : 0; if (_since is 40 or 100) w.Cue("boar-huff", Sow.Head, .5f); if (_since < 165) break; if (_charges < 3 && near < 6.5f && _hide.Health > 14) To(Does.Warn); else Lead(w); break;
            case Does.Leave:
                Sow.Walk(Sow.Feet + Scale(_away, 30), _limps ? 1.9f : 3.4f, .04f); Sow.Flight = .6f; if (_since % 15 == 0) w.Cue("boar-hoof", Sow.Feet, .5f); if (_since > 2400 || _since > 300 && Far(Sow.Feet, h.Feet) > 95) Over = true; break;
        }
        if (gathers) for (int i = 0; i < _young.Length; i++)
        {
            // Behind her, on the side where the danger is not. When she goes they follow in a line, each at the tail of the one before.
            var y = _young[i]; if (_since < 6 + i * 7 && Now == Does.Look) { y.Halt(); y.Alert = 1; continue; } if (Now is Does.Charge or Does.Brake or Does.Dazed) { y.Halt(); y.Alert = 1; y.Watch = Sow.Feet; continue; }
            if (Now == Does.Leave) { var lead = i == 0 ? Sow : _young[i - 1]; if (Far(lead.Feet, y.Feet) > .85f) y.Walk(lead.Feet - Scale(lead.Ahead, i == 0 ? .8f : .45f), Far(lead.Feet, y.Feet) > 2 ? 4.8f : 3.4f, .14f); else y.Halt(); y.Flight = 1; continue; }
            var behind = Unit(Flat(Sow.Feet - _what)); var to = Ground.On(Sow.Feet + Scale(behind, .75f + .32f * i) + Scale(Right(behind), (i % 2 == 0 ? .26f : -.26f))); if (Far(y.Feet, to) > .35f) y.Walk(to, 3.8f, .16f); else { y.Halt(); y.Face(_what, .08f); y.Alert = 1; }
        }
        Sow.Settle(w); foreach (var y in _young) y.Settle(w, false);
    }
    private void Lead(ProjectGame w) { To(Does.Leave); _away = Unit(Unit(Flat(Sow.Feet - w.Hunter.Feet)) + Scale(Home.Side, .6f)); w.Cue("boar-huff", Sow.Head, .8f); w.Cue("leaves", Sow.Feet, .8f); }
    public override void Gone(ProjectGame w) => w.Foes.Remove(_hide);
    public override void Draw(Canvas canvas) { Sow.Draw(canvas, 150); foreach (var y in _young) y.Draw(canvas, 90); }
}
