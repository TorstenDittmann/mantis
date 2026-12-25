#!/usr/bin/env dotnet
// Play a chapter without a picture and report the shaders that are only built in the middle of it. Each of them stops the picture for a moment.
// Usage: dotnet run samples/Madness/Art/shaders.cs -c Release [-- --names] [--every TICKS] [--chapter N]     It plays from the title to the end of the chapter behind it.
// Do not set MAD_STAGE: then nothing is built behind the curtain, and the numbers say nothing about what a player sees.
// Needs a graphics card, or VK_ICD_FILENAMES with a software one. Nothing is built, only counted.
#:property PublishAot=false
#:property AssemblyName=play
#:project ../../../src/Mantis.Native/Mantis.Native.csproj
#:project ../Game.csproj
using System.Diagnostics; using System.Reflection;
using Mantis.Game; using Mantis.Native;
using MantisProject;

bool names = args.Contains("--names"); int every = Array.IndexOf(args, "--every") is >= 0 and var at ? int.Parse(args[at + 1]) : 60;
var game = new ProjectGame { Alone = true };
// A save that stands at the start of a chapter puts this chapter behind the title.
if (Array.IndexOf(args, "--chapter") is >= 0 and var c) { game.Profile.OpenFiles(Directory.CreateTempSubdirectory("madness").FullName); int number = int.Parse(args[c + 1]); game.Profile.Save(new() { ["reached"] = number, ["chapter"] = number, ["beat"] = "", ["facts"] = new System.Text.Json.Nodes.JsonArray([.. Journey.Known(Book.Open(number), null).Select(f => System.Text.Json.Nodes.JsonValue.Create(f))]) }); game.Reset(); }
var session = new GameSession(game, 0); using var host = new NativeHost(320, 180, true, "Madness", "auto"); game.Output = new(320, 180);
const float Aspect = 16f / 9; var watch = Stopwatch.StartNew(); int known = 0, told = 0, late = 0; foreach (float _ in game.Loading()) { }
foreach (var scene in session.Opening(true, Aspect)) { known = host.Prepare(scene); if (names) Tell(); }
Console.WriteLine($"{known} shaders behind the curtain, {watch.Elapsed.TotalSeconds:0} s"); int first = game.World.Chapter.Number;
while (game.Journey.Phase != Phase.Over && game.World.Chapter.Number == first && game.Tick < 200000 && !(game.Tick > 60 && game.Journey.Phase == Phase.Title))
{
    game.StepCommand(default); if (game.Tick % every != 0) continue; int now = host.Prepare(game.Draw(true, Aspect, 0, 1));
    if (now != known) { late += Math.Max(0, now - known); Console.WriteLine($"{now - known} at tick {game.Tick}, {game.World.Beat.Name}, {game.World.Goal?.Text}"); if (names) Tell(); known = now; }
}
Console.WriteLine($"{late} built during play, {watch.Elapsed.TotalSeconds:0} s"); return late == 0 ? 0 : 1;

// The renderer only tells names of what it has built, so this looks into its queue.
void Tell()
{
    const BindingFlags All = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static; var api = typeof(Mantis.Gpu.Api); var kind = api.GetNestedType("Device", All)!;
    object device = typeof(Mantis.Graphics.GpuHost).GetField("_device", All)!.GetValue(host)!, owner = api.GetMethods(All).First(m => m.Name == "Get" && m.IsGenericMethod).MakeGenericMethod(kind).Invoke(null, [device])!;
    object plan = kind.GetField("Plan", All)?.GetValue(owner) ?? kind.GetProperty("Plan", All)!.GetValue(owner)!; int n = 0;
    foreach (object item in (System.Collections.IEnumerable)plan.GetType().GetField("Queue", All)!.GetValue(plan)!)
    {
        if (n++ < told) continue; object pipe = item.GetType().GetField("Item1")!.GetValue(item)!, info = pipe.GetType().GetField("Info", All)!.GetValue(pipe)!;
        Console.WriteLine("    " + (info.GetType().GetField("Name", All)?.GetValue(info) ?? info.GetType().GetProperty("Name", All)?.GetValue(info)));
    }
    told = n;
}
