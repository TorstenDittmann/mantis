using System.Numerics;
using System.Text.Json.Nodes;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;
using static MantisProject.Exact;

namespace MantisProject;

internal enum Phase { Ride, Play, Leave, Over }
internal enum Aim { Nothing, Rock, Hard, Cluster, Heart, Box, Lever, Loose }

/// <summary>
/// Deepglow. A lift has stopped at the bottom of a cave, and three glowing hearts can carry it up again. All of the ground
/// can be dug, and what the pick takes away can be put down somewhere else.
/// </summary>
public sealed partial class ProjectGame : CommandGame, IProfileGame
{
    internal const int RideTicks = 600, LeaveTicks = 560, FuseTicks = 165, SwingTicks = 27, BlowAt = 10, MostRock = 40, MostSticks = 5;
    internal const float EyeHeight = 1.48f, Reach = 2.9f, FillReach = 4.4f, Bite = .74f, Blast = 2.7f, RideFrom = 33;
    private const int Static = 0, Chips = 1, Props = 2, Shards = 3;
    private const float Walk = 3.3f, Run = 5.4f;
    internal static readonly Vector3 Lamp = new(0, 1.35f, 1.55f), Box = new(-3.1f, 0, -1.7f);

    private static readonly CapsuleSettings Body = new()
    {
        Radius = .3f, Height = 1.6f, MaxSlope = 1.25f, Density = 60,
        Climb = new() { StepHeight = .52f, JumpSpeed = 4.7f, MantleHeight = 1, ShoulderHeight = 1.2f, Acceleration = 26 }
    };

    private readonly GameClock _clock = new();
    private readonly CameraShake _shake = new();
    private RigidWorld _world = null!;
    private Buoyancy _floats = null!;
    private CharacterCapsule _player = null!;
    private SeededRandom _dice = null!;
    private readonly List<Cluster> _clusters = [];
    private readonly Dictionary<int, Cluster> _byBody = [];
    private readonly List<Bit> _bits = [];
    private readonly List<Stick> _sticks = [];
    private readonly List<Loose> _loose = [];
    private readonly List<Mark> _marks = [];
    private List<GroundChunk> _queue = [];
    private int _queued, _groundBody, _deck;
    private Phase _phase;
    private int _since, _swing = -1, _swings, _light, _streak, _streakAt, _dynamite, _playTicks, _best, _bestLight, _throwAt = -99, _fillAt = -99, _landed, _placedAt, _blasts;
    private float _rock, _vein, _dug, _step, _fall, _eyeOffset;
    private double _yaw, _pitch, _yawBefore, _pitchBefore;
    private Vector2 _lag, _lagBefore;
    private int _markId;
    private Vector3 _feetBefore, _feet;
    private float _deckBefore, _deckY, _bobBefore, _bob, _eyeBefore, _fallBefore;
    private bool _record;

    public override string Title => "Deepglow";
    public GameProfile Profile { get; } = new("mantis-deepglow", version: 1);
    public override bool SupportsViewSwitch => false;
    public override bool Fullscreen => true;
    public override string ActionLabel => "Dig";
    public override bool IsComplete => !Profile.Enabled && _phase == Phase.Over && Since >= LeaveTicks + 90;
    public override bool Succeeded => IsComplete;
    /// <summary>The run of <see cref="Pilot"/>. A player who opens the game should not wait until it has been played.</summary>
    public override Replay<PlayerCommand> CommandReplay => Profile.Enabled ? None : Pilot.Recorded;
    private static readonly Replay<PlayerCommand> None = new([]);
    public override CommandBindings Bindings { get; } = CommandBindings.Create(CommandBindings.Default.Map.Where(p => p.Key is not ("KeyQ" or "KeyE" or "KeyF"))
        .Append(new("KeyE", "Interact")).Append(new("KeyF", "Interact")).Append(new("KeyQ", "Use")));

    internal GameClock Clock => _clock;
    internal CameraShake Shaking => _shake;
    internal SculptedGround Ground { get; private set; } = null!;
    internal RigidWorld World => _world;
    internal Water Lake { get; private set; } = null!;
    internal Phase Now => _phase;
    internal int Since => Tick - _since;
    internal Heart[] Hearts { get; private set; } = [];
    internal IReadOnlyList<Cluster> Clusters => _clusters;
    internal IReadOnlyList<Bit> Bits => _bits;
    internal IReadOnlyList<Stick> Sticks => _sticks;
    internal IReadOnlyList<Loose> LooseThings => _loose;
    internal IReadOnlyList<Mark> Marks => _marks;
    internal int GroundBody => _groundBody;
    internal Aim Aimed { get; private set; }
    internal Vector3 AimedAt { get; private set; }
    internal Vector3 AimedOut { get; private set; }
    internal int Light => _light;
    internal int Streak => _streak;
    internal int StreakAt => _streakAt;
    internal float RockHeld => _rock;
    internal int Dynamite => _dynamite;
    internal int PlayTicks => _playTicks;
    internal float Dug => _dug;
    internal int Best => _best;
    internal int BestLight => _bestLight;
    internal bool Record => _record;
    internal int Swing => _swing;
    internal int Swings => _swings;
    internal int ThrowAt => _throwAt;
    internal int FillAt => _fillAt;
    internal int Carried => Hearts.Count(h => h.State == HeartState.Carried);
    internal int Placed => Hearts.Count(h => h.State == HeartState.Placed);
    internal bool Grounded => _player.Grounded;
    internal bool StillLoading => _queued < _queue.Count;
    internal Vector3 Feet => _player.Feet;
    internal Vector3 Eye => _player.Feet + new Vector3(0, EyeHeight + _eyeOffset, 0);
    internal double Yaw => _yaw;
    internal double Pitch => _pitch;
    internal int Run_ { get; private set; }
    internal float DeckAt(float blend) => float.Lerp(_deckBefore, _deckY, blend);

