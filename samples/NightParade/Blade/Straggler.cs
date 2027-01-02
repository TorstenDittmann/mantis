using System.Globalization;
using System.Numerics;
using System.Runtime.CompilerServices;
using Mantis.Core;
using Mantis.Rendering;
using MantisProject.Skies;
using static MantisProject.Exact;

namespace MantisProject.Blade;

internal enum Alone { Away, Drills, Listens, Follows, Posted, Aids, Reels, Fights, Falls, Home }

/// <summary>
/// One armour from the marsh that has lost its army. By night it stands on the road and does what it was taught: high, low, and the other end of the spear. Whoever answers all three with the blade, and does not strike back,
/// has done what a teacher does. Then it puts the spear on the ground, and the next thing that this person does is an order. It never says a word, and neither does the game.
/// </summary>
internal sealed class Straggler(ProjectGame w) : Foe(5)
{
    private const int Chest = Soldier.Chest, Shaft = Soldier.Shaft, Skull = Soldier.Skull, Arrives = 7, Rests = 30, Pause = 74;
    /// <summary>How long each of the three strokes is drawn back. The middle one comes sooner, and the last one makes one wait.</summary>
    private static readonly int[] Winds = [40, 31, 52, Drawn]; private const int Long = 3, Drawn = 62;
    /// <summary>His thrust was turned away. Then he remembers the fourth stroke, that nobody teaches: the whole length of the spear, from as far as it reaches. If the blade meets it, the other end comes round low. Inside its point it is only a stick.</summary>
    private bool _long, _low;
    public const float Meets = 4.6f;

    public Alone Mood { get; private set; } = Alone.Away; public int Ticks { get; private set; } public int Age { get; private set; }
    /// <summary>Which of the three strokes it is, and how many of this round have been answered.</summary>
    public int Stroke { get; private set; } public int Answered { get; private set; } public int Rounds { get; private set; } public int Helped { get; private set; }
    public bool Short { get; private set; }
    public RankPose Pose, Was; public (int Age, Vector3 At) Struck_ = (-999, default); public int FellAt { get; private set; } = -999;
    /// <summary>Where he does his drill, and which way he looked before somebody came.</summary>
    public Vector3 Post { get; private set; } private Vector3 _front = new(0, 0, 1), _aim = new(0, 0, 1), _way; private bool _hit, _meant; private int _guard, _turned, _rest, _far; private Foe? _at; private float _shaft;
    /// <summary>How long this stroke is drawn back.</summary>
    public int Winds_ => Winds[Stroke];
    /// <summary>He draws the long one back.</summary>
    public bool Longs => Mood == Alone.Fights && Stroke == Long && Ticks is >= 0 and < Drawn + 8;
    /// <summary>The last knock of the spear on the ground.</summary>
    public int Knocked { get; private set; } = -999;

    public bool Stands => Mood is not (Alone.Away or Alone.Falls or Alone.Home);
    public override Vector3 Ink => new(.22f, .56f, .30f); public override Vector3? Lurks => Mood == Alone.Drills ? Feet : null;
    public override bool Here => Stands; public override bool Hostile => Mood == Alone.Fights || Mood == Alone.Reels && _rest > 0 || Mood == Alone.Drills && _meant;
    public override bool Open => Mood == Alone.Reels || Unguarded > 0; public override bool Dry => true; public override bool Hard(int part) => part == Shaft && !Short || part == Skull;
    public override Vector3 Head => Body[Skull].A; public override Vector3 Heart => Mix(Body[Chest].A, Body[Chest].B, .5f); public override bool Reachable => Hostile; public override bool Treads => true;
    public override string ToString() => $"{Mood} {Ticks} stroke {Stroke} answered {Answered} rounds {Rounds} health {Health:F0} at {Feet:F1}";

    public void Go(Alone mood) { (Mood, Ticks, _hit, _guard, _turned) = (mood, 0, false, 0, 0); if (mood == Alone.Falls) FellAt = Age; }
    public void Place(Vector3 at, Vector3 ahead, Alone mood) { Feet = Post = Ground.On(at); Ahead = _front = _aim = Unit(Flat(ahead)); Health = 24; Short = false; (_shaft, _rest, _far, Stroke, Answered) = (0, 0, 0, 0, 0); _long = _low = false; Go(mood); Pose = Was = new(Feet, Ahead, 1, 0, 0, 0, 0, 0, Ahead); Soldier.Bones(Pose, false, Short, Body); Array.Copy(Body, Before, Body.Length); if (!w.Foes.Contains(this)) w.Foes.Add(this); }
    public void Leave() { Go(Alone.Away); w.Foes.Remove(this); }

    private void Knock(float loud) { Knocked = Age; w.Cue("spear-foot", Feet + Scale(Right(Ahead), .28f), loud); }
    private void Next() { Stroke = (Stroke + 1) % 3; Ticks = 0; _hit = false; if (Stroke == 0) { Rounds++; Answered = 0; Ticks = -Pause; } }

