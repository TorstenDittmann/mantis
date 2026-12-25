#!/usr/bin/env dotnet
// Play the game the way a window does: from the title over every page, with pictures between the ticks, and holding the ticks whenever the game asks for it. Nothing goes to a graphics card.
// It reports how long somebody waits, and fails when the game never goes on.
// Usage: dotnet run -c Release samples/Madness/Art/live.cs -- [CHAPTER[:BEAT]] [--until CHAPTER] [--every TICKS]     Without a chapter it plays from the title to the last page. MAD_LIGHT=1 MAD_ALONE=1 are what a page has.
#:property PublishAot=false
#:property AssemblyName=play
#:project ../Game.csproj
using System.Diagnostics;
using Mantis.Game;
using MantisProject;

string? stage = null; int until = Book.Count, every = 30;
for (int i = 0; i < args.Length; i++) if (args[i] == "--until") until = int.Parse(args[++i]); else if (args[i] == "--every") every = int.Parse(args[++i]); else stage = args[i];
var game = new ProjectGame { Alone = true }; var session = new GameSession(game, 0); if (stage != null) game.Journey.Reset(stage);
var clock = Stopwatch.StartNew(); double T() => clock.Elapsed.TotalSeconds; double from = 0, longest = 0; int pictures = 0; string where = ""; bool waits = false;
foreach (float _ in game.Loading()) { } Console.WriteLine($"{T(),6:0.0} s of work   loaded");
while (game.Journey.Phase != Phase.Over && !(game.World.Chapter.Number > until))
{
    for (int i = 0; i < every && !game.Waiting && game.Journey.Phase != Phase.Over; i++) game.StepCommand(default);
    game.Draw(true, 16f / 9, 0, .5f); string now = $"{game.World.Chapter.Number}:{game.World.Beat.Name}"; if (now != where) { where = now; Console.WriteLine($"{T(),6:0.0} s of work   tick {game.Tick,6}   {where}"); }
    if (game.Waiting) { if (!waits) (waits, from, pictures) = (true, T(), 0); pictures++; if (T() - from > 90) { Console.WriteLine($"HANGS in {where}, {game.Journey.Phase}, after {pictures} pictures"); return 1; } }
    else if (waits) { waits = false; longest = Math.Max(longest, T() - from); Console.WriteLine($"                   waited {T() - from:0.0} s in {where}, {pictures} pictures"); }
}
Console.WriteLine($"{T(),6:0.0} s of work   {game.Tick / 3600}:{game.Tick / 60 % 60:00} played, {game.Journey.Falls} falls, longest wait {longest:0.0} s"); return 0;
