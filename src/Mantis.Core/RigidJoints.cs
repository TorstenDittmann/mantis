using System.Numerics;
using static Mantis.Core.RigidMath;

namespace Mantis.Core;

public enum RigidJointKind
{
    /// <summary>Holds one point and one axis together. The bodies turn freely around the axis.</summary>
    Hinge,
    /// <summary>Pulls two anchors toward a rest length, with optional length limits.</summary>
    Spring,
    /// <summary>Keeps two anchors within a length. It goes slack below that length and never pushes.</summary>
    Rope,
    /// <summary>Holds one point together. The bodies swing within a cone and twist within limits.</summary>
    Ball,
    /// <summary>Lets a wheel spin about its axle and slide along a sprung suspension axis that it can steer about.</summary>
    Wheel,
    /// <summary>Lets one body slide along an axis of the other without turning, like a drawer or a lift.</summary>
    Slider,
    /// <summary>Holds two bodies together as if they were one, until it breaks.</summary>
    Weld,
    /// <summary>Pulls a body toward a pose in the frame of another one with a limited force and torque.</summary>
    Motor
}

/// <summary>
/// A read-only view of one joint. Force and torque are the mean reaction over the latest tick.
/// Drift is the constraint error in world units: the gap between the two sides of a hinge, or how
/// far a rope or spring exceeds its length limits. AngularDrift is the hinge's axis misalignment
/// or limit overshoot in radians, whichever is larger. A ball joint's Angle is its swing from the middle of its
/// cone, its Axis is body B's axis, and AngularDrift is how far it exceeds its limits. A wheel's Angle is its steering, its Axis is the axle and its Length
/// is the suspension travel. A slider's Length is its position along the Axis. A motor's Length is how far it is from its target,
/// which does not count as drift. A broken joint reports its error but holds nothing.
/// Reseating means that a repaired joint is still pulling its bodies together.
/// </summary>
public readonly record struct RigidJointState(
    RigidJointKind Kind, int BodyA, int BodyB, Vector3 AnchorA, Vector3 AnchorB, Vector3 Axis, float Angle, float Length,
    float Force, float Torque, float Drift, float AngularDrift, bool Broken, long BrokenTick, bool Reseating)
{
    /// <summary>A ball joint's turn about its axis, from -π to π.</summary>
    public float Twist { get; init; }
}

public sealed partial class RigidWorld
{
    // A repaired joint is in place within this many world units and radians.
    private const float SeatedError = 2 * LinearSlop;

    private readonly List<JointData> _joints = [];
    // Body pairs whose contacts are disabled by an intact joint.
    private readonly HashSet<ulong> _linked = new(PairHash.Shared);
    // Pairs that never collide, in the order they were given.
    private readonly List<ulong> _ignored = [];
    private int _removedJoints;

    /// <summary>Joint stiffness in hertz. It is capped at a quarter of the sub-step rate.</summary>
    public float JointHertz { get; init; } = 60;

    public float JointDampingRatio { get; init; } = 2;

    /// <summary>
    /// The fastest a joint corrects its error, in world units or radians per second. It keeps a
    /// repaired joint from snapping its bodies back at once.
    /// </summary>
    public float MaxJointCorrection { get; init; } = 4;

    /// <summary>Joint slots in use, including broken and removed joints. Ids run from zero.</summary>
    public int JointCount => _joints.Count;

