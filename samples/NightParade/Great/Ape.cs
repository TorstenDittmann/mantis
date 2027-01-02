using System.Numerics;
using Mantis.Core;
using static MantisProject.Exact;

namespace MantisProject.Great;

internal enum Part { Head, Chest, Belly, ArmL, ForeL, ArmR, ForeR, ThighL, ShinL, ThighR, ShinR }
internal enum Mood { Gone, Prowl, Stalk, Approach, Attack, Hold, Reel, Fall, Laugh, Evade, Harried, Stuck, Flee, Rest, Climb, Perch, Kneel, Dead, Washes }

/// <summary>
/// A blow. The hands draw back to Up, pass Over and come to End, in metres right of, above and ahead of the feet, for the
/// right hand. The left hand mirrors it. What the picture shows is what hits.
/// </summary>
internal sealed record Blow(string Name, int Windup, int Strike, int Recover, float Damage, float Reach, Vector3 Up, Vector3 Over, Vector3 End)
{
    public bool Right { get; init; } = true;
    public bool Left { get; init; }
    public bool Parry { get; init; } = true;
    public float Lunge { get; init; } = .7f;
    public float Lean { get; init; } = .5f;

    public static readonly Blow HookRight = new("hook", 34, 10, 28, 24, 2.9f, new(1.5f, 2.45f, .05f), new(1.2f, 1.35f, 2.1f), new(-1.1f, 1.05f, .8f));
    public static readonly Blow HookLeft = HookRight with { Right = false, Left = true };
    public static readonly Blow Slam = new("slam", 48, 9, 54, 42, 2.7f, new(.32f, 3.15f, -.05f), new(.3f, 2.4f, 1.9f), new(.28f, .2f, 1.6f)) { Left = true, Parry = false, Lunge = .5f };
    public static readonly Blow Grab = new("grab", 40, 12, 46, 0, 2.8f, new(1.45f, 1.75f, .35f), new(1.2f, 1.45f, 1.5f), new(.16f, 1.35f, 1.35f)) { Left = true, Parry = false, Lunge = 1.1f };
    public static readonly Blow BackRight = new("backhand", 20, 9, 26, 18, 2.6f, new(-.4f, 1.5f, .9f), new(1.4f, 1.4f, 1.1f), new(1.45f, 1.3f, -.9f)) { Lunge = 0, Lean = .3f };
    public static readonly Blow BackLeft = BackRight with { Right = false, Left = true };
    public static readonly Blow Leap = new("leap", 36, 32, 48, 36, 9.5f, new(.6f, .5f, .5f), new(.7f, 2.6f, .6f), new(.5f, .2f, 1.1f)) { Left = true, Parry = false };
    /// <summary>The same out of a tree, and further.</summary>
    public static readonly Blow Drop = Leap with { Damage = 44, Strike = 40, Reach = 24 };
    public static readonly Blow Throw = new("throw", 46, 10, 26, 20, 18, new(.8f, 2.5f, -.6f), new(.7f, 2.9f, .8f), new(-.3f, 1.2f, 1.1f)) { Lunge = 0 };
}

/// <summary>A stone in the air. One that is parried flies back.</summary>
internal sealed class Stone
{
    public Vector3 At, Before, Speed;
    public bool Returned, Spent;
    /// <summary>It is meant for your fire and not for you.</summary>
    public bool AtFire;
    public int Age;
    /// <summary>Which of the three shapes it has.</summary>
    public int Kind;
}

/// <summary>A stone has broken here. <paramref name="Half"/>: at your blade, and the other half flies back.</summary>
internal readonly record struct Break(long Tick, Vector3 At, Vector3 Speed, int Kind, bool Half);

/// <summary>The beast. Its nature changes what it does, never how it looks, so only its signs tell what it is.</summary>
internal sealed partial class Ape : Foe
{
    /// <summary>What it can take, and how much it gets back when it licks its wounds in the den: until it runs from the litter, until it puts out the fire of its den, until it is cornered, and all of it.</summary>
    public const float Full = 400, Runs = 262, Turns = 190, Last = 90, Licked = 40, Radius = .62f, Gravity = 9.8f / 3600;
    private const int Bones = 11;

    public Vector3 Goal;
    public Mood Mood = Mood.Gone;
    public int Ticks;
    public float Floor, Lift, Balance;
    public Blow? Blow;
    public bool Rage, Turned;
    public int Fury, Marked;
    public readonly List<Stone> Stones = [];
    /// <summary>The stones that broke in the last 15 seconds. Only for the eye.</summary>
    public readonly List<Break> Breaks = [];
    private void Cracks(Stone s, bool half = false) { if (Breaks.Count > 5) Breaks.RemoveAt(0); Breaks.Add(new(_game.Tick, s.Before, half ? -s.Speed : s.Speed * -.4f, s.Kind, half)); }

    /// <summary>How it looks. The rules never read it.</summary>
    public readonly ApeMotion Motion = new();
    /// <summary>Only a lantern in the dark makes its eyes shine.</summary>
    public bool Night => Skies.Air.Dark(_game);
    private readonly Mantis.Rendering.SkinPose?[] _poses = new Mantis.Rendering.SkinPose?[3];

    private readonly ProjectGame _game;
    private readonly Nature _nature; internal Nature Kind => _nature;
    private readonly SeededRandom _random;
    private bool _through; private Vector3 _pushed;
    private Vector3 _right, _left, _leapFrom, _leapTo, _perch;
    private float _side = 1, _speed;
    private int _wait, _combo, _evades, _until, _thrown, _steady, _wedged;
    private float _spent;
    private bool _landed, _back;
    /// <summary>How often its name has held it. It learns to bear that.</summary>
    private int _papers;
    private Blow? _last;
    private readonly Vector3[] _foot = new Vector3[2], _footFrom = new Vector3[2];
    private readonly int[] _step = new int[2];

    public Ape(ProjectGame game, Nature nature, int seed) : base(Bones)
    {
        Health = Full;
        (_game, _nature, _random) = (game, nature, new(seed, 71));
        (_right, _left) = (new(.7f, .6f, .5f), new(-.7f, .6f, .5f));
    }

    private Hunter Hunter => _game.Hunter;
    public override bool Hostile => Mood is not (Mood.Gone or Mood.Dead or Mood.Kneel or Mood.Rest or Mood.Prowl or Mood.Washes);
    /// <summary>Who has fallen twice meets a beast that has fought as long as he has.</summary>
    /// <summary>It has only come to ask, in the last night, and does not strike as hard as in its den.</summary>
    internal bool Visits;
    /// <summary>The first hunt of a life. It teaches, so what comes after it must not be easier.</summary>
    private bool First => _game.Hunt == 0 && !Visits;
    public override float Force => (First ? .30f : .75f) * (1 - .28f * _slick) * (Visits ? .5f : 1) * (Fury > 0 ? 1.6f : Rage || Calmed ? 1.25f : 1) * MathF.Max(.55f, 1 - .15f * MathF.Max(0, _game.Falls - 1));
    public override bool Here => Mood is not (Mood.Gone or Mood.Dead);
    /// <summary>It cannot answer for a moment, so every blow bites deeper.</summary>
    public override bool Open => Mood is Mood.Reel or Mood.Fall or Mood.Laugh or Mood.Harried or Mood.Stuck || Mood == Mood.Attack && Blow is { } b && Ticks > Wind(b) + b.Strike || Unguarded > 0;
    public bool Lame => Hurt[(int)Part.ThighL] + Hurt[(int)Part.ShinL] + Hurt[(int)Part.ThighR] + Hurt[(int)Part.ShinR] >= 14;
    public bool Maimed(bool right) => (right ? Hurt[(int)Part.ArmR] + Hurt[(int)Part.ForeR] : Hurt[(int)Part.ArmL] + Hurt[(int)Part.ForeL]) >= 14;
    public override Vector3 Head => Body[(int)Part.Head].B; public override Vector3 Striker => Blow is { Right: false } ? Body[(int)Part.ForeL].B : Body[(int)Part.ForeR].B;
    public override Vector3 Heart => Body[(int)Part.Chest].A;
    /// <summary>The share of the windup that has passed, or 0. A person sees it in the arms.</summary>
    public float Threat => Mood == Mood.Attack && Blow is { } b && Ticks <= Wind(b) + b.Strike ? Math.Clamp(Ticks / (float)Wind(b), .01f, 1) : 0;

    // A blow that somebody sees for the first time is drawn up slowly, long enough to read what answers it.
    internal bool Teaches => _lesson > 0 && Mood == Mood.Attack;
    private const int Lesson = 40; private int _lesson;
    public int Wind(Blow b)
    {
        float t = b.Windup + (_combo > 0 && _lesson == 0 ? -12 : 0) + _lesson;
        // Without a hold it has to brace itself first.
        t *= 1 + .30f * _slick;
        if (Rage) t *= .84f;
        if (Fury > 0) t *= .8f;
        if (Calmed) t += Patient(b);
        if (b.Right && Maimed(true) || b.Left && Maimed(false)) t += 9;
        // Who has fallen twice sees every blow coming a little earlier. Nobody says so.
        if (_game.Falls >= 2) t *= 1 + .10f * Math.Min(3, _game.Falls - 1);
        return (int)MathF.Max(15, t);
    }

    public void Place(Vector3 at, Vector3 facing, Mood mood)
    {
        Feet = Ground.On(at); Ahead = Unit(Flat(facing)); Lift = 0; Stones.Clear(); Breaks.Clear();
        for (int i = 0; i < 2; i++) (_foot[i], _step[i]) = (Hip(i), 0);
        Go(mood); Pose(1);
        Array.Copy(Body, Before, Bones);
        Motion.Cut(); Motion.Tick(this, Hunter.Eyes);
        // After a rest its wounds are old ones.
        if (Motion.Cuts.Count == 0) for (int i = 0; i < Bones; i++) if (Hurt[i] > 4) { Motion.Open((Part)i, Body[i].A + Scale(Ahead, Body[i].Radius * .8f), Hurt[i] * .6f); Motion.Cuts[^1].Age = 900; }
    }

