using System.Numerics;
using Mantis.Core;
using Mantis.Rendering;
using MantisProject.Island;
using MantisProject.Yokai;
using static MantisProject.Exact;

namespace MantisProject.Hounds;

// Who one meets on a road. Every animal has its hours, so that the same bend is another place in the morning, at noon, in the evening and by night.
internal sealed partial class Wary
{
    /// <summary>When it is up. Deer and boars rest through the middle of the day and come down again in the evening. Hares do as they like.</summary>
    private static bool Awake(Wild kind, float hour) => kind switch
    {
        Wild.Deer => hour is > 4.2f and < 11.5f or > 14.5f and < 22.5f, Wild.Boars => hour is < 9 or > 15.5f, Wild.Hares => true, Wild.Fox => hour is < 8 or > 16.5f, Wild.Tanuki => hour is < 4.8f or > 17, _ => hour is > 5.3f and < 18.6f
    };
    public static bool Dark(float hour) => hour is > 18.2f or < 5.3f;
    private int _quiet; private Wild _last = Wild.Crows; private int _met;

    /// <summary>On each dead pine that is near sits somebody. And where nothing has crossed the way for most of a minute, something does: never twice the same after each other, never where one could see it begin.</summary>
    private void Meet(ProjectGame w)
    {
        var me = w.Hunter.Feet; if (w.Tick % 20 != 0 || Any) return;
        foreach (var g in Snags.Value)
        {
            float far = Far(g.Spot, me); if (far > 260) continue; Snag.Ahead(); if (Dark(w.Hour)) Owl.Ahead(); else Crow.Ahead(); if (far > 170 || far < (Dark(w.Hour) ? 38 : 60) || _bands.Any(b => b.Home == g || b is Perch && Far(b.Middle, g.Spot) < 4) || !Waits(w, g.Spot) && _gone.TryGetValue(g, out float when) && _day + _hour < when + 2.5f) continue;
            if (Waits(w, g.Spot) || SeededNoise.At(g.Seed, (int)((_day + _hour) / 6), 0, 9510) < .7f) _bands.Add(new Perch(g) { Night = Dark(w.Hour) }); else _gone[g] = _day + _hour;
        }
        if (w.Running != null || w.Rival != null || w.Hunter.Seated || Isle.Places.Any(p => Far(p.At, me) < p.Radius + 12) || w.Foes.Any(f => f.Here && f.Hostile && Far(f.Feet, me) < 40)) return;
        _quiet = _bands.Any(b => b is not Perch && Far(b.Middle, me) < 48) ? 0 : _quiet + 20; if (_quiet < 1000 + 1300 * SeededNoise.At(_met, 1, w.Hour > 12 ? 1 : 0, 9511)) return;
        for (int k = 0; k < 4; k++) if (Comes(w, k) is { } one) { _bands.Add(one); _last = one.Home.Kind; _quiet = 0; _met++; return; }
        _quiet -= 120;
    }
    /// <summary>Somebody on the way ahead, too far off to be seen beginning.</summary>
    private Band? Comes(ProjectGame w, int attempt)
    {
        var h = w.Hunter; Wild[] all = [.. ((Wild[])[Wild.Fox, Wild.Tanuki, Wild.Hares]).Where(k => Awake(k, w.Hour))]; if (all.Length > 1) all = [.. all.Where(k => k != _last)];
        var kind = all[(int)(SeededNoise.At(_met * 7 + attempt, 2, 0, 9511) * .999f * all.Length)]; if (Ahead(kind, h.Feet, h.Ahead, Dark(w.Hour) ? 40 : 62, _met * 7 + attempt) is not { } g) return null; var one = Come(g); if (one is Hares hare) hare.Sits(); return one;
    }
    private static Ground_? Ahead(Wild kind, Vector3 me, Vector3 way, float far, int seed)
    {
        var bed = Isle.Beds.MinBy(b => Onward.On(b, me).Off)!; var (s, off) = Onward.On(bed, me); if (off > 8) return null; float to = Dot(way, Unit(Flat(Onward.Point(bed, s + 2) - Onward.Point(bed, s - 2)))) < 0 ? -1 : 1, on = s + to * far; var road = Onward.Point(bed, on); if (Far(road, me) < far * .8f) return null;
        var along = Unit(Flat(Onward.Point(bed, on + to * 2) - road)); float side = SeededNoise.At(seed, 3, 0, 9511) < .5f ? -1 : 1; var over = Scale(Right(along), side); Vector3 spot = Ground.On(road + Scale(over, kind switch { Wild.Fox => 1.1f, Wild.Hares => 2.3f, _ => 9.5f })), across = Ground.On(road - Scale(over, 11));
        if (!Free(road, 2) || !Free(spot, 2.4f) || kind == Wild.Tanuki && !Free(across, 2.4f)) return null; return new(kind, Ground.On(road), kind == Wild.Tanuki ? Scale(over, -1) : Scale(along, -1), 9000 + seed, across, spot);
    }
    internal static bool Free(Vector3 at, float steep) => at.Y > Isle.Sea + 1 && Valley.Water(at.X, at.Z) > 1 && Lagoon.Edge(at.X, at.Z) > 1 && Blade.Marsh.Edge(at.X, at.Z) > 1 && Tarn.Outside(at.X, at.Z) > 1 && !Isle.Places.Any(q => Far(q.At, at) < q.Radius + 6) && MathF.Abs(Ground.Height(at.X + 2, at.Z) - Ground.Height(at.X - 2, at.Z)) < steep && MathF.Abs(Ground.Height(at.X, at.Z + 2) - Ground.Height(at.X, at.Z - 2)) < steep;

