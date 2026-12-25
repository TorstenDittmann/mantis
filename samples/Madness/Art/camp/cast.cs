#!/usr/bin/env dotnet
// Make every sculpture of the camp and the cave, and keep it in Art/camp/casts, where the game reads it. Run this after each change to one of their shapes.
// Usage: dotnet run -c Release samples/Madness/Art/camp/cast.cs
#:property PublishAot=false
#:property AssemblyName=play
#:project ../../Game.csproj
using System.Runtime.CompilerServices;
using MantisProject;
using Path = System.IO.Path;

Casts.Folder = Path.Combine(Path.GetDirectoryName(Here())!, "casts"); foreach (string old in Directory.GetFiles(Casts.Folder, "*.cast")) File.Delete(old);
DrillSite.Shapes(); Frozen.Shapes(); foreach (string stage in (string[])["cave", "graves"]) { var world = new World(); new Journey(world).Reset(stage); foreach (var place in world.Level.Places) if (place is Hollow or Traces or SixGraves or LastTraces or CampGround) foreach (float _ in place.Load(world)) { } }
foreach (string line in Casts.Made) Console.WriteLine(line); Console.WriteLine($"{Casts.Made.Count} casts, {Directory.GetFiles(Casts.Folder).Sum(f => new FileInfo(f).Length) / 1024} KB");
static string Here([CallerFilePath] string file = "") => file;
