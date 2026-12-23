using System.Numerics;
using System.Text.Json.Nodes;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;
using static MantisProject.Exact;

namespace MantisProject;

/// <summary>
/// The Workshop. Swing the lamp, take the tools from the wall and knock the boards out of the north side. The room
/// has no baked light and no fixed echo. Both follow the lamp and the wall, also when the boards go back.
/// </summary>
public sealed partial class ProjectGame : CommandGame
{
    private const float Dt = 1f / TicksPerSecond, Reach = 2.3f, EyeHeight = 1.62f, WalkSpeed = 1.5f, RunSpeed = 2.7f;
    private const int Glide = 45, Swing = 22, Contact = 9, Leaving = 120;
    internal const int MusicTicks = Sounds.MelodySeconds * 2 * TicksPerSecond;
    private const int Nothing = -1, LampThing = -2, BoxThing = -3, DoorThing = -4;
    private static readonly Vector3 Body = new(.2f, .87f, .2f);

    private readonly AudioEnvironment _acoustics;
    private readonly AcousticPortal _gap;
    private readonly CameraDirector _camera;
    private readonly PhysicsBox[] _solids = new PhysicsBox[Room.Solids.Length + Room.Boards];
    private Thing[] _things = [];
    private RigidWorld _world = null!;
    private CharacterMotor _motor = new(Room.Start, Body);
    private int _room, _lamp, _maker, _held, _music, _left, _swing, _struck, _far, _aimed, _creak, _leaned;
    private bool _lit;
    private double _yaw, _pitch;
    private float _step, _height, _glow, _glowBefore, _day, _dayBefore;
    private Pose _lampNow, _lampBefore;

    public ProjectGame()
    {
        _camera = new(CameraRig.FirstPerson(EyeHeight) with { FieldOfView = 1.05f, Near = .04f, Far = 300, MinPitch = -1.35f, MaxPitch = 1.35f }, new(Room.Start));
        Audio[AudioGroup.Ambience] = .8f;
        _acoustics = new(Audio) { Blend = 1.2f };
        var inside = _acoustics.AddRoom("workshop", new(Room.West, 0, Room.North - .15f), new(Room.East, Room.Top, Room.South), new(.52f, .42f, .27f));
        _gap = _acoustics.AddPortal("wall", new((Room.OpenWest + Room.OpenEast) / 2, 1.25f, Room.BoardZ), inside, open: 0);
    }

    public override string Title => "The Workshop";
    public override bool SupportsViewSwitch => false;
    public override string ActionLabel => "Use";
    /// <summary>The visit ends two seconds after the maker leaves by the door.</summary>
    public override bool IsComplete => _left > 0 && Tick >= _left + Leaving;
    public override Replay<PlayerCommand> CommandReplay { get; } = Route.Record();

    internal Vector3 Eye => _motor.Feet + new Vector3(0, EyeHeight, 0);
    internal Thing? Holding => _held < 0 ? null : _things[_held];
    /// <summary>The share of the boarded opening that is open.</summary>
    internal float Openness
    {
        get
        {
            float sum = 0;
            for (int i = 0; i < Room.Boards; i++) sum += _things[i].Gap;
            return sum / Room.Boards;
        }
    }