    /// <summary>How far such a bird sees who waits for you.</summary>
    public const float Sight = 90;
    /// <summary>Who waits for you nearest to a place, and has not moved yet.</summary>
    internal static Vector3? Danger(ProjectGame w, Vector3 at)
    {
        Vector3? best = null; float near = Sight; foreach (var foe in w.Foes) if (foe.Lurks is { } spot && Far(spot, at) is var far && far < near) (best, near) = (spot, far); return best;
    }
    private static bool Waits(ProjectGame w, Vector3 at) => Danger(w, at) != null;
    /// <summary>Whether a bird will see what waits here. Whoever is put on a road by night is put where that is so, and nowhere else.</summary>
    public static bool Watched(Vector3 at, Vector3 from) => Snags.Value.Any(g => Far(g.Spot, at) < 45 && Far(g.Spot, from) is > 40 and var far && far < Far(at, from) + 6);

    /// <summary>What an animal looks at. Somebody who hides is more to look at than somebody who walks past.</summary>
    internal (Vector3 At, float Much, bool Yours) Hidden(Vector3 at, float ears)
    {
        (Vector3 At, float Much, bool Yours) best = default; foreach (var s in _stirs) { float much = s.Reach * ears / MathF.Max(.5f, Far(at, s.At)) * (s.Yours ? 1 : 1.7f); if (much > best.Much) best = (s.At, much, s.Yours); } return best;
    }

    private static readonly List<Instance> Near = [], Distant = [];
    private static void Trees(Canvas canvas)
    {
        Near.Clear(); Distant.Clear(); foreach (var g in Snags.Value) if (canvas.Sees(g.Spot + new Vector3(0, 1.8f, 0), 2.4f, 210)) (Far(g.Spot, canvas.Eye) < 16 ? Near : Distant).Add(new(Matrix4x4.CreateRotationY(MathF.Atan2(g.Side.Z, -g.Side.X)) * Matrix4x4.CreateTranslation(g.Spot), Vector4.One));
        if (Near.Count > 0) canvas.Scene.Batches.Add(new(Snag.Mesh(false), [.. Near]) { Id = "snag", ShadowCascades = 0b0011 }); if (Distant.Count > 0) canvas.Scene.Batches.Add(new(Snag.Mesh(true), [.. Distant]) { Id = "snag-far", ShadowCascades = 0b0011 });
    }

