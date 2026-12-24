using System.Numerics;
using System.Text.Json.Nodes;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;

namespace MantisProject;

public enum MarkKind { Spray, Crest, Splash, Spark, Blast, Hiss }

/// <summary>Something that happened at a place, for the picture and the sound. Clock counts ticks of the storm.</summary>
public readonly record struct Mark(MarkKind Kind, int Clock, Vector3 Position, float Size, int Id);

/// <summary>A fire that burns on a piece of the pier until the piece goes under.</summary>
public readonly record struct Blaze(int Piece, Vector3 Offset, float Size, int Start, int End);

/// <summary>
/// Bring a boat home through a storm, past a pier that lightning sets on fire. Three stores of oil go up one after the
/// other, and the pier falls into the channel. The boat, the debris and the buoys float on the waves that the player
/// sees. Everything that happens is part of the simulation, so R brings back the moment of the bolt, and the pier falls
/// the same way again.
/// </summary>
public sealed partial class ProjectGame : CommandGame
{
    public const float StrikeLine = 49, RunSpeed = 5.2f;
    private const int Fuse = 48, SoundSpeed = 343;
    private static readonly WaterWaves Waves = new(new(-1, .34f), wavelength: 46, height: 3, spread: .5f, choppiness: .85f);
    private static readonly WaterBed Ground = new(new(-90, -130), 340, Harbour.Ground, 341);
    private static readonly WeatherTimeline Sky = new(seed: 23,
        new WeatherKey(0) { Rain = .75f, Storm = .8f, Wind = new(-9, 3), Gusts = .6f, Sun = 0 },
        new WeatherKey(900) { Rain = 1, Storm = 1, Wind = new(-13, 4.4f), Gusts = .8f, Sun = 0 });

    private readonly Water _water = new(level: 0, Waves, Ground) { Ripples = new(cells: 144, cellSize: .3f) };
    private RigidWorld _world = null!;
    private Buoyancy _floats = null!;
    private Structure _pier = null!;
    private int _boat;
    private readonly int[] _fell = new int[Harbour.Stores.Length];
    private readonly int[] _drums = new int[12], _buoys = new int[Harbour.Buoys.Length];
    private readonly List<Mark> _marks = [];
    private readonly List<Blaze> _blazes = [];
    private readonly List<(int Clock, string Kind, string Id, Vector3 At)> _sounds = [];
    private readonly List<WeatherEvent> _weather = [];
    private readonly Dictionary<int, JointPose> _before = [];
    private readonly Dictionary<int, int> _splashed = [];
    private int _clock, _struck, _blasts, _knocked, _slammed, _ids, _take, _upset, _knocks;
    private float _hull, _throttle, _rudder, _bowDepth;
    private bool _home, _gauge;
    private Moment _start = null!;
    private Moment? _bolt;

    // The boat and the water at one tick. The pier is whole at both moments that the game returns to.
    private sealed record Moment(int Clock, JointPose Boat, Vector3 Velocity, Vector3 Spin, byte[] Water, float Hull, float Throttle, float Rudder, int Knocks);

    public override string Title => "The Storm";
    public override string BindingId => "mantis.storm";
    public override bool SupportsViewSwitch => false;
    public override string ActionLabel => "Buoyancy";
    public override bool IsComplete => _home && _clock > _finished + 150;
    public override Replay<PlayerCommand> CommandReplay { get; } = Helm.Replay();
    private int _finished;

    public Water Water => _water;
    public Structure Pier => _pier;
    public IReadOnlyList<int> Drums => _drums;
    public IReadOnlyList<int> Buoys => _buoys;
    public IReadOnlyList<Mark> Marks => _marks;
    public IReadOnlyList<Blaze> Blazes => _blazes;
    public WeatherTimeline Weather => Sky;
    public int Boat => _boat;
    /// <summary>Ticks of the storm. They go back when the player repeats the strike.</summary>
    public int Clock => _clock;
    /// <summary>Counts how often the scene has been set up. The view drops what it remembers when it changes.</summary>
    public int Take => _take;
    /// <summary>When the bolt hit the crane, or -1.</summary>
    public int Struck => _struck;
    public float HullLeft => _hull;
    public float Throttle => _throttle;
    public float Rudder => _rudder;
    public bool Gauge => _gauge;
    public bool Home => _home;
    /// <summary>Where the fire has got to along the pier.</summary>
    public float Flame => _struck < 0 ? 0 : Harbour.Stores[0].X + MathF.Max(0, _clock - _struck - Fuse) / 60f * RunSpeed;
    public float Seconds(float blend) => MathF.Max(0, _clock - 1 + blend) / 60;
    public RigidBodyState Body(int id) => _world[id];
    public float Submerged => _floats.Submerged(_boat);

