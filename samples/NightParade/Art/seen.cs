#!/usr/bin/env dotnet
// What a player sees: the player of "rounds.cs -- whole" plays the whole game from the first tick, and every so many seconds one picture is saved from its own eyes, with every word that stands on the picture.
// Beside the pictures lies a list, seen.txt: number, time, hour, weather, place, position, contract and what it wants.
// Usage: dotnet run -c Release --file samples/NightParade/Art/seen.cs -- FOLDER [curious|hurried|shy] [seed] [seconds between two] [minutes] [width]
// STAGE=hunt:parade:row@23.4 begins at a stage instead of the first morning, for the end of the game. FACTS=hermit.last=1,otama=told says what has happened before it.
// FROM=30 UNTIL=45 draws only the pictures of these minutes: every place that was seen stays in memory, and a whole game needs more than 12 GB with a software renderer.
// DURING=lord,tengu,parade draws only the pictures while one of these contracts runs, or without a contract at one of these places.
#:project ../Game.csproj
#:project ../../../src/Mantis.Native/Mantis.Native.csproj
#:property PublishAot=false
#:property AssemblyName=rounds
using Mantis.Native;
using MantisProject;

string folder = args[0]; var kind = Enum.Parse<Wanderer.Kind>(args.Length > 1 ? args[1] : "curious", true); int seed = args.Length > 2 ? int.Parse(args[2]) : 4, every = 60 * (args.Length > 3 ? int.Parse(args[3]) : 120), most = 3600 * (args.Length > 4 ? int.Parse(args[4]) : 240), width = args.Length > 5 ? int.Parse(args[5]) : 960, height = width * 9 / 16;
int from = 3600 * int.Parse(Environment.GetEnvironmentVariable("FROM") ?? "0"), until = 3600 * int.Parse(Environment.GetEnvironmentVariable("UNTIL") ?? "9999");
var during = Environment.GetEnvironmentVariable("DURING")?.Split(',');
Directory.CreateDirectory(folder); using var list = new StreamWriter(Path.Combine(folder, "seen.txt"), from > 0) { AutoFlush = true };
var g = new ProjectGame { Leans = Wanderer.Mild(kind), Output = new(width, height), Staged = Environment.GetEnvironmentVariable("STAGE") }; g.Reset(); foreach (float _ in g.Loading()) { }
using var host = new NativeHost(width, height, true, "Night Parade", "review"); var player = new Wanderer(g, seed, kind); int number = 0;
while (g.Tick < most && !(g.Fact("parade.end") != "" && g.Running == null))
{
    g.StepCommand(player.Think()); if (g.Tick == 600) foreach (string fact in (Environment.GetEnvironmentVariable("FACTS") ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries)) g.Facts[fact.Split('=')[0]] = fact.Split('=')[1]; if (g.Tick >= until) break; if (g.Tick % every != 0) continue; number++; if (g.Tick < from || during != null && !during.Contains(g.Running?.Id ?? g.Here?.Id ?? "")) continue;
    // What is made beside the game gets the time that it would have had on the way here, and then a few pictures let everything settle that needs a history.
    for (int i = 0; i < 25; i++) { g.DrawFrame(true, 16 / 9f, 0, 1); Thread.Sleep(80); }
    string name = $"{number:000}"; host.ResetHistory(); for (int i = 0; i < 3; i++) host.Draw(g.DrawFrame(true, 16 / 9f, 0, 1), i == 2 ? Path.GetFullPath(Path.Combine(folder, name + ".png")) : null);
    list.WriteLine($"{name} {g.Tick / 216000}:{g.Tick / 3600 % 60:00} | {g.Hour:0.0} h {g.Weather} | {g.Here?.Id ?? "road"} {g.Hunter.Feet:0} | {g.Running?.Id} {(g.Running == null ? "" : g.Fact("hunt." + g.Running.Id))} | {player.Wish} | {g.Hunter.Act} {g.Rival?.GetType().Name} | {g.Line} | {(g.VoiceTicks > 0 ? g.Voice : "")} | {g.Offer?.Text} | {Environment.WorkingSet >> 20} MB");
}
Console.WriteLine($"{number} pictures until {g.Tick / 3600} minutes");
