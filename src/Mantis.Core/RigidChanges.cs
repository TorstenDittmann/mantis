using System.Numerics;
using System.Runtime.InteropServices;

namespace Mantis.Core;

/// <summary>
/// Two bodies that touched in the latest tick. The normal points from A to B. Impulse is the momentum exchanged
/// along it over the tick, so a resting body reports its weight. Speed is how fast the surfaces approached
/// before the contact was solved. Use it to tell an impact from a rest.
/// </summary>
public readonly record struct RigidContact(int BodyA, int BodyB, Vector3 Point, Vector3 Normal, float Impulse, float Speed)
{
    /// <summary>The momentum that friction gave body B over the tick. Body A got the opposite.</summary>
    public Vector3 Friction { get; init; }
}

// Changes to the set of bodies while the world runs.
public sealed partial class RigidWorld
{
    private int _removedBodies;

    /// <summary>Whether an id belongs to a body that has not been removed.</summary>
    public bool Contains(int id) => (uint)id < (uint)_bodies.Count && !_bodies[id].Removed;

    /// <summary>One more than the highest id so far.</summary>
    internal int BodySlots => _bodies.Count;

    /// <summary>Whether a dynamic body lies still.</summary>
    internal bool Rests(int id) => _bodies[id] is { Removed: false, Disabled: false, Sleeping: true, Motion: RigidMotion.Dynamic };

    /// <summary>Upright boxes that enclose a body. See <see cref="Fracture.Cover"/>.</summary>
    internal PhysicsBox[] Cover(int id, float strip)
    {
        var b = _bodies[id];
        var boxes = new List<PhysicsBox>();
        for (int i = b.FirstPart; i < b.FirstPart + b.PartCount; i++)
        {
            var part = _parts[i];
            if (part.Shape.Hull is { } hull)
                boxes.AddRange(Fracture.Cover(hull, b.Center + RigidMath.Rotate(b.Rotation, part.LocalPosition),
                    RigidMath.Normalize(b.Rotation * part.LocalRotation), strip));
            else boxes.Add(PhysicsBox.FromBounds(part.Min, part.Max));
        }
        return [.. boxes];
    }

    /// <summary>
    /// Turn a body into another motion type where it stands, such as a wall that comes loose. It keeps its pose and
    /// id. Anything that rests on it wakes.
    /// </summary>
    public void SetMotion(int id, RigidMotion motion)
    {
        ref var b = ref Get(id);
        if (!Enum.IsDefined(motion)) throw new ArgumentOutOfRangeException(nameof(motion));
        if (b.Motion == motion) return;
        if (b.Terrain is not null) throw new InvalidOperationException("Terrain cannot move.");
        if (b.Meshed) throw new InvalidOperationException("A triangle mesh stays static.");
        if (b.Trigger && motion == RigidMotion.Dynamic) throw new InvalidOperationException("A trigger cannot be dynamic.");
        if ((b.Motion == RigidMotion.Static) != (motion == RigidMotion.Static)) _treeBuilt = false;
        SetMass(ref b, motion);
        if (motion == RigidMotion.Static) b.Velocity = b.AngularVelocity = Vector3.Zero;
        Wake(ref b);
        WakeTouching(id);
        WakeJoined(id);
    }

    /// <summary>
    /// Remove a body and its joints. Anything that rested on it wakes. The id is invalid from then on, until
    /// <see cref="Add"/> gives it to a new body with the same number of shapes.
    /// </summary>
    public void Remove(int id)
    {
        ref var b = ref Get(id);
        WakeTouching(id);
        for (int i = 0; i < _joints.Count; i++)
            if (!_joints[i].Removed && (_joints[i].A == id || _joints[i].B == id)) RemoveJoint(i);
        // A new body in this slot must not inherit the ignored pairs and the contact impulses.
        if (_ignored.RemoveAll(pair => (int)(pair >> 32) == id || (int)(uint)pair == id) > 0) Relink();
        int kept = 0;
        for (int i = 0; i < _manifoldCount; i++)
            if (_manifolds[i].A != id && _manifolds[i].B != id) _manifolds[kept++] = _manifolds[i];
        _manifoldCount = kept;
        SetMass(ref b, RigidMotion.Static);
        b.Velocity = b.AngularVelocity = Vector3.Zero;
        b.Sleeping = false;
        b.Disabled = false;
        b.Removed = true;
        // The slot may get a new body before the next step.
        if (_forced.Remove(id)) (b.Forced, b.Force, b.Torque) = (false, Vector3.Zero, Vector3.Zero);
        if (b.Terrain is not null) _groundSeen = -1;
        LeaveTriggers(id);
        _treeBuilt = false;
        _removedBodies++;
        int first = b.FirstPart, end = first + b.PartCount;
        _order.RemoveAll(part => part >= first && part < end);
        HideParts(id);
    }

