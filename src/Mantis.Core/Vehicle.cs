using System.Numerics;
using static Mantis.Core.RigidMath;

namespace Mantis.Core;

/// <summary>
/// One wheel of a <see cref="VehicleDesign"/>. The position is the hub in the chassis frame while the vehicle stands on
/// level ground. A handbrake locks only the wheels that have it.
/// </summary>
public readonly record struct VehicleWheel(Vector3 Position, float Radius, bool Steered = false, bool Driven = true, bool Handbrake = false)
{
    /// <summary>
    /// Width of the tread, which sets the width of its ruts in <see cref="LooseGround"/>. Zero presses with the round shape of a sphere.
    /// </summary>
    public float Width { get; init; }
}

/// <summary>
/// The controls of one tick. Throttle runs from full reverse at -1 to full forward at 1, and brakes first while the
/// vehicle rolls the other way. Steer runs from -1 for full left to 1 for full right. Brake runs from 0 to 1.
/// </summary>
public readonly record struct VehicleInput(float Throttle = 0, float Steer = 0, float Brake = 0, bool Handbrake = false);

/// <summary>
/// The shape and tuning of a wheeled vehicle that faces +Z with Y up. Rates are accelerations and frequencies, so they mean the same for a
/// cart and a truck. The ground's friction still limits what the wheels can do with them.
/// </summary>
public sealed record VehicleDesign
{
    /// <summary>The body without its wheels. A dense, low shape keeps the vehicle from rolling over.</summary>
    public required IReadOnlyList<RigidShape> Chassis { get; init; }

    public required IReadOnlyList<VehicleWheel> Wheels { get; init; }

    /// <summary>The mass of one wheel. Zero makes it a fiftieth of the chassis.</summary>
    public float WheelMass { get; init; }

    /// <summary>Friction of the tires. A contact uses the root of its product with the friction of the ground.</summary>
    public float Grip { get; init; } = 1.4f;

    /// <summary>
    /// How fast the vehicle bobs on its springs, in hertz. A road car has about 1.2 and a race car 3. Softer springs
    /// reach farther: a wheel in the air hangs g / (2π · hertz)² below its place, unless <see cref="Droop"/> stops it.
    /// </summary>
    public float SuspensionHertz { get; init; } = 1.4f;

    public float SuspensionDamping { get; init; } = .45f;

    /// <summary>How far a wheel can rise from its place before the suspension hits its stop.</summary>
    public float Bump { get; init; } = .2f;

    /// <summary>The farthest a wheel can hang below its place.</summary>
    public float Droop { get; init; } = .2f;

    /// <summary>Speed-up at full throttle in units/s², up to a third of the top speed. The engine then has constant power.</summary>
    public float Acceleration { get; init; } = 6;

    public float TopSpeed { get; init; } = 25;

    public float ReverseSpeed { get; init; } = 6;

    /// <summary>Slow-down at full brake in units/s², shared by the wheels according to their load.</summary>
    public float Braking { get; init; } = 10;

    /// <summary>Slow-down without throttle in units/s².</summary>
    public float Coasting { get; init; } = .4f;

    /// <summary>The largest steering angle in radians, for a wheel in the middle of the vehicle.</summary>
    public float MaxSteer { get; init; } = .6f;

    /// <summary>How fast the wheels turn while steering, in radians per second.</summary>
    public float SteerSpeed { get; init; } = 2.5f;

    /// <summary>
    /// The sideways acceleration that steering may ask for, in units/s². The faster the vehicle, the less the wheels
    /// turn. Infinity turns this off.
    /// </summary>
    public float Cornering { get; init; } = 7;

    /// <summary>The force and the torque that tear a wheel off.</summary>
    public float BreakForce { get; init; } = float.PositiveInfinity;

    public float BreakTorque { get; init; } = float.PositiveInfinity;
}