    protected override void OnReset()
    {
        _things = Thing.All();
        _world = new RigidWorld { AngularDamping = .4f, SleepVelocity = .02f };
        // One body for each solid keeps the contact pairs few.
        _room = _world.Add(RigidMotion.Static, [Solid(Room.Solids[0])], Room.Solids[0].Center);
        for (int i = 1; i < Room.Solids.Length; i++) _world.Add(RigidMotion.Static, [Solid(Room.Solids[i])], Room.Solids[i].Center);
        for (int i = 0; i < _things.Length; i++)
        {
            var thing = _things[i];
            thing.Body = _world.Add(thing.Pegged ? RigidMotion.Static : RigidMotion.Dynamic, thing.Shapes, thing.Home.At, thing.Home.Turn, .55f, .1f);
            thing.Status = thing.Pegged ? Status.Fixed : Status.Loose;
            thing.Now = thing.Before = thing.Home;
            if (!thing.Pegged) _world.Sleep(thing.Body);
        }
        // The shade is a flat eight-sided cone, 1.6 kg, hung from its cap.
        var points = new Vector3[16];
        for (int i = 0; i < 8; i++)
        {
            var (s, c) = SinCos(i * Math.PI / 4);
            points[i] = new(.17f * c, -.06f, .17f * s);
            points[i + 8] = new(.05f * c, .08f, .05f * s);
        }
        _lamp = _world.Add(RigidMotion.Dynamic, [RigidShape.Convex(ConvexHull.FromPoints(points), density: 280)], Room.Lamp, friction: .4f, restitution: .2f);
        _world.AddRope(_room, _lamp, Room.Hook, Room.Lamp + new Vector3(0, .1f, 0));
        _world.Sleep(_lamp);
        _lampNow = _lampBefore = new(Room.Lamp, Quaternion.Identity);
        // The maker pushes the stool, the bucket and what lies about. Small tools do not trip anyone.
        _motor = new(Room.Start, Body);
        _maker = _world.Add(RigidMotion.Kinematic, [RigidShape.Box(new(.21f, .78f, .21f))], Room.Start + new Vector3(0, .92f, 0), friction: .1f);
        _world.Ignore(_maker, _lamp);
        foreach (var thing in _things)
            if (thing.Board < 0 && thing.Name is not ("stool" or "bucket")) _world.Ignore(_maker, thing.Body);

        Room.Solids.CopyTo(_solids, 0);
        _held = Nothing;
        _aimed = Nothing;
        _music = _left = _swing = _struck = _far = _creak = _leaned = 0;
        _lit = true;
        _yaw = 0;
        _pitch = 0;
        _step = 0;
        _height = 0;
        _glow = _glowBefore = 1;
        Boards();
        _day = _dayBefore = Daylight();
        _camera.Look(0, 0);
        _camera.Cut(null, new(Room.Start));
        Listen();
        ResetView();
    }

    private static RigidShape Solid(PhysicsBox box) => RigidShape.Box(box.HalfSize);

    protected override void OnCommand(PlayerCommand command)
    {
        _yaw = command.AbsoluteLook ? command.LookX : _yaw + command.LookX;
        _pitch = Math.Clamp(command.AbsoluteLook ? command.LookY : _pitch + command.LookY, -1.3, 1.3);
        (_glowBefore, _dayBefore, _lampBefore) = (_glow, _day, _lampNow);
        foreach (var thing in _things) thing.Before = thing.Now;

        if (_left == 0)
        {
            Walk(command);
            var hit = Aim();
            _aimed = hit.What;
            if ((command.Pressed & PlayerButtons.Reload) != 0) Tidy();
            else if ((command.Pressed & PlayerButtons.Interact) != 0) Interact(hit.What);
            else if ((command.Pressed & PlayerButtons.Fire) != 0 && _swing == 0) Act(hit.What, hit.Distance);
        }
        if (_swing > 0 && --_swing == Swing - Contact) Strike();

        Carry();
        // The rope and the air slow the lamp, so it comes to rest in about a quarter of a minute.
        var lamp = _world[_lamp];
        if (!lamp.Sleeping)
        {
            _world.ApplyForce(_lamp, Scale(lamp.Velocity, -.32f * lamp.Mass));
            _world.ApplyTorque(_lamp, Scale(lamp.AngularVelocity, -.02f));
        }
        _world.Step();
        Follow();
        Boards();
        Knocks();

        _glow += ((_lit ? 1 : 0) - _glow) * .3f;
        // Eyes adapt over about half a second.
        _day += (Daylight() - _day) * .035f;
        if (_music > 0 && Tick - _music >= MusicTicks)
        {
            _music = 0;
            Emit(new("music-stopped", "music-box"));
        }
        _camera.Look((float)-_yaw, (float)-_pitch);
        _camera.Tick(new(_motor.Feet with { Y = _height }));
        Listen();
        if (_left > 0 && Tick == _left + Leaving) Emit(new("complete", "workshop"));
    }

