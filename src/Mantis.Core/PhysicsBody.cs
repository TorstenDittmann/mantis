using System.Numerics;

namespace Mantis.Core;

/// <summary>
/// An independently moving box with rigid rotation and a conservative world-aligned collision envelope.
/// The body collides with the supplied static boxes. Sleeping bodies wake on an impulse.
/// </summary>
public struct PhysicsBody
{
    public PhysicsBody(Vector3 center, Vector3 halfSize, float mass = 1)
    {
        if (!Physics3D.Finite(center)) throw new ArgumentOutOfRangeException(nameof(center));
        if (!Physics3D.Finite(halfSize) || halfSize.X <= 0 || halfSize.Y <= 0 || halfSize.Z <= 0)
            throw new ArgumentOutOfRangeException(nameof(halfSize));
        if (!float.IsFinite(mass) || mass <= 0) throw new ArgumentOutOfRangeException(nameof(mass));
        Center = center;
        HalfSize = halfSize;
        Mass = mass;
        Orientation = Quaternion.Identity;
    }

    public Vector3 Center { get; private set; }
    public Vector3 HalfSize { get; }
    public float Mass { get; }
    public Vector3 Velocity { get; private set; }
    public Vector3 AngularVelocity { get; private set; }
    public Quaternion Orientation { get; private set; }
    public bool Sleeping { get; private set; }

    public readonly Vector3 CollisionHalfSize
    {
        get
        {
            var m = Matrix4x4.CreateFromQuaternion(Orientation);
            return Vector3.Abs(new Vector3(m.M11, m.M12, m.M13)) * HalfSize.X
                + Vector3.Abs(new Vector3(m.M21, m.M22, m.M23)) * HalfSize.Y
                + Vector3.Abs(new Vector3(m.M31, m.M32, m.M33)) * HalfSize.Z;
        }
    }

    /// <summary>Apply a world-space impulse in N·s, optionally at an off-center world position.</summary>
    public void ApplyImpulse(Vector3 impulse, Vector3? point = null)
    {
        if (Mass <= 0) throw new InvalidOperationException("Initialize the body before applying an impulse.");
        if (!Physics3D.Finite(impulse) || (point.HasValue && !Physics3D.Finite(point.Value)))
            throw new ArgumentException("Expected a finite impulse and application point.");
        Sleeping = false;
        Velocity += impulse / Mass;
        if (point is Vector3 at)
        {
            var torque = Vector3.Cross(at - Center, impulse);
            var local = Vector3.Transform(torque, Quaternion.Conjugate(Orientation));
            var sq = HalfSize * HalfSize;
            var inertia = new Vector3(sq.Y + sq.Z, sq.X + sq.Z, sq.X + sq.Y) * (Mass / 3);
            AngularVelocity += Vector3.Transform(local / inertia, Orientation);
        }
    }

    public PhysicsContact Step(ReadOnlySpan<PhysicsBox> solids, Vector3 gravity,
        float seconds = Physics3D.TickSeconds, float restitution = .25f, float friction = .6f, float damping = .1f)
    {
        if (Mass <= 0) throw new InvalidOperationException("Initialize the body before stepping it.");
        if (Sleeping) return default;
        if (!float.IsFinite(damping) || damping < 0) throw new ArgumentOutOfRangeException(nameof(damping));
        if (!float.IsFinite(seconds) || seconds <= 0) throw new ArgumentOutOfRangeException(nameof(seconds));
        float drag = 1 / (1 + damping * seconds);
        var velocity = (Velocity + gravity * seconds) * drag;
        var center = Center;
        float spin = AngularVelocity.Length();
        if (spin > 0)
        {
            // Quaternion.CreateFromAxisAngle rounds differently between platforms.
            Orientation = RigidMath.Normalize(RigidMath.Multiply(RigidMath.Turn(AngularVelocity / spin, spin * seconds), Orientation));
        }
        var contact = Physics3D.Move(ref center, ref velocity, CollisionHalfSize, solids, seconds, restitution, friction);
        Center = center;
        Velocity = velocity;
        AngularVelocity *= drag;
        if (contact.Hit)
            AngularVelocity *= 1 / (1 + friction);
        if (contact.Grounded && Velocity.LengthSquared() < .0025f && AngularVelocity.LengthSquared() < .01f)
        {
            Velocity = AngularVelocity = Vector3.Zero;
            Sleeping = true;
        }
        return contact;
    }
}