    public void Go(Mood mood, int until = 0)
    {
        (Mood, Ticks, _until) = (mood, 0, until);
        if (mood != Mood.Attack) Blow = null;
        _spent = 0;
        if (mood == Mood.Stalk) { _wait = (int)(_random.Next(40, 104) * (Rage || Fury > 0 ? .7f : _game.Chapter == Chapter.Den ? 1.5f : 1)); _back = false; }
    }

    /// <summary>Rest after a fall of the hunter: the same wounds, a fresh start.</summary>
    public void Heal(float by) => Health = MathF.Min(Full, Health + by);
    public void Calm() { (Balance, _combo, Fury, Marked, _thrown, _ground, _papers) = (0, 0, 0, 0, 0, 0, 0); (Dark, Turned, Rage, _carries, Prey) = (false, false, false, false, null); (Hunts, Landed, Curious) = (false, false, false); (Asked, Finished, _slams, _grabs) = (-1, false, 0, 0); Stones.Clear(); }

    // ---------------------------------------------------------------- the mind

    public override void Tick()
    {
        Array.Copy(Body, Before, Bones);
        Ticks++;
        if (Fury > 0) Fury--;
        if (Marked > 0) Marked--;
        if (_evades > 0) _evades--;
        if (_steady > 0) _steady--;
        if (_ache > 0 && --_ache == Aches - 9) _game.Cue("tread", Feet, 1.3f);
        Balance = MathF.Max(0, Balance - .16f); if (_ground > 0) _ground--; if (_carries) Prey = Hand(false) - new Vector3(0, .35f, 0);
        var old = Feet;
        var to = Flat(Hunter.Feet - Feet);
        float far = Length(to);
        var toward = far > .01f ? Scale(to, 1 / far) : Ahead;
        switch (Mood)
        {
            case Mood.Stalk: Stalk(toward, far); break;
            case Mood.Approach:
                Face(toward, .06f);
                Move(Ahead, (Lame ? 2.7f : 4.3f) * (Rage ? 1.15f : 1) * (_ache > 0 ? .45f : 1));
                // A boulder between you stops its feet, not the beast. It goes over.
                _wedged = Far(old, Feet) < .02f ? _wedged + 1 : Math.Max(0, _wedged - 1);
                if (_wedged > 24) { _wedged = 0; Begin(Blow.Leap); }
                else if (far < (Blow?.Reach ?? 2.7f) - .3f) Begin(Blow ?? Blow.HookRight); else if (Ticks > 200) Go(Mood.Stalk);
                break;
            case Mood.Attack: Strike(toward, far); break;
            case Mood.Hold: Squeeze(); break;
            case Mood.Reel: if (_drawn is { } side) Face(Unit(Flat(side - Feet)), .045f); Move(Ahead, Ticks < 16 ? -1.7f : 0); if (Ticks > _until) Go(Mood.Stalk); break;
            case Mood.Fall or Mood.Stuck: if (Ticks > _until) { Balance = 0; Go(Mood.Stalk); } break;
            case Mood.Laugh: if (Ticks > _until) Go(Mood.Stalk); break;
            case Mood.Harried: Face(Unit(Flat(_game.Dog.Feet - Feet) is var d && Length(d) > .1f ? d : Ahead), .05f); if (Ticks > _until) { _game.Dog.Shaken(); Go(Mood.Stalk); } break;
            case Mood.Evade:
                // Away from a blade that hurt, it first stands on the leg that carries it, and then throws itself back.
                if (_back) Move(Scale(toward, -1), Ticks < 9 ? 1.4f : Ticks < 23 ? 11 : 0); else Move(Scale(Right(Ahead), _side), Ticks < 15 ? 10.5f : 0);
                Face(toward, .12f);
                if (_back) { if (Ticks > 28) Go(Mood.Stalk); }
                else if (Ticks > 20) { if (far < 3.4f) { _combo = 1; Begin(_side > 0 ? Blow.HookLeft : Blow.HookRight); } else Go(Mood.Stalk); }
                break;
            // On its knees it turns to the one who beat it.
            case Mood.Kneel: if (_game.Chapter == Chapter.Judge && Ticks > 4) Face(_game.KneltTo, .045f); break;
            case Mood.Flee: Flee(); break;
            case Mood.Climb: Climb(); break;
            case Mood.Perch: if (Hunts) Haunt(toward, far); else Lurk(toward); break;
        }
        if (Hunts) Hunted();
        // Knocked out of the air, it falls.
        if (Lift > 0 && Mood is not (Mood.Climb or Mood.Perch) && !(Mood == Mood.Attack && Blow?.Name == "leap")) Lift = MathF.Max(0, Lift - .16f);
        foreach (var s in Stones) Fly(s);
        Stones.RemoveAll(s => s.Spent); Breaks.RemoveAll(b => _game.Tick - b.Tick > 900);
        // It goes with the cut, away from the side on which that came.
        if (Length(_pushed) > .003f) { if (Lift < .1f) Feet = Ground.Walk(Feet, _pushed, Radius); _pushed = Scale(_pushed, .80f); } else _pushed = default;
        if (Length(_glides) > .006f) { if (Lift < .1f) Feet = Ground.Walk(Feet, _glides, Radius); _glides = Scale(_glides, .94f); } else _glides = default;
        _speed = Far(Feet, old) * 60;
        // Two bodies never share a place.
        if (Mood is not (Mood.Gone or Mood.Prowl or Mood.Hold or Mood.Climb or Mood.Perch or Mood.Dead) && Lift < .5f && Far(Hunter.Feet, Feet) is var near && near < .95f)
            Hunter.Shove(Scale(near > .01f ? Scale(Flat(Hunter.Feet - Feet), 1 / near) : Ahead, .95f - near));
        Pose(.2f);
        if (Mood != Mood.Reel || Ticks > 40) _drawn = null;
        Motion.Tick(this, Mood == Mood.Washes ? Hand(true) : _drawn ?? Hunter.Eyes);
    }

    private void Face(Vector3 toward, float most) => Ahead = Turn(Ahead, toward, most);
    private void Move(Vector3 way, float speed) => Feet = Ground.Walk(Feet, Scale(way, speed / 60 * (speed > 6 ? 1 : Hunter.Snow.Slows(_game, Feet))), Radius);

    private void Stalk(Vector3 toward, float far)
    {
        Face(toward, .055f);
        if (Dark && _ground == 0 && Ticks > 12) { Shift(); return; }
        if (Ticks == 20 && !Favour.None && !Visits && Slick.At(_game, Feet) > .3f) _game.Once("It lifts one foot after the other out of the wet.", 260);
        float want = (Rage ? 3.1f : 4.4f) + (_side > 0 ? .3f : 0);
        var way = Scale(Right(toward), _side * (Lame ? 1.1f : 1.9f)) + Scale(toward, Math.Clamp((far - want) * 1.6f, -2.4f, 3.4f));
        Move(Unit(way), Length(way) * (_ache > 0 ? .30f : 1));
        if (Ticks % 97 == 0 && _random.Chance(.6f)) _side = -_side;
        // It hears a thought before the hand moves. Only what nobody planned reaches it.
        if (_nature.Hears && Hunter.JustSwung && far < 4 && _evades == 0)
        {
            _evades = 45; _side = _random.Chance(.5f) ? 1 : -1;
            _game.Speak(_nature.Taunts[_random.Next(_nature.Taunts.Length)], 90);
            _game.Cue("dodge", Heart);
            Go(Mood.Evade);
            return;
        }
        if (_nature.FearsDog && _game.Dog.Barking && Ticks % 3 == 0) _wait++;
        if (Calmed) Ask(far);
        else if (Ticks >= _wait || Ticks > 8 && (Hunter.Lying || Hunter.Winded)) Choose(far);
        else if (far < 1.8f && Ticks > 14) Begin(_random.Chance(.5f) ? Blow.BackRight : Blow.BackLeft);
    }

    private void Choose(float far)
    {
        _combo = 0; if (_game.Hunt == 0 && Lesson1(far) is { } first) { Reaches(first, far); return; }
        // Who lies on the ground is worth a jump.
        if (Hunter.Lying && far is > 2.4f and < 9 && !Lame) { _last = Blow.Leap; Begin(Blow.Leap); return; }
        var maybe = new List<Blow>();
        void May(Blow b, int weight) { for (int i = 0; i < weight; i++) if (b != _last) maybe.Add(b); }
        if (far > 5.2f && !Lame) May(Blow.Leap, 4);
        if (far > 6.5f) May(Blow.Throw, 4);
        if (far < 6.5f)
        {
            May(Blow.HookRight, Maimed(true) ? 1 : 4); May(Blow.HookLeft, Maimed(false) ? 1 : 4); May(Blow.Slam, 3);
            if (!Maimed(true) && !Maimed(false)) May(Blow.Grab, 3);
            if (!Lame && far > 3.6f) May(Blow.Leap, 2);
        }
        if (maybe.Count == 0) maybe.Add(Blow.HookRight);
        var blow = maybe[_random.Next(maybe.Count)];
        Reaches(blow, far);
    }
    private void Reaches(Blow blow, float far) { _last = blow; if (far > blow.Reach - .2f) { Go(Mood.Approach); Blow = blow; } else Begin(blow); }

    public int Blows;

