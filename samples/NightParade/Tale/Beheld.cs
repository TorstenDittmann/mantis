using System.Numerics;
using System.Runtime.CompilerServices;
using static MantisProject.Exact;

namespace MantisProject.Tale;

/// <summary>
/// Everybody whom one has met on this island walks in the last night, and whoever is missing leaves a gap that nobody closes. Whom one has killed is not there. The bearer who froze before the shut gate goes along as his cape, as it stood there,
/// until somebody hangs it up where people count him. And when it is quiet round about at the end, those great ones come out to the edge of the wood with whom one has settled. They have not fought. When the last one has fallen, they lie down as well.
/// </summary>
internal static class Beheld
{
    /// <summary>The row without those who are dead.</summary>
    internal static Parade.Walker[] Left(ProjectGame w, IEnumerable<Parade.Walker> all) => [.. all.Where(a => !(a.Kind == Parade.Kind.Kappa && w.Fact("hunt.mill") == "killed") && !(a.Kind == Parade.Kind.Lamp && a.Seed == 11 && w.Fact("hunt.lantern") == "killed"))];

    /// <summary>Whether this one is only a cape.</summary>
    internal static bool Cape(ProjectGame w, Parade.Walker a) => a.Seed == 33 && w.Fact("roads.lost") != "" && w.Fact("left.cape") != "hung";

    private sealed class Now { public Great.Quiet[] All = []; public Vector3[] At = []; public int Lies, Ticks; }
    private static readonly ConditionalWeakTable<Parade.Now, Now> Games = [];
    internal static (Vector3[] At, int Lies) Of(Parade.Now n) => Games.TryGetValue(n, out var g) ? (g.At, g.Lies) : ([], 0);

    /// <summary>In the dark, as soon as nobody comes any more. Up is how many still stand there.</summary>
    internal static void Tick(ProjectGame w, Parade.Now n, bool quiet, int up)
    {
        if (!quiet) return;
        if (!Games.TryGetValue(n, out var g))
        {
            Games.Add(n, g = new()); var h = w.Hunter; var who = new[] { "sarugami", "ape", "tengu", "satori", "lord" }.Where(id => Great.Quiet.Friend(w, id)).Take(2).ToArray(); var all = new List<Great.Quiet>(); var taken = new List<Vector3>();
            foreach (string id in who)
            {
                // They are there when one turns round. Nobody sees them come.
                for (int i = 0; i < 60; i++)
                {
                    float turn = (i % 2 == 0 ? 1 : -1) * (1.75f + .07f * (i / 2)), far = 8.5f + i % 3; var (s, c) = SinCos(turn); var way = Flat(h.Ahead); way = new(way.X * c - way.Z * s, 0, way.X * s + way.Z * c); var at = Ground.On(h.Feet + Scale(Unit(way), far));
                    if (Math.Abs(at.Y - h.Feet.Y) > 2.2f || taken.Any(t => Far(t, at) < 4.5f) || !Room(at) || !Seen(h.Feet, at)) continue; if (taken.Count == 0) w.Cue("breath", at + new Vector3(0, 1.4f, 0), .7f); taken.Add(at); all.Add(new(w, id, at, h.Feet - at)); break;
                }
            }
            (g.All, g.At) = ([.. all], [.. taken]);
        }
        g.Ticks++; if (up == 0) g.Lies++; foreach (var one in g.All) one.Tick(Math.Clamp(g.Lies / 600f, 0, 1));
    }
    /// <summary>Whether nothing thick stands between here and there.</summary>
    private static bool Seen(Vector3 from, Vector3 to) { var at = from; var way = Flat(to - from); int steps = (int)(Length(way) / .3f); for (int i = 0; i < steps; i++) { var next = Ground.Walk(at, Scale(way, 1f / steps), .3f); if (Far(next, at) < .2f) return false; at = next; } return Far(at, to) < 1; }
    private static bool Room(Vector3 at)
    {
        for (int k = 0; k < 8; k++) { var (s, c) = SinCos(k * MathF.Tau / 8); var step = new Vector3(s * 1.3f, 0, c * 1.3f); if (Far(Ground.Walk(at, step, .4f), at) < 1.1f) return false; } return true;
    }
    internal static void Draw(Canvas canvas, ProjectGame w) { if (w.Running is not Parade || !Games.TryGetValue(Parade.Of(w), out var g)) return; foreach (var one in g.All) one.Draw(canvas); }
}
