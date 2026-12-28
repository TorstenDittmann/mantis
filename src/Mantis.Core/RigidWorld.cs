using System.Numerics;
using static Mantis.Core.RigidMath;

namespace Mantis.Core;

public enum RigidMotion
{
    /// <summary>Never moves. Collides with dynamic bodies.</summary>
    Static,
    /// <summary>Moves at a velocity set by the game and pushes dynamic bodies without reacting.</summary>
    Kinematic,
    /// <summary>Moves under gravity, impulses and contacts.</summary>
    Dynamic
}

/// <summary>A read-only view of one body. Position is the body origin that its shapes are placed around.</summary>
public readonly record struct RigidBodyState(
    RigidMotion Motion, Vector3 Position, Quaternion Orientation, Vector3 Velocity, Vector3 AngularVelocity,
    Vector3 CenterOfMass, float Mass, bool Sleeping)
{
    /// <summary>False while <see cref="RigidWorld.SetEnabled"/> keeps the body out of the world.</summary>
    public bool Enabled { get; init; } = true;

    /// <summary>Whether the body only reports what enters it. See <see cref="RigidWorld.AddTrigger"/>.</summary>
    public bool Trigger { get; init; }

    /// <summary>The collision layer, from 0 to 31. See <see cref="RigidWorld.SetLayer"/>.</summary>
    public int Layer { get; init; }
}

/// <summary>Work and contact quality of the latest tick.</summary>
public readonly record struct RigidStepStats(
    int Pairs, int Manifolds, int Points, int Awake, int Sleeping, float MaxPenetration, int DeepPoints);

/// <summary>
/// A deterministic rigid-body world of spheres, capsules, convex hulls, triangle meshes and compound bodies. One call to
/// <see cref="Step"/> advances one fixed tick in a fixed order with scalar arithmetic, so the same
/// inputs give bit-identical results on every runtime. Contacts use a soft-step solver with
/// sub-steps, warm starting and relaxation. Speculative contacts sized to each body's motion
/// prevent tunneling. Hinges, ball joints, springs, ropes, wheels, sliders, welds and motors connect bodies and can break. Touching or connected
/// bodies sleep together as an island.
/// </summary>
public sealed partial class RigidWorld
{
    /// <summary>Allowed overlap in world units. Contacts within this distance count as touching.</summary>
    public const float LinearSlop = .005f;
    public const float SpeculativeDistance = 4 * LinearSlop;

    private readonly List<Body> _bodies = [];
    private readonly List<RigidPart> _parts = [];
    private readonly List<int> _order = [];
    private Manifold[] _manifolds = new Manifold[64];
    private Point[] _points = new Point[256];
    private Manifold[] _previousManifolds = new Manifold[64];
    private Point[] _previousPoints = new Point[256];
    private int _manifoldCount, _pointCount, _previousManifoldCount;
    private readonly Dictionary<ulong, int> _previous = new(PairHash.Shared);
    private int[] _parent = [];
    // Scratch that grows with the world, so a large one steps without allocating.
    private float[] _reach = [], _least = [], _minX = [];
    private Comparison<int>? _byMinX;
    private Impact[] _impact = [];
    private bool[] _keepAwake = [], _rootAwake = [], _fast = [];
    private SweepBox[] _boxes = [];
    private int[] _solving = [];
    private int _solvingCount;

    public RigidWorld(Vector3? gravity = null) => Gravity = gravity ?? new Vector3(0, -9.81f, 0);

    public Vector3 Gravity { get; set; }

    /// <summary>Solver sub-steps per tick. Four keeps tall stacks upright at 60 ticks per second.</summary>
    public int Substeps { get; init; } = 4;

    /// <summary>Contact stiffness in hertz. Contacts with static bodies use twice this value.</summary>
    public float ContactHertz { get; init; } = 30;

    public float ContactDampingRatio { get; init; } = 10;

    /// <summary>The fastest a contact separates overlapping bodies, in world units per second.</summary>
    public float MaxPushVelocity { get; init; } = 3;

    /// <summary>Impacts slower than this do not bounce.</summary>
    public float RestitutionThreshold { get; init; } = 1;

    /// <summary>A body slower than this, at its center and its farthest point, can fall asleep.</summary>
    public float SleepVelocity { get; init; } = .05f;

    public float SleepSeconds { get; init; } = .5f;

    public float LinearDamping { get; init; }

    public float AngularDamping { get; init; } = .05f;

    /// <summary>Resists rolling on contacts involving a sphere, as a lever arm in world units.</summary>
    public float RollingResistance { get; init; } = .02f;

    /// <summary>Body slots in use, including removed ones. Ids run from zero.</summary>
    public int Count => _bodies.Count;

    public long Tick { get; private set; }

    public RigidStepStats Stats { get; private set; }

    /// <summary>Add a body. Its center of mass and inertia follow from the shapes and their densities.</summary>
    public int Add(RigidMotion motion, ReadOnlySpan<RigidShape> shapes, Vector3 position, Quaternion? orientation = null,
        float friction = .6f, float restitution = 0, int layer = 0) =>
        Insert(motion, shapes, position, orientation, friction, restitution, layer, false);

