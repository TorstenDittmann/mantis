using System.Numerics;
using System.Text.Json.Nodes;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;
using static MantisProject.Exact;

namespace MantisProject;

internal enum Phase { Title, Play, Caught, Dead, Escaping, Escaped }

/// <summary>
/// Hush. A dark house, three keys and something on the ceiling. It feels light and it hears, so what the player does to
/// the lamps, the doors and the floor decides who finds whom.
/// </summary>
public sealed partial class ProjectGame : CommandGame
{
    internal const float Dt = 1f / TicksPerSecond;
    private const float Reach = 2.1f, StandHeight = 1.74f, CrouchHeight = .7f, StandEye = 1.62f, CrouchEye = .6f, WalkSpeed = 1.95f, CrouchSpeed = 1.05f, RunSpeed = 4.1f, StepHeight = .28f;
    internal const int LockTicks = 55, WoundTicks = 75 * TicksPerSecond;
    internal static readonly Vector3 Start = new(0, 0, 5.9f);

    private readonly CameraDirector _camera;
    private readonly AudioEnvironment _acoustics;
    private readonly List<PhysicsBox> _solids = [];
    private readonly HashSet<string> _seenHints = [];
    private Random _dice = new(1);
    private CharacterMotor _motor = new(Start, new(.2f, StandHeight / 2, .2f));
    private RigidWorld _world = null!;
    private Phase _phase;
    private int _since, _caught, _closet, _lock, _hidden, _runTicks, _snuffed, _thrown, _wound, _wounds;
    private bool _crouched;
    private Vector3 _shove;
    private double _yaw, _pitch;
    private float _eye, _eyeBefore, _lean, _leanBefore, _height, _step, _exposure, _noise, _speed, _stepBefore, _speedBefore;

    internal Door[] Doors = [];
    internal Lamp[] Lamps = [];
    internal Item[] Items = [];
    internal Key[] Keys = [];
    internal Hunter Hunter = null!;
    internal Storm Storm = null!;
    internal Creature Creature = new();
    internal Item? Held;
    internal Chandelier Chandelier = new();

    public ProjectGame()
    {
        _camera = new(CameraRig.FirstPerson(StandEye) with { FieldOfView = 1.13f, Near = .04f, Far = 260, MinPitch = -1.4f, MaxPitch = 1.4f }, new(Start));
        _acoustics = MakeAcoustics();
    }

    public override string Title => "Hush";
    public override bool SupportsViewSwitch => false;
    public override string ActionLabel => "Use";
    public override bool IsComplete => _phase == Phase.Escaped;
    public override Replay<PlayerCommand> CommandReplay => Pilot.Recorded;

    internal Phase Phase => _phase;
    internal int PhaseTicks => Tick - _since;
    internal Vector3 Feet => _motor.Feet;
    internal bool Crouched => _crouched;
    /// <summary>The wardrobe that the player stands in, or -1.</summary>
    internal int Closet => _closet;
    internal Vector3 Eye => _closet >= 0 ? Furnishing.Closets[_closet].Inside + new Vector3(0, 1.5f, 0) : _motor.Feet with { Y = _height } + new Vector3(0, _eye, 0) + Sideways * _lean;
    internal Vector3 Chest => _closet >= 0 ? Eye : _motor.Feet + new Vector3(0, _crouched ? .4f : 1.15f, 0);
    internal double Yaw => _yaw;
    internal double Pitch => _pitch;
    internal float Exposure => _exposure;
    /// <summary>How far the last sound of the player carried, in meters. It fades.</summary>
    internal float Noise => _noise;
    internal int Found => Keys.Count(k => k.Taken);
    internal int Locks => _lock;
    internal bool Alone => _phase is Phase.Play && _closet < 0;
    internal Random Dice => _dice;
    internal int CaughtTimes => _caught;
    internal int PlayTicks => _runTicks;
    internal int Snuffed => _snuffed;
    internal int Throws => _thrown;
    internal int Wounds => _wounds;
    /// <summary>How badly the player bleeds, from 1 right after the claws to 0 when it is over.</summary>
    internal float Hurt => _wound / (float)WoundTicks;
    internal AudioEnvironment Acoustics => _acoustics;
    private Vector3 Sideways => Direction(_yaw + Math.PI / 2, 0);

