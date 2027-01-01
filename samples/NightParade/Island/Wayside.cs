using System.Numerics;
using Mantis.Game;
using Mantis.Rendering;
using MantisProject.Homes;
using static MantisProject.Exact;

namespace MantisProject.Island;

/// <summary>
/// What one sees from the ridge and wants to walk to. Small lamp stones lead down to the town, and somebody has filled a few of them this night. On the dark mountain
/// one light goes on burning when the others are out. An open umbrella stands on the road and moves when nobody looks. South of the ridge a bath steams in the wood,
/// and west of the town, before the land climbs, the travellers have hung their sandals into a golden maple.
/// </summary>
internal static class Wayside
{
    private static bool There(ProjectGame w) => w.Chapter == Chapter.Free;
    private static Matrix4x4 Set(Vector3 at, float turn = 0) => Matrix4x4.CreateRotationY(turn) * Matrix4x4.CreateTranslation(at);
    private static float Dice(int k, uint row = 0) => Maker.Dice(k, 881 + row);
    private static bool By(ProjectGame w, Vector3 at, float far) => Far(w.Hunter.Feet, at) < far;

    // ---------------------------------------------------------------- where things stand

    /// <summary>The middle of the road from the ridge to the town, so many metres from the bench, and the way it runs there.</summary>
    private static (Vector3 At, Vector3 On) Road(float s)
    {
        var bed = Isle.Beds.First(); int i = 0; while (i + 2 < bed.Count && bed[i + 1].X > Isle.Of("ridge").At.X) i++; var from = bed[i + 1];
        for (i++; i + 1 < bed.Count; i++) { float long_ = Far(bed[i], bed[i + 1]); if (s <= long_ || i + 2 == bed.Count) return (Ground.On(Mix(bed[i], bed[i + 1], MathF.Min(1, s / long_))), Unit(Flat(bed[i + 1] - bed[i]))); s -= long_; }
        return (Ground.On(from), new(-1, 0, 0));
    }

    private static readonly Lazy<(Vector3 At, float Turn)[]> Stones = new(() => [.. Enumerable.Range(0, 9).Select(i => { var (at, on) = Road(4 + i * 10.5f); var p = Ground.On(at - Scale(Right(on), 2.7f + .3f * (i % 3))); var to = Right(on) - Scale(on, .9f); return (p, MathF.Atan2(to.X, to.Z) + .2f * (Dice(i) - .5f)); })]);
    /// <summary>These have oil. Whoever fills them always does the same ones.</summary>
    private static bool Filled(int i) => i is 1 or 3 or 6 or 8;
    /// <summary>The ledge on the dark mountain, over the last maples.</summary>
    public static readonly Lazy<Vector3> Ledge = new(() => Ground.On(new(-438, 0, 1)));
    /// <summary>The bath in the wood.</summary>
    public static readonly Lazy<Vector3> Bath = new(() => Ground.On(new(-105, 0, -74)));
    /// <summary>The golden maple with the sandals.</summary>
    public static readonly Lazy<Vector3> Gold = new(() => Ground.On(new(-498, 0, -372)));
    public const float Grown = .82f;
    /// <summary>The watchtower at the gate of Momiji.</summary>
    private static readonly Lazy<Vector3> Tower = new(() => Momiji.On(62, -8));

    /// <summary>Five posts around the tree on the side of the road. Ropes go from post to post and from each to the trunk.</summary>
    private static readonly Lazy<Vector3[]> Posts = new(() => [.. Enumerable.Range(0, 5).Select(i => { float a = -.35f + i * .82f, r = 4.4f + .5f * Dice(i, 16); return Ground.On(Gold.Value + new Vector3(MathF.Cos(a) * r, 0, MathF.Sin(a) * r)); })]);
    /// <summary>What a body cannot walk through.</summary>
    public static readonly Lazy<Pillar[]> Solids = new(() =>
    [
        .. Stones.Value.Select(s => new Pillar(s.At, .17f, .62f, Pillar.Post)), new(Ledge.Value, .34f, 1.9f, Pillar.Post), new(Bath.Value, .78f, .95f, Pillar.Post), new(Gold.Value, .8f * Grown, 12, Pillar.Post),
        .. Finds.Solids(), .. Great.DreadSigns.Solids(), .. Homes.Guidepost.Solids(), .. Hounds.Kihachi.Solids(), .. Hounds.Mail.Solids(), .. Hounds.Loot.Solids(), .. Hounds.Lost.Solids(), .. Hounds.Fort.Solids(), .. Hounds.Backchat.Solids(), .. Hounds.Knots.Solids(), .. Hounds.Bees.Solids(), .. Hounds.Five.Solids(), .. Hounds.Slats.Solids(), .. Hounds.Refuge.Solids(), .. Hounds.Monkeys.Solids(), .. Handrail.Solids(), .. Posts.Value.Select(p => new Pillar(p, .06f, 2.3f, Pillar.Post)), .. ((int[])[-1, 1]).SelectMany(x => ((int[])[-1, 1]).Select(z => new Pillar(Ground.On(Tower.Value + new Vector3(x * 1.45f, 0, z * 1.45f)), .16f, 8, Pillar.Post)))
    ]);

    /// <summary>Where no wild tree may stand: around each of them, and in the line of sight between the ridge and the light.</summary>
    public static bool Open(Vector3 p)
    {
        if (Finds.Open(p) || Driftwood.Open(p) || Handrail.Open(p) || Terraces.Open(p) || Hushed.Open(p) || Graves.Open(p)) return true;
        if (Far(p, new(-438, 0, 1)) < 9 || Far(p, new(-105, 0, -74)) < 6.5f || Far(p, new(-498, 0, -372)) < 10) return true;
        if (Far(p, new(-438, 0, 1)) > 46) return false; var to = Unit(new(358, 0, -296)); var from = p - new Vector3(-438, 0, 1); float along = Dot(from, to); return along > 0 && Far(from, Scale(to, along)) < 4 + along * .12f;
    }
    /// <summary>Where nothing grows that is taller than moss.</summary>
    public static bool Tended(Vector3 p) => Finds.Tended(p) || Driftwood.Tended(p) || Handrail.Tended(p) || Terraces.Tended(p) || Hushed.Tended(p) || Graves.Tended(p) || Far(p, Ledge.Value) < 2.2f || Far(p, Bath.Value) < 2.6f || p.X is < -76 and > -186 && Stones.Value.Any(s => Far(s.At, p) < .55f);

