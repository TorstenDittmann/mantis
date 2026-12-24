#!/usr/bin/env dotnet
// Look at the house from any place. Usage: dotnet run -c Release samples/Hush/Art/look.cs -- OUT [--size W H] [--tick N] [--flash] [--dark] x,y,z,yaw,pitch... | @TICK (what the scripted player sees) | @TICK,DISTANCE,ANGLE,HEIGHT (around the hunter) | --moods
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
int settle = 30;
bool dark = false;
var views = new List<float[]>();
var played = new List<float[]>();
for (int i = 1; i < args.Length; i++)
{
    if (args[i] == "--size") (W, H) = (int.Parse(args[++i]), int.Parse(args[++i]));
    else if (args[i] == "--tick") ticks = int.Parse(args[++i]);
    else if (args[i] == "--settle") settle = int.Parse(args[++i]);
    else if (args[i] == "--dark") dark = true;
    else if (args[i] == "--moods") { Moods(); return; }
    else if (args[i][0] == '@') played.Add([.. args[i][1..].Split(',').Select(float.Parse)]);
    else views.Add([.. args[i].Split(',').Select(float.Parse)]);
}
Directory.CreateDirectory(folder);
var clock = Stopwatch.StartNew();
var game = new ProjectGame();
game.Reset();
using var host = new NativeHost(W, H, true, "Hush", "standard");
if (dark) foreach (var lamp in game.Lamps) lamp.Lit = false;
if (views.Count > 0) for (int i = 0; i < ticks; i++) game.StepCommand(default);
Console.WriteLine($"ready {clock.Elapsed.TotalSeconds:F1} s");
// The light in the rooms gathers over some frames.
if (views.Count > 0) { game.Spectator = new(new(0, 1.6f, 3), new(0, 1.6f, 0), .1f); for (int i = 0; i < settle; i++) { game.StepCommand(default); host.Draw(game.Draw(true, (float)W / H, 0, 1)); } }
int n = 0;
foreach (var v in views)
{
    var eye = new Vector3(v[0], v[1], v[2]);
    float yaw = v[3] * MathF.PI / 180, pitch = v[4] * MathF.PI / 180;
    // Zero looks north, and it turns to the right.
    game.Spectator = new(eye, eye + new Vector3(MathF.Sin(yaw) * MathF.Cos(pitch), MathF.Sin(pitch), -MathF.Cos(yaw) * MathF.Cos(pitch)), 1.13f);
    string path = Path.Combine(folder, $"{n++:00}.png");
    File.Delete(path);
    for (int k = 0; k < 3; k++) { game.StepCommand(default); host.Draw(game.Draw(true, (float)W / H, 0, 1), k == 2 ? path : null); }
    Console.WriteLine($"{path} {host.DrawCalls} draws, {host.Triangles / 1000}k triangles, {clock.Elapsed.TotalSeconds:F1} s");
}

if (played.Count == 0) return;
if (views.Count > 0) game.Reset();
var replay = game.CommandReplay;
var inputs = replay.Inputs.ToArray();
Console.WriteLine($"replay {inputs.Length} ticks {clock.Elapsed.TotalSeconds:F1} s");
foreach (var v in played.OrderBy(v => v[0]))
{
    string path = Path.Combine(folder, $"{n++:00}.png");
    File.Delete(path);
    while (game.Tick < v[0] - 3) game.StepCommand(inputs[game.Tick].Input);
    for (int k = 0; k < 3; k++)
    {
        game.StepCommand(inputs[game.Tick].Input);
        game.Spectator = null;
        if (v.Length > 1)
        {
            var at = game.Hunter.Feet + game.Hunter.Up * .7f;
            float a = MathF.Atan2(game.Hunter.Ahead.X, game.Hunter.Ahead.Z) + v[2] * MathF.PI / 180;
            game.Spectator = new(at + new Vector3(MathF.Sin(a) * v[1], v[3], MathF.Cos(a) * v[1]), at, 1);
        }
        host.Draw(game.Draw(true, (float)W / H, 0, 1), k == 2 ? path : null);
    }
    Console.WriteLine($"{path} {game.Hunter.Mood} {House.Title(House.At(game.Feet + Vector3.UnitY))} {host.DrawCalls} draws, {host.Triangles / 1000}k triangles, {clock.Elapsed.TotalSeconds:F1} s");
}

static void Moods()
{
    var game = new ProjectGame();
    game.Reset();
    var mood = Mood.Rest;
    foreach (var input in game.CommandReplay.Inputs)
    {
        game.StepCommand(input.Input);
        if (game.Hunter.Mood == mood) continue;
        mood = game.Hunter.Mood;
        Console.WriteLine($"{game.Tick} {mood} hunter in {House.Title(House.At(game.Hunter.Feet + game.Hunter.Up * .3f))}, player in {House.Title(House.At(game.Feet + new Vector3(0, .3f, 0)))}, apart {Vector3.Distance(game.Feet, game.Hunter.Feet):F1}, keys {game.Found}");
    }
}