    /// <summary>
    /// Hinge two bodies at a world point around a world axis. The current pose becomes angle zero, and
    /// a positive angle turns body B counter-clockwise about the axis relative to body A. Angles count
    /// full turns, so limits may exceed π. Friction is the torque that resists turning.
    /// </summary>
    public int AddHinge(int bodyA, int bodyB, Vector3 anchor, Vector3 axis, float lower = float.NegativeInfinity,
        float upper = float.PositiveInfinity, float friction = 0, float breakForce = float.PositiveInfinity,
        float breakTorque = float.PositiveInfinity, bool collide = false)
    {
        if (!Physics3D.Finite(axis) || !(Dot(axis, axis) > 0) || !float.IsFinite(Dot(axis, axis)))
            throw new ArgumentOutOfRangeException(nameof(axis));
        if (float.IsNaN(lower) || float.IsNaN(upper) || lower > upper || lower == float.PositiveInfinity || upper == float.NegativeInfinity)
            throw new ArgumentException("The lower limit must not exceed the upper limit.");
        if (!float.IsFinite(friction) || friction < 0) throw new ArgumentOutOfRangeException(nameof(friction));
        if (!(breakTorque > 0)) throw new ArgumentOutOfRangeException(nameof(breakTorque));
        var joint = Connect(RigidJointKind.Hinge, bodyA, bodyB, anchor, anchor, breakForce, collide);
        axis = RigidMath.Normalize(axis);
        var reference = Basis(axis).T1;
        Quaternion toA = Conjugate(_bodies[bodyA].Rotation), toB = Conjugate(_bodies[bodyB].Rotation);
        joint.LocalAxisA = Rotate(toA, axis);
        joint.LocalAxisB = Rotate(toB, axis);
        joint.LocalReferenceA = Rotate(toA, reference);
        joint.LocalReferenceB = Rotate(toB, reference);
        joint.Lower = lower;
        joint.Upper = upper;
        joint.Friction = friction;
        joint.BreakTorque = breakTorque;
        return Store(joint);
    }

    /// <summary>
    /// Connect two world points with a damped spring. Stiffness is a frequency, so the response does not
    /// depend on mass. The rest length defaults to the current distance.
    /// </summary>
    public int AddSpring(int bodyA, int bodyB, Vector3 anchorA, Vector3 anchorB, float hertz, float dampingRatio = .2f,
        float? restLength = null, float minLength = 0, float maxLength = float.PositiveInfinity,
        float breakForce = float.PositiveInfinity, bool collide = true)
    {
        if (!float.IsFinite(hertz) || hertz <= 0) throw new ArgumentOutOfRangeException(nameof(hertz));
        if (!float.IsFinite(dampingRatio) || dampingRatio < 0) throw new ArgumentOutOfRangeException(nameof(dampingRatio));
        if (restLength is { } rest && (!float.IsFinite(rest) || rest < 0)) throw new ArgumentOutOfRangeException(nameof(restLength));
        if (!float.IsFinite(minLength) || minLength < 0) throw new ArgumentOutOfRangeException(nameof(minLength));
        if (!(maxLength >= minLength)) throw new ArgumentOutOfRangeException(nameof(maxLength));
        var joint = Connect(RigidJointKind.Spring, bodyA, bodyB, anchorA, anchorB, breakForce, collide);
        joint.RestLength = restLength ?? Length(anchorB - anchorA);
        joint.Hertz = hertz;
        joint.DampingRatio = dampingRatio;
        joint.Lower = minLength;
        joint.Upper = maxLength;
        return Store(joint);
    }

    /// <summary>Tie two world points together with a rope. The length defaults to the current distance.</summary>
    public int AddRope(int bodyA, int bodyB, Vector3 anchorA, Vector3 anchorB, float? length = null,
        float breakForce = float.PositiveInfinity, bool collide = true)
    {
        if (length is { } l && (!float.IsFinite(l) || l <= 0)) throw new ArgumentOutOfRangeException(nameof(length));
        var joint = Connect(RigidJointKind.Rope, bodyA, bodyB, anchorA, anchorB, breakForce, collide);
        joint.Upper = length ?? Length(anchorB - anchorA);
        if (!(joint.Upper > 0)) throw new ArgumentException("A rope between coincident points needs a length.", nameof(length));
        return Store(joint);
    }

