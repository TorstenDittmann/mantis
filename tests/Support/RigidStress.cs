using System.Numerics;
using Mantis.Core;

namespace Mantis.TestSupport;

/// <summary>Contact quality measured over one stress scenario.</summary>
public readonly record struct RigidStressReport(
    string Name, int Bodies, int Ticks, float MaxPenetration, int Tunneled, int SettledTick, int SleepingAtEnd,
    float MaxDrift, float MaxSpeedAtEnd, int MaxPoints, ulong Digest)
{
    /// <summary>The largest error of any holding joint in world units, apart from the time a repair takes.</summary>
    public float MaxJointDrift { get; init; }

    /// <summary>The largest hinge misalignment or limit overshoot in radians, apart from the time a repair takes.</summary>
    public float MaxJointAngle { get; init; }

    /// <summary>The largest error of any holding joint at the end, in world units or radians.</summary>
    public float JointErrorAtEnd { get; init; }

    /// <summary>Joints that broke under load.</summary>
    public int Breaks { get; init; }

    /// <summary>Repaired joints that pulled their bodies back into place.</summary>
    public int Recovered { get; init; }
}

/// <summary>
/// Repeatable rigid-body stress scenes: a tall stack, a pyramid, a pile of random convex hulls,
/// a pile of compound bodies, projectiles against thin walls, a heavy impact into a resting stack, a
/// suspended load, swinging doors, a mixed fall onto terrain that is then dug up, a truck on a rough trail, a rough sea and a room of traps on a
/// triangle mesh. The load and the doors
/// overload their joints, break them and repair them.
/// Each tick records penetration, tunneling and sleep, and the final digest shows reproducibility.
/// </summary>
public sealed class RigidStress
{
    public static IReadOnlyList<string> Names { get; } = ["stack", "pyramid", "hulls", "compound", "bullets", "impact", "load", "door", "hills", "trail", "water", "traps"];

    private readonly List<int> _tracked = [];
    private readonly List<Vector3> _start = [];
    private readonly Func<RigidStress, int, bool>? _escaped;
    private readonly HashSet<int> _tunneled = [];
    private readonly (int Tick, Action<RigidStress> Run)[] _events;
    private readonly HashSet<int> _reseating = [];
    // Terrain is not part of a save, so its edits are kept apart from the other events.
    private Terrain? _terrain;
    private (int Tick, Action<Terrain> Run)[] _digs = [];
    // Sets the controls before every tick.
    private Action<RigidStress>? _drive;
    private Buoyancy? _floats;
    // Asks the world questions after every tick and folds the answers into a hash.
    private Func<RigidStress, ulong>? _ask;
    private float _jointDrift, _jointAngle;
    private int _breaks, _recovered;
    private float _penetration;
    private int _settled = -1, _maxPoints;

    private RigidStress(string name, int ticks, Func<RigidStress, int, bool>? escaped = null,
        (int Tick, Action<RigidStress> Run)[]? events = null, RigidWorld? world = null)
    {
        Name = name;
        Ticks = ticks;
        _escaped = escaped;
        _events = events ?? [];
        World = world ?? new();
    }

    public string Name { get; }

    public int Ticks { get; }

    public int Tick { get; private set; }

    public RigidWorld World { get; }

    public bool IsComplete => Tick >= Ticks;

    /// <summary>A hash of the last tick's trigger events and query answers, or zero in a scene that asks nothing.</summary>
    public ulong Answers { get; private set; }

    /// <summary>Bodies whose drift, escape and speed the report follows.</summary>
    public IReadOnlyList<int> Tracked => _tracked;

    public static RigidStress Create(string name) => name switch
    {
        "stack" => Stack(),
        "pyramid" => Pyramid(),
        "hulls" => Hulls(),
        "compound" => Compound(),
        "bullets" => Bullets(),
        "impact" => Impact(),
        "load" => Load(),
        "door" => Door(),
        "hills" => Hills(),
        "trail" => Trail(),
        "water" => Sea(),
        "traps" => Traps(),
        _ => throw new ArgumentException($"Unknown scenario '{name}'. Use {string.Join(", ", Names)}.", nameof(name))
    };

    /// <summary>
    /// Build a scene again and continue from a <see cref="RigidWorld.Save"/> taken after the given tick. The
    /// world matches the original run from there on. The report covers only the ticks since the save.
    /// </summary>
    public static RigidStress Resume(string name, int tick, ReadOnlySpan<byte> save)
    {
        var run = Create(name);
        if (tick < 0 || tick > run.Ticks) throw new ArgumentOutOfRangeException(nameof(tick));
        foreach (var (at, dig) in run._digs)
            if (at < tick) dig(run._terrain!);
        // The waves follow from the tick, and this scene has no ripples at the start of a resumed run.
        for (int i = 0; run._floats is { } floats && i < tick; i++) floats.Water.Step();
        run.World.Restore(save);
        run.Tick = tick;
        return run;
    }

