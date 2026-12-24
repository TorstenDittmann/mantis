#!/usr/bin/env dotnet
// How the dog leads: what it does over the recorded first hunt, how far ahead it is, and whether the hunter sees it.
// Usage: dotnet run -c Release samples/NightParade/Art/hounds/trail.cs
#:project ../../Game.csproj
#:property PublishAot=false
#:property AssemblyName=rounds
using System.Numerics;
using MantisProject;
using MantisProject.Great;
using static MantisProject.Exact;

var game = new ProjectGame(); game.Reset(); var replay = game.CommandReplay; int trail = 0, seen = 0, mood = -1; float longest = 0;
var near = new Dictionary<Sign, (float Far, int Tick)>(); var spent = new SortedDictionary<string, int>();
foreach (var step in replay.Inputs)
{
    while (game.Tick < step.Tick) game.StepCommand(step.Input);
    if (game.Chapter != Chapter.Trail) continue;
    foreach (var sign in game.Trail.Signs) { float to = Far(sign.At, game.Hunter.Feet); if (!near.TryGetValue(sign, out var best) || to < best.Far) near[sign] = (to, game.Tick); }
    trail++; float far = Far(game.Dog.Feet, game.Hunter.Feet); longest = MathF.Max(longest, far);
    bool sees = far < 22 && Dot(Unit(Flat(game.Dog.Feet - game.Hunter.Feet)), game.Hunter.Ahead) > .55f; if (sees) seen++;
    string key = $"{game.Dog.Mood}"; spent[key] = spent.GetValueOrDefault(key) + 1;
    if ((int)game.Dog.Mood != mood || trail % 120 == 0) Console.WriteLine($"{game.Tick,6} {key,-6} {far,5:F1} m  {(sees ? "in view" : "")}"); mood = (int)game.Dog.Mood;
}
Console.WriteLine($"On the trail for {trail / 60} s, in view {100 * seen / Math.Max(1, trail)} %, farthest {longest:F1} m. " + string.Join(", ", spent.Select(s => $"{s.Key} {s.Value / 60} s")));

foreach (var (sign, best) in near) Console.WriteLine($"{sign.Look,-10} at {sign.At.X:F1}, {sign.At.Y:F2}, {sign.At.Z:F1}: closest {best.Far:F1} m at tick {best.Tick}");
