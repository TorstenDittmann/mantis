#!/usr/bin/env dotnet
// From the repository root, set DOTNET_TieredCompilation=0 and run
// dotnet run -c Release benchmarks/redline-physics.cs
// Copy this file into both checkouts to compare. No renderer or asset loads.
#:project ../src/Mantis.Game/Mantis.Game.csproj
#:property PublishAot=false
#:include ../samples/Redline/*.cs
using System.Diagnostics;
using System.Text.Json.Nodes;
using Mantis.Game;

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
    }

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