    private int Insert(RigidMotion motion, ReadOnlySpan<RigidShape> shapes, Vector3 position, Quaternion? orientation,
        float friction, float restitution, int layer, bool trigger)
    {
        if (shapes.IsEmpty) throw new ArgumentException("A body needs at least one shape.", nameof(shapes));
        if (!Enum.IsDefined(motion)) throw new ArgumentOutOfRangeException(nameof(motion));
        if (!Physics3D.Finite(position)) throw new ArgumentOutOfRangeException(nameof(position));
        var rotation = orientation ?? Quaternion.Identity;
        if (!RigidMath.Finite(rotation) || !(rotation.LengthSquared() > 0)) throw new ArgumentOutOfRangeException(nameof(orientation));
        if (!float.IsFinite(friction) || friction < 0) throw new ArgumentOutOfRangeException(nameof(friction));
        if (!float.IsFinite(restitution) || restitution is < 0 or > 1) throw new ArgumentOutOfRangeException(nameof(restitution));
        CheckLayer(layer);
        bool meshed = false;
        foreach (ref readonly var shape in shapes)
        {
            if (shape.Density <= 0) throw new ArgumentException("Expected an initialized shape.", nameof(shapes));
            meshed |= shape.Mesh is not null;
        }
        if (meshed && (motion != RigidMotion.Static || trigger)) throw new ArgumentException("Only a static body can have a triangle mesh.", nameof(shapes));
        rotation = RigidMath.Normalize(rotation);

        float mass = 0;
        Vector3 moment = default;
        // A mesh encloses nothing, so its body weighs nothing.
        foreach (var shape in meshed ? [] : shapes)
        {
            var (m, c, _) = shape.MassProperties();
            mass += m;
            moment += Scale(c, m);
        }
        var center = meshed ? default : Scale(moment, 1 / mass);
        var inertia = Mat3.Zero;
        foreach (var shape in meshed ? [] : shapes)
        {
            var (m, c, i) = shape.MassProperties();
            var d = c - center;
            inertia += i + (Mat3.Identity * Dot(d, d) - Mat3.Outer(d, d)) * m;
        }

        int id = FreeBody(shapes.Length);
        bool reused = id >= 0;
        if (!reused) id = _bodies.Count;
        int firstPart = reused ? _bodies[id].FirstPart : _parts.Count;
        var free = inertia.Inverse();
        var body = new Body
        {
            Motion = motion,
            LocalCenter = center,
            Center = position + Rotate(rotation, center),
            Rotation = rotation,
            Friction = friction,
            Restitution = restitution,
            Mass = mass,
            InverseMass = motion == RigidMotion.Dynamic ? 1 / mass : 0,
            InverseInertia = motion == RigidMotion.Dynamic ? free : Mat3.Zero,
            FreeInverseInertia = free,
            FirstPart = firstPart,
            PartCount = shapes.Length,
            Layer = layer,
            Trigger = trigger,
            Meshed = meshed
        };
        float inner = float.PositiveInfinity, outer = 0;
        int slot = firstPart;
        foreach (var shape in shapes)
        {
            var part = new RigidPart
            {
                Shape = shape,
                Body = id,
                LocalPosition = shape.Position - center,
                LocalRotation = shape.Rotation
            };
            _order.Add(slot);
            if (reused) _parts[slot++] = part;
            else
            {
                _parts.Add(part);
                slot++;
            }
            if (shape.Mesh is { } mesh)
            {
                outer = MathF.Max(outer, Length(part.LocalPosition) + Length(Vector3.Max(Vector3.Abs(mesh.Min), Vector3.Abs(mesh.Max))));
                inner = 0;
            }
            else if (shape.Hull is null)
            {
                outer = MathF.Max(outer, Length(part.LocalPosition) + shape.HalfLength + shape.Radius);
                inner = MathF.Min(inner, shape.Radius);
            }
            else
            {
                foreach (var v in shape.Hull.Vertices)
                    outer = MathF.Max(outer, Length(part.LocalPosition + Rotate(shape.Rotation, v)));
                for (int f = 0; f < shape.Hull.Normals.Length; f++)
                    inner = MathF.Min(inner, shape.Hull.Offsets[f] - Dot(shape.Hull.Normals[f], shape.Hull.Centroid));
            }
        }
        body.MaxExtent = outer;
        body.MinExtent = inner;
        if (reused)
        {
            _bodies[id] = body;
            _removedBodies--;
        }
        else _bodies.Add(body);
        _treeBuilt = false;
        PoseParts(id);
        return id;
    }

    public RigidBodyState this[int id]
    {
        get
        {
            ref readonly var b = ref Get(id);
            return new(b.Motion, b.Center - Rotate(b.Rotation, b.LocalCenter), b.Rotation, b.Velocity, b.AngularVelocity,
                b.Center, b.Mass, b.Sleeping && !b.Disabled) { Enabled = !b.Disabled, Trigger = b.Trigger, Layer = b.Layer };
        }
    }

    /// <summary>Set linear and angular velocity in world space. A static body ignores the call.</summary>
    public void SetVelocity(int id, Vector3 velocity, Vector3 angularVelocity = default)
    {
        ref var b = ref Get(id);
        if (!Physics3D.Finite(velocity) || !Physics3D.Finite(angularVelocity)) throw new ArgumentException("Expected finite velocities.");
        if (b.Motion == RigidMotion.Static) return;
        b.Velocity = velocity;
        b.AngularVelocity = angularVelocity;
        Wake(ref b);
    }

    /// <summary>Apply a world-space impulse at a world point, or at the center of mass.</summary>
    public void ApplyImpulse(int id, Vector3 impulse, Vector3? point = null)
    {
        ref var b = ref Get(id);
        if (!Physics3D.Finite(impulse) || point is { } p && !Physics3D.Finite(p)) throw new ArgumentException("Expected a finite impulse.");
        if (b.Motion != RigidMotion.Dynamic) return;
        b.Velocity += Scale(impulse, b.InverseMass);
        if (point is { } at)
            b.AngularVelocity += WorldInverseInertia(b).Transform(Cross(at - b.Center, impulse));
        Wake(ref b);
    }

    /// <summary>Teleport a body. Contacts are rebuilt on the next tick.</summary>
    public void SetPose(int id, Vector3 position, Quaternion orientation)
    {
        ref var b = ref Get(id);
        if (!Physics3D.Finite(position) || !RigidMath.Finite(orientation) || !(orientation.LengthSquared() > 0))
            throw new ArgumentException("Expected a finite pose.");
        if (b.IsGround) throw new InvalidOperationException("Ground cannot move.");
        b.Rotation = RigidMath.Normalize(orientation);
        b.Center = position + Rotate(b.Rotation, b.LocalCenter);
        Wake(ref b);
        WakeTouching(id);
        if (_joints.Count > 0) WakeJoined(id);
        PoseParts(id);
    }

    /// <summary>
    /// Take a body out of the world or put it back. A disabled body keeps its pose and velocity, but it
    /// neither moves nor touches anything, and its joints hold nothing. Whatever rested on it wakes.
    /// </summary>
    public void SetEnabled(int id, bool enabled)
    {
        ref var b = ref Get(id);
        if (b.Disabled != enabled) return;
        if (b.IsGround) _groundSeen = -1;
        if (enabled)
        {
            b.Disabled = false;
            Wake(ref b);
            // The reactions from before it left mean nothing in its new place.
            foreach (ref var j in System.Runtime.InteropServices.CollectionsMarshal.AsSpan(_joints))
                if (j.A == id || j.B == id) Clear(ref j);
        }
        else
        {
            WakeTouching(id);
            b.Disabled = b.Sleeping = true;
        }
        WakeJoined(id);
    }

    /// <summary>Never collide two bodies with each other, such as neighboring limbs that overlap by design.</summary>
    public void Ignore(int bodyA, int bodyB)
    {
        ref var a = ref Get(bodyA);
        ref var b = ref Get(bodyB);
        if (bodyA == bodyB) throw new ArgumentException("Expected two different bodies.");
        ulong pair = PairKey(bodyA, bodyB);
        if (_ignored.Contains(pair)) return;
        _ignored.Add(pair);
        _linked.Add(pair);
        Wake(ref a);
        Wake(ref b);
    }

