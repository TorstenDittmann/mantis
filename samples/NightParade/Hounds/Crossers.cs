using System.Numerics;
using System.Runtime.CompilerServices;
using Mantis.Core;
using MantisProject.Island;
using static MantisProject.Exact;

namespace MantisProject.Hounds;

/// <summary>
/// Animals that one cannot miss. The shy ones of <see cref="Wary"/> sit far off, in the grass or on a dead pine, and only who looks for them finds them. These step out of the wood about ten steps ahead, just when one comes there,
/// about once in three minutes on a road, and each has something of its own to do. The last of three hinds stops in the middle and looks. A fox jumps on a mouse. A sow waits on the other side until the smallest of hers is over.
/// A serow stands there as if the road were its own. Two hares chase each other round. By night a wolf goes before you for a while, and looks round once. Crows eat something in the ruts and fly up at the last moment.
/// Nobody gets anything from them.
/// </summary>
internal sealed class Crossers
{
    internal enum Who { Hinds, Fox, Boars, Serow, Hares, Wolf, Crows } private const int Kinds = 7;
    private static readonly ConditionalWeakTable<ProjectGame, Crossers> Games = []; public static Crossers Of(ProjectGame w) => Games.GetValue(w, _ => new()); internal static void Forget(ProjectGame w) => Games.Remove(w);
    public static void Tick(ProjectGame w) => Of(w).Lives(w);

    /// <summary>One animal, whatever body it has.</summary>
    internal sealed class One
    {
        public Creature? Body; public Paws? Fox; public FoxMotion? Motion; public FoxSight? Sight; public Hare? Hops; public int Late, Held, Side = 1; public Vector3 Mark; public bool Off; public float Off_;
        public Vector3 Feet => Body?.Feet ?? Fox?.Feet ?? Hops!.At;
    }
    internal sealed class Hare(Vector3 at, Vector3 ahead) { public Vector3 At = at, Was = at, Ahead = ahead, AheadWas = ahead; public float Went, WentWas, Pace; public bool Runs => Pace > 1.2f; public Hares? Look; }

    public Who Now { get; private set; } public List<One> All { get; } = []; public int Met { get; private set; }
    /// <summary>Where they cross, whereto, and which way you go there.</summary>
    public Vector3 Point { get; private set; } private Vector3 _over, _way; private int _since, _middle, _jumps; private int _quiet = 40 * 60, _wait = 90 * 60; private int _even; private float _speed; private Who? _next; private Who _last = Who.Crows, _before = Who.Crows; private bool _asked, _leaves;
    /// <summary>So many metres before you they are on the road. Small ones come nearer, or nobody sees them.</summary>
    private static float Before(Who who) => who switch { Who.Hares => 11, Who.Fox or Who.Boars => 6, Who.Wolf => 7, _ => 8 };

    private static bool May(Who who, float hour, Region at) => who switch
    {
        Who.Hinds => at != Region.Shut && hour is > 4 and < 22.5f, Who.Fox => hour is < 9.5f or > 15.5f, Who.Boars => at is Region.Red or Region.Rain or Region.White && hour is > 4.5f and < 20.5f, Who.Serow => at is Region.Shut or Region.White or Region.Dark && hour is > 5 and < 19.5f,
        Who.Hares => hour is < 9 or > 17, Who.Wolf => at is Region.Shut or Region.Dark or Region.White && hour is > 19 or < 5, _ => hour is > 5.5f and < 18.4f
    };
    /// <summary>The contracts in which one only walks from one place to another.</summary>
    private static bool Walks(ProjectGame w) => w.Running?.Id is null or "roads" or "ladle" or "helm";

