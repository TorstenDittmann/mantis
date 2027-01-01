#!/usr/bin/env dotnet
// Which programs of the graphics card the game still builds while somebody plays, because ProjectGame.Looks (Core/Rehearsal.cs) does not show them behind the loading bar. Each one stops the picture, on a Mac for up to a second.
// Usage: dotnet run -c Release samples/NightParade/Art/looks.cs -- [every so many ticks] [to tick] [stage of a contract, or any stage with a colon such as whiteout:nobody@21, instead of the first hour] [--build names each late program] [--again, twice with the same MANTIS_PIPELINE_CACHE=FOLDER: the first builds all programs, the second begins like somebody who has played before and tells whether these programs draw everything]
#:project ../Game.csproj
#:project ../../../src/Mantis.Native/Mantis.Native.csproj
#:property PublishAot=false
#:property AssemblyName=rounds
using System.Diagnostics;
using Mantis.Graphics;
using Mantis.Native;
using MantisProject;

int from = args.FirstOrDefault(a => a.StartsWith("--from=")) is { } f ? int.Parse(f[7..]) : 0; args = [.. args.Where(a => !a.StartsWith("--from="))]; int every = args.Length > 0 ? int.Parse(args[0]) : 30, to = args.Length > 1 ? int.Parse(args[1]) : 60 * 60 * 30;
var clock = Stopwatch.StartNew(); var first = new ProjectGame { Output = new(160, 90) }; first.Reset(); if (args.Contains("--again")) GpuHost.DeferredPipelineWarmup = true; using var host = new NativeHost(160, 90, true, "Night Parade", "auto"); string before = first.State.ToJsonString();
if (args.Contains("--again") && host.KnowsLooks("again"))
{
    foreach (float _ in first.Loading()) { } host.Prepare(first.DrawFrame(true, 16f / 9, 0), true); bool enough = false; int none = 0;
    foreach (var scene in first.Looks(true, 16f / 9)) { host.Prepare(scene, !enough); if (host.UnknownPipelines > none) Console.WriteLine($"{ProjectGame.LookedAt}: {host.UnknownPipelines - none} programs that the first start did not build"); none = Math.Max(none, host.UnknownPipelines); if (first.LooksEnough && !enough) { enough = true; Console.WriteLine($"play begins, {host.PendingPipelines} programs asked for"); } }
    Console.WriteLine($"{none} programs are built during play of the second start, {host.PendingPipelines} asked for, {clock.Elapsed.TotalSeconds:F0} s"); return none == 0 ? 0 : 1;
}
if (!args.Contains("--cold")) { foreach (float _ in first.Loading()) { } Console.WriteLine($"loaded in {clock.Elapsed.TotalSeconds:F1} s"); }
var brings = new Dictionary<string, int>(); int known = host.Prepare(first.DrawFrame(true, 16f / 9, 0)), look = 0; Console.WriteLine($"title: {known} programs, {clock.Elapsed.TotalSeconds:F1} s");
foreach (var scene in first.Looks(true, 16f / 9)) { double at = clock.Elapsed.TotalSeconds; int now = host.Prepare(scene); if (now > known) brings[ProjectGame.LookedAt] = brings.GetValueOrDefault(ProjectGame.LookedAt) + now - known; else brings.TryAdd(ProjectGame.LookedAt, 0); Console.WriteLine($"look {look++} {ProjectGame.LookedAt}: {now - known} new, {at:F1} s and {clock.Elapsed.TotalSeconds - at:F1} s"); known = now; }
Console.WriteLine($"{MantisProject.Homes.Sheet.Room.Used} of {MantisProject.Homes.Sheet.Room.Most} looks in the table of houses{(MantisProject.Homes.Sheet.Room.Used * 4 > MantisProject.Homes.Sheet.Room.Most * 3 ? ". WARNING: over three quarters full, make it larger in Homes/Sheet.cs" : "")}");
if (first.Tick != 0 || first.State.ToJsonString() != before) { Console.WriteLine("The looks left the game changed."); return 1; }
if (args.Contains("--again")) { host.BuildPrepared(wait: true); host.RememberLooks("again"); Console.WriteLine($"built, {clock.Elapsed.TotalSeconds:F0} s. Now the same line once more."); return 0; }
int built = 0, late = 0; if (args.Contains("--build")) { host.BuildPrepared(wait: true); built = host.BuiltPipelines.Count; foreach (var b in host.BuiltPipelines) Console.WriteLine("NAME " + b.Name); Console.WriteLine($"built {built}, {clock.Elapsed.TotalSeconds:F0} s"); }
void Watch(ProjectGame g)
{
    if (g.Stage != Stage.Play || g.Tick < from || g.Tick % every != 0) return; int now = host.Prepare(g.DrawFrame(true, 16f / 9, 0)); if (now <= known) { known = Math.Min(now, known); return; }
    Console.WriteLine($"{g.Tick,6} {now - known} more | {g.Chapter} {g.Running?.Id} {g.Hour:F1} h at {g.Hunter.Feet:F0} {g.Here?.Id} {g.Weather}"); late += now - known; known = now;
    if (args.Contains("--build")) { host.BuildPrepared(wait: true); for (; built < host.BuiltPipelines.Count; built++) Console.WriteLine($"       {host.BuiltPipelines[built].Name}"); }
}
if (args.Length > 2 && args[2].Contains(':')) { var g = new ProjectGame { Staged = args[2], Output = new(160, 90) }; g.Reset(); var hands = new Pilot(g, 11, .8f); 
    // TOOL=hold, lamp, bow, ... fights with that instead, see Blade/ToolGuide.cs.
    var tool = Environment.GetEnvironmentVariable("TOOL") is { } with ? new MantisProject.Blade.ToolGuide(with, true) : null;
    while (g.Tick < to) { var press = hands.Think(); g.StepCommand(g.Foes.FirstOrDefault(f => f.Here && f.Hostile) is { } foe ? tool?.Press(g, foe) ?? press : press); Watch(g); }
}
else if (args.Length > 2 && !args[2].StartsWith("--")) Pilot.Record(to, contract: args[2], watch: (g, _) => Watch(g)); else Newcomer.Record(to, watch: (g, _) => Watch(g));
Console.WriteLine($"{late} programs are built during play, {clock.Elapsed.TotalSeconds:F0} s"); return late == 0 ? 0 : 1;