    public void Step()
    {
        if (IsComplete) return;
        foreach (var (tick, action) in _events)
            if (tick == Tick) action(this);
        foreach (var (tick, dig) in _digs)
            if (tick == Tick) dig(_terrain!);
        _drive?.Invoke(this);
        _floats?.Water.Step();
        _floats?.Step();
        World.Step();
        Tick++;
        Answers = _ask?.Invoke(this) ?? 0;
        var stats = World.Stats;
        // Contacts are measured before the solver runs, so they report the previous tick's result.
        _penetration = MathF.Max(_penetration, stats.MaxPenetration);
        _maxPoints = Math.Max(_maxPoints, stats.Points);
        if (_escaped is not null)
            for (int i = 0; i < _tracked.Count; i++)
                if (_escaped(this, i)) _tunneled.Add(i);
        MeasureJoints();
        bool resting = true;
        foreach (int id in _tracked) resting &= World[id].Sleeping;
        if (!resting) _settled = -1;
        else if (_settled < 0) _settled = Tick;
    }

    private void MeasureJoints()
    {
        for (int i = 0; i < World.JointCount; i++)
        {
            var joint = World.Joint(i);
            if (joint.BrokenTick == World.Tick) _breaks++;
            if (joint.Broken) continue;
            if (joint.Reseating)
            {
                _reseating.Add(i);
                continue;
            }
            if (_reseating.Remove(i)) _recovered++;
            _jointDrift = MathF.Max(_jointDrift, joint.Drift);
            _jointAngle = MathF.Max(_jointAngle, joint.AngularDrift);
        }
    }

    public void Run()
    {
        while (!IsComplete) Step();
    }

    public RigidStressReport Report()
    {
        float drift = 0, speed = 0, error = 0;
        int sleeping = 0;
        for (int i = 0; i < _tracked.Count; i++)
        {
            var body = World[_tracked[i]];
            var d = body.Position - _start[i];
            drift = MathF.Max(drift, MathF.Sqrt(d.X * d.X + d.Z * d.Z));
            speed = MathF.Max(speed, body.Velocity.Length());
            if (body.Sleeping) sleeping++;
        }
        for (int i = 0; i < World.JointCount; i++)
        {
            var joint = World.Joint(i);
            if (!joint.Broken) error = MathF.Max(error, MathF.Max(joint.Drift, joint.AngularDrift));
        }
        return new(Name, _tracked.Count, Tick, _penetration, _tunneled.Count, _settled, sleeping, drift, speed, _maxPoints,
            World.Digest())
        {
            MaxJointDrift = _jointDrift, MaxJointAngle = _jointAngle, JointErrorAtEnd = error,
            Breaks = _breaks, Recovered = _recovered
        };
    }

    private int Track(int id)
    {
        _tracked.Add(id);
        _start.Add(World[id].Position);
        return id;
    }

    private void Ground(float half = 20, float top = 0) =>
        World.Add(RigidMotion.Static, [RigidShape.Box(new(half, .5f, half))], new(0, top - .5f, 0));

    // A walled bin. The walls are tall enough that nothing leaves except through a wall.
    private void Bin(float half, float height = 6)
    {
        Ground(half + 1);
        const float wall = .25f;
        World.Add(RigidMotion.Static, [RigidShape.Box(new(wall, height, half + wall))], new(-half - wall, height, 0));
        World.Add(RigidMotion.Static, [RigidShape.Box(new(wall, height, half + wall))], new(half + wall, height, 0));
        World.Add(RigidMotion.Static, [RigidShape.Box(new(half, height, wall))], new(0, height, -half - wall));
        World.Add(RigidMotion.Static, [RigidShape.Box(new(half, height, wall))], new(0, height, half + wall));
    }

    // Below the floor or outside the walls means a body passed through a solid.
    private static Func<RigidStress, int, bool> Outside(float half) => (run, i) =>
    {
        var p = run.World[run._tracked[i]].CenterOfMass;
        return p.Y < 0 || MathF.Abs(p.X) > half || MathF.Abs(p.Z) > half;
    };

    private static RigidStress Stack()
    {
        var run = new RigidStress("stack", 600, Outside(20));
        run.Ground();
        for (int i = 0; i < 16; i++)
            run.Track(run.World.Add(RigidMotion.Dynamic, [RigidShape.Box(new(.5f))], new(0, .5f + i, 0)));
        return run;
    }