    /// <summary>A body between the previous tick (0) and the current one (1), at its origin.</summary>
    public JointPose Pose(int body, float blend)
    {
        var now = new JointPose(_world[body].Position, _world[body].Orientation);
        return _before.TryGetValue(body, out var then) ? JointPose.Lerp(then, now, blend) : now;
    }

    protected override void OnReset()
    {
        _start = new(0, new(new(-18, .3f, 3), Quaternion.Identity), new(3, 0, 0), default, new Water(0, Waves, Ground) { Ripples = new(144, .3f) }.Save(), 100, .6f, 0, 0);
        _bolt = null;
        _take = 0;
        _gauge = false;
        Stage(_start);
        _camera = default;
        Follow(new(), true);
    }

    /// <summary>Build the pier anew and put the boat and the sea back to a moment.</summary>
    private void Stage(Moment moment)
    {
        _take++;
        _clock = moment.Clock;
        _world = new();
        _world.Add(RigidMotion.Static, [RigidShape.Box(Harbour.Bed.HalfSize)], Harbour.Bed.Center);
        foreach (var mole in Harbour.Moles) _world.Add(RigidMotion.Static, [RigidShape.Box(mole.HalfSize)], mole.Center);
        for (int i = 0; i < Harbour.Rocks.Length; i++)
        {
            var rock = Harbour.Rocks[i];
            _world.Add(RigidMotion.Static, [RigidShape.Convex(Harbour.Rock(rock.Z, i))], new(rock.X, -.3f, rock.Y));
        }
        // Shelves of rock where the headland meets the water.
        for (int i = 0; i < 9; i++) _world.Add(RigidMotion.Static, [RigidShape.Box(new(6, 8, 10))], new(134 + 12 * i, 0, i == 0 ? -25 : -23));
        _boat = _world.Add(RigidMotion.Dynamic,
        [
            RigidShape.Convex(Harbour.Hull, density: .36f),
            // Engine, fuel and ballast low in the hull. The weight at both ends makes it slow to pitch.
            RigidShape.Box(new(.9f, .3f, .6f), new(-3.9f, -1, 0), density: 5),
            RigidShape.Box(new(1.2f, .22f, .35f), new(2.6f, -1.05f, 0), density: 5),
        ], moment.Boat.Position, moment.Boat.Rotation, friction: .25f);
        _world.SetVelocity(_boat, moment.Velocity, moment.Spin);
        for (int i = 0; i < _buoys.Length; i++)
        {
            var at = Harbour.Buoys[i];
            _buoys[i] = _world.Add(RigidMotion.Dynamic,
                [RigidShape.Convex(Harbour.Buoy, density: .4f), RigidShape.Box(new(.08f, .9f, .08f), new(0, 1.3f, 0), density: .3f),
                 RigidShape.Box(new(.16f, .5f, .16f), new(0, -.9f, 0), density: 7)], new(at.X, 0, at.Y));
            _world.AddRope(0, _buoys[i], new(at.X, Harbour.SeaBed, at.Y), new(at.X, -1.4f, at.Y), 7.4f);
        }
        _pier = new(Harbour.Pier, _world);
        for (int i = 0; i < _drums.Length; i++)
        {
            // Four stand in front of each shed.
            var store = Harbour.Stores[i / 4];
            _drums[i] = _world.Add(RigidMotion.Dynamic, [RigidShape.Convex(Harbour.Drum, density: .45f)],
                new(store.X - 1.4f + .95f * (i % 4), Harbour.DeckTop + .6f, Harbour.PierZ + 1.75f), friction: .5f);
        }
        _floats = new(_world, _water) { SplashSpeed = 2 };
        _water.Restore(moment.Water);
        (_hull, _throttle, _rudder, _knocks) = (moment.Hull, moment.Throttle, moment.Rudder, moment.Knocks);
        (_struck, _blasts, _upset, _bowDepth, _finished) = (-1, 0, 0, 0, 0);
        (_knocked, _slammed) = (-1000, -1000);
        _home = false;
        _marks.Clear();
        _blazes.Clear();
        _sounds.Clear();
        _splashed.Clear();
        _ids = 0;
        Remember();
    }

