using System.Numerics;
using static Mantis.Core.RigidMath;

namespace Mantis.Core;

/// <summary>
/// One wheel after the latest tick. Travel is how far the suspension is compressed from where the wheel was placed,
/// negative while it hangs lower. Spin is in radians per second and positive when it rolls forward. Load is the
/// force that presses the wheel onto the ground, and Traction is the force that friction gives the vehicle, both
/// averaged over the tick. Slip is the speed at which the tread slides over the ground. The point, the normal
/// and Ground, the body under the wheel, belong to the contact with the most load. Ground is -1 in the air.
/// </summary>
public readonly record struct RigidWheelState(
    int Body, float Travel, float Spin, float Steer, float Load, Vector3 Traction, float Slip, int Ground, Vector3 Point, Vector3 Normal)
{
    public bool Grounded => Ground >= 0;
}

public sealed partial class RigidWorld
{
    /// <summary>
    /// Mount a wheel on a chassis. The wheel body is usually a sphere, whose center becomes the hub. It spins about
    /// <paramref name="axle"/>, slides along <paramref name="up"/> and is steered about it. Both are world directions at
    /// right angles, and the wheel rolls toward cross(axle, up). The spring pushes with <paramref name="preload"/> in the
    /// current position and by <paramref name="stiffness"/> more for each unit that the wheel rises. The wheel
    /// may drop by <paramref name="droop"/> and rise by <paramref name="bump"/> from here.
    /// </summary>
    public int AddWheel(int chassis, int wheel, Vector3 axle, Vector3 up, float stiffness, float damping, float preload,
        float droop, float bump, float breakForce = float.PositiveInfinity, float breakTorque = float.PositiveInfinity)
    {
        if (!Physics3D.Finite(axle) || !(Dot(axle, axle) > 0) || !float.IsFinite(Dot(axle, axle))) throw new ArgumentOutOfRangeException(nameof(axle));
        if (!Physics3D.Finite(up) || !(Dot(up, up) > 0) || !float.IsFinite(Dot(up, up))) throw new ArgumentOutOfRangeException(nameof(up));
        axle = RigidMath.Normalize(axle);
        up = RigidMath.Normalize(up);
        if (MathF.Abs(Dot(axle, up)) > 1e-3f) throw new ArgumentException("The axle and the suspension must be at right angles.", nameof(up));
        if (!float.IsFinite(stiffness) || stiffness < 0) throw new ArgumentOutOfRangeException(nameof(stiffness));
        if (!float.IsFinite(damping) || damping < 0) throw new ArgumentOutOfRangeException(nameof(damping));
        if (!float.IsFinite(preload)) throw new ArgumentOutOfRangeException(nameof(preload));
        if (!float.IsFinite(droop) || droop < 0) throw new ArgumentOutOfRangeException(nameof(droop));
        if (!float.IsFinite(bump) || bump < 0) throw new ArgumentOutOfRangeException(nameof(bump));
        if (!(breakTorque > 0)) throw new ArgumentOutOfRangeException(nameof(breakTorque));
        var hub = Get(wheel).Center;
        var joint = Connect(RigidJointKind.Wheel, chassis, wheel, hub, hub, breakForce, false);
        if (_bodies[wheel].Motion != RigidMotion.Dynamic) throw new ArgumentException("A wheel must be dynamic.", nameof(wheel));
        Quaternion toA = Conjugate(_bodies[chassis].Rotation), toB = Conjugate(_bodies[wheel].Rotation);
        joint.LocalAxisA = Rotate(toA, axle);
        joint.LocalAxisB = Rotate(toB, axle);
        joint.LocalReferenceA = Rotate(toA, up);
        joint.LocalReferenceB = Rotate(toB, up);
        joint.Stiffness = stiffness;
        joint.Damping = damping;
        joint.Preload = preload;
        joint.Lower = -droop;
        joint.Upper = bump;
        joint.BreakTorque = breakTorque;
        return Store(joint);
    }

    /// <summary>
    /// Set the controls of a wheel until the next call. The motor works toward <paramref name="speed"/> in radians per second with up to
    /// <paramref name="torque"/>, and the brake resists any spin with up to <paramref name="brake"/>. The wheel is
    /// steered by up to a quarter turn, counter-clockwise about its suspension axis. A change wakes the vehicle.
    /// </summary>
    public void DriveWheel(int id, float speed, float torque, float brake, float steer = 0)
    {
        ref var j = ref GetWheel(id);
        if (!float.IsFinite(speed)) throw new ArgumentOutOfRangeException(nameof(speed));
        if (!float.IsFinite(torque) || torque < 0) throw new ArgumentOutOfRangeException(nameof(torque));
        if (!float.IsFinite(brake) || brake < 0) throw new ArgumentOutOfRangeException(nameof(brake));
        if (!(MathF.Abs(steer) <= .5f * MathF.PI)) throw new ArgumentOutOfRangeException(nameof(steer));
        // Without torque the speed means nothing, so a parked vehicle can stay asleep.
        if (torque == 0) speed = 0;
        if ((speed, torque, brake, steer) == (j.MotorSpeed, j.DriveTorque, j.Friction, j.DriveAngle)) return;
        (j.MotorSpeed, j.DriveTorque, j.Friction, j.DriveAngle) = (speed, torque, brake, steer);
        if (torque == 0) j.DriveImpulse = default;
        if (brake == 0) j.FrictionImpulse = 0;
        Wake(ref Get(j.A));
        Wake(ref Get(j.B));
    }