    /// <summary>wary:owl, wary:lookout, wary:fox, wary:tanuki, wary:hare: on some road. A number takes another place, :hidden puts a foe into the wood that only the bird has seen.</summary>
    private static (Vector3 At, double Yaw)? Met(ProjectGame w, string[] words)
    {
        int skip = words.Length > 2 && int.TryParse(words[2], out int n) ? n : 0; var all = Of(w); if (words[1] is not ("owl" or "lookout" or "fox" or "tanuki" or "hare" or "road")) return null;
        w.Facts["seen.ridge"] = "1"; var g = Snags.Value[skip % Snags.Value.Length]; var from = g.View; var way = Unit(Flat(g.Road - g.View)); double Yaw(Vector3 to) => Math.Atan2(-(to.X - from.X), -(to.Z - from.Z)); if (words[1] == "road") return (from, Yaw(g.Road)); all.Any = true;
        if (words[1] is "owl" or "lookout") { all._bands.Add(new Perch(g) { Night = words[1] == "owl" }); return (from, Yaw(g.Spot)); }
        var kind = words[1] switch { "fox" => Wild.Fox, "hare" => Wild.Hares, _ => Wild.Tanuki }; for (int k = 0; k < 24; k++) if (Ahead(kind, g.Road, k % 2 == 0 ? way : Scale(way, -1), 14 + k, skip * 40 + k) is { } one) { var band = Come(one); if (band is Hares hare) hare.Sits(); if (band is Pair pair && words.Contains("dead")) pair.Dies(); all._bands.Add(band); from = Ground.On(words.Contains("close") ? one.Road + Scale(Unit(Flat(g.Road - one.Road)), 7) : g.Road); return (from, Yaw(one.Road)); }
        return (from, Yaw(g.Spot));
    }
}

