#!/usr/bin/env dotnet
// How a blow looks in a real fight: eight pictures from just before it lands until its paint is dry, three ticks between two.
// Usage: dotnet run -c Release --file samples/NightParade/Art/strikes.cs -- STAGE                          lists every blow of that fight: tick, what, by or at whom
//        dotnet run -c Release --file samples/NightParade/Art/strikes.cs -- STAGE OUT.png TICK [every] [width]   draws eight pictures from four ticks before that tick
// NIGHT_STAGE=STAGE as well lets those play who know how to answer one enemy, WET=refuses plays with the woman on the rainy road, and SEED=3 is another player.
// BEFORE=60 begins so many ticks before it instead, to see whether one can read a blow that comes.
#:project ../Game.csproj
#:project ../../../src/Mantis.Native/Mantis.Native.csproj
#:property PublishAot=false
#:property AssemblyName=rounds
using Mantis.Native;
using Mantis.Game;
using MantisProject;

int at = args.Length > 2 ? int.Parse(args[2]) : 0, step = args.Length > 3 ? int.Parse(args[3]) : 3, width = args.Length > 4 ? int.Parse(args[4]) : 800, height = width * 9 / 16, lead = int.Parse(Environment.GetEnvironmentVariable("BEFORE") ?? "4"), until = at > 0 ? at + 30 * step : 60 * 60 * 5;
var g = new ProjectGame { Staged = args[0], Output = new(width, height) }; g.Reset(); var pilot = new Pilot(g, int.Parse(Environment.GetEnvironmentVariable("SEED") ?? "11"), .8f);
bool near = Environment.GetEnvironmentVariable("NEAR") != null; var wet = Environment.GetEnvironmentVariable("WET") is { } how ? new MantisProject.Yokai.WetWomanGuide(how) : null; PlayerCommand Think() => near && g.Foes.Where(f => f.Here).MinBy(f => Exact.Far(f.Feet, g.Hunter.Feet)) is { } to ? Goes(to) : wet == null ? pilot.Think() : wet.Press(g);
// NEAR=1 only walks up to the nearest foe, stops two steps before it and looks at it.
PlayerCommand Goes(Foe foe) { var h = g.Hunter; var d = foe.Heart - h.Eyes; double yaw = Math.IEEERemainder(Math.Atan2(-d.X, -d.Z) - h.Yaw, Math.Tau), pitch = Math.Atan2(d.Y, Math.Sqrt(d.X * d.X + d.Z * d.Z)) - h.Pitch; return new(MoveY: Exact.Far(foe.Feet, h.Feet) > 1.6f ? 1 : 0, LookX: -Math.Clamp(yaw * .22, -.09, .09), LookY: Math.Clamp(pitch * .14, -.05, .05)); } if (wet != null) g.StepCommand(new(Held: PlayerButtons.Jump, Pressed: PlayerButtons.Jump));
if (at == 0)
{
    object? last = null; int parry = 999, block = 999; float hurt = 999; var begun = new HashSet<Foe>();
    while (g.Tick < until)
    {
        g.StepCommand(Think()); var h = g.Hunter; string who = g.Rival?.GetType().Name ?? g.Ape.Mood.ToString();
        if (h.Blows.Count > 0 && !Equals(last, h.Blows[^1])) { var b = h.Blows[^1]; last = b; Console.WriteLine($"{g.Tick} {(b.Heavy ? "heavy" : "light")} {h.Way} on {b.Who?.GetType().Name}, {b.Who?.Health:F0} left"); }
        if (h.SinceParry < parry && h.SinceParry < 5) Console.WriteLine($"{g.Tick} parry {who}"); if (h.SinceBlock < block && h.SinceBlock < 5) Console.WriteLine($"{g.Tick} block {who}"); if (h.SinceHurt < hurt && h.SinceHurt < 5) Console.WriteLine($"{g.Tick} hurt {who}"); (parry, block) = (h.SinceParry, h.SinceBlock); hurt = h.SinceHurt;
        foreach (var foe in g.Foes) { bool comes = foe.Here && foe.Soon >= 0; if (comes && begun.Add(foe)) Console.WriteLine($"{g.Tick} winds up {foe.GetType().Name}, lands in {foe.Soon}"); else if (!comes) begun.Remove(foe); }
    }
    Console.WriteLine($"until {g.Tick}, {g.Running?.Id} {g.Chapter}"); return;
}
foreach (float _ in g.Loading()) { } using var host = new NativeHost(width, height, true, "Night Parade", "review"); string folder = Directory.CreateTempSubdirectory().FullName; int shot = 0;
while (g.Tick < at + 7 * step - lead + 1)
{
    g.StepCommand(Think()); if (g.Tick < at - lead - 20) continue;
    if (g.Tick == at - lead - 20) { for (int i = 0; i < 25; i++) { g.DrawFrame(true, 16 / 9f, 0, 1); Thread.Sleep(80); } host.ResetHistory(); }
    int since = g.Tick - (at - lead); host.Draw(g.DrawFrame(true, 16 / 9f, 0, 1), since >= 0 && since % step == 0 ? Path.Combine(folder, $"{shot++}.png") : null);
}
Console.WriteLine(folder);
