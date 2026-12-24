using System.Numerics;
using System.Runtime.InteropServices;
using System.Runtime.Intrinsics;
using static Mantis.Core.RigidMath;

namespace Mantis.Core;

/// <summary>What a soft body is made of. It can change at any time, for example when jelly melts.</summary>
public sealed record SoftMaterial
{
    public static SoftMaterial Default { get; } = new();

    /// <summary>Mass per cubic world unit, as for rigid shapes.</summary>
    public float Density { get; init; } = 1;

    /// <summary>
    /// How well it keeps its shape. A block one unit tall sinks by about 1 / (2 · Firmness) of its height under its own weight on Earth.
    /// Slime has about 1, jelly 5, a water balloon 10 and a rubber ball 100. The mass makes no difference.
    /// </summary>
    public float Firmness { get; init; } = 10;

    /// <summary>How fast it stops wobbling, in shares per second. It never slows a fall or a roll.</summary>
    public float Damping { get; init; } = 3;

    /// <summary>Grip. With a rigid body or another soft one, the root of both values counts.</summary>
    public float Friction { get; init; } = .6f;

    internal void Validate()
    {
        foreach (var (value, low, high, name) in new[] { (Density, 1e-4f, 1e6f, nameof(Density)), (Firmness, 0, 1e5f, nameof(Firmness)), (Damping, 0, 1000, nameof(Damping)), (Friction, 0, 100, nameof(Friction)) })
            if (!(value >= low && value <= high)) throw new ArgumentOutOfRangeException(name, $"Expected a value from {low} to {high}.");
    }
}

/// <summary>A read-only view of one soft body. Volume is what it has now, and its box holds the skin.</summary>
public readonly record struct SoftBodyState(Vector3 Center, Vector3 Velocity, Vector3 Spin, float Mass, float Volume, Vector3 Min, Vector3 Max, bool Sleeping)
{
    /// <summary>False while <see cref="SoftWorld.SetEnabled"/> keeps the body out of the world.</summary>
    public bool Enabled { get; init; } = true;

    /// <summary>The collision layer, shared with the rigid bodies.</summary>
    public int Layer { get; init; }
}

/// <summary>
/// What a soft body touched in the latest tick. <paramref name="Other"/> is a rigid body, or a soft one when
/// <paramref name="Soft"/> is true. The normal points toward <paramref name="Body"/>. Impulse is the momentum that it got along the
/// normal over the tick, and Speed how fast the two met before that.
/// </summary>
public readonly record struct SoftContact(int Body, int Other, bool Soft, Vector3 Point, Vector3 Normal, float Impulse, float Speed);

/// <summary>Where a ray meets a soft body. Nearest is the closest point of its surface, for <see cref="SoftWorld.Attach(int, int, Vector3)"/>.</summary>
public readonly record struct SoftRayHit(int Body, float Fraction, Vector3 Point, Vector3 Normal, int Nearest);

/// <summary>Work and quality of the latest tick.</summary>
public readonly record struct SoftStepStats(int Awake, int Sleeping, int Contacts, float MaxPenetration);

/// <summary>
/// Solid bodies that bend, squash and spring back, next to the bodies of a <see cref="RigidWorld"/>. They keep their volume, push rigid
/// bodies and are pushed by them, lie on terrain and collide with each other. Call <see cref="Step"/> once per tick, right before
/// <see cref="RigidWorld.Step"/>. It runs in a fixed order with portable arithmetic, so the same inputs give bit-identical results on
/// every runtime. See docs/soft-bodies.md.
/// </summary>
/// <remarks>
/// The solver is extended position-based dynamics with small steps (Macklin, Storey, Lu, Terdiman, Chentanez, Jeschke and Müller, 2019)
/// for a Neo-Hookean material (Macklin and Müller, 2021).
/// </remarks>
public sealed partial class SoftWorld
{
    private readonly RigidWorld _world;
    private readonly List<Body> _bodies = [];
    private readonly List<Hold> _holds = [];
    private readonly List<SoftContact> _contacts = [];