    public RigidJointState Joint(int id)
    {
        ref readonly var j = ref GetJoint(id);
        var a = _bodies[j.A];
        var b = _bodies[j.B];
        Vector3 pa = a.Center + Rotate(a.Rotation, j.LocalAnchorA), pb = b.Center + Rotate(b.Rotation, j.LocalAnchorB);
        float length = Length(pb - pa), angle = 0, drift, turn = 0;
        var axis = DirectionOf(pb - pa, length);
        if (j.Kind == RigidJointKind.Hinge)
        {
            axis = Rotate(a.Rotation, j.LocalAxisA);
            angle = HingeAngle(j, a, b, axis, j.Angle);
            drift = length;
            turn = MathF.Max(Length(AxisError(axis, Rotate(b.Rotation, j.LocalAxisB))), MathF.Max(j.Lower - angle, angle - j.Upper));
        }
        else if (j.Kind == RigidJointKind.Ball) return BallState(j, a, b, pa, pb, length);
        else if (j.Kind == RigidJointKind.Wheel) return WheelJointState(j, a, b, pa, pb);
        else if (j.Kind is RigidJointKind.Slider or RigidJointKind.Weld or RigidJointKind.Motor) return HeldState(j, a, b, pa, pb);
        else drift = MathF.Max(0, MathF.Max(j.Lower - length, length - j.Upper));
        return new(j.Kind, j.A, j.B, pa, pb, axis, angle, length, j.Force, j.Torque, drift, turn, j.BrokenTick >= 0, j.BrokenTick, j.Reseating);
    }

    /// <summary>Break an intact joint now, such as a rope that the game cuts.</summary>
    public void BreakJoint(int id)
    {
        ref var j = ref GetJoint(id);
        if (j.BrokenTick >= 0) return;
        Break(ref j, Tick);
        Relink();
    }

    /// <summary>
    /// Reconnect a broken joint with its original definition. If the bodies have moved apart, the joint
    /// pulls them back at up to <see cref="MaxJointCorrection"/>, and it cannot break again until they are in place.
    /// </summary>
    public void RepairJoint(int id)
    {
        ref var j = ref GetJoint(id);
        if (j.BrokenTick < 0) return;
        j.BrokenTick = -1;
        j.Reseating = true;
        // The parts may have tumbled any number of turns. Start from the turn nearest the limits.
        if (j.Kind == RigidJointKind.Hinge && float.IsFinite(j.Lower) && float.IsFinite(j.Upper)) j.Angle = .5f * (j.Lower + j.Upper);
        Wake(ref Get(j.A));
        Wake(ref Get(j.B));
        Relink();
    }

    /// <summary>Remove a joint for good. A later joint may use its id again.</summary>
    public void RemoveJoint(int id)
    {
        ref var j = ref GetJoint(id);
        if (j.BrokenTick < 0) Break(ref j, Tick);
        j.Removed = true;
        _removedJoints++;
        Relink();
    }

    private JointData Connect(RigidJointKind kind, int bodyA, int bodyB, Vector3 anchorA, Vector3 anchorB, float breakForce, bool collide)
    {
        ref readonly var a = ref Get(bodyA);
        ref readonly var b = ref Get(bodyB);
        if (bodyA == bodyB) throw new ArgumentException("A joint needs two different bodies.");
        if (a.Motion != RigidMotion.Dynamic && b.Motion != RigidMotion.Dynamic) throw new ArgumentException("A joint needs a dynamic body.");
        if (!Physics3D.Finite(anchorA) || !Physics3D.Finite(anchorB)) throw new ArgumentException("Expected finite anchors.");
        if (!(breakForce > 0)) throw new ArgumentOutOfRangeException(nameof(breakForce));
        return new()
        {
            Kind = kind, A = bodyA, B = bodyB, Collide = collide, BreakForce = breakForce,
            BreakTorque = float.PositiveInfinity, BrokenTick = -1,
            LocalAnchorA = Rotate(Conjugate(a.Rotation), anchorA - a.Center),
            LocalAnchorB = Rotate(Conjugate(b.Rotation), anchorB - b.Center)
        };
    }