    private void Lives(ProjectGame w)
    {
        var h = w.Hunter; float now = Far(h.Feet, h.FeetBefore) * 60; _speed = Mix(_speed, now, .03f); _even = MathF.Abs(now - _speed) < .3f * _speed ? _even + 1 : 0; if (All.Count > 0) { Plays(w); return; }
        if (w.Tick % 20 != 0 || w.Chapter != Chapter.Free || !Walks(w)) return; if (_speed > .3f && Isle.RoadOff(h.Feet.X, h.Feet.Z) < 9) _quiet += 20;
        if (w.Rival != null || h.Seated || w.Reading || _speed < .6f || _even < 14 || Homing.Now(w) || Company(w)) return;
        if (_next == null && (Isle.RoadOff(h.Feet.X, h.Feet.Z) > 7 || Isle.Places.Any(p => Far(p.At, h.Feet) < p.Radius + 3))) return;
        // A herd that one has just seen counts as well.
        if (Wary.Of(w).Bands.Any(b => b is Deer or Boars or Cranes && Far(b.Middle, h.Feet) < 34)) { _quiet = 0; return; }
        if (_quiet < _wait - 600 && _next == null) return; var who = _next ?? Picks(w); if (!_asked) { _asked = true; Asks(who); _next = who; return; } if (_quiet < _wait) return;
        if (!May(who, w.Hour, Isle.At(h.Feet)) && !Eager) { _asked = false; _next = null; return; }
        if (!Begins(w, who)) { _tries++; if (_tries > 30) { _tries = 0; _asked = false; _next = null; } return; }
        (_tries, _asked, _next, _quiet, Eager) = (0, false, null, 0, false); Met++; _wait = (int)(60 * (118 + 74 * SeededNoise.At(Met, 5, 0, 9651))); (_before, _last) = (_last, who);
    }
    private int _tries; internal bool Eager;
    private static bool Company(ProjectGame w) { foreach (var f in w.Foes) if (f.Here && Far(f.Feet, w.Hunter.Feet) < 60) return true; return false; }
    private Who Picks(ProjectGame w)
    {
        var at = Isle.At(w.Hunter.Feet); Who[] can = [.. Enumerable.Range(0, Kinds).Select(i => (Who)i).Where(k => May(k, w.Hour, at) && k != _last)]; if (can.Length > 2) can = [.. can.Where(k => k != _before)];
        return can.Length == 0 ? Who.Hares : can[Math.Min(can.Length - 1, (int)(SeededNoise.At(Met * 13 + _tries, (int)w.Hour, 0, 9651) * can.Length))];
    }
    private static void Asks(Who who) { switch (who) { case Who.Hinds: Pelts.Ahead(Kin.Hind); break; case Who.Fox: FoxSight.Ready(FoxCoat.Red); break; case Who.Boars: Pelts.Ahead(Kin.Boar); Pelts.Ahead(Kin.Shoat); break; case Who.Serow: Pelts.Ahead(Kin.Serow); break; case Who.Wolf: Pelts.Ahead(Kin.Wolf); break; case Who.Hares: Hares.Ahead(); break; default: Crow.Ahead(); break; } }
    private static float Pace(Who who) => who switch { Who.Hinds => 2.3f, Who.Fox => 2.5f, Who.Boars => 2.4f, Who.Serow => 1.6f, Who.Hares => 7.5f, _ => 2.6f };

