#!/usr/bin/env dotnet
// Which shaders does a chapter need only while somebody plays it? Building one there holds the picture. The game plays itself, and every few ticks this tool asks the renderer what the picture would need, without drawing it.
// Usage: dotnet run -c Release samples/Madness/Art/late.cs -- [TICKS=20000] [--every 10] [--from CHAPTER[:BEAT]] [--on]     It begins at the title and prepares what a player's computer prepares there, or with --from what it prepares behind the page of that chapter.
// Without --on it stops where the chapter is over. It prints the ticks with the names of the new ones. The first line is what was there before.
#:property PublishAot=false
#:property AssemblyName=play
#:property CreateHardLinksForCopyAdditionalFilesIfPossible=true
#:project ../../../src/Mantis.Native/Mantis.Native.csproj
#:project ../Game.csproj
using System.Diagnostics;
using Mantis.Game;
using Mantis.Native;
using MantisProject;

int until = 20000, every = 10; string? from = null; bool on = false; for (int i = 0; i < args.Length; i++) if (args[i] == "--every") every = int.Parse(args[++i]); else if (args[i] == "--from") from = args[++i]; else if (args[i] == "--on") on = true; else until = int.Parse(args[i]);
var game = new ProjectGame { Alone = true }; var session = new GameSession(game, 0); using var host = new NativeHost(160, 90, true, "madness", "auto"); game.Output = new(160, 90); const float Aspect = 16f / 9; var clock = Stopwatch.StartNew(); if (from != null) game.Journey.Reset(from);
foreach (float _ in game.Loading()) { } host.UploadCacheLimit = 256L << 20; if (from == null) foreach (var scene in session.Opening(true, Aspect)) host.Prepare(scene);
void Build() { while (host.BuildPrepared(wait: true) > 0) { } }
// What a host does with every picture, see GameSession.Opening and Game.Ahead.
void Wait() { bool page = false; do { var shown = game.Draw(true, Aspect, 0, .5f); if (page) host.Draw(shown); page = true; bool more = game.Ahead(true, Aspect, out var look); if (look != null) host.Prepare(look); if (!more) Build(); game.Building = host.PendingPipelines; } while (game.Waiting); }
Build(); Wait(); if (until == 0) foreach (string name in host.BuiltPipelines.Select(p => p.Name).Order()) Console.WriteLine(name); int known = host.BuiltPipelines.Count, late = 0; Console.WriteLine($"{known} pipelines before the first tick, {clock.Elapsed.TotalSeconds:0} s"); string beat = ""; int samples = 0, chapter = game.World.Chapter.Number;
for (int ticks = 0; ticks < until && game.Journey.Phase != Phase.Over && (on || from == null || game.World.Chapter.Number == chapter); ticks++)
{
    game.StepCommand(game.Journey.Guide()); if (ticks % every != 0 && game.World.Tick != 0) continue; var world = game.World; string where = $"{world.Chapter.Number}:{world.Beat.Name}"; if (world.Tick == 0) { Wait(); known = Math.Max(known, host.BuiltPipelines.Count); continue; }
    // What was sent for a picture is only given back when one is really drawn.
    var scene = game.Draw(true, Aspect, 0, 1); if (++samples % 20 == 0) host.Draw(scene); else host.Prepare(scene); Build(); int now = host.BuiltPipelines.Count; if (now > known || where != beat) Console.WriteLine($"{ticks,6} {where,-16} {game.Journey.Phase,-6} {(now > known ? $"{now - known} new, {now}: {string.Join(" | ", host.BuiltPipelines.Skip(known).Select(p => p.Name))}" : "")}"); late += now - known; (known, beat) = (now, where);
}
Console.WriteLine($"{late} pipelines are built during play, {known} in all, {clock.Elapsed.TotalSeconds:0} s"); return 0;
