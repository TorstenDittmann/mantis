using System.Numerics;
using Mantis.Core;
using Mantis.Rendering;
using MantisProject.Island;
using static MantisProject.Exact;

namespace MantisProject.Hounds;

/// <summary>
/// Two or three cranes in shallow water. They wade and pick, and one of them has its neck up. They see farther than a deer. First all necks go up, then one calls so that the whole valley hears it, and then they run over the water and fly.
/// Whoever does nothing for long enough beside them sees something else.
/// </summary>
internal sealed class Cranes : Wary.Band
{
    internal enum Does { Wade, Look, Dance, Fly }
    private sealed class One { public Crane.Pose Was, Is; public Vector3 Goal, Way; public float Pace, Sky, Run; }
    public Does Now { get; private set; } private readonly One[] _all; private int _since, _peace; private float _fear; private Vector3 _what; private const int Whole = 1500;
    public Cranes(Wary.Ground_ home) : base(home)
    {
        _all = [.. Enumerable.Range(0, 2 + (int)(Dice(0, 5) * 1.99f)).Select(_ => new One())]; for (int i = 0; i < _all.Length; i++) { var at = Shallow(i, 0); _all[i].Is = _all[i].Was = new(at, 6.28f * Dice(i, 6)); _all[i].Goal = at; }
        var from = Middle; _open = OperatingSystem.IsBrowser() ? Task.FromResult(Free(from)) : Task.Run(() => Free(from));
    }
    public override Vector3 Middle => _all[0].Is.At;

    private Vector3 Shallow(int i, int turn)
    {
        for (int k = 0; k < 9; k++) { int id = turn * 9 + k; var (s, c) = SinCos(6.28 * Dice(i, 100 + id * 2)); var p = Ground.On(Home.Spot + new Vector3((float)s, 0, (float)c) * (1.2f + 5.5f * Dice(i, 101 + id * 2))); if (Banks.Water(p).Deep is > .02f and < .32f && Banks.Reeds(p) < .1f && !_all.Any(o => o != null && o != _all[i] && (Far(o.Goal, p) < 1.7f))) return p; } return turn == 0 ? Ground.On(Home.Spot + new Vector3(1.6f * i, 0, .8f * i)) : _all[i].Is.At;
    }
    private void To(Does now) => (Now, _since) = (now, 0);