    protected override void OnReset()
    {
        _best = Math.Max(0, (int?)Profile.Current?.Data["best"] ?? 0);
        _bestLight = Math.Max(0, (int?)Profile.Current?.Data["light"] ?? 0);
        Begin(false);
    }

    private void Begin(bool again)
    {
        _clock.Reset();
        _shake.Clear();
        _dice = new(Seed, 7);
        _world = new() { AngularDamping = .3f, SleepVelocity = .08f };
        _world.SetLayersMeet(Chips, Chips, false);
        _world.SetLayersMeet(Chips, Shards, false);
        _world.SetLayersMeet(Shards, Shards, false);
        Ground = new(Cave.Shape, Cave.Cell, 6000, 3000);
        _groundBody = _world.AddGround(Ground, friction: .8f);
        Lake = new(Cave.Water, bed: new WaterBed(new(Cave.Lake.X - 20, Cave.Lake.Z - 20), 40, Cave.LakeBed, 128).Basin(new(Cave.Lake.X, Cave.Lake.Z), Cave.Water)) { Ripples = new(112, .25f) { Focus = new(Cave.Lake.X, Cave.Lake.Z) } };
        _floats = new(_world, Lake);
        _clusters.Clear();
        _byBody.Clear();
        _bits.Clear();
        _sticks.Clear();
        _loose.Clear();
        _marks.Clear();
        foreach (var s in Cave.Sprouts)
        {
            var from = s.At - Scale(s.Out, .1f);
            int body = _world.Add(RigidMotion.Static, [RigidShape.Capsule(.32f * s.Size, .3f * s.Size, Scale(s.Out, .3f * s.Size), Between(Vector3.UnitY, s.Out))], from);
            var cluster = new Cluster(s, body);
            _clusters.Add(cluster);
            _byBody[body] = cluster;
        }
        Hearts = [.. Cave.Hearts.Select(h => new Heart(h))];
        // The lift: a deck that moves, with a low rail behind it.
        _deck = _world.Add(RigidMotion.Kinematic, [RigidShape.Box(new(1.75f, .06f, 1.75f), new(0, -.06f, 0)), .. Works.Rails.Select(r => RigidShape.Box(r.Half, r.At))], new(0, RideFrom, 0), friction: .9f);
        foreach (var box in Works.Solids) _world.Add(RigidMotion.Static, [RigidShape.Box(box.Half)], box.At, box.Turn, friction: .7f);
        foreach (var (model, at, turn) in Works.Loose)
        {
            var prop = Works.Models[model];
            float density = 55;
            var shape = model == "crate" ? RigidShape.Box(prop.Half, density: density) : RigidShape.Cylinder(prop.Half.Y, prop.Half.X, density: density);
            int body = _world.Add(RigidMotion.Dynamic, [shape], at + new Vector3(0, prop.Half.Y + .02f, 0), Turn(Vector3.UnitY, turn), friction: .6f, layer: Props);
            _loose.Add(new(model, body, prop.Middle));
        }
        (_light, _streak, _streakAt, _dynamite, _playTicks, _rock, _vein, _dug, _step, _swing, _swings, _throwAt, _fillAt, _landed, _placedAt, _blasts) = (0, 0, 0, 3, 0, 0, 0, 0, 0, -1, 0, -99, -99, 0, 0, 0);
        (_yaw, _pitch, _fall, _eyeOffset, _eyeBefore, _bob, _bobBefore, _record) = (0, -.05, 0, 0, 0, 0, 0, false);
        _player = new(_world, new(0, RideFrom + .02f, .2f), Body) { Filter = new() { Layers = ~RigidFilter.Only(Chips, Shards) } };
        (_deckY, _deckBefore) = (RideFrom, RideFrom);
        _feet = _feetBefore = _player.Feet;
        (_phase, _since) = (Phase.Ride, Tick);
        foreach (var thing in _loose) Follow(thing);
        Plan();
        // Enough to stand in for the first moment.
        while (_queued < _queue.Count && Far(_queue[_queued]) < 5) Ground.Load(_queue[_queued++]);
        if (again) Emit(new("started", "run"));
        Run_++;
        (_yawBefore, _pitchBefore, _lag, _lagBefore, _fallBefore) = (_yaw, _pitch, default, default, 0);
    }

