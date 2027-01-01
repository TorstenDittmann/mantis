#!/usr/bin/env dotnet
// Can one read it, and does one see where to go? Follower plays from the title, and this looks over its shoulder.
// Usage: dotnet run -c Release --file samples/NightParade/Art/reads.cs -- [SEED] [MINUTES]
// SHORT: words that were gone before a slow reader (three words a second, and one second to find them) was done. BEHIND: the mark was at the back for more than four seconds on the way. SAME: one and the same line for more than forty seconds, and nothing said meanwhile.
#:project ../Game.csproj
#:property PublishAot=false
#:property AssemblyName=rounds
using System.Numerics;
using MantisProject;
int seed = args.Length > 0 ? int.Parse(args[0]) : 1; long most = 3600L * (args.Length > 1 ? int.Parse(args[1]) : 14); var g = new ProjectGame { Output = new(960, 540) }; g.Reset(); var p = new Follower(g, seed);
var shelf = new MantisProject.Tale.Shelf(); List<MantisProject.Tale.Shelf.Row> rows = []; string goal = ""; long goalAt = 0, news = 0; int behind = 0, bad = 0; string At() => $"{g.Tick / 3600.0,5:0.00} min";
float Needs(string t) => 1 + t.Split(' ', StringSplitOptions.RemoveEmptyEntries).Length / 3f;
void Gone(string kind, string text, long since) { float stood = (g.Tick - since) / 60f; if (text != "" && stood < Needs(text) * .85f) { bad++; Console.WriteLine($"{At()} SHORT {kind} {stood:0.0} s of {Needs(text):0.0}: {text}"); } }
while (g.Tick < most)
{
    g.StepCommand(p.Think()); if (g.Stage != Stage.Play) continue;
    string now = MantisProject.Tale.Goals.Current(g)?.Do ?? ""; shelf.Follow(g);
    foreach (var r in rows) if (!shelf.Rows.Contains(r)) Gone(r.Voice ? "voice" : "line", r.Text, r.At);
    foreach (var r in shelf.Rows) if (!rows.Contains(r)) { news = g.Tick; Console.WriteLine($"{At()}       {(r.Voice ? '"' : '.')} {r.Text}"); } rows = [.. shelf.Rows];
    if (now != goal) { Gone("goal", goal, goalAt); Console.WriteLine($"{At()} GOAL {now}"); (goal, goalAt) = (now, g.Tick); news = g.Tick; }
    if (g.Tick - news == 60 * 40) { bad++; Console.WriteLine($"{At()} SAME for 40 s: {goal}"); }
    if (g.Rival == null && MantisProject.Tale.Goals.Current(g)?.At is { } at && Exact.Far(at, g.Hunter.Feet) > 3 && Vector3.Dot(Exact.Unit(Exact.Flat(at - g.Hunter.Feet)), Exact.Flat(g.Hunter.Sight)) < .1f) { if (++behind == 240) { bad++; Console.WriteLine($"{At()} BEHIND for 4 s: {goal}"); } } else behind = 0;
}
Console.WriteLine($"{bad} places to look at");
