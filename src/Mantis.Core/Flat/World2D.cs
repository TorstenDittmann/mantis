using System.Numerics;
using System.Runtime.InteropServices;
using static Mantis.Core.Math2D;

namespace Mantis.Core;

/// <summary>Where a body is and how it moves, in pixels and seconds. Velocity is that of its center of mass.</summary>
public readonly record struct Body2DState(Vector2 Position, Rotation2D Rotation, Vector2 Velocity, float AngularVelocity,
    RigidMotion Motion, bool Sleeping, float Mass)
{
    public bool Enabled { get; init; } = true;
    public bool Trigger { get; init; }
    public int Layer { get; init; }
}

/// <summary>One place where two bodies touch. The normal points from the other body to the one that was asked about.</summary>
public readonly record struct Touch2D(int Other, Vector2 Point, Vector2 Normal, float Separation, float Impulse);

/// <summary>
/// Rigid bodies in the plane: circles, boxes, capsules and convex shapes against each other and against tiles. Units are
/// pixels with Y down. The solver is that of <see cref="RigidWorld"/>, and the same steps give the same bits on every
/// runtime. Use a <see cref="CharacterMotor2D"/> for people and animals.
/// </summary>
public sealed partial class World2D
{
    private struct Body
    {
        public RigidMotion Motion;
        public Vector2 LocalCenter, Center, Velocity, StartCenter, Moved, Target;
        public Rotation2D Rotation, StartRotation;
        public float AngularVelocity, Mass, InverseMass, InverseInertia, Friction, Restitution, MinExtent, MaxExtent, SleepTime;
        public bool Sleeping, Solving, Removed, Disabled, Trigger, Aimed;
        public int First, Count, Layer;
        public TileCollider? Tiles;
        public ulong Ground;
        public readonly Vector2 Position => Center - Rotation.Apply(LocalCenter);
    }

    private sealed class Part(int body, Shape2D shape)
    {
        public readonly int Body = body;
        public readonly Shape2D Shape = shape;
        public readonly Vector2[] Points = new Vector2[shape.Points.Length], Normals = new Vector2[shape.Normals.Length];
        public Vector2 Min, Max;

        public void Pose(Vector2 position, Rotation2D rotation)
        {
            for (int i = 0; i < Points.Length; i++) Points[i] = position + rotation.Apply(Shape.Points[i]);
            for (int i = 0; i < Normals.Length; i++) Normals[i] = rotation.Apply(Shape.Normals[i]);
            (Min, Max) = BoxOf(Points, Shape.Radius);
        }
    }

    // Two parts, or a part and an edge of tiles. A is then the tiles' body and Edge the edge.
    private readonly record struct Pair(int A, int B, int Edge);

    private struct Contact
    {
        public Pair Pair;
        public int A, B, First, Count;
        public Vector2 Normal;
        public float Friction, Restitution;
        public bool Active, Static;
    }

    private struct Knot
    {
        public Vector2 At, ArmA, ArmB;
        public float Separation, Adjusted, Approach, Normal, Tangent, Most, NormalMass, TangentMass;
        public int Id;
    }

    private readonly List<Body> _bodies = [];
    private readonly List<Part> _parts = [];
    private readonly List<int> _order = [], _near = [], _grounds = [];
    private List<Contact> _contacts = [], _lastContacts = [];
    private List<Knot> _knots = [], _lastKnots = [];
    private readonly Dictionary<Pair, int> _last = [];
    private readonly uint[] _meets = new uint[RigidWorld.LayerCount];
    private int[] _island = [];
    private bool[] _awake = [];
    private float[] _leastSleep = [];

    public World2D(Vector2? gravity = null)
    {
        Gravity = gravity ?? new Vector2(0, 900);
        Array.Fill(_meets, uint.MaxValue);
    }

    /// <summary>Pixels per second squared. The default suits characters of about 16 to 32 pixels.</summary>
    public Vector2 Gravity { get; set; }
    /// <summary>Pixels that count as a meter. Tolerances follow it: a resting box may sink 0.005 meters.</summary>
    public float PixelsPerMeter { get; init => field = value > 0 && float.IsFinite(value) ? value : throw new ArgumentOutOfRangeException(nameof(value)); } = 16;
    /// <summary>Rounds of the solver per tick. Gravity in games of this kind is several times stronger than on Earth, so piles need more than in 3D.</summary>
    public int Substeps { get; init => field = value is >= 1 and <= 32 ? value : throw new ArgumentOutOfRangeException(nameof(value)); } = 8;
    public float LinearDamping { get; init; }
    public float AngularDamping { get; init; } = .05f;
    /// <summary>Seconds of rest before a pile falls asleep.</summary>
    public float SleepSeconds { get; init; } = .5f;

    /// <summary>Number of ids given out, including removed bodies.</summary>
    public int Count => _bodies.Count;
    public long Tick { get; private set; }
    private float Slop => .005f * PixelsPerMeter;
    private float Margin => 4 * Slop;

    /// <summary>
    /// Add a body and get its id. Ids count up from 0 and are not used again. Static and kinematic bodies have no mass.
    /// </summary>
    public int Add(RigidMotion motion, ReadOnlySpan<Shape2D> shapes, Vector2 position, Rotation2D? rotation = null,
        float friction = .6f, float restitution = 0, int layer = 0, bool fixedRotation = false) =>
        Add(motion, shapes, position, rotation, friction, restitution, layer, fixedRotation, trigger: false);

    /// <inheritdoc cref="Add(RigidMotion, ReadOnlySpan{Shape2D}, Vector2, Rotation2D?, float, float, int, bool)"/>
    public int Add(RigidMotion motion, Shape2D shape, Vector2 position, Rotation2D? rotation = null,
        float friction = .6f, float restitution = 0, int layer = 0, bool fixedRotation = false) =>
        Add(motion, [shape], position, rotation, friction, restitution, layer, fixedRotation, trigger: false);

