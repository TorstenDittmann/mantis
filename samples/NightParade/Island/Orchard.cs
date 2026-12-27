using System.Numerics;
using System.Runtime.CompilerServices;
using Mantis.Core;
using Mantis.Rendering;
using MantisProject.Homes;
using static MantisProject.Homes.Things;
using static System.MathF;

namespace MantisProject.Island;

/// <summary>
/// The orchard without fruit. It has been in flower for forty years, and nothing comes of it, for nobody knows any more to whom it belongs. An old priest greets the god every morning and has
/// to leave out the name. Somebody once cut it into the oldest tree, and the bark has closed over it. Paper and ink bring it back.
/// Points are metres along the road (X, toward the southeast) and away from it (Z), from the middle of the place, which lies on the road.
/// Facts: orchard.paper, orchard.rub counts the strokes, orchard.end is "1" when the name has been said.
/// </summary>
internal static class Orchard
{
    private static readonly Vector3 Middle = Ground.On(Isle.Of("orchard").At);
    private const float Turn = -.4837f; private static readonly (float S, float C) Way = (Sin(Turn), Cos(Turn));
    private static readonly Matrix4x4 Place = Matrix4x4.CreateRotationY(Turn) * Matrix4x4.CreateTranslation(Middle);
    private static Vector3 On(float x, float z, float up = 0) => Ground.On(Middle + new Vector3(x * Way.C + z * Way.S, 0, -x * Way.S + z * Way.C), up);
    private static Vector2 In(Vector3 p) { p -= Middle; return new(p.X * Way.C - p.Z * Way.S, p.X * Way.S + p.Z * Way.C); }
    private static float Land(float x, float z) => On(x, z).Y - Middle.Y;
    private static Vector3 L(float x, float z, float up = 0) => new(x, Land(x, z) + up, z);
    private static Vector3 Out(float x, float y, float z) => Vector3.TransformNormal(new(x, y, z), Place);
    private static Vector3 World(Vector3 p) => Vector3.Transform(p, Place);
    private static float Dice(int k, uint s = 0) => Maker.Dice(k, 3100 + s); private static float S(float a, float b, float x) => Pass.Snow.Smooth(a, b, x);

    // ---------------------------------------------------------------- the trees

    private static readonly Vector2 Old = new(0, 12.4f), Shrine = new(0, 8.1f), Rack = new(3.35f, 7.3f), Table = new(-2.55f, 7.4f), Heap = new(-3.1f, 15.6f), Sweeps = new(-1.55f, 5.35f), Kneels = new(-1.15f, 6.0f);
    /// <summary>Four rows behind the road and two before it. Nothing stands on the way to the oldest one.</summary>
    private static readonly (Vector2 At, int Kind, float Scale)[] Rows = [.. from row in (float[])[-10.4f, -5.6f, 5.4f, 10.4f, 15.6f, 20.8f] from col in Enumerable.Range(-5, 11) let k = col + 5 + (int)(row * 10) let at = new Vector2(col * 4.9f + 1.1f * (Dice(k, 1) - .5f) + (row is 10.4f or 20.8f or -10.4f ? 2.4f : 0), row + .9f * (Dice(k, 2) - .5f))
        where Vector2.Distance(at, Old) > 7.4f && !(Abs(at.X) < 6.2f && at.Y is > 0 and < 13) && Dice(k, 3) > .07f && Isle.RoadOff(On(at.X, at.Y).X, On(at.X, at.Y).Z) > 3.1f select (at, (int)(Dice(k, 4) * 2.99f), .86f + .30f * Dice(k, 5))];
    /// <summary>For the woods, which draw them: those of one shape, or the oldest one for -1.</summary>
    public static PlacedPlant[] Trees(int kind) => [.. (kind < 0 ? [(Old, -1, 1f)] : Rows.Where(r => r.Kind == kind)).Select(r => { var at = On(r.At.X, r.At.Y); return new PlacedPlant(at.X, at.Z) { Height = at.Y, Scale = r.Scale, Tint = kind < 0 ? new(.80f, .86f, .82f) : Vector3.Lerp(new(.74f, .80f, .76f), new(.84f, .89f, .84f), Dice((int)(r.At.X * 10), 6)), Rank = 0 }; })];
    public static bool Mown(Vector3 p) { if (Abs(p.X - Middle.X) > 42 || Abs(p.Z - Middle.Z) > 42) return false; var q = In(p); return Abs(q.X) < 28.5f && q.Y is > -14 and < 25; }
    /// <summary>Where not even grass grows: under the oldest tree, on the way to it, and at the foot of each of the others.</summary>
    public static bool Bare(Vector3 p) { if (!Mown(p)) return false; var q = In(p); return Vector2.Distance(q, Old) < Edge(Atan2(q.Y - Old.Y, q.X - Old.X)) - .25f || Abs(q.X) < 1.05f && q.Y is > 1.5f and < 7 || Rows.Any(r => Vector2.Distance(q, r.At) < .5f); }
    private static float Edge(float a) => 6.6f + .5f * Maker.Wave(Cos(a) * 2, Sin(a) * 2, 3110) + .16f * Maker.Wave(Cos(a) * 9, Sin(a) * 9, 3111);
    // The trees themselves are not turned with the place.
    private static Vector3 Beside(Vector3 atTree) => Vector3.TransformNormal(atTree, Matrix4x4.CreateRotationY(-Turn));
    private static Vector3 Bark(float around, float y, float off = 0) { var p = Broadleaf.Eldest.Bark(around, y); var way = Vector3.Normalize(new Vector3(Sin(around), 0, -Cos(around))); return L(Old.X, Old.Y) + Beside(p + way * off); }
    /// <summary>The side of the trunk that looks away from the road.</summary>
    private static readonly float Back = Atan2(Way.S, -Way.C);
    private static float Around(float turn) => Back + turn;

    /// <summary>Where pears will hang: on the twigs that are easy to see.</summary>
    private static readonly Lazy<(Vector3 At, float Late)[]> Fruit = new(() =>
    {
        var all = new List<(Vector3, float)>(); int n = 0; void Tree(Broadleaf tree, Vector2 foot, float scale, int many, float low) { var from = L(foot.X, foot.Y); foreach (var twig in tree.Twigs().Where(t => t.Y * scale > low).OrderBy(t => Dice((int)(t.X * 900) ^ (int)(t.Z * 700), 7)).Take(many)) { var p = from + Beside(twig * scale) - new Vector3(0, .15f, 0); all.Add((p, Arrives(new(p.X, p.Z)) + 1.7f * Dice(n++, 8))); } }
        foreach (var (at, kind, scale) in Rows) Tree(Broadleaf.Pears[kind], at, scale, 20, 1.3f); Tree(Broadleaf.Eldest, Old, 1, 60, 2.2f); return [.. all];
    });
    private static readonly Lazy<Vector3> Near = new(() => Fruit.Value.Select(f => f.At).Where(p => p.Y - Land(p.X, p.Z) is > 1.35f and < 2.15f && p.Z > 0).MinBy(p => Vector2.Distance(new(p.X, p.Z), new(0, 6))));

    // ---------------------------------------------------------------- the god