    // ---------------------------------------------------------------- the umbrella

    // It stands at one of these points of the road, and further down each time. Nobody sees it move, one only hears the wood.
    private static readonly Lazy<(Vector3 At, Vector3 On)[]> Stops = new(() => [.. Enumerable.Range(0, 7).Select(i => { var (at, on) = Road(11 + i * 13); return (Ground.On(at + Scale(Right(on), (i % 2 == 0 ? .5f : -.7f))), on); })]);
    private static readonly Lazy<Vector3> Under = new(() => Ground.On(Gold.Value + new Vector3(2.3f, 0, 2.6f)));
    private static Vector3? Kasa(ProjectGame w) => w.Fact("kasa") switch { "gone" => w.Fact("kasa.sandal") == "given" ? null : Under.Value, "found" => Stops.Value[Stop(w)].At, "home" => null, _ => Stops.Value[Stop(w)].At };
    private static int Stop(ProjectGame w) => int.TryParse(w.Fact("kasa.at"), out int at) ? Math.Clamp(at, 0, 6) : 0;

    /// <summary>It waits until nobody has looked for most of a second, and then it hops.</summary>
    public static void Tick(ProjectGame w)
    {
        if (There(w)) { Finds.Tick(w); Driftwood.Tick(w); Handrail.Tick(w); Terraces.Tick(w); Hushed.Tick(w); Graves.Tick(w); } if (!There(w) || w.Fact("kasa") == "home" || Kasa(w) is not { } at) return; var h = w.Hunter; float far = Far(at, h.Feet);
        // Whoever walks away from it, or has its sandal, meets it again under the maple. It never comes there while somebody looks at that spot.
        if (far > 45 && (w.Fact("kasa") == "found" || w.Fact("kasa") == "" && w.Fact("kasa.sandal") == "mine") && Dot(Unit(Under.Value - h.Eyes), h.Sight) < .25f) { w.Facts["kasa"] = "gone"; if (By(w, Under.Value, 40)) w.Cue("geta", Under.Value, .9f); return; }
        if (far > 70) return;
        bool looks = Dot(Unit(at + new Vector3(0, .8f, 0) - h.Eyes), h.Sight) > .25f; if (!looks && w.Fact("kasa.unseen") == "") return; int unseen = looks ? 0 : (int.TryParse(w.Fact("kasa.unseen"), out int n) ? n : 0) + 1; if (unseen > 50) unseen = 50;
        if (unseen.ToString() is var count && w.Fact("kasa.unseen") == count) return; w.Facts["kasa.unseen"] = count; if (unseen != 45) return; string now = w.Fact("kasa");
        if (now == "gone") { if (w.Fact("kasa.sandal") == "down") { w.Facts["kasa.sandal"] = "given"; w.Facts["kasa"] = "home"; w.Cue("geta", at, .9f); } return; }
        if (now == "found" || Stop(w) == 6) w.Facts["kasa"] = "gone"; else if (far < 45) w.Facts["kasa.at"] = (Stop(w) + 1).ToString(); else return; w.Cue("geta", at, .9f);
    }

    /// <summary>What to do here now, in one plain line, and where. See Steps.</summary>
    internal static (string Do, Vector3 At)? Next(ProjectGame w)
    {
        if (w.Chapter != Chapter.Free) return null; var up = new Vector3(0, .75f, 0); if (Kasa(w) is not { } kasa) return w.Fact("kasa") == "home" && w.Fact("kasa.thanks") == "" ? ("[look] Pick up the red paper under the maple with the sandals", Under.Value + new Vector3(0, .1f, 0)) : null;
        return (w.Fact("kasa"), w.Fact("kasa.sandal")) switch { ("", _) => ("[look] Look under the umbrella that stands on the road", kasa + up), ("found", _) or (_, "down") => ("Walk a few steps away from the umbrella and do not look back", Ground.On(w.Hunter.Feet + Scale(Unit(Flat(w.Hunter.Feet - kasa) + new Vector3(.001f, 0, 0)), 9), .9f)), (_, "") => ("[look] Take the sandal without a partner from the golden maple", Single), _ => ("[look] Put the wooden sandal down before the umbrella", kasa + up) };
    }
    public static IEnumerable<Handle> Handles(ProjectGame w)
    {
        if (!There(w)) yield break; foreach (var h in Finds.Handles(w)) yield return h; foreach (var h in Driftwood.Handles(w)) yield return h; foreach (var h in Handrail.Handles(w)) yield return h; foreach (var h in Terraces.Handles(w).Concat(Hushed.Handles(w)).Concat(Graves.Handles(w))) yield return h; var up = new Vector3(0, .75f, 0);
        if (Kasa(w) is { } kasa && By(w, kasa, 4))
        {
            if (w.Fact("kasa") == "") yield return new("way.kasa", kasa + up, "Look under it", g => { g.Facts["kasa"] = "found"; g.Cue("cloth", kasa, .5f); g.Tell("One wooden sandal. It is warm.", 220); }) { Reach = 2.7f };
            if (w.Fact("kasa") == "gone" && w.Fact("kasa.sandal") == "mine") yield return new("way.kasa.give", kasa + up, "Put the wooden sandal down", g => { g.Facts["kasa.sandal"] = "down"; g.Cue("wood", kasa, .6f); g.Tell("It looks the other way. Do the same.", 240); }) { Reach = 2.7f };
        }
        if (By(w, Under.Value, 4) && w.Fact("kasa") == "home" && w.Fact("kasa.thanks") == "") yield return new("way.kasa.thanks", Under.Value + new Vector3(0, .1f, 0), "Pick up the paper", g => { g.Facts["kasa.thanks"] = "1"; g.Charms++; g.Cue("paper", Under.Value, .8f); g.Tell("Red, and oiled against the rain.", 210); }) { Reach = 2.9f };
        if (By(w, Gold.Value, 6) && w.Fact("kasa.sandal") == "") yield return new("way.sandal", Single, "Take the one without a partner", g => { g.Facts["kasa.sandal"] = "mine"; g.Cue("wood", Single, .5f); g.Tell("All the others hang in pairs.", 210); }) { Reach = 3.0f };
        if (By(w, Bath.Value, 4) && w.Fact("bath") == "") yield return new("way.bath", Bath.Value + new Vector3(0, .95f, 0), "Put a hand in", g => { g.Facts["bath"] = "1"; g.Cue("lap", Bath.Value, .6f); g.Tell("Just right. There are two towels, and one is very small.", 260); }) { Reach = 2.8f };
        var lamp = Ledge.Value + new Vector3(0, 1.32f, 0); if (By(w, Ledge.Value, 4) && w.Fact("ledge") == "") yield return new("way.ledge", lamp, "Look inside", g => { g.Facts["ledge"] = "1"; g.Cue("rub", lamp, .3f); g.Tell("Filled this night. The path up here has been shut for fifty-nine years.", 300); }) { Reach = 2.8f };
        for (int i = 0; i < Stones.Value.Length; i++) if (Filled(i) && By(w, Stones.Value[i].At, 3) && w.Fact("stone.oil") == "") { var at = Stones.Value[i].At; yield return new("way.oil", at + new Vector3(0, .42f, 0), "Touch the oil", g => { g.Facts["stone.oil"] = "1"; g.Cue("rub", at, .3f); g.Tell("Fresh. Small fingers have been in it.", 210); }) { Reach = 2.6f }; }
    }

