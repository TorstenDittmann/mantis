using System.Numerics;
using Mantis.Core;
using Mantis.Game;
using static Mantis.Game.PlayerButtons;
using static MantisProject.Exact;

namespace MantisProject.Blade;

internal enum Answer { Miss, Hit, Blocked, Parried }
internal enum Act { Ready, Draw, Cut, Recover, Reel, Held, Down, Stuck, Thrown }
internal enum Way { Left, Right, Down, Thrust }

/// <summary>You: two legs, one blade. The blade in the picture is the one that cuts.</summary>
internal sealed partial class Hunter(ProjectGame game)
{
    public const float Walk = 3.3f, Run = 5.9f, Tall = 1.62f, Edge = Strokes.Long;
    private const int Window = 11, Draws = 9, Swing = 7, Rest = 14;

    public Vector3 Feet, FeetBefore;
    public double Yaw, Pitch, YawBefore, PitchBefore;
    public float Eye = Tall, EyeBefore = Tall, Health = 100, Guard = 100, Shake;
    public Act Act;
    public Way Way;
    public int Ticks, Streak;
    public bool Heavy, Guarding, Crouched, Seated;
    /// <summary>How high the eyes are while one is seated. Lying in a bed they are lower. And whether the hands ask to get up.</summary>
    public float Low = 1.02f; public bool Wants { get; private set; }
    /// <summary>The sword that cuts, and where it was a tick ago. See <see cref="Carry"/>.</summary>
    public Carry Sword = Strokes.Low, SwordBefore = Strokes.Low;
    public Vector3 Hilt => Sword.Hilt;
    public Vector3 Point => Sword.Point;
    /// <summary>What only the picture shows: how the body moves under the sword.</summary>
    public readonly Gait Gait = new();
    /// <summary>Your lantern, see <see cref="MantisProject.HandLamp"/>.</summary>
    public readonly HandLamp Lamp = new(game);
    public readonly Bow Bow = new(game); public readonly Hook Hook = new(game);
    /// <summary>How much blood is on the steel.</summary>
    public float Blood;
    /// <summary>The last blows that landed, the newest at the end.</summary>
    public readonly List<Landed> Blows = [];
    /// <summary>How far the left hand has let go of the grip. Only the picture shows it.</summary>
    public float Loose, LooseBefore;
    /// <summary>What only the picture knows of the hands, now and a tick ago. See <see cref="Blade.Poise"/>.</summary>
    public Poise Poise = Poise.Rests, PoiseBefore = Poise.Rests;
    /// <summary>How far the left hand is at the lantern instead. Only the picture shows it.</summary>
    public float Lifts, LiftsBefore;
    /// <summary>How far both hands have left the sword for the rope or the scoop of the boat, and which of the two it is.</summary>
    public float Hauls, HaulsBefore; public bool Scoops;
    /// <summary>Something lies in both arms, so there is no hand for the sword, and how heavy it is from 0 to 1. Whoever gave it to you says both in every tick. It slows you, and your <see cref="Prints"/> get deeper.</summary>
    public bool Cradles; public float Load;
    /// <summary>The blood you last shook off the steel.</summary>
    public Landed? Shed;
    public float Noise;
    public int SinceHurt = 999, SinceParry = 999, SinceBlock = 999;
    /// <summary>From where the last blow came: to the right, and from the front. What a block caught counts a third, and leaves no red.</summary>
    public float BlowSide, BlowFront; public bool Caught;

    private int _load = 13, _drag, _guard = 999, _dodge, _broken, _still, _stabs, _wantStep;
    private Vector3 _push, _dash;
    // On wet ground a foot that comes out of a run slides on, and the cut with it.
    private const float Slides = .068f, Glides = .085f, Holds = .90f; private Vector3 _slide; private float _rush;
    /// <summary>The snow that has been trodden, and how deep you stand in fresh snow, from 0 to 1.</summary>
    public Trodden Snow { get; private set; } = new(); public float Sunk { get; private set; }
    /// <summary>How slippery it is under your feet, from 0 to 1.</summary>
    public float Slippery { get; private set; }
    /// <summary>How fast you slide at the moment, in metres of one tick.</summary>
    public float Sliding => Length(_slide);
    /// <summary>The rain that a cut threw off the blade.</summary>
    public Rinsed? Rinse;
    /// <summary>The last stroke that threw snow off the blade.</summary>
    public Rinsed? Dust; private float _white;
    private Carry _from, _speed;
    // How far the hands are through the stroke, and how far the blade is, which a body holds back.
    private float _through, _steel;
    private bool _cut, _next, _wide, _stuck;
    private float _stride;
    // How long it has been quiet, and how far you are in shaking the blood off, or -1.
    private int _calm, _flick = -1, _put = -1;
    // Where in the world the blade sticks in something that lives.
    private Vector3 _sticks;
    // What the steel lies in during a cut, where on it, and how much the sword is held there.
    private (Foe Foe, int Part, Vector3 At) _lies; private float _lie;

    /// <summary>The steel is in a body now, so the picture lets hair and flesh close over it.</summary>
    /// <summary>How far the stroke has come, from 0 to 1, and to 1.5 while its weight runs out. For the picture.</summary>
    internal float Along(float blend) => Act == Act.Cut ? _steelWas + (_steel - _steelWas) * blend : Act == Act.Recover && !_stuck ? 1 + .5f * (Ticks - 1 + blend) / Strokes.After : 0;
    private float _steelWas;
    public bool Inside => Act == Act.Cut && _cut && _drag > 0;
    /// <summary>How far from the right hand the steel goes into it.</summary>
    public float Goes { get; private set; }
    public bool JustSwung => Act is Act.Draw && Ticks == 1;
    public bool Dodging => _dodge > 5;

