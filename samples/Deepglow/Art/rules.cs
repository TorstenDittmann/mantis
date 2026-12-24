#!/usr/bin/env dotnet
// Time the rules without a picture. Usage: dotnet run -c Release samples/Deepglow/Art/rules.cs
#:project ../Game.csproj
#:property PublishAot=false
#:property AssemblyName=look
using System.Diagnostics;
using Mantis.Game;
using MantisProject;

var clock = Stopwatch.StartNew();
int n = Cave.Sprouts.Length;
Console.WriteLine($"{n} crystals {Cave.Caps.Length} mushrooms {clock.ElapsedMilliseconds} ms");
clock.Restart();
var game = new ProjectGame();
game.Reset();
Console.WriteLine($"reset {clock.ElapsedMilliseconds} ms");
double worst = 0, sum = 0;
int loaded = 0;
for (int i = 0; i < 900; i++)
{
    long at = Stopwatch.GetTimestamp();
    game.StepCommand(default);
    double ms = Stopwatch.GetElapsedTime(at).TotalMilliseconds;
    (worst, sum) = (Math.Max(worst, ms), sum + ms);
    if (!game.StillLoading && loaded == 0) Console.WriteLine($"loaded at {loaded = game.Tick}");
    if (i % 100 == 99) { Console.WriteLine($"{game.Tick} worst {worst:F1} mean {sum / 100:F2} ms {game.State.ToJsonString()}"); worst = sum = 0; }
}
foreach (var s in Cave.Sprouts) Console.Write($"{s.Hue}:{s.At.X:F0},{s.At.Y:F0},{s.At.Z:F0}/{s.Size:F1} ");
Console.WriteLine();
var g = game.Ground;
foreach (var h in Cave.Hearts) Console.WriteLine($"heart {h} open {Cave.Shape.Distance(h):F2}");