    /// <summary>Add an area that notices dynamic and kinematic bodies without touching them. See <see cref="TriggerEvents"/>.</summary>
    public int AddTrigger(ReadOnlySpan<Shape2D> shapes, Vector2 position, Rotation2D? rotation = null, RigidMotion motion = RigidMotion.Static, int layer = 0) =>
        Add(motion, shapes, position, rotation, 0, 0, layer, false, trigger: true);

    /// <summary>Add the solid tiles of a map as one static body. It follows changes of the tiles.</summary>
    public int AddTiles(TileCollider tiles, Vector2 position = default, float friction = .6f, float restitution = 0, int layer = 0)
    {
        ArgumentNullException.ThrowIfNull(tiles);
        CheckPose(position, Rotation2D.Identity);
        CheckSurface(friction, restitution, layer);
        _bodies.Add(new()
        {
            Motion = RigidMotion.Static, Center = position + tiles.Origin, LocalCenter = tiles.Origin, Rotation = Rotation2D.Identity, Friction = friction,
            Restitution = restitution, Layer = layer, Tiles = tiles, First = _parts.Count, Ground = HashOf(tiles)
        });
        _grounds.Add(_bodies.Count - 1);
        return _bodies.Count - 1;
    }

    private int Add(RigidMotion motion, ReadOnlySpan<Shape2D> shapes, Vector2 position, Rotation2D? rotation,
        float friction, float restitution, int layer, bool fixedRotation, bool trigger)
    {
        if (!Enum.IsDefined(motion)) throw new ArgumentOutOfRangeException(nameof(motion));
        if (trigger && motion == RigidMotion.Dynamic) throw new ArgumentException("A trigger cannot be dynamic.", nameof(motion));
        if (shapes.Length == 0) throw new ArgumentException("A body needs a shape.", nameof(shapes));
        var turn = (rotation ?? Rotation2D.Identity).Normalized();
        CheckPose(position, turn);
        CheckSurface(friction, restitution, layer);
        float mass = 0, inertia = 0;
        Vector2 center = default;
        foreach (ref readonly var shape in shapes)
        {
            if (shape.Points == null) throw new ArgumentException("Make shapes with the methods of Shape2D.", nameof(shapes));
            if (shape.Kind == Shape2DKind.Ledge && (motion == RigidMotion.Dynamic || trigger)) throw new ArgumentException("A ledge belongs to a static or kinematic body.", nameof(shapes));
            var (m, c, _) = shape.MassOf();
            mass += m;
            center += Scale(c, m);
        }
        if (motion == RigidMotion.Dynamic && !trigger)
        {
            if (!(mass > 0)) throw new ArgumentException("A dynamic body needs mass.", nameof(shapes));
            center = Scale(center, 1 / mass);
            foreach (ref readonly var shape in shapes)
            {
                var (m, c, i) = shape.MassOf();
                inertia += i + m * Dot(c - center, c - center);
            }
        }
        else (mass, center) = (0, default);
        int id = _bodies.Count;
        var body = new Body
        {
            Motion = motion, LocalCenter = center, Center = position + turn.Apply(center), Rotation = turn, Mass = mass,
            InverseMass = mass > 0 ? 1 / mass : 0, InverseInertia = inertia > 0 && !fixedRotation ? 1 / inertia : 0,
            Friction = friction, Restitution = restitution, Layer = layer, Trigger = trigger, First = _parts.Count, Count = shapes.Length,
            MinExtent = float.PositiveInfinity
        };
        foreach (ref readonly var shape in shapes)
        {
            // The thinnest and the farthest reach from the center, for fast bodies.
            var middle = default(Vector2);
            foreach (var p in shape.Points) middle += p;
            middle = Scale(middle, 1f / shape.Points.Length);
            float thin = shape.Kind == Shape2DKind.Polygon ? float.PositiveInfinity : shape.Radius;
            if (shape.Kind == Shape2DKind.Polygon)
                for (int i = 0; i < shape.Normals.Length; i++) thin = MathF.Min(thin, Dot(shape.Normals[i], shape.Points[i] - middle));
            body.MinExtent = MathF.Min(body.MinExtent, thin);
            foreach (var p in shape.Points) body.MaxExtent = MathF.Max(body.MaxExtent, Length(p - center) + shape.Radius);
            var part = new Part(id, shape);
            part.Pose(position, turn);
            _order.Add(_parts.Count);
            _parts.Add(part);
        }
        _bodies.Add(body);
        if (trigger) _triggers.Add(id);
        return id;
    }

    private static void CheckPose(Vector2 position, Rotation2D rotation)
    {
        if (!Finite(position)) throw new ArgumentOutOfRangeException(nameof(position));
        if (!float.IsFinite(rotation.Cos + rotation.Sin)) throw new ArgumentOutOfRangeException(nameof(rotation));
    }

    private static void CheckSurface(float friction, float restitution, int layer)
    {
        if (!(friction >= 0) || !float.IsFinite(friction)) throw new ArgumentOutOfRangeException(nameof(friction));
        if (restitution is not (>= 0 and <= 1)) throw new ArgumentOutOfRangeException(nameof(restitution));
        if ((uint)layer >= RigidWorld.LayerCount) throw new ArgumentOutOfRangeException(nameof(layer));
    }

    public bool Contains(int id) => (uint)id < (uint)_bodies.Count && !_bodies[id].Removed;

    private ref Body Get(int id)
    {
        if (!Contains(id)) throw new ArgumentOutOfRangeException(nameof(id), $"There is no body {id}.");
        return ref CollectionsMarshal.AsSpan(_bodies)[id];
    }

