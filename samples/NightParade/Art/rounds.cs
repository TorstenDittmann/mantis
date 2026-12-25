#!/usr/bin/env dotnet
// Let the pilot hunt and tell what happens.
// dotnet run -c Release samples/NightParade/Art/rounds.cs -- [seed] [skill] [hunts] [verdict] [fool]   one run, told event by event
// dotnet run -c Release samples/NightParade/Art/rounds.cs -- all [runs]               many runs of different skill, one line each
#:project ../Game.csproj
#:property PublishAot=false
#:property AssemblyName=rounds
using System.Diagnostics;
using MantisProject;
using MantisProject.Great;
using MantisProject.Island;

if (args is ["roads"])
{
    // Walk every road in both directions and stand on every place. A road that a body cannot walk is a mistake.
    int bad = 0;
    foreach (var bed in Isle.Beds)
        foreach (var way in new[] { bed, bed.Reverse().ToArray() })
        {
            var p = Ground.On(way[0]); int stuck = 0;
            foreach (var to in way.Skip(1))
            {
                int n = 0;
                while (Exact.Far(p, to) > 1.2f && n++ < 600) p = Ground.Walk(p, Exact.Scale(Exact.Unit(Exact.Flat(to - p)), .08f), .35f);
                if (n >= 600) { stuck++; Console.WriteLine($"stuck at {p:F1} on the way to {to:F1}, slope {Ground.Slope(p.X, p.Z):F2}"); p = Ground.On(to); }
            }
            bad += stuck;
        }
    float lowest = Isle.Places.Min(q => Ground.Height(q.At.X, q.At.Z));
    foreach (var q in Isle.Places) if (Ground.Height(q.At.X, q.At.Z) < Isle.Sea + 1) { bad++; Console.WriteLine($"{q.Id} is under water"); }
    Console.WriteLine($"{Isle.Beds.Count()} roads, {Isle.Places.Length} places, lowest {lowest:F1}, {bad} mistakes");
    return bad > 0 ? 1 : 0;
}
if (args is ["contract", var id, ..])
{
    // rounds.cs -- contract ID [runs]: every ending of one contract of the island, by players of different skill.
    int runs = args.Length > 2 ? int.Parse(args[2]) : 12; var lines = new string[runs];
    Parallel.For(0, runs, new() { MaxDegreeOfParallelism = 4 }, k =>
    {
        float skill = ((runs == 1 && args.Length > 3 ? int.Parse(args[3]) : k) % 4) switch { 0 => .35f, 1 => .55f, 2 => .75f, _ => .92f }; ProjectGame game = null!; var told = new List<string>(); string step = "";
        Pilot.Record(60 * 60 * 20, k * 7 + 1 + (runs == 1 && args.Length > 3 ? 7 * int.Parse(args[3]) : 0), skill, contract: id, watch: (g, _) => { game = g; if (g.Fact("hunt." + id) is var now && now != step && now != "") { step = now; told.Add($"{now} {g.Clock / 60}s"); } if (runs == 1 && g.Tick % 30 == 0 && !(g.Rival == null && g.Tick % 240 != 0)) Console.WriteLine($"{g.Tick,6} {step} at {g.Hunter.Feet:F1} offer {g.Offer?.Id} health {g.Hunter.Health:F0} {g.Hunter.Act} | {g.Rival} | {(g.LineTicks > 0 ? g.Line : "")} | {(g.VoiceTicks > 0 ? g.Voice : "")}"); });
        lines[k] = $"{k,3} skill {skill:F2} {(step is "killed" or "bound" or "settled" or "none" ? step : "None " + step),-8} falls {game.Falls}, damage {game.Taken,4:F0}, cuts {game.Hits,3} | {string.Join(", ", told)}";
    });
    foreach (string line in lines) Console.WriteLine(line); return lines.Any(l => l.Contains("None ")) ? 1 : 0;
}
if (args is ["all", ..])
{
    int runs = args.Length > 1 ? int.Parse(args[1]) : 12;
    var lines = new string[runs];
    Parallel.For(0, runs, new() { MaxDegreeOfParallelism = 4 }, k =>
    {
        float skill = (k % 4) switch { 0 => .35f, 1 => .55f, 2 => .75f, _ => .92f };
        int hunts = k / 4 % 3 + 1;
        ProjectGame game = null!;
        var spent = new int[7]; int last = 0, before = 0, blows = 0; string kind = "", named = ""; Ape ape = null!;
        Pilot.Record(60 * 60 * 40, k * 7 + 1, skill, (Verdict)(k % 3 + 1), k % 5 != 4, hunts, (g, _) => { game = g; if (g.Stage != Stage.Play) return; if (g.Ape != ape) { ape = g.Ape; before = 0; } if (g.Hunt == hunts - 1) { if (g.Ape.Blows > before) blows++; spent[(int)g.Chapter]++; last = g.Falls; kind = g.Nature.Name; named = g.RightName ? "right" : "wrong"; } before = g.Ape.Blows; });
        lines[k] = $"{k,3} skill {skill:F2} {kind,-9} named {named} {game.Verdict,-8} falls {last}, damage {game.Taken,4:F0}, cuts {game.Hits,3}, blows {blows,3} | litter {spent[0] / 60,3}s clearing {spent[1] / 60,3}s trail {spent[2] / 60,3}s ambush {spent[3] / 60,3}s den {spent[4] / 60,3}s";
    });
    foreach (string line in lines) Console.WriteLine(line);
    return 0;
}
string seen = "";
var clock = Stopwatch.StartNew();
int ticks = 0;
Pilot.Record(60 * 60 * 40, args.Length > 0 ? int.Parse(args[0]) : 3, args.Length > 1 ? float.Parse(args[1], System.Globalization.CultureInfo.InvariantCulture) : .8f, (Verdict)(args.Length > 3 ? int.Parse(args[3]) : 3), args.Length < 5, args.Length > 2 ? int.Parse(args[2]) : 1, watch: (g, c) =>
{
    ticks = (int)g.Tick;
    string now = $"{g.Chapter} {g.Ape.Mood} {g.Ape.Blow?.Name} dog {g.Dog.Mood} health {g.Hunter.Health / 10:F0} | {(g.LineTicks > 0 ? g.Line : "")} | {(g.VoiceTicks > 0 ? g.Voice : "")}";
    if (now == seen) return;
    seen = now;
    Console.WriteLine($"{g.Tick,6} {now} | ape {g.Ape.Health:F0} at {g.Ape.Feet:F1}, you {g.Hunter.Feet:F1} {g.Hunter.Act}");
});
Console.WriteLine($"{ticks} ticks in {clock.ElapsedMilliseconds} ms");
return 0;