    public void Begin(Blow blow)
    {
        Blows++;
        _lesson = _game.Teach(blow.Name) ? Lesson : 0;
        Go(Mood.Attack);
        (Blow, _landed, _late, _lost) = (blow, false, 0, 0); _slick = Lift > .5f || Favour.None ? 0 : Slick.At(_game, Feet);
        _game.Cue(blow == Blow.Slam || blow == Blow.Leap ? "roar" : "grunt", Head, blow.Damage > 30 ? 1 : .8f);
    }

    private void Strike(Vector3 toward, float far)
    {
        var b = Blow!;
        int wind = Wind(b), t = Ticks - wind;
        bool back = b.Name == "backhand";
        // It follows with its eyes until the last quarter. Then the blow goes where it goes.
        if (t < 0) { if (!back && Ticks < wind * .78f) Face(toward, .05f); return; }
        if (b.Name == "leap") { Leap(b, t); return; }
        if (b.Name == "throw")
        {
            if (t == 5) Hurl(1);
            if (t > b.Strike + b.Recover) Go(Mood.Stalk);
            return;
        }
        if (t <= b.Strike)
        {
            if (t == 0) _game.Cue("swing", Hand(b.Right), b.Damage > 30 ? 1.2f : 1);
            Move(Ahead, b.Lunge * 60 / b.Strike * MathF.Min(1, MathF.Max(0, (far - 1.1f) * 2)));
            return;
        }
        if (t == b.Strike + 1 && b == Blow.Slam) { _game.Cue("slam", Hand(true)); _game.Quake(Hand(true), 1); }
        if (t == b.Strike + 2) { Stepped(b, far); if (!_landed && b.Lunge > .4f) Slips(Ahead, .04f, .5f); }
        if (!_landed && b.Parry && !back && !Calmed && _combo < (Chapter1 ? 1 : 2) && t == b.Strike + 7 && far < 3.3f && _random.Chance(Rage ? .8f : .6f))
        {
            _combo++;
            Begin(b.Right ? _combo == 2 && _random.Chance(.5f) ? Blow.Slam : Blow.HookLeft : Blow.HookRight);
            return;
        }
        if (t > b.Strike + b.Recover + _late)
        {
            if (_landed && _nature.Laughs && !Calmed) Laugh();
            else Go(Mood.Stalk);
        }
    }

    public void Laugh()
    {
        Go(Mood.Laugh, 105);
        _game.Cue("laugh", Head);
    }

    private void Leap(Blow b, int t)
    {
        if (t == 0)
        {
            _leapFrom = Feet;
            var aim = Hunter.Feet - Feet;
            float l = Far(Hunter.Feet, Feet), go = Math.Clamp(l - .5f, 1, Dark || Hunts ? 24 : 9.5f); _ground = 430;
            _leapTo = Ground.Walk(Feet + Scale(Unit(Flat(aim)), go), default, Radius);
            _game.Cue("leap", Feet);
        }
        if (t <= b.Strike)
        {
            float s = t / (float)b.Strike;
            Feet = Ground.On(Mix(_leapFrom, _leapTo, s));
            Lift = 4 * 2.3f * s * (1 - s) + (1 - s) * MathF.Max(0, _leapFrom.Y - Feet.Y);
            if (t < b.Strike) return;
            Lift = 0;
            _game.Cue("slam", Feet, 1.2f); _game.Quake(Feet, 1.2f);
            if (Far(Hunter.Feet, Feet) < 2) Land1(Hunter.Struck(b.Damage, Feet, false, "leap"));
            if (!_landed) Slips(Unit(Flat(_leapTo - _leapFrom)), .075f, 1);
            return;
        }
        if (t > b.Strike + b.Recover + _late) { if (_landed && _nature.Laughs) Laugh(); else Go(Mood.Stalk); }
    }

    private Vector3 _glides; private int _late; private float _lost, _slick;
    /// <summary>How often it has slid, for the measuring.</summary>
    public int Slid { get; private set; }
    /// <summary>On wet ground it does not stop where it wants to. What misses slides on past you and scrabbles for a hold, the longer the wetter it is, and as long as it does every cut goes deeper and it does not tear itself away so soon.</summary>
    private void Slips(Vector3 way, float fast, float much)
    {
        _lost = _slick; if (_lost < .2f) { _lost = 0; return; } _lost *= much; _late = (int)(70 * _lost); Slid++;
        _glides = Scale(way, fast); _game.Cue("slides", Feet, .6f + .5f * _lost); _game.Once("It slides, and finds no hold.", 280);
    }

    private void Land1(Answer answer) { if (answer == Answer.Hit) _landed = true; }

    private void Hurl(float force, Vector3? at = null)
    {
        var from = Hand(true);
        var aim = (at ?? Hunter.Feet + new Vector3(0, 1.25f, 0)) - from;
        float ticks = MathF.Max(18, Length(aim) / (17 * force) * 60);
        // Where it falls to is where the hunter stood when it let go.
        Stones.Add(new() { AtFire = at != null, Kind = Blows % 3, At = from, Before = from, Speed = new(aim.X / ticks, aim.Y / ticks + Gravity * ticks / 2, aim.Z / ticks) });
        _game.Cue("swing", from, 1.3f);
    }

    private void Fly(Stone s)
    {
        (s.Before, s.At) = (s.At, s.At + s.Speed);
        s.Speed.Y -= Gravity;
        if (++s.Age > 240 || s.At.Y < Ground.Height(s.At.X, s.At.Z)) { s.Spent = true; Cracks(s); _game.Cue("stone", s.At); if (s.AtFire && !s.Returned && _game.Fire) { Douse(s.Speed); (_moves, _sit) = (0, Ticks + 90); } return; }
        if (s.Returned)
        {
            if (Mood is Mood.Gone or Mood.Dead or Mood.Kneel || Length(s.At - Heart) > 1.3f) return;
            s.Spent = true; Cracks(s);
            Wound(Part.Chest, 9, s.At, "stone");
            if (Mood == Mood.Perch) Tumble(170);
            else if (Mood is not (Mood.Kneel or Mood.Flee or Mood.Climb)) Down(110);
        }
        else if (Closest(s.Before, s.At, Hunter.Feet + new Vector3(0, .3f, 0), Hunter.Feet + new Vector3(0, 1.6f, 0)).Distance < .55f)
        {
            var answer = Hunter.Struck(20, s.Before, true, "stone");
            if (answer == Answer.Miss) return;
            if (answer != Answer.Parried) { s.Spent = true; Cracks(s); _game.Cue("stone", s.At); return; }
            // Your blade splits it. One half drops, the other lands where it came from.
            Cracks(s, true);
            var aim = Heart + new Vector3(0, .1f, 0) - s.At;
            float ticks = MathF.Max(12, Length(aim) / 24 * 60);
            s.Speed = new(aim.X / ticks, aim.Y / ticks + Gravity * ticks / 2, aim.Z / ticks);
            (s.Returned, s.Age) = (true, 0);
        }
    }

    private void Squeeze()
    {
        Hunter.Feet = Ground.On(Feet + Scale(Ahead, 1.35f));
        if (Ticks % 42 == 30) { Hunter.Bitten(11, Head); _game.Cue("bite", Head); }
        // At the end it throws you away like a bone.
        if (Ticks > 170) { Release(false); Hunter.Throw(Ahead, 1.4f, 10); }
    }

    /// <summary>It lets go of the hunter, because it was hurt or because it is done.</summary>
    public void Release(bool hurt)
    {
        Hunter.Freed(Ahead);
        if (hurt) { Go(Mood.Reel, 75); _game.Cue("pain", Head); }
        else if (_nature.Laughs) Laugh();
        else Go(Mood.Stalk);
    }

    private int _round;
    private void Flee()
    {
        // Along its own trail, and gone between the trunks.
        float along = Valley.Near(Feet).Along;
        var next = Valley.At(along + 5);
        // Behind the place it runs to it goes straight on. It used to run in a ring round it, until somebody had gone far enough away.
        if (Goal != default) next = Far(Feet, Hunter.Feet) > Far(Goal, Hunter.Feet) - 2.5f ? Feet + Scale(Unit(Flat(Feet - Hunter.Feet)), 5) : Goal;
        // A rock or a trunk in its way: it turns along it until it gets by.
        var way = Unit(Flat(next - Feet)); if (Ticks <= 1) _round = 0; if (_round > 0) { var (sin, cos) = SinCos(.05 * _round); way = Scale(way, cos) + Scale(Right(way), sin); }
        Face(way, .16f); var was = Feet; float fast = Lame ? 6 : 8.6f;
        Move(Ahead, fast); _round = Far(Feet, was) < fast / 60 * .6f ? _round + 2 : Math.Max(0, _round - (Ticks % 3 == 0 ? 1 : 0));
        if (Ticks % 26 == 0) _game.Cue("tread", Feet, 1.2f);
        if (Ticks > 60 && (Far(Feet, Hunter.Feet) > 34 || Ticks > 600)) Go(Mood.Gone);
    }

    // ---------------------------------------------------------------- the turn in the last fight, see Dark.cs

    private void Climb()
    {
        var goal = _through ? Ground.On(ProjectGame.Embers) : _perch;
        if (Ticks < 16) { Face(Unit(Flat(goal - Feet)), .16f); return; }
        if (_through)
        {
            // One bound into the middle of your fire, and from there up. What burned lies where its foot sent it.
            float leg = MathF.Min(1, (Ticks - 16) / MathF.Max(14, 3.2f * Far(_leapFrom, goal))); Feet = Ground.On(Mix(_leapFrom, goal, leg)); Lift = 4 * 1.1f * leg * (1 - leg); Face(Unit(Flat(goal - _leapFrom)), .2f);
            if (leg < 1) return;
            _through = false; Douse(_perch - goal); _game.Quake(Feet, .6f); _leapFrom = Feet; Ticks = 4; return;
        }
        float s = MathF.Min(1, (Ticks - 16) / MathF.Max(38, 2.4f * Far(_leapFrom, _perch)));
        var at = Mix(_leapFrom, _perch, s);
        Feet = at with { Y = Ground.Height(at.X, at.Z) };
        Lift = MathF.Max(0, at.Y + 4 * 2.2f * s * (1 - s) - Feet.Y);
        if (s >= 1) Go(Mood.Perch);
    }

