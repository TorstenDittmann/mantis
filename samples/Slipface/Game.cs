using System.Numerics;
using System.Text.Json.Nodes;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;
using static System.MathF;

namespace MantisProject;

/// <summary>
/// The last truck of the year crosses a dune sea, a drying lake and a pass in the snow to a camp. The ground gives way under it: wheels
/// sink in, throw sand and bog down, faces slide, and every rut stays. The driver changes the pressure of the tires and digs.
/// </summary>
public sealed class ProjectGame : CommandGame, ICheckpointableGame
{
    /// <summary>The visit ends this long after the truck has stopped at the camp.</summary>
    private const int Rest = 300;

    public static WeatherTimeline Weather { get; } = new(558, new WeatherKey(0) { Wind = new(1.2f, 6.5f), Gusts = 1 });

    private Terrain _terrain = null!;
    private LooseGround _loose = null!;
    private RigidWorld _world = null!;
    private Vehicle _truck = null!;
    private JointPose[] _before = [];
    private CameraPose _camera, _cameraBefore;
    private float _yaw, _pitch, _throttle, _along;
    private int _idle, _pressure, _pole, _stuck, _parked, _arrived, _shovels, _airborne, _cuts;
    private bool _digging, _bogged;
    private int _started, _advice, _gear;
    private float _revs, _load, _contact, _slip, _shake;
    private View? _view;

    public override string Title => "Slipface";
    public override bool SupportsViewSwitch => false;
    public override string BindingId => "mantis.slipface";
    public override CommandBindings Bindings { get; } = CommandBindings.Default.Remap("KeyF", "KeyE", swap: true);
    public override Replay<PlayerCommand> CommandReplay { get; } = Drive.Record();

    internal Terrain Terrain => _terrain;
    internal LooseGround Loose => _loose;
    internal RigidWorld World => _world;
    internal Vehicle Vehicle => _truck;
    internal Truck.Pressure Pressure => Truck.Pressures[_pressure];
    internal int PressureIndex => _pressure;
    internal int Pole => _pole;
    internal float Throttle => _throttle;
    internal bool Digging => _digging;
    internal bool Bogged => _bogged;
    /// <summary>The farthest place on the way, from 0 at the start to 1 at the camp. The hour follows it, so the light is the same for every driver.</summary>
    internal float Progress => Math.Clamp(_along / Land.Camp, 0, 1);
    internal float Along => _along;
    internal int Arrived => _arrived;
    internal int Started => _started;
    internal int Shovels => _shovels;
    internal Marks Marks { get; } = new();

    /// <summary>What the ear needs: how fast the engine turns and how hard it pulls, how much of the truck's weight the wheels carry, how fast they slip in meters per second and how much the ground shakes the truck.</summary>
    internal float Revs => _revs;
    internal float Load => _load;
    internal float Contact => _contact;
    internal float Slip => _slip;
    internal float Shake => _shake;
    /// <summary>The pole that is closest to the truck.</summary>
    internal int Near => _pole > 0 && (_pole == Land.Poles.Length || _along - Land.Way[Land.Poles[_pole - 1]].Y < Land.Way[Land.Poles[_pole]].Y - _along) ? _pole - 1 : _pole;

    /// <summary>How deep the deepest wheel stands in the ground.</summary>
    internal float Sunk
    {
        get
        {
            float sunk = 0;
            for (int i = 0; i < _truck.WheelCount; i++)
                if (_world[_truck.WheelBody(i)].Position is var p) sunk = MathF.Max(sunk, -_loose.At(p.X, p.Z).Rise);
            return sunk;
        }
    }

    /// <summary>The pressure that rolls best on the ground below: soft on sand and snow, medium on the lake.</summary>
    private int Best => _loose.At(_truck.Body.Position.X, _truck.Body.Position.Z).Material?.Name == "mud" ? 1 : 0;
    internal bool Unfit => _pressure != Best;

