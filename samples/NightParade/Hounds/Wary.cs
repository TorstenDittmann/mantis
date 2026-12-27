using System.Numerics; using Mantis.Rendering;
using System.Runtime.CompilerServices;
using Mantis.Core;
using MantisProject.Island;
using static MantisProject.Exact;

namespace MantisProject.Hounds;

internal enum Wild { Deer, Crows, Cranes, Boars, Hares, Owl, Fox, Tanuki }

/// <summary>
/// The animals that do nothing to anybody. They notice everything that moves, by one rule for all: the hunter, the dog, whoever walks on the road, and every foe that is near, also one that still hides.
/// It does not matter to a deer who frightens it. So whoever sees where they look, and where it has become quiet, knows more than others. It says so nowhere.
/// </summary>
internal sealed partial class Wary
{
    private static readonly ConditionalWeakTable<ProjectGame, Wary> Games = [];
    public static Wary Of(ProjectGame w) => Games.GetValue(w, _ => { Early(); return new(); });
    /// <summary>The search for their grounds takes half a second, so it runs beside the game while the title stands.</summary>
    private static void Early() { if (!Grounds.IsValueCreated && Interlocked.Exchange(ref _early, 1) == 0) Backstage.Run(() => Grounds.Value.Length); } private static int _early;
    public static void Forget(ProjectGame w) => Games.Remove(w);

    // ---------------------------------------------------------------- what they notice

    /// <summary>Somebody who goes or waits here, and from how far an animal with good ears cannot bear it, in metres.</summary>
    public readonly record struct Stir(Vector3 At, float Reach, bool Yours);
    private readonly List<Stir> _stirs = [];
    /// <summary>Somebody else whom animals should notice. Call it in each tick, before or after: it counts for this tick and the next.</summary>
    public void Notice(Vector3 at, float reach = 14) => _told.Add(new(at, reach, false)); private List<Stir> _told = [], _toldBefore = [];

    /// <summary>Whoever does not move for a quarter of a minute is forgotten, little by little.</summary>
    private int _still; private float _rain;
    private void Look(ProjectGame w)
    {
        // Rain is loud on leaves and stands like a curtain. Whoever walks in it comes much nearer before an ear turns, and that is not always lucky.
        if (w.Tick % 30 == 0) _rain = Skies.Air.Over(w, w.Hunter.Feet).Rain; float drowns = 1 - .55f * Math.Clamp(_rain * 1.3f, 0, 1), hides = (1 - .25f * Math.Clamp(_rain * 1.3f, 0, 1)) * (_rain > .1f ? Refuge.Known(w) : 1);
        _stirs.Clear(); var h = w.Hunter; _still = h.Noise < .05f ? Math.Min(_still + 1, 900) : 0; _stirs.Add(new(h.Feet, h.Seated ? 3 : (h.Crouched ? 5 : 9) * (1 - .6f * _still / 900f) * hides + 20 * h.Noise * drowns, true)); if (w.Dog.Mood != Dogs.Away) _stirs.Add(new(w.Dog.Feet, 4 * hides + MathF.Min(6, Far(w.Dog.Feet, w.Dog.Before) * 60 * 1.6f) * drowns, true));
        foreach (var foe in w.Foes) if (foe.Here && foe is not Boars.Tusker) _stirs.Add(new(foe.Feet, foe.Hostile ? 26 : 18, false)); if (w.Ape.Here && !w.Foes.Contains(w.Ape)) _stirs.Add(new(w.Ape.Feet, 24, false));
        _stirs.AddRange(_told); _stirs.AddRange(_toldBefore); (_told, _toldBefore) = (_toldBefore, _told); _told.Clear();
    }
    /// <summary>What troubles somebody at a point most. Above 1 it cannot bear it, above a half it looks there.</summary>
    /// <param name="ears">How good its ears are: a frog has .3 of those of a deer.</param>
    public (Vector3 At, float Much, bool Yours) Most(Vector3 at, float ears = 1)
    {
        (Vector3 At, float Much, bool Yours) best = default; foreach (var s in _stirs) { float much = s.Reach * ears / MathF.Max(.5f, Far(at, s.At)); if (much > best.Much) best = (s.At, much, s.Yours); } return best;
    }

