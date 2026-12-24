using System.Numerics;
using Mantis.Core;
using Mantis.TestSupport;
using Xunit;

namespace Mantis.Tests;

// PHYS-04. Wheels and vehicles: traction, braking, suspension travel, contacts, saves and rough ground.
public class VehicleTests
{
    private const float Gravity = 9.81f;

    // The origin of the chassis stands this high above level ground.
    private const float Stand = .67f;

    private static readonly VehicleDesign Truck = new()
    {
        Chassis = [RigidShape.Box(new(.8f, .2f, 1.7f), density: 600), RigidShape.Box(new(.75f, .35f, .8f), new(0, .55f, -.2f), density: 60)],
        Wheels =
        [
            new(new(.85f, -.25f, 1.25f), .42f, Steered: true), new(new(-.85f, -.25f, 1.25f), .42f, Steered: true),
            new(new(.85f, -.25f, -1.25f), .42f, Handbrake: true), new(new(-.85f, -.25f, -1.25f), .42f, Handbrake: true)
        ]
    };

    // A floor through the origin, raised toward +Z by an angle in degrees, with a truck at rest on it. Its friction
    // is the one between tire and ground.
    private static (RigidWorld World, Vehicle Truck) Park(float friction = 1, float slope = 0, VehicleDesign? design = null)
    {
        design ??= Truck;
        var world = new RigidWorld();
        var turn = Quaternion.CreateFromAxisAngle(Vector3.UnitX, -slope * MathF.PI / 180);
        world.Add(RigidMotion.Static, [RigidShape.Box(new(300, 1, 300))], Vector3.Transform(new(0, -1, 0), turn), turn, friction * friction / design.Grip);
        var truck = new Vehicle(world, design, Vector3.Transform(new(0, Stand, 0), turn), turn);
        Run(world, 60);
        return (world, truck);
    }

    private static void Run(RigidWorld world, int ticks)
    {
        for (int i = 0; i < ticks; i++) world.Step();
    }

    private static void Drive(RigidWorld world, Vehicle truck, VehicleInput input, int ticks, Action? each = null)
    {
        for (int i = 0; i < ticks; i++)
        {
            truck.Drive(input);
            world.Step();
            each?.Invoke();
        }
    }

    private static RigidWheelState[] Wheels(Vehicle truck) => [.. Enumerable.Range(0, truck.WheelCount).Select(truck.Wheel)];

    [Fact]
    public void AParkedTruckStandsAsDesignedAndSleeps()
    {
        var (world, truck) = Park();
        Run(world, 60);
        Assert.True(truck.Body.Sleeping);
        Assert.Equal(Stand, truck.Body.Position.Y, .005f);
        Assert.Equal(1, truck.Up.Y, 1e-4f);
        var wheels = Wheels(truck);
        Assert.All(wheels, w => Assert.True(w.Grounded && MathF.Abs(w.Travel) < .005f, w.ToString()));
        float weight = truck.Mass * Gravity;
        Assert.InRange(wheels.Sum(w => w.Load), .995f * weight, 1.005f * weight);
        // The same controls leave it asleep. Others wake it.
        truck.Drive(new(Brake: 1));
        world.Step();
        truck.Drive(new(Brake: 1));
        Run(world, 60);
        Assert.True(truck.Body.Sleeping);
        truck.Drive(new(1));
        world.Step();
        Assert.False(truck.Body.Sleeping);
    }

