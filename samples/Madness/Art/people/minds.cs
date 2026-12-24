#!/usr/bin/env dotnet
// Watch the men think, without a picture. It plays the chapters in which Danforth walks along and reports how close he stays, whether he stands in the way,
// and how often he had to be brought back. Then it lets three men fight an Old One, and lets one lie.
// Usage: dotnet run samples/Madness/Art/people/minds.cs -- [CHAPTER[:BEAT]] ...
#:property PublishAot=false
#:property AssemblyName=minds
#:project ../../Game.csproj
using System.Numerics;
using MantisProject;

string[] stages = args.Length > 0 ? args : ["graves", "city", "petrol", "petrol:tower", "birds", "birds:vault", "chase", "last"]; int bad = 0; var clock = System.Diagnostics.Stopwatch.StartNew();
Parallel.ForEach(stages, new ParallelOptions { MaxDegreeOfParallelism = 3 }, stage =>
{
    var world = new World(); var journey = new Journey(world); journey.Reset(stage); int number = world.Chapter.Number, tick = 0, far = 0, close = 0, middle = 0, jumps = 0, door = 0, stood = 0, inside = 0; float sum = 0, most = 0; Vector3 was = default; string beat = "", worst = "";
    for (; journey.Phase is Phase.Play or Phase.Fallen && world.Chapter.Number == number && tick < 36000; tick++)
    {
        world.Cues.Clear(); journey.Tick(journey.Guide()); if (world.Find<Person>("danforth") is not { } him || world.Role is not Walk) { was = default; continue; } float apart = Vector3.Distance(him.Feet, world.Hero.Feet);
        if (was != default && world.Beat.Name == beat && Vector3.Distance(was, him.Feet) > .5f) jumps++; (was, beat) = (him.Feet, world.Beat.Name); if (journey.Phase != Phase.Play) continue; stood++;
        sum += apart; if (apart > most) (most, worst) = (apart, $"{world.Beat.Name} hero {world.Hero.Feet:0.0} him {him.Feet:0.0}"); if (apart > 8) far++; if (apart < .7f) close++; var way = him.Head - world.Hero.Eye; if (apart < 3 && Vector3.Dot(Vector3.Normalize(way with { Y = 0 }), Vector3.Normalize(world.Hero.Forward with { Y = 0 })) > .94f) middle++;
        var paths = Footing.Of(world.Level); if (him.Speed < .2f && paths.Room(him.Feet, world.Hero.Feet - him.Feet) < .9f) door++; if (!paths.Stand(him.Feet.X, him.Feet.Z, him.Feet.Y, out _)) inside++;
    }
    string S(int n) => $"{n / 60f:0.0} s"; lock (stages) { Console.WriteLine($"{stage,-14}{tick / 60} s, with him {S(stood)}, {sum / Math.Max(1, stood):0.0} m away, at most {most:0.0} ({worst}). Farther than 8 m {S(far)}, closer than .7 m {S(close)}, in the middle of the view {S(middle)}, in a door {S(door)}, inside of something {S(inside)}, brought back {jumps}, falls {journey.Falls}"); }
});
Console.WriteLine($"{clock.Elapsed.TotalSeconds:0.0} s");

// A fight on open ground at the camp: two rifles and a revolver against an Old One that goes for whoever is closest.
foreach (var fate in (Fate[])[Fate.Rises, Fate.Dies])
{
    var world = new World(); var journey = new Journey(world); journey.Reset("graves"); world.Beings.Clear(); world.Hero.Place(world, world.Level.On(60, 60), 0); var men = new List<Person>();
    foreach (var (name, gun, x) in (ReadOnlySpan<(string, Weapon?, float)>)[("carroll", Weapon.Rifle, 54), ("moulton", Weapon.Revolver, 66), ("mills", null, 60)]) { var man = (Person)world.Bring(new Person(name, world.Level.On(x, 50))); man.Fate = fate; if (gun != null) man.Armed(gun, 18); men.Add(man); }
    var foe = world.Bring(new OldOne("left", world.Level.On(60, 20), 3).Attack(13)); var log = new List<string>(); int tick = 0; for (; tick < 5400; tick++)
    {
        world.Cues.Clear(); world.Advance(default); foreach (var cue in world.Cues) if (cue.Name is "down" or "raised" or "dies" or "call" or "line" or "load" or "claw" or "wound" || cue.Name == "shot" && log.Count < 40) log.Add($"{tick / 60f:0.0} {cue.Name} {cue.Who} {cue.What}"); if (world.Lost != null) break; if (foe.Dead && men.All(m => !m.Down)) break;
    }
    Console.WriteLine($"-- {fate}: {tick / 60f:0.0} s, foe {(foe.Dead ? "dead" : $"has {foe.Life:0.0} left")}, player {world.Needs.Life:0.0}, {string.Join(", ", men.Select(m => $"{m.Id} {(m.Dead ? "dead" : m.Down ? "down" : $"{m.Life:0.0}")} nerve {m.Nerve:0.00} rounds {m.Rounds}"))}\n   {string.Join(" | ", log.Take(46))}\n   facts {string.Join(' ', world.Facts.Where(f => f.StartsWith("lost")))}");
}
return bad;
