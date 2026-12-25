using System.Numerics;
using System.Text.Json.Nodes;
using Mantis.Core;
using static MantisProject.Exact;

namespace MantisProject;

/// <summary>What a man in the house is up to.</summary>
internal enum Mode { Away, Work, Listen, Check, Hunt, Stagger, Flee, Cower, Taken, Dead, Gone }

/// <summary>
/// One of the men with the lanterns. He sees only what light shows him in the direction he looks, hears along the open doors,
/// and gets more frightened with everything he cannot explain. He has no other knowledge of where the creature is.
/// </summary>
internal sealed class Man(ProjectGame game, Person who, int number)
{
    private const float Half = .24f, Tall = 1.62f;
    // The floor never changes, so all men share it.
    private static readonly Lazy<PhysicsBox[]> Solids = new(() => [.. House.Masonry, .. House.Panes, .. House.Slabs, .. House.Rails, .. Furnishing.Solids]);
    [ThreadStatic] private static NavMesh? _shared;
    internal static NavMesh Mesh => _shared ??= new(new NavBody(new(Half, .8f, Half), .3f), Solids.Value, House.Ramps);

    public readonly Person Who = who;
    public readonly int Number = number;
    public Mode Mode { get; private set; } = Mode.Away;
    public int Since { get; private set; }
    public int Ticks => game.Tick - Since;
    public Vector3 Feet, Before, Ahead = new(0, 0, -1), AheadBefore = new(0, 0, -1);
    /// <summary>Where his eyes and his lantern point.</summary>
    public Vector3 Look = new(0, 0, -1), LookBefore = new(0, 0, -1);
    public float Speed { get; private set; }
    public bool Lit;
    public int LampLeft = 1, LampOut = -9999;
    /// <summary>From 0, calm, to 1, out of his mind.</summary>
    public float Fear;
    /// <summary>How sure he is that something is there, from 0 to 1.</summary>
    public float Sight { get; private set; }
    /// <summary>Whether he sees it at this moment.</summary>
    public bool Knows { get; private set; }
    public bool Loaded = true;
    public int Shot = -9999, Swung = -9999, Talks = -9999, Quiet, Tone;
    /// <summary>Hands busy with a lock, a lamp or a drawer.</summary>
    public bool Busy { get; private set; }
    /// <summary>A body: where it hangs, if it does, and whether claws hold it.</summary>
    public Vector3? Hung;
    public bool Held, HasHeart;
    public Vector3 Fling;
    /// <summary>He lies or hangs somewhere. The dead of an earlier visit are out of the house once the light has won.</summary>
    public bool Lies => Mode == Mode.Dead && (Hung != null || Feet != default);
    public bool Alive => Mode is not (Mode.Away or Mode.Dead or Mode.Gone);
    public bool Free => Alive && Mode != Mode.Taken;
    public Vector3 Head => Feet + new Vector3(0, Mode == Mode.Cower ? .85f : Tall * Who.Tall, 0) + Scale(Ahead, .1f);
    public Vector3 Chest => Feet + new Vector3(0, Mode == Mode.Cower ? .5f : 1.2f, 0);
    public Vector3 Side => new(-Ahead.Z, 0, Ahead.X);
    /// <summary>The lantern in his left hand.</summary>
    public Vector3 Lamp => Feet + new Vector3(0, Mode == Mode.Cower ? .4f : 1.04f, 0) + Scale(Ahead, .36f) - Scale(Side, .30f);
    public Zone Room => House.At(Feet + new Vector3(0, .4f, 0));

    private NavPath? _path;
    private int _next, _planTick, _seenAt = -9999, _wait, _peek, _peeked, _doorTick;
    private Vector3 _goal, _last, _turn;
    private bool _afraidBefore, _saw;
    private readonly HashSet<int> _bodies = [];
    private readonly Queue<Task> _plan = [];
    private Task? _task;

    /// <summary>A step of his plan: go there and do it.</summary>
    internal readonly record struct Task(string Kind, Vector3 At, Vector3 Face, int Index = -1);

    public void Turn(Mode mode)
    {
        (Mode, Since, Busy) = (mode, game.Tick, false);
        _path = null;
    }

    public void Remember() => (Before, AheadBefore, LookBefore) = (Feet, Ahead, Look);