    [Fact]
    public void TheEngineAcceleratesAsDesignedUntilTheTiresSlip()
    {
        // With grip, the wheels roll, apart from a chirp as the front lifts, and the truck gains the design's 6 units/s in a second.
        var (world, truck) = Park();
        float slip = 0;
        Drive(world, truck, new(1), 60, () => slip = MathF.Max(slip, Wheels(truck).Max(w => w.Slip)));
        Assert.InRange(truck.Speed, 5.6f, 6);
        Assert.InRange(slip, 0, .3f);
        // Traction moves the truck and turns the wheels, which take a part of it.
        float pull = Wheels(truck).Sum(w => Vector3.Dot(w.Traction, truck.Forward));
        Assert.InRange(pull / truck.Mass, 5.5f, 6);
        Drive(world, truck, new(1), 440);
        Assert.InRange(truck.Speed, Truck.TopSpeed - .3f, Truck.TopSpeed + .1f);

        // On ice, friction alone limits it, and every wheel spins.
        (world, truck) = Park(friction: .1f);
        Drive(world, truck, new(1), 120);
        Assert.InRange(truck.Speed, .95f * .1f * Gravity * 2, 1.05f * .1f * Gravity * 2);
        Assert.All(Wheels(truck), w =>
        {
            Assert.True(w.Slip > 5, w.ToString());
            Assert.InRange(w.Traction.Length(), .97f * .1f * w.Load, 1.03f * .1f * w.Load);
        });
    }

    [Theory]
    //          friction  deceleration
    [InlineData(1.2f,     10)]             // The brakes decide.
    [InlineData(.3f,      .3f * Gravity)]  // The tires decide.
    public void BrakingDistanceFollowsFromTheWeakerOfBrakesAndTires(float friction, float deceleration)
    {
        var (world, truck) = Park(friction);
        while (truck.Speed < 15) Drive(world, truck, new(friction < 1 ? .4f : 1), 1);
        float speed = truck.Speed, from = truck.Body.Position.Z, ideal = speed * speed / (2 * deceleration);
        for (int i = 0; i < 600 && truck.Speed > .05f; i++) Drive(world, truck, new(Brake: 1), 1);
        Assert.InRange(truck.Body.Position.Z - from, .93f * ideal, 1.05f * ideal);
        Assert.InRange(truck.Forward.Z, .99f, 1);
        Drive(world, truck, new(Brake: 1), 90);
        Assert.True(truck.Body.Sleeping);
    }

    [Fact]
    public void ReverseBrakesFirstAndTheHandbrakeLocksItsWheels()
    {
        var (world, truck) = Park(1.2f);
        Drive(world, truck, new(1), 90);
        Drive(world, truck, new(-1), 20);
        Assert.InRange(truck.Speed, 3, 6);
        Drive(world, truck, new(-1), 240);
        Assert.InRange(truck.Speed, -Truck.ReverseSpeed - .1f, -Truck.ReverseSpeed + .2f);

        Drive(world, truck, new(1), 180);
        Drive(world, truck, new(Handbrake: true), 10);
        var wheels = Wheels(truck);
        Assert.True(wheels[0].Spin > 10 && wheels[1].Spin > 10);
        Assert.InRange(wheels[2].Spin, -.1f, .1f);
        Assert.InRange(wheels[3].Spin, -.1f, .1f);
        Assert.True(wheels[2].Slip > 5);
    }

    [Fact]
    public void HillsAreHeldAndClimbedWithinFriction()
    {
        // The tangent of the slope is the friction it takes. Parked on 0.58, the truck does not creep and sleeps.
        var (world, truck) = Park(friction: .8f, slope: 30);
        var from = truck.Body.Position;
        Run(world, 600);
        Assert.InRange(Vector3.Distance(from, truck.Body.Position), 0, .02f);
        Assert.True(truck.Body.Sleeping);
        // It slides down where the slope beats the tires.
        (world, truck) = Park(friction: .5f, slope: 30);
        from = truck.Body.Position;
        Run(world, 120);
        Assert.True(Vector3.Distance(from, truck.Body.Position) > 1);

        (world, truck) = Park(slope: 20);
        Drive(world, truck, new(1), 120);
        float expected = (6 - Gravity * MathF.Sin(20 * MathF.PI / 180)) * 2;
        Assert.InRange(truck.Speed, .88f * expected, expected);
    }