    /// <summary>The way somebody goes who is not seen: round the shrine, over the road and along the rows.</summary>
    private static readonly Vector2[] Walk = [new(1.7f, 13.0f), new(2.4f, 10.2f), new(1.9f, 6.2f), new(.3f, 3.6f), new(-4.5f, 2.6f), new(-10, 2.9f), new(-14.6f, 7.9f), new(-20, 8.1f), new(-26, 8.3f)];
    private const float Pace = 1.15f, Stride = .66f;
    private static readonly (Vector2 At, Vector2 Way)[] Steps = Stepped();
    private static (Vector2, Vector2)[] Stepped()
    {
        var all = new List<(Vector2, Vector2)>(); float left = 0; for (int i = 0; i + 1 < Walk.Length; i++) { Vector2 a = Walk[i], d = Walk[i + 1] - a; float l = d.Length(); d /= l; for (float t = left; t < l; t += Stride) { int k = all.Count; all.Add((a + d * t + new Vector2(-d.Y, d.X) * .13f * (k % 2 * 2 - 1), d)); left = t + Stride - l; } } return [.. all];
    }
    /// <summary>When it is there, in seconds from the moment in which it gets up.</summary>
    private static float Arrives(Vector2 p) { float best = 99; for (int i = 0; i < Steps.Length; i++) best = Min(best, i * Stride / Pace + Max(0, Vector2.Distance(Steps[i].At, p) - 2.2f) / 3.4f); return best; }

    // ---------------------------------------------------------------- the names

    private const string Names = "春奉実奏美泰寒"; private const int Right = 2;
    /// <summary>Where a tablet hangs at the rack, or before the shrine.</summary>
    private static Matrix4x4 Hangs(int k) => Matrix4x4.CreateRotationZ(.05f * (Dice(k, 10) - .5f)) * Matrix4x4.CreateTranslation(L(Rack.X, Rack.Y, 1.52f) + new Vector3((3 - k) * .275f, 0, -.055f));
    private static readonly Matrix4x4 Board = Matrix4x4.CreateRotationX(.12f) * Matrix4x4.CreateTranslation(L(Shrine.X, Shrine.Y, 1.63f) + new Vector3(0, 0, -.66f));

    private sealed class Now { public long Hung = -1, Rose = -1, Rubbed = -1, Said; public int Which = -1, Greets; public bool Missed; public string Text = ""; public bool Dog, Met; }
    private static readonly ConditionalWeakTable<ProjectGame, Now> Games = [];
    /// <summary>Another game begins or is opened: what this one remembers is not true there.</summary>
    internal static void Forget(ProjectGame w) => Games.Remove(w);
    /// <summary>For pictures a stage can end in :rubbed, :named or :fruit.</summary>
    private static Now Of(ProjectGame w) => Games.GetValue(w, _ =>
    {
        var n = new Now(); bool Is(string what) => Show.Stage?.Contains(":" + what, StringComparison.Ordinal) == true; if (Is("rubbed")) { w.Facts["orchard.paper"] = "1"; w.Facts["orchard.rub"] = "3"; } if (Is("fruit")) { w.Facts["orchard.rub"] = "3"; w.Facts["orchard.end"] = "1"; } if (Is("named")) { w.Facts["orchard.rub"] = "3"; w.Facts["orchard.end"] = "1"; n.Rose = w.Tick; } return n;
    });
    private static int Rubs(ProjectGame w) => int.TryParse(w.Fact("orchard.rub"), out int n) ? n : 0;
    private static bool Named(ProjectGame w) => w.Fact("orchard.end") != "";
    private static float Since(ProjectGame w, Now n) => !Named(w) ? -1 : n.Rose < 0 ? 999 : (w.Tick - n.Rose) / 60f;
    private static bool Awake(ProjectGame w) => w.Hour is > 5 and < 20.2f;
    private static Vector2 Stands(ProjectGame w, Now n) => Since(w, n) is > 3.2f and < 60 ? Kneels : Sweeps;
    private static void Says(ProjectGame w, Now n, string text) { (n.Text, n.Said) = (text, w.Tick); w.Speak(text, 100 + text.Length * 4); }
    public static Vector3? Mouth(ProjectGame w, string text) => Games.TryGetValue(w, out var n) && n.Text == text && w.VoiceTicks > 0 ? World(L(Stands(w, n).X, Stands(w, n).Y, 1.45f)) : null;

    public static void Step(ProjectGame w)
    {
        if (Exact.Far(w.Hunter.Feet, Middle) > 60) return; var n = Of(w); var me = In(w.Hunter.Feet);
        if (!n.Met && Awake(w) && Vector2.Distance(me, Sweeps) < 8.5f && w.VoiceTicks <= 0 && w.Rival == null) { n.Met = true; if (w.Fact("orchard.met") == "") { w.Facts["orchard.met"] = "1"; Says(w, n, "“Good morning,” says the priest, to the tree and not to you. He waits for a while. “No,” he says."); } }
        if (n.Hung >= 0)
        {
            long t = w.Tick - n.Hung; bool right = n.Which == Right; var board = World(Board.Translation);
            if (t == 70) w.Cue(right ? "bell" : "leaves", board, right ? .5f : 1);
            if (!right && t == 80) n.Missed = true; if (!right && t == 80) w.Cue("whoosh", board, .7f); if (!right && t == 130 && Awake(w)) Says(w, n, (n.Greets++ % 4) switch { 0 => "The priest says it aloud, and listens. “That is the one from over the hill,” he says.", 1 => "The priest says it aloud. A few petals fall. “They would have fallen anyway,” he says.", 2 => "The priest says it aloud. “That one was my aunt,” he says after a while.", _ => "The priest says it aloud, and nothing answers. “It is a good name for somebody else,” he says." });
            if (!right && t == 330) { w.Cue("wood", board, .5f); n.Hung = -1; n.Which = -1; }
            if (right && t == 150) { w.Facts["orchard.end"] = "1"; n.Rose = w.Tick; n.Hung = -1; w.Cue("branch", World(L(Old.X, Old.Y, 3)), .8f); if (w.Rival == null) { w.Dog.Visit(On(-2.6f, 4.0f), On(Walk[0].X, Walk[0].Y)); n.Dog = true; } }
        }
        if (n.Rose < 0) return; long rose = w.Tick - n.Rose;
        for (int i = 0; i < Steps.Length; i++) if (rose == (long)(i * Stride / Pace * 60) + 60) { var at = On(Steps[i].At.X, Steps[i].At.Y); w.Cue(i % 3 == 0 ? "leaves" : "straw", at, .55f); if (n.Dog && i % 4 == 0) { w.Dog.Leave(); w.Dog.Visit(On(-2.6f, 4.0f), at); } }
        if (rose == 260 && Awake(w)) Says(w, n, "“So short,” says the priest. “I looked for something longer.”"); if (rose == 60 * 40 && n.Dog) { n.Dog = false; w.Dog.Leave(); }
        if (rose == 60 * 13) w.Tell("Somebody has got up and goes through the rows. One sees only the grass where the feet were.", 330);
    }

    private static string Line(ProjectGame w)
    {
        string Next(string id, params string[] lines) { int i = int.TryParse(w.Fact("said." + id), out int k) ? k : 0; w.Facts["said." + id] = $"{i + 1}"; return lines[Math.Min(i, lines.Length - 1)]; }
        if (Named(w)) return Next("priest.after", "“Good morning,” says the priest, and says the name. It sounds as if somebody bites into something.", "“They told him that they did not need him any more,” says the priest. “One can also forget somebody out of politeness.”", "“Take one,” he says. “They are his. He has said yes to worse people.”");
        if (Rubs(w) >= 3) return Next("priest.rubbed", "“Now hang it up,” says the priest. “I have waited for forty years, I can wait until you have found the right one.”"); if (Rubs(w) > 0 || w.Fact("orchard.paper") != "") return Next("priest.paper", "“The paper is for rubbing stones,” says the priest. “My master took it for gravestones. He said that a stone remembers better under a hand.”", "“Stones,” he says. “Or anything else that has been cut and does not show it.”");
        return Next("priest", "“I greet him every morning,” says the priest. “It would be easier with a name.”", "“It has been in flower for forty years,” he says. “It waits until somebody says to whom it belongs. Then it can go on.”", "“These seven are left,” he says and nods at the tablets. “The others lie behind the tree. I write slowly, and he says no quickly.”", "“The oldest tree has known him longest,” he says. “But trees do not talk to priests.”");
    }

