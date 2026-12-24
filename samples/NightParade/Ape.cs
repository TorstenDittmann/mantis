using System.Numerics;
using Mantis.Core;
using static MantisProject.Exact;

namespace MantisProject;

internal enum Part { Head, Chest, Belly, ArmL, ForeL, ArmR, ForeR, ThighL, ShinL, ThighR, ShinR }
internal readonly record struct Bone(Vector3 A, Vector3 B, float Radius);
internal enum Mood { Gone, Prowl, Stalk, Approach, Attack, Hold, Reel, Fall, Laugh, Evade, Harried, Stuck, Flee, Rest, Climb, Perch, Kneel, Dead }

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
    public static readonly Blow Throw = new("throw", 46, 10, 26, 20, 18, new(.8f, 2.5f, -.6f), new(.7f, 2.9f, .8f), new(-.3f, 1.2f, 1.1f)) { Lunge = 0 };
}

/// <summary>A stone in the air. One that is parried flies back.</summary>
internal sealed class Stone
{
    public Vector3 At, Before, Speed;
    public bool Returned, Spent;
    public int Age;
}

/// <summary>The beast. Its nature changes what it does, never how it looks, so only its signs tell what it is.</summary>
internal sealed class Ape
{
    /// <summary>What it can take: until it runs from the litter, until it leaves the den's fire, and all of it.</summary>
    public const float Full = 400, Runs = 262, Turns = 108, Radius = .62f, Gravity = 9.8f / 3600;
    private const int Bones = 11;

    public readonly Bone[] Body = new Bone[Bones], Before = new Bone[Bones];
    /// <summary>What each part has suffered.</summary>
    public readonly float[] Hurt = new float[Bones];
    public Vector3 Feet, Ahead = new(0, 0, 1), Goal;
    public Mood Mood = Mood.Gone;
    public int Ticks;
    public float Health = Full, Floor, Lift, Balance;
    public Blow? Blow;
    public bool Rage, Turned;
    public int Fury, Marked;
    public readonly List<Stone> Stones = [];

    private readonly ProjectGame _game;
    private readonly Nature _nature;
    private readonly SeededRandom _random;
    private Vector3 _right, _left, _leapFrom, _leapTo, _perch;
    private float _crouch, _lean, _chin, _side = 1, _speed;
    private int _wait, _combo, _evades, _until, _thrown, _steady, _wedged;
    private float _spent;
    private bool _landed, _back;
    private Blow? _last;
    private readonly Vector3[] _foot = new Vector3[2], _footFrom = new Vector3[2];
    private readonly int[] _step = new int[2];

    public Ape(ProjectGame game, Nature nature, int seed)
    {
        (_game, _nature, _random) = (game, nature, new(seed, 71));
        (_right, _left) = (new(.7f, .6f, .5f), new(-.7f, .6f, .5f));
    }

    private Hunter Hunter => _game.Hunter;
    public bool Here => Mood is not (Mood.Gone or Mood.Dead);
    /// <summary>It cannot answer for a moment, so every blow bites deeper.</summary>
    public bool Open => Mood is Mood.Reel or Mood.Fall or Mood.Laugh or Mood.Harried or Mood.Stuck || Mood == Mood.Attack && Blow is { } b && Ticks > Wind(b) + b.Strike;
    public bool Lame => Hurt[(int)Part.ThighL] + Hurt[(int)Part.ShinL] + Hurt[(int)Part.ThighR] + Hurt[(int)Part.ShinR] >= 14;
    public bool Maimed(bool right) => (right ? Hurt[(int)Part.ArmR] + Hurt[(int)Part.ForeR] : Hurt[(int)Part.ArmL] + Hurt[(int)Part.ForeL]) >= 14;
    public Vector3 Head => Body[(int)Part.Head].B;
    public Vector3 Heart => Body[(int)Part.Chest].A;
    /// <summary>The share of the windup that has passed, or 0. A person sees it in the arms.</summary>
    public float Threat => Mood == Mood.Attack && Blow is { } b && Ticks <= Wind(b) + b.Strike ? Math.Clamp(Ticks / (float)Wind(b), .01f, 1) : 0;

