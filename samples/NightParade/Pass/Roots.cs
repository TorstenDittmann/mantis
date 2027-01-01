using System.Numerics;
using System.Runtime.CompilerServices;
using MantisProject.Homes;
using MantisProject.Island;
using static System.MathF;

namespace MantisProject.Pass;

/// <summary>
/// The hall of roots. Under a hill in the white valley lies somebody who gave of her own flesh, so that a village did not starve. They promised to bury her one day, and dug the grave.
/// Then they were hungry again. From outside it is a broken trunk on a mound. One finds the hall only by going down, and the light in it is hers.
/// While one looks, nothing moves. What grows does so behind one's back.
/// Facts: roots.read when one has read the names, roots.saw when one has seen the small marks, roots.asked when one has asked her, roots.gave when she has given, roots.took when one has cut without asking,
/// roots.grave is "closed" when she lies in it. The hunt sets hunt.roots.
/// </summary>
internal static partial class Roots
{
    /// <summary>One thin root that comes out of the floor: where, which way it leans, how high it gets, and how much of that it has reached.</summary>
    internal sealed class Shoot { public Vector3 At; public float Turn, High, Long; public int Seed; }
    /// <summary>What one game remembers. The hunt may set <see cref="Shut"/>, <see cref="Light"/> and <see cref="Rate"/> at any time.</summary>
    internal sealed class Now
    {
        /// <summary>For each of the six gaps in <see cref="Gaps"/> how far it has grown shut. From .6 on nobody gets through.</summary>
        public readonly float[] Shut = new float[6];
        /// <summary>How bright the sap is, from 0 to 1, how often it beats in a second, and how deep the beat goes.</summary>
        public float Light = .62f, Rate = .16f, Depth = .36f; /// <summary>The hunt lets the light go out and come back at once, and not slowly.</summary>
        public bool Snap;
        internal float Phase, PhaseBefore, Bright = .62f, BrightBefore = .62f; internal readonly List<Shoot> Shoots = []; internal bool[] Cut = new bool[Threads]; internal float[] Fell = new float[Threads]; internal long Stood; internal Vector3 Stands; internal int Own, Flinch, Gift = -1; internal long Looks;
    }
    internal const int Threads = 34;
    private static readonly ConditionalWeakTable<ProjectGame, Now> Games = [];
    public static void Forget(ProjectGame w) => Games.Remove(w);
    private static bool Is(ProjectGame w, string fact) => w.Fact("roots." + fact) == "1";
    private static Vector3 In(Vector3 p) => new(X0 + p.X, Level + p.Y, Z0 + p.Z); private static Vector3 In(float x, float y, float z) => In(new Vector3(x, y, z));
    private static Vector3 Low(float x, float z, float up = 0) => In(x, Bowl(x, z) + up, z);

    // ---------------------------------------------------------------- for the hunt