    internal void Tumble(int ticks)
    {
        if (Hunts) { if (_snuffed) Knocked(ticks); else { Found++; _runs = 2; Sounds("grunt", Head, 1.3f); Flit(); } return; }
        // Out of the crown into the ring of boulders.
        var out_ = Flat(Feet - Valley.Den); Feet = Ground.Walk(Valley.Den + Scale(Unit(out_), Math.Clamp(Length(out_) - 5.5f, 2, 9.5f)), default, Radius); Drops(); _ground = 520; _fell = true;
        Lift = 0;
        _game.Cue("slam", Feet, 1.2f); _game.Quake(Feet, 1);
        Down(ticks);
    }

    // ---------------------------------------------------------------- wounds

    /// <summary>It lies on the ground and everything is open.</summary>
    public void Down(int ticks) { if (Mood == Mood.Hold) Hunter.Freed(Ahead); Balance = 0; _combo = 0; Go(Mood.Fall, ticks); _game.Cue("fall", Feet); }

    public void Parried() { _combo = 0; Go(Mood.Reel, Ends ? 84 : 64); if (Asked == 0) Answered(); else if (Ends && _misses > 1) _game.Tell("[fire] Now, and past it", 84); }

    // Once it is in the air, nothing turns it any more. A grab it does not break off for a dog.
    public override bool Heeds => Mood == Mood.Attack && Blow is { } b && b != Blow.Grab && !_landed && b.Name != "throw" && Ticks < Wind(b);
    public override void Startles(Vector3 at) { _combo = 0; _drawn = at; Go(Mood.Reel, 50); }
    private Vector3? _drawn;

    /// <summary>The dog has it by the leg.</summary>
    public override bool Bite()
    {
        if (Mood is Mood.Gone or Mood.Kneel or Mood.Dead or Mood.Perch or Mood.Climb or Mood.Flee or Mood.Fall or Mood.Stuck) return false;
        if (Mood == Mood.Hold) Hunter.Freed(Ahead);
        Go(Mood.Harried, _nature.FearsDog ? 250 : 130);
        _game.Cue("pain", Head, .8f);
        return true;
    }

    /// <summary>A paper with a name on it. The right one holds it, a wrong one only angers it.</summary>
    public override void Named(bool right)
    {
        if (right) { if (Mood == Mood.Hold) Hunter.Freed(Ahead); if (Mood is Mood.Perch or Mood.Climb) Tumble(10); _papers++; Marked = 230; Go(Mood.Stuck, _papers > 1 ? 140 : 230); _game.Cue("bound", Heart); }
        else { Fury = 1800; if (Mood is Mood.Stalk or Mood.Approach) _wait = 0; _game.Cue("roar", Head, 1.2f); }
    }

    public override bool Hard(int part) => (Part)part == Part.Head;
    public override Blade.Coat Wears(int part) => (Part)part == Part.Head ? Blade.Coat.Mane : Blade.Coat.Hair;
    public override float Recoils => 0;
    public override void Topples(Vector3 at) { _combo = 0; Go(Mood.Fall, 90); }
    public override void Anew(int ticks) { if (Mood is Mood.Reel or Mood.Fall or Mood.Laugh or Mood.Harried) (_bled, _spent, Ticks) = (0, 0, Math.Max(2, Ticks - ticks)); }
    public override float Wound(int part, float force, Vector3 at, string how) => Wound((Part)part, force, at, how);
    public float Wound(Part part, float force, Vector3 at, string how)
    {
        if (Mood is Mood.Gone or Mood.Dead || Finished) return 0;
        if (Ends && how == "blade" && Hunter.Round > 0) { Finish(part, at); return Last; }
        if (Asked == 2 && Mood == Mood.Attack && Blow == Blow.Grab && Ticks < Wind(Blow) + 2 && how is "blade" or "stab" or "arrow") Answered();
        float d = force * part switch { Part.Head => 1.5f, Part.Chest => 1, Part.Belly => 1.1f, _ => .9f } * (First ? 1.3f : 1);
        if (how == "blade" && _nature.FearsDog && Mood != Mood.Harried && Mood != Mood.Stuck) d *= .62f;
        if (Mood == Mood.Laugh && part == Part.Head) d *= 1.7f;
        if (Mood == Mood.Harried) d *= _nature.FearsDog ? 1.45f : 1.2f;
        else if (Mood == Mood.Stuck) d *= 1.6f;
        else if (Open) d *= 1.3f + (Mood == Mood.Attack ? .4f * _lost : 0);
        // Who has seen a blow often enough cuts into the arm that strikes, and it goes down.
        bool met = how == "blade" && Mood == Mood.Attack && Blow is { } b && b.Name != "leap" && Hunter.Knows(b.Name) && Ticks - Wind(b) is >= -6 and var into && into <= b.Strike && (b.Right && part is Part.ArmR or Part.ForeR || b.Left && part is Part.ArmL or Part.ForeL);
        if (met) d *= 2;
        // One opening is worth a few good cuts, and one way down from the trees as well. More than that it does not give.
        bool answers = Mood is Mood.Reel or Mood.Fall or Mood.Stuck or Mood.Laugh or Mood.Harried || Mood == Mood.Attack && Open && !met;
        if (answers && how != "picture") d = MathF.Min(d, MathF.Max(1, Worth - _spent + 2)); if (Dark && Lift < .5f) d = MathF.Min(d, MathF.Max(1, (_fell ? 24 : 15) * (First ? 1.5f : 1) - _bled));
        if (Hunts) { Bled |= Landed || Mood == Mood.Perch; if (Mood == Mood.Perch && how != "stone") { Knocked(how == "arrow" ? 100 : 150); } }
        bool lame = Lame, right = Maimed(true), left = Maimed(false);
        Hurt[(int)part] += d;
        if (how == "blade") _ache = Aches;
        Flinch(part, at, d); bool deep = how == "stab" && Mood == Mood.Prowl;
        // A thrust goes in behind the first hair, and the mane around the steel soaks it up.
        if (how != "stone") Motion.Open(part, deep ? at + Scale(Hunter.Sight, .12f) : at, d, how == "blade" && _game.Hunter.Blows.Count > 0 ? _game.Hunter.Blows[^1].Way : default); if (deep) { (Motion.Cuts[^1].Wide, Motion.Cuts[^1].Age) = (.29f, 120); Motion.Open(part, at - Scale(Hunter.Sight, .06f), d); (Motion.Cuts[^1].Wide, Motion.Cuts[^1].Age) = (.24f, 60); }
        Health = MathF.Max(Floor, Health - d); if (Dark && Lift < .5f && (_bled += d) > (_fell ? 21 : 12) * (First ? 1.5f : 1)) _ground = Math.Min(_ground, 40);
        // With closed eyes one hears what it was: only the mane, or flesh, or the skull and the thin bones.
        _game.Cue(how is "stab" or "arrow" ? how : how != "blade" ? "flesh" : part == Part.Head || d > 5 && part is Part.ForeL or Part.ForeR or Part.ShinL or Part.ShinR ? "bone" : d < 4.2f ? "hair" : "flesh", at, MathF.Min(1.3f, .6f + d / 20));
        if (how == "blade" && Lift < .1f && Mood is not (Mood.Hold or Mood.Stuck)) _pushed = Scale(Unit(Unit(Flat(_game.Hunter.Blows.Count > 0 ? _game.Hunter.Blows[^1].Way : Ahead)) + Scale(Unit(Flat(Feet - Hunter.Feet)), .8f)), force >= 9 ? .075f : .038f);
        if (!lame && Lame) _game.Once("Its leg gives. It will not leap any more.");
        else if (!right && Maimed(true) || !left && Maimed(false)) _game.Once("That arm hangs. Its blows come slower from there.");
        if (Mood == Mood.Rest) { Down(90); return d; }
        if (met) { _game.Cue("pain", Head, 1.2f); Down(100); return d; }
        bool strong = force >= 9;
        if (answers)
        {
            // An opening is worth a few good cuts. Then it tears loose, and it takes a while before it falls again.
            _spent += d;
            if (_spent >= Worth) Loose();
            return d;
        }
        if (_steady == 0) Balance += d * (part == Part.Head ? 2.4f : 1.7f);
        if (Mood == Mood.Attack && Blow == Blow.Grab && Ticks < Wind(Blow) + 2) { _game.Cue("pain", Head); Go(Mood.Reel, 60); }
        else if (Balance >= 58 && Mood is not (Mood.Fall or Mood.Stuck or Mood.Hold or Mood.Perch or Mood.Climb or Mood.Prowl)) { _game.Cue("pain", Head); Down(120); }
        else if (Mood is Mood.Stalk or Mood.Approach) { if (how != "stab") _game.Cue("pain", Head, .7f); if (strong) Go(Mood.Reel, 26); else if (Ticks < _wait - 10) _wait = Ticks + 10; }
        else if (strong && how != "stab") _game.Cue("pain", Head, .8f);
        return d;
    }

    private float Worth => (First ? 1.5f : 1) * Mood switch { Mood.Reel => 8, Mood.Fall => 14, Mood.Stuck => _papers > 1 ? 9 : 18, Mood.Laugh => 14, Mood.Attack => 8 + 14 * _lost, _ => _nature.FearsDog ? 16 : 7 };

    private void Loose()
    {
        if (Mood == Mood.Harried) _game.Dog.Shaken();
        _steady = 420; Balance = 0; Marked = 0;
        _game.Cue("grunt", Head, 1.2f);
        if (Dark && _bled > 11) { Shift(); return; }
        Go(Mood.Evade); _back = true;
    }