    private void Walk(PlayerCommand command)
    {
        var (s, c) = SinCos(_yaw);
        float x = (float)command.MoveX, y = (float)command.MoveY, length = MathF.Sqrt(x * x + y * y);
        float speed = ((command.Held & PlayerButtons.Sprint) != 0 ? RunSpeed : WalkSpeed) / MathF.Max(1, length);
        // Only nailed boards stop the maker. A hanging one gives way.
        for (int i = 0; i < Room.Boards; i++)
        {
            float at = Room.BoardX(i), half = Room.BoardWidth / 2;
            _solids[Room.Solids.Length + i] = _things[i].Status == Status.Fixed
                ? PhysicsBox.FromBounds(new(at - half, 0, Room.BoardZ - .03f), new(at + half, Room.Lintel, Room.BoardZ + .03f))
                : PhysicsBox.FromBounds(new(at - half, -.3f, Room.BoardZ - .03f), new(at + half, -.2f, Room.BoardZ + .03f));
        }
        var feet = _motor.Feet;
        _motor.Traverse(new((s * y + c * x) * speed, (-c * y + s * x) * speed), _solids, stepHeight: .24f, acceleration: 14);
        var moved = _motor.Feet - feet;
        _height += (_motor.Feet.Y - _height) * .25f;
        if (_motor.Grounded)
        {
            float last = _step;
            _step += MathF.Sqrt(moved.X * moved.X + moved.Z * moved.Z);
            if ((int)(_step / .68f) != (int)(last / .68f)) Emit(new("step", "maker", Inside(_motor.Feet) ? "floor" : "grass"));
        }
        // The body that pushes things aside goes where the motor went. Hands that carry something big keep it away.
        bool free = _held < 0 || _things[_held].Name is not ("stool" or "bucket") && _things[_held].Board < 0;
        _world.SetEnabled(_maker, free);
        var target = _motor.Feet + new Vector3(0, .92f, 0);
        var off = target - _world[_maker].Position;
        if (Length(off) > .3f) _world.SetPose(_maker, target, Quaternion.Identity);
        else _world.SetVelocity(_maker, Scale(off, TicksPerSecond));
    }

    internal static bool Inside(Vector3 p) => p.Z > Room.North - .15f;

    /// <summary>How far eyes are adapted to daylight: outdoors fully, and in the room by what the wall lets in.</summary>
    private float Daylight()
    {
        float outside = Math.Clamp((Room.North + .5f - _motor.Feet.Z) / 1.4f, 0, 1);
        return MathF.Max(outside, .52f * Openness);
    }

    // ---- Hands

    private (int What, float Distance) Aim()
    {
        var eye = Eye;
        var along = Direction(_yaw, _pitch);
        // Nothing can be reached through a wall. A little slack finds what lies on a surface.
        float wall = float.PositiveInfinity;
        foreach (var box in Room.Solids) wall = MathF.Min(wall, Thing.Ray(eye, along, box.Min, box.Max));
        int best = Nothing;
        float nearest = MathF.Min(Reach, wall + .06f);
        void Offer(int what, float distance)
        {
            if (distance < nearest) (best, nearest) = (what, distance);
        }
        for (int i = 0; i < _things.Length; i++)
            if (i != _held && _things[i].Status != Status.Returning) Offer(i, _things[i].Hit(eye, along, _things[i].Board < 0 ? .03f : 0));
        Offer(LampThing, Thing.Ray(eye, along, _lampNow.At - new Vector3(.2f, .12f, .2f), _lampNow.At + new Vector3(.2f, .14f, .2f)));
        Offer(BoxThing, Thing.Ray(eye, along, Room.MusicBox - new Vector3(.13f, 0, .13f), Room.MusicBox + new Vector3(.13f, .2f, .13f)));
        Offer(DoorThing, Thing.Ray(eye, along, Room.Door - new Vector3(.45f, 1.05f, .02f), Room.Door + new Vector3(.45f, 1, .02f)));
        return (best, nearest);
    }

    /// <summary>Whether the thing in the hands is close enough to where it belongs, and the eyes are on that place.</summary>
    private bool AtHome(Thing thing)
    {
        if (!thing.Pegged) return false;
        var to = thing.Home.At - Eye;
        if (thing.Board >= 0) return MathF.Abs(to.X) < 1 && Length(to with { Y = 0 }) < 2 && Dot(Direction(_yaw, 0), to with { Y = 0 }) > .5f * Length(to with { Y = 0 });
        return Length(to) < 1.9f && Dot(Direction(_yaw, _pitch), to) > .85f * Length(to);
    }