    public void Arrive(Vector3 at, int after)
    {
        (Feet, Ahead, Look) = (at, new(0, 0, -1), new(0, 0, -1));
        (Fear, Sight, Knows, Lit, LampLeft, Speed, Hung, Held, HasHeart, Loaded, _task) = (0, 0, false, true, Who.Lamp > 1.4f ? 2 : 1, 0, null, false, false, true, null);
        _plan.Clear();
        _bodies.Clear();
        Remember();
        Turn(Mode.Work);
        _wait = game.Tick + after;
    }

    public void Plan(IEnumerable<Task> tasks) { foreach (var task in tasks) _plan.Enqueue(task); }
    public void Drop() { _plan.Clear(); _task = null; }
    public bool Idle => _plan.Count == 0 && _task == null;

    private float Roll(float size) => ((float)game.Dice.NextDouble() * 2 - 1) * size;

    // ---- Senses

    /// <summary>Something frightens him.</summary>
    public void Scare(float much, Vector3 at)
    {
        if (!Free || Mode is Mode.Flee or Mode.Cower) return;
        // Two are braver than one.
        bool alone = !game.Men.Any(m => m != this && m.Free && m.Mode is not (Mode.Flee or Mode.Cower) && Length(m.Feet - Feet) < 6);
        Fear = MathF.Min(1.05f, Fear + much * (alone ? .8f : .5f) / Who.Steady);
        if (Fear >= 1) Break();
    }

    /// <summary>His nerve goes. Some run, and some cannot move any more.</summary>
    private void Break()
    {
        Turn(Who.Cowers && game.Dice.Next(3) != 0 ? Mode.Cower : Mode.Flee);
        game.Talk(this, "panic", 5);
        Drop();
        if (HasHeart) game.LoseHeart(this);
    }

    /// <summary>A sound arrives if the way through the open doors is short enough.</summary>
    public void Hear(Vector3 at, float carries, string kind)
    {
        if (!Free || carries <= 0) return;
        float straight = Length(at - Feet);
        if (straight > carries * 1.2f) return;
        var path = game.Acoustics.Trace(at, Head);
        float far = path.Transmission > .05f ? path.Distance / (.45f + .55f * path.Transmission) : straight * 3;
        float loud = 1 - far / carries;
        if (loud <= 0) return;
        switch (kind)
        {
            // A voice he trusts. If he knows that its owner is dead, it is the worst sound in the world.
            case "voice":
                bool knows = game.Stolen is { } dead && _bodies.Contains(dead.Number);
                if (knows) { Scare(.32f, at); if (!Free || Mode is Mode.Flee or Mode.Cower) return; }
                // The second time he looks up on the way, and a badly frightened man does not come at all.
                if (_called++ > 0) (_peeked, _peek) = (game.Tick + 420, game.Tick + 700);
                if (Fear > .78f) { if (Mode is Mode.Work or Mode.Check) { Turn(Mode.Listen); _turn = at; } return; }
                if (Mode is Mode.Work or Mode.Listen or Mode.Check) { Go(at, .85f); if (!knows) game.Answer(this, "call"); else game.Answer(this, "search"); }
                return;
            case "scream": Scare(.26f * (.5f + loud), at); break;
            case "man": return;
            case "crash": Scare(.3f * loud, at); break;
            default: Scare(.05f + .07f * loud, at); break;
        }
        if (!Free || Mode is Mode.Flee or Mode.Cower or Mode.Stagger) return;
        if (Mode == Mode.Hunt) { if (game.Tick - _seenAt > 30) _last = at; return; }
        // The more frightened he is, the less he wants to know what it was.
        if (loud > .34f && (Fear < .72f || kind == "scream") || Mode == Mode.Check) { Go(at, kind == "scream" ? 2.6f : 1.2f); game.Answer(this, "hear"); return; }
        if (Mode != Mode.Listen) { Turn(Mode.Listen); game.Answer(this, "hear"); }
        _turn = at;
    }

    private float _pace;
    private int _called;
    private void Go(Vector3 at, float pace)
    {
        var guess = at + new Vector3(Roll(.8f), 0, Roll(.8f));
        if (!Mesh.Nearest(at with { Y = Floor(at) }, 3, out var stand)) return;
        Turn(Mode.Check);
        (_goal, _pace, _last) = (stand, pace, guess);
        _wait = 0;
    }