    private void Remember()
    {
        _before.Clear();
        void Keep(int id) => _before[id] = new(_world[id].Position, _world[id].Orientation);
        Keep(_boat);
        foreach (int id in _drums) Keep(id);
        foreach (int id in _buoys) Keep(id);
        if (_struck < 0) return;
        for (int p = 0; p < _pier.Design.Pieces.Count; p++)
            if (_pier.State(p) == StructurePieceState.Loose) Keep(_pier.Body(p));
    }

    protected override void OnCommand(PlayerCommand input)
    {
        if ((input.Pressed & (PlayerButtons.Interact | PlayerButtons.Use)) != 0) _gauge = !_gauge;
        bool cut = (input.Pressed & PlayerButtons.Reload) != 0;
        if (cut) Repeat("asked");
        Remember();
        _clock++;
        var boat = _world[_boat];
        if (_struck < 0 && boat.Position.X > StrikeLine)
        {
            // The first strike starts from the same fresh pier as every repeat, so they all go the same way.
            // A repeat has already set the scene.
            if (_bolt == null)
            {
                _bolt = new(_clock - 1, new(boat.Position, boat.Orientation), boat.Velocity, boat.AngularVelocity, _water.Save(), _hull, _throttle, _rudder, _knocks);
                Stage(_bolt);
                _clock++;
            }
            Strike();
        }
        if (_struck >= 0) Burn();
        Steer(input);
        var focus = _world[_boat].Position;
        _water.Ripples!.Focus = new(focus.X + 5, focus.Z - 2);
        _water.Step();
        _floats.Step();
        _world.Step();
        _pier.Step();
        cut |= Observe();
        Hear();
        Follow(input, cut);
    }

    /// <summary>Go back to the bolt, or to the start if it has not fallen yet.</summary>
    private void Repeat(string why)
    {
        Stage(_bolt ?? _start);
        Emit(new("repeated", _bolt != null ? "strike" : "start", why == "asked" ? null : why));
    }

    private void Strike()
    {
        _struck = _clock;
        Emit(new("struck", "crane"));
        Sound("thunder", "crane", Harbour.CraneTop);
        _pier.Damage(Harbour.CraneTop, 3, .3f);
        Light(Nearest(Harbour.Crane), new(.5f, .2f, 0), .9f);
    }

    // The flame runs along the pier. Each store blows up when it gets there.
    private void Burn()
    {
        int age = _clock - _struck;
        while (_blasts < Harbour.Stores.Length && Flame >= Harbour.Stores[_blasts].X && age >= Fuse) Explode(_blasts++);
        // Bay after bay gives way behind each blast, toward the shore.
        for (int i = 0; i < _blasts; i++)
        {
            int since = _clock - _fell[i];
            if (since > 0 && since % 38 == 0 && since / 38 is >= 1 and <= 3)
            {
                float x = Harbour.Stores[i].X + 1 + 5.5f * (since / 38);
                var at = new Vector3(x, 2.4f, Harbour.PierZ - .6f);
                string bay = $"bay-{(int)((x - Harbour.Head) / Harbour.Bay)}";
                _pier.Damage(at, radius: 5.5f, amount: 3, speed: 2);
                Emit(new("gave-way", bay));
                Sound("cracked", bay, at);
            }
        }
        if (age > Fuse && age % 6 == 0 && _blasts < Harbour.Stores.Length)
            Record(MarkKind.Spark, new(Flame, Harbour.DeckTop + .1f, Harbour.PierZ + 1.4f), .5f);
    }