    /// <summary>The middle of the floor of the hall, the foot of the hollow in the north where she grows out of the wood, and the grave: its middle at the height of the floor.</summary>
    /// <summary>The way down, from the mouth beside the road to the floor before the board.</summary>
    internal static Vector3[] WayIn => [.. Enumerable.Range(0, (int)(Long / 2) + 1).Select(i => On(i * 2f)).Append(On(Long)).Select(m => In(m.X, 0, m.Y))];
    /// <summary>Under the hill, in the hall or on the way down, and not on the land above it.</summary>
    private static bool Under(Vector3 p, Vector3[] way) { if (Exact.Far(p, Middle) < 14 && p.Y < Middle.Y + 5) return true; int near = Nearest(p, way); return near > 2 && Exact.Far(way[near], p) < 2.6f && p.Y < Middle.Y + 5.6f; }
    private static int Nearest(Vector3 p, Vector3[] way) => Enumerable.Range(0, way.Length).MinBy(i => Exact.Far(way[i], p));
    /// <summary>Whoever is down here and wants to go somewhere else has to go up the way first: its next point. Null for everybody else.</summary>
    internal static Vector3? Out(ProjectGame w, Vector3 to)
    {
        var h = w.Hunter.Feet; if (Exact.Far(h, Middle) > 60 || h.Y > Middle.Y + 5.6f) return null; var way = WayIn; if (!Under(h, way) || Under(to with { Y = to.Y - 1.2f }, way)) return null;
        int near = Nearest(h, way); return (Exact.Far(way[near], h) > 2.6f ? way[near] : way[Math.Max(near - 3, 0)]) with { Y = h.Y + 1 };
    }
    public static Vector3 Middle => In(0, 0, 0); public static Vector3 Hollow => In(0, .4f, -10.4f); public static Vector3 Grave => In(0, 0, 0);
    /// <summary>A point of the floor, from its middle. And where a root of the hunt comes out of the ground behind a gap, t from one pillar to the other.</summary>
    public static Vector3 Bed(float x, float z) => Low(x, z);
    public static Vector3 Foot(int gap, float t) { Vector3 a = Pillars[Gaps[gap].A], b = Pillars[Gaps[gap].B]; float x = float.Lerp(a.X, b.X, t) * 1.22f, z = float.Lerp(a.Z, b.Z, t) * 1.22f; return Low(x, z, -.10f); }
    /// <summary>The six gaps that can grow shut, as numbers of the pillars at their sides. The one before the hollow and the one before the way in stay open.</summary>
    public static readonly (int A, int B)[] Gaps = [(0, 1), (2, 3), (3, 4), (4, 5), (6, 7), (7, 0)];
    public static Now Of(ProjectGame w) => Games.GetValue(w, _ => New());
    /// <summary>Whether she has been buried. Then nobody falls into the grave, and nothing grows.</summary>
    private static bool Buried(ProjectGame w) => w.Fact("roots.grave") == "closed";
    private static bool Over(ProjectGame w) => w.Fact("hunt.roots") is "killed" or "bound" or "settled" || Buried(w);
    /// <summary>The hunt runs. Then nobody asks her for anything, and the spade belongs to the hunt.</summary>
    private static bool Hunted(ProjectGame w) => w.Running is Great.Promise;
    /// <summary>Where the spade stands, and where one kneels before her.</summary>
    public static Vector3 Spade_ => In(Spade) + new Vector3(-.1f, .75f, .05f); public static Vector3 Kneels => Low(.35f, -5.1f);
    /// <summary>What closes the gaps: number of the gap, number in it, foot, way and length, from the middle of the floor.</summary>
    private static readonly Lazy<(int Gap, int K, Vector3 At, Vector3 Way, float Long)[]> Bars = new(() =>
    {
        var all = new List<(int, int, Vector3, Vector3, float)>(); for (int g = 0; g < Gaps.Length; g++) for (int k = 0; k < 14; k++)
        {
            Vector3 a = Pillars![Gaps[g].A], b = Pillars[Gaps[g].B]; float t = .10f + .80f * (k + .7f * Dice(g * 20 + k, 42)) / 14, bow = 1 + .06f * Sin(t * PI); float x = float.Lerp(a.X, b.X, t) * bow, z = float.Lerp(a.Z, b.Z, t) * bow, high = Roof(x, z), low = Bowl(x, z) - .05f; bool up = k % 3 != 1; float lean = .55f * (Dice(g * 20 + k, 43) - .5f); var along = Vector3.Normalize(new Vector3(b.X - a.X, 0, b.Z - a.Z));
            var from = new Vector3(x, up ? low : high + .1f, z); var to = new Vector3(x, up ? low + (high - low) * (.62f + .3f * Dice(g * 20 + k, 44)) : low + .5f, z) + along * lean; all.Add((g, k, from, Vector3.Normalize(to - from), Vector3.Distance(from, to)));
        } return [.. all];
    });
    /// <summary>The thin roots that hang from the roof: where they begin, and how long they are.</summary>
    internal static readonly Lazy<(Vector3 At, float Long)[]> Hung = new(() => [.. Enumerable.Range(0, Threads).Select(i => { float a = i * 2.39996f, e = .30f + .60f * Sqrt(Dice(i, 45)), x = RoomX * e * Cos(a), z = RoomZ * e * Sin(a), high = Roof(x, z); return (new Vector3(x, high + .05f, z), (high - Bowl(x, z)) * (.42f + .33f * Dice(i, 46))); })]);