    public int Wind(Blow b)
    {
        float t = b.Windup + (_combo > 0 ? -12 : 0);
        if (Rage) t *= .84f;
        if (Fury > 0) t *= .8f;
        if (b.Right && Maimed(true) || b.Left && Maimed(false)) t += 9;
        return (int)MathF.Max(15, t);
    }

    public void Place(Vector3 at, Vector3 facing, Mood mood)
    {
        Feet = Land.On(at); Ahead = Unit(Flat(facing)); Lift = 0; Stones.Clear();
        for (int i = 0; i < 2; i++) (_foot[i], _step[i]) = (Hip(i), 0);
        Go(mood); Pose(1);
        Array.Copy(Body, Before, Bones);
    }

    public void Go(Mood mood, int until = 0)
    {
        (Mood, Ticks, _until) = (mood, 0, until);
        if (mood != Mood.Attack) Blow = null;
        _spent = 0;
        if (mood == Mood.Stalk) { _wait = _random.Next(24, 64) / (Rage || Fury > 0 ? 2 : 1); _back = false; }
    }

    /// <summary>Rest after a fall of the hunter: the same wounds, a fresh start.</summary>
    public void Calm() { (Balance, _combo, Fury, Marked, _thrown) = (0, 0, 0, 0, 0); Stones.Clear(); }

    // ---------------------------------------------------------------- the mind

    public void Tick()
    {
        Array.Copy(Body, Before, Bones);
        Ticks++;
        if (Fury > 0) Fury--;
        if (Marked > 0) Marked--;
        if (_evades > 0) _evades--;
        if (_steady > 0) _steady--;
        Balance = MathF.Max(0, Balance - .16f);
        var old = Feet;
        var to = Flat(Hunter.Feet - Feet);
        float far = Length(to);
        var toward = far > .01f ? Scale(to, 1 / far) : Ahead;
        switch (Mood)
        {
            case Mood.Stalk: Stalk(toward, far); break;
            case Mood.Approach:
                Face(toward, .06f);
                Move(Ahead, (Lame ? 2.7f : 4.3f) * (Rage ? 1.15f : 1));
                // A boulder between you stops its feet, not the beast. It goes over.
                _wedged = Far(old, Feet) < .02f ? _wedged + 1 : Math.Max(0, _wedged - 1);
                if (_wedged > 24) { _wedged = 0; Begin(Blow.Leap); }
                else if (far < (Blow?.Reach ?? 2.7f) - .3f) Begin(Blow ?? Blow.HookRight); else if (Ticks > 200) Go(Mood.Stalk);
                break;
            case Mood.Attack: Strike(toward, far); break;
            case Mood.Hold: Squeeze(); break;
            case Mood.Reel: Move(Ahead, Ticks < 16 ? -1.7f : 0); if (Ticks > _until) Go(Mood.Stalk); break;
            case Mood.Fall or Mood.Stuck: if (Ticks > _until) { Balance = 0; Go(Mood.Stalk); } break;
            case Mood.Laugh: if (Ticks > _until) Go(Mood.Stalk); break;
            case Mood.Harried: Face(Unit(Flat(_game.Dog.Feet - Feet) is var d && Length(d) > .1f ? d : Ahead), .05f); if (Ticks > _until) { _game.Dog.Shaken(); Go(Mood.Stalk); } break;
            case Mood.Evade:
                Move(_back ? Scale(toward, -1) : Scale(Right(Ahead), _side), Ticks < 15 ? 10.5f : 0);
                Face(toward, .12f);
                if (Ticks > 20 && _back) Go(Mood.Stalk);
                else if (Ticks > 20) { if (far < 3.4f) { _combo = 1; Begin(_side > 0 ? Blow.HookLeft : Blow.HookRight); } else Go(Mood.Stalk); }
                break;
            case Mood.Flee: Flee(); break;
            case Mood.Climb: Climb(); break;
            case Mood.Perch: Perch(toward, far); break;
        }
        // Knocked out of the air, it falls.
        if (Lift > 0 && Mood is not (Mood.Climb or Mood.Perch) && !(Mood == Mood.Attack && Blow == Blow.Leap)) Lift = MathF.Max(0, Lift - .16f);
        foreach (var s in Stones) Fly(s);
        Stones.RemoveAll(s => s.Spent);
        _speed = Far(Feet, old) * 60;
        // Two bodies never share a place.
        if (Mood is not (Mood.Gone or Mood.Prowl or Mood.Hold or Mood.Climb or Mood.Perch or Mood.Dead) && Lift < .5f && Far(Hunter.Feet, Feet) is var near && near < .95f)
            Hunter.Shove(Scale(near > .01f ? Scale(Flat(Hunter.Feet - Feet), 1 / near) : Ahead, .95f - near));
        Pose(.2f);
    }