    // ---- Breath. It is the same white bar that a guard lives on: whoever hacks without a pause has nothing left to hold a blow with.
    private const float Light = 9, Hard = 20, Leaps = 15, Short = 12;
    private int _spent = 999, _late; private bool _slow;
    /// <summary>Out of breath: cuts come late and weak, and a step does not carry far.</summary>
    public bool Winded => Guard < Short;
    private void Spend(float much) { if (game.Rival == null) return; Guard = MathF.Max(0, Guard - much); _spent = 0; }

    // ---- Water. From the ankle to the knee it takes your legs: steps are slow, whoever swings with the whole body has no footing, and nobody gets his breath back. A thrust needs only the arms.
    /// <summary>What carries the feet instead of the ground, such as a boat: it takes a step in the world and says where the feet are then. Without it they are on the ground.</summary>
    public Func<Vector3, Vector3>? Deck;
    private Vector3 Go(Vector3 by) => Deck?.Invoke(by) ?? Ground.Walk(Feet, by, .34f);
    private const float Ankle = .08f, Knee = .26f; private float _depth;
    /// <summary>How much the water holds you, from 0 on dry ground to 1 at the knee.</summary>
    public float Wet { get; private set; }
    /// <summary>You stand in water as deep as this. Whoever has the water says it in every tick.</summary>
    public void Wade(float depth) => _depth = depth;
    /// <summary>The water takes the breath and does not give it back. That is said until you have once caught your breath on dry ground, three times at most and never over a lesson about a blow.</summary>
    private void Gasp()
    {
        if (game.Rival == null || Met("dry")) return;
        if (Wet > .6f && Winded && _gasps < 3 && game.LineTicks <= 0 && game.Tick - _gasped > 600) { _gasps++; _gasped = game.Tick; game.Tell("No breath comes back in the water. Get to dry ground.", 200); }
        if (_gasps > 0 && Wet < .3f && Guard > 70) game.Facts["knows.dry"] = "1";
    }
    private int _gasps; private long _gasped = -9999;
    private void Soak() { float to = Easing.Smooth(Math.Clamp((_depth - Ankle) / (Knee - Ankle), 0, 1)); Wet = MathF.Abs(to - Wet) < .001f ? to : Mix(Wet, to, .15f); _depth = 0; Gasp(); }

    // ---- Thrown. You fly, land on your back, lie there, and get up. A roll is quicker, if you still have the breath for it.
    /// <summary>Ticks in the air, on the ground, and until you stand.</summary>
    public const int Flies = 24, Lies = 34, Rises = 30;
    private Vector3 _fly; private float _high;
    public bool Flying => Act == Act.Thrown && Ticks <= Flies;
    /// <summary>On the ground, and everything is open.</summary>
    public bool Lying => Act == Act.Thrown && Ticks > Flies && Ticks <= Flies + Lies;
    /// <summary>How far the view has tipped over, from 0 to 1.</summary>
    public float Tipped(float ticks) => Act != Act.Thrown ? 0 : ticks < Flies ? Easing.OutQuad(ticks / Flies) : ticks < Flies + Lies ? 1 : 1 - Easing.InOutQuad(MathF.Min(1, (ticks - Flies - Lies) / Rises));
    /// <summary>Something throws you.</summary>
    /// <param name="way">Where to, in metres.</param>
    /// <param name="high">How high the top of it is.</param>
    public void Throw(Vector3 way, float high, float damage)
    {
        if (Act is Act.Down || Flying) return;
        Guarding = false; _dodge = 0; Heavy = false; _fly = Scale(Flat(way), 1f / Flies); _high = high; _push = _slide = default; Bow.Drop();
        if (damage > 0) Wound(damage, Unit(Flat(way))); if (Health <= 0) return;
        Go(Act.Thrown); game.Cue("step", Feet, 1.2f);
    }
    private void Tumbles(PlayerCommand input, Vector3 move)
    {
        if (Ticks <= Flies)
        {
            float s = Ticks / (float)Flies; Feet = Go(_fly); Eye = MathF.Max(.34f, Tall + (.36f - Tall) * s * s + _high * 4 * s * (1 - s));
            if (Ticks == Flies) { Shake = 2; Guard = MathF.Max(0, Guard - 20); _spent = 0; game.Cue("thud", Feet, 1); if (Wet > .3f) game.Cue("splash", Feet, 1.2f); }
            Settle(); return;
        }
        if ((input.Pressed & Jump) != 0) _wantStep = 12;
        if (Ticks > Flies + 7 && _wantStep > 0 && Ticks < Flies + Lies + 12)
        {
            var way = MathF.Abs(move.X) > .2f || move.Z < -.2f ? move : new Vector3(1, 0, 0); _dash = Unit(Scale(Right(Ahead), way.X) + Scale(Ahead, way.Z)); (_dodge, _wantStep) = (Winded ? 15 : 24, 0); Spend(Leaps); Go(Act.Ready); game.Cue("step", Feet, 1); Settle(); return;
        }
        if (Ticks <= Flies + Lies) Eye = Mix(Eye, .36f, .3f); else Eye = Mix(.36f, Tall, Easing.InOutQuad((Ticks - Flies - Lies) / (float)Rises));
        if (Ticks >= Flies + Lies + Rises) Go(Act.Ready);
        Settle();
    }