    // ---------------------------------------------------------------- shapes

    internal static readonly Look Mossy = new("granite", new Wear(.5f, .4f, .62f) { Uneven = 1 }, 1, true), Oiled = new("washi", new Wear(.18f, .1f) { Both = true, Uneven = .5f, Tint = new(.105f, .050f, .185f, .45f), Thin = new(.24f, .085f, .30f) }), Deep = new("ash", default) { Plain = new(new(.010f, .016f, .014f, 1), 0, .22f) }, Band = new("washi", new Wear(.18f, .1f) { Both = true, Uneven = .5f, Tint = new(.78f, .72f, .60f, .5f), Thin = new(.5f, .42f, .30f) });

    /// <summary>As high as a knee, with a hollow for a dish of oil and a flat stone on top.</summary>
    private static readonly House Small = new("lamp-stone", (m, _, _) =>
    {
        int sides = m.Coarse ? 10 : 22; m.Slab(Mossy, new(0, .12f, 0), new(.22f, .52f, .21f), 0, new(.95f, .95f, .90f), 6, null, sides); m.Slab(Mossy, new(0, .355f, 0), new(.30f, .06f, .28f), 0, new(.95f, .95f, .90f), 6, null, sides); foreach (int s in (int[])[-1, 1]) m.Slab(Mossy, new(s * .095f, .43f, 0), new(.075f, .16f, .22f), 0, new(.95f, .95f, .90f), 6, null, sides); m.Slab(Mossy, new(0, .43f, -.085f), new(.2f, .16f, .06f), 0, new(.4f), 6, null, sides);
        m.Turned(Mossy, new(0, .50f, 0), [new(0, 0), new(.20f, .01f), new(.225f, .04f), new(.15f, .09f), new(.05f, .135f), new(0, .145f)], new(1.05f, 1.05f, 1.0f), m.Coarse ? 9 : 24, null, .014f); m.Turned(Looks.Jar, new(0, .372f, .02f), [new(0, 0), new(.035f, 0), new(.048f, .018f), new(.043f, .019f), new(0, .010f)], null, 14);
    }, .6f) { Plain = 22, Casts = 0b0011 };

    /// <summary>The lamp on the mountain: a foot, a post, a house for the light, and a wide roof with a stone knob.</summary>
    private static readonly House Tall = new("mountain-lamp", (m, _, _) =>
    {
        int sides = m.Coarse ? 14 : 36; m.Slab(Mossy, new(0, .06f, 0), new(.95f, .26f, .90f), .3f, null, 5, null, sides); m.Turned(Mossy, new(0, .15f, 0), [new(.30f, 0), new(.27f, .08f), new(.135f, .14f), new(.12f, .45f), new(.15f, .52f), new(.12f, .59f), new(.13f, .86f), new(.29f, .95f), new(.31f, 1.02f), new(0, 1.03f)], null, 26, null, .01f);
        foreach (int x in (int[])[-1, 1]) foreach (int z in (int[])[-1, 1]) m.Slab(Mossy, new(x * .155f, 1.325f, z * .155f), new(.085f, .31f, .085f), 0, null, 6, null, 12); m.Turned(Mossy, new(0, 1.46f, 0), [new(0, 0), new(.40f, .015f), new(.44f, .05f), new(.30f, .13f), new(.15f, .22f), new(.075f, .25f), new(.10f, .31f), new(.075f, .37f), new(0, .41f)], null, 28, null, .012f);
        m.Turned(Looks.Jar, new(0, 1.185f, 0), [new(0, 0), new(.07f, 0), new(.10f, .035f), new(.09f, .036f), new(0, .018f)], null, 18);
        // A flat stone to sit on, turned to the island. It is worn, and beside it lies a cone of salt.
        m.Slab(Looks.Granite, new(1.35f, .10f, -.55f), new(.95f, .36f, .55f), -.7f, null, 5, p => .05f * MathF.Exp(-(p.X * p.X + p.Z * p.Z) * 3), sides); for (int i = 0; i < 9; i++) m.Stone(Looks.Field, new(MathF.Cos(i * .7f) * (.62f + .15f * Dice(i, 1)), .02f, MathF.Sin(i * .7f) * (.62f + .15f * Dice(i, 2))), new Vector3(.24f, .12f, .19f) * (.8f + .5f * Dice(i, 3)), i, .5f, null, m.Coarse ? 6 : 12);
    }, 2) { Plain = 40 };