    /// <summary>A herd or a flock while one is near it.</summary>
    internal abstract class Band(Ground_ home)
    {
        public readonly Ground_ Home = home; public bool Over;
        /// <summary>It leaves the world, because nobody is near any more.</summary>
        public virtual void Gone(ProjectGame w) { }
        public abstract void Tick(ProjectGame w, Wary all); public abstract void Draw(Canvas canvas); public abstract Vector3 Middle { get; }
        protected float Dice(int k, int salt = 0) => SeededNoise.At(Home.Seed * 64 + k, salt, 0, 9320);
    }
    private readonly List<Band> _bands = []; private readonly Dictionary<Ground_, float> _gone = []; private float _day, _hour; internal IReadOnlyList<Band> Bands => _bands; internal void Adds(Band one) => _bands.Add(one);
    /// <summary>For stages: whatever lives here is there, at any hour.</summary>
    public bool Any;

    public void Tick(ProjectGame w)
    {
        Look(w); Choir.Tick(w, this); if (w.Hour < _hour - 12) _day += 24; _hour = w.Hour; if (w.Chapter != Chapter.Free) return; var me = w.Hunter.Feet; Meet(w);
        if (w.Tick % 20 == 0) foreach (var g in Grounds.Value)
        {
            float far = Far(g.Road, me); if (far < 260) { if (g.Kind == Wild.Deer) Pelts.Ahead(Kin.Hind); else if (g.Kind == Wild.Boars) { Pelts.Ahead(Kin.Boar); Pelts.Ahead(Kin.Shoat); } else if (g.Kind == Wild.Crows) Crow.Ahead(); else if (g.Kind == Wild.Cranes) Crane.Ahead(); else if (g.Kind == Wild.Hares) Hares.Ahead(); }
            if (far > 170 || far < 45 && !Any || _bands.Any(b => b.Home == g) || !Any && _gone.TryGetValue(g, out float when) && _day + _hour < when + 3) continue;
            // At its own hours, and not where somebody has begun a story.
            if (g.Kind == Wild.Boars && w.Fact("sow." + g.Seed) != "") continue; if (!Any && (!Awake(g.Kind, w.Hour) || w.Running != null || w.Rival != null)) continue; var band = Come(g); if (!band.Over) _bands.Add(band); else _gone[g] = _day + _hour;
        }
        for (int i = _bands.Count - 1; i >= 0; i--) { var b = _bands[i]; b.Tick(w, this); if (b.Over) _gone[b.Home] = _day + _hour; if (b.Over || Far(b.Home.Road, me) > 230 && Far(b.Middle, me) > 120) { b.Gone(w); _bands.RemoveAt(i); } }
    }
    private static Band Come(Ground_ g) => g.Kind switch { Wild.Deer => new Deer(g), Wild.Cranes => new Cranes(g), Wild.Boars => new Boars(g), Wild.Hares => new Hares(g), Wild.Owl => new Perch(g), Wild.Fox => new Trotter(g), Wild.Tanuki => new Pair(g), _ => new Rooks(g) };
    public void Draw(Canvas canvas, ProjectGame w) { foreach (var b in _bands) b.Draw(canvas); Trees(canvas); Choir.Draw(canvas, w); }

    /// <summary>wary:deer, wary:crows: beside the first of their grounds. A number behind takes another one, and :close stands nearer.</summary>
    public static (Vector3 At, double Yaw) Stage(ProjectGame w, string[] words)
    {
        if (words[1] == "frogs") { var at_ = Ground.On(Isle.Of("terraces").At + new Vector3(24, 0, 6)); return (at_, 0); }
        if (Met(w, words) is { } met) return met;
        var kind = words[1] switch { "crows" => Wild.Crows, "cranes" => Wild.Cranes, "boars" => Wild.Boars, "hares" => Wild.Hares, _ => Wild.Deer }; int skip = words.Length > 2 && int.TryParse(words[2], out int n) ? n : 0; var some_ = Grounds.Value.Where(q => q.Kind == kind).ToArray(); var g = some_[skip % some_.Length]; var all = Of(w); all.Any = true; w.Facts["seen.ridge"] = "1"; var band = Come(g); all._bands.Add(band);
        if (band is Cranes some && (words.Contains("dance") || words.Contains("fly"))) some.Begin(words.Contains("fly") ? Cranes.Does.Fly : Cranes.Does.Dance);
        if (band is Boars sow && words.Contains("dead")) sow.Falls = true; if (words.Contains("rain")) Blade.Drill.Rains = true; if (band is Boars runs && words.Contains("runs")) runs.Goes = true;
        var from = Ground.On(g.View); var to = band.Middle; if (words.Contains("close")) from = Ground.On(to + Scale(Unit(Flat(from - to)), 14)); return (from, Math.Atan2(-(to.X - from.X), -(to.Z - from.Z)));
    }
}