    public override void Tick()
    {
        Array.Copy(Body, Before, Body.Length); Was = Pose; Ticks++; Age++; if (Mood == Alone.Away) return;
        var h = w.Hunter; var to = Flat(h.Feet - Feet); float far = Length(to), level = Pose.Level, reach = 0, lean = 0, sway = 0, up = 1, speed = 0; var toward = far > .01f ? Unit(to) : Ahead; var look = Ahead; var goal = Feet; bool faces = far < 6 && Dot(toward, h.Ahead) < -.35f;
        switch (Mood)
        {
            case Alone.Drills:
                // Until somebody stands before the point he fights the dark in front of him. He turns to whoever comes, but he does not leave his place.
                if (Ticks <= 1 && Stroke == 0) _meant = far < Meets && h.Act != Act.Down; look = _meant && far < 7 ? toward : _front; if (_meant && far > 7.5f) _meant = false; goal = Post; speed = 1.2f; Strikes(h, look, far, ref level, ref reach, ref lean, ref goal, ref speed); if (Ticks > Winds[Stroke] + Arrives + Rests) { if (Stroke == 2 && _meant && Answered == 3) { Go(Alone.Listens); Knock(1); w.Hush(); } else Next(); } break;
            case Alone.Fights:
                look = toward; if (Stroke == Long && Ticks is > 34 and < Drawn + 3 && far < 1.6f) { _way = Scale(toward, -1); w.Cue("wood", Heart, .8f); Go(Alone.Reels); _rest = 88; break; } goal = Stroke == Long && Ticks is >= 0 and < 34 ? h.Feet - Scale(toward, 3.45f) : Stroke == Long && Ticks >= 34 ? Feet : far > 3.1f ? h.Feet - Scale(toward, 2.9f) : far < 2.0f && Ticks < 0 ? Feet - Scale(toward, .6f) : Feet; speed = Stroke == Long ? 3.4f : 1.9f; if (Ticks < -30) Ticks = -30; if (far > 5 && Ticks <= 1) Ticks = 0; else Strikes(h, look, far, ref level, ref reach, ref lean, ref goal, ref speed); if (Ticks > Winds[Stroke] + Arrives + Rests) { bool missed = !_hit && Stroke != Long && !_low; Stroke = missed || _long ? Long : (Stroke + (int)(Age % 2) + 1) % 3; _long = false; Ticks = -8; _hit = _low = false; }
                _far = far > 22 || h.Act == Act.Down ? _far + 1 : 0; if (_far > 200) { Place(Post, _front, Alone.Drills); Stroke = 0; } break;
            case Alone.Listens:
                level = Mix(level, 0, .12f); look = toward; if (Orders(h, far, faces)) break; if (far > 4.4f && !faces || far > 7) { Go(Alone.Follows); Knock(.7f); } else if (Ticks > 1500) { Go(Alone.Drills); Stroke = 0; Ticks = -Pause; Post = Feet; } break;
            case Alone.Follows:
                level = Mix(level, 0, .12f); look = far > 1.2f ? toward : Ahead; goal = far > 2.5f ? h.Feet - Scale(toward, 2.2f) : Feet; speed = MathF.Min(5.4f, 1.6f + MathF.Max(0, far - 2.6f) * 1.5f); if (Orders(h, far, faces)) break; if (far > 55) { Go(Alone.Posted); Post = Feet; }
                if (w.Rival is { } foe && foe != this && Far(foe.Feet, Feet) < 4.2f && Age > _far) { _at = foe; Go(Alone.Aids); } break;
            case Alone.Aids:
                // Once, and well.
                if (_at is not { Here: true } them || them.Body.Length == 0) { Go(Alone.Follows); break; } look = Unit(Flat(them.Feet - Feet)); if (Ticks < 26) _aim = Unit(them.Heart - Feet - new Vector3(0, .9f, 0)); level = Mix(level, 1, .2f); reach = Thrust(Ticks, 32); lean = .22f * MathF.Max(0, reach); if (Ticks == 32) w.Cue("whoosh", Feet, .6f);
                if (Ticks == 32 + Arrives) { var (hand, tip) = Soldier.Spear(Pose with { Reach = .78f, Aim = _aim }, false, Short); if (them.Cut(hand, tip, hand, tip) is var (part, at) || Far(them.Feet, Feet) < 3.4f && (part = Math.Min(1, them.Body.Length - 1)) >= 0 && (at = them.Heart) != default) { them.Wound(part, 11, at, "stab"); w.Cue("cut", at, .9f); Helped++; } } if (Ticks > 32 + Arrives + Rests) { _far = Age + 170; Go(Alone.Follows); } break;
            case Alone.Posted: level = Mix(level, 0, .12f); look = Air.Dark(w) && far < 5 ? toward : _front; if (Air.Dark(w)) { Orders(h, far, faces); if (far < 5 && _turned == 0) { _turned = 1; Knock(.6f); } else if (far > 12) _turned = 0; } break;
            case Alone.Reels: level = Mix(level, .3f, .14f); sway = .30f * SinCos(Ticks * .20).Sin * MathF.Max(0, 1 - Ticks / 50f); lean = -.18f * MathF.Max(0, 1 - Ticks / 44f); if (Ticks < 12) Feet = Ground.Walk(Feet, Scale(_way, .022f), .24f); if (Ticks > _rest) { _rest = 0; Go(Alone.Fights); Ticks = -12; if (_long) (Stroke, _long) = (Long, false); } break;
            case Alone.Home:
                // The drum of his side answers, he goes in, and the marsh takes him back. His fireflies go to the others.
                look = Unit(Flat(Marsh.Middle - Feet)); level = Mix(level, 0, .12f); if (Ticks == 46) Knock(1); if (Ticks == 104) w.Cue("marsh-drum", Feet + Scale(look, 26), .8f); if (Ticks is > 150 and < 420) { goal = Feet + Scale(look, 2); speed = 1.3f; } if (Ticks > 560) { Leave(); return; } break;
            case Alone.Falls:
                // It is a soldier. Struck for the last time it stands to attention, its lights leave through the neck, and then nothing holds the pieces together any more. What falls where is in RankShape.
                level = Mix(level, 0, .22f); lean = Ticks < 9 ? -.20f : 0; if (Ticks == 24) Knock(1); if (Ticks == 40) w.Cue("breath", Heart, .5f); if (Ticks is 71 or 76) w.Cue("sleeve-falls", Feet, Ticks == 71 ? 1 : .7f); if (Ticks == 74) w.Cue("plates-fall", Feet, 1); if (Ticks == 86) w.Cue("hat-rolls", Feet - Scale(Ahead, 1.1f), 1); if (Ticks == 100) w.Cue("spear-falls", Feet + Right(Ahead), 1);
                if (Ticks > 230) { var on = FormattableString.Invariant($"{Feet.X:F2}:{Feet.Z:F2}:{Ahead.X:F3}:{Ahead.Z:F3}:{(Short ? 1 : 0)}"); Leave(); w.Facts["road.lost"] = "fell"; w.Facts["road.pieces"] = on; } break;
        }
        var old = Feet; var way = Flat(goal - Feet); float left = Length(way); if (speed > 0 && left > .05f) Feet = Ground.Walk(Feet, Scale(way, MathF.Min(speed / 60, left * .2f) / left), .24f); else Feet.Y = Ground.Floor(Feet); if (Mood == Alone.Home) Feet.Y -= 1.75f * Easing.Smooth(Math.Clamp((Ticks - 290) / 250f, 0, 1)); if (Stands && far < .6f && far > .01f) Feet = Ground.Walk(Feet, Scale(toward, -(.62f - far) * .5f), .24f);
        if (Length(look) > .1f) Ahead = Turn(Ahead, Unit(Flat(look)), .08f); float went = Far(old, Feet), step = went > .003f ? (Pose.Step == 0 ? .01f : Pose.Step) + went * 3.9f : Mix(Pose.Step, 0, .2f) is var s && s < .05f ? 0 : s; if (went > .003f && MathF.Floor(step / 3.1416f) != MathF.Floor(Pose.Step / 3.1416f)) w.Cue("spear-step", Feet, .7f);
        var aim = Mood is Alone.Drills or Alone.Fights or Alone.Aids ? _aim : Unit(Flat(Ahead) + new Vector3(0, -.03f, 0)); Pose = new(Feet, Ahead, up, level, reach, Mix(Pose.Lean, lean, .35f), Mix(Pose.Sway, sway, .4f), step, aim); Soldier.Bones(Pose, false, Short, Body);
    }
    private static float Thrust(int t, int winds) => t < 0 ? 0 : t < winds ? -.30f * Easing.Smooth(t / 20f) : t < winds + Arrives ? Mix(-.30f, .78f, Easing.OutQuad((t - winds) / (float)Arrives)) : .78f * (1 - Easing.Smooth(Math.Clamp((t - winds - Arrives - 7) / 19f, 0, 1)));