    /// <summary>FNV-1a over the bit patterns of every body's pose, velocity and sleep state and every joint's load.</summary>
    public ulong Digest()
    {
        var hash = new Fnv();
        foreach (ref readonly var b in System.Runtime.InteropServices.CollectionsMarshal.AsSpan(_bodies))
        {
            hash.AddBytes(b.Center.X); hash.AddBytes(b.Center.Y); hash.AddBytes(b.Center.Z);
            hash.AddBytes(b.Rotation.X); hash.AddBytes(b.Rotation.Y); hash.AddBytes(b.Rotation.Z); hash.AddBytes(b.Rotation.W);
            hash.AddBytes(b.Velocity.X); hash.AddBytes(b.Velocity.Y); hash.AddBytes(b.Velocity.Z);
            hash.AddBytes(b.AngularVelocity.X); hash.AddBytes(b.AngularVelocity.Y); hash.AddBytes(b.AngularVelocity.Z);
            hash.Add(b.Disabled ? 2u : b.Sleeping ? 1u : 0u);
        }
        foreach (var j in _joints)
        {
            hash.AddBytes(j.PointImpulse.X); hash.AddBytes(j.PointImpulse.Y); hash.AddBytes(j.PointImpulse.Z);
            hash.AddBytes(j.AngularImpulse.X); hash.AddBytes(j.AngularImpulse.Y); hash.AddBytes(j.AngularImpulse.Z);
            hash.AddBytes(j.SpringImpulse); hash.AddBytes(j.LowerImpulse); hash.AddBytes(j.UpperImpulse); hash.AddBytes(j.FrictionImpulse); hash.AddBytes(j.Angle);
            hash.Add(j.BrokenTick >= 0 ? 1u : 0u);
            if (j.DriveTorque == 0) continue;
            hash.AddBytes(j.DriveImpulse.X); hash.AddBytes(j.DriveImpulse.Y); hash.AddBytes(j.DriveImpulse.Z);
        }
        // Who is inside a trigger. Worlds without one keep the digests they had before triggers existed.
        foreach (ulong pair in _inside) hash.Add(pair);
        return hash.Value;
    }

    /// <summary>Advance one fixed tick.</summary>
    public void Step(float seconds = Physics3D.TickSeconds)
    {
        if (!float.IsFinite(seconds) || seconds <= 0) throw new ArgumentOutOfRangeException(nameof(seconds));
        if (Substeps < 1) throw new InvalidOperationException("Use at least one sub-step.");
        WakeOnChangedGround();
        Collide(seconds);
        int awake = UpdateIslands();
        Solve(seconds);
        Continuous();
        FindTriggered();
        int sleeping = Sleep(seconds);
        Stats = Stats with { Awake = awake - sleeping, Sleeping = CountSleeping() };
        Tick++;
    }

    private ref Body Get(int id)
    {
        if (!Contains(id)) throw new ArgumentOutOfRangeException(nameof(id));
        return ref System.Runtime.InteropServices.CollectionsMarshal.AsSpan(_bodies)[id];
    }

    private static void Wake(ref Body b)
    {
        // A disabled body counts as asleep, so the solver and the islands skip it.
        if (b.Disabled) return;
        b.Sleeping = false;
        b.SleepTime = 0;
    }

    private static Mat3 WorldInverseInertia(in Body b) => b.InverseInertia.Rotated(Mat3.FromQuaternion(b.Rotation));

    private void PoseParts(int id)
    {
        ref readonly var b = ref System.Runtime.InteropServices.CollectionsMarshal.AsSpan(_bodies)[id];
        for (int i = b.FirstPart; i < b.FirstPart + b.PartCount; i++) _parts[i].Pose(b.Center, b.Rotation);
        Unfit(b);
    }

    private bool Moving(in Body b) => b.Motion switch
    {
        RigidMotion.Dynamic => !b.Sleeping,
        RigidMotion.Kinematic => !b.Disabled && (b.Velocity != Vector3.Zero || b.AngularVelocity != Vector3.Zero),
        _ => false
    };

    // Speculative reach: the farthest any point of the body travels this tick at its current velocity,
    // capped at half its thinnest part. Faster motion is caught by the continuous pass instead, which
    // avoids phantom contacts between fast bodies that pass each other.
    private float Reach(in Body b, float seconds) =>
        Moving(b) ? MathF.Min((Length(b.Velocity) + Length(b.AngularVelocity) * b.MaxExtent) * seconds, .5f * b.MinExtent) : 0;

    // Bound on the rotation angle of a unit quaternion's turn: θ = 2·asin(|xyz|) ≤ π·|xyz| for θ ≤ π.
    // The factor 1.3 covers the uneven angular rate of normalized linear interpolation.
    private static float TurnBound(Quaternion q) => 1.3f * MathF.PI * MathF.Sqrt(q.X * q.X + q.Y * q.Y + q.Z * q.Z);

