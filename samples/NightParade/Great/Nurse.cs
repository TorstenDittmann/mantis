using System.Numerics;
using Mantis.Core;
using Mantis.Rendering;
using MantisProject.Blade;
using MantisProject.Pass;
using static MantisProject.Exact;

namespace MantisProject.Great;

/// <summary>What she who lies in the wall does.</summary>
internal enum Care { Gone, Sleeps, Wall, Reaches, Lets, Stands, Sweeps, Reels, Feeds, Stops, Falls, Lies }

/// <summary>
/// She who gave of her own flesh so that a village did not starve. What you look at stands still, and what you do not look at grows: she too never moves while somebody sees her.
/// Steel in her own body closes again. Only what her roots have drawn out of her is lost when one cuts them, see <see cref="Creeper"/>.
/// When she has given half, the light goes out between two beats. In the dark everything grows, and she comes, one step in each darkness. Not to you: to the grave, which is hers.
/// </summary>
internal sealed class Nurse : Foe
{
    public const int Head_ = 0, Chest = 1, Belly = 2, ArmL = 3, ArmR = 4, LegL = 5, LegR = 6; private const float Size = NurseBones.Size;
    /// <summary>How long she lifts her arm in the wall and in the room, and how long the dark needs until she has made her step.</summary>
    public const int Reach = 42, Winds = 58, Blow = 6, Step = 34;
    private readonly ProjectGame _w; private readonly SeededRandom _dice; public readonly Creeper[] Roots_;
    public Care Mood { get; private set; } = Care.Gone; public int Ticks { get; private set; } public int Age { get; private set; }
    /// <summary>The light is out. And how long until it changes.</summary>
    public bool Dark { get; private set; } public int Turns { get; private set; } = 330;
    public int Nights { get; private set; }
    /// <summary>How long this darkness lasts: from one breath to two.</summary>
    private int Long => Patient ? 76 : 70 + Math.Min(110, 16 * Nights);
    /// <summary>She cannot give any more, and goes to the grave whoever stands there.</summary>
    public bool Spent { get; private set; }
    public bool Patient { get; init; }
    /// <summary>When she asks the hunter not to look, see <see cref="NurseGift"/>. And what she has given is no longer hers.</summary>
    public readonly NurseGift Gift; public void Gives(float much) => Health = MathF.Max(1, Health - much);
    /// <summary>What one looks at stands still. Nobody can guess that who is held by the leg.</summary>
    public override (string Do, Vector3 At)? Helps
    {
        get
        {
            var h = _w.Hunter; if (Soon >= 0 && !Spent && Far(h.Feet, Feet) < (Mood == Care.Reaches ? 3.4f : 3.1f)) return Seen ? ("Keep your eyes on her, and go back", Head) : Dot(Unit(Flat(Feet - h.Feet)), Unit(Flat(h.Sight))) > .6f ? ("[guard] In the dark she moves. Turn her hand away", Head) : ("She lifts her hand behind you. Look at her", Head); if (Roots_.FirstOrDefault(r => r.Mood == Creeps.Holds) is { } tied) return ("[fire] Cut the root that has your leg", tied.Line[^Math.Min(2, tied.Line.Count)]); if (Open) return ("[fire] Cut her now", Heart);
            if (Mood == Care.Feeds) return ("Do not look at her. Look at the ground behind you", h.Feet + Scale(Unit(Flat(h.Feet - Feet)), 1.6f)); if (Spent) return ("She only wants to go to her grave. Let her pass", Roots.Grave);
            return Roots_.Where(r => r.Alive).OrderBy(r => Far(r.Tip, h.Feet)).FirstOrDefault() is { } near ? ("Look at the root: what you look at stands still. [fire] Cut it when it is near", near.Tip) : ("What you do not look at grows. Look round for roots", Heart);
        }
    }
    /// <summary>For the tests.</summary>
    public int Cuts, Held, Blows; private Vector3 _from, _faced = new(0, 0, 1), _goes; private bool _met; private int _calls, _still, _burnt = -1; private bool _scorched;
    /// <summary>In the grave.</summary>
    public bool Down; public float Gone_;