    // ---------------------------------------------------------------- what happens

    private static Now New()
    {
        // Round the grave, on the way in, and beside the bowls.
        var n = new Now(); foreach (var (x, z) in ((float, float)[])[(-1.15f, -1.2f), (-1.2f, .2f), (1.2f, -.7f), (1.15f, 1.0f), (.5f, -2.0f), (-.55f, -2.05f), (-5.7f, 4.5f), (-6.5f, 5.3f), (-7.0f, 4.6f), (-1.5f, 6.1f), (1.35f, 6.6f), (-.9f, 7.5f), (.85f, 8.2f), (-.85f, 9.0f), (3.4f, -5.2f), (-3.5f, -5.0f)])
        { int k = n.Shoots.Count; n.Shoots.Add(new() { At = Low(x, z, -.03f), High = .30f + .42f * Dice(k, 47), Turn = Atan2(-x, -z) + .6f * (Dice(k, 48) - .5f), Seed = k, Long = .10f + .12f * Dice(k, 49) }); }
        if (n.Shoots.Count > 11) foreach (int k in (int[])[11, 12, 13]) { var s = n.Shoots[k]; s.At = s.At with { Y = Ground.Height(s.At.X, s.At.Z) - .03f }; } return n;
    }
    private static float Beat(Now n, float blend) { float p = n.PhaseBefore + (n.Phase - n.PhaseBefore) * blend, b = n.BrightBefore + (n.Bright - n.BrightBefore) * blend, q = p - Floor(p); return Max(0, b * (1 - n.Depth + n.Depth * (Exp(-Pow((q - .18f) / .09f, 2)) + .7f * Exp(-Pow((q - .42f) / .12f, 2))) * 1.6f)); }
    /// <summary>Whether the eyes of the hunter are on a point, or it is so far away that they would not see it move.</summary>
    private static bool Seen_(ProjectGame w, Vector3 at) { var to = at + new Vector3(0, .25f, 0) - w.Hunter.Eyes; float far = Exact.Length(to); return far < 24 && Exact.Dot(Exact.Scale(to, 1 / Max(far, .01f)), w.Hunter.Sight) > .42f; }

    /// <summary>Whoever stands down in the grave while it is filled cannot climb out over its walls: where they stand beside it. Null for everybody else.</summary>
    internal static Vector3? Pit(ProjectGame w) { var p = w.Hunter.Feet - Middle; return Abs(p.X) < 1.1f && Abs(p.Z) < 1.9f && p.Y < Bowl(p.X, p.Z) + .2f && p.Y < Bowl(-1.75f, 0) - .4f ? Low(-1.75f, p.Z * .5f) : null; }