/// <summary>
/// Five to seven hinds on a slope above the road. One always stands watch, and the others graze. When she sees something she stamps, one head after the other goes up, and all look the same way. Then they go over the ridge.
/// Whoever stands still for a while is forgotten.
/// </summary>
internal sealed class Deer : Wary.Band
{
    internal enum Does { Graze, Look, Run }
    public Does Now { get; private set; } private readonly Creature[] _all; private readonly Vector3[] _spots; private Vector3 _at, _what, _away; private int _since, _calm; private float _fear;
    public Deer(Wary.Ground_ home) : base(home)
    {
        _at = home.Spot; int n = 5 + (int)(Dice(0, 5) * 2.99f); _all = [.. Enumerable.Range(0, n).Select(i => new Creature(Kin.Hind, home.Seed + i * 3))]; _spots = new Vector3[n];
        for (int i = 0; i < n; i++) { var (s, c) = SinCos(i * 2.4 + Dice(i, 6)); float r = i == 0 ? 2 : 2.4f + 4.6f * Dice(i, 7); _spots[i] = Ground.On(_at + new Vector3((float)s * r, 0, (float)c * r)); var (a, b) = SinCos(6.28 * Dice(i, 8)); _all[i].Place(_spots[i], new((float)a, 0, (float)b)); }
    }
    public override Vector3 Middle => _all.Length == 0 ? _at : _all[0].Feet;
    private void To(Does now) => (Now, _since) = (now, 0);
    public override void Tick(ProjectGame w, Wary all)
    {
        _since++; Vector3 middle = default; foreach (var c in _all) middle += c.Feet; middle = Scale(middle, 1f / _all.Length); (Vector3 At, float Much, bool Yours) worst = default; foreach (var c in _all) if (all.Most(c.Feet) is var m && m.Much > worst.Much) worst = m;
        _fear = Mix(_fear, worst.Much, worst.Much > _fear ? .10f : .012f); foreach (var c in _all) { c.Begin(); c.Graze = c.Alert = c.Flight = 0; c.Watch = null; }
        switch (Now)
        {
            case Does.Graze:
                if (_fear > .55f) { _what = worst.At; To(Does.Look); w.Cue("foot-dirt", _all[0].Feet, 1); break; }
                for (int i = 0; i < _all.Length; i++)
                {
                    var c = _all[i]; long t = w.Tick + Home.Seed * 131 + i * 317;
                    // Each keeps watch for a while, and then the next one.
                    bool watch = w.Tick / 900 % _all.Length == i || t % 1130 < 170; if (watch) { c.Halt(); c.Alert = .7f; var (s, k) = SinCos(t / 240 * 1.9); c.Watch = c.Feet + new Vector3((float)s * 20, 1.2f, (float)k * 20); continue; }
                    if (t % 760 < 150) { if (t % 760 == 0) { var (s, k) = SinCos(6.28 * SeededNoise.At((int)(t / 760), Home.Seed + i, 0, 9331)); _spots[i] = Ground.On(_at + new Vector3((float)s, 0, (float)k) * (2 + 5 * SeededNoise.At((int)(t / 760), Home.Seed + i, 1, 9331))); } c.Walk(_spots[i], .75f, .03f); c.Graze = .35f; } else { c.Halt(); c.Graze = 1; }
                }
                break;
            case Does.Look:
                if (worst.Much > .4f) _what = Mix(_what, worst.At, .1f); for (int i = 0; i < _all.Length; i++) if (_since > i * 13) { var c = _all[i]; c.Halt(); c.Alert = 1; c.Watch = _what + new Vector3(0, 1.2f, 0); if (c.Pace < .2f && _since > 90 + i * 20) c.Face(_what, .012f); } else _all[i].Graze = 1;
                if (_since == 70) w.Cue("foot-dirt", _all[0].Feet, 1.2f); _calm = _fear < .45f ? _calm + 1 : 0; if (_calm > 200 && _since > 330) { To(Does.Graze); break; }
                if (_fear > 1 && _since > 24) { To(Does.Run); _away = Unit(Unit(Flat(middle - _what)) + Scale(Home.Side, .55f)); w.Cue("hind-bark", _all[0].Head, .8f); w.Cue("leaves", middle, 1); }
                break;
            case Does.Run:
                for (int i = 0; i < _all.Length; i++) { var c = _all[i]; if (_since < 5 + i * 8) { c.Halt(); c.Alert = 1; c.Watch = _what; continue; } c.Walk(middle + Scale(_away, 60) + Scale(Right(_away), (i - _all.Length * .5f) * 4.5f), 7.4f + .9f * Dice(i, 9), .08f); c.Flight = 1; }
                if (_since == 50) w.Cue("leaves", middle, .8f); if (_since > 1500 || _since > 420 && Far(middle, w.Hunter.Feet) > 100) Over = true; break;
        }
        foreach (var c in _all) c.Settle(w);
    }
    public override void Draw(Canvas canvas) { foreach (var c in _all) c.Draw(canvas, 150); }
}

