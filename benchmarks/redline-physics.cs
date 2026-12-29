#!/usr/bin/env dotnet
// From the repository root, set DOTNET_TieredCompilation=0 and run
// dotnet run -c Release benchmarks/redline-physics.cs
// To compare with a checkout before Casual, copy this file there and add
// -p:DefineConstants=SIMULATION_ONLY to both runs. No renderer or asset loads.
#:project ../src/Mantis.Game/Mantis.Game.csproj
#:property PublishAot=false
#:include ../samples/Redline/*.cs
using System.Diagnostics;
using System.Numerics;
using System.Text.Json.Nodes;
using Mantis.Game;
using Mantis.Rendering;

namespace MantisProject;

public sealed partial class ProjectGame
{
    public static void Main()
    {
        for (int stage = 0; stage < 3; stage++)
        foreach (bool coupe in new[] { false, true })
        {
            // Skip the initial stage selection and the countdown. The driver
            // supplies one ordinary command per tick from GO to the finish.
            var route = Demo(stage, coupe);
            var inputs = new PlayerCommand[route.LastTick - Start];
            foreach (var entry in route.Inputs)
                if (entry.Tick > Start) inputs[entry.Tick - Start - 1] = entry.Input;
            var car = DriveRoute(inputs, stage, coupe);
            string vehicle = coupe ? "Kestrel GT" : "Lynx RS";
            if (!car.Done || car.Crashes != 0 || car.Hits != 0 || car.Clock != inputs.Length)
                throw new InvalidOperationException($"{Names[stage]} {vehicle} at {car.S} m, {car.Crashes} hits.");
            if (!car.Equals(DriveRoute(inputs, stage, coupe)))
                throw new InvalidOperationException($"{Names[stage]} {vehicle} changed on replay.");
            Console.WriteLine($"{Names[stage]} {vehicle} finished at tick {Start + car.Clock}.");
            if (stage == 0 && !coupe) Measure("Timber Pass", inputs);
        }

        var roll = new PlayerCommand[610 - Start];
        var tape = JsonNode.Parse(File.ReadAllText("samples/Redline/Replays/rollover-inputs.json"))!;
        foreach (var item in tape.AsArray())
        {
            int tick = (int)item!["tick"]!;
            if (tick > Start && tick <= 610) roll[tick - Start - 1] = PlayerCommand.Parse(item["input"]);
        }
        var roof = DriveRoute(roll);
        if (roof.Rolls == 0 || !roof.Tumbling || roof.Grounded != 0 || Math.Cos(roof.Roll) > -.7)
            throw new InvalidOperationException("Rollover did not settle on the roof.");
        Measure("Rollover", roll);

#if !SIMULATION_ONLY
        StagedDamage();
        TrailBrake();
        CasualInputs();
        for (int stage = 0; stage < 3; stage++)
        foreach (bool coupe in new[] { false, true })
            CasualRoute(stage, coupe);
        CasualManeuvers();
#endif
    }

#if !SIMULATION_ONLY
    static void StagedDamage()
    {
        // Put panel seams inside scratch blocks and run one panel across two
        // boundaries. All meshes should change together, including the dirt.
        static Mesh Part(int count, float y) => new([.. Enumerable.Range(0, count).Select(i =>
            new Vertex(new(.7f, y, i * .001f - 1.1f), Vector3.UnitX, Vector4.One, new(i, y)))], []);
        foreach (bool coupe in new[] { false, true })
        {
            var lamp = Part(15, .6f);
            var skin = new Skin([Part(2081, .5f), lamp], Part(519, .4f), lamp, lamp);
            var staged = new DamageBuffer(coupe);
            var cage = new Structure(coupe);
            staged.Start(cage);
            staged.Advance(skin);
            staged.Cancel();
            if (staged.Pending || skin.Deposit.VertexRevision != 0)
                throw new InvalidOperationException("A cancelled snapshot changed the car.");

            foreach (int node in new[] { 8, 11 })
            {
                cage.Strike(node, new(-9, 2, 1));
                cage.Advance(1 / 180f);
                Mesh[] parts = [skin.Deposit, .. skin.Panels];
                Vertex[][] original = [skin.Clean, .. skin.Rest];
                var expected = original.Select(p => p.Select(v => cage.Bend(v)).ToArray()).ToArray();
                var revision = lamp.VertexRevision;
                staged.Start(cage);
                cage.Advance(1 / 180f); // Later flex must not leak into this snapshot.
                while (staged.Pending)
                {
                    if (parts.Any(p => p.VertexRevision != revision))
                        throw new InvalidOperationException("Partially published impact.");
                    staged.Advance(skin);
                }
                for (int i = 0; i < parts.Length; i++)
                    if (parts[i].VertexRevision != revision + 1 || !parts[i].Vertices.SequenceEqual(expected[i]))
                        throw new InvalidOperationException("Staged deformation differs from the frozen cage.");
            }
        }
        Console.WriteLine("Staged impact, cancellation and repeat deformation passed on both cars.");
    }