    /// <summary>What to do here now, in one plain line, and where. See Steps.</summary>
    internal static (string Do, Vector3 At)? Next(ProjectGame w)
    {
        if (w.Chapter != Chapter.Free) return null; var n = Of(w); bool named = Named(w); if (named) return w.Fact("orchard.fruit") != "" ? null : Since(w, n) > 9 ? ("[look] Take a pear", World(Near.Value)) : ("Wait and watch the old tree", World(L(Old.X, Old.Y, 2))); if (n.Hung >= 0) return (Awake(w) ? "Wait and listen to what the priest says" : "Wait and see whether the tree takes the name", World(Board.Translation));
        if (Awake(w) && w.Fact("said.priest") == "" && w.Fact("orchard.paper") == "" && Stands(w, n) is var stand) return ("[look] Talk to the priest", World(L(stand.X, stand.Y, 1.42f))); if (w.Fact("orchard.paper") == "" && Rubs(w) == 0) return ("[look] Take a sheet of paper and the ink from the table", World(L(Table.X, Table.Y, .62f)));
        if (Rubs(w) < 3) return ("[look] Lay the paper on the scar of the old tree and rub, three times", World(Scar(.5f, .5f, .02f)));
        // Whoever has hung a wrong name is shown the right one.
        return ("[look] Hang the name that you rubbed from the tree on the shrine", World(Vector3.Transform(new Vector3(0, -.17f, 0), Hangs(n.Missed ? Right : Names.Length / 2))));
    }
    public static IEnumerable<Handle> Handles(ProjectGame w)
    {
        if (Exact.Far(w.Hunter.Feet, Middle) > 34) yield break; var n = Of(w); int rubs = Rubs(w); bool named = Named(w); var stand = Stands(w, n);
        if (Awake(w) && n.Hung < 0 && !(Since(w, n) is > 0 and < 12)) yield return new("talk.priest", World(L(stand.X, stand.Y, stand == Kneels ? .85f : 1.42f)), "Talk to the priest", g => Says(g, Of(g), Line(g))) { Reach = 2.8f };
        if (w.Fact("orchard.paper") == "" && rubs == 0) yield return new("orchard.paper", World(L(Table.X, Table.Y, .62f)), "Take a sheet and the ball of ink", g => { g.Facts["orchard.paper"] = "1"; g.Cue("paper", World(L(Table.X, Table.Y, .6f)), .8f); }) { Reach = 2.4f };
        if (rubs < 3) yield return new("orchard.rub", World(Scar(.5f, .5f, .02f)), w.Fact("orchard.paper") == "" ? "Look into the gap in the bark" : rubs == 0 ? "Lay the paper on it and rub" : "Rub on", g =>
        {
            var at = World(Scar(.5f, .5f, .05f)); if (g.Fact("orchard.paper") == "") { g.Cue("rub", at, .4f); g.Tell("Something was cut here, and the bark has closed over it. In the gap one sees three lines, one above the other. The rest is under the lips of the wound.", 360); return; }
            g.Facts["orchard.rub"] = $"{Rubs(g) + 1}"; Of(g).Rubbed = g.Tick; g.Cue(Rubs(g) == 1 ? "paper" : "rub", at, .8f); g.Cue("rub", at, .7f);
        }) { Reach = 2.3f };
        if (!named && n.Hung < 0) for (int k = 0; k < Names.Length; k++) { int me = k; yield return new("orchard.name" + k, World(Vector3.Transform(new Vector3(0, -.17f, 0), Hangs(k))), "Hang this name on the shrine", g => { var now = Of(g); now.Which = me; now.Hung = g.Tick; g.Cue("wood", World(Board.Translation), .7f); }) { Reach = 2.4f }; }
        yield return new("orchard.thanks", World(L(Shrine.X + .2f, Shrine.Y + .72f, 1.02f)), "Read the small tablet", g => g.Tell("We are not hungry any more and do not need it. Thank you for everything. It is signed by all of Tokowa, forty years ago.", 360)) { Reach = 2.0f };
        if (named && Since(w, n) > 9 && w.Fact("orchard.fruit") == "") yield return new("orchard.fruit", World(Near.Value), "Take a pear", g => { g.Facts["orchard.fruit"] = "1"; g.Hunter.Health = 100; g.Charms++; g.Cue("twig", World(Near.Value), .7f); g.Cue("chew", g.Hunter.Eyes, .7f); g.Tell("It tastes of water, and of a long time. In the middle, where the seeds should be, lies a charm.", 330); }) { Reach = 2.9f };
    }

    public static void Solids(Plan plan)
    {
        Vector4 none = new(1, 1, 1, 0); void Box(Vector2 at, float wide, float deep, float high) => plan.Box(On(at.X, at.Y, -.4f), new(wide, high + .4f, deep), Turn, none);
        plan.Post(On(Old.X, Old.Y), .92f, 9); foreach (var (at, _, scale) in Rows) plan.Post(On(at.X, at.Y), .17f * scale, 3); Box(Shrine, 1.25f, 1.2f, 2.0f); foreach (int s in (int[])[-1, 1]) { plan.Post(On(Rack.X + s * 1.12f, Rack.Y), .08f, 2.2f); plan.Post(On(s * 1.14f, 2.75f), .12f, 2.9f); } Box(Table, 1.15f, .5f, .5f); Box(Heap, 1.5f, 1.0f, .35f); plan.Post(On(Baskets.X, Baskets.Y), .30f, .8f);
    }
    private static readonly Vector2 Baskets = new(5.35f, 8.0f);

    // ---------------------------------------------------------------- how it is made

    private static readonly Look Grey = new("cedar", new Wear(.62f, .62f, .16f) { Uneven = 1, Tint = new(.60f, .55f, .50f, .85f) }), Skin = new("cedar", new Wear(.7f, .3f, .25f) { Uneven = 1, Relief = 1.5f, Tint = new(.52f, .47f, .42f, .8f) }), Heart = new("hinoki", new Wear(.45f, .4f) { Uneven = .8f, Tint = new(.44f, .32f, .22f, .9f) }), Tablet = new("hinoki", new Wear(.40f, .5f) { Uneven = .9f, Tint = new(.60f, .50f, .40f, .75f) }), Aged = new("hinoki", new Wear(.55f, .4f, .12f) { Uneven = .9f, Tint = new(.46f, .42f, .38f, .8f) }),
        Earth = new("loam", new Wear(.25f, 0) { Uneven = .8f, Tint = new(.92f, .78f, .66f, .85f) }, .8f), Petal = new("washi", new Wear(.04f, 0) { Uneven = .2f, Both = true, Tint = new(1.0f, .93f, .90f, 0), Thin = new(.30f, .24f, .22f) }), Pear = new("lacquer", new Wear(.10f, 0) { Uneven = .35f, Relief = .5f, Tint = new(.60f, .40f, .12f, .25f), Thin = new(.16f, .10f, .02f) }), Rubbing = new("washi", new Wear(0, 0) { Uneven = .15f, Relief = .6f, Both = true });