    /// <summary>The floor under a place, also when it is on a ceiling.</summary>
    public static float Floor(Vector3 at) => at.Y > House.Upper - .15f && !Open(at) ? House.Upper : House.At(at) == Zone.Hall && at.Z < House.StairTop && at.Y > House.Landing - .2f ? House.Landing : 0;
    /// <summary>The middle of the hall has no upper floor.</summary>
    private static bool Open(Vector3 at) => House.At(at) == Zone.Hall && MathF.Abs(at.X) < House.Inner && at.Z < House.Gallery;

    /// <summary>A light goes out where he can see it.</summary>
    public void Dark(Vector3 at)
    {
        if (!Free || Mode is Mode.Flee or Mode.Cower) return;
        if (House.At(at) != Room && Length(at - Feet) > 9 || !game.Sees(Head, at + new Vector3(0, .12f, 0))) return;
        Scare(.11f, at);
        if (!Free || Mode is not (Mode.Work or Mode.Listen or Mode.Check)) return;
        game.Answer(this, "dark");
        Turn(Mode.Listen);
        _turn = at;
    }

    private void See()
    {
        Knows = false;
        if (Mode is Mode.Taken or Mode.Cower || !game.Hunting) return;
        var to = game.You.At - Head;
        float far = MathF.Max(.05f, Length(to)), dot = Dot(to, Look) / far;
        bool clear = far < 18 && game.Sees(Head, game.You.At);
        float light = MathF.Max(0, game.Exposure - .07f);
        float share = dot > .72f ? 1 : dot > .35f ? .35f : 0;
        // What keeps still is hard to make out.
        float moves = .5f + .7f * MathF.Min(1, game.You.Speed / 3);
        float close = far < 1.7f && dot > .2f ? 1.6f : 0;
        float gain = clear ? light * share * moves * MathF.Max(.15f, 1.3f - far / 15) * 3 + close : 0;
        if (Mode is Mode.Hunt or Mode.Flee or Mode.Stagger)
        {
            Knows = clear && dot > .35f && (light > .03f || far < 2);
            if (Knows) (_seenAt, _last) = (game.Tick, game.You.At);
            Sight = Knows ? 1 : MathF.Max(0, Sight - .2f * ProjectGame.Dt);
            return;
        }
        Sight = gain > 0 ? MathF.Min(1.1f, Sight + gain * game.Mercy * ProjectGame.Dt) : MathF.Max(0, Sight - .28f * ProjectGame.Dt);
        if (Sight >= 1) { Spot(); return; }
        // A shape at the edge of the light. He turns to it.
        if (Sight > .45f && gain > 0 && Mode is Mode.Work) { Turn(Mode.Listen); _turn = game.You.At; game.Answer(this, "hear"); }
        else if (Sight > .45f && gain > 0 && Mode is Mode.Listen) _turn = game.You.At;
    }

    public void Spot()
    {
        (_seenAt, _last, Sight, Knows) = (game.Tick, game.You.At, 1, true);
        if (Mode is Mode.Hunt or Mode.Flee or Mode.Cower or Mode.Taken or Mode.Stagger) return;
        Turn(Mode.Hunt);
        game.Talk(this, "see", 4);
        game.Seen++;
        Scare(_saw ? .12f : .26f, game.You.At);
        _saw = true;
        game.Alarm(this);
    }

    /// <summary>Another man shouts and points.</summary>
    public void Rally(Vector3 at)
    {
        if (Mode is not (Mode.Work or Mode.Listen or Mode.Check)) return;
        Turn(Mode.Hunt);
        (_last, _seenAt) = (at, game.Tick);
    }

    /// <summary>A body tells him what this house is.</summary>
    private void Find()
    {
        foreach (var other in game.Men)
        {
            if (!other.Lies || other.Held || _bodies.Contains(other.Number)) continue;
            var at = other.Hung is { } high ? high - new Vector3(0, .8f, 0) : other.Feet + new Vector3(0, .25f, 0);
            var way = at - Head;
            float far = Length(way);
            // One that hangs drips on whoever stands below.
            bool drips = other.Hung != null && Length(Flat(way)) < .9f && game.Tick % 60 == 0;
            if (far > 7.5f || !drips && Dot(way, Look) / MathF.Max(.1f, far) < (other.Hung != null ? .8f : .45f)) continue;
            if (!drips && (game.LightAt(at) < .1f || !game.Sees(Head, at))) continue;
            _bodies.Add(other.Number);
            game.Talk(this, "body", 3);
            Scare(other.Hung != null ? .5f : .3f, at);
            if (Free && Mode is Mode.Work or Mode.Listen or Mode.Check) { Turn(Mode.Listen); _turn = at; }
        }
    }

