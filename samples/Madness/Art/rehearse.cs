#!/usr/bin/env dotnet
// Rehearse a chapter as the hosts do behind the title, without a picture. What fails here ends the game before its first page.
// Usage: MAD_RUN=1 MAD_STAGE=south dotnet run samples/Madness/Art/rehearse.cs -c Release     One chapter each time, by its name.
#:property PublishAot=false
#:property AssemblyName=play
#:project ../../../src/Mantis.Native/Mantis.Native.csproj
#:project ../Game.csproj
using System.Reflection; using Mantis.Game; using MantisProject;
const BindingFlags All = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static;
var game = new ProjectGame { Alone = true }; var session = new GameSession(game, 0); game.Output = new(320, 180); foreach (float _ in game.Loading()) { }
var held = typeof(ProjectGame).GetField("_journey", All)!.GetValue(game)!; var beats = (System.Collections.IEnumerable)held.GetType().GetMethod("Rehearse", All)!.Invoke(held, null)!; var guide = held.GetType().GetMethod("Guide", All)!;
int looks = 0; foreach (var beat in beats) for (int look = 0; look < 3; look++) { for (int t = 0; t < 45; t++) game.StepCommand((PlayerCommand)guide.Invoke(held, null)!); game.Draw(true, 16f / 9, 0, 1); looks++; }
Console.WriteLine($"{game.World.Chapter.Name}: {looks} looks are right");
