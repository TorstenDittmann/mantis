#!/usr/bin/env dotnet
// From the repository root, set DOTNET_TieredCompilation=0 and run
// dotnet run -c Release benchmarks/redline-physics.cs
// To compare with a checkout before the garage, copy this file there and add
// -p:DefineConstants=PRE_GARAGE to that run and SIMULATION_ONLY to this one.
// No renderer or asset loads.
#:project ../src/Mantis.Game/Mantis.Game.csproj
#:property PublishAot=false
#:include ../samples/Redline/*.cs
#if PRE_GARAGE
#define SIMULATION_ONLY
#endif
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
#if PRE_GARAGE
        const int models = 2;
#else
        int models = Garage.Length;
#if !SIMULATION_ONLY
        CourseChecks();
#endif
#endif
        for (int stage = 0; stage < Names.Length; stage++)
        for (int model = 0; model < models; model++)
        {
            // Skip the initial stage selection and the countdown. The driver
            // supplies one ordinary command per tick from GO to the finish.
#if PRE_GARAGE
            var route = Demo(stage, model == 1);
            Car initial = new() { Stage = stage, Coupe = model == 1 };
            string vehicle = model == 1 ? "Kestrel GT" : "Lynx RS";
#else
            var route = Demo(stage, model);
            Car initial = new() { Stage = stage, Model = model };
            string vehicle = Garage[model].Name;
#endif
            int launch = 0;
            while (route.Inputs[launch].Input.MoveY <= 0) launch++;
            int go = route.Inputs[launch].Tick + Start - 1;
#if !SIMULATION_ONLY
            // Verify the selector as well as the solver. A demo can otherwise
            // complete offline with different menu commands than live play.
            var game = new ProjectGame();
            game.Reset();
            foreach (var entry in route.Inputs[..(launch + 1)]) game.StepCommand(entry.Input);
            if (game.car.Stage != stage || game.car.Model != model || game.car.Casual || game.countdown != Start - 1)
                throw new InvalidOperationException($"Wrong replay setup for {Names[stage]} {vehicle}.");
#endif
            var inputs = new PlayerCommand[route.LastTick - go];
            foreach (var entry in route.Inputs)
                if (entry.Tick > go) inputs[entry.Tick - go - 1] = entry.Input;
            var car = DriveRoute(inputs, initial);
            if (!car.Done || car.Crashes != 0 || car.Hits != 0 || car.Clock != inputs.Length)
                throw new InvalidOperationException($"{Names[stage]} {vehicle} at {car.S} m, {car.Crashes} hits.");
#if !SIMULATION_ONLY
            if (car.S != StageLength(stage) || car.Split != car.Clock || car.SplitAt != car.Clock)
                throw new InvalidOperationException($"Wrong finish gate at {car.S} m on {Names[stage]}.");
#endif
            if (!car.Equals(DriveRoute(inputs, initial)))
                throw new InvalidOperationException($"{Names[stage]} {vehicle} changed on replay.");
            Console.WriteLine($"{Names[stage]} {vehicle} finished at tick {go + car.Clock}.");
            if (stage == 0 && model == 0) Measure("Timber Pass", inputs);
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
        GarageChecks();
        StagedDamage();
        Handbrake();
        TrailBrake();
        CasualInputs();
        for (int stage = 0; stage < Names.Length; stage++)
        for (int model = 0; model < models; model++)
            CasualRoute(stage, model);
        CasualManeuvers();
#endif
    }