    public override bool Bitten => Mood == Mood.Harried;
    public override void Gnaw() => Hurt[(int)Part.ShinR] += .6f;
    public override bool Reachable => Mood is not (Mood.Perch or Mood.Climb or Mood.Flee or Mood.Gone);
    public override void Draw(Canvas canvas) { ApeLook.Draw(canvas, this, _poses); if (Mood == Mood.Stuck) ApeShape.Charm(canvas, this); }
    public override void Stabbed(int count) { Wound(Part.ForeR, 2.2f, Hand(true), "stab"); if (count >= 5) Release(true); }

    /// <summary>For the turntable: live one tick of a mood without a mind of its own.</summary>
    internal void Study(Mood mood, Blow? blow, int ticks, int until, Vector3? watch = null)
    {
        Array.Copy(Body, Before, Bones);
        var old = Feet; (Mood, Blow, Ticks, _until) = (mood, blow, ticks, until);
        if (mood == Mood.Stalk) Move(Right(Ahead), 1.9f);
        else if (mood == Mood.Approach) Move(Ahead, 4.3f);
        else if (mood == Mood.Flee) Move(Ahead, 8.6f);
        else if (mood == Mood.Reel) Move(Ahead, ticks < 16 ? -1.7f : 0);
        else if (mood == Mood.Attack && blow is { } b && ticks - Wind(b) is >= 0 and var t) { if (b.Name == "leap") { if (t < b.Strike + b.Recover) Leap(b, t); } else if (t <= b.Strike) Move(Ahead, b.Lunge * 60 / b.Strike); }
        _speed = Far(Feet, old) * 60;
        Pose(.2f);
        Motion.Tick(this, watch ?? Hunter.Eyes);
    }

    // ---------------------------------------------------------------- the body

    public Vector3 Hand(bool right) => Body[(int)(right ? Part.ForeR : Part.ForeL)].B;
    private Vector3 World(Vector3 local, float lift) => Feet + Scale(Right(Ahead), local.X) + Scale(Ahead, local.Z) + new Vector3(0, local.Y + lift, 0);
    private Vector3 Hip(int side) => Ground.On(Feet + Scale(Right(Ahead), side == 0 ? -.27f : .27f));

    /// <summary>A number on a spring: it starts slowly, runs past its goal and settles.</summary>
    private struct Spring
    {
        public float At, Speed;
        public void To(float goal, float w) { Speed += (goal - At) * w * w - Speed * 1.45f * w; At += Speed; }
        public void Set(float at) => (At, Speed) = (at, 0);
    }

    /// <summary>From -1 to 1 and back in so many ticks, soft at the ends.</summary>
    private static float Wave(int t, int ticks) => Easing.Smooth(MathF.Abs(t % ticks / (ticks / 2f) - 1)) * 2 - 1;

    private Spring _crouch, _lean, _chin, _twist, _sway;
    private Vector3 _rightSpeed, _leftSpeed;
    private int _age;

    /// <summary>The body gives way where it was hit.</summary>
    private void Flinch(Part part, Vector3 at, float force)
    {
        float much = MathF.Min(1, force / 14), side = Math.Clamp(Dot(at - Heart, Right(Ahead)) * 2.5f, -1, 1);
        // The cut takes the shoulders along.
        float along = _game.Hunter.Blows.Count > 0 && _game.Tick - _game.Hunter.Blows[^1].Tick < 2 ? Dot(_game.Hunter.Blows[^1].Way, Right(Ahead)) : 0;
        _hurtSide = side < 0 ? -1 : 1;
        _twist.Speed += side * .07f * much + along * .10f * much; _sway.Speed += along * .010f * much;
        if (part is Part.Head or Part.Chest) { _lean.Speed -= .05f * much; _chin.Speed += (part == Part.Head ? .13f : .04f) * much; }
        else if (part == Part.Belly) { _lean.Speed += .05f * much; _crouch.Speed += .03f * much; }
        else if (part >= Part.ThighL) { _crouch.Speed += .06f * much; _sway.Speed += (part < Part.ThighR ? -.014f : .014f) * much; }
        else if (part < Part.ArmR) _leftSpeed += new Vector3(-.03f, -.02f, -.05f) * much; else _rightSpeed += new Vector3(.03f, -.02f, -.05f) * much;
    }

    /// <summary>Ticks since the blade went into it through the slats, or -1.</summary>
    internal int Deep => _game.Deep;
    /// <summary>Both feet under it at once, after a jump that nobody sees.</summary>
    internal void Plant() { for (int i = 0; i < 2; i++) (_foot[i], _step[i]) = (Hip(i), 0); }
    /// <summary>Its left hand has the blade: from the middle of the scream until it has torn itself off.</summary>
    internal bool Grasps => Deep >= ProjectGame.Screams + 5;
    internal (Vector3 Wrist, Vector3 Along, Vector3 Palm) Hold => _game.Grip;
    /// <summary>It lies on the roof of the litter.</summary>
    internal bool Above => _game.Chapter == Chapter.Litter && _game.Smell == ProjectGame.Nose.Above;
    private int _hurtSide = 1;
    /// <summary>Ticks in which it still carries the last cut: one heavy step, before it is quick again.</summary>
    private int _ache;
    private const int Aches = 22;