    private void Explode(int store)
    {
        var at = Harbour.Stores[store] + new Vector3(0, .8f, 0);
        _fell[store] = _clock;
        // A push from behind throws the pier toward the channel.
        _pier.Damage(at + new Vector3(0, -.4f, -1.6f), radius: 7.5f, amount: 3.2f, speed: 8);
        _pier.Damage(new(at.X, 1, Harbour.PierZ), radius: 8.5f, amount: 2.4f, speed: 2);
        if (store == 0)
        {
            // The crane's foot gives way, and the crane falls over the channel behind the boat.
            _pier.Break(Harbour.CraneFoot);
            for (int k = 1; k < 6; k++)
            {
                int body = _pier.Body(Harbour.CraneFoot + k);
                if (_pier.State(Harbour.CraneFoot + k) == StructurePieceState.Loose) _world.ApplyImpulse(body, new(0, 0, _world[body].Mass * (.7f * k)));
            }
        }
        foreach (int id in _drums)
        {
            var body = _world[id];
            var away = body.Position - at;
            float distance = MathF.Sqrt(Vector3.Dot(away, away));
            if (distance < 6) _world.ApplyImpulse(id, (away / distance + new Vector3(0, .7f, .5f)) * (body.Mass * 8 * (1 - distance / 6)), body.Position + new Vector3(0, .15f, .1f));
        }
        Record(MarkKind.Blast, at, 1);
        Emit(new("exploded", $"store-{store}"));
        Sound("blast", $"store-{store}", at);
        for (int k = 0; k < 5; k++)
        {
            var spot = new Vector3(at.X + 2.7f * (k - 2) + .8f * (Harbour.Chance(store, k) - .5f), Harbour.DeckTop, Harbour.PierZ + 2.6f * (Harbour.Chance(k, store + 9) - .5f));
            int piece = Nearest(spot);
            Light(piece, spot - _pier.Pose(piece).Position, k == 2 ? 2.1f : 1.1f + .5f * Harbour.Chance(k, store));
        }
    }

    private int Nearest(Vector3 to)
    {
        int best = 0;
        float least = float.PositiveInfinity;
        for (int p = 0; p < _pier.Design.Pieces.Count; p++)
        {
            if (Harbour.Parts[p] != Harbour.Part.Deck) continue;
            var d = _pier.Pose(p).Position - to;
            if (Vector3.Dot(d, d) < least) (least, best) = (Vector3.Dot(d, d), p);
        }
        return best;
    }

    private void Light(int piece, Vector3 offset, float size) => _blazes.Add(new(piece, offset, size, _clock, int.MaxValue));

    private void Record(MarkKind kind, Vector3 at, float size) => _marks.Add(new(kind, _clock, at, size, ++_ids));

    private void Sound(string kind, string id, Vector3 at)
    {
        // Sound needs its time. Light does not.
        var way = at - _world[_boat].Position;
        _sounds.Add((_clock + (int)MathF.Round(MathF.Sqrt(Vector3.Dot(way, way)) / SoundSpeed * 60), kind, id, at));
    }

    private void Hear()
    {
        for (int i = 0; i < _sounds.Count; i++)
        {
            if (_sounds[i].Clock > _clock) continue;
            Emit(new(_sounds[i].Kind, _sounds[i].Id));
            _heardAt = _sounds[i].At;
            _sounds.RemoveAt(i--);
        }
        _weather.Clear();
        Sky.Events(_clock - 1, _clock, _weather);
        foreach (var e in _weather) Emit(new(e.Kind == WeatherEventKind.Thunder ? "far-thunder" : "lightning", $"strike-{e.Strike}"));
    }

    private void Steer(PlayerCommand input)
    {
        float ahead = _home ? .25f : (float)Math.Clamp(input.MoveY, -.5, 1), turn = (float)Math.Clamp(input.MoveX, -1, 1);
        _throttle += Math.Clamp(ahead - _throttle, -.012f, .012f);
        _rudder += Math.Clamp(turn - _rudder, -.03f, .03f);
        var body = _world[_boat];
        var frame = Frame(body.Orientation);
        var bow = Flat(frame.Bow);
        var right = new Vector3(-bow.Z, 0, bow.X);
        // The sea that the boat pushes aside resists every heave, pitch and roll. That is what makes a heavy boat calm.
        // The boat goes up and down with the water under its whole length, so a short wave moves it less than a long one.
        float wet = MathF.Min(1, 2.5f * Submerged), mass = body.Mass, lift = 0;
        for (int k = -1; k <= 1; k++)
            if (_water.Sample(body.Position.X + bow.X * 4.5f * k, body.Position.Z + bow.Z * 4.5f * k, out var under)) lift += under.Wave.Y / 3;
        _world.ApplyForce(_boat, new(0, mass * Heave * wet * (lift - body.Velocity.Y), 0));
        var spin = body.AngularVelocity;
        float roll = Vector3.Dot(spin, frame.Bow), pitch = Vector3.Dot(spin, frame.Side);
        _world.ApplyTorque(_boat, (frame.Bow * (-roll * 5) + frame.Side * (-pitch * 75)) * (mass * wet));
        var stern = body.Position + frame.Bow * -6 - frame.Up * 1;
        if (!_water.Sample(stern.X, stern.Z, out var here) || here.Height < stern.Y) return;   // The screw is out of the water.
        float speed = Vector3.Dot(body.Velocity, bow);
        _world.ApplyForce(_boat, bow * (_throttle * Thrust * mass), stern with { Y = body.CenterOfMass.Y - .3f });
        // The rudder works on the wash of the screw and on the boat's own speed.
        float bite = _rudder * (.3f * MathF.Max(_throttle, 0) + .08f * speed) * mass;
        _world.ApplyForce(_boat, right * -bite, stern with { Y = body.CenterOfMass.Y });
        _world.ApplyTorque(_boat, new(0, -5 * mass * body.AngularVelocity.Y, 0));
    }