    static void TrailBrake()
    {
        foreach (bool coupe in new[] { false, true })
        {
            // Start turning at 90 km/h. Keep the throttle down, apply the
            // independent brake, then allow five ticks for pressure to fall.
            float Turn(float steer, int ticks, float pressure)
            {
                Car car = new() { Casual = true, Speed = 25, Heading = .04f, Coupe = coupe };
                for (int i = 0; i < 9; i++) car.Drive(new(steer, 1));
                float entry = car.Course;
                for (int i = 0; i < ticks + 5; i++)
                    car.Drive(new(steer, 1, Lean: i < ticks ? -pressure : 0));
                float angle = (car.Course - entry) * 180 / MathF.PI;
                for (int i = 0; i < 24; i++) car.Drive(new(0, 1));
                if (car.Crashes != 0 || car.Speed < 22 || MathF.Abs(car.Heading - car.Course) > .05f)
                    throw new InvalidOperationException("Unstable exit after braking in a turn.");
                return angle;
            }

            float stick = Turn(.75f, 12, .4f), keys = Turn(1, 8, 1);
            if (!(stick > 1.15f * Turn(.75f, 12, 0) && keys > 1.12f * Turn(1, 8, 0) && Turn(0, 8, 1) == 0))
                throw new InvalidOperationException("Brake should tighten a turn only while steering.");
            Console.WriteLine($"{(coupe ? "Kestrel GT" : "Lynx RS")} trail braking, stick {stick:F2}°, keys {keys:F2}°.");

            // Repeat the same turn from the same entry speed and steering.
            // Backing off mid-corner should tighten the line without braking.
            Car entry = new() { Casual = true, Speed = 27, Heading = .05f, Coupe = coupe };
            for (int i = 0; i < 18; i++) entry.Drive(new(.72f, 1));
            float Exit(float throttle)
            {
                Car car = entry;
                for (int i = 0; i < 16; i++) car.Drive(new(.72f, throttle));
                return (car.Course - entry.Course) * 180 / MathF.PI;
            }
            float power = Exit(1), half = Exit(.5f), lift = Exit(0);
            if (!(power > 0 && half > 1.04f * power && lift > 1.04f * power))
                throw new InvalidOperationException("Backing off should tighten the line.");
            Console.WriteLine($"Corner exit, full throttle {power:F2}°, half {half:F2}°, lift {lift:F2}°.");
        }
    }