    private void Face(Vector3 toward, float most) => Ahead = Turn(Ahead, toward, most);
    private void Move(Vector3 way, float speed) => Feet = Land.Walk(Feet, Scale(way, speed / 60), Radius);

    private void Stalk(Vector3 toward, float far)
    {
        Face(toward, .055f);
        float want = 4.4f + (_side > 0 ? .3f : 0);
        var way = Scale(Right(toward), _side * (Lame ? 1.1f : 1.9f)) + Scale(toward, Math.Clamp((far - want) * 1.6f, -2.4f, 3.4f));
        Move(Unit(way), Length(way));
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
        if (Ticks >= _wait) Choose(far);
        else if (far < 1.8f && Ticks > 14) Begin(_random.Chance(.5f) ? Blow.BackRight : Blow.BackLeft);
    }

    private void Choose(float far)
    {
        _combo = 0;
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
        _last = blow;
        if (far > blow.Reach - .2f) { Go(Mood.Approach); Blow = blow; }
        else Begin(blow);
    }

    public int Blows;

    public void Begin(Blow blow)
    {
        Blows++;
        _game.Teach(blow.Name);
        Go(Mood.Attack);
        (Blow, _landed) = (blow, false);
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
        if (!_landed && b.Parry && !back && _combo < 2 && t == b.Strike + 7 && far < 3.3f && _random.Chance(Rage ? .7f : .45f))
        {
            _combo++;
            Begin(b.Right ? _combo == 2 && _random.Chance(.5f) ? Blow.Slam : Blow.HookLeft : Blow.HookRight);
            return;
        }
        if (t > b.Strike + b.Recover)
        {
            if (_landed && _nature.Laughs) Laugh();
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
            float l = Far(Hunter.Feet, Feet), go = Math.Clamp(l - .5f, 1, 9.5f);
            _leapTo = Land.Walk(Feet + Scale(Unit(Flat(aim)), go), default, Radius);
            _game.Cue("leap", Feet);
        }
        if (t <= b.Strike)
        {
            float s = t / (float)b.Strike;
            Feet = Land.On(Mix(_leapFrom, _leapTo, s));
            Lift = 4 * 2.3f * s * (1 - s) + (1 - s) * MathF.Max(0, _leapFrom.Y - Feet.Y);
            if (t < b.Strike) return;
            Lift = 0;
            _game.Cue("slam", Feet, 1.2f); _game.Quake(Feet, 1.2f);
            if (Far(Hunter.Feet, Feet) < 2) Land1(Hunter.Struck(b.Damage, Feet, false, "leap"));
            return;
        }
        if (t > b.Strike + b.Recover) { if (_landed && _nature.Laughs) Laugh(); else Go(Mood.Stalk); }
    }

