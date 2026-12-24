using System.Numerics;
using System.Runtime.InteropServices;
using System.Text.Json.Nodes;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;
using static MantisProject.Track;

namespace MantisProject;

/// <summary>
/// Four karts race three laps through a vegetable garden, with one to four players at the same screen. The game drives the
/// karts that nobody sits in, so a player can join or leave in any tick.
/// </summary>
public sealed class ProjectGame : PartyGame, ICheckpointableGame
{
    /// <summary>Ticks before the start, after the last player's finish, that the others have once somebody is home, and to hold a button to leave.</summary>
    public const int Countdown = 240, RollOut = 300, Patience = 1200, LeaveTicks = 45;
    public const int Field = 4, Laps = 3;
    internal const int Tomatoes = 9, MostPeas = 24, PushTicks = 55, SpinTicks = 66, SafeTicks = 100, Handful = 3;
    internal const float TomatoRadius = .62f, PeaSpeed = 46, PeaRadius = .3f;
    private const PlayerButtons FireButtons = PlayerButtons.Fire | PlayerButtons.Sprint;
    private const float Second = 1 / 60f;

    private static readonly (TriangleMesh Path, TriangleMesh Hoses) Solid = Surfaces();
    private static readonly RigidShape Tomato = RigidShape.Sphere(TomatoRadius, density: 14);
    // Where the tomatoes have rolled to, as a part of the lap and a lane.
    private static readonly (float Way, float Left)[] Fallen =
        [(.215f, 3.4f), (.222f, 4.1f), (.23f, 2.9f), (.55f, -3.9f), (.556f, -3), (.563f, -4.2f), (.765f, 3.8f), (.77f, 2.8f), (.777f, 4)];

    private RigidWorld _world = null!;
    private readonly Vehicle[] _cars = new Vehicle[Field];
    private readonly Kart[] _karts = new Kart[Field];
    private readonly Pea[] _peas = new Pea[MostPeas];
    private readonly int[] _props = new int[Tomatoes];
    // The tick in which each pod is ripe again.
    private readonly int[] _pods = new int[PodRows.Length * PodLanes.Length];
    // Every drawn body one tick ago. Draw blends from there.
    private readonly JointPose[] _before = new JointPose[Field * 5 + Tomatoes];
    private int _bumped, _first;

    public override string Title => "Kerfuffle";
    public override bool SupportsViewSwitch => false;
    public override string BindingId => "mantis.kerfuffle";
    public override int MaxPlayers => Field;
    public override CommandBindings BindingsFor(int player) => player == 0 ? CommandBindings.LeftHand : CommandBindings.RightHand;
    public override Replay<PartyCommand> PartyReplay { get; } = Drive.Load();

    internal ReadOnlySpan<Kart> Karts => _karts;
    internal ReadOnlySpan<Pea> Peas => _peas;
    internal Vehicle Vehicle(int kart) => _cars[kart];
    internal bool Ripe(int pod) => Tick >= _pods[pod];
    internal double Moment(float blend) => TickAt(blend);
    /// <summary>Which lap a kart is in, from 1.</summary>
    internal int LapOf(int kart) => Math.Clamp((int)MathF.Floor(_karts[kart].Way / Lap) + 1, 1, Laps);
    internal bool Racing => Tick > Countdown;
    internal bool Over { get; private set; }
    internal int EndTick { get; private set; }
    internal Effects Effects { get; } = new();

    /// <summary>What the game itself would do with a kart now. The recorded race is made with it.</summary>
    public PlayerCommand Advice(int kart) => Pilot.Drive(this, kart);

    public override bool IsComplete => Over && Tick >= EndTick + RollOut;

