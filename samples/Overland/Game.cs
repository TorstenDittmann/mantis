using System.Numerics;
using System.Text.Json.Nodes;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;

namespace MantisProject;

/// <summary>
/// A pickup hauls loose crates from a quarry to a yard. The track is uneven: mounds twist the suspension, stones roll
/// in a dry riverbed and a hill needs all four wheels. The replay is a recorded drive. A checkpoint holds the saved
/// physics world, so a seek returns to the exact ride.
/// </summary>
public sealed class ProjectGame : CommandGame, ICheckpointableGame
{
    private const float Radius = 96;

    public static WeatherTimeline Weather { get; } = new(47, new WeatherKey(0) { Wind = new(-5, 4), Gusts = 1 });
    /// <summary>Grass that the wheels press down. It is only drawn and never changes the physics.</summary>
    public PlantContacts Pressed { get; } = new();

    private Terrain _terrain = null!;
    private RigidWorld _world = null!;
    private Vehicle _truck = null!;
    private int[] _crates = [], _stones = [];
    // Every drawn body one tick ago, and the camera. Draw blends from there.
    private JointPose[] _before = [];
    private CameraPose _camera, _cameraBefore;
    private readonly bool[] _lost = new bool[Pickup.Load.Length];
    private int _gate, _parked, _air;
    private bool _done;

    public override string Title => "Overland";
    public override bool SupportsViewSwitch => false;
    public override string BindingId => "mantis.overland";
    public override Replay<PlayerCommand> CommandReplay { get; } = Drive.Record();

    public Terrain Terrain => _terrain;
    public Vehicle Truck => _truck;
    public int Gate => _gate;
    public int Crates => _crates.Length;
    public int Stones => _stones.Length;
    public int Aboard => _lost.Count(l => !l);

    /// <summary>The run ends when the truck stands in the yard. It succeeds with most of the load.</summary>
    public override bool IsComplete => _done;
    public override bool Succeeded => _done && Aboard >= Pickup.Load.Length - 1;

    private static Vector3 On(Terrain terrain, Vector2 p, float above = 0) => new(p.X, terrain.Height(p.X, p.Y) + above, p.Y);

    protected override void OnReset()
    {
        _view?.Dispose();
        _view = null;
        _terrain = new(Course.Height, Course.Cell, capacity: 256);
        var start = Course.At(8);
        _terrain.Stream(start, Radius);
        _world = new();
        _world.AddTerrain(_terrain, .8f);
        _world.Add(RigidMotion.Static, [RigidShape.Box(View.ShedSize / 2)], On(_terrain, Course.Shed, View.ShedSize.Y / 2 - .5f), Heading(Course.Length - 7));
        // The trunks near the track are the only trees that the truck can reach.
        var trees = new List<ScatterPoint>();
        Course.Pines.Collect(_terrain, new(-30, -40), new(185, 110), trees);
        foreach (var tree in trees)
            if (Vector2.Distance(Course.At(Course.Along(new(tree.Position.X, tree.Position.Z))), new(tree.Position.X, tree.Position.Z)) < 16)
                _world.Add(RigidMotion.Static, [RigidShape.Box(new Vector3(.17f, 1.5f, .17f) * tree.Scale)], tree.Position + new Vector3(0, 1.2f, 0));
        _truck = new(_world, Pickup.Design, On(_terrain, start, 1), Heading(8));
        _crates = [.. Pickup.Load.Select((_, i) => _world.Add(RigidMotion.Dynamic, [RigidShape.Box(new(Pickup.CrateSize), density: 180)],
            Mounted(Pickup.Place(i)), _truck.Body.Orientation, friction: .9f))];
        _stones = [.. Course.Stones().Select(s => _world.Add(RigidMotion.Dynamic, [RigidShape.Convex(View.Stone(s.Size), density: 900)],
            On(_terrain, s.At, s.Size), Quaternion.CreateFromAxisAngle(Vector3.UnitY, s.Turn)))];
        Array.Clear(_lost);
        Pressed.Clear();
        _gate = _parked = _air = 0;
        _done = false;
        _before = new JointPose[1 + _truck.WheelCount + _crates.Length + _stones.Length];
        Remember();
        _camera = _cameraBefore = Chase(1);
    }