    private const float Wide = .56f, Low = .88f, High = 1.54f;
    /// <summary>A point of the scar, from 0 to 1 across and up. Seen from behind the tree, u goes from left to right.</summary>
    private static Vector3 Scar(float u, float v, float off) => Bark(Around((.5f - u) * Wide / .84f), float.Lerp(Low, High, v), off);
    private static float Gap(float v) => (.045f + .075f * Pow(Sin(PI * Math.Clamp(v, 0, 1)), .7f)) * (1 + .18f * Maker.Wave(v * 7, 1, 3121));
    /// <summary>How thick the bark lies there: two lips that have rolled in from the sides, and under them what is left of the letters.</summary>
    private static float Lips(float u, float v)
    {
        float mid = u - .5f - .02f * Maker.Wave(v * 4, 3, 3120), off = Abs(mid) - Gap(v) * .5f, roll = .062f * S(-.015f, .07f, off) * (1 - .8f * S(.10f, .44f, off)), round = Sqrt(Pow(u * 2 - 1, 2) + Pow(Abs(v * 2 - 1), 2.6f)) + .05f * Maker.Wave(u * 5, v * 5, 3124), fade = 1 - S(.68f, .99f, round);
        float letter = Sign(u, v); return -.05f * (1 - fade) + fade * (.050f + roll - .005f * letter * S(0, .05f, off) - (off < .02f ? .020f * letter + .018f * (1 - S(-.03f, .02f, off)) : 0) + .006f * Maker.Wave(u * 34, v * 9, 3122) * S(0, .1f, off));
    }
    /// <summary>The sign as it was cut, 1 in the middle of a stroke.</summary>
    private static float Sign(float u, float v) => 1 - S(.030f, .062f, Brushed.Off(Names[Right], new((u - .5f) / .66f + .5f, (1 - v - .5f) / .70f + .5f)));

    private static void Build(Maker m, Maker fine, Maker inside)
    {
        // Earth under the oldest tree, raked in rings, and trodden on the way to it.
        m.Sheet(Earth, (u, v) => { float a = u * Tau, r = .7f + (Edge(a) - .7f) * v, x = Old.X + Cos(a) * r, z = Old.Y + Sin(a) * r, rake = Sin(r * Tau / .15f + .5f * Sin(a * 3)); float trod = Trod(x, z); return new(x, Land(x, z) + .035f - .09f * S(.93f, 1, v) + .011f * rake * (1 - trod) + .02f * Maker.Wave(x * .9f, z * .9f, 3130), z); }, 64, 132, Vector3.UnitY, (u, v) => { float a = u * Tau, r = v * 6.6f; return new(Cos(a) * r, Sin(a) * r); }, (u, v) => { float a = u * Tau, r = v * 6.6f; return new(Vector3.One * (.86f + .16f * Maker.Wave(Cos(a) * r, Sin(a) * r, 3131)), 1); });
        m.Sheet(Earth, (u, v) => { float z = float.Lerp(1.0f, 6.4f, v), x = (u * 2 - 1) * (1.0f + .14f * Maker.Wave(z * 1.3f, u, 3132)); return new(x, Land(x, z) + .03f - .08f * Pow(Abs(u * 2 - 1), 6) - .06f * (1 - S(0, .1f, v)), z); }, 22, 60, Vector3.UnitY, (u, v) => new(u * 2, v * 5.4f), (_, _) => new(.9f, .88f, .86f, 1));
        Scarred(m); Props(m); Gate(m); Small(m, fine); Names_(m, fine); Work(m, fine); Rope(m, fine);
        // Straw round every trunk against the cold that never comes, and a crutch under many an arm.
        foreach (var (at, kind, scale) in Rows) { var from = L(at.X, at.Y); var tree = Broadleaf.Pears[kind]; float r = tree.Radius * scale * 1.12f; m.Turned(Looks.Straw, from + new Vector3(0, .30f, 0), [new(r + .012f, 0), new(r + .040f, .03f), new(r + .030f, .20f), new(r + .044f, .40f), new(r + .010f, .44f)], new(.78f, .72f, .62f), 14); foreach (float y in (float[])[.40f, .62f]) m.Turned(Looks.Rope, from + new Vector3(0, y, 0), [new(r + .030f, -.018f), new(r + .054f, -.009f), new(r + .044f, 0), new(r + .054f, .009f), new(r + .030f, .018f)], new(.95f, .90f, .80f), 11); int k = (int)(at.X * 7 + at.Y * 3); var arm = tree.Arms()[(int)(Dice(k, 11) * 3.99f)]; if (Dice(k, 12) < .55f) Crutch(m, from + Beside(arm.From * scale), at, arm.Wide * scale, .028f, k); }
        Fallen(fine);
    }
    private static float Trod(float x, float z) => Max(1 - S(.5f, 1.3f, Abs(x) + .3f * Maker.Wave(x, z, 3133)) * 1, 0) * (z < 9 ? 1 : 0) + (1 - S(.25f, .9f, Abs(Vector2.Distance(new(x, z), Old) - 1.75f)));

    private static void Scarred(Maker m) => m.Sheet(Skin, (u, v) => Scar(u, v, Lips(u, v)), 84, 100, Out_(Back), (u, v) => new(v * .9f, u * .55f), (u, v) => { float open = 1 - S(-.02f, .03f, Abs(u - .5f - .02f * Maker.Wave(v * 4, 3, 3120)) - Gap(v) * .5f), cut = Sign(u, v); float rim = S(.45f, .95f, Sqrt(Pow(u * 2 - 1, 2) + Pow(v * 2 - 1, 2))); return new(Vector3.Lerp(Vector3.Lerp(Vector3.One, new Vector3(.42f, .55f, .20f), rim * .85f) * (.95f + .25f * Maker.Wave(u * 20, v * 5, 3123)), new Vector3(1.9f, 1.62f, 1.30f) * (1 - .72f * cut), open), 1); });
    private static Vector3 Out_(float around) => Beside(new(Sin(around), 0, -Cos(around)));

    /// <summary>A forked stick that somebody has put under an arm of a tree, with a pad of straw.</summary>
    private static void Crutch(Maker m, Vector3 under, Vector2 trunk, float arm, float thick, int k)
    {
        var out_ = new Vector2(under.X, under.Z) - trunk; float len = out_.Length(); out_ /= Max(len, .01f); var foot = new Vector2(under.X, under.Z) + out_ * .38f; var low = L(foot.X, foot.Y, -.15f); var top = under - new Vector3(0, arm + .10f, 0); m.Log(Grey, low, top, thick * 1.3f, thick, new(.02f * (Dice(k, 13) - .5f), 0, .03f), null, .06f, 10);
        var side = new Vector3(-out_.Y, 0, out_.X); foreach (int s in (int[])[-1, 1]) m.Log(Grey, top - new Vector3(0, .04f, 0), under + side * (arm + thick) * s + new Vector3(0, arm * .5f, 0), thick * .85f, thick * .6f, default, null, .05f, 8); bool was = m.Spare; m.Spare |= thick < .05f; m.Lash(Looks.Rope, under, new Vector3(out_.X, .1f, out_.Y), arm + .012f, .008f + thick * .06f, thick < .05f ? 3 : 5); m.Spare = was;
    }
    private static void Props(Maker m) { var from = L(Old.X, Old.Y); int k = 0; foreach (var arm in Broadleaf.Eldest.Arms()) Crutch(m, from + Beside(arm.From), Old, arm.Wide, .062f, 900 + k++); }