    private static float Far(GroundChunk chunk) => new Vector2((chunk.X + .5f) * 16 * Cave.Cell, (chunk.Z + .5f) * 16 * Cave.Cell).Length();

    /// <summary>All of the cave, in the order in which the player can come to see it.</summary>
    private void Plan()
    {
        if (_queue.Count == 0)
        {
            var (min, max) = (new Vector3(-54, -21, -98), new Vector3(42, 40, 8));
            GroundChunk a = Ground.ChunkAt(min), b = Ground.ChunkAt(max);
            for (int z = a.Z; z <= b.Z; z++)
                for (int y = a.Y; y <= b.Y; y++)
                    for (int x = a.X; x <= b.X; x++) _queue.Add(new(x, y, z));
            static float Order(GroundChunk c)
            {
                float wide = 16 * Cave.Cell, x = (c.X + .5f) * wide, y = (c.Y + .5f) * wide, z = (c.Z + .5f) * wide;
                float shaft = MathF.Sqrt(x * x + z * z);
                return shaft < 5 ? -100 + shaft : MathF.Sqrt(x * x + (y - 1) * (y - 1) + (z + 6) * (z + 6));
            }
            _queue = [.. _queue.OrderBy(Order).ThenBy(c => c.X).ThenBy(c => c.Y).ThenBy(c => c.Z)];
        }
        _queued = 0;
    }

    /// <summary>Make some more of the cave. Solid rock costs next to nothing, so only chunks near a wall count.</summary>
    private void Load(int most)
    {
        float reach = 16 * Cave.Cell * .87f + 1.5f;
        for (int work = 0; work < most * 40 && _queued < _queue.Count; _queued++)
        {
            var chunk = _queue[_queued];
            work += MathF.Abs(Cave.Shape.Distance(new((chunk.X + .5f) * 16 * Cave.Cell, (chunk.Y + .5f) * 16 * Cave.Cell, (chunk.Z + .5f) * 16 * Cave.Cell))) < reach ? 40 : 1;
            Ground.Load(chunk);
        }
    }

    protected override void OnCommand(PlayerCommand input)
    {
        _clock.Advance();
        Audio.Speed = _clock.SoundSpeed;
        _heard.Clear();
        if (_phase == Phase.Over && Since > 90 && (input.Pressed & (PlayerButtons.Fire | PlayerButtons.Interact | PlayerButtons.Jump)) != 0) { Begin(true); Listen(); return; }
        (_yawBefore, _pitchBefore) = (_yaw, _pitch);
        _yaw = input.AbsoluteLook ? input.LookX : _yaw + input.LookX;
        // An absolute heading can cross ±pi. Use the same short turn for
        // the interpolated view and the sideways drag of the pick.
        if (input.AbsoluteLook) _yawBefore = _yaw - Math.IEEERemainder(_yaw - _yawBefore, Math.Tau);
        _pitch = Math.Clamp(input.AbsoluteLook ? input.LookY : _pitch + input.LookY, -1.45, 1.45);
        _lagBefore = _lag;
        _lag = new(Math.Clamp(_lag.X * .84f + (float)(_yaw - _yawBefore) * .35f, -.16f, .16f), Math.Clamp(_lag.Y * .84f + (float)(_pitch - _pitchBefore) * .35f, -.16f, .16f));
        Load(_phase == Phase.Ride ? 1 : 2);
        // A hit stop holds the current pose instead of repeating the previous footstep.
        _feetBefore = _feet;
        _bobBefore = _bob;
        _eyeBefore = _eyeOffset;
        _fallBefore = _fall;
        for (int i = 0; i < _clock.Ticks; i++) Step(input);
        Look();
        Listen();
    }

    private void Step(PlayerCommand input)
    {
        if (_phase == Phase.Play) _playTicks++;
        Lift();
        Move(input);
        if (_phase is Phase.Play) Act(input);
        else _swing = -1;
        Fuses();
        Lake.Step();
        _floats.Step();
        _world.Step();
        foreach (var splash in _floats.Splashes)
            if (splash.Radius > .05f) Say("splash", splash.Position, size: splash.Radius * 3);
        foreach (var thing in _loose) Follow(thing);
        Gather();
        Drop();
        Deliver();
        _shake.Tick();
        _feet = _player.Feet;
    }

    // ---- The lift

    /// <summary>How far down the ride is after some ticks, from 0 to 1, with a soft start and end.</summary>
    private static float Travel(float t)
    {
        t = Math.Clamp(t, 0, 1);
        return t * t * t * (t * (t * 6 - 15) + 10);
    }

    private float DeckHeight(int since) => _phase switch
    {
        Phase.Ride => RideFrom + (Cave.Deck - RideFrom) * Travel(since / (float)RideTicks),
        Phase.Leave or Phase.Over => Cave.Deck + (RideFrom + 4 - Cave.Deck) * Travel((since - 50) / (float)LeaveTicks),
        _ => Cave.Deck
    };

