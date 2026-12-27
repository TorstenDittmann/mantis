using System.Numerics;
using Mantis.Core;
using Mantis.Rendering;
using MantisProject.Folk;
using MantisProject.Homes;
using static MantisProject.Exact;

namespace MantisProject.Island;

/// <summary>
/// The empty graves. Forty years ago a gravedigger counted the people of Tokowa and dug one for each of them, so that all is ready when the parade comes again. Nobody lies in any of them.
/// In the one beside the road stands a lamp, because he sleeps there. One of them has been made longer twice. Who has seen that may ask him for something, and then they fill: with trees.
/// </summary>
internal static class Graves
{
    private static readonly Vector3 Middle = new(-1531, 0, 419); private const float Deep = .86f;
    /// <summary>A pit is two metres long and one wide. The corner with the smallest numbers stands on whole metres, because the ground has a point at each of them.</summary>
    internal readonly record struct Pit(int X, int Z) { public Vector3 Mid => new(X + 1, 0, Z + .5f); public bool West => X < -1531; }
    internal static readonly Lazy<Pit[]> Pits = new(() =>
    {
        var all = new List<Pit>(); foreach (int x in (int[])[-1539, -1544, -1549, -1523, -1518, -1513]) for (int z = 405; z <= 433; z += 3) { var p = new Pit(x + (x > -1531 && z > 424 ? 1 : 0), z + (x is -1544 or -1518 ? 1 : 0)); if (Far(p.Mid, Middle) > 19.5f) continue; if (Isle.RoadOff(p.X, p.Z) < 3.6f || Isle.RoadOff(p.X + 2, p.Z + 1) < 3.6f || Isle.RoadOff(p.X, p.Z + 1) < 3.6f || Isle.RoadOff(p.X + 2, p.Z) < 3.6f) continue; all.Add(p); } return [.. all];
    });
    private static Pit Next(Vector3 to, params Pit[] not) => Pits.Value.Where(p => !not.Contains(p)).MinBy(p => Far(p.Mid, to));
    private static readonly Lazy<Pit> Bed = new(() => Next(new Vector3(-1538, 0, 421))), Child = new(() => Next(new(-1543, 0, 411), Bed.Value)), Digs = new(() => Next(new(-1522, 0, 415), Bed.Value, Child.Value)), Yours = new(() => Next(new(-1522, 0, 427), Bed.Value, Child.Value, Digs.Value));
    private static readonly Lazy<HashSet<(int, int)>> Low = new(() => [.. Pits.Value.SelectMany(p => Enumerable.Range(0, 6).Select(i => (p.X + i % 3, p.Z + i / 3)))]);

    /// <summary>The land with the pits in it. It asks the roads where they lie, and they ask the land before there were any.</summary>
    public static float Dig(float x, float z, float high) => MathF.Abs(x - Middle.X) > 24 || MathF.Abs(z - Middle.Z) > 24 || !Low.Value.Contains(((int)MathF.Round(x), (int)MathF.Round(z))) ? high : high - Deep - .10f;
    /// <summary>How high the grass beside a pit stands.</summary>
    private static float Rim(Pit p) => Isle.Whole(p.X + 1, p.Z + .5f);
    public static bool Open(Vector3 p) => MathF.Abs(p.X - Middle.X) < 24 && MathF.Abs(p.Z - Middle.Z) < 24;
    /// <summary>Where nothing grows: in them, on the heaps at their heads and where the spade has cut. Grass comes up between.</summary>
    public static bool Tended(Vector3 p) { if (!Open(p)) return false; foreach (var q in Pits.Value) { float x = (p.X - q.Mid.X) * (q.West ? -1 : 1); if (x is > -1.45f and < 3.35f && MathF.Abs(p.Z - q.Mid.Z) < .95f) return true; } return false; }
    /// <summary>How much the ground is trodden at their edges, from 0 to 1.</summary>
    public static float Bare(Vector3 p) { if (!Open(p)) return 0; float best = 0; foreach (var q in Pits.Value) { float x = MathF.Max(0, MathF.Abs(p.X - q.Mid.X) - 1.1f), z = MathF.Max(0, MathF.Abs(p.Z - q.Mid.Z) - .6f); best = MathF.Max(best, 1 - MathF.Sqrt(x * x + z * z) / 1.1f); } return best <= 0 ? 0 : Math.Clamp(best + .30f * Maker.Wave(p.X * .8f, p.Z * .8f, 1182) * (1 - best), 0, 1); }

