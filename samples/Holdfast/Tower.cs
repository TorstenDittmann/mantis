using System.Numerics;
using Mantis.Core;
using static MantisProject.Exact;

namespace MantisProject;

internal enum Look { Slab, Floor, Beam, Step, Wheel, Loose, Bell, Chunk, Brick, Pier }

/// <summary>A body that the view draws, with the size of its box or a scale of its model.</summary>
internal readonly record struct Piece(int Id, Look Look, Vector3 Size);

/// <summary>A place that the climber returns to after a fall, and the body they reach it on.</summary>
internal readonly record struct Rest(string Name, Vector3 Feet, float Yaw);

/// <summary>
/// The inside of a tower that is still coming down. Slabs tip, floors swing on their ropes, a stair hangs by its top step, a
/// clock wheel keeps turning and a piece of wall leans in further with each tremor. Behind the climber the way falls apart.
/// </summary>
internal sealed class Tower
{
    public const float Hinge = 9.5f, BellAxis = 14.35f, WheelRadius = 2.9f, WheelThick = .3f;
    public const int Quake = 620, Shaking = 110, Chunks = 28;
    private const float Tick = Physics3D.TickSeconds;
    public static readonly Vector3 WheelCenter = new(0, 9, -.9f), BellAt = new(-3.2f, 13.35f, -3.2f);
    // The wheel lies askew: low at the stairs and high at the leaning wall.
    private static readonly Quaternion Askew = Turn(new(.8944f, 0, .4472f), .235);
    private static readonly TriangleMesh WallMesh = Masonry.Collider(Masonry.Walls), BoulderMesh = Masonry.Collider(Masonry.Boulders);
    private static readonly TriangleMesh MoundMesh = From(Masonry.MoundMesh()), MeadowMesh = From(Masonry.MeadowMesh());
    public static readonly ConvexHull[] Chips = [.. Enumerable.Range(0, 5).Select(Chip)];
    public static readonly ConvexHull BellCup = Turned((.3f, .5f), (.42f, .1f), (.68f, -.55f)), BellCrown = Turned((.12f, .62f), (.3f, .5f), (.42f, .1f));

    public static readonly Rest[] Rests =
    [
        new("gate", new(3.4f, .4f, 7.6f), .25f),
        new("mound", new(-2.4f, 2.8f, -2.7f), 1.35f),
        new("ledge", new(3.7f, 4.65f, -3), -1.1f),
        new("landing", new(-3.6f, 5.65f, -1.6f), 2.9f),
        new("gallery", new(-3, 7.95f, 3.8f), .3f),
        new("belfry", new(-2.5f, 12.35f, -2.6f), -.9f)
    ];

    public readonly RigidWorld World = new();
    public readonly List<Piece> Pieces = [];
    public readonly int Tipper, Hanging, Stair, Wheel, Leaning, Bell, Mound;
    public const int RubbleLayer = 1;
    public readonly int[] Ropes, StairRopes, Falling = new int[Chunks];
    public readonly int[] Floors;
    private readonly int _tipperPin, _stairPin, _bellPin;
    private readonly long[] _fell = new long[Chunks];
    private int _next;
    private float _lean;

    /// <summary>How far the climb has come: the index of the latest rest.</summary>
    public int Reached { get; private set; }
    public long ReachedAt { get; private set; }
    public long RungAt { get; private set; } = -1;
    public float BellAngle => World.Joint(_bellPin).Angle;
    /// <summary>1 while the ground shakes at its hardest.</summary>
    public float Tremor
    {
        get
        {
            long at = (World.Tick + Quake - 330) % Quake;
            float quake = at < Shaking && World.Tick > 300 ? 1 - at / (float)Shaking : 0;
            return RungAt >= 0 ? MathF.Max(quake, Math.Clamp((World.Tick - RungAt - 60) / 120f, 0, 1)) : quake;
        }
    }

