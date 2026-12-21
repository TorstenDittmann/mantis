using System.Numerics;
using System.Runtime.InteropServices;
using System.Text.Json.Nodes;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;
using static Mantis.Game.PlayerButtons;
using static System.MathF;

namespace MantisProject;

public sealed partial class ProjectGame : CommandGame
{
    public override string Title => "Outpost";
    public override bool SupportsViewSwitch => false;
    public override string ActionLabel => "Interact";
    public override bool IsComplete => _extracted;
    public override Replay<PlayerCommand> CommandReplay { get; } = Route();

    private const float GateZ = 2.8f, GateHalf = 1.58f, RailZ = -6.4f, Radius = .285f;
    private static readonly Vector3 Case = new(1.31f, .64f, -2.86f), Pad = new(0, 0, -10.74f);
    private static readonly PhysicsBox[] Cargo =
    [
        new(new(3.11f, .69f, 6.28f), new(.89f, .69f, 1.21f)),
        new(new(-3.1f, .52f, -.67f), new(.91f, .52f, .74f)),
        new(new(-3.33f, 1.39f, -.43f), new(.66f, .35f, .48f)),
        new(new(3.26f, .69f, -11.02f), new(.64f, .69f, .89f))
    ];

    // The solid boxes describe both the playable deck and its collision boundaries.
    private static readonly PhysicsBox[] Deck =
    [
        new(new(0, -.5f, -1.25f), new(5, .5f, 13.25f)),
        new(new(-4.5f, 2, -1.25f), new(.5f, 3, 13.25f)),
        new(new(4.5f, 2, -1.25f), new(.5f, 3, 13.25f)),
        new(new(0, 2, 11.83f), new(5, 3, .5f)),
        new(new(0, 2, -14), new(5, 3, .5f)),
        PhysicsBox.FromBounds(new(-4, 0, GateZ - .67f), new(-GateHalf, 5, GateZ + .67f)),
        PhysicsBox.FromBounds(new(GateHalf, 0, GateZ - .67f), new(4, 5, GateZ + .67f)),
        new(new(0, 3.91f, GateZ), new(GateHalf, .83f, .69f)),
        new(new(0, .29f, RailZ), new(4, .29f, .156f)),
        .. Cargo
    ];

    // The hangar beyond the shutter is a room. Its fan reaches the player through the shutter, muffled while that is shut.
    private readonly AudioEnvironment _acoustics;
    private readonly AcousticPortal _shutter;
    private readonly Lanterns _lanterns = new();
    private readonly Drifts _ice = new();
    private readonly List<PhysicsBox> _solids = new(512);
    private Vector3 _feet, _velocity;
    private float _yaw, _pitch, _lean, _tilt, _eyeHeight, _stride, _zoom, _run;
    private int _opened, _pickup, _fired, _rejected;
    private bool _grounded, _crouch, _sprint, _extracted;

    public ProjectGame()
    {
        _acoustics = new AudioEnvironment(Audio) { Blend = 1.5f };
        var hangar = _acoustics.AddRoom("hangar", new(-4, 0, -13.5f), new(4, 5, GateZ), RoomAcoustics.Room);
        _shutter = _acoustics.AddPortal("shutter", new(0, 1.54f, GateZ), hangar, open: 0);
    }

    /// <summary>The player's body and view on one tick. Draw blends the last two, so looking and walking stay smooth.</summary>
    private readonly record struct Stance(Vector3 Feet, float Yaw, float Pitch, float Tilt, float EyeHeight, float Stride,
        float Zoom, float Run, float Speed)
    {
        public Vector3 Forward => new(Sin(Yaw) * Cos(Pitch), Sin(Pitch), -Cos(Yaw) * Cos(Pitch));
        public Vector3 Right => new(Cos(Yaw), 0, Sin(Yaw));
        public Vector3 Eye => Feet + new Vector3(0, EyeHeight, 0) + Right * (.205f * Tilt);

        public static Stance Lerp(Stance a, Stance b, float t)
        {
            if (t >= 1) return b;
            float turn = (float)Math.IEEERemainder(b.Yaw - a.Yaw, Math.Tau);
            return new(Vector3.Lerp(a.Feet, b.Feet, t), a.Yaw + turn * t, float.Lerp(a.Pitch, b.Pitch, t),
                float.Lerp(a.Tilt, b.Tilt, t), float.Lerp(a.EyeHeight, b.EyeHeight, t), float.Lerp(a.Stride, b.Stride, t),
                float.Lerp(a.Zoom, b.Zoom, t), float.Lerp(a.Run, b.Run, t), float.Lerp(a.Speed, b.Speed, t));
        }
    }