    private void Collide(float seconds)
    {
        var bodies = System.Runtime.InteropServices.CollectionsMarshal.AsSpan(_bodies);

        // Swap buffers. The previous tick's points supply warm-start impulses.
        (_manifolds, _previousManifolds) = (_previousManifolds, _manifolds);
        (_points, _previousPoints) = (_previousPoints, _points);
        _previousManifoldCount = _manifoldCount;
        _previous.Clear();
        for (int i = 0; i < _previousManifoldCount; i++) _previous.TryAdd(_previousManifolds[i].Key, i);
        _manifoldCount = _pointCount = 0;

        // Sweep and prune along X. Insertion sort keeps the nearly sorted order cheap and deterministic.
        var reach = Scratch(ref _reach, bodies.Length);
        for (int i = 0; i < bodies.Length; i++) reach[i] = Reach(bodies[i], seconds) + SpeculativeDistance * .5f;
        var parts = System.Runtime.InteropServices.CollectionsMarshal.AsSpan(_parts);
        var minX = Scratch(ref _minX, parts.Length);
        // Disabled bodies and triggers sort past every other box, which ends each scan before it reaches them.
        for (int i = 0; i < parts.Length; i++)
            minX[i] = bodies[parts[i].Body].Disabled || bodies[parts[i].Body].Trigger ? float.PositiveInfinity : parts[i].Min.X - reach[parts[i].Body];
        var order = System.Runtime.InteropServices.CollectionsMarshal.AsSpan(_order);
        int shiftsLeft = order.Length;
        for (int i = 1; i < order.Length; i++)
        {
            int item = order[i];
            float key = minX[item];
            int j = i - 1;
            while (j >= 0 && (minX[order[j]] > key || minX[order[j]] == key && order[j] > item))
            {
                order[j + 1] = order[j];
                j--;
            }
            order[j + 1] = item;
            // A fresh level, a restore or a teleport can scramble the sweep. Limit insertion
            // sort to linear work, then finish with the same total order, including ties.
            shiftsLeft -= i - (j + 1);
            if (shiftsLeft < 0)
            {
                order.Sort(_byMinX ??= (a, b) => _minX[a] == _minX[b] ? a.CompareTo(b) : _minX[a].CompareTo(_minX[b]));
                break;
            }
        }

        // Copy the grown boxes in sweep order, so the scan reads one array instead of every part and body.
        var boxes = Scratch(ref _boxes, order.Length);
        for (int i = 0; i < order.Length; i++)
        {
            var part = parts[order[i]];
            float grow = reach[part.Body];
            bool moves = bodies[part.Body].Motion == RigidMotion.Dynamic && !bodies[part.Body].Disabled;
            boxes[i] = new()
            {
                MinX = minX[order[i]], MaxX = part.Max.X + grow, MinY = part.Min.Y - grow, MaxY = part.Max.Y + grow,
                MinZ = part.Min.Z - grow, MaxZ = part.Max.Z + grow, Body = part.Body, Dynamic = moves
            };
        }

        int pairs = 0, deep = 0;
        float penetration = 0;
        // Boxes at infinity come last and meet nothing.
        int count = order.Length;
        while (count > 0 && float.IsPositiveInfinity(boxes[count - 1].MinX)) count--;
        var bands = SortIntoBands(boxes[..count]);
        for (int i = 0; i < count; i++)
        {
            foreach (int j in Partners(boxes, i, bands))
            {
                ref readonly var box = ref boxes[i];
                ref readonly var next = ref boxes[j];
                var (partA, partB) = box.Body < next.Body ? (order[i], order[j]) : (order[j], order[i]);
                CollidePair(partA, partB, seconds, ref pairs, ref deep, ref penetration);
            }
        }
        CollideGround(seconds, ref pairs, ref deep, ref penetration);
        CollideCaves(seconds, ref pairs, ref deep, ref penetration);
        int points = 0;
        for (int i = 0; i < _manifoldCount; i++) points += _manifolds[i].Count;
        Stats = new RigidStepStats(pairs, _manifoldCount, points, 0, 0, penetration, deep);
    }

    private void CollidePair(int partA, int partB, float seconds, ref int pairs, ref int deep, ref float penetration)
    {
        RigidPart a = _parts[partA], b = _parts[partB];
        if (Linked(a.Body, b.Body)) return;
        var bodies = System.Runtime.InteropServices.CollectionsMarshal.AsSpan(_bodies);
        ref readonly var bodyA = ref bodies[a.Body];
        ref readonly var bodyB = ref bodies[b.Body];
        bool meshed = bodyA.Meshed && a.Shape.Mesh is not null || bodyB.Meshed && b.Shape.Mesh is not null;
        pairs++;
        ulong key = meshed ? MeshContact(partA, partB) : (ulong)(uint)partA << 32 | (uint)partB;
        if (!Moving(bodyA) && !Moving(bodyB))
        {
            // Both rest. Keep their contacts so a wake-up starts from the stored impulses.
            if (!_previous.TryGetValue(key, out int old)) return;
            Carry(old);
            // A mesh has one manifold for each direction it pushes in.
            if (meshed)
                while (++old < _previousManifoldCount && _previousManifolds[old].Key == key) Carry(old);
            return;
        }
        float margin = SpeculativeDistance + Reach(bodyA, seconds) + Reach(bodyB, seconds);
        if (meshed)
        {
            CollideMesh(key, margin, ref deep, ref penetration);
            return;
        }
        Span<ManifoldPoint> found = stackalloc ManifoldPoint[4];
        int count = RigidCollision.Collide(a, b, margin, found, out var normal);
        if (count == 0) return;
        for (int k = 0; k < count; k++)
        {
            penetration = MathF.Max(penetration, -found[k].Separation);
            if (found[k].Separation < -.1f) deep++;
        }
        AddManifold(key, a.Body, b.Body, normal, found[..count], a.Round || b.Round);
    }

    private static Span<T> Scratch<T>(ref T[] array, int count)
    {
        if (array.Length < count) array = new T[Math.Max(count, array.Length * 2)];
        return array.AsSpan(0, count);
    }

    private void Carry(int old)
    {
        ref var m = ref _previousManifolds[old];
        EnsureCapacity(m.Count);
        var copy = m;
        copy.First = _pointCount;
        Array.Copy(_previousPoints, m.First, _points, _pointCount, m.Count);
        _pointCount += m.Count;
        _manifolds[_manifoldCount++] = copy;
    }

    private void EnsureCapacity(int points)
    {
        if (_manifoldCount == _manifolds.Length) Array.Resize(ref _manifolds, _manifolds.Length * 2);
        if (_pointCount + points > _points.Length) Array.Resize(ref _points, Math.Max(_points.Length * 2, _pointCount + points));
    }

    private void AddManifold(ulong key, int a, int b, Vector3 normal, ReadOnlySpan<ManifoldPoint> found, bool round)
    {
        EnsureCapacity(found.Length);
        ref readonly var bodyA = ref System.Runtime.InteropServices.CollectionsMarshal.AsSpan(_bodies)[a];
        ref readonly var bodyB = ref System.Runtime.InteropServices.CollectionsMarshal.AsSpan(_bodies)[b];
        var (t1, t2) = Basis(normal);
        var manifold = new Manifold
        {
            Key = key, A = a, B = b, Normal = normal, Tangent1 = t1, Tangent2 = t2,
            First = _pointCount, Count = found.Length,
            Friction = MathF.Sqrt(bodyA.Friction * bodyB.Friction),
            Restitution = MathF.Max(bodyA.Restitution, bodyB.Restitution),
            Rolling = round ? RollingResistance : 0
        };
        // Terrain and meshes match their own points.
        int old = -1;
        bool matched = key < GroundKey && _previous.TryGetValue(key, out old);
        for (int k = 0; k < found.Length; k++)
        {
            var p = new Point
            {
                AnchorA = found[k].Position - bodyA.Center,
                AnchorB = found[k].Position - bodyB.Center,
                Separation = found[k].Separation,
                Id = found[k].Id
            };
            if (matched)
            {
                ref readonly var m = ref _previousManifolds[old];
                for (int q = m.First; q < m.First + m.Count; q++)
                {
                    ref readonly var before = ref _previousPoints[q];
                    if (before.Id != p.Id) continue;
                    p.NormalImpulse = before.NormalImpulse;
                    // Re-express friction in the new tangent basis.
                    var friction = Scale(m.Tangent1, before.TangentImpulse1) + Scale(m.Tangent2, before.TangentImpulse2);
                    p.TangentImpulse1 = Dot(friction, t1);
                    p.TangentImpulse2 = Dot(friction, t2);
                    break;
                }
            }
            _points[_pointCount++] = p;
        }
        _manifolds[_manifoldCount++] = manifold;
    }

