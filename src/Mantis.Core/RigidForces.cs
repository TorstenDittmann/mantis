using System.Numerics;
using static Mantis.Core.RigidMath;

namespace Mantis.Core;

// Forces that act over a whole tick, next to gravity.
public sealed partial class RigidWorld
{
    private readonly List<int> _forced = [];

    /// <summary>
    /// Push a body with a constant world-space force during the next <see cref="Step"/>, at a world point or at the
    /// center of mass. The sub-steps integrate it together with gravity, so a force that holds a body up leaves it
    /// at rest, which one impulse per tick does not. Forces add up and end with the step. Call this every tick for
    /// an engine, a wind or a thruster. A save does not contain forces that no step has used yet.
    /// </summary>
    public void ApplyForce(int id, Vector3 force, Vector3? point = null)
    {
        ref var b = ref Get(id);
        if (!Physics3D.Finite(force) || point is { } p && !Physics3D.Finite(p)) throw new ArgumentException("Expected a finite force.");
        AddForce(id, ref b, force, point is { } at ? Cross(at - b.Center, force) : Vector3.Zero);
    }

    /// <summary>Turn a body with a constant world-space torque during the next <see cref="Step"/>.</summary>
    public void ApplyTorque(int id, Vector3 torque)
    {
        ref var b = ref Get(id);
        if (!Physics3D.Finite(torque)) throw new ArgumentException("Expected a finite torque.");
        AddForce(id, ref b, Vector3.Zero, torque);
    }

    private void AddForce(int id, ref Body b, Vector3 force, Vector3 torque)
    {
        if (b.Motion != RigidMotion.Dynamic || b.Disabled || force == Vector3.Zero && torque == Vector3.Zero) return;
        // An awake body keeps its sleep timer, so it can come to rest under balanced forces.
        if (b.Sleeping) Wake(ref b);
        if (!b.Forced)
        {
            b.Forced = true;
            _forced.Add(id);
        }
        b.Force += force;
        b.Torque += torque;
    }

    private void ClearForces(Span<Body> bodies)
    {
        foreach (int id in _forced)
        {
            ref var b = ref bodies[id];
            b.Forced = false;
            b.Force = b.Torque = Vector3.Zero;
        }
        _forced.Clear();
    }
}