    private int Store(in JointData joint)
    {
        int id = _removedJoints > 0 ? _joints.FindIndex(j => j.Removed) : _joints.Count;
        if (id < _joints.Count)
        {
            _joints[id] = joint;
            _removedJoints--;
        }
        else _joints.Add(joint);
        Wake(ref Get(joint.A));
        Wake(ref Get(joint.B));
        if (!joint.Collide) _linked.Add(PairKey(joint.A, joint.B));
        return id;
    }

    private ref JointData GetJoint(int id)
    {
        if ((uint)id >= (uint)_joints.Count || _joints[id].Removed) throw new ArgumentOutOfRangeException(nameof(id));
        return ref System.Runtime.InteropServices.CollectionsMarshal.AsSpan(_joints)[id];
    }

    private void Break(ref JointData j, long tick)
    {
        j.BrokenTick = tick;
        j.Reseating = false;
        Clear(ref j);
        Wake(ref Get(j.A));
        Wake(ref Get(j.B));
    }

    private static void Clear(ref JointData j)
    {
        j.PointImpulse = j.AngularImpulse = j.DriveImpulse = default;
        j.SpringImpulse = j.LowerImpulse = j.UpperImpulse = j.FrictionImpulse = 0;
    }

    private void Relink()
    {
        _linked.Clear();
        _linked.UnionWith(_ignored);
        foreach (var j in _joints)
            if (!j.Collide && j.BrokenTick < 0) _linked.Add(PairKey(j.A, j.B));
    }

    // The default hash of a pair is a ^ b, which is the same small number for all neighbors.
    internal sealed class PairHash : IEqualityComparer<ulong>
    {
        public static readonly PairHash Shared = new();
        public bool Equals(ulong a, ulong b) => a == b;
        public int GetHashCode(ulong key) => (int)((uint)key + (uint)(key >> 32) * 0x9E3779B1u);
    }

    private static ulong PairKey(int a, int b) => a < b ? (ulong)(uint)a << 32 | (uint)b : (ulong)(uint)b << 32 | (uint)a;

    // Whether two bodies never touch: by a joint, by Ignore or by their layers.
    private bool Linked(int a, int b) => _linked.Count > 0 && _linked.Contains(PairKey(a, b)) || _layered && !LayersMeet(Get(a).Layer, Get(b).Layer);

    // A teleported static or kinematic body moves its joints, so whatever hangs from it must wake.
    private void WakeJoined(int id)
    {
        foreach (var j in _joints)
        {
            if (j.BrokenTick >= 0) continue;
            if (j.A == id) Wake(ref Get(j.B));
            else if (j.B == id) Wake(ref Get(j.A));
        }
    }

    private void PrepareJoints(Span<Body> bodies)
    {
        foreach (ref var j in System.Runtime.InteropServices.CollectionsMarshal.AsSpan(_joints))
        {
            ref readonly var a = ref bodies[j.A];
            ref readonly var b = ref bodies[j.B];
            j.Active = j.BrokenTick < 0 && !a.Disabled && !b.Disabled && (a.Motion == RigidMotion.Dynamic && a.Solving || b.Motion == RigidMotion.Dynamic && b.Solving);
            j.LinearSum = j.AngularSum = default;
            j.Before = j.Angle;
            if (j.Kind != RigidJointKind.Wheel || !j.Active) continue;
            bodies[j.A].Wheeled = bodies[j.B].Wheeled = true;
            bodies[j.B].Rolling = b.PartCount == 1 && _parts[b.FirstPart].Shape.Kind == RigidShapeKind.Sphere;
        }
    }