    /// <summary>What the driver should know now.</summary>
    internal string? Word => _bogged ? "Bogged down. Ease off, back out with S, or hold E to dig."
        : _digging ? "Digging the wheels free"
        : _advice > 45 && _pressure > Best ? "The tires cut in. Let air out with C."
        : _advice > 45 && _pressure < Best ? "Firm ground. Pump up with SHIFT and go faster."
        : null;
    internal int Cuts => _cuts;

    public override bool IsComplete => _arrived > 0 && Tick >= _arrived + Rest;
    public override bool Succeeded => IsComplete;

    private Vector3 On(Vector2 p, float above = 0) => new(p.X, _loose.Surface.Height(p.X, p.Y) + above, p.Y);

    protected override void OnReset()
    {
        _view?.Dispose();
        _view = null;
        _terrain = new(Land.Height, capacity: 512);
        _terrain.Stream(default, Land.Radius);
        _loose = new(_terrain, Land.Materials, Land.Depth, Land.Material);
        _loose.Stream(default, Land.Fine);
        _world = new();
        _world.AddTerrain(_loose.Surface, 1);
        foreach (var b in Land.Boulders())
            _world.Add(RigidMotion.Static, [RigidShape.Convex(View.Hull(b.Size))], new(b.At.X, _terrain.Height(b.At.X, b.At.Y) + b.Size * .1f, b.At.Y), Turn(b.Turn));
        _world.Add(RigidMotion.Static, [RigidShape.Cylinder(1.2f, 3)], new(View.Ger.X, _terrain.Height(View.Ger.X, View.Ger.Y) + 1, View.Ger.Y));
        _truck = new(_world, Truck.Design, On(default, .95f), Heading(0));
        _pressure = 1;
        Inflate();
        // The first look is at the face of the truck. The camera swings behind it when it leaves.
        (_yaw, _pitch, _throttle, _along) = (2.45f, .06f, 0, 0);
        _idle = _pole = _stuck = _parked = _arrived = _shovels = _airborne = _cuts = 0;
        _digging = _bogged = false;
        _started = _advice = _gear = 0;
        _revs = _load = _contact = _slip = _shake = 0;
        Marks.Clear();
        _before = new JointPose[1 + _truck.WheelCount];
        Remember();
        _camera = _cameraBefore = Chase(1);
    }

    // A turn about Y without functions that differ between machines: the half angle through its tangent.
    private static Quaternion Turn(float half) => Quaternion.Normalize(new(0, half - 3, 0, 1));

    private static Quaternion Heading(float z)
    {
        var ahead = Vector2.Normalize(new(Land.Center(z + 6) - Land.Center(z - 1), 7));
        return Quaternion.Normalize(new(0, ahead.X, 0, 1 + ahead.Y));
    }

    private void Inflate()
    {
        for (int i = 0; i < _truck.WheelCount; i++) _world.SetTread(_truck.WheelBody(i), Pressure.Width);
    }

    protected override void OnCommand(PlayerCommand input)
    {
        Remember();
        var at = _truck.Body.Position;
        _terrain.Stream(new(at.X, at.Z), Land.Radius, maxLoads: 1);
        _loose.Stream(new(at.X, at.Z), Land.Fine, maxLoads: 2);
        Orders(input);
        float speed = _truck.Speed, limit = Truck.Design.TopSpeed * Pressure.Speed;
        // The driver's foot needs a moment, or every start would dig four holes.
        float wish = (float)input.MoveY;
        _throttle = wish * _throttle < 0 || wish == 0 ? 0 : Math.Clamp(wish, _throttle - .06f, _throttle + .022f);
        float pedal = _throttle;
        // The low gear pulls hardest, or a slow truck would never get out of its own hole.
        pedal *= 1 - .3f * Land.Smooth((Abs(speed) - 1) / 5);
        // A governor holds the truck at the speed that its tires stand.
        if (pedal > 0) pedal *= Math.Clamp((limit - speed) / 1.5f, 0, 1);
        bool brake = (input.Held & PlayerButtons.Jump) != 0;
        _truck.Drive(new(pedal, (float)input.MoveX, Brake: _arrived > 0 ? 1 : 0, Handbrake: brake || _arrived > 0));
        _digging = (input.Held & PlayerButtons.Interact) != 0 && Abs(speed) < .7f && _arrived == 0;
        if (_digging && Tick % 12 == 0) Shovel();
        Roll();
        _world.Step();
        _loose.Step(_world);
        Watch();
        Marks.Advance(this);
        _cameraBefore = _camera;
        _camera = Chase(.075f);
    }

