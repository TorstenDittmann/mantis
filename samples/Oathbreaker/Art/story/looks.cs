#!/usr/bin/env dotnet
// Play the whole game with a player's buttons and find every moment that needs a shader which ProjectGame.Looks did not prepare.
// Usage: dotnet run -c Release samples/Oathbreaker/Art/story/looks.cs -- [down|up][-brisk] [EVERY]
#:project ../../Game.csproj
#:project ../../../../src/Mantis.Native/Mantis.Native.csproj
#:property PublishAot=false
using System.Diagnostics;
using Mantis.Native;
using MantisProject;

string way = args.FirstOrDefault(a => a.StartsWith("down") || a.StartsWith("up")) ?? "down-brisk"; int every = args.Select(a => int.TryParse(a, out int n) ? n : 0).FirstOrDefault(n => n > 0) is > 0 and var e ? e : 15;
var clock = Stopwatch.StartNew(); var game = new ProjectGame { Output = new(160, 90) }; game.Reset(); using var host = new NativeHost(160, 90, true, "Oathbreaker", "auto");
int known = 0, scenes = 0, first = 0; string before = game.State.ToJsonString();
foreach (var scene in game.Looks(true, 16f / 9)) { int now = host.Prepare(scene); Console.WriteLine($"look {scenes++}: {now} shaders, {now - known} new, {GC.GetTotalMemory(true) >> 20} MB managed, {clock.Elapsed.TotalSeconds:F0} s"); known = now; }
if (game.Tick != 0 || game.State.ToJsonString() != before) { Console.Error.WriteLine("The looks left the game changed."); return 1; }
if (args.Contains("--memory")) { if (args.Contains("--wait")) { Console.WriteLine($"process {Environment.ProcessId}"); Console.ReadLine(); } return 0; }
first = known; host.BuildPrepared(wait: true); int built = host.BuiltPipelines.Count; Console.WriteLine($"built {built}, {clock.Elapsed.TotalSeconds:F0} s"); var walker = new Walker(game, way.StartsWith("down"), way.EndsWith("-brisk"), .95f, 7);
while (!game.IsComplete && !walker.Lost && game.Tick < 60 * 60 * 25)
{
    game.StepCommand(walker.Next()); if (game.Tick % every != 0) continue;
    if (host.Prepare(game.Draw(true, 16f / 9, 0, .5f)) == 0) continue;
    host.BuildPrepared(wait: true); var names = host.BuiltPipelines.Skip(built).Select(p => p.Name).ToArray(); built += names.Length; int now = known + names.Length;
    var hero = game.World.Hero.Feet; Console.WriteLine($"tick {game.Tick} needs {now - known} more: {game.Tale.Phase} {game.Tale.Stage} {game.Tale.Cutscene?.Name} at [{hero.X:F1} {hero.Y:F1} {hero.Z:F1}]\n  {string.Join("\n  ", names)}"); known = now;
}
Console.WriteLine($"{(game.IsComplete ? "COMPLETE" : "LOST")}: {first} shaders while loading, {known - first} later, {clock.Elapsed.TotalSeconds:F0} s");
return known == first && game.IsComplete ? 0 : 1;