/// <summary>
/// Somebody on a dead pine: by day one crow, by night the owl. It looks at whatever moves, and longest at what does not want to be seen. Whoever comes from below sees where its face points.
/// When one is almost under it, it goes to the next pine along the road, the crow with a word about you and the owl without any sound at all.
/// </summary>
internal sealed class Perch : Wary.Band
{
    public bool Night = true; private Vector3 _at, _to, _look; private int _flies, _since, _flights, _still, _calls = 200; private float _turn, _turnWas, _up, _upWas, _tilt, _tiltWas, _low, _lowWas, _whole = 1; private readonly float _body; private readonly Owl.One _owl = new(); private readonly Crow.Many _crow = new() { Size = Large }; private const float Large = 1.35f;
    /// <summary>Where it stares.</summary>
    public Vector3? Danger { get; private set; } private bool _glanced;
    public Perch(Wary.Ground_ home) : base(home) { _at = _to = Top(home); _body = MathF.Atan2(-home.Side.X, home.Side.Z) + .5f * (Dice(1) - .5f); }
    private static Vector3 Top(Wary.Ground_ g) => g.Spot + new Vector3(0, Snag.High, 0);
    public override Vector3 Middle => _flies > 0 ? _to : _at;
    private static float Turned(float a) => a - MathF.Round(a / MathF.Tau) * MathF.Tau;
    public override void Tick(ProjectGame w, Wary all)
    {
        (_turnWas, _upWas, _tiltWas, _lowWas) = (_turn, _up, _tilt, _low); Danger = null; _since++; if (_flies > 0)
        {
            if (++_flies >= _whole * 60) 
            {
                // Never does it come to nothing before one's eyes: as long as somebody is near, it flies on.
                _at = _to; _since = 0; if (_flights <= 3) _flies = 0; else if (Far(_at, w.Hunter.Feet) > 85) Over = true; else On_(Ground.On(_at + Scale(Unit(Flat(_at - w.Hunter.Feet)), 110), 12));
            }
            return;
        }
        // Its hours are over: it goes when nobody is near enough to miss it.
        if (!all.Any && Night != Wary.Dark(w.Hour) && Far(_at, w.Hunter.Feet) > 70) { Over = true; return; }
        var what = all.Hidden(_at, Night ? 1.5f : 1.1f); Danger = Wary.Danger(w, _at);
        // At whatever else moves it only glances. Where it does not look away again, somebody waits. It is never wrong.
        if (Danger is { } waits) { (_look, _still) = (waits + new Vector3(0, .9f, 0), 30); }
        else if (--_still < 0)
        {
            // An owl does not follow with its eyes, because it cannot. It turns its head, and then holds it still.
            if (what.Much > .45f && !_glanced) (_look, _still, _glanced) = (what.At + new Vector3(0, 1.1f, 0), 50, true); else { _glanced = false; int id = Home.Seed + _since / 7; _look = _at + new Vector3((SeededNoise.At(id, 1, 0, 9520) - .5f) * 30, -6 * SeededNoise.At(id, 2, 0, 9520), (SeededNoise.At(id, 3, 0, 9520) - .5f) * 30); _still = 70 + (int)(110 * SeededNoise.At(id, 4, 0, 9520)); }
        }
        var way = _look - _at; float most = Night ? 2.5f : 1.7f, turn = Math.Clamp(Turned(MathF.Atan2(way.X, -way.Z) - _body), -most, most), flat = MathF.Sqrt(way.X * way.X + way.Z * way.Z); _turn += Math.Clamp((turn - _turn) * .2f, -.13f, .13f); _up = Mix(_up, Math.Clamp(MathF.Atan2(way.Y - .4f, flat), -.75f, .3f), .15f);
        bool sees = what.Much > .8f || Danger != null; _tilt = Mix(_tilt, 0, .06f); _low = Mix(_low, Danger != null ? .85f : what.Yours && what.Much > 1.6f ? 1 : 0, .08f);
        if (--_calls < 0) { _calls = Night ? 1500 + (int)(1500 * Dice(_since, 7)) : 900 + (int)(1300 * Dice(_since, 8)); if (!sees) w.Cue(Night ? "owl" : "caw", _at, Night ? 1 : .7f); }
        // Whoever only waits does not drive it away. Whoever comes does, and so does a fight.
        if (_since < 40 || Danger != null && Far(w.Hunter.Feet, Home.Spot) > (Night ? 3.4f : 5) || what.Much < (Night ? 3.1f : 2.3f)) return;
        // Along the road to the next one, away from whoever comes. Where there is none it goes into the wood.
        var off = Unit(Flat(_at - what.At)); Wary.Ground_? next = null; float worth = 1e9f; if (_flights < 3) foreach (var g in Wary.Snags.Value) { float far = Far(g.Spot, _at); if (far is < 20 or > 330 || Dot(Unit(Flat(g.Spot - _at)), off) < .1f || Far(g.Spot, w.Hunter.Feet) < 30 || all.Bands.Any(b => b is Perch && Far(b.Middle, g.Spot) < 4)) continue; if (far < worth) (worth, next) = (far, g); }
        _flights++; if (next == null) _flights = 9; On_(next is { } n ? Top(n) : Ground.On(_at + Scale(off, 130), 9)); if (!Night) { w.Cue("wings", _at, .5f); w.Cue("caw", _at + new Vector3(0, 1, 0), 1.1f); }
    }
    private void On_(Vector3 to) { _to = to; _whole = MathF.Max(3, Far(_at, _to) / (Night ? 9.5f : 11)); _flies = 1; }
    private Vector3 Path(float t)
    {
        float u = Math.Clamp(t / _whole, 0, 1), e = u; var p = Vector3.Lerp(_at, _to, e); var side = Vector3.Normalize(new Vector3(-(_to - _at).Z, 0, (_to - _at).X)); p += side * MathF.Sin(MathF.PI * e) * (Dice(_flights, 3) - .5f) * 24; float ends = MathF.Min(t, _whole - t);
        // It falls off the branch, goes low over the ground, and rises to its seat with the last of it.
        float low = Ground.Height(p.X, p.Z) + (Night ? 3.6f : 8); p.Y = float.Lerp(p.Y, low, Grain.Smooth(0, Night ? 1.6f : 2.6f, ends)); return p;
    }
    public override void Draw(Canvas canvas)
    {
        float t = _flies == 0 ? 0 : (_flies - 1 + canvas.Blend) / 60; var at = _flies == 0 ? _at : Path(t); if (!canvas.Sees(at, 1, 210)) return; float B(float a, float b) => float.Lerp(a, b, canvas.Blend);
        if (_flies > 0)
        {
            var way = Path(t + .08f) - Path(MathF.Max(0, t - .02f)); var later = Path(t + .4f) - Path(t + .3f); float bank = Math.Clamp(Vector3.Cross(way, later).Y / MathF.Max(1e-5f, way.LengthSquared()) * .5f, -.6f, .6f), force = t < 1.6f || _whole - t < 1.2f ? 1 : .12f + .75f * Grain.Smooth(.1f, .6f, MathF.Sin(t * 1.7f)); if (way.LengthSquared() < 1e-7f) way = new(0, 0, -1);
            if (Night) _owl.Fly(at, way, bank, t * 2.3f, force, Large); else _crow.Fly(at, way, bank, t * 4, force, t < 1.2f);
        }
        else if (Night) _owl.Sit(at, _body, new(B(_turnWas, _turn), B(_upWas, _up)), B(_tiltWas, _tilt), B(_lowWas, _low), Large); else _crow.Sit(at, _body, .12f * B(_lowWas, _low), new(B(_turnWas, _turn), B(_upWas, _up) * .6f), _calls > 880 && _since % 40 < 18 && _low > .5f);
        if (Night) _owl.Draw(canvas.Scene, canvas.Eye); else { _crow.Eye = canvas.Eye; _crow.Draw(canvas.Scene); }
    }
}