/// <summary>A flock on a field. Heads up, one call, and all of them are in the air, away from what comes. They come down again elsewhere, until somebody has troubled them three times.</summary>
internal sealed class Rooks : Wary.Band
{
    private readonly int _count; private Vector3 _from, _to; private int _gone, _flights, _called; private float _uneasy, _before, _lived, _livedBefore; private Vector3 _what; public bool Flies => _gone > 0; /// <summary>They have found something on the road and give it up only at the last moment.</summary>
    public bool Bold { get; init; } private const int Last = 960;
    public Rooks(Wary.Ground_ home) : base(home) { _to = _from = home.Spot; _count = 8 + (int)(Dice(0, 5) * 6.99f); }
    public override Vector3 Middle => _to;
    public override void Tick(ProjectGame w, Wary all)
    {
        (_before, _livedBefore) = (_uneasy, _lived); _lived += (.5f + .8f * _uneasy) / 60; if (_gone > 0) { _gone++; if (_gone is 30 or 100 or 210) w.Cue("caw", Mix(_from, _to, _gone / 300f) + new Vector3(0, 9, 0), .9f); if (_gone == Last) { _gone = 0; _from = _to; if (_flights == 3) Over = true; } return; }
        var most = all.Most(_to, Bold && _flights == 0 ? .26f : .8f); _uneasy = Mix(_uneasy, Math.Clamp((most.Much - .42f) / .5f, 0, 1), .08f); if (_uneasy > .5f && _called == 0) { _called = 1; w.Cue("caw", _to + new Vector3(0, .4f, 0), .6f); } else if (_uneasy < .1f) _called = 0;
        if (most.Much < 1 || _uneasy < .3f) return; _flights++; _gone = 1; _what = most.At; _from = _to; var away = Unit(Flat(_to - _what)); float worth = -1e9f; Vector3 best = default;
        // Where they come down it is open and flat, and nobody is there.
        for (int i = 0; i < 9; i++) { var way = Unit(away + Scale(Right(away), (Dice(i, 10 + _flights) - .5f) * 2.2f)); var at = Ground.On(_from + Scale(way, 42 + 34 * Dice(i, 20 + _flights))); if (at.Y < Isle.Sea + 1.5f) continue; float full = 0; foreach (var p in Ground.Around(at)) if (Far(p.Foot, at) < 5) full++; float good = -full - MathF.Abs(at.Y - _from.Y) * .15f - all.Most(at).Much * 4; if (good > worth) (worth, best) = (good, at); }
        if (best == default || _flights == 3) best = Ground.On(_from + Scale(away, 170)); _to = best; w.Cue("wings", _from + new Vector3(0, 1, 0), 1.2f); w.Cue("caw", _from + new Vector3(0, 2, 0), 1.2f);
    }