    private void Lift()
    {
        _deckBefore = _deckY;
        _deckY = _world[_deck].Position.Y;
        float goal = DeckHeight(Since + 1);
        _world.SetVelocity(_deck, new(0, (goal - _deckY) * TicksPerSecond, 0));
        if (_phase == Phase.Ride && Since >= RideTicks)
        {
            Enter(Phase.Play);
            Say("arrive", new(0, .5f, 0));
        }
        if (_phase == Phase.Leave && Since >= LeaveTicks - 60)
        {
            Enter(Phase.Over, keep: true);
            Finish();
        }
    }

    private void Enter(Phase phase, bool keep = false)
    {
        _phase = phase;
        if (!keep) _since = Tick;
        Emit(new("phase", phase.ToString().ToLowerInvariant()));
    }

    private void Finish()
    {
        _record = _best == 0 || _playTicks < _best;
        _best = _record ? _playTicks : _best;
        _bestLight = Math.Max(_bestLight, _light);
        if (Profile.Enabled) Profile.SaveInBackground(new JsonObject { ["best"] = _best, ["light"] = _bestLight });
        Emit(new("complete", "lift"));
    }

    // ---- The body

    private void Move(PlayerCommand input)
    {
        var (s, c) = SinCos(_yaw);
        float x = (float)input.MoveX, y = (float)input.MoveY, length = MathF.Sqrt(x * x + y * y);
        bool wades = _player.Feet.Y < Cave.Water - .12f;
        float speed = ((input.Held & PlayerButtons.Sprint) != 0 && y > .3f ? Run : Walk) * (wades ? .62f : 1) / MathF.Max(1, length);
        var wish = new Vector2((s * y + c * x) * speed, (-c * y + s * x) * speed);
        // Nobody walks off the moving lift.
        if (_phase != Phase.Play)
        {
            float px = _player.Feet.X, pz = _player.Feet.Z, away = MathF.Sqrt(px * px + pz * pz);
            if (away > 1.15f && wish.X * px + wish.Y * pz > 0) wish = default;
        }
        bool was = _player.Grounded;
        float falling = _player.Velocity.Y;
        var step = _player.Move(new(wish, (input.Pressed & PlayerButtons.Jump) != 0));
        if (!was && _player.Grounded)
        {
            float hard = MathF.Max(0, -falling);
            if (hard > 3)
            {
                _fall = MathF.Min(.34f, hard * .032f);
                Say(wades ? "splash" : "land", _player.Feet, size: hard);
                if (hard > 9) _shake.Add(Shake.Hit, MathF.Min(1, hard / 16));
            }
            _landed = Tick;
        }
        // The eyes glide over steps and dip after a fall.
        float rise = _player.Feet.Y - _feet.Y;
        if (_player.Grounded && MathF.Abs(rise) < .6f && _phase == Phase.Play) _eyeOffset -= rise;
        _eyeOffset = Math.Clamp(_eyeOffset * .82f, -.6f, .6f);
        _fall *= .86f;
        var moved = _player.Velocity;
        float pace = MathF.Sqrt(moved.X * moved.X + moved.Z * moved.Z);
        if (!_player.Grounded || pace < .4f) return;
        float last = _step;
        _step += pace / TicksPerSecond / (pace > 4 ? 1.25f : .86f);
        _bob = _step;
        if ((int)_step != (int)last && wades) Lake.Ripples!.Splash(new(_player.Feet.X, _player.Feet.Z), .3f, .09f);
        if ((int)_step != (int)last) Say(wades ? "splash" : _phase == Phase.Play && Length(_player.Feet with { Y = 0 }) < 1.8f && _player.Feet.Y < .4f ? "deck" : "step", _player.Feet, size: pace > 4 ? 1.3f : .8f);
    }

    /// <summary>What the player looks at.</summary>
    private void Look()
    {
        var eye = Eye;
        var along = Direction(_yaw, _pitch);
        Aimed = Aim.Nothing;
        AimedAt = eye + Scale(along, FillReach);
        AimedOut = Scale(along, -1);
        if (_phase != Phase.Play) return;
        float near = FillReach;
        if (_world.CastRay(eye, eye + Scale(along, FillReach), out var hit, new RigidFilter { Layers = ~RigidFilter.Only(Chips, Shards) }))
        {
            near = hit.Fraction * FillReach;
            (AimedAt, AimedOut) = (hit.Point, hit.Normal);
            if (hit.Body == _groundBody)
                Aimed = near > Reach ? Aim.Nothing : Ground.MaterialAt(hit.Point - Scale(hit.Normal, .12f)) is Cave.Hard or Cave.Bed ? Aim.Hard : Aim.Rock;
            else if (near <= Reach && _byBody.ContainsKey(hit.Body)) Aimed = Aim.Cluster;
            else if (near <= Reach && _loose.Any(l => l.Body == hit.Body)) Aimed = Aim.Loose;
        }
        bool Faces(Vector3 at, float reach, float wide)
        {
            var to = at - eye;
            float far = Length(to), ahead = Dot(to, along);
            return far < reach && ahead > 0 && far * far - ahead * ahead < wide * wide && ahead < near + wide;
        }
        foreach (var heart in Hearts)
            if (heart.State == HeartState.Resting && Faces(heart.At, 3.3f, .55f)) (Aimed, AimedAt) = (Aim.Heart, heart.At);
        if (Faces(Box + new Vector3(0, .3f, 0), 3.2f, .6f)) Aimed = Aim.Box;
        if (Placed == 3 && Faces(Lamp + new Vector3(0, .1f, 0), 3.4f, .8f)) Aimed = Aim.Lever;
    }

