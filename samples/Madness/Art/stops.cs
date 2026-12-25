#!/usr/bin/env dotnet
// Play a chapter as a player sees it, drawing every tick, and name the ticks where the picture stops for more than 25 ms. The first ones are behind the page.
// Usage: MAD_STAGE=city:roofs dotnet run samples/Madness/Art/stops.cs -c Release [TICKS]     MAD_ALONE=1 loads with one thread like a browser.
#:property PublishAot=false
#:property AssemblyName=play
#:project ../../../src/Mantis.Native/Mantis.Native.csproj
#:project ../Game.csproj
using System.Diagnostics; using System.Numerics; using System.Reflection; using Mantis.Game; using MantisProject; using Mantis.Rendering;
const BindingFlags All = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance;
int until = args.Length > 0 ? int.Parse(args[0]) : 1500; var game = new ProjectGame { Alone = false }; var session = new GameSession(game, 0); game.Output = new(1280, 720); { var all = Stopwatch.StartNew(); var one = Stopwatch.StartNew(); var steps = new List<double>(); foreach (float _ in game.Loading()) { steps.Add(one.Elapsed.TotalMilliseconds); one.Restart(); } Console.WriteLine($"loaded in {all.Elapsed.TotalSeconds:0.0} s, longest steps {string.Join(' ', steps.OrderDescending().Take(8).Select(s => s.ToString("0")))}"); }
var held = typeof(ProjectGame).GetField("_journey", All)!.GetValue(game)!; var guide = held.GetType().GetMethod("Guide", All)!;
var beside = new Scene(); var lighting = game.Draw(true, 16f / 9, 0, .5f).Lighting;
for (int t = 0; t < until; t++)
{
    // The player who plays by himself looks for his way first, which nobody else has to.
    var command = (PlayerCommand)guide.Invoke(held, null)!; var at = Stopwatch.GetTimestamp(); game.StepCommand(command); double step = Stopwatch.GetElapsedTime(at).TotalMilliseconds, most = 0; string who = "something else"; var world = game.World;
    // Each part draws beside the picture first, so that the time it needs has a name.
    beside.Batches.Clear(); beside.Lighting = lighting; var pose = world.Role.Eyes(world); var sight = new Sight(pose.Eye, Vector3.Normalize(pose.Target - pose.Eye), world.Tick, .5f, []); at = Stopwatch.GetTimestamp();
    void Part(string name, Action draw) { long from = Stopwatch.GetTimestamp(); draw(); double took = Stopwatch.GetElapsedTime(from).TotalMilliseconds; if (took > most) (most, who) = (took, name); }
    foreach (var place in world.Level.Places) Part(place.GetType().Name, () => place.Draw(beside, world, sight)); foreach (var being in world.Beings) Part($"{being.GetType().Name} {being.Id}", () => being.Draw(beside, world, sight)); Part("the role " + world.Role.GetType().Name, () => world.Role.Draw(beside, world, sight));
    double parts = Stopwatch.GetElapsedTime(at).TotalMilliseconds; at = Stopwatch.GetTimestamp(); var scene = game.Draw(true, 16f / 9, 0, .5f); double draw = Stopwatch.GetElapsedTime(at).TotalMilliseconds; lighting = scene.Lighting; if (draw > most) (most, who) = (draw, "the picture as a whole");
    if (step > 25) Console.WriteLine($"{t}: {step:0} ms for the rules of the tick in {world.Beat.Name}, cues: {string.Join(' ', world.Cues.Select(c => c.Name).Distinct().Take(6))}"); if (parts > 25 || draw > 25) Console.WriteLine($"{t}: {Math.Max(parts, draw):0} ms to draw {world.Beat.Name}, most of it {most:0} ms in {who}");
}
