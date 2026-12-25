#!/usr/bin/env dotnet
// When each step of the first minute begins in the recorded hunt, how far the face of the ape is from yours, and when the first stab lands.
// Usage: dotnet run -c Release --file samples/NightParade/Art/great/slats.cs
#:project ../../Game.csproj
#:property PublishAot=false
#:property AssemblyName=rounds
using MantisProject;
using static MantisProject.Exact;

// With "cuts" it lists every cut that lands in the first fight and what the ape did then.
var game = new ProjectGame(); game.Reset(); var replay = game.CommandReplay; string was = ""; bool cuts = args.Contains("cuts"); long last = 0;
foreach (var step in replay.Inputs)
{
    while (game.Tick < step.Tick) game.StepCommand(step.Input);
    if (cuts && game.Hunter.Blows.Count > 0 && game.Hunter.Blows[^1].Tick is var t && t != last) { last = t; Console.WriteLine($"{game.Tick,6}  cut, {game.Ape.Mood}, {game.Ape.Health:F0} left"); }
    string now = game.Chapter == Chapter.Litter ? $"{game.Smell}{(game.MayStab ? " (you may stab)" : "")}{(game.Stabbed ? " STABBED" : "")}" : $"{game.Chapter}";
    if (now == was) continue;
    was = now; var to = game.Ape.Head - game.Hunter.Eyes; Console.WriteLine($"{game.Tick,6}  {now,-24} feet {Far(game.Ape.Feet, game.Hunter.Feet):F2} m, face {Length(to):F2} m away and {to.Y:F2} m higher, health {game.Ape.Health:F0}");
    if (game.Chapter > Chapter.Clearing) break;
}