    public Body2DState this[int id]
    {
        get
        {
            ref readonly var b = ref Get(id);
            return new(b.Position, b.Rotation, b.Velocity, b.AngularVelocity, b.Motion, b.Sleeping, b.Mass)
            {
                Enabled = !b.Disabled, Trigger = b.Trigger, Layer = b.Layer
            };
        }
    }

    /// <summary>Take a body out for good.</summary>
    public void Remove(int id)
    {
        SetEnabled(id, false);
        Get(id).Removed = true;
        _triggers.Remove(id);
    }

    /// <summary>Turn a body off or on. A body that is off keeps its place and touches nothing.</summary>
    public void SetEnabled(int id, bool enabled)
    {
        ref var b = ref Get(id);
        if (b.Disabled == !enabled) return;
        if (!enabled) WakeAround(id);
        b.Disabled = !enabled;
        if (enabled) { b.Sleeping = false; b.SleepTime = 0; WakeAround(id); }
    }

    public void SetVelocity(int id, Vector2 velocity, float angularVelocity = 0)
    {
        if (!Finite(velocity) || !float.IsFinite(angularVelocity)) throw new ArgumentOutOfRangeException(nameof(velocity));
        ref var b = ref Get(id);
        if (b.Motion == RigidMotion.Static) throw new InvalidOperationException("A static body does not move.");
        if (b.Motion == RigidMotion.Kinematic && (b.Velocity != velocity || b.AngularVelocity != angularVelocity)) WakeAround(id);
        (b.Velocity, b.AngularVelocity) = (velocity, angularVelocity);
        b.Aimed = false;
        Wake(ref b);
    }

    /// <summary>Push a dynamic body at a point in the world, or at its center.</summary>
    public void ApplyImpulse(int id, Vector2 impulse, Vector2? point = null)
    {
        if (!Finite(impulse) || point is { } p && !Finite(p)) throw new ArgumentOutOfRangeException(nameof(impulse));
        ref var b = ref Get(id);
        if (b.InverseMass == 0) return;
        b.Velocity += Scale(impulse, b.InverseMass);
        b.AngularVelocity += b.InverseInertia * Cross((point ?? b.Center) - b.Center, impulse);
        Wake(ref b);
    }

    /// <summary>Put a body somewhere at once. To carry others along, use <see cref="MoveTo"/>.</summary>
    public void SetPose(int id, Vector2 position, Rotation2D? rotation = null)
    {
        ref var b = ref Get(id);
        if (b.Tiles != null) throw new InvalidOperationException("Tiles stay where they were added.");
        var turn = (rotation ?? b.Rotation).Normalized();
        CheckPose(position, turn);
        WakeAround(id);
        b.Rotation = turn;
        b.Center = position + turn.Apply(b.LocalCenter);
        b.Aimed = false;
        Wake(ref b);
        PoseParts(id);
        WakeAround(id);
    }

    /// <summary>
    /// Move a kinematic body so that it reaches a position with the next <see cref="Step"/>, exactly, and carries what
    /// stands on it. Call it every tick while the platform moves. Without another call it then stands still.
    /// </summary>
    public void MoveTo(int id, Vector2 position)
    {
        if (!Finite(position)) throw new ArgumentOutOfRangeException(nameof(position));
        ref var b = ref Get(id);
        if (b.Motion != RigidMotion.Kinematic) throw new InvalidOperationException("Only a kinematic body moves this way.");
        if (position != b.Position) WakeAround(id);
        b.Target = position;
        b.Aimed = true;
    }

    /// <summary>Set which of the 32 layers a body is in.</summary>
    public void SetLayer(int id, int layer)
    {
        if ((uint)layer >= RigidWorld.LayerCount) throw new ArgumentOutOfRangeException(nameof(layer));
        Get(id).Layer = layer;
        WakeAround(id);
    }

    /// <summary>Choose whether the bodies of two layers touch and notice each other. All do by default.</summary>
    public void SetLayersMeet(int a, int b, bool meet)
    {
        if ((uint)a >= RigidWorld.LayerCount) throw new ArgumentOutOfRangeException(nameof(a));
        if ((uint)b >= RigidWorld.LayerCount) throw new ArgumentOutOfRangeException(nameof(b));
        _meets[a] = meet ? _meets[a] | 1u << b : _meets[a] & ~(1u << b);
        _meets[b] = meet ? _meets[b] | 1u << a : _meets[b] & ~(1u << a);
        for (int i = 0; i < _bodies.Count; i++) Wake(ref CollectionsMarshal.AsSpan(_bodies)[i]);
    }

    public bool LayersMeet(int a, int b) => (_meets[a] & 1u << b) != 0;

    /// <summary>List what a body touches after the last step.</summary>
    public int Touching(int id, List<Touch2D> touches)
    {
        ArgumentNullException.ThrowIfNull(touches);
        Get(id);
        touches.Clear();
        foreach (ref readonly var c in CollectionsMarshal.AsSpan(_contacts))
        {
            if (c.A != id && c.B != id) continue;
            for (int k = c.First; k < c.First + c.Count; k++)
            {
                var p = _knots[k];
                if (p.Most == 0 && p.Separation > Slop) continue;
                touches.Add(new(c.A == id ? c.B : c.A, p.At, c.A == id ? -c.Normal : c.Normal, p.Separation, p.Most));
            }
        }
        return touches.Count;
    }

    // For debug views.
    internal int PartCount => _parts.Count;

    internal TileCollider? TilesOf(int id) => _bodies[id].Tiles;

    internal bool Outline(int part, out int body, out ReadOnlySpan<Vector2> points, out float radius)
    {
        var p = _parts[part];
        body = p.Body;
        points = p.Points;
        radius = p.Shape.Radius;
        return !_bodies[body].Removed && !_bodies[body].Disabled;
    }

    private static void Wake(ref Body b)
    {
        if (b.Disabled) return;
        b.Sleeping = false;
        b.SleepTime = 0;
    }