    private void Land1(Answer answer) { if (answer == Answer.Hit) _landed = true; }

    private void Hurl(float force)
    {
        var from = Hand(true);
        var aim = Hunter.Feet + new Vector3(0, 1.25f, 0) - from;
        float ticks = MathF.Max(18, Length(aim) / (17 * force) * 60);
        // Where it falls to is where the hunter stood when it let go.
        Stones.Add(new() { At = from, Before = from, Speed = new(aim.X / ticks, aim.Y / ticks + Gravity * ticks / 2, aim.Z / ticks) });
        _game.Cue("swing", from, 1.3f);
    }

    private void Fly(Stone s)
    {
        (s.Before, s.At) = (s.At, s.At + s.Speed);
        s.Speed.Y -= Gravity;
        if (++s.Age > 240 || s.At.Y < Land.Height(s.At.X, s.At.Z)) { s.Spent = true; _game.Cue("stone", s.At); return; }
        if (s.Returned)
        {
            if (Mood is Mood.Gone or Mood.Dead or Mood.Kneel || Length(s.At - Heart) > 1.3f) return;
            s.Spent = true;
            Wound(Part.Chest, 9, s.At, "stone");
            if (Mood == Mood.Perch) Tumble(170);
            else if (Mood is not (Mood.Kneel or Mood.Flee or Mood.Climb)) Down(110);
        }
        else if (Closest(s.Before, s.At, Hunter.Feet + new Vector3(0, .3f, 0), Hunter.Feet + new Vector3(0, 1.6f, 0)).Distance < .55f)
        {
            var answer = Hunter.Struck(20, s.Before, true, "stone");
            if (answer == Answer.Miss) return;
            if (answer != Answer.Parried) { s.Spent = true; _game.Cue("stone", s.At); return; }
            // It lands where it came from.
            var aim = Heart + new Vector3(0, .1f, 0) - s.At;
            float ticks = MathF.Max(12, Length(aim) / 24 * 60);
            s.Speed = new(aim.X / ticks, aim.Y / ticks + Gravity * ticks / 2, aim.Z / ticks);
            (s.Returned, s.Age) = (true, 0);
        }
    }

    private void Squeeze()
    {
        Hunter.Feet = Land.On(Feet + Scale(Ahead, 1.35f));
        if (Ticks % 42 == 30) { Hunter.Bitten(11, Head); _game.Cue("bite", Head); }
        if (Ticks > 170) Release(false);
    }

    /// <summary>It lets go of the hunter, because it was hurt or because it is done.</summary>
    public void Release(bool hurt)
    {
        Hunter.Freed(Ahead);
        if (hurt) { Go(Mood.Reel, 75); _game.Cue("pain", Head); }
        else if (_nature.Laughs) Laugh();
        else Go(Mood.Stalk);
    }

    private void Flee()
    {
        // Along its own trail, and gone between the trunks.
        float along = Land.Near(Feet).Along;
        var next = Land.At(along + 5);
        if (Goal != default) next = Goal;
        Face(Unit(Flat(next - Feet)), .16f);
        Move(Ahead, Lame ? 6 : 8.6f);
        if (Ticks % 26 == 0) _game.Cue("tread", Feet, 1.2f);
        if (Ticks > 60 && (Far(Feet, Hunter.Feet) > 34 || Ticks > 600)) Go(Mood.Gone);
    }

    // ---------------------------------------------------------------- the turn in the last fight

    /// <summary>Up on the rocks, out of reach of the blade. Its stones are the way to get it down.</summary>
    public void ToTheRocks()
    {
        Turned = Rage = true;
        _thrown = 0;
        _leapFrom = Feet;
        var best = Land.Pillars.Where(p => p.Kind == Land.Boulder && p.Height is > 2.3f and < 4.6f && Far(p.Foot, Land.Den) < Land.DenRadius + 4)
            .MinBy(p => MathF.Abs(Far(p.Foot, Hunter.Feet) - 13));
        _perch = best.Foot with { Y = best.Foot.Y + best.Height };
        _game.Cue("roar", Head, 1.3f);
        Go(Mood.Climb);
    }

