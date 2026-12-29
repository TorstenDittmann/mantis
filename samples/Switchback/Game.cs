using System.Numerics;
using System.Runtime.InteropServices;
using System.Text.Json.Nodes;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;
using static MantisProject.Track;

namespace MantisProject;

/// <summary>
/// A stunt race on a deck high above a desert. The player can go back in time after a mistake, watch the last seconds
/// again, stop the world to take a picture and race against the best run so far.
/// </summary>
public sealed class ProjectGame : CommandGame, IRewindableGame, IProfileGame
{
    /// <summary>Ticks before the start and after the finish.</summary>
    public const int Countdown = 90, RollOut = 150;
    internal const int Barrels = 21, RollTicks = 54;
    private const PlayerButtons BackButtons = PlayerButtons.Use | PlayerButtons.Crouch, BoostButtons = PlayerButtons.Sprint | PlayerButtons.Fire;
    private const float Second = 1 / 60f;

    // The top of each stack, which moves when anything below it does.
    private static readonly int[] Stacked = [9, 19, 20, Barrels + 31];
    private static readonly (TriangleMesh Deck, TriangleMesh Kerbs) Solid = Surfaces();
    private static readonly RigidShape Barrel = RigidShape.Cylinder(.45f, .32f, density: 60), Block = RigidShape.Box(new(.6f), density: 12);

    private RigidWorld _world = null!;
    private Vehicle _car = null!;
    private int[] _props = [];
    // Every drawn body one tick ago. Draw blends from there.
    private JointPose[] _before = [];
    private Shot _shot, _shotBefore;
    private readonly GhostRecorder _recorder = new();
    private float _along, _tank;
    private int _finished, _air, _roll, _rolls, _lost, _smashed;
    private bool _boosting, _live;
    private GhostTrack? _rival, _faster;
    private FreeCamera? _photo;

    public override string Title => "Switchback";
    public override bool SupportsViewSwitch => false;
    public override string BindingId => "mantis.switchback";
    public GameProfile Profile { get; } = new("mantis-switchback", version: 1);
    public override Replay<PlayerCommand> CommandReplay { get; } = Drive.Record();

    internal Vehicle Vehicle => _car;
    internal int Props => _props.Length;
    internal float Along => _along;
    /// <summary>What is left in the tank, from 0 to 1.</summary>
    internal float Tank => _tank;
    internal bool Boosting => _boosting;
    internal bool Flying => _air > 8;
    internal bool Rolling => _roll > 0;
    internal int Rolls => _rolls;
    /// <summary>The car has fallen off or lies on its roof.</summary>
    internal bool Lost => _lost > 40;
    internal bool Home => _finished > 0;
    /// <summary>Ticks on the race clock. It stops at the finish.</summary>
    internal int Clock => Math.Max(0, (Home ? _finished : Tick) - Countdown);
    internal double Moment(float blend) => TickAt(blend);
    internal FreeCamera? Photo => _photo;
    /// <summary>How long the player has been taking pictures, and how often the picture jumped to or from that camera.</summary>
    internal int PhotoTicks { get; private set; }
    internal int Cuts { get; private set; }
    internal Effects Effects { get; } = new();

    public override bool IsComplete => Home && Tick >= _finished + RollOut;

    /// <summary>The fastest run on this machine, or the one that ships with the game. Only the view reads it.</summary>
    internal GhostTrack Rival => _rival ??= Saved() ?? Drive.Rival();

    private GhostTrack? Saved()
    {
        try { return Profile.Current?.Data["ghost"]?.GetValue<string>() is { } text ? GhostTrack.Load(Convert.FromBase64String(text)) : null; }
        catch (Exception e) when (e is FormatException or InvalidDataException or InvalidOperationException) { return null; }
    }

    public RewindSettings Rewinding { get; } = new() { Seconds = 8, MaxBytes = 8 << 20 };