/// <summary>
/// A vehicle in a <see cref="RigidWorld"/>: a chassis, one spherical body per wheel and a wheel joint for each. Call
/// <see cref="Drive"/> before every step. All state lives in the world, so a save of the world covers the vehicle. After a
/// restore into a new world, build the same vehicle first.
/// </summary>
public sealed class Vehicle
{
    private readonly RigidWorld _world;
    private readonly int[] _bodies, _joints;
    private readonly float[] _share;
    private readonly float _mass, _baseline, _middle;
    private readonly int _driven;

    /// <param name="position">Where the origin of the chassis stands.</param>
    public Vehicle(RigidWorld world, VehicleDesign design, Vector3 position, Quaternion? orientation = null)
    {
        ArgumentNullException.ThrowIfNull(world);
        ArgumentNullException.ThrowIfNull(design);
        Check(design);
        (_world, Design) = (world, design);
        Chassis = world.Add(RigidMotion.Dynamic, [.. design.Chassis], position, orientation);
        var chassis = world[Chassis];
        float mass = design.WheelMass > 0 ? design.WheelMass : chassis.Mass / 50;
        int count = design.Wheels.Count;
        _mass = chassis.Mass + count * mass;
        _bodies = new int[count];
        _joints = new int[count];
        var center = Rotate(Conjugate(chassis.Orientation), chassis.CenterOfMass - position);
        _share = Loads(design.Wheels, center);
        Vector3 up = Rotate(chassis.Orientation, Vector3.UnitY), axle = Rotate(chassis.Orientation, Vector3.UnitX);
        float weight = chassis.Mass * Length(world.Gravity), omega = 2 * MathF.PI * design.SuspensionHertz;
        for (int i = 0; i < count; i++)
        {
            var wheel = design.Wheels[i];
            float density = mass / (4f / 3 * MathF.PI * wheel.Radius * wheel.Radius * wheel.Radius);
            _bodies[i] = world.Add(RigidMotion.Dynamic, [RigidShape.Sphere(wheel.Radius, density: density)],
                position + Rotate(chassis.Orientation, wheel.Position), chassis.Orientation, design.Grip);
            if (wheel.Width > 0) world.SetTread(_bodies[i], wheel.Width);
            // Each spring is as stiff as its load asks for, so the vehicle stands level.
            float carried = _share[i] * chassis.Mass;
            _joints[i] = world.AddWheel(Chassis, _bodies[i], axle, up, carried * omega * omega, 2 * design.SuspensionDamping * carried * omega,
                _share[i] * weight, design.Droop, design.Bump, design.BreakForce, design.BreakTorque);
            if (wheel.Driven) _driven++;
        }
        // Steered wheels turn about a point beside the ones that are not steered.
        float fixedZ = 0, steeredZ = 0;
        int steered = 0;
        foreach (var wheel in design.Wheels)
            if (wheel.Steered) (steeredZ, steered) = (steeredZ + wheel.Position.Z, steered + 1);
            else fixedZ += wheel.Position.Z;
        _middle = steered == count ? center.Z : fixedZ / (count - steered);
        _baseline = steered == 0 ? 0 : steered == count ? HalfLength(design.Wheels, _middle) : MathF.Abs(steeredZ / steered - _middle);
        // The brakes hold a new vehicle until the first call to Drive.
        for (int i = 0; i < count; i++) world.DriveWheel(_joints[i], 0, 0, BrakeTorque(i, 1));
    }

    public VehicleDesign Design { get; }

    /// <summary>The body id of the chassis.</summary>
    public int Chassis { get; }

    public int WheelCount => _bodies.Length;

    /// <summary>The chassis and the wheels together.</summary>
    public float Mass => _mass;

    /// <summary>The joint id of a wheel, for <see cref="RigidWorld.Joint"/>, <see cref="RigidWorld.BreakJoint"/> or a repair.</summary>
    public int WheelJoint(int wheel) => _joints[wheel];

    /// <summary>The body id of a wheel. Its X axis is the axle.</summary>
    public int WheelBody(int wheel) => _bodies[wheel];