    // ---- For the eye alone
    private readonly Crow.Many _many = new(); private static float Smooth(float a, float b, float x) => Grain.Smooth(a, b, x);
    private Vector3 Seat(Vector3 at, int i, int salt) { float a = i * 2.4f + salt, r = .5f + 4.2f * MathF.Sqrt(Dice(i, 30 + salt)); return Ground.On(at + new Vector3(MathF.Sin(a) * r, 0, MathF.Cos(a) * r), .012f); }
    public override void Draw(Canvas canvas)
    {
        var see = _gone > 0 ? Mix(_from, _to, Math.Clamp(_gone / 600f, 0, 1)) : _to; if (!canvas.Sees(see + new Vector3(0, 3, 0), _gone > 0 ? 45 : 7, 170)) return; _many.Eye = canvas.Eye; float uneasy = float.Lerp(_before, _uneasy, canvas.Blend), lived = float.Lerp(_livedBefore, _lived, canvas.Blend), gone = _gone == 0 ? 0 : (_gone - 1 + canvas.Blend) / 60;
        for (int i = 0; i < _count; i++)
        {
            int flight = _gone > 0 ? _flights - 1 : _flights; var a = Seat(_gone > 0 ? _from : _to, i, flight); float t = gone - (.02f + .7f * Dice(i, 5));
            if (_gone == 0 || t < 0) { Sits(a, i, flight, _gone > 0 ? 1 : uneasy); continue; }
            var b = Seat(_to, i, flight + 1); float far = Vector3.Distance(a, b), whole = far / 8.5f + 3.2f + 1.6f * Dice(i, 12); if (t >= whole) { Sits(b, i, flight + 1, .3f); continue; }
            // Up first, then in a wide bow with the others, and down against the wind.
            var side = Vector3.Normalize(new Vector3(-(b - a).Z, 0, (b - a).X)); float high = 5.5f + 6 * Dice(i, 13), bow = (Dice(0, 14 + flight) - .5f) * 34 + (Dice(i, 15) - .5f) * 14;
            Vector3 Path(float s) { float u = Math.Clamp(s / whole, 0, 1), e = Smooth(0, 1, u) * .75f + u * .25f; var p = Vector3.Lerp(a, b, e) + side * MathF.Sin(MathF.PI * e) * bow; p.Y = float.Lerp(a.Y, b.Y, e) + high * MathF.Pow(MathF.Sin(MathF.PI * MathF.Pow(u, .72f)), 1.15f); float floor = Ground.Height(p.X, p.Z) + .1f * MathF.Min(1, MathF.Min(s, whole - s)); if (p.Y < floor) p.Y = floor; return p + new Vector3(0, .25f * MathF.Sin(s * 1.7f + i) * MathF.Sin(MathF.PI * u), 0); }
            var here = Path(t); var way = Path(t + .06f) - here; var later = Path(t + .3f) - Path(t + .24f); float turn = Vector3.Cross(way, later).Y / MathF.Max(1e-6f, way.LengthSquared()); float ends = Smooth(whole - 1.3f, whole - .2f, t), strength = t < 2 ? 1 : MathF.Max(ends, .30f + .6f * Smooth(-.1f, .5f, MathF.Sin(t * 1.9f + i)));
            _many.Fly(here, way.LengthSquared() < 1e-8f ? new(0, 1, -.01f) : way, Math.Clamp(turn * 2.4f, -.7f, .7f), t * (5.4f - Smooth(1, 4, t) * 1.5f) + Dice(i, 16), strength, MathF.Sin(t * 4 + i * 2) > .82f);
        }
        _many.Draw(canvas.Scene);
        void Sits(Vector3 at, int i, int salt, float wary)
        {
            float clock = lived * (.8f + .4f * Dice(i, 6)) + Dice(i, 7) * 50, turn = MathF.Tau * Dice(i, 40 + salt); int now = (int)MathF.Floor(clock); float turned = Smooth(0, .10f, clock - now); int id = Home.Seed * 7 + i * 97;
            static float Roll(int k, int s) => SeededNoise.At(k, s, 0, 9341); Vector2 Look(int n) => new((Roll(id + n, 8) - .5f) * 2.4f, (Roll(id + n, 9) - .4f) * .5f); var look = Vector2.Lerp(Look(now - 1), Look(now), turned); var to = _what - at; float eye = MathF.Atan2(to.X, -to.Z) - turn; eye -= MathF.Round(eye / MathF.Tau) * MathF.Tau; if (_what != default) look = Vector2.Lerp(look, new(Math.Clamp(eye, -1.7f, 1.7f), .15f), Smooth(.35f, .7f, wary + .2f * Dice(i, 10)));
            float peck = .75f * Smooth(.10f, .45f, MathF.Sin(clock * 1.3f + i)) * (.6f + .4f * MathF.Abs(MathF.Sin(clock * 9))) * (1 - wary); bool calls = wary > .5f && Roll(id + now, 11) > .7f && clock - now is > .2f and < .55f; _many.Sit(at, turn, peck + .16f * wary + (calls ? .22f : 0), look, calls);
        }
    }
}