    // ---------------------------------------------------------------- what happens

    private static string End(ProjectGame w) => w.Fact("graves.end");
    private static bool By(ProjectGame w, Vector3 at, float far) => Far(w.Hunter.Feet, at) < far;
    private static bool Day(ProjectGame w) => w.Hour is > 6f and < 18.6f;
    private static bool Asleep(ProjectGame w) => w.Hour is > 21.4f or < 5.2f;
    private static Vector3 In(Pit p, float x = 0, float up = 0, float z = 0) => p.Mid with { Y = Rim(p) - Deep + up } + new Vector3(x, 0, z);
    private static Vector3 Feet(ProjectGame w) => Day(w) && End(w) == "trees" ? In(Digs.Value, 0, Deep, 1.6f) : Day(w) ? In(Digs.Value, -.35f) : In(Bed.Value, .42f, .10f);
    /// <summary>Whether a young cherry stands in each of them.</summary>
    public static bool Blooms { get; private set; }
    public static void Tick(ProjectGame w) { Blooms = End(w) == "trees" && By(w, Middle, 420); if (w.Tick % 60 == 0 && End(w) is "plant" or "dig" && !By(w, Middle, 110)) w.Facts["graves.end"] = End(w) == "plant" ? "trees" : "yours"; }
    public static PlacedPlant[] Trees() => [.. Pits.Value.Where(p => p != Bed.Value).Select((p, i) => new PlacedPlant(p.Mid.X + .3f * (Maker.Dice(i, 1201) - .5f), p.Mid.Z) { Height = Rim(p) - .42f, Scale = .26f + .10f * Maker.Dice(i, 1202), Stretch = 1.05f + .2f * Maker.Dice(i, 1203), Turn = Maker.Dice(i, 1204), Rank = Maker.Dice(i, 1205) })];