    // Union touching and connected dynamic bodies. Any moving member wakes its whole island. Returns the awake count.
    private int UpdateIslands()
    {
        var bodies = System.Runtime.InteropServices.CollectionsMarshal.AsSpan(_bodies);
        if (_parent.Length < bodies.Length) _parent = new int[Math.Max(bodies.Length, _parent.Length * 2)];
        for (int i = 0; i < bodies.Length; i++) _parent[i] = i;
        var keepAwake = Scratch(ref _keepAwake, bodies.Length);
        keepAwake.Clear();
        for (int i = 0; i < _manifoldCount; i++)
        {
            ref readonly var m = ref _manifolds[i];
            ref readonly var a = ref bodies[m.A];
            ref readonly var b = ref bodies[m.B];
            if (a.Motion == RigidMotion.Dynamic && b.Motion == RigidMotion.Dynamic) Union(m.A, m.B);
            else if (a.Motion == RigidMotion.Kinematic && Moving(a)) keepAwake[m.B] = true;
            else if (b.Motion == RigidMotion.Kinematic && Moving(b)) keepAwake[m.A] = true;
        }
        foreach (ref readonly var j in System.Runtime.InteropServices.CollectionsMarshal.AsSpan(_joints))
        {
            ref readonly var a = ref bodies[j.A];
            ref readonly var b = ref bodies[j.B];
            if (j.BrokenTick >= 0 || a.Disabled || b.Disabled) continue;
            if (a.Motion == RigidMotion.Dynamic && b.Motion == RigidMotion.Dynamic) Union(j.A, j.B);
            else if (a.Motion == RigidMotion.Kinematic && Moving(a)) keepAwake[j.B] = true;
            else if (b.Motion == RigidMotion.Kinematic && Moving(b)) keepAwake[j.A] = true;
        }
        var rootAwake = Scratch(ref _rootAwake, bodies.Length);
        rootAwake.Clear();
        for (int i = 0; i < bodies.Length; i++)
            if (bodies[i].Motion == RigidMotion.Dynamic && (!bodies[i].Sleeping || keepAwake[i])) rootAwake[Find(i)] = true;
        int awake = 0;
        for (int i = 0; i < bodies.Length; i++)
        {
            ref var b = ref bodies[i];
            if (b.Motion != RigidMotion.Dynamic) continue;
            if (keepAwake[i]) b.SleepTime = 0;
            if (rootAwake[Find(i)])
            {
                if (b.Sleeping) Wake(ref b);
                awake++;
            }
        }
        return awake;
    }

    private int Find(int i)
    {
        while (_parent[i] != i) i = _parent[i] = _parent[_parent[i]];
        return i;
    }

    private void Union(int a, int b)
    {
        a = Find(a);
        b = Find(b);
        if (a == b) return;
        if (a < b) _parent[b] = a;
        else _parent[a] = b;
    }

    // Islands sleep together once every member has been slow for SleepSeconds.
    private int Sleep(float seconds)
    {
        var bodies = System.Runtime.InteropServices.CollectionsMarshal.AsSpan(_bodies);
        var least = Scratch(ref _least, bodies.Length);
        least.Fill(float.PositiveInfinity);
        float limit = SleepVelocity * SleepVelocity;
        for (int i = 0; i < bodies.Length; i++)
        {
            ref var b = ref bodies[i];
            if (b.Motion != RigidMotion.Dynamic || b.Sleeping) continue;
            float spin = Length(b.AngularVelocity) * b.MaxExtent;
            if (Dot(b.Velocity, b.Velocity) > limit || spin * spin > limit) b.SleepTime = 0;
            else b.SleepTime += seconds;
            int root = Find(i);
            least[root] = MathF.Min(least[root], b.SleepTime);
        }
        int slept = 0;
        for (int i = 0; i < bodies.Length; i++)
        {
            ref var b = ref bodies[i];
            if (b.Motion != RigidMotion.Dynamic || b.Sleeping || least[Find(i)] < SleepSeconds) continue;
            b.Sleeping = true;
            b.Velocity = b.AngularVelocity = Vector3.Zero;
            b.Ground = GroundUnder(i);
            slept++;
        }
        return slept;
    }

    private int CountSleeping()
    {
        int count = 0;
        foreach (ref readonly var b in System.Runtime.InteropServices.CollectionsMarshal.AsSpan(_bodies))
            if (b.Sleeping && !b.Disabled) count++;
        return count;
    }

    private readonly record struct Softness(float BiasRate, float MassScale, float ImpulseScale)
    {
        public static Softness Make(float hertz, float zeta, float h)
        {
            if (hertz == 0) return new(0, 1, 0);
            float omega = 2 * MathF.PI * hertz;
            float a1 = 2 * zeta + h * omega;
            float a2 = h * omega * a1;
            float a3 = 1 / (1 + a2);
            return new(omega / a1, a2 * a3, a3);
        }
    }