    private void Interact(int what)
    {
        if (Holding is { } held)
        {
            if (AtHome(held)) Return(held);
            else
            {
                held.Status = Status.Loose;
                Emit(new("put-down", held.Name));
            }
            _held = Nothing;
            return;
        }
        switch (what)
        {
            case LampThing:
                _lit = !_lit;
                Emit(new("switched", "lamp", _lit ? "on" : "off"));
                break;
            case BoxThing:
                _music = Tick;
                Emit(new("wound", "music-box"));
                break;
            case DoorThing:
                _left = Tick;
                Emit(new("left", "maker"));
                break;
            case >= 0:
                var thing = _things[what];
                if (thing.Status is Status.Fixed && thing.Board >= 0)
                {
                    Emit(new("rejected", thing.Name, "nailed"));
                    break;
                }
                if (thing.Hinge >= 0) Drop(thing);
                _world.SetMotion(thing.Body, RigidMotion.Dynamic);
                thing.Status = Status.Held;
                _held = what;
                _far = 0;
                Emit(new("taken", thing.Name));
                break;
        }
    }

    private void Act(int what, float distance)
    {
        var along = Direction(_yaw, _pitch);
        if (Holding is { } held)
        {
            if (held.Strikes) _swing = Swing;
            else
            {
                held.Status = Status.Loose;
                _held = Nothing;
                _world.SetVelocity(held.Body, along * (held.Board >= 0 ? 2.2f : 4.2f) + new Vector3(0, .8f, 0), Rotate(new(-2.5f, 0, 0), Turn(Vector3.UnitY, -_yaw)));
                Emit(new("tossed", held.Name));
            }
            return;
        }
        var at = Eye + along * distance;
        if (what == LampThing)
        {
            Push(along);
            Emit(new("swung", "lamp"));
        }
        else if (what >= 0)
        {
            var thing = _things[what];
            float mass = _world[thing.Body].Mass;
            if (thing.Status != Status.Fixed) _world.ApplyImpulse(thing.Body, along * MathF.Min(14, 1.6f * mass), at);
            Emit(new("shoved", thing.Name));
        }
    }

    private void Push(Vector3 along)
    {
        float flat = MathF.Sqrt(along.X * along.X + along.Z * along.Z);
        if (flat < .05f) return;
        _world.ApplyImpulse(_lamp, new Vector3(along.X / flat, 0, along.Z / flat) * (1.75f * _world[_lamp].Mass));
    }

    /// <summary>The hammer lands. The first blow leaves a board on its last nail and the second takes it down.</summary>
    private void Strike()
    {
        var (what, distance) = Aim();
        var along = Direction(_yaw, _pitch);
        _struck = Tick;
        if (what == LampThing)
        {
            Push(along);
            Emit(new("swung", "lamp"));
        }
        if (what < 0) return;
        var thing = _things[what];
        var at = Eye + along * distance;
        if (thing.Board >= 0 && thing.Status == Status.Fixed)
        {
            _world.SetMotion(thing.Body, RigidMotion.Dynamic);
            thing.Hinge = _world.AddHinge(_room, thing.Body, thing.Home.At + new Vector3(0, Room.BoardHeight / 2 - .03f, 0), Vector3.UnitX, 0, 1.25f, 1.5f);
            thing.Status = Status.Hanging;
            Emit(new("loosened", thing.Name));
        }
        else if (thing.Hinge >= 0)
        {
            Drop(thing);
            Emit(new("fell", thing.Name));
        }
        else Emit(new("struck", thing.Name));
        if (thing.Status != Status.Fixed)
            _world.ApplyImpulse(thing.Body, along * MathF.Min(thing.Status == Status.Hanging ? 26 : 34, 2.4f * _world[thing.Body].Mass), at);
    }

    private void Drop(Thing board)
    {
        _world.RemoveJoint(board.Hinge);
        board.Hinge = -1;
        board.Status = Status.Loose;
    }

    private void Return(Thing thing)
    {
        if (thing.Hinge >= 0) Drop(thing);
        thing.Status = Status.Returning;
        thing.Since = Tick;
        thing.From = thing.Now;
        _world.SetEnabled(thing.Body, false);
        Emit(new("returned", thing.Name));
    }