    /// <summary>Orders to time itself. None of this is part of the race or of its recording.</summary>
    public void Direct(TimeControl time)
    {
        _live = true;
        var input = time.Command;
        if ((input.Pressed & PlayerButtons.Interact) != 0)
        {
            (Cuts, PhotoTicks) = (Cuts + 1, 0);
            _photo = _photo == null ? new(View.Frame(this, time.Mode, 1).Pose) { Range = 80, Constrain = AboveSand } : null;
        }
        if (_photo != null)
        {
            // In a replay this holds the replay, so a picture can be taken there as well.
            _photo.Fly(input);
            PhotoTicks++;
            time.Hold();
        }
        else if ((input.Held & BackButtons) != 0) time.Rewind();
        else if ((input.Pressed & PlayerButtons.Vault) != 0)
        {
            if (time.Mode == TimeMode.Replay) time.EndReplay();
            else time.Replay(7, .5f);
        }

        static Vector3 AboveSand(Vector3 _, Vector3 eye) => eye with { Y = MathF.Max(eye.Y, 1) };
    }

    protected override void OnReset()
    {
        _world = new();
        _world.Add(RigidMotion.Static, [RigidShape.Box(new(1200, 1, 1200))], new(0, -1, 0), friction: .5f);
        _world.Add(RigidMotion.Static, [RigidShape.Triangles(Solid.Deck)], Vector3.Zero, friction: .9f);
        _world.Add(RigidMotion.Static, [RigidShape.Triangles(Solid.Kerbs)], Vector3.Zero, friction: .01f);
        var grid = Track.At(Start);
        _car = new(_world, Car.Design, grid.At(0, Car.Radius + .17f), grid.Rotation);
        _props = [.. Stacks()];
        (_along, _tank) = (Start, 1);
        (_finished, _air, _roll, _rolls, _lost, _smashed) = (0, 0, 0, 0, 0, 0);
        _boosting = _live = false;
        _photo = null;
        // A faster run becomes the rival of the next race.
        (_rival, _faster) = (_faster ?? _rival, null);
        _before = new JointPose[1 + _car.WheelCount + _props.Length];
        Remember();
        _shot = _shotBefore = Shot.Behind(_before[0].Position, grid.Ahead, grid.Up, 0);
        Effects.Reset();
        _recorder.Record(0, _before[0].Position, _before[0].Rotation);
    }

    // Two pyramids of barrels and one alone, and a wall of foam behind the finish.
    private IEnumerable<int> Stacks()
    {
        for (int stack = 0; stack < 2; stack++)
            for (int row = 0; row < 4; row++)
                for (int i = 0; i < 4 - row; i++)
                    yield return Put(Barrel, Place("barrels") + 22 + 20 * stack, (stack * 2 - 1) * -2.2f + (i - (3 - row) / 2f) * .68f, .45f + row * .9f, .5f);
        yield return Put(Barrel, Place("barrels") + 56, 0, .45f, .5f);
        for (int row = 0; row < 4; row++)
            for (int i = 0; i < 9; i++)
                yield return Put(Block, Finish + 34, (i - 4) * 1.25f, .6f + row * 1.2f, .7f);

        int Put(RigidShape shape, float along, float left, float above, float friction)
        {
            var slice = Track.At(along);
            return _world.Add(RigidMotion.Dynamic, [shape], slice.At(left, above), slice.Rotation, friction: friction);
        }
    }

    protected override void OnCommand(PlayerCommand input)
    {
        Remember();
        if (Tick is 30 or 60) Emit(new("ready", "lights"));
        if (Tick == Countdown) Emit(new("go", "lights"));
        bool go = Tick > Countdown && !Home;
        bool slide = (input.Held & PlayerButtons.Jump) != 0;
        float steer = go ? (float)input.MoveX : 0, brake = go ? 0 : Home ? .35f : 1;
        Push(input, go);
        _car.Drive(new(go ? (float)input.MoveY : 0, steer, brake, slide && go && _air == 0));
        _world.Step();
        Watch();
        Follow();
        Effects.Advance(this);
        if (!Home || Tick == _finished) _recorder.Record(Tick, _car.Body.Position, _car.Body.Orientation);
        if (Tick != _finished) return;
        Emit(new("finished", "car"));
        if (_live && _recorder.Complete && Tick < Rival.LastTick) Keep(_recorder.Finish());
    }

    private void Keep(GhostTrack ghost)
    {
        _faster = ghost;
        try { Profile.Save(new() { ["ghost"] = Convert.ToBase64String(ghost.Save()) }); }
        catch (IOException) { } // It still races until the game closes.
    }

