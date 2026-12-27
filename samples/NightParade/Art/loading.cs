#!/usr/bin/env dotnet
// What is made behind the loading bar: each step with its time, and the houses that were made in it. It draws without a graphics card.
// Usage: dotnet run -c Release --file samples/NightParade/Art/loading.cs -- [least milliseconds of a step]
#:project ../Game.csproj
#:property PublishAot=false
#:property AssemblyName=rounds
using System.Diagnostics; using MantisProject; using MantisProject.Homes;
var waited = new Dictionary<string, double>(); double least = args.Length > 0 ? double.Parse(args[0]) : 400; House.Took = []; Backstage.Took = []; Weight.Took = []; var g = new ProjectGame(); g.Reset(); var clock = Stopwatch.StartNew(); double was = 0; int step = 0; var all = new List<(string Id, string What, double Ms, int K)>();
void Step(string what)
{
    double now = clock.Elapsed.TotalMilliseconds; var made = House.Took!.ToArray(); House.Took!.Clear(); all.AddRange(made); var parts = Weight.Took!.ToArray(); Weight.Took!.Clear(); foreach (var p in parts) if (p.Piece.StartsWith("MADE")) waited[p.Piece[5..]] = waited.GetValueOrDefault(p.Piece[5..]) + p.Took;
    if (now - was > least) Console.WriteLine($"{what,-34} {(now - was) / 1000,5:0.00} s | {string.Join(", ", parts.Where(p => !p.Piece.StartsWith("MADE")).GroupBy(p => p.Piece).Select(p => (p.Key, Ms: p.Sum(q => q.Took))).OrderByDescending(p => p.Ms).Take(5).Select(p => $"{p.Key} {p.Ms:0}"))} || {string.Join(", ", made.OrderByDescending(m => m.Ms).Take(8).Select(m => $"{m.Id}/{m.What} {m.Ms:0}"))}"); was = clock.Elapsed.TotalMilliseconds; step++;
}
foreach (float _ in g.Loading()) Step("bar " + step); Console.WriteLine($"-- the pictures begin at {clock.Elapsed.TotalSeconds:0.0} s"); foreach (var _ in g.Looks(true, 16 / 9f)) { Step(ProjectGame.LookedAt); if (g.LooksEnough) break; }
Console.WriteLine($"{clock.Elapsed.TotalSeconds:0.0} s, {step} steps, houses {all.Sum(m => m.Ms) / 1000:0.0} s of work, {all.Count} copies"); foreach (var m in all.GroupBy(m => m.Id).Select(m => (m.Key, Ms: m.Sum(q => q.Ms), K: m.Sum(q => q.K), What: string.Join("+", m.Select(q => q.What)))).OrderByDescending(m => m.Ms).Take(70)) Console.WriteLine($"  {m.Key,-30} {m.Ms,6:0} ms {m.K,5}k {m.What}");
Console.WriteLine("beside: " + string.Join(", ", Backstage.Took.OrderByDescending(p => p.Value).Take(20).Select(p => $"{p.Key} {p.Value / 1000:0.0}")));
Console.WriteLine($"the picture itself waited {waited.Values.Sum() / 1000:0.0} s: " + string.Join(", ", waited.OrderByDescending(p => p.Value).Take(60).Select(p => $"{p.Key} {p.Value:0}")));
