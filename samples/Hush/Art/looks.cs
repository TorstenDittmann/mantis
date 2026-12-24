#!/usr/bin/env dotnet
// Count the shaders that ProjectGame.Looks prepares, then play and report every moment that needs another one.
// Usage: dotnet run -c Release samples/Hush/Art/looks.cs -- [EVERY]
#:project ../Game.csproj
#:project ../../../src/Mantis.Native/Mantis.Native.csproj
#:property PublishAot=false
#:property AssemblyName=pilot
using System.Diagnostics;
using Mantis.Native;
using MantisProject;

int every = args.Length > 0 ? int.Parse(args[0]) : 40;
var clock = Stopwatch.StartNew();
var game = new ProjectGame();
game.Reset();
using var host = new NativeHost(160, 90, true, "Hush", "auto");
string before = game.State.ToJsonString();
int known = 0, missed = 0;
foreach (var scene in game.Looks(true, 16f / 9)) Console.WriteLine($"look: {known = host.Prepare(scene)} shaders, {GC.GetTotalMemory(true) >> 20} MB managed, {clock.Elapsed.TotalSeconds:F1} s");
if (game.State.ToJsonString() != before) throw new InvalidOperationException("The looks changed the game.");
host.BuildPrepared(wait: true);
Console.WriteLine($"built {host.BuiltPipelines.Count}, {clock.Elapsed.TotalSeconds:F1} s, process {Process.GetCurrentProcess().WorkingSet64 >> 20} MB");
foreach (var input in game.CommandReplay.Inputs)
{
    game.StepCommand(input.Input);
    if (game.Tick % every != 0) continue;
    int built = host.BuiltPipelines.Count;
    if (host.Prepare(game.Draw(true, 16f / 9, 0, .5f)) == 0) continue;
    host.BuildPrepared(wait: true);
    foreach (var made in host.BuiltPipelines.Skip(built)) { missed++; Console.WriteLine($"tick {game.Tick} {game.Phase} needs {made.Name}"); }
}
Console.WriteLine($"{missed} missing after {game.Tick} ticks, {game.Phase}, {clock.Elapsed.TotalSeconds:F1} s");
return missed == 0 ? 0 : 1;