    private void Climb()
    {
        if (Ticks < 34) { Face(Unit(Flat(_perch - Feet)), .1f); return; }
        float s = MathF.Min(1, (Ticks - 34) / 38f);
        var at = Mix(_leapFrom, _perch, s);
        Feet = at with { Y = Land.Height(at.X, at.Z) };
        Lift = MathF.Max(0, at.Y + 4 * 2.2f * s * (1 - s) - Feet.Y);
        if (s >= 1) { _game.Cue("slam", at, .7f); Go(Mood.Perch); }
    }

    private void Perch(Vector3 toward, float far)
    {
        Face(toward, .08f);
        const int beat = 92;
        if (Ticks % beat == 12) { _game.Cue("grunt", Head); }
        if (Ticks % beat == 62) { Hurl(1.05f); _thrown++; }
        if (_thrown >= 4 && Ticks % beat == 4) { Lift = MathF.Max(0, Lift); Go(Mood.Attack); (Blow, _landed) = (Blow.Leap, false); _thrown = 0; _game.Cue("roar", Head); }
    }

    private void Tumble(int ticks)
    {
        var way = Unit(Flat(Land.Den - Feet));
        Feet = Land.Walk(Feet + Scale(way, 5.5f), default, Radius);
        Lift = 0;
        _game.Cue("slam", Feet, 1.2f); _game.Quake(Feet, 1);
        Down(ticks);
    }

    // ---------------------------------------------------------------- wounds

    /// <summary>It lies on the ground and everything is open.</summary>
    public void Down(int ticks) { if (Mood == Mood.Hold) Hunter.Freed(Ahead); Balance = 0; _combo = 0; Go(Mood.Fall, ticks); _game.Cue("fall", Feet); }

    public void Parried() { _combo = 0; Go(Mood.Reel, 64); }

    /// <summary>The dog has it by the leg.</summary>
    public bool Bite()
    {
        if (Mood is Mood.Gone or Mood.Kneel or Mood.Dead or Mood.Perch or Mood.Climb or Mood.Flee or Mood.Fall or Mood.Stuck) return false;
        if (Mood == Mood.Hold) Hunter.Freed(Ahead);
        Go(Mood.Harried, _nature.FearsDog ? 250 : 130);
        _game.Cue("pain", Head, .8f);
        return true;
    }

    /// <summary>A paper with a name on it. The right one holds it, a wrong one only angers it.</summary>
    public void Named(bool right)
    {
        if (right) { if (Mood == Mood.Hold) Hunter.Freed(Ahead); if (Mood is Mood.Perch or Mood.Climb) Tumble(10); Marked = 230; Go(Mood.Stuck, 230); _game.Cue("bound", Heart); }
        else { Fury = 1800; if (Mood is Mood.Stalk or Mood.Approach) _wait = 0; _game.Cue("roar", Head, 1.2f); }
    }