    /// <summary>Whoever has fallen in the second half has not lost the first one: only a little of it has grown again.</summary>
    public void Halfway() => Health = MathF.Min(Health, 58);

    public Nurse(ProjectGame w, int seed) : base(7) { _w = w; Gift = new(w); _dice = new SeededRandom(seed, 67); Health = 100; Roots_ = [.. Enumerable.Range(0, 6).Select(i => new Creeper(w, i, new SeededRandom(seed * 7 + i, 71)) { Wait = 50 + 70 * i })]; }
    public override Vector3 Ink => new(.34f, .40f, .10f); public override bool Here => Mood != Care.Gone; public override bool Hostile => Mood is Care.Wall or Care.Reaches or Care.Lets or Care.Stands or Care.Sweeps or Care.Reels or Care.Feeds; public override bool Open => Mood == Care.Reels || Unguarded > 0; public override bool Dry => true;
    public override bool Treads => false; public override bool Fills => true; public override float Force => Patient ? .6f : 1; public override Vector3 Striker => From(_pose.WristR); private Vector3 From(Vector3 p) => Feet + Scale(Right(Ahead), p.X * Size) + new Vector3(0, p.Y * Size, 0) - Scale(Ahead, p.Z * Size); public override Vector3 Head => Body[Head_].A; public override Vector3 Heart => Mix(Body[Chest].A, Body[Chest].B, .5f);
    public bool Late => Mood is Care.Lets or Care.Stands or Care.Sweeps or Care.Reels or Care.Feeds or Care.Stops;
    public override string ToString() => $"{Mood} {Ticks} health {Health:F0} dark {Dark} {Turns} nights {Nights} cuts {Cuts} held {Held} blows {Blows} at {Feet - Roots.Middle:F1} roots {string.Join(" ", Roots_.Select(r => r.Mood == Creeps.Waits ? "." : $"{r.Mood.ToString()[0]}{r.Long:F0}"))}";
    /// <remarks>If one only watches, and cuts nothing, the light stops for one beat after a while, and in that beat everything grows.</remarks>
    public void Go(Care mood) => (Mood, Ticks, _met) = (mood, 0, false);
    public void Place(Vector3 at, Vector3 ahead, Care mood) { Feet = at; Ahead = Unit(Flat(ahead)); (_from, _faced) = (Feet, Ahead); Go(mood); Stand(); Array.Copy(Body, Before, Body.Length); }
    /// <summary>Somebody sees her, and she stands still.</summary>
    public bool Seen => Creeper.Sees(_w, Feet + new Vector3(0, 1.3f, 0), Dark, .55f);

