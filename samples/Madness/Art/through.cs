#!/usr/bin/env dotnet
// Who walks through a wall? The game plays itself through whole chapters, and this tool looks twice a second whether something solid lies between where somebody is and where he was, at the height of his hips. Somebody who is put elsewhere on purpose, more than 4 m in half a second, does not count.
// Usage: dotnet run -c Release samples/Madness/Art/through.cs -- [CHAPTER[:BEAT]] ...     Without a chapter it walks through all fourteen.
#:property PublishAot=false
#:property AssemblyName=play
#:project ../Game.csproj
using System.Numerics;
using MantisProject;

bool failed = false;
foreach (string stage in args.Length > 0 ? args : [.. Book.All.Select(c => c.Name)])
{
    var game = new ProjectGame(); game.Reset(); var journey = game.Journey; journey.Reset(stage); foreach (float _ in game.Loading()) { }
    var found = new Dictionary<(string Beat, string Who), (int Times, int First, Vector3 At)>(); var was = new Dictionary<Being, Vector3>(); string chapter = game.World.Chapter.Name; int tick = 0;
    for (; tick < 60 * 60 * 30 && journey.Phase is (Phase.Play or Phase.Fallen or Phase.Book) && game.World.Chapter.Name == chapter; tick++)
    {
        game.StepCommand(journey.Guide()); if (tick % 30 != 0) continue; var world = game.World; var now = new Dictionary<Being, Vector3>();
        foreach (var being in world.Beings)
        {
            if (being.Dead) continue; now[being] = being.Feet; if (!was.TryGetValue(being, out var from) || Vector3.Distance(from, being.Feet) is < .2f or > 4) continue;
            var hips = new Vector3(0, MathF.Max(.5f, being.Tall * .5f), 0); if (world.Level.Sees(from + hips, being.Feet + hips)) continue;
            var key = (world.Beat.Name, being.Id); var old = found.GetValueOrDefault(key, (0, world.Tick, being.Feet)); found[key] = (old.Item1 + 1, old.Item2, old.Item3);
        }
        was = now;
    }
    Console.WriteLine($"{stage}: {tick / 3600}:{tick / 60 % 60:00}{(found.Count == 0 ? ", nobody walks through a wall" : "")}");
    foreach (var ((beat, who), (times, first, at)) in found.OrderByDescending(f => f.Value.Times)) { failed = true; Console.WriteLine($"    {beat}, {who}: {times} times, first at tick {first} near {at.X:0.0}, {at.Y:0.0}, {at.Z:0.0}"); }
}
return failed ? 1 : 0;