    public SoftWorld(RigidWorld world)
    {
        ArgumentNullException.ThrowIfNull(world);
        _world = world;
    }

    /// <summary>The rigid bodies that the soft ones meet.</summary>
    public RigidWorld World => _world;

    /// <summary>Solver steps per tick, 1 to 64. More keep firm bodies firm and heavy loads up, and cost more.</summary>
    public int Substeps { get; init => field = value is >= 1 and <= 64 ? value : throw new ArgumentOutOfRangeException(nameof(value)); } = 8;

    /// <summary>The fastest that overlapping bodies push each other apart, in world units per second.</summary>
    public float MaxPushVelocity { get; init => field = value > 0 && float.IsFinite(value) ? value : throw new ArgumentOutOfRangeException(nameof(value)); } = 2;

    /// <summary>Body slots in use, including removed ones. Ids run from zero and are not those of the rigid world.</summary>
    public int Count => _bodies.Count;

    public long Tick { get; private set; }

    public SoftStepStats Stats { get; private set; }

    /// <summary>Everything that soft bodies touched in the latest tick, one entry for each pair, in a fixed order.</summary>
    public ReadOnlySpan<SoftContact> Contacts => CollectionsMarshal.AsSpan(_contacts);

    /// <summary>Add a body at rest.</summary>
    public int Add(SoftDesign design, Vector3 position, Quaternion? orientation = null, SoftMaterial? material = null, int layer = 0)
    {
        ArgumentNullException.ThrowIfNull(design);
        material ??= SoftMaterial.Default;
        material.Validate();
        if ((uint)layer >= RigidWorld.LayerCount) throw new ArgumentOutOfRangeException(nameof(layer));
        var body = new Body(design) { Layer = layer };
        body.Make(material);
        body.Place(position, Turn(orientation));
        int id = _bodies.FindIndex(b => b.Removed);
        if (id < 0)
        {
            id = _bodies.Count;
            _bodies.Add(body);
        }
        else _bodies[id] = body;
        return id;
    }

    /// <summary>Whether an id belongs to a body that has not been removed.</summary>
    public bool Contains(int id) => (uint)id < (uint)_bodies.Count && !_bodies[id].Removed;

    public SoftBodyState this[int id]
    {
        get
        {
            var b = Get(id);
            var (center, velocity, spin) = b.Motion();
            b.Bound();
            return new(center, velocity, spin, b.TotalMass, b.Size(), b.Min, b.Max, b.Sleeping && !b.Disabled) { Enabled = !b.Disabled, Layer = b.Layer };
        }
    }

    public SoftDesign Design(int id) => Get(id).Design;

    public SoftMaterial Material(int id) => Get(id).Material;

    /// <summary>Change what a body is made of. A new density changes its mass and keeps its velocity.</summary>
    public void SetMaterial(int id, SoftMaterial material)
    {
        ArgumentNullException.ThrowIfNull(material);
        material.Validate();
        var b = Get(id);
        if (b.Material == material) return;
        b.Make(material);
        Wake(b);
    }

    /// <summary>Where a point of the design is between the previous tick (blend 0) and the current one (1).</summary>
    public Vector3 Point(int id, int point, float blend = 1)
    {
        var b = Get(id);
        if ((uint)point >= (uint)b.Count) throw new ArgumentOutOfRangeException(nameof(point));
        var now = b.X[point].AsVector3();
        return blend >= 1 ? now : b.Before[point] + Scale(now - b.Before[point], blend);
    }

    /// <summary>All points of a body, as <see cref="Point"/> gives them.</summary>
    public void Points(int id, Span<Vector3> points, float blend = 1)
    {
        var b = Get(id);
        if (points.Length != b.Count) throw new ArgumentException("Expected room for each point.", nameof(points));
        for (int i = 0; i < points.Length; i++)
        {
            var now = b.X[i].AsVector3();
            points[i] = blend >= 1 ? now : b.Before[i] + Scale(now - b.Before[i], blend);
        }
    }