    static void CasualInputs()
    {
        // Compare a short lane correction and a committed turn at 122 km/h.
        static float Turn(int ticks)
        {
            Car car = new() { Casual = true, Speed = 34, Heading = .1f };
            for (int i = 0; i < 26; i++) car.Drive(new(i < ticks ? 1 : 0, 1));
            return (car.Course - .1f) * 180 / MathF.PI;
        }
        float tap = Turn(4), correction = Turn(8), turn = Turn(12);
        // Short taps retain the old response. A longer hold now loads the
        // tyres and saturates before the car can turn through five degrees.
        if (!(tap is > .35f and < .6f && correction is > 1.5f and < 2 && turn is > 3 and < 4))
            throw new InvalidOperationException("Steering lost its fine control or full-speed lock.");
        Car reversal = new() { Casual = true, Speed = 34, Heading = .1f };
        for (int i = 0; i < 12; i++) reversal.Drive(new(1, 1));
        for (int i = 0; i < 7; i++) reversal.Drive(new(-1, 1));
        if (reversal.Steer >= 0) throw new InvalidOperationException("Slow steering reversal.");

        // Repeat the same partial-stick entry in both cars. Lifting should
        // settle the rear sooner than keeping power on through the exit.
        static float Slide(bool coupe)
        {
            Car power = new() { Casual = true, Coupe = coupe, Speed = 23, Heading = .1f };
            for (int i = 0; i < 13; i++) power.Drive(new(.65f, .8f, Held: PlayerButtons.Jump));
            var lift = power;
            float peak = 0;
            for (int i = 13; i < 42; i++)
            {
                power.Drive(new(0, .8f));
                lift.Drive(default);
                float slip = power.Heading - power.Course;
                peak = MathF.Max(peak, slip);
                if (i == 26 && slip <= lift.Heading - lift.Course)
                    throw new InvalidOperationException("Lifting did not help catch a slide.");
            }
            if (power.Crashes != 0 || MathF.Abs(power.Heading - power.Course) > .05f || power.Speed < 20)
                throw new InvalidOperationException("Slide failed to settle under power.");
            return peak * 180 / MathF.PI;
        }
        float lynx = Slide(false), kestrel = Slide(true);
        if (!(lynx > 10 && kestrel > lynx + 1))
            throw new InvalidOperationException("GT should rotate farther under power.");

        // A light trigger squeeze holds the stopped car. A sustained firm
        // squeeze backs up, and releasing it arrests the reverse coast.
        foreach (float pressure in new[] { .25f, 1 })
        {
            Car car = new() { Casual = true, S = 10, Speed = 15, Heading = .2f };
            car.X = car.Road(car.S);
            for (int i = 0; i < 180 && car.Speed > .05f; i++) car.Drive(new(Lean: -pressure));
            if (car.Speed > .05f || pressure == 1 && car.S > 19)
                throw new InvalidOperationException("Service brake took too long to stop.");
            for (int i = 0; i < 42; i++) car.Drive(new(Lean: -pressure));
            if (pressure == 1 ? car.Speed > -3 : car.Speed != 0)
                throw new InvalidOperationException("Unexpected reverse engagement.");
            for (int i = 0; i < 60; i++) car.Drive(default);
            if (car.Speed != 0) throw new InvalidOperationException("Still coasting in reverse.");
        }
        Console.WriteLine($"Casual steering {tap:F2} / {correction:F2} / {turn:F2} degrees, slide peaks {lynx:F2} / {kestrel:F2} degrees, brakes and reverse passed.");
    }

    // Only the benchmark driver looks down the road. Estimate each bend's
    // speed from curvature, then work back using 11 m/s² of deceleration
    // and a three-metre reaction allowance.
    static float ApproachSpeed(in Car car)
    {
        float grip = car.Stage == 1 ? .85f : car.Stage == 2 ? .94f : 1;
        float speedSquared = float.PositiveInfinity;
        for (int d = 0; d <= 70 && car.S + d < Length; d += 5)
        {
            float curve = MathF.Abs(car.Bend(car.S + d)) / 20;
            if (curve > 0)
                speedSquared = MathF.Min(speedSquared, 15 * grip / curve + 22 * MathF.Max(d - 3, 0));
        }
        return MathF.Sqrt(speedSquared);
    }

    enum Pedals { FullThrottle, LiftOnly, Brake }

    // All three runs use the same steering rule every 150 ms. Only the
    // driver's options for controlling entry speed differ.
    static (Car Car, int Braking, float Offset, float Peak) KeyboardRun(int stage, bool coupe, Pedals pedals)
    {
        Car car = new() { Casual = true, Stage = stage, Coupe = coupe };
        car.Heading = car.Course = MathF.Atan(car.Slope(0));
        var replay = car;
        float peakSpeed = 0, edge = 0;
        int braking = 0;
        PlayerCommand keys = default;
        while (!car.Done && car.Clock < 60 * 120)
        {
            if (car.Clock % 9 == 0)
            {
                float ahead = 6 + car.Speed * .44f;
                float aim = MathF.Atan((car.Road(car.S + ahead) - car.X) / ahead);
                float steer = (aim - car.Course - .03f * car.YawRate) * (1.4f + .0036f * car.Speed * car.Speed);
                float margin = ApproachSpeed(car) - car.Speed;
                int pedal = pedals == Pedals.FullThrottle || margin >= 1 ? 1
                    : pedals == Pedals.Brake && margin < 0 ? -1 : 0;
                keys = new(MathF.Abs(steer) > .27f ? MathF.Sign(steer) : 0, pedal);
            }
            car.Drive(keys);
            if (pedals == Pedals.Brake) replay.Drive(keys);
            if (keys.MoveY < 0) braking++;
            edge = MathF.Max(edge, MathF.Abs(car.Offset));
            peakSpeed = MathF.Max(peakSpeed, car.Speed);
            if (car.Clock == 60 && car.Speed < 8) throw new InvalidOperationException("Slow Casual launch.");
        }
        if (pedals == Pedals.Brake && !car.Equals(replay))
            throw new InvalidOperationException("Casual braking run changed on replay.");
        return (car, braking, edge, peakSpeed);
    }