    private static void Rope(Maker m, Maker fine)
    {
        const float y = 1.80f; Vector3 At(float a) => Bark(a, y + .05f * Sin(a * 2), .035f); for (int strand = 0; strand < 3; strand++) { var line = new Vector3[97]; for (int i = 0; i <= 96; i++) { float a = i * Tau / 96, t = a * 13 + strand * Tau / 3; var way = Out_(a); line[i] = At(a) + (way * Cos(t) + Vector3.UnitY * Sin(t)) * .022f; } m.Tube(Looks.Rope, line, _ => .027f, new(.86f, .80f, .70f), 8); }
        for (int k = 0; k < 9; k++) { float a = k * Tau / 9 + .2f; var at = At(a) + Out_(a) * .045f - new Vector3(0, .03f, 0); var way = Out_(a); fine.Join(One(q => Strip(q, .26f)), Matrix4x4.CreateRotationY(Atan2(way.X, way.Z)) * Matrix4x4.CreateTranslation(at)); }
    }
    private static Maker One(Action<Maker> make) { var q = new Maker(); make(q); return q; }

    private static void Gate(Maker m)
    {
        foreach (int s in (int[])[-1, 1]) { var foot = L(s * 1.14f, 2.75f, -.2f); m.Log(Grey, foot, new(s * 1.06f, foot.Y + 2.95f, 2.75f), .098f, .088f, default, null, .02f, 16); m.Slab(Looks.Granite, L(s * 1.14f, 2.75f, .02f), new(.42f, .22f, .42f), .3f * s, new(.8f), 5, null, 20); }
        float up = Land(0, 2.75f); m.Log(Grey, new(-1.72f, up + 2.80f, 2.75f), new(1.74f, up + 2.84f, 2.75f), .105f, .10f, new(0, -.05f, 0), null, .02f, 16); m.Timber(Grey, new(-1.34f, up + 2.30f, 2.75f), new(1.34f, up + 2.31f, 2.75f), .13f, .075f, Vector3.UnitY, null, .004f);
        // The board on the gate where the name should stand has been planed and is empty.
        m.Box(Tablet, new(.34f, .30f, .03f), new Vector3(0, up + 2.55f, 2.69f), new(.9f), .006f);
    }

    /// <summary>The shrine: a box for a god on four posts, no larger than a child, with a roof of boards and closed doors.</summary>
    private static void Small(Maker m, Maker fine)
    {
        float up = Land(Shrine.X, Shrine.Y); Vector3 P(float x, float y, float z) => new(Shrine.X + x, up + y, Shrine.Y + z); for (int k = 0; k < 14; k++) { float a = k * Tau / 14; m.Stone(Looks.Field, P(Cos(a) * .66f, .06f, Sin(a) * .62f), new(.30f, .30f, .27f), a * 3, .7f, new(.8f), 14); } m.Slab(Looks.Granite, P(0, .10f, 0), new(1.24f, .30f, 1.16f), 0, new(.85f), 7, null, 30);
        foreach (int x in (int[])[-1, 1]) foreach (int z in (int[])[-1, 1]) m.Timber(Grey, P(x * .40f, .2f, z * .36f), P(x * .40f, 1.62f, z * .36f), .085f, .085f, Vector3.UnitX, null, .003f);
        foreach (float y in (float[])[.62f, 1.56f]) { foreach (int z in (int[])[-1, 1]) m.Timber(Grey, P(-.50f, y, z * .36f), P(.50f, y, z * .36f), .075f, .06f, Vector3.UnitY, null, .003f); foreach (int x in (int[])[-1, 1]) m.Timber(Grey, P(x * .40f, y, -.46f), P(x * .40f, y, .46f), .07f, .055f, Vector3.UnitY, null, .003f); }
        m.Box(Grey, new(.96f, .035f, .92f), P(0, .67f, 0), null, .004f, 2); foreach (int x in (int[])[-1, 1]) for (int k = 0; k < 4; k++) m.Timber(Looks.Cedar, P(x * .39f, .70f, -.27f + k * .18f), P(x * .39f, 1.54f, -.27f + k * .18f), .175f, .018f, Vector3.UnitZ, new(.8f + .2f * Dice(k + x, 14)), .002f); for (int k = 0; k < 4; k++) m.Timber(Looks.Cedar, P(-.30f + k * .20f, .70f, .35f), P(-.30f + k * .20f, 1.54f, .35f), .195f, .018f, Vector3.UnitX, new(.8f + .2f * Dice(k, 15)), .002f);
        // Two doors with a lattice above, and the place before them for a bowl.
        foreach (int s in (int[])[-1, 1]) { m.Box(Grey, new(.335f, .82f, .022f), P(s * .175f, 1.12f, -.335f), new(.92f), .004f, 2); for (int k = 0; k < 4; k++) m.Timber(Grey, P(s * .175f - .11f + k * .073f, 1.18f, -.352f), P(s * .175f - .11f + k * .073f, 1.50f, -.352f), .014f, .012f, Vector3.UnitX, null, .001f); foreach (float y in (float[])[1.18f, 1.34f, 1.50f]) m.Timber(Grey, P(s * .175f - .15f, y, -.354f), P(s * .175f + .15f, y, -.354f), .014f, .012f, Vector3.UnitY, null, .001f); fine.Stone(Looks.Iron, P(s * .035f, 1.08f, -.355f), new(.035f, .035f, .02f), 0, .1f, null, 10); }
        // The roof: boards from the eaves up, and two that cross on the ridge.
        float Roof(float z) => 2.06f - .60f * Abs(z); foreach (int s in (int[])[-1, 1]) { for (int row = 0; row < 4; row++) for (int i = 0; i < 9; i++) { float x = -.72f + (i + .5f) * .16f, z0 = .76f - row * .19f, z1 = Max(0, z0 - .25f); m.Timber(Looks.Shingle, P(x, Roof(z0) - .012f + .004f * row, s * z0), P(x, Roof(z1) + .010f, s * z1), .165f, .016f, Vector3.UnitX, new Vector3(.62f + .4f * Dice(row * 20 + i + 100 * s, 16)), .001f); } foreach (int x in (int[])[-1, 1]) { m.Timber(Grey, P(x * .74f, Roof(.80f) - .02f, s * .80f), P(x * .74f, Roof(-.16f * 1) + .20f, -s * .16f), .075f, .028f, Vector3.UnitY, null, .002f); m.Quad(Looks.Cedar, P(x * .41f, 1.58f, 0), P(x * .41f, 1.58f, s * .40f), P(x * .41f, Roof(.40f) - .03f, s * .40f), P(x * .41f, Roof(0) - .03f, 0), new(x, 0, 0), new(.7f, .7f, .7f, 1), default, new(.4f, 0), new(.4f, .24f), new(0, .48f)); } }
        m.Log(Grey, P(-.80f, 2.10f, 0), P(.80f, 2.10f, 0), .052f, .050f, default, null, .02f, 12); foreach (float x in (float[])[-.45f, 0, .45f]) m.Log(Grey, P(x, 2.17f, -.13f), P(x, 2.17f, .13f), .038f, .038f, default, null, .02f, 10);
        // Water to the brim, a branch of blossom, and behind the shrine, where nobody looks, what they left when they went.
        Put(fine, P(0, .69f, -.43f), 0, q => { Bowl(q, Looks.Bowl, .06f, .05f); q.Turned(Looks.Water, new(0, .044f, 0), [new(0, 0), new(.054f, 0), new(.054f, .001f), new(0, .001f)], null, 20); }); foreach (int s in (int[])[-1, 1]) Put(fine, P(s * .30f, .69f, -.42f), 0, q => { q.Turned(Looks.Celadon, default, [new(0, 0), new(.026f, 0), new(.034f, .04f), new(.016f, .085f), new(.020f, .10f), new(.012f, .10f), new(.010f, .06f), new(0, .06f)], null, 18); for (int t = 0; t < 4; t++) { var tip = new Vector3(.06f * (Dice(t + s, 17) - .5f), .24f + .05f * Dice(t, 18), .07f * (Dice(t, 19) - .5f)); q.Tube(Looks.Cane, [new(0, .06f, 0), tip * .5f + new Vector3(.01f, .03f, 0), tip], _ => .0022f, null, 5); for (int p = 0; p < 7; p++) Flower(q, Vector3.Lerp(new(0, .11f, 0), tip, .3f + .1f * p) + new Vector3(.02f * (Dice(p * 3 + t, 20) - .5f), 0, .02f * (Dice(p * 5 + t, 21) - .5f)), .011f, p + t); } });
        Put(fine, P(.2f, 1.02f, .372f), 0, q => { q.Box(Aged, new(.12f, .19f, .012f), new Vector3(0, 0, 0), null, .002f, 2); Brushed.Scrawl(q, new(-.036f, .078f, .0062f), new(.017f, 0, 0), new(0, -.017f, 0), 3, 7, .13f); Brushed.Scrawl(q, new(-.006f, .078f, .0062f), new(.017f, 0, 0), new(0, -.017f, 0), 9, 7, .13f); Brushed.Scrawl(q, new(.026f, .078f, .0062f), new(.014f, 0, 0), new(0, -.014f, 0), 14, 6, .13f); q.Tube(Looks.Iron, [new(0, .083f, .004f), new(0, .083f, .014f)], _ => .004f, null, 8, null, 0, true); });
    }
    private static void Flower(Maker m, Vector3 at, float size, int k) { for (int p = 0; p < 5; p++) { float a = p * Tau / 5 + k; Vector3 way = new(Cos(a), .35f, Sin(a)), side = new(-Sin(a), 0, Cos(a)); m.Quad(Petal, at, at + (way * .6f + side * .5f) * size, at + way * size, at + (way * .6f - side * .5f) * size, Vector3.UnitY, Vector4.One, default, new(.01f, 0), new(.01f, .01f), new(0, .01f)); } m.Stone(Looks.Straw, at + new Vector3(0, size * .12f, 0), new(size * .3f), 0, .2f, new(1.2f, 1.1f, .4f), 6); }