/// <summary>What fox and tanuki have in common on the ground.</summary>
internal sealed class Paws(Vector3 at, Vector3 ahead)
{
    public Vector3 Feet = at, Ahead = ahead; public FoxAct Act = FoxAct.Stands; public int Ticks; public float Pace; private float _went; private int _prints;
    public void Do(FoxAct act) { if (Act != act) (Act, Ticks) = (act, 0); }
    public void Halt(FoxAct act) { Pace = 0; Do(act); }
    public void Face(Vector3 to, float share) { var way = Flat(to - Feet); if (Length(way) < .05f) return; way = Unit(way); if (Dot(way, Ahead) < -.9f) way = Right(Ahead); Ahead = Unit(Mix(Ahead, way, share)); }
    public bool Goes(ProjectGame w, Vector3 to, float pace)
    {
        float far = Far(to, Feet); if (far < .3f) return false; Do(FoxAct.Goes); Face(to, .09f); Pace = Mix(Pace, pace, .07f); var was = Feet; Feet = Ground.Walk(Feet, Scale(Ahead, MathF.Min(far, Pace / 60)), .16f); float went = Far(was, Feet); if (went < Pace / 60 * .4f) Ahead = Unit(Mix(Ahead, Right(Ahead), .25f));
        _went += went; if (_went > (Pace > 4 ? .62f : FoxMotion.Stride)) { _went = 0; Snowed.Of(w).Paw(w, Feet + Scale(Right(Ahead), _prints++ % 2 == 0 ? -.02f : .02f), Ahead, .085f, .6f); if (Pace > 3.5f && _prints % 3 == 0) w.Cue("foot-dirt", Feet, .25f); } return true;
    }
    /// <summary>The way round what stands before it. Where it has not come on for a second and a half it goes aside for a while.</summary>
    public Vector3 Round(Vector3 to)
    {
        if (++_tried % 90 == 0) { if (Far(_mark, Feet) < 1 && _tried > 90) (_aside, _turns) = (120, _turns + 1); _mark = Feet; } if (_aside-- <= 0) return to; var way = Unit(Flat(to - Feet)); return Feet + Scale(Unit(Scale(Right(way), _turns % 2 == 0 ? -1 : 1) - Scale(way, .15f * _turns)), 20);
    }
    private int _tried, _aside, _turns; private Vector3 _mark;
    public float Yaw => MathF.Atan2(Ahead.X, -Ahead.Z);
    public float Slope => MathF.Atan((Ground.Height(Feet.X + Ahead.X * .35f, Feet.Z + Ahead.Z * .35f) - Ground.Height(Feet.X - Ahead.X * .35f, Feet.Z - Ahead.Z * .35f)) / .7f);
    public static float Dark(float hour) => Math.Clamp((hour < 12 ? 6.6f - hour : hour - 17.4f) / 1.6f, 0, 1);
}