    protected override void OnReset()
    {
        _dice = new(7);
        _world = new RigidWorld { AngularDamping = .6f, SleepVelocity = .05f };
        foreach (var box in (ReadOnlySpan<PhysicsBox>)[.. House.Masonry, .. House.Panes, .. House.Slabs, .. House.Rails, .. Furnishing.Solids]) _world.Add(RigidMotion.Static, [RigidShape.Box(box.HalfSize)], box.Center, friction: .7f);
        foreach (ref readonly var ramp in House.Ramps.AsSpan())
        {
            float run = ramp.Max.Y - ramp.Min.Y, slope = ramp.Gradient.Y, long2 = run * MathF.Sqrt(1 + slope * slope) / 2;
            // A flat box under the walkable plane, turned about X.
            float half = MathF.Atan(slope) / 2;
            var (s, c) = SinCos(-half);
            var turn = new Quaternion(s, 0, 0, c);
            var middle = new Vector3((ramp.Min.X + ramp.Max.X) / 2, ramp.BaseHeight + run / 2 * slope, (ramp.Min.Y + ramp.Max.Y) / 2);
            _world.Add(RigidMotion.Static, [RigidShape.Box(new((ramp.Max.X - ramp.Min.X) / 2, .1f, long2))], middle - ramp.Normal * .1f, turn, friction: .9f);
        }
        Doors = Door.All(_world);
        Lamps = [.. Furnishing.Lamps.Select(p => new Lamp(p))];
        Items = [.. Furnishing.Items.Select((p, i) => new Item(p, i, _world))];
        Keys = [new(0, "iron key"), new(1, "brass key"), new(2, "silver key")];
        Chandelier = new();
        Storm = new();
        Hunter = new(this);
        Hunter.Lock(Doors);
        Creature = new();
        _seenHints.Clear();
        _heard.Clear();
        _takes.Reset();
        _beat = _tense = _hunt = _roam = _fear = 0;
        _caught = _lock = _hidden = _runTicks = _snuffed = _thrown = _wound = _wounds = 0;
        _shove = default;
        Signs = default;
        (_line, _lineAt, _firstRun) = ("", -9999, 0);
        Held = null;
        HideKeys(0);
        Place();
        Enter(Phase.Title);
        Listen();
        ResetView();
    }

    private void Enter(Phase phase) => (_phase, _since) = (phase, Tick);

    /// <summary>Put the player on the doormat.</summary>
    private void Place()
    {
        _motor = new(Start, new(.2f, StandHeight / 2, .2f));
        (_crouched, _closet, _yaw, _pitch, _lean, _leanBefore, _step, _exposure, _noise, _speed) = (false, -1, 0, 0, 0, 0, 0, 0, 0, 0);
        (_stepBefore, _speedBefore) = (0, 0);
        _eye = _eyeBefore = StandEye;
        _height = 0;
        _camera.Look(0, 0);
        _camera.Cut(null, new(Start));
        Gather();
    }

    /// <summary>For the checks in Art/rules.cs: stand somewhere, look somewhere.</summary>
    internal void Put(Vector3 feet, double yaw, double pitch = 0)
    {
        Place();
        _motor = new(feet, new(.2f, StandHeight / 2, .2f));
        (_height, _yaw, _pitch) = (feet.Y, yaw, pitch);
    }

    private void HideKeys(int seed)
    {
        for (int i = 0; i < Keys.Length; i++)
        {
            var places = Furnishing.KeyPlaces[i];
            Keys[i].At = places[(seed / (i * 3 + 1) + i) % places.Length];
        }
    }