    // ---- The hands

    private void Act(PlayerCommand input)
    {
        if ((input.Pressed & PlayerButtons.Interact) != 0 || (input.Pressed & PlayerButtons.Fire) != 0 && Aimed is Aim.Heart or Aim.Lever && (input.Pressed & PlayerButtons.Fire) != 0) Use();
        if ((input.Pressed & (PlayerButtons.Use | PlayerButtons.Reload)) != 0) Throw();
        bool digs = (input.Held & PlayerButtons.Fire) != 0;
        if (_swing < 0 && digs && Tick - _throwAt > 20) { _swing = 0; _swings++; Say("swing", Eye); }
        else if (_swing >= 0 && ++_swing >= SwingTicks) _swing = digs ? 0 : -1;
        if (_swing == 0 && digs && Tick != 0) _swings += _swings == 0 ? 1 : 0;
        if (_swing == BlowAt) Strike();
        if (_swing == SwingTicks - 1 && digs) { _swings++; Say("swing", Eye); }
        if ((input.Held & PlayerButtons.Aim) != 0 && Tick - _fillAt >= 15 && _swing < 0) Put();
    }

    private void Use()
    {
        switch (Aimed)
        {
            case Aim.Heart:
                foreach (var heart in Hearts)
                    if (heart.State == HeartState.Resting && heart.At == AimedAt)
                    {
                        (heart.State, heart.Since) = (HeartState.Carried, Tick);
                        Say("heart", heart.At);
                        Mark("heart", heart.At, Vector3.UnitY, 1, Hue.Amber);
                    }
                break;
            case Aim.Box when _dynamite < MostSticks:
                _dynamite = MostSticks;
                Say("box", Box);
                break;
            case Aim.Lever:
                Enter(Phase.Leave);
                Say("lever", Lamp);
                break;
        }
    }

    private void Strike()
    {
        Look();
        var along = Direction(_yaw, _pitch);
        if (!_world.CastRay(Eye, Eye + Scale(along, Reach), out var hit, new RigidFilter { Layers = ~RigidFilter.Only(Chips) })) return;
        if (_byBody.TryGetValue(hit.Body, out var cluster))
        {
            cluster.Cracks++;
            cluster.StruckAt = Tick;
            _shake.Add(Shake.Hit, .4f, Scale(along, .03f));
            _clock.HitStop(cluster.Cracks >= cluster.Strength ? 5 : 3);
            Say("ring", hit.Point, size: cluster.Sprout.Size, id: cluster.Cracks);
            Mark("ring", hit.Point, hit.Normal, cluster.Sprout.Size, cluster.Sprout.Hue);
            if (cluster.Cracks >= cluster.Strength) Shatter(cluster, along);
            return;
        }
        if (hit.Body != _groundBody)
        {
            if (_world[hit.Body].Motion == RigidMotion.Dynamic) _world.ApplyImpulse(hit.Body, Scale(along, _world[hit.Body].Mass * 1.6f), hit.Point);
            Say("knock", hit.Point);
            _shake.Add(Shake.Hit, .25f);
            return;
        }
        byte material = Ground.MaterialAt(hit.Point - Scale(hit.Normal, .12f)) ?? Cave.Rock;
        if (material is Cave.Hard or Cave.Bed)
        {
            _shake.Add(Shake.Hit, .45f);
            Say("clink", hit.Point);
            Mark("clink", hit.Point, hit.Normal, 1, Hue.Blue, material);
            return;
        }
        var brush = Sculpture.Sphere(Bite).Rough(.2f, .75f, 2, (uint)(_swings * 7919 + 3)).Move(hit.Point + Scale(along, .16f));
        float found = Cut(brush, Bite, false);
        _shake.Add(Shake.Hit, .3f, Scale(along, .02f));
        if (material == Cave.Vein) _clock.HitStop(2);
        Say(material == Cave.Vein ? "vein" : "dig", hit.Point);
        Mark(material == Cave.Vein ? "vein" : "dig", hit.Point, hit.Normal, 1, Hue.Amber, material);
        for (int i = 0; i < 4 + _dice.Next(3); i++) Chip(hit.Point + Scale(hit.Normal, .15f), hit.Normal, .05f + .1f * _dice.Value(), 2.6f);
        if (found > 0) Embers(hit.Point + Scale(hit.Normal, .3f), hit.Normal, found);
    }

