#!/usr/bin/env dotnet
// Print how much of a fight a vampire hears from one place of the castle to another, with the doors shut and open, and check that doors and
// stairs matter as they should.
// Usage: dotnet run samples/Oathbreaker/Art/foes/ears.cs
#:project ../../Game.csproj
#:property PublishAot=false
#:property AssemblyName=bout
using System.Numerics;
using Mantis.Core;
using MantisProject;

var world = new World(); var start = Layout.Stages[0]; int failed = 0;
Hearing Hears(string from, Vector3 noise, string to, Vector3 ear, float radius, params string[] facts)
{
    world.Reset(new(start.Name, start.Feet, start.Yaw, facts)); var ears = new Ears(); ears.Follow(world.Facts);
    var heard = ears.Listen(ear, new Noise(noise, radius, 0), world.Level.Solids.ToArray(), .45f); Console.WriteLine($"{from} to {to}, {radius} m{(facts.Length > 0 ? ", " + string.Join(' ', facts) : "")}: {heard.Loudness:0.00} through {heard.Portals} openings, from {heard.Apparent:0.0}"); return heard;
}
void Check(bool holds, string what) { if (holds) return; failed++; Console.WriteLine("WRONG: " + what); }

const float Blades = 16; Vector3 yard = new(0, 1, -9), nave = new(0, 1.6f, -15), stairs = new(15.5f, 1, 5), foot = new(15.5f, Layout.CryptFloor + 1.6f, -11), graves = new(5.5f, Layout.CryptFloor + 1.6f, -21);
var shut = Hears("yard", yard, "nave", nave, Blades); var open = Hears("yard", yard, "nave", nave, Blades, "chapel-open");
Check(open.Loudness > shut.Loudness + .3f, "the chapel's door does not matter"); Check(open.Portals == 1, "it does not come through the open door");
var below = Hears("top of the stairs", stairs, "their foot", foot, 24); Check(below.Heard && below.Portals == 2, "a fight at the top of the stairs is not heard at their foot");
Check(Hears("yard", new(-9, 1, 10), "graves", graves, Blades) is { Heard: false }, "a fight in the yard wakes the crypt");
var near = Hears("crypt", new(12, Layout.CryptFloor + 1, -18), "graves", graves, Blades); Check(near is { Heard: true, Portals: 0 }, "a fight in the crypt is not heard there");
Check(Hears("vault", new(-4, Layout.CryptFloor + 1, -29), "graves", graves, Blades) is { Heard: true, Portals: 1 }, "a fight in the vault is not heard in the crypt");
Check(Hears("nave", new(0, 1, -36), "hall", new(0, Layout.HallFloor + 1.6f, -52), 24, "hall-open").Loudness > Hears("nave", new(0, 1, -36), "hall", new(0, Layout.HallFloor + 1.6f, -52), 24).Loudness, "the hall's doors do not matter");
Console.WriteLine(failed == 0 ? "The house carries sound as it should" : $"{failed} wrong"); return failed == 0 ? 0 : 1;
