using System.Numerics;
using static MantisProject.Exact;

namespace MantisProject;

/// <summary>Finds a way on foot around walls and through doors, for whoever plays by itself and for men who follow. It asks the solids, so it knows what fell or was built.</summary>
internal static class Paths
{
    private static readonly (int X, int Z)[] Steps = [(1, 0), (0, 1), (-1, 0), (0, -1), (1, 1), (-1, 1), (-1, -1), (1, -1)];

    /// <summary>Points from one place to another, or none if there is no way within reach of the search.</summary>
    /// <param name="close">How near is near enough.</param>
    /// <param name="sees">The end must also be seen from there, from the height of the eyes.</param>
    public static Vector3[] Find(Level level, Vector3 from, Vector3 to, float close = .5f, bool sees = false, int most = 24000)
    {
        if (Open(level, from, to) && !sees && MathF.Abs(from.Y - to.Y) < 1.5f) return [to];
        // The points of the search lie on a grid that begins under the feet. The door of a tent can fall between two of them, so look again with smaller steps, unless the one who asks has little time.
        var way = Search(level, from, to, close, sees, most, .5f); if (way.Length > 0) return way;
        // With little time a long way around a heap or a tower is found in strides.
        if (most < 2000) return Exact.Length((to - from) with { Y = 0 }) > 7 ? Search(level, from, to, MathF.Max(close, 1.2f), sees, most, 1.1f) : way; return Search(level, from, to, close, sees, most * 2, .3f);
    }

    private static Vector3[] Search(Level level, Vector3 from, Vector3 to, float close, bool sees, int most, float cell)
    {
        var floors = new Dictionary<(int, int), float> { [(0, 0)] = from.Y }; var came = new Dictionary<(int, int), (int, int)>(); var cost = new Dictionary<(int, int), float> { [(0, 0)] = 0 }; var next = new PriorityQueue<(int X, int Z), (float, int)>(); var closed = new HashSet<(int, int)>(); int order = 0;
        Vector3 Place((int X, int Z) c) => new(from.X + c.X * cell, floors[c], from.Z + c.Z * cell); float Left(Vector3 at) { float x = to.X - at.X, z = to.Z - at.Z; return MathF.Sqrt(x * x + z * z); }
        next.Enqueue((0, 0), (Left(from), 0)); while (next.TryDequeue(out var here, out _) && closed.Count < most)
        {
            if (!closed.Add(here)) continue; var at = Place(here);
            if (Left(at) < close && MathF.Abs(at.Y - to.Y) < 4 && (!sees || level.Sees(at + new Vector3(0, 1.6f, 0), to + Scale(at + new Vector3(0, 1.6f, 0) - to, .12f)))) return Straighten(level, [.. Back(here).Reverse().Select(Place)]);
            foreach (var (dx, dz) in Steps)
            {
                // Floor gives back what it was given where there is none, so ask from a little above, or level stone counts as a hole.
                var there = (here.X + dx, here.Z + dz); if (closed.Contains(there)) continue; var flat = new Vector3(from.X + there.Item1 * cell, at.Y + .013f, from.Z + there.Item2 * cell); var foot = level.Floor(flat, .9f, 1.4f); if (foot == flat || MathF.Abs(foot.Y - at.Y) > .42f || !Open(level, at, foot)) continue;
                float far = cost[here] + cell * (dx != 0 && dz != 0 ? 1.414f : 1); if (cost.TryGetValue(there, out float old) && old <= far) continue; (cost[there], came[there], floors[there]) = (far, here, foot.Y); next.Enqueue(there, (far + Left(foot) * 1.05f, ++order));
            }
        }
        return [];
        IEnumerable<(int, int)> Back((int, int) end) { for (var c = end; ; c = came[c]) { yield return c; if (!came.ContainsKey(c)) yield break; } }
    }

    /// <summary>Whether a body can go from one point to the next: at the knees and at the chest, on both shoulders.</summary>
    public static bool Open(Level level, Vector3 a, Vector3 b)
    {
        float x = b.X - a.X, z = b.Z - a.Z, n = MathF.Sqrt(x * x + z * z); if (n < 1e-4f) return true; var side = new Vector3(-z / n * .34f, 0, x / n * .34f);
        for (int k = -1; k <= 1; k++) { var s = Scale(side, k); if (!level.Sees(a + s + new Vector3(0, .55f, 0), b + s + new Vector3(0, .55f, 0)) || !level.Sees(a + s + new Vector3(0, 1.25f, 0), b + s + new Vector3(0, 1.25f, 0))) return false; } return true;
    }
    // Leave out points that need no turn.
    private static Vector3[] Straighten(Level level, Vector3[] way)
    {
        var kept = new List<Vector3>(); int at = 0; while (at < way.Length - 1) { int far = at + 1; for (int k = Math.Min(way.Length - 1, at + 24); k > at + 1; k--) if (Open(level, way[at], way[k])) { far = k; break; } kept.Add(way[far]); at = far; } return [.. kept];
    }
}