    private bool Begins(ProjectGame w, Who who)
    {
        var h = w.Hunter; if (Isle.Beds.MinBy(b => Onward.On(b, h.Feet).Off) is not { } bed) return false; var (s, off) = Onward.On(bed, h.Feet); if (off > 8) return false; var road = Unit(Flat(Onward.Point(bed, s + 3) - Onward.Point(bed, s - 3))); float dir = Dot(road, h.Ahead), to = dir < 0 ? -1 : 1; if (MathF.Abs(dir) < .5f) return false;
        if (who == Who.Crows)
        {
            for (float on = 44; on < 64; on += 5) { var at = Ground.On(Onward.Point(bed, s + to * on)); if (Far(at, h.Feet) < on * .75f || !Wary.Free(at, 1.6f)) continue; var flock = new Rooks(new(Wild.Crows, at, Right(road), 9700 + Met, at, at)) { Bold = true }; Wary.Of(w).Adds(flock); return true; } return false;
        }
        float pace = Pace(who), first = SeededNoise.At(Met * 5 + _tries, 7, 0, 9651) < .5f ? -1 : 1;
        // They come from where one does not see them yet: from behind trunks or a bank, or from the side. Where the land is open, from as far away as they can.
        for (int open = 0; open < 2; open++) for (float back = open == 1 ? 34 : who == Who.Hares ? 22 : 11; back is > 10 and < 35; back += open == 1 ? -3 : 3) foreach (float side in (float[])[first, -first])
        {
            float on = Before(who) + _speed * back / pace; if (on > 72) continue; var point = Ground.On(Onward.Point(bed, s + to * on)); var way = Unit(Scale(Flat(Onward.Point(bed, s + to * on + 2) - Onward.Point(bed, s + to * on - 2)), to)); var over = Scale(Right(way), side); var start = Ground.On(point - Scale(over, back)); var end = Ground.On(point + Scale(over, 9)); float far = Far(start, h.Feet);
            if (!Wary.Free(point, 2.2f) || !Wary.Free(start, 4) || !Wary.Free(end, 4) || MathF.Abs(start.Y - point.Y) > 5 || MathF.Abs(end.Y - point.Y) > 4 || far < 20 || (open == 1 ? far < (who == Who.Hares ? 27 : 34) : Shows(h, start)) && Dot(Unit(Flat(start - h.Feet)), h.Ahead) > .62f) continue;
            (Now, Point, _over, _way, _since, _middle, _jumps, _leaves) = (who, point, over, way, 0, 0, 0, false); Fills(start); w.Cue("leaves", start, .9f); return true;
        }
        return false;
    }
    private static bool Shows(Blade.Hunter h, Vector3 at)
    {
        var to = at + new Vector3(0, .7f, 0); int thick = 0; for (int k = 1; k < 24; k++) { var m = Mix(h.Eyes, to, k / 24f); if (Ground.Height(m.X, m.Z) > m.Y) return false; foreach (var t in Ground.Around(m)) if (Far(t.Foot, m) < t.Radius + .5f && ++thick > 2) return false; } return true;
    }
    private void Fills(Vector3 start)
    {
        Creature At(Kin kin, float behind, float aside, int seed) { var c = new Creature(kin, seed); c.Place(start - Scale(_over, behind) + Scale(_way, aside), _over); return c; }
        switch (Now)
        {
            case Who.Hinds: for (int i = 0; i < 3; i++) All.Add(new() { Body = At(Kin.Hind, 3.6f * i, i == 1 ? 1.4f : 0, Met + i), Late = i }); break;
            case Who.Boars: All.Add(new() { Body = At(Kin.Boar, 0, 0, Met) }); for (int i = 1; i < 6; i++) All.Add(new() { Body = At(Kin.Shoat, 1.0f + 1.05f * i + (i == 5 ? 4.5f : 0), .25f * (i % 2), Met + i), Late = i }); break;
            case Who.Serow: All.Add(new() { Body = At(Kin.Serow, 0, 0, Met) }); break;
            case Who.Wolf: All.Add(new() { Body = At(Kin.Wolf, 0, 0, Met) }); break;
            case Who.Fox: { var m = new FoxMotion(Met % 9); All.Add(new() { Fox = new(start, _over), Motion = m, Sight = new(m, FoxCoat.Red, Size) }); break; }
            case Who.Hares: for (int i = 0; i < 2; i++) { var at = Ground.On(start - Scale(_over, 2.6f * i)); All.Add(new() { Late = i, Hops = new(at, _over) { Look = new(new(Wild.Hares, at, _over, 9800 + i, at, at)) } }); } break;
        }
    }
    private const float Size = 1.5f;