    /// <summary>He holds the light on it. Claws have no chance from the front.</summary>
    public bool Ready => Mode is Mode.Hunt && Knows && Lit && Dot(Unit(game.You.At - Head, Look), Look) > .75f;

    // ---- One tick

    public void Step()
    {
        Remember();
        if (Mode is Mode.Away or Mode.Gone or Mode.Dead or Mode.Taken) return;
        See();
        Find();
        Calm();
        switch (Mode)
        {
            case Mode.Work: Work(); break;
            case Mode.Listen:
                Slow();
                Face(_turn, .1f);
                Aim(Unit(_turn - Head, Ahead), .07f);
                if (Ticks > 130) { if (Fear < .5f && Sight < .4f && game.Dice.Next(3) == 0) game.Answer(this, "calm"); Turn(Mode.Work); }
                break;
            case Mode.Check: Check(); break;
            case Mode.Hunt: Hunt(); break;
            case Mode.Stagger:
                Slow();
                Aim(Unit(Ahead + new Vector3(Roll(.4f), -.7f, Roll(.4f)), Ahead), .1f);
                if (Ticks > 125) { Turn(Mode.Hunt); _seenAt = game.Tick - 60; _last = game.You.At; }
                break;
            case Mode.Flee: Flee(); break;
            case Mode.Cower: Cower(); break;
        }
    }

    private void Calm()
    {
        bool dark = !Lit && game.LightAt(Chest) < .12f, alone = game.Men.All(m => m == this || !m.Free || Length(m.Feet - Feet) > 6.5f);
        if (Mode is Mode.Flee or Mode.Cower) return;
        float drift = dark ? .055f : alone ? .0035f : -.02f;
        Fear = MathF.Max(0, Fear + drift * ProjectGame.Dt / (drift > 0 ? Who.Steady : 1));
        if (dark && !_afraidBefore) game.Answer(this, "call");
        _afraidBefore = dark;
        if (Fear >= 1) Break();
    }

    /// <summary>He swings his lantern as he goes. Whoever is afraid also looks up.</summary>
    private void Sweep(float width)
    {
        float up = -.12f;
        if (game.Tick >= _peek)
        {
            float worry = MathF.Max(Fear, Who.Wave * .22f);
            _peeked = game.Tick + 80;
            _peek = game.Tick + (int)(700 - 480 * worry) + game.Dice.Next(260);
        }
        if (game.Tick < _peeked && MathF.Max(Fear, Who.Wave * .22f) > .2f) up = .85f;
        var (s, c) = SinCos((game.Tick + Number * 97) * .021);
        var way = Scale(Ahead, 1) + Scale(Side, s * width) + new Vector3(0, up + .1f * c, 0);
        Aim(Unit(way, Ahead), .06f);
    }

    /// <summary>Turn the light toward a direction. It takes a moment, and that moment is what a climber lives on.</summary>
    private void Aim(Vector3 way, float rate) => Look = Unit(Lerp(Look, way, rate), way);