    public override void Tick()
    {
        Array.Copy(Body, Before, Body.Length); (_from, _faced) = (Feet, Ahead); Age++; Ticks++; var h = _w.Hunter; var n = Roots.Of(_w); if (Mood == Care.Gone) return; bool seen = Seen, fights = Hostile;
        // ---- The light. In the first half it beats, and quicker with what she has lost. Then it goes out, and comes back.
        n.Snap = Late || Mood is Care.Falls or Care.Lies; if (Mood is Care.Sleeps or Care.Wall or Care.Reaches) { n.Light = .62f; n.Rate = .16f + .30f * (1 - Health / 100); if (fights) { if (++_still > 900) { if (_still == 901) _w.Cue("sap-stops", Roots.Middle + new Vector3(0, 2, 0), 1); (Dark, n.Snap, n.Light) = (true, true, 0); if (_still > 964) (_still, Dark) = (300, false); } else Dark = false; } }
        if (Late)
        {
            if (Mood is not (Care.Stops or Care.Feeds) && --Turns <= 0) { Dark = !Dark; if (Dark) { Nights++; Turns = Long; _w.Cue("sap-stops", Roots.Middle + new Vector3(0, 2, 0), 1); Choose(); } else { Turns = Math.Max(150, 290 - 20 * Nights) + (Patient ? 120 : 0); _w.Cue("sap-beats", Roots.Middle + new Vector3(0, 2, 0), 1); } }
            if (Mood == Care.Stops) Dark = false; n.Light = Dark ? 0 : Mood == Care.Stops ? .55f : Mood == Care.Feeds ? .40f : .72f; n.Rate = Mood == Care.Feeds ? .14f : .30f + .05f * Math.Min(8, Nights); n.Depth = .36f;
            // The gaps in the wall close a little further in every darkness.
            if (Dark) for (int g = 0; g < 6; g++) n.Shut[g] = MathF.Min(.55f, n.Shut[g] + .0018f);
        }
        // ---- What grows. Two at a time, later more. Whoever cannot give any more has nothing left that grows.
        bool learns = Mood == Care.Sleeps; int most = learns || !fights || Spent || Mood == Care.Feeds ? 0 : Patient ? 2 : Late ? Nights > 2 ? 6 : 5 : Health < 74 ? 4 : 3, out_ = Roots_.Count(r => r.Mood is not (Creeps.Waits or Creeps.Withers)); foreach (var r in Roots_) { r.Turned = Mood == Care.Feeds; bool was = r.Mood == Creeps.Waits, holds = r.Mood == Creeps.Holds; r.Tick(Dark, Late && !Patient ? 1.40f : .92f, out_ < most, Patient); if (was && r.Alive) { out_++; if (Late && !Patient) Across(r)?.Begins(); } if (!holds && r.Mood == Creeps.Holds) Held++; r.Calm = learns; r.Keen = Late && !Patient; if (!fights && !learns && r.Alive) r.Dies(false); }
        if (h.JustSwung && (fights || learns)) { Creeper? best = null; int at = -1; float least = 9; foreach (var r in Roots_) { int k = r.Meets(); if (k >= 0 && Far(r.Line[k], h.Feet) < least) (best, at, least) = (r, k, Far(r.Line[k], h.Feet)); } if (best != null) Severs(best, at); }
        if (fights) foreach (var r in Roots_) if (r.Catches() is >= 0 and var burns) Severs(r, burns, true);
        // ---- She herself.
        switch (Mood)
        {
            // She teaches it without a word. The light stops for one beat, and then a root lies there. It stands still. Something creaks behind you, and when you turn back, the first one is closer.
            case Care.Sleeps:
                n.Snap = Age < 60; if (Age < 40) n.Light = 0; if (Age == 1) _w.Cue("sap-stops", Roots.Middle + new Vector3(0, 2, 0), 1); if (Age == 24) Front(1)?.Lies(h.Feet, 13); if (Age == 330) { var r = Front(-1); if (r != null) { _w.Cue("roots-grow", Roots.Foot(r.Gap, .5f), 1.3f); r.Lies(h.Feet, 5); } } if (Age == 760 && !Favour.None && !Repairs.Smokes(_w)) _w.Once("At the foot of the grave stands cold incense. Round it nothing grows.", 280); break;
            case Care.Wall: if (Health <= 50) { Go(Care.Lets); _w.Facts["roots.half"] = "1"; Dark = true; Turns = 110; Nights = 1; _w.Cue("sap-stops", Roots.Middle + new Vector3(0, 2, 0), 1.3f); _w.Stop(3); return; } if (Far(h.Feet, Feet) < 3.1f && Ticks > 150 && !seen && h.Act is not (Act.Down or Act.Thrown)) { Go(Care.Reaches); _w.Cue("roots-grow", Heart, 1); } break;
            case Care.Reaches: if (seen && Ticks < Reach) { Ticks--; break; } if (Ticks > Reach + 60) Go(Care.Wall); break;
            // She lets go of the wall.
            case Care.Lets: if (Ticks == 24) { _w.Cue("roots-tear", Feet, 1.4f); _w.Quake(Feet, .5f); } if (Ticks == 60) { Feet = Roots.Bed(0, -7.4f); _from = Feet; } if (!Dark) { Go(Care.Stands); _w.Speak("“It is late,” she says. “I am going to bed.”", 320); } break;
            case Care.Stands:
                if (Gift.Now(this)) { Go(Care.Feeds); Gift.Begins(this); break; } Turn(h.Feet, seen); if (Nights >= 2 && !Dark && !Spent && Ticks > 30 && h.Lamp.Yours && !h.Lamp.Taken) _w.Once("Her roots are dry wood. [lamp] Hold up your light and [fire] throw it.", 260); if (Dark && !seen) Goes(); if (AtEdge) { Go(Care.Stops); Dark = false; foreach (var r in Roots_) r.Dies(false); _w.Cue("sap-beats", Roots.Middle, 1); break; }
                if (!Spent && Far(h.Feet, Feet) < 2.3f && !seen && Ticks > 40 && h.Act is not (Act.Down or Act.Thrown)) { Go(Care.Sweeps); _w.Cue("roots-grow", Heart, 1.2f); } break;
            case Care.Feeds: if (!Gift.Tick(this, Ticks, seen)) { Turns = 1; Go(Care.Stands); } break;
            case Care.Sweeps: if (seen && Ticks < Winds) { Ticks--; if (++_calls > 200) { _calls = 0; Go(Care.Stands); } break; } if (Ticks > Winds + Blow + 40) Go(Care.Stands); break;
            case Care.Reels: if (Ticks > (_scorched ? 150 : Patient ? 110 : 74)) Go(Care.Stands); break;
            case Care.Stops: Turn(Roots.Grave, seen); break;
        }
        // Face to face one would see only her cloth. She gives way for nobody, so the hunter does.
        if ((Mood is Care.Stands or Care.Sweeps or Care.Reels) && h.Act is not (Act.Held or Act.Down) && Flat(h.Feet - Feet) is var off && Length(off) is > .01f and < 1.5f and var near) h.Shove(Scale(off, MathF.Min(.06f, (1.5f - near) * .3f) / near));
        Stand(); Shape();
    }