    // What an arcade car has and a real one does not: a booster, air that presses it down, and control in flight.
    private void Push(PlayerCommand input, bool go)
    {
        var body = _car.Body;
        Vector3 forward = Forward, up = Up, velocity = body.Velocity;
        float speed = MathF.Sqrt(Dot(velocity, velocity));
        var push = velocity * (-.004f * speed);
        bool wanted = go && (input.Held & BoostButtons) != 0;
        bool boosting = wanted && _tank > (_boosting ? 0 : .08f);
        if (boosting && !_boosting) Emit(new("boost", "car"));
        _boosting = boosting;
        if (boosting) push += forward * 13;
        _tank = Math.Clamp(_tank + (boosting ? -.36f : _air > 8 ? .45f : .025f) * Second, 0, 1);

        if (_air == 0) push -= up * (.022f * speed * speed);
        else if (go || Home)
        {
            if (_roll == 0 && _air is > 8 and < 60 && (input.Held & PlayerButtons.Jump) != 0 && input.MoveX != 0)
            {
                _roll = input.MoveX > 0 ? RollTicks : -RollTicks;
                Emit(new("roll", "car"));
            }
            // Turn toward the way of flight and keep the wheels down, or go once around it.
            var place = Track.At(_along);
            var spin = Cross(forward, Unit(velocity)) * 5;
            if (_roll == 0) spin += Cross(up, place.Up) * 5;
            else
            {
                spin += forward * (Math.Sign(_roll) * 6.2831853f * 60 / RollTicks);
                _roll -= Math.Sign(_roll);
                if (_roll == 0) (_rolls, _tank) = (_rolls + 1, Math.Min(1, _tank + .35f));
            }
            float grab = _roll != 0 ? .5f : .14f;
            if (speed > 8 && _along < Track.Length) _world.SetVelocity(_car.Chassis, velocity, body.AngularVelocity + (spin - body.AngularVelocity) * grab);
        }
        _world.ApplyImpulse(_car.Chassis, push * (_car.Mass * Second), body.CenterOfMass);
    }

    // The same as the vehicle's own, but in the plain arithmetic of the track.
    private Vector3 Forward => Rotate(_car.Body.Orientation, Vector3.UnitZ);
    private Vector3 Up => Rotate(_car.Body.Orientation, Vector3.UnitY);

    private void Watch()
    {
        var body = _car.Body;
        int touching = 0;
        for (int i = 0; i < _car.WheelCount; i++) if (_car.Wheel(i).Grounded) touching++;
        if (touching > 0 && _air > 14) Emit(new("landed", "car"));
        if (touching > 0) (_air, _roll) = (0, 0);
        else _air++;

        // Only a car near the deck gets ahead, so nobody can cut a corner through the desert.
        float along = Nearest(body.Position, _along);
        var place = Track.At(along);
        var off = body.Position - place.Position;
        bool near = Dot(off, off) < 14 * 14;
        if (near) _along = along;
        for (int stack = 0; stack < Stacked.Length; stack++)
        {
            var speed = _world[_props[Stacked[stack]]].Velocity;
            if ((_smashed & 1 << stack) != 0 || Dot(speed, speed) < 9) continue;
            _smashed |= 1 << stack;
            Emit(new("smashed", stack < 3 ? "barrels" : "foam"));
        }
        bool over = Dot(Up, place.Up) < .2f && _air > 30, down = !near || body.Position.Y < 1.5f || Dot(off, place.Up) < -4;
        _lost = !Home && (down || over || touching == 0 && _air > 150) ? _lost + 1 : 0;
        if (_lost == 41) Emit(new("crashed", "car"));
        if (_finished == 0 && _along >= Finish && near) _finished = Tick;
    }

    // Behind the car. It leans with the deck, also upside down.
    private void Follow()
    {
        _shotBefore = _shot;
        var body = _car.Body;
        float speed = MathF.Sqrt(Dot(body.Velocity, body.Velocity));
        var place = Track.At(_along);
        bool lost = _lost > 0;
        // Keep looking over the rear wing while reversing. Blending opposite vectors
        // here used to send the camera around the car as it crossed 4 m/s.
        var ahead = Forward;
        if (speed > 2)
        {
            var travel = Unit(body.Velocity);
            float influence = Easing.Smooth((speed - 2) / 5) * Easing.Smooth(Dot(ahead, travel) * 2);
            ahead = Unit(ahead + travel * (1.2f * influence));
        }
        if (lost) ahead = Unit(_shot.Target - _shot.Eye);
        _shot = Shot.Follow(_shot, body.Position, ahead, lost ? Vector3.UnitY : place.Up, speed, _boosting, lost);
    }