    public RigidWheelState Wheel(int wheel) => _world.Wheel(_joints[wheel]);

    public bool Attached(int wheel) => !_world.Joint(_joints[wheel]).Broken;

    public RigidBodyState Body => _world[Chassis];

    public Vector3 Forward => Rotate(Body.Orientation, Vector3.UnitZ);

    public Vector3 Up => Rotate(Body.Orientation, Vector3.UnitY);

    /// <summary>Speed along the vehicle, negative in reverse.</summary>
    public float Speed => Dot(Forward, Body.Velocity);

    /// <summary>Set the controls for the next steps. A torn-off wheel gets none.</summary>
    public void Drive(VehicleInput input)
    {
        if (!float.IsFinite(input.Throttle) || !float.IsFinite(input.Steer) || !float.IsFinite(input.Brake)) throw new ArgumentException("Expected finite controls.");
        float throttle = Math.Clamp(input.Throttle, -1, 1), brake = Math.Clamp(input.Brake, 0, 1), speed = Speed;
        if (throttle * speed < 0 && MathF.Abs(speed) > 1)
        {
            brake = MathF.Max(brake, MathF.Abs(throttle));
            throttle = 0;
        }
        float top = throttle < 0 ? -Design.ReverseSpeed : Design.TopSpeed;
        float full = MathF.Abs(top) / 3, force = MathF.Abs(throttle) * Design.Acceleration * _mass / Math.Max(1, _driven);
        if (MathF.Abs(speed) > full) force *= full / MathF.Abs(speed);
        // The pedal wins over the engine.
        if (brake > 0) force = 0;

        Span<float> brakes = stackalloc float[_joints.Length];
        ShareBrakes(brakes, brake, speed);
        float curve = Curve(-Math.Clamp(input.Steer, -1, 1), speed);
        for (int i = 0; i < _joints.Length; i++)
        {
            if (!Attached(i)) continue;
            var wheel = Design.Wheels[i];
            float torque = wheel.Driven ? force * wheel.Radius : 0;
            float stop = MathF.Max(brakes[i], throttle == 0 ? _share[i] * Design.Coasting * _mass * wheel.Radius : 0);
            // Enough to lock the wheel on any ground it can grip.
            if (input.Handbrake && wheel.Handbrake) (torque, stop) = (0, 4 * Design.Grip * _share[i] * _mass * Length(_world.Gravity) * wheel.Radius);
            float steer = 0;
            if (wheel.Steered)
            {
                // Every wheel is square to the line from the point that the vehicle turns about.
                float ahead = (wheel.Position.Z - _middle) * curve, beside = 1 - wheel.Position.X * curve;
                steer = Atan2(ahead, MathF.Max(beside, .01f));
                float now = _world.Joint(_joints[i]).Angle, most = Design.SteerSpeed * Physics3D.TickSeconds;
                steer = now + Math.Clamp(steer - now, -most, most);
            }
            _world.DriveWheel(_joints[i], top / wheel.Radius, torque, stop, steer);
        }
    }

    /// <summary>Put the whole vehicle somewhere else, at rest and with straight wheels. Torn-off wheels stay where they are.</summary>
    public void Place(Vector3 position, Quaternion orientation)
    {
        _world.SetPose(Chassis, position, orientation);
        _world.SetVelocity(Chassis, Vector3.Zero);
        orientation = Body.Orientation;
        for (int i = 0; i < _bodies.Length; i++)
        {
            if (!Attached(i)) continue;
            _world.DriveWheel(_joints[i], 0, 0, BrakeTorque(i, 1));
            _world.SetPose(_bodies[i], position + Rotate(orientation, Design.Wheels[i].Position), orientation);
            _world.SetVelocity(_bodies[i], Vector3.Zero);
        }
    }