    protected override void OnReset()
    {
        _world = new();
        _world.Add(RigidMotion.Static, [RigidShape.Box(new(400, 1, 400))], new(0, -1, 0), friction: .5f);
        _world.Add(RigidMotion.Static, [RigidShape.Triangles(Solid.Path)], Vector3.Zero, friction: .9f);
        _world.Add(RigidMotion.Static, [RigidShape.Triangles(Solid.Hoses)], Vector3.Zero, friction: .01f);
        for (int i = 0; i < Field; i++)
        {
            float way = -4 - 3.4f * i, left = i % 2 == 0 ? 1.8f : -1.8f;
            var grid = Track.At(way);
            _cars[i] = new(_world, KartDesign.Design, grid.At(left, KartDesign.Stand), grid.Rotation);
            _karts[i] = new() { Way = way, Left = left, Rank = i, Look = grid.Ahead, LookBefore = grid.Ahead };
        }
        for (int i = 0; i < Tomatoes; i++)
            _props[i] = _world.Add(RigidMotion.Dynamic, [Tomato], Track.At(Fallen[i].Way * Lap).At(Fallen[i].Left, TomatoRadius + .01f), friction: .6f);
        Array.Clear(_peas);
        Array.Clear(_pods);
        (_bumped, _first, Over, EndTick) = (0, 0, false, 0);
        Remember();
        Effects.Reset();
    }

    protected override void OnSeat(int player, SeatState before, SeatState after)
    {
        _karts[player].Leaving = 0;
        if (after == SeatState.Away) Emit(new("unplugged", Name(player)));
        else if (after == SeatState.Playing) Emit(new(before == SeatState.Away ? "back" : "joined", Name(player)));
    }

    internal static string Name(int kart) => $"kart{kart + 1}";

    protected override void OnCommands(ReadOnlySpan<PlayerCommand> players)
    {
        Remember();
        if (Tick < Countdown && Tick % 60 == 0) Emit(new("ready", "lights"));
        if (Tick == Countdown) Emit(new("go", "lights"));
        for (int i = 0; i < Field; i++)
        {
            ref var kart = ref _karts[i];
            // A kart without a player, or one that is home, gets the game's own driver. A player who is away only coasts.
            var command = Seats[i] == SeatState.Empty || kart.Home > 0 ? Pilot.Drive(this, i) : players[i];
            kart.Leaving = Seats[i] == SeatState.Playing && (players[i].Held & PlayerButtons.Inventory) != 0 ? kart.Leaving + 1 : 0;
            if (kart.Leaving >= LeaveTicks)
            {
                kart.Leaving = 0;
                RemovePlayer(i);
                Emit(new("left", Name(i)));
            }
            Steer(i, command);
        }
        _world.Step();
        for (int i = 0; i < Field; i++) Watch(i);
        Roll();
        Bump();
        Place();
        Effects.Advance(this);
    }

    // What a toy kart has and a real one does not: slides that charge a push, petals that push, and air that holds it down.
    private void Steer(int index, PlayerCommand input)
    {
        ref var k = ref _karts[index];
        var car = _cars[index];
        var body = car.Body;
        Vector3 up = Rotate(body.Orientation, Vector3.UnitY), forward = Rotate(body.Orientation, Vector3.UnitZ), velocity = body.Velocity;
        float speed = Size(velocity), steer = (float)input.MoveX, throttle = (float)input.MoveY;
        bool go = Racing && k.Spin == 0;
        if (!go) (steer, throttle) = (0, 0);

        if (go && (input.Pressed & FireButtons) != 0 && k.Peas > 0 && k.Home == 0)
            for (int i = 0; i < MostPeas; i++)
                if (_peas[i].Owner == 0)
                {
                    _peas[i] = new() { Owner = index + 1, Way = k.Way + 1.6f, Left = k.Left };
                    k.Peas--;
                    Emit(new("fired", Name(index)));
                    break;
                }

        bool slide = go && k.Air < 6 && speed > 9 && (input.Held & PlayerButtons.Jump) != 0;
        if (slide && k.Slide == 0 && MathF.Abs(steer) > .2f) k.Slide = steer > 0 ? 1 : -1;
        if (k.Slide != 0 && !slide)
        {
            // Let go: a long slide pays.
            if (k.Charge > .4f && go)
            {
                k.Push = Math.Max(k.Push, (int)(k.Charge * PushTicks));
                Emit(new("pushed", Name(index)));
            }
            (k.Slide, k.Charge) = (0, 0);
        }
        if (k.Slide != 0)
        {
            k.Charge = Math.Min(1, k.Charge + Second / 1.1f);
            // The rear steps out toward the bend, whatever the stick does.
            float rate = -(k.Slide * 1.25f + steer * 1.05f);
            float yaw = Dot(body.AngularVelocity, up);
            _world.SetVelocity(car.Chassis, velocity, body.AngularVelocity + up * ((rate - yaw) * .2f));
        }
        else if (k.Air == 0 && MathF.Abs(k.Left) > Edge - 1.5f && speed > 1)
        {
            // Beside the hose it turns along the track, so that nobody gets stuck nose first.
            float outward = Dot(forward, Track.At(k.Way).Left) * Math.Sign(k.Left);
            if (outward > .05f) _world.SetVelocity(car.Chassis, velocity, body.AngularVelocity + up * (Math.Sign(k.Left) * -outward * .5f));
        }
        else if (k.Air > 4)
        {
            // Land on the wheels.
            var spin = Cross(up, Track.At(k.Way).Up) * 5;
            _world.SetVelocity(car.Chassis, velocity, body.AngularVelocity + (spin - body.AngularVelocity) * .08f);
        }

        var push = velocity * (-.0085f * speed);
        if (k.Push > 0 && k.Spin == 0) push += forward * 10;
        if (go && k.Home == 0 && throttle > 0)
        {
            // Those behind go a little faster, so that four friends stay close.
            float lead = 0;
            foreach (var other in _karts) lead = Math.Max(lead, other.Way - k.Way);
            push += forward * (Math.Min(1, lead / 80) * 1.7f);
        }
        if (k.Air == 0) push -= up * (6 + .02f * speed * speed);
        _world.ApplyImpulse(car.Chassis, push * (car.Mass * Second), body.CenterOfMass);
        car.Drive(new(throttle, steer, Racing ? k.Spin > 0 ? .45f : 0 : 1));

        k.Steer += (steer - k.Steer) * .2f;
        if (k.Push > 0) k.Push--;
        if (k.Safe > 0) k.Safe--;
        if (k.Spin > 0) k.Spin--;
    }