    /// <summary>One tablet on its cord, with its sign to the road.</summary>
    private static void Name(Maker m, char sign, Look wood, int k)
    {
        m.Sheet(wood, (u, v) => { float x = (u - .5f) * .235f; return new(x, -.045f - v * .28f - (v < .01f ? .040f * Abs(u * 2 - 1) : 0), -.010f); }, 8, 8, -Vector3.UnitZ, (u, v) => new(v * .28f + k, u * .23f)); m.Sheet(wood, (u, v) => { float x = (u - .5f) * .235f; return new(x, -.045f - v * .28f - (v < .01f ? .040f * Abs(u * 2 - 1) : 0), .010f); }, 8, 8, Vector3.UnitZ, (u, v) => new(v * .28f + k, u * .23f));
        Vector3[] rim = [new(0, -.045f, 0), new(.1175f, -.085f, 0), new(.1175f, -.325f, 0), new(-.1175f, -.325f, 0), new(-.1175f, -.085f, 0)]; for (int i = 0; i < 5; i++) { Vector3 a = rim[i], b = rim[(i + 1) % 5], z = new(0, 0, .010f), n = Vector3.Normalize(new Vector3(a.Y - b.Y, b.X - a.X, 0)); if (Vector3.Dot(n, a - new Vector3(0, -.2f, 0)) < 0) n = -n; m.Quad(wood, a - z, b - z, b + z, a + z, n, new(.8f, .8f, .8f, 1), default, new(.2f, 0), new(.2f, .02f), new(0, .02f)); }
        m.Tube(Looks.Hemp, [new(-.02f, -.075f, -.012f), new(-.012f, -.03f, -.004f), new(0, .012f, .0f), new(.012f, -.03f, -.004f), new(.02f, -.075f, -.012f)], _ => .0032f, new(.72f, .22f, .16f), 6); Brushed.Write(m, sign.ToString(), new(.082f, -.108f, -.0102f), new(-.164f, 0, 0), new(0, -.185f, 0), .085f);
    }
    private static void Names_(Maker m, Maker fine)
    {
        var at = L(Rack.X, Rack.Y); foreach (int s in (int[])[-1, 1]) { m.Timber(Grey, at + new Vector3(s * 1.12f, -.3f, 0), at + new Vector3(s * 1.12f, 2.02f, 0), .10f, .10f, Vector3.UnitX, null, .004f); m.Timber(Grey, at + new Vector3(s * 1.12f, 1.98f, -.42f), at + new Vector3(s * 1.12f, 1.98f, .42f), .07f, .06f, Vector3.UnitY, null, .003f); } foreach (float y in (float[])[.42f, 1.55f]) m.Timber(Grey, at + new Vector3(-1.32f, y, 0), at + new Vector3(1.32f, y, 0), .075f, .055f, Vector3.UnitY, null, .004f);
        foreach (int s in (int[])[-1, 1]) for (int row = 0; row < 2; row++) for (int i = 0; i < 15; i++) { float x = -1.47f + (i + .5f) * .196f, z0 = .52f - row * .24f; m.Timber(Looks.Shingle, at + new Vector3(x, 2.08f + .5f * (.52f - z0) + .006f * row, s * z0), at + new Vector3(x, 2.10f + .5f * (.52f - Max(0, z0 - .30f)), s * Max(0, z0 - .30f)), .20f, .016f, Vector3.UnitX, new Vector3(.62f + .4f * Dice(row * 30 + i + 200 * s, 22)), .001f); } m.Log(Grey, at + new Vector3(-1.5f, 2.38f, 0), at + new Vector3(1.5f, 2.38f, 0), .045f, .045f, default, null, .03f, 10); for (int k = 0; k < 7; k++) m.Tube(Looks.Iron, [new Vector3((3 - k) * .275f, 1.52f, -.02f) + at, new Vector3((3 - k) * .275f, 1.525f, -.075f) + at], _ => .005f, null, 6, null, 0, true);
        // Those that were wrong lie behind the tree, one year on the other, and moss grows on the first.
        var heap = L(Heap.X, Heap.Y); for (int k = 0; k < 150; k++) { float a = Dice(k, 23) * Tau, r = .78f * Sqrt(Dice(k, 24)), top = .30f * (1 - r * r * 1.4f) * Dice(k, 25); var turn = Matrix4x4.CreateRotationX(PI / 2 + .55f * (Dice(k, 26) - .5f)) * Matrix4x4.CreateRotationZ(.5f * (Dice(k, 27) - .5f)) * Matrix4x4.CreateRotationY(Dice(k, 28) * Tau); float old = Dice(k, 29); Vector3 p = heap + new Vector3(Cos(a) * r * 1.05f, .02f + Max(0, top), Sin(a) * r * .7f);
            var q = new Maker { Coarse = true }; q.Box(old < .5f ? Aged : Tablet, new(.22f, .28f, .016f), new Vector3(0, 0, 0), Vector3.One * (.7f + .4f * old), 0); q.Coarse = m.Coarse; if (top > .10f && !m.Coarse) Brushed.Write(q, "千年代酒百無神真大正"[k % 10].ToString(), new(-.078f, .10f, .0085f), new(.156f, 0, 0), new(0, -.18f, 0), .085f); m.Join(q, turn * Matrix4x4.CreateTranslation(p)); }
    }