    /// <summary>Everything goes back to where it belongs, and the boards are nailed up again.</summary>
    private void Tidy()
    {
        _held = Nothing;
        foreach (var thing in _things)
        {
            var off = thing.Now.At - thing.Home.At;
            if (thing.Status is Status.Fixed or Status.Returning || thing.Status == Status.Loose && !thing.Pegged && Length(off) < .03f) continue;
            Return(thing);
        }
        Emit(new("tidied", "workshop"));
    }

    // ---- What moves

    private void Carry()
    {
        if (Holding is not { } held) return;
        var body = _world[held.Body];
        var view = Mul(Turn(Vector3.UnitY, -_yaw), Turn(Vector3.UnitX, held.Board >= 0 ? _pitch * .35 : _pitch * .85));
        bool big = held.Name is "stool" or "bucket";
        var grip = held.Grip;
        var place = held.Board >= 0 ? new Vector3(.1f, -.25f, -1.15f) : big ? new Vector3(0, -.42f, -.85f) : new Vector3(.27f, -.24f, -.6f);
        if (_swing > 0)
        {
            // Wind up, then bring the head down onto the point in the middle of the view.
            float t = Swing - _swing, down = t < Contact ? t < 5 ? -.6f * t / 5 : -.6f + 1.9f * (t - 5) / (Contact - 5) : 1.3f * _swing / (Swing - Contact);
            grip = Mul(Turn(Vector3.UnitX, -down), grip);
            place += new Vector3(-.2f, .1f, -.3f) * MathF.Max(0, down);
        }
        var turn = Mul(view, grip);
        var target = Eye + Rotate(place, view) - Rotate(held.Held, turn);
        var middle = target + Rotate(Rotate(body.CenterOfMass - body.Position, Back(body.Orientation)), turn);
        var off = middle - body.CenterOfMass;
        // Something caught behind a post slips out of the hands.
        _far = Length(off) > 1.1f ? _far + 1 : 0;
        if (_far > 30)
        {
            held.Status = Status.Loose;
            Emit(new("put-down", held.Name));
            _held = Nothing;
            return;
        }
        var (rate, most) = held.Board >= 0 || big ? (11f, 3.2f) : (26f, 9f);
        var error = Mul(turn, Back(body.Orientation));
        float sign = error.W < 0 ? -2 : 2;
        _world.SetVelocity(held.Body, Shorten(Scale(off, rate), most) + new Vector3(0, 9.81f * Dt, 0), Shorten(Scale(new(error.X * sign, error.Y * sign, error.Z * sign), rate), 14));
    }

    /// <summary>Read the bodies back, and bring home what is on its way.</summary>
    private void Follow()
    {
        var lamp = _world[_lamp];
        _lampNow = new(lamp.Position, lamp.Orientation);
        // The hook creaks at the ends of a wide swing.
        float swing = lamp.Velocity.X * (lamp.Position.X - Room.Hook.X) + lamp.Velocity.Z * (lamp.Position.Z - Room.Hook.Z), wide = Wide;
        int side = swing > 0 ? 1 : -1;
        if (side != _leaned && side < 0 && wide > .1f && Tick - _creak > 20)
        {
            _creak = Tick;
            Emit(new("creak", "lamp"));
        }
        _leaned = side;
        foreach (var thing in _things)
        {
            if (thing.Status == Status.Fixed) continue;
            if (thing.Status != Status.Returning)
            {
                var body = _world[thing.Body];
                thing.Now = new(body.Position, body.Orientation);
                // Whatever is thrown over the wall comes back by itself.
                if (thing.Now.At.Y < -3 || thing.Now.At.Z < Room.YardNorth - 2) Return(thing);
                continue;
            }
            float t = (Tick - thing.Since) / (float)Glide;
            // A board waits in front of its place until nobody stands there.
            if (thing.Board >= 0 && t > .8f && MathF.Abs(_motor.Feet.Z - Room.BoardZ) < .3f && MathF.Abs(_motor.Feet.X - thing.Home.At.X) < .5f)
            {
                thing.Since++;
                continue;
            }
            float e = t >= 1 ? 1 : t * t * (3 - 2 * t);
            thing.Now = t >= 1 ? thing.Home : Pose.Lerp(thing.From, thing.Home, e);
            if (t < 1) continue;
            _world.SetPose(thing.Body, thing.Home.At, thing.Home.Turn);
            _world.SetVelocity(thing.Body, default);
            _world.SetEnabled(thing.Body, true);
            _world.SetMotion(thing.Body, thing.Pegged ? RigidMotion.Static : RigidMotion.Dynamic);
            thing.Status = thing.Pegged ? Status.Fixed : Status.Loose;
            Emit(new(thing.Board >= 0 ? "nailed" : "home", thing.Name));
        }
    }