    // Record the mean reaction over the tick and break whatever exceeded its strength.
    private void FinishJoints(float seconds)
    {
        bool broke = false;
        for (int i = 0; i < _joints.Count; i++)
        {
            ref var j = ref System.Runtime.InteropServices.CollectionsMarshal.AsSpan(_joints)[i];
            if (j.BrokenTick >= 0)
            {
                j.Force = j.Torque = 0;
                continue;
            }
            // A sleeping joint keeps the reaction that it fell asleep with.
            if (!j.Active) continue;
            j.Force = Length(j.LinearSum) / seconds;
            j.Torque = Length(j.AngularSum) / seconds;
            // A slow motor would fall asleep on its way. One that is held up may.
            if (j.Motor && j.MotorSpeed != 0 && MathF.Abs(j.Angle - j.Before) > .1f * MathF.Abs(j.MotorSpeed) * seconds) Get(j.A).SleepTime = Get(j.B).SleepTime = 0;
            if (j.Reseating)
            {
                // Bodies dragged over the floor load the joint far beyond what it carries in place.
                var state = Joint(i);
                j.Reseating = state.Drift > SeatedError || state.AngularDrift > SeatedError;
                // The correction moves bodies without leaving them any velocity, so they look at rest.
                if (j.Reseating) Get(j.A).SleepTime = Get(j.B).SleepTime = 0;
                continue;
            }
            if (!(j.Force > j.BreakForce) && !(j.Torque > j.BreakTorque)) continue;
            Break(ref j, Tick + 1);
            broke = true;
        }
        if (broke) Relink();
    }

    private static Vector3 DirectionOf(Vector3 d, float length) => length > 1e-6f ? Scale(d, 1 / length) : Vector3.UnitY;

    // The rotation vector, perpendicular to axis A, that carries axis A toward axis B. Opposed axes
    // would give a vanishing error, so past a right angle its length stays at one.
    private static Vector3 AxisError(Vector3 axisA, Vector3 axisB)
    {
        var error = Cross(axisA, axisB);
        if (Dot(axisA, axisB) >= 0) return error;
        float length = Length(error);
        return length > 1e-6f ? Scale(error, 1 / length) : Basis(axisA).T1;
    }

    private static float HingeAngle(in JointData j, in Body a, in Body b, Vector3 axis, float near)
    {
        Vector3 ra = Rotate(a.Rotation, j.LocalReferenceA), rb = Rotate(b.Rotation, j.LocalReferenceB);
        float angle = Atan2(Dot(Cross(ra, rb), axis), Dot(ra, rb));
        return angle + 2 * MathF.PI * MathF.Floor((near - angle) / (2 * MathF.PI) + .5f);
    }

    private static void ApplyAngular(ref Body a, ref Body b, Vector3 impulse)
    {
        if (a.InverseMass > 0) a.AngularVelocity -= a.WorldInverseInertia.Transform(impulse);
        if (b.InverseMass > 0) b.AngularVelocity += b.WorldInverseInertia.Transform(impulse);
    }

    private static void ApplyAxial(ref JointData j, ref Body a, ref Body b, Vector3 ra, Vector3 rb, Vector3 axis, Vector3 hold, float impulse)
    {
        var point = Scale(hold, impulse);
        j.PointImpulse += point;
        ApplyAngular(ref a, ref b, Scale(axis, impulse));
        Apply(ref a, ref b, ra, rb, point);
    }

    private static void WarmStart(ref JointData j, Span<Body> bodies)
    {
        ref var a = ref bodies[j.A];
        ref var b = ref bodies[j.B];
        Vector3 ra = Rotate(a.Rotation, j.LocalAnchorA), rb = Rotate(b.Rotation, j.LocalAnchorB);
        if (j.Kind == RigidJointKind.Hinge)
        {
            var axis = Rotate(a.Rotation, j.LocalAxisA);
            // The axis turned since the impulse was found. Keep only the part that is still perpendicular.
            j.AngularImpulse -= Scale(axis, Dot(axis, j.AngularImpulse));
            ApplyAngular(ref a, ref b, j.AngularImpulse + Scale(axis, j.FrictionImpulse + j.LowerImpulse - j.UpperImpulse + j.DriveImpulse.X));
            Apply(ref a, ref b, ra, rb, j.PointImpulse);
        }
        else if (j.Kind == RigidJointKind.Ball)
        {
            ApplyAngular(ref a, ref b, BallImpulse(j, a, b));
            Apply(ref a, ref b, ra, rb, j.PointImpulse);
        }
        else if (j.Kind == RigidJointKind.Wheel) WarmStartWheel(ref j, ref a, ref b, ra, rb);
        else if (j.Kind is RigidJointKind.Slider or RigidJointKind.Weld or RigidJointKind.Motor) WarmStartHeld(ref j, ref a, ref b, ra, rb);
        else
        {
            var d = b.Center - a.Center + (rb - ra);
            Apply(ref a, ref b, ra, rb, Scale(DirectionOf(d, Length(d)), j.SpringImpulse + j.LowerImpulse - j.UpperImpulse));
        }
    }