    public static Quaternion Heading(float along)
    {
        var ahead = Course.Follow(along).Ahead;
        // Half of the turn from +Z. The sum of two unit vectors points halfway between them.
        return Quaternion.Normalize(new(0, ahead.X, 0, 1 + ahead.Y));
    }

    private Vector3 Mounted(Vector3 local) => _truck.Body.Position + Vector3.Transform(local, _truck.Body.Orientation);

    protected override void OnCommand(PlayerCommand input)
    {
        Remember();
        var at = _truck.Body.Position;
        _terrain.Stream(new(at.X, at.Z), Radius, maxLoads: 2);
        if ((input.Pressed & PlayerButtons.Reload) != 0) Recover();
        _truck.Drive(new((float)input.MoveY, (float)input.MoveX, Handbrake: (input.Held & PlayerButtons.Jump) != 0));
        _world.Step();
        Watch();
        _cameraBefore = _camera;
        _camera = Chase(.06f);
    }

    // Back onto the track where the truck left it.
    private void Recover()
    {
        float along = Course.Along(new(_truck.Body.Position.X, _truck.Body.Position.Z));
        _truck.Place(On(_terrain, Course.At(along), 1.1f), Heading(along));
        for (int i = 0; i < _crates.Length; i++)
        {
            if (_lost[i]) continue;
            _world.SetPose(_crates[i], Mounted(Pickup.Place(i)), _truck.Body.Orientation);
            _world.SetVelocity(_crates[i], Vector3.Zero);
        }
        Emit(new("recovered", "truck"));
    }

    private void Watch()
    {
        int touching = 0;
        for (int i = 0; i < _truck.WheelCount; i++)
            if (_truck.Wheel(i) is { Grounded: true } wheel)
            {
                touching++;
                Pressed.Touch(wheel.Point, .8f);
            }
        Pressed.Step();
        if (touching == 0) _air++;
        else
        {
            if (_air > 8) Emit(new("landed", "truck"));
            _air = 0;
        }
        for (int i = 0; i < _crates.Length; i++)
        {
            var local = Vector3.Transform(_world[_crates[i]].Position - _truck.Body.Position, Quaternion.Conjugate(_truck.Body.Orientation));
            if (_lost[i] || MathF.Abs(local.X) < 1.1f && local.Z is > -2.4f and < .3f && local.Y is > .3f and < 2.4f) continue;
            _lost[i] = true;
            Emit(new("lost", $"crate-{i}"));
        }
        float along = Course.Along(new(_truck.Body.Position.X, _truck.Body.Position.Z));
        while (_gate < Course.Gates.Length && along > Course.Gates[_gate]) Emit(new("passed", $"gate-{_gate++}"));
        _parked = _gate == Course.Gates.Length && along > Course.Length - 12 && _truck.Body.Velocity.Length() < .1f ? _parked + 1 : 0;
        if (_parked < 30) return;
        _done = true;
        Emit(new("delivered", "load"));
    }

    // Behind the truck and above the ground, looking over it.
    private CameraPose Chase(float follow)
    {
        var body = _truck.Body;
        var ahead = _truck.Forward with { Y = 0 };
        ahead = ahead.LengthSquared() > .01f ? Vector3.Normalize(ahead) : Vector3.UnitZ;
        var eye = body.Position - ahead * 5.6f + new Vector3(ahead.Z, 0, -ahead.X) * 3.8f + new Vector3(0, 2.1f, 0);
        eye.Y = MathF.Max(eye.Y, _terrain.Height(eye.X, eye.Z) + 1.2f);
        var target = body.Position + ahead * 1.2f + new Vector3(0, .5f, 0);
        if (follow >= 1) return new(eye, target, .85f);
        eye = Vector3.Lerp(_camera.Eye, eye, follow);
        eye.Y = MathF.Max(eye.Y, _terrain.Height(eye.X, eye.Z) + .8f);
        return new(eye, Vector3.Lerp(_camera.Target, target, .2f), .85f);
    }