    private void Watch(int index)
    {
        ref var k = ref _karts[index];
        var car = _cars[index];
        var body = car.Body;
        int touching = 0;
        for (int i = 0; i < 4; i++) if (car.Wheel(i).Grounded) touching++;
        if (touching > 1 && k.Air > 16) Emit(new("landed", Name(index)));
        k.Air = touching > 1 ? 0 : k.Air + 1;

        k.Way = Nearest(body.Position, k.Way);
        var place = Track.At(k.Way);
        var off = body.Position - place.Position;
        k.Left = Dot(off, place.Left);
        bool over = Dot(Rotate(body.Orientation, Vector3.UnitY), place.Up) < .3f, out_ = MathF.Abs(k.Left) > Edge + .6f || Dot(off, off) > 14 * 14;
        k.Lost = over || out_ ? k.Lost + 1 : 0;
        k.Stuck = Racing && k.Spin == 0 && Seats[index] != SeatState.Away && Size(body.Velocity) < 1.2f ? k.Stuck + 1 : 0;
        if (k.Lost > 50 || k.Stuck > 200)
        {
            // Back to the middle of the track.
            car.Place(place.At(0, KartDesign.Stand + .1f), place.Rotation);
            (k.Lost, k.Stuck, k.Air, k.Spin, k.Safe, k.Left, k.Look, k.Slide, k.Charge) = (0, 0, 0, 0, SafeTicks, 0, place.Ahead, 0, 0);
            Emit(new("returned", Name(index)));
            Remember(index);
        }

        for (int row = 0; row < PodRows.Length; row++)
            if (Within(PodRows[row], k.Way, .9f))
                for (int lane = 0; lane < PodLanes.Length; lane++)
                {
                    int pod = row * PodLanes.Length + lane;
                    if (!Ripe(pod) || MathF.Abs(k.Left - PodLanes[lane]) > 1.15f || k.Peas == Handful || k.Home > 0) continue;
                    _pods[pod] = Tick + 240;
                    k.Peas = Handful;
                    Emit(new("picked", Name(index)));
                }
        for (int i = 0; i < Petals.Length; i++)
            if (k.Push < PushTicks - 20 && Within(Petals[i] + PetalLength / 2, k.Way, PetalLength / 2) && MathF.Abs(k.Left - PetalLanes[i]) < PetalHalf + .4f && Racing)
            {
                k.Push = PushTicks;
                Emit(new("pushed", Name(index)));
            }

        if (k.Home == 0 && k.Way >= Laps * Lap)
        {
            k.Home = Tick;
            if (_first == 0) _first = Tick;
            Emit(new("finished", Name(index)));
        }
        // The camera looks where the kart goes, and a little later than it.
        var ahead = Rotate(body.Orientation, Vector3.UnitZ);
        if (Size(body.Velocity) > 5 && Dot(body.Velocity, ahead) > 0) ahead = Unit(ahead + Unit(body.Velocity));
        k.Look = Unit(k.Look + (ahead - k.Look) * .11f);
    }