/// <summary>
/// Frogs, each at its own place, in the evening, at night and in the rain. They fall silent round whoever goes there and begin again behind. A hole in their choir that is not round oneself is round somebody else.
/// </summary>
internal static class Choir
{
    private const float Cell = 7; private const int Near = 4;
    private sealed class All { public readonly Dictionary<(int, int), (Vector3 At, bool Lives, int Beat)> Frogs = []; public readonly Dictionary<(int, int), long> Quiet = [], Leaps = []; public int Heard, Hushed; public float Loud = 1; }
    private static readonly ConditionalWeakTable<Wary, All> Each = [];
    /// <summary>How much of the choir farther away is still to be heard, from 0 to 1.</summary>
    public static float Loud(ProjectGame w) => Each.TryGetValue(Wary.Of(w), out var all) ? all.Loud : 1;
    /// <summary>How many are near, and how many of them are silent now, for tests.</summary>
    internal static IEnumerable<Vector3> Seen(ProjectGame w) => Each.TryGetValue(Wary.Of(w), out var all) ? all.Frogs.Values.Where(f => f.Lives).Select(f => f.At) : [];
    internal static (int Near, int Silent) Count(ProjectGame w) => Each.TryGetValue(Wary.Of(w), out var all) ? (all.Heard, all.Hushed) : default;

    /// <summary>How many live at a point: in the fields of the thousand steps, in the wet country and round ponds.</summary>
    private static float Many(Vector3 p) => Far(p, Isle.Of("terraces").At) < 95 ? .5f : Isle.At(p) == Region.Rain ? .24f : Isle.At(p) == Region.White ? .10f : 0;
    public static void Tick(ProjectGame w, Wary wary)
    {
        var me = w.Hunter.Feet; if (w.Chapter != Chapter.Free) return; var region = Isle.At(me); var all = Each.GetValue(wary, _ => new()); float rain = w.Tick % 30 == 0 || all.Heard == 0 ? Skies.Air.Over(w, me).Rain : _rain; _rain = rain;
        float night = Math.Clamp(MathF.Max(w.Hour - 17.6f, 5.4f - w.Hour) / 1.2f, 0, 1), sings = MathF.Max(night, .55f * Math.Clamp((rain - .15f) / .3f, 0, 1)); all.Heard = all.Hushed = 0; if (region is Region.Red or Region.Shut or Region.Dark || sings < .05f) { all.Loud = 1; return; }
        int x = (int)MathF.Floor(me.X / Cell), z = (int)MathF.Floor(me.Z / Cell);
        for (int a = x - Near; a <= x + Near; a++) for (int b = z - Near; b <= z + Near; b++)
        {
            if (!all.Frogs.TryGetValue((a, b), out var frog)) { if (all.Frogs.Count > 900) all.Frogs.Clear(); int id = a * 7919 + b * 131; var at = Ground.On(new((a + .1f + .8f * SeededNoise.At(id, 1, 0, 9351)) * Cell, 0, (b + .1f + .8f * SeededNoise.At(id, 2, 0, 9351)) * Cell), .05f); frog = (at, SeededNoise.At(id, 3, 0, 9351) < Many(at) && at.Y > Isle.Sea + .5f, 58 + (int)(74 * SeededNoise.At(id, 4, 0, 9351))); all.Frogs[(a, b)] = frog; }
            if (!frog.Lives) continue; if (Far(frog.At, me) > 14) all.Leaps.Remove((a, b)); all.Heard++; int own = Math.Abs(a * 53 + b * 97);
            if (wary.Most(frog.At, .42f).Much > 1) { all.Leaps.TryAdd((a, b), w.Tick); all.Quiet[(a, b)] = w.Tick + 260 + own % 240; all.Hushed++; continue; } if (all.Quiet.TryGetValue((a, b), out long until)) { if (w.Tick < until) { all.Hushed++; continue; } all.Quiet.Remove((a, b)); }
            // Some calls, then a rest, and seldom two at once.
            long t = w.Tick + own * 11; if (t % frog.Beat != 0 || t / frog.Beat % 9 > 5 || SeededNoise.At((int)(t / frog.Beat), own, 0, 9352) > sings) continue; w.Cue("frog", frog.At, .30f + .35f * SeededNoise.At(own, 6, 0, 9351));
        }
        all.Loud = all.Heard == 0 ? 1 : Mix(all.Loud, 1 - .75f * all.Hushed / all.Heard, .02f);
    }
    [ThreadStatic] private static float _rain;