    /// <summary>Move a body to another place, at rest and in its own shape.</summary>
    public void SetPose(int id, Vector3 position, Quaternion orientation)
    {
        var b = Get(id);
        Wake(b);
        b.Place(position, Turn(orientation));
    }

    /// <summary>Move a body as it is to another place, such as through a portal. Its shape and its motion come along.</summary>
    public void Carry(int id, Vector3 by)
    {
        if (!Physics3D.Finite(by)) throw new ArgumentException("Expected a finite distance.", nameof(by));
        var b = Get(id);
        Wake(b);
        for (int i = 0; i < b.Count; i++)
        {
            b.X[i] += new Vector4(by, 0).AsVector128();
            b.Before[i] += by;
        }
        b.Fits = false;
    }

    /// <summary>Give every point of a body the same velocity.</summary>
    public void SetVelocity(int id, Vector3 velocity)
    {
        if (!Physics3D.Finite(velocity)) throw new ArgumentException("Expected a finite velocity.", nameof(velocity));
        var b = Get(id);
        b.V.AsSpan(0, b.Count).Fill(new Vector4(velocity, 0).AsVector128());
        Wake(b);
    }

    /// <summary>
    /// Push a body with an impulse. With a point, the push lands within <paramref name="radius"/> of it and leaves a dent. Without one, the
    /// whole body gets it evenly.
    /// </summary>
    public void ApplyImpulse(int id, Vector3 impulse, Vector3? point = null, float radius = 0)
    {
        var b = Get(id);
        if (!Physics3D.Finite(impulse) || point is { } p && !Physics3D.Finite(p) || !(radius >= 0)) throw new ArgumentException("Expected a finite impulse.");
        Wake(b);
        if (point is not { } at)
        {
            var push = new Vector4(Scale(impulse, 1 / b.TotalMass), 0).AsVector128();
            for (int i = 0; i < b.Count; i++) b.V[i] += push;
            return;
        }
        // At least the nearest layer of points takes part, or one of them alone would fly off.
        radius = MathF.Max(radius, 1.5f * b.Design.Spacing);
        float nearest = float.PositiveInfinity, sum = 0;
        for (int i = 0; i < b.Count; i++) nearest = MathF.Min(nearest, Length(b.X[i].AsVector3() - at));
        float Share(int i) => MathF.Max(0, 1 - (Length(b.X[i].AsVector3() - at) - nearest) / radius) * b.Mass[i];
        for (int i = 0; i < b.Count; i++) sum += Share(i);
        for (int i = 0; i < b.Count; i++) b.V[i] += new Vector4(Scale(impulse, Share(i) / (sum * b.Mass[i])), 0).AsVector128();
    }

    /// <summary>
    /// Speed up all of a body alike during the next <see cref="Step"/>, on top of gravity, such as a creature that wants to go somewhere.
    /// Calls add up and end with the step.
    /// </summary>
    public void Accelerate(int id, Vector3 acceleration)
    {
        if (!Physics3D.Finite(acceleration)) throw new ArgumentException("Expected a finite acceleration.", nameof(acceleration));
        if (acceleration == Vector3.Zero) return;
        var b = Get(id);
        b.Pull += acceleration;
        if (b.Sleeping) Wake(b);
    }

    /// <summary>Remove a body and what holds it. Its id is invalid until a new body gets it.</summary>
    public void Remove(int id)
    {
        var b = Get(id);
        Leave(b);
        b.Removed = true;
        for (int i = 0; i < _holds.Count; i++)
            if (_holds[i].Body == id) _holds[i] = _holds[i] with { Removed = true };
    }

    /// <summary>Take a body out of the world or put it back where it was. What rested on it wakes.</summary>
    public void SetEnabled(int id, bool enabled)
    {
        var b = Get(id);
        if (b.Disabled != enabled) return;
        if (enabled)
        {
            b.Disabled = false;
            Wake(b);
        }
        else
        {
            Leave(b);
            b.Disabled = true;
        }
    }

    /// <summary>
    /// Hold a point of a body at a place in the world. Move it with <see cref="MoveHold"/>. Returns an id for the hold.
    /// </summary>
    public int Attach(int id, int point, Vector3 place) => Add(id, point, -1, place);