    // ---- What you have learned. A blow that you have turned away or let pass twice is known to you, and stays known.
    private long _learned = -99;
    public bool Knows(string blow) => game.Fact("knows." + blow) is "2";
    /// <summary>You have answered this blow at least once.</summary>
    public bool Met(string blow) => game.Fact("knows." + blow) != "";
    /// <summary>The name of the last blow that hurt you.</summary>
    public string LastBlow { get; private set; } = "";
    public void Learn(string blow)
    {
        Lessons.Of(game).Answered(blow); if (game.Tick - _learned < 40 || Knows(blow) || blow is "stone") return; _learned = game.Tick;
        game.Facts["knows." + blow] = game.Fact("knows." + blow) == "" ? "1" : "2"; if (Knows(blow) && !game.Ape.Calmed) game.Once("You have seen this one before.", 110);
    }

    public bool Broken => _broken > 0;
    public Vector3 Ahead { get { var (s, c) = SinCos(Yaw); return new(-s, 0, -c); } }
    public Vector3 Sight { get { var (s, c) = SinCos(Yaw); var (u, f) = SinCos(Pitch); return new(-s * f, u, -c * f); } }
    public Vector3 Eyes => Feet + new Vector3(0, Eye, 0);

    public void Place(Vector3 at, Vector3 look)
    {
        Feet = FeetBefore = Ground.On(at);
        Yaw = YawBefore = Math.Round(Math.Atan2(-look.X, -look.Z), 4); Pitch = PitchBefore = 0;
        (Act, Ticks, Health, Guard, _broken, _dodge, _push, _dash) = (Act.Ready, 0, 100, 100, 0, 0, default, default); (_slide, _rush, Slippery, Rinse) = (default, 0, 0, null); (Snow, Sunk, Dust, _white) = (new(), 0, null, 0);
        (Guarding, _next, Seated, Low) = (false, false, false, 1.02f);
        (Sword, _speed, Blood, _flick, _calm, Shed) = (Strokes.Low, default, 0, -1, 0, null); _put = -1; _depth = Wet = 0; Stand(); Lamp.Reset(); Bow.Reset(); Hook.Reset(); (_air, _grips, Wind) = (-1, -1, 0); (_ashore, _sinks) = (null, -1); Dry(); (_ties, _hangs_, _swing, Ropes, Freed_) = (-1, false, default, 0, 9999); (_airless, Used, Rose, _wasDown) = (0, 0, 9999, false);
    }

    /// <summary>Nothing moves in this tick.</summary>
    public void Stand() { (FeetBefore, EyeBefore, SwordBefore, LooseBefore, LiftsBefore, HaulsBefore, PoiseBefore) = (Feet, Eye, Sword, Loose, Lifts, Hauls, Poise); Gait.Stand(); }

    /// <summary>Turn to a point, for the few moments that take the view.</summary>
    internal void Face(Vector3 at)
    {
        var look = at - Feet;
        Yaw = Math.Round(Math.Atan2(-look.X, -look.Z), 4); Pitch = -.22;
        // The shorter way round, so the view does not spin.
        while (Yaw - YawBefore > Math.PI) YawBefore += 2 * Math.PI;
        while (Yaw - YawBefore < -Math.PI) YawBefore -= 2 * Math.PI;
    }

    private void Go(Act act) => (Act, Ticks) = (act, 0);
    private Vector3 Turned(Vector3 local) { var f = Sight; var r = Right(Ahead); var u = Cross(r, f); return Scale(r, local.X) + Scale(u, local.Y) + Scale(f, local.Z); }
    /// <summary>A place before the eyes, with X to the right and Z ahead, in the world.</summary>
    public Vector3 World(Vector3 local) => Eyes + Turned(local);
    public (Vector3 Hilt, Vector3 Tip) Blade(Vector3 hilt, Vector3 point) => (Eyes + Turned(hilt), Eyes + Turned(hilt + Scale(Unit(point), Edge)));

    public void Look(double x, double y)
    {
        (YawBefore, PitchBefore) = (Yaw, Pitch);
        if (Act == Act.Down) return;
        double slow = Act == Act.Cut ? .6 : Act == Act.Stuck ? .15 : 1;
        Yaw = Math.Round(Yaw - x * slow, 5);
        Pitch = Math.Clamp(Math.Round(Pitch + y * slow, 5), -1.45, 1.45);
    }

    public void Tick(PlayerCommand input)
    {
        Stand(); Move(input); Poise = Poise.After(this);
        if (Act != Act.Ready || Guarding) Loose = MathF.Max(0, Loose - .25f);
    }