    /// <summary>One of the three. The spear knocks on the ground when it begins, so one can count, and from far away one hears that somebody counts.</summary>
    private void Strikes(Hunter h, Vector3 look, float far, ref float level, ref float reach, ref float lean, ref Vector3 goal, ref float speed)
    {
        int winds = Winds[Stroke], t = Ticks; if (t < 0) { level = Mix(level, 0, .10f); return; } if (t == 1) Knock(Stroke == 0 ? 1 : .8f);
        if (Stroke == Long)
        {
            // Both hands go to the end of the shaft, and he leans back until it is all behind him.
            if (t == 16) Knock(.9f); level = Mix(level, 1, .10f); reach = t < winds ? -.55f * Easing.Smooth(t / 36f) : t < winds + Arrives ? Mix(-.55f, 1.05f, Easing.OutQuad((t - winds) / (float)Arrives)) : 1.05f * (1 - Easing.Smooth(Math.Clamp((t - winds - Arrives - 9) / 19f, 0, 1))); if (t < winds - 11) _aim = Unit(h.Feet + new Vector3(0, 1.2f, 0) - Feet - new Vector3(0, .9f, 0)); lean = t < winds ? -.20f * Easing.Smooth(t / 36f) : .30f * MathF.Max(0, reach); if (t == winds) w.Cue("whoosh", Feet + Scale(look, 1.2f), .8f); if (t == winds + Arrives + 4 && !_hit) (Stroke, Ticks, _low) = (2, Winds[2] - 26, true); return;
        }
        if (Stroke < 2)
        {
            level = Mix(level, 1, .16f); reach = Thrust(t, winds); if (t < winds - 9) { var hand = Feet + new Vector3(0, .9f, 0); float up = Stroke == 0 ? 1.42f : .62f; _aim = _meant || Mood == Alone.Fights ? Unit(h.Feet + new Vector3(0, up, 0) - hand) : Unit(Scale(look, 3) + new Vector3(0, up - .9f, 0)); }
        }
        else
        {
            // He turns the spear round and comes one step nearer with the other end.
            level = t < winds ? Mix(level, .42f, .12f) : Mix(level, .75f, .3f); reach = t < winds ? -.22f * Easing.Smooth(t / 30f) : t < winds + Arrives ? .5f : .5f * (1 - Easing.Smooth(Math.Clamp((t - winds - Arrives - 5) / 19f, 0, 1))); _aim = Unit(look + new Vector3(0, .25f, 0));
            if (t > winds - 16 && t < winds + Arrives) { goal = far > 1.35f && (_meant || Mood == Alone.Fights) ? h.Feet - Scale(Unit(Flat(h.Feet - Feet)), 1.25f) : _meant ? Feet : Post + Scale(look, 1.2f); if (Far(goal, Post) > 3.8f && Mood == Alone.Drills) goal = Feet; speed = 7.5f; }
        }
        lean = .22f * MathF.Max(0, reach); if (t == winds) w.Cue("whoosh", Feet + Scale(look, 1.2f), .55f);
    }
    /// <summary>A blade that is held up before him, and nobody strikes: he stays where he is, or comes along again.</summary>
    private bool Orders(Hunter h, float far, bool faces)
    {
        _guard = h.Guarding && faces && far < 5 ? _guard + 1 : 0; if (_guard < 48 || Ticks < 60) return false; bool stays = Mood != Alone.Posted; Go(stays ? Alone.Posted : Alone.Listens); Post = Feet; _front = Scale(Unit(Flat(h.Feet - Feet)), 1); Knock(1); _turned = 1; if (stays) w.Facts["road.lost"] = FormattableString.Invariant($"posted:{Feet.X:F1}:{Feet.Z:F1}:{Math.Atan2(-_front.X, -_front.Z):F2}"); return true;
    }