    private const float Heave = 4.8f, Thrust = 2.6f;

    private static Vector3 Flat(Vector3 v)
    {
        float length = MathF.Sqrt(v.X * v.X + v.Z * v.Z);
        return length > 1e-4f ? new(v.X / length, 0, v.Z / length) : Vector3.UnitX;
    }

    /// <summary>The axes of a body, from basic arithmetic alone.</summary>
    public static (Vector3 Bow, Vector3 Up, Vector3 Side) Frame(Quaternion q) =>
    (
        new(1 - 2 * (q.Y * q.Y + q.Z * q.Z), 2 * (q.X * q.Y + q.W * q.Z), 2 * (q.X * q.Z - q.W * q.Y)),
        new(2 * (q.X * q.Y - q.W * q.Z), 1 - 2 * (q.X * q.X + q.Z * q.Z), 2 * (q.Y * q.Z + q.W * q.X)),
        new(2 * (q.X * q.Z + q.W * q.Y), 2 * (q.Y * q.Z - q.W * q.X), 1 - 2 * (q.X * q.X + q.Y * q.Y))
    );

    /// <summary>What the step did: spray at the bow, splashes, knocks, fires that went under and the way home. True when the boat was lost and the scene starts again.</summary>
    private bool Observe()
    {
        var body = _world[_boat];
        var frame = Frame(body.Orientation);
        var stem = body.Position + frame.Bow * 6.2f + frame.Up * .3f;
        if (_water.Sample(stem.X, stem.Z, out var sea))
        {
            float depth = sea.Height - stem.Y, plunge = (depth - _bowDepth) * 60;
            if (_bowDepth <= 0 && depth > 0 && plunge > 1.3f && _clock - _slammed > 24)
            {
                _slammed = _clock;
                Record(MarkKind.Spray, new(stem.X, sea.Height, stem.Z), MathF.Min(plunge / 4, 1.5f));
                Emit(new("slammed", "bow"));
            }
            _bowDepth = depth;
        }
        // Wind tears the tops off waves around the boat.
        if (_clock % 5 == 0)
        {
            float x = body.Position.X - 12 + 62 * Harbour.Chance(_clock, 1), z = body.Position.Z - 30 + 60 * Harbour.Chance(_clock, 2);
            if (_water.Sample(x, z, out var crest) && crest.Height > .85f && crest.Depth > 3) Record(MarkKind.Crest, new(x, crest.Height, z), MathF.Min(crest.Height / 1.6f, 1.3f));
        }
        foreach (var splash in _floats.Splashes)
        {
            // A plank that bobs through the surface splashes once, not on every tick.
            if (splash.Body == _boat || _splashed.TryGetValue(splash.Body, out int since) && _clock - since < 30) continue;
            _splashed[splash.Body] = _clock;
            float size = Math.Clamp(splash.Radius * .35f * splash.Speed / 5, .25f, 1.8f);
            Record(MarkKind.Splash, splash.Position, size);
            if (size > .5f) Emit(new("splashed", $"body-{splash.Body}"));
        }
        for (int i = 0; i < _blazes.Count; i++)
        {
            var blaze = _blazes[i];
            if (blaze.End != int.MaxValue || _pier.State(blaze.Piece) == StructurePieceState.Standing) continue;
            if (_floats.Submerged(_pier.Body(blaze.Piece)) < .3f) continue;
            var at = _pier.Pose(blaze.Piece).Position;
            _blazes[i] = blaze with { End = _clock };
            Record(MarkKind.Hiss, at, blaze.Size);
            Emit(new("quenched", $"fire-{i}"));
        }
        for (int i = 0; i < _world.ContactCount && _clock - _knocked > 40; i++)
        {
            var contact = _world.Contact(i);
            if (contact.BodyA != _boat && contact.BodyB != _boat || contact.Speed < 1.6f || Array.IndexOf(_buoys, contact.BodyA) >= 0 || Array.IndexOf(_buoys, contact.BodyB) >= 0) continue;
            float mass = _world[contact.BodyA == _boat ? contact.BodyB : contact.BodyA] is { Motion: RigidMotion.Dynamic } other ? MathF.Min(other.Mass, 6) : 6;
            _knocked = _clock;
            _knocks++;
            _hull = MathF.Max(0, _hull - Math.Clamp(contact.Speed * mass * .8f, .5f, 35));
            Emit(new("knocked", "boat"));
        }
        _marks.RemoveAll(m => _clock - m.Clock > (m.Kind == MarkKind.Blast ? 1200 : 300));
        _upset = frame.Up.Y < .1f ? _upset + 1 : 0;
        if (!_home && body.Position.X > Harbour.Mouth && body.Position.Z is > Harbour.NorthLight and < Harbour.SouthLight)
        {
            _home = true;
            _finished = _clock;
            Emit(new("home", "boat"));
        }
        if (_home || _hull > 0 && _upset <= 150) return false;
        Repeat(_hull <= 0 ? "holed" : "capsized");
        return true;
    }