    public Tower()
    {
        World.Add(RigidMotion.Static, [RigidShape.Triangles(MeadowMesh)], default, friction: .8f);
        // Nobody walks off into the hills.
        const float edge = Masonry.Meadow - 2;
        World.Add(RigidMotion.Static, [RigidShape.Box(new(1, 9, edge), new(-edge, 0, 0)), RigidShape.Box(new(1, 9, edge), new(edge, 0, 0)), RigidShape.Box(new(edge, 9, 1), new(0, 0, -edge)),
            RigidShape.Box(new(edge, 9, 1), new(0, 0, edge))], default);
        World.Add(RigidMotion.Static, [RigidShape.Triangles(WallMesh)], default, friction: .7f);
        Mound = World.Add(RigidMotion.Static, [RigidShape.Triangles(MoundMesh)], default, friction: .8f);
        World.Add(RigidMotion.Static, [RigidShape.Triangles(BoulderMesh)], default, friction: .8f);

        // What is left of the floors, still stuck in the walls.
        Floors =
        [
            Slab(new(2.7f, 4.6f, -4.6f), new(4.6f, 4.6f, -.5f)), Slab(new(-4.6f, 5.6f, -2.7f), new(-2.6f, 5.6f, -.3f)),
            Slab(new(-4.6f, 7.9f, 3), new(-1.4f, 7.9f, 4.6f)), Slab(new(-4.6f, 12.3f, -4.6f), new(-1.9f, 12.3f, -1.6f))
        ];
        // Two beams carry the ropes, and the axle of the wheel rests on them.
        int left = Beam(new(-.75f, 7.6f, -1.7f), new(.26f, .3f, 5.8f)), right = Beam(new(1.75f, 7.6f, -1.7f), new(.26f, .3f, 5.8f));
        Beam(new(.5f, 7.88f, -.9f), new(3.4f, .26f, .26f));
        // The bell hangs across the corner.
        int yoke = Beam(new(-3.2f, BellAxis + .1f, -3.2f), new(4.1f, .26f, .26f), Turn(new(0, 1, 0), Math.PI / 4));

        // A slab on a pier. Rubble on its left end keeps that end down until somebody walks past the pier.
        var tilt = Turn(new(0, 0, 1), .27);
        var pivot = new Vector3(.35f, 3.35f, -3.55f);
        int pier = World.Add(RigidMotion.Static, [RigidShape.Box(new(.45f, 1.6f, .6f))], pivot - new Vector3(0, 1.75f, 0));
        Pieces.Add(new(pier, Look.Pier, new(.9f, 3.2f, 1.2f)));
        Tipper = World.Add(RigidMotion.Dynamic,
        [
            RigidShape.Box(new(2.35f, .12f, .75f), density: .5f), RigidShape.Box(new(.22f, .16f, .3f), new(-2, .26f, .38f), density: 1.5f),
            RigidShape.Box(new(.16f, .12f, .2f), new(-1.62f, .23f, .5f), density: 1.5f)
        ], pivot, tilt, friction: .8f);
        Pieces.Add(new(Tipper, Look.Slab, new(4.7f, .24f, 1.5f)));
        _tipperPin = World.AddHinge(pier, Tipper, pivot, new(0, 0, 1), -.36f, 0, friction: .6f);

        // A floor on four ropes.
        var floor = new Vector3(.5f, 4.75f, -.5f);
        Hanging = World.Add(RigidMotion.Dynamic, [RigidShape.Box(new(1.55f, .11f, 1.4f), density: .55f)], floor, friction: .8f);
        Pieces.Add(new(Hanging, Look.Floor, new(3.1f, .22f, 2.8f)));
        Ropes = [.. from x in new[] { -1, 1 } from z in new[] { -1, 1 }
                    let low = floor + new Vector3(x * 1.4f, .11f, z * 1.2f)
                    select World.AddRope(x < 0 ? left : right, Hanging, new(x < 0 ? -.75f : 1.75f, 7.45f, low.Z), low)];

        // A flight of stairs that hangs by its top step, with two old ropes at its foot.
        const int steps = 12;
        const float rise = 2.3f / steps, going = 3.24f / steps;
        var flight = new RigidShape[steps];
        for (int i = 0; i < steps; i++) flight[i] = RigidShape.Box(new(.72f, .22f, going / 2), new(0, (i - 5.5f) * rise - .22f, (i - 5.5f) * going), density: .5f);
        var stair = new Vector3(-3.72f, 5.6f + 6 * rise, -.26f + 6 * going);
        Stair = World.Add(RigidMotion.Dynamic, flight, stair, friction: .8f);
        Pieces.Add(new(Stair, Look.Step, new(1.44f, rise, going)));
        _stairPin = World.AddHinge(Floors[2], Stair, stair + new Vector3(0, 5.5f * rise - .1f, 6 * going), new(1, 0, 0), -.3f, .3f, friction: .3f);
        int hook = Beam(new(-3.7f, 9.2f, .6f), new(2, .24f, .24f));
        StairRopes = [.. new[] { -.6f, .6f }.Select(x => World.AddSpring(hook, Stair, stair with { X = stair.X + x, Y = 9.1f, Z = .6f },
            stair + new Vector3(x, -3 * rise - .4f, -2.8f * going), hertz: 1.9f, dampingRatio: .12f))];

        // The great wheel of the clock. It has lost its hands but not its drive.
        List<RigidShape> wheel = [RigidShape.Convex(ConvexHull.Cylinder(WheelThick / 2, WheelRadius), density: 1)];
        for (int i = 0; i < 28; i++)
        {
            var (s, c) = SinCos(Math.Tau * i / 28);
            wheel.Add(RigidShape.Box(new(.13f, WheelThick / 2, .16f), new(c * (WheelRadius + .08f), 0, s * (WheelRadius + .08f)), Turn(new(0, 1, 0), -Math.Tau * i / 28)));
        }
        Wheel = World.Add(RigidMotion.Kinematic, [.. wheel], WheelCenter, Askew, friction: .8f);
        Pieces.Add(new(Wheel, Look.Wheel, Vector3.One));

        // The part of the north wall that broke loose. Its course of long stones sticks out just far enough for the feet.
        Leaning = World.Add(RigidMotion.Kinematic, [.. LoosePart.Select(b => RigidShape.Box(b.Size / 2, b.Center))], new(0, Hinge, LooseBase), friction: .8f);
        Pieces.Add(new(Leaning, Look.Loose, Vector3.One));

        Bell = World.Add(RigidMotion.Dynamic, [RigidShape.Convex(BellCup, density: 1), RigidShape.Convex(BellCrown, density: 1), RigidShape.Box(new(.08f, .25f, .08f), new(0, .8f, 0))], BellAt);
        Pieces.Add(new(Bell, Look.Bell, Vector3.One));
        _bellPin = World.AddHinge(yoke, Bell, new(BellAt.X, BellAxis, BellAt.Z), new(0, 0, 1), -.9f, .9f, friction: .02f);

        // Bricks on the way up that a foot can kick.
        var random = new SeededRandom(4);
        for (int i = 0; i < 26; i++)
        {
            float along = random.Value(), x = 2.6f - 4.2f * along + random.Range(-.8f, .8f), z = 4.6f - 6.4f * along + random.Range(-.8f, .8f);
            var size = new Vector3(random.Range(.16f, .3f), .13f, random.Range(.12f, .2f));
            int id = World.Add(RigidMotion.Dynamic, [RigidShape.Box(size / 2, density: 1)], new(x, Masonry.Mound(x, z) + .25f, z), Turn(new(0, 1, 0), random.Range(0, 6)), friction: .8f, layer: RubbleLayer);
            Pieces.Add(new(id, Look.Brick, size));
        }
        for (int i = 0; i < Chunks; i++)
        {
            Falling[i] = World.Add(RigidMotion.Dynamic, [RigidShape.Convex(Chips[i % Chips.Length], density: 1)], new(30 + 2 * i, 1, 40), friction: .8f, layer: RubbleLayer);
            World.SetEnabled(Falling[i], false);
            Pieces.Add(new(Falling[i], Look.Chunk, Vector3.One));
        }
    }