    /// <summary>So quick that it is on the road when you are ten steps before it, but never as if somebody pulled it.</summary>
    private float Times(ProjectGame w, Vector3 feet, float pace)
    {
        float left = Dot(Flat(Point - feet), _over); if (left < 1.5f || _speed < .6f) return pace; if (w.Tick % 40 == 0 && left is > 2 and < 7) w.Cue("leaves", feet, .5f); float mine = Dot(Flat(Point - w.Hunter.Feet), _way) - Before(Now); return Math.Clamp(left / MathF.Max(.6f, mine / _speed), pace * .6f, pace * 1.45f);
    }
    private void Plays(ProjectGame w)
    {
        _since++; var h = w.Hunter; float near = 99; foreach (var a in All) near = MathF.Min(near, Far(a.Feet, h.Feet)); float mine = Dot(Flat(Point - h.Feet), _way);
        // Nobody lets you touch it, and nobody waits beside a drawn blade.
        if (!_leaves && (near < (Now is Who.Hinds or Who.Serow or Who.Wolf ? 4.2f : 2.6f) || near < 11 && (h.Act == Blade.Act.Cut || h.Bow.Flown.Count > 0) || w.Rival != null || mine < -14 || _since > 60 * 50)) { _leaves = true; w.Cue("leaves", All[0].Feet, .8f); if (Now == Who.Hinds) w.Cue("hind-bark", All[^1].Feet + new Vector3(0, 1.2f, 0), .8f); }
        for (int i = 0; i < All.Count; i++) switch (Now) { case Who.Hinds: Hinds(w, All[i], i); break; case Who.Boars: Family(w, All[i], i, mine); break; case Who.Serow: Serow(w, All[i], mine); break; case Who.Wolf: Wolf(w, All[i], near); break; case Who.Fox: Fox(w, All[i], near); break; default: Chase(w, All[i], i); break; }
        for (int i = All.Count - 1; i >= 0; i--) { float far = Far(All[i].Feet, h.Feet); if (far > 78 || far > 26 && (All[i].Off || _leaves) && Dot(Unit(Flat(All[i].Feet - h.Feet)), h.Ahead) < .35f || _since > 60 * 75 && far > 34) All.RemoveAt(i); }
    }
    /// <summary>Round what stands in its way: when it has not come on for a second, it goes to one side, and the next time to the other.</summary>
    private static Vector3 Round(ProjectGame w, One a, Vector3 to, float pace)
    {
        if (w.Tick % 60 == 0) { if (Far(a.Mark, a.Feet) < .4f * pace) (a.Held, a.Side) = (80, -a.Side); a.Mark = a.Feet; } if (a.Held <= 0) return to; a.Held--; var way = Unit(Flat(to - a.Feet)); return a.Feet + Scale(Unit(Scale(way, .3f) + Scale(Right(way), a.Side)), 8);
    }
    private bool Past(One a, float by) => Dot(Flat(a.Feet - Point), _over) > by;
    private Vector3 Away(One a) => a.Feet + Scale(Unit(_over + Scale(_way, .35f)), 12);
    private void Goes(ProjectGame w, One a, float pace, float turn = .06f) { var c = a.Body!; c.Walk(Round(w, a, c.Feet + Scale(_over, 8), pace), pace, turn); }
    private void Flees(ProjectGame w, One a, float pace) { var c = a.Body!; a.Off = true; c.Flight = 1; c.Walk(Round(w, a, Past(a, -2.5f) ? Away(a) : a.Feet - Scale(_over, 12) + Scale(_way, 5), pace), pace, .10f); }