    private const int Ribs = 36; private const float Wide = .62f, High = 1.16f;
    /// <summary>An umbrella of plum paper with a white ring. It was red once, and in the first picture of the game it looked like a second mark for the goal. Where the hand would be it stands on one wooden sandal.</summary>
    private static readonly House Umbrella = new("kasa", (m, fine, _) =>
    {
        Vector3 Skin(float u, float v) { float a = u * MathF.Tau, r = Wide * v, sag = .012f * v * MathF.Abs(MathF.Sin(a * Ribs / 2)); return new(MathF.Cos(a) * (r - sag * .4f), High - .245f * MathF.Pow(v, 1.12f) - sag, MathF.Sin(a) * (r - sag * .4f)); }
        void Paper(Look look, float a, float b, int rows) => m.Sheet(look, (u, v) => Skin(u, float.Lerp(a, b, v)), m.Coarse ? Ribs : Ribs * 4, rows, Vector3.UnitY, (u, v) => new(u * 3, float.Lerp(a, b, v) * .6f), (_, v) => new(Vector3.One * (.85f + .15f * v), 1), (_, _, n) => n.Y < 0 ? -n : n);
        Paper(Oiled, .06f, .46f, 6); Paper(Band, .46f, .64f, 3); Paper(Oiled, .64f, 1, 6); m.Turned(Looks.Black, new(0, High - .035f, 0), [new(.045f, 0), new(.05f, .02f), new(.03f, .06f), new(.012f, .075f), new(0, .078f)], null, 16);
        for (int i = 0; i < Ribs; i++) { float u = i / (float)Ribs; fine.Tube(Looks.Bamboo, [Skin(u, .08f) - new Vector3(0, .008f, 0), Skin(u, .5f) - new Vector3(0, .008f, 0), Skin(u, .99f) - new Vector3(0, .006f, 0)], _ => .0035f, null, 4); fine.Tube(Looks.Bamboo, [new(MathF.Cos(u * MathF.Tau) * .03f, High - .33f, MathF.Sin(u * MathF.Tau) * .03f), Skin(u, .52f) - new Vector3(0, .012f, 0)], _ => .003f, null, 4); }
        m.Tube(Looks.Bamboo, [new(0, .07f, 0), new(.003f, .6f, 0), new(0, High - .02f, 0)], _ => .0135f, null, 12, null, 0, true); m.Turned(Looks.Black, new(0, High - .35f, 0), [new(.014f, 0), new(.034f, .004f), new(.034f, .03f), new(.014f, .034f)], null, 14); for (int k = 0; k < 9; k++) fine.Tube(Looks.Thread, [new(-.015f, .26f + k * .012f, .004f), new(0, .264f + k * .012f, .016f), new(.015f, .26f + k * .012f, .004f)], _ => .005f, null, 5);
        Geta(m);
    }, 1) { Plain = 50, Casts = 0b0111 };
    internal static void Geta(Maker m)
    {
        m.Box(Looks.Hinoki, new(.095f, .022f, .235f), new Vector3(0, .062f, 0), new(.85f, .72f, .58f), .009f); foreach (float z in (float[])[-.052f, .052f]) m.Box(Looks.Hinoki, new(.092f, .052f, .020f), new Vector3(0, .026f, z), new(.62f, .52f, .42f), .003f); foreach (int s in (int[])[-1, 1]) m.Tube(Looks.Red, [new(0, .072f, -.062f), new(s * .020f, .104f, -.02f), new(s * .040f, .094f, .035f), new(s * .042f, .070f, .066f)], _ => .0065f, null, 7);
    }
    private static readonly House Alone = new("one-geta", (m, _, _) => { Geta(m); m.Cord(Looks.Hemp, .004f, new(0, .07f, -.06f), new(.01f, .30f, -.01f), new(0, .55f, 0)); }, .5f), Lying = new("geta-down", (m, _, _) => Geta(m), .3f), Thanks = new("kasa-paper", (m, _, _) => m.Sheet(Oiled, (u, v) => new((u - .5f) * .09f, .016f + .010f * MathF.Sin(u * 5 + v * 3), (v - .5f) * .20f), 6, 10, Vector3.UnitY, (u, v) => new(u * .1f, v * .2f)), .3f);
    // What one tooth and the other leave in the clay.
    internal static readonly Lazy<Mesh[]> Print = new(() => { var m = new Maker(); foreach (float z in (float[])[-.052f, .052f]) m.Sheet(Looks.Dark, (u, v) => new((u - .5f) * .095f, .008f, z + (v - .5f) * .024f), 1, 1, Vector3.UnitY, (u, v) => new(u, v)); return m.Done(); });
    private static readonly Lazy<Instance[][]> Hops = new(() => [.. Enumerable.Range(0, 6).Select(i =>
    {
        var (a, on) = Stops.Value[i]; var b = Stops.Value[i + 1].At; int n = (int)(Far(a, b) / 1.25f); return Enumerable.Range(1, n - 1).Select(k => { float t = k / (float)n; var p = Ground.On(Mix(a, b, t) + Scale(Right(on), .10f * (Dice(k + i * 20, 4) - .5f))); return new Instance(Matrix4x4.CreateRotationY(MathF.Atan2(on.X, on.Z) + .3f * (Dice(k + i * 20, 5) - .5f)) * Tilt(p) * Matrix4x4.CreateTranslation(p), Vector4.One); }).ToArray();
    })]);
    internal static Matrix4x4 Tilt(Vector3 p) { var n = Vector3.Normalize(new(Ground.Height(p.X - .3f, p.Z) - Ground.Height(p.X + .3f, p.Z), .6f, Ground.Height(p.X, p.Z - .3f) - Ground.Height(p.X, p.Z + .3f))); var axis = Vector3.Cross(Vector3.UnitY, n); return axis.Length() < 1e-4f ? Matrix4x4.Identity : Matrix4x4.CreateFromAxisAngle(Vector3.Normalize(axis), MathF.Asin(MathF.Min(1, axis.Length()))); }

