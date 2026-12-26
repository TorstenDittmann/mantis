#!/usr/bin/env dotnet
// Runs along every road of the open island, past everything that stands there, and tells where the game would stop to make something. It draws without a graphics card, and keeps to PACE times the speed of a real game, so that what is made beside the game has as much time as it would have.
// A server's processor has a huge cache, and the collector then works rarely but long. Set DOTNET_GCgen0size=0x2000000 to measure what an ordinary computer does.
// Usage: dotnet run -c Release --file samples/NightParade/Art/journey.cs -- [least milliseconds] [hour] [first road] [last road]
#:project ../Game.csproj
#:property PublishAot=false
#:property AssemblyName=rounds
using System.Diagnostics;
using System.Globalization;
using MantisProject;
using MantisProject.Island;

double least = args.Length > 0 ? double.Parse(args[0], CultureInfo.InvariantCulture) : 25, pace = double.Parse(Environment.GetEnvironmentVariable("PACE") ?? "1.5", CultureInfo.InvariantCulture); string hour = args.Length > 1 ? args[1] : "10";
var beds = Isle.Beds.Select(b => b.ToArray()).ToArray(); int from = args.Length > 2 ? int.Parse(args[2]) : 0, to = args.Length > 3 ? int.Parse(args[3]) : beds.Length - 1;
{ var first = new ProjectGame(); first.Reset(); foreach (float _ in first.Loading()) { } /* The game shows these pictures too before one plays. Without them the road also pays for the compiler. */ foreach (var _ in first.Looks(true, 16 / 9f)) { } } Held("after loading");
using var kinds = new Kinds(); Weight.Took = []; Backstage.Took = []; var all = new List<double>(); var pieces = new Dictionary<string, (double Ms, int Times, string Where)>(); int stops = 0; double lost = 0; long bytes = 0, steps = 0, stepped = 0; double worstStep = 0, thought = 0; var let = new Dictionary<string, long>();
for (int r = from; r <= to; r++)
{
    var bed = beds[r]; var way = Exact.Unit(Exact.Flat(bed[1] - bed[0])); var c = CultureInfo.InvariantCulture;
    var game = new ProjectGame { Staged = string.Create(c, $"at:{bed[0].X:F1},{bed[0].Z:F1},0@{hour}") }; game.Reset(); var clock = Stopwatch.StartNew(); long began = game.Tick; var p = Ground.On(bed[0]); float ran = 0;
    void Step() { long mine = GC.GetAllocatedBytesForCurrentThread(); long at = Stopwatch.GetTimestamp(); bool starts = game.Tick - began == 29; game.StepCommand(starts ? new(Held: Mantis.Game.PlayerButtons.Jump, Pressed: Mantis.Game.PlayerButtons.Jump) : default); steps++; stepped += GC.GetAllocatedBytesForCurrentThread() - mine; worstStep = Math.Max(worstStep, Stopwatch.GetElapsedTime(at).TotalMilliseconds); thought += Stopwatch.GetElapsedTime(at).TotalMilliseconds; }
    // The first seconds after a jump belong to the loading, and do not count.
    for (int i = 0; i < 240; i++) { Step(); if (i % 3 == 0) game.DrawFrame(true, 16 / 9f, 0, .5f); Wait(); }
    for (int k = 1; k < bed.Length; k++)
        while (Exact.Far(Exact.Flat(p), Exact.Flat(bed[k])) > .15f)
        {
            var ahead = Exact.Unit(Exact.Flat(bed[k] - p)); way = Exact.Unit(way + Exact.Scale(ahead, .06f)); p = Ground.On(p + Exact.Scale(ahead, MathF.Min(MantisProject.Blade.Hunter.Run / 60, Exact.Far(Exact.Flat(p), Exact.Flat(bed[k]))))); ran += .098f;
            game.Hunter.FeetBefore = game.Hunter.Feet; game.Hunter.Feet = p; game.Hunter.Yaw = MathF.Atan2(-way.X, -way.Z); Step();
            if (game.Tick % 3 == 0) Look(r, ran); Wait();
        }
    void Look(int road, float metres)
    {
        long mine = GC.GetAllocatedBytesForCurrentThread(); var gc = GC.GetTotalPauseDuration(); long at = Stopwatch.GetTimestamp(); game.DrawFrame(true, 16 / 9f, 0, .5f); double took = Stopwatch.GetElapsedTime(at).TotalMilliseconds, paused = (GC.GetTotalPauseDuration() - gc).TotalMilliseconds; bytes += GC.GetAllocatedBytesForCurrentThread() - mine; all.Add(took); foreach (var (piece, _, b) in Weight.Took!) let[piece] = let.GetValueOrDefault(piece) + b;
        if (took < least) return; stops++; lost += took; var worst = Weight.Took!.GroupBy(q => q.Piece).Select(q => (q.Key, Ms: q.Sum(x => x.Took))).OrderByDescending(q => q.Ms).ToArray(); var near = Isle.Places.MinBy(q => Exact.Far(q.At, p))!; string name = paused > took / 2 ? "collector" : worst[0].Key;
        var old = pieces.GetValueOrDefault(name); pieces[name] = (old.Ms + took, old.Times + 1, old.Where ?? near.Id); Console.WriteLine($"road {road,2} {metres,5:F0} m {took,6:F0} ms, collector {paused,3:F0} | {string.Join(", ", worst.Take(3).Select(q => $"{q.Key} {q.Ms:F0}"))} | {Exact.Far(near.At, p):F0} m from {near.Id}");
    }
    void Wait() { double early = (game.Tick - began) / 60.0 / pace - clock.Elapsed.TotalSeconds; if (early > .004) Thread.Sleep((int)(early * 1000)); }
    Held($"after road {r}");
}
Console.WriteLine($"the collector came {GC.CollectionCount(0)} times, {GC.CollectionCount(1)} for the middle, {GC.CollectionCount(2)} for everything, {GC.GetTotalPauseDuration().TotalMilliseconds:F0} ms in all, {GC.GetTotalMemory(false) >> 20} MB alive");
all.Sort(); Console.WriteLine($"{all.Count} pictures, middle {all[all.Count / 2]:F1} ms, one in a hundred over {all[all.Count * 99 / 100]:F1} ms, {bytes / 1024 / Math.Max(1, all.Count)} KB let go in each; {stops} stops of {least} ms or more, {lost / 1000:F1} s in all");
Console.WriteLine("made beside the game: " + string.Join(", ", Backstage.Took!.OrderByDescending(q => q.Value).Take(25).Select(q => $"{q.Key} {q.Value / 1000:F1} s")));
Held("at the end");
static void Held(string when) { long whole = GC.GetTotalMemory(false), taken = Environment.WorkingSet; GC.Collect(2, GCCollectionMode.Aggressive, true, true); Console.WriteLine($"{when}: {GC.GetTotalMemory(false) >> 20} MB are needed, {whole >> 20} MB were kept, the program took {taken >> 20} MB"); }
if (thought == 0) Console.WriteLine("NOTHING WAS PLAYED");
foreach (var (piece, p) in pieces.OrderByDescending(q => q.Value.Ms)) Console.WriteLine($"  {piece}: {p.Times} times, {p.Ms:F0} ms, first near {p.Where}");
Console.WriteLine("let go in each picture: " + string.Join(", ", let.OrderByDescending(q => q.Value).Take(12).Select(q => $"{q.Key} {q.Value / 1024 / all.Count} KB")));
Console.WriteLine($"{steps} ticks, {stepped / 1024 / Math.Max(1, steps)} KB let go in each, {thought / Math.Max(1, steps):F2} ms on average, {worstStep:F0} ms at most");
Console.WriteLine("of the kinds: " + string.Join(", ", kinds.Bytes.OrderByDescending(q => q.Value).Take(12).Select(q => $"{q.Key} {q.Value / 1024 / all.Count} KB")));

/// <summary>Which types are let go. The runtime tells one in every hundred kilobytes.</summary>
sealed class Kinds : System.Diagnostics.Tracing.EventListener
{
    public readonly System.Collections.Concurrent.ConcurrentDictionary<string, long> Bytes = [];
    protected override void OnEventSourceCreated(System.Diagnostics.Tracing.EventSource source) { if (source.Name == "Microsoft-Windows-DotNETRuntime") EnableEvents(source, System.Diagnostics.Tracing.EventLevel.Verbose, (System.Diagnostics.Tracing.EventKeywords)1); }
    protected override void OnEventWritten(System.Diagnostics.Tracing.EventWrittenEventArgs e) { if (e.EventName?.StartsWith("GCAllocationTick") == true && e.Payload is [_, _, _, ulong bytes, _, string type, ..]) Bytes?.AddOrUpdate(type, (long)bytes, (_, old) => old + (long)bytes); }
}