    private static RigidStress Pyramid()
    {
        var run = new RigidStress("pyramid", 600, Outside(20));
        run.Ground();
        const int Base = 12;
        for (int row = 0; row < Base; row++)
            for (int i = 0; i < Base - row; i++)
                run.Track(run.World.Add(RigidMotion.Dynamic, [RigidShape.Box(new(.5f))],
                    new(i - (Base - row - 1) * .5f, .5f + row, 0)));
        return run;
    }

    private static RigidStress Hulls()
    {
        var run = new RigidStress("hulls", 900, Outside(4));
        run.Bin(4);
        var random = new Lcg(0x4D414E54);
        var hulls = new ConvexHull[8];
        Span<Vector3> cloud = stackalloc Vector3[14];
        for (int h = 0; h < hulls.Length; h++)
        {
            for (int i = 0; i < cloud.Length; i++)
                cloud[i] = new Vector3(random.Range(-.45f, .45f), random.Range(-.3f, .3f), random.Range(-.4f, .4f));
            hulls[h] = ConvexHull.FromPoints(cloud);
        }
        for (int i = 0; i < 64; i++)
        {
            // Four layers of a 4×4 grid, a unit apart, so nothing overlaps at the start.
            var position = new Vector3(i % 4 * 1.5f - 2.25f + random.Range(-.2f, .2f), 1 + i / 16 * 1.1f,
                i / 4 % 4 * 1.5f - 2.25f + random.Range(-.2f, .2f));
            RigidShape shape = (i % 4) switch
            {
                0 => RigidShape.Sphere(random.Range(.2f, .35f)),
                1 => RigidShape.Box(new(random.Range(.15f, .4f), random.Range(.15f, .4f), random.Range(.15f, .4f))),
                _ => RigidShape.Convex(hulls[i % hulls.Length])
            };
            int id = run.World.Add(RigidMotion.Dynamic, [shape], position, random.Rotation());
            run.Track(id);
        }
        return run;
    }

    private static RigidStress Compound()
    {
        var run = new RigidStress("compound", 900, Outside(4));
        run.Bin(4);
        var random = new Lcg(0x434F4D50);
        RigidShape[][] kinds =
        [
            // An L-shaped bracket.
            [RigidShape.Box(new(.5f, .1f, .15f)), RigidShape.Box(new(.1f, .35f, .15f), new(-.4f, .45f, 0))],
            // A dumbbell: two heavy spheres on a light bar.
            [RigidShape.Sphere(.2f, new(-.45f, 0, 0), 4), RigidShape.Sphere(.2f, new(.45f, 0, 0), 4),
                RigidShape.Box(new(.35f, .05f, .05f))],
            // A stool: a top and four legs.
            [RigidShape.Box(new(.35f, .05f, .35f), new(0, .3f, 0)),
                RigidShape.Box(new(.05f, .25f, .05f), new(-.28f, 0, -.28f)), RigidShape.Box(new(.05f, .25f, .05f), new(.28f, 0, -.28f)),
                RigidShape.Box(new(.05f, .25f, .05f), new(-.28f, 0, .28f)), RigidShape.Box(new(.05f, .25f, .05f), new(.28f, 0, .28f))],
            // A tilted cross of two bars.
            [RigidShape.Box(new(.5f, .06f, .06f), rotation: new Quaternion(0, 0, .1741f, .9847f)),
                RigidShape.Box(new(.06f, .06f, .5f))]
        ];
        for (int i = 0; i < 40; i++)
        {
            // Layers of a 4×4 grid with room for every rotation.
            var position = new Vector3(i % 4 * 1.8f - 2.7f, 1 + i / 16 * 1.5f, i / 4 % 4 * 1.8f - 2.7f);
            run.Track(run.World.Add(RigidMotion.Dynamic, kinds[i % kinds.Length], position, random.Rotation()));
        }
        return run;
    }

