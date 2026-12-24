using System.Numerics;
using static Mantis.Core.RigidMath;

namespace Mantis.Core;

// Joints that also hold the rotation: sliders, welds and motors. All three keep the pose of body B in body A's frame in
// DriveRotation, and measure the turn away from it with DriveError.
public sealed partial class RigidWorld
{
    /// <summary>
    /// Let body B slide along a world axis of body A without turning, like a drawer, a lift or a piston. The current pose
    /// becomes position zero, and the limits are positions along the axis. Friction is the force that resists sliding. Move it with
    /// <see cref="RunJoint"/> or <see cref="DriveSlider"/>.
    /// </summary>
    public int AddSlider(int bodyA, int bodyB, Vector3 anchor, Vector3 axis, float lower = float.NegativeInfinity,
        float upper = float.PositiveInfinity, float friction = 0, float breakForce = float.PositiveInfinity,
        float breakTorque = float.PositiveInfinity, bool collide = false)
    {
        if (!Physics3D.Finite(axis) || !(Dot(axis, axis) > 0) || !float.IsFinite(Dot(axis, axis)))
            throw new ArgumentOutOfRangeException(nameof(axis));
        if (float.IsNaN(lower) || float.IsNaN(upper) || lower > upper || lower == float.PositiveInfinity || upper == float.NegativeInfinity)
            throw new ArgumentException("The lower limit must not exceed the upper limit.");
        if (!float.IsFinite(friction) || friction < 0) throw new ArgumentOutOfRangeException(nameof(friction));
        var joint = Hold(RigidJointKind.Slider, bodyA, bodyB, anchor, breakForce, breakTorque, collide);
        joint.LocalAxisA = Rotate(Conjugate(_bodies[bodyA].Rotation), RigidMath.Normalize(axis));
        (joint.Lower, joint.Upper, joint.Friction) = (lower, upper, friction);
        return Store(joint);
    }

    /// <summary>
    /// Fix two bodies to each other in their current pose. The world point is where the joint carries its load, so put it where
    /// they meet. Break it with a force or a torque, and join them again with <see cref="RepairJoint"/>.
    /// </summary>
    public int AddWeld(int bodyA, int bodyB, Vector3 anchor, float breakForce = float.PositiveInfinity,
        float breakTorque = float.PositiveInfinity, bool collide = false) =>
        Store(Hold(RigidJointKind.Weld, bodyA, bodyB, anchor, breakForce, breakTorque, collide));

    /// <summary>
    /// Pull body B toward a pose in the frame of body A, like a hand that carries a crate or a hovering platform. It starts with the current
    /// pose as its target. Set another one with <see cref="MoveMotor"/>. The pull is a damped spring at the
    /// center of mass of body B that never exceeds the force and the torque, so obstacles and heavy loads hold it up.
    /// </summary>
    public int AddMotor(int bodyA, int bodyB, float maxForce, float maxTorque, float hertz = 4, float dampingRatio = 1,
        float breakForce = float.PositiveInfinity, bool collide = true)
    {
        if (!float.IsFinite(maxForce) || maxForce < 0) throw new ArgumentOutOfRangeException(nameof(maxForce));
        if (!float.IsFinite(maxTorque) || maxTorque < 0) throw new ArgumentOutOfRangeException(nameof(maxTorque));
        if (!float.IsFinite(hertz) || hertz <= 0) throw new ArgumentOutOfRangeException(nameof(hertz));
        if (!float.IsFinite(dampingRatio) || dampingRatio < 0) throw new ArgumentOutOfRangeException(nameof(dampingRatio));
        var joint = Hold(RigidJointKind.Motor, bodyA, bodyB, Get(bodyB).Center, breakForce, float.PositiveInfinity, collide);
        (joint.MaxForce, joint.DriveTorque, joint.DriveHertz, joint.DriveDamping) = (maxForce, maxTorque, hertz, dampingRatio);
        return Store(joint);
    }