    // ---------------------------------------------------------------- the bath

    /// <summary>An iron kettle as large as a man, set in clay over a fire. A lid of wood floats in it, a branch holds two towels, and two pairs of sandals wait.</summary>
    private static readonly House Tub = new("wood-bath", (m, fine, _) =>
    {
        int sides = m.Coarse ? 16 : 44; m.Turned(Looks.Stove, new(0, -.1f, 0), [new(.80f, 0), new(.78f, .30f), new(.74f, .60f), new(.72f, .70f), new(.60f, .72f)], null, sides, null, .02f);
        m.Turned(Looks.Iron, new(0, .55f, 0), [new(.62f, .02f), new(.66f, .10f), new(.655f, .34f), new(.675f, .37f), new(.68f, .40f), new(.625f, .40f), new(.60f, .33f), new(.58f, .12f), new(0, .10f)], null, sides); m.Sheet(Deep, (u, v) => new(MathF.Cos(u * MathF.Tau) * v * .605f, .885f, MathF.Sin(u * MathF.Tau) * v * .605f), 24, 1, Vector3.UnitY, (u, v) => new(u, v));
        for (int i = 0; i < 5; i++) { float x = -.24f + i * .085f, half = .24f * MathF.Sqrt(MathF.Max(.05f, 1 - MathF.Pow((i - 2) / 2.7f, 2))); m.Timber(Looks.Hinoki, new(x, .893f, .12f - half), new(x, .893f, .12f + half), .082f, .022f, Vector3.UnitX, new(.85f, .74f, .62f), .001f); }
        // The mouth of the fire, wood beside it, and stones that hold the clay.
        m.Box(Looks.Dark, new(.36f, .30f, .10f), new Vector3(0, .12f, .735f)); m.Slab(Looks.Field, new(0, .31f, .76f), new(.56f, .12f, .16f), 0, new(.55f), 4, null, m.Coarse ? 8 : 20); foreach (int s in (int[])[-1, 1]) m.Slab(Looks.Field, new(s * .24f, .12f, .77f), new(.13f, .30f, .15f), .1f * s, new(.55f), 4, null, m.Coarse ? 8 : 20); for (int i = 0; i < 7; i++) m.Timber(Looks.Ember, new(-.12f + i * .04f, .03f + .02f * Dice(i, 6), .70f), new(-.10f + i * .035f, .05f, .80f), .035f, .03f);
        for (int i = 0; i < 15; i++) { int row = i < 6 ? 0 : i < 11 ? 1 : 2, k = i - (row == 0 ? 0 : row == 1 ? 6 : 11); m.Log(Looks.Cedar, new(.95f + k * .105f + row * .05f, .05f + row * .09f, .72f), new(.95f + k * .105f + row * .05f, .05f + row * .09f, 1.18f), .05f, .045f, default, new(.7f, .6f, .5f), .05f, 8); }
        for (int i = 0; i < 16; i++) { float a = 2.2f + i * .335f, r = .90f + .07f * Dice(i, 7); m.Stone(Looks.Field, new(MathF.Cos(a) * r, .07f, MathF.Sin(a) * r), new Vector3(.30f, .24f, .22f) * (.8f + .5f * Dice(i, 8)), -a, .5f, new(.8f), m.Coarse ? 7 : 14); }
        // Two steps: a tall one and a very low one.
        m.Slab(Looks.Granite, new(-1.05f, .10f, .05f), new(.46f, .34f, .52f), .1f, null, 5, null, m.Coarse ? 12 : 30); m.Slab(Looks.Granite, new(-1.42f, .02f, .30f), new(.26f, .16f, .26f), .5f, null, 5, null, m.Coarse ? 8 : 20);
        // A pole between two forks, with the towels.
        foreach (int s in (int[])[-1, 1]) m.Log(Looks.Cedar, new(-.25f + s * .75f, -.2f, -1.25f), new(-.25f + s * .78f, 1.52f, -1.28f), .032f, .024f, new(.02f, 0, 0), new(.6f, .52f, .45f), .1f, 8); m.Tube(Looks.Bamboo, [new(-1.25f, 1.47f, -1.25f), new(.78f, 1.45f, -1.25f)], _ => .019f, null, 10, null, 0, true);
        void Towel(float x, float wide, float drop, Look look) => m.Sheet(look, (u, v) => { float t = v * 2 - 1, y = 1.485f - MathF.Abs(t) * drop - .02f * MathF.Abs(t) * MathF.Sin(u * 9), z = -1.25f + MathF.Sign(t) * (.022f + .012f * MathF.Sin(u * 7 + v * 4) * MathF.Abs(t)); return new(x + (u - .5f) * wide, MathF.Abs(t) < .06f ? 1.478f : y, z); }, 14, 20, Vector3.UnitZ, (u, v) => new(u * wide, v * drop * 2)); Towel(-.75f, .36f, .52f, Looks.Linen); Towel(-.12f, .15f, .20f, Looks.Indigo);
        foreach (int s in (int[])[-1, 1]) { int k = s; Things.Put(fine, new(-1.62f + s * .07f, .0f, -.28f), 1.7f + .1f * s, q => Things.Sandal(q, .25f)); Things.Put(fine, new(-1.60f + k * .04f, 0, -.02f), 1.5f - .2f * k, q => Things.Sandal(q, .10f)); }
        Things.Put(m, new(-.62f, 0, .95f), .3f, q => Things.Tub(q, .13f, .15f, false, .7f));
    }, 2.4f) { Plain = 30 };
    private static ParticleEmitter[]? _steam;

    // ---------------------------------------------------------------- the golden maple