    // The camera follows behind the boat and leans toward the pier when something happens there.
    private (Vector3 Eye, Vector3 Target, float Yaw, float Pitch, float Away) _camera, _cameraBefore;
    private int _looked;

    private void Follow(PlayerCommand input, bool cut)
    {
        _cameraBefore = _camera;
        var body = _world[_boat];
        var bow = Flat(Frame(body.Orientation).Bow);
        var (eye, target, yaw, pitch, away) = _camera;
        if (cut) (_looked, away) = (0, 0);
        if (input.LookX != 0 || input.LookY != 0) _looked = 180;
        else if (_looked > 0) _looked--;
        yaw = (yaw + (float)input.LookX) * (_looked > 0 ? 1 : .96f);
        pitch = Math.Clamp((pitch - (float)input.LookY) * (_looked > 0 ? 1 : .96f), -.25f, .9f);
        // Look toward the burning pier for a while after the bolt and each blast.
        float call = 0;
        if (_struck >= 0)
        {
            float since = (_clock - _struck) / 60f;
            call = Math.Clamp(since * 3, 0, 1) * Math.Clamp((20 - since) / 3, 0, 1);
        }
        away += (call - away) * .035f;
        var pier = new Vector3(Math.Clamp(Flame + 3, Harbour.Head, Harbour.Root), 4.5f, Harbour.PierZ);
        var to = pier - body.Position;
        float lean = _looked > 0 ? 0 : away * .32f * Math.Clamp((to.X * bow.X + to.Z * bow.Z + 6) / 12, 0, 1);
        var gaze = Flat(Vector3.Lerp(bow, Flat(to), lean));
        float c = MathF.Cos(yaw), s = MathF.Sin(yaw);
        gaze = new(gaze.X * c - gaze.Z * s, 0, gaze.X * s + gaze.Z * c);
        float distance = 18, height = 5.2f + 12 * pitch;
        var wantEye = body.Position - gaze * distance + new Vector3(0, height, 0);
        // Keep the eye above the waves.
        if (_water.Sample(wantEye.X, wantEye.Z, out var sea)) wantEye.Y = MathF.Max(wantEye.Y, sea.Height + 2.4f);
        var wantTarget = body.Position + gaze * 9 + new Vector3(0, 2.6f - 2 * pitch + 2.6f * away * (_looked > 0 ? 0 : 1), 0);
        _camera = cut || eye == default ? (wantEye, wantTarget, 0, 0, 0)
            : (Ease(eye, wantEye, .07f, .035f), Ease(target, wantTarget, .09f, .03f), yaw, pitch, away);
        if (cut) _cameraBefore = _camera;

        static Vector3 Ease(Vector3 from, Vector3 to, float flat, float up) =>
            new(from.X + (to.X - from.X) * flat, from.Y + (to.Y - from.Y) * up, from.Z + (to.Z - from.Z) * flat);
    }