    private void WakeAround(int id)
    {
        var bodies = CollectionsMarshal.AsSpan(_bodies);
        foreach (ref readonly var c in CollectionsMarshal.AsSpan(_contacts))
            if (c.A == id) Wake(ref bodies[c.B]);
            else if (c.B == id) Wake(ref bodies[c.A]);
        if (bodies[id].Tiles != null) return;
        foreach (var part in _parts)
        {
            if (part.Body == id || bodies[part.Body].Motion != RigidMotion.Dynamic || !bodies[part.Body].Sleeping) continue;
            for (int i = bodies[id].First; i < bodies[id].First + bodies[id].Count; i++)
                if (Boxes(part, _parts[i], Margin)) Wake(ref bodies[part.Body]);
        }
    }

    private static bool Boxes(Part a, Part b, float margin) =>
        a.Min.X - margin <= b.Max.X && b.Min.X - margin <= a.Max.X && a.Min.Y - margin <= b.Max.Y && b.Min.Y - margin <= a.Max.Y;

    private static (Vector2 Min, Vector2 Max) BoxOf(ReadOnlySpan<Vector2> points, float radius)
    {
        Vector2 min = points[0], max = min;
        foreach (var p in points)
        {
            min = new(MathF.Min(min.X, p.X), MathF.Min(min.Y, p.Y));
            max = new(MathF.Max(max.X, p.X), MathF.Max(max.Y, p.Y));
        }
        return (new(min.X - radius, min.Y - radius), new(max.X + radius, max.Y + radius));
    }

    private void PoseParts(int id)
    {
        ref readonly var b = ref CollectionsMarshal.AsSpan(_bodies)[id];
        var position = b.Position;
        for (int i = b.First; i < b.First + b.Count; i++) _parts[i].Pose(position, b.Rotation);
    }

    private static ulong HashOf(TileCollider tiles)
    {
        ulong hash = 14695981039346656037;
        foreach (ref readonly var e in tiles.Edges)
            foreach (float v in (ReadOnlySpan<float>)[e.A.X, e.A.Y, e.B.X, e.B.Y, e.Ledge ? 1 : 0]) hash = (hash ^ BitConverter.SingleToUInt32Bits(v)) * 1099511628211;
        return hash;
    }

    private readonly Dictionary<int, ulong> _groundRevisions = [];

    // A save carries the hash of the tiles, so a level built again from its data does not wake what slept.
    private void FollowTiles()
    {
        var bodies = CollectionsMarshal.AsSpan(_bodies);
        bool changed = false;
        foreach (int id in _grounds)
        {
            ref var b = ref bodies[id];
            ulong revision = b.Tiles!.Revision;
            if (_groundRevisions.TryGetValue(id, out ulong known) && known == revision) continue;
            _groundRevisions[id] = revision;
            ulong hash = HashOf(b.Tiles);
            if (hash == b.Ground) continue;
            b.Ground = hash;
            changed = true;
            // Its edges have other numbers now, so no contact may start from an old one.
            _contacts.RemoveAll(c => c.Pair.A == ~id);
        }
        if (!changed) return;
        foreach (ref var b in bodies) Wake(ref b);
    }

    private static bool Moving(in Body b) => b.Motion switch
    {
        RigidMotion.Dynamic => !b.Sleeping && !b.Disabled,
        RigidMotion.Kinematic => !b.Disabled && (b.Velocity != Vector2.Zero || b.AngularVelocity != 0),
        _ => false
    };

    // How far a surface of the body moves in one tick.
    private static float Travel(in Body b, float seconds) => Moving(b) ? (Length(b.Velocity) + MathF.Abs(b.AngularVelocity) * b.MaxExtent) * seconds : 0;

    // How far contacts look ahead. Fast bodies are stopped by a sweep instead, because a contact far ahead would also stop
    // what passes by. A ledge needs the whole way: it has no say any more once something is halfway through.
    private static float Reach(in Body b, float seconds) => MathF.Min(Travel(b, seconds), .5f * b.MinExtent);

    /// <summary>Advance one fixed tick.</summary>
    public void Step(float seconds = Physics3D.TickSeconds)
    {
        if (!float.IsFinite(seconds) || seconds <= 0) throw new ArgumentOutOfRangeException(nameof(seconds));
        FollowTiles();
        bool dynamics = false;
        foreach (ref var b in CollectionsMarshal.AsSpan(_bodies))
        {
            if (b.Motion == RigidMotion.Dynamic && !b.Disabled) dynamics = true;
            if (!b.Aimed) continue;
            b.Velocity = Scale(b.Target - b.Position, 1 / seconds);
            b.AngularVelocity = 0;
        }
        // Only a dynamic body can make contact. Kinematics still move and report trigger events.
        if (dynamics)
        {
            Collide(seconds);
            JoinIslands();
        }
        else
        {
            _contacts.Clear();
            _knots.Clear();
        }
        Solve(seconds);
        StopFast();
        FindTriggered();
        if (dynamics) Sleep(seconds);
        Tick++;
    }

