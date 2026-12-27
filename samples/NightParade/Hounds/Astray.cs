using System.Numerics;
using MantisProject.Island;
using static MantisProject.Exact;

namespace MantisProject.Hounds;

/// <summary>What one sees in the dog before one knows what lies there.</summary>
internal enum Moods { Funny, Sad, Danger }

/// <summary>
/// Small things that lie from sixty to two hundred metres off the roads, each made or lost by somebody, and the ways to them. The dog knows them, see <see cref="Amble"/>. Each has its trail on the ground too,
/// so that one finds it without him. Nothing here is counted or listed for the player. briefs/follow-the-dog.md has all of them.
/// Facts: "dog.not.NAME" is the day on which one did not come along, "astray.NAME" how it ended.
/// </summary>
internal static class Astray
{
    /// <param name="Road">Where the way begins: the road, and how many metres along it.</param>
    /// <param name="Stays">He goes back there, also when one has seen all of it.</param>
    /// <param name="Room">How close he goes.</param>
    internal sealed record Lead(string Name, Moods Mood, int Road, float S, Vector3 To, float Room, float Bend, float Clear, bool Stays = false)
    {
        private Vector3? _from; public Vector3 From => _from ??= Flat(Roadside.On(Road, S));
        /// <summary>How far the way swings to the right of the straight line, after this part of it.</summary>
        public float Aside(float t) => Bend * (MathF.Sin(MathF.PI * t) + .45f * MathF.Sin(MathF.Tau * 2 * t) * t * (1 - t) * 4);
        private Vector3[]? _way;
        /// <summary>From the edge of the road to the thing itself, a point for each metre. Nobody goes straight through a wood.</summary>
        public Vector3[] Way
        {
            get
            {
                if (_way != null) return _way; var a = Roadside.On(Road, S); var to = Flat(To - a); float far = Length(to); var on = Unit(to); var side = Right(on); int n = (int)far; var way = new Vector3[n + 1];
                for (int i = 0; i <= n; i++) { float t = i / (float)n; way[i] = Ground.On(a + Scale(on, far * t) + Scale(side, Aside(t))); }
                return _way = way;
            }
        }
        public float Length => Way.Length - 1;
    }

    public static readonly Lead Snare = new("snare", Moods.Sad, Roadside.Coast, 310, new(-283, 0, -1), 5, 3.5f, 3.2f), Child = new("child", Moods.Sad, Roadside.Coast, 805, new(-120, 0, 510), 3.5f, -4, 4.5f), Paper = new("paper", Moods.Danger, Roadside.Pass, 895, new(-1128, 0, -268), 6, 5, 4), Grave = new("grave", Moods.Sad, 0, 130, new(-108, 0, -202), 1.9f, 4, 3.6f, true), Monkeys = new("monkeys", Moods.Funny, 8, 740, new(-1624, 0, -145), 3.6f, 3, 4.6f), Sled = new("sled", Moods.Funny, Roadside.Pass, 660, new(-940.56f, 0, -550.13f), 1.4f, 3, 3.4f), Loot = new("loot", Moods.Funny, 10, 300, new(-911, 0, 412), 5.5f, 4, 4.6f), Forgot = new("forgot", Moods.Funny, 3, 580, new(-261, 0, 237), 3.4f, 4, 5), Fort = new("fort", Moods.Funny, 2, 175, new(-319, 0, -459), 6.2f, 4, 6.4f), Well = new("well", Moods.Danger, 5, 285, new(-568, 0, 656), 4, 4, 4.2f), Knots = new("knots", Moods.Danger, 6, 662, new(-957, 0, 547), 2.5f, 4, 4), Bees = new("bees", Moods.Danger, 6, 810, new(-1064, 0, 520), 4.5f, 5, 6.4f), Five = new("five", Moods.Sad, 6, 940, new(-1222, 0, 466), 3.6f, 7, 6.2f), Slats = new("slats", Moods.Funny, 8, 260, new(-1454, 0, 306), 4, 5, 4.4f), Refuge = new("refuge", Moods.Danger, Roadside.Coast, 640, new(-74, 0, 273), 4.6f, 5, 6.5f);
    public static readonly Lead[] All = [Snare, Child, Paper, Grave, Monkeys, Sled, Loot, Forgot, Fort, Well, Knots, Bees, Five, Slats, Refuge];

