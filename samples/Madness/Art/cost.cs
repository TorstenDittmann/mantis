#!/usr/bin/env dotnet
// What a chapter costs on the processor for each picture and each tick, by place and by kind of being, in milliseconds. A browser has one thread and is two to three times slower.
// Usage: MAD_RUN=1 MAD_STAGE=south:floes dotnet run samples/Madness/Art/cost.cs -c Release [TICK]     It lets the game play itself until that tick (default 300), then measures 60 pictures.
#:property PublishAot=false
#:property AssemblyName=play
#:project ../../../src/Mantis.Native/Mantis.Native.csproj
#:project ../Game.csproj
using System.Diagnostics; using System.Reflection; using Mantis.Game; using MantisProject;
const BindingFlags All = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static;
int from = args.Length > 0 ? int.Parse(args[0]) : 300; var game = new ProjectGame { Alone = true }; var session = new GameSession(game, 0); game.Output = new(1280, 720); foreach (float _ in game.Loading()) { }
var held = typeof(ProjectGame).GetField("_journey", All)!.GetValue(game)!; var guide = held.GetType().GetMethod("Guide", All)!; var spent = new Dictionary<string, List<double>>();
void Time(string name, Action what) { long at = Stopwatch.GetTimestamp(); what(); if (!spent.TryGetValue(name, out var list)) spent[name] = list = []; list.Add(Stopwatch.GetElapsedTime(at).TotalMilliseconds); }
for (int t = 0; t < from; t++) { game.StepCommand((PlayerCommand)guide.Invoke(held, null)!); if (t % 10 == 0) game.Draw(true, 16f / 9, 0, 1); }
for (int t = 0; t < 60; t++)
{
    var command = (PlayerCommand)guide.Invoke(held, null)!; Time("one tick, everything", () => game.StepCommand(command)); Mantis.Rendering.Scene scene = null!; Time("one picture, everything", () => scene = game.Draw(true, 16f / 9, 0, 1)); var world = game.World;
    var sight = new Sight(world.Hero.Eye, Exact.Direction(world.Hero.Yaw, 0), world.Tick, 1, []); foreach (var place in world.Level.Places) Time("  draw " + place.GetType().Name, () => place.Draw(scene, world, sight)); foreach (var being in world.Beings) Time("  draw " + being.GetType().Name + "s together", () => being.Draw(scene, world, sight));
}
foreach (var (name, list) in spent.OrderByDescending(s => s.Value.Sum())) { list.Sort(); if (list.Sum() / 60 > .03) Console.WriteLine($"{list.Sum() / 60,8:0.00} ms a picture, {list[^1],7:0.0} at most   {name}"); }