    private static Vector3 Single => _single.Value;
    private static readonly Lazy<Vector3[][]> Lines = new(() =>
    {
        var all = new List<Vector3[]>();
        void Line(Vector3 a, Vector3 b, float sag) => all.Add([.. Enumerable.Range(0, 17).Select(k => { float t = k / 16f; return Vector3.Lerp(a, b, t) - new Vector3(0, sag * 4 * t * (1 - t), 0); })]);
        for (int i = 0; i < 5; i++)
        {
            var p = Posts.Value[i]; var to = Vector3.Normalize((p - Gold.Value) with { Y = 0 }); if (i != 1) Line(Gold.Value + to * .62f + new Vector3(0, 2.75f, 0), p + new Vector3(0, 2.18f, 0), .34f);
            if (i < 4) foreach (float y in (float[])[2.12f, 1.42f]) if (i != 1 || y > 2) Line(p + new Vector3(0, y, 0), Posts.Value[i + 1] + new Vector3(0, y, 0), .24f + .1f * Dice(i, 17));
        }
        return [.. all];
    });
    private static readonly Lazy<Vector3> _single = new(() => Lines.Value[4][8] - new Vector3(0, .48f, 0));
    private static readonly House Frame = new("sandal-ropes", (m, _, _) =>
    {
        int n = 0; foreach (var p in Posts.Value) { var at = p - Gold.Value; n++; m.Log(Looks.Cedar, at - new Vector3(0, .3f, 0), at + new Vector3(.05f * (Dice(n, 18) - .5f), 2.34f, .05f * (Dice(n, 19) - .5f)), .062f, .05f, new(.02f, 0, .01f), new(.72f, .64f, .56f), .08f, m.Coarse ? 6 : 10); }
        foreach (var line in Lines.Value) m.Tube(Looks.Hemp, [.. line.Select(p => p - Gold.Value)], _ => .011f, null, m.Coarse ? 4 : 6);
        for (int k = 0; k < 3; k++) { int ring = k; m.Tube(Looks.Hemp, [.. Enumerable.Range(0, 25).Select(i => { float a = i / 24f * MathF.Tau; return new Vector3(MathF.Cos(a) * .66f, 2.71f + ring * .035f, MathF.Sin(a) * .66f); })], _ => .018f, null, 6); }
    }, 6) { Plain = 28 };
    private static readonly Lazy<Vector3[]> Hung = new(() => [.. Lines.Value.SelectMany((line, l) => { float long_ = Vector3.Distance(line[0], line[^1]); int many = (int)(long_ / .17f); return Enumerable.Range(1, many - 1).Where(k => Dice(k + l * 60, 20) > .10f && !(l == 4 && Math.Abs(k * 2 - many) < 5)).Select(k => { float s = (k + .3f * (Dice(k + l * 60, 21) - .5f)) / many * 16; int i = Math.Min(15, (int)s); return Vector3.Lerp(line[i], line[i + 1], s - i); }); })]);
    /// <summary>A pair on its cord. The old ones are grey, and nobody has ever taken one down.</summary>
    private static readonly Lazy<(Mesh[] Mesh, Instance[] All)> Pairs = new(() =>
    {
        var m = new Maker();
        foreach (int s in (int[])[-1, 1])
        {
            m.Sheet(Looks.Straw, (u, v) => { float x = (u - .5f) * .25f, w = .045f * MathF.Pow(MathF.Max(.02f, 1 - MathF.Pow(MathF.Abs(u * 2 - 1), 6)), .55f); return new(s * .035f + (v * 2 - 1) * w * .9f, -.24f + x, s * .012f + .006f * MathF.Cos(u * 6)); }, 8, 2, Vector3.UnitZ, (u, v) => new(v * .1f, u * .25f)); m.Tube(Looks.Indigo, [new(s * .035f - .036f, -.27f, s * .012f), new(s * .035f, -.175f, s * .012f + .024f), new(s * .035f + .036f, -.27f, s * .012f)], _ => .0055f, null, 3);
            m.Tube(Looks.Straw, [new(s * .035f, -.13f, s * .012f), new(s * .010f, -.05f, 0), new(0, .012f, 0)], _ => .004f, null, 3);
        }
        var all = new List<Instance>(); int k = 0;
        foreach (var p in Hung.Value) { k++; float old = Dice(k, 9); all.Add(new(Matrix4x4.CreateScale(1.15f + .25f * Dice(k, 10)) * Matrix4x4.CreateRotationY(Dice(k, 11) * MathF.Tau) * Matrix4x4.CreateRotationZ(.16f * (Dice(k, 12) - .5f)) * Matrix4x4.CreateTranslation(p), new(Vector3.Lerp(new(1.15f, .95f, .62f), new(.42f, .41f, .39f), old) * (.8f + .4f * Dice(k, 13)), 1))); }
        return (m.Done(), [.. all]);
    });

    // ---------------------------------------------------------------- the tower