    // Soft step (Catto, Solver2D): per sub-step integrate velocities, warm start, solve with
    // soft bias, integrate positions and relax without bias. Restitution follows the sub-steps.
    private void Solve(float seconds)
    {
        var bodies = System.Runtime.InteropServices.CollectionsMarshal.AsSpan(_bodies);
        float h = seconds / Substeps, inverseH = 1 / h;
        float hertz = MathF.Min(ContactHertz, .25f / h);
        var soft = Softness.Make(hertz, ContactDampingRatio, h);
        var hard = Softness.Make(2 * hertz, ContactDampingRatio, h);
        var firm = Softness.Make(MathF.Min(JointHertz, .25f / h), JointDampingRatio, h);
        var joints = System.Runtime.InteropServices.CollectionsMarshal.AsSpan(_joints);

        var solving = Scratch(ref _solving, bodies.Length);
        _solvingCount = 0;
        for (int i = 0; i < bodies.Length; i++)
        {
            ref var b = ref bodies[i];
            b.DeltaPosition = default;
            b.StartCenter = b.Center;
            b.StartRotation = b.Rotation;
            b.DeltaRotation = Quaternion.Identity;
            b.Rolling = b.Wheeled = false;
            b.WorldInverseInertia = b.Motion == RigidMotion.Dynamic && !b.Sleeping ? WorldInverseInertia(b) : Mat3.Zero;
            b.Solving = b.Motion == RigidMotion.Dynamic ? !b.Sleeping : Moving(b);
            if (b.Solving) solving[_solvingCount++] = i;
        }
        solving = solving[.._solvingCount];

        PrepareJoints(bodies);

        // Prepare: masses and approach speeds. Points between resting bodies are skipped.
        int active = 0;
        for (int i = 0; i < _manifoldCount; i++)
        {
            ref var m = ref _manifolds[i];
            ref readonly var a = ref bodies[m.A];
            ref readonly var b = ref bodies[m.B];
            m.Active = (a.Motion == RigidMotion.Dynamic && a.Solving) || (b.Motion == RigidMotion.Dynamic && b.Solving);
            if (!m.Active) continue;
            active++;
            m.Static = a.InverseMass == 0 || b.InverseMass == 0;
            m.RollingMass = InverseOf((a.WorldInverseInertia.Trace + b.WorldInverseInertia.Trace) / 3);
            m.RollingImpulse = default;
            m.Impulse = m.Speed = 0;
            m.Drag = default;
            for (int k = m.First; k < m.First + m.Count; k++)
            {
                ref var p = ref _points[k];
                p.NormalMass = InverseOf(EffectiveMass(a, b, p.AnchorA, p.AnchorB, m.Normal));
                p.TangentMass1 = InverseOf(EffectiveMass(a, b, p.AnchorA, p.AnchorB, m.Tangent1));
                p.TangentMass2 = InverseOf(EffectiveMass(a, b, p.AnchorA, p.AnchorB, m.Tangent2));
                p.AdjustedSeparation = p.Separation - Dot(p.AnchorB - p.AnchorA, m.Normal);
                p.RelativeVelocity = Dot(m.Normal, RelativeVelocity(a, b, p.AnchorA, p.AnchorB));
                p.MaxNormalImpulse = 0;
                m.Speed = MathF.Max(m.Speed, -p.RelativeVelocity);
            }
        }

        for (int step = 0; step < Substeps; step++)
        {
            foreach (int i in solving)
            {
                ref var b = ref bodies[i];
                if (b.Motion != RigidMotion.Dynamic) continue;
                if (b.Forced)
                {
                    b.Velocity += Scale(b.Force, h * b.InverseMass);
                    b.AngularVelocity += b.WorldInverseInertia.Transform(Scale(b.Torque, h));
                }
                b.Velocity = Scale(b.Velocity + Scale(Gravity, h), 1 / (1 + h * LinearDamping));
                b.AngularVelocity = Scale(b.AngularVelocity, 1 / (1 + h * AngularDamping));
            }
            // Joints go first, so contacts have the last word and nothing is pulled through a wall.
            foreach (ref var j in joints)
                if (j.Active) WarmStart(ref j, bodies);
            for (int i = 0; i < _manifoldCount; i++)
                if (_manifolds[i].Active) WarmStart(ref _manifolds[i], bodies);
            foreach (ref var j in joints)
                if (j.Active) SolveJoint(ref j, bodies, h, inverseH, true, firm);
            for (int i = 0; i < _manifoldCount; i++)
                if (_manifolds[i].Active) SolveContact(ref _manifolds[i], bodies, inverseH, true, soft, hard);
            foreach (int i in solving)
            {
                ref var b = ref bodies[i];
                // Bound rotation per sub-step so first-order quaternion integration stays accurate.
                float spin = Length(b.AngularVelocity) * h;
                if (spin > .25f * MathF.PI) b.AngularVelocity = Scale(b.AngularVelocity, .25f * MathF.PI / spin);
                var move = Scale(b.Velocity, h);
                b.Center += move;
                b.DeltaPosition += move;
                b.Rotation = Integrate(b.Rotation, b.AngularVelocity, h);
                if (!b.Rolling) b.DeltaRotation = Multiply(b.Rotation, Conjugate(b.StartRotation));
            }
            foreach (ref var j in joints)
                if (j.Active) SolveJoint(ref j, bodies, h, inverseH, false, firm);
            for (int i = 0; i < _manifoldCount; i++)
                if (_manifolds[i].Active) SolveContact(ref _manifolds[i], bodies, inverseH, false, soft, hard);
        }
        ClearForces(bodies);
        FinishJoints(seconds);

        for (int i = 0; i < _manifoldCount; i++)
        {
            ref var m = ref _manifolds[i];
            if (!m.Active || m.Restitution == 0) continue;
            ref var a = ref bodies[m.A];
            ref var b = ref bodies[m.B];
            for (int k = m.First; k < m.First + m.Count; k++)
            {
                ref var p = ref _points[k];
                if (p.RelativeVelocity > -RestitutionThreshold || p.MaxNormalImpulse == 0) continue;
                float vn = Dot(m.Normal, RelativeVelocity(a, b, p.AnchorA, p.AnchorB));
                float impulse = -p.NormalMass * (vn + m.Restitution * p.RelativeVelocity);
                float total = MathF.Max(p.NormalImpulse + impulse, 0);
                impulse = total - p.NormalImpulse;
                p.NormalImpulse = total;
                p.MaxNormalImpulse = MathF.Max(p.MaxNormalImpulse, impulse);
                m.Impulse += impulse;
                Apply(ref a, ref b, p.AnchorA, p.AnchorB, Scale(m.Normal, impulse));
            }
        }
    }

    private static float InverseOf(float k) => k > 0 ? 1 / k : 0;

    private static float EffectiveMass(in Body a, in Body b, Vector3 ra, Vector3 rb, Vector3 axis)
    {
        var ca = Cross(ra, axis);
        var cb = Cross(rb, axis);
        return a.InverseMass + b.InverseMass + Dot(ca, a.WorldInverseInertia.Transform(ca)) + Dot(cb, b.WorldInverseInertia.Transform(cb));
    }

    private static Vector3 RelativeVelocity(in Body a, in Body b, Vector3 ra, Vector3 rb) =>
        b.Velocity + Cross(b.AngularVelocity, rb) - a.Velocity - Cross(a.AngularVelocity, ra);

    private static void Apply(ref Body a, ref Body b, Vector3 ra, Vector3 rb, Vector3 impulse)
    {
        if (a.InverseMass > 0)
        {
            a.Velocity -= Scale(impulse, a.InverseMass);
            a.AngularVelocity -= a.WorldInverseInertia.Transform(Cross(ra, impulse));
        }
        if (b.InverseMass > 0)
        {
            b.Velocity += Scale(impulse, b.InverseMass);
            b.AngularVelocity += b.WorldInverseInertia.Transform(Cross(rb, impulse));
        }
    }

    private void WarmStart(ref Manifold m, Span<Body> bodies)
    {
        ref var a = ref bodies[m.A];
        ref var b = ref bodies[m.B];
        for (int k = m.First; k < m.First + m.Count; k++)
        {
            ref readonly var p = ref _points[k];
            var impulse = Scale(m.Normal, p.NormalImpulse) + Scale(m.Tangent1, p.TangentImpulse1) + Scale(m.Tangent2, p.TangentImpulse2);
            Apply(ref a, ref b, p.AnchorA, p.AnchorB, impulse);
        }
    }