    private const float LooseBase = -4.95f;
    /// <summary>The boxes of the leaning wall, seen from the middle of its foot. The second one sticks out far enough to walk on.</summary>
    public static readonly (Vector3 Center, Vector3 Size)[] LoosePart =
    [
        (new(1, 1, 0), new(5, 2, .9f)), (new(1, 2.12f, .26f), new(5.2f, .26f, 1.42f)),
        (new(1.5f, 3.2f, -.05f), new(3.4f, 1.9f, .8f)), (new(1.9f, 4.6f, -.05f), new(2.4f, .9f, .8f)), (new(2.5f, 5.3f, -.05f), new(1.1f, .5f, .8f))
    ];

    private int Slab(Vector3 min, Vector3 max)
    {
        const float thick = .3f;
        var size = new Vector3(max.X - min.X, thick, max.Z - min.Z);
        int id = World.Add(RigidMotion.Static, [RigidShape.Box(size / 2)], new((min.X + max.X) / 2, min.Y - thick / 2, (min.Z + max.Z) / 2), friction: .8f);
        Pieces.Add(new(id, Look.Floor, size));
        return id;
    }

    private int Beam(Vector3 center, Vector3 size, Quaternion? turn = null)
    {
        int id = World.Add(RigidMotion.Static, [RigidShape.Box(size / 2)], center, turn);
        Pieces.Add(new(id, Look.Beam, size));
        return id;
    }

    private static TriangleMesh From((Vector3[] Points, int[] Corners) mesh) => new(mesh.Points, mesh.Corners);

    // A knocked-off piece of stone: the hull around some random points.
    private static ConvexHull Chip(int seed)
    {
        var random = new SeededRandom(900 + seed);
        var points = new Vector3[12];
        float size = .2f + .07f * seed;
        for (int i = 0; i < points.Length; i++) points[i] = random.Direction() * (size * random.Range(.75f, 1.1f)) * new Vector3(1.25f, .8f, 1);
        return ConvexHull.FromPoints(points);
    }

    private static ConvexHull Turned(params (float Radius, float Height)[] rings)
    {
        const int sides = 14;
        var points = new Vector3[rings.Length * sides];
        for (int r = 0; r < rings.Length; r++)
            for (int i = 0; i < sides; i++)
            {
                var (s, c) = SinCos(Math.Tau * i / sides);
                points[r * sides + i] = new(c * rings[r].Radius, rings[r].Height, s * rings[r].Radius);
            }
        return ConvexHull.FromPoints(points);
    }