    private void Collide(float seconds)
    {
        var bodies = CollectionsMarshal.AsSpan(_bodies);
        (_contacts, _lastContacts) = (_lastContacts, _contacts);
        (_knots, _lastKnots) = (_lastKnots, _knots);
        _contacts.Clear();
        _knots.Clear();
        _last.Clear();
        for (int i = 0; i < _lastContacts.Count; i++) _last[_lastContacts[i].Pair] = i;

        // Sort by the left side. The order changes little between ticks, so insertion is quick and the same everywhere.
        var order = CollectionsMarshal.AsSpan(_order);
        for (int i = 1; i < order.Length; i++)
        {
            int item = order[i], j = i - 1;
            float key = _parts[item].Min.X;
            for (; j >= 0 && (_parts[order[j]].Min.X > key || _parts[order[j]].Min.X == key && order[j] > item); j--) order[j + 1] = order[j];
            order[j + 1] = item;
        }
        float widest = 0;
        foreach (ref readonly var b in bodies) widest = MathF.Max(widest, Travel(b, seconds));
        for (int i = 0; i < order.Length; i++)
        {
            var first = _parts[order[i]];
            ref readonly var one = ref bodies[first.Body];
            if (one.Disabled || one.Trigger) continue;
            float end = first.Max.X + Travel(one, seconds) + widest + Margin;
            for (int j = i + 1; j < order.Length; j++)
            {
                var second = _parts[order[j]];
                if (second.Min.X > end) break;
                ref readonly var two = ref bodies[second.Body];
                if (first.Body == second.Body || two.Disabled || two.Trigger || one.Motion != RigidMotion.Dynamic && two.Motion != RigidMotion.Dynamic
                    || !LayersMeet(one.Layer, two.Layer)) continue;
                bool ledge = first.Shape.Kind == Shape2DKind.Ledge || second.Shape.Kind == Shape2DKind.Ledge;
                float margin = Margin + (ledge ? Travel(one, seconds) + Travel(two, seconds) : Reach(one, seconds) + Reach(two, seconds));
                if (!Boxes(first, second, margin)) continue;
                // A ledge goes first, so its normal points at what lands on it.
                bool swap = second.Shape.Kind == Shape2DKind.Ledge || first.Shape.Kind != Shape2DKind.Ledge && order[j] < order[i];
                if (swap) Touch(order[j], order[i], margin, bodies);
                else Touch(order[i], order[j], margin, bodies);
            }
        }
        foreach (int ground in _grounds)
        {
            if (bodies[ground].Disabled) continue;
            for (int i = 0; i < _parts.Count; i++)
            {
                ref readonly var b = ref bodies[_parts[i].Body];
                if (b.Motion == RigidMotion.Dynamic && !b.Disabled && !b.Trigger && LayersMeet(b.Layer, bodies[ground].Layer))
                    TouchTiles(ground, i, Margin + Reach(b, seconds), Margin + Travel(b, seconds), bodies);
            }
        }
    }

    // Two resting bodies keep their contacts, so waking up starts from the stored impulses.
    private bool Carry(Pair pair)
    {
        if (!_last.TryGetValue(pair, out int old)) return false;
        var contact = _lastContacts[old];
        int first = _knots.Count;
        for (int k = contact.First; k < contact.First + contact.Count; k++) _knots.Add(_lastKnots[k]);
        _contacts.Add(contact with { First = first, Active = false });
        return true;
    }

    private void Touch(int a, int b, float margin, Span<Body> bodies)
    {
        Part pa = _parts[a], pb = _parts[b];
        ref readonly var one = ref bodies[pa.Body];
        ref readonly var two = ref bodies[pb.Body];
        var pair = new Pair(a, b, -1);
        if (!Moving(one) && !Moving(two))
        {
            Carry(pair);
            return;
        }
        Span<Collision2D.Point> found = stackalloc Collision2D.Point[2];
        int count = Collision2D.Collide(pa.Points, pa.Normals, pa.Shape.Radius, pb.Points, pb.Normals, pb.Shape.Radius, margin, found, out var normal);
        if (pa.Shape.Kind == Shape2DKind.Ledge && (count == 0 || !Lands(pair, pa.Normals[0], normal, found[..count], two.Center - pa.Points[0]))) return;
        Keep(pair, pa.Body, pb.Body, normal, found[..count], bodies);
    }

    // A ledge holds what touched it before or comes from its front.
    private bool Lands(Pair pair, Vector2 front, Vector2 normal, ReadOnlySpan<Collision2D.Point> found, Vector2 above)
    {
        if (Dot(front, normal) < .5f || Dot(front, above) <= 0) return false;
        if (_last.ContainsKey(pair)) return true;
        foreach (var p in found)
            if (p.Separation < -Margin) return false;
        return true;
    }

    private void TouchTiles(int ground, int part, float solid, float ledge, Span<Body> bodies)
    {
        var tiles = bodies[ground].Tiles!;
        var p = _parts[part];
        var origin = bodies[ground].Center;
        var grow = new Vector2(ledge, ledge);
        tiles.Near(p.Min - origin - grow, p.Max - origin + grow, _near);
        if (_near.Count == 0) return;
        bool moving = Moving(bodies[p.Body]);
        Span<Collision2D.Point> found = stackalloc Collision2D.Point[2];
        Span<Vector2> line = stackalloc Vector2[2], face = stackalloc Vector2[1];
        var middle = default(Vector2);
        foreach (var point in p.Points) middle += point;
        middle = Scale(middle, 1f / p.Points.Length);
        foreach (int index in _near)
        {
            var pair = new Pair(~ground, part, index);
            if (!moving)
            {
                Carry(pair);
                continue;
            }
            var edge = tiles.Edges[index];
            (line[0], line[1], face[0]) = (origin + edge.A, origin + edge.B, edge.Normal);
            if (Dot(edge.Normal, middle - line[0]) <= 0) continue;
            float margin = edge.Ledge ? ledge : solid;
            int count = Collision2D.Collide(line, face, 0, p.Points, p.Normals, p.Shape.Radius, margin, found, out var normal);
            if (count == 0) continue;
            if (edge.Ledge)
            {
                if (!Lands(pair, edge.Normal, normal, found[..count], middle - line[0])) continue;
            }
            else if (Dot(normal, edge.Normal) < .9999f && !Around(edge, normal))
            {
                // The way out leads into the next tile, so push away from this edge.
                float apart = float.PositiveInfinity;
                foreach (var point in p.Points) apart = MathF.Min(apart, Dot(edge.Normal, point - line[0]));
                if (apart > margin + p.Shape.Radius) continue;
                count = Collision2D.Clip(line, face, 0, 0, p.Points, p.Normals, p.Shape.Radius, 0, margin, found, out normal);
                if (count == 0) continue;
            }
            Keep(pair, ground, p.Body, normal, found[..count], bodies);
        }
    }