    private void Work()
    {
        if (game.Tick < _wait) { Slow(); Sweep(.5f); return; }
        Busy = false;
        // Two walk together for as long as both can.
        if (Who.Follows is { } name && !HasHeart && game.Men.FirstOrDefault(m => m.Who.Name == name) is { Free: true } lead && lead.Mode is not (Mode.Flee or Mode.Cower))
        {
            float side = Number % 2 == 0 ? .9f : -.9f;
            var spot = lead.Feet - Scale(lead.Ahead, 1.5f) + Scale(lead.Side, side);
            if (Length(spot - Feet) > 1.3f && Mesh.Nearest(spot, 2, out var stand)) Walk(stand, MathF.Min(2.4f, Who.Pace + .35f * MathF.Max(0, Length(spot - Feet) - 1.5f)));
            else { Slow(); if (game.Tick % 300 > 150) Face(Feet + Scale(Side, 2) - Scale(Ahead, 1), .02f); }
            Sweep(.8f);
            return;
        }
        if (_task == null)
        {
            if (!_plan.TryDequeue(out var next)) { Turn(Mode.Flee); Leaves = true; return; }
            _task = next;
            _path = null;
            Since = game.Tick;
        }
        var task = _task.Value;
        // Somebody lit it already, or it is gone.
        if (task.Kind == "lamp" && (game.Lamps[task.Index].Lit || game.Lamps[task.Index].Broken) || task.Kind == "heart" && (game.Heart.Taken || game.Heart.Carrier != null)) { _task = null; return; }
        if (!Walk(task.At, Who.Pace * (HasHeart ? 1.35f : 1))) { Sweep(.6f); Since = game.Tick; return; }
        Slow();
        Busy = true;
        Face(task.Face, .12f);
        Aim(Unit(task.Face - Lamp, Ahead), .06f);
        if (task.Kind == "lamp") { if (Ticks > 55) { game.Light(game.Lamps[task.Index]); _task = null; _wait = game.Tick + 25; } return; }
        if (task.Kind == "heart") { if (Ticks > 170) { game.TakeHeart(this); _task = null; } return; }
        if (task.Kind == "burn") { game.BurnHeart(this); return; }
        if (task.Kind == "stay") { if (Ticks > task.Index) _task = null; return; }
        if (Ticks % 85 == 20) game.Say("rummage", Who.Name, Feet);
        if (Ticks > 300)
        {
            if (task.Kind == "loot" && game.Dice.Next(3) == 0) game.Answer(this, "find");
            _task = null;
            _wait = game.Tick + 20;
        }
    }

    /// <summary>He is done, or he has had enough: out of the front door.</summary>
    public bool Leaves;

    private void Check()
    {
        bool there = Walk(_goal, _pace * (1 - .45f * Fear));
        if (!there && Ticks < 1500) { Sweep(.4f); if (Length(_last - Head) < 5) Aim(Unit(_last - Head, Ahead), .05f); _wait = 0; return; }
        Slow();
        if (_wait == 0) _wait = game.Tick;
        // Around, and with enough fear also up.
        int t = game.Tick - _wait, k = t / 55;
        var (s, c) = SinCos(k * 2.1 + Number);
        var way = new Vector3(s, 0, c);
        Face(Feet + way, .05f);
        Aim(Unit(Ahead + new Vector3(0, k % 3 == 1 && (Fear > .3f || Who.Wave > 0) ? 1.1f : -.05f, 0), Ahead), .06f);
        if (t == 100 && Fear > .35f) game.Answer(this, "search");
        if (t < 230) return;
        if (Fear < .4f) game.Answer(this, "calm");
        Turn(Mode.Work);
    }

    private void Hunt()
    {
        int lost = game.Tick - _seenAt;
        var to = _last - Head;
        float far = Length(to), flat = Length(Flat(to));
        Face(_last, .12f);
        // Hands shake with fear, and what moves fast across the room leaves the light behind.
        Aim(Unit(to, Look), lost < 12 ? .085f : .04f);
        if (lost > 210)
        {
            game.Answer(this, "search");
            Go(_last, 1.5f);
            return;
        }
        if (Knows) Scare(.03f * ProjectGame.Dt, _last);
        if (Mode != Mode.Hunt) return;
        // Something stands between his light and it. He goes around that, and does not wait there for ever.
        _blocked = Knows && game.BeamAt(this, game.You.At, true) < .1f ? _blocked + 1 : Math.Max(0, _blocked - 2);
        if (_blocked > 260) { _blocked = 0; Go(_last, 1.2f); return; }
        // Not too close, and not so far that the light gets thin.
        if (_blocked > 30) Slide(Scale(Unit(Flat(to), Ahead), .5f) + Scale(Side, _blocked % 260 > 145 ? -1.3f : 1.3f));
        else if (Knows && flat < 2.3f && far < 3) Slide(Scale(Unit(Flat(to), Ahead), -1.5f));
        else if (flat > 5.2f || lost > 40 && flat > 2) Walk(Stand(_last), 1.9f);
        else Slow();
        if (!Knows) return;
        if (Who.Arm == Arm.Pistol && far < 11) Shoot();
        else if (far < 2.05f && game.Tick - Swung > 85)
        {
            Swung = game.Tick;
            game.Say("swing", Who.Name, Chest);
        }
        if (game.Tick - Swung == 16 && far < 2.3f) game.Struck(this, Who.Arm == Arm.Crowbar ? .24f : .16f, "blow");
    }