    // What the tires lose while they roll: narrow ones plough through loose ground, and flat ones bend on firm ground.
    private void Roll()
    {
        var body = _truck.Body;
        var level = body.Velocity with { Y = 0 };
        float speed = level.Length();
        if (speed < .02f) return;
        float loss = 0;
        for (int i = 0; i < _truck.WheelCount; i++)
        {
            if (_truck.Wheel(i) is not { Grounded: true } wheel) continue;
            var spot = _loose.At(wheel.Point.X, wheel.Point.Z);
            loss += PortableMath.Lerp(Pressure.Firm, spot.Material?.Name switch { "sand" => Pressure.Sand, "mud" => Pressure.Mud, _ => Pressure.Snow }, Math.Clamp(spot.Depth * 3 - spot.Pressed * 2, 0, 1)) / _truck.WheelCount;
        }
        _world.ApplyForce(_truck.Chassis, level * (-loss * _truck.Mass * MathF.Min(1, speed) / speed));
    }

    private void Orders(PlayerCommand input)
    {
        if ((input.Pressed & PlayerButtons.Reload) != 0) Recover();
        int next = _pressure + ((input.Pressed & PlayerButtons.Sprint) != 0 ? 1 : 0) - ((input.Pressed & PlayerButtons.Crouch) != 0 ? 1 : 0);
        next = Math.Clamp(next, 0, Truck.Pressures.Length - 1);
        if (next != _pressure)
        {
            Emit(new(next < _pressure ? "deflated" : "inflated", "tires"));
            _pressure = next;
            Inflate();
        }
        if (input.LookX != 0 || input.LookY != 0) _idle = 0;
        else _idle++;
        if (_started == 0 && (input.MoveY != 0 || input.MoveX != 0)) _started = Tick;
        _advice = Unfit && _started > 0 && _arrived == 0 ? Math.Min(_advice + 1, 90) : 0;
        _yaw += (float)input.LookX;
        _pitch = Math.Clamp(_pitch + (float)input.LookY, -.5f, .9f);
        // Look where the truck goes again when the hand has left the mouse for a while.
        if (_arrived > 0 && _idle > 60) _yaw += .0016f * Land.Smooth((Tick - _arrived - 60) / 120f);
        else if (_idle > 100 && Abs(_truck.Speed) > .3f)
        {
            _yaw -= Floor((_yaw + PI) / Tau) * Tau;
            _yaw *= .965f;
            _pitch *= .965f;
        }
    }

    // Cut a ramp in front of one wheel after the other, throw what is in the way to the side and tread it down.
    private void Shovel()
    {
        var forward = _truck.Forward;
        forward = Vector3.Normalize(forward with { Y = 0 });
        var right = Vector3.Cross(Vector3.UnitY, forward);
        int turn = Tick / 12 % 4;
        var wheel = _world[_truck.WheelBody(turn)].Position;
        float side = turn % 2 == 0 ? 1 : -1, floor = wheel.Y - Truck.Radius;
        for (int i = 0; i < 4; i++)
        {
            float ahead = .45f + .38f * i;
            var spot = wheel + forward * ahead;
            float over = _loose.Surface.Height(spot.X, spot.Z) - floor - .16f * ahead;
            if (over < .02f) continue;
            float volume = _loose.Dig(new(spot.X, spot.Z), .5f, MathF.Min(over, .22f));
            var away = spot + right * side * 1.7f;
            _loose.Pour(new(away.X, away.Z), .55f, volume);
        }
        var heel = wheel + forward * .3f;
        var toe = wheel + forward * 1.9f;
        _loose.Press(heel, toe, .5f, 3000);
        _shovels++;
        Marks.Throw(Tick, wheel + right * side * .5f - Vector3.UnitY * .3f, right * side, _loose.At(wheel.X, wheel.Z).Material?.Name switch { "mud" => Marks.Kind.Mud, "snow" => Marks.Kind.Snow, _ => Marks.Kind.Sand });
        Emit(new("shovel", "truck", _loose.At(wheel.X, wheel.Z).Material?.Name));
    }