    public CameraPose Camera(float blend) => new(Vector3.Lerp(_cameraBefore.Eye, _camera.Eye, blend), Vector3.Lerp(_cameraBefore.Target, _camera.Target, blend), 57 * MathF.PI / 180);

    // Degrees from the sine of an angle. The series holds to a tenth of a degree up to 50 degrees and is the same everywhere.
    private static float Degrees(float sine)
    {
        float x = Math.Clamp(sine, -1, 1), s = x * x;
        return 57.29578f * x * (1 + s * (1 / 6f + s * (3 / 40f + s * (15 / 336f + s * 105 / 3456f))));
    }

    /// <summary>How the boat lies in the water: degrees of heel to starboard and of the bow above level, and meters of hull below the surface.</summary>
    public (float Heel, float Pitch, float Draft, float Wave) Trim
    {
        get
        {
            var body = _world[_boat];
            var frame = Frame(body.Orientation);
            _water.Sample(body.Position.X, body.Position.Z, out var here);
            return (Degrees(-frame.Side.Y), Degrees(frame.Bow.Y), here.Height - (body.Position.Y - 1.6f * frame.Up.Y), here.Height);
        }
    }

    public override JsonObject State
    {
        get
        {
            var body = _world[_boat];
            var trim = Trim;
            int standing = 0, loose = 0, afloat = 0;
            double sum = 0;
            for (int p = 0; p < _pier.Design.Pieces.Count; p++)
            {
                if (_pier.State(p) == StructurePieceState.Standing) standing++;
                else
                {
                    loose++;
                    if (_floats.Submerged(_pier.Body(p)) is > .05f and < .98f) afloat++;
                }
                var at = _pier.Pose(p).Position;
                sum += at.X + 2.0 * at.Y + 3.0 * at.Z;
            }
            return new()
            {
                ["boat"] = new JsonObject
                {
                    ["x"] = Q(body.Position.X), ["y"] = Q(body.Position.Y), ["z"] = Q(body.Position.Z), ["speed"] = Q(Vector3.Dot(body.Velocity, Flat(Frame(body.Orientation).Bow))),
                    ["hull"] = Q(_hull), ["knocks"] = _knocks, ["home"] = _home,
                },
                ["buoyancy"] = new JsonObject
                {
                    ["submerged"] = Q(_floats.Submerged(_boat)), ["heel"] = Q(trim.Heel), ["pitch"] = Q(trim.Pitch), ["draft"] = Q(trim.Draft), ["wave"] = Q(trim.Wave), ["shown"] = _gauge,
                },
                ["pier"] = new JsonObject
                {
                    ["standing"] = standing, ["loose"] = loose, ["afloat"] = afloat, ["moving"] = _pier.Moving, ["sum"] = Math.Round(sum, 2),
                },
                ["storm"] = new JsonObject
                {
                    ["clock"] = _clock, ["struck"] = _struck >= 0, ["blasts"] = _blasts, ["fires"] = _blazes.Count(b => b.End == int.MaxValue), ["take"] = _take,
                    ["world"] = $"{_world.Digest():x16}",
                },
            };
        }
    }

    // Adding zero turns a negative zero into a plain one, which browsers print the same way.
    private static float Q(float n) => MathF.Round(n, 2) + 0f;

    private View? _view;

    /// <summary>One picture of everything that shows up later: the bolt, the blast, fire, spray and the drawing of the hull.</summary>
    public override IEnumerable<Scene> Looks(bool is3D, float aspect)
    {
        // Another boat starts right before the strike, so that this one stays at its start.
        var scout = new ProjectGame { _view = _view ??= new(this), Output = Output };
        scout.Reset();
        scout.Stage(scout._start with { Boat = new(new(StrikeLine - .2f, .3f, 3), Quaternion.Identity) });
        scout._gauge = true;
        for (int tick = 0; tick < 100; tick++)
        {
            scout.Step(default);
            if (tick is 0 or 8 or 56 or 62 or 80 or 99) yield return scout.Draw(is3D, aspect, 0, 1);
        }
        // Near the surface the water also draws the view from below.
        scout._camera.Eye.Y = 1;
        yield return scout.Draw(is3D, aspect, 0, 1);
    }

    public override Scene Draw(bool is3D, float aspect, float yaw, float blend) => (_view ??= new(this)).Draw(this, blend, aspect);
}