    /// <summary>Two go over. The third stops in the middle, and for as long as you do nothing it looks at you.</summary>
    private void Hinds(ProjectGame w, One a, int i)
    {
        var c = a.Body!; var h = w.Hunter; c.Begin(); (c.Graze, c.Flight, c.Alert, c.Watch) = (0, 0, .4f, null); float far = Far(c.Feet, h.Feet);
        if (_leaves) Flees(w, a, 7.6f);
        else if (i == 2 && !a.Off && Past(a, -.4f))
        {
            c.Halt(); c.Alert = 1; c.Watch = h.Eyes; if (++_middle == 40) w.Cue("foot-dirt", c.Feet, 1); if (_middle > 330 || far < 6.5f) { a.Off = true; _leaves = far < 6.5f; w.Cue("hind-bark", c.Head, .8f); }
        }
        else if (a.Off) { c.Flight = 1; c.Walk(Round(w, a, Away(a), 6.5f), 6.5f, .10f); } else { if (Past(a, 3)) a.Off = Past(a, 16); Goes(w, a, i == 0 ? Times(w, c.Feet, 2.3f) : All[0].Off ? 2.3f : MathF.Max(1.6f, All[0].Body!.Pace)); if (far < 16) c.Watch = h.Eyes; }
        c.Settle(w);
    }
    /// <summary>The sow is over first, turns round and waits. Five small ones run after her in a line, and the fifth has seen something on the way.</summary>
    private void Family(ProjectGame w, One a, int i, float mine)
    {
        var c = a.Body!; var h = w.Hunter; c.Begin(); (c.Graze, c.Flight, c.Alert, c.Watch) = (0, 0, .2f, null); var last = All[^1];
        if (_leaves) Flees(w, a, i == 0 ? 5.2f : 4.4f);
        else if (i == 0 && last != a && last.Late == 5)
        {
            if (!Past(a, 4.2f)) Goes(w, a, Times(w, c.Feet, 2.4f)); else if (!Past(last, 3.4f)) { c.Halt(); c.Alert = 1; c.Watch = mine > 0 ? h.Eyes : last.Feet; if (c.Pace < .1f) c.Face(h.Feet, .03f); if (++_middle % 150 == 20) w.Cue("boar-huff", c.Head, .6f); } else Goes(w, a, 1.9f);
        }
        else if (a.Late == 5 && Past(a, -.8f) && a.Off_ < 1) { a.Off_ += 1 / 110f; c.Halt(); c.Graze = 1; if (a.Off_ >= 1) w.Cue("yip", c.Feet, .5f); }
        else { float quick = a.Late == 5 && a.Off_ >= 1 ? 4.2f : 2.6f; Goes(w, a, Past(a, 6) ? 2 : i == 0 ? 2 : MathF.Max(quick * .8f, Times(w, c.Feet, quick))); if (a.Late == 5 && a.Off_ >= 1) c.Flight = .6f; }
        a.Off |= Past(a, 11); c.Settle(w, i == 0);
    }
    /// <summary>It stands across the road and thinks about you. It is not afraid. After a while the matter is closed for it.</summary>
    private void Serow(ProjectGame w, One a, float mine)
    {
        var c = a.Body!; var h = w.Hunter; c.Begin(); (c.Graze, c.Flight, c.Alert, c.Watch) = (0, 0, .4f, null); float far = Far(c.Feet, h.Feet);
        if (_leaves) Flees(w, a, 6.2f);
        else if (!a.Off && Past(a, -.3f)) { c.Halt(); c.Alert = _middle % 260 < 190 ? 1 : .3f; c.Watch = h.Eyes; if (++_middle == 30) w.Cue("sniff", c.Head, .9f); if (_middle % 240 == 200) w.Cue("foot-dirt", c.Feet, 1.3f); if (_middle > 620 || far < 6.2f) { a.Off = true; w.Cue("sniff", c.Head, .8f); } }
        else Goes(w, a, a.Off ? 3.4f : Times(w, c.Feet, 1.7f)); c.Settle(w);
    }
    /// <summary>It comes out before you and goes your way, always the same ten steps ahead. Once it stops and looks round, and then the road is empty.</summary>
    private void Wolf(ProjectGame w, One a, float near)
    {
        var c = a.Body!; var h = w.Hunter; c.Begin(); (c.Alert, c.Watch) = (.3f, null); c.Do("wolf");
        if (_leaves || a.Off) { a.Off = true; c.Walk(Round(w, a, Away(a), 4.6f), _leaves ? 6 : 3.2f, .08f); }
        else if (!Past(a, -1.2f) && _middle == 0) Goes(w, a, Times(w, c.Feet, 2.6f));
        else if (_middle < 640) { _middle++; bool looks = _middle is > 400 and < 520; if (looks) { c.Halt(); c.Watch = h.Eyes; } else if (near < 12 || _middle > 520) c.Walk(c.Feet + Scale(_way, 8), Math.Clamp(_speed * 1.02f + (8 - near) * .6f, 1.4f, 6), .07f); else { c.Halt(); c.Watch = h.Eyes; } }
        else a.Off = true; c.Settle(w);
    }
    /// <summary>It hears a mouse in the grass at the edge of the road, and nothing else in the world. Three times it jumps. The third time it has it.</summary>
    private void Fox(ProjectGame w, One a, float near)
    {
        var p = a.Fox!; var h = w.Hunter; p.Ticks++; Vector3? look = null;
        if (_leaves || a.Off) { a.Off = true; p.Goes(w, p.Round(Away(a)), _leaves ? 6.4f : 3); }
        else if (!Past(a, -1.5f) && _middle == 0) p.Goes(w, p.Round(p.Feet + Scale(_over, 8)), Times(w, p.Feet, 2.5f));
        else
        {
            _middle++; if (p.Act == FoxAct.Leaps) { if (p.Ticks is > FoxMotion.Up and <= FoxMotion.Down) p.Feet = Ground.Walk(p.Feet, Scale(p.Ahead, 1.5f / (FoxMotion.Down - FoxMotion.Up)), .16f); if (p.Ticks == FoxMotion.Down) w.Cue("leaves", p.Feet, .5f); if (p.Ticks > FoxMotion.Down + 34) { _middle = 1; p.Halt(_jumps == 3 ? FoxAct.Stands : FoxAct.Listens); } }
            else if (_jumps == 3) { look = h.Eyes; if (_middle > 130) a.Off = true; } else { p.Halt(FoxAct.Listens); if (_middle == 1) _turn = Unit(_over + Scale(_way, _jumps % 2 == 0 ? .9f : -.7f)); p.Face(p.Feet + Scale(_turn, 3), .10f); if (_middle > 62) { _jumps++; p.Do(FoxAct.Leaps); } }
            if (near < 3.4f) { a.Off = true; look = h.Eyes; }
        }
        a.Motion!.Tick(Scale(p.Feet, 1 / Size), p.Yaw, p.Act, p.Ticks, look is { } l ? Scale(l, 1 / Size) : null, Paws.Dark(w.Hour), p.Slope);
    }
    private Vector3 _turn;
    /// <summary>One after the other over the road, twice round on it, and off. They have no time for you.</summary>
    private void Chase(ProjectGame w, One a, int i)
    {
        var o = a.Hops!; (o.Was, o.AheadWas, o.WentWas) = (o.At, o.Ahead, o.Went); Vector3 to;
        if (a.Late == 0) { if (!Past(a, -1.5f) && _middle == 0) to = o.At + Scale(_over, 6); else if (_middle < 400 && !_leaves) { _middle++; var (s, c) = SinCos(_middle * .058); to = Point + Scale(_over, (float)s * 2.7f) + Scale(_way, (float)c * 3.4f + .006f * _middle); } else { a.Off = true; to = Away(a); } }
        else { var first = All[0]; bool alone = first == a; if (alone || first.Off && Far(first.Feet, o.At) > 12) a.Off = true; to = alone ? Away(a) : first.Feet; if (first.Off) a.Off = true; }
        float gap = Far(to, o.At), pace = a.Late == 0 ? _middle == 0 ? Times(w, o.At, 7) : 7.4f : Math.Clamp(5 + gap * 1.1f, 3, 10.5f); o.Pace = Mix(o.Pace, gap < .5f ? 0 : pace, .08f); if (gap > .1f) o.Ahead = Exact.Turn(o.Ahead, Unit(Flat(Round(w, a, to, 4) - o.At)), .13f); var on = Ground.On(Ground.Walk(o.At, Scale(o.Ahead, o.Pace / 60), .16f)); int bound = (int)(o.Went / 1.55f); o.Went += Far(on, o.At); o.At = on; if ((int)(o.Went / 1.55f) != bound) w.Cue("foot-dirt", o.At, .4f);
    }

    public static void Draw(Canvas canvas, ProjectGame w)
    {
        if (!Games.TryGetValue(w, out var n)) return; foreach (var a in n.All)
        {
            if (!canvas.Sees(a.Feet, 2, 85)) continue; if (a.Body is { } c) c.Draw(canvas, 85, true); else if (a.Sight is { } fox) { fox.Draw(canvas.Scene, canvas.Eye, canvas.Blend); if (Wary.Dark(w.Hour)) fox.Shine(canvas); }
            else { var o = a.Hops!; o.Look!.Pose(canvas.Scene, canvas.Eye, Vector3.Lerp(o.Was, o.At, canvas.Blend), Vector3.Lerp(o.AheadWas, o.Ahead, canvas.Blend), o.Runs, float.Lerp(o.WentWas, o.Went, canvas.Blend) / 1.55f, 1, 0, own: a.Late, size: 1.5f); }
        }
    }

    /// <summary>For looks: this one comes next, as soon as one walks.</summary>
    internal void Sends(Who who) { (_next, _asked, Eager, _quiet, _wait) = (who, true, true, 9999, 0); Asks(who); }
}