    /// <summary>Put a dynamic body to sleep where it is, such as debris that comes back from a save.</summary>
    public void Sleep(int id)
    {
        ref var b = ref Get(id);
        if (b.Motion != RigidMotion.Dynamic) return;
        b.Velocity = b.AngularVelocity = Vector3.Zero;
        b.SleepTime = SleepSeconds;
        b.Sleeping = true;
        b.Ground = GroundUnder(id);
    }

    // Restore a pose bit for bit. SetPose normalizes and adds the offset of the center, which rounds.
    internal void SetCenter(int id, Vector3 center, Quaternion rotation)
    {
        ref var b = ref Get(id);
        b.Center = center;
        b.Rotation = rotation;
        PoseParts(id);
    }

    /// <summary>Pairs of shapes that touched or were about to touch in the latest tick.</summary>
    public int ContactCount => _manifoldCount;

    /// <summary>One contact of the latest tick, in a fixed order. Compound bodies report one for each pair of shapes, and terrain one for each direction it pushes in.</summary>
    public RigidContact Contact(int index)
    {
        if ((uint)index >= (uint)_manifoldCount) throw new ArgumentOutOfRangeException(nameof(index));
        ref readonly var m = ref _manifolds[index];
        Vector3 anchor = default;
        for (int k = m.First; k < m.First + m.Count; k++) anchor += _points[k].AnchorA;
        return new(m.A, m.B, _bodies[m.A].Center + RigidMath.Scale(anchor, 1f / m.Count), m.Normal, m.Impulse, m.Speed) { Friction = m.Drag };
    }

    private static void SetMass(ref Body b, RigidMotion motion)
    {
        b.Motion = motion;
        b.Load = 0;
        b.InverseMass = motion == RigidMotion.Dynamic ? 1 / b.Mass : 0;
        b.InverseInertia = motion == RigidMotion.Dynamic ? b.FreeInverseInertia : Mat3.Zero;
    }

    private void WakeTouching(int id)
    {
        for (int i = 0; i < _manifoldCount; i++)
        {
            if (_manifolds[i].A == id) Wake(ref Get(_manifolds[i].B));
            else if (_manifolds[i].B == id) Wake(ref Get(_manifolds[i].A));
        }
    }

    private int FreeBody(int parts) => _removedBodies == 0 ? -1 : _bodies.FindIndex(b => b.Removed && b.PartCount == parts);

    // An empty box, so no sweep finds the parts.
    private void HideParts(int id)
    {
        var b = _bodies[id];
        Unfit(b);
        for (int i = b.FirstPart; i < b.FirstPart + b.PartCount; i++)
        {
            _parts[i].Min = new(float.PositiveInfinity);
            _parts[i].Max = new(float.NegativeInfinity);
        }
    }

    // After a restore: pose the bodies that exist and list their parts. The next tick sorts the list.
    private void ListParts()
    {
        _order.Clear();
        _treeBuilt = false;
        _removedBodies = _removedJoints = 0;
        for (int i = 0; i < _bodies.Count; i++)
        {
            var b = _bodies[i];
            if (b.Removed)
            {
                _removedBodies++;
                HideParts(i);
                continue;
            }
            PoseParts(i);
            for (int part = b.FirstPart; part < b.FirstPart + b.PartCount; part++) _order.Add(part);
        }
        foreach (ref readonly var j in CollectionsMarshal.AsSpan(_joints))
            if (j.Removed) _removedJoints++;
    }
}