    /// <summary>Ticks until the blow is there.</summary>
    public override int Soon => Mood is Alone.Drills or Alone.Fights && !_hit && Ticks >= 0 && Ticks <= Winds[Stroke] + 4 ? Winds[Stroke] + 4 - Ticks : -1;
    public override string NowComes => Mood != Alone.Fights || _low ? "" : Stroke != 2 ? "spear" : "butt";
    public override void Touch()
    {
        var h = w.Hunter; if (_hit || h.Act is Act.Down or Act.Held || Mood is not (Alone.Drills or Alone.Fights)) return; int t = Ticks - Winds[Stroke]; if (t is < 1 or > Arrives + 2) return;
        if (Stroke is < 2 or Long) { var (hand, tip) = Soldier.Spear(Pose, false, Short); var (_, _, d) = Closest(Mix(hand, tip, .5f), tip, h.Feet + new Vector3(0, .35f, 0), h.Feet + new Vector3(0, h.Crouched ? .95f : 1.45f, 0)); if (d > .30f || Far(h.Feet, Feet) < (Stroke == Long ? 1.6f : 1.0f)) return; }
        else { var to = Flat(h.Feet - Feet); if (t < Arrives - 2 || Length(to) > 1.75f || Dot(Unit(to), Ahead) < .35f) return; }
        _hit = true; var answer = h.Struck(_low ? 8 : Mood == Alone.Fights ? 13 : 9, Feet, !_low, Mood == Alone.Drills ? "drill" : _low ? "butt-low" : Stroke != 2 ? "spear" : "butt"); var on = h.Eyes + Scale(Ahead, -.8f);
        if (answer == Answer.Miss && h.Dodging && Mood == Alone.Fights && Stroke != 2) { if (Stroke == Long) (Stroke, Ticks, _hit, _low) = (2, Winds[2] - 30, false, true); else _long = true; return; }
        if (answer == Answer.Parried) { Answered++; w.Cue("wood", on, 1); if (Stroke == Long) { (Stroke, Ticks, _hit, _low) = (2, Winds[2] - 24, false, true); return; } if (Mood == Alone.Fights) { _long = true; _way = Scale(Right(Ahead), Age % 2 * 2 - 1); _rest = 66; var rest = _rest; Go(Alone.Reels); _rest = rest; } } else if (answer == Answer.Hit) w.Cue("flesh", h.Feet, .7f); else if (answer == Answer.Blocked) w.Cue("wood", on, .8f);
    }
    public override Blade.Coat Wears(int part) => part == Shaft ? Blade.Coat.Wood : Blade.Coat.Plate;
    public override void Anew(int ticks) { if (Open) Ticks = Math.Max(2, Ticks - ticks); }
    public override float Wound(int part, float force, Vector3 at, string how)
    {
        if (!Stands) return 0; Struck_ = (Age, at); w.Cue("wood", at, .7f); w.Facts["road.lost"] = "struck"; _meant = true;
        if (part == Shaft) { if (Short) return 0; _shaft += force * (how is "blade" ? 1 : .3f); if (_shaft < 10) { if (Mood != Alone.Fights && Mood != Alone.Reels) Turns(20); return force * .1f; } Short = true; w.Cue("branch", at, 1); Turns(50); return force * .2f; }
        float cost = force * (part == Skull ? 1.35f : part >= Soldier.Skirt ? .75f : 1) * (Open ? 1.45f : 1); Hurt[part] += cost; Health -= cost; w.Cue("cut", at, .5f); w.Cue("geta", at, .5f); if (Health <= 0) { Health = 0; w.Cue("breath", at, .8f); Go(Alone.Falls); w.Hush(); return cost; }
        if (Mood is not (Alone.Fights or Alone.Reels) || Ticks < Winds[Stroke] - 12 || force > 9) Turns(force > 9 ? 44 : 24); return cost;
    }
    public override bool Worries => true; public override bool Heeds => Soon > 0 && Mood == Alone.Fights;
    public override void Startles(Vector3 at) { _way = Scale(Unit(Flat(at - Feet)), -1); Ahead = Turn(Ahead, Unit(Flat(at - Feet)), .8f); Go(Alone.Reels); _rest = 48; }
    private void Turns(int rests) { _way = Unit(Flat(Feet - w.Hunter.Feet)); Go(Alone.Reels); _rest = rests; }
    public void Joins() { Go(Alone.Home); w.Facts["road.lost"] = "home"; }
}