    public static void Tick(ProjectGame w)
    {
        var h = w.Hunter; var p = h.Feet - Middle; var n = Of(w); n.PhaseBefore = n.Phase; n.BrightBefore = n.Bright; bool over = Over(w); float want = Buried(w) ? .46f : over ? .10f : n.Flinch > 0 ? .16f : n.Light; if (n.Flinch > 0) n.Flinch--; n.Bright += (want - n.Bright) * (n.Snap ? .16f : n.Flinch > 0 ? .06f : .012f); n.Phase += n.Rate / 60; if (n.Phase > 1000) { n.Phase -= 1000; n.PhaseBefore -= 1000; }
        for (int i = 0; i < Threads; i++) if (n.Fell[i] is > 0 and < 1) n.Fell[i] = Min(1, n.Fell[i] + 1 / 34f); if (Abs(p.X) > 18 || Abs(p.Z) > 18 || p.Y > Land + .5f) { n.Stood = 0; return; }
        Great.Promise.Goes_(w);
        // Nobody walks over a closed grave, and nobody goes through a gap that has grown shut.
        if (Buried(w) && Pit(w) is { } rim) h.Feet = rim; else if (Buried(w)) { float x = p.X / 1.35f, z = p.Z / 2.15f, d = Sqrt(x * x + z * z); if (d is < 1 and > .001f) h.Feet = Ground.Walk(h.Feet, new Vector3(p.X / d - p.X, 0, p.Z / d - p.Z), .34f); }
        for (int g = 0; g < Gaps.Length; g++) if (n.Shut[g] >= .6f)
        {
            Vector3 a = Pillars[Gaps[g].A] with { Y = 0 }, d = Pillars[Gaps[g].B] with { Y = 0 } - a; var q = h.Feet - Middle; float l = Exact.Length(d); d = Exact.Scale(d, 1 / l); float along = (q.X - a.X) * d.X + (q.Z - a.Z) * d.Z, off = (q.X - a.X) * -d.Z + (q.Z - a.Z) * d.X; if (along < 0 || along > l || Abs(off) > .60f) continue; float by = (off < 0 ? -.60f : .60f) - off; h.Feet = Ground.Walk(h.Feet, new Vector3(-d.Z * by, 0, d.X * by), .34f);
        }
        if (h.JustSwung) for (int i = 0; i < Threads; i++) { if (n.Cut[i]) continue; var (at, l) = Hung.Value[i]; if (at.Y - l > p.Y + 2.1f) continue; var to = Exact.Flat(at - p); if (Exact.Length(to) < 2.0f && Exact.Dot(h.Ahead, Exact.Unit(to)) > .45f) { n.Cut[i] = true; n.Fell[i] = .01f; w.Cue("twig", In(at with { Y = p.Y + 1.4f }), .7f); n.Bright = Max(.1f, n.Bright - .05f); } }
        if (over) return;
        // Whoever stands for a while leaves something behind.
        bool room = Room_(p.X, p.Z) < 0 && !(Abs(p.X) < 1.3f && Abs(p.Z) < 2.1f); if (Exact.Far(h.Feet, n.Stands) > .5f)
        {
            if (n.Stood > 270 && room) { var was = n.Stands; if (n.Shoots.All(s => Exact.Far(s.At, was) > .5f)) { var s = new Shoot { At = Low(was.X - X0, was.Z - Z0, -.03f), High = .26f + .2f * Dice(n.Own, 50), Seed = n.Own++ }; var to = h.Feet - was; s.Turn = Atan2(to.X, to.Z); if (n.Shoots.Count >= 26) n.Shoots.RemoveAt(16); n.Shoots.Add(s); } }
            n.Stands = h.Feet; n.Stood = 0;
        } else n.Stood++;
        // It grows only where nobody looks, and faster after a wound.
        bool grew = false; float fast = Is(w, "took") ? 1 / 340f : 1 / 700f; foreach (var s in n.Shoots) if (s.Long < 1 && Exact.Far(s.At, h.Feet) > .45f && !Seen_(w, s.At)) { s.Long = Min(1, s.Long + fast); grew = true; if (s.High < .5f || true) { var to = h.Feet - s.At; float turn = Atan2(to.X, to.Z) - s.Turn; turn -= Tau * Round(turn / Tau); s.Turn += turn * .006f; } } if (grew && w.Tick % 410 == 0) w.Cue("roots-grow", h.Feet - Exact.Scale(h.Ahead, 2.5f) + new Vector3(0, .3f, 0), .5f);
        // She gives nothing to anybody who watches her hands.
        if (Is(w, "asked") && !Is(w, "gave") && w.Fact("roots.had") == "") { if (!Seen_(w, Hands_)) n.Gift++; if (n.Gift > 200) { w.Facts["roots.gave"] = "1"; w.Cue("roots-grow", Hands_, .8f); } }
    }
    /// <summary>Where one kneels before the hollow, and where her gift lies.</summary>
    private static Vector3 Hands_ => Low(.35f, -5.1f, .30f);