    private Stance _before;
    private Stance Now => new(_feet, _yaw, _pitch, _tilt, _eyeHeight, _stride, _zoom, _run, Speed);
    private Vector3 Forward => Now.Forward;
    private Vector3 Right => Now.Right;
    private Vector3 Eye => Now.Eye;
    private float Speed => new Vector2(_velocity.X, _velocity.Z).Length();
    private float Slide => SlideAt(Tick);
    private float SlideAt(float tick) => _opened == 0 ? 0 : Math.Clamp((tick - _opened) / 20, 0, 1);
    private bool InReach => _feet.Z >= GateZ && _feet.Z <= GateZ + 2.5f && Abs(_feet.X) <= GateHalf;

    private bool FacingDoor()
    {
        if (!InReach || Forward.Z >= -.35f) return false;
        var hit = Eye + Forward * ((GateZ - Eye.Z) / Forward.Z);
        return Abs(hit.X) <= GateHalf && hit.Y is > 0 and < 3.08f;
    }

    protected override void OnReset()
    {
        _feet = new(0, 0, 9);
        _velocity = Vector3.Zero;
        _yaw = _pitch = _lean = _tilt = _stride = _run = _zoom = 0;
        _eyeHeight = 1.65f;
        _grounded = true;
        _sprint = _crouch = _extracted = false;
        _opened = _pickup = 0;
        _fired = _rejected = -100;
        _ice.Reset();
        _lanterns.Reset();
        _before = Now;
        Hear();
    }

    protected override void OnCommand(PlayerCommand command)
    {
        _before = Now;
        _yaw = (float)Math.IEEERemainder((command.AbsoluteLook ? 0 : _yaw) + command.LookX, Math.Tau);
        _pitch = (float)Math.Clamp((command.AbsoluteLook ? 0 : _pitch) + command.LookY, -1.48, 1.48);
        _lean = (float)command.Lean;
        _tilt = float.Lerp(_tilt, _lean, .24f);

        if ((command.Pressed & (Interact | Use)) != 0 && _opened == 0)
        {
            if (FacingDoor())
            {
                _opened = Tick;
                _lanterns.Jolt();
                Emit(new("opened", "door"));
            }
            else
            {
                _rejected = Tick;
                Emit(new("rejected", "door", InReach ? "face-door" : "too-far"));
            }
        }

        _solids.Clear();
        _solids.AddRange(Deck);
        if (Slide < 1)
            _solids.Add(new(new(0, 1.54f + 3.1f * Slide, GateZ), new(GateHalf, 1.54f, .16f)));
        if ((command.Pressed & Fire) != 0 || (command.Held & Fire) != 0 && Tick - _fired >= 5)
        {
            _fired = Tick;
            bool hit = _ice.Chip(Eye, Forward, TorchRange());
            Emit(new(hit ? "chipped" : "fired", "ice"));
        }

        _ice.Query(new(_feet + Vector3.UnitY, new(.62f, 1.32f, .62f)), _solids);
        Move(command, CollectionsMarshal.AsSpan(_solids));
        _lanterns.Step();
        Hear();

        if (_pickup == 0 && Vector3.DistanceSquared(_feet, Case with { Y = 0 }) < 1.21f)
        {
            _pickup = Tick;
            Emit(new("collected", "supplies"));
        }
        if (_pickup != 0 && _grounded && Vector3.DistanceSquared(_feet, Pad) < 2.25f)
        {
            _extracted = true;
            Emit(new("extracted", "extraction"));
        }
    }