    private void Pose(float ease)
    {
        _age++;
        float breath = Easing.Smooth(MathF.Abs(_age % 90 / 45f - 1)) * .05f, walk = MathF.Min(1, _speed / 1.6f), step = Wave(_age, 52);
        // Twist draws the right shoulder back, sway moves the weight to the right.
        float crouch = .30f, lean = .68f, chin = .2f, twist = .16f * step * walk, sway = .07f * step * walk;
        Vector3 right = new(.66f, .44f + breath + .10f * MathF.Max(0, step) * walk, .60f - .20f * step * walk), left = new(-.66f, .44f + breath + .10f * MathF.Max(0, -step) * walk, .60f + .20f * step * walk);
        float quick = .16f, torso = 0, nose = 0; int beat = 0; _treads = false; _goes = Mix(_goes, MathF.Min(10, Far(Feet, _was) * 60), .3f);
        switch (Mood)
        {
            case Mood.Prowl:
                float stroll = Wave(_age, 60);  (crouch, lean, chin, twist, sway) = (.95f, 1.05f, .3f, .22f * stroll, .06f * stroll); (right, left) = (new(.5f, .08f + .16f * MathF.Max(0, stroll), .8f - .2f * stroll), new(-.5f, .08f + .16f * MathF.Max(0, -stroll), .8f + .2f * stroll));
                if (Lift < .05f && _goes is > .2f and < 7 && Dot(Unit(Feet - _was), Ahead) > .6f && (_game.Chapter != Chapter.Litter || Far(Feet, Valley.Litter) >= 2.6f)) Knuckles(_age, 60, .60f, .50f, .16f, ref right, ref left);
                if (_game.Chapter == Chapter.Litter && _game.Smell == ProjectGame.Nose.Above)
                {
                    // It lies on the roof, and one hand comes down over the edge, feels along the bars and goes back.
                    float s = _game.SmellTicks, down = Easing.Smooth((s - 150) / 60) * (1 - Easing.Smooth((s - 330) / 40)); (crouch, lean, chin, twist, sway) = (2.05f, 2.6f, -.2f, 0, 0);
                    left = new(-.50f, .20f, .60f); right = new(.42f - .46f * Easing.Smooth((s - 225) / 90), .20f - 1.08f * down, .62f - .04f * down); quick = .2f;
                }
                else if (_game.Chapter == Chapter.Litter && _game.Smell != ProjectGame.Nose.Leaves && Far(Feet, Valley.Litter) < 2.6f)
                {
                    // One fist on the frame and the nose at the slats: three short breaths in, and then it listens.
                    int smell = _game.SmellTicks % 116; float sniff = smell > 50 ? Wave(smell, 22) : 0; (crouch, lean, chin, twist, sway) = (1.05f, .98f, .25f + .16f * sniff, .10f, .03f);
                    (right, left) = (new(.46f, 1.20f, 1.62f), new(-.52f, .06f, .70f)); quick = .11f;
                    if (_game.Smell == ProjectGame.Nose.Tries) { float knock = _game.SmellTicks % 58; right.Z = knock is > 30 and < 40 ? 1.35f : knock < 48 ? 1.68f : 1.6f; quick = knock is > 38 and < 44 ? .5f : .14f; }
                    if (_game.Smell == ProjectGame.Nose.Breaks) { right = _game.SmellTicks < 10 ? new(.10f, 1.02f, 1.66f) : new(.62f, .95f, 1.28f); quick = _game.SmellTicks < 10 ? .5f : .2f; }
                    if (_game.Smell == ProjectGame.Nose.Looks) { right = new(.55f, 1.38f, 1.62f); (chin, twist, sway) = (.32f, 0, 0); }
                    // The steel is in it, and nothing moves but a shiver.
                    if (Deep >= 0) { (chin, lean) = (.40f, .92f); twist = .03f * Wave(Deep, 4); right = new(.62f, 1.30f, 1.45f); }
                    nose = _game.Smell == ProjectGame.Nose.Looks ? 1 : _game.Smell == ProjectGame.Nose.Breaks ? Easing.Smooth((_game.SmellTicks - 26) / 54f) : 0;
                }
                break;
            case Mood.Rest: (crouch, lean, chin) = (1.35f, .75f, -.4f); (right, left) = (new(.3f, .5f, .6f), new(-.45f, .1f, .6f)); break;
            case Mood.Reel when Deep >= 0:
                // Your blade is still in it. It throws its head back, takes the bars in both hands, comes at you once more and tears itself off.
                float rip = Wave(Deep, 7); nose = 1;
                if (Deep < ProjectGame.Comes) { (crouch, lean, chin, twist) = (.55f, .55f, 1.75f + .15f * rip, .12f * rip); (right, left) = (new(.95f, 1.55f, .75f), new(-.95f, 1.35f, .85f)); quick = .42f; }
                else if (Deep < ProjectGame.Comes + 12) { (crouch, lean, chin) = (1, 1.15f, .30f); (right, left) = (new(.46f, 1.25f, 1.62f), new(-.40f, 1.05f, 1.62f)); quick = .5f; }
                else { (crouch, lean, chin, twist, sway) = (.60f, .45f, .9f + .2f * rip, .30f * rip, .07f * rip); (right, left) = (new(.46f, 1.25f, 1.55f), new(-.40f, 1.05f, 1.55f)); quick = .45f; }
                // The left hand finds the steel and closes round it.
                if (Grasps) { var fore = Body[(int)Part.ForeL]; var grip = _game.Grip.Wrist + Scale(Unit(fore.B - fore.A), .16f) - Feet; left = new(Dot(grip, Right(Ahead)), grip.Y - Lift, Dot(grip, Ahead)); }
                torso = .34f; break;
            case Mood.Reel:
                float h = _hurtSide; var face = new Vector3(.10f, 1.50f, .92f); var prop = new Vector3(.62f, .10f, .80f);
                if (Ticks < 10) { 
                    // First the head, then the shoulder, then the hips.
                    (crouch, lean, chin, twist, sway) = (Ticks < 7 ? .30f : .05f, Ticks < 4 ? .55f : -.42f, 1.15f, Ticks < 3 ? 0 : .70f * h, Ticks < 7 ? 0 : -.15f * h); (right, left) = (new(1.2f, 1.75f, -.1f), new(-1.25f, 1.35f, -.15f)); quick = .30f; }
                else if (Ticks < _until - 14)
                {
                    // It folds over the pain, one hand at the face and one on the ground, and shakes its head.
                    float shake = Ticks > 26 ? Wave(Ticks, 13) : 0; (crouch, lean, chin, twist, sway) = (.62f, .98f, -.45f + .12f * shake, -.30f * h + .16f * shake, .10f * h); quick = .16f;
                    (right, left) = h > 0 ? (face, prop with { X = -prop.X }) : (prop, face with { X = -face.X });
                }
                else (crouch, lean, chin) = (.35f, .62f, .5f);
                break;
            case Mood.Fall when Finished:
                // The round cut has gone through it. It stands, and does not know it yet. Then one knee goes, it pushes itself up once more, looks at you, and both knees go.
                float gives = Easing.Smooth((Ticks - 16) / 13f), again = Easing.Smooth((Ticks - 34) / 15f), sinks = Easing.Smooth((Ticks - 57) / 18f), one = gives * (1 - again), side1 = _hurtSide, trembles = Wave(Ticks, 5) * again * (1 - sinks);
                (crouch, lean, chin, twist, sway) = (-.06f + 1.02f * one + .30f * again + 1.10f * sinks, -.16f + .98f * one + .42f * again + .45f * sinks, .95f - 1.25f * one - .30f * again - .75f * sinks, .62f * side1 * (1 - gives) + .20f * side1 * one + .02f * trembles, -.05f * side1 - .15f * side1 * one + .018f * trembles);
                Vector3 thrown = new(1.05f, 1.15f, .10f), found = new(.60f, .08f, .92f), pushes = new(.52f, .60f, .50f), lies = new(.50f, .07f, .72f); var hands = Vector3.Lerp(Vector3.Lerp(Vector3.Lerp(thrown, found, gives), pushes, again), lies, sinks); right = hands; left = hands with { X = -hands.X };
                // One hand holds the wound, the other finds the ground.
                var wound = new Vector3(.12f * side1, 1.02f - .30f * one - .25f * sinks, .50f + .25f * one); if (side1 > 0) right = Vector3.Lerp(right, wound, gives * (1 - sinks)); else left = Vector3.Lerp(left, wound, gives * (1 - sinks));
                quick = Ticks < 8 ? .34f : .20f; break;
            case Mood.Fall:
                if (Ticks < 12) { (crouch, lean, chin, twist) = (.75f, -.35f, 1.1f, .5f * _hurtSide); (right, left) = (new(1.1f, 1.7f, .3f), new(-1.1f, 1.7f, .2f)); quick = .3f; }
                else if (Ticks < _until - 26) { (crouch, lean, chin) = (1.38f, 1.5f, -.25f + breath * 3); (right, left) = (new(.72f, .1f, 1.15f), new(-.62f, .1f, 1)); quick = .25f; }
                else { (crouch, lean, chin, sway) = (.95f, 1.15f, .1f, .08f); (right, left) = (new(.6f, .1f, .8f), new(-.6f, .1f, .7f)); quick = .12f; }
                break;
            case Mood.Stuck:
                float tug = Wave(Ticks, 22); (crouch, lean, chin, twist, sway) = (.62f, .45f, .35f + .3f * tug, .34f * tug, .05f * tug); (right, left) = (new(.95f, .95f + .12f * tug, .35f), new(-.95f, .95f - .12f * tug, .35f)); quick = .3f; break;
            case Mood.Kneel or Mood.Dead when Ticks < 16 && !Finished: (crouch, lean, chin, twist) = (.35f, -.15f, .8f, .3f * _hurtSide); (right, left) = (new(.85f, .8f, .1f), new(-.85f, .9f, .1f)); quick = .14f; break;
            case Mood.Kneel: (crouch, lean, chin) = (1.4f, 1.05f, -.3f + breath * 2); (right, left) = (new(.5f, .05f, .9f), new(-.5f, .05f, .9f)); quick = .09f; break;
            case Mood.Dead: (crouch, lean, chin, sway) = (1.78f, 1.75f, -.75f, .05f); (right, left) = (new(.75f, .06f, 1.5f), new(-.85f, .06f, .75f)); quick = Ticks < 34 ? .08f : .13f; break;
            case Mood.Washes:
                // It squats at the water. The right hand goes down, fills, and lays it on the wound at the breast. Then it holds still, because it is cold.
                float w = Ticks % 170, dips = Easing.Smooth((w - 8) / 24) * (1 - Easing.Smooth((w - 44) / 30)), holds = Easing.Smooth((w - 46) / 30) * (1 - Easing.Smooth((w - 132) / 30)), rubs = holds * Wave(Ticks, 16);
                (crouch, lean, chin, twist) = (1.24f + .12f * dips, .66f + .55f * dips, -.32f - .22f * holds - .15f * dips, -.22f * dips + .12f * holds); right = Vector3.Lerp(new(.46f, .42f, .82f), new(.24f, -.28f, 1.28f), dips); right = Vector3.Lerp(right, new(-.22f + .05f * rubs, 1.02f + .07f * rubs, .46f), holds); left = new(-.60f, .06f, .72f); quick = .16f; break;
            case Mood.Laugh:
                // It slaps its belly and rocks.
                float ha = Wave(Ticks, 10), rock = Wave(Ticks, 46);
                (crouch, lean, chin, twist, sway) = (.28f + .06f * ha, -.14f - .10f * rock, 1, .10f * rock, .05f * rock); (right, left) = (new(.30f, 1.02f + .07f * ha, .62f), new(-.34f, .96f - .07f * ha, .62f)); quick = .35f; break;
            case Mood.Harried:
                float swat = Wave(Ticks, 26); (crouch, lean, chin, twist, sway) = (.55f, 1, -.35f, .35f + .30f * swat, -.08f); (right, left) = (new(.85f, .66f + .44f * swat, .45f - .35f * swat), new(-.62f, .12f, .75f)); quick = .28f;
                // One fist swats, and the other carries it along.
                if (Lift < .05f && _goes > .5f) { var swats = right; Knuckles(Ticks, 26, .55f, .62f, .30f, ref swats, ref left); _bears[0] = false; }
                break;
            case Mood.Hold:
                float jolt = Ticks % 42 is > 12 and < 31 ? Wave(Ticks, 9) : 0; (crouch, lean, chin, twist) = (.1f, .45f, .1f, .10f * jolt); (right, left) = (new(.28f, 1.35f, 1.2f), new(-.28f, 1.35f, 1.2f)); quick = .4f; break;
            case Mood.Flee: (crouch, lean) = (.55f, 1.1f); goto case Mood.Approach;
            case Mood.Approach:
                // Knuckles to the ground in turns when it runs, and the back rolls with them.
                if (Mood == Mood.Approach) (crouch, lean) = (.45f, .95f);
                float a = Easing.Smooth(MathF.Abs(Ticks % 26 / 13f - 1)), roll = Wave(Ticks, 26);
                (right, left) = (new(.5f, .1f + .5f * a, .5f + 1.0f * a), new(-.5f, .6f - .5f * a, 1.5f - 1.0f * a)); if (Lift < .05f) Knuckles(Ticks, 26, .80f, .5f, .42f, ref right, ref left); quick = .4f; torso = .35f; twist = -.34f * roll; sway = .05f * roll; lean += .10f * Wave(Ticks, 13); crouch += .08f * Wave(Ticks + 4, 13); chin = .45f; break;
            case Mood.Climb: (crouch, lean) = Ticks < 34 ? (1, .9f) : (.6f, .5f); quick = .25f; break;
            case Mood.Perch:
                beat = Hunts ? _trick != Trick.Waits && Ticks - _event + 64 is > 0 and < 74 and var draws ? draws : 0 : Ticks % 92;
                (crouch, lean, chin) = (.5f, .6f, 0);
                if (beat < 24) { right = new(.7f, .1f, .6f); (crouch, lean) = (.85f, .95f); } else if (beat < 62) { right = new(.75f, 2.4f, -.5f); (lean, twist, chin) = (.1f, .6f, .3f); } else if (beat < 74) { right = new(-.2f, 1.3f, 1.2f); quick = .5f; (lean, twist) = (.95f, -.6f); torso = .4f; }
                break;
            case Mood.Attack when Blow is { } b:
                int wind = Wind(b), t = Ticks - wind;
                float to = b.Left && b.Right ? 0 : b.Right ? 1 : -1; bool back = b.Name == "backhand"; if (back) to = -to;
                Vector3 hand; var rest = new Vector3(.62f, back ? .4f : .30f, .78f); if (b.Right) left = rest with { X = -rest.X }; if (b.Left) right = rest;
                if (t < 0)
                {
                    // Drawn back early and held there: that is the moment to read it.
                    hand = b.Up; quick = Blow == Blow.Throw && Ticks < 18 ? .3f : _combo > 0 ? .24f : .17f;
                    (crouch, lean, chin, twist, sway) = (.42f, .30f, .3f, .72f * to, .13f * to);
                    // First down, then up on its toes with everything it has.
                    if (b == Blow.Slam) { (crouch, lean, chin) = Ticks < 13 ? (.80f, .85f, .1f) : (-.16f, -.30f, .75f); if (Ticks < 11) hand = new(.5f, .5f, .7f); }
                    if (b == Blow.Grab) (crouch, lean, chin) = (.5f, .2f, .35f);
                    if (b.Name == "leap") (crouch, lean, chin) = (1.15f, 1.1f, .3f);
                    // The last one, with everything it has. First it sinks and takes the arm down and behind it, then it grows until it stands on its toes, and the whole back is turned.
                    if (b == WholeRight || b == WholeLeft)
                    {
                        float grows = Easing.Smooth((Ticks - .42f * wind) / (.46f * wind)); (crouch, lean, chin, twist, sway) = (.78f - 1.02f * grows, .62f - .82f * grows, .10f + .50f * grows, (.70f + .50f * grows) * to, (.20f - .04f * grows) * to);
                        hand = Vector3.Lerp(new(.98f, .35f, -.42f), b.Up + new Vector3(.12f, .34f, -.28f), grows); var before = Vector3.Lerp(new(-.42f, .55f, .80f), new(-.50f, 1.22f, 1.05f), grows); if (b.Right) left = before; else right = before with { X = -before.X }; quick = .20f;
                    }
                    if (b == Blow.Throw) { if (Ticks < 18) { hand = new(.7f, .1f, .7f); (crouch, lean, twist) = (.85f, 1.05f, -.2f); } else (crouch, lean, twist) = (.2f, .0f, .8f); }
                    // In a lesson it does not stand like a statue. It goes on drawing back until the arm shakes.
                    if (_lesson > 0 && b.Name is not ("leap" or "throw")) { float drawn = Math.Clamp((Ticks - 14) / (float)(wind - 14), 0, 1), shakes = (Ticks % 8 < 4 ? .075f : -.075f) * drawn * drawn; hand += new Vector3(.10f * drawn + shakes, .20f * drawn, -.26f * drawn + shakes); twist += .30f * drawn * to; crouch += .22f * drawn; lean -= .22f * drawn;
                        // Twice it draws a breath and pulls: the first time it rocks toward you and thinks better of it, the second time it means it.
                        float rolls = MathF.Max(0, Wave(Ticks - 10, 44)) * (1 - drawn), heave = Easing.Smooth(MathF.Abs((Ticks + 11) % 22 / 11f - 1)); lean += .42f * rolls; crouch += .20f * rolls + .07f * heave; chin += .22f * drawn - .15f * rolls; sway += (.12f * drawn - .06f * rolls) * to; hand += new Vector3(0, -.22f * rolls, .34f * rolls); }
                    float edge = Easing.InQuad((Ticks - wind + 9) / 9f);
                    hand += Scale(new Vector3(.08f, .1f, -.12f), edge); twist += .18f * edge * to;
                }
                else if (t <= b.Strike)
                {
                    // The hips go first, and the arm comes after them.
                    hand = Bend(b.Up, b.Over, b.End, Easing.InQuad(t / (float)b.Strike) * .5f + t / (float)b.Strike * .5f); quick = 1; torso = .42f;
                    (crouch, lean, chin, twist, sway) = (.35f, b.Lean + .35f, .1f, -.85f * to, -.14f * to);
                    if (b == WholeRight || b == WholeLeft) (crouch, lean, twist, sway) = (.48f, b.Lean + .55f, -1.15f * to, -.20f * to); if (b.Name == "throw") twist = -.7f; if (b == Blow.Slam) (crouch, lean) = (.10f, 1.10f); if (b.Name == "leap") (crouch, lean, chin) = (.35f, .5f, .4f);
                }
                else
                {
                    int after = t - b.Strike; hand = b.End; quick = after < 8 ? .22f : .14f;
                    if (b == Blow.Slam || b.Name == "leap") (lean, crouch, chin) = after < 26 ? (1.35f, 1.12f, -.35f) : (1.0f, .6f, .1f);
                    else { (lean, crouch, chin, twist, sway) = after < 14 ? (.95f, .5f, -.05f, -.62f * to, -.12f * to) : (.7f, .3f, .1f, 0, 0); if (after > 16) hand = new(.62f, .42f, .7f); }
                }
                // It has thrown itself into it, and catches itself with the fist on the ground.
                if ((b == WholeRight || b == WholeLeft) && t > b.Strike) { float caught = 1 - Easing.Smooth((t - b.Strike - 26) / 14f); (crouch, lean, chin, twist, sway) = (.35f + .55f * caught, .68f + .50f * caught, .15f - .35f * caught, -.75f * to * caught, -.16f * to * caught); hand = Vector3.Lerp(new(.60f, .42f, .60f), new(-.18f, .10f, 1.05f), caught); }
                if (b.Right) right = hand;
                if (b.Left) left = hand with { X = -hand.X };
                break;
        }
        if (Calmed && Mood == Mood.Stalk)
        {
            // It does not crouch any more. It stands up like somebody who has known you for a long time, and before it asks, it draws one breath and lets it go.
            float since = Breathes, fills = since is >= 0 and < 60 ? Easing.Smooth(since / 13f) * (1 - Easing.Smooth((since - 15) / 24f)) : 0, empties = since is >= 0 and < 60 ? Easing.Smooth((since - 16) / 20f) * (1 - Easing.Smooth((since - 42) / 16f)) : 0;
            (crouch, lean, chin, twist, sway) = (.02f + .12f * walk - .16f * fills + .12f * empties, .30f + .10f * walk - .24f * fills + .20f * empties, .46f + .30f * fills - .16f * empties, .12f * step * walk, .06f * step * walk);
            float hangs = .50f + .09f * fills - .05f * empties; right = new(.64f + .07f * fills, hangs + .05f * MathF.Max(0, step) * walk, .26f - .22f * step * walk); left = new(-.64f - .07f * fills, hangs + .05f * MathF.Max(0, -step) * walk, .26f + .22f * step * walk); quick = .13f;
        }
        if (_ache > 0 && Mood is (Mood.Stalk or Mood.Approach or Mood.Evade))
        {
            // The weight falls on the leg of the other side, the back rounds and the shoulder draws in.
            float k = Easing.Smooth(_ache / (float)Aches); crouch += .42f * k; lean += .22f * k; chin -= .45f * k; sway -= .15f * _hurtSide * k; twist += .30f * _hurtSide * k; quick = MathF.Max(quick, .2f);
        }
        if (Hugs)
        {
            // Both arms round the trunk and the chest at the bark. The right one lets go to throw.
            float creep = .10f * Wave(_age, 70); left = Bark(-1.15f, 1.75f + creep); if (beat == 0) right = Bark(1.15f, 1.45f - creep); (crouch, sway) = (.75f, 0); lean = beat == 0 ? .30f : .45f; quick = beat == 0 ? .3f : quick;
        }
        if (Maimed(true) && Mood is Mood.Stalk) right = new(.55f, .45f, .2f);
        if (Maimed(false) && Mood is Mood.Stalk) left = new(-.55f, .45f, .2f);
        if (ease == 1) { _crouch.Set(crouch); _lean.Set(lean); _chin.Set(chin); _twist.Set(twist); _sway.Set(sway); (_right, _left, _rightSpeed, _leftSpeed) = (right, left, default, default); }
        else
        {
            float w = torso > 0 ? torso : Math.Clamp(quick * 1.35f, .1f, .5f);
            _crouch.To(crouch, w); _lean.To(lean, w); _chin.To(chin, w); _twist.To(twist, w); _sway.To(sway, w);
            float low = Lift > 1 ? -2 : .04f; Swing(ref _right, ref _rightSpeed, right, quick, low); Swing(ref _left, ref _leftSpeed, left, quick, low); Stay(0, ref _right, ref _rightSpeed); Stay(1, ref _left, ref _leftSpeed);
        }

        float limp = Lame && _speed > .5f ? MathF.Abs(_age % 40 / 20f - 1) * .14f : 0;
        var side = Right(Ahead); var waist = Unit(side - Scale(Ahead, _twist.At * .4f)); var across = Unit(side - Scale(Ahead, _twist.At) - new Vector3(0, .5f * _sway.At, 0));
        // A foot that lifts lowers the hip above it a little.
        float dip = .035f * (Lifted(0) + Lifted(1));
        var hips = World(new(_sway.At, 1.08f - .42f * _crouch.At - limp - dip, -.12f), Lift);
        var up = Unit(Scale(Ahead, _lean.At) + Scale(side, _sway.At * .8f) + new Vector3(0, 1.05f - MathF.Abs(_lean.At) * .45f, 0));
        var chest = hips + Scale(up, .78f + breath);
        var skull = chest + Scale(Unit(Scale(Ahead, .75f) + Scale(across - side, .12f) + new Vector3(0, .55f + _chin.At * .6f, 0)), .5f);
        if (nose > 0)
        {
            // Its eyes come down to the height of yours and into the gap.
            var stop = _game.Hunter.Feet + Scale(_game.Through, Far(Feet, Valley.Litter) - 1.35f + .02f * breath) + new Vector3(0, 1.00f + breath * .3f + (Deep >= ProjectGame.Screams ? .06f : 0), 0); var go = Scale(stop - skull, nose); float most = .62f; if (Length(go) > most) go = Scale(Unit(go), most);
            hips += Scale(go, .8f); chest += go; skull += go;
        }
        Body[(int)Part.Belly] = new(hips, Mix(hips, chest, .5f), .36f);
        Body[(int)Part.Chest] = new(chest, chest - Scale(up, .2f), .46f);
        Body[(int)Part.Head] = new(skull, skull + Scale(Unit(Scale(Ahead, .8f) + new Vector3(0, _chin.At * .5f - .15f, 0)), .16f), .25f);
        Arm(Part.ArmR, chest + Scale(across, .5f) + new Vector3(0, .1f, 0), World(_right, Lift), side);
        Arm(Part.ArmL, chest - Scale(across, .5f) + new Vector3(0, .1f, 0), World(_left, Lift), Scale(side, -1));
        // Its heels leave the ground when it stretches.
        float rise = Math.Clamp(-.9f * _crouch.At, 0, .13f);
        for (int i = 0; i < 2; i++)
        {
            Tread(i);
            var hip = hips + Scale(waist, i == 0 ? -.24f : .24f);
            var foot = Lift > .05f ? World(new(i == 0 ? -.3f : .3f, -.1f + .25f * _crouch.At, -.35f), Lift) : _foot[i] + new Vector3(0, .2f * Lifted(i) + rise, 0);
            if (Hugs) foot = World(Bark(i == 0 ? -.55f : .55f, i == 0 ? -.05f : .22f), Lift);
            Leg(i == 0 ? Part.ThighL : Part.ThighR, hip, foot + new Vector3(0, .1f, 0));
        }
    }