    /// <summary>Give a motor joint a new target: where body B's origin should be, and how it should be turned, in body A's frame. A change wakes the bodies.</summary>
    public void MoveMotor(int id, Vector3 position, Quaternion? orientation = null)
    {
        ref var j = ref GetJoint(id);
        if (j.Kind != RigidJointKind.Motor) throw new ArgumentException("This joint is not a motor.", nameof(id));
        var rotation = orientation ?? j.DriveRotation;
        if (!Physics3D.Finite(position)) throw new ArgumentOutOfRangeException(nameof(position));
        if (!RigidMath.Finite(rotation) || !(rotation.LengthSquared() > 0)) throw new ArgumentOutOfRangeException(nameof(orientation));
        if (orientation is not null) rotation = RigidMath.Normalize(rotation);
        var anchor = position + Rotate(rotation, Get(j.B).LocalCenter) - Get(j.A).LocalCenter;
        if ((anchor, rotation) == (j.LocalAnchorA, j.DriveRotation)) return;
        (j.LocalAnchorA, j.DriveRotation) = (anchor, rotation);
        Wake(ref Get(j.A));
        Wake(ref Get(j.B));
    }

    /// <summary>
    /// Run a hinge or a slider at a steady speed, in radians or units per second, with up to the given torque or force. It replaces the pull of
    /// <see cref="DriveJoint"/> or <see cref="DriveSlider"/>. A strength of zero lets go. A change wakes the bodies.
    /// </summary>
    public void RunJoint(int id, float speed, float strength)
    {
        ref var j = ref GetJoint(id);
        if (j.Kind is not (RigidJointKind.Hinge or RigidJointKind.Slider)) throw new ArgumentException("Only hinges and sliders run at a speed.", nameof(id));
        if (!float.IsFinite(speed)) throw new ArgumentOutOfRangeException(nameof(speed));
        if (!float.IsFinite(strength) || strength < 0) throw new ArgumentOutOfRangeException(nameof(strength));
        if (strength == 0) speed = 0;
        if (strength == 0 && j.DriveTorque == 0 || (true, speed, strength) == (j.Motor, j.MotorSpeed, j.DriveTorque)) return;
        (j.Motor, j.MotorSpeed, j.DriveTorque) = (strength > 0, speed, strength);
        if (strength == 0) j.DriveImpulse = default;
        Wake(ref Get(j.A));
        Wake(ref Get(j.B));
    }

    /// <summary>
    /// Pull a slider toward a position along its axis with a damped spring that never exceeds the force. At zero hertz it only
    /// resists motion. A force of zero lets it slide. A change wakes the bodies.
    /// </summary>
    public void DriveSlider(int id, float position, float hertz, float dampingRatio, float maxForce)
    {
        ref var j = ref GetJoint(id);
        if (j.Kind != RigidJointKind.Slider) throw new ArgumentException("This joint is not a slider.", nameof(id));
        if (!float.IsFinite(position)) throw new ArgumentOutOfRangeException(nameof(position));
        if (!float.IsFinite(hertz) || hertz < 0) throw new ArgumentOutOfRangeException(nameof(hertz));
        if (!float.IsFinite(dampingRatio) || dampingRatio < 0) throw new ArgumentOutOfRangeException(nameof(dampingRatio));
        if (!float.IsFinite(maxForce) || maxForce < 0) throw new ArgumentOutOfRangeException(nameof(maxForce));
        if (maxForce == 0 && j.DriveTorque == 0 ||
            (false, position, hertz, dampingRatio, maxForce) == (j.Motor, j.DriveAngle, j.DriveHertz, j.DriveDamping, j.DriveTorque)) return;
        (j.Motor, j.DriveAngle, j.DriveHertz, j.DriveDamping, j.DriveTorque) = (false, position, hertz, dampingRatio, maxForce);
        if (maxForce == 0) j.DriveImpulse = default;
        Wake(ref Get(j.A));
        Wake(ref Get(j.B));
    }

    private JointData Hold(RigidJointKind kind, int bodyA, int bodyB, Vector3 anchor, float breakForce, float breakTorque, bool collide)
    {
        if (!(breakTorque > 0)) throw new ArgumentOutOfRangeException(nameof(breakTorque));
        var joint = Connect(kind, bodyA, bodyB, anchor, anchor, breakForce, collide);
        joint.BreakTorque = breakTorque;
        joint.DriveRotation = RigidMath.Normalize(Multiply(Conjugate(_bodies[bodyA].Rotation), _bodies[bodyB].Rotation));
        return joint;
    }