    private JointPose Now(int body)
    {
        int id = body == 0 ? _truck.Chassis : body <= _truck.WheelCount ? _truck.WheelBody(body - 1)
            : body - 1 - _truck.WheelCount < _crates.Length ? _crates[body - 1 - _truck.WheelCount] : _stones[body - 1 - _truck.WheelCount - _crates.Length];
        var state = _world[id];
        return new(state.Position, state.Orientation);
    }

    private void Remember()
    {
        for (int i = 0; i < _before.Length; i++) _before[i] = Now(i);
    }

    /// <summary>A body between the previous tick (0) and the current one (1): the truck, its wheels, the crates, then the stones.</summary>
    public JointPose Pose(int body, float blend) => JointPose.Lerp(_before[body], Now(body), blend);

    public CameraPose Camera(float blend) => CameraPose.Lerp(_cameraBefore, _camera, blend);

    public override JsonObject State
    {
        get
        {
            var body = _truck.Body;
            var state = new JsonObject
            {
                ["truck"] = new JsonObject
                {
                    ["x"] = Q(body.Position.X), ["y"] = Q(body.Position.Y), ["z"] = Q(body.Position.Z), ["speed"] = Q(_truck.Speed),
                    ["upright"] = Q(_truck.Up.Y), ["along"] = Q(Course.Along(new(body.Position.X, body.Position.Z))),
                    ["on"] = Course.Materials.Find(_terrain, body.Position.X, body.Position.Z).Name, ["gates"] = _gate,
                },
                ["load"] = new JsonObject { ["aboard"] = Aboard, ["crates"] = _crates.Length },
                ["world"] = new JsonObject { ["contacts"] = _world.ContactCount, ["digest"] = _world.Digest().ToString("x16") },
            };
            for (int i = 0; i < _truck.WheelCount; i++)
            {
                var wheel = _truck.Wheel(i);
                state[$"wheel-{i}"] = new JsonObject
                {
                    ["travel"] = Q(wheel.Travel), ["load"] = Q(wheel.Load), ["traction"] = Q(wheel.Traction.Length()), ["slip"] = Q(wheel.Slip),
                    ["spin"] = Q(wheel.Spin), ["steer"] = Q(wheel.Steer), ["grounded"] = wheel.Grounded,
                };
            }
            return state;
            static float Q(float value) => MathF.Round(value, 3);
        }
    }

    public byte[] CaptureCheckpoint()
    {
        using var stream = new MemoryStream();
        using var w = new BinaryWriter(stream);
        var world = _world.Save();
        w.Write(world.Length);
        w.Write(world);
        var pressed = Pressed.Save();
        w.Write(pressed.Length);
        w.Write(pressed);
        foreach (bool lost in _lost) w.Write(lost);
        foreach (int value in (ReadOnlySpan<int>)[_gate, _parked, _air]) w.Write(value);
        w.Write(_done);
        foreach (var pose in _before) Write(pose.Position, pose.Rotation);
        foreach (var camera in (ReadOnlySpan<CameraPose>)[_cameraBefore, _camera])
        {
            Write(camera.Eye, default);
            Write(camera.Target, default);
        }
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
        Pressed.Load(r.ReadBytes(r.ReadInt32()));
        for (int i = 0; i < _lost.Length; i++) _lost[i] = r.ReadBoolean();
        (_gate, _parked, _air) = (r.ReadInt32(), r.ReadInt32(), r.ReadInt32());
        _done = r.ReadBoolean();
        for (int i = 0; i < _before.Length; i++) _before[i] = Read();
        _cameraBefore = new(Read().Position, Read().Position, .85f);
        _camera = new(Read().Position, Read().Position, .85f);
        // The physics does not depend on which tiles are resident. Load what the view needs.
        _terrain.Stream(new(_truck.Body.Position.X, _truck.Body.Position.Z), Radius);

        JointPose Read() => new(new(r.ReadSingle(), r.ReadSingle(), r.ReadSingle()), new(r.ReadSingle(), r.ReadSingle(), r.ReadSingle(), r.ReadSingle()));
    }

    private View? _view;
    public override Scene Draw(bool is3D, float aspect, float yaw, float blend) => (_view ??= new(this)).Draw(this, blend, aspect, (float)(TickAt(blend) / 60));
}