    /// <summary>What the priest works with, and what has waited for a harvest.</summary>
    private static void Work(Maker m, Maker fine)
    {
        var at = L(Table.X, Table.Y); m.Box(Grey, new(1.05f, .045f, .42f), at + new Vector3(0, .50f, 0), null, .006f, 3); foreach (int s in (int[])[-1, 1]) m.Timber(Grey, at + new Vector3(s * .40f, -.1f, 0), at + new Vector3(s * .40f, .48f, 0), .34f, .05f, Vector3.UnitZ, null, .004f); m.Timber(Grey, at + new Vector3(-.42f, .22f, 0), at + new Vector3(.42f, .22f, 0), .07f, .04f, Vector3.UnitY, null, .003f);
        for (int k = 0; k < 16; k++) fine.Sheet(Looks.Sheet, (u, v) => at + new Vector3(-.20f + (u - .5f) * .34f + .012f * Dice(k, 30), .526f + k * .0022f + .012f * S(.7f, 1, u) * S(.6f, 1, v) * k / 16, (v - .5f) * .30f + .01f * Dice(k, 31)), 5, 5, Vector3.UnitY, (u, v) => new(u * .4f, v * .4f)); fine.Stone(Looks.Pebble, at + new Vector3(-.29f, .585f, -.05f), new(.09f, .05f, .07f), 1, .2f);
        Put(fine, at + new Vector3(.16f, .524f, .02f), 0, q => { q.Slab(Looks.Stove, new(0, .012f, 0), new(.12f, .03f, .19f), 0, new(.12f, .12f, .13f), 7); q.Turned(Looks.Water, new(0, .026f, .03f), [new(0, 0), new(.038f, 0), new(.038f, .001f), new(0, .001f)], null, 18); }); Put(fine, at + new Vector3(.33f, .524f, -.03f), .5f, q => { q.Stone(Looks.Hemp, new(0, .035f, 0), new(.095f, .075f, .095f), 0, .1f, new(.10f, .10f, .11f), 18); q.Tube(Looks.Hemp, [new(0, .06f, 0), new(.004f, .09f, 0), new(-.004f, .125f, .006f)], t => .016f - .004f * Sin(t * PI) + .012f * t, new(.5f, .47f, .42f), 10, null, 0, true); q.Lash(Looks.Rope, new(0, .082f, 0), Vector3.UnitY, .015f, .003f, 4); }); fine.Tube(Looks.Bamboo, [at + new Vector3(.40f, .530f, .12f), at + new Vector3(.22f, .535f, .15f)], _ => .0055f, null, 8, null, 0, true);
        // Baskets, one in the other, new for forty years, and a ladder that nobody climbs.
        var stack = L(Baskets.X, Baskets.Y); for (int k = 0; k < 4; k++) Put(m, stack + new Vector3(.012f * Dice(k, 32), k * .135f, .012f * Dice(k, 33)), k * 1.3f, q => Basket(q, .27f, .34f), .03f * (Dice(k, 34) - .5f));
        var lean = Broadleaf.Eldest.Arms()[0]; Vector3 to = L(Old.X, Old.Y) + Beside(lean.From) + new Vector3(0, lean.Wide, 0), foot = new Vector3(to.X, 0, to.Z) - new Vector3(Old.X, 0, Old.Y); foot = Vector3.Normalize(foot with { Y = 0 }); var side = new Vector3(-foot.Z, 0, foot.X); var base_ = to + foot * 1.15f + side * .5f; base_ = L(base_.X, base_.Z, -.05f); to += side * .45f; foreach (int s in (int[])[-1, 1]) m.Log(Grey, base_ + side * .25f * s, to + side * .17f * s + (to - base_) * .10f, .030f, .024f, default, new(.95f, .95f, .95f), .04f, 10); for (int k = 1; k < 9; k++) { float t = k / 9f; var p = Vector3.Lerp(base_, to, t); float w = float.Lerp(.25f, .17f, t) + .04f; m.Log(Grey, p - side * w, p + side * w, .016f, .015f, default, new(.9f, .9f, .9f), .04f, 8); }
    }

    /// <summary>What has come down since he swept last: along the furrows of the rake, and thick under every tree.</summary>
    private static void Fallen(Maker m)
    {
        void One(float x, float z, int k, float up) { float a = Dice(k, 40) * Tau, s = .020f + .009f * Dice(k, 41), tilt = .5f * (Dice(k, 42) - .3f); Vector3 way = new(Cos(a), tilt, Sin(a)), side = new(-Sin(a), .3f * (Dice(k, 43) - .5f), Cos(a)), at = L(x, z, up); float tone = .82f + .2f * Dice(k, 44); m.Quad(Petal, at - way * s, at + side * s * .75f, at + way * s, at - side * s * .75f, Vector3.UnitY, new(tone, tone * (.94f + .06f * Dice(k, 45)), tone * .97f, 1), default, new(.01f, 0), new(.01f, .01f), new(0, .01f)); }
        for (int k = 0; k < 6000; k++) { float a = Dice(k, 46) * Tau, r = .95f + 5.5f * Sqrt(Dice(k, 47)), ring = (Floor((r + .15f / Tau * .5f * Sin(a * 3)) / .15f) + .75f) * .15f; r = float.Lerp(r, ring - .15f / Tau * .5f * Sin(a * 3), Dice(k, 48) < .75f ? .85f : 0); float x = Old.X + Cos(a) * r, z = Old.Y + Sin(a) * r; if (Trod(x, z) > .5f && Dice(k, 49) > .25f || Vector2.Distance(new(x, z), Shrine) < .75f) continue; One(x, z, k, .047f + .02f * Maker.Wave(x * .9f, z * .9f, 3130)); }
        int n = 8000; foreach (var (at, _, scale) in Rows) for (int k = 0; k < 95; k++) { float a = Dice(n, 46) * Tau, r = .25f + 2.1f * scale * Pow(Dice(n, 47), .7f); One(at.X + Cos(a) * r, at.Y + Sin(a) * r, n++, .025f + .05f * Dice(n, 50)); }
    }

    /// <summary>The paper on the scar after so many strokes. What is cut stays white.</summary>
    private static void Rubbed(Maker m, int strokes)
    {
        float Dark(float u, float v) { if (strokes < 1) return 0; float first = 1 - v, reach = strokes / 3f + .04f * Maker.Wave(u * 6, strokes, 3140); float dab = .5f + .5f * Maker.Wave(u * 11, v * 14, 3141), grain = .5f + .5f * Maker.Wave(u * 70, v * 22, 3142); return S(reach + .02f, reach - .09f, first) * (1 - Sign(.5f + (u - .5f) * .90f, .5f + (v - .5f) * .92f)) * (.62f + .24f * dab + .24f * grain) * S(.0f, .05f, u + .02f * grain) * S(1, .95f, u - .02f * dab) * S(0, .05f, v) * S(1, .95f, v); }
        m.Sheet(Rubbing, (u, v) => { float x = .5f + (u - .5f) * .90f, y = .5f + (v - .5f) * .92f; float lift = .030f * Pow(Abs(v * 2 - 1), 8) + .02f * S(.8f, 1, u) * S(.7f, 1, v); return Scar(x, y, .126f + .010f * Maker.Wave(x * 5, y * 4, 3143) - .008f * Sign(x, y) + lift); }, 120, 150, Out_(Back), (u, v) => new(u * .5f, v * .6f), (u, v) => { float d = Math.Clamp(Dark(u, v), 0, 1); return new(Vector3.Lerp(new(.98f, .96f, .90f), new(.035f, .035f, .042f), d), 1); });
        foreach (float u in (float[])[.03f, .97f]) m.Stalk(Looks.Straw, Scar(.5f + (u - .5f) * .9f, .97f, .13f), Scar(.5f + (u - .5f) * .9f, .88f, .14f), .012f, new(1, .9f, .7f));
    }