    private JointPose Now(int body)
    {
        int id = body == 0 ? _car.Chassis : body <= _car.WheelCount ? _car.WheelBody(body - 1) : _props[body - 1 - _car.WheelCount];
        var state = _world[id];
        return new(state.Position, state.Orientation);
    }

    private void Remember()
    {
        for (int i = 0; i < _before.Length; i++) _before[i] = Now(i);
    }

    /// <summary>A body between the previous tick (0) and the current one (1): the car, its wheels, the barrels, then the foam.</summary>
    internal JointPose Pose(int body, float blend) => JointPose.Lerp(_before[body], Now(body), blend);

    internal Shot Behind(float blend) => Shot.Lerp(_shotBefore, _shot, blend);

    public override JsonObject State
    {
        get
        {
            var body = _car.Body;
            return new()
            {
                ["car"] = new JsonObject
                {
                    ["x"] = Q(body.Position.X), ["y"] = Q(body.Position.Y), ["z"] = Q(body.Position.Z), ["speed"] = Q(_car.Speed), ["along"] = Q(_along),
                    ["air"] = _air, ["rolls"] = _rolls, ["tank"] = Q(_tank), ["boosting"] = _boosting, ["lost"] = _lost
                },
                ["race"] = new JsonObject { ["clock"] = Math.Round(Clock / 60.0, 2), ["finished"] = Home, ["smashed"] = _smashed },
                ["world"] = new JsonObject { ["digest"] = _world.Digest().ToString("x16") },
            };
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
        foreach (int value in (ReadOnlySpan<int>)[_finished, _air, _roll, _rolls, _lost, _smashed]) w.Write(value);
        w.Write(_along);
        w.Write(_tank);
        w.Write(_boosting);
        w.Write(MemoryMarshal.AsBytes(_before.AsSpan()));
        w.Write(MemoryMarshal.AsBytes<Shot>([_shotBefore, _shot]));
        return stream.ToArray();
    }

    public void RestoreCheckpoint(ReadOnlySpan<byte> data)
    {
        using var r = new BinaryReader(new MemoryStream(data.ToArray()));
        _world.Restore(r.ReadBytes(r.ReadInt32()));
        (_finished, _air, _roll, _rolls, _lost, _smashed) = (r.ReadInt32(), r.ReadInt32(), r.ReadInt32(), r.ReadInt32(), r.ReadInt32(), r.ReadInt32());
        (_along, _tank, _boosting) = (r.ReadSingle(), r.ReadSingle(), r.ReadBoolean());
        r.BaseStream.ReadExactly(MemoryMarshal.AsBytes(_before.AsSpan()));
        Span<Shot> shots = stackalloc Shot[2];
        r.BaseStream.ReadExactly(MemoryMarshal.AsBytes(shots));
        (_shotBefore, _shot) = (shots[0], shots[1]);
        // The trail of the undone seconds goes too, and the smoke comes back to where it was.
        _recorder.Return(Tick);
        Effects.Return(Tick);
    }

    public override AudioListener Listener => Sounds.Listener(this);
    public override SpatialSound? SpatialSoundFor(GameEvent item) => Sounds.For(this, item);
    public override void Loops(AudioLoops loops) => Sounds.Loops(this, loops);
    public void TimeLoops(AudioLoops loops) => Sounds.TimeLoops(this, loops);
    public override Rumble? RumbleFor(GameEvent item) => item.Kind switch
    {
        "landed" => new(.7f, .4f, 180), "smashed" => new(.5f, .6f, 200), "crashed" => new(1, .5f, 350), "boost" => new(.1f, .4f, 250), _ => null
    };

    private View? _view;
    public override Scene Draw(bool is3D, float aspect, float yaw, float blend) => (_view ??= new()).Draw(this, blend, aspect);
}
