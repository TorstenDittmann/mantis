#!/usr/bin/env dotnet
// What the processor does for each picture of a place, piece by piece, in the middle of many: the rules of the game, then the scene. It draws without a graphics card.
// Usage: dotnet run -c Release --file samples/NightParade/Art/pieces.cs -- place:momiji@20.5 place:amagaura@15 ... [--pictures 200] [--fewest .1 (ms)]
#:project ../Game.csproj
#:property PublishAot=false
#:property AssemblyName=rounds
using System.Diagnostics;
using MantisProject;

string Take(string name, string other) { int at = Array.IndexOf(args, name); if (at < 0) return other; string value = args[at + 1]; args = [.. args[..at], .. args[(at + 2)..]]; return value; }
int pictures = int.Parse(Take("--pictures", "200")); double fewest = double.Parse(Take("--fewest", ".1"), System.Globalization.CultureInfo.InvariantCulture);
static double Middle(IEnumerable<double> of) { var all = of.Order().ToArray(); return all.Length == 0 ? 0 : all[all.Length / 2]; }
foreach (string place in args)
{
    var game = new ProjectGame { Staged = place, Output = new(1920, 1080) }; game.Reset();
    for (int i = 0; i < 90; i++) game.StepCommand(i == 29 ? new(Held: Mantis.Game.PlayerButtons.Jump, Pressed: Mantis.Game.PlayerButtons.Jump) : default);
    for (int i = 0; i < 40; i++) { game.StepCommand(default); game.DrawFrame(true, 16 / 9f, 0, .5f); if (i < 20) Thread.Sleep(80); }
    Weight.Took = []; var rules = new List<double>(); var scenes = new List<double>(); var took = new Dictionary<string, List<double>>(); var let = new Dictionary<string, long>();
    for (int i = 0; i < pictures; i++)
    {
        long a = Stopwatch.GetTimestamp(); game.StepCommand(default); long b = Stopwatch.GetTimestamp(); game.DrawFrame(true, 16 / 9f, 0, .5f);
        rules.Add(Stopwatch.GetElapsedTime(a, b).TotalMilliseconds); scenes.Add(Stopwatch.GetElapsedTime(b).TotalMilliseconds);
        Weight.Took.Add(("before and after", scenes[^1] - Weight.Took.Where(p => !p.Piece.StartsWith("MADE")).Sum(p => p.Took), 0));
        foreach (var piece in Weight.Took.GroupBy(p => p.Piece)) { if (!took.TryGetValue(piece.Key, out var list)) took[piece.Key] = list = []; list.Add(piece.Sum(p => p.Took)); let[piece.Key] = let.GetValueOrDefault(piece.Key) + piece.Sum(p => p.Let); }
    }
    Weight.Took = null;
    // What keeps out rain and moves makes the map of the rain anew in every picture.
    Mantis.Rendering.Batch[] One() { game.StepCommand(default); return [.. game.DrawFrame(true, 16 / 9f, 0, .5f).Batches]; }
    var first = One().GroupBy(b => (b.Id, b.Mesh)).ToDictionary(g => g.Key, g => g.SelectMany(b => b.Instances).ToArray());
    var moved = One().Where(b => b.Mesh.Skin == null && (b.Passes & Mantis.Rendering.RenderPass.Shadow) != 0 && (b.ShadowCascades & 1) != 0 && b.InstanceRevision == 0).GroupBy(b => (b.Id, b.Mesh)).Where(g => !first.TryGetValue(g.Key, out var was) || !was.SequenceEqual(g.SelectMany(b => b.Instances))).Select(g => g.Key.Id ?? "?").Distinct();
    Console.WriteLine($"   moves and throws a shadow: {string.Join(" ", moved)}");
    Console.WriteLine($"{place}: rules {Middle(rules):F2} ms, scene {Middle(scenes):F2} ms, lets go {let.Values.Sum() / pictures / 1024} KB");
    foreach (var (piece, list) in took.OrderByDescending(p => Middle(p.Value))) if (Middle(list) >= fewest) Console.WriteLine($"   {piece,-22}{Middle(list),7:F2} ms {let[piece] / pictures / 1024,6} KB");
}