    /// <summary>Where his words come from, for the ears.</summary>
    internal static Vector3? Voice(ProjectGame w, string text) => By(w, Middle, 30) && !Asleep(w) && (text.Contains("says the gravedigger") || text.Contains("“It takes me a day") || text.Contains("When a child is born") || text.Contains("not had work")) ? Feet(w) + new Vector3(0, Day(w) ? 1.45f : .85f, 0) : null;
    private static Vector3 Rest => In(Digs.Value, 0, Deep + .3f, 1.6f);
    /// <summary>What to do here now, in one plain line, and where. See Steps.</summary>
    internal static (string Do, Vector3 At)? Next(ProjectGame w)
    {
        if (w.Chapter != Chapter.Free) return null; string end = End(w); if (end is "yours" or "trees") return w.Fact("graves.thanks") != "" ? null : end == "yours" ? ("[look] Look what lies in the grave that is as long as you", In(Yours.Value, .3f, Deep + .06f)) : ("[look] Look at what hangs in the smallest cherry", In(Child.Value, -1.45f, Deep + .55f)); if (end != "") return null;
        bool talked = w.Fact("graves.talk") != ""; if (talked && w.Fact("graves.long") == "") return ("[look] Look at the edge of the grave that was made longer", In(Child.Value, 0, Deep + .1f, .62f)); if (Asleep(w)) return ("[look] Sit down and wait for the morning. The gravedigger sleeps", Rest);
        return (talked ? "[look] Tell the gravedigger what to do with the graves" : "[look] Talk to the gravedigger", Feet(w) + new Vector3(0, Day(w) ? 1.45f : .85f, 0));
    }
    public static IEnumerable<Handle> Handles(ProjectGame w)
    {
        if (!By(w, Middle, 30)) yield break; string end = End(w); bool saw = w.Fact("graves.long") != "";
        if (end == "" && Asleep(w) && By(w, Rest, 3.5f)) yield return Steps.Morning("graves.morning", Rest, "Somebody snores under the ground. When it gets light he climbs out, one hand on the board, and takes the hoe.");
        var mark = In(Child.Value, 0, Deep + .1f, .62f); if (!saw && By(w, mark, 3.2f)) yield return new("graves.long", mark, "Look at the edge", g => { g.Facts["graves.long"] = "1"; g.Cue("rub", mark, .3f); g.Tell("It was dug for a child. Then it was made longer, and later once more.", 400); }) { Reach = 2.7f };
        var bed = In(Bed.Value, -.35f, Deep + .06f); if (w.Fact("graves.bed") == "" && !Asleep(w) && By(w, bed, 3.2f)) yield return new("graves.bed", bed, "Look into the grave with the lamp", g => { g.Facts["graves.bed"] = "1"; g.Cue("cloth", bed, .4f); g.Tell("A mat, a blanket, a bowl. The straw is worn where a man lies. The edge of the board is worn dark where a hand holds on, getting up.", 440); }) { Reach = 3.0f };
        if (end == "yours" && w.Fact("graves.thanks") == "" && In(Yours.Value, .3f, Deep + .06f) is var gift && By(w, gift, 3.4f)) yield return new("graves.thanks", gift, "Look what lies in it", g => { g.Facts["graves.thanks"] = "1"; g.Charms++; g.Cue("paper", gift, .8f); g.Tell("It is exactly as long as you are. At the bottom lies a charm, and a finger has written in the earth: “Not yet.”", 420); }) { Reach = 3.2f };
        if (end == "trees" && w.Fact("graves.thanks") == "" && In(Child.Value, -1.45f, Deep + .55f) is var branch && By(w, branch, 3.4f)) yield return new("graves.thanks", branch, "Look at what hangs here", g => { g.Facts["graves.thanks"] = "1"; g.Charms++; g.Cue("paper", branch, .8f); g.Tell("A charm hangs on the board of the one that was made longer. Below it is a line for the tree, as one marks how tall a child is.", 420); }) { Reach = 3.0f };
        var him = Feet(w); if (Asleep(w) || !By(w, him, 3.6f)) yield break; bool up = Day(w); var face = him + new Vector3(0, up ? 1.45f : .85f, 0);
        if (end == "" && saw && w.Fact("graves.talk") != "")
        {
            var to = Unit(Flat(him - w.Hunter.Feet)); Vector3 Beside(float by) => new(-to.Z * by, 0, to.X * by);
            yield return new("graves.say.plant", face + Beside(-.40f), "“Plant something in them.”", g => { g.Facts["graves.end"] = "plant"; g.Cue("rub", him, .5f); g.Speak("“Something that comes up again,” says the gravedigger. He looks down the rows for a long time. “They have the right depth,” he says.", 440); }) { Reach = 3.2f };
            yield return new("graves.say.dig", face + Beside(.40f), "“Dig one for me too.”", g => { g.Facts["graves.end"] = "dig"; g.Cue("rub", him, .5f); g.Speak("He measures you with his eyes, once from top to bottom, as a tailor does. “Come by again,” says the gravedigger.", 440); }) { Reach = 3.2f };
        }
        else yield return new("graves.talk", face, "Talk to the gravedigger", g =>
        {
            int n = int.TryParse(w.Fact("graves.talk"), out int was) ? was : 0; if (end == "") g.Facts["graves.talk"] = Math.Min(3, n + 1).ToString();
            g.Speak(end switch { "plant" => "“Cherries,” says the gravedigger. “Or plums. No, cherries.”", "dig" => "“It takes me a day,” he says. “For you a day and a little.”", "yours" => "“Try whether it fits,” says the gravedigger. “Then you do not have to come back.”", "trees" => "“Forty years I dug,” says the gravedigger. “First the hole, then the tree. I never got further than the hole.”",
                _ => n switch { 0 => "“One for everybody in Tokowa,” says the gravedigger. “I counted them forty years ago. When it comes again nobody will have time to dig.”", 1 => "“When a child is born I dig one more,” he says. “It has always been too many.”", _ => "“I have not had work in forty years,” he says. “I do it well.”" } }, 440);
        }) { Reach = 3.2f };
    }

    public static void Solids(Plan plan)
    {
        var clear = new Vector4(1, 1, 1, 0);
        foreach (var p in Pits.Value)
        {
            float rim = Rim(p) + .03f; void Block(float x, float z, float wide, float deep, float top, float high) => plan.Blocks.Add(new(new(p.Mid.X + x, top - high / 2, p.Mid.Z + z), new(wide / 2, high / 2, deep / 2), new(0, 0, 1), clear));
            foreach (int s in (int[])[-1, 1]) { Block(0, s * .98f, 4, .96f, rim, 1.3f); Block(s * 1.48f, 0, .96f, 1.0f, rim, 1.3f); } Block(p.West ? .82f : -.82f, 0, .36f, 1, rim - .43f, .8f); Block(0, 0, 2, 1, rim - Deep, .3f);
            plan.Post(new(p.Mid.X + (p.West ? -1.45f : 1.45f), rim - .2f, p.Mid.Z), .07f, 2.0f); Block(p.West ? -2.35f : 2.35f, 0, .9f, 1.2f, rim + .36f, .6f);
        }
    }