    private static RigidJointState HeldState(in JointData j, in Body a, in Body b, Vector3 pa, Vector3 pb)
    {
        var d = pb - pa;
        float drift = Length(d), length = drift, turn = Length(DriveError(j, a, b));
        var axis = DirectionOf(d, length);
        if (j.Kind == RigidJointKind.Slider)
        {
            axis = Rotate(a.Rotation, j.LocalAxisA);
            length = Dot(d, axis);
            drift = MathF.Max(Length(d - Scale(axis, length)), MathF.Max(j.Lower - length, length - j.Upper));
        }
        else if (j.Kind == RigidJointKind.Motor) return new(j.Kind, j.A, j.B, pa, pb, axis, turn, length, j.Force, j.Torque, 0, 0, j.BrokenTick >= 0, j.BrokenTick, j.Reseating);
        return new(j.Kind, j.A, j.B, pa, pb, axis, 0, length, j.Force, j.Torque, drift, turn, j.BrokenTick >= 0, j.BrokenTick, j.Reseating);
    }

    private static void WarmStartHeld(ref JointData j, ref Body a, ref Body b, Vector3 ra, Vector3 rb)
    {
        var push = j.PointImpulse;
        var turn = j.AngularImpulse;
        if (j.Kind == RigidJointKind.Slider)
        {
            // The axis turned since the impulses were found. Keep only the part that is still perpendicular.
            var axis = Rotate(a.Rotation, j.LocalAxisA);
            j.PointImpulse -= Scale(axis, Dot(axis, j.PointImpulse));
            push = j.PointImpulse + Scale(axis, SlideImpulse(j));
        }
        else if (j.Kind == RigidJointKind.Motor) turn = j.DriveImpulse;
        // Forces act where body B's anchor is, however far it slid.
        if (j.Kind != RigidJointKind.Weld) ra = b.Center + rb - a.Center;
        ApplyAngular(ref a, ref b, turn);
        Apply(ref a, ref b, ra, rb, push);
    }

    private static float SlideImpulse(in JointData j) => j.DriveImpulse.X + j.FrictionImpulse + j.LowerImpulse - j.UpperImpulse;

    private void SolveSlider(ref JointData j, ref Body a, ref Body b, Vector3 ra, Vector3 rb, Vector3 d, float h, float inverseH,
        bool useBias, Softness soft)
    {
        var axis = Rotate(a.Rotation, j.LocalAxisA);
        ra += d;
        float travel = Dot(d, axis), mass = InverseOf(EffectiveMass(a, b, ra, rb, axis));
        j.Angle = travel;
        if (j.DriveTorque > 0)
        {
            float limit = j.DriveTorque * h, speed = Dot(axis, RelativeVelocity(a, b, ra, rb)), total;
            if (j.Motor) total = j.DriveImpulse.X - mass * (speed - j.MotorSpeed);
            else
            {
                var drive = Softness.Make(j.DriveHertz, j.DriveDamping, h);
                total = j.DriveImpulse.X - mass * drive.MassScale * (speed + drive.BiasRate * (travel - j.DriveAngle)) - drive.ImpulseScale * j.DriveImpulse.X;
            }
            total = MathF.Max(-limit, MathF.Min(limit, total));
            Apply(ref a, ref b, ra, rb, Scale(axis, total - j.DriveImpulse.X));
            j.DriveImpulse.X = total;
        }
        if (j.Friction > 0)
        {
            float limit = j.Friction * h, total = j.FrictionImpulse - mass * Dot(axis, RelativeVelocity(a, b, ra, rb));
            total = MathF.Max(-limit, MathF.Min(limit, total));
            Apply(ref a, ref b, ra, rb, Scale(axis, total - j.FrictionImpulse));
            j.FrictionImpulse = total;
        }
        if (float.IsFinite(j.Lower))
        {
            float speed = Dot(axis, RelativeVelocity(a, b, ra, rb));
            Apply(ref a, ref b, ra, rb, Scale(axis, SolveLimit(ref j.LowerImpulse, travel - j.Lower, speed, mass, inverseH, useBias, soft)));
        }
        if (float.IsFinite(j.Upper))
        {
            float speed = -Dot(axis, RelativeVelocity(a, b, ra, rb));
            Apply(ref a, ref b, ra, rb, Scale(axis, -SolveLimit(ref j.UpperImpulse, j.Upper - travel, speed, mass, inverseH, useBias, soft)));
        }

        float massScale = useBias ? soft.MassScale : 1, impulseScale = useBias ? soft.ImpulseScale : 0;
        var spin = b.AngularVelocity - a.AngularVelocity;
        if (useBias) spin += Correction(DriveError(j, a, b), soft.BiasRate);
        var turn = Scale((a.WorldInverseInertia + b.WorldInverseInertia).Inverse().Transform(spin), -massScale) - Scale(j.AngularImpulse, impulseScale);
        j.AngularImpulse += turn;
        ApplyAngular(ref a, ref b, turn);

        // Hold the anchor on the axis with a 2×2 block.
        var (t1, t2) = Basis(axis);
        var velocity = RelativeVelocity(a, b, ra, rb);
        if (useBias) velocity += Correction(d - Scale(axis, travel), soft.BiasRate);
        var k = PointMass(a, b, ra, rb);
        Vector3 k1 = k.Transform(t1), k2 = k.Transform(t2);
        float k11 = Dot(t1, k1), k12 = Dot(t1, k2), k22 = Dot(t2, k2), v1 = Dot(velocity, t1), v2 = Dot(velocity, t2);
        float scale = InverseOf(k11 * k22 - k12 * k12) * massScale;
        var hold = Scale(t1, -scale * (k22 * v1 - k12 * v2)) + Scale(t2, -scale * (k11 * v2 - k12 * v1)) - Scale(j.PointImpulse, impulseScale);
        j.PointImpulse += hold;
        Apply(ref a, ref b, ra, rb, hold);
        if (useBias) return;
        j.LinearSum += j.PointImpulse + Scale(axis, SlideImpulse(j));
        j.AngularSum += j.AngularImpulse;
    }

