using System.Numerics;

namespace Mantis.Core;

/// <summary>Contact quality measured over one stress scenario.</summary>
public readonly record struct RigidStressReport(
    string Name, int Bodies, int Ticks, float MaxPenetration, int Tunneled, int SettledTick, int SleepingAtEnd,
    float MaxDrift, float MaxSpeedAtEnd, int MaxPoints, ulong Digest);

/// <summary>
/// Repeatable rigid-body stress scenes: a tall stack, a pyramid, a pile of random convex hulls,
/// a pile of compound bodies, projectiles against thin walls and a heavy impact into a resting stack.
/// Each tick records penetration, tunneling and sleep, and the final digest shows reproducibility.
/// </summary>
public sealed class RigidStress
{
    public static IReadOnlyList<string> Names { get; } = ["stack", "pyramid", "hulls", "compound", "bullets", "impact"];

    private readonly List<int> _tracked = [];
    private readonly List<Vector3> _start = [];
    private readonly Func<RigidStress, int, bool>? _escaped;
    private readonly HashSet<int> _tunneled = [];
    private readonly Action<RigidStress>? _event;
    private readonly int _eventTick;
    private float _penetration;
    private int _settled = -1, _maxPoints;

    private RigidStress(string name, int ticks, Func<RigidStress, int, bool>? escaped = null, int eventTick = -1,
        Action<RigidStress>? onEvent = null)
    {
        Name = name;
        Ticks = ticks;
        _escaped = escaped;
        _eventTick = eventTick;
        _event = onEvent;
    }

    public string Name { get; }

    public int Ticks { get; }

    public int Tick { get; private set; }

    public RigidWorld World { get; } = new();

    public bool IsComplete => Tick >= Ticks;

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
        _ => throw new ArgumentException($"Unknown scenario '{name}'. Use {string.Join(", ", Names)}.", nameof(name))
    };

    public void Step()
    {
        if (IsComplete) return;
        if (Tick == _eventTick) _event!(this);
        World.Step();
        Tick++;
        var stats = World.Stats;
        // Contacts are measured before the solver runs, so they report the previous tick's result.
        _penetration = MathF.Max(_penetration, stats.MaxPenetration);
        _maxPoints = Math.Max(_maxPoints, stats.Points);
        if (_escaped is not null)
            for (int i = 0; i < _tracked.Count; i++)
                if (_escaped(this, i)) _tunneled.Add(i);
        bool resting = true;
        foreach (int id in _tracked) resting &= World[id].Sleeping;
        if (!resting) _settled = -1;
        else if (_settled < 0) _settled = Tick;
    }

    public void Run()
    {
        while (!IsComplete) Step();
    }

    public RigidStressReport Report()
    {
        float drift = 0, speed = 0;
        int sleeping = 0;
        for (int i = 0; i < _tracked.Count; i++)
        {
            var body = World[_tracked[i]];
            var d = body.Position - _start[i];
            drift = MathF.Max(drift, MathF.Sqrt(d.X * d.X + d.Z * d.Z));
            speed = MathF.Max(speed, body.Velocity.Length());
            if (body.Sleeping) sleeping++;
        }
        return new(Name, _tracked.Count, Tick, _penetration, _tunneled.Count, _settled, sleeping, drift, speed, _maxPoints,
            World.Digest());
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
        Vector3[] directions = [Vector3.UnitX, RigidMath.Normalize(new Vector3(2, 0, 1)), RigidMath.Normalize(new Vector3(1, 0, 2.5f))];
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
        var run = new RigidStress("impact", 1200, Outside(12), eventTick: 120,
            onEvent: r => r.World.SetVelocity(ball, new(60, 0, 0)));
        run.Bin(12);
        for (int i = 0; i < 8; i++)
            for (int j = 0; j < 2; j++)
                run.Track(run.World.Add(RigidMotion.Dynamic, [RigidShape.Box(new(.5f))], new(0, .5f + i, j - .5f)));
        ball = run.Track(run.World.Add(RigidMotion.Dynamic, [RigidShape.Sphere(.6f, density: 20)], new(-8, .6f, 0),
            restitution: .2f));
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
            return RigidMath.Normalize(q);
        }
    }
}