    // One-sided constraint. The room is positive while slack, and the speed is the rate at which it grows.
    private float SolveLimit(ref float impulse, float room, float speed, float mass, float inverseH, bool useBias, Softness soft)
    {
        float bias = 0, massScale = 1, impulseScale = 0;
        if (room > 0) bias = room * inverseH;
        else if (useBias)
        {
            bias = MathF.Max(soft.BiasRate * room, -MaxJointCorrection);
            massScale = soft.MassScale;
            impulseScale = soft.ImpulseScale;
        }
        float total = MathF.Max(impulse - mass * massScale * (speed + bias) - impulseScale * impulse, 0);
        float delta = total - impulse;
        impulse = total;
        return delta;
    }

    private Vector3 Correction(Vector3 error, float rate)
    {
        var bias = Scale(error, rate);
        float length = Length(bias);
        return length > MaxJointCorrection ? Scale(bias, MaxJointCorrection / length) : bias;
    }

    private void SolveJoint(ref JointData j, Span<Body> bodies, float h, float inverseH, bool useBias, Softness soft)
    {
        ref var a = ref bodies[j.A];
        ref var b = ref bodies[j.B];
        Vector3 ra = Rotate(a.Rotation, j.LocalAnchorA), rb = Rotate(b.Rotation, j.LocalAnchorB);
        var d = b.Center - a.Center + (rb - ra);
        if (j.Kind == RigidJointKind.Hinge) SolveHinge(ref j, ref a, ref b, ra, rb, d, h, inverseH, useBias, soft);
        else if (j.Kind == RigidJointKind.Ball) SolveBall(ref j, ref a, ref b, ra, rb, d, h, inverseH, useBias, soft);
        else if (j.Kind == RigidJointKind.Wheel) SolveWheel(ref j, ref a, ref b, ra, rb, d, h, inverseH, useBias, soft);
        else if (j.Kind == RigidJointKind.Slider) SolveSlider(ref j, ref a, ref b, ra, rb, d, h, inverseH, useBias, soft);
        else if (j.Kind == RigidJointKind.Weld) SolveWeld(ref j, ref a, ref b, ra, rb, d, useBias, soft);
        else if (j.Kind == RigidJointKind.Motor) SolveMotor(ref j, ref a, ref b, ra, rb, d, h, useBias);
        else
        {
            float length = Length(d);
            var axis = DirectionOf(d, length);
            float mass = InverseOf(EffectiveMass(a, b, ra, rb, axis));
            if (j.Kind == RigidJointKind.Spring)
            {
                var spring = Softness.Make(j.Hertz, j.DampingRatio, h);
                float speed = Dot(axis, RelativeVelocity(a, b, ra, rb));
                float impulse = -mass * spring.MassScale * (speed + spring.BiasRate * (length - j.RestLength)) -
                    spring.ImpulseScale * j.SpringImpulse;
                j.SpringImpulse += impulse;
                Apply(ref a, ref b, ra, rb, Scale(axis, impulse));
                if (j.Lower > 0)
                {
                    speed = Dot(axis, RelativeVelocity(a, b, ra, rb));
                    impulse = SolveLimit(ref j.LowerImpulse, length - j.Lower, speed, mass, inverseH, useBias, soft);
                    Apply(ref a, ref b, ra, rb, Scale(axis, impulse));
                }
            }
            if (float.IsFinite(j.Upper))
            {
                float speed = -Dot(axis, RelativeVelocity(a, b, ra, rb));
                float impulse = SolveLimit(ref j.UpperImpulse, j.Upper - length, speed, mass, inverseH, useBias, soft);
                Apply(ref a, ref b, ra, rb, Scale(axis, -impulse));
            }
            // The relaxed impulse is what this sub-step really applied.
            if (!useBias) j.LinearSum += Scale(axis, j.SpringImpulse + j.LowerImpulse - j.UpperImpulse);
        }
    }

