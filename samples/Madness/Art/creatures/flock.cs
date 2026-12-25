#!/usr/bin/env dotnet
// Try the flock of chapter 12 without a picture: hide and stand still, hide and walk away, do not hide at all, run through the vault, shoot a bird.
// Usage: dotnet run samples/Madness/Art/creatures/flock.cs
#:property PublishAot=false
#:property AssemblyName=flock
#:project ../../Game.csproj
using System.Numerics;
using MantisProject;

foreach (string way in (string[])["hide", "leave", "light", "never", "walk", "run", "shoot"])
{
    var world = new World(); var journey = new Journey(world); journey.Reset(way is "walk" or "run" or "shoot" ? "birds:vault" : "birds:near"); var flock = world.Find<Flock>(way is "walk" or "run" or "shoot" ? "flock" : "cave")!;
    int cries = 0, wounds = 0, bites = 0, hushed = 0, inside = 0; float cover = 0, least = 9; string end = "nothing"; int tick = 0; bool shot = false;
    for (; tick < 60 * 70; tick++)
    {
        world.Cues.Clear(); var hero = world.Hero; bool hidden = world.Find<Shoggoth>("it") is { } it && Exact.Length(it.Feet - hero.Feet) < 10; var command = journey.Guide(); if (way == "never" || way == "shoot" || way == "leave" && hidden) command = default;
        if (way == "leave" && hidden) hero.Place(world, hero.Feet + new Vector3(0, .1f, -.02f), hero.Yaw); if (way == "light" && hidden) hero.Lit = true;
        // Somebody who walks slowly through them.
        if (way == "walk") { command = default; hero.Place(world, hero.Feet + new Vector3(0, .1f, -1.3f / 60), 0); hero.Speed = 1.3f; }
        if (way == "shoot" && tick == 60 && !shot) { shot = true; flock.Birds[0].Hurt(world, new(hero.Eye, new(0, 0, -1), .4f, "shot", "hero") { At = flock.Birds[0].Head }); }
        journey.Tick(command); if (flock.Hushed) hushed++; cover = MathF.Max(cover, flock.Cover); foreach (var cue in world.Cues) { if (cue.Name == "squawk") cries++; if (cue.Name == "snap") bites++; if (cue.Name == "wound") wounds++; if (cue.Name == "catch") { end = "it found him"; } }
        for (int i = 0; i < flock.Birds.Count; i++) { if (Exact.Length(flock.Birds[i].Feet - hero.Feet) < .45f) inside++; for (int k = 0; k < i; k++) least = MathF.Min(least, Exact.Length(flock.Birds[i].Feet - flock.Birds[k].Feet)); }
        if (journey.Phase == Phase.Fallen || world.Lost != null) { end = $"lost: {world.Lost ?? "fallen"}"; break; } if (world.Chapter.Number != 12 || way == "walk" && hero.Feet.Z < -68) { end = "through"; break; }
    }
    Console.WriteLine($"{way,-6} {tick / 60f,5:0.0} s, {end}. Cover {cover:0.00}, silent {hushed / 60f:0.0} s, {cries} cries, {bites} bites, {wounds} wounds, life {world.Needs.Life:0.00}, two birds at least {least:0.00} m apart, a bird inside the player for {inside} ticks");
}