    // Whether a normal at an end of an edge lies between that edge and the next one around an outer corner.
    private static bool Around(in TileEdge edge, Vector2 normal)
    {
        bool end = Dot(normal, edge.B - edge.A) > 0;
        var next = end ? edge.After : edge.Before;
        if (next == default) return Dot(normal, edge.Normal) > 0;
        float turn = end ? 1 : -1;
        return turn * Cross(edge.Normal, next) > 1e-4f && turn * Cross(edge.Normal, normal) >= -1e-4f && turn * Cross(normal, next) >= -1e-4f;
    }

    private void Keep(Pair pair, int a, int b, Vector2 normal, ReadOnlySpan<Collision2D.Point> found, Span<Body> bodies)
    {
        if (found.Length == 0) return;
        ref readonly var one = ref bodies[a];
        ref readonly var two = ref bodies[b];
        var contact = new Contact
        {
            Pair = pair, A = a, B = b, Normal = normal, First = _knots.Count, Count = found.Length, Active = true,
            Friction = MathF.Sqrt(one.Friction * two.Friction), Restitution = MathF.Max(one.Restitution, two.Restitution)
        };
        bool known = _last.TryGetValue(pair, out int old);
        foreach (var p in found)
        {
            var knot = new Knot { At = p.At, ArmA = p.At - one.Center, ArmB = p.At - two.Center, Separation = p.Separation, Id = p.Id };
            if (known)
            {
                // The same corners meet, or the points are close because the face on the other side took over.
                float nearest = .05f * PixelsPerMeter;
                for (int k = _lastContacts[old].First; k < _lastContacts[old].First + _lastContacts[old].Count; k++)
                {
                    float distance = _lastKnots[k].Id == p.Id ? -1 : Length(_lastKnots[k].At - p.At);
                    if (distance < nearest) (nearest, knot.Normal, knot.Tangent) = (distance, _lastKnots[k].Normal, _lastKnots[k].Tangent);
                }
            }
            _knots.Add(knot);
        }
        _contacts.Add(contact);
    }

    // Bodies that touch sleep and wake together.
    private void JoinIslands()
    {
        var bodies = CollectionsMarshal.AsSpan(_bodies);
        if (_island.Length < bodies.Length)
        {
            int capacity = Math.Max(16, bodies.Length * 2);
            _island = new int[capacity];
            _awake = new bool[capacity];
            _leastSleep = new float[capacity];
        }
        for (int i = 0; i < bodies.Length; i++) _island[i] = i;
        // With no contacts each body sleeps independently and none can wake another.
        if (_contacts.Count == 0) return;
        foreach (ref readonly var c in CollectionsMarshal.AsSpan(_contacts))
        {
            ref var a = ref bodies[c.A];
            ref var b = ref bodies[c.B];
            if (a.Motion == RigidMotion.Dynamic && b.Motion == RigidMotion.Dynamic)
            {
                int x = Root(c.A), y = Root(c.B);
                _island[Math.Max(x, y)] = Math.Min(x, y);
            }
            else if (Moving(a) && a.Motion == RigidMotion.Kinematic) Wake(ref b);
            else if (Moving(b) && b.Motion == RigidMotion.Kinematic) Wake(ref a);
        }
        // One that is awake wakes its island.
        var awake = _awake.AsSpan(0, bodies.Length);
        awake.Clear();
        for (int i = 0; i < bodies.Length; i++)
            if (bodies[i].Motion == RigidMotion.Dynamic && !bodies[i].Sleeping && !bodies[i].Disabled) awake[Root(i)] = true;
        for (int i = 0; i < bodies.Length; i++)
            if (bodies[i].Motion == RigidMotion.Dynamic && bodies[i].Sleeping && awake[Root(i)]) Wake(ref bodies[i]);
    }

    private int Root(int i)
    {
        while (_island[i] != i) i = _island[i] = _island[_island[i]];
        return i;
    }

    private void Sleep(float seconds)
    {
        var bodies = CollectionsMarshal.AsSpan(_bodies);
        float limit = .05f * PixelsPerMeter;
        var least = _leastSleep.AsSpan(0, bodies.Length);
        least.Fill(float.PositiveInfinity);
        for (int i = 0; i < bodies.Length; i++)
        {
            ref var b = ref bodies[i];
            if (b.Motion != RigidMotion.Dynamic || b.Sleeping || b.Disabled) continue;
            float speed = Length(b.Velocity) + MathF.Abs(b.AngularVelocity) * b.MaxExtent;
            b.SleepTime = speed > limit ? 0 : b.SleepTime + seconds;
            int root = Root(i);
            least[root] = MathF.Min(least[root], b.SleepTime);
        }
        for (int i = 0; i < bodies.Length; i++)
        {
            ref var b = ref bodies[i];
            if (b.Motion != RigidMotion.Dynamic || b.Sleeping || b.Disabled || least[Root(i)] < SleepSeconds) continue;
            b.Sleeping = true;
            (b.Velocity, b.AngularVelocity) = (default, 0);
        }
    }

    private readonly record struct Softness(float Bias, float Mass, float Impulse)
    {
        public static Softness Make(float hertz, float damping, float h)
        {
            float omega = 2 * MathF.PI * hertz, a1 = 2 * damping + h * omega, a2 = h * omega * a1, a3 = 1 / (1 + a2);
            return new(omega / a1, a2 * a3, a3);
        }
    }

