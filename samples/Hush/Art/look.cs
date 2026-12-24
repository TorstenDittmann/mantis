#!/usr/bin/env dotnet
// Look at the house from any place. Usage: dotnet run -c Release samples/Hush/Art/look.cs -- OUT [--size W H] [--tick N] [--flash] [--dark] x,y,z,yaw,pitch...
#:project ../Game.csproj
#:project ../../../src/Mantis.Native/Mantis.Native.csproj
#:property PublishAot=false
#:property AssemblyName=pilot
using System.Diagnostics;
using System.Numerics;
using Mantis.Native;
using Mantis.Core;
using MantisProject;

string folder = args[0];
int W = 960, H = 540, ticks = 30;
bool dark = false;
var views = new List<float[]>();
for (int i = 1; i < args.Length; i++)
{
    if (args[i] == "--size") (W, H) = (int.Parse(args[++i]), int.Parse(args[++i]));
    else if (args[i] == "--tick") ticks = int.Parse(args[++i]);
    else if (args[i] == "--dark") dark = true;
    else views.Add([.. args[i].Split(',').Select(float.Parse)]);
}
Directory.CreateDirectory(folder);
var clock = Stopwatch.StartNew();
var game = new ProjectGame();
game.Reset();
using var host = new NativeHost(W, H, true, "Hush", "standard");
if (dark) foreach (var lamp in game.Lamps) lamp.Lit = false;
for (int i = 0; i < ticks; i++) game.StepCommand(default);
Console.WriteLine($"ready {clock.Elapsed.TotalSeconds:F1} s");
int n = 0;
foreach (var v in views)
{
    var eye = new Vector3(v[0], v[1], v[2]);
    float yaw = v[3] * MathF.PI / 180, pitch = v[4] * MathF.PI / 180;
    // Zero looks north, and it turns to the right.
    game.Spectator = new(eye, eye + new Vector3(MathF.Sin(yaw) * MathF.Cos(pitch), MathF.Sin(pitch), -MathF.Cos(yaw) * MathF.Cos(pitch)), 1.13f);
    string path = Path.Combine(folder, $"{n++:00}.png");
    File.Delete(path);
    for (int k = 0; k < 4; k++) { game.StepCommand(default); host.Draw(game.Draw(true, (float)W / H, 0, 1), k == 3 ? path : null); }
    Console.WriteLine($"{path} {host.DrawCalls} draws, {host.Triangles / 1000}k triangles, {clock.Elapsed.TotalSeconds:F1} s");
}