    /// <summary>Four legs that lean together, a ladder, a floor with a rail, a small roof, and under it the bell that calls the town when something burns.</summary>
    private static readonly House Watch = new("watchtower", (m, _, _) =>
    {
        const float foot = 1.45f, head = .82f, up = 8.2f; var old = new Vector3(.78f, .70f, .62f); Vector3 Leg(int x, int z, float y) { float w = float.Lerp(foot, head, y / up); return new(x * w, y, z * w); }
        foreach (int x in (int[])[-1, 1]) foreach (int z in (int[])[-1, 1]) { m.Timber(Looks.Cedar, Leg(x, z, -.3f), Leg(x, z, up + 2.0f), .19f, .19f, null, old, .006f); m.Slab(Looks.Granite, new(x * (foot + .02f), .02f, z * (foot + .02f)), new(.46f, .24f, .46f), 0, null, 5, null, m.Coarse ? 8 : 20); }
        for (int k = 0; k < 4; k++) { float y = .9f + k * 1.95f, y2 = y + 1.75f; foreach (int s in (int[])[-1, 1]) { m.Timber(Looks.Cedar, Leg(-1, s, y), Leg(1, s, y), .13f, .07f, Vector3.UnitY, old * .9f); m.Timber(Looks.Cedar, Leg(s, -1, y), Leg(s, 1, y), .13f, .07f, Vector3.UnitY, old * .9f); int d = k % 2 * 2 - 1; m.Timber(Looks.Cedar, Leg(-d, s, y), Leg(d, s, y2), .10f, .05f, Vector3.UnitY, old * .85f); m.Timber(Looks.Cedar, Leg(s, d, y), Leg(s, -d, y2), .10f, .05f, Vector3.UnitY, old * .85f); } }
        for (int i = 0; i < 9; i++) m.Timber(Looks.Cedar, new(-1.12f + i * .28f, up, -1.15f), new(-1.12f + i * .28f, up, 1.15f), .265f, .045f, Vector3.UnitX, old * (.8f + .3f * Dice(i, 14))); foreach (float y in (float[])[.42f, .86f]) foreach (int s in (int[])[-1, 1]) { m.Timber(Looks.Cedar, new(-1.05f, up + y, s * 1.05f), new(1.05f, up + y, s * 1.05f), .08f, .05f, Vector3.UnitY, old); m.Timber(Looks.Cedar, new(s * 1.05f, up + y, -1.05f), new(s * 1.05f, up + y, 1.05f), .08f, .05f, Vector3.UnitY, old); }
        foreach (int x in (int[])[-1, 1]) foreach (int z in (int[])[-1, 1]) m.Timber(Looks.Cedar, new(x * 1.05f, up, z * 1.05f), new(x * 1.05f, up + .92f, z * 1.05f), .08f, .08f, null, old);
        // A hipped roof of split boards.
        for (int side = 0; side < 4; side++) { var turn = Matrix4x4.CreateRotationY(side * MathF.PI / 2); for (int row = 0; row < 3; row++) for (int i = 0; i < 9; i++) { float t = (i + .5f) / 9 * 2 - 1, near = 1.45f - row * .46f, far = near - .56f, x = t * near; if (far < .05f) far = .05f; var a = new Vector3(x, up + 2.05f + (1.45f - near) * .62f + row * .012f, near); var b = new Vector3(x * MathF.Max(.05f, far / near), up + 2.05f + (1.45f - far) * .62f + .015f, far); m.Timber(Looks.Shingle, Vector3.Transform(a, turn), Vector3.Transform(b, turn), near * .235f, .02f, Vector3.TransformNormal(Vector3.UnitX, turn), new Vector3(.95f, .88f, .80f) * (.6f + .5f * Dice(i + row * 9 + side * 30, 15))); } }
        m.Turned(Looks.Cedar, new(0, up + 2.88f, 0), [new(0, 0), new(.12f, .02f), new(.09f, .12f), new(.13f, .20f), new(0, .30f)], old, 12); m.Timber(Looks.Cedar, new(-.9f, up + 1.92f, 0), new(.9f, up + 1.92f, 0), .10f, .10f, Vector3.UnitY, old);
        m.Turned(Looks.Iron, new(0, up + 1.22f, 0), [new(.20f, 0), new(.21f, .04f), new(.175f, .16f), new(.165f, .38f), new(.12f, .50f), new(.03f, .55f), new(.03f, .62f), new(0, .63f)], null, 24); m.Cord(Looks.Rope, .012f, new(.32f, up + 1.9f, .1f), new(.33f, up + 1.35f, .1f)); m.Log(Looks.Hinoki, new(.33f, up + 1.35f, .1f), new(.34f, up + 1.0f, .1f), .025f, .035f, default, old);
        // The ladder leans on the side of the street.
        foreach (int s in (int[])[-1, 1]) m.Timber(Looks.Cedar, new(s * .22f, -.1f, 1.95f), new(s * .20f, up + .75f, 1.02f), .07f, .05f, Vector3.UnitX, old); for (int i = 0; i < 24; i++) { float t = (i + .6f) / 25; m.Timber(Looks.Cedar, Vector3.Lerp(new(-.22f, -.1f, 1.95f), new(-.20f, up + .75f, 1.02f), t), Vector3.Lerp(new(.22f, -.1f, 1.95f), new(.20f, up + .75f, 1.02f), t), .045f, .035f, null, old * .8f); }
    }, 7) { Plain = 45, Casts = 0b0111 };

    // ---------------------------------------------------------------- the picture

    private static Mesh Flame => field ??= new([.. ((Vector2[])[new(0, 0), new(1, 0), new(1, 1), new(0, 1)]).Select(q => new Vertex(new(q.X - .5f, q.Y - .5f, 0), Vector3.UnitZ, Vector4.One, q))], [0, 1, 2, 0, 2, 3])
        { Shading = Assets.Load(typeof(ProjectGame).Assembly).Surface("tale_ember").CreateMaterial(new PbrMaterial(Vector4.One, 0, 1), new MaterialState { Blend = MaterialBlend.Add, Fog = false }) };

    /// <summary>One flame that looks at the eye. From far away it is drawn as large as one still sees it.</summary>
    internal static Instance? Burning(Canvas canvas, Vector3 at, float size, float least, float strong, int own)
    {
        var to = canvas.Eye - at; float far = to.Length(), wide = MathF.Max(size, far * least); if (far < .1f) return null; to /= far; var side = Vector3.Normalize(Vector3.Cross(Vector3.UnitY, to)); var up = Vector3.Cross(to, side); at += to * MathF.Min(size * .5f, far * .2f);
        return new(new Matrix4x4(side.X * wide, side.Y * wide, side.Z * wide, 0, up.X * wide, up.Y * wide, up.Z * wide, 0, to.X, to.Y, to.Z, 0, at.X, at.Y, at.Z, 1), new(strong, own * .37f, 0, 1));
    }
    internal static void Flames(Canvas canvas, List<Instance> lit, string id) { if (lit.Count > 0) canvas.Scene.Batches.Add(new(Flame, [.. lit]) { Id = id }); }