    /// <summary>
    /// Hold a point of a body to a rigid one where both are now, such as a tire on its rim. The two no longer collide with each other while a hold
    /// connects them.
    /// </summary>
    public int Attach(int id, int point, int rigid)
    {
        var (center, rotation, _, _, _) = _world.Contains(rigid) ? _world.SoftView(rigid) : throw new ArgumentOutOfRangeException(nameof(rigid));
        return Add(id, point, rigid, Rotate(Conjugate(rotation), Point(id, point) - center));
    }

    /// <summary>Move a hold in the world. The point gets there over the next tick.</summary>
    public void MoveHold(int hold, Vector3 place)
    {
        ref var h = ref HoldOf(hold);
        if (!Physics3D.Finite(place)) throw new ArgumentException("Expected a finite place.", nameof(place));
        if (h.Rigid >= 0) throw new InvalidOperationException("This hold belongs to a rigid body.");
        if (h.Next == place) return;
        h.Next = place;
        Wake(_bodies[h.Body]);
    }

    /// <summary>Let go.</summary>
    public void Detach(int hold)
    {
        ref var h = ref HoldOf(hold);
        h.Removed = true;
        Wake(_bodies[h.Body]);
        if (h.Rigid >= 0) _world.Nudge(h.Rigid);
    }

    /// <summary>
    /// Find the first soft body between two points. One that contains the start is hit where the ray enters it again, if it does.
    /// </summary>
    public bool CastRay(Vector3 from, Vector3 to, out SoftRayHit hit, int except = -1)
    {
        if (!Physics3D.Finite(from) || !Physics3D.Finite(to)) throw new ArgumentException("Expected finite points.");
        hit = new(-1, 1, to, default, -1);
        var d = to - from;
        for (int id = 0; id < _bodies.Count; id++)
        {
            var b = _bodies[id];
            if (b.Out || id == except) continue;
            b.Fit();
            var triangles = b.Design.Triangles;
            foreach (int t in b.Tree.FindAlong(from, d, ref _near))
            {
                Vector3 p = b.X[triangles[3 * t]].AsVector3(), u = b.X[triangles[3 * t + 1]].AsVector3() - p, v = b.X[triangles[3 * t + 2]].AsVector3() - p, n = Cross(u, v);
                float into = -Dot(n, d);
                if (!(into > 0)) continue;
                var off = from - p;
                float along = Dot(n, off) / into;
                if (!(along >= 0 && along < hit.Fraction)) continue;
                var turn = Cross(off, d);
                float wu = Dot(v, turn) / into, wv = -Dot(u, turn) / into;
                if (!(wu >= 0 && wv >= 0 && wu + wv <= 1)) continue;
                int nearest = 1 - wu - wv >= MathF.Max(wu, wv) ? 0 : wu >= wv ? 1 : 2;
                hit = new(id, along, from + Scale(d, along), RigidMath.Normalize(n), triangles[3 * t + nearest]);
            }
        }
        return hit.Body >= 0;
    }

    /// <summary>FNV-1a over the bit patterns of every point's place and velocity and whether each body sleeps.</summary>
    public ulong Digest()
    {
        ulong hash = 14695981039346656037;
        void Mix(float value)
        {
            uint bits = BitConverter.SingleToUInt32Bits(value);
            for (int i = 0; i < 4; i++) hash = (hash ^ (bits >> (8 * i) & 0xFF)) * 1099511628211;
        }
        foreach (var b in _bodies)
        {
            hash = (hash ^ (b.Removed ? 3u : b.Disabled ? 2u : b.Sleeping ? 1u : 0u)) * 1099511628211;
            if (b.Removed) continue;
            for (int i = 0; i < b.Count; i++)
            {
                Vector3 x = b.X[i].AsVector3(), v = b.V[i].AsVector3();
                Mix(x.X); Mix(x.Y); Mix(x.Z);
                Mix(v.X); Mix(v.Y); Mix(v.Z);
            }
        }
        return hash;
    }