    /// <summary>What to do here now, in one plain line, and where. Until she wakes: her fight is Great's. Tale puts it on the screen. Null when there is nothing to do here at the moment.</summary>
    internal static (string Do, Vector3 At)? Next(ProjectGame w)
    {
        if (w.Chapter == Chapter.Free && Great.Promise.Next(w) is { } fills) return fills;
        if (w.Chapter != Chapter.Free || w.Fact("roots.grave") != "" || w.Fact("hunt.roots") is not ("" or "wakes")) return null; var h = w.Hunter.Feet; 
        if (Exact.Far(h, Middle) > 12 || h.Y > Middle.Y + 3)
        {
            // First the mouth beside the road, then a few steps ahead on the way down.
            var way = WayIn; int near = Enumerable.Range(0, way.Length).MinBy(i => Exact.Far(way[i], h)); bool outside = Exact.Far(way[near], h) > 2.6f || near > 2 && h.Y > way[0].Y + 5.6f;
            return ("Go down into the hill under the broken trunk", outside ? Ground.On(way[0]) + new Vector3(0, .8f, 0) : (way[Math.Min(near + 2, way.Length - 1)] with { Y = h.Y + 1 }));
        }
        return !Is(w, "read") ? ("[look] Read the board at the head of the grave", In(Head) + new Vector3(0, 1.1f, .05f)) : !Is(w, "called") ? ("[look] Read the nineteen names aloud", In(Head) + new Vector3(.55f, .9f, .1f)) : null;
    }
    /// <summary>For whoever hangs on the rope below the branch.</summary>
    internal static IEnumerable<Handle> AtBough(ProjectGame w)
    {
        if (!w.Hunter.Hanging || w.Hunter.Over.Id != "bough") yield break;
        yield return new("roots.threads", Tied, "Look at the threads", g => { g.Facts["roots.threads"] = "1"; g.Cue("cloth", Tied, .4f); g.Tell("Nineteen threads, each tied with another knot. The lowest is as high as a child can climb on the shoulders of a child.", 420); }) { Reach = 2.0f };
    }
    public static IEnumerable<Handle> Handles(ProjectGame w)
    {
        var p = w.Hunter.Feet - Middle; if (Abs(p.X) > 18 || Abs(p.Z) > 18 || p.Y > Land - 2) yield break; bool over = Over(w); if (Hunted(w)) yield break;
        yield return new("roots.names", In(Head) + new Vector3(0, 1.1f, .05f), Is(w, "read") ? "Read the names again" : "Read the board", g => { bool again = Is(g, "read"); g.Facts["roots.read"] = "1"; g.Tell(again ? "Sen. Kume. Denzo. Kyubei. Umeno. Fourteen more. All nineteen are alive." : "“We will bury you when you have died.” Under it stand nineteen names, and no year.", 420); }) { Reach = 2.4f };
        yield return new("roots.spade", In(Spade) + new Vector3(-.1f, .75f, .05f), "Take the spade", g => g.Tell(Buried(g) ? "Somebody has cleaned it." : "It does not come out. A root holds the handle, as one holds the hand of a child.", 300)) { Reach = 2.2f };
        yield return new("roots.bowls", Low(Bowls.X, Bowls.Z - 1.2f, .15f), "Look at the bowls", g => g.Tell("Nineteen bowls. They are forty years old, and somebody has washed them this week.", 320)) { Reach = 2.3f };
        yield return new("roots.marks", In(Marks(false)), "Look at the marks", g => g.Tell("Teeth. The wood has closed over them, and there are new ones beside it.", 320)) { Reach = 1.9f };
        yield return new("roots.small", In(Marks(true)), "Look at the low marks", g => { g.Facts["roots.saw"] = "1"; g.Tell("These are smaller. The same mouth comes back a hand higher, and higher again.", 340); }) { Reach = 1.9f };
        if (over) yield break;
        if (Is(w, "read") && !Is(w, "called") && w.Fact("hunt.roots") == "") yield return new("roots.call", In(Head) + new Vector3(.55f, .9f, .1f), "Read the nineteen names aloud", g => { g.Facts["roots.called"] = "1"; }) { Reach = 2.4f };
        if (!Is(w, "asked") && !Is(w, "took")) yield return new("roots.ask", Hands_, "Ask her for something to eat", g => { g.Facts["roots.asked"] = "1"; var n = Of(g); n.Gift = 0; n.Rate = .30f; g.Tell("You say it aloud. Nothing moves while you look.", 300); }) { Reach = 2.3f };
        if (!Is(w, "took") && !Is(w, "asked")) yield return new("roots.cut", Low(1.75f, -5.3f, .75f), "Cut a piece from the root", g => { g.Facts["roots.took"] = "1"; g.Hunter.Health = 100; var n = Of(g); n.Flinch = 420; n.Rate = .55f; n.Light = .5f; g.Cue("roots-cut", Low(1.75f, -5.3f, .75f), 1); g.Tell("It is warm and tastes of chestnuts. The light goes down, and comes back. The place where you cut has already closed.", 460); }) { Reach = 2.0f };
        if (Is(w, "gave") && w.Fact("roots.had") == "") yield return new("roots.take", Hands_, "Take what lies in the root", g => { g.Facts["roots.had"] = "1"; g.Hunter.Health = 100; Of(g).Rate = .16f; g.Cue("chew", g.Hunter.Eyes, .8f); g.Tell("A piece as large as a palm, still warm. Somebody has broken it off for you.", 360); }) { Reach = 2.3f };
    }
    private static Vector3 Marks(bool small) { var all = Bitten.Value; var to = new Vector3(-2.2f, small ? .7f : 1.4f, 5.4f); var best = all[0]; float far = 999; foreach (var one in all) if (one.Small == small && Vector3.Distance(one.At, to) is var d && d < far) (best, far) = (one, d); return best.At; }
    public static string? Thought(ProjectGame w) => Buried(w) ? "The grave is full, after forty years." : Is(w, "took") ? "It has closed again. I can still taste it." : w.Fact("roots.had") == "1" ? "I asked, and she gave. They must have asked as well, the first time." : Is(w, "read") ? "Nineteen names, and all of them are still alive." : Is(w, "saw") ? "Children have eaten here." : null;
    public static bool Warm(ProjectGame w, Vector3 at) { var p = at - Middle; return p.Y < Land - 2.5f && Abs(p.X) < 17 && Abs(p.Z) < 14 && p.Y > -3; }