    [Fact]
    public void SteeringTurnsBothWaysAboutTheRearAxle()
    {
        foreach (int side in (int[])[-1, 1])
        {
            var (world, truck) = Park();
            float steer = side * .5f;
            Drive(world, truck, new(.1f, steer), 120);
            // The curve that the design asks for. Right is -X while facing +Z.
            float radius = 2.5f / MathF.Tan(.5f * Truck.MaxSteer);
            for (int i = 0; i < 60; i++)
            {
                var axle = truck.Body.Position - truck.Forward * 1.25f;
                var before = new Vector3(axle.X, 0, axle.Z);
                float heading = MathF.Atan2(truck.Forward.X, truck.Forward.Z);
                Drive(world, truck, new(.1f, steer), 10);
                axle = truck.Body.Position - truck.Forward * 1.25f;
                float turned = MathF.IEEERemainder(MathF.Atan2(truck.Forward.X, truck.Forward.Z) - heading, 2 * MathF.PI);
                Assert.Equal(-side, MathF.Sign(turned));
                if (truck.Speed > 5) break;
                Assert.InRange(Vector3.Distance(before, new(axle.X, 0, axle.Z)) / MathF.Abs(turned), .93f * radius, 1.07f * radius);
            }
            // The inner wheel turns farther than the outer one.
            var (left, right) = (truck.Wheel(0), truck.Wheel(1));
            Assert.True(side > 0 ? right.Steer < left.Steer && left.Steer < 0 : left.Steer > right.Steer && right.Steer > 0);
        }
    }

    [Fact]
    public void FullSteeringAtSpeedKeepsTheTruckUpright()
    {
        var (world, truck) = Park();
        Drive(world, truck, new(1), 480);
        Assert.True(truck.Speed > 20);
        float lean = 1, most = 0;
        Drive(world, truck, new(1, 1), 300, () =>
        {
            lean = MathF.Min(lean, truck.Up.Y);
            most = MathF.Max(most, MathF.Abs(truck.Body.AngularVelocity.Y * truck.Speed));
        });
        Assert.InRange(lean, .98f, 1);
        Assert.InRange(most, .85f * Truck.Cornering, 1.25f * Truck.Cornering);
    }

    [Fact]
    public void SpringsBobAtTheirFrequencyAndStopAtTheirTravel()
    {
        var soft = Truck with { SuspensionHertz = 1.5f, SuspensionDamping = .1f };
        var (world, truck) = Park(design: soft);
        // A push down. Then count the ticks between passes through the resting height.
        world.ApplyImpulse(truck.Chassis, new(0, -.6f * truck.Mass, 0));
        var passes = new List<int>();
        float before = 0;
        for (int i = 0; i < 180; i++)
        {
            world.Step();
            float offset = truck.Body.Position.Y - Stand;
            if (i > 0 && offset < 0 != before < 0) passes.Add(i);
            before = offset;
        }
        float period = (passes[4] - passes[0]) / 2f / 60;
        Assert.InRange(1 / period, 1.4f, 1.6f);

        // A drop from two units uses the whole travel, but never more than a little beyond the stops.
        // Hanging free, a spring of 1.4 Hz would reach 0.127 down.
        var stiff = Truck with { Droop = .1f };
        (world, truck) = Park(design: stiff);
        truck.Place(new(0, Stand + 2, 0), Quaternion.Identity);
        float lowest = 0, highest = 0, drift = 0;
        for (int i = 0; i < 240; i++)
        {
            world.Step();
            foreach (var wheel in Wheels(truck)) (lowest, highest) = (MathF.Min(lowest, wheel.Travel), MathF.Max(highest, wheel.Travel));
            for (int w = 0; w < 4; w++) drift = MathF.Max(drift, world.Joint(truck.WheelJoint(w)).Drift);
            if (i == 20) Assert.All(Wheels(truck), w => Assert.True(!w.Grounded && w.Load == 0 && w.Travel < -.05f));
        }
        Assert.InRange(lowest, -stiff.Droop - .01f, -.95f * stiff.Droop);
        Assert.InRange(highest, .9f * Truck.Bump, Truck.Bump + .05f);
        Assert.InRange(drift, 0, .05f);
        Assert.Equal(Stand, truck.Body.Position.Y, .01f);
        Assert.True(truck.Body.Sleeping);
    }