    private static void Hung(Maker m) { m.Turned(Pear, default, [new(0, -.082f), new(.018f, -.081f), new(.034f, -.071f), new(.043f, -.052f), new(.044f, -.036f), new(.037f, -.017f), new(.022f, -.005f), new(.008f, -.006f), new(0, -.008f)], null, 14); m.Tube(Looks.Cane, [new(0, -.009f, 0), new(.003f, .03f, 0), new(-.002f, .11f, 0)], _ => .0022f, null, 5); foreach (int s in (int[])[-1, 1]) m.Stalk(Looks.Leafy, new(0, .06f, 0), new(.055f * s, .065f, .02f * s), .030f, new Vector3(1.0f, 1.7f, .6f), new(0, -.02f, 0)); }
    /// <summary>What comes up in a footprint: young grass, and three or four white flowers.</summary>
    private static void Sprung(Maker m) { for (int k = 0; k < 46; k++) { float a = Dice(k, 60) * Tau, r = .13f * Sqrt(Dice(k, 61)); Vector3 from = new(Cos(a) * r * .7f, -.02f, Sin(a) * r), to = from * 1.5f + new Vector3(0, .07f + .10f * Dice(k, 62), 0); m.Stalk(Looks.Leafy, from, to, .008f, new Vector3(1.0f, 1.9f, .6f) * (.8f + .5f * Dice(k, 63)), new(Cos(a) * .02f, -.02f, Sin(a) * .02f)); if (k % 9 == 0) { m.Tube(Looks.Leafy, [from, to + new Vector3(0, .02f, 0)], _ => .0014f, new(1, 1.7f, .6f), 4); Flower(m, to + new Vector3(0, .02f, 0), .017f, k); } } }

    private static readonly Lazy<(House All, House[] Rubs, House[] Names, House Pear, House Sprout, House Broom)> Made = new(() => (new("orchard", Build, 14) { Plain = 60, FineLayer = Shades.Fine }, [.. Enumerable.Range(1, 3).Select(k => new House("orchard-rub" + k, (m, _, _) => Rubbed(m, k), 1) { Throws = false })], [.. Names.Select((c, k) => new House("orchard-name" + k, (m, _, _) => Name(m, c, Tablet, k), 1))], new("orchard-pear", (m, _, _) => Hung(m), 1) { Joined = 0 }, new("orchard-sprout", (m, _, _) => Sprung(m), 1), new("orchard-broom", (m, _, _) => Things.Broom(m), 1)));
    private static Task? _coming;

    public static void Draw(Canvas canvas, ProjectGame w)
    {
        float far = Vector3.Distance(canvas.Eye, Middle); if (far > 240) return; _coming ??= OperatingSystem.IsBrowser() ? Task.CompletedTask : Backstage.Run(() => { var made = Made.Value; _ = Fruit.Value; _ = Near.Value; foreach (var house in (House[])[made.All, .. made.Rubs, .. made.Names, made.Pear, made.Sprout, made.Broom]) while (house.Ahead()) { } }); if (_coming.IsFaulted) _coming.GetAwaiter().GetResult(); if (Show.Stage != null) _coming.Wait(); if (!_coming.IsCompleted) return;
        var (all, rubs, names, pear, sprout, broom) = Made.Value; var n = Of(w); all.Draw(canvas, Place); float since = Since(w, n);
        if (since >= 0 && far < 95) { var pears = new List<Instance>(); int k = 0; foreach (var (at, late) in Fruit.Value) { k++; float grown = S(0, 2.6f, since - 1 - late); if (grown <= 0) continue; var p = World(at); if (Vector3.DistanceSquared(p, canvas.Eye) > 60 * 60 || at == Near.Value && w.Fact("orchard.fruit") != "") continue; pears.Add(new(Matrix4x4.CreateScale(grown * (1.15f + .35f * Dice(k, 70))) * Matrix4x4.CreateRotationZ(.05f * Sin(canvas.Time * 1.3f + k)) * Matrix4x4.CreateRotationY(k) * Matrix4x4.CreateTranslation(p), new(Vector3.One * (.8f + .35f * Dice(k, 71)), 1))); } pear.Many(canvas, [.. pears], "all"); }
        if (far > 45) return;
        if (since >= 0) { var steps = new List<Instance>(); for (int i = 0; i < Steps.Length; i++) { float up = S(0, 1.1f, since - 1 - i * Stride / Pace); if (up <= 0) continue; var (at, way) = Steps[i]; steps.Add(new(Matrix4x4.CreateScale(.8f + .2f * up, up * (.8f + .5f * Dice(i, 72)), 1) * Matrix4x4.CreateRotationY(Atan2(way.X, way.Y)) * Matrix4x4.CreateTranslation(L(at.X, at.Y, .03f)) * Place, Vector4.One)); } sprout.Many(canvas, [.. steps], "steps"); }
        if (Rubs(w) is > 0 and var r) rubs[Math.Min(r, 3) - 1].Draw(canvas, Place);
        for (int k = 0; k < names.Length; k++) { bool here = k == n.Which && n.Hung >= 0 || k == Right && Named(w); float swing = here && n.Hung >= 0 ? .22f * Exp(-(w.Tick - n.Hung) / 50f) * Sin((w.Tick - n.Hung) / 7f) : .012f * Sin(canvas.Time * 1.1f + k); names[k].Draw(canvas, Matrix4x4.CreateRotationZ(swing) * (here ? Board : Hangs(k)) * Place, moves: true); }
        if (!Awake(w)) return; var stand = Stands(w, n); var feet = On(stand.X, stand.Y); float near = Exact.Far(w.Hunter.Feet, feet); bool says = w.VoiceTicks > 0 && w.Voice == n.Text, kneels = stand == Kneels; Vector3? look = kneels ? On(Steps[Math.Clamp((int)(since * Pace / Stride), 0, Steps.Length - 1)].At.X, Steps[Math.Clamp((int)(since * Pace / Stride), 0, Steps.Length - 1)].At.Y, .9f) : near < 5 ? canvas.Eye : n.Hung >= 0 ? World(Board.Translation) : On(Old.X, Old.Y, 3);
        var ahead = kneels || near >= 5 || n.Hung >= 0 ? Out(.12f, 0, 1) : Exact.Unit(Exact.Flat(w.Hunter.Feet - feet)); const string id = "priest"; bool sweeps = !kneels && near >= 5 && n.Hung < 0;
        Folk.People.Draw(canvas, new(id, feet, Vector3.Normalize(ahead), look, kneels, says && n.Text.Contains('“') ? n.Text[n.Text.IndexOf('“')..] : null, (w.Tick - n.Said) / 60f, Bow: kneels ? .25f : .06f, Holds: !kneels && !sweeps, Does: sweeps ? Folk.Work.Sweeps : Folk.Work.None));
        if (sweeps) return;
        // Whoever speaks with him sees the broom stand still beside him.
        if (!kneels) { var held = Folk.People.Held(id); var foot = Ground.On(feet + ahead * .34f - Vector3.Cross(ahead, Vector3.UnitY) * .10f, .02f); var up = Vector3.Normalize(held.Translation - foot); var side = Vector3.Normalize(Vector3.Cross(up, ahead)); var front = Vector3.Cross(side, up); broom.Draw(canvas, new(side.X, side.Y, side.Z, 0, up.X, up.Y, up.Z, 0, front.X, front.Y, front.Z, 0, foot.X, foot.Y, foot.Z, 1), moves: true); }
        else broom.Draw(canvas, Matrix4x4.CreateRotationX(PI / 2 - .02f) * Matrix4x4.CreateRotationY(1.1f) * Matrix4x4.CreateTranslation(L(Sweeps.X - .7f, Sweeps.Y - .3f, .06f)) * Place);
    }
}
