#!/usr/bin/env dotnet
// Time CPU visibility and rigid body simulation on complete routes, without a GPU.
// Usage: dotnet run -c Release benchmarks/scene-costs.cs -- [--record NEW_FILE]
#:project ../src/Mantis.Rendering/Mantis.Rendering.csproj
#:property PublishAot=false
#:include ../samples/Rookery/Houses.cs
#:include ../samples/Rookery/Shapes.cs
#:include ../samples/Rookery/Route.cs
#:include ../samples/Rookery/Town.cs
#:include ../samples/Rookery/View.cs
#:include ../tests/Support/RigidStress.cs
using System.Diagnostics;
using Mantis.Rendering;
using Mantis.TestSupport;
using Rookery;

// Compare the recordings from two builds byte for byte. Keep all writes outside the timers.
using var output = new BinaryWriter(args switch
{
    [] => Stream.Null,
    ["--record", var file] => File.Open(file, FileMode.CreateNew, FileAccess.Write),
    _ => throw new ArgumentException("Expected an optional --record NEW_FILE.")
});

var town = new Town(new TownOptions());
var view = new View(town, LocalLight.Limit, occlusion: true, effects: true, temporal: false);
const float Aspect = 16f / 9;
for (int i = 0; i < Route.Length; i += 60) view.Draw(i, Aspect, out _);
double visibility = 0;
foreach (var shot in Route.Shots)
{
    double ms = 0;
    for (int frame = shot.Start; frame < shot.Start + shot.Length; frame++)
    {
        var scene = view.Draw(frame, Aspect, out var stats);
        ms += stats.VisibilityMs;
        output.Write(stats.CameraDraws);
        output.Write(stats.ShadowDraws);
        output.Write(stats.Occluded);
        output.Write(stats.Distant);
        output.Write(scene.Batches.Count);
        foreach (var batch in scene.Batches)
        {
            output.Write((int)batch.Passes);
            output.Write(batch.Instances.Length);
            if (batch.Instances.Length > 0) output.Write(batch.Instances[0].Model.M41);
        }
    }
    visibility += ms;
    Console.WriteLine($"{shot.Name}  {ms:F2} ms");
}
Console.WriteLine($"Rookery visibility  {visibility:F2} ms");

double simulation = 0;
foreach (var name in RigidStress.Names)
{
    var warm = RigidStress.Create(name);
    for (int i = 0; i < 50 && !warm.IsComplete; i++) warm.Step();
    var run = RigidStress.Create(name);
    double ms = 0;
    while (!run.IsComplete)
    {
        long start = Stopwatch.GetTimestamp();
        run.Step();
        ms += Stopwatch.GetElapsedTime(start).TotalMilliseconds;
        output.Write(run.World.Digest());
        output.Write(run.Answers);
    }
    simulation += ms;
    Console.WriteLine($"{name}  {ms:F2} ms");
}
Console.WriteLine($"Rigid body simulation  {simulation:F2} ms");