    private void SolveContact(ref Manifold m, Span<Body> bodies, float inverseH, bool useBias, Softness soft, Softness hard)
    {
        ref var a = ref bodies[m.A];
        ref var b = ref bodies[m.B];
        var softness = m.Static ? hard : soft;
        float totalNormal = 0;
        for (int k = m.First; k < m.First + m.Count; k++)
        {
            ref var p = ref _points[k];
            // Current separation from the sub-step displacement of both anchors.
            var d = b.DeltaPosition - a.DeltaPosition + (Rotate(b.DeltaRotation, p.AnchorB) - Rotate(a.DeltaRotation, p.AnchorA));
            float s = Dot(d, m.Normal) + p.AdjustedSeparation;
            float bias = 0, massScale = 1, impulseScale = 0;
            if (s > 0) bias = s * inverseH;
            else if (useBias)
            {
                bias = MathF.Max(softness.BiasRate * s, -MaxPushVelocity);
                massScale = softness.MassScale;
                impulseScale = softness.ImpulseScale;
            }
            float vn = Dot(m.Normal, RelativeVelocity(a, b, p.AnchorA, p.AnchorB));
            float impulse = -p.NormalMass * massScale * (vn + bias) - impulseScale * p.NormalImpulse;
            float total = MathF.Max(p.NormalImpulse + impulse, 0);
            impulse = total - p.NormalImpulse;
            p.NormalImpulse = total;
            p.MaxNormalImpulse = MathF.Max(p.MaxNormalImpulse, impulse);
            totalNormal += total;
            Apply(ref a, ref b, p.AnchorA, p.AnchorB, Scale(m.Normal, impulse));
        }
        // The relaxed impulse is what this sub-step really applied.
        if (!useBias) m.Impulse += totalNormal;
        for (int k = m.First; k < m.First + m.Count; k++)
        {
            ref var p = ref _points[k];
            float limit = m.Friction * p.NormalImpulse;
            var dv = RelativeVelocity(a, b, p.AnchorA, p.AnchorB);
            float t1 = p.TangentImpulse1 - p.TangentMass1 * Dot(dv, m.Tangent1);
            float t2 = p.TangentImpulse2 - p.TangentMass2 * Dot(dv, m.Tangent2);
            float length = MathF.Sqrt(t1 * t1 + t2 * t2);
            if (length > limit)
            {
                float scale = length > 0 ? limit / length : 0;
                t1 *= scale;
                t2 *= scale;
            }
            var impulse = Scale(m.Tangent1, t1 - p.TangentImpulse1) + Scale(m.Tangent2, t2 - p.TangentImpulse2);
            p.TangentImpulse1 = t1;
            p.TangentImpulse2 = t2;
            Apply(ref a, ref b, p.AnchorA, p.AnchorB, impulse);
            if (!useBias) m.Drag += Scale(m.Tangent1, t1) + Scale(m.Tangent2, t2);
        }
        if (m.Rolling > 0)
        {
            var total = m.RollingImpulse - Scale(b.AngularVelocity - a.AngularVelocity, m.RollingMass);
            float limit = m.Rolling * totalNormal, length = Length(total);
            if (length > limit) total = Scale(total, length > 0 ? limit / length : 0);
            var delta = total - m.RollingImpulse;
            m.RollingImpulse = total;
            if (a.InverseMass > 0) a.AngularVelocity -= a.WorldInverseInertia.Transform(delta);
            if (b.InverseMass > 0) b.AngularVelocity += b.WorldInverseInertia.Transform(delta);
        }
    }

    // Continuous collision for bodies that moved farther than their speculative reach. Each one is
    // swept from its start pose to its end pose against every other body at its end pose, except
    // other fast bodies, and stopped at the first time of impact. It keeps its velocity, so the
    // next tick's contacts resolve the impact.
    private void Continuous()
    {
        var bodies = System.Runtime.InteropServices.CollectionsMarshal.AsSpan(_bodies);
        var fast = Scratch(ref _fast, bodies.Length);
        fast.Clear();
        int count = 0;
        var solving = _solving.AsSpan(0, _solvingCount);
        foreach (int i in solving)
        {
            ref readonly var b = ref bodies[i];
            PoseParts(i);
            if (b.Motion != RigidMotion.Dynamic) continue;
            float travel = Length(b.DeltaPosition) + TurnBound(b.DeltaRotation) * b.MaxExtent;
            if (travel > .5f * b.MinExtent) (fast[i], count) = (true, count + 1);
        }
        if (count == 0) return;
        var impact = Scratch(ref _impact, bodies.Length);
        impact.Fill(new(1, -1));
        FitTree();
        // Between a vehicle and a moving body the sweep covers their relative motion, so then every moving part counts as near.
        bool wheels = false;
        foreach (int i in solving) wheels |= bodies[i].Wheeled;
        foreach (int i in solving)
        {
            if (!fast[i]) continue;
            ref readonly var f = ref bodies[i];
            var end = f.Center;
            var reach = new Vector3(f.MaxExtent + LinearSlop);
            var first = new Impact(1, -1);
            var still = StartOf(f, -1, bodies);
            Vector3 low = Vector3.Min(still.Center, end) - reach, high = Vector3.Max(still.Center, end) + reach;
            foreach (int near in wheels ? AroundOrMoving(low, high) : Around(low, high))
            {
                var other = _parts[near];
                ref readonly var o = ref bodies[other.Body];
                bool moves = (f.Wheeled || o.Wheeled) && o.Solving && (o.DeltaPosition != Vector3.Zero || o.DeltaRotation != Quaternion.Identity);
                var (start, q0, q1) = still;
                var (min, max) = (low, high);
                if (moves)
                {
                    (start, q0, q1) = StartOf(f, other.Body, bodies);
                    (min, max) = (Vector3.Min(start, end) - reach, Vector3.Max(start, end) + reach);
                }
                if (other.Min.X > max.X || other.Max.X < min.X || other.Min.Y > max.Y || other.Max.Y < min.Y ||
                    other.Min.Z > max.Z || other.Max.Z < min.Z) continue;
                if (other.Body == i || o.Disabled || o.Trigger || fast[other.Body] && o.Motion == RigidMotion.Dynamic || Linked(i, other.Body)) continue;
                float travel = Travel(f, moves, start, q0);
                for (int k = f.FirstPart; k < f.FirstPart + f.PartCount; k++)
                {
                    float t = f.Rolling ? -1 : TimeOfImpact(_parts[k].Probe, other, -1, start, q0, end, q1, travel, first.Time, false);
                    // Already touching: contacts handle the surface, but the centroid must not cross it.
                    if (t < 0) t = TimeOfImpact(_parts[k].Core, other, -1, start, q0, end, q1, travel, first.Time, true);
                    if (t >= 0 && t < first.Time) first = new(t, moves ? other.Body : -1);
                }
            }
            for (int g = 0; g < _grounds.Count + _caves.Count; g++)
            {
                int ground = g < _grounds.Count ? _grounds[g] : _caves[g - _grounds.Count];
                if (GroundOf(ground) is null && CaveOf(ground) is null || Linked(ground, i)) continue;
                var (start, q0, q1) = still;
                float travel = Travel(f, false, start, q0);
                for (int k = f.FirstPart; k < f.FirstPart + f.PartCount; k++)
                {
                    float t = f.Rolling ? -1 : TimeOfImpact(_parts[k].Probe, null, ground, start, q0, end, q1, travel, first.Time, false);
                    if (t < 0) t = TimeOfImpact(_parts[k].Core, null, ground, start, q0, end, q1, travel, first.Time, true);
                    if (t >= 0 && t < first.Time) first = new(t, -1);
                }
            }
            impact[i] = first;
        }
        ShareImpacts(impact);
        foreach (int i in solving)
        {
            if (impact[i].Time >= 1) continue;
            ref var f = ref bodies[i];
            var (start, q0, q1) = StartOf(f, impact[i].Body, bodies);
            f.Center = start + Scale(f.Center - start, impact[i].Time);
            f.Rotation = Lerp(q0, q1, impact[i].Time);
            PoseParts(i);
        }
    }