    static void CasualRoute(int stage, bool coupe)
    {
        string vehicle = coupe ? "Kestrel GT" : "Lynx RS";
        var flat = KeyboardRun(stage, coupe, Pedals.FullThrottle);
        var lift = KeyboardRun(stage, coupe, Pedals.LiftOnly);
        var clean = KeyboardRun(stage, coupe, Pedals.Brake);
        Console.WriteLine($"Casual {Names[stage]} {vehicle}, W / lift / brake crashes {flat.Car.Crashes} / {lift.Car.Crashes} / {clean.Car.Crashes}, " +
            $"ticks from GO {flat.Car.Clock} / {lift.Car.Clock} / {clean.Car.Clock}. " +
            $"S held {clean.Braking / 60f:F2} s, peak {clean.Peak:F2} m/s, max offset {clean.Offset:F2} m.");
        if (!clean.Car.Done || clean.Car.Clock > 60 * 90 || clean.Car.Crashes != 0 || clean.Car.Hits != 0 || clean.Offset > 4.1f)
            throw new InvalidOperationException("Braking driver failed to stay on the road.");
        if (flat.Car.Crashes == 0 || clean.Braking < 60 || clean.Car.Clock >= flat.Car.Clock)
            throw new InvalidOperationException("Braking ahead of bends should beat holding W.");
        if (lift.Car.Crashes == 0 && lift.Car.Clock <= clean.Car.Clock)
            throw new InvalidOperationException("The lift-only driver matched the clean braking run.");
    }

    static void CasualManeuvers()
    {
        // Tap the handbrake on entry, then catch the slide and release steering.
        Car car = new() { Casual = true, Speed = 23, Heading = .1f };
        for (int i = 1; i <= 40; i++)
        {
            float steer = i <= 14 ? 1 : i <= 21 ? -.5f : 0;
            car.Drive(new(steer, .8f, Held: i <= 13 ? PlayerButtons.Jump : 0));
            if (i == 20 && !(car.Heading - car.Course > .24f && car.Speed > 16))
                throw new InvalidOperationException("Handbrake failed to rotate the car at speed.");
        }
        if (MathF.Abs(car.Heading - car.Course) > .05f || car.Speed < 19 || car.Crashes != 0)
            throw new InvalidOperationException("Failed to catch the slide.");

        // Drive nose-first into a rail, then steer away under power without R.
        car = new() { Casual = true, S = 10, Speed = 3, Heading = MathF.PI / 2 };
        car.X = car.Road(car.S) + 3;
        for (int i = 1; i <= 150; i++)
            car.Drive(new(i > 30 && car.Heading > .1f ? -1 : 0, 1));
        if (car.Crashes == 0 || car.Tumbling || car.Speed < 8 || car.S < 15 || car.Hits != 0)
            throw new InvalidOperationException("Could not drive away from a rail.");
        car.Drive(new(0, 1, Pressed: PlayerButtons.Reload));
        if (car.Hits != 1 || car.Penalty != 60 || car.Offset != 0 || car.Speed is < 4 or > 14 || car.Lateral != 0)
            throw new InvalidOperationException("Casual recovery lost momentum or charged the wrong penalty.");
        Console.WriteLine("Casual handbrake, slide catch, rail escape and recovery passed.");
    }
#endif

    static Car DriveRoute(PlayerCommand[] commands, int stage = 0, bool coupe = false)
    {
        Car car = new() { Stage = stage, Coupe = coupe };
        foreach (var command in commands) car.Drive(command);
        return car;
    }

    // One verification above warms each route. Measure nine complete drives.
    // Exclude demo generation, parsing, state serialization and rendering.
    static void Measure(string name, PlayerCommand[] commands)
    {
        Span<double> times = stackalloc double[9];
        long bytes = 0;
        for (int i = 0; i < times.Length; i++)
        {
            long before = GC.GetAllocatedBytesForCurrentThread();
            long start = Stopwatch.GetTimestamp();
            var car = DriveRoute(commands);
            times[i] = Stopwatch.GetElapsedTime(start).TotalMicroseconds / commands.Length;
            bytes += GC.GetAllocatedBytesForCurrentThread() - before;
            if (car.Clock != commands.Length) throw new InvalidOperationException("Short drive.");
        }
        times.Sort();
        Console.WriteLine($"{name}, {commands.Length} ticks, median {times[4]:F3} μs/tick, mean {bytes / times.Length} B/drive.");
    }
}