    // Small fast projectiles at a wall 2.5 cm thick, including grazing angles and tumbling planks.
    private static RigidStress Bullets()
    {
        const float wallX = 10, thickness = .0125f;
        // A centroid past the far face went through. Inside the slab counts as penetration.
        var run = new RigidStress("bullets", 120, (r, i) => r.World[r._tracked[i]].CenterOfMass.X > wallX + 2 * thickness);
        run.World.Gravity = Vector3.Zero;
        run.World.Add(RigidMotion.Static, [RigidShape.Box(new(thickness, 20, 20))], new(wallX + thickness, 0, 0));
        float[] speeds = [100, 300, 600, 1200, 1800];
        // Head-on, 27° and 68° from the wall normal.
        Vector3[] directions = [Vector3.UnitX, Exact.Normalize(new Vector3(2, 0, 1)), Exact.Normalize(new Vector3(1, 0, 2.5f))];
        int lane = 0;
        foreach (float speed in speeds)
            foreach (var direction in directions)
            {
                // Vary the distance so impacts fall at different times within a tick.
                var origin = new Vector3(wallX, -16 + lane * 2.2f, 0) - direction * (5 + lane * .37f);
                RigidShape shape = (lane % 3) switch
                {
                    0 => RigidShape.Sphere(.05f, density: 8),
                    1 => RigidShape.Box(new(.05f), density: 8),
                    _ => RigidShape.Box(new(.4f, .02f, .05f))
                };
                int id = run.World.Add(RigidMotion.Dynamic, [shape], origin, restitution: .3f);
                run.World.SetVelocity(id, direction * speed, lane % 3 == 2 ? new Vector3(0, 80, 40) : Vector3.Zero);
                run.Track(id);
                lane++;
            }
        return run;
    }

    // A heavy ball at 60 units/s into a resting tower, which must settle again.
    private static RigidStress Impact()
    {
        int ball = -1;
        var run = new RigidStress("impact", 1200, Outside(12), events: [(120, r => r.World.SetVelocity(ball, new(60, 0, 0)))]);
        run.Bin(12);
        for (int i = 0; i < 8; i++)
            for (int j = 0; j < 2; j++)
                run.Track(run.World.Add(RigidMotion.Dynamic, [RigidShape.Box(new(.5f))], new(0, .5f + i, j - .5f)));
        ball = run.Track(run.World.Add(RigidMotion.Dynamic, [RigidShape.Sphere(.6f, density: 20)], new(-8, .6f, 0),
            restitution: .2f));
        return run;
    }

    // A crate hangs from a gantry by a spring hook and a rope, beside a weight on a chain of ropes. Both
    // swing, a falling ball overloads the crate's rope, and a repair hoists the crate from the floor.
    private static RigidStress Load()
    {
        int crate = -1, weight = -1, ball = -1, rope = -1, link = -1, pin = -1;
        var run = new RigidStress("load", 1800, Outside(12), events:
        [
            (120, r =>
            {
                r.World.ApplyImpulse(crate, new(2 * r.World[crate].Mass, 0, 0));
                r.World.ApplyImpulse(weight, new(0, 0, 4 * r.World[weight].Mass));
            }),
            (360, r =>
            {
                r.World.BreakJoint(pin);
                r.World.SetVelocity(ball, new(0, -20, 0));
            }),
            (420, r => r.World.BreakJoint(link)),
            (720, r =>
            {
                r.World.RepairJoint(rope);
                r.World.RepairJoint(link);
            })
        ], world: new RigidWorld { LinearDamping = .8f, AngularDamping = .5f });
        var world = run.World;
        run.Bin(12, 8);
        int beam = world.Add(RigidMotion.Static, [RigidShape.Box(new(5, .25f, .25f))], new(0, 9, 0));

        int hook = run.Track(world.Add(RigidMotion.Dynamic, [RigidShape.Sphere(.2f, density: 8)], new(-3, 7.5f, 0)));
        crate = run.Track(world.Add(RigidMotion.Dynamic, [RigidShape.Box(new(.6f), density: 2)], new(-3, 3.5f, 0)));
        world.AddSpring(beam, hook, new(-3, 8.75f, 0), new(-3, 7.5f, 0), hertz: 2, dampingRatio: .3f, minLength: .5f, maxLength: 2.5f);
        // Twelve times the crate's weight.
        rope = world.AddRope(hook, crate, new(-3, 7.5f, 0), new(-3, 4.1f, 0), breakForce: 12 * 9.81f * world[crate].Mass);
        // The ball waits on a rope of its own until that is cut.
        ball = run.Track(world.Add(RigidMotion.Dynamic, [RigidShape.Sphere(.5f, density: 8)], new(-2.1f, 7, 0)));
        pin = world.AddRope(beam, ball, new(-2.1f, 8.75f, 0), new(-2.1f, 7.5f, 0));

        int previous = beam;
        var top = new Vector3(3, 8.75f, 0);
        for (int i = 0; i < 8; i++)
        {
            var at = top - new Vector3(0, .5f, 0);
            int bead = run.Track(world.Add(RigidMotion.Dynamic, [RigidShape.Sphere(.12f, density: 8)], at));
            int joint = world.AddRope(previous, bead, top, at);
            if (i == 4) link = joint;
            (previous, top) = (bead, at);
        }
        weight = run.Track(world.Add(RigidMotion.Dynamic, [RigidShape.Box(new(.4f), density: 1)], top - new Vector3(0, .9f, 0)));
        world.AddRope(previous, weight, top, top - new Vector3(0, .5f, 0));
        return run;
    }