    public float Wound(Part part, float force, Vector3 at, string how)
    {
        if (Mood is Mood.Gone or Mood.Dead) return 0;
        float d = force * part switch { Part.Head => 1.5f, Part.Chest => 1, Part.Belly => 1.1f, _ => .9f };
        if (how == "blade" && _nature.FearsDog && Mood != Mood.Harried && Mood != Mood.Stuck) d *= .62f;
        if (Mood == Mood.Laugh && part == Part.Head) d *= 1.7f;
        if (Mood == Mood.Harried) d *= _nature.FearsDog ? 1.45f : 1.2f;
        else if (Mood == Mood.Stuck) d *= 1.6f;
        else if (Open) d *= 1.3f;
        bool lame = Lame, right = Maimed(true), left = Maimed(false);
        Hurt[(int)part] += d;
        Health = MathF.Max(Floor, Health - d);
        _game.Cue("flesh", at, MathF.Min(1.3f, .6f + d / 20));
        if (!lame && Lame) _game.Tell("Its leg gives. It will not leap any more.");
        else if (!right && Maimed(true) || !left && Maimed(false)) _game.Tell("That arm hangs. Its blows come slower from there.");
        if (Mood == Mood.Rest) { Down(90); return d; }
        bool strong = force >= 9;
        if (Mood is Mood.Reel or Mood.Fall or Mood.Stuck or Mood.Laugh or Mood.Harried)
        {
            // An opening is worth a few good cuts. Then it tears loose, and it takes a while before it falls again.
            _spent += d;
            if (_spent >= Mood switch { Mood.Reel => 17, Mood.Fall => 27, Mood.Stuck => 34, Mood.Laugh => 30, _ => _nature.FearsDog ? 32 : 16 }) Loose();
            return d;
        }
        if (_steady == 0) Balance += d * (part == Part.Head ? 2.4f : 1.7f);
        if (Mood == Mood.Attack && Blow == Blow.Grab && Ticks < Wind(Blow) + 2) { _game.Tell("Caught in mid-reach."); _game.Cue("pain", Head); Go(Mood.Reel, 60); }
        else if (Balance >= 58 && Mood is not (Mood.Fall or Mood.Stuck or Mood.Hold or Mood.Perch or Mood.Climb or Mood.Prowl)) { _game.Cue("pain", Head); Down(120); }
        else if (Mood is Mood.Stalk or Mood.Approach) { _game.Cue("pain", Head, .7f); if (strong) Go(Mood.Reel, 26); else if (Ticks < _wait - 10) _wait = Ticks + 10; }
        else if (strong) _game.Cue("pain", Head, .8f);
        return d;
    }

    private void Loose()
    {
        if (Mood == Mood.Harried) _game.Dog.Shaken();
        _steady = 420; Balance = 0; Marked = 0;
        _game.Cue("grunt", Head, 1.2f);
        Go(Mood.Evade); _back = true;
    }

    /// <summary>What a point touches first between two moments of a blade, or null.</summary>
    public (Part Part, Vector3 At)? Cut(Vector3 hilt0, Vector3 tip0, Vector3 hilt1, Vector3 tip1)
    {
        for (int k = 1; k <= 5; k++)
        {
            Vector3 a = Mix(hilt0, hilt1, k / 5f), b = Mix(tip0, tip1, k / 5f);
            float best = .04f; int which = -1; float along = 0;
            for (int i = 0; i < Bones; i++)
            {
                var (s, _, d) = Closest(a, b, Body[i].A, Body[i].B);
                if (d - Body[i].Radius < best) (best, which, along) = (d - Body[i].Radius, i, s);
            }
            if (which >= 0) return ((Part)which, Mix(a, b, along));
        }
        return null;
    }

    // ---------------------------------------------------------------- the body

    public Vector3 Hand(bool right) => Body[(int)(right ? Part.ForeR : Part.ForeL)].B;
    private Vector3 World(Vector3 local, float lift) => Feet + Scale(Right(Ahead), local.X) + Scale(Ahead, local.Z) + new Vector3(0, local.Y + lift, 0);
    private Vector3 Hip(int side) => Land.On(Feet + Scale(Right(Ahead), side == 0 ? -.27f : .27f));