    private void SolveWeld(ref JointData j, ref Body a, ref Body b, Vector3 ra, Vector3 rb, Vector3 d, bool useBias, Softness soft)
    {
        float massScale = useBias ? soft.MassScale : 1, impulseScale = useBias ? soft.ImpulseScale : 0;
        // Hold the point and the rotation in one exact step. On a long lever each one moves the other, and one after the other they
        // would shake a chain of welds. First comes the impulse that holds the point alone, then the turn that is left.
        var pointMass = PointMass(a, b, ra, rb).Inverse();
        Vector3 velocity = RelativeVelocity(a, b, ra, rb), spin = b.AngularVelocity - a.AngularVelocity;
        if (useBias)
        {
            velocity += Correction(d, soft.BiasRate);
            spin += Correction(DriveError(j, a, b), soft.BiasRate);
        }
        var push = Scale(pointMass.Transform(velocity), -1);
        spin += a.WorldInverseInertia.Transform(Cross(ra, push)) + b.WorldInverseInertia.Transform(Cross(rb, push));
        var turn = Scale(HeldMass(a, b, ra, rb, pointMass).Transform(spin), -1);
        push += HoldFor(a, b, ra, rb, pointMass, turn);
        push = Scale(push, massScale) - Scale(j.PointImpulse, impulseScale);
        turn = Scale(turn, massScale) - Scale(j.AngularImpulse, impulseScale);
        j.PointImpulse += push;
        j.AngularImpulse += turn;
        ApplyAngular(ref a, ref b, turn);
        Apply(ref a, ref b, ra, rb, push);
        if (useBias) return;
        j.LinearSum += j.PointImpulse;
        j.AngularSum += j.AngularImpulse;
    }

    private static void SolveMotor(ref JointData j, ref Body a, ref Body b, Vector3 ra, Vector3 rb, Vector3 d, float h, bool useBias)
    {
        ra += d;
        var drive = Softness.Make(j.DriveHertz, j.DriveDamping, h);
        if (j.DriveTorque > 0)
        {
            var spin = b.AngularVelocity - a.AngularVelocity + Scale(DriveError(j, a, b), drive.BiasRate);
            var total = j.DriveImpulse - Scale((a.WorldInverseInertia + b.WorldInverseInertia).Inverse().Transform(spin), drive.MassScale) -
                Scale(j.DriveImpulse, drive.ImpulseScale);
            total = AtMost(total, j.DriveTorque * h);
            ApplyAngular(ref a, ref b, total - j.DriveImpulse);
            j.DriveImpulse = total;
        }
        if (j.MaxForce > 0)
        {
            var velocity = RelativeVelocity(a, b, ra, rb) + Scale(d, drive.BiasRate);
            var total = j.PointImpulse - Scale(PointMass(a, b, ra, rb).Inverse().Transform(velocity), drive.MassScale) - Scale(j.PointImpulse, drive.ImpulseScale);
            total = AtMost(total, j.MaxForce * h);
            Apply(ref a, ref b, ra, rb, total - j.PointImpulse);
            j.PointImpulse = total;
        }
        if (useBias) return;
        j.LinearSum += j.PointImpulse;
        j.AngularSum += j.DriveImpulse;
    }

    private static Vector3 AtMost(Vector3 v, float limit)
    {
        float length = Length(v);
        return length > limit ? Scale(v, limit / length) : v;
    }
}
