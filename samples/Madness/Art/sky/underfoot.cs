#!/usr/bin/env dotnet
// Does the snow stay where it is when somebody walks over it? This one carries an eye over the land, step by step, and saves every picture with the pose of its camera, for a film and for comparing neighbours.
// Usage: MAD_STAGE=print dotnet run -c Release samples/Madness/Art/sky/underfoot.cs -- OUTDIR X Z YAW [--pictures 24] [--speed 3] [--turn DEGREES A SECOND] [--down DEGREES=24] [--tick 60] [--size 960] [--every 1] [--slow] [--lamp] [--blind]
//   YAW 0 looks north. The eye goes 1.7 metres over the land at that many metres a second, or stands and turns. Give "here" for X to start where the player stands (Z is then ignored).
//   With --every 2 or more it also says how long the graphics card takes for a picture. --slow names every picture that took long to build.
//   --blind draws nothing and only looks at the time that --slow measures.
//   Needs a graphics card, or VK_ICD_FILENAMES with a software one.
#:property PublishAot=false
#:property AssemblyName=play
#:project ../../../../src/Mantis.Native/Mantis.Native.csproj
#:project ../../Game.csproj
using System.Diagnostics; using System.Globalization; using System.Numerics; using System.Reflection; using Mantis.Game; using Mantis.Native; using Mantis.Rendering; using MantisProject;
CultureInfo.CurrentCulture = CultureInfo.InvariantCulture; float Option(string name, float other) => Array.IndexOf(args, name) is >= 0 and var at ? float.Parse(args[at + 1]) : other;
Environment.SetEnvironmentVariable("MAD_EYE", "0,0,0:0,0,-1:60"); Environment.SetEnvironmentVariable("MAD_STILL", "0"); string into = args[0]; Directory.CreateDirectory(into);
int pictures = (int)Option("--pictures", 24), every = (int)Option("--every", 1), size = (int)Option("--size", 960); float speed = Option("--speed", 3), turn = Option("--turn", 0), down = Option("--down", 24) * MathF.PI / 180, yaw = float.Parse(args[3]) * MathF.PI / 180;
var game = new ProjectGame { Alone = false }; var session = new GameSession(game, 0); game.Output = new(size, size * 9 / 16); foreach (float _ in game.Loading()) { }
var eyes = (CameraPose[])typeof(Studio).GetField("Eyes", BindingFlags.NonPublic | BindingFlags.Static)!.GetValue(null)!;
for (int i = 0; i < Option("--tick", 60); i++) game.StepCommand(game.Journey.Guide());
using var host = new NativeHost(size, size * 9 / 16, true, "Madness", "standard"); var feet = game.World.Hero.Feet; var start = args[1] == "here" ? new Vector2(feet.X, feet.Z) : new(float.Parse(args[1]), float.Parse(args[2])); var land = game.World.Level.Ground!; Console.WriteLine($"from {start}, the player stands at {feet}, cell {land.CellSize}");
using var notes = new StreamWriter(into + "/poses.txt"); double worst = 0, all = 0; var drawn = new List<double>(); var parts = new List<string>(); var most = new Dictionary<string, List<double>>(); const int Warm = 12;
for (int k = -Warm; k < pictures * every; k++)
{
    float gone = k / 60f, to = yaw + turn * MathF.PI / 180 * gone; var way = new Vector2(MathF.Sin(yaw), -MathF.Cos(yaw)); var at = start + way * (turn != 0 ? 0 : speed * gone); var eye = new Vector3(at.X, land.Height(at.X, at.Y) + 1.7f, at.Y); var look = new Vector3(MathF.Sin(to) * MathF.Cos(down), -MathF.Sin(down), -MathF.Cos(to) * MathF.Cos(down));
    eyes[0] = new(eye, eye + look, MathF.PI / 3); game.StepCommand(game.Journey.Guide()); if (Array.IndexOf(args, "--lamp") >= 0) game.World.Hero.Lit = true; parts.Clear(); long since = Stopwatch.GetTimestamp(); Studio.Passed = what => { double ms = Stopwatch.GetElapsedTime(since).TotalMilliseconds; parts.Add($"{what} {ms:0.0}"); if (k > 0) { if (!most.TryGetValue(what, out var list)) most[what] = list = []; list.Add(ms); } since = Stopwatch.GetTimestamp(); }; var watch = Stopwatch.StartNew(); var scene = game.Draw(true, 16f / 9, 0, 1); double took = watch.Elapsed.TotalMilliseconds; if (k > 0 && took > 9 && Array.IndexOf(args, "--slow") >= 0) Console.WriteLine($"picture {k}: {took:0.0} ms ({GC.CollectionCount(2)} full collections), {string.Join(", ", parts)}"); if (k > 0) { worst = Math.Max(worst, took); all += took; }
    if (Array.IndexOf(args, "--blind") >= 0) continue; bool keep = k >= 0 && k % every == 0; watch.Restart(); host.Draw(scene, keep ? $"{into}/{k / every:000}.png" : null); if (!keep && k > 0) drawn.Add(watch.Elapsed.TotalMilliseconds); if (keep) notes.WriteLine($"{eye.X} {eye.Y} {eye.Z} {look.X} {look.Y} {look.Z} {land.Height(eye.X, eye.Z)}");
    if (k == pictures * every - 1) Console.WriteLine($"{host.Triangles / 1e6:0.00}M triangles, {host.DrawCalls} draws, {all / Math.Max(1, k):0.0} ms to build a picture, {worst:0.0} at most{(drawn.Count > 0 ? $", {drawn.Order().ElementAt(drawn.Count / 2):0} ms to draw one" : "")}");
}
if (Array.IndexOf(args, "--slow") >= 0) foreach (var (what, list) in most) { list.Sort(); Console.WriteLine($"{what,-14} half of the pictures {list[list.Count / 2],5:0.0} ms, 1 of 100 more than {list[list.Count * 99 / 100],5:0.0}, at most {list[^1],5:0.0}"); }