    private static Quaternion Turn(Quaternion? orientation)
    {
        var turn = orientation ?? Quaternion.Identity;
        if (!RigidMath.Finite(turn) || !(turn.LengthSquared() > 0)) throw new ArgumentOutOfRangeException(nameof(orientation));
        return RigidMath.Normalize(turn);
    }

    private Body Get(int id) => Contains(id) ? _bodies[id] : throw new ArgumentOutOfRangeException(nameof(id));

    private ref Hold HoldOf(int hold)
    {
        var holds = CollectionsMarshal.AsSpan(_holds);
        if ((uint)hold >= (uint)holds.Length || holds[hold].Removed) throw new ArgumentOutOfRangeException(nameof(hold));
        return ref holds[hold];
    }

    private int Add(int id, int point, int rigid, Vector3 place)
    {
        var b = Get(id);
        if ((uint)point >= (uint)b.Count) throw new ArgumentOutOfRangeException(nameof(point));
        if (!Physics3D.Finite(place)) throw new ArgumentException("Expected a finite place.", nameof(place));
        // A new hold in the world starts from where the point is.
        var hold = new Hold { Body = id, Point = point, Rigid = rigid, Anchor = rigid < 0 ? b.X[point].AsVector3() : place, Next = place };
        Wake(b);
        int free = _holds.FindIndex(h => h.Removed);
        if (free >= 0) _holds[free] = hold;
        else _holds.Add(hold);
        return free >= 0 ? free : _holds.Count - 1;
    }

    // Everything that a sleeping body carries has to notice when it moves.
    private void Wake(Body b)
    {
        b.Rested = 0;
        if (!b.Sleeping) return;
        b.Sleeping = false;
        foreach (var (id, _, _) in b.Touching) _world.Nudge(id);
        b.Touching.Clear();
    }

    private void Leave(Body b)
    {
        Wake(b);
        // Those that touched it in the latest tick, soft and rigid.
        int id = _bodies.IndexOf(b);
        foreach (var c in _contacts)
        {
            if (c.Body != id && !(c.Soft && c.Other == id)) continue;
            if (!c.Soft) _world.Nudge(c.Other);
            else if ((c.Body == id ? c.Other : c.Body) is var other && Contains(other)) Wake(_bodies[other]);
        }
    }

    private struct Hold
    {
        public int Body, Point, Rigid;
        // In the frame of a rigid body, or where a hold in the world is and where it goes in the next tick.
        public Vector3 Anchor, Next;
        public bool Removed;
    }

    private sealed class Body
    {
        public readonly SoftDesign Design;
        public readonly int Count;
        // Four spare points at the end fill the last groups of tetrahedra. The fourth part of X is one over the mass.
        public readonly Vector128<float>[] X, V, Start;
        public readonly Vector3[] Before;
        public readonly float[] Mass;
        public SoftMaterial Material = SoftMaterial.Default;
        public int Layer;
        public float TotalMass, Rested;
        public bool Removed, Disabled, Sleeping;
        public Vector3 Pull;
        // What pressed on it in this sub-step, as momentum, and its angular momentum when Motion was last asked.
        public float Pressed;
        public Vector3 Momentum;
        // The rigid bodies under and on a sleeping body, and the ground, as they were when it fell asleep.
        public readonly List<(int Id, Vector3 Center, Quaternion Rotation)> Touching = [];
        public ulong Ground;

        public readonly BoxTree Tree = new();
        private readonly Vector3[] _low, _high;
        private bool _built;
        public bool Fits;
        public Vector3 Min, Max;

        public bool Out => Removed || Disabled;

        public Body(SoftDesign design)
        {
            Design = design;
            Count = design.Points.Length;
            (X, V, Start) = (new Vector128<float>[Count + 4], new Vector128<float>[Count + 4], new Vector128<float>[Count + 4]);
            X[Count + 1] = Vector128.Create(1f, 0, 0, 0);
            X[Count + 2] = Vector128.Create(0f, 1, 0, 0);
            X[Count + 3] = Vector128.Create(0f, 0, 1, 0);
            Before = new Vector3[Count];
            Mass = new float[Count];
            int triangles = design.Triangles.Length / 3;
            (_low, _high) = (new Vector3[triangles], new Vector3[triangles]);
        }

