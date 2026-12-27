using System.Numerics;
using System.Runtime.CompilerServices;
using static MantisProject.Exact;

namespace MantisProject;

/// <summary>
/// The next corner on foot toward a point: out of the door, round the house, through the hole in the wall. A marker that only shows a goal behind a wall sends people into the wall.
/// It looks at what stands there and at nothing else, changes nothing in the game, and searches a few steps at a time, so that no picture waits for it. Until it has found a way it says the point itself.
/// </summary>
internal static class Bends
{
    /// <summary>How far it looks, in metres. Farther away the roads lead.</summary>
    public const float Most = 60;
    private const float Cell = .5f; private const int Nodes = 9000, Each = 10;
    private sealed class Now
    {
        public Vector3 To, From; public long At = -9999; public List<Vector3> Way = []; public bool Free; public long Asked; public Vector3? Corner;
        public Dictionary<(int, int), (Vector3 At, (int, int) Before, float Cost)>? Seen; public PriorityQueue<(int, int), float> Open = new(); public (int, int) Best; public float Least;
    }
    private static readonly ConditionalWeakTable<ProjectGame, Now> Games = [];

    /// <summary>Where to go first to get there. The same height over the ground as a marker has: a chest's.</summary>
    public static Vector3 Next(ProjectGame w, Vector3 to)
    {
        // What lies above the hall of roots cannot be reached by walking under it.
        if (Pass.Roots.Out(w, to) is { } up) to = up;
        var feet = w.Hunter.Feet; float far = Far(feet, to); if (far is < 1.6f or > Most || w.Hunter.Seated) return to; var n = Games.GetValue(w, _ => new());
        // It begins again when the goal is another one, or when one has gone some way since.
        if (Far(n.To, to) > .8f || MathF.Abs(n.To.Y - to.Y) > 1.5f) { n.To = to; n.Way = []; n.Seen = null; n.At = -9999; n.Corner = null; }
        if (n.Seen == null && (w.Tick < n.At || w.Tick - n.At > 40 && (n.Way.Count == 0 || Off(n, feet) > 2.5f) || w.Tick - n.At > 1200))
        {
            n.At = w.Tick; n.Free = Straight(w, feet, to); if (n.Free) (n.Way, n.Corner) = ([], null);
            else { n.From = feet; n.Seen = new() { [(0, 0)] = (feet, (0, 0), 0) }; n.Open.Clear(); n.Open.Enqueue((0, 0), far); n.Best = (0, 0); n.Least = Left(feet, to); }
        }
        long since = w.Tick - n.Asked; n.Asked = w.Tick; if (n.Seen != null) Search(w, n, Each * (int)Math.Clamp(since, 1, 15));
        if (n.Free || n.Way.Count == 0) return to;
        // It holds still until one is there or cannot see it any more: a marker that jumps leads nobody.
        if (n.Corner is { } old && Far(old, feet) > .9f && Straight(w, feet, old, .3f)) return old + new Vector3(0, 1.2f, 0);
        // Of the whole way only the last point that one can walk to straight on.
        int near = 0; for (int i = 1; i < n.Way.Count; i++) if (Far(n.Way[i], feet) < Far(n.Way[near], feet)) near = i;
        int next = Math.Min(near + 1, n.Way.Count - 1); while (next < n.Way.Count - 1 && Far(n.Way[next], feet) < 1 && (Far(n.Way[next], feet) < .35f || Straight(w, feet, n.Way[next + 1], .3f))) next++; /* A mark at one's feet leads nobody on, but the step beside the wall is not left out. */ for (int step = 24; step >= 3; step /= 2) { int i = Math.Min(near + step, n.Way.Count - 1); if (Straight(w, feet, n.Way[i], .3f)) { next = i; break; } }
        if (next == n.Way.Count - 1 && Far(n.Way[next], to) < 2.5f) { n.Corner = null; return to; } n.Corner = n.Way[next]; return n.Way[next] + new Vector3(0, 1.2f, 0);
    }

    private static float Off(Now n, Vector3 feet) { float least = 99; foreach (var p in n.Way) least = MathF.Min(least, Far(p, feet)); return least; }
    private static float Left(Vector3 p, Vector3 to) => Far(p, to) + 2 * MathF.Max(0, MathF.Abs(to.Y - 1.1f - p.Y) - 1.4f);
    /// <summary>The leaves of a shut gate stand in no plan.</summary>
    private static bool Shut(ProjectGame w, Vector3 a, Vector3 b) => Wanderer.Barred(w, a, b);
    /// <summary>Two walls that are too close to each other push one to and fro, and a single step looks as if it went through.</summary>
    private static bool Stands(Vector3 p) => Ground.Free(p, .33f);
    private static bool Straight(ProjectGame w, Vector3 from, Vector3 to, float near = 1.1f)
    {
        var p = from; int most = (int)(Far(from, to) / .25f) + 6; for (int i = 0; i < most; i++) { var by = Flat(to - p); float left = Length(by); if (left < near) return Left(p, to) < near + .3f; var q = Ground.Walk(p, Scale(by, MathF.Min(.25f, left) / left), .36f); q = q with { Y = Ground.Floor(q) }; if (left - Far(q, to) < MathF.Min(.10f, left * .4f) || Shut(w, p, q) || !Stands(q)) return false; p = q; }
        return false;
    }
    private static void Search(ProjectGame w, Now n, int most)
    {
        var seen = n.Seen!; bool done = false; for (int k = 0; k < most && !done; k++)
        {
            if (seen.Count > Nodes || !n.Open.TryDequeue(out var at, out _)) { done = true; break; }
            var (p, _, cost) = seen[at]; float left = Left(p, n.To); if (left < n.Least) (n.Least, n.Best) = (left, at); if (left < 1.2f) { done = true; break; }
            // A step may end a little beside its point: a door is narrower than two points, and one is pushed into its middle.
            for (int d = 0; d < 9; d++)
            {
                int x = d % 3 - 1, z = d / 3 - 1; var key = (at.Item1 + x, at.Item2 + z); if (d == 4 || seen.ContainsKey(key)) continue; var goal = new Vector3(n.From.X + key.Item1 * Cell, p.Y, n.From.Z + key.Item2 * Cell); var q = p;
                for (int i = 0; i < 4; i++) { var by = Flat(goal - q); float far = Length(by); if (far < .03f) break; q = Ground.Walk(q, Scale(by, MathF.Min(.27f, far) / far), .36f); q = q with { Y = Ground.Floor(q) }; }
                if (Far(q, goal) > .26f || Shut(w, p, q) || !Stands(q)) continue; float to = cost + (x != 0 && z != 0 ? 1.42f : 1) * Cell; seen[key] = (q, at, to); n.Open.Enqueue(key, to + 1.3f * Left(q, n.To));
            }
        }
        if (!done) return; var way = new List<Vector3>(); for (var at = n.Best; at != (0, 0); at = seen[at].Before) way.Add(seen[at].At); way.Reverse(); (n.Way, n.Seen, n.At, n.Corner) = (way, null, w.Tick, null);
    }
}
