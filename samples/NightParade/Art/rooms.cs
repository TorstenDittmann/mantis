#!/usr/bin/env dotnet
// Every room one can walk into, and what the hands and the ears find there. Usage: dotnet run -c Release --file samples/NightParade/Art/rooms.cs -- [place]
#:project ../Game.csproj
#:property PublishAot=false
#:property AssemblyName=rounds
using System.Numerics; using MantisProject; using MantisProject.Island; using Mantis.Game;
foreach (var place in Isle.Places)
{
    if (args.Length > 0 && !args.Contains(place.Id)) continue; var plan = place.Plan; float r = place.Radius + 12; const float cell = .5f; int n = (int)(2 * r / cell); 
    bool In(Block b, Vector3 p, out float low, out float high) { var (x, z) = b.Inside(p); (low, high) = (b.Bottom, b.Top); return Math.Abs(x) <= b.Half.X && Math.Abs(z) <= b.Half.Z; }
    // Free to stand, and a wall on nearly every side.
    bool Closed(Vector3 p) { int hit = 0; for (int k = 0; k < 24; k++) { var way = new Vector3(MathF.Cos(k * MathF.Tau / 24), 0, MathF.Sin(k * MathF.Tau / 24)); for (float t = .25f; t < 8; t += .2f) if (plan.Blocks.Any(b => Math.Abs(b.Middle.X - p.X) < 12 && Math.Abs(b.Middle.Z - p.Z) < 12 && In(b, p + way * t, out float l, out float h) && l < p.Y && h > p.Y)) { hit++; break; } } return hit >= 20; }
    var free = new Dictionary<(int, int), float>();
    for (int i = 0; i < n; i++) for (int j = 0; j < n; j++)
    {
        var p = Ground.On(place.At + new Vector3((i + .5f) * cell - r, 0, (j + .5f) * cell - r)); var all = new List<(float Low, float High)>(); foreach (var b in plan.Blocks) if (Math.Abs(b.Middle.X - p.X) < 9 && Math.Abs(b.Middle.Z - p.Z) < 9 && In(b, p, out float l, out float h)) all.Add((l, h)); if (all.Count == 0) continue;
        foreach (float floor in all.Select(a => a.High).Append(p.Y).Order()) { if (floor < p.Y - .1f || all.Any(a => a.Low < floor + 1.7f && a.High > floor + .05f)) continue; if (!Closed(p with { Y = floor + 1.25f })) continue; free[(i, j)] = floor; break; }
    }
    var seen = new HashSet<(int, int)>(); foreach (var start in free.Keys)
    {
        if (!seen.Add(start)) continue; var room = new List<(int, int)>(); var next = new Queue<(int, int)>([start]); while (next.TryDequeue(out var at)) { room.Add(at); foreach (var (x, z) in ((int, int)[])[(1, 0), (-1, 0), (0, 1), (0, -1)]) { var q = (at.Item1 + x, at.Item2 + z); if (free.ContainsKey(q) && Math.Abs(free[q] - free[at]) < .55f && seen.Add(q)) next.Enqueue(q); } } if (room.Count < 14) continue;
        Vector3 Stand((int, int) c) => new(place.At.X + (c.Item1 + .5f) * cell - r, free[c], place.At.Z + (c.Item2 + .5f) * cell - r); var middle = room.Select(Stand).Aggregate(Vector3.Zero, (a, b) => a + b) / room.Count; var found = new SortedDictionary<string, string>();
        foreach (float hour in (float[])[10, 13, 18, 21.5f, 3])
        {
            var g = new ProjectGame { Staged = FormattableString.Invariant($"at:{middle.X:0.0},{middle.Z:0.0},0@{hour}"), Output = new(160, 90) }; g.Reset(); for (int i = 0; i < 600 && g.Stage == Stage.Title; i++) g.StepCommand(i == 40 ? new(Held: PlayerButtons.Jump, Pressed: PlayerButtons.Jump) : default);
            foreach (string f in (string[])["hunt.ape=killed", "ape.terms=1", "hunt.wake=none", "hunt.home=none", "hunt.mill=killed", "mill.terms=1", "mill.paid=1", "hunt.night=none"]) { var q = f.Split((char)61); g.Facts[q[0]] = q[1]; } g.Chapter = Chapter.Free; g.Noticed = []; for (int i = 0; i < 12; i++) g.StepCommand(default); for (int k = 0; k < room.Count; k += Math.Max(1, room.Count / 14)) { var p = Stand(room[k]); g.Hunter.Feet = g.Hunter.FeetBefore = p; for (int i = 0; i < 3; i++) g.StepCommand(default); foreach (var h in g.Noticed ?? []) if (Vector3.Distance(h.At, p + Vector3.UnitY) < 4.5f && room.Any(c => Exact.Far(Stand(c), h.At) < .9f)) found[h.Id + " \"" + h.Text + "\""] = found.GetValueOrDefault(h.Id + " \"" + h.Text + "\"", "") + (found.GetValueOrDefault(h.Id + " \"" + h.Text + "\"", "").Contains($" {hour:0}") ? "" : $" {hour:0}"); }
        }
        Console.WriteLine(FormattableString.Invariant($"{place.Id,-10} {room.Count * cell * cell,4:0} m2 at {middle.X:0.0}, {middle.Y:0.0}, {middle.Z:0.0}: ") + (found.Count == 0 ? "NOTHING" : string.Join("; ", found.Select(f => f.Key + " @" + f.Value))));
    }
}