    private static bool Within(float place, float way, float reach)
    {
        float d = way - place + Lap / 2;
        d -= MathF.Floor(d / Lap) * Lap;
        return MathF.Abs(d - Lap / 2) <= reach;
    }

    // Peas follow the track, so a shot down a bend finds its way.
    private void Roll()
    {
        for (int i = 0; i < MostPeas; i++)
        {
            ref var pea = ref _peas[i];
            if (pea.Owner == 0) continue;
            pea.Way += PeaSpeed * Second;
            if (++pea.Age > 110) { pea = default; continue; }
            for (int j = 0; j < Field; j++)
            {
                ref var k = ref _karts[j];
                if (j == pea.Owner - 1 || k.Home > 0 || MathF.Abs(k.Way - pea.Way) > 1.5f || MathF.Abs(k.Left - pea.Left) > 1.15f) continue;
                // One lap behind is still in the way, but only a kart in the same place is hit.
                if (k.Safe == 0)
                {
                    (k.Spin, k.Safe, k.Push, k.Slide, k.Charge) = (SpinTicks, SpinTicks + SafeTicks, 0, 0, 0);
                    Emit(new("hit", Name(j)));
                }
                pea = default;
                break;
            }
        }
    }

    private void Bump()
    {
        if (_bumped > 0) _bumped--;
        for (int i = 0; i < Field && _bumped == 0; i++)
            for (int j = i + 1; j < Field; j++)
            {
                RigidBodyState a = _cars[i].Body, b = _cars[j].Body;
                Vector3 apart = b.Position - a.Position, closing = a.Velocity - b.Velocity;
                if (Dot(apart, apart) > 2.3f * 2.3f || Dot(closing, Unit(apart)) < 2.2f) continue;
                Emit(new("bumped", Name(i)));
                Emit(new("bumped", Name(j)));
                _bumped = 25;
                break;
            }
    }

    private void Place()
    {
        for (int i = 0; i < Field; i++)
        {
            int rank = 0;
            for (int j = 0; j < Field; j++) if (j != i && Before(_karts[j], _karts[i])) rank++;
            _karts[i].Rank = rank;
        }
        if (Over) return;
        bool racing = false, anyone = false;
        for (int i = 0; i < Field; i++)
            if (Seats[i] != SeatState.Empty) (anyone, racing) = (true, racing || _karts[i].Home == 0);
        if (_first > 0 && (anyone && !racing || Tick >= _first + Patience)) (Over, EndTick) = (true, Tick);

        static bool Before(in Kart a, in Kart b) => (a.Home > 0, b.Home > 0) switch
        {
            (true, true) => a.Home < b.Home,
            (true, false) => true,
            (false, true) => false,
            _ => a.Way > b.Way
        };
    }

    private JointPose Now(int body)
    {
        int id = body < Field * 5 ? body % 5 == 0 ? _cars[body / 5].Chassis : _cars[body / 5].WheelBody(body % 5 - 1) : _props[body - Field * 5];
        var state = _world[id];
        return new(state.Position, state.Orientation);
    }

    private void Remember()
    {
        for (int i = 0; i < _before.Length; i++) _before[i] = Now(i);
        for (int i = 0; i < Field; i++) _karts[i].LookBefore = _karts[i].Look;
    }

    // A kart that was put somewhere else does not slide there.
    private void Remember(int kart)
    {
        for (int i = 0; i < 5; i++) _before[kart * 5 + i] = Now(kart * 5 + i);
        _karts[kart].LookBefore = _karts[kart].Look;
    }

    /// <summary>A body between the previous tick (0) and the current one (1): each kart with its four wheels, then the tomatoes.</summary>
    internal JointPose Pose(int body, float blend) => JointPose.Lerp(_before[body], Now(body), blend);

