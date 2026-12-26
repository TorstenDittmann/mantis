#!/usr/bin/env dotnet
// Follow the loads on the ice of chapter 1 without a picture: who throws what, how far, who catches it, and what is lost.
// Usage: dotnet run -c Release --file samples/Madness/Art/loads.cs -- [--aim DEGREES]     --aim: the player looks so far beside the man to whom he throws, and swings for a random time
#:property PublishAot=false
#:property AssemblyName=play
#:project ../Game.csproj
using System.Numerics;
using Mantis.Game;
using MantisProject;

double beside = args is ["--aim", var d] ? double.Parse(d, System.Globalization.CultureInfo.InvariantCulture) * Math.PI / 180 : 0;
var world = new World(); var journey = new Journey(world); journey.Reset("south:beach"); var cargo = world.Level.Places.OfType<Cargo>().First(); var was = new Dictionary<string, (string Now, Vector3 At, int Tick)>(); int swings = 0, long_ = 0; bool held = false; string hint = "";
for (int tick = 0; tick < 7200 && journey.Phase == Phase.Play && world.Beat.Name == "beach"; tick++)
{
    var command = journey.Guide();
    // A clumsy one: he holds the button and lets go when he likes.
    if (beside != 0 && world.Role is Haul { Carried: not null } haul) { bool fires = (command.Held & PlayerButtons.Fire) != 0 || held; if (fires && !held) { held = true; swings++; long_ = 12 + swings * 37 % 60; command = command with { LookX = command.LookX + beside * (swings % 2 == 0 ? 1 : -1) }; } else if (held) command = command with { LookX = 0, LookY = 0 }; command = command with { Held = held && long_-- > 0 ? PlayerButtons.Fire : command.Held & ~PlayerButtons.Fire }; if (long_ < 0) held = false; } else held = false;
    journey.Tick(command); foreach (var (_, text) in world.Role.Prompts(world)) if (text != hint) Console.WriteLine($"{tick,6} reads: {hint = text}");
    foreach (var load in cargo.Loads)
    {
        string now = load.Now + (load.Now == Cargo.State.Saved ? $" by {load.Keeper}" : load.Edge > 0 ? " at the edge" : ""); if (was.TryGetValue(load.Name, out var before) && before.Now == now) continue; if (before.Now != null) Console.WriteLine($"{tick,6} {load.Name,-9}{before.Now,-14} -> {now,-18} at {load.At.X,6:0.0} {load.At.Y,5:0.0} {load.At.Z,6:0.0}   {Vector3.Distance(before.At, load.At),5:0.0} m in {(tick - before.Tick) / 60f:0.0} s   hero {world.Hero.Feet:0.0}"); was[load.Name] = (now, load.At, tick);
    }
}
Console.WriteLine($"{cargo.Loads.Count(l => l.Now == Cargo.State.Saved)} saved, {cargo.Loads.Count(l => l.Now == Cargo.State.Sunk)} sunk, of {cargo.Loads.Count}"); return 0;
