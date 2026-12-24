using System.Numerics;
using System.Runtime.InteropServices;
using static Mantis.Core.RigidMath;

namespace Mantis.Core;

// What soft bodies need to know about the rigid ones around them.
public sealed partial class RigidWorld
{
    /// <summary>A body as a soft one meets it over a tick. The solver of the soft world moves this copy, never the body.</summary>
    internal struct SoftProxy
    {
        public int Id;
        public Vector3 Center, Velocity, Spin;
        public Quaternion Rotation;
        public float InverseMass;
        public Mat3 InverseInertia;
        // What gravity and the other bodies do to it, per second.
        public Vector3 Pull, Twist;
        // The turn that contacts add within a sub-step, and all that they gave the body so far.
        public Vector3 Turn, Impulse, Angular;
        // Asleep and left that way.
        public bool Still;
    }

    internal readonly record struct SoftMover(int Id, Vector3 Min, Vector3 Max, float Travel);

    internal ReadOnlySpan<int> PartsNear(Vector3 min, Vector3 max) => Near(min, max);

    internal RigidPart PartAt(int index) => _parts[index];

    internal (int First, int Count) PartsOf(int id) => (_bodies[id].FirstPart, _bodies[id].PartCount);

    /// <summary>Whether a body stops soft ones on a layer.</summary>
    internal bool Stops(int id, int layer)
    {
        ref readonly var b = ref CollectionsMarshal.AsSpan(_bodies)[id];
        return !b.Disabled && !b.Removed && !b.Trigger && (!_layered || LayersMeet(b.Layer, layer));
    }

    /// <summary>Bodies that move during the next tick, with a box around each one now and how far it can go.</summary>
    internal void Movers(List<SoftMover> movers, float seconds)
    {
        movers.Clear();
        var bodies = CollectionsMarshal.AsSpan(_bodies);
        for (int i = 0; i < bodies.Length; i++)
        {
            ref readonly var b = ref bodies[i];
            if (b.Removed || b.Trigger || b.PartCount == 0 || !Moving(b)) continue;
            Vector3 min = new(float.PositiveInfinity), max = new(float.NegativeInfinity);
            for (int p = b.FirstPart; p < b.FirstPart + b.PartCount; p++) (min, max) = (Vector3.Min(min, _parts[p].Min), Vector3.Max(max, _parts[p].Max));
            movers.Add(new(i, min, max, (Length(b.Velocity) + Length(b.AngularVelocity) * b.MaxExtent) * seconds));
        }
    }

    internal SoftProxy ProxyOf(int id)
    {
        ref readonly var b = ref CollectionsMarshal.AsSpan(_bodies)[id];
        bool free = b.Motion == RigidMotion.Dynamic;
        bool moves = Moving(b);
        return new()
        {
            Id = id, Center = b.Center, Rotation = b.Rotation, Velocity = moves ? b.Velocity : default, Spin = moves ? b.AngularVelocity : default,
            InverseMass = b.InverseMass, InverseInertia = free ? WorldInverseInertia(b) : Mat3.Zero,
            Pull = free ? Gravity + Scale(b.Force, b.InverseMass) : default, Twist = free ? WorldInverseInertia(b).Transform(b.Torque) : default
        };
    }

    internal (Vector3 Center, Quaternion Rotation, RigidMotion Motion, bool Sleeping, float Friction) SoftView(int id)
    {
        ref readonly var b = ref CollectionsMarshal.AsSpan(_bodies)[id];
        return (b.Center, b.Rotation, b.Motion, !Moving(b), b.Friction);
    }

    /// <summary>
    /// Add what the other rigid bodies did to each proxy in the latest tick, because they will do about the same in the next one. A crate
    /// with another one on top therefore presses with the weight of both. <paramref name="index"/> gives the proxy of a body or -1.
    /// </summary>
    internal void Lean(Span<SoftProxy> proxies, ReadOnlySpan<int> index, float seconds)
    {
        for (int i = 0; i < _manifoldCount; i++)
        {
            ref readonly var m = ref _manifolds[i];
            int a = index[m.A], b = index[m.B];
            // An impact is over once it happened.
            if (a < 0 && b < 0 || m.Impulse == 0 || m.Speed > .5f) continue;
            var push = Scale(Scale(m.Normal, m.Impulse) + m.Drag, 1 / seconds);
            Vector3 armA = default, armB = default;
            float sum = 0;
            for (int k = m.First; k < m.First + m.Count; k++)
            {
                float share = _points[k].NormalImpulse + 1e-9f;
                sum += share;
                armA += Scale(_points[k].AnchorA, share);
                armB += Scale(_points[k].AnchorB, share);
            }
            if (a >= 0) Lean(ref proxies[a], Scale(armA, 1 / sum), -push);
            if (b >= 0) Lean(ref proxies[b], Scale(armB, 1 / sum), push);
        }
    }

    private static void Lean(ref SoftProxy proxy, Vector3 arm, Vector3 push)
    {
        if (proxy.InverseMass == 0) return;
        proxy.Pull += Scale(push, proxy.InverseMass);
        proxy.Twist += proxy.InverseInertia.Transform(Cross(arm, push));
    }

    /// <summary>Hand a body what the soft ones gave it, spread over the next step.</summary>
    internal void PushSoftly(int id, Vector3 force, Vector3 torque) => AddForce(id, ref Get(id), force, torque);

    internal void Nudge(int id)
    {
        if (Contains(id) && _bodies[id].Motion == RigidMotion.Dynamic) Wake(ref Get(id));
    }

    internal bool HasGround => _grounds.Count + _caves.Count > 0;

    internal IReadOnlyList<int> Grounds => _grounds;

    internal IReadOnlyList<int> SculptedGrounds => _caves;

    /// <summary>Where a part that belongs to no body touches sculpted ground.</summary>
    internal void TouchCave(int cave, RigidPart part, float margin, GroundContacts touching)
    {
        if (CaveOf(cave) is { } ground) TouchCave(cave, ground, part, margin, 0, touching);
        else touching.Clear();
    }

    /// <summary>Whether sculpted ground may lie within a box.</summary>
    internal bool CaveNear(int cave, Vector3 min, Vector3 max) =>
        CaveOf(cave) is { } ground && (Caves(cave, ground, min, max).Count > 0 || Buried(cave, ground, Scale(min + max, .5f), out _, out _));

    internal Terrain? GroundAt(int id) => GroundOf(id);

    /// <summary>A hash of the ground under a box, or zero while it is clear of it.</summary>
    internal ulong GroundUnder(Vector3 min, Vector3 max, int layer)
    {
        bool touches = false;
        var hash = new Fnv();
        foreach (int ground in _grounds)
        {
            if (GroundOf(ground) is not { } terrain || !Stops(ground, layer) || !_patch.Read(terrain, min, max, SpeculativeDistance) || min.Y - SpeculativeDistance > _patch.Highest) continue;
            touches = true;
            for (int z = _patch.Z0; z <= _patch.Z1; z++)
                for (int x = _patch.X0; x <= _patch.X1; x++) hash.Add(_patch.Height(x, z));
        }
        foreach (int cave in _caves)
            if (CaveOf(cave) is { } sculpted && Stops(cave, layer)) touches |= CaveUnder(cave, sculpted, min, max, (ulong)cave, ref hash);
        return touches ? hash.Value : 0;
    }
}
