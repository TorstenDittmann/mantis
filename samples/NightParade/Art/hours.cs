#!/usr/bin/env dotnet
// How long each part of the game is for a player: the same players as in seen.cs, without pictures, so a whole game takes a minute or two. A line for each change: minute, hour, place, contract and its state, or else where the player wants to go.
// Usage: dotnet run -c Release --file samples/NightParade/Art/hours.cs -- curious|hurried|shy SEED, or only: today (another player every day)
// It also looks at what a player would see (Core/Onlooker.cs) and fails when the picture stays covered, words do not go away, nothing obeys, nothing new happens for a quarter of an hour, or the game does not end.
#:project ../Game.csproj
#:property PublishAot=false
#:property AssemblyName=rounds
using MantisProject;
int day = DateOnly.FromDateTime(DateTime.UtcNow).DayNumber; var kind = args[0] == "today" ? (Wanderer.Kind)(day % 3) : Enum.Parse<Wanderer.Kind>(args[0], true); int seed = args[0] == "today" ? day : int.Parse(args[1]); Console.WriteLine($"{kind} {seed}");
var g = new ProjectGame { Leans = Wanderer.Mild(kind), Output = new(160, 90) }; g.Reset(); var p = new Wanderer(g, seed, kind); string last = ""; long since = 0; int falls = 0, found = 0; var eyes = new Onlooker(g); var clock = System.Diagnostics.Stopwatch.StartNew();
while (g.Tick < 3600 * 300 && !(g.Fact("parade.end") != "" && g.Running == null))
{
    g.StepCommand(eyes.Tries(p.Think())); eyes.Look(); for (; found < eyes.Found.Count; found++) Console.WriteLine(eyes.Found[found]);
    if (g.Tick % 30 != 0) continue;
    string now = $"{g.Running?.Id} {(g.Running == null ? "" : g.Fact("hunt." + g.Running.Id))} | {(g.Running == null ? p.Wish : "")}";
    if (now == last) continue; Console.WriteLine($"{g.Tick / 3600.0,7:0.0} min {g.Hour,5:0.0} h {g.Here?.Id ?? "road",-10} {now}  (before: {(g.Tick - since) / 3600.0:0.0} min, falls {g.Falls - falls})"); last = now; since = g.Tick; falls = g.Falls;
}
foreach (var (what, (seconds, where)) in eyes.Longest) Console.WriteLine($"longest: {what} {seconds:0} s, {where}");
bool ends = g.Fact("parade.end") != ""; Console.WriteLine($"end {g.Tick / 3600.0:0.0} min {(ends ? g.Fact("parade.end") : "NEVER")}, {eyes.Found.Count} found, played in {clock.Elapsed.TotalSeconds:0} s"); return ends && found == 0 ? 0 : 1;
