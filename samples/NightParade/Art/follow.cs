#!/usr/bin/env dotnet
// Can one play the whole game with nothing but the mark and the line? Core/Follower.cs goes where the mark is and presses what the line says.
// Usage: dotnet run -c Release --file samples/NightParade/Art/follow.cs -- SEED [MINUTES]
// It prints every goal with its time, and a FAULT wherever nothing has gone on for two minutes. It fails when there is a fault or when the game does not end.
#:project ../Game.csproj
#:property PublishAot=false
#:property AssemblyName=rounds
using MantisProject;
int seed = args.Length > 0 ? int.Parse(args[0]) : 1; long most = 3600L * (args.Length > 1 ? int.Parse(args[1]) : 300); var g = new ProjectGame { Output = new(160, 90) }; g.Reset(); var p = new Follower(g, seed); string last = "", kind = ""; int found = 0; long since = 0; var clock = System.Diagnostics.Stopwatch.StartNew(); int lines = 0; long none = 0, blank = 0;
while (g.Tick < most && !(g.Fact("parade.end") != "" && g.Running == null))
{
    g.StepCommand(p.Think()); for (; found < p.Faults.Count; found++) Console.WriteLine("FAULT " + p.Faults[found]);
    if (g.Tick % 1200 == 0 && Environment.GetEnvironmentVariable("PLACES") == "1") Console.WriteLine($"   {g.Tick / 60} s at {g.Hunter.Feet:0.0} left {MantisProject.Tale.Goals.Left(g):0} ahead {MantisProject.Tale.Goals.Ahead(g, 5):0.0} goal {MantisProject.Tale.Goals.Current(g)?.At:0.0} offer {g.Offer?.Id} {g.Hunter.Act} {g.Stage} {g.Chapter} {g.Running?.Id} voice '{g.Voice}' fresh '{g.Fresh}'");
    if (g.Tick % 12 != 0 || g.Stage != Stage.Play) continue; if (p.Now == "-") { none += 12; if (++blank == 5 * 90) Console.WriteLine($"NO GOAL for 90 s, {g.Tick / 3600.0:0.0} min, {g.Running?.Id} {(g.Running is { } r ? g.Fact("hunt." + r.Id) : "")} {g.Chapter}"); } else blank = 0;
    if (p.Now == last) continue; string id = p.Now.Split(':')[0]; if (id.EndsWith(".fight") && id == kind) { last = p.Now; continue; } kind = id; lines++; if (lines < 1500) Console.WriteLine($"{g.Tick / 3600.0,7:0.0} min {g.Hour,5:0.0} h  +{(g.Tick - since) / 60.0,4:0} s  {p.Now}"); last = p.Now; since = g.Tick;
}
bool ends = g.Fact("parade.end") != ""; Console.WriteLine($"seed {seed}: {(ends ? "end " + g.Fact("parade.end") : "NEVER ENDS")}, {g.Tick / 3600.0:0} min, {p.Faults.Count} faults, falls {g.Falls}, no goal {none / 60} s, played in {clock.Elapsed.TotalSeconds:0} s"); return ends && p.Faults.Count == 0 ? 0 : 1;