    /// <summary>The root whose gap lies most before the hunter (1) or most behind them (-1).</summary>
    private Creeper? Front(int side) => Roots_.Where(r => r.Mood == Creeps.Waits).OrderByDescending(r => side * Dot(Unit(Flat(Roots.Foot(r.Gap, .5f) - _w.Hunter.Feet)), Unit(Flat(_w.Hunter.Sight)))).FirstOrDefault();
    /// <summary>In the second half they come in pairs from opposite sides, so that whoever turns to one calls the other.</summary>
    private Creeper? Across(Creeper one) { var way = Unit(Flat(Roots.Foot(one.Gap, .5f) - Roots.Middle)); Creeper? best = null; float least = -.2f; foreach (var r in Roots_) if (r.Mood == Creeps.Waits && Dot(Unit(Flat(Roots.Foot(r.Gap, .5f) - Roots.Middle)), way) is var d && d < least) (best, least) = (r, d); return best; }
    private void Severs(Creeper r, int at, bool fire = false)
    {
        float cost = r.Worth * (r.Mood == Creeps.Holds ? .4f : Patient ? 1.4f : 1); /* It has drunk from you, and she has that already. */ if (fire) { cost *= 1.6f; _w.Once("The fire runs along the root to where it came from.", 200); } r.Cut(at, fire); Cuts++; _still = 0; _w.Stop(cost > 6 ? 4 : 2); if (cost < 2.5f) { _w.Once("It was short. It has cost her nothing, and it will come back.", 300); return; }
        Roots.Of(_w).Flinch = 40; if (!Late) Health = MathF.Max(50, Health - cost); else { Health -= cost * .62f; if (Health <= 0) { Health = 0; Spent = true; foreach (var o in Roots_) o.Dies(false); _w.Tell("Nothing grows any more.", 260); } } _w.Once("All that it had grown came out of her.", 300);
    }