/// <summary>
/// A red fox on its way along the road, towards whoever comes. It sees you, sits down and thinks about you. Whoever stands still is passed, closer than one would believe. Whoever goes on makes it leave the road.
/// If somebody else is near, it does not look at you at all.
/// </summary>
internal sealed class Trotter : Wary.Band
{
    /// <summary>A third larger than life, or nobody would see it from the road.</summary>
    private const float Size = 1.35f; internal enum Does { Trots, Looks, Leaves }
    public Does Now { get; private set; } private readonly Paws _p; private readonly FoxMotion _body; private FoxSight? _sight; private int _since, _calm; private Vector3 _what, _off; private Vector3? _look; private readonly IReadOnlyList<Vector3> _bed; private readonly float _to; private bool _done;
    public Trotter(Wary.Ground_ home) : base(home)
    {
        _p = new(home.Spot, home.Side); _body = new(home.Seed % 9); _bed = Isle.Beds.MinBy(b => Onward.On(b, home.Road).Off)!; float s = Onward.On(_bed, home.Road).S; _to = Dot(Unit(Flat(Onward.Point(_bed, s + 2) - Onward.Point(_bed, s - 2))), home.Side) < 0 ? -1 : 1; FoxSight.Ready(FoxCoat.Red);
    }
    public override Vector3 Middle => _p.Feet;
    private void To(Does now) => (Now, _since) = (now, 0);
    private bool _night; public override void Tick(ProjectGame w, Wary all)
    { _night = Wary.Dark(w.Hour);
        _since++; _p.Ticks++; _look = null; var h = w.Hunter; var worst = all.Hidden(_p.Feet, .85f); float s = Onward.On(_bed, _p.Feet).S; bool afraid = worst.Much > (_done && worst.Yours && h.Noise < .05f ? 3.4f : 1.25f) || Far(h.Feet, _p.Feet) < 16 && (h.Act == Blade.Act.Cut || h.Bow.Flown.Count > 0);
        if (afraid && Now != Does.Leaves) { _what = worst.At; Leaves(w); }
        switch (Now)
        {
            case Does.Trots:
                if (worst.Much > .52f && !_done) { _what = worst.At; _p.Halt(FoxAct.Stands); To(Does.Looks); break; }
                // It keeps to the edge that is further from you.
                var on = Onward.Point(_bed, s + _to * 3); var over = Scale(Right(Unit(Flat(on - Onward.Point(_bed, s)))), Dot(Flat(h.Feet - on), Right(Unit(Flat(on - Onward.Point(_bed, s))))) > 0 ? -1.7f : 1.7f); if (!_p.Goes(w, on + over, 2.2f) || Far(_p.Feet, h.Feet) > 90 && _since > 600) Over = true; break;
            case Does.Looks:
                if (worst.Much > .3f) _what = worst.At; _look = _what + new Vector3(0, 1.3f, 0); if (_since < 40) _p.Face(_what, .06f); if (_since == 90 && worst.Yours) _p.Do(FoxAct.Sits); _calm = worst.Much < .62f ? _calm + 1 : 0; if (_calm > 210) { _done = true; To(Does.Trots); } else if (_since > 620) Leaves(w); break;
            case Does.Leaves: _p.Goes(w, _p.Round(_off), _since < 200 ? 6.2f : 2.6f); if (Far(_p.Feet, h.Feet) > (Wary.Dark(w.Hour) ? 45 : 70) || _since > 1500) Over = true; break;
        }
        _body.Tick(_p.Feet / Size, _p.Yaw, _p.Act, _p.Ticks, _look / Size, Paws.Dark(w.Hour), _p.Slope);
    }
    private void Leaves(ProjectGame w) { var away = Unit(Flat(_p.Feet - _what)); var side = Right(Unit(Flat(Onward.Point(_bed, Onward.On(_bed, _p.Feet).S + 1) - Onward.Point(_bed, Onward.On(_bed, _p.Feet).S - 1)))); if (Dot(side, away) < 0) side = Scale(side, -1); _off = Ground.On(_p.Feet + Scale(Unit(away + Scale(side, 1.3f)), 90)); To(Does.Leaves); w.Cue("leaves", _p.Feet, .5f); }
    public override void Draw(Canvas canvas) { if (canvas.Sees(_p.Feet, 1.2f, 100)) { (_sight ??= new(_body, FoxCoat.Red, Size)).Draw(canvas.Scene, canvas.Eye, canvas.Blend); if (_night) _sight.Shine(canvas); } }
}