    /// <summary>roots:road before the way, :mouth where it goes under the hill, :door, :hall, :hollow, :grave, :pit in it, :bowls, :marks, :side, :grown when everything has grown, :shut with closed gaps, :gave, :over, :full with the grave closed.</summary>
    public static (Vector3 At, double Yaw) Stage(ProjectGame w, string[] words) { var (at, deg) = Spot_(w, words); return (at, -deg * PI / 180); }
    private static (Vector3 At, double Deg) Spot_(ProjectGame w, string[] words)
    {
        var n = Of(w); foreach (var word in words) { if (word is "grown" or "gave") foreach (var s in n.Shoots) s.Long = 1; if (word == "shut") Array.Fill(n.Shut, 1); if (word == "half") Array.Fill(n.Shut, .5f); if (word == "gave") w.Facts["roots.asked"] = w.Facts["roots.gave"] = "1"; if (word is "over" or "full") w.Facts["hunt.roots"] = "killed"; if (word == "full") w.Facts["roots.grave"] = "closed"; }
        Vector3 On_(float s) { var m = On(s); return Ground.On(In(m.X, 0, m.Y)); } double Way(float s) { var d = On(Min(Long, s + .8f)) - On(s); return Atan2(d.X, -d.Y) * 180 / PI; }
        foreach (var word in words) switch (word)
        {
            case "road": return (Ground.On(In(-30, 0, 1)), 95); case "back": return (Ground.On(In(14, 0, -22)), 215); case "mouth": return (On_(5), Way(5)); case "door": return (On_(Long - 5), Way(Long - 3)); case "hollow": return (Low(0, -3.6f), 0); case "pit": return (In(0, -Deep, -.6f), 180); case "grave" or "full": return (Low(1.6f, 3.6f), -30); case "bowls": return (Low(-.9f, -1.9f), 20); case "marks": return (Low(-1.0f, 4.0f), 235); case "side": return (Low(12.9f, 3.0f), 20); case "hall" or "grown" or "shut" or "half" or "gave" or "over": return (Low(0, 7.2f), 0);
        }
        return (Ground.On(In(-24, 0, 2.6f)), 95);
    }
}