    /// <summary>The edge of the grave, beside the board with the names.</summary>
    private static Vector3 Edge => Roots.Bed(1.50f, -.70f);
    private bool AtEdge => Far(Feet, Edge) < .35f;
    /// <summary>What she does in this darkness: one step toward the grave, or toward whoever stands between.</summary>
    private void Choose() { var h = _w.Hunter; var way = Flat(Edge - Feet); float l = Length(way); var to = Flat(h.Feet - Feet); float along = Dot(to, Unit(way)), off = Length(to - Scale(Unit(way), along)); bool between = !Spent && along > -.2f && along < l + 1.0f && off < 1.25f; _goes = between ? h.Feet : Edge; }
    private void Goes()
    {
        int t = Long - Turns; if (t < 6 || t > 6 + Step) return; float left = Far(_goes, Feet), stop = _goes == Edge ? 0 : 1.8f; if (left <= stop + .02f) return; float most = (Spent ? 2.1f : .80f) / Step; if (t % 16 == 7) _w.Cue("roots-step", Feet, 1);
        var by = Scale(Unit(Flat(_goes - Feet)), MathF.Min(most, left - stop)); var next = Feet + by; var o = next - Roots.Middle; Feet = Roots.Bed(o.X, o.Z);
    }
    private void Turn(Vector3 to, bool seen) { if (seen) return; var way = Flat(to - Feet); if (Length(way) > .3f) Ahead = Unit(Mix(Ahead, Unit(way), .10f)); }

    /// <summary>Ticks until the blow is there.</summary>
    public override int Soon => _met ? -1 : Mood == Care.Reaches && Ticks <= Reach + 2 ? Reach + 2 - Ticks : Mood == Care.Sweeps && Ticks <= Winds + 2 ? Winds + 2 - Ticks : -1;
    public override string NowComes => Mood == Care.Reaches ? "nurse.hand" : "nurse.sweep";
    public override Lands? Marks => _met ? null : Mood == Care.Reaches ? Blade.Lands.Fan(Feet, Ahead, 3.0f, .35f, Reach - Ticks, Reach, Tone.Wind, Blow) : Mood == Care.Sweeps ? Blade.Lands.Fan(Feet, Ahead, 2.55f, .35f, Winds - Ticks, Winds, Tone.Wind, Blow) : null;
    public override void Touch()
    {
        var h = _w.Hunter; if (_met) return; bool wall = Mood == Care.Reaches, room = Mood == Care.Sweeps; int hits = wall ? Reach : Winds; if (!wall && !room || Ticks < hits || Ticks > hits + Blow) return; var to = Flat(h.Feet - Feet); if (Length(to) > (wall ? 3.0f : 2.55f) || Dot(Unit(to), Ahead) < .35f) return;
        var a = h.Struck(wall ? 13 : 16, Feet, true, wall ? "nurse.hand" : "nurse.sweep"); if (a == Answer.Miss) return; _met = true; Blows++; if (a == Answer.Parried && room) { Go(Care.Reels); _scorched = false; }
    }

    public override Blade.Coat Wears(int part) => Blade.Coat.Wood; public override Blade.Drift? Drifts => Blade.Drift.Earth; public override float Recoils => .9f;
    public override void Topples(Vector3 at) { if (Late && Mood is Care.Stands or Care.Sweeps) { Go(Care.Reels); _scorched = false; } }
    public override void Anew(int ticks) { if (Open) Ticks = Math.Max(2, Ticks - ticks); }
    public override float Wound(int part, float force, Vector3 at, string how)
    {
        if (!Hostile) return 0;
        // She is wood, and dry. Oil that burns on her she tears off with both hands, once in each darkness, and that long she stands open.
        if (how == "fire") { _w.Cue("roots-tear", at, 1); Hurt[part] += force; Roots.Of(_w).Flinch = 40; bool first = _burnt != Nights; _burnt = Nights; if (!first || Spent) return .1f; float burns = force * .7f; Health = MathF.Max(Late ? 1 : 50, Health - burns); if (Late && Mood is Care.Stands or Care.Sweeps) { Go(Care.Reels); _scorched = true; _w.Once("She tears at the fire with both hands. Now.", 160); } return burns; }
        _w.Cue("roots-cut", at, .7f); Hurt[part] += force; if (Open && Late && !Spent) { float cost = MathF.Min(force * .4f, 9); Health = MathF.Max(1, Health - cost); return cost; }
        _w.Once("The cut has closed again while you looked at it.", 300); return .1f;
    }