    private void Hear()
    {
        _shutter.Open = Slide;
        _acoustics.Update(Eye);
    }

    private float TorchRange()
    {
        // Clip the ray against the same cargo and shutter boxes used by the motor.
        float range = 5;
        Vector3 eye = Eye, direction = Forward;
        foreach (var solid in _solids)
        {
            Vector3 low = solid.Min - eye, high = solid.Max - eye;
            float enter = 0, exit = range;
            for (int i = 0; i < 3; i++)
            {
                if (direction[i] == 0)
                {
                    if (low[i] > 0 || high[i] < 0) exit = -1;
                    continue;
                }
                float a = low[i] / direction[i], b = high[i] / direction[i];
                enter = Max(enter, Min(a, b));
                exit = Min(exit, Max(a, b));
            }
            if (enter <= exit) range = enter;
        }
        return range;
    }

    private void Move(PlayerCommand command, ReadOnlySpan<PhysicsBox> solids)
    {
        _crouch = (command.Held & (Crouch | Prone)) != 0;
        bool aiming = (command.Held & Aim) != 0;
        _sprint = !_crouch && !aiming && (command.Held & Sprint) != 0;
        float speed = _crouch ? 1.94f : _sprint ? 6 : aiming ? 2.9f : 4.16f;
        var input = new Vector2((float)command.MoveX, (float)command.MoveY);
        if (input.LengthSquared() > 1) input = Vector2.Normalize(input);
        var target = new Vector2(input.X * Cos(_yaw) + input.Y * Sin(_yaw),
            input.X * Sin(_yaw) - input.Y * Cos(_yaw)) * speed;
        var current = new Vector2(_velocity.X, _velocity.Z);
        var delta = target - current;
        float change = (_grounded ? 38 : 10) * Physics3D.TickSeconds;
        current += delta.LengthSquared() > change * change ? Vector2.Normalize(delta) * change : delta;
        _velocity.X = current.X;
        _velocity.Z = current.Y;
        if (_grounded && (command.Pressed & (Jump | Vault)) != 0)
        {
            _velocity.Y = 5.72f;
            Emit(new("jumped", "player"));
        }
        _velocity.Y -= 15 * Physics3D.TickSeconds;
        float height = _crouch ? 1.13f : 1.81f;
        var offset = Vector3.UnitY * (height / 2);
        var center = _feet + offset;
        var contact = Physics3D.Move(ref center, ref _velocity, new(Radius, height / 2, Radius), solids);
        _feet = center - offset;
        if (!_grounded && contact.Grounded) Emit(new("landed", "player"));
        _grounded = contact.Grounded;
        if (_grounded) _stride += Speed * Physics3D.TickSeconds * 3.5f;
        _eyeHeight = float.Lerp(_eyeHeight, _crouch ? .951f : 1.65f, .22f);
        _zoom = float.Lerp(_zoom, aiming ? 1 : 0, .19f);
        _run = float.Lerp(_run, _sprint ? Speed / 6 : 0, .11f);
    }

    private static float Q(float n) => Round(n, 4);
    public override JsonObject State => new()
    {
        ["player"] = new JsonObject
        {
            ["x"] = Q(_feet.X), ["y"] = Q(_feet.Y), ["z"] = Q(_feet.Z), ["yaw"] = Q(_yaw),
            ["pitch"] = Q(_pitch), ["lean"] = Q(_lean), ["speed"] = Q(Speed), ["grounded"] = _grounded,
            ["sprint"] = _sprint, ["crouch"] = _crouch, ["eyeHeight"] = Q(_eyeHeight)
        },
        ["door"] = new JsonObject { ["open"] = _opened != 0, ["slide"] = Q(Slide), ["inReach"] = FacingDoor() },
        ["supplies"] = new JsonObject { ["collected"] = _pickup != 0 },
        ["lanterns"] = _lanterns.State,
        ["ice"] = new JsonObject { ["removed"] = _ice.Removed },
        ["extraction"] = new JsonObject { ["complete"] = _extracted }
    };