    // When a body is stopped, and the moving body that stopped it, or -1 for scenery.
    private readonly record struct Impact(float Time, int Body);

    // Where a sweep starts. Between a vehicle and a moving body, the start moves along with that body, so the sweep covers
    // only their relative motion. Otherwise a crate on a fast truck would be hit by the truck that carries it.
    private static (Vector3 Center, Quaternion Rotation, Quaternion End) StartOf(in Body f, int carrier, Span<Body> bodies)
    {
        var center = f.Center - f.DeltaPosition;
        Quaternion from = f.StartRotation, to = f.Rotation;
        if (carrier >= 0)
        {
            ref readonly var o = ref bodies[carrier];
            center = o.Center + Rotate(o.DeltaRotation, center - (o.Center - o.DeltaPosition));
            from = RigidMath.Normalize(Multiply(o.DeltaRotation, from));
        }
        if (from.X * to.X + from.Y * to.Y + from.Z * to.Z + from.W * to.W < 0) to = new(-to.X, -to.Y, -to.Z, -to.W);
        return (center, from, to);
    }

    private static float Travel(in Body f, bool carried, Vector3 start, Quaternion from) => carried
        ? Length(f.Center - start) + (f.Rolling ? 0 : TurnBound(Multiply(f.Rotation, Conjugate(from))) * f.MaxExtent)
        : Length(f.DeltaPosition) + TurnBound(f.DeltaRotation) * f.MaxExtent;

    private static Quaternion Lerp(Quaternion a, Quaternion b, float t) => RigidMath.Normalize(new Quaternion(
        a.X + (b.X - a.X) * t, a.Y + (b.Y - a.Y) * t, a.Z + (b.Z - a.Z) * t, a.W + (b.W - a.W) * t));

    // Conservative advancement with a lower bound on the separation. Returns 1 when the sweep
    // misses before the limit, or -1 when the shapes already touch at the start. A core sweep
    // starts touching by design. It may sink one slop into a surface, and once inside no deeper.
    private float TimeOfImpact(RigidPart probe, RigidPart? other, int ground, Vector3 c0, Quaternion q0, Vector3 c1,
        Quaternion q1, float travel, float limit, bool core)
    {
        if (!(travel > 0)) return 1;
        float t = 0, stop = LinearSlop;
        for (int iteration = 0; iteration < 32; iteration++)
        {
            probe.Pose(c0 + Scale(c1 - c0, t), Lerp(q0, q1, t));
            // With this much room, the rest of the sweep is free.
            float enough = (limit - t) * travel + LinearSlop;
            float distance = other is not null ? RigidCollision.Separation(probe, other, enough)
                : GroundOf(ground) is { } terrain ? GroundSeparation(terrain, probe, travel) : CaveSeparation(ground, CaveOf(ground)!, probe, enough);
            if (iteration == 0 && core) stop = distance > 0 ? MathF.Min(distance, LinearSlop) - LinearSlop : distance;
            else if (distance <= stop) return iteration == 0 ? -1 : t;
            t += (distance - stop + .5f * LinearSlop) / travel;
            if (t >= limit) return 1;
        }
        return t;
    }

    private struct Body
    {
        public RigidMotion Motion;
        public Vector3 LocalCenter, Center, Velocity, AngularVelocity;
        public Quaternion Rotation;
        // Load is the mass of water inside a hull, on top of Mass.
        public float Mass, Load, InverseMass, Friction, Restitution, MinExtent, MaxExtent, SleepTime;
        // FreeInverseInertia applies when the body is dynamic, whatever it is now.
        public Mat3 InverseInertia, FreeInverseInertia, WorldInverseInertia;
        public bool Sleeping, Solving, Removed, Disabled, Forced;
        // A mounted round wheel this tick. Its spin leaves the shape where it is, so contacts do not turn with it. It
        // meets bumps in stride: only its center is swept, and contacts lift the rest out within a few ticks.
        public bool Rolling;
        // Part of a vehicle this tick: a chassis or a wheel.
        public bool Wheeled;
        // Constant over the next step, then zero.
        public Vector3 Force, Torque;
        public int FirstPart, PartCount;
        public Vector3 DeltaPosition, StartCenter;
        public Quaternion StartRotation, DeltaRotation;
        public int Layer;
        // Meshed bodies have at least one triangle mesh.
        public bool Trigger, Meshed;
        // Terrain is a body without parts. The hash tells a sleeping body when the ground under it changed.
        public Terrain? Terrain;
        // The width of a wheel's tread, or zero for a sphere.
        public float Tread;
        public SculptedGround? Sculpted;
        public ulong Ground;
        public readonly bool IsGround => Terrain is not null || Sculpted is not null;
    }

    private struct Manifold
    {
        public ulong Key;
        public int A, B, First, Count;
        public Vector3 Normal, Tangent1, Tangent2;
        public float Friction, Restitution, Rolling, RollingMass;
        public Vector3 RollingImpulse;
        // The momentum exchanged over the tick and the fastest approach before it.
        public float Impulse, Speed;
        // Friction on body B over the tick, as momentum.
        public Vector3 Drag;
        public bool Active, Static;
    }

    private struct Point
    {
        public Vector3 AnchorA, AnchorB;
        public float Separation, AdjustedSeparation, RelativeVelocity;
        public float NormalImpulse, TangentImpulse1, TangentImpulse2, MaxNormalImpulse;
        public float NormalMass, TangentMass1, TangentMass2;
        public uint Id;
    }
}