    // ---------------------------------------------------------------- the body

    private void Stand()
    {
        if (Down) { for (int i = 0; i < 7; i++) Body[i] = new(Feet, Feet, .05f); return; } Vector3 P(float x, float y, float z) => Feet + Scale(Right(Ahead), x * Size) + new Vector3(0, y * Size, 0) + Scale(Ahead, z * Size); float bow = Mood is Care.Stops ? .10f : 0, fall = Mood == Care.Falls ? Math.Clamp(Ticks / 60f, 0, 1) : 0, k = 1 - .62f * fall;
        Body[Head_] = new(P(0, 1.50f * k, .03f + bow), P(0, 1.44f * k, .03f + bow), .17f); Body[Chest] = new(P(0, 1.12f * k, 0), P(0, 1.27f * k, bow * .6f), .22f); Body[Belly] = new(P(0, .80f * k, -.03f), P(0, 1.0f * k, 0), .20f); foreach (int s in (int[])[0, 1]) { float x = s == 0 ? -1 : 1; Body[ArmL + s] = new(P(.19f * x, 1.24f * k, 0), P(.24f * x, .85f * k, .10f), .10f); Body[LegL + s] = new(P(.10f * x, .06f, 0), P(.09f * x, .78f * k, 0), .17f); }
    }