/// <summary>
/// What meets somebody on the two long roads by night: at most one thing in a night, never the same place twice in a row, far from every house, and only when nobody walks along and no hunt is on.
/// </summary>
internal sealed class Nights
{
    private static readonly ConditionalWeakTable<ProjectGame, Nights> Games = [];
    public static Nights Of(ProjectGame w) => Games.GetValue(w, g => new(g));
    internal static void Forget(ProjectGame w) => Games.Remove(w);

    private readonly ProjectGame _w; public readonly Straggler Lost; public readonly Wheel Wheel; public readonly Askers Three; public readonly Sold Moku; private bool _dark; private long _tick = -1; private int _road;
    private readonly RankShape _shape = new(); private readonly Instance[] _lights = new Instance[Lights]; private const int Lights = 14 + 18;
    private Nights(ProjectGame w) { _w = w; Lost = new(w); Wheel = new(w); Three = new(w); Moku = new(w); _dark = Air.Dark(w); Wakes(); }

    /// <summary>How it was when somebody saved the game.</summary>
    private void Wakes()
    {
        string fact = _w.Fact("road.lost"); if (fact == "follows") Lost.Place(_w.Hunter.Feet - Scale(_w.Hunter.Ahead, 2.6f), _w.Hunter.Ahead, Alone.Follows);
        else if (fact.StartsWith("posted:")) { var p = fact.Split(':'); float F(int i) => float.Parse(p[i], CultureInfo.InvariantCulture); var (s, c) = SinCos(F(3)); Lost.Place(new(F(1), 0, F(2)), new(-s, 0, -c), Alone.Posted); }
        else if (Lost.Mood != Alone.Away) Lost.Leave();
    }
    /// <summary>Whether something may meet somebody here: away from every place that has a name.</summary>
    public static bool Lonely(Vector3 at) { foreach (var place in Island.Isle.Places) if (Far(place.At, at) < place.Radius + 80) return false; return true; }
    private bool Free => _w.Running == null && _w.Rival == null && !_w.Mikoshi.Here && !_w.Beans.Here && Hounds.Roadside.With(_w) == null && _w.Hunter.Deck == null && !_w.Hunter.Seated;