    [Fact]
    public void OneWheelOnAKerbLeavesTheOthersOnTheGround()
    {
        var (world, truck) = Park();
        world.Add(RigidMotion.Static, [RigidShape.Box(new(.4f, .075f, 4))], new(.95f, .075f, 6.5f));
        // Only the front left wheel climbs it.
        while (truck.Body.Position.Z < 2.2f) Drive(world, truck, new(.3f), 1);
        Drive(world, truck, new(Brake: 1), 120);
        var wheels = Wheels(truck);
        Assert.All(wheels, w => Assert.True(w.Grounded && w.Load > .1f * truck.Mass * Gravity / 4));
        // It rises into the body with the wheel across from it, and the other two reach down.
        Assert.True(wheels[0].Travel > .02f && wheels[3].Travel > .02f && wheels[1].Travel < -.02f && wheels[2].Travel < -.02f);
        Assert.InRange(truck.Up.Y, .99f, .9999f);
    }

    [Fact]
    public void TheBodyPushesCratesAndStopsAtAWall()
    {
        var (world, truck) = Park();
        int crate = world.Add(RigidMotion.Dynamic, [RigidShape.Box(new(.5f), density: 100)], new(0, .5f, 5));
        int wall = world.Add(RigidMotion.Static, [RigidShape.Box(new(5, 2, .1f))], new(0, 2, 40));
        bool pushed = false, hit = false;
        float farthest = 0, drift = 0;
        Drive(world, truck, new(1), 420, () =>
        {
            for (int i = 0; i < world.ContactCount; i++)
            {
                var c = world.Contact(i);
                if (!(c.Impulse > 0)) continue;
                pushed |= c.BodyA == truck.Chassis && c.BodyB == crate;
                hit |= c.BodyB == wall || c.BodyA == wall;
            }
            farthest = MathF.Max(farthest, truck.Body.Position.Z + 1.7f);
            for (int w = 0; w < 4; w++) drift = MathF.Max(drift, world.Joint(truck.WheelJoint(w)).Drift);
        });
        Assert.True(pushed && hit);
        Assert.InRange(world[crate].Position.Z, 35, 40);
        Assert.InRange(farthest, 36, 40.1f);
        Assert.InRange(drift, 0, .15f);
    }

    [Fact]
    public void WheelsPushOffFromTheBodyTheyStandOn()
    {
        // A truck that drives off a heavy sled on ice pushes it the other way, and the wheels name what they touch.
        var world = new RigidWorld { LinearDamping = 0 };
        world.Add(RigidMotion.Static, [RigidShape.Box(new(100, 1, 100))], new(0, -1, 0), friction: 0);
        int sled = world.Add(RigidMotion.Dynamic, [RigidShape.Box(new(2, .25f, 8), density: 300)], new(0, .25f, 0), friction: 1.2f);
        var truck = new Vehicle(world, Truck, new(0, .5f + Stand, 0));
        Run(world, 60);
        Drive(world, truck, new(.5f), 60);
        Assert.All(Wheels(truck), w => Assert.Equal(sled, w.Ground));
        float momentum = world[sled].Velocity.Z * world[sled].Mass + truck.Speed * truck.Mass;
        Assert.True(truck.Speed > .5f && world[sled].Velocity.Z < -.1f);
        Assert.InRange(momentum / (truck.Speed * truck.Mass), -.05f, .05f);
    }

    [Fact]
    public void ATornOffWheelRollsAwayAndCanBeRepaired()
    {
        var (world, truck) = Park();
        Drive(world, truck, new(.5f), 120);
        world.BreakJoint(truck.WheelJoint(1));
        Assert.False(truck.Attached(1));
        Drive(world, truck, new(.5f, .2f), 240);
        var mount = truck.Body.Position + Vector3.Transform(Truck.Wheels[1].Position, truck.Body.Orientation);
        Assert.True(Vector3.Distance(world[truck.WheelBody(1)].Position, mount) > .4f);
        Assert.True(truck.Up.Y < .9999f);
        Drive(world, truck, new(Brake: 1), 180);
        // The mechanic brings the wheel and hangs it in its place.
        world.SetPose(truck.WheelBody(1), truck.Body.Position + Vector3.Transform(Truck.Wheels[1].Position, truck.Body.Orientation), truck.Body.Orientation);
        world.SetVelocity(truck.WheelBody(1), Vector3.Zero);
        world.RepairJoint(truck.WheelJoint(1));
        Drive(world, truck, new(Brake: 1), 240);
        Assert.True(truck.Attached(1) && truck.Wheel(1).Grounded);
        Assert.Equal(Stand, truck.Body.Position.Y, .02f);

        // A weak axle breaks by itself in a fall that a strong one survives.
        foreach (float strength in (float[])[2e4f, float.PositiveInfinity])
        {
            (world, truck) = Park(design: Truck with { BreakForce = strength });
            truck.Place(new(0, 6, 0), Quaternion.Identity);
            Run(world, 180);
            Assert.Equal(float.IsInfinity(strength), Enumerable.Range(0, 4).All(truck.Attached));
        }
    }