    /// <summary>Take ground away. Returns how much of it was vein.</summary>
    private float Cut(Sculpture brush, float radius, bool blast)
    {
        var dig = Ground.Dig(brush, blast ? .5f : .22f, blast ? static m => m != Cave.Bed : static m => m is not (Cave.Bed or Cave.Hard));
        if (dig.Samples == 0) return 0;
        // Pale stone shows wherever the skin of the cave is gone.
        Ground.Paint(Cave.Inside(brush.Grow(Cave.Cell * 1.05f)));
        var (min, max) = (dig.Bounds.Min - new Vector3(.4f), dig.Bounds.Max + new Vector3(.4f));
        _dug += dig.Removed;
        // A blast turns most of it to dust.
        _rock = MathF.Min(MostRock, _rock + dig.Removed * (blast ? .15f : 1));
        foreach (var cluster in _clusters)
        {
            var root = cluster.Sprout.At;
            if (cluster.Broken || root.X < min.X || root.Y < min.Y || root.Z < min.Z || root.X > max.X || root.Y > max.Y || root.Z > max.Z) continue;
            if (Ground.Distance(root - Scale(cluster.Sprout.Out, .2f)) > .12f) Shatter(cluster, cluster.Sprout.Out);
        }
        foreach (var thing in _loose) _world.ApplyImpulse(thing.Body, new(0, .01f, 0));
        return dig.Of(Cave.Vein);
    }

    private void Put()
    {
        _fillAt = Tick;
        var eye = Eye;
        var along = Direction(_yaw, _pitch);
        if (_rock < .4f) { Say("empty", eye); return; }
        if (!Ground.Raycast(eye, along, FillReach, out var hit)) return;
        bool floor = hit.Normal.Y > .5f;
        var at = hit.Position + (floor ? new Vector3(0, .13f, 0) : Scale(hit.Normal, .18f));
        var feet = _player.Feet;
        float dx = at.X - feet.X, dz = at.Z - feet.Z;
        // Rock under the feet lifts the player, so a tower grows out of any pit. Rock never goes into the body.
        bool under = dx * dx + dz * dz < 1.2f && at.Y + .5f > feet.Y - .05f && at.Y - .6f < feet.Y + 1.7f;
        if (under && (!floor || at.Y > feet.Y + .6f || !_player.Fits(feet + new Vector3(0, .75f, 0)))) return;
        var brush = (floor ? Sculpture.Cylinder(.78f, .74f, .25f) : Sculpture.Sphere(.58f)).Rough(.1f, .6f, 2, (uint)(Tick + 5)).Move(at).As(Cave.Rubble);
        var fill = Ground.Fill(brush, .25f);
        if (fill.Samples == 0) return;
        _rock = MathF.Max(0, _rock - MathF.Max(.3f, fill.Added));
        for (int i = 0; under && i < 14 && !_player.Fits(_player.Feet); i++) _player.Place(_player.Feet + new Vector3(0, .06f, 0));
        Say("put", at);
        Mark("put", at, hit.Normal, 1, Hue.Blue);
    }

    private void Throw()
    {
        if (Tick - _throwAt < 30) return;
        if (_dynamite == 0) { Say("empty", Eye); return; }
        _dynamite--;
        _throwAt = Tick;
        var along = Direction(_yaw, _pitch);
        var from = Eye + Scale(along, .45f) - new Vector3(0, .12f, 0);
        int body = _world.Add(RigidMotion.Dynamic, [RigidShape.Capsule(.1f, .045f, density: 80)], from, Turn(Vector3.UnitZ, 1.2), friction: .9f, restitution: .15f, layer: Props);
        _world.SetVelocity(body, Scale(along, 9.5f) + new Vector3(0, 2, 0) + Scale(_player.Velocity, .6f), new(-5 * along.Z, 2, 5 * along.X));
        var stick = new Stick { Body = body, Born = Tick, Now = from, Before = from };
        _sticks.Add(stick);
        Say("light", from);
    }

    private void Fuses()
    {
        for (int i = _sticks.Count - 1; i >= 0; i--)
        {
            var stick = _sticks[i];
            var state = _world[stick.Body];
            (stick.Before, stick.TurnBefore, stick.Now, stick.Turn) = (stick.Now, stick.Turn, state.Position, state.Orientation);
            // The wrap is sticky, so it stays about where it lands.
            if (Ground.Distance(stick.Now) < .13f) _world.SetVelocity(stick.Body, Scale(state.Velocity, .82f), Scale(state.AngularVelocity, .8f));
            if (Tick - stick.Born < FuseTicks) continue;
            _sticks.RemoveAt(i);
            _world.Remove(stick.Body);
            Explode(stick.Now);
        }
    }