    /// <summary>Those that are near enough to be seen. Each has two or three silent ones beside it, and all of them jump when one comes too close: away, twice, and into the water if there is some.</summary>
    public static void Draw(Canvas canvas, ProjectGame w)
    {
        if (!Each.TryGetValue(Wary.Of(w), out var all) || all.Heard == 0) return; int x = (int)MathF.Floor(canvas.Eye.X / Cell), z = (int)MathF.Floor(canvas.Eye.Z / Cell); List<Instance>[] kinds = [[], [], [], []];
        for (int a = x - 2; a <= x + 2; a++) for (int b = z - 2; b <= z + 2; b++)
        {
            if (!all.Frogs.TryGetValue((a, b), out var frog) || !frog.Lives) continue; float gone = all.Leaps.TryGetValue((a, b), out long at) ? (w.Tick - at - 1 + canvas.Blend) / 60 : -1; int id = a * 7919 + b * 131;
            for (int i = 0; i < 4; i++)
            {
                float D(int s) => SeededNoise.At(id * 4 + i, s, 0, 9353); var (s, c) = MathF.SinCos(MathF.Tau * D(1)); var home = frog.At + (i == 0 ? default : new Vector3(s, 0, c) * (.5f + 2.2f * D(2))); float turn = MathF.Tau * D(3), size = .8f + .5f * D(4), stretch = 0, up = 0;
                if (gone >= 0) for (int j = 0; j < 2; j++)
                {
                    float t = gone - .05f - .45f * D(5) - j * (.75f + .5f * D(6)); if (t < 0) break; var away = home - canvas.Eye with { Y = home.Y }; turn = MathF.Atan2(away.X, -away.Z) + (D(7 + j) - .5f) * 1.6f; if (j == 1) turn += .4f; float u = Math.Min(1, t / .42f), far = .55f + .5f * D(9 + j); home += new Vector3(MathF.Sin(turn), 0, -MathF.Cos(turn)) * (far * u); (stretch, up) = u < 1 ? (MathF.Sin(MathF.PI * MathF.Pow(u, .6f)), .30f * 4 * u * (1 - u)) : (0, 0);
                }
                float floor = Ground.Height(home.X, home.Z); if (Vector3.Distance(canvas.Eye, home) > 11) continue; float breath = 1 + .03f * MathF.Sin(canvas.Time * 5 + i * 2 + a);
                kinds[(D(11) < .45f ? 2 : 0) + (stretch > .25f ? 1 : 0)].Add(new(Matrix4x4.CreateScale(size * breath, size, size) * Matrix4x4.CreateRotationX(stretch > .25f ? .5f - 1.0f * (up > 0 ? MathF.Min(1, gone % 1) : 0) : 0) * Matrix4x4.CreateRotationY(-turn) * Matrix4x4.CreateTranslation(home with { Y = floor + up }), Vector4.One));
            }
        }
        for (int k = 0; k < 4; k++) Frog.Add(canvas.Scene, k, kinds[k]);
    }
}