    // ---------------------------------------------------------------- shapes

    private static readonly Look Earth = new("loam", new Wear(.45f, 0, 0, .15f) { Uneven = 1, Relief = 1.4f, Tint = new(.66f, .52f, .38f, .8f) }, 1, true), Heap = new("loam", new Wear(.4f, 0, .55f) { Uneven = 1, Relief = 1.4f, Tint = new(.80f, 1.60f, 1.0f, .95f) }, 1, true), Sod = new("loam", new Wear(.3f, 0, .45f) { Uneven = 1, Tint = new(1.30f, 2.55f, 2.1f, 1) }, 1, true), Plank = new("cedar", new Wear(.4f, .4f, .06f) { Uneven = 1, Tint = new(.90f, .87f, .80f, .95f) }), Petal = new("washi", new Wear(.04f, 0) { Uneven = .2f, Both = true, Tint = new(1.0f, .80f, .84f, 0), Thin = new(.30f, .20f, .22f) });
    private static float Dice(int k, uint row = 0) => Maker.Dice(k, 1181 + row);
    private static readonly Lazy<Vector3> Origin = new(() => new(Middle.X, Isle.Whole(Middle.X, Middle.Z), Middle.Z));

    private static void Grave(Maker m, Pit p, int n)
    {
        float rim = Rim(p) - Origin.Value.Y; var mid = new Vector3(p.Mid.X, rim, p.Mid.Z) - new Vector3(Origin.Value.X, 0, Origin.Value.Z); int fine = m.Coarse ? 1 : 3; float head = p.West ? -1 : 1; const float a = .985f, b = .485f;
        float Land(float x, float z) => Isle.Whole(p.Mid.X + x, p.Mid.Z + z) - Origin.Value.Y - rim; float Rough(float x, float z) => Maker.Wave(x * 1.7f + n, z * 1.7f - n, 1190) - .5f;
        // The floor, and four sides that lean a little outwards and are never quite smooth: one sees the spade.
        m.Sheet(Earth, (u, v) => mid + new Vector3((u * 2 - 1) * a, -Deep + .05f * Rough(u * 5, v * 4), (v * 2 - 1) * b), 5 * fine, 3 * fine, Vector3.UnitY, (u, v) => new(u * 2, v));
        foreach (int s in (int[])[-1, 1]) foreach (bool wide in (bool[])[true, false]) { float l = wide ? a : b, d = wide ? b : a; m.Sheet(Earth, (u, v) => { float t = (u * 2 - 1) * l, y = -Deep * (1 - v) - .02f + .08f * v, o = d + .045f * v + .05f * Rough(t * 3 + s, y * 3 + d) + .02f * MathF.Abs(MathF.Sin(t * 14 + s)); return mid + (wide ? new Vector3(t, y, s * o) : new Vector3(s * o, y, t)); }, (wide ? 8 : 4) * fine, 3 * fine, wide ? new(0, .1f, -s) : new(-s, .1f, 0), (u, v) => new(u * l * 2, v * Deep), (u, v) => new(Vector3.One * (.45f + .55f * v * v), 1)); }
        // The grass round it, from the edge out to where the land is as it was.
        for (int side = 0; side < 4; side++)
        {
            int q = side; m.Sheet(Sod, (u, v) => { float t = u * 2 - 1, even = 1 - t * t * t * t, inX = 1.02f + .05f * even * Rough(t * 4, q), inZ = .52f + .05f * even * Rough(t * 4 + 9, q); if (q < 2) inX = 1.02f; else inZ = .52f; var from = q switch { 0 => new Vector2(t * inX, -inZ), 1 => new(t * inX, inZ), 2 => new(-inX, t * inZ), _ => new(inX, t * inZ) }; var to = q switch { 0 => new Vector2(t * 2.75f, -2.0f), 1 => new(t * 2.75f, 2.0f), 2 => new(-2.75f, t * 2.0f), _ => new(2.75f, t * 2.0f) }; var at = Vector2.Lerp(from, to, v); return mid + new Vector3(at.X, Land(at.X, at.Y) + .05f - .06f * v * v * v + .03f * v * Rough(at.X * 1.3f, at.Y * 1.3f) + .02f * Rough(at.X * 3, at.Y * 3) * (1 - v), at.Y); }, 6 * fine, 3 * fine, Vector3.UnitY, (u, v) => new(u * 3 + q, v), (u, v) => { float bare = MathF.Max(0, 1 - v * 3.2f); return new(Vector3.Lerp(Vector3.Lerp(Vector3.One, new(1.4f, 1.05f, 1.25f), v * v * v), new(.70f, .34f, .30f), bare), 1); });
        }
        // What came out of it lies at the head, and grass has come up on it. The board waits for a name.
        float high = .36f + .12f * Dice(n), turn = .3f * (Dice(n, 1) - .5f); m.Sheet(Heap, (u, v) => { float r = v, c = u * MathF.Tau, x = MathF.Cos(c) * r * .74f, z = MathF.Sin(c) * r * (.80f + .1f * Dice(n, 2)); float y = high * MathF.Pow(MathF.Max(0, 1 - r * r), .8f) * (1 + .5f * Rough(x * 4, z * 4)); return mid + new Vector3(head * 2.40f + x + turn * z, Land(head * 2.40f + x, z) + y - .05f * r, z); }, m.Coarse ? 9 : 22, m.Coarse ? 3 : 7, Vector3.UnitY, (u, v) => new(u * 3, v * .8f)); for (int i = 0; i < 4; i++) m.Stone(Looks.Pebble, mid + new Vector3(head * (2.0f + .9f * Dice(n * 5 + i, 3)), Land(head * 2.2f, 0) + .16f, 1.1f * (Dice(n * 5 + i, 4) - .5f)), new Vector3(.16f, .10f, .13f) * (.6f + .8f * Dice(n * 5 + i, 5)), i, .3f, null, m.Coarse ? 5 : 10);
        // A tall grave board, as others have with a name on it: two pairs of notches, and a point. All of these are blank, and one sees that from the road.
        var foot = mid + new Vector3(head * 1.45f, -.35f, 0); var lean = Vector3.Normalize(new Vector3(.14f * (Dice(n, 6) - .5f), 1.6f, .16f * (Dice(n, 8) - .5f))); float tall = 1.95f + .25f * Dice(n, 7); var pale = Vector3.One * (.95f + .35f * Dice(n, 9)); void Part(float from, float to, float wide) => m.Timber(Plank, foot + lean * from, foot + lean * to, wide, .035f, Vector3.UnitZ, pale, .003f);
        Part(0, tall - .42f, .20f); Part(tall - .43f, tall - .37f, .12f); Part(tall - .38f, tall - .25f, .20f); Part(tall - .26f, tall - .20f, .12f); Part(tall - .21f, tall - .09f, .20f); Part(tall - .10f, tall - .03f, .13f); Part(tall - .04f, tall + .02f, .06f);
        // The wind sweeps the petals of the valley into them.
        float drift = Dice(n, 10) < .5f ? -1 : 1, side_ = Dice(n, 11) < .5f ? -1 : 1; m.Sheet(Petal, (u, v) => { float c = u * MathF.Tau, r = v * (1 + .25f * Rough(MathF.Cos(c) * 2 + 7, MathF.Sin(c) * 2)); return mid + new Vector3(Math.Clamp(drift * .55f + MathF.Cos(c) * r * .62f, -a, a), -Deep + .045f + .05f * (1 - v * v), Math.Clamp(side_ * .20f + MathF.Sin(c) * r * .34f, -b, b)); }, m.Coarse ? 8 : 16, m.Coarse ? 1 : 3, Vector3.UnitY, (u, v) => new(u, v), (u, v) => new(new Vector3(.86f, .50f, .58f) * (.9f + .25f * Dice((int)(u * 16) + 20 * (int)(v * 3), 12)), 1));
        // One step at the foot, to get out again.
        m.Box(Earth, new(.34f, .43f, .96f), Matrix4x4.CreateTranslation(mid + new Vector3(-head * .82f, -Deep + .215f, 0)), null, .03f);
    }
    private static readonly House Rows = new("graves-rows", (m, fine, _) =>
    {
        int n = 0; foreach (var p in Pits.Value) Grave(m, p, n++);
        n = 0; foreach (var p in Pits.Value) for (int i = 0; i < 44; i++) { int k = n++; float x = 4.4f * (Dice(k, 40) - .5f), z = 2.8f * (Dice(k, 41) - .5f), turn = Dice(k, 42) * MathF.Tau, s = .035f + .025f * Dice(k, 43); bool low = MathF.Abs(x) < .95f && MathF.Abs(z) < .46f; var at = new Vector3(p.Mid.X + x, (low ? Rim(p) - Deep + .05f : Isle.Whole(p.Mid.X + x, p.Mid.Z + z) + .085f), p.Mid.Z + z) - Origin.Value; Vector3 way = new Vector3(MathF.Cos(turn), .3f * (Dice(k, 44) - .3f), MathF.Sin(turn)) * s, side = new Vector3(-MathF.Sin(turn), 0, MathF.Cos(turn)) * s * .75f; fine.Quad(Petal, at - way, at + side, at + way, at - side, Vector3.UnitY, new(new Vector3(1, .70f, .76f) * (.85f + .2f * Dice(k, 45)), 1), default, new(.01f, 0), new(.01f, .01f), new(0, .01f)); }
        // The one that grew: where its end was, first and then, the wall still has a rib of earth.
        var small = In(Child.Value) - Origin.Value; foreach (float x in (float[])[.05f, .48f]) foreach (int s in (int[])[-1, 1]) fine.Box(Earth, new(.07f, Deep * .96f, .09f), Matrix4x4.CreateTranslation(small + new Vector3(x, Deep / 2, s * .47f)), new(1.35f, 1.25f, 1.1f), .02f);
        // Where he sleeps, and what he works with.
        var bed = In(Bed.Value) - Origin.Value; fine.Sheet(Looks.Straw, (u, v) => bed + new Vector3(-.95f + 1.55f * u, .05f + .02f * Maker.Wave(u * 9, v * 5, 1191), -.40f + .80f * v), 20, 10, Vector3.UnitY, (u, v) => new(u * 1.6f, v * .8f)); fine.Sheet(Looks.Indigo, (u, v) => bed + new Vector3(-.10f + .68f * u, .10f + .05f * MathF.Sin(u * 9 + v * 3) * MathF.Sin(v * 6) + .03f * Maker.Wave(u * 6, v * 6, 1192), -.38f + .76f * v), 16, 16, Vector3.UnitY, (u, v) => new(u * .7f, v * .8f)); fine.Box(Looks.Hinoki, new(.13f, .10f, .34f), Matrix4x4.CreateTranslation(bed + new Vector3(-.78f, .11f, 0)), new(.7f, .65f, .6f), .02f); Things.Put(fine, bed + new Vector3(-.62f, .06f, .32f), 0, q => Things.Bowl(q, Looks.Bowl, .06f, .05f));
        var digs = In(Digs.Value) - Origin.Value; Things.Put(fine, digs + new Vector3(.25f, Deep, 1.05f), 1.2f, Things.Hoe, 1.35f); Things.Put(fine, digs + new Vector3(-.9f, Deep + .03f, 1.35f), .3f, q => Things.Basket(q, .26f, .24f)); Things.Put(fine, digs + new Vector3(.95f, Deep + .03f, -1.25f), .3f, q => Things.Tub(q, .20f, .28f, true, .5f));
    }, 25) { Plain = 45, Joined = 50, Casts = 0b0011 };

