#!/usr/bin/env dotnet
// Play the game without a picture, by the goals of its chapters, and report how long every beat takes, where nothing happens but walking, and where the player gets stuck.
// Usage: dotnet run samples/Madness/Art/play.cs -- [CHAPTER[:BEAT]] ... [--minutes N]     Without a chapter it plays all fourteen, each from its start.
#:property PublishAot=false
#:property AssemblyName=play
#:project ../Game.csproj
using System.Diagnostics;
using System.Numerics;
using MantisProject;

double most = 40; var stages = new List<string>();
for (int i = 0; i < args.Length; i++) if (args[i] == "--minutes") most = double.Parse(args[++i], System.Globalization.CultureInfo.InvariantCulture); else stages.Add(args[i]);
if (stages.Count == 0) stages.AddRange(Book.All.Select(c => c.Name));
bool failed = false; double total = 0;
Parallel.ForEach(stages, new ParallelOptions { MaxDegreeOfParallelism = Math.Max(1, Environment.ProcessorCount - 1) }, stage =>
{
    var watch = Stopwatch.StartNew(); var world = new World(); var journey = new Journey(world); var lines = new List<string>(); string? wrong = null;
    try { journey.Reset(stage); } catch (Exception e) { lock (stages) { Console.WriteLine($"{stage} cannot begin: {e}"); failed = true; } return; }
    int number = world.Chapter.Number, since = 0, tick = 0, moved = 0, last = 0, dull = 0, stood = 0; string dullAt = ""; var men = new Dictionary<string, string[]>(); var packs = Outfit.Packs(number).ToHashSet(); string beat = world.Beat.Name, goal = ""; var was = world.Hero.Eye; var place = was; lines.Add($"{number,2} {world.Chapter.Title}");
    try
    {
        for (; journey.Phase is Phase.Play or Phase.Fallen or Phase.Book && world.Chapter.Number == number && tick < most * 3600; tick++)
        {
            world.Cues.Clear(); journey.Tick(journey.Guide());
            // Whoever comes needs his head, and a browser cannot wait for it.
            foreach (var man in world.Beings.OfType<Person>()) if (world.Chapter.Number == number && man.Dress(world) is var id && !men.ContainsKey(id) && (men[id] = Outfit.Groups(id)).Except(packs).FirstOrDefault() is { } group) wrong = $"'{id}' comes in '{world.Beat.Name}', and his group '{group}' is not in Outfit.Casts for this chapter";
            if (wrong != null) break;
            // Walking and listening are not play. Anything else that happens is, and so is a foe who is awake.
            if (tick - last > dull) (dull, dullAt) = (tick - last, $"until {world.Hero.Feet:0}");
            if (world.Cues.Any(c => c.Name is not ("step" or "land" or "line" or "goal" or "beat" or "fact" or "engine")) || world.Beings.Any(b => b.Foe && b.Life > 0) || world.Role is not Walk) last = tick;
            if (world.Beat.Name != beat || world.Chapter.Number != number || journey.Phase == Phase.Over) { lines.Add($"     {beat,-12}{Time(tick - since)}{(dull > 1200 ? $"   only walking for {dull / 60} s {dullAt}" : "")}"); (beat, since, moved, last, dull) = (world.Beat.Name, tick, tick, tick, 0); }
            // Something must change: the place, the goal, a job, a voice, or in a fight the shots and the lamps that are left.
            string now = $"{world.Goal?.Text}{world.Goal?.Handle}{world.Talk.Now?.Id}{world.Role.GetType().Name}{world.Arms.Count(Weapon.Rifle)}/{world.Arms.Count(Weapon.Flare)}/{world.Fray.Glows.Count}"; if (Vector3.Distance(was, world.Hero.Eye) > 1 || now != goal) (was, goal, moved) = (world.Hero.Eye, now, tick);
            // Nor may he stand in one place while he is asked to be in another, even when somebody talks.
            if (Vector3.Distance(place, world.Hero.Eye) > 1 || world.Role is not Walk || world.Goal?.At is not { } asked || world.Hero.Flat(asked) < 4 || world.Beings.Any(b => b.Foe && b.Life > 0)) (place, stood) = (world.Hero.Eye, tick);
            if (tick - stood > 2400) { wrong = $"stands in '{world.Beat.Name}' at {world.Hero.Feet:0.0} for forty seconds and does not go to {world.Goal}"; break; }
            if (tick - moved > 3600) { wrong = $"stuck in '{world.Beat.Name}' at {world.Hero.Feet:0.0} for a minute. Goal: {world.Goal}"; break; }
            if (journey.Falls > 8) { wrong = $"fell {journey.Falls} times in '{world.Beat.Name}': {world.Lost}"; break; }
        }
        if (wrong == null && tick >= most * 3600) wrong = $"not over after {most} minutes, in '{world.Beat.Name}' at {world.Hero.Feet:0.0}. Goal: {world.Goal}";
    }
    catch (Exception e) { wrong = e.ToString(); }
    lines.Add($"     {(wrong == null ? "played" : "FAILED"),-12}{Time(tick)}   {journey.Falls} falls, {watch.Elapsed.TotalSeconds:0} s of work{(wrong == null ? "" : "\n     " + wrong)}");
    lock (stages) { Console.WriteLine(string.Join('\n', lines)); failed |= wrong != null; total += tick; }
});
Console.WriteLine($"{Time(total)} in all"); return failed ? 1 : 0;
static string Time(double ticks) => $"{(int)(ticks / 3600),3}:{(int)(ticks / 60) % 60:00}";