    // Two doors slam into their stops. A heavy ball then tears the first one off its hinge, while the
    // second one takes the same blow and holds. A repair hangs the first door again.
    private static RigidStress Door()
    {
        int weak = -1, strong = -1, hinge = -1;
        int[] balls = [-1, -1];
        // Along the face, toward open for a positive speed.
        void Push(RigidStress r, float speed)
        {
            foreach (int door in (ReadOnlySpan<int>)[weak, strong])
            {
                var body = r.World[door];
                r.World.ApplyImpulse(door, Exact.Scale(Exact.Rotate(body.Orientation, Vector3.UnitZ), speed * body.Mass), body.CenterOfMass);
            }
        }
        var run = new RigidStress("door", 1500, Outside(10), events:
        [
            (60, r => Push(r, 4)),
            (180, r => Push(r, -6)),
            (300, r =>
            {
                foreach (int ball in balls) r.World.SetVelocity(ball, new(0, 2, -30));
            }),
            (720, r => r.World.RepairJoint(hinge)),
            (900, r => Push(r, 4))
        ]);
        run.Bin(10);
        for (int i = 0; i < 2; i++)
        {
            float x = i * 6 - 3;
            int frame = run.World.Add(RigidMotion.Static, [RigidShape.Box(new(.1f, 1.2f, .1f))], new(x - .6f, 1.2f, 0));
            int door = run.Track(run.World.Add(RigidMotion.Dynamic, [RigidShape.Box(new(.5f, 1.1f, .04f), density: 4)], new(x, 1.15f, 0)));
            // Zero is closed. The hinge stops at 6° behind the frame and 115° open.
            int joint = run.World.AddHinge(frame, door, new(x - .5f, 1.15f, 0), -Vector3.UnitY, lower: -.1f, upper: 2,
                friction: .2f, breakForce: i == 0 ? 400 : float.PositiveInfinity);
            balls[i] = run.Track(run.World.Add(RigidMotion.Dynamic, [RigidShape.Sphere(.25f, density: 8)], new(x + .2f, .25f, 5)));
            if (i == 0) (weak, hinge) = (door, joint);
            else strong = door;
        }
        return run;
    }

    // Boxes, balls, hulls and brackets fall into a rough basin, slide together and settle. A pit then opens under them.
    private static RigidStress Hills()
    {
        var noise = new TerrainNoise(4711, 0, new TerrainLayer(24, 4, 3), new TerrainLayer(3, .5f));
        var terrain = new Terrain((x, z) => noise.Height(x, z) + .02f * (x * x + z * z), .5f);
        terrain.Stream(Vector2.Zero, 40);
        var run = new RigidStress("hills", 1200, (r, i) =>
        {
            var p = r.World[r._tracked[i]].CenterOfMass;
            return p.Y < terrain.Height(p.X, p.Z);
        }) { _terrain = terrain, _digs = [(700, t => t.Deform(Vector2.Zero, 6, -3))] };
        run.World.AddTerrain(terrain);
        var random = new Lcg(0x48494C4C);
        Span<Vector3> cloud = stackalloc Vector3[12];
        for (int i = 0; i < 60; i++)
        {
            for (int k = 0; k < cloud.Length; k++) cloud[k] = new(random.Range(-.6f, .6f), random.Range(-.4f, .4f), random.Range(-.5f, .5f));
            RigidShape[] shapes = (i % 4) switch
            {
                0 => [RigidShape.Box(new(random.Range(.3f, 1), random.Range(.1f, .5f), random.Range(.3f, .6f)))],
                1 => [RigidShape.Sphere(random.Range(.2f, .6f))],
                2 => [RigidShape.Convex(ConvexHull.FromPoints(cloud))],
                _ => [RigidShape.Box(new(.5f, .1f, .15f)), RigidShape.Box(new(.1f, .35f, .15f), new(-.4f, .45f, 0))]
            };
            float x = i % 8 * 2.5f - 8.75f, z = i / 8 * 2.5f - 8.75f;
            int id = run.Track(run.World.Add(RigidMotion.Dynamic, shapes, new(x, terrain.Height(x, z) + 2 + i % 3, z), random.Rotation()));
            run.World.SetVelocity(id, new(random.Range(-4, 4), random.Range(-10, 0), random.Range(-4, 4)));
        }
        return run;
    }