    private void Move(PlayerCommand input)
    {
        Soak();
        Ticks++; SinceHurt++; SinceParry++; SinceBlock++; SinceHeld++;
        if (_dodge > 0) _dodge--;
        if (_broken > 0) _broken--; _spent++;
        if (_wantStep > 0) _wantStep--;
        Shake *= .9f;
        if (Slippery > 0) Blood = MathF.Max(0, Blood - .0006f * Skies.Air.Over(game, Feet).Rain);
        if (game.Rival == null) { Blood = MathF.Max(0, Blood - .0002f); _calm++; } else _calm = 0;
        if (Act == Act.Down) { Eye = Mix(Eye, .35f, .08f); Settle(); return; }
        if (Act == Act.Held) { Struggle(input); return; }
        if (Act == Act.Stuck) { Settle(); return; }
        if (Ties_(input)) { Settle(); return; }
        if (Overboard()) { Settle(); return; }
        if (Deck != null || Act == Act.Thrown) _air = _grips = -1; if (Flies_(Walks(input))) { Swinging(input, (input.Pressed & Fire) != 0, false, default); Settle(); return; }
        if (Dives_(input)) { Settle(); return; }
        if (Act == Act.Thrown) { var to = new Vector3((float)input.MoveX, 0, (float)input.MoveY); Tumbles(input, to); return; }

        if (Cradles) input = input with { Pressed = input.Pressed & ~(Fire | Aim), Held = input.Held & ~(Fire | Aim) };
        bool fire = (input.Pressed & Fire) != 0, held = (input.Held & Fire) != 0 || fire;
        var move = new Vector3((float)input.MoveX, 0, (float)input.MoveY);
        if (Length(move) > 1) move = Unit(move);

        // The guard. Raised in the last moment it turns the blow away.
        bool guard = (input.Held & Aim) != 0 && _broken == 0 && !Seated && Round == 0 && (Act is Act.Ready or Act.Recover);
        if (guard && !Guarding) { _guard = _still > 9 ? 0 : 99; Go(Act.Ready); }
        if (guard) { _guard++; _still = 0; } else _still++;
        Guarding = guard;
        if (!guard) Guard = MathF.Min(100, Guard + (_spent < 26 || Act is Act.Draw or Act.Cut ? .06f : SinceHurt > 40 ? Homes.Own.Bathed(game) ? .70f : .55f : .2f) * (1 - Wet));

        if (fire && Round == 0 && GoesRound()) fire = false; else Swinging(input, fire, held, move);
        bool round = Round > 0; if (round) { Whirl(); move = default; }

        if ((input.Pressed & Jump) != 0) _wantStep = 9;
        if (_wantStep > 0 && _dodge == 0 && !round && _broken < 20 && !Seated && (Act is Act.Ready or Act.Draw or Act.Recover))
        {
            if (Leaps_(move)) { Settle(); return; }
            var way = Length(move) > .2f ? move : new Vector3(0, 0, -1);
            var r = Right(Ahead);
            _dash = Unit(Scale(r, way.X) + Scale(Ahead, way.Z));
            _dodge = Winded ? 15 : 24; _wantStep = 0; Spend(Leaps);
            if (Act != Act.Ready) Go(Act.Ready);
            game.Cue("step", Feet, 1); if (Wet > .3f) game.Cue("splash", Feet, .7f);
        }

        Moving(input, move);
        // When it is over, you shake the blood off the steel. Whatever you do next goes first.
        if (_flick < 0 && _put < 0 && _calm > 80 && Blood > .12f) Flick(); else if (_calm == 80 && Blood > 0) Put();
        if (Act != Act.Ready || Guarding || _dodge > 0 || Seated || _put >= 0 && game.Rival != null && !Drill.On) _flick = _put = -1;
        var boat = Coast.Skiff.Of(game); bool hauls = (Cradles || boat.Pulling > 0 || boat.Bailing > 0 || Coast.Mine.Of(game).Aboard) && Act == Act.Ready && !Guarding && _dodge == 0; if (hauls) Scoops = !Cradles && boat.Bailing > 0; Hauls = Math.Clamp(Hauls + (hauls ? .125f : -.10f), 0, 1);
        Lifts = Math.Clamp(Lifts + (Lamp.Held > 6 || Lamp.Where is LampAt.Hand || Lamp.Where is LampAt.Thrown && Lamp.Since < 9 ? .20f : -.10f), 0, 1);
        Loose = Math.Clamp(Loose + (_flick >= 0 || _put >= 0 ? .10f : -.09f), 0, 1);
        Settle();
    }

    /// <summary>The blade sticks in a body at this place, and goes where the body goes. Call it in every tick until it is <see cref="Free"/>.</summary>
    internal void Stick(Vector3 at) { if (Act != Act.Stuck) Go(Act.Stuck); _sticks = at; }
    /// <summary>The blade comes out, and what it held back comes with it.</summary>
    internal void Free()
    {
        var (h, _) = Blade(Hilt, Point); Shed = new(game.Tick, _sticks, Unit(Unit(h - _sticks) + new Vector3(0, .5f, 0)), 3, true); Blood = 1;
        Go(Act.Reel); Knock(new(new(.02f, .03f, -.07f), new(.06f, .10f, 0), default));
    }

    /// <summary>How far you are in putting the sword away, or -1.</summary>
    internal int Putting => _put;
    /// <summary>Put the sword into its scabbard.</summary>
    internal void Put() { if (Act == Act.Ready && !Guarding && _dodge == 0 && !Seated) (_put, _flick, _from) = (0, -1, Sword); }

    /// <summary>Shake the blood off the steel.</summary>
    internal void Flick() { if (Act == Act.Ready && !Guarding && _dodge == 0) (_flick, _from) = (0, Sword); }