    // Full throttle over hills with bumps up to the height of a wheel, steering back and forth.
    [Theory]
    [InlineData(1, .5f)]
    [InlineData(2, .5f)]
    [InlineData(3, 1)]
    [InlineData(4, 1)]
    [InlineData(5, .25f)]
    public void RoughGroundNeverSwallowsOrTearsTheTruck(int seed, float cell)
    {
        var noise = new TerrainNoise((ulong)seed, 0, new TerrainLayer(40, 6, 3), new TerrainLayer(5, .8f, 2));
        var terrain = new Terrain((x, z) => noise.Height(x, z), cell, capacity: 2048);
        var world = new RigidWorld();
        world.AddTerrain(terrain, .9f);
        var truck = new Vehicle(world, Truck, new(0, terrain.Height(0, 0) + 1.5f, 0));
        float drift = 0, clearance = 1, travel = 0;
        for (int i = 0; i < 1200; i++)
        {
            if (i % 30 == 0) terrain.Stream(new(truck.Body.Position.X, truck.Body.Position.Z), 30);
            truck.Drive(new(1, i / 120 % 2 == 0 ? .3f : -.3f));
            world.Step();
            for (int w = 0; w < 4; w++)
            {
                drift = MathF.Max(drift, world.Joint(truck.WheelJoint(w)).Drift);
                travel = MathF.Max(travel, truck.Wheel(w).Travel);
                var hub = world[truck.WheelBody(w)].Position;
                clearance = MathF.Min(clearance, hub.Y - terrain.Height(hub.X, hub.Z));
            }
            var body = truck.Body.Position;
            Assert.True(body.Y > terrain.Height(body.X, body.Z), $"The chassis sank at tick {i}.");
        }
        Assert.InRange(clearance, .7f * .42f, 1);
        Assert.InRange(drift, 0, .2f);
        Assert.InRange(travel, 0, Truck.Bump + .1f);
    }

    [Theory]
    [InlineData(45)]
    [InlineData(300)]
    [InlineData(700)]
    [InlineData(1000)]
    public void ASaveContinuesInANewWorld(int tick)
    {
        var run = RigidStress.Create("trail");
        while (run.Tick < tick) run.Step();
        var save = run.World.Save();
        var copy = RigidStress.Resume("trail", tick, save);
        Assert.Equal(save, copy.World.Save());
        int joint = 0;
        // The readings of the latest tick come back too, so an instrument does not flicker after a rewind.
        Assert.Equal(run.World.Wheel(joint), copy.World.Wheel(joint));
        for (int i = 0; i < 240; i++)
        {
            run.Step();
            copy.Step();
            Assert.Equal(run.World.Digest(), copy.World.Digest());
        }
    }