        public void Make(SoftMaterial material)
        {
            Material = material;
            TotalMass = material.Density * Design.Volume;
            for (int i = 0; i < Count; i++)
            {
                Mass[i] = TotalMass * Design.Share[i];
                X[i] = X[i].WithElement(3, 1 / Mass[i]);
            }
        }

        public void Place(Vector3 position, Quaternion turn)
        {
            if (!Physics3D.Finite(position)) throw new ArgumentOutOfRangeException(nameof(position));
            var points = Design.Points;
            for (int i = 0; i < Count; i++)
            {
                Before[i] = position + Rotate(turn, points[i]);
                X[i] = new Vector4(Before[i], X[i].GetElement(3)).AsVector128();
                V[i] = default;
            }
            Fits = false;
        }

        // The boxes of the surface triangles, for searches.
        public void Fit()
        {
            if (Fits && _built) return;
            var triangles = Design.Triangles;
            for (int t = 0; t < _low.Length; t++)
            {
                Vector3 a = X[triangles[3 * t]].AsVector3(), b = X[triangles[3 * t + 1]].AsVector3(), c = X[triangles[3 * t + 2]].AsVector3();
                (_low[t], _high[t]) = (Vector3.Min(a, Vector3.Min(b, c)), Vector3.Max(a, Vector3.Max(b, c)));
            }
            if (_built) Tree.Refit(_low, _high);
            else
            {
                // Triangles stay neighbors, so the first tree fits for good.
                Tree.Build([.. Enumerable.Range(0, _low.Length)], _low, _high);
                _built = true;
            }
            Fits = true;
        }

        public void Bound()
        {
            Vector3 min = new(float.PositiveInfinity), max = new(float.NegativeInfinity);
            foreach (int i in Design.Surface) (min, max) = (Vector3.Min(min, X[i].AsVector3()), Vector3.Max(max, X[i].AsVector3()));
            (Min, Max) = (min - new Vector3(Design.Skin), max + new Vector3(Design.Skin));
        }

        // The volume inside the surface, with the share of the skin.
        public float Size()
        {
            var triangles = Design.Triangles;
            var middle = X[0].AsVector3();
            float size = 0;
            for (int t = 0; t < triangles.Length; t += 3)
                size += Dot(X[triangles[t]].AsVector3() - middle, Cross(X[triangles[t + 1]].AsVector3() - middle, X[triangles[t + 2]].AsVector3() - middle));
            return size / 6 / Design.Core * Design.Volume;
        }

        // The motion of the body as a whole.
        public (Vector3 Center, Vector3 Velocity, Vector3 Spin) Motion()
        {
            Vector3 center = default, velocity = default;
            for (int i = 0; i < Count; i++)
            {
                center += Scale(X[i].AsVector3(), Mass[i]);
                velocity += Scale(V[i].AsVector3(), Mass[i]);
            }
            (center, velocity) = (Scale(center, 1 / TotalMass), Scale(velocity, 1 / TotalMass));
            Vector3 momentum = default;
            float xx = 0, yy = 0, zz = 0, xy = 0, xz = 0, yz = 0;
            for (int i = 0; i < Count; i++)
            {
                Vector3 r = X[i].AsVector3() - center, m = Scale(r, Mass[i]);
                momentum += Cross(m, V[i].AsVector3());
                xx += r.X * m.X;
                yy += r.Y * m.Y;
                zz += r.Z * m.Z;
                xy += r.X * m.Y;
                xz += r.X * m.Z;
                yz += r.Y * m.Z;
            }
            var spin = new Mat3(yy + zz, -xy, -xz, -xy, xx + zz, -yz, -xz, -yz, xx + yy).Inverse().Transform(momentum);
            Momentum = momentum;
            return (center, velocity, Physics3D.Finite(spin) ? spin : default);
        }
    }
}