    private void SolveHinge(ref JointData j, ref Body a, ref Body b, Vector3 ra, Vector3 rb, Vector3 d, float h, float inverseH,
        bool useBias, Softness soft)
    {
        var axis = Rotate(a.Rotation, j.LocalAxisA);
        // An impulse about the axis moves the anchors apart, because the bodies turn about their centers.
        // Pair it with the point impulse that prevents that, so a stop sees the inertia about the hinge
        // itself. Solving the two in turn would take many sub-steps and rebound.
        var pointMass = PointMass(a, b, ra, rb).Inverse();
        Vector3 turnA = a.WorldInverseInertia.Transform(axis), turnB = b.WorldInverseInertia.Transform(axis);
        var hold = Scale(pointMass.Transform(Cross(turnB, rb) + Cross(turnA, ra)), -1);
        float axialMass = InverseOf(Dot(axis, turnA + turnB + a.WorldInverseInertia.Transform(Cross(ra, hold)) +
            b.WorldInverseInertia.Transform(Cross(rb, hold))));
        if (j.DriveTorque > 0)
        {
            // Measured from the latest angle, so a drive that crosses a half turn stays continuous.
            float error = HingeAngle(j, a, b, axis, j.Angle) - j.DriveAngle, limit = j.DriveTorque * h;
            var drive = Softness.Make(j.DriveHertz, j.DriveDamping, h);
            float speed = Dot(axis, b.AngularVelocity - a.AngularVelocity);
            float total = j.Motor ? j.DriveImpulse.X - axialMass * (speed - j.MotorSpeed)
                : j.DriveImpulse.X - axialMass * drive.MassScale * (speed + drive.BiasRate * error) - drive.ImpulseScale * j.DriveImpulse.X;
            total = MathF.Max(-limit, MathF.Min(limit, total));
            ApplyAxial(ref j, ref a, ref b, ra, rb, axis, hold, total - j.DriveImpulse.X);
            j.DriveImpulse.X = total;
        }
        if (j.Friction > 0)
        {
            float limit = j.Friction * h;
            float total = j.FrictionImpulse - axialMass * Dot(axis, b.AngularVelocity - a.AngularVelocity);
            total = MathF.Max(-limit, MathF.Min(limit, total));
            ApplyAxial(ref j, ref a, ref b, ra, rb, axis, hold, total - j.FrictionImpulse);
            j.FrictionImpulse = total;
        }
        j.Angle = HingeAngle(j, a, b, axis, j.Angle);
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

        AlignAxle(ref j, ref a, ref b, axis, useBias, soft);

        float massScale = useBias ? soft.MassScale : 1, impulseScale = useBias ? soft.ImpulseScale : 0;
        // Hold the point last, because a separated hinge is the most visible error.
        var velocity = RelativeVelocity(a, b, ra, rb);
        if (useBias) velocity += Correction(d, soft.BiasRate);
        var impulse = Scale(pointMass.Transform(velocity), -massScale) - Scale(j.PointImpulse, impulseScale);
        j.PointImpulse += impulse;
        Apply(ref a, ref b, ra, rb, impulse);
        if (useBias) return;
        j.LinearSum += j.PointImpulse;
        j.AngularSum += j.AngularImpulse + Scale(axis, j.FrictionImpulse + j.LowerImpulse - j.UpperImpulse + j.DriveImpulse.X);
    }