    /// <summary>Read a wheel's suspension, spin and grip. <paramref name="id"/> is its joint.</summary>
    public RigidWheelState Wheel(int id, float seconds = Physics3D.TickSeconds)
    {
        ref readonly var j = ref GetWheel(id);
        var a = _bodies[j.A];
        var b = _bodies[j.B];
        var up = Rotate(a.Rotation, j.LocalReferenceA);
        float load = 0, most = 0;
        int ground = -1;
        Vector3 traction = default, point = default, normal = default, slide = default;
        for (int i = 0; i < _manifoldCount; i++)
        {
            ref readonly var m = ref _manifolds[i];
            if (m.A != j.B && m.B != j.B || !(m.Impulse > 0)) continue;
            bool first = m.A == j.B;
            load += m.Impulse;
            traction += first ? -m.Drag : m.Drag;
            if (m.Impulse <= most) continue;
            most = m.Impulse;
            ground = first ? m.B : m.A;
            normal = first ? -m.Normal : m.Normal;
            var other = _bodies[ground];
            // The solver's anchors belong to the start of the tick, and so does the arm to the tread.
            Vector3 anchorA = default, anchorB = default;
            for (int k = m.First; k < m.First + m.Count; k++) (anchorA, anchorB) = (anchorA + _points[k].AnchorA, anchorB + _points[k].AnchorB);
            (anchorA, anchorB) = (Scale(anchorA, 1f / m.Count), Scale(anchorB, 1f / m.Count));
            Vector3 mine = first ? anchorA : anchorB, theirs = first ? anchorB : anchorA;
            point = b.Center + mine;
            slide = b.Velocity + Cross(b.AngularVelocity, mine) - other.Velocity - Cross(other.AngularVelocity, theirs);
            slide -= Scale(normal, Dot(normal, slide));
        }
        return new(j.B, Dot(TravelOf(j, a, b), up), Dot(AxleOf(j, a), b.AngularVelocity - a.AngularVelocity), j.DriveAngle,
            load / seconds, Scale(traction, 1 / seconds), Length(slide), ground, point, normal);
    }

    private ref JointData GetWheel(int id)
    {
        ref var j = ref GetJoint(id);
        if (j.Kind != RigidJointKind.Wheel) throw new ArgumentException("This joint is not a wheel.", nameof(id));
        return ref j;
    }

    // The steered axle in world space.
    private static Vector3 AxleOf(in JointData j, in Body a) =>
        Rotate(a.Rotation, j.DriveAngle == 0 ? j.LocalAxisA : Rotate(Turn(j.LocalReferenceA, j.DriveAngle), j.LocalAxisA));

    // From the hub's place on the chassis to the hub.
    private static Vector3 TravelOf(in JointData j, in Body a, in Body b) =>
        b.Center + Rotate(b.Rotation, j.LocalAnchorB) - a.Center - Rotate(a.Rotation, j.LocalAnchorA);

    private static RigidJointState WheelJointState(in JointData j, in Body a, in Body b, Vector3 pa, Vector3 pb)
    {
        Vector3 up = Rotate(a.Rotation, j.LocalReferenceA), axle = AxleOf(j, a), d = pb - pa;
        float travel = Dot(d, up);
        float drift = MathF.Max(Length(d - Scale(up, travel)), MathF.Max(j.Lower - travel, travel - j.Upper));
        return new(j.Kind, j.A, j.B, pa, pb, axle, j.DriveAngle, travel, j.Force, j.Torque, drift,
            Length(AxisError(axle, Rotate(b.Rotation, j.LocalAxisB))), j.BrokenTick >= 0, j.BrokenTick, j.Reseating);
    }

    private static void WarmStartWheel(ref JointData j, ref Body a, ref Body b, Vector3 ra, Vector3 rb)
    {
        Vector3 up = Rotate(a.Rotation, j.LocalReferenceA), axle = AxleOf(j, a);
        // Both axes turned since the impulses were found. Keep only the parts that are still perpendicular.
        j.PointImpulse -= Scale(up, Dot(up, j.PointImpulse));
        j.AngularImpulse -= Scale(axle, Dot(axle, j.AngularImpulse));
        ApplyAngular(ref a, ref b, j.AngularImpulse + Scale(axle, j.DriveImpulse.X + j.FrictionImpulse));
        // Forces act at the hub, wherever the suspension holds it.
        ra = b.Center + rb - a.Center;
        Apply(ref a, ref b, ra, rb, j.PointImpulse + Scale(up, j.SpringImpulse + j.LowerImpulse - j.UpperImpulse));
    }