    protected override void OnCommand(PlayerCommand command)
    {
        if (_phase != Phase.Escaping) _yaw = command.AbsoluteLook ? command.LookX : _yaw + command.LookX * (_phase is Phase.Play ? 1 : 0);
        if (_phase != Phase.Escaping) _pitch = Math.Clamp(command.AbsoluteLook ? command.LookY : _pitch + command.LookY * (_phase is Phase.Play ? 1 : 0), -1.35, 1.35);
        _heard.Clear();
        _eyeBefore = _eye;
        _leanBefore = _lean;
        (_stepBefore, _speedBefore) = (_step, _speed);
        foreach (var item in Items) item.Before = item.Now;
        foreach (var door in Doors) door.Before = door.Open;
        Chandelier.Before = Chandelier.Y;

        Storm.Step(this);
        switch (_phase)
        {
            case Phase.Title:
                Hunter.Rest();
                if ((command.Pressed & (PlayerButtons.Fire | PlayerButtons.Interact | PlayerButtons.Jump)) != 0) Begin();
                break;
            case Phase.Play:
                _runTicks++;
                // It heals only while nothing hunts.
                if (_wound > 0 && Hunter.Mood is not (Mood.Chase or Mood.Seize or Mood.Alert)) _wound--;
                Play(command);
                Hunter.Step();
                break;
            case Phase.Caught:
                Hunter.Step();
                if (PhaseTicks > 150) Enter(Phase.Dead);
                break;
            case Phase.Dead:
                Hunter.Rest();
                if (PhaseTicks > 60 && (command.Pressed & (PlayerButtons.Fire | PlayerButtons.Interact | PlayerButtons.Jump)) != 0 || PhaseTicks > 600) Again();
                break;
            case Phase.Escaping:
                Hunter.Step();
                // The feet carry the player out into the morning.
                _motor.Traverse(new(0, 1.35f), System.Runtime.InteropServices.CollectionsMarshal.AsSpan(_solids), ramps: House.Ramps, stepHeight: StepHeight);
                _yaw += (Math.Round(_yaw / Math.Tau - .5) * Math.Tau + Math.PI - _yaw) * .06;
                _pitch += (.06 - _pitch) * .04;
                Stride(1.35f);
                if (PhaseTicks > 420)
                {
                    Enter(Phase.Escaped);
                    Emit(new("complete", "house"));
                }
                break;
        }
        if (Hunter.Awake) Creature.Tick(Hunter, this);
        Carry();
        _world.Step();
        Follow();
        foreach (var door in Doors) Swing(door);
        Fall();
        foreach (var lamp in Lamps) lamp.Step(Tick);
        Feel();
        Teach();
        Ease();
        _height += (_motor.Feet.Y - _height) * .3f;
        float eye = _crouched ? CrouchEye : StandEye;
        _eye += (eye - _eye) * .16f;
        _camera.Look((float)-_yaw, (float)-_pitch);
        _camera.Tick(new(_motor.Feet with { Y = _height }));
        Listen();
    }

    private void Begin()
    {
        // The moment of the first press decides where the keys lie, so a replay finds them again.
        _dice = new(Tick * 7919 + 13);
        HideKeys(Tick);
        Enter(Phase.Play);
        Say("shut", "front", new(0, 1.2f, 6.9f));
        Hunter.Wake();
    }

    private void Again()
    {
        Place();
        Hunter.Retreat();
        Enter(Phase.Play);
        Say("shut", "front", new(0, 1.2f, 6.9f));
    }

    // ---- The body

    private void Play(PlayerCommand command)
    {
        if (_lock > 0 && Turning) { TurnLock(command); return; }
        if (_closet >= 0)
        {
            _hidden++;
            if ((command.Pressed & (PlayerButtons.Interact | PlayerButtons.Jump)) != 0) LeaveCloset();
            else if ((command.Pressed & PlayerButtons.Fire) != 0) { }
            _noise *= .95f;
            return;
        }
        Walk(command);
        Aimed = Aim();
        if ((command.Pressed & PlayerButtons.Interact) != 0) Interact(Aimed);
        else if ((command.Pressed & PlayerButtons.Reload) != 0) Bolt(Aimed);
        else if ((command.Pressed & PlayerButtons.Fire) != 0 && Held is { } held) Throw(held);
    }