    // Align axis B with an axis given in world space, by a 2×2 block perpendicular to it.
    private void AlignAxle(ref JointData j, ref Body a, ref Body b, Vector3 axis, bool useBias, Softness soft)
    {
        float massScale = useBias ? soft.MassScale : 1, impulseScale = useBias ? soft.ImpulseScale : 0;
        var inertia = a.WorldInverseInertia + b.WorldInverseInertia;
        var (t1, t2) = Basis(axis);
        var spin = b.AngularVelocity - a.AngularVelocity;
        if (useBias) spin += Correction(AxisError(axis, Rotate(b.Rotation, j.LocalAxisB)), soft.BiasRate);
        Vector3 i1 = inertia.Transform(t1), i2 = inertia.Transform(t2);
        float k11 = Dot(t1, i1), k12 = Dot(t1, i2), k22 = Dot(t2, i2);
        float scale = InverseOf(k11 * k22 - k12 * k12) * massScale;
        float s1 = Dot(spin, t1), s2 = Dot(spin, t2);
        var turn = Scale(t1, -scale * (k22 * s1 - k12 * s2)) + Scale(t2, -scale * (k11 * s2 - k12 * s1)) -
            Scale(j.AngularImpulse, impulseScale);
        j.AngularImpulse += turn;
        ApplyAngular(ref a, ref b, turn);
    }

    // Velocity change at the shared point per unit impulse, one column per axis.
    private static Mat3 PointMass(in Body a, in Body b, Vector3 ra, Vector3 rb)
    {
        float m = a.InverseMass + b.InverseMass;
        Vector3 x = Column(a, b, ra, rb, Vector3.UnitX), y = Column(a, b, ra, rb, Vector3.UnitY), z = Column(a, b, ra, rb, Vector3.UnitZ);
        return new(m + x.X, y.X, z.X, x.Y, m + y.Y, z.Y, x.Z, y.Z, m + z.Z);

        static Vector3 Column(in Body a, in Body b, Vector3 ra, Vector3 rb, Vector3 axis) =>
            Cross(a.WorldInverseInertia.Transform(Cross(ra, axis)), ra) + Cross(b.WorldInverseInertia.Transform(Cross(rb, axis)), rb);
    }

    private struct JointData
    {
        public RigidJointKind Kind;
        public int A, B;
        // Anchors are relative to each body's center of mass, in its own frame.
        public Vector3 LocalAnchorA, LocalAnchorB, LocalAxisA, LocalAxisB, LocalReferenceA, LocalReferenceB;
        // Limits are an angle for a hinge and a length otherwise.
        public float Lower, Upper, RestLength, Hertz, DampingRatio, Friction, BreakForce, BreakTorque;
        // A removed joint also counts as broken.
        public bool Collide, Active, Reseating, Removed;
        // DriveTorque works toward MotorSpeed instead of a pose. It is a force on a slider.
        public bool Motor;
        public long BrokenTick;
        public Vector3 PointImpulse, AngularImpulse, LinearSum, AngularSum;
        // A drive pulls body B toward a rotation in body A's frame, or a hinge toward an angle.
        public Quaternion DriveRotation;
        public float DriveAngle, DriveHertz, DriveDamping, DriveTorque;
        // A hinge keeps its drive impulse in X.
        public Vector3 DriveImpulse;
        // A ball joint's cone, in body A's frame. Its swing impulse is SpringImpulse, its twist limits are
        // Lower and Upper, and its friction is AngularImpulse.
        public Vector3 LocalCone;
        public float Swing;
        // A wheel's suspension axis is LocalReferenceA, its axle is LocalAxisA before steering by DriveAngle, its
        // travel limits are Lower and Upper and its brake is Friction. The motor torque is DriveTorque.
        public float Stiffness, Damping, Preload, MotorSpeed;
        public float SpringImpulse, LowerImpulse, UpperImpulse, FrictionImpulse, Angle, Force, Torque;
        // A motor joint's largest force. A slider's position is Angle, and its value before the tick is Before.
        public float MaxForce, Before;
    }
}
