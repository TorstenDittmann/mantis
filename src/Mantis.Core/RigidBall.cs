using System.Numerics;
using static Mantis.Core.RigidMath;

namespace Mantis.Core;

public sealed partial class RigidWorld
{
    /// <summary>
    /// Join two bodies at a world point so that they turn freely about it, like a shoulder or a hip. The axis runs
    /// along body B, such as down an upper arm. It may swing up to <paramref name="swing"/> radians from the
    /// middle of a cone, which is <paramref name="cone"/> or the current axis and moves with body A. Twist about
    /// the axis is zero in the current pose, and its limits stay within half a turn. Friction is the torque
    /// that resists any turn.
    /// </summary>
    public int AddBall(int bodyA, int bodyB, Vector3 anchor, Vector3 axis, float swing = float.PositiveInfinity,
        float lowerTwist = float.NegativeInfinity, float upperTwist = float.PositiveInfinity, Vector3? cone = null,
        float friction = 0, float breakForce = float.PositiveInfinity, float breakTorque = float.PositiveInfinity,
        bool collide = false)
    {
        var middle = cone ?? axis;
        if (!Physics3D.Finite(axis) || !(Dot(axis, axis) > 0) || !float.IsFinite(Dot(axis, axis)))
            throw new ArgumentOutOfRangeException(nameof(axis));
        if (!Physics3D.Finite(middle) || !(Dot(middle, middle) > 0) || !float.IsFinite(Dot(middle, middle)))
            throw new ArgumentOutOfRangeException(nameof(cone));
        if (!(swing >= 0)) throw new ArgumentOutOfRangeException(nameof(swing));
        if (!(lowerTwist <= upperTwist) || lowerTwist > MathF.PI || upperTwist < -MathF.PI)
            throw new ArgumentException("The lower twist must not exceed the upper twist.");
        if (!float.IsFinite(friction) || friction < 0) throw new ArgumentOutOfRangeException(nameof(friction));
        if (!(breakTorque > 0)) throw new ArgumentOutOfRangeException(nameof(breakTorque));
        var joint = Connect(RigidJointKind.Ball, bodyA, bodyB, anchor, anchor, breakForce, collide);
        axis = RigidMath.Normalize(axis);
        var reference = Basis(axis).T1;
        Quaternion toA = Conjugate(_bodies[bodyA].Rotation), toB = Conjugate(_bodies[bodyB].Rotation);
        joint.LocalAxisA = Rotate(toA, axis);
        joint.LocalAxisB = Rotate(toB, axis);
        joint.LocalReferenceA = Rotate(toA, reference);
        joint.LocalReferenceB = Rotate(toB, reference);
        joint.LocalCone = Rotate(toA, RigidMath.Normalize(middle));
        joint.Swing = swing;
        // A twist is measured within half a turn, so wider limits never stop it.
        joint.Lower = lowerTwist <= -MathF.PI ? float.NegativeInfinity : lowerTwist;
        joint.Upper = upperTwist >= MathF.PI ? float.PositiveInfinity : upperTwist;
        joint.Friction = friction;
        joint.BreakTorque = breakTorque;
        return Store(joint);
    }

    /// <summary>
    /// Pull a hinge or ball joint toward a pose like a muscle. The rotation is body B's orientation in body A's
    /// frame, and a hinge follows the part of it about its axis. The pull is a damped spring that never exceeds the
    /// torque. At zero hertz it only resists motion. A torque of zero lets the joint hang. A changed drive wakes the bodies.
    /// </summary>
    public void DriveJoint(int id, Quaternion rotation, float hertz, float dampingRatio, float maxTorque)
    {
        ref var j = ref GetJoint(id);
        if (j.Kind is not (RigidJointKind.Hinge or RigidJointKind.Ball)) throw new ArgumentException("Only hinges and ball joints have drives.", nameof(id));
        if (!RigidMath.Finite(rotation) || !(rotation.LengthSquared() > 0)) throw new ArgumentOutOfRangeException(nameof(rotation));
        if (!float.IsFinite(hertz) || hertz < 0) throw new ArgumentOutOfRangeException(nameof(hertz));
        if (!float.IsFinite(dampingRatio) || dampingRatio < 0) throw new ArgumentOutOfRangeException(nameof(dampingRatio));
        if (!float.IsFinite(maxTorque) || maxTorque < 0) throw new ArgumentOutOfRangeException(nameof(maxTorque));
        rotation = RigidMath.Normalize(rotation);
        if (maxTorque == 0 && j.DriveTorque == 0 || !j.Motor &&
            (rotation, hertz, dampingRatio, maxTorque) == (j.DriveRotation, j.DriveHertz, j.DriveDamping, j.DriveTorque)) return;
        if (j.Kind == RigidJointKind.Hinge)
        {
            Vector3 ra = j.LocalReferenceA, rb = Rotate(rotation, j.LocalReferenceB);
            float angle = Atan2(Dot(Cross(ra, rb), j.LocalAxisA), Dot(ra, rb));
            // Of the equivalent turns, aim for the one inside the limits, or else the nearest.
            float near = float.IsFinite(j.Lower) && float.IsFinite(j.Upper) ? .5f * (j.Lower + j.Upper) : j.Angle;
            j.DriveAngle = angle + 2 * MathF.PI * MathF.Floor((near - angle) / (2 * MathF.PI) + .5f);
        }
        j.DriveRotation = rotation;
        j.DriveHertz = hertz;
        j.DriveDamping = dampingRatio;
        j.DriveTorque = maxTorque;
        j.Motor = false;
        if (maxTorque == 0) j.DriveImpulse = default;
        Wake(ref Get(j.A));
        Wake(ref Get(j.B));
    }