    public override void Tick(ProjectGame w, Wary all)
    {
        _since++; if (Now == Does.Fly && _since > 100) { if (_since > Whole) Over = true; return; } (Vector3 At, float Much, bool Yours) worst = default; foreach (var o in _all) { o.Was = o.Is; if (all.Most(o.Is.At, 1.3f) is var m && m.Much > worst.Much) worst = m; }
        _fear = Mix(_fear, worst.Much, worst.Much > _fear ? .10f : .012f); bool watched = Far(w.Hunter.Feet, Home.Spot) < 60; _peace = _fear < .62f && watched && w.Hunter.Noise < .05f ? _peace + 1 : 0;
        switch (Now)
        {
            case Does.Wade:
                if (_fear > .70f) { _what = worst.At; To(Does.Look); break; } if (_peace > 1300) { _peace = 0; To(Does.Dance); w.Cue("crane", Head(0), .8f); break; }
                for (int i = 0; i < _all.Length; i++)
                {
                    var o = _all[i]; long t = w.Tick + Home.Seed * 57 + i * 263; bool watch = w.Tick / 780 % _all.Length == i;
                    if (watch) { Pose(o, .0f, .75f, .7f * MathF.Sin(t / 90f) + .5f * MathF.Sin(t / 37f)); Go(w, o, o.Is.At, 0); continue; }
                    if (t % 520 == 0) o.Goal = Shallow(i, (int)(t / 520 % 40)); bool goes = Far(o.Is.At, o.Goal) > .2f; Go(w, o, o.Goal, goes ? .42f : 0);
                    // It picks some times, lifts its head to swallow, and picks again.
                    float pick = goes ? .12f : t % 210 < 150 ? .93f + .07f * MathF.Sin(t * .16f) : .25f; Pose(o, pick, 0, goes ? 0 : .3f * MathF.Sin(t / 50f));
                }
                break;
            case Does.Look:
                if (worst.Much > .5f) _what = Mix(_what, worst.At, .08f); for (int i = 0; i < _all.Length; i++) if (_since > i * 9) { var o = _all[i]; Go(w, o, o.Is.At, 0); float to = Bearing(o, _what); Pose(o, 0, 1, Math.Clamp(to, -1.5f, 1.5f)); if (MathF.Abs(to) > 1.2f) o.Is.Turn += MathF.Sign(to) * .015f; if (i == 0 && _since is > 50 and < 110) { o.Sky = 1; o.Is.Calls = _since is > 62 and < 100; } }
                if (_since == 62) w.Cue("crane", Head(0), 1.3f); if (_fear < .5f && _since > 420) { To(Does.Wade); break; }
                if (_fear > 1 && _since > 40) { Rise(Unit(Flat(Middle - _what))); w.Cue("wings", Middle, 1.3f); w.Cue("crane", Head(_all.Length - 1), 1.3f); }
                break;
            case Does.Dance:
                if (_fear > .70f || w.Hunter.Noise > .3f) { _what = worst.At; To(Does.Look); break; } if (_since > 1500) { To(Does.Wade); break; }
                for (int i = 0; i < _all.Length; i++)
                {
                    // They bow to each other, leap by turns with open wings, run round each other, and call to the sky together.
                    var o = _all[i]; var other = _all[(i + 1) % _all.Length]; int t = _since % 500, own = t - (i == 0 ? 0 : 34); Go(w, o, o.Is.At, 0); float to = Bearing(o, other.Is.At); if (t is < 300 or > 400) o.Is.Turn += Math.Clamp(to, -.05f, .05f);
                    if (own < 90) { Pose(o, .42f + .40f * MathF.Sin(own * .14f), 0, 0); Wings(o, .35f, .02f); }
                    else if (own < 300) { int leap = (own - 90) % 70; bool mine = (own - 90) / 70 % 2 == i % 2; float up = mine && leap < 42 ? MathF.Sin(MathF.PI * leap / 42) : 0; o.Is.Leap = .85f * up; Pose(o, 0, .5f, 0); o.Sky = mine ? .55f : .2f; Wings(o, mine ? 1 : .55f, .034f); if (mine && leap == 41) Blade.Marsh.Splash(o.Is.At, .35f, .02f); if (mine && leap is 1 or 41) w.Cue("splash", o.Is.At, .25f); }
                    else if (own < 400) { var way = Flat(o.Is.At - Home.Spot); var (s, c) = SinCos(.9); var turned = Unit(new((float)(way.X * c - way.Z * s), 0, (float)(way.X * s + way.Z * c))); Go(w, o, Home.Spot + Scale(turned, 2.6f), 1.5f); Pose(o, .1f, .4f, 0); Wings(o, .9f, .03f); }
                    else { Pose(o, 0, 0, 0); o.Sky = 1; Wings(o, 0, 0); o.Is.Calls = (own + i * 12) % 34 < 20; if (own is 412 or 450) w.Cue("crane", Head(i), 1); }
                }
                break;
            case Does.Fly:
                // Some steps over the water with open wings, and then the picture carries them on: nothing on the ground meets them any more.
                foreach (var o in _all) { o.Run = Mix(o.Run, 4.6f, .06f); Go(w, o, o.Is.At + Scale(o.Way, 5), o.Run); Pose(o, .05f, .5f, 0); Wings(o, 1, .042f); if (_since % 14 == 0 && Banks.Water(o.Is.At).Deep > 0) { Blade.Marsh.Splash(o.Is.At, .3f, .02f); w.Cue("splash", o.Is.At, .3f); } }
                break;
        }
        foreach (var o in _all) { o.Is.Sky = Mix(o.Is.Sky, o.Sky, .10f); if (o.Sky < .5f) o.Is.Calls = false; o.Sky = 0; if (Now is not (Does.Dance or Does.Fly)) { Wings(o, 0, .02f); o.Is.Leap = Mix(o.Is.Leap, 0, .2f); } }
    }
    private const int Ways = 24; private readonly Task<float[]> _open; private static Vector3 Way(int k) { var (s, c) = SinCos(k * 6.2831853 / Ways); return new((float)s, 0, (float)c); }
    /// <summary>How free the sky is on each side of where they stand. It asks for every tree within fifty metres, so it is done beside the game when they come, long before anybody is near.</summary>
    private static float[] Free(Vector3 from)
    {
        var free = new float[Ways]; for (int k = 0; k < Ways; k++) for (int j = 1; j < 10; j++) { var p = from + Way(k) * (j * 5); float clear = from.Y + 1 + j * 1.6f; if (Ground.Height(p.X, p.Z) > clear - 1) free[k] -= 3; foreach (var q in Ground.Around(p)) if (q.Height > 3 && Far(q.Foot, p) < 4 && q.Foot.Y + q.Height > clear) free[k]--; }
        return free;
    }
    /// <summary>They go away from what frightened them, but only where the sky is open.</summary>
    private void Rise(Vector3 away)
    {
        float worth = -1e9f; var best = away; var open = _open.GetAwaiter().GetResult(); for (int k = 0; k < Ways; k++) { var way = Way(k); float dot = Dot(way, away); if (dot < .2f) continue; float good = open[k] + dot * 4; if (good > worth) (worth, best) = (good, way); }
        away = best; To(Does.Fly); for (int i = 0; i < _all.Length; i++) _all[i].Way = Unit(away + Scale(Right(away), .25f * (Dice(i, 8) - .5f)));
    }
    private Vector3 Head(int i) => _all[i].Is.At + new Vector3(0, 1.4f, 0);
    private static float Bearing(One o, Vector3 to) { var way = to - o.Is.At; float a = MathF.Atan2(way.X, -way.Z) - o.Is.Turn; return a - MathF.Round(a / MathF.Tau) * MathF.Tau; }
    private static void Pose(One o, float bow, float tall, float look) { o.Is.Bow = Mix(o.Is.Bow, bow, .07f); o.Is.Tall = Mix(o.Is.Tall, tall, .09f); o.Is.Look = Mix(o.Is.Look, look, .10f); }
    private static void Wings(One o, float open, float beat) { o.Is.Open = Mix(o.Is.Open, open, .09f); o.Is.Beat += beat; }
    private static void Go(ProjectGame w, One o, Vector3 to, float pace)
    {
        o.Pace = Mix(o.Pace, pace, .08f); o.Is.Goes = Mix(o.Is.Goes, pace > 0 ? 1 : 0, .08f); if (pace > 0) { float turn = Bearing(o, to); o.Is.Turn += Math.Clamp(turn, -.045f, .045f); }
        if (o.Pace < .02f) return; var (s, c) = SinCos(o.Is.Turn); var step = o.Is.At + new Vector3((float)s, 0, -(float)c) * (o.Pace / 60); int before = (int)(o.Is.Went / .28f); o.Is.At = Ground.On(step); o.Is.Went += o.Pace / 60; if ((int)(o.Is.Went / .28f) != before && o.Pace < 2) Blade.Marsh.Splash(o.Is.At, .16f, .006f);
    }

