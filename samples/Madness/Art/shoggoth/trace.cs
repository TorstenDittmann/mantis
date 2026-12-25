#!/usr/bin/env dotnet
// Let a stretch of chapter 13 play itself and print second by second where the player and the shoggoth are, and what happens.
// Usage: dotnet run --file samples/Madness/Art/shoggoth/trace.cs -- chase:roof [SECONDS] [still | dark, to be caught | third, to blow only the last arch]
#:property PublishAot=false
#:property AssemblyName=looks
#:project ../../Game.csproj
using MantisProject;

var world = new World(); var journey = new Journey(world); journey.Reset(args[0]); int most = args.Length > 1 ? int.Parse(args[1]) : 90, falls = 0; var said = new List<string>();
for (int tick = 0; tick < most * 60 && journey.Phase is Phase.Play or Phase.Fallen; tick++)
{
    // As if the player had run past the first two arches and lit only the last.
    if (args.Contains("third") && tick == 60) { world.Hero.Place(world, Burrows.Out.At(55), Math.PI); if (world.Find<Shoggoth>("it") is { } far) far.Slide(Burrows.Out.At(40)); }
    world.Cues.Clear(); journey.Tick(args.Contains("still") ? default : args.Contains("dark") && tick == 120 ? new(Pressed: Mantis.Game.PlayerButtons.Use) : journey.Guide()); foreach (var cue in world.Cues) if (cue.Name is not ("step" or "goal")) said.Add($"{cue.Name}{(cue.Who is { } who ? ":" + who : "")}{(cue.Name == "line" ? ":" + cue.What : "")}");
    if (tick % (args.Contains("dark") ? 10 : 60) != 0) continue; var it = world.Beings.OfType<Shoggoth>().FirstOrDefault();
    Console.WriteLine($"{tick,5} {world.Beat.Name,-6} {world.Role.GetType().Name,-6} {world.Hero.Feet - BlindBirds.Polished:0.0} v{world.Hero.Speed:0.0} life {world.Needs.Life:0.00} | it {(it == null ? "-" : $"{it.Feet - BlindBirds.Polished:0.0} {it.Doing} gap {System.Numerics.Vector3.Distance(it.Feet, world.Hero.Feet):0.0} v{it.Speed:0.0}")} | friend {(world.Find<Person>("danforth") is { } f ? $"{System.Numerics.Vector3.Distance(f.Feet, world.Hero.Feet):0.0} {f.Feet - BlindBirds.Polished:0} {f.Doing} v{f.Speed:0.0}" : "")} cover {world.Find<Flock>("flock")?.Cover:0.0} sure {(world.Level.Places.OfType<Chase>().FirstOrDefault()?.Sure ?? 0):0.0} | {world.Goal?.Text} | {string.Join(' ', said)}"); said.Clear(); if (journey.Falls != falls) { Console.WriteLine($"--- fell: {world.Lost}"); falls = journey.Falls; }
}
return 0;