    public override JsonObject State
    {
        get
        {
            var karts = new JsonArray();
            for (int i = 0; i < Field; i++)
            {
                ref readonly var k = ref _karts[i];
                var at = _cars[i].Body.Position;
                karts.Add((JsonNode)new JsonObject
                {
                    ["x"] = Q(at.X),
                    ["y"] = Q(at.Y),
                    ["z"] = Q(at.Z),
                    ["speed"] = Q(_cars[i].Speed),
                    ["way"] = Q(k.Way),
                    ["left"] = Q(k.Left),
                    ["lap"] = LapOf(i),
                    ["place"] = k.Rank + 1,
                    ["peas"] = k.Peas,
                    ["push"] = k.Push,
                    ["spin"] = k.Spin,
                    ["finished"] = k.Home
                });
            }
            return new()
            {
                ["karts"] = karts,
                ["race"] = new JsonObject { ["clock"] = Math.Round(Math.Max(0, Tick - Countdown) / 60.0, 2), ["over"] = Over },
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
        foreach (int value in (ReadOnlySpan<int>)[_bumped, _first, Over ? 1 : 0, EndTick]) w.Write(value);
        w.Write(MemoryMarshal.AsBytes<Kart>(_karts));
        w.Write(MemoryMarshal.AsBytes<Pea>(_peas));
        w.Write(MemoryMarshal.AsBytes<int>(_pods));
        w.Write(MemoryMarshal.AsBytes<JointPose>(_before));
        return stream.ToArray();
    }

    public void RestoreCheckpoint(ReadOnlySpan<byte> data)
    {
        using var r = new BinaryReader(new MemoryStream(data.ToArray()));
        _world.Restore(r.ReadBytes(r.ReadInt32()));
        (_bumped, _first, Over, EndTick) = (r.ReadInt32(), r.ReadInt32(), r.ReadInt32() != 0, r.ReadInt32());
        r.BaseStream.ReadExactly(MemoryMarshal.AsBytes<Kart>(_karts));
        r.BaseStream.ReadExactly(MemoryMarshal.AsBytes<Pea>(_peas));
        r.BaseStream.ReadExactly(MemoryMarshal.AsBytes<int>(_pods));
        r.BaseStream.ReadExactly(MemoryMarshal.AsBytes<JointPose>(_before));
        Effects.Return(Tick);
    }

    /// <summary>The player whom an event is about, so that only their controller shakes.</summary>
    public override int? PlayerFor(GameEvent item) => KartOf(item);
    internal static int? KartOf(GameEvent item) => item.ObjectId is { Length: 5 } id && id.StartsWith("kart", StringComparison.Ordinal) ? id[4] - '1' : null;

    public override Rumble? RumbleFor(GameEvent item) => item.Kind switch
    {
        "hit" => new(.9f, .6f, 350),
        "bumped" => new(.5f, .4f, 140),
        "landed" => new(.5f, .3f, 140),
        "pushed" => new(.15f, .4f, 260),
        "picked" => new(0, .3f, 70),
        "go" => new(.4f, .4f, 200),
        _ => null
    };

    public override AudioListener Listener => Sounds.Listener;
    public override SpatialSound? SpatialSoundFor(GameEvent item) => Sounds.For(this, item);
    public override void Loops(AudioLoops loops) => Sounds.Loops(this, loops);

    private View? _view;

    /// <summary>One picture of everything that shows up during a race, for one player and for more. Hosts prepare them while the game loads.</summary>
    public override IEnumerable<Scene> Looks(bool is3D, float aspect)
    {
        // Another race stands at the start, so that this one stays as it is.
        var scout = new ProjectGame { _view = _view ??= new(), Output = Output };
        scout.Reset();
        foreach (int players in new[] { 1, 2, 4 })
        {
            scout.StepParty(new() { Seats = PartySeats.Of(players) });
            foreach (ref var kart in scout._karts.AsSpan()) (kart.Push, kart.Peas) = (30, 1);
            scout._peas[0] = new() { Owner = 1, Way = 6 };
            scout.Effects.Rehearse(scout.Tick, Track.At(4).At(0, 1));
            yield return scout.Draw(is3D, aspect, 0, 1);
        }
    }

    public override Scene Draw(bool is3D, float aspect, float yaw, float blend) => (_view ??= new()).Draw(this, blend, aspect);
}