    // A truck drives a slalom over rough ground and through a stack of crates, brakes, backs up, drives on and parks.
    private static RigidStress Trail()
    {
        var noise = new TerrainNoise(304, 0, new TerrainLayer(36, 3, 2), new TerrainLayer(4, .35f, 2));
        var terrain = new Terrain((x, z) => noise.Height(x, z), .5f);
        terrain.Stream(new(0, 60), 90);
        var run = new RigidStress("trail", 1500, (r, i) =>
        {
            var p = r.World[r._tracked[i]].CenterOfMass;
            return p.Y < terrain.Height(p.X, p.Z);
        }) { _terrain = terrain };
        run.World.AddTerrain(terrain, .9f);
        var truck = new Vehicle(run.World, new()
        {
            Chassis = [RigidShape.Box(new(.8f, .2f, 1.7f), density: 600), RigidShape.Box(new(.75f, .35f, .8f), new(0, .55f, -.2f), density: 60)],
            Wheels =
            [
                new(new(.85f, -.25f, 1.25f), .42f, Steered: true), new(new(-.85f, -.25f, 1.25f), .42f, Steered: true),
                new(new(.85f, -.25f, -1.25f), .42f, Handbrake: true), new(new(-.85f, -.25f, -1.25f), .42f, Handbrake: true)
            ],
            TopSpeed = 14
        }, new(0, terrain.Height(0, 0) + 1.2f, 0));
        run.Track(truck.Chassis);
        for (int i = 0; i < truck.WheelCount; i++) run.Track(truck.WheelBody(i));
        for (int i = 0; i < 12; i++)
        {
            float x = i % 4 * 1.1f - 1.65f, z = 22 + i / 4 * 1.3f;
            run.Track(run.World.Add(RigidMotion.Dynamic, [RigidShape.Box(new(.4f), density: 40)], new(x, terrain.Height(x, z) + .6f, z)));
        }
        run._drive = r => truck.Drive(r.Tick switch
        {
            < 60 => new(Brake: 1),
            < 600 => new(.8f, r.Tick / 90 % 2 == 0 ? .35f : -.35f),
            < 780 => new(Brake: .8f),
            < 960 => new(-.7f, .5f),
            < 1200 => new(1, -.2f),
            _ => new(Brake: 1, Handbrake: true)
        });
        return run;
    }

    // Crates, balls, planks and a boat fall into a rough sea in front of a beach and drift ashore.
    private static RigidStress Sea()
    {
        var terrain = new Terrain((x, z) => -6 + MathF.Max(0, x + 10) * .25f, 1);
        var water = new Water(0, new WaterWaves(new(1, .2f), 18, 1.1f), new WaterBed(new(-64, -64), 128, terrain.Height, 129));
        var run = new RigidStress("water", 1200, (r, i) =>
        {
            var p = r.World[r._tracked[i]].CenterOfMass;
            return p.Y < terrain.Height(p.X, p.Z);
        });
        run._floats = new(run.World, water);
        run.World.AddTerrain(terrain);
        var random = new Lcg(0x57415445);
        for (int i = 0; i < 30; i++)
        {
            float density = random.Range(.2f, 1.3f);
            RigidShape[] shapes = (i % 4) switch
            {
                0 => [RigidShape.Box(new(random.Range(.3f, .8f), random.Range(.2f, .6f), random.Range(.3f, .6f)), density: density)],
                1 => [RigidShape.Sphere(random.Range(.2f, .6f), density: density)],
                2 => [RigidShape.Box(new(1.4f, .06f, .2f), density: .5f)],
                _ => [RigidShape.Box(new(1.2f, .15f, .5f), density: .3f), RigidShape.Box(new(.1f, .5f, .1f), new(0, .6f, 0), density: .3f)]
            };
            int id = run.Track(run.World.Add(RigidMotion.Dynamic, shapes, new(i % 6 * 3 - 20, 2 + i % 3, i / 6 * 3 - 6), random.Rotation()));
            run.World.SetVelocity(id, new(random.Range(-3, 3), random.Range(-8, 0), random.Range(-3, 3)));
        }
        return run;
    }