    private int _aims, _blocked;
    private void Shoot()
    {
        if (!Loaded) { if (game.Tick - Shot > 330) { Loaded = true; game.Say("cocked", Who.Name, Chest); } return; }
        // One heartbeat to get out of the way.
        _aims++;
        if (_aims == 1) { game.Say("aims", Who.Name, Chest); _barrel = game.You.At; }
        _barrel = Lerp(_barrel, game.You.At, .07f);
        if (_aims < 62) return;
        (_aims, Loaded, Shot) = (0, false, game.Tick);
        game.Bang(this, _barrel);
    }
    private Vector3 _barrel;
    /// <summary>How far he is with aiming, from 0 to 1.</summary>
    public float Aiming => _aims / 62f;
    public Vector3 Barrel => _barrel;

    private void Flee()
    {
        var door = game.Front;
        float pace = Leaves ? Who.Pace : 4.1f;
        bool outside = Feet.Z > 7.15f;
        if (!Leaves)
        {
            if (Ticks % 200 == 120) game.Talk(this, "panic", 5);
            Aim(Unit(Ahead + new Vector3(Roll(.5f), Roll(.3f), Roll(.3f)), Ahead), .1f);
        }
        else Sweep(.5f);
        if (outside)
        {
            Slide(new(0, 0, pace));
            Ahead = new(0, 0, 1);
            if (Feet.Z > 8.6f) { Turn(Mode.Gone); game.Lost(this); }
            return;
        }
        if (Length(Flat(new Vector3(0, 0, 6.1f) - Feet)) < .5f && Feet.Y < .5f)
        {
            if (door.Blocks) { Rattle(door); return; }
            Slide(new(Math.Clamp(-Feet.X * 3, -1, 1), 0, pace));
            Ahead = Unit(Lerp(Ahead, new(0, 0, 1), .2f), new(0, 0, 1));
            return;
        }
        if (Feet.Z > 6.1f && Feet.Y < .5f && MathF.Abs(Feet.X) < .9f && !door.Blocks) { Slide(new(Math.Clamp(-Feet.X * 3, -1.5f, 1.5f), 0, pace)); return; }
        Walk(new(0, 0, 6), pace);
    }

    private void Rattle(Door door)
    {
        Slow();
        Busy = true;
        Face(door.Middle, .2f);
        _doorTick++;
        if (_doorTick % 40 == 10) game.Say("rattle", door.Name, door.Middle);
        if (_doorTick < door.Jam) return;
        _doorTick = 0;
        game.Push(door, true, .05f);
    }

    private void Cower()
    {
        Speed = 0;
        Aim(Unit(new(Roll(.6f) + Ahead.X, .1f, Roll(.6f) + Ahead.Z), Ahead), .03f);
        if (Ticks % 260 == 90) game.Talk(this, "whimper", 1);
        // After a long while he finds his legs again and runs.
        if (Ticks > 60 * 45) Turn(Mode.Flee);
    }

    // ---- What happens to him

    public void Stagger(Vector3 from, float scare)
    {
        if (!Free) return;
        bool runs = Mode is Mode.Flee or Mode.Cower;
        if (!runs) Turn(Mode.Stagger);
        _aims = 0;
        var away = Unit(Flat(Feet - from), Scale(Ahead, -1));
        Speed = 0;
        Slide(Scale(away, 9));
        game.Talk(this, "grunt", 3);
        Scare(scare, from);
    }

    /// <summary>His light goes out. A better lantern survives the first blow.</summary>
    public void Smash()
    {
        if (!Lit || --LampLeft > 0) return;
        Lit = false;
        LampOut = game.Tick;
        game.Say("shatter", "lantern", Lamp);
    }

    public void Take()
    {
        Turn(Mode.Taken);
        _aims = 0;
        Speed = 0;
        if (HasHeart) game.LoseHeart(this);
    }

    public void Die()
    {
        Turn(Mode.Dead);
        game.Done(this);
        Lit = false;
        Speed = 0;
        if (HasHeart) game.LoseHeart(this);
    }

    // ---- Legs

    private static Vector3 Stand(Vector3 at) => Mesh.Nearest(at with { Y = Floor(at) }, 3, out var on) ? on : at with { Y = Floor(at) };