    /// <summary>Note a new rest. The way to it then gives way.</summary>
    public void Reach(int rest)
    {
        Reached = rest;
        ReachedAt = World.Tick;
    }

    /// <summary>Advance by one tick. Returns the name of what broke in it, if anything did.</summary>
    public string? Step(Vector3 climber)
    {
        string? broke = null;
        long since = World.Tick - ReachedAt;
        switch (Reached)
        {
            case 2 when since == 50:
                World.BreakJoint(_tipperPin);
                broke = "slab";
                break;
            case 3 when since is 40 or 75 or 95 or 100:
                World.BreakJoint(Ropes[since switch { 40 => 2, 75 => 3, 95 => 0, _ => 1 }]);
                broke = since == 40 ? "floor" : null;
                break;
            case 4 when since == 45:
                foreach (int rope in StairRopes) World.BreakJoint(rope);
                World.BreakJoint(_stairPin);
                broke = "stair";
                break;
        }
        if (RungAt < 0 && Math.Abs(BellAngle) > .1f)
        {
            RungAt = World.Tick;
            broke = "bell";
        }
        if (RungAt >= 0 && World.Tick - RungAt is 150 or 210)
        {
            int body = World.Tick - RungAt == 150 ? Leaning : Wheel;
            World.SetMotion(body, RigidMotion.Dynamic);
            broke = body == Leaning ? "wall" : "wheel";
        }

        // The wheel turns about its own axle. It hangs back a little in a tremor.
        if (World[Wheel].Motion == RigidMotion.Kinematic)
        {
            var axle = Rotate(Askew, new(0, 1, 0));
            World.SetVelocity(Wheel, default, axle * (-.34f * (1 - .7f * Tremor)));
        }
        if (World[Leaning].Motion == RigidMotion.Kinematic) Lean();
        if (Tremor > .9f && World.Tick % 3 == 0) Rattle();
        Drop(climber);
        World.Step();
        return broke;
    }

    // The start of a tremor pushes everything that hangs.
    private void Rattle()
    {
        World.ApplyImpulse(Hanging, new(.11f, 0, .16f));
        World.ApplyImpulse(Stair, new(0, .03f, .12f));
        World.ApplyImpulse(Bell, new(.02f, 0, .02f));
    }

    // Each tremor moves the wall a little further in, and it creaks back and forth between them.
    private void Lean()
    {
        long t = World.Tick;
        int swing = (int)(t % 240);
        // A parabola up and one down: near enough to a sine.
        float u = swing % 120 / 120f, wave = 4 * u * (1 - u) * (swing < 120 ? 1 : -1);
        float target = .06f + .016f * wave + .02f * MathF.Min(3, (t + Quake - 330) / Quake) + .012f * Tremor * (t % 8 < 4 ? 1 : -1);
        float speed = Math.Clamp((target - _lean) * 8, -.12f, .12f);
        _lean += speed * Tick;
        // It turns about its foot, but a velocity belongs to the center of mass.
        var arm = World[Leaning].CenterOfMass - new Vector3(0, Hinge, LooseBase);
        World.SetVelocity(Leaning, new(0, -speed * arm.Z, speed * arm.Y), new(speed, 0, 0));
    }

    // Tremors shake stones loose from the edges of the walls.
    private void Drop(Vector3 climber)
    {
        ReadOnlySpan<Vector3> edges =
        [
            new(-3.9f, 16.5f, 2), new(2.4f, 15.6f, -3.6f), new(-1.2f, 17, -4), new(-3.8f, 14, 1.2f), new(3.9f, 8.2f, -2.4f), new(.6f, 15.2f, -3.7f), new(-2.2f, 11, 4.3f)
        ];
        if (Tremor > .1f && World.Tick % 14 == 0)
        {
            int i = _next++ % Chunks;
            var at = edges[(int)(SeededNoise.Hash(_next, 7) % (uint)edges.Length)];
            float dx = at.X - climber.X, dz = at.Z - climber.Z;
            // Nothing starts right above the climber's head.
            if (dx * dx + dz * dz < 1.2f) at.X += 1.6f;
            World.SetEnabled(Falling[i], true);
            World.SetPose(Falling[i], at, Turn(new(0, 1, 0), _next));
            World.SetVelocity(Falling[i], new(.6f * SeededNoise.At(_next, 1) - .1f, -1, .5f * SeededNoise.At(_next, 2)), new(2 * SeededNoise.At(_next, 3), 1, 2));
            _fell[i] = World.Tick;
        }
    }

    public Vector3 PoseOf(int id, out Quaternion turn)
    {
        var body = World[id];
        turn = body.Orientation;
        return body.Position;
    }
}
