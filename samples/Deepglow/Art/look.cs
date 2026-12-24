#!/usr/bin/env dotnet
// Look at the cave from any place. Usage: dotnet run -c Release --file samples/Deepglow/Art/look.cs -- OUT [--size W H] [--tick N] x,y,z,yaw,pitch... | @TICK (what the recorded player sees)
#:project ../Game.csproj
#:project ../../../src/Mantis.Native/Mantis.Native.csproj
#:property PublishAot=false
#:property AssemblyName=look
using System.Diagnostics;
using System.Numerics;
using Mantis.Game;
using Mantis.Native;
using Mantis.Rendering;
using MantisProject;

string folder = args[0];
int W = 960, H = 540, ticks = 620;
bool hands = false;
var views = new List<float[]>();
var played = new List<int>();
for (int i = 1; i < args.Length; i++)
{
    if (args[i] == "--size") (W, H) = (int.Parse(args[++i]), int.Parse(args[++i]));
    else if (args[i] == "--tick") ticks = int.Parse(args[++i]);
    else if (args[i] == "--hands") hands = true;
    else if (args[i][0] == '@') played.Add(int.Parse(args[i][1..]));
    else views.Add([.. args[i].Split(',').Select(float.Parse)]);
}
Directory.CreateDirectory(folder);
var clock = Stopwatch.StartNew();
var game = new ProjectGame();
game.Reset();
using var host = new NativeHost(W, H, true, "Deepglow", "standard");
int n = 0;
void Shoot(Func<PlayerCommand> next, CameraPose? from)
{
    string path = Path.Combine(folder, $"{n++:00}.png");
    File.Delete(path);
    for (int k = 0; k < 4; k++)
    {
        game.StepCommand(next());
        (game.Spectator, game.ShowHands) = (from, hands);
        host.Draw(game.Draw(true, (float)W / H, 0, 1), k == 3 ? path : null);
    }
    Console.WriteLine($"{path} tick {game.Tick} {game.Now} at {game.Feet:F1} {host.DrawCalls} draws, {host.Triangles / 1000}k triangles, {clock.Elapsed.TotalSeconds:F1} s");
}
if (views.Count > 0) for (int i = 0; i < ticks || game.StillLoading; i++) game.StepCommand(default);
Console.WriteLine($"ready {clock.Elapsed.TotalSeconds:F1} s");
foreach (var v in views)
{
    var eye = new Vector3(v[0], v[1], v[2]);
    float yaw = v[3] * MathF.PI / 180, pitch = v[4] * MathF.PI / 180;
    // Zero looks north, and it turns to the right.
    Shoot(() => default, new(eye, eye + new Vector3(MathF.Sin(yaw) * MathF.Cos(pitch), MathF.Sin(pitch), -MathF.Cos(yaw) * MathF.Cos(pitch)), 1.2f));
}
if (played.Count == 0) return;
if (views.Count > 0) game.Reset();
var inputs = game.CommandReplay.Inputs.ToArray();
Console.WriteLine($"replay {inputs.Length} ticks {clock.Elapsed.TotalSeconds:F1} s");
PlayerCommand Next() => game.Tick < inputs.Length ? inputs[game.Tick].Input : default;
foreach (int tick in played.Order())
{
    while (game.Tick < tick - 4 && !game.IsComplete) game.StepCommand(Next());
    Shoot(Next, null);
}