    /// <summary>Go to a place, through doors if there are any on the way. Returns whether he is there.</summary>
    private bool Walk(Vector3 to, float speed)
    {
        if (_path == null || Length(_goalOf - to) > .5f && game.Tick >= _planTick || game.Tick >= _planTick + 60)
        {
            _path = Mesh.FindPath(Feet, to);
            (_next, _planTick, _goalOf) = (1, game.Tick + 8 + Number, to);
        }
        if (_path == null || _path.Points.Count < 2) { Slow(); return true; }
        while (_next < _path.Points.Count - 1 && (Length(Flat(_path.Points[_next] - Feet)) < .05f || Mesh.Walkable(Feet, _path.Points[_next + 1]))) _next++;
        var way = Flat(_path.Points[_next] - Feet);
        float far = Length(way), rest = far;
        for (int i = _next + 1; i < _path.Points.Count; i++) rest += Length(_path.Points[i] - _path.Points[i - 1]);
        if (rest < .22f) { Slow(); _path = null; return true; }
        way = Unit(way, Ahead);
        foreach (var door in game.Doors)
        {
            if (!door.Blocks || door.Front && Feet.Z < 7) continue;
            var middle = door.Middle - Feet;
            if (MathF.Abs(door.Hole.Bottom - Feet.Y) > .8f || Length(Flat(middle)) > 1.2f || Dot(Unit(Flat(middle), way), way) < .3f) continue;
            if (House.Ray(Feet + new Vector3(0, .6f, 0), Scale(way, 1.4f), door.Closed.Min, door.Closed.Max) > 1) continue;
            Rattle(door);
            return false;
        }
        // Make room for the others.
        foreach (var other in game.Men)
        {
            if (other == this || !other.Free) continue;
            var apart = Flat(Feet - other.Feet);
            float d = Length(apart);
            if (d < .75f && MathF.Abs(Feet.Y - other.Feet.Y) < 1) way = Unit(way + Scale(Unit(apart, Side), (.75f - d) * 1.6f), way);
        }
        Ahead = Unit(Lerp(Ahead, way, speed > 3 ? .2f : .11f) + Scale(Side, .001f), way);
        speed = MathF.Min(speed * MathF.Max(.2f, Dot(Ahead, way)), .5f + rest * 3);
        Speed += Math.Clamp(speed - Speed, -.3f, .1f);
        Slide(Scale(way, MathF.Min(Speed, MathF.Max(.3f, far / ProjectGame.Dt))));
        return false;
    }
    private Vector3 _goalOf;

    private void Slide(Vector3 velocity)
    {
        var was = Feet;
        Feet = Mesh.Slide(Feet, new(velocity.X * ProjectGame.Dt, velocity.Z * ProjectGame.Dt));
        float moved = Length(Flat(Feet - was)) / ProjectGame.Dt;
        if (moved > 8) return;
        float last = _stride;
        _stride += moved * ProjectGame.Dt / (moved > 3 ? 1.15f : .72f);
        if ((int)_stride != (int)last) game.Say(moved > 3 ? "mrun" : "mstep", Who.Name, Feet, Carpets.On(Feet) ? "carpet" : Room is Zone.Hall or Zone.Kitchen or Zone.Outside && Feet.Y < .1f ? "stone" : "wood");
        Moved = moved;
    }
    private float _stride;
    /// <summary>How fast his feet really went, for the picture.</summary>
    public float Moved { get; private set; }

    private void Slow()
    {
        Speed *= .8f;
        if (Speed > .08f) Slide(Scale(Ahead, Speed)); else (Speed, Moved) = (0, 0);
    }

    private void Face(Vector3 to, float rate)
    {
        var way = Flat(to - Feet);
        if (Length(way) > .15f) Ahead = Unit(Lerp(Ahead, Unit(way, Ahead), rate) + Scale(Side, .001f), Ahead);
    }

    public JsonObject State => new()
    {
        ["name"] = Who.Name, ["mode"] = Mode.ToString().ToLowerInvariant(), ["at"] = new JsonArray(Math.Round(Feet.X, 2), Math.Round(Feet.Y, 2), Math.Round(Feet.Z, 2)), ["room"] = House.Title(Room),
        ["fear"] = Math.Round(Fear, 2), ["sight"] = Math.Round(Sight, 2), ["knows"] = Knows, ["lantern"] = Lit, ["task"] = _task?.Kind ?? "none"
    };
}