    // Back to the last pole, on ground that nobody has torn up.
    private void Recover()
    {
        float z = _pole == 0 ? 0 : Land.Way[Land.Poles[_pole - 1]].Y;
        for (int i = 0; i < 6 && _loose.At(Land.Center(z), z).Pressed > 0; i++) z -= 2;
        _truck.Place(On(new(Land.Center(z), z), 1.05f), Heading(z));
        _stuck = 0;
        _bogged = false;
        Remember();
        _yaw = _pitch = 0;
        _camera = _cameraBefore = Chase(1);
        _cuts++;
        Emit(new("recovered", "truck"));
    }

    private void Watch()
    {
        var at = _truck.Body.Position;
        _along = MathF.Max(_along, at.Z);
        int touching = 0;
        float slip = 0;
        for (int i = 0; i < _truck.WheelCount; i++)
        {
            var wheel = _truck.Wheel(i);
            if (wheel.Grounded) touching++;
            slip = MathF.Max(slip, Abs(wheel.Slip));
        }
        if (touching == 0) _airborne++;
        else
        {
            if (_airborne > 10) Emit(new("landed", "truck", $"{Math.Min(9, _airborne / 10)}"));
            _airborne = 0;
        }
        _stuck = _arrived == 0 && Abs(_throttle) > .4f && _truck.Body.Velocity.Length() < .5f ? _stuck + 1 : Math.Max(0, _stuck - 3);
        bool bogged = _stuck > 80;
        if (bogged && !_bogged) Emit(new("bogged", "truck", _loose.At(at.X, at.Z).Material?.Name));
        _bogged = bogged || _bogged && _stuck > 0;
        while (_pole < Land.Poles.Length && at.Z > Land.Way[Land.Poles[_pole]].Y) Emit(new("passed", $"pole-{_pole++}"));
        Hear(touching, slip);
        if (_arrived > 0) return;
        _parked = at.Z > Land.Camp - 16 && Vector2.Distance(new(at.X, at.Z), View.Ger) < 26 ? _parked + 1 : 0;
        if (_parked < 1) return;
        _arrived = Tick;
        Emit(new("arrived", "camp"));
    }

    // Four gears. The engine drops back with each one and races when the wheels spin.
    private void Hear(int touching, float slip)
    {
        const float Reach = 2.9f;
        float speed = Abs(_truck.Speed), turning = speed + slip * .5f;
        int gear = Math.Min(3, (int)(speed / Reach));
        // It changes down a little later than up, or it would hunt between two gears.
        if (gear < _gear && speed > _gear * Reach - .5f) gear = _gear;
        if (gear != _gear) Emit(new("geared", "truck", $"{gear + 1}"));
        _gear = gear;
        float revs = Math.Clamp((turning - gear * Reach) / Reach, 0, 1.25f) * (gear == 0 ? .85f : .55f) + (gear == 0 ? 0 : .3f);
        if (touching == 0) revs += .3f * Abs(_throttle);
        _revs += (revs - _revs) * .14f;
        _load += (Abs(_throttle) - _load) * .12f;
        _contact += (touching / (float)_truck.WheelCount - _contact) * .3f;
        _slip += (slip - _slip) * .2f;
        _shake += (MathF.Min(1, _truck.Body.AngularVelocity.Length() * 1.2f) - _shake) * .1f;
        // The dog of the camp has heard the truck.
        int wait = _arrived > 0 ? Tick - _arrived : (int)(Land.Camp - _along) < 90 ? Tick : 1;
        if (wait % 170 == 40) Emit(new("barked", "camp"));
    }