    private void Explode(Vector3 at)
    {
        _blasts++;
        float found = Cut(Sculpture.Sphere(Blast).Rough(.7f, 1.7f, 3, (uint)(_blasts * 31 + 9)).Move(at), Blast, true);
        foreach (var cluster in _clusters)
            if (!cluster.Broken && Length(cluster.Sprout.At - at) < Blast + 1.1f) Shatter(cluster, Scale(cluster.Sprout.At - at, 1 / MathF.Max(.3f, Length(cluster.Sprout.At - at))));
        foreach (int body in (ReadOnlySpan<int>)[.. _loose.Select(l => l.Body), .. _bits.Where(b => b.FlyAt < 0).Select(b => b.Body), .. _sticks.Select(s => s.Body)])
        {
            var state = _world[body];
            var away = state.Position - at;
            float far = Length(away);
            if (far > 8) continue;
            float push = 11 * (1 - far / 8);
            _world.ApplyImpulse(body, Scale(away, state.Mass * push / MathF.Max(.4f, far)) + new Vector3(0, state.Mass * push * .35f, 0), state.Position + new Vector3(.05f, 0, .03f));
        }
        for (int i = 0; i < 26; i++)
        {
            var way = _dice.Direction();
            if (way.Y < 0) way = way with { Y = -way.Y };
            Chip(at + Scale(way, 1.1f), way, .1f + .26f * _dice.Value() * _dice.Value(), 8);
        }
        if (found > 0) Embers(at, Vector3.UnitY, found);
        float distance = Length(at - Eye);
        _shake.Add(Shake.Blast, Math.Clamp(1.25f - distance / 26, 0, 1));
        _clock.HitStop(3);
        Say("blast", at, size: distance);
        Mark("blast", at, Vector3.UnitY, Blast, Hue.Amber);
    }

    // ---- Pieces

    private void Chip(Vector3 at, Vector3 way, float size, float speed)
    {
        // The oldest chip makes room.
        if (_bits.Count(b => b.Kind == BitKind.Chip) >= 70) Drop(_bits.First(b => b.Kind == BitKind.Chip));
        Add(new() { Kind = BitKind.Chip, Size = size }, at, way, speed, Chips, new(size * .5f, size * .36f, size * .44f));
    }

    private void Add(Bit bit, Vector3 at, Vector3 way, float speed, int layer, Vector3 half)
    {
        (bit.Born, bit.Seed, bit.Now, bit.Before) = (Tick, _dice.Next(1 << 20), at, at);
        bit.Turn = bit.TurnBefore = Turn(_dice.Direction(), _dice.Range(0, 6));
        bit.Body = _world.Add(RigidMotion.Dynamic, [RigidShape.Box(half, density: 2.4f)], at, bit.Turn, friction: .7f, restitution: .2f, layer: layer);
        var spray = way + _dice.Direction() * .7f;
        _world.SetVelocity(bit.Body, Scale(spray, speed * _dice.Range(.5f, 1.2f)) + new Vector3(0, speed * .3f, 0), _dice.Direction() * 9);
        _bits.Add(bit);
    }

    private void Drop(Bit bit)
    {
        if (bit.FlyAt < 0) _world.Remove(bit.Body);
        _bits.Remove(bit);
    }

    private void Shatter(Cluster cluster, Vector3 way)
    {
        cluster.BrokenAt = Tick;
        _world.Remove(cluster.Body);
        _byBody.Remove(cluster.Body);
        var s = cluster.Sprout;
        int count = 3 + (int)(s.Size * 5);
        for (int i = 0; i < count; i++)
        {
            float size = .1f + .07f * _dice.Value() * MathF.Min(2, s.Size + .6f);
            Add(new() { Kind = BitKind.Shard, Hue = s.Hue, Size = size, Value = s.Hue switch { Hue.Amber => 2, Hue.Violet => 3, _ => 1 } },
                s.At + Scale(s.Out, (.15f + .6f * _dice.Value()) * s.Size) + _dice.InSphere() * (.25f * s.Size), Lerp(s.Out, Scale(way, -1), .3f), 2.4f, Shards, new(size * .35f, size, size * .35f));
        }
        Say("shatter", s.At + Scale(s.Out, .4f * s.Size), size: s.Size);
        Mark("shatter", s.At + Scale(s.Out, .45f * s.Size), s.Out, s.Size, s.Hue);
    }

    private void Embers(Vector3 at, Vector3 way, float found)
    {
        _vein += found;
        for (; _vein > .09f; _vein -= .09f)
            Add(new() { Kind = BitKind.Ember, Hue = Hue.Amber, Size = .09f + .05f * _dice.Value(), Value = 4 }, at + _dice.InSphere() * .2f, way, 2.2f, Shards, new(.06f, .06f, .06f));
    }

    private void Follow(Loose thing)
    {
        var state = _world[thing.Body];
        (thing.Before, thing.TurnBefore) = (thing.Now, thing.Turn);
        (thing.Now, thing.Turn) = (state.Position, state.Orientation);
    }