    private void Walk(PlayerCommand command)
    {
        if ((command.Pressed & PlayerButtons.Crouch) != 0)
        {
            if (_crouched && !Fits(StandHeight)) Say("bump", "player", Eye);
            else Crouch(!_crouched);
        }
        bool runs = (command.Held & PlayerButtons.Sprint) != 0 && command.MoveY > .3;
        if (runs && _crouched && Fits(StandHeight)) Crouch(false);
        var (s, c) = SinCos(_yaw);
        float x = (float)command.MoveX, y = (float)command.MoveY, length = MathF.Sqrt(x * x + y * y);
        float speed = (_crouched ? CrouchSpeed : runs ? RunSpeed : WalkSpeed) / MathF.Max(1, length) * (y < 0 ? .8f : 1);
        var feet = _motor.Feet;
        _shove = Scale(_shove, .9f);
        _motor.Traverse(new((s * y + c * x) * speed + _shove.X, (-c * y + s * x) * speed + _shove.Z), Boxes, ramps: House.Ramps, stepHeight: StepHeight, acceleration: _crouched ? 9 : 15);
        var moved = _motor.Feet - feet;
        _speed = MathF.Sqrt(moved.X * moved.X + moved.Z * moved.Z) / Dt;
        Stride(_speed);
        // A lean stops at the wall.
        float lean = (float)command.Lean * .42f;
        if (lean != 0 && !House.Clear(_motor.Feet + new Vector3(0, _eye, 0), _motor.Feet + new Vector3(0, _eye, 0) + Sideways * (lean * 1.5f), Boxes)) lean = 0;
        _lean += (lean - _lean) * .14f;
    }

    private void Crouch(bool down)
    {
        _crouched = down;
        var feet = _motor.Feet;
        _motor = new(feet, new(.2f, (down ? CrouchHeight : StandHeight) / 2, .2f));
        Say("cloth", "player", feet);
    }

    private bool Fits(float height)
    {
        Vector3 min = _motor.Feet + new Vector3(-.2f, .3f, -.2f), max = _motor.Feet + new Vector3(.2f, height, .2f);
        foreach (var box in _solids)
            if (box.Min.X < max.X && box.Max.X > min.X && box.Min.Y < max.Y && box.Max.Y > min.Y && box.Min.Z < max.Z && box.Max.Z > min.Z) return false;
        return true;
    }

    /// <summary>What the feet are on: it decides how loud they are.</summary>
    internal string Floor
    {
        get
        {
            var feet = _motor.Feet;
            foreach (var lamp in Lamps)
                if (lamp.Broken && Vector3.DistanceSquared(lamp.Shards, feet) < .55f) return "glass";
            foreach (var item in Items)
                if (item.Broken && Vector3.DistanceSquared(item.Now.At, feet) < .3f) return "glass";
            return House.At(feet + new Vector3(0, .3f, 0)) switch
            {
                Zone.Outside => "stone", Zone.Kitchen when feet.Y < .1f => "stone",
                Zone.Hall => feet.Y < .1f ? Carpets.On(feet) ? "carpet" : "stone" : Carpets.On(feet) ? "carpet" : "wood",
                _ => Carpets.On(feet) ? "carpet" : "wood"
            };
        }
    }

    private void Stride(float speed)
    {
        if (!_motor.Grounded || speed < .15f) return;
        float last = _step, pace = _crouched ? .62f : speed > 2.6f ? 1.05f : .74f;
        _step += speed * Dt / pace;
        if ((int)_step == (int)last) return;
        string floor = Floor;
        float loud = _crouched ? .8f : speed > 2.6f ? 10.5f : 4.2f;
        loud *= floor switch { "carpet" => .45f, "wood" => 1.1f, "glass" => 1, _ => 1 };
        // Shards crunch under any foot.
        if (floor == "glass") loud = MathF.Max(loud + 1, _crouched ? 3.5f : 8);
        // Old boards give one away now and then.
        if (floor == "wood" && !_crouched && _dice.Next(9) == 0) { Say("creak", "floor", _motor.Feet); loud *= 1.35f; }
        Sound(_motor.Feet, loud, true);
        Say(_crouched ? "creep" : speed > 2.6f ? "run" : "step", "player", _motor.Feet, floor);
    }

    // ---- What it can sense

    /// <summary>Somebody or something made a noise that carries this many meters through open air.</summary>
    internal void Sound(Vector3 at, float carries, bool own = false)
    {
        // Thunder covers everything but the loudest.
        float masked = carries * (1 - .85f * Storm.Rumble);
        if (own) _noise = MathF.Max(_noise, masked);
        if (_phase == Phase.Play) Hunter.Hear(at, masked, own);
    }

