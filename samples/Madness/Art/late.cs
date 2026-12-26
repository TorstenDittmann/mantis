#!/usr/bin/env dotnet
// Which shaders does a chapter need only while somebody plays it? Building one there holds the picture. The game plays itself, and every few ticks this tool asks the renderer what the picture would need, without drawing it.
// Usage: MAD_STAGE=print dotnet run -c Release samples/Madness/Art/late.cs -- [TICKS=20000] [--every 10]     It prints the ticks with the names of the new ones. The first line is what the opening prepares.
#:property PublishAot=false
#:property AssemblyName=play
#:project ../../../src/Mantis.Native/Mantis.Native.csproj
#:project ../Game.csproj
using System.Diagnostics;
using Mantis.Game;
using Mantis.Native;
using MantisProject;

int until = 20000, every = 10; for (int i = 0; i < args.Length; i++) if (args[i] == "--every") every = int.Parse(args[++i]); else until = int.Parse(args[i]);
var game = new ProjectGame { Alone = true }; var session = new GameSession(game, 0); using var host = new NativeHost(160, 90, true, "madness", "auto"); game.Output = new(160, 90); const float Aspect = 16f / 9; var clock = Stopwatch.StartNew();
foreach (float _ in game.Loading()) { } int known = 0; foreach (var scene in session.Opening(true, Aspect)) known = host.Prepare(scene); Console.WriteLine($"{known} pipelines before the first tick, {clock.Elapsed.TotalSeconds:0} s"); int start = known; string beat = "";
while (game.Tick < until && game.Journey.Phase != Phase.Over)
{
    game.StepCommand(default); if (game.Tick % every != 0) continue; var world = game.World; string where = $"{world.Chapter.Number}:{world.Beat.Name}";
    int now = host.Prepare(game.Draw(true, Aspect, 0, 1)); if (now > known || where != beat) Console.WriteLine($"{game.Tick,6} {where,-16} {game.Journey.Phase,-6} {(now > known ? $"{now - known} new, {now}" : "")}"); (known, beat) = (now, where);
}
Console.WriteLine($"{known - start} pipelines are built during play, {clock.Elapsed.TotalSeconds:0} s"); return 0;