    [Fact]
    public void SavesFromBeforeWheelsStillLoad()
    {
        // Two hinged balls at tick 15, saved by version 4 of the format.
        const string save = "TVJXNAMAAAApJG8xTctyFw8AAAAAAAAAAAAAAMP1HMEAAAAAAQAAAAEAAAABAAAAAgAAAAAAAAAAEL84AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAACAPwAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAIAAADpPVA+nfP/PgAAAAAAAAAAAAAAADPOhb36c38/1FQuP//v/7sAAAAAAAAAAAAAAADohq6/AAAAAAAAAAAAAAAAAAAAAgAAAPvbnz+CPEI/AAAAAAAAAAAAAAAAh7mSvZlXfz84kY0/OyPcvwAAAAAAAAAAAAAAAK+b9r8AAAAAAAAAAAAAAAAAAAEAAAAAAAAAAQAAAAIAAAAAAAA/zMxMPgAAAAAAAAC/zMxMvgAAAAAAAAAAAAAAAAAAgD8AAAAAAAAAAAAAgD8AAAAAAACAPwAAAAAAAAAAAACAPwAAAAAAAID/AACAfwAAAAAAAAAAAAAAAM3MzD0AAIB/AACAfwD//////////wDHvlO58TxKOgAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAPdNo56jFPvNNmRD7NzMw9AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAABAAAAAQAAAAAAAAAAAACAAAAAAAEAAAAAAAAAAQAAAAAAAAAAAIA/AAAAAAAAAAAAAAAAAACAvwAAgL8AAAAAAAAAAJqZGT8AAAAACtejPGautT38s/87AAAAAECvRD4AED+4AAAAAAAAAAAI+v++AAAAAAAQv7jRJJQ8AAAAAB1QlbryqVp8o4SJlA==";
        var world = new RigidWorld();
        world.AddTerrain(new Terrain((_, _) => 0));
        world.Add(RigidMotion.Dynamic, [RigidShape.Sphere(.5f)], new(0, .6f, 0));
        world.Add(RigidMotion.Dynamic, [RigidShape.Sphere(.2f)], new(1, 1, 0));
        world.Restore(Convert.FromBase64String(save));
        Assert.Equal((15L, 1), (world.Tick, world.JointCount));
        Run(world, 60);
        Assert.Equal(513029167377013478UL, world.Digest());
    }

    [Fact]
    public void OtherLayoutsStandAndDrive()
    {
        // A six-wheeler with its load at the back, and a cart that steers with both axles.
        var six = Truck with
        {
            Wheels = [.. Truck.Wheels, new(new(.85f, -.25f, -.2f), .42f), new(new(-.85f, -.25f, -.2f), .42f)],
            Chassis = [.. Truck.Chassis, RigidShape.Box(new(.6f, .2f, .4f), new(0, .4f, -1), density: 400)]
        };
        var cart = Truck with { Wheels = [.. Truck.Wheels.Select(w => w with { Steered = true })] };
        foreach (var design in (VehicleDesign[])[six, cart])
        {
            var (world, truck) = Park(design: design);
            Run(world, 60);
            Assert.Equal(Stand, truck.Body.Position.Y, .01f);
            Assert.Equal(1, truck.Up.Y, 1e-3f);
            Drive(world, truck, new(.5f, .5f), 180);
            Assert.True(truck.Speed > 3 && truck.Body.Position.X < -.5f);
        }
    }

    [Fact]
    public void InvalidVehiclesAreRejected()
    {
        var world = new RigidWorld();
        Assert.Throws<ArgumentException>(() => new Vehicle(world, Truck with { Wheels = [] }, default));
        Assert.Throws<ArgumentException>(() => new Vehicle(world, Truck with { TopSpeed = 0 }, default));
        Assert.Throws<ArgumentException>(() => new Vehicle(world, Truck with { MaxSteer = 2 }, default));
        Assert.Equal(0, world.Count);
        var truck = new Vehicle(world, Truck, default);
        Assert.Throws<ArgumentException>(() => truck.Drive(new(float.NaN)));
        Assert.Throws<ArgumentException>(() => world.AddWheel(truck.Chassis, truck.WheelBody(0), Vector3.UnitX, Vector3.UnitX, 1, 1, 1, 1, 1));
        Assert.Throws<ArgumentOutOfRangeException>(() => world.DriveWheel(truck.WheelJoint(0), 0, -1, 0));
        int rope = world.AddRope(truck.Chassis, truck.WheelBody(0), Vector3.Zero, Vector3.UnitY);
        Assert.Throws<ArgumentException>(() => world.Wheel(rope));
    }
}