    public static void Draw(ProjectGame w, Canvas canvas)
    {
        if (!There(w)) return; float hour = w.Hour, t = canvas.Time; var lit = new List<Instance>();
        // A flame far away is drawn as large as one still sees it.
        void Burn(Vector3 at, float size, float least, float strong, int own) { if (Burning(canvas, at, size, least, strong, own) is { } one) lit.Add(one); }
        if (canvas.Sees(Road(46).At, 60, 330))
        {
            float on = Math.Clamp(MathF.Max(8.4f - hour, hour - 17.6f) * 3, 0, 1);
            for (int i = 0; i < Stones.Value.Length; i++)
            {
                var (at, turn) = Stones.Value[i]; if (Vector3.Distance(canvas.Eye, at) < 55) Small.Draw(canvas, Set(at, turn), copy: i); if (!Filled(i) || on <= 0) continue; var dish = at + new Vector3(0, .425f, 0); Burn(dish, .17f, .011f, 1.7f * on, i);
                if (Vector3.Distance(canvas.Eye, dish) < 26) canvas.Lights.Add(LocalLight.Point(dish + new Vector3(MathF.Sin(turn) * .16f, .02f, MathF.Cos(turn) * .16f), new Vector3(1, .50f, .18f) * .22f * on * (1 + .10f * MathF.Sin(t * 9 + i * 2)), 4.6f, false));
            }
        }
        // It burns through the day. Against the sun only its warm point is left.
        float day = Math.Clamp((hour - 7.5f) * .5f, 0, 1) * Math.Clamp((17.5f - hour) * .5f, 0, 1);
        var lamp = Ledge.Value + new Vector3(0, 1.30f, 0); float away = Vector3.Distance(canvas.Eye, lamp); if (away < 900) { if (away < 260) Tall.Draw(canvas, Set(Ledge.Value, .88f)); Burn(lamp, .42f, .030f, 3.6f - 2.0f * day, 3); if (away < 30) canvas.Lights.Add(LocalLight.Point(lamp, new Vector3(1, .52f, .20f) * .35f * (1 + .08f * MathF.Sin(t * 8.3f)), 7, false)); }
        if (canvas.Sees(Tower.Value + new Vector3(0, 5, 0), 7, 700)) Watch.Draw(canvas, Set(Tower.Value, Momiji.Toward(1)));
        Walks(w, canvas, t); Steams(canvas, Burn); Hangs(w, canvas); Finds.Draw(w, canvas, Burn); Driftwood.Draw(w, canvas, Burn); Handrail.Draw(w, canvas); Terraces.Draw(w, canvas, Burn); Hushed.Draw(w, canvas, Burn); Graves.Draw(w, canvas, Burn);
        Flames(canvas, lit, "wayside-flames");
    }

    private static void Walks(ProjectGame w, Canvas canvas, float t)
    {
        if (Kasa(w) is { } at && canvas.Sees(at, 1.5f, 260))
        {
            // It is not quite still. When somebody comes close it shivers.
            float near = Math.Clamp((7 - Vector3.Distance(canvas.Eye, at)) / 4, 0, 1), sway = .020f * MathF.Sin(t * 1.3f) + near * .010f * MathF.Sin(t * 31); Umbrella.Draw(canvas, Matrix4x4.CreateRotationX(.07f + sway) * Matrix4x4.CreateRotationZ(.05f + .015f * MathF.Sin(t * .9f)) * Set(at, 1.1f + .7f * Stop(w)), RenderPass.Both, near > 0);
        }
        if (w.Fact("kasa.sandal") == "down") Lying.Draw(canvas, Set(Ground.On(Under.Value + new Vector3(.35f, 0, .25f)), .6f)); if (w.Fact("kasa") == "home" && w.Fact("kasa.thanks") == "") Thanks.Draw(canvas, Set(Under.Value, .9f));
        int gone = w.Fact("kasa") is "" or "found" ? Stop(w) : 6; for (int i = 0; i < gone; i++) if (canvas.Sees(Stops.Value[i].At, 12, 45)) foreach (var mesh in Print.Value) canvas.Scene.Batches.Add(new(mesh, Hops.Value[i]) { StaticTransforms = true, Passes = RenderPass.Color, Id = "home-kasa-print" + i });
    }

    private static void Steams(Canvas canvas, Action<Vector3, float, float, float, int> burn)
    {
        var at = Bath.Value; float far = Vector3.Distance(canvas.Eye, at); if (far > 330) return; if (far < 110) Tub.Draw(canvas, Set(at, .7f)); var mouth = at + Vector3.Transform(new(0, .16f, .86f), Matrix4x4.CreateRotationY(.7f)); if (far < 120) burn(mouth, .5f, 0, 1.1f, 7);
        if (far < 25) canvas.Lights.Add(LocalLight.Point(mouth + new Vector3(0, .1f, 0), new Vector3(1, .42f, .13f) * .25f * (1 + .12f * MathF.Sin(canvas.Time * 9)), 4, false));
        if (!canvas.Sees(at + new Vector3(0, 6, 0), 9, 330)) return; _steam ??= [new(EffectLibrary.Smoke(.75f, .55f).Layers[0].Effect, 61, at + new Vector3(0, .95f, 0), 0), new(EffectLibrary.Smoke(.40f, .75f).Layers[0].Effect, 67, at + new Vector3(.35f, .95f, .2f), 0)];
        foreach (var one in _steam) { one.Advance(canvas.Time); one.Draw(canvas.Scene); }
    }

    private static void Hangs(ProjectGame w, Canvas canvas)
    {
        if (!canvas.Sees(Gold.Value + new Vector3(0, 3, 0), 7, 75)) return; Frame.Draw(canvas, Set(Gold.Value)); var (mesh, all) = Pairs.Value; for (int i = 0; i < mesh.Length; i++) canvas.Scene.Batches.Add(new(mesh[i], all) { StaticTransforms = true, ShadowCascades = 0b0001, Id = "home-sandals" + i });
        if (w.Fact("kasa.sandal") == "") Alone.Draw(canvas, Set(Single - new Vector3(0, .07f, 0), .4f));
    }
}