    private void Swinging(PlayerCommand input, bool fire, bool held, Vector3 move)
    {
        switch (Act)
        {
            case Act.Reel: if (Ticks > 22) Go(Act.Ready); break;
            case Act.Ready:
                if (fire && _broken == 0) Begin(move);
                break;
            case Act.Draw:
                if (Ticks < (Round > 0 ? Falls : Draws + _late)) break;
                if (held && Round == 0 && !Seated && Ticks < Draws + 60) { Heavy = Ticks > Draws + _load; if (Ticks == Draws + _load + 1) game.Cue("ready", Eyes); break; }
                if (Round == 0) Spend(Heavy ? Hard : Light); Go(Act.Cut); _cut = _stuck = false; _lie = 0; _through = _steel = _steelWas = 0; _drag = 0;
                game.Cue(Heavy ? "whoosh-big" : "whoosh", Eyes + Sight, Heavy ? 1.1f : .8f);
                _push += Scale(Ahead, (Way == Way.Thrust ? .055f : .04f) * (Seated || Round > 0 ? 0 : 1) * (Heavy ? 1.6f : 1));
                break;
            case Act.Cut:
                if (fire) _next = true;
                if (_steel >= 1) { Go(Act.Recover); if (!_cut) { Streak = 0; _push += Scale(Ahead, Heavy ? .03f : .016f); } }
                break;
            case Act.Recover:
                if (fire) _next = true;
                if (_next && Round == 0 && Ticks >= (Heavy ? 12 : 5)) Begin(move);
                else if (Ticks > (Heavy ? Rest + 10 : Rest)) Go(Act.Ready);
                break;
        }
    }

    /// <summary>The way you move is the way you cut: forward thrusts, a side cuts from there. Standing still, the sides take turns.</summary>
    private void Begin(Vector3 move)
    {
        _next = false; Heavy = false;
        Way = Seated || move.Z > .5f && MathF.Abs(move.X) < .4f ? Way.Thrust : move.Z < -.5f ? Way.Down : move.X > .3f ? Way.Right : move.X < -.3f ? Way.Left : _wide ? Way.Left : Way.Right;
        if (Way is Way.Left or Way.Right) _wide = Way == Way.Right;
        _from = Sword; _slow = Winded; _late = (_slow ? 8 : 0) + Pass.Cold.Slows(game); _load = 13 + (int)(9 * Wet + .5f);
        Go(Act.Draw);
        // Whoever stands for a third of a second first cuts as on dry ground.
        if (_rush > 0 && Slippery > 0 && !Seated) Slip(Ahead, Slides * _rush * Slippery);
    }
    // Fresh snow is slow, and where one has gone it carries. Whoever fights beside you treads it down as well.
    private float Sinks()
    {
        Sunk = Deck != null ? 0 : Mix(Sunk, Snow.Deep(game, Feet), .15f); if (Sunk < .001f) Sunk = 0;
        Snow.Treads(game, this, Feet); foreach (var foe in game.Foes) if (foe.Here && foe.Treads) Snow.Treads(game, foe, foe.Feet); return 1 - .28f * Sunk;
    }
    private void Slip(Vector3 way, float fast) { _slide = Scale(way, fast); _rush = 0; game.Cue("slide", Feet, MathF.Min(1, fast * 15)); }

    private void Moving(PlayerCommand input, Vector3 move)
    {
        Wants = MathF.Abs(move.X) + MathF.Abs(move.Z) > .3f; if (Seated) { Eye = Low; return; }
        Crouched = (input.Held & Crouch) != 0 && _dodge == 0;
        bool aims = Bow.Drawn > 0, run = (input.Held & Sprint) != 0 && move.Z > .3f && !Crouched && !Guarding && Act == Act.Ready && Wet < .5f && Load < .45f;
        _rush = run ? MathF.Min(1, _rush + .08f) : MathF.Max(0, _rush - .05f);
        if (game.Tick % 12 == 0) { Slippery = Slick.At(game, Feet) * (1 - Wet); _white = Skies.Air.Over(game, Feet).White > .5f && !Slick.Covered(game, Feet) ? 1 : 0; } if (_dodge == 9 && Slippery > 0) Slip(_dash, Glides * Slippery);
        float speed = aims ? 1.5f : Crouched ? 1.7f : run ? Run : Guarding ? 2.1f : Act is Act.Ready ? Walk : 2.2f;
        if (_broken > 0) speed = 1.4f;
        if (move.Z < 0) speed *= .8f; speed *= 1 - .40f * Wet; speed *= 1 - .55f * Load; speed *= Sinks() * Tale.Parade.Close(game, run);
        var by = Scale(Right(Ahead), move.X * speed / 60) + Scale(Ahead, move.Z * speed / 60);
        if (_dodge > 9) by = Scale(_dash, .235f * (1 - .45f * Wet) * Easing.OutQuad((_dodge - 9) / 15f));
        by += _push + _slide; _push = Scale(_push, .8f); _slide = Length(_slide) < .004f ? default : Scale(_slide, Holds);
        if (run) Edges(Unit(Flat(by))); var old = Feet;
        Feet = Go(by);
        float went = Far(old, Feet);
        Gait.Walk(went, _dodge > 9 ? Dot(_dash, Right(Ahead)) : 0, Yaw - YawBefore, Pitch - PitchBefore);
        Noise = Mix(Noise, went * 60 > 4.4f ? 1 : went * 60 > 2 ? .45f : went > .001f ? .12f : 0, .1f); if (Sunk > 0) Noise = MathF.Min(Noise, 1 - .4f * Sunk);
        _stride += went;
        if (_stride > (run ? 1.35f : .85f) && _dodge < 9) { _stride = 0; if (Wet > .3f) game.Cue("wade", Feet, Crouched ? .4f : 1); else game.Cue("foot", Feet, Crouched ? .25f : run ? 1 : .55f); }
        Eye = Mix(Eye, Crouched ? 1.05f : _dodge > 9 ? 1.42f : Tall - 2.6f * Sliding - .30f * Sunken, (Eye < 1.35f && Rose < 9999 && !Crouched ? .09f : .2f) + .3f * Sunken);
        if (Deck != null) return; if (old.Y - Feet.Y > .9f && Act != Act.Thrown) { Drop(old, Unit(Flat(by))); return; }
        Feet.Y = Mix(FeetBefore.Y, Feet.Y, .5f);
        if (MathF.Abs(Feet.Y - Ground.Floor(Feet with { Y = Feet.Y + .3f })) > .35f) Feet.Y = Ground.Floor(Feet with { Y = Feet.Y + .3f });
    }

