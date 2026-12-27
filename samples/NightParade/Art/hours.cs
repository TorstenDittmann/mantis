#!/usr/bin/env dotnet
// How long each part of the game is for a player: the same players as in seen.cs, without pictures, so a whole game takes a minute or two. A line for each change: minute, hour, place, contract and its state, or else where the player wants to go.
// Usage: dotnet run -c Release --file samples/NightParade/Art/hours.cs -- curious|hurried|shy SEED
#:project ../Game.csproj
#:property PublishAot=false
#:property AssemblyName=rounds
using MantisProject;
var kind = Enum.Parse<Wanderer.Kind>(args[0], true); int seed = int.Parse(args[1]);
var g = new ProjectGame { Leans = Wanderer.Mild(kind), Output = new(160, 90) }; g.Reset(); var p = new Wanderer(g, seed, kind); string last = ""; long since = 0; int falls = 0, shut = 0;
while (g.Tick < 3600 * 300 && !(g.Fact("parade.end") != "" && g.Running == null))
{
    g.StepCommand(p.Think()); if (MantisProject.Tale.Words.Closed(g) < .5f) { if (shut > 900) Console.WriteLine($"EYES CLOSED for {shut / 60} s until {g.Tick / 3600.0:0.0} min"); shut = 0; } else if (++shut == 900) Console.WriteLine($"EYES CLOSED at {g.Tick / 3600.0:0.0} min: {last}");
    if (g.Tick % 30 != 0) continue;
    string now = $"{g.Running?.Id} {(g.Running == null ? "" : g.Fact("hunt." + g.Running.Id))} | {(g.Running == null ? p.Wish : "")}";
    if (now == last) continue; Console.WriteLine($"{g.Tick / 3600.0,7:0.0} min {g.Hour,5:0.0} h {g.Here?.Id ?? "road",-10} {now}  (before: {(g.Tick - since) / 3600.0:0.0} min, falls {g.Falls - falls})"); last = now; since = g.Tick; falls = g.Falls;
}
Console.WriteLine($"end {g.Tick / 3600.0:0.0} min {g.Fact("parade.end")}");