    /// <summary>For stages and tests: it does not wait a quarter of an hour.</summary>
    [ThreadStatic] internal static bool Eager;
    public static string Day(ProjectGame w) => (w.Tick / (24 * 60 * 60)).ToString();
    public static bool Done(ProjectGame w, string name) => w.Fact("astray." + name) != "";

    /// <summary>What begins here, if it has not ended yet and nobody walked past it today.</summary>
    public static Lead? Near(ProjectGame w, Vector3 feet)
    {
        bool taken = Hounds.Grave.Taken(w); foreach (var l in All) if (Far(w.Hunter.Feet, l.Way[0]) < 17 && Along(l, feet).S < 14 && (l == Grave ? taken || !Done(w, l.Name) : !taken && !Done(w, l.Name)) && w.Fact("dog.not." + l.Name) != Day(w) && (l != Fort || Hounds.Fort.Open(w))) return l; return null;
    }
    /// <summary>The one before which one stands already.</summary>
    public static Lead? Here(ProjectGame w) { foreach (var l in All) if (Far(w.Hunter.Feet, l.To) < l.Room + 8 && (l.Stays ? !Hounds.Grave.Rested(w) : !Done(w, l.Name)) && (l != Fort || Hounds.Fort.Open(w))) return l; return null; }
    public static Vector3 Point(Lead l, float s) { var way = l.Way; s = Math.Clamp(s, 0, way.Length - 1.001f); int i = (int)s; return Ground.On(Mix(way[i], way[i + 1], s - i)); }
    public static (float S, float Off) Along(Lead l, Vector3 p) { var way = l.Way; int best = 0; float off = 1e9f; for (int i = 0; i < way.Length; i++) if (Far(way[i], p) is var d && d < off) (best, off) = (i, d); return (best, off); }
    /// <summary>Where feet have gone nothing stands in the way, and around each of the places it is open. Asked while the island is planted, for every tree and bush.</summary>
    public static bool Tended(Vector3 p)
    {
        foreach (var l in All)
        {
            var a = l.From; var on = l.To - a; float dx = p.X - l.To.X, dz = p.Z - l.To.Z; if (dx * dx + dz * dz < l.Clear * l.Clear) return true; float long_ = on.X * on.X + on.Z * on.Z, t = ((p.X - a.X) * on.X + (p.Z - a.Z) * on.Z) / long_; if (t is < 0 or > 1) continue;
            // The way swings no further than this, and most plants of the island stand beyond it.
            float side = (p.X - a.X) * -on.Z + (p.Z - a.Z) * on.X, most = 1.45f * MathF.Abs(l.Bend) + 1.4f; if (side * side > most * most * long_) continue;
            float off = side / MathF.Sqrt(long_) - l.Aside(t); if (off * off < 1.7f) return true;
        }
        return false;
    }
    /// <summary>Which way one looks there on the way from the road.</summary>
    public static Vector3 On(Lead l, float s) => Unit(Flat(Point(l, s + 1) - Point(l, s - 1)));

    /// <summary>How his body shows it.</summary>
    public static string? Shows(Moods mood, string does, bool stands) => mood switch
    {
        Moods.Funny => stands ? does == "point" ? "listen" : "come" : null,
        Moods.Sad => does == "there" ? stands ? "grieves" : "glum" : "glum",
        _ => stands ? does == "behind" ? "fear" : does == "there" ? "danger" : "harks" : does == "behind" ? "fear" : null
    };

    /// <summary>Whether somebody who follows the dog goes through here. No tree stands so close to that way: the branches of a spruce begin below the eyes, and one would see nothing but them.</summary>
    public static bool Follows(Vector3 p, float room = 2.4f) { foreach (var l in All) { var a = l.Way[0]; if (Ground.SegmentFar(p, a, l.Way[^1]) > MathF.Abs(l.Bend) * 1.5f + 3) continue; foreach (var q in l.Way) if (Far(q, p) < room) return true; } return false; }

    /// <summary>Where one stands at the start of a way, and looks along it.</summary>
    public static (Vector3 At, double Yaw) Stage(ProjectGame w, Lead l, string[] words)
    {
        Eager = true; w.Facts["seen.ridge"] = "1"; float s = words.Contains("close") ? l.Length - l.Room - 1.5f : words.Contains("half") ? l.Length * .5f : -1; if (s < 0) { var from = Roadside.On(l.Road, l.S - 14); var d_ = l.Way[0] - from; return (from, Math.Atan2(-d_.X, -d_.Z)); }
        var at = Point(l, s); var d = l.Way[^1] - at; return (at, Math.Atan2(-d.X, -d.Z));
    }
}