    private static RigidJointState BallState(in JointData j, in Body a, in Body b, Vector3 pa, Vector3 pb, float length)
    {
        Vector3 axisA = Rotate(a.Rotation, j.LocalAxisA), axisB = Rotate(b.Rotation, j.LocalAxisB);
        float swing = SwingOf(j, a, axisB, out _), twist = TwistOf(j, a, b, axisA, axisB);
        float over = MathF.Max(0, MathF.Max(swing - j.Swing, MathF.Max(j.Lower - twist, twist - j.Upper)));
        return new(j.Kind, j.A, j.B, pa, pb, axisB, swing, length, j.Force, j.Torque, length, over, j.BrokenTick >= 0,
            j.BrokenTick, j.Reseating) { Twist = twist };
    }

    // The angle between the middle of the cone and axis B, and the direction that a wider swing turns about.
    private static float SwingOf(in JointData j, in Body a, Vector3 axisB, out Vector3 about)
    {
        var middle = Rotate(a.Rotation, j.LocalCone);
        about = Cross(middle, axisB);
        float sin = Length(about);
        about = sin > 1e-6f ? Scale(about, 1 / sin) : Basis(middle).T1;
        return Atan2(sin, Dot(middle, axisB));
    }

    // Undo the swing by the shortest arc from axis B to axis A. What remains is the turn about axis A.
    private static float TwistOf(in JointData j, in Body a, in Body b, Vector3 axisA, Vector3 axisB)
    {
        Vector3 ra = Rotate(a.Rotation, j.LocalReferenceA), rb = Rotate(b.Rotation, j.LocalReferenceB);
        var arc = Cross(axisB, axisA);
        var turned = Cross(arc, rb);
        rb = rb + turned + Scale(Cross(arc, turned), 1 / MathF.Max(1 + Dot(axisA, axisB), 1e-3f));
        return Atan2(Dot(Cross(ra, rb), axisA), Dot(ra, rb));
    }

    // The twist grows at the relative spin about this vector. It lies between both axes, and it is longer than
    // one because a swung joint twists faster than either body spins. Near a half turn it is bounded.
    private static Vector3 TwistAxis(Vector3 axisA, Vector3 axisB) =>
        Scale(axisA + axisB, 1 / MathF.Max(1 + Dot(axisA, axisB), .1f));

    // The whole torque impulse on body B.
    private static Vector3 BallImpulse(in JointData j, in Body a, in Body b)
    {
        Vector3 axisA = Rotate(a.Rotation, j.LocalAxisA), axisB = Rotate(b.Rotation, j.LocalAxisB);
        SwingOf(j, a, axisB, out var about);
        return j.AngularImpulse + j.DriveImpulse + Scale(TwistAxis(axisA, axisB), j.LowerImpulse - j.UpperImpulse) -
            Scale(about, j.SpringImpulse);
    }

    // The point impulse that keeps the anchors together while an angular impulse turns the bodies.
    private static Vector3 HoldFor(in Body a, in Body b, Vector3 ra, Vector3 rb, in Mat3 pointMass, Vector3 turn) =>
        Scale(pointMass.Transform(Cross(b.WorldInverseInertia.Transform(turn), rb) + Cross(a.WorldInverseInertia.Transform(turn), ra)), -1);

    // Relative spin per unit angular impulse, with the anchors held together.
    private static Vector3 SpinFor(in Body a, in Body b, Vector3 ra, Vector3 rb, in Mat3 pointMass, Vector3 turn)
    {
        var hold = HoldFor(a, b, ra, rb, pointMass, turn);
        return a.WorldInverseInertia.Transform(turn + Cross(ra, hold)) + b.WorldInverseInertia.Transform(turn + Cross(rb, hold));
    }

    // Angular impulse per unit of relative spin, with the anchors held together.
    private static Mat3 HeldMass(in Body a, in Body b, Vector3 ra, Vector3 rb, in Mat3 pointMass)
    {
        Vector3 x = SpinFor(a, b, ra, rb, pointMass, Vector3.UnitX), y = SpinFor(a, b, ra, rb, pointMass, Vector3.UnitY),
            z = SpinFor(a, b, ra, rb, pointMass, Vector3.UnitZ);
        return new Mat3(x.X, y.X, z.X, x.Y, y.Y, z.Y, x.Z, y.Z, z.Z).Inverse();
    }