    /// <summary>Whether it goes on its fists in this tick, which of them bears weight, and where that one stands on the ground.</summary>
    private bool _treads; private float _goes; private readonly bool[] _bears = new bool[2]; private readonly Vector3?[] _fist = new Vector3?[2];
    /// <summary>In turns one fist stands while the body goes over it, and the other comes forward. How far it reaches follows from how fast it goes.</summary>
    private void Knuckles(int t, int ticks, float middle, float wide, float high, ref Vector3 right, ref Vector3 left)
    {
        _treads = true; float goes = _goes / 60 * ticks / 4, half = MathF.Min(.62f, goes), stands = goes > .62f ? .62f / goes : 1;
        for (int i = 0; i < 2; i++)
        {
            float u = (t + i * ticks / 2) % ticks / (float)ticks * 2; _bears[i] = u < stands; float k = (u - stands) / (2 - stands), over = k * k * (3 - 2 * k); var at = new Vector3(i == 0 ? wide : -wide, .07f, middle + (u < stands ? half * (1 - 2 * u / stands) : half * (2 * over - 1)));
            if (u >= stands) at.Y += high * 4 * k * (1 - k) * MathF.Min(1, _goes / .8f); if (i == 0) right = at; else left = at;
        }
    }
    /// <summary>A fist that has come down stays where it is on the ground until it is lifted, also when the body turns or changes its speed.</summary>
    private void Stay(int i, ref Vector3 at, ref Vector3 speed)
    {
        if (!_treads || !_bears[i]) { _fist[i] = null; return; }
        if (_fist[i] == null) { if (at.Y > .15f) return; _fist[i] = World(at, 0); }
        var way = _fist[i]!.Value - Feet; var there = new Vector3(Dot(way, Right(Ahead)), 0, Dot(way, Ahead)); there.Y = .07f + Ground.Height(_fist[i]!.Value.X, _fist[i]!.Value.Z) - Feet.Y;
        // Left too far behind, or it was thrown: the fist lets go.
        if (Length(there - new Vector3(0, 0, .7f)) > 1.35f) { _fist[i] = null; return; }
        at = there; speed = default;
    }