    // The soft step of RigidWorld: per substep integrate velocities, warm start, solve with a soft bias, integrate
    // positions and relax without it. Restitution follows.
    private void Solve(float seconds)
    {
        var bodies = CollectionsMarshal.AsSpan(_bodies);
        var contacts = CollectionsMarshal.AsSpan(_contacts);
        var knots = CollectionsMarshal.AsSpan(_knots);
        float h = seconds / Substeps, hertz = MathF.Min(60, .25f / h);
        Softness soft = Softness.Make(hertz, 10, h), hard = Softness.Make(2 * hertz, 10, h);
        bool moving = false;
        foreach (ref var b in bodies)
        {
            (b.StartCenter, b.StartRotation, b.Moved) = (b.Center, b.Rotation, default);
            b.Solving = Moving(b);
            moving |= b.Solving;
        }
        foreach (ref var c in contacts)
        {
            ref readonly var a = ref bodies[c.A];
            ref readonly var b = ref bodies[c.B];
            c.Active = a.Solving && a.Motion == RigidMotion.Dynamic || b.Solving && b.Motion == RigidMotion.Dynamic;
            if (!c.Active) continue;
            c.Static = a.InverseMass == 0 || b.InverseMass == 0;
            var tangent = new Vector2(-c.Normal.Y, c.Normal.X);
            for (int k = c.First; k < c.First + c.Count; k++)
            {
                ref var p = ref knots[k];
                p.NormalMass = Inverse(a, b, p, c.Normal);
                p.TangentMass = Inverse(a, b, p, tangent);
                p.Adjusted = p.Separation - Dot(p.ArmB - p.ArmA, c.Normal);
                p.Approach = Dot(c.Normal, Relative(a, b, p));
                p.Most = 0;
            }
        }
        var gravityStep = Scale(Gravity, h);
        float linear = 1 / (1 + h * LinearDamping), angular = 1 / (1 + h * AngularDamping);
        for (int step = 0; moving && step < Substeps; step++)
        {
            foreach (ref var b in bodies)
            {
                if (!b.Solving || b.Motion != RigidMotion.Dynamic) continue;
                b.Velocity = Scale(b.Velocity + gravityStep, linear);
                b.AngularVelocity *= angular;
            }
            foreach (ref readonly var c in contacts)
            {
                if (!c.Active) continue;
                var tangent = new Vector2(-c.Normal.Y, c.Normal.X);
                for (int k = c.First; k < c.First + c.Count; k++)
                    Push(ref bodies[c.A], ref bodies[c.B], knots[k], Scale(c.Normal, knots[k].Normal) + Scale(tangent, knots[k].Tangent));
            }
            foreach (ref readonly var c in contacts)
                if (c.Active) SolveContact(c, knots, bodies, 1 / h, true, c.Static ? hard : soft);
            foreach (ref var b in bodies)
            {
                if (!b.Solving) continue;
                float spin = MathF.Abs(b.AngularVelocity) * h;
                if (spin > .25f * MathF.PI) b.AngularVelocity *= .25f * MathF.PI / spin;
                var move = Scale(b.Velocity, h);
                b.Moved += move;
                b.Center += move;
                b.Rotation = b.Rotation.Turned(b.AngularVelocity * h);
            }
            foreach (ref readonly var c in contacts)
                if (c.Active) SolveContact(c, knots, bodies, 1 / h, false, default);
        }
        foreach (ref readonly var c in contacts)
        {
            if (!c.Active || c.Restitution == 0) continue;
            for (int k = c.First; k < c.First + c.Count; k++)
            {
                ref var p = ref knots[k];
                if (p.Approach > -PixelsPerMeter || p.Most == 0) continue;
                float total = MathF.Max(p.Normal - p.NormalMass * (Dot(c.Normal, Relative(bodies[c.A], bodies[c.B], p)) + c.Restitution * p.Approach), 0);
                float impulse = total - p.Normal;
                p.Normal = total;
                p.Most = MathF.Max(p.Most, impulse);
                Push(ref bodies[c.A], ref bodies[c.B], p, Scale(c.Normal, impulse));
            }
        }
        foreach (ref var b in bodies)
        {
            if (!b.Aimed) continue;
            // Land on the pixel without rounding from the way there.
            b.Center = b.Target + b.Rotation.Apply(b.LocalCenter);
            b.Moved = b.Center - b.StartCenter;
        }
    }

    private static float Inverse(in Body a, in Body b, in Knot p, Vector2 axis)
    {
        float ra = Cross(p.ArmA, axis), rb = Cross(p.ArmB, axis);
        float k = a.InverseMass + b.InverseMass + a.InverseInertia * ra * ra + b.InverseInertia * rb * rb;
        return k > 0 ? 1 / k : 0;
    }

    private static Vector2 Relative(in Body a, in Body b, in Knot p) =>
        b.Velocity + Spin(b.AngularVelocity, p.ArmB) - a.Velocity - Spin(a.AngularVelocity, p.ArmA);

    private static void Push(ref Body a, ref Body b, in Knot p, Vector2 impulse)
    {
        a.Velocity -= Scale(impulse, a.InverseMass);
        a.AngularVelocity -= a.InverseInertia * Cross(p.ArmA, impulse);
        b.Velocity += Scale(impulse, b.InverseMass);
        b.AngularVelocity += b.InverseInertia * Cross(p.ArmB, impulse);
    }