    // Braking shifts the weight forward. Follow it, or the rear wheels would lock and the vehicle would spin around. A
    // parked vehicle keeps its brakes constant, so it can sleep.
    private void ShareBrakes(Span<float> torques, float brake, float speed)
    {
        float total = 0;
        if (brake > 0 && MathF.Abs(speed) > 1)
            for (int i = 0; i < torques.Length; i++)
                if (Attached(i)) total += torques[i] = Wheel(i).Load;
        for (int i = 0; i < torques.Length; i++)
            torques[i] = total > 0 ? brake * torques[i] / total * Design.Braking * _mass * Design.Wheels[i].Radius : BrakeTorque(i, brake);
    }

    private float BrakeTorque(int wheel, float brake) => brake * _share[wheel] * Design.Braking * _mass * Design.Wheels[wheel].Radius;

    // One over the radius of the turn, positive to the left.
    private float Curve(float steer, float speed)
    {
        if (_baseline == 0) return 0;
        var turn = Turn(Vector3.UnitY, steer * Design.MaxSteer);
        // The tangent of an angle, from the quaternion that turns by it.
        float curve = 2 * turn.Y * turn.W / (1 - 2 * turn.Y * turn.Y) / _baseline;
        float most = Design.Cornering / MathF.Max(speed * speed, 1e-3f);
        return Math.Clamp(curve, -most, most);
    }

    private static float HalfLength(IReadOnlyList<VehicleWheel> wheels, float middle)
    {
        float most = 0;
        foreach (var wheel in wheels) most = MathF.Max(most, MathF.Abs(wheel.Position.Z - middle));
        return most;
    }

    // The part of the weight on each wheel while the vehicle stands level. Of all loads in balance it is the most even one.
    private static float[] Loads(IReadOnlyList<VehicleWheel> wheels, Vector3 center)
    {
        var sum = Mat3.Zero;
        foreach (var wheel in wheels)
        {
            var arm = new Vector3(1, wheel.Position.X - center.X, wheel.Position.Z - center.Z);
            sum += Mat3.Outer(arm, arm);
        }
        var shares = new float[wheels.Count];
        var solution = sum.Inverse().Transform(Vector3.UnitX);
        bool balanced = true;
        for (int i = 0; i < shares.Length; i++)
        {
            shares[i] = Dot(solution, new(1, wheels[i].Position.X - center.X, wheels[i].Position.Z - center.Z));
            balanced &= shares[i] > .01f;
        }
        // Fewer than three wheels, or a center of mass outside of them.
        if (!balanced) Array.Fill(shares, 1f / shares.Length);
        return shares;
    }

    private static void Check(VehicleDesign d)
    {
        if (d.Chassis is not { Count: > 0 }) throw new ArgumentException("A vehicle needs a chassis.", nameof(d));
        if (d.Wheels is not { Count: > 0 }) throw new ArgumentException("A vehicle needs wheels.", nameof(d));
        foreach (var wheel in d.Wheels)
            if (!Physics3D.Finite(wheel.Position) || !(wheel.Radius > 0) || !float.IsFinite(wheel.Radius) || !(wheel.Width >= 0 && wheel.Width <= 2 * wheel.Radius))
                throw new ArgumentException("Expected finite wheels with a radius, and no tread wider than its wheel is high.", nameof(d));
        foreach (float value in (ReadOnlySpan<float>)[d.WheelMass, d.Grip, d.SuspensionDamping, d.Bump, d.Droop, d.Acceleration, d.ReverseSpeed, d.Braking, d.Coasting])
            if (!float.IsFinite(value) || value < 0) throw new ArgumentException("Expected finite tuning values that are not negative.", nameof(d));
        if (!(d.SuspensionHertz > 0) || !float.IsFinite(d.SuspensionHertz) || !(d.TopSpeed > 0) || !float.IsFinite(d.TopSpeed) || !(d.SteerSpeed > 0) || !(d.Cornering > 0))
            throw new ArgumentException("The spring frequency, top speed and steering rates must be positive.", nameof(d));
        if (!(d.MaxSteer is >= 0 and < 1.5f)) throw new ArgumentException("The steering angle must stay below a quarter turn.", nameof(d));
    }
}
