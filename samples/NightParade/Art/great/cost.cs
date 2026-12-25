#!/usr/bin/env dotnet
// What the picture costs at some ticks of the recorded hunt, and which part of it the ape is: triangles in the picture, triangles that may cast shadows, draws.
// Usage: dotnet run -c Release --file samples/NightParade/Art/great/cost.cs -- [ticks]
#:project ../../Game.csproj
#:property PublishAot=false
#:property AssemblyName=rounds
using Mantis.Rendering;
using MantisProject;
using static MantisProject.Exact;

int[] ticks = args.Length > 0 ? [.. args.Select(int.Parse)] : [470, 790, 1000, 1200, 1351, 1540, 1900];
Console.WriteLine(MantisProject.Great.ApeLook.Count());
var game = new ProjectGame(); game.Reset(); var replay = game.CommandReplay;
foreach (var step in replay.Inputs)
{
    while (game.Tick < step.Tick) game.StepCommand(step.Input);
    if (!ticks.Contains((int)game.Tick)) { if (game.Tick > ticks.Max()) break; continue; }
    var scene = game.DrawFrame(true, 16 / 9f, 0);
    long Count(IEnumerable<Batch> all, RenderPass pass) => all.Where(b => (b.Passes & pass) != 0).Sum(b => (long)b.Mesh.Indices.Length / 3 * b.Instances.Length);
    var ape = scene.Batches.Where(b => b.Layers == 3).ToList();
    Console.WriteLine($"{game.Tick,6}  ape {Length(game.Ape.Head - game.Hunter.Eyes),5:F1} m: {Count(ape, RenderPass.Color),9:N0} seen, {Count(ape, RenderPass.Shadow),9:N0} shadow, {ape.Count,3} draws | all: {Count(scene.Batches, RenderPass.Color),11:N0} seen, {Count(scene.Batches, RenderPass.Shadow),11:N0} shadow, {scene.Batches.Count,4} draws, lamps {scene.LocalLights.Length} of which {scene.LocalLights.Count(l => l.Shadows)} cast");
    if (Environment.GetEnvironmentVariable("TOP") != null)
        foreach (var b in scene.Batches.OrderByDescending(b => (long)b.Mesh.Indices.Length / 3 * b.Instances.Length).Take(8)) Console.WriteLine($"          {(long)b.Mesh.Indices.Length / 3 * b.Instances.Length,12:N0} = {b.Mesh.Indices.Length / 3:N0} x {b.Instances.Length:N0}, {b.Passes}, {b.Id} {b.Mesh.Material?.GetType().Name}");
}
