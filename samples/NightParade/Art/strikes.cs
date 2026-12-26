#!/usr/bin/env dotnet
// How a blow looks in a real fight: eight pictures from just before it lands until its paint is dry, three ticks between two.
// Usage: dotnet run -c Release --file samples/NightParade/Art/strikes.cs -- STAGE                          lists every blow of that fight: tick, what, by or at whom
//        dotnet run -c Release --file samples/NightParade/Art/strikes.cs -- STAGE OUT.png TICK [every] [width]   draws eight pictures from four ticks before that tick
#:project ../Game.csproj
#:project ../../../src/Mantis.Native/Mantis.Native.csproj
#:property PublishAot=false
#:property AssemblyName=rounds
using Mantis.Native;
using MantisProject;

int at = args.Length > 2 ? int.Parse(args[2]) : 0, step = args.Length > 3 ? int.Parse(args[3]) : 3, width = args.Length > 4 ? int.Parse(args[4]) : 800, height = width * 9 / 16, until = at > 0 ? at + 30 * step : 60 * 60 * 5;
var g = new ProjectGame { Staged = args[0], Output = new(width, height) }; g.Reset(); var hands = new Pilot(g, 11, .8f);
if (at == 0)
{
    object? last = null; int parry = 999, block = 999; float hurt = 0;
    while (g.Tick < until)
    {
        g.StepCommand(hands.Think()); var h = g.Hunter; string who = g.Rival?.GetType().Name ?? g.Ape.Mood.ToString();
        if (h.Blows.Count > 0 && !Equals(last, h.Blows[^1])) { var b = h.Blows[^1]; last = b; Console.WriteLine($"{g.Tick} {(b.Heavy ? "heavy" : "light")} {h.Way} on {b.Who?.GetType().Name}, {b.Who?.Health:F0} left"); }
        if (h.SinceParry < parry && h.SinceParry < 5) Console.WriteLine($"{g.Tick} parry {who}"); if (h.SinceBlock < block && h.SinceBlock < 5) Console.WriteLine($"{g.Tick} block {who}"); (parry, block) = (h.SinceParry, h.SinceBlock); hurt = h.SinceHurt;
    }
    Console.WriteLine($"until {g.Tick}, {g.Running?.Id} {g.Chapter}"); return;
}
foreach (float _ in g.Loading()) { } using var host = new NativeHost(width, height, true, "Night Parade", "review"); string folder = Directory.CreateTempSubdirectory().FullName; int shot = 0;
while (g.Tick < at + 7 * step - 4)
{
    g.StepCommand(hands.Think()); if (g.Tick < at - 24) continue;
    if (g.Tick == at - 24) { for (int i = 0; i < 25; i++) { g.DrawFrame(true, 16 / 9f, 0, 1); Thread.Sleep(80); } host.ResetHistory(); }
    int since = g.Tick - (at - 4); host.Draw(g.DrawFrame(true, 16 / 9f, 0, 1), since >= 0 && since % step == 0 ? Path.Combine(folder, $"{shot++}.png") : null);
}
Console.WriteLine(folder);
