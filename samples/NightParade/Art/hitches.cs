#!/usr/bin/env dotnet
// Which pictures of the first hour take long to put together, and which piece of them. It draws without a graphics card, so it finds what the game itself computes or unpacks when something comes into view. First it loads as the game does. COLD=1 leaves that out.
// Usage: dotnet run -c Release --file samples/NightParade/Art/hitches.cs -- FROM TO [least milliseconds] [every so many ticks] [stage]
#:project ../Game.csproj
#:property PublishAot=false
#:property AssemblyName=rounds
using System.Diagnostics;
using MantisProject;

int from = args.Length > 0 ? int.Parse(args[0]) : 0, to = args.Length > 1 ? int.Parse(args[1]) : 7200, every = args.Length > 3 ? int.Parse(args[3]) : 3; double least = args.Length > 2 ? double.Parse(args[2], System.Globalization.CultureInfo.InvariantCulture) : 25;
ProjectGame? first = null; var clock = Stopwatch.StartNew(); if (Environment.GetEnvironmentVariable("COLD") == null) { first = new ProjectGame(); first.Reset(); double longest = 0, was = 0; int steps = 0; void Step() { double now = clock.Elapsed.TotalSeconds; longest = Math.Max(longest, now - was); was = now; steps++; } foreach (float _ in first.Loading()) Step(); first.DrawFrame(true, 16 / 9f, 0); Step(); foreach (var _ in first.Looks(true, 16 / 9f)) { Step(); if (first.LooksEnough) break; } Console.WriteLine($"loaded in {clock.Elapsed.TotalSeconds:F1} s, {steps} steps, the longest {longest:F1} s, {GC.GetTotalMemory(true) >> 20} MB"); }
Weight.Took = []; var all = new List<double>(); var pieces = new Dictionary<string, double>(); double lost = 0; int stops = 0; long ticked = Stopwatch.GetTimestamp();
// With a stage it plays from there, and the loading bar has still been there first.
void Play(Action<ProjectGame, Mantis.Game.PlayerCommand> watch)
{
    if (args.Length <= 4) { Pilot.Record(to, further: true, watch: watch); return; }
    var game = new ProjectGame { Staged = args[4] }; game.Reset(); var hands = new Pilot(game, 11, .8f);
    while (game.Tick < to) { var c = game.Tick == 29 ? new Mantis.Game.PlayerCommand(Held: Mantis.Game.PlayerButtons.Jump, Pressed: Mantis.Game.PlayerButtons.Jump) : game.Tick < 32 ? default : hands.Think(); game.StepCommand(c); watch(game, c); }
}
Play((g, c) =>
{
    if (first != null) g.Inherit(first); double step = Stopwatch.GetElapsedTime(ticked).TotalMilliseconds; if (step >= least && g.Tick >= from) Console.WriteLine($"{g.Tick,6} {step,7:F0} ms for the tick itself | {g.Chapter} at {g.Hunter.Feet:F0}"); ticked = Stopwatch.GetTimestamp(); if (g.Tick < from || g.Tick % every != 0) return;
    using var _ = new Later(() => ticked = Stopwatch.GetTimestamp()); var gc = GC.GetTotalPauseDuration(); long at = Stopwatch.GetTimestamp(); g.DrawFrame(true, 16 / 9f, 0, .999f /* 1 stands for a picture that waits for everything, and in play none does */); double took = Stopwatch.GetElapsedTime(at).TotalMilliseconds, paused = (GC.GetTotalPauseDuration() - gc).TotalMilliseconds; all.Add(took);
    if (took < least) return; stops++; lost += took;
    var worst = Weight.Took.GroupBy(p => p.Piece).Select(p => (p.Key, Ms: p.Sum(q => q.Took))).OrderByDescending(p => p.Ms).ToArray(); pieces[worst[0].Key] = pieces.GetValueOrDefault(worst[0].Key) + took;
    Console.WriteLine($"{g.Tick,6} {took,7:F0} ms, collector {paused,4:F0} | {string.Join(", ", worst.Take(3).Select(p => $"{p.Key} {p.Ms:F0}"))} | {g.Chapter} at {g.Hunter.Feet:F0}");
});
all.Sort(); Console.WriteLine($"{all.Count} pictures, middle {all[all.Count / 2]:F1} ms, one in a hundred over {all[all.Count * 99 / 100]:F1} ms; {stops} stops of {least} ms or more, {lost / 1000:F1} s in all: {string.Join(", ", pieces.OrderByDescending(p => p.Value).Select(p => $"{p.Key} {p.Value / 1000:F1} s"))}");
file sealed class Later(Action then) : IDisposable { public void Dispose() => then(); }