    /// <summary>Shards near the player come by themselves.</summary>
    private void Gather()
    {
        var chest = _player.Feet + new Vector3(0, .95f, 0);
        for (int i = _bits.Count - 1; i >= 0; i--)
        {
            var bit = _bits[i];
            (bit.Before, bit.TurnBefore) = (bit.Now, bit.Turn);
            int age = Tick - bit.Born;
            if (bit.FlyAt >= 0)
            {
                var to = chest - bit.Now;
                float far = Length(to), speed = MathF.Min(16, 3 + (Tick - bit.FlyAt) * .55f);
                bit.Way = Lerp(bit.Way, Scale(to, speed / MathF.Max(.05f, far)), .3f);
                bit.Now += Scale(bit.Way, 1f / TicksPerSecond);
                if (far > .45f && Tick - bit.FlyAt < 90) continue;
                _bits.RemoveAt(i);
                _light += bit.Value;
                _streak = Tick - _streakAt < 45 ? _streak + 1 : 0;
                _streakAt = Tick;
                Say("collect", chest, id: _streak);
                continue;
            }
            var state = _world[bit.Body];
            (bit.Now, bit.Turn) = (state.Position, state.Orientation);
            if (bit.Kind == BitKind.Chip)
            {
                if (age > 60 * 14 || bit.Now.Y < -30) { Drop(bit); }
                continue;
            }
            if (age > 26 && Length(chest - bit.Now) < 3.1f)
            {
                bit.FlyAt = Tick;
                bit.Way = state.Velocity;
                _world.Remove(bit.Body);
            }
        }
    }

    /// <summary>A heart whose ground is gone falls until it finds some more.</summary>
    private void Drop()
    {
        foreach (var heart in Hearts)
        {
            heart.Before = heart.At;
            if (heart.State != HeartState.Resting) continue;
            if (Ground.Distance(heart.At) < .62f || heart.At.Y < Cave.Water + .4f && Ground.Distance(heart.At) < 1.2f) { heart.Speed = 0; continue; }
            // Only what is below holds it, not a wall at its side.
            if (Ground.Distance(heart.At - new Vector3(0, .5f, 0)) < .3f && heart.Speed == 0) continue;
            heart.Speed = MathF.Min(9, heart.Speed + 9.8f / TicksPerSecond);
            heart.At -= new Vector3(0, heart.Speed / TicksPerSecond, 0);
        }
    }

    /// <summary>Carried hearts go into the lamp of the lift one after another.</summary>
    private void Deliver()
    {
        if (_phase != Phase.Play || Carried == 0 || Length(_player.Feet - (Lamp with { Y = 0 })) > 4 || Tick - _placedAt < 40) return;
        var heart = Hearts.First(h => h.State == HeartState.Carried);
        (heart.State, heart.Since, _placedAt) = (HeartState.Placed, Tick, Tick);
        Say("placed", Lamp, id: Placed);
        Mark("placed", Lamp + new Vector3(0, .3f, 0), Vector3.UnitY, 1, Hue.Amber);
    }

    private void Mark(string kind, Vector3 at, Vector3 way, float size, Hue hue, byte material = 0)
    {
        _marks.Add(new(++_markId, Tick, kind, at, way, size, hue, material));
        if (_marks.Count > 400) _marks.RemoveRange(0, 100);
    }

    internal static Quaternion Between(Vector3 from, Vector3 to)
    {
        float w = 1 + Dot(from, to);
        if (w < 1e-4f) return new(1, 0, 0, 0);
        var c = new Vector3(from.Y * to.Z - from.Z * to.Y, from.Z * to.X - from.X * to.Z, from.X * to.Y - from.Y * to.X);
        float n = 1 / MathF.Sqrt(Dot(c, c) + w * w);
        return new(c.X * n, c.Y * n, c.Z * n, w * n);
    }

    // ---- State

    private static double Q(float v) => Math.Round(v, 3);
    private static JsonArray P(Vector3 v) => new(Q(v.X), Q(v.Y), Q(v.Z));

    public override JsonObject State => new()
    {
        ["phase"] = _phase.ToString().ToLowerInvariant(),
        ["player"] = new JsonObject { ["at"] = P(_player.Feet), ["yaw"] = Math.Round(_yaw, 3), ["pitch"] = Math.Round(_pitch, 3), ["grounded"] = _player.Grounded, ["aims"] = Aimed.ToString().ToLowerInvariant() },
        ["bag"] = new JsonObject { ["light"] = _light, ["rock"] = Q(_rock), ["dynamite"] = _dynamite },
        ["hearts"] = new JsonArray([.. Hearts.Select(h => (JsonNode)h.State.ToString().ToLowerInvariant())]),
        ["crystals"] = new JsonObject { ["broken"] = _clusters.Count(c => c.Broken), ["left"] = _clusters.Count(c => !c.Broken) },
        ["ground"] = new JsonObject { ["dug"] = Q(_dug), ["edited"] = Ground.EditCount, ["loaded"] = _queued },
        ["seconds"] = Math.Round(_playTicks / 60.0, 1),
        ["bodies"] = _world.Digest().ToString("x16")
    };
}