    // Cuts follow their stroke. Between them the sword swings toward where the hands want it, with its own weight.
    private void Settle()
    {
        if (Act is Act.Stuck)
        {
            // Two hands' width of the blade are in it. The arms go with it as far as they reach, and the hands shake.
            var d = _sticks - Eyes; var r = Right(Ahead); var f = Sight; var u = Cross(r, f); var at = new Vector3(Dot(d, r), Dot(d, u), Dot(d, f));
            var arm = new Vector3(.24f, -.32f, 0); var point = Unit(at - new Vector3(.52f, -.50f, .10f)); var hilt = at - Scale(point, Edge - Strokes.Deep); float reach = Length(hilt - arm); if (reach > .70f) hilt = arm + Scale(hilt - arm, .70f / reach); hilt.Y = MathF.Min(hilt.Y, -.20f); point = Unit(at - hilt);
            Sword = Carry.Between(Sword, Carry.Upright(new(hilt, point, new(0, -1, .2f))), .55f); _speed = default; return;
        }
        if (Act is Act.Draw)
        {
            if (Round > 0) { Sword = Strokes.Over(Way, _from, Ticks / (float)Falls); return; }
            Sword = Strokes.Wind(Way, _from, Ticks / (float)(Draws + _late), Heavy ? MathF.Min(1, (Ticks - Draws - _load) / 30f) : 0);
            return;
        }
        if (Act is Act.Cut)
        {
            // A body holds the steel. The hands go on a little, so the wrists give, and then it breaks through and the blade catches up.
            float had = _steelWas = _steel, step = 1f / (Swing + (Heavy ? 1 + 3 * Wet : Way == Way.Thrust ? 0 : Wet)); bool held = _drag > 0; if (held) _drag--;
            _through = MathF.Min(1, _through + step * (held ? .26f : 1)); _steel = MathF.Min(_through, _steel + step * (held ? .045f : _cut ? 2.1f : 1));
            Sword = Strokes.Cut(Way, _steel) with { Hilt = Strokes.Cut(Way, _through).Hilt };
            if (_lie > 0) { Sword = Laid(Sword, _lies.Foe.Body[_lies.Part].A + _lies.At, _lie); _lie = held ? _lie : _lie > .08f ? _lie * .42f : 0; }
            // In the middle of the stroke the rain leaves the steel, where one looks.
            // Snow gathers on the steel for some seconds. Who cuts again at once throws only a little.
            if (_white > 0 && had < .5f && _steel >= .5f) { var (h, t) = Blade(Hilt, Point); var (_, was) = Blade(SwordBefore.Hilt, SwordBefore.Point); Dust = new(game.Tick, h, t, Unit(t - was), Unit(t - h), Dust is { } last ? Math.Clamp((game.Tick - last.Tick) / 300f, .4f, 1) : 1); }
            if (Slippery > .2f && had < .5f && _steel >= .5f) { var (h, t) = Blade(Hilt, Point); var (_, was) = Blade(SwordBefore.Hilt, SwordBefore.Point); Rinse = new(game.Tick, h, t, Unit(t - was), Unit(t - h)); }
            if (Way != Way.Thrust && had < 1) { var (h, t) = Blade(Hilt, Point); var (g, was) = Blade(SwordBefore.Hilt, SwordBefore.Point); Stems.Sweep(game, g, was, h, t); BellRope.Sweep(game, g, was, h, t); }
            Bite();
            return;
        }
        if (Act is Act.Recover && Ticks <= Strokes.After && !_stuck) { Sword = Strokes.Cut(Way, 1 + .5f * Ticks / Strokes.After); _speed = default; return; }
        if (_flick >= 0)
        {
            _flick++; Sword = Strokes.Flick(_from, _flick); _speed = default;
            if (_flick == Strokes.Lift + 1) game.Cue("whoosh", Eyes + Sight, .6f);
            if (_flick == Strokes.Lift + 4)
            {
                var (h, t) = Blade(Hilt, Point); var (_, was) = Blade(SwordBefore.Hilt, SwordBefore.Point);
                Shed = new(game.Tick, Mix(h, t, .75f), Unit(Unit(t - was) + new Vector3(0, -.35f, 0)), 2, false); Blood *= .22f;
            }
            if (_flick >= Strokes.Lift + Strokes.Snap + Strokes.Stands) { _flick = -1; Put(); }
            return;
        }
        if (_put >= 0)
        {
            _put++; Sword = Strokes.Put(_from, _put); _speed = default;
            if (_put == Strokes.Seeks) game.Cue("steel", Eyes, .4f);
            if (_put == Strokes.Clicks) game.Cue("click", Eyes, .8f);
            // From here on it is out of sight at the hip.
            if (_put >= Strokes.Clicks + 14) (_put, Sword, Blood) = (-1, Strokes.Low, 0);
            return;
        }
        // Held up against the beast, carried low on the trail and when it is over.
        bool up = !Bow.Out && !Hook.Out && Bow.Change == 0 && game.Rival?.Here == true && !(game.Ape is { Hunts: true, Landed: false } ape && ape.Mood is not (Great.Mood.Attack or Great.Mood.Fall) && ape.Stones.Count == 0) && game.Chapter is < Chapter.Judge or Chapter.Free;
        var (to, quick) = Guarding ? (Strokes.Guard, .62f)
            : _broken > 0 || Act == Act.Reel ? (Strokes.Reel, Act == Act.Reel && Ticks < 9 ? .15f : .34f)
            : Act == Act.Held ? Ticks < 7 && _stabs > 0 ? (Strokes.Stab, .62f) : (Strokes.Held, .5f)
            : Act == Act.Down || Act == Act.Thrown && Ticks < Flies ? (Strokes.Down, .2f) : Act == Act.Thrown ? (Strokes.Reel, .3f)
            : Seated ? game.MayStab ? (Strokes.Seated, .3f) : (Strokes.Lap, .2f)
            : up ? (Strokes.Ready, .34f) : (Strokes.Low, .2f);
        (Sword, _speed) = Strokes.Swing(Sword, _speed, to, quick);
    }

