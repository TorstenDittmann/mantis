#!/usr/bin/env dotnet
// Plays the chapters and lists every goal: how long it stood, how far away it was, how much of that time a mark showed where it is, and on which roles. A goal without a mark must be about something that the hands do at once.
// Usage: dotnet run samples/Madness/Art/goals.cs [-- CHAPTER[:BEAT] ...]
#:property PublishAot=false
#:property AssemblyName=play
#:project ../Game.csproj
using System.Numerics;
using MantisProject;

foreach (string stage in args.Length > 0 ? args : [.. Book.All.Select(c => c.Name)])
{
    var world = new World(); var journey = new Journey(world); journey.Reset(stage); int chapter = world.Chapter.Number; var seen = new List<(string Beat, string Text, int Ticks, int Marked, float First, float Last, HashSet<string> Roles, bool Riddle)>();
    for (int t = 0; journey.Phase != Phase.Over && world.Chapter.Number == chapter && t < 200000; t++)
    {
        world.Cues.Clear(); journey.Tick(journey.Guide()); if (journey.Phase != Phase.Play || world.Goal is not { } goal) continue;
        var marks = journey.Hints.Marks.All.Where(m => m.Here && m.On > .2f).ToArray(); if (seen.Count == 0 || seen[^1].Text != goal.Text || seen[^1].Beat != world.Beat.Name) seen.Add((world.Beat.Name, goal.Text, 0, 0, -1, -1, [], goal.Riddle));
        var now = seen[^1]; now.Ticks++; now.Roles.Add(world.Role.GetType().Name); if (marks.Length > 0) { now.Marked++; float far = marks.Min(m => Vector3.Distance(m.At, world.Hero.Eye)); if (now.First < 0) now.First = far; now.Last = far; } seen[^1] = now;
    }
    Console.WriteLine($"== {chapter} {stage}");
    foreach (var (beat, text, ticks, marked, first, last, roles, riddle) in seen) Console.WriteLine($"{(marked == 0 && ticks > 60 ? riddle ? "?" : "!" : " ")} {beat,-10} {ticks / 60f,5:0} s {100f * marked / ticks,4:0} %  {first,5:0} m -> {last,4:0} m  {text}   [{string.Join(' ', roles)}]");
}
