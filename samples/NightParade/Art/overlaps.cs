#!/usr/bin/env dotnet
// Faces that lie in the same plane flicker. This stands at every place of the island, looks around, and lists them: who with whom, where, and how far to move one. The check itself is src/Mantis.Rendering/SurfaceOverlaps.cs.
// Usage: dotnet run -c Release --file samples/NightParade/Art/overlaps.cs -- [words that the place must contain ...] [--all: also what nobody can see from there] [--part 1/4: only every fourth place, to run four at the same time] [--hour 13]
#:project ../Game.csproj
#:property PublishAot=false
#:property AssemblyName=rounds
using System.Globalization; using System.Numerics; using Mantis.Rendering; using MantisProject; using MantisProject.Island;
string Take(string name, string other) { int at = Array.IndexOf(args, name); if (at < 0) return other; string value = args[at + 1]; args = [.. args[..at], .. args[(at + 2)..]]; return value; }
string hour = Take("--hour", "13"); var part = Take("--part", "1/1").Split('/').Select(int.Parse).ToArray(); bool every = args.Contains("--all"); args = [.. args.Where(a => a != "--all")];
var once = new ProjectGame { Output = new(1280, 720) }; once.Reset(); foreach (float _ in once.Loading()) { }
var inside = new Dictionary<string, Dictionary<string, bool>>(); var found = new Dictionary<string, (double Seen, double Area, double Gap, double Move, string Where, int Times)>(); int n = 0, looks = 0;
foreach (var place in Isle.Places)
{
    if (args.Length > 0 && !args.Any(place.Id.Contains)) continue; if (n++ % part[1] != part[0] - 1) continue;
    float r = MathF.Min(place.Radius * .55f, 30); var clock = System.Diagnostics.Stopwatch.StartNew(); int here = 0;
    foreach (var (x, z) in new (float, float)[] { (0, 0), (r, 0), (-r, 0), (0, r), (0, -r) })
        try
        {
            var game = new ProjectGame { Staged = string.Create(CultureInfo.InvariantCulture, $"at:{place.At.X + x:F1},{place.At.Z + z:F1},0@{hour}"), Output = new(1280, 720) }; game.Reset(); for (int i = 0; i < 90; i++) game.StepCommand(i == 29 ? new(Held: Mantis.Game.PlayerButtons.Jump, Pressed: Mantis.Game.PlayerButtons.Jump) : default);
            for (int turn = 0; turn < 4; turn++)
            {
                game.Hunter.Yaw = game.Hunter.YawBefore = turn * Math.PI / 2; var scene = Whole(game); looks++;
                foreach (var o in SurfaceOverlaps.Find(scene, 1280, 720, 200, 60).Overlaps)
                {
                    var b0 = scene.Batches[o.First.Draw]; if (!inside.TryGetValue(string.Join(" + ", new[] { o.First.ObjectId, o.Second.ObjectId }.Order(StringComparer.Ordinal)), out var spots)) inside[string.Join(" + ", new[] { o.First.ObjectId, o.Second.ObjectId }.Order(StringComparer.Ordinal))] = spots = [];
                    foreach (var p in o.Places) if (Matrix4x4.Invert(b0.Instances[p.FirstInstance].Model with { M44 = 1 }, out var back)) { var l = Vector3.Transform(new(p.Position[0], p.Position[1], p.Position[2]), back); var d = Vector3.TransformNormal(new(o.Normal[0], o.Normal[1], o.Normal[2]), back); string spot = string.Create(CultureInfo.InvariantCulture, $"({l.X:F2} {l.Y:F2} {l.Z:F2}) {p.Area:F2} m2"); spots[spot] = spots.GetValueOrDefault(spot) || p.Seen; }
                    double seen = o.Places.Where(p => p.Seen).Sum(p => p.Pixels); if (seen <= 0 && !every) continue; here++;
                    string key = string.Join(" + ", new[] { o.First.ObjectId, o.Second.ObjectId }.Order(StringComparer.Ordinal)); var p0 = o.Places.Where(p => p.Seen || every).MaxBy(p => p.Pixels)!; found.TryGetValue(key, out var was);
                    found[key] = (Math.Max(was.Seen, seen), Math.Max(was.Area, o.Area), Math.Max(was.Gap, o.Gap), Math.Max(was.Move, o.Move), seen >= was.Seen || was.Where == null ? string.Create(CultureInfo.InvariantCulture, $"{place.Id} eye {game.Hunter.Eyes:F1} turn {turn * 90} at {p0.Position[0]:F2} {p0.Position[1]:F2} {p0.Position[2]:F2} picture {p0.X:F2} {p0.Y:F2} normal {o.Normal[0]:F2} {o.Normal[1]:F2} {o.Normal[2]:F2}") : was.Where, was.Times + 1);
                }
            }
        }
        catch (Exception e) when (e is InvalidOperationException or ArgumentException) { Console.WriteLine($"{place.Id}: {e.Message}"); }
    Console.WriteLine($"{place.Id}: {here} in {clock.Elapsed.TotalSeconds:F0} s");
}
Console.WriteLine($"{looks} looks. Pixels, square metres, gap, move, times:");
foreach (var (key, o) in found.OrderByDescending(f => f.Value.Seen)) Console.WriteLine($"{o.Seen,7:F0} {o.Area,8:F2} {o.Gap,7:F4} {o.Move,7:F4} {o.Times,4} {key} | {o.Where}\n          in its own space, * for seen: {string.Join(", ", inside[key].OrderByDescending(s => s.Value).Take(14).Select(s => (s.Value ? "*" : "") + s.Key))}{(inside[key].Count > 14 ? $" and {inside[key].Count - 14} more" : "")}");

// Houses are made beside the play and come when they are ready, so this draws until nothing more comes.
static Scene Whole(ProjectGame game) { int known = -1, same = 0; for (int i = 0; i < 200 && same < 4; i++) { var scene = game.DrawFrame(true, 16f / 9, 0, 1); same = scene.Batches.Count == known ? same + 1 : 0; known = scene.Batches.Count; if (same < 4) Thread.Sleep(30); } return game.DrawFrame(true, 16f / 9, 0, 1); }