    private float Wide => Length((_lampNow.At - Room.Lamp) with { Y = 0 });

    private void Boards()
    {
        for (int i = 0; i < Room.Boards; i++)
        {
            var board = _things[i];
            float gap = board.Status switch
            {
                Status.Fixed => 0,
                Status.Hanging => MathF.Min(1, MathF.Max(0, _world.Joint(board.Hinge).Angle)),
                _ => MathF.Min(1, Length(board.Now.At - board.Home.At) / .6f)
            };
            // Less than a millimeter of play is no gap.
            board.Gap = gap < .01f ? 0 : gap;
        }
        _gap.Open = Openness;
    }

    private void Knocks()
    {
        for (int i = 0; i < _world.ContactCount; i++)
        {
            var contact = _world.Contact(i);
            if (contact.Speed < .7f) continue;
            foreach (var thing in _things)
            {
                if (thing.Body != contact.BodyA && thing.Body != contact.BodyB || Tick < thing.Quiet || contact.BodyA == _maker || contact.BodyB == _maker) continue;
                thing.Quiet = Tick + 9;
                Emit(new("knock", thing.Name, contact.Speed > 2.2f ? "hard" : "soft"));
            }
        }
    }

    // ---- State

    private static double Q(float v) => Math.Round(v, 3);

    public override JsonObject State
    {
        get
        {
            var feet = _motor.Feet;
            var lamp = _world[_lamp];
            int nailed = 0, hanging = 0, down = 0, loose = 0;
            var places = new JsonObject();
            foreach (var thing in _things)
            {
                places[thing.Name] = new JsonArray(Q(thing.Now.At.X), Q(thing.Now.At.Y), Q(thing.Now.At.Z));
                if (thing.Board >= 0)
                {
                    if (thing.Status == Status.Fixed) nailed++;
                    else if (thing.Status == Status.Hanging) hanging++;
                    else down++;
                    continue;
                }
                if (Length(thing.Now.At - thing.Home.At) > .05f) loose++;
            }
            return new()
            {
                ["maker"] = new JsonObject
                {
                    ["x"] = Q(feet.X), ["y"] = Q(feet.Y), ["z"] = Q(feet.Z), ["yaw"] = Math.Round(_yaw, 3), ["pitch"] = Math.Round(_pitch, 3),
                    ["holds"] = Holding?.Name ?? "nothing", ["aims"] = Name(_aimed), ["left"] = _left > 0
                },
                ["lamp"] = new JsonObject
                {
                    ["on"] = _lit, ["x"] = Q(_lampNow.At.X), ["y"] = Q(_lampNow.At.Y), ["z"] = Q(_lampNow.At.Z), ["swing"] = Q(Wide), ["resting"] = lamp.Sleeping
                },
                ["wall"] = new JsonObject { ["nailed"] = nailed, ["hanging"] = hanging, ["down"] = down, ["open"] = Q(Openness) },
                ["tools"] = new JsonObject { ["moved"] = loose },
                ["places"] = places,
                ["music"] = new JsonObject { ["playing"] = _music > 0 },
                ["sound"] = new JsonObject
                {
                    ["room"] = _acoustics.RoomAt(Eye)?.Name ?? "outdoors", ["size"] = Q(_acoustics.Reverb.RoomSize), ["wet"] = Q(_acoustics.Reverb.Wet),
                    ["damping"] = Q(_acoustics.Reverb.Damping), ["birds"] = Q(1 - _acoustics.Trace(Birds, Eye).Occlusion)
                },
                ["bodies"] = _world.Digest().ToString("x16")
            };
        }
    }

    private string Name(int what) => what switch { LampThing => "lamp", BoxThing => "music-box", DoorThing => "door", >= 0 => _things[what].Name, _ => "nothing" };
}
