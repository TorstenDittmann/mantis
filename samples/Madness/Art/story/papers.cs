#!/usr/bin/env dotnet
// Take every paper like a player: stand before it, look at it, press, read, put it down.
// Usage: dotnet run samples/Madness/Art/story/papers.cs
#:property PublishAot=false
#:property AssemblyName=script
#:project ../../Game.csproj
using Mantis.Game;
using MantisProject;

int bad = 0;
foreach (var (id, stage) in ((string, string)[])[("list", "night:table"), ("dogs", "night:walls"), ("wind", "night:storm"), ("names", "birds:bird"), ("way", "petrol:room")])
{
    var world = new World(); var journey = new Journey(world); journey.Reset(stage); var handle = world.Level.Handle("paper-" + id); if (handle == null) { Console.WriteLine($"{id}: is not there"); bad++; continue; }
    PlayerCommand press = new(Held: PlayerButtons.Interact, Pressed: PlayerButtons.Interact); bool read = false, floats = false; string? from = null;
    // Somebody can stand on at least one side of it.
    for (int k = 0; k < 12 && !read; k++)
    {
        double way = k * Math.PI / 6; var feet = world.Level.On(handle.At.X + (float)Math.Sin(way) * 1.1f, handle.At.Z - (float)Math.Cos(way) * 1.1f); if (!world.Level.Sees(feet + new System.Numerics.Vector3(0, 1.6f, 0), handle.At + new System.Numerics.Vector3(0, .03f, 0))) continue;
        world.Hero.Place(world, feet, 0); var to = handle.At - world.Hero.Eye; world.Hero.Yaw = Math.Atan2(to.X, -to.Z); world.Hero.Pitch = Math.Atan2(to.Y, Math.Sqrt(to.X * to.X + to.Z * to.Z)); journey.Tick(default); journey.Tick(press); read = journey.Reading == id && journey.Phase == Phase.Book; from = $"{k * 30} degrees";
    }
    floats = Math.Abs(world.Level.Floor(handle.At, .1f).Y - handle.At.Y) > .03f || id != "way" && handle.At.Y - world.Level.Floor(handle.At + new System.Numerics.Vector3(.8f, 0, 0), .1f).Y < .3f && handle.At.Y - world.Level.Floor(handle.At - new System.Numerics.Vector3(.8f, 0, 0), .1f).Y < .3f;
    if (read) { for (int t = 0; t < 40; t++) journey.Tick(default); journey.Tick(press); }
    bool down = journey.Phase == Phase.Play && world.Facts.Contains("read." + id); for (int t = 0; t < 3; t++) journey.Tick(default);
    bool ok = read && down && !floats; if (!ok) bad++; Console.WriteLine($"{id}: {(ok ? "taken, read and put down" : $"WRONG, read {read}, down {down}, on the ground {floats}")}, from {from}, {handle.At}");
}
Console.WriteLine($"{bad} wrong"); return bad;