    public void Tick()
    {
        if (_w.Tick < _tick || _w.Tick > _tick + 30 || Lost.Mood != Alone.Away && Lost.Mood != Alone.Home && !_w.Foes.Contains(Lost)) Wakes(); _tick = _w.Tick; var h = _w.Hunter; bool dark = Air.Dark(_w);
        if (!dark && _w.Fact("road.wheel") == "up" && _w.Fact("road.shoes") == "") _w.Facts["road.shoes"] = "gone";
        if (dark && !_dark) { _w.Facts["road.night"] = $"{Night + 1}"; } _dark = dark;
        if (Three.Mood != Asks.Away && !_w.Foes.Contains(Three.Men[0])) Three.Leave(); Three.Tick(); Moku.Tick(); if (Wheel.Mood == Rolls.Away && Three.Mood == Asks.Away && Lost.Mood is Alone.Away or Alone.Posted or Alone.Home && dark && _w.Tick % 20 == 0) { if (!Asked(h)) Rolls_(h); } else if (Wheel.Mood != Rolls.Away && !_w.Foes.Contains(Wheel)) Wheel.Leave();
        // The dog trusts neither of the two. It keeps away and growls, and the one that walks along it gets used to.
        (Vector3 At, float Keep)? shuns = Lost.Mood is Alone.Drills or Alone.Listens && Far(Lost.Feet, h.Feet) < 12 ? (Lost.Feet, 5.0f) : Wheel.Mood is not (Rolls.Away or Rolls.Out) && Far(Wheel.Feet, h.Feet) < 12 ? (Wheel.Feet, 3.2f) : Three.Mood is Asks.Asks or Asks.Ready ? (Three.Men[2].Feet, 2.4f) /* it looks where you do not */ : null; if (shuns != null || _shuns) _w.Dog.Shuns = shuns; _shuns = shuns != null;
        string fact = _w.Fact("road.lost");
        switch (Lost.Mood)
        {
            case Alone.Away: if (Three.Mood != Asks.Away) break; if (_w.Facts.Remove("road.stage", out var how)) Stages(h, how); else if (dark && fact is ("" or "seen" or "struck") && !Tale.Quiet.Here(_w) && _w.Tick % 20 == 0 && (Night % 2 == 0 || _w.Fact("road.three") != "")) Meets(h); break;
            case Alone.Drills: if (!dark || Far(Lost.Feet, h.Feet) > 190) Lost.Leave(); break;
            case Alone.Follows:
                if (fact != "follows") _w.Facts["road.lost"] = "follows";
                // By day he stays where he is. He goes into no town and on no hunt, but he goes back to the marsh, if one takes him there.
                if (Marsh.Edge(Lost.Feet.X, Lost.Feet.Z) < 1.5f) { Lost.Joins(); _w.Charms++; } else if (!dark || _w.Running != null || Houses(Lost.Feet)) { Lost.Go(Alone.Posted); _w.Facts["road.lost"] = FormattableString.Invariant($"posted:{Lost.Feet.X:F1}:{Lost.Feet.Z:F1}:{Math.Atan2(-Lost.Ahead.X, -Lost.Ahead.Z):F2}"); } break;
        }
    }
    private int Night => int.TryParse(_w.Fact("road.night"), out int n) ? n : 0;
    private static bool Houses(Vector3 at) { foreach (var place in Island.Isle.Places) if (place.Kind is "town" or "village" or "great" && Far(place.At, at) < place.Radius + 6) return true; return false; }