    private void Pose(float ease)
    {
        float breath = Easing.Smooth(MathF.Abs(Ticks % 90 / 45f - 1)) * .05f;
        float crouch = .2f, lean = .55f, chin = .1f;
        Vector3 right = new(.72f, .62f + breath, .55f), left = new(-.72f, .62f + breath, .55f);
        float quick = .16f;
        switch (Mood)
        {
            case Mood.Prowl: (crouch, lean, chin) = (.95f, 1.05f, .3f); (right, left) = (new(.5f, .15f, .8f), new(-.5f, .15f, .8f)); break;
            case Mood.Rest: (crouch, lean, chin) = (1.35f, .75f, -.4f); (right, left) = (new(.3f, .5f, .6f), new(-.45f, .1f, .6f)); break;
            case Mood.Reel: (crouch, lean, chin) = (.15f, -.2f, .6f); (right, left) = (new(1.15f, 1.5f, -.2f), new(-1.1f, 1.7f, 0)); quick = .3f; break;
            case Mood.Fall: (crouch, lean, chin) = (1.35f, 1.5f, -.2f); (right, left) = (new(.7f, .1f, 1.1f), new(-.7f, .1f, 1)); quick = .25f; break;
            case Mood.Stuck: (crouch, lean, chin) = (.7f, .5f, .2f); (right, left) = (new(.9f, .9f, .4f), new(-.9f, .9f, .4f)); break;
            case Mood.Kneel or Mood.Dead: (crouch, lean, chin) = (1.4f, 1.1f, -.3f); (right, left) = (new(.5f, .05f, .9f), new(-.5f, .05f, .9f)); quick = .06f; break;
            case Mood.Laugh:
                float shake = (Ticks / 5 % 2) * .09f;
                (crouch, lean, chin) = (.25f + shake, -.1f, 1); (right, left) = (new(.35f, 1.05f + shake, .6f), new(-.4f, 1.0f + shake, .6f)); quick = .35f; break;
            case Mood.Harried: (crouch, lean, chin) = (.5f, 1, -.3f); (right, left) = (new(.8f, .5f + Ticks / 9 % 2 * .7f, .8f), new(-.6f, .7f, .7f)); quick = .25f; break;
            case Mood.Hold: (crouch, lean, chin) = (.1f, .45f, .1f); (right, left) = (new(.28f, 1.35f, 1.2f), new(-.28f, 1.35f, 1.2f)); quick = .4f; break;
            case Mood.Flee: (crouch, lean) = (.55f, 1.1f); goto case Mood.Approach;
            case Mood.Approach:
                // Knuckles to the ground in turns when it runs.
                if (Mood == Mood.Approach) (crouch, lean) = (.45f, .95f);
                float a = Easing.Smooth(MathF.Abs(Ticks % 26 / 13f - 1));
                (right, left) = (new(.5f, .1f + .5f * a, .5f + 1.0f * a), new(-.5f, .6f - .5f * a, 1.5f - 1.0f * a)); quick = .4f; break;
            case Mood.Climb: (crouch, lean) = Ticks < 34 ? (1, .9f) : (.6f, .5f); quick = .25f; break;
            case Mood.Perch:
                int beat = Ticks % 92;
                (crouch, lean, chin) = (.5f, .6f, 0);
                if (beat < 24) right = new(.7f, .1f, .6f); else if (beat < 62) right = new(.75f, 2.4f, -.5f); else if (beat < 74) { right = new(-.2f, 1.3f, 1.2f); quick = .5f; }
                break;
            case Mood.Attack when Blow is { } b:
                int wind = Wind(b), t = Ticks - wind;
                Vector3 hand;
                if (t < 0)
                {
                    // Drawn back early and held there: that is the moment to read it.
                    hand = b.Up; quick = Blow == Blow.Throw && Ticks < 18 ? .3f : _combo > 0 ? .24f : .13f;
                    (lean, chin) = b == Blow.Slam ? (.05f, .5f) : b == Blow.Leap ? (1.1f, .2f) : (.3f, .3f);
                    if (b == Blow.Leap) crouch = 1.15f;
                    if (b == Blow.Throw && Ticks < 18) hand = new(.7f, .1f, .7f);
                    float edge = Easing.InQuad((Ticks - wind + 9) / 9f);
                    hand += Scale(new Vector3(.08f, .1f, -.12f), edge);
                }
                else if (t <= b.Strike) { hand = Bend(b.Up, b.Over, b.End, Easing.InQuad(t / (float)b.Strike) * .5f + t / (float)b.Strike * .5f); quick = 1; (lean, chin) = (b.Lean + .35f, .1f); }
                else { hand = b.End; quick = .3f; (lean, crouch, chin) = b == Blow.Slam || b == Blow.Leap ? (1.35f, .75f, -.2f) : (.75f, .3f, 0); }
                if (b.Right) right = hand;
                if (b.Left) left = hand with { X = -hand.X };
                break;
        }
        if (Maimed(true) && Mood is Mood.Stalk) right = new(.55f, .45f, .2f);
        if (Maimed(false) && Mood is Mood.Stalk) left = new(-.55f, .45f, .2f);
        quick = MathF.Max(quick, ease == 1 ? 1 : 0);
        float slow = MathF.Min(1, quick * 1.1f);
        _crouch = Mix(_crouch, crouch, slow); _lean = Mix(_lean, lean, slow); _chin = Mix(_chin, chin, slow);
        _right = Mix(_right, right, quick); _left = Mix(_left, left, quick);

        float limp = Lame && _speed > .5f ? MathF.Abs(Ticks % 40 / 20f - 1) * .14f : 0;
        var hips = World(new(0, 1.08f - .42f * _crouch - limp, -.12f), Lift);
        var up = Unit(Scale(Ahead, _lean) + new Vector3(0, 1.05f - MathF.Abs(_lean) * .45f, 0));
        var chest = hips + Scale(up, .78f + breath);
        var side = Right(Ahead);
        var skull = chest + Scale(Unit(Scale(Ahead, .75f) + new Vector3(0, .55f + _chin * .6f, 0)), .5f);
        Body[(int)Part.Belly] = new(hips, Mix(hips, chest, .5f), .36f);
        Body[(int)Part.Chest] = new(chest, chest - Scale(up, .2f), .46f);
        Body[(int)Part.Head] = new(skull, skull + Scale(Unit(Scale(Ahead, .8f) + new Vector3(0, _chin * .5f - .15f, 0)), .16f), .25f);
        Arm(Part.ArmR, chest + Scale(side, .5f) + new Vector3(0, .1f, 0), World(_right, Lift), side);
        Arm(Part.ArmL, chest - Scale(side, .5f) + new Vector3(0, .1f, 0), World(_left, Lift), Scale(side, -1));
        for (int i = 0; i < 2; i++)
        {
            Tread(i);
            var hip = hips + Scale(side, i == 0 ? -.24f : .24f);
            var foot = Lift > .05f ? World(new(i == 0 ? -.3f : .3f, -.1f + .25f * _crouch, -.35f), Lift) : _foot[i] + new Vector3(0, _step[i] > 0 ? .2f * (1 - MathF.Abs(_step[i] / 6f - 1)) : 0, 0);
            Leg(i == 0 ? Part.ThighL : Part.ThighR, hip, foot + new Vector3(0, .1f, 0));
        }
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
        var knee = Knee(hip, foot, a, b, l, Unit(Ahead + new Vector3(0, .2f, 0)));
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
            _foot[i] = Land.On(Mix(want, _footFrom[i], _step[i] / 12f));
            if (_step[i] == 0 && _speed > .4f && Mood != Mood.Flee) _game.Cue("tread", _foot[i], .5f);
        }
        else if (Far(_foot[i], want) > (_speed > 3 ? .5f : .34f) && _step[1 - i] < 5) (_footFrom[i], _step[i]) = (_foot[i], 12);
        if (Far(_foot[i], want) > 1.6f) (_foot[i], _step[i]) = (want, 0);
    }

    private Vector3 _was;

    /// <summary>Whether a fist reaches the hunter in this tick. The game asks after every move.</summary>
    public void Land2()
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