    // A body turns the blade toward the place where it went in: two hands' width of the point are behind it, and the hands stay low.
    private Carry Laid(in Carry c, Vector3 at, float much)
    {
        var d = at - Eyes; var r = Right(Ahead); var f = Sight; var to = new Vector3(Dot(d, r), Dot(d, Cross(r, f)), Dot(d, f));
        var hilt = c.Hilt with { Y = MathF.Min(c.Hilt.Y, -.25f) }; var way = Unit(to - hilt); var hold = to - Scale(way, Edge - Strokes.Deep);
        // The arms reach only so far. What is nearer has more of the blade in it.
        var arm = new Vector3(.10f, -.30f, 0); float reach = Length(hold - arm); if (reach > .66f) hold = arm + Scale(hold - arm, .66f / reach); hold = new(Math.Clamp(hold.X, -.34f, .34f), MathF.Min(hold.Y, -.24f), MathF.Max(hold.Z, .52f));
        Goes = Length(to - hold); return Carry.Between(c, Carry.Upright(new(hold, to - hold, c.Edge)), much);
    }

    private void Knock(Carry by) => _speed = new(_speed.Hilt + by.Hilt, _speed.Point + by.Point, _speed.Edge + by.Edge);

    private void Bite()
    {
        // Close to something large the steel is in it from the start. It bites when the edge has come round to the front, where you see it.
        if (_cut || _steel < .40f) return;
        var (h0, t0) = Blade(SwordBefore.Hilt, SwordBefore.Point);
        var (h1, t1) = Blade(Hilt, Point);
        foreach (var foe in game.Foes)
        {
            if (!foe.Here || foe.Cut(h0, t0, h1, t1) is not { } hit) continue;
            _cut = true;
            Streak++; if (Hands.How_(game, "warm") == "taken") Pass.Cold.Add(game, -.25f); if (!foe.Dry) Blood = MathF.Min(1, Blood + (Heavy ? .5f : .3f));
            float force = (Heavy ? 11 : Way == Way.Thrust ? 6.6f : 5.6f) * (_slow ? .6f : 1) * (1 + .12f * game.Bones + (game.Fact("ground") != "" ? .10f : 0) + (Homes.Own.Honed(game) ? .08f : 0));
            _drag = foe.Hard(hit.Part) ? 7 : Heavy ? 3 : 2; if (Blows.Count >= 12) Blows.RemoveAt(0);
            // It lies in what is before you, not at the rim of it, on the side that you see. The wound is there too.
            var bone = foe.Body[hit.Part]; var (_, along, _) = Closest(Eyes, Eyes + Scale(Sight, 3), bone.A, bone.B); var core = Mix(bone.A, bone.B, along); hit.At = Mix(hit.At, core + Scale(Unit(Eyes - core), bone.Radius), .7f);
            if (Way != Way.Thrust) { _lies = (foe, hit.Part, hit.At - bone.A); _lie = 1; Sword = Laid(Sword, hit.At, 1); }
            Blows.Add(new(game.Tick, hit.At, Way == Way.Thrust ? Scale(Unit(t1 - h1), -1) : Unit(t1 - t0), force, Heavy, foe.Dry, foe.Wears(hit.Part), foe, foe.Hard(hit.Part), hit.Part, Give.On(foe, hit.Part, hit.At)));
            game.Struck(foe, hit.Part, force, hit.At, Heavy);
            return;
        }
        foreach (var p in Ground.Around(Feet))
            if (p.Radius > .15f && Closest(h1, t1, p.Foot, p.Foot + new Vector3(0, p.Height, 0)).Distance < p.Radius && Far(p.Foot, Feet) - p.Radius < .75f)
            {
                // A trunk stops a wide cut. A thrust goes past it.
                if (Way is Way.Left or Way.Right) { _cut = true; _stuck = true; Go(Act.Recover); game.Cue("wood", t1); Shake = .4f; }
                return;
            }
    }