#if !SIMULATION_ONLY
    static void CourseChecks()
    {
        // Independent samples from the study. Allow the curve fitter to cut
        // raster corners, but not to substitute a shorter or unrelated road.
        (int Length, Vector2 Start, Vector2 Middle, Vector2 End)[] hood =
        [
            (21142, new(65, 378), new(193.5f, 323.5f), new(340, 301)),
            (26072, new(380, 28), new(360, 152), new(325, 332)),
            (13635, new(85, 475), new(132, 376), new(227, 351))
        ];
        for (int i = 0; i < hood.Length; i++)
        {
            int stage = i + 3;
            var route = hood[i];
            if (StageLength(stage) != route.Length || Vector2.Distance(HoodGrid(stage, 0), route.Start) > 1 ||
                Vector2.Distance(HoodGrid(stage, .5f * route.Length), route.Middle) > 1 ||
                Vector2.Distance(HoodGrid(stage, route.Length), route.End) > 1)
                throw new InvalidOperationException($"Lost the study alignment on {Names[stage]}.");
            float yaw = HoodYaw(stage, 0);
            for (int s = 1; s <= route.Length; s++)
            {
                float next = HoodYaw(stage, s);
                if (!float.IsFinite(next) || !float.IsFinite(Elevation(stage, s)) || MathF.Abs(next - yaw) > .15f)
                    throw new InvalidOperationException($"Discontinuous tangent or height on {Names[stage]} at {s} m.");
                yaw = next;
            }
        }
        Console.WriteLine("Verified three Mount Hood profiles and 60,849 metres of road.");
    }

    static void GarageChecks()
    {
        var game = new ProjectGame();
        var records = new HashSet<string>();
        foreach (bool casual in new[] { true, false })
        {
            var speeds = new HashSet<float>();
            for (int model = 0; model < Garage.Length; model++)
            {
                game.Reset();
                for (int i = 0; i < model; i++) game.StepCommand(new(Pressed: PlayerButtons.Vault));
                if (!casual) game.StepCommand(new(Pressed: PlayerButtons.Sprint));
                for (int stage = 0; stage < Names.Length; stage++)
                {
                    if (game.car.Model != model || game.car.Stage != stage || game.car.Casual != casual ||
                        !records.Add(game.RecordKey))
                        throw new InvalidOperationException($"Shared record or wrong selection for {Garage[model].Name} on {Names[stage]}.");
                    if (model < 2 && game.RecordKey != Names[stage] + (model == 1 ? " GT" : "") + (casual ? " Casual" : ""))
                        throw new InvalidOperationException("An existing personal best would be lost.");
                    game.StepCommand(new(MoveX: 1));
                    game.StepCommand(default);
                }
                // Compare the same straight standing start on Timber Pass.
                int duration = (casual ? QuickStart : Start) + 90;
                for (int i = 0; i < duration; i++) game.StepCommand(new(MoveY: 1));
                if (game.car.Clock != 90 || game.car.Crashes != 0 || !speeds.Add(MathF.Round(game.car.Speed, 2)))
                    throw new InvalidOperationException($"Invalid or duplicate launch for {Garage[model].Name} at {game.car.Speed:F2} m/s.");
                game.StepCommand(new(Pressed: PlayerButtons.Pause));
                game.StepCommand(new(Pressed: PlayerButtons.Reload));
                if (game.car.Model != model || game.car.Casual != casual || game.car.Clock != 0 || game.car.Camera != 5)
                    throw new InvalidOperationException($"Retry changed the selected setup for {Garage[model].Name}.");
            }
        }
        Console.WriteLine($"Verified {records.Count} separate record keys, distinct launches and retry in both modes.");
    }

    static void Handbrake()
    {
        // Use the same 400 ms steering input on entry. Change only how
        // long the lever stays on. Capture peak slip through the release.
        static (float Degrees, float Speed) Pull(int model, int speed, int duration, int steer = 1)
        {
            Car car = new() { Casual = true, Speed = speed, Heading = .1f, Model = model };
            float peak = 0, exitSpeed = 0;
            for (int i = 1; i <= 54; i++)
            {
                car.Drive(new(i <= 24 ? steer : 0, 0, Held: i <= duration ? PlayerButtons.Jump : 0));
                peak = MathF.Max(peak, MathF.Abs(car.Heading - car.Course));
                if (i == 24) exitSpeed = car.Speed;
            }
            if (car.Crashes != 0 || car.EBrake != 0 || MathF.Abs(car.Heading - car.Course) > .06f)
                throw new InvalidOperationException("Handbrake release did not settle.");
            return (peak * 180 / MathF.PI, exitSpeed);
        }
        for (int model = 0; model < Garage.Length; model++)
        {
            var coast = Pull(model, 23, 0);
            var tap = Pull(model, 23, 6);
            var pull = Pull(model, 23, 13);
            var held = Pull(model, 23, 24);
            var fast = Pull(model, 34, 24);
            if (tap.Degrees >= 6 || pull.Degrees <= tap.Degrees + 2 ||
                held.Degrees <= pull.Degrees + 3 || held.Degrees > 18 ||
                !(coast.Speed > tap.Speed && tap.Speed > pull.Speed && pull.Speed > held.Speed))
                throw new InvalidOperationException("Rear lock should build progressively and scrub speed.");
            if (Pull(model, 6, 24).Degrees > 4 || fast.Degrees >= held.Degrees ||
                Pull(model, 23, 24, 0).Degrees > .1f)
                throw new InvalidOperationException("Excess handbrake rotation at speed or without steering.");
            Console.WriteLine($"{Garage[model].Name} at 23 m/s, 100 / 217 / 400 ms handbrake " +
                $"{tap.Degrees:F2}° / {pull.Degrees:F2}° / {held.Degrees:F2}°, speed after hold {held.Speed:F2} m/s. " +
                $"At 34 m/s, 400 ms reached {fast.Degrees:F2}°.");
        }
    }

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
        for (int model = 0; model < Garage.Length; model++)
        {
            // Start turning at 90 km/h. Keep the throttle down, apply the
            // independent brake, then allow five ticks for pressure to fall.
            float Turn(float steer, int ticks, float pressure)
            {
                Car car = new() { Casual = true, Speed = 25, Heading = .04f, Model = model };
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
            Console.WriteLine($"{Garage[model].Name} trail braking, stick {stick:F2}°, keys {keys:F2}°.");

            // Repeat the same turn from the same entry speed and steering.
            // Backing off mid-corner should tighten the line without braking.
            Car entry = new() { Casual = true, Speed = 27, Heading = .05f, Model = model };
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
        static float Slide(int model)
        {
            Car power = new() { Casual = true, Model = model, Speed = 23, Heading = .1f };
            for (int i = 0; i < 22; i++) power.Drive(new(.8f, .8f, Held: PlayerButtons.Jump));
            var lift = power;
            float peak = 0;
            for (int i = 22; i < 51; i++)
            {
                power.Drive(new(0, .8f));
                lift.Drive(default);
                float slip = power.Heading - power.Course;
                peak = MathF.Max(peak, slip);
                if (i == 35 && slip <= lift.Heading - lift.Course)
                    throw new InvalidOperationException("Lifting did not help catch a slide.");
            }
            if (power.Crashes != 0 || MathF.Abs(power.Heading - power.Course) > .05f || power.Speed < 20)
                throw new InvalidOperationException("Slide failed to settle under power.");
            return peak * 180 / MathF.PI;
        }
        float lynx = Slide(0), kestrel = Slide(1);
        if (!(lynx > 8 && kestrel > lynx + 1 && kestrel < 16))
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
    // speed from curvature. Leave more cornering margin for the heavy wagon.
    // In the mountains a driver relying on engine braking lifts earlier,
    // estimating 5 m/s² coast deceleration against 10 m/s² under braking.
    static float ApproachSpeed(in Car car, bool lifting)
    {
        float grip = car.CasualGrip;
        bool mountain = car.Stage >= 3;
        float cornering = (mountain ? car.Spec.Mass > 1400 ? 12.8f : 13.75f : 15) * grip;
        float speedSquared = float.PositiveInfinity;
        for (int d = 0; d <= (mountain ? 95 : 70) && car.S + d < car.Length; d += 5)
        {
            float curve = MathF.Abs(car.Bend(car.S + d)) / 20;
            if (curve > 0)
            {
                float braking = mountain ? (lifting ? 10 : 20) * MathF.Max(d - 4, 0) : 22 * MathF.Max(d - 3, 0);
                speedSquared = MathF.Min(speedSquared, cornering / curve + braking);
            }
        }
        return MathF.Sqrt(speedSquared);
    }

    enum Pedals { FullThrottle, LiftOnly, Brake }

    // Use the same steering rule in all three runs on each stage. Keep the
    // original 150 ms cadence on the sprints and update every 100 ms on Hood.
    static (Car Car, int Braking, float Offset, float Peak) KeyboardRun(int stage, int model, Pedals pedals)
    {
        Car car = new() { Casual = true, Stage = stage, Model = model };
        car.Heading = car.Course = MathF.Atan(car.Slope(0));
        var replay = car;
        float peakSpeed = 0, edge = 0;
        int braking = 0;
        PlayerCommand keys = default;
        int limit = stage < 3 ? 60 * 120 : car.Length * 6;
        int interval = stage < 3 ? 9 : 6;
        float throttleMargin = stage < 3 ? 1 : .5f;
        int gate = 1;
        while (!car.Done && car.Clock < limit)
        {
            if (car.Clock % interval == 0)
            {
                float ahead = 6 + car.Speed * .44f;
                float aim = car.Aim(ahead);
                float steer = (aim - car.Course - .03f * car.YawRate) * (1.4f + .0036f * car.Speed * car.Speed);
                float margin = ApproachSpeed(car, pedals == Pedals.LiftOnly) - car.Speed;
                int pedal = pedals == Pedals.FullThrottle || margin >= throttleMargin ? 1
                    : pedals == Pedals.Brake && margin < 0 ? -1 : 0;
                keys = new(MathF.Abs(steer) > .27f ? MathF.Sign(steer) : 0, pedal);
            }
            car.Drive(keys);
            if (pedals == Pedals.Brake)
            {
                replay.Drive(keys);
                if (car.SplitAt == car.Clock)
                {
                    int line = GateAt(stage, gate++);
                    if (car.S < line || car.S > line + 1 || car.Split != car.Clock)
                        throw new InvalidOperationException($"Incorrect sector timing at {car.S} m on {Names[stage]}.");
                }
            }
            if (keys.MoveY < 0) braking++;
            edge = MathF.Max(edge, MathF.Abs(car.Offset));
            peakSpeed = MathF.Max(peakSpeed, car.Speed);
            if (car.Clock == 60 && car.Speed < 8) throw new InvalidOperationException("Slow Casual launch.");
        }
        if (pedals == Pedals.Brake && (!car.Equals(replay) || gate != 4))
            throw new InvalidOperationException($"Braking replay changed or missed a gate on {Names[stage]} at {car.S} m.");
        return (car, braking, edge, peakSpeed);
    }

    static void CasualRoute(int stage, int model)
    {
        string vehicle = Garage[model].Name;
        var flat = KeyboardRun(stage, model, Pedals.FullThrottle);
        var lift = KeyboardRun(stage, model, Pedals.LiftOnly);
        var clean = KeyboardRun(stage, model, Pedals.Brake);
        Console.WriteLine($"Casual {Names[stage]} {vehicle}, W / lift / brake crashes {flat.Car.Crashes} / {lift.Car.Crashes} / {clean.Car.Crashes}, " +
            $"ticks from GO {flat.Car.Clock} / {lift.Car.Clock} / {clean.Car.Clock}. " +
            $"S held {clean.Braking / 60f:F2} s, peak {clean.Peak:F2} m/s, max offset {clean.Offset:F2} m.");
        if (!clean.Car.Done || clean.Car.Clock > (stage < 3 ? 60 * 90 : clean.Car.Length * 4) ||
            clean.Car.Crashes != 0 || clean.Car.Hits != 0 || clean.Offset > 4.1f)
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
            if (i == 20 && !(car.Heading - car.Course is > .09f and < .18f && car.Speed > 16))
                throw new InvalidOperationException("Expected a controlled handbrake turn at speed.");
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

    static Car DriveRoute(PlayerCommand[] commands, Car car = default)
    {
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