    // Behind the truck and a little above it. The mouse turns the camera around it.
    private CameraPose Chase(float follow)
    {
        var body = _truck.Body;
        var ahead = _truck.Forward with { Y = 0 };
        ahead = ahead.LengthSquared() > .01f ? Vector3.Normalize(ahead) : Vector3.UnitZ;
        var (sin, cos) = SinCos(_yaw);
        ahead = new(ahead.X * cos - ahead.Z * sin, 0, ahead.X * sin + ahead.Z * cos);
        float lift = .24f - _pitch * .8f, reach = 9.4f;
        var target = body.Position + new Vector3(0, 1.15f, 0) + ahead * 1.4f;
        float radius = reach * Cos(lift), height = body.Position.Y + .9f + reach * Sin(lift);
        if (follow < 1)
        {
            // Follow the shorter arc around the cab. A quick turn shouldn't cut across the bed.
            var offset = _before[0].Position - _camera.Eye;
            float old = Atan2(offset.X, offset.Z), delta = Atan2(ahead.X, ahead.Z) - old;
            float quick = _idle < 20 ? .3f : follow;
            (sin, cos) = SinCos(old + IEEERemainder(delta, Tau) * quick);
            ahead = new(sin, 0, cos);
            height = PortableMath.Lerp(_camera.Eye.Y, height, quick);
            target = PortableMath.Lerp(_camera.Target, target, .28f);
        }
        var eye = (body.Position - ahead * radius) with { Y = height };
        // A dune between the eye and the truck can hide the wheels even if the eye is above ground.
        var center = body.Position + Vector3.UnitY * .3f;
        for (int i = 1; i <= 8; i++)
        {
            float t = i / 8f;
            var point = PortableMath.Lerp(center, eye, t);
            eye.Y += Max(0, _loose.Surface.Height(point.X, point.Z) + .65f - point.Y) / t;
        }
        return new(eye, target, .92f);
    }

    private JointPose Now(int body)
    {
        var state = _world[body == 0 ? _truck.Chassis : _truck.WheelBody(body - 1)];
        return new(state.Position, state.Orientation);
    }

    private void Remember()
    {
        for (int i = 0; i < _before.Length; i++) _before[i] = Now(i);
    }

    /// <summary>The truck (0) or a wheel between the previous tick and the current one.</summary>
    internal JointPose Pose(int body, float blend) => JointPose.Lerp(_before[body], Now(body), blend);
    internal CameraPose Camera(float blend) => CameraPose.Lerp(_cameraBefore, _camera, blend);

    public override JsonObject State
    {
        get
        {
            var body = _truck.Body;
            var under = _loose.At(body.Position.X, body.Position.Z);
            float slip = 0;
            for (int i = 0; i < _truck.WheelCount; i++) slip = MathF.Max(slip, Abs(_truck.Wheel(i).Slip));
            bool whole = Tick % 60 == 0 || IsComplete;
            return new()
            {
                ["truck"] = new JsonObject
                {
                    ["x"] = Q(body.Position.X), ["y"] = Q(body.Position.Y), ["z"] = Q(body.Position.Z), ["speed"] = Q(_truck.Speed), ["upright"] = Q(_truck.Up.Y),
                    ["on"] = under.Material?.Name ?? "rock", ["sunk"] = Q(Sunk), ["slip"] = Q(slip), ["bogged"] = _bogged, ["pressure"] = Pressure.Name,
                },
                ["way"] = new JsonObject { ["along"] = Q(_along), ["poles"] = _pole, ["shovels"] = _shovels, ["arrived"] = _arrived },
                // The digest covers every rut. Report it and the net volume once a second.
                ["ground"] = new JsonObject
                {
                    ["touched"] = _loose.LiveBlocks + _loose.PackedBlocks, ["sliding"] = _loose.Sliding,
                    ["added"] = whole ? Math.Round(_loose.Added, 6) : null, ["digest"] = whole ? _loose.Digest().ToString("x16") : null,
                },
                ["world"] = new JsonObject { ["digest"] = _world.Digest().ToString("x16") },
            };
            static double Q(float value) => Math.Round(value, 3);
        }
    }