    /// <summary>The first lonely piece of the road to the coast, for pictures and tests.</summary>
    public static float Steep() { for (float s = 40; ; s += 6) if (Lonely(Hounds.Roadside.On(Hounds.Roadside.Pass, s)) && Lonely(Hounds.Roadside.On(Hounds.Roadside.Pass, s + 60))) return s; }
    public static float Piece() { for (float s = 40; ; s += 6) if (Lonely(Hounds.Roadside.On(Hounds.Roadside.Coast, s)) && Lonely(Hounds.Roadside.On(Hounds.Roadside.Coast, s + 60))) return s; }
    private void Stages(Hunter h, string how)
    {
        if (how.StartsWith("ask")) { const int Road = Hounds.Roadside.Coast; float s = Hounds.Roadside.Along(Road, h.Feet).S; Three.Place(Road, s + (how == "ask" ? 9 : 3), 1); if (how.Length > 4) Three.Skip(how[4..]); _w.Facts["road.met"] = $"{Night}:0"; return; }
        if (how.StartsWith("wheel")) { float s = Hounds.Roadside.Along(Hounds.Roadside.Pass, h.Feet).S; float on = how == "wheel" ? 46 : 3.2f; var spot = Hounds.Roadside.On(Hounds.Roadside.Pass, s + on); Wheel.Place(spot, Hounds.Roadside.On(Hounds.Roadside.Pass, s + on - 4) - spot, how == "wheel" ? Rolls.Comes : Rolls.Lies); _w.Facts["road.met"] = $"{Night}:0"; return; }
        Lost.Place(h.Feet + Scale(h.Ahead, how is "drill" ? 7 : 3), Scale(h.Ahead, -1), how switch { "follow" or "home" => Alone.Follows, "post" => Alone.Posted, "fight" => Alone.Fights, _ => Alone.Drills }); _w.Facts["road.lost"] = "seen"; _w.Facts["road.met"] = $"{Night}:0";
    }
    /// <summary>One hears it on the bends above, and then it comes. Who has put it up or put it out does not meet it again.</summary>
    private void Rolls_(Hunter h)
    {
        if (_w.Facts.Remove("road.stage", out var how)) { Stages(h, how); return; } if (_w.Fact("road.wheel") is not ("" or "passed" or "left") || Tale.Quiet.Here(_w)) return; const int Road = Hounds.Roadside.Pass; var (s, off) = Hounds.Roadside.Along(Road, h.Feet); if (off > 7 || !Free) { _steep = 0; return; }
        if (++_steep < 12 || _w.Facts.Keys.Count(k => k.StartsWith("seen.")) < 3) return; string met = _w.Fact("road.met"); if (met.Split(':')[0] == $"{Night}") return; int way = Hounds.Roadside.Way(Road, s, h); if (!Lonely(h.Feet)) return;
        for (float on = 120; on > 80; on -= 8) { var spot = Hounds.Roadside.On(Road, s + way * on); if (!Lonely(spot) || Far(spot, h.Feet) < 60) continue; Wheel.Place(spot, Hounds.Roadside.On(Road, s + way * (on - 4)) - spot, Rolls.Comes); _w.Cue("wheel-comes", spot, 1); _w.Facts["road.met"] = $"{Night}:-999"; return; }
    }
    /// <summary>Three men stand on one of the two roads with a lantern, and one sees it from far away. In every second night it is they who are there, and not what else would come.</summary>
    private bool Asked(Hunter h)
    {
        if (_w.Facts.ContainsKey("road.stage") || _w.Fact("road.three") != "") return false; int road = -1; float s = 0; foreach (int r in (int[])[Hounds.Roadside.Coast, Hounds.Roadside.Pass]) { var (at, off) = Hounds.Roadside.Along(r, h.Feet); if (off <= 7) (road, s) = (r, at); }
        bool others = road == Hounds.Roadside.Coast ? _w.Fact("road.lost") is "" or "seen" or "struck" : _w.Fact("road.wheel") is "" or "passed" or "left"; if (road < 0 || !Free || others && Night % 2 == 0) { _walks = 0; return false; }
        if (++_walks < 14 || _w.Facts.Keys.Count(k => k.StartsWith("seen.")) < 3 || _w.Fact("road.met").Split(':')[0] == $"{Night}") return others; int way = Hounds.Roadside.Way(road, s, h); if (Lost.Mood is Alone.Follows) return false;
        foreach (bool bird in (bool[])[true, false]) for (float on = 76; on < 124; on += 6) { var spot = Hounds.Roadside.On(road, s + way * on); if (Far(spot, h.Feet) < 60 || !Lonely(spot) || !Lonely(Hounds.Roadside.On(road, s + way * (on - 12))) || bird && !Hounds.Wary.Watched(spot, h.Feet)) continue; Three.Place(road, s + way * on, way); _w.Facts["road.met"] = FormattableString.Invariant($"{Night}:{s + way * on:F0}"); return true; }
        return true;
    }
    private int _steep, _walks; private bool _shuns;
    /// <summary>Somebody walks on the road to the coast, and there is a lonely piece of it before them.</summary>
    private void Meets(Hunter h)
    {
        var (s, off) = Hounds.Roadside.Along(Hounds.Roadside.Coast, h.Feet); if (off > 7 || !Free) { _road = 0; return; } if (++_road < 12 || _w.Facts.Keys.Count(k => k.StartsWith("seen.")) < 3) return; string met = _w.Fact("road.met"); if (met.Split(':')[0] == $"{Night}") return;
        int way = Hounds.Roadside.Way(Hounds.Roadside.Coast, s, h); float before = met.Split(':') is [_, var last] ? float.Parse(last, CultureInfo.InvariantCulture) : -999;
        // Where a bird can see them first, if there is such a place, and otherwise anywhere: birds sit on few pieces of this road.
        foreach (bool bird in (bool[])[true, false]) for (float on = 72; on < 116; on += 6) { float at = s + way * on; var spot = Hounds.Roadside.On(Hounds.Roadside.Coast, at); if (MathF.Abs(at - before) < 120 || Far(spot, h.Feet) < 60 || !Lonely(spot) || bird && !Hounds.Wary.Watched(spot, h.Feet)) continue; Lost.Place(spot, Flat(h.Feet - spot), Alone.Drills); _w.Facts["road.met"] = FormattableString.Invariant($"{Night}:{at:F0}"); _w.Facts["road.lost"] = "seen"; return; }
    }