/// <summary>
/// Two tanuki who want to cross the road, one behind the other. Frighten them, and the second one runs, and the first one drops dead in the middle of the way. It is a very bad actor: whoever steps back and waits sees one ear, and then it is gone.
/// </summary>
internal sealed class Pair : Wary.Band
{
    internal enum Does { Waits, Crosses, Dead, Flees }
    public Does Now { get; private set; } private readonly Paws[] _p; private readonly TanukiSight[] _sight; private int _since, _calm; private float _fallen; private Vector3 _what, _off; private readonly Vector3?[] _look = new Vector3?[2];
    public Pair(Wary.Ground_ home) : base(home) { _p = [new(home.Spot, home.Side), new(Ground.On(home.Spot - Scale(home.Side, 1.5f) + Scale(Right(home.Side), .5f)), home.Side)]; _sight = [new(home.Seed % 7), new(home.Seed % 7 + 3)]; TanukiSight.Ready(); }
    public override Vector3 Middle => _p[0].Feet;
    private void To(Does now) => (Now, _since) = (now, 0);
    private bool _night; public override void Tick(ProjectGame w, Wary all)
    { _night = Wary.Dark(w.Hour);
        _since++; var h = w.Hunter; var worst = all.Hidden(_p[0].Feet, .8f); _look[0] = _look[1] = null; foreach (var p in _p) p.Ticks++; float on = Far(h.Feet, Home.Road);
        switch (Now)
        {
            case Does.Waits: foreach (var p in _p) p.Do(FoxAct.Listens); if (on < 25 && _since > 30 || all.Any) To(Does.Crosses); break;
            case Does.Crosses:
                bool there = !_p[0].Goes(w, Home.View, .95f); if (_since > 50) _p[1].Goes(w, there ? Home.View + Scale(Home.Side, 1) : _p[0].Feet - Scale(_p[0].Ahead, 1.15f), 1.05f); if (worst.Much > .6f) _look[0] = worst.At + new Vector3(0, 1.2f, 0);
                if (worst.Much > 1) { _what = worst.At; if (Isle.RoadOff(_p[0].Feet.X, _p[0].Feet.Z) < 5.5f) { To(Does.Dead); _p[0].Halt(FoxAct.Stands); w.Cue("yip", _p[0].Feet, .8f); } else Off(w); } else if (there && _since > 300) Off(w, .9f); break;
            case Does.Dead:
                _calm = worst.Much < 1.15f ? _calm + 1 : Math.Max(0, _calm - 2); if (_since > 8) _p[1].Goes(w, Ground.On(_p[1].Feet + Scale(Unit(Flat(_p[1].Feet - _what)), 20)), 5.4f); if (_since == 13) w.Cue("foot-dirt", _p[0].Feet, 1.2f);
                // Now and then it looks whether one is still there.
                if (_since % 170 > 150) _look[0] = _what + new Vector3(0, 1.2f, 0); if (_calm > 260 || _since > 1500 && worst.Much < 3) Off(w); break;
            case Does.Flees: foreach (var p in _p) p.Goes(w, p.Round(_off), _pace); if (_since > 1500 || _p.All(p => Far(p.Feet, h.Feet) > (Wary.Dark(w.Hour) ? 42 : 65))) Over = true; break;
        }
        _fallen = Now == Does.Dead ? MathF.Min(1, _fallen + (.03f + .10f * _fallen)) : MathF.Max(0, _fallen - .06f); _sight[0].Fallen = _fallen; for (int i = 0; i < 2; i++) _sight[i].Tick(_p[i].Feet, _p[i].Yaw, _p[i].Act, _p[i].Ticks, _look[i], Paws.Dark(w.Hour), _p[i].Slope);
    }
    private float _pace = 5.2f;
    /// <summary>For stages: the first of them has just been seen on the road.</summary>
    public void Dies() { _p[0].Feet = Home.Road; _p[1].Feet = Ground.On(Home.Road - Scale(Home.Side, 1.6f)); _what = Home.Road - Scale(Right(Home.Side), 3); To(Does.Dead); }
    private void Off(ProjectGame w, float pace = 5.2f) { _pace = pace; var from = _what == default ? Home.Road : _what; _off = Ground.On(_p[0].Feet + Scale(Unit(Unit(Flat(_p[0].Feet - from)) + Scale(Home.Side, 1.1f)), 90)); To(Does.Flees); if (pace > 3) w.Cue("leaves", _p[0].Feet, .6f); }
    public override void Draw(Canvas canvas) { for (int i = 0; i < 2; i++) if (canvas.Sees(_p[i].Feet, 1.2f, 100)) { _sight[i].Draw(canvas.Scene, canvas.Eye, canvas.Blend); if (_night && _fallen < .1f) _sight[i].Shine(canvas); } }
}