    private static Replay<PlayerCommand> Route()
    {
        List<ScheduledInput<PlayerCommand>> frames = [];
        PlayerButtons previous = None;
        for (int i = 1; i <= 270; i++)
        {
            double forward = i is <= 48 or >= 92 ? 1 : 0;
            var buttons = i switch
            {
                <= 43 => Sprint,
                >= 52 and <= 76 => Crouch,
                >= 206 => Sprint,
                _ => None
            };
            if (i == 69) buttons |= Interact;
            if (i == 225) buttons |= Jump;
            double dx = i is >= 116 and <= 137 ? .011 : i is >= 168 and <= 193 ? -.016 : 0;
            double dy = i is >= 121 and <= 150 ? -.008 : i is >= 179 and <= 214 ? .006 : 0;
            frames.Add(new(i, new(MoveY: forward, MoveX: i is >= 128 and < 146 ? .31 : 0,
                LookX: dx, LookY: dy, Lean: i is >= 29 and < 54 ? -.68 : 0,
                Held: buttons, Pressed: buttons & ~previous, Released: previous & ~buttons)));
            previous = buttons;
        }
        return new(frames.ToArray());
    }

    public override AudioListener Listener => new(Eye, Right);
    public override SpatialSound? SpatialSoundFor(GameEvent item) => item.Kind switch
    {
        "opened" => new(Sounds.Door, new Vector3(0, 1.54f, GateZ), ReferenceDistance: 2),
        "collected" => Place(new(Sounds.Supply, Case, ReferenceDistance: 1.6f)),
        "extracted" => new(Sounds.Success, Pad, ReferenceDistance: 2, Group: AudioGroup.UI),
        _ => base.SpatialSoundFor(item)
    };

    private SpatialSound Place(SpatialSound sound) => _acoustics.Place(sound, Eye);

    // Wind outside gives way to the hangar's hum as the shutter opens. The pad's fan idles low
    // and spins up once the supply case is collected. Volume and pitch follow tick state only.
    public override void Loops(AudioLoops loops)
    {
        var (outside, inside) = AudioMixer.CrossFade(Slide);
        if (outside > 0) loops.Add("wind", new(Sounds.Wind, Volume: .6f * outside, Group: AudioGroup.Ambience));
        if (inside > 0) loops.Add("hangar", new(Sounds.Hangar, Volume: .7f * inside, Group: AudioGroup.Ambience));
        float spin = _pickup == 0 ? 0 : Math.Min(1, (Tick - _pickup) / 45f);
        loops.Add("fan", Place(new(Sounds.Fan, Pad + new Vector3(0, 1, 0), Volume: .6f + .4f * spin,
            ReferenceDistance: 2, MaxDistance: 30, Group: AudioGroup.Ambience, Pitch: .6f + .4f * spin)));
    }

    public override SoundClip? SoundFor(GameEvent item) => item.Kind switch
    {
        "opened" => Sounds.Door, "collected" => Sounds.Supply, "extracted" => Sounds.Success,
        "jumped" or "landed" => Sounds.Foot, "chipped" => Sounds.Chip, _ => null
    };

    private static class Sounds
    {
        public static readonly SoundClip Door = SoundClip.Sweep(466, 185, 56, .63f);
        public static readonly SoundClip Supply = SoundClip.Notes(85, 620, 980);
        public static readonly SoundClip Success = SoundClip.Notes(125, 440, 660, 880, 1320);
        public static readonly SoundClip Foot = SoundClip.Sweep(143, 127, 62, .75f);
        public static readonly SoundClip Chip = SoundClip.Sweep(82, 1020, 90, .42f);
        public static readonly SoundClip Wind = SoundClip.Hum(1500, 38, noise: .85f, volume: .12f);
        public static readonly SoundClip Hangar = SoundClip.Hum(1000, 60, noise: .2f, volume: .08f);
        public static readonly SoundClip Fan = SoundClip.Hum(500, 118, noise: .3f, volume: .12f);
    }

    private Station? _station;
    public override Scene Draw(bool is3D, float aspect, float yaw, float blend) =>
        (_station ??= new(this)).Draw(aspect, blend);
}