    // Every shape falls into a bowl of triangles with a motor-driven blade, a piston, a welded gallows and a weight
    // on a motor. Beams and plates report who touches them, and rays, casts and overlaps sweep the room.
    private static RigidStress Traps()
    {
        static float Height(float x, float z) => .04f * (x * x + z * z) + (((int)MathF.Floor(x) + (int)MathF.Floor(z) & 1) == 0 ? .12f : 0);
        const int half = 12;
        const float cell = .5f;
        var vertices = new List<Vector3>();
        var indices = new List<int>();
        for (int z = -half; z <= half; z++)
            for (int x = -half; x <= half; x++) vertices.Add(new(x * cell, Height(x * cell, z * cell), z * cell));
        for (int z = 0; z < 2 * half; z++)
            for (int x = 0; x < 2 * half; x++)
            {
                int a = z * (2 * half + 1) + x, c = a + 2 * half + 1;
                indices.AddRange([a, c, a + 1, a + 1, c, c + 1]);
            }
        // The lowest corner of the floor is at zero, so anything below it went through.
        var run = new RigidStress("traps", 1500, Outside(6));
        run.Bin(6);
        var world = run.World;
        const int Ghost = 1, Sensor = 2;
        world.SetLayersMeet(Ghost, Ghost, false);
        world.SetLayersMeet(Ghost, Sensor, false);
        int floor = world.Add(RigidMotion.Static, [RigidShape.Triangles(new(vertices.ToArray(), indices.ToArray()))], default);

        int blade = world.Add(RigidMotion.Dynamic, [RigidShape.Box(new(1.6f, .12f, .05f), density: 4), RigidShape.Cylinder(.15f, .2f, default, new(.7071068f, 0, 0, .7071068f), 4)], new(0, 2.4f, 0));
        int hinge = world.AddHinge(floor, blade, new(0, 2.4f, 0), Vector3.UnitZ);
        int piston = world.Add(RigidMotion.Dynamic, [RigidShape.Box(new(.2f, .5f, .8f), density: 3)], new(-5, 1.9f, -2));
        int slide = world.AddSlider(floor, piston, new(-5, 1.9f, -2), Vector3.UnitX, 0, 3);
        int post = world.Add(RigidMotion.Dynamic, [RigidShape.Capsule(.6f, .15f)], new(4.5f, 3, 4.5f));
        int arm = world.Add(RigidMotion.Dynamic, [RigidShape.Capsule(.5f, .1f, default, new(0, 0, .7071068f, .7071068f))], new(3.8f, 3.6f, 4.5f));
        world.AddWeld(floor, post, new(4.5f, 2.4f, 4.5f));
        world.AddWeld(post, arm, new(4.4f, 3.6f, 4.5f), breakTorque: 60);
        int weight = world.Add(RigidMotion.Dynamic, [RigidShape.Sphere(.3f, density: 3)], new(3, 4, -3));
        int crane = world.AddMotor(floor, weight, 60, 20);

        int beam = world.AddTrigger([RigidShape.Capsule(6, .02f, default, new(.7071068f, 0, 0, .7071068f))], new(-1.5f, .8f, 0), motion: RigidMotion.Kinematic, layer: Sensor);
        world.SetVelocity(beam, new(.12f, 0, 0));
        world.AddTrigger([RigidShape.Cylinder(.2f, 1)], new(0, .3f, 0));
        world.AddTrigger([RigidShape.Box(new(1, 1, 6))], new(-4, 2, 0), layer: Sensor);

        var random = new Lcg(0x54524150);
        Span<Vector3> cloud = stackalloc Vector3[12];
        for (int i = 0; i < 48; i++)
        {
            for (int k = 0; k < cloud.Length; k++) cloud[k] = new(random.Range(-.4f, .4f), random.Range(-.3f, .3f), random.Range(-.35f, .35f));
            RigidShape[] shapes = (i % 6) switch
            {
                0 or 3 => [RigidShape.Capsule(random.Range(.1f, .4f), random.Range(.12f, .25f))],
                1 or 4 => [RigidShape.Cylinder(random.Range(.08f, .3f), random.Range(.15f, .35f))],
                2 => [RigidShape.Convex(ConvexHull.FromPoints(cloud))],
                _ => [RigidShape.Capsule(.3f, .08f), RigidShape.Box(new(.2f, .1f, .15f), new(0, .4f, 0))]
            };
            int id = run.Track(world.Add(RigidMotion.Dynamic, shapes, new(i % 6 * 1.6f - 4, 3.6f + i / 24 * 1.5f, i / 6 % 4 * 1.8f - 2.7f), random.Rotation(), layer: i % 5 == 0 ? Ghost : 0));
            world.SetVelocity(id, new(random.Range(-2, 2), random.Range(-8, 0), random.Range(-2, 2)));
        }
        // The machines run for ten seconds and stop, so that the pile can settle.
        run._drive = r =>
        {
            if (r.Tick < 600)
            {
                r.World.RunJoint(hinge, r.Tick % 300 < 150 ? 5 : -5, 60);
                r.World.RunJoint(slide, r.Tick % 240 < 120 ? 2 : -2, 200);
                float round = r.Tick % 400 / 100f;
                r.World.MoveMotor(crane, round < 2 ? new(3 - 3 * round, 2.6f, -3) : new(3 * round - 9, 2.6f, -3));
            }
            if (r.Tick == 600)
            {
                r.World.RunJoint(hinge, 0, 60);
                r.World.RunJoint(slide, -1, 200);
            }
            if (r.Tick == 500) r.World.SetLayersMeet(Ghost, Ghost, true);
        };
        var hits = new List<RigidRayHit>();
        var bodies = new List<int>();
        run._ask = r =>
        {
            ulong hash = 14695981039346656037; // FNV-1a
            void Mix(uint value) => hash = (hash ^ value) * 1099511628211;
            void Hit(in RigidRayHit hit)
            {
                foreach (float f in (ReadOnlySpan<float>)[hit.Fraction, hit.Point.X, hit.Point.Y, hit.Point.Z, hit.Normal.X, hit.Normal.Y, hit.Normal.Z])
                    Mix(BitConverter.SingleToUInt32Bits(f));
                Mix((uint)hit.Body);
                Mix((uint)hit.Shape);
            }
            foreach (var e in r.World.TriggerEvents)
            {
                Mix((uint)e.Trigger);
                Mix((uint)e.Body);
                Mix(e.Entered ? 1u : 0);
            }
            float across = r.Tick % 120 * .08f - 4.8f;
            Vector3 from = new(-5.9f, .9f, across), to = new(5.9f, .5f, -across);
            var filter = new RigidFilter { Triggers = true };
            r.World.CastRayAll(from, to, hits, filter);
            if (r.World.TestRay(from, to, filter) != (hits.Count > 0 && hits[0].Fraction < 1))
                throw new InvalidOperationException($"Ray test disagrees with all hits at tick {r.Tick}.");
            foreach (var hit in hits) Hit(hit);
            RigidShape probe = (r.Tick % 4) switch
            {
                0 => RigidShape.Sphere(.3f),
                1 => RigidShape.Capsule(.4f, .2f),
                2 => RigidShape.Cylinder(.2f, .4f),
                _ => RigidShape.Box(new(.3f, .2f, .5f))
            };
            var turn = Exact.Normalize(new Quaternion(across, 1, .5f, 2));
            r.World.CastShapeAll(probe, new(across, 6, -3), new(-across, 0, 3), hits, turn);
            foreach (var hit in hits) Hit(hit);
            (from, to) = (new(across, 6, 2), new(across, -1, 2));
            filter = new() { Layers = RigidFilter.Only(0) };
            bool found = r.World.CastShape(probe, from, to, out var first, turn, filter);
            if (found) Hit(first);
            if (r.World.TestShape(probe, from, to, turn, filter) != found)
                throw new InvalidOperationException($"Shape test disagrees with nearest hit at tick {r.Tick}.");
            r.World.Overlap(probe, new(across, .8f, across * .5f), bodies, turn);
            foreach (int id in bodies) Mix((uint)id);
            return hash;
        };
        return run;
    }