    // ---------------------------------------------------------------- the picture

    public static void Draw(ProjectGame w, Canvas canvas, Action<Vector3, float, float, float, int> burn)
    {
        float far = Far(canvas.Eye, Middle), t = canvas.Time; if (far > 420) return; if (Rows.Beside()) { if (Show.Stage == null) return; while (Rows.Ahead()) { } }
        Rows.Draw(canvas, Matrix4x4.CreateTranslation(Origin.Value)); if (far > 200) return;
        // After sunset light comes out of the ground.
        if (!Day(w)) { var lamp = In(Bed.Value, -.72f, .46f, -.30f); Finds.Lantern(canvas, lamp, .5f); burn(lamp, .22f, .004f, 1.2f, 25); burn(In(Bed.Value, -.2f, Deep + .25f), .75f, .004f, .30f, 26); if (far < 90) canvas.Lights.Add(LocalLight.Point(lamp + new Vector3(.12f, .1f, .1f), new Vector3(1, .54f, .22f) * .32f * (1 + .06f * MathF.Sin(t * 7.1f)), 7, false) with { Scatter = .10f }); }
        if (far > 110) return; var feet = Feet(w); var eyes = w.Hunter.Eyes; bool up = Day(w), near = Vector3.Distance(eyes, feet) < 5.5f && !Asleep(w); var rest = up ? new Vector3(.8f, 0, .6f) : new Vector3(-1, 0, .15f);
        People.Draw(canvas, new("kanbei/graves", feet, near && up ? Unit(Flat(eyes - feet)) : rest, near ? eyes : null, !up, Asleep: Asleep(w), Within: true, Bow: up && !near ? .45f : 0, Holds: up));
    }
}