    /// <summary>What only the picture knows.</summary>
    private readonly NurseMotion _motion = new(); private SatoriPose _pose = NursePose.Wall; private int _posed = -1; private Vector3 _wall; private bool _free; private float _dryWas;
    private void Shape()
    {
        if (_posed == Age) return; bool cut = _posed < 0; _posed = Age; var h = _w.Hunter; bool seen = !cut && Seen && Mood is not (Care.Falls or Care.Reels or Care.Feeds) && !(Mood is Care.Reaches && Ticks >= Reach || Mood == Care.Sweeps && Ticks >= Winds); static float S(float x) => Easing.Smooth(x); float t = Ticks;
        Vector3 Gaze(Vector3 at, float up = .6f) { var o = at - Head; o = new Vector3(Dot(Flat(o), Right(Ahead)), o.Y * up, -Dot(Flat(o), Ahead)); o = Unit(o); return new(Math.Clamp(o.X, -.75f, .75f), Math.Clamp(o.Y, -.9f, .4f), -MathF.Max(.45f, MathF.Abs(o.Z))); }
        var p = NursePose.Wall; float quick = .16f, shut = .25f, smile = .35f, says = 0;
        switch (Mood)
        {
            case Care.Sleeps: shut = Age < 390 ? 1 : .2f; if (Age >= 390) p.Front = Gaze(h.Eyes); break;
            // Each time one looks away she is a little different.
            case Care.Wall: if (_w.Tick / 190 % 3 == 1) p = NursePose.Gives; p.Front = Gaze(h.Eyes); p.Tilt = .22f * MathF.Sin(_w.Tick / 190 * 2.1f); break;
            case Care.Reaches: float back = S(t / Reach), out_ = S((t - Reach + 5) / 6) * (1 - S((t - Reach - 16) / 40)); p = NursePose.Gives; p.Front = Gaze(h.Eyes); p.WristR = Vector3.Lerp(new(.30f, 1.20f, -.10f), new(.02f, 1.02f, -.78f), out_); p.Spine = new(0, 1, -.10f - .55f * out_); p.CurlR = .05f + .6f * out_; quick = out_ > .1f ? .6f : .14f; _ = back; break;
            case Care.Lets: p = NursePose.Walk; quick = 1; break;
            case Care.Stands: p = Nights % 2 == 0 ? NursePose.Walk : NursePose.Stand; p.Front = _goes == Edge || Spent ? Gaze(Roots.Grave + new Vector3(0, .3f, 0)) : Gaze(h.Eyes); p.Tilt = .16f * MathF.Sin(Nights * 2.3f); float s = Nights % 2 == 0 ? 1 : -1; p.FootL.Z -= .10f * s; p.FootR.Z += .10f * s; quick = Dark ? .5f : .25f; break;
            case Care.Sweeps: float draw = S(t / Winds), hit = S((t - Winds + 3) / 6), home = S((t - Winds - 14) / 26); p = NursePose.Stand; p.Front = Gaze(h.Eyes); p.WristR = Vector3.Lerp(Vector3.Lerp(new(.46f, 1.34f, .10f), new(-.42f, .92f, -.46f), hit), p.WristR, home); p.AlongR = Vector3.Lerp(new(.5f, .7f, .2f), new(-.9f, -.1f, -.5f), hit); p.Twist = (.55f * draw * (1 - hit) - .65f * hit) * (1 - home); p.Spine = new(.10f * draw * (1 - hit), 1, .05f - .40f * hit * (1 - home)); quick = hit > .05f ? .55f : .13f; shut = .1f; break;
            case Care.Feeds: float gives = S((t - 8) / 44), stride = SinCos(Gift.Walked * 7.4f).Sin * (t > NurseGift.Asks ? 1 : 0); p = NursePose.Stand; p.Front = Gaze(h.Eyes); p.Tilt = .20f; p.Spine = new(.03f, 1, -.18f - .10f * gives); p.WristR = Vector3.Lerp(p.WristR, new(.270f, 1.130f, -.470f), gives); p.AlongR = Vector3.Lerp(p.AlongR, new(-.10f, -.42f, -1), gives); p.PalmR = Vector3.Lerp(p.PalmR, NursePose.Gives.PalmR, gives); p.ElbowR = NursePose.Gives.ElbowR; p.CurlR = .34f; p.FootL.Z -= .13f * stride; p.FootR.Z += .13f * stride; quick = .22f; shut = .12f; smile = .8f; break;
            case Care.Reels: float push = _scorched ? .55f * S(t / 8) * (1 - S((t - 118) / 30)) * (1 + .35f * MathF.Sin(t * .42f)) : S(t / 8) * (1 - S((t - 40) / 30)); p = NursePose.Stand; p.Spine = new(.12f, 1, .34f * push - .15f); p.Front = new(.2f, .25f, -1); p.WristL = new(-.44f, 1.05f, -.05f); p.WristR = new(.47f, 1.12f, .02f); quick = .3f; shut = .6f; break;
            case Care.Stops: p = NursePose.Looks; quick = .5f; shut = .55f; smile = .85f; break;
            case Care.Falls: float sink = S(t / 80); p = NursePose.Looks; p.Hips = Vector3.Lerp(p.Hips, new(0, .20f, .12f), sink); p.Spine = Vector3.Lerp(p.Spine, new(.2f, .35f, -1), sink); p.Waist = Vector3.Lerp(p.Waist, new(.05f, .7f, -1), sink); p.Front = new(0, -1, -.3f); p.KneeL = new(-.5f, .4f, -1); p.KneeR = new(.5f, .3f, -1); quick = .12f; shut = 1; Gone_ = MathF.Min(1, Gone_ + .008f); break;
            case Care.Lies: p = NursePose.Stand; p.Spine = new(0, 1, .02f); p.Front = new(.25f, -.10f, -1); p.WristL = new(-.090f, 1.020f, -.150f); p.WristR = new(.080f, .980f, -.165f); p.AlongL = new(.9f, .2f, -.1f); p.AlongR = new(-.9f, .15f, -.1f); p.PalmL = p.PalmR = new(0, 0, 1); quick = 1; shut = 1; smile = 1; break;
        }
        if (seen) p = _pose; else { _free = Mood == Care.Reaches || Mood == Care.Wall && _w.Tick / 190 % 3 == 1; _pose = cut ? p : SatoriPose.Mix(_pose, p, quick); var to = h.Eyes - Head; _motion.Shut += (shut - _motion.Shut) * .3f; _motion.Smile += (smile - _motion.Smile) * .2f; _motion.Says = says; _motion.Looks = Mood is Care.Stops or Care.Lies ? new(0, -.35f) : default; _ = to; }
        // Cloth hangs still as well while she is looked at. It falls only when nobody sees it.
        _dryWas = Gone_; if (!seen || Age % 4 == 0 && Mood == Care.Stops) _motion.Tick(_pose, cut); else _motion.Now.CopyTo(_motion.Was, 0);
    }