    private void SolveWheel(ref JointData j, ref Body a, ref Body b, Vector3 ra, Vector3 rb, Vector3 d, float h, float inverseH,
        bool useBias, Softness soft)
    {
        Vector3 up = Rotate(a.Rotation, j.LocalReferenceA), axle = AxleOf(j, a);
        ra += d;
        float turnMass = InverseOf(Dot(axle, (a.WorldInverseInertia + b.WorldInverseInertia).Transform(axle)));
        if (j.DriveTorque > 0)
        {
            float limit = j.DriveTorque * h;
            float total = j.DriveImpulse.X - turnMass * (Dot(axle, b.AngularVelocity - a.AngularVelocity) - j.MotorSpeed);
            total = MathF.Max(-limit, MathF.Min(limit, total));
            ApplyAngular(ref a, ref b, Scale(axle, total - j.DriveImpulse.X));
            j.DriveImpulse.X = total;
        }
        if (j.Friction > 0)
        {
            float limit = j.Friction * h;
            float total = j.FrictionImpulse - turnMass * Dot(axle, b.AngularVelocity - a.AngularVelocity);
            total = MathF.Max(-limit, MathF.Min(limit, total));
            ApplyAngular(ref a, ref b, Scale(axle, total - j.FrictionImpulse));
            j.FrictionImpulse = total;
        }

        float travel = Dot(d, up), mass = InverseOf(EffectiveMass(a, b, ra, rb, up));
        // An implicit spring and damper, which stays stable however light the wheel is.
        float give = h * (j.Damping + h * j.Stiffness), rate = Dot(up, RelativeVelocity(a, b, ra, rb));
        float spring = mass == 0 ? 0 : -(j.SpringImpulse + give * rate + h * (j.Stiffness * travel + j.Preload)) / (1 + give / mass);
        j.SpringImpulse += spring;
        Apply(ref a, ref b, ra, rb, Scale(up, spring));
        rate = Dot(up, RelativeVelocity(a, b, ra, rb));
        Apply(ref a, ref b, ra, rb, Scale(up, SolveLimit(ref j.LowerImpulse, travel - j.Lower, rate, mass, inverseH, useBias, soft)));
        rate = -Dot(up, RelativeVelocity(a, b, ra, rb));
        Apply(ref a, ref b, ra, rb, Scale(up, -SolveLimit(ref j.UpperImpulse, j.Upper - travel, rate, mass, inverseH, useBias, soft)));

        AlignAxle(ref j, ref a, ref b, axle, useBias, soft);

        // Hold the hub on the suspension axis with a 2×2 block.
        float massScale = useBias ? soft.MassScale : 1, impulseScale = useBias ? soft.ImpulseScale : 0;
        var (t1, t2) = Basis(up);
        var velocity = RelativeVelocity(a, b, ra, rb);
        if (useBias) velocity += Correction(d - Scale(up, travel), soft.BiasRate);
        var k = PointMass(a, b, ra, rb);
        Vector3 k1 = k.Transform(t1), k2 = k.Transform(t2);
        float k11 = Dot(t1, k1), k12 = Dot(t1, k2), k22 = Dot(t2, k2), v1 = Dot(velocity, t1), v2 = Dot(velocity, t2);
        float scale = InverseOf(k11 * k22 - k12 * k12) * massScale;
        var hold = Scale(t1, -scale * (k22 * v1 - k12 * v2)) + Scale(t2, -scale * (k11 * v2 - k12 * v1)) - Scale(j.PointImpulse, impulseScale);
        j.PointImpulse += hold;
        Apply(ref a, ref b, ra, rb, hold);
        if (useBias) return;
        j.LinearSum += j.PointImpulse + Scale(up, j.SpringImpulse + j.LowerImpulse - j.UpperImpulse);
        j.AngularSum += j.AngularImpulse + Scale(axle, j.DriveImpulse.X + j.FrictionImpulse);
    }

    // A chassis and its wheels stop together at the first impact of any of them. Otherwise a fast vehicle would be
    // torn apart by the distance that one of them still moved.
    private void ShareImpacts(Span<Impact> impact)
    {
        var joints = System.Runtime.InteropServices.CollectionsMarshal.AsSpan(_joints);
        foreach (ref readonly var j in joints)
            if (j.Kind == RigidJointKind.Wheel && j.Active && impact[j.B].Time < impact[j.A].Time) impact[j.A] = impact[j.B];
        foreach (ref readonly var j in joints)
            if (j.Kind == RigidJointKind.Wheel && j.Active && impact[j.A].Time < impact[j.B].Time) impact[j.B] = impact[j.A];
    }
}