    private void Feel()
    {
        _noise *= .955f;
        float light = _closet >= 0 ? .02f : LightAt(Chest);
        if (_closet < 0) light = MathF.Max(light, LightAt(Eye - Sideways * _lean * .2f) * .9f);
        // Low and still is harder to make out.
        if (_crouched) light *= .8f;
        _exposure += (Math.Clamp(light, 0, 1) - _exposure) * (light > _exposure ? .25f : .12f);
    }

    /// <summary>How brightly lamps, the moon and lightning light a place, about 1 next to a lamp.</summary>
    internal float LightAt(Vector3 at)
    {
        float sum = .02f;
        foreach (var lamp in Lamps)
        {
            if (lamp.Glow < .05f) continue;
            var way = lamp.Flame - at;
            float far = Length(way);
            if (far >= lamp.Plan.Reach) continue;
            float edge = 1 - far / lamp.Plan.Reach, share = lamp.Plan.Power * lamp.Glow * edge * edge * 2.6f / (.5f + far * far * .45f);
            if (share > .01f && Sees(at, lamp.Flame + Scale(way, -.15f / MathF.Max(.3f, far)))) sum += share;
        }
        float moon = Storm.Flash > 0 ? 1.2f * Storm.Flash : .3f;
        if (Sees(at, at + Scale(Storm.Light, 40))) sum += moon;
        else if (Storm.Flash > .3f && Lit(at)) sum += .45f * Storm.Flash;
        return sum;
    }

    /// <summary>Rooms with a window are bright for the moment of a lightning.</summary>
    private static bool Lit(Vector3 at) => House.At(at) is not (Zone.Outside or Zone.Kitchen);

    /// <summary>Whether light can pass between two points: past walls, large furniture and closed doors.</summary>
    internal bool Sees(Vector3 from, Vector3 to)
    {
        if (!House.Clear(from, to, House.Masonry) || !House.Clear(from, to, House.Slabs) || !House.Clear(from, to, Furnishing.Shades)) return false;
        foreach (var door in Doors)
            if (door.Open < .35f && !door.Broken && House.Ray(from, to - from, door.Closed.Min, door.Closed.Max) < 1) return false;
        return true;
    }

    // ---- State

    private static double Q(float v) => Math.Round(v, 3);
    private static JsonArray P(Vector3 v) => new(Q(v.X), Q(v.Y), Q(v.Z));

    public override JsonObject State => new()
    {
        ["phase"] = _phase.ToString().ToLowerInvariant(),
        ["player"] = new JsonObject
        {
            ["at"] = P(_motor.Feet), ["yaw"] = Math.Round(_yaw, 3), ["pitch"] = Math.Round(_pitch, 3), ["room"] = House.Title(House.At(_motor.Feet + new Vector3(0, .3f, 0))), ["crouched"] = _crouched,
            ["hidden"] = _closet >= 0, ["exposure"] = Q(_exposure), ["noise"] = Q(_noise), ["holds"] = Held?.Name ?? "nothing", ["aims"] = Aimed.ToString()
        },
        ["keys"] = new JsonObject { ["found"] = Found, ["turned"] = _lock, ["places"] = new JsonArray([.. Keys.Select(k => k.Taken ? null : (JsonNode)P(k.At))]) },
        ["hunter"] = Hunter.State,
        ["doors"] = new JsonObject(Doors.Select(d => KeyValuePair.Create(d.Name, (JsonNode?)(d.Broken ? "broken" : d.Bolted ? "bolted" : d.Open > .5f ? "open" : "closed")))),
        ["lamps"] = new JsonObject(Lamps.Select(l => KeyValuePair.Create(l.Plan.Name, (JsonNode?)(l.Broken ? "broken" : l.Lit ? "lit" : "out")))),
        ["storm"] = new JsonObject { ["flash"] = Q(Storm.Flash), ["rumble"] = Q(Storm.Rumble) },
        ["caught"] = _caught, ["wounds"] = _wounds, ["hurt"] = Q(Hurt), ["seconds"] = Math.Round(_runTicks / 60.0, 1), ["bodies"] = _world.Digest().ToString("x16")
    };
}