    public override void Draw(Canvas canvas)
    {
        if (Mood == Care.Gone) return; Shape(); var n = Roots.Of(_w); var ahead = Vector3.Normalize(Vector3.Lerp(_faced, Ahead, canvas.Blend)); var turn = Quaternion.CreateFromAxisAngle(Vector3.UnitY, MathF.Atan2(-ahead.X, -ahead.Z)); var at = canvas.Between(_from, Feet); if (Down) turn = Quaternion.Concatenate(Quaternion.CreateFromAxisAngle(Vector3.UnitY, MathF.PI), Quaternion.CreateFromAxisAngle(Vector3.UnitX, -MathF.PI / 2));
        float sap = Dark ? 0 : .10f + .16f * Health / 100; NurseLook.Draw(canvas, _motion, at, turn, sap * (1 - Gone_), float.Lerp(_dryWas, Gone_, canvas.Blend), null, Mood is Care.Sleeps or Care.Wall or Care.Reaches ? 1 : Nights < 3 && Late ? .35f : 0, Mood == Care.Feeds); foreach (var r in Roots_) RootsPicture.Draw(canvas, _w, r); bool held = Mood is Care.Sleeps or Care.Wall or Care.Reaches || Mood == Care.Lets && Ticks < 24; if (held) _wall = Feet; RootsPicture.Held(canvas, _wall, Dark ? 0 : .25f + .55f * Health / 100, held && _free, held ? 0 : 1);
        // What she brings is the only warm thing in the hall.
        if (Mood == Care.Feeds) canvas.Lights.Add(LocalLight.Point(at + Vector3.Transform(new Vector3(.34f, 1.34f, -.62f) * Size, turn), new Vector3(1, .46f, .16f) * (1.15f * Easing.Smooth((Ticks + canvas.Blend - 20) / 50)), 2.2f, false) with { Scatter = .4f, Falloff = 1.3f });
        // What little light there is lies on her, so that one never loses her in the room.
        if (!Dark && !Down) { var side = Vector3.Cross(ahead, Vector3.UnitY); var middle = at + new Vector3(0, 1.7f, 0); if (Mood == Care.Stops) { var past = Vector3.Normalize((at - canvas.Eye) with { Y = 0 } + new Vector3(0, 0, 1e-4f)); var beside = Vector3.Cross(past, Vector3.UnitY); foreach (int s in (int[])[-1, 1]) canvas.Lights.Add(LocalLight.Point(middle + past * .95f + beside * (.75f * s) + new Vector3(0, .55f, 0), new Vector3(1, .42f, .13f) * (s < 0 ? 1.7f : 1.0f), 2.5f, false) with { Scatter = 0, Falloff = 1.2f }); } canvas.Lights.Add(LocalLight.Point(middle + ahead * 1.6f + side * .9f, new Vector3(1, .68f, .40f) * (Mood == Care.Stops ? .20f : .55f), 4.5f, false) with { Scatter = 0, Falloff = 1.2f }); canvas.Lights.Add(LocalLight.Point(middle - ahead * 1.3f - side * .8f + new Vector3(0, .7f, 0), new Vector3(1, .50f, .22f) * .55f, 4, false) with { Scatter = 0, Falloff = 1.2f }); }
    }
}
