#!/usr/bin/env dotnet
// Fight the same fight many times without a picture and count how it goes.
// Usage: dotnet run samples/Madness/Art/arms/duel.cs -- [STAGE] ... [--runs 40] [--skill .3,.6,.9] [--trace SEED]
// A stage is a chapter and a beat, such as yard:two or night:storm. Without one it plays every fight of the yard.
#:property PublishAot=false
#:property AssemblyName=duel
#:project ../../Game.csproj
using System.Globalization;
using MantisProject;

int runs = 24, trace = -1; float[] skills = [.25f, .55f, .9f]; var stages = new List<string>();
for (int i = 0; i < args.Length; i++) switch (args[i]) { case "--runs": runs = int.Parse(args[++i]); break; case "--trace": trace = int.Parse(args[++i]); break; case "--skill": skills = [.. args[++i].Split(',').Select(s => float.Parse(s, CultureInfo.InvariantCulture))]; break; default: stages.Add(args[i]); break; }
if (stages.Count == 0) stages.AddRange(Book.Open(Book.Yard).Beats.Where(b => b.Name != "all").Select(b => "yard:" + b.Name));
if (trace >= 0) { Run(stages[0], trace, skills[0], true); return; }
Console.WriteLine($"{"fight",-16}{"skill",6}{"won",6}{"seconds",9}{"fired",7}{"hits",6}{"blows",7}{"bled",6}{"parried",8}{"held",6}{"dodges",7}{"torn",6}{"climbs",7}{"friends lost",13}{"longest calm",13}");
var jobs = stages.SelectMany(s => skills.Select(k => (Stage: s, Skill: k))).ToArray(); var lines = new string[jobs.Length];
Parallel.For(0, jobs.Length, new() { MaxDegreeOfParallelism = Math.Max(1, Environment.ProcessorCount - 1) }, j =>
{
    var all = Enumerable.Range(1, runs).Select(seed => Run(jobs[j].Stage, seed, jobs[j].Skill, false)).ToArray(); var won = all.Where(r => r.Won).ToArray(); double Mean(Func<Result, double> of) => all.Average(of);
    lines[j] = FormattableString.Invariant($"{jobs[j].Stage,-16}{jobs[j].Skill,6:0.00}{won.Length * 100 / runs,5}%{(won.Length > 0 ? won.Average(r => r.Seconds) : 0),9:0}{Mean(r => r.Fired),7:0.0}{Mean(r => r.Hits),6:0.0}{Mean(r => r.Blows),7:0.0}{Mean(r => r.Bled),6:0.0}{Mean(r => r.Parried),8:0.0}{Mean(r => r.Held),6:0.0}{Mean(r => r.Dodges),7:0.0}{Mean(r => r.Torn),6:0.0}{Mean(r => r.Climbed),7:0.0}{Mean(r => r.Lost),13:0.0}{Mean(r => r.Calm),13:0.0}");
});
foreach (string line in lines) Console.WriteLine(line);

static Result Run(string stage, int seed, float skill, bool tell)
{
    Fencer.Skill = skill; var world = new World(); world.Fray.Seed = seed; var journey = new Journey(world); journey.Reset(stage); string beat = world.Beat.Name; var tally = world.Arms.Tally; int bled = 0, parried = 0, held = 0, dodges = 0, torn = 0, climbed = 0, lost = 0, tick = 0, calm = 0, longest = 0;
    for (; tick < 3600 * 3 && journey.Phase is Phase.Play or Phase.Book && world.Beat.Name == beat; tick++)
    {
        var before = world.Arms.Tally; world.Cues.Clear(); journey.Tick(journey.Guide()); calm++; tally = world.Beat.Name == beat ? world.Arms.Tally : before;
        foreach (var cue in world.Cues)
        {
            if (tell && cue.Name == "blast") Console.WriteLine($"BLAST {tick} {cue.At}"); if (tell && cue.Name == "hurl" && cue.What == "dynamite") Console.WriteLine("THROWN BACK"); if (cue.Name is "claw" or "wound" or "hurt" or "shot") { longest = Math.Max(longest, calm); calm = 0; }
            switch (cue.Name) { case "bind": bled++; break; case "parry": parried++; break; case "grab" or "taken": held++; break; case "dodge": dodges++; break; case "tear": torn++; break; case "climb": climbed++; break; case "blow": break; case "dies" when world.Beings.Any(b => b.Id == cue.Who && b.Ally != null): lost++; break; }
            if (tell && cue.Name is not ("step" or "line" or "goal" or "fact" or "fizz" or "drip")) Console.WriteLine(FormattableString.Invariant($"{tick / 60f,6:0.0}  {cue.Name,-9} {cue.Who,-10} {cue.What,-14} {cue.Strength,5:0.00}   life {world.Needs.Life:0.00}  {string.Join("  ", world.Beings.Where(b => b.Foe).Select(b => FormattableString.Invariant($"{b.Id}:{b.Life:0.0} {b.Fight.Move}/{b.Fight.Phase} {world.Hero.Flat(b.Feet):0.0}m at {b.Feet.X:0.0} {b.Feet.Y:0.0} {b.Feet.Z:0.0}")))}"));
        }
    }
    var t = tally; return new(world.Lost == null && tick < 3600 * 3, tick / 60.0, t.Fired, t.Hits, t.Blows, bled, parried, held, dodges, torn, climbed, lost, longest / 60.0);
}
internal sealed record Result(bool Won, double Seconds, int Fired, int Hits, int Blows, int Bled, int Parried, int Held, int Dodges, int Torn, int Climbed, int Lost, double Calm);