    public static void Draw(Canvas canvas, ProjectGame w) { if (Games.TryGetValue(w, out var n)) { n.Show(canvas); int first = canvas.Scene.Batches.Count; WheelShape.Draw(canvas, n.Wheel); Give.Sway(canvas, w, n.Wheel, first); Paint.Outline(canvas, w, n.Wheel, first); AskersShape.Draw(canvas, w, n.Three); n.Moku.Draw(canvas); } }
    private readonly RankShape _pieces = new();
    /// <summary>What is left of it lies where it fell, for as long as the game lasts.</summary>
    private void Pieces(Canvas canvas)
    {
        if (_w.Fact("road.pieces").Split(':') is not { Length: 5 } p) return; float F(int i) => float.Parse(p[i], CultureInfo.InvariantCulture); var feet = Ground.On(new(F(0), 0, F(1))); float away = Vector3.Distance(canvas.Eye, feet); if (away > 90 || !canvas.Sees(feet, 4, 90)) return; var ahead = Vector3.Normalize(new Vector3(F(2), 0, F(3)));
        _pieces.Clear(); _pieces.Add(new(feet, ahead, 1, 0, 0, 0, 0, 0, ahead), 1, 93, p[4] == "1" ? Bears.Stump : Bears.Spear, false, feet.Y, RankShape.Seen(away), falls: 9999); _pieces.Show(canvas, "road-pieces");
    }
    private void Show(Canvas canvas)
    {
        Pieces(canvas); var m = Lost; if (m.Mood == Alone.Away) return; var p = RankPose.Between(m.Was, m.Pose, canvas.Blend); float away = Vector3.Distance(canvas.Eye, p.Feet); if (away > 160 || !canvas.Sees(p.Feet, 4, 160)) return; float time = canvas.Time, dusk = Air.Dark(_w) ? 1 : 0; static float D(int k, uint s) => SeededNoise.At(k, seed: 2500 + s);
        if (m.Stands) p = p.Gives(Give.Push(canvas, _w, m)); _shape.Clear(); var held = _shape.Add(p, 1, 93, m.Short ? Bears.Stump : Bears.Spear, false, Ground.Height(p.Feet.X, p.Feet.Z), RankShape.Seen(away), falls: m.Mood == Alone.Falls ? m.Ticks + canvas.Blend : -1); _shape.Show(canvas, "road-lost"); if (dusk == 0) return;
        // He has kept the fireflies of his side, one flash in four seconds, and between two of them he is nearly dark. When the spear knocks on the ground they start.
        bool falls = m.Mood == Alone.Falls || m.Mood == Alone.Home && m.Ticks > 330; int gone = m.Mood == Alone.Home ? m.Ticks - 330 : m.Ticks; bool ends = m.Mood == Alone.Falls; if (ends) gone -= 32; float alive = falls ? 1 - Easing.Smooth(Math.Clamp(gone / 26f, 0, 1)) : 1, knock = MathF.Max(0, 1 - (m.Age - m.Knocked + canvas.Blend) / 34f), beat = time / 4 - MathF.Floor(time / 4), flash = Easing.Smooth(Math.Clamp(beat / .16f, 0, 1)) * (1 - Easing.Smooth(Math.Clamp((beat - .24f) / .4f, 0, 1))), shine = .22f + .78f * MathF.Max(knock * .9f, m.Mood is Alone.Listens or Alone.Follows or Alone.Posted ? flash : flash * .3f);
        if (ends) shine = MathF.Max(shine, Easing.Smooth(Math.Clamp((gone + 22) / 12f, 0, 1)));
        for (int i = 0; i < 14; i++)
        {
            float a = D(i, 1) * MathF.Tau; var sway = new Vector3(MathF.Sin(time * (1.7f + D(i, 2)) + a), MathF.Sin(time * (1.3f + D(i, 3)) + 2 * a), MathF.Cos(time * (1.5f + D(i, 4)) + a)); Vector3 on = i < 2 ? held.Head - new Vector3(0, .055f, 0) + p.Ahead * .10f + Exact.Right(p.Ahead) * ((i * 2 - 1) * .036f) + sway * .003f : i < 9 ? held.Heart + sway * .085f + new Vector3(0, .16f * (i - 5) / 3f, 0) : Vector3.Lerp(held.Hand, held.Tip, .08f + .21f * (i - 9)) + sway * .014f;
            Put(i, on, (.0085f + .0013f * away) * (.35f + .65f * (i < 2 ? .8f : shine)) * alive);
        }
        float since = falls ? gone + canvas.Blend : m.Age - m.Struck_.Age + canvas.Blend, life = falls ? 190 : 50;
        for (int i = 0; i < 18; i++) { int k = i + 40; float s = since / 60, a = D(k, 5) * MathF.Tau, o = (ends ? .16f + .10f * s * s : falls ? .5f : 1.5f) * (.4f + D(k, 6)); bool flies = since >= 0 && since < life && (falls || i < 9); var from = ends ? p.Feet + new Vector3(0, 1.36f, 0) : falls ? held.Heart + new Vector3(0, .5f, 0) : m.Struck_.At; Put(14 + i, flies ? from + new Vector3(MathF.Sin(a) * o, ends ? 2.4f * (.35f + D(k, 7)) : falls ? 1.3f * (.5f + D(k, 7)) : .8f * (D(k, 7) - .3f), MathF.Cos(a) * o) * (1 - MathF.Exp(-1.6f * s)) : p.Feet, flies ? (.0065f + .001f * away) * (1 - since / life) : 0); }
        canvas.Scene.Batches.Add(new(Fireflies.One, _lights) { Passes = RenderPass.Color, Id = "road-lost-lights" }); if (away < 60 && alive > 0)
        {
            // While he draws the spear back they burn brighter, and on the ground one sees which way it will go.
            float draws = m.Mood is Alone.Drills or Alone.Fights && m.Ticks > 0 && m.Ticks <= m.Winds_ + 6 ? Easing.Smooth(MathF.Min(1, m.Ticks / 18f)) : 0, bright = (.35f + .65f * shine + .7f * draws) * alive; var green = new Vector3(.24f, .58f, .30f);
            canvas.Lights.Add(LocalLight.Point(held.Heart + p.Ahead * .55f + new Vector3(0, .25f, 0), green * (.09f * bright), 5) with { Scatter = .3f }); canvas.Lights.Add(LocalLight.Point(Vector3.Lerp(held.Hand, held.Tip, .45f) - new Vector3(0, .25f, 0), green * (.085f * bright), 6.5f) with { Falloff = 1.3f });
        }
        void Put(int i, Vector3 at, float size) => _lights[i] = new(Matrix4x4.CreateScale(MathF.Max(1e-5f, size * Easing.Smooth(Math.Clamp((Vector3.Distance(at, canvas.Eye) - .35f) / .95f, 0, 1)))) * Matrix4x4.CreateTranslation(at), Vector4.One);
    }
}