    // ---------------------------------------------------------------- what happens to you

    public Answer Struck(float damage, Vector3 from, bool parry, string how)
    {
        if (Act is Act.Down or Act.Held || Flying || Round is > 0 and < Rounds - 6) return Answer.Miss;
        if (Dodging) { Learn(how); return Answer.Miss; }
        LastBlow = how; var to = Unit(Flat(from - Feet)); bool turns = parry;
        bool facing = Dot(to, Ahead) > .35f;
        if (Guarding && facing)
        {
            if (parry && _guard <= Window + HalfSecond.Window(game))
            {
                Learn(how); SinceParry = 0; Knock(Strokes.Parry); Guard = MathF.Min(100, Guard + 25); _guard = 0; _still = 20; _ripe = how is not ("stone" or "drill");
                game.Cue("parry", Eyes + Scale(Ahead, .8f), 1.2f);
                game.Stop(6); Shake = .5f;
                if (how is "drill" or "dark-hop") { /* an umbrella wants something else now */ } else if (how != "stone" && Learnt && game.Rival != game.Ape) game.Once("[fire] At once, and the blade goes round", 110); else if (how != "stone") { if (game.Fact("key.cut") == "") game.Tell("[fire] Turned away. Now cut", 110); else game.Once("Turned away. Now.", 70); } else game.Facts["knows.stone"] = "1";
                return Answer.Parried;
            }
            if (!parry && Braces(to, how) is { } stood) return stood;
            Guard -= parry ? damage * 1.35f : 100;
            _push += Scale(to, -.07f);
            Smite(to, .35f); Caught = true; Shake = 1; Knock(Strokes.Block);
            if (Guard > 0) { SinceBlock = 0; game.Cue("block", Eyes + Scale(Ahead, .7f)); game.Stop(3); return Answer.Blocked; }
            Guard = 0; _broken = 80; Guarding = false; damage *= .6f;
            game.Cue("break", Eyes, 1.2f);
        }
        // Both arms from above, or a body out of the air, sweep you off your feet. So does any blow when you have no breath left.
        if (Act == Act.Thrown) damage *= 1.25f; else if (how is "slam" or "leap" or "sumo" || _broken == 80) { Throw(Scale(to, how == "leap" ? -4 : -3), how == "leap" ? .5f : .3f, damage); game.Stop(6); return Answer.Hit; }
        Lessons.Of(game).Hit(game, how, turns); Wound(damage, to); if (Act == Act.Thrown) { game.Stop(5); return Answer.Hit; }
        _push = Scale(to, how is "slam" or "leap" ? -.2f : -.12f);
        if (Health > 0) Go(Act.Reel);
        // The arm goes first. From the front it is thrown out and back, from the side across the body.
        Knock(new(new(.050f * MathF.Max(0, BlowFront) - .045f * BlowSide, .040f, -.05f), new(.23f * MathF.Max(0, BlowFront) - .22f * BlowSide, .05f, -.20f), default));
        game.Stop(5);
        return Answer.Hit;
    }

    private void Wound(float damage, Vector3 to)
    {
        // One falls once, however long the beast goes on.
        if (Act == Act.Down) return;
        damage *= game.Rival?.Force ?? 1;
        // Whoever has fallen twice in the same contract wears a second coat.
        damage *= game.Lost switch { < 2 => 1, 2 => .75f, _ => .6f };
        Health -= damage; Smite(to, 1); Caught = false; Shake = 2;
        game.Taken += damage;
        game.Cue("hurt", Eyes, 1);
        if (Health > 0) return;
        Health = 0; Go(Act.Down); game.Fallen();
    }

    private void Smite(Vector3 to, float much) => (SinceHurt, BlowSide, BlowFront) = (0, Dot(to, Right(Ahead)) * much, Dot(to, Ahead) * much);

    public void Bitten(float damage, Vector3 from, string how = "grab") { LastBlow = how; Wound(damage, Unit(Flat(from - Feet))); }
    public void Seized() { Go(Act.Held); _stabs = 0; Shake = 2; Guarding = false; game.Tell("[fire] Stab", 90); }
    public void Freed(Vector3 way) { if (Act != Act.Held) return; Go(Act.Reel); _push = Scale(way, .16f); _dodge = 8; }
    /// <summary>A large head that leans over you takes your place. You give way to it, step by step, and never see it from the inside.</summary>
    public void Yield(Vector3 head)
    {
        const float Room = .72f; if (Act is Act.Held or Act.Down or Act.Thrown || Seated || head.Y > Eyes.Y + .75f || head.Y < Eyes.Y - .75f) return; float near = Far(head, Eyes); if (near >= Room) return;
        Shove(Scale(near > .02f ? Scale(Flat(Eyes - head), 1 / near) : Scale(Ahead, -1), MathF.Min(.07f, Room - near)));
    }
    public void Shove(Vector3 by) => Feet = Go(by);

    private void Struggle(PlayerCommand input)
    {
        Eye = Mix(Eye, 2.0f, .1f);
        if ((input.Pressed & Fire) != 0)
        {
            _stabs++; Ticks = 0;
            game.Rival?.Stabbed(_stabs);
        }
        Settle();
    }
}