    // Deterministic across runtimes, unlike System.Random's unseeded implementation.
    private struct Lcg(uint seed)
    {
        private uint _state = seed;

        public float Next()
        {
            _state = _state * 1664525 + 1013904223;
            return (_state >> 8) / 16777216f;
        }

        public float Range(float min, float max) => min + (max - min) * Next();

        public Quaternion Rotation()
        {
            var q = new Quaternion(Range(-1, 1), Range(-1, 1), Range(-1, 1), Range(-1, 1));
            return Exact.Normalize(q);
        }
    }
}

// Spelled out, so every runtime rounds the scenes alike. The solver has its own copy.
file static class Exact
{
    private static Vector3 Cross(Vector3 a, Vector3 b) =>
        new(a.Y * b.Z - a.Z * b.Y, a.Z * b.X - a.X * b.Z, a.X * b.Y - a.Y * b.X);

    public static Vector3 Scale(Vector3 v, float s) => new(v.X * s, v.Y * s, v.Z * s);

    public static Vector3 Normalize(Vector3 v)
    {
        float length = MathF.Sqrt(v.X * v.X + v.Y * v.Y + v.Z * v.Z);
        return new(v.X / length, v.Y / length, v.Z / length);
    }

    public static Quaternion Normalize(Quaternion q)
    {
        float length = MathF.Sqrt(q.X * q.X + q.Y * q.Y + q.Z * q.Z + q.W * q.W);
        return new(q.X / length, q.Y / length, q.Z / length, q.W / length);
    }

    public static Vector3 Rotate(Quaternion q, Vector3 v)
    {
        var u = new Vector3(q.X, q.Y, q.Z);
        var t = Scale(Cross(u, v), 2);
        return v + Scale(t, q.W) + Cross(u, t);
    }
}