    private float Lifted(int foot) => _step[foot] > 0 ? 1 - MathF.Abs(_step[foot] / 6f - 1) : 0;

    /// <summary>A hand on a spring. In a strike it is led by the blow, and what speed is left carries it past the end.</summary>
    private static void Swing(ref Vector3 at, ref Vector3 speed, Vector3 goal, float quick, float low)
    {
        if (quick >= 1) { speed = Scale(goal - at, .55f); at = goal; return; }
        float w = Math.Clamp(quick * 1.5f, .1f, .6f); speed += Scale(goal - at, w * w) - Scale(speed, 1.5f * w); at += speed;
        // Nothing goes through the ground.
        if (at.Y < low) { at.Y = low; speed.Y = MathF.Max(0, -speed.Y * .35f); }
    }

    private void Arm(Part upper, Vector3 shoulder, Vector3 hand, Vector3 outward)
    {
        const float a = .74f, b = .8f;
        var way = hand - shoulder;
        float l = Length(way);
        if (l > a + b - .02f) { hand = shoulder + Scale(way, (a + b - .02f) / l); l = a + b - .02f; }
        var elbow = Knee(shoulder, hand, a, b, l, Unit(outward + new Vector3(0, -.35f, 0) - Scale(Ahead, .5f)));
        Body[(int)upper] = new(shoulder, elbow, .17f);
        Body[(int)upper + 1] = new(elbow, hand, .19f);
    }

    private void Leg(Part upper, Vector3 hip, Vector3 foot)
    {
        const float a = .56f, b = .56f;
        var way = foot - hip;
        float l = Length(way);
        if (l > a + b - .01f) { foot = hip + Scale(way, (a + b - .01f) / l); l = a + b - .01f; }
        var knee = Knee(hip, foot, a, b, l, Unit(Ahead + Scale(Right(Ahead), upper == Part.ThighL ? -.62f : .62f) + new Vector3(0, .2f, 0)));
        Body[(int)upper] = new(hip, knee, .21f);
        Body[(int)upper + 1] = new(knee, foot, .15f);
    }

    private static Vector3 Knee(Vector3 from, Vector3 to, float a, float b, float l, Vector3 bend)
    {
        if (l < .01f) return from + Scale(bend, a);
        var way = Scale(to - from, 1 / l);
        float along = Math.Clamp((a * a - b * b + l * l) / (2 * l), -a, a);
        var side = bend - Scale(way, Dot(bend, way));
        return from + Scale(way, along) + Scale(Unit(side), MathF.Sqrt(MathF.Max(0, a * a - along * along)));
    }

    private void Tread(int i)
    {
        var want = Hip(i) + Scale(Feet - _was, 9);
        if (i == 1) _was = Feet;
        if (_step[i] > 0)
        {
            _step[i]--;
            _foot[i] = Ground.On(Mix(want, _footFrom[i], _step[i] / 12f));
            if (_step[i] == 0 && _speed > .4f && Mood != Mood.Flee) _game.Cue("tread", _foot[i], .5f);
        }
        else if (Far(_foot[i], want) > (_speed > 3 ? .5f : .34f) && _step[1 - i] < 5) (_footFrom[i], _step[i]) = (_foot[i], 12);
        if (Far(_foot[i], want) > 1.6f) (_foot[i], _step[i]) = (want, 0);
    }

    private Vector3 _was;

    /// <summary>Ticks until the blow is there.</summary>
    public override int Soon => Mood == Mood.Attack && Blow is { } b && !_landed && b.Name != "throw" && Wind(b) + (b.Name == "leap" ? b.Strike : b.Strike / 2) - Ticks is >= 0 and var left ? left : -1;
    public override bool CanTurn => Blow?.Parry ?? true;
    /// <summary>Where it comes down when it leaps.</summary>
    public override Blade.Lands? Marks => Mood == Mood.Attack && Blow is { Name: "leap" } b && !_landed && Ticks - Wind(b) is >= 0 and var t && t <= b.Strike ? Blade.Lands.Ring(_leapTo, 2, b.Strike - t, b.Strike, Blade.Tone.Wind) : null;
    /// <summary>Whether a fist reaches the hunter in this tick.</summary>
    public override void Touch()
    {
        if (Mood != Mood.Attack || Blow is not { } b || _landed || b.Name is "leap" or "throw") return;
        int t = Ticks - Wind(b);
        if (t < 1 || t > b.Strike + 1) return;
        Vector3 low = Hunter.Feet + new Vector3(0, .25f, 0), high = Hunter.Feet + new Vector3(0, 1.62f, 0);
        foreach (bool right in new[] { true, false })
        {
            if (right ? !b.Right : !b.Left) continue;
            int bone = (int)(right ? Part.ForeR : Part.ForeL);
            bool touches = Closest(Before[bone].B, Body[bone].B, low, high).Distance < .3f + .32f || Closest(Mix(Body[bone].A, Body[bone].B, .4f), Body[bone].B, low, high).Distance < .2f + .3f;
            if (!touches) continue;
            if (b.Name == "grab")
            {
                if (Hunter.Dodging) return;
                _landed = true;
                Hunter.Seized(); Go(Mood.Hold); _game.Cue("seized", Head);
                return;
            }
            var answer = Hunter.Struck(b.Damage * (b.Right && Maimed(true) && !b.Left || b.Left && Maimed(false) && !b.Right ? .7f : 1), Head, b.Parry, b.Name);
            if (answer == Answer.Miss) return;
            _landed = answer == Answer.Hit;
            if (answer == Answer.Parried) Parried();
            else if (!_landed) { _landed = false; Ticks = Wind(b) + b.Strike + 1; }
            return;
        }
    }
}