    private void SolveBall(ref JointData j, ref Body a, ref Body b, Vector3 ra, Vector3 rb, Vector3 d, float h, float inverseH,
        bool useBias, Softness soft)
    {
        // As with a hinge, every angular impulse is paired with the point impulse that holds the anchors.
        var pointMass = PointMass(a, b, ra, rb).Inverse();
        if (j.DriveTorque > 0 || j.Friction > 0)
        {
            var mass = HeldMass(a, b, ra, rb, pointMass);
            if (j.DriveTorque > 0)
            {
                var drive = Softness.Make(j.DriveHertz, j.DriveDamping, h);
                var spin = b.AngularVelocity - a.AngularVelocity + Scale(DriveError(j, a, b), drive.BiasRate);
                var total = j.DriveImpulse - Scale(mass.Transform(spin), drive.MassScale) - Scale(j.DriveImpulse, drive.ImpulseScale);
                Turn(ref j, ref a, ref b, ref j.DriveImpulse, Limit(total, j.DriveTorque * h));
            }
            if (j.Friction > 0)
            {
                var total = j.AngularImpulse - mass.Transform(b.AngularVelocity - a.AngularVelocity);
                Turn(ref j, ref a, ref b, ref j.AngularImpulse, Limit(total, j.Friction * h));
            }
        }

        Vector3 axisA = Rotate(a.Rotation, j.LocalAxisA), axisB = Rotate(b.Rotation, j.LocalAxisB);
        if (float.IsFinite(j.Lower) || float.IsFinite(j.Upper))
        {
            var axis = TwistAxis(axisA, axisB);
            var hold = HoldFor(a, b, ra, rb, pointMass, axis);
            float axialMass = InverseOf(Dot(axis, SpinFor(a, b, ra, rb, pointMass, axis)));
            j.Angle = TwistOf(j, a, b, axisA, axisB);
            if (float.IsFinite(j.Lower))
            {
                float speed = Dot(axis, b.AngularVelocity - a.AngularVelocity);
                ApplyAxial(ref j, ref a, ref b, ra, rb, axis, hold,
                    SolveLimit(ref j.LowerImpulse, j.Angle - j.Lower, speed, axialMass, inverseH, useBias, soft));
            }
            if (float.IsFinite(j.Upper))
            {
                float speed = -Dot(axis, b.AngularVelocity - a.AngularVelocity);
                ApplyAxial(ref j, ref a, ref b, ra, rb, axis, hold,
                    -SolveLimit(ref j.UpperImpulse, j.Upper - j.Angle, speed, axialMass, inverseH, useBias, soft));
            }
        }
        if (j.Swing < MathF.PI)
        {
            float swing = SwingOf(j, a, axisB, out var axis);
            var hold = HoldFor(a, b, ra, rb, pointMass, axis);
            float axialMass = InverseOf(Dot(axis, SpinFor(a, b, ra, rb, pointMass, axis)));
            float speed = -Dot(axis, b.AngularVelocity - a.AngularVelocity);
            ApplyAxial(ref j, ref a, ref b, ra, rb, axis, hold,
                -SolveLimit(ref j.SpringImpulse, j.Swing - swing, speed, axialMass, inverseH, useBias, soft));
        }

        float massScale = useBias ? soft.MassScale : 1, impulseScale = useBias ? soft.ImpulseScale : 0;
        var velocity = RelativeVelocity(a, b, ra, rb);
        if (useBias) velocity += Correction(d, soft.BiasRate);
        var impulse = Scale(pointMass.Transform(velocity), -massScale) - Scale(j.PointImpulse, impulseScale);
        j.PointImpulse += impulse;
        Apply(ref a, ref b, ra, rb, impulse);
        if (useBias) return;
        j.LinearSum += j.PointImpulse;
        j.AngularSum += BallImpulse(j, a, b);

        void Turn(ref JointData j, ref Body a, ref Body b, ref Vector3 sum, Vector3 total)
        {
            var turn = total - sum;
            sum = total;
            ApplyAxial(ref j, ref a, ref b, ra, rb, turn, HoldFor(a, b, ra, rb, pointMass, turn), 1);
        }
        static Vector3 Limit(Vector3 v, float limit)
        {
            float length = Length(v);
            return length > limit ? Scale(v, limit / length) : v;
        }
    }

    // The world rotation vector from where the drive wants body B to where it is.
    private static Vector3 DriveError(in JointData j, in Body a, in Body b)
    {
        var q = Multiply(b.Rotation, Conjugate(Multiply(a.Rotation, j.DriveRotation)));
        var v = q.W < 0 ? new Vector3(-q.X, -q.Y, -q.Z) : new Vector3(q.X, q.Y, q.Z);
        float sin = Length(v);
        return sin > 1e-6f ? Scale(v, 2 * Atan2(sin, MathF.Abs(q.W)) / sin) : Scale(v, 2);
    }
}