    // ---- For the eye alone
    private readonly Crane.Many _many = new();
    public override void Draw(Canvas canvas)
    {
        bool gone = Now == Does.Fly && _since > 100; if (!gone && !canvas.Sees(Home.Spot + new Vector3(0, 1, 0), 26, 240)) return; _many.Eye = canvas.Eye; float s = gone ? (_since - 101 + canvas.Blend) / 60 : 0;
        for (int i = 0; i < _all.Length; i++)
        {
            var o = _all[i]; if (!gone) { var p = Crane.Pose.Mix(o.Was, o.Is, canvas.Blend); _many.Stand(p, MathF.Max(p.At.Y, Banks.Water(p.At).Level - (Banks.Water(p.At).Deep > 0 ? .02f : 0))); continue; }
            // It leaves the water flat, climbs in a wide bow, and the others follow in a slanting line.
            Vector3 Path(float t) { float run = 4.6f * t + 6.2f * MathF.Max(0, t - 3 * (1 - MathF.Exp(-t / 3))), bow = .020f * (Home.Seed % 2 == 0 ? 1 : -1) * run * run / (1 + run * .035f); var p = o.Is.At + Scale(o.Way, run) + Scale(Right(o.Way), bow); p.Y = o.Is.At.Y + Crane.High + .10f * MathF.Min(1, t) + 1.55f * MathF.Max(0, t - .7f * (1 - MathF.Exp(-t / .7f))) ; float floor = Ground.Height(p.X, p.Z) + Crane.High + MathF.Min(12, MathF.Max(0, t - 1.2f) * 2.2f); return p with { Y = MathF.Max(p.Y, floor) }; }
            float own = MathF.Max(0, s - i * .16f); var here = Path(own); if (!canvas.Sees(here, 3, 420)) continue; var way = Path(own + .10f) - here; var later = Path(own + .8f) - Path(own + .7f); float turn = Vector3.Cross(way, later).Y / MathF.Max(1e-6f, way.LengthSquared()); float strength = own < 5 ? 1 : .35f + .5f * Grain.Smooth(-.2f, .5f, MathF.Sin(own * .8f + i));
            _many.Fly(here, way, Math.Clamp(turn * 1.6f, -.5f, .5f), own * (2.5f - .5f * Grain.Smooth(2, 7, own)) + o.Is.Beat, strength, Grain.Smooth(.1f, 1.6f, own), MathF.Sin(own * 3.1f + i * 2) > .86f);
        }
        _many.Draw(canvas.Scene);
    }
    /// <summary>For stages: what they do now.</summary>
    internal void Begin(Does now) { if (now == Does.Fly) Rise(Right(Home.Side)); else To(now); }
}