    private void SolveContact(in Contact c, Span<Knot> knots, Span<Body> bodies, float inverseH, bool useBias, Softness soft)
    {
        ref var a = ref bodies[c.A];
        ref var b = ref bodies[c.B];
        var tangent = new Vector2(-c.Normal.Y, c.Normal.X);
        Rotation2D turnA = Since(a), turnB = Since(b);
        for (int k = c.First; k < c.First + c.Count; k++)
        {
            ref var p = ref knots[k];
            float s = Dot(b.Moved - a.Moved + (turnB.Apply(p.ArmB) - turnA.Apply(p.ArmA)), c.Normal) + p.Adjusted;
            float bias = 0, mass = 1, relax = 0;
            if (s > 0) bias = s * inverseH;
            else if (useBias) (bias, mass, relax) = (MathF.Max(soft.Bias * s, -3 * PixelsPerMeter), soft.Mass, soft.Impulse);
            float total = MathF.Max(p.Normal - p.NormalMass * mass * (Dot(c.Normal, Relative(a, b, p)) + bias) - relax * p.Normal, 0);
            float impulse = total - p.Normal;
            p.Normal = total;
            p.Most = MathF.Max(p.Most, total);
            Push(ref a, ref b, p, Scale(c.Normal, impulse));
        }
        for (int k = c.First; k < c.First + c.Count; k++)
        {
            ref var p = ref knots[k];
            float limit = c.Friction * p.Normal;
            float total = Math.Clamp(p.Tangent - p.TangentMass * Dot(tangent, Relative(a, b, p)), -limit, limit);
            float impulse = total - p.Tangent;
            p.Tangent = total;
            Push(ref a, ref b, p, Scale(tangent, impulse));
        }
    }

    private static Rotation2D Since(in Body b) => new(b.Rotation.Cos * b.StartRotation.Cos + b.Rotation.Sin * b.StartRotation.Sin,
        b.Rotation.Sin * b.StartRotation.Cos - b.Rotation.Cos * b.StartRotation.Sin);

    // Sweep a circle in the middle of each body that moved farther than contacts looked ahead, and stop it at the first
    // surface. It keeps its velocity, so the contacts of the next tick resolve the impact.
    private void StopFast()
    {
        var bodies = CollectionsMarshal.AsSpan(_bodies);
        for (int i = 0; i < bodies.Length; i++)
            if (bodies[i].Solving) PoseParts(i);
        for (int i = 0; i < bodies.Length; i++)
        {
            ref var b = ref bodies[i];
            if (!b.Solving || b.Motion != RigidMotion.Dynamic || b.Trigger || Length(b.Moved) <= .5f * b.MinExtent) continue;
            float core = .5f * b.MinExtent, first = 1;
            var way = b.Center - b.StartCenter;
            var reach = new Vector2(core, core);
            Vector2 low = new(MathF.Min(b.Center.X, b.StartCenter.X), MathF.Min(b.Center.Y, b.StartCenter.Y)),
                high = new(MathF.Max(b.Center.X, b.StartCenter.X), MathF.Max(b.Center.Y, b.StartCenter.Y));
            (low, high) = (low - reach, high + reach);
            foreach (int ground in _grounds)
            {
                ref readonly var g = ref bodies[ground];
                if (g.Disabled || !LayersMeet(g.Layer, b.Layer)) continue;
                g.Tiles!.Near(low - g.Center, high - g.Center, _near);
                foreach (int index in _near)
                {
                    var e = g.Tiles.Edges[index];
                    first = MathF.Min(first, FirstTouch(g.Center + e.A, g.Center + e.B, e.Normal, b.StartCenter, way, e.Ledge ? b.MinExtent : core));
                }
            }
            foreach (var part in _parts)
            {
                ref readonly var o = ref bodies[part.Body];
                if (part.Body == i || o.Disabled || o.Trigger || !LayersMeet(o.Layer, b.Layer) || part.Min.X > high.X || part.Max.X < low.X || part.Min.Y > high.Y || part.Max.Y < low.Y
                    || o.Motion == RigidMotion.Dynamic && Length(o.Moved) > .5f * o.MinExtent) continue;
                if (part.Shape.Kind == Shape2DKind.Ledge) first = MathF.Min(first, FirstTouch(part.Points[0], part.Points[1], part.Normals[0], b.StartCenter, way, b.MinExtent));
                else if (Collision2D.Ray(part.Points, part.Normals, part.Shape.Radius + core, b.StartCenter, way, out float t, out _)) first = MathF.Min(first, t);
            }
            if (first >= 1) continue;
            b.Center = b.StartCenter + Scale(way, first);
            PoseParts(i);
        }
    }

    // When a circle that starts in front of a line reaches it, or 1.
    private static float FirstTouch(Vector2 a, Vector2 b, Vector2 normal, Vector2 from, Vector2 way, float core)
    {
        float speed = Dot(normal, way), gap = Dot(normal, from - a);
        if (speed >= 0 || gap <= 0) return 1;
        // Already closer than the circle is wide: the center still must not cross.
        float t = gap > core ? (core - gap) / speed : 0;
        if (t >= 1) return 1;
        var at = from + Scale(way, t) - a;
        float x = Dot(at, b - a), length = Dot(b - a, b - a), edge = core * MathF.Sqrt(length);
        if (x < -edge || x > length + edge) return 1;
        if (t > 0) return t;
        // Only stop at the start when the center would come out behind the line.
        return gap + speed < 0 ? MathF.Max(0, (.5f * MathF.Min(gap, core) - gap) / speed) : 1;
    }

    /// <summary>A number that depends on every bit of every body's pose, velocity and sleep, to compare two runs.</summary>
    public ulong Digest()
    {
        ulong hash = 14695981039346656037;
        void Mix(float value)
        {
            uint bits = BitConverter.SingleToUInt32Bits(value);
            for (int i = 0; i < 4; i++) hash = (hash ^ (bits >> (8 * i) & 0xFF)) * 1099511628211;
        }
        foreach (ref readonly var b in CollectionsMarshal.AsSpan(_bodies))
        {
            Mix(b.Center.X); Mix(b.Center.Y); Mix(b.Rotation.Cos); Mix(b.Rotation.Sin);
            Mix(b.Velocity.X); Mix(b.Velocity.Y); Mix(b.AngularVelocity);
            hash = (hash ^ (b.Disabled ? 2u : b.Sleeping ? 1u : 0u)) * 1099511628211;
        }
        foreach (ulong pair in _inside) hash = (hash ^ pair) * 1099511628211;
        return hash;
    }
}