    public byte[] CaptureCheckpoint()
    {
        using var stream = new MemoryStream();
        using var w = new BinaryWriter(stream);
        foreach (var part in (ReadOnlySpan<byte[]>)[_world.Save(), _loose.Capture()])
        {
            w.Write(part.Length);
            w.Write(part);
        }
        foreach (int value in (ReadOnlySpan<int>)[_idle, _pressure, _pole, _stuck, _parked, _arrived, _shovels, _airborne, _cuts, _started, _advice, _gear]) w.Write(value);
        foreach (float value in (ReadOnlySpan<float>)[_yaw, _pitch, _throttle, _along, _revs, _load, _contact, _slip, _shake]) w.Write(value);
        w.Write(_digging);
        w.Write(_bogged);
        foreach (var pose in _before) Write(pose.Position, pose.Rotation);
        foreach (var camera in (ReadOnlySpan<CameraPose>)[_cameraBefore, _camera]) { Write(camera.Eye, default); Write(camera.Target, default); }
        Marks.Write(w);
        return stream.ToArray();

        void Write(Vector3 p, Quaternion q)
        {
            foreach (float value in (ReadOnlySpan<float>)[p.X, p.Y, p.Z, q.X, q.Y, q.Z, q.W]) w.Write(value);
        }
    }

    public void RestoreCheckpoint(ReadOnlySpan<byte> data)
    {
        using var r = new BinaryReader(new MemoryStream(data.ToArray()));
        _world.Restore(r.ReadBytes(r.ReadInt32()));
        _loose.Restore(r.ReadBytes(r.ReadInt32()));
        (_idle, _pressure, _pole, _stuck, _parked, _arrived, _shovels, _airborne, _cuts, _started, _advice, _gear) =
            (r.ReadInt32(), r.ReadInt32(), r.ReadInt32(), r.ReadInt32(), r.ReadInt32(), r.ReadInt32(), r.ReadInt32(), r.ReadInt32(), r.ReadInt32(), r.ReadInt32(), r.ReadInt32(), r.ReadInt32());
        (_yaw, _pitch, _throttle, _along) = (r.ReadSingle(), r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
        (_revs, _load, _contact, _slip, _shake) = (r.ReadSingle(), r.ReadSingle(), r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
        (_digging, _bogged) = (r.ReadBoolean(), r.ReadBoolean());
        for (int i = 0; i < _before.Length; i++) _before[i] = Read();
        _cameraBefore = new(Read().Position, Read().Position, .92f);
        _camera = new(Read().Position, Read().Position, .92f);
        Marks.Read(r);
        // The rules do not depend on what is loaded. Load what the view needs.
        var at = new Vector2(_truck.Body.Position.X, _truck.Body.Position.Z);
        _terrain.Stream(at, Land.Radius);
        _loose.Stream(at, Land.Fine);

        JointPose Read() => new(new(r.ReadSingle(), r.ReadSingle(), r.ReadSingle()), new(r.ReadSingle(), r.ReadSingle(), r.ReadSingle(), r.ReadSingle()));
    }

    public override AudioListener Listener => Sounds.Listener(this);
    public override SpatialSound? SpatialSoundFor(GameEvent item) => Sounds.For(this, item);
    public override void Loops(AudioLoops loops) => Sounds.Loops(this, loops);

    public override IEnumerable<Scene> Looks(bool is3D, float aspect)
    {
        yield return (_view ??= new(this)).WithTirePrints(this, aspect, TickAt(1));
    }

    public override Scene Draw(bool is3D, float aspect, float yaw, float blend) => (_view ??= new(this)).Draw(this, blend, aspect, TickAt(blend), wait: blend == 1);
}
