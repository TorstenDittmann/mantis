using System.Numerics;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;
using MantisProject.Homes;
using static MantisProject.Exact;

namespace MantisProject.Island;

/// <summary>
/// What one meets who leaves the roads around the ridge. Each is of another kind: something to take and to give, something that hides, something to read, something that watches,
/// and something that answers. South of the charcoal burner hang hats for the rain, six small stone people have only five of them, and a boat sits in a tree. North there is a door as high as
/// a knee, and a stone from before the great wave. East a giant of straw guards the land, and a bell lies in the sand.
/// </summary>
internal static class Finds
{
    private static Matrix4x4 Set(Vector3 at, float turn = 0) => Matrix4x4.CreateRotationY(turn) * Matrix4x4.CreateTranslation(at);
    private static float Dice(int k, uint row = 0) => Maker.Dice(k, 921 + row);
    private static bool By(ProjectGame w, Vector3 at, float far) => Far(w.Hunter.Feet, at) < far;
    private static Vector3 At(float x, float z) => Ground.On(new(x, 0, z));

    /// <summary>Where they stand, for walks and maps: a name and the point.</summary>
    public static readonly (string Name, float X, float Z, float Room)[] Spots = [("hats", -90, 212, 5), ("six", -90, 268, 6), ("boat", -84, 352, 11), ("door", -85, -384, 6), ("wave", -89, -451, 5), ("hearth", -92, -522, 6), ("giant", 11, -283, 7), ("bell", 95, -288, 5)];
    private static Vector3 Spot(string name) { foreach (var s in Spots) if (s.Name == name) return At(s.X, s.Z); throw new ArgumentException(name); }
    private static readonly Lazy<Vector3> Hats = new(() => Spot("hats")), Six = new(() => Spot("six")), Tree = new(() => Spot("boat")), Door = new(() => Spot("door")), Wave = new(() => Spot("wave")), Hearth = new(() => Spot("hearth")), Giant = new(() => Spot("giant")), Bell = new(() => Spot("bell"));
    // All of them look at whoever comes from the ridge, only the giant looks out to the sea.
    private const float South = MathF.PI, North = 0, West = -MathF.PI / 2, East = MathF.PI / 2;

    public static bool Open(Vector3 p) { foreach (var s in Spots) if (Far(p, new(s.X, 0, s.Z)) < s.Room) return true; return false; }
    public static bool Tended(Vector3 p) { foreach (var s in Spots) if (Far(p, new(s.X, 0, s.Z)) < (s.Name switch { "boat" => 4.2f, "giant" => 3.4f, "bell" => 2.6f, "hearth" or "six" or "door" => 2.4f, _ => 1.6f })) return true; return false; }
    private static Vector3 Little(int i) => Ground.On(Six.Value + new Vector3(-(i - 2.5f) * .62f, 0, .10f * ((i * 5) % 3 - 1)));
    public static IEnumerable<Pillar> Solids()
    {
        foreach (int s in (int[])[-1, 1]) yield return new(Hats.Value + new Vector3(s * 1.05f, 0, 0), .08f, 2, Pillar.Post);
        for (int i = 0; i < 6; i++) yield return new(Little(i), .20f, .8f, Pillar.Post);
        yield return new(Tree.Value, .62f, 6, Pillar.Post); yield return new(Door.Value, 1.35f, 2.6f, Pillar.Post); yield return new(Wave.Value, .48f, 2.1f, Pillar.Post); yield return new(Bell.Value, .72f, 1.2f, Pillar.Post);
        foreach (int s in (int[])[-1, 1]) yield return new(Ground.On(Giant.Value + new Vector3(0, 0, s * .55f)), .34f, 5, Pillar.Post);
    }

    // ---------------------------------------------------------------- what happens

    private static int Number(ProjectGame w, string fact) => int.TryParse(w.Fact(fact), out int n) ? n : 0;
    /// <summary>The thanks of the six stand on the side to which one walked on: at the boat, or back at the hats.</summary>
    private static Vector3 Gift(ProjectGame w) => w.Fact("six") == "south" ? Ground.On(Tree.Value + new Vector3(1.2f, 0, -2.0f)) : Ground.On(Hats.Value + new Vector3(.2f, 0, 1.3f));
    private static bool Sees(ProjectGame w, Vector3 p) => Dot(Unit(p - w.Hunter.Eyes), w.Hunter.Sight) > .25f;

    public static void Tick(ProjectGame w)
    {
        var feet = w.Hunter.Feet;
        if (w.Fact("six") == "given" && !By(w, Six.Value, 38)) { w.Facts["six"] = feet.Z > Six.Value.Z ? "south" : "north"; w.Cue("stone-feet", Little(3), 1); }
        // The lamp behind the little door burns again when one has gone. Then somebody has put something out.
        if (w.Fact("door") == "dark" && !By(w, Door.Value, 14)) w.Facts["door"] = "thanks";
        // The giant turns its face, but only while nobody looks.
        if (w.Tick % 20 == 0 && By(w, Giant.Value, 45) && !Sees(w, Giant.Value + new Vector3(0, 3, 0)))
        {
            var to = feet - Giant.Value; int turn = (int)MathF.Round(MathF.Atan2(to.X, to.Z) * 12 / MathF.PI); string now = turn.ToString(); if (w.Fact("giant.face") != now) { w.Facts["giant.face"] = now; w.Cue("straw-turn", Giant.Value + new Vector3(0, 3.6f, 0), 1); }
        }
        if (Number(w, "surf") is > 0 and var left)
        {
            w.Facts["surf"] = (left - 1).ToString(); if (left is 90 or 1) w.Cue("sea-bell", At(128, -286), 1); if (left == 1) { w.Facts.Remove("surf"); if (w.Fact("surf.heard") == "") { w.Facts["surf.heard"] = "1"; w.Tell("You struck once. The sea has struck twice.", 260); } }
        }
        if (Number(w, "boat.down") is > 0 and < 100 and var down) w.Facts["boat.down"] = (down + 1).ToString();
    }

    /// <summary>What to do now at the six stones, the little door or the boat, in one plain line, and where. See Steps.</summary>
    internal static (string Do, Vector3 At)? Next(ProjectGame w, string id)
    {
        if (id == "six") return w.Fact("six") switch { "" => ("[look] Take a hat from the rack", Hats.Value + new Vector3(-.35f, 1.42f, .1f)), "hat" => ("[look] Put the hat on the last of the six stone children", Little(5) + new Vector3(0, .62f, 0)), "south" or "north" => ("[look] Look into the bale of rice", Gift(w) + new Vector3(0, .3f, 0)), _ => null };
        if (id == "door") { var knob = Ground.On(Door.Value + new Vector3(0, 0, 1.45f)) + new Vector3(0, .32f, 0); return w.Fact("door") switch { "" => ("[look] Knock at the little door in the root", knob), "dark" => ("Go away from the little door, and come back later", Ground.On(Door.Value + new Vector3(0, 0, 18))), "thanks" => ("[look] Pick up what lies before the little door", knob + new Vector3(.35f, -.05f, .2f)), _ => null }; }
        int down = Number(w, "boat.down"); var rope = Tree.Value + new Vector3(-2.1f, 1.25f, -1.55f); if (down == 0) return ("[look] Pull the rope under the boat in the tree", rope); if (down < 100) return ("Wait until the basket is down", rope);
        return w.Fact("boat.note") switch { "" => ("[look] Read the note in the basket", rope - new Vector3(.6f, .5f, 0)), "1" => ("[look] Give the dog the fish", rope - new Vector3(.6f, .5f, 0)), _ => null };
    }
    public static IEnumerable<Handle> Handles(ProjectGame w)
    {
        if (By(w, Hats.Value, 5))
        {
            var board = Hats.Value + new Vector3(.62f, 1.25f, 0); if (w.Fact("hats.read") == "") yield return new("find.hats.read", board, "Read the board", g => { g.Facts["hats.read"] = "1"; g.Cue("rub", board, .3f); g.Tell("“From here on it rains. Take one, bring one back.”", 260); }) { Reach = 2.9f };
            if (w.Fact("six") == "") yield return new("find.hat", Hats.Value + new Vector3(-.35f, 1.42f, .1f), "Take a hat", g => { g.Facts["six"] = "hat"; g.Cue("straw", Hats.Value, .8f); g.Tell("Good straw. It fits nobody, it is too small.", 210); }) { Reach = 2.9f };
        }
        if (By(w, Little(5), 4) && w.Fact("six") is "" or "hat" && By(w, Six.Value, 6))
        {
            var head = Little(5) + new Vector3(0, .62f, 0); if (w.Fact("six") == "hat") yield return new("find.six.give", head, "Put the hat on the last one", g => { g.Facts["six"] = "given"; g.Cue("straw", head, .8f); g.Tell("Now it rains on none of them.", 210); }) { Reach = 2.8f };
            else if (w.Fact("six.seen") == "") yield return new("find.six.look", head, "Wipe its head", g => { g.Facts["six.seen"] = "1"; g.Cue("cloth", head, .4f); g.Tell("Five have a hat. This one has a snail.", 230); }) { Reach = 2.8f };
        }
        if (w.Fact("six") is "south" or "north" && Gift(w) is var gift && By(w, gift, 4)) yield return new("find.six.thanks", gift + new Vector3(0, .3f, 0), "Look into the bale", g => { g.Facts["six"] = "thanked"; g.Charms++; g.Cue("paper", gift, .8f); g.Tell("Rice, and a charm. Six pairs of round feet have pressed the grass.", 280); }) { Reach = 2.8f };
        if (By(w, Tree.Value, 5))
        {
            int down = Number(w, "boat.down"); var rope = Tree.Value + new Vector3(-2.1f, 1.25f, -1.55f); if (down == 0) yield return new("find.boat", rope, "Pull the rope", g => { g.Facts["boat.down"] = "1"; g.Cue("rope-down", rope, 1); }) { Reach = 2.9f };
            if (down == 100 && w.Fact("boat.note") == "") yield return new("find.boat.note", rope - new Vector3(.6f, .5f, 0), "Read the note", g => { g.Facts["boat.note"] = "1"; g.Cue("paper", rope, .6f); g.Tell("“One fish for whoever comes by. We stay up here. It will not get us twice.”", 320); }) { Reach = 2.9f };
            if (down == 100 && w.Fact("boat.note") == "1") yield return new("find.boat.fish", rope - new Vector3(.6f, .5f, 0), "Give the dog the fish", g => { g.Facts["boat.note"] = "eaten"; g.Cue("chew", g.Dog.Feet, .8f); g.Tell("Head first, and then it looks up for a long time.", 230); }) { Reach = 2.9f };
        }
        if (By(w, Door.Value, 5))
        {
            var knob = Ground.On(Door.Value + new Vector3(0, 0, 1.45f)) + new Vector3(0, .32f, 0); if (w.Fact("door") == "") yield return new("find.door", knob, "Knock", g => { g.Facts["door"] = "dark"; g.Cue("little-knock", knob, 1); g.Tell("The light goes out. Somebody holds a very small breath.", 270); }) { Reach = 2.6f };
            if (w.Fact("door") == "thanks") yield return new("find.door.gift", knob + new Vector3(.35f, -.05f, .2f), "Pick up the acorn", g => { g.Facts["door"] = "friend"; g.Charms++; g.Cue("acorn", knob, .8f); g.Tell("Polished with lamp oil, and a charm under it. The others never knocked.", 280); }) { Reach = 2.8f };
        }
        if (By(w, Wave.Value, 4) && w.Fact("wave") == "") yield return new("find.wave", Wave.Value + new Vector3(0, 1.35f, .2f), "Read the stone", g => { g.Facts["wave"] = "1"; g.Cue("rub", Wave.Value, .3f); g.Tell("“The sea came up to here. Build no house below this stone.”", 280); }) { Reach = 2.8f };
        if (By(w, Hearth.Value, 4) && w.Fact("hearth") == "") yield return new("find.hearth", Hearth.Value + new Vector3(0, .35f, 0), "Look at the bowl", g => { g.Facts["hearth"] = "1"; g.Cue("lap", Hearth.Value, .4f); g.Tell(g.Fact("wave") == "1" ? "Below the stone. The house is long gone, and the bowl is filled to the brim." : "No walls, no roof. The bowl is filled to the brim, and the water is fresh.", 300); }) { Reach = 2.8f };
        if (By(w, Giant.Value, 5) && w.Fact("giant") == "") yield return new("find.giant", Giant.Value + new Vector3(.45f, 1.55f, 0), "Read the belt", g => { g.Facts["giant"] = "1"; g.Cue("rub", Giant.Value, .3f); g.Tell("“Watch the sea. Never look at us.”", 230); }) { Reach = 3.1f };
        if (By(w, Bell.Value, 4) && w.Fact("surf") == "") yield return new("find.bell", Bell.Value + new Vector3(0, .95f, 0), "Strike the bell", g => { g.Facts["surf"] = "330"; g.Cue("sand-bell", Bell.Value + new Vector3(0, .7f, 0), 1); }) { Reach = 2.8f };
    }

    // ---------------------------------------------------------------- shapes

    private static readonly Look Mossy = new("granite", new Wear(.5f, .4f, .62f) { Uneven = 1 }, 1, true), Bronze = new("castiron", new Wear(.4f, .5f) { Uneven = 1, Tint = new(.10f, .26f, .21f, .7f) }), Hull = new("cedar", new Wear(.3f, .2f) { Uneven = .6f });
    private static readonly Vector3 Old = new(.72f, .66f, .60f), Bleak = new(1.05f, 1.02f, .98f), Green = new(2.4f, 5.2f, 4.2f);
    private static void Worn(Maker m, Vector3 at, float turn, float size) => Things.Put(m, at, turn, Things.Hat, -MathF.PI / 2, 0, size);
    /// <summary>Signs cut into a stone or a board: rows of short dark strokes on the side that looks along Z.</summary>
    private static void Signs(Maker m, Vector3 at, float wide, float high, int columns, int rows, int seed)
    {
        for (int c = 0; c < columns; c++) for (int r = 0; r < rows; r++) for (int k = 0; k < 4; k++)
        {
            int n = seed + c * 97 + r * 13 + k; float cell = MathF.Min(wide / columns, high / rows) * .72f, x = ((c + .5f) / columns - .5f) * wide + (Dice(n, 1) - .5f) * cell * .5f, y = (.5f - (r + .5f) / rows) * high + (Dice(n, 2) - .5f) * cell * .7f; bool lies = k % 2 == 0; float l = cell * (.4f + .5f * Dice(n, 3)), t = cell * .11f;
            m.Box(Looks.Dark, lies ? new(l, t, .004f) : new(t, l, .004f), at + new Vector3(x, y, 0), null, .001f);
        }
    }

    private static readonly House Rack = new("hat-rack", (m, fine, _) =>
    {
        foreach (int s in (int[])[-1, 1]) { m.Log(Looks.Cedar, new(s * 1.05f, -.3f, 0), new(s * 1.03f, 1.98f, 0), .055f, .045f, default, Old, .06f, m.Coarse ? 6 : 10); m.Stone(Looks.Field, new(s * 1.12f, .03f, .1f), new(.24f, .16f, .2f), s, .5f, null, m.Coarse ? 6 : 12); }
        m.Tube(Looks.Bamboo, [new(-1.35f, 1.62f, .04f), new(1.35f, 1.66f, .04f)], _ => .021f, null, 9, null, 0, true); foreach (int s in (int[])[-1, 1]) fine.Lash(Looks.Rope, new(s * 1.03f, 1.64f, .02f), Vector3.UnitX, .055f, .006f);
        // A small roof keeps what waits there dry.
        foreach (int s in (int[])[-1, 1]) for (int i = 0; i < 8; i++) { float x = -1.22f + i * .35f; m.Timber(Looks.Shingle, new(x, 2.13f, s * .02f), new(x, 1.93f, s * .42f), .34f, .018f, Vector3.UnitX, Old * (.8f + .3f * Dice(i + s * 9, 4))); } m.Log(Looks.Cedar, new(-1.4f, 2.14f, 0), new(1.4f, 2.14f, 0), .035f, .03f, default, Old, .05f, 8);
        m.Box(Looks.Hinoki, new(.44f, .62f, .024f), new Vector3(.62f, 1.25f, .06f), Old); Signs(m, new(.62f, 1.25f, .074f), .34f, .52f, 3, 6, 5); fine.Cord(Looks.Hemp, .005f, new(.45f, 1.55f, .06f), new(.45f, 1.66f, .04f)); fine.Cord(Looks.Hemp, .005f, new(.79f, 1.55f, .06f), new(.79f, 1.66f, .04f));
        Things.Put(m, new(-.86f, .58f, .06f), 0, Things.Cape); Things.Put(m, new(.12f, 1.36f, .07f), 0, Things.Hat);
    }, 1.6f) { Plain = 26 };
    private static readonly House Loose = new("one-hat", (m, _, _) => { if (m.Coarse) { m.Turned(Looks.Straw, default, [new(.235f, 0), new(.12f, .08f), new(.02f, .15f), new(0, .15f)], null, 14); return; } Things.Put(m, default, 0, Things.Hat, -MathF.PI / 2); }, .3f) { Plain = 8 };

    /// <summary>A child of stone: a round head, a smile that the rain has nearly taken, hands together, and a red bib that somebody sews anew each year.</summary>
    internal static void Child(Maker m, Vector3 at, int k)
    {
        float s = .92f + .16f * Dice(k, 5); int sides = m.Coarse ? 10 : 24; Things.Put(m, at, .10f * (Dice(k, 6) - .5f), q =>
        {
            q.Slab(Mossy, new(0, .05f, 0), new(.42f, .20f, .38f), .1f * k, null, 5, null, sides); q.Turned(Mossy, new(0, .14f, 0), [new(.15f, 0), new(.155f, .06f), new(.135f, .22f), new(.125f, .30f), new(.07f, .365f), new(.055f, .38f)], null, sides, null, .008f);
            q.Turned(Mossy, new(0, .50f, .005f), [new(0, 0), new(.06f, .008f), new(.105f, .055f), new(.115f, .11f), new(.10f, .165f), new(.055f, .205f), new(0, .215f)], null, sides, null, .004f);
            foreach (int e in (int[])[-1, 1]) { q.Box(Looks.Dark, new(.034f, .005f, .006f), new Vector3(e * .042f, .615f, .112f), null, .001f); q.Stone(Mossy, new(e * .112f, .60f, 0), new(.03f, .06f, .035f), 0, .1f, null, 8); q.Stone(Mossy, new(e * .035f, .36f, .125f), new(.065f, .10f, .05f), e * .4f, .1f, null, 8); } q.Box(Looks.Dark, new(.03f, .005f, .006f), new Vector3(0, .562f, .108f), null, .001f);
            q.Sheet(Looks.Red, (u, v) => { float a = (u - .5f) * 2.5f, r = .098f + .062f * v + .006f * MathF.Sin(u * 17) * v; return new(MathF.Sin(a) * r, .502f - .15f * v * MathF.Cos(a * .55f), MathF.Cos(a) * r + .012f); }, m.Coarse ? 6 : 16, m.Coarse ? 2 : 6, Vector3.UnitZ, (u, v) => new(u * .3f, v * .16f));
        }, 0, 0, s);
    }
    private static readonly House Children = new("six-children", (m, _, _) =>
    {
        for (int i = 0; i < 6; i++) { var at = Little(i) - Six.Value; at = Vector3.Transform(at, Matrix4x4.CreateRotationY(-South)); Child(m, at, i); if (i < 5) { if (m.Coarse) m.Turned(Looks.Straw, at + new Vector3(0, .63f, 0), [new(.22f, 0), new(.11f, .08f), new(0, .15f)], null, 12); else Worn(m, at + new Vector3(.01f * i - .02f, .63f, 0), i, .95f); } }
        m.Turned(Looks.Jar, new(0, .02f, .62f), [new(0, 0), new(.05f, 0), new(.075f, .035f), new(.065f, .036f), new(0, .02f)], null, 16); m.Slab(Mossy, new(0, -.02f, .62f), new(.34f, .12f, .26f), .2f, null, 5, null, m.Coarse ? 8 : 18);
        for (int i = 0; i < 6; i++) if (Dice(i, 7) > .3f) Things.Put(m, Vector3.Transform(Little(i) - Six.Value, Matrix4x4.CreateRotationY(-South)) + new Vector3(.05f, .01f, .32f), 0, q => Things.Bowl(q, Looks.Bowl, .045f, .035f));
    }, 2) { Plain = 18 };
    private static readonly House Bale = new("rice-of-thanks", (m, _, _) => { Things.Put(m, new(0, .12f, 0), .4f, Things.Bale, 0, 0, .5f); m.Sheet(Looks.Paper, (u, v) => new((u - .5f) * .08f, .28f, (v - .5f) * .16f + .02f), 1, 1, Vector3.UnitY, (u, v) => new(u * .1f, v * .2f)); }, .6f);

    /// <summary>A dead tree, white from salt. The wave set a boat between its limbs, and since then somebody lives in it.</summary>
    private static readonly House Aground = new("boat-in-tree", (m, fine, _) =>
    {
        int sides = m.Coarse ? 9 : 20; var silver = new Vector3(1.25f, 1.22f, 1.18f); void Limb(float a, float b, int seed, params Vector3[] way) => m.Tube(Looks.Grime, way, t => float.Lerp(a, b, t), silver, sides, (t, u) => 1 + .10f * MathF.Sin(u * MathF.Tau * 3 + seed) + .05f * MathF.Sin(u * MathF.Tau * 7 + t * 5), seed, true);
        Limb(.66f, .40f, 1, new(0, -.4f, 0), new(.02f, .5f, .03f), new(.05f, 1.6f, 0), new(0, 2.9f, .05f)); for (int i = 0; i < 7; i++) { float a = i * .9f; Limb(.24f, .05f, i + 3, new(MathF.Cos(a) * .30f, .55f, MathF.Sin(a) * .30f), new(MathF.Cos(a) * .72f, .10f, MathF.Sin(a) * .72f), new(MathF.Cos(a) * 1.5f, -.22f, MathF.Sin(a) * 1.5f)); }
        Limb(.32f, .10f, 11, new(0, 2.6f, 0), new(-.9f, 3.5f, .5f), new(-1.5f, 4.7f, 1.1f), new(-1.9f, 6.6f, 1.5f), new(-1.7f, 8.0f, 1.8f)); Limb(.30f, .09f, 12, new(0, 2.6f, 0), new(1.0f, 3.5f, .4f), new(1.7f, 4.6f, .95f), new(2.0f, 6.0f, 1.4f), new(2.5f, 7.2f, 1.5f)); Limb(.30f, .08f, 13, new(0, 2.6f, 0), new(-.4f, 3.6f, -.7f), new(-.7f, 4.7f, -1.15f), new(-.5f, 6.4f, -1.6f), new(-.9f, 7.6f, -1.8f)); Limb(.24f, .07f, 14, new(.1f, 2.7f, 0), new(1.1f, 3.7f, -.5f), new(1.6f, 4.8f, -1.1f), new(1.5f, 6.0f, -1.6f));
        Limb(.09f, .02f, 15, new(-1.8f, 6.0f, 1.4f), new(-2.6f, 6.7f, 1.2f), new(-3.2f, 7.8f, 1.5f)); Limb(.08f, .02f, 16, new(2.0f, 5.9f, 1.35f), new(2.9f, 6.3f, 1.7f), new(3.4f, 7.2f, 1.6f)); Limb(.08f, .02f, 17, new(-.55f, 6.2f, -1.55f), new(-1.3f, 6.7f, -2.2f), new(-1.5f, 7.6f, -2.8f));
        Things.Put(m, new(0, 3.95f, 0), MathF.PI / 2 + .10f, q => Coast.Boat.Build(q, q, 0, false), 0, .07f);
        // A mat over a pole is the roof, and a paper lamp hangs at the bow.
        for (int i = 0; i < 9; i++) { float a = (i / 8f - .5f) * 2.4f; m.Sheet(Looks.Mat, (u, v) => { float b = a + (u - .5f) * .32f; return new((v - .5f) * 2.0f - .3f, 4.45f + MathF.Cos(b) * .82f, MathF.Sin(b) * .80f); }, 2, 4, Vector3.UnitY, (u, v) => new(u * .3f, v * 2)); }
        m.Tube(Looks.Bamboo, [new(2.0f, 4.3f, .15f), new(2.5f, 5.45f, .95f), new(2.7f, 5.60f, 1.35f)], _ => .022f, null, 7, null, 0, true);
    }, 4.5f) { Plain = 45, Casts = 0b0111 };
    private static readonly House Creel = new("creel", (m, _, _) =>
    {
        if (m.Coarse) m.Turned(Looks.Bamboo, default, [new(0, 0), new(.12f, 0), new(.16f, .16f), new(.15f, .16f), new(.11f, .02f)], null, 12); else Things.Basket(m, .16f, .16f); foreach (int s in (int[])[-1, 1]) m.Cord(Looks.Hemp, .005f, new(s * .155f, .15f, 0), new(s * .08f, .33f, 0), new(0, .46f, 0)); m.Sheet(Looks.Paper, (u, v) => new(-.03f + u * .10f, .15f + v * .11f, .10f + .02f * v), 1, 1, Vector3.UnitZ, (u, v) => new(u * .1f, v * .1f));
    }, .5f) { Plain = 10 };
    private static readonly House Fish = new("dry-fish", (m, _, _) => m.Tube(Looks.Clean, [new(-.10f, .13f, 0), new(-.04f, .17f, .01f), new(.05f, .18f, .01f), new(.12f, .16f, 0), new(.15f, .19f, 0)], t => .004f + .026f * MathF.Sin(MathF.Min(1, t * 1.25f) * MathF.PI) + (t > .9f ? .014f : 0), new(.75f, .55f, .40f), 8, (_, u) => .45f + .55f * MathF.Abs(MathF.Cos(u * MathF.Tau))), .3f);

    /// <summary>The foot of a cedar that fell long ago, as wide as a cart. In it is a door as high as a knee, with a step, a window and a chimney of bamboo.</summary>
    private static readonly House Stump = new("little-door", (m, fine, _) =>
    {
        int around = m.Coarse ? 40 : 300, up = m.Coarse ? 6 : 26; float Wide(float a, float t) { float root = MathF.Pow(MathF.Max(0, -MathF.Cos(a * 5)), 2) * (.8f + .3f * MathF.Sin(a * 2)), rib = MathF.Abs(MathF.Sin(a * 22 + 1.3f * MathF.Sin(t * 5 + a * 3))), fine_ = MathF.Abs(MathF.Sin(a * 47 + 2 * MathF.Sin(t * 7 + a * 4))); return .98f + root * MathF.Pow(1 - t, 3) * .95f + .04f * MathF.Sin(a * 9 + 2) + .055f * rib + .025f * fine_; }
        float Top(float a) => 2.05f + .35f * MathF.Sin(a * 2 + 2) + .16f * MathF.Sin(a * 7) + .10f * MathF.Sin(a * 19);
        m.Sheet(Looks.Grime, (u, v) => { float a = u * MathF.Tau; float r = Wide(a, v); return new(MathF.Sin(a) * r, -.35f + (Top(a) + .35f) * v, MathF.Cos(a) * r); }, around, up, Vector3.UnitZ, (u, v) => new(v * 2.4f, u * 6.6f), (u, v) => new(new Vector3(.60f, .52f, .46f) * (.6f + .4f * v), 1), (u, _, n) => { float a = u * MathF.Tau; return n.X * MathF.Sin(a) + n.Z * MathF.Cos(a) < 0 ? -n : n; });
        m.Sheet(Looks.Grime, (u, v) => { float a = u * MathF.Tau, r = Wide(a, 1) * (1 - v); return new(MathF.Sin(a) * r, Top(a) * (1 - v) + (1.5f + .1f * MathF.Sin(a * 5)) * v, MathF.Cos(a) * r); }, around, m.Coarse ? 2 : 6, Vector3.UnitY, (u, v) => new(MathF.Sin(u * MathF.Tau) * (1 - v), MathF.Cos(u * MathF.Tau) * (1 - v)), (_, v) => new(Vector3.One * (.75f - .4f * v), 1), (_, _, n) => n.Y < 0 ? -n : n);
        for (int i = 0; i < 16; i++) { float a = Dice(i, 8) * MathF.Tau; m.Stone(Looks.Leafy, new(MathF.Sin(a) * .93f, Top(a) - .05f, MathF.Cos(a) * .93f), new Vector3(.20f, .10f, .14f) * (.7f + .6f * Dice(i, 9)), a, .1f, new(.10f, .16f, .04f), m.Coarse ? 6 : 10); }
        float face = Wide(0, .18f); void Beam(Vector3 a, Vector3 b, float w) => m.Timber(Looks.Hinoki, a, b, w, .05f, null, Old * 1.1f, .002f); foreach (int s in (int[])[-1, 1]) Beam(new(s * .17f, .02f, face + .03f), new(s * .17f, .50f, face + .02f), .045f); Beam(new(-.23f, .51f, face + .04f), new(.23f, .51f, face + .04f), .05f);
        foreach (int s in (int[])[-1, 1]) for (int i = 0; i < 3; i++) m.Timber(Looks.Shingle, new(-.20f + i * .20f, .66f, face - .05f), new(-.20f + i * .20f, .56f, face + .20f), .19f, .012f, Vector3.UnitX, Old * (.8f + .3f * Dice(i, 10)));
        for (int i = 0; i < 4; i++) m.Timber(Looks.Hinoki, new(-.112f + i * .075f, .05f, face + .02f), new(-.112f + i * .075f, .485f, face + .015f), .072f, .02f, Vector3.UnitX, new Vector3(.62f, .40f, .28f) * (.85f + .3f * Dice(i, 11))); m.Turned(Looks.Brass, new(.09f, .27f, face + .035f), [new(0, 0), new(.013f, .004f), new(.013f, .016f), new(0, .02f)], null, 10, Quaternion.CreateFromAxisAngle(Vector3.UnitX, MathF.PI / 2));
        m.Slab(Looks.Field, new(0, .0f, face + .22f), new(.46f, .12f, .28f), 0, null, 4, null, m.Coarse ? 8 : 20); for (int i = 1; i < 6; i++) m.Slab(Looks.Field, new(.08f * MathF.Sin(i * 2), -.02f, face + .30f + i * .33f), new(.22f, .07f, .18f), i, null, 3, null, m.Coarse ? 6 : 14);
        // A round window, a chimney, a rain tub, a broom of three twigs and washing.
        m.Turned(Looks.Hinoki, new(.44f, .56f, face - .08f), [new(.075f, 0), new(.10f, 0), new(.10f, .05f), new(.075f, .05f)], Old, 20, Quaternion.CreateFromAxisAngle(Vector3.UnitX, MathF.PI / 2)); m.Tube(Looks.Bamboo, [new(-.5f, 1.4f, .3f), new(-.52f, 2.75f, .3f)], _ => .045f, new(.5f, .42f, .35f), 9, null, 0, true);
        Things.Put(m, new(-.42f, 0, face + .16f), 0, q => Things.Tub(q, .09f, .14f, false, .12f)); Things.Put(fine, new(.27f, .0f, face + .12f), .2f, Things.Broom, -.12f, 0, .40f); m.Cord(Looks.Hemp, .003f, new(.62f, .74f, face - .05f), new(1.0f, .68f, face + .12f), new(1.35f, .72f, face + .1f)); m.Log(Looks.Cedar, new(1.35f, -.1f, face + .1f), new(1.35f, .76f, face + .1f), .014f, .011f, default, Old, .1f, 6);
        for (int i = 0; i < 3; i++) { float x = .78f + i * .19f; int k = i; m.Sheet(k == 1 ? Looks.Red : Looks.Indigo, (u, v) => new(x + (u - .5f) * .12f, .70f - v * .15f, face + .06f + .012f * MathF.Sin(u * 7 + v * 5 + k)), 5, 5, Vector3.UnitZ, (u, v) => new(u * .12f, v * .15f)); }
    }, 2.2f) { Plain = 16 };
    private static readonly Mesh[] Window = Lamp(.074f);
    private static Mesh[] Lamp(float r) { var m = new Maker(); m.Sheet(new Look("ash", default) { Plain = new(new(.1f, .05f, .02f, 1), 0, 1, new(.75f, .30f, .07f)) }, (u, v) => new(MathF.Cos(u * MathF.Tau) * r * v, MathF.Sin(u * MathF.Tau) * r * v, 0), 18, 1, Vector3.UnitZ, (u, v) => new(u, v)); return m.Done(); }
    private static readonly Mesh[] Globe = Ball(); private static Mesh[] Ball() { var m = new Maker(); m.Turned(new Look("ash", default) { Plain = new(new(.1f, .05f, .02f, 1), 0, 1, new(1.5f, .56f, .13f)) }, default, [new(.05f, -.19f), new(.13f, -.15f), new(.17f, -.05f), new(.17f, .05f), new(.13f, .15f), new(.05f, .19f)], null, 16); return m.Done(); }
    public static void Lantern(Canvas canvas, Vector3 at, float size) { foreach (var mesh in Globe) canvas.Scene.Batches.Add(new(mesh, [new(Matrix4x4.CreateScale(size) * Matrix4x4.CreateTranslation(at), Vector4.One)]) { Passes = RenderPass.Color, Id = "find-lantern" }); }
    private static readonly House Acorn = new("acorn-gift", (m, _, _) => { m.Turned(Looks.Leaf, default, [new(0, 0), new(.06f, .004f), new(.075f, .012f), new(.06f, .010f), new(0, .008f)], new(.4f, .8f, .3f), 14); m.Turned(Looks.Rubbed, new(0, .012f, 0), [new(0, 0), new(.012f, .004f), new(.017f, .018f), new(.016f, .03f), new(.02f, .031f), new(.018f, .042f), new(0, .048f)], new(.75f, .45f, .22f), 14); }, .2f);

    /// <summary>A slab as tall as a man, half eaten by lichen. The signs on it are deep.</summary>
    private static readonly House Warning = new("wave-stone", (m, _, _) =>
    {
        m.Slab(Mossy, new(0, .95f, 0), new(.86f, 2.5f, .34f), 0, null, 7, null, m.Coarse ? 14 : 44); m.Slab(Mossy, new(0, .05f, .02f), new(1.35f, .34f, .80f), .05f, null, 5, null, m.Coarse ? 10 : 30); Signs(m, new(0, 1.30f, .182f), .52f, 1.25f, 3, 7, 40);
        for (int i = 0; i < 7; i++) m.Stone(Looks.Pebble, new(-.35f + i * .11f, .25f, .27f + .05f * Dice(i, 12)), new Vector3(.09f, .06f, .08f) * (.8f + .6f * Dice(i, 13)), i, .3f, null, m.Coarse ? 5 : 10);
    }, 1.4f) { Plain = 24 };

    /// <summary>What the sea has left of a house: stones where posts stood, one post, and a sunken hearth. In it stands a bowl.</summary>
    private static readonly House Floor = new("house-that-was", (m, _, _) =>
    {
        int sides = m.Coarse ? 7 : 16; for (int x = 0; x < 4; x++) for (int z = 0; z < 3; z++) if ((x, z) != (2, 0)) { var at = Ground.On(Hearth.Value + new Vector3((x - 1.5f) * 1.85f, 0, (z - 1) * 1.9f)) - Hearth.Value; m.Slab(Looks.Field, at + new Vector3(0, .05f, 0), new Vector3(.46f, .26f, .42f) * (.85f + .3f * Dice(x + z * 4, 14)), Dice(x + z * 4, 15) * 3, null, 5, null, sides); }
        var corner = Ground.On(Hearth.Value + new Vector3(-2.78f, 0, -1.9f)) - Hearth.Value; m.Log(Looks.Grime, corner, corner + new Vector3(.22f, 1.65f, .10f), .10f, .085f, new(.02f, 0, 0), Bleak, .12f, m.Coarse ? 7 : 12); m.Timber(Looks.Grime, Ground.On(Hearth.Value + new Vector3(1.0f, 0, -1.5f)) - Hearth.Value + new Vector3(0, .06f, 0), Ground.On(Hearth.Value + new Vector3(3.6f, 0, -.6f)) - Hearth.Value + new Vector3(0, .02f, 0), .20f, .16f, null, Bleak, .012f);
        foreach (int s in (int[])[-1, 1]) { m.Timber(Looks.Grime, new(-.62f, .07f, s * .55f), new(.62f, .06f, s * .55f), .13f, .16f, Vector3.UnitY, Bleak * .9f, .008f); m.Timber(Looks.Grime, new(s * .55f, .065f, -.55f), new(s * .55f, .065f, .55f), .13f, .15f, Vector3.UnitY, Bleak * .85f, .008f); }
        m.Sheet(Looks.Ash, (u, v) => new((u - .5f) * 1.0f, .05f + .02f * MathF.Sin(u * 9) * MathF.Sin(v * 8), (v - .5f) * 1.0f), 8, 8, Vector3.UnitY, (u, v) => new(u, v)); m.Slab(Looks.Field, new(0, .08f, 0), new(.24f, .12f, .22f), .3f, null, 4, null, sides); Things.Put(m, new(0, .14f, 0), 0, q => Things.Bowl(q, Looks.Bowl, .085f, .065f)); m.Sheet(Looks.Water, (u, v) => new(MathF.Cos(u * MathF.Tau) * .080f * v, .2035f, MathF.Sin(u * MathF.Tau) * .080f * v), 18, 1, Vector3.UnitY, (u, v) => new(u, v));
    }, 4) { Plain = 26 };

    /// <summary>A warrior of straw, as high as a house. Its arms are spread, a rope is its belt, and it holds a sword of bamboo.</summary>
    private static readonly House Body = new("straw-giant", (m, fine, _) =>
    {
        int sides = m.Coarse ? 10 : 26; void Part(float a, float b, int seed, params Vector3[] way) => m.Tube(Looks.Straw, way, t => float.Lerp(a, b, t) * (1 + .05f * MathF.Sin(t * 40)), new Vector3(.86f, .76f, .56f) * (.9f + .2f * Dice(seed, 16)), sides, (t, u) => 1 + .07f * MathF.Sin(u * MathF.Tau * 9 + t * 3 + seed), seed, true);
        foreach (int s in (int[])[-1, 1]) { Part(.26f, .32f, s + 3, new(s * .55f, -.2f, 0), new(s * .50f, .8f, .03f), new(s * .30f, 1.7f, 0)); for (int k = 0; k < 3; k++) m.Lash(Looks.Rope, new(s * .52f, .35f + k * .45f, .01f), Vector3.UnitY, .31f, .022f, 3, false); Part(.24f, .15f, s + 6, new(s * .45f, 2.95f, 0), new(s * 1.15f, 2.85f, .15f), new(s * 1.65f, 2.45f, .55f)); m.Lash(Looks.Rope, new(s * 1.2f, 2.82f, .17f), Vector3.UnitX, .20f, .020f, 3, false); }
        Part(.52f, .60f, 9, new(0, 1.45f, 0), new(0, 2.3f, .06f), new(0, 3.15f, 0)); m.Lash(Looks.Rope, new(0, 1.72f, .02f), Vector3.UnitY, .56f, .055f, 3, false); for (int k = 0; k < 2; k++) m.Cord(Looks.Rope, .03f, new((k * 2 - 1) * .50f, 3.08f, .30f), new((k * 2 - 1) * .28f, 2.75f, .60f), new(0, 2.42f, .69f), new((1 - k * 2) * .28f, 2.1f, .61f), new((1 - k * 2) * .50f, 1.85f, .32f));
        // The fringe of its coat and skirt.
        int many = m.Coarse ? 70 : 520; for (int i = 0; i < many; i++) { float a = Dice(i, 17) * MathF.Tau; bool low = i % 2 == 0; float r = low ? .54f : .62f, y = low ? 1.72f : 3.10f, l = (low ? .75f : .55f) * (.7f + .5f * Dice(i, 18)); var p = new Vector3(MathF.Sin(a) * r, y, MathF.Cos(a) * r * .9f); m.Stalk(i % 5 == 0 ? Looks.Grey : Looks.Straw, p, p + new Vector3(MathF.Sin(a) * .20f, -l, MathF.Cos(a) * .20f), m.Coarse ? .09f : .034f, new Vector3(.95f, .85f, .62f) * (.7f + .5f * Dice(i, 19))); }
        foreach (int s in (int[])[-1, 1]) for (int i = 0; i < many / 2; i++)
        {
            // Loose ends out of the arms and over the feet.
            bool arm = i % 3 > 0; float t = Dice(i + s * 1000, 28), a = Dice(i + s * 1000, 29) * MathF.Tau; var p = arm ? Vector3.Lerp(new(s * .55f, 2.93f, .02f), new(s * 1.6f, 2.5f, .5f), t) + new Vector3(0, MathF.Cos(a) * .17f, MathF.Sin(a) * .17f) : new Vector3(s * .54f + MathF.Sin(a) * .28f, .42f, MathF.Cos(a) * .28f);
            m.Stalk(i % 5 == 0 ? Looks.Grey : Looks.Straw, p, p + (arm ? new Vector3(s * .14f, -.34f - .2f * Dice(i, 30), .10f * MathF.Sin(a)) : new Vector3(MathF.Sin(a) * .2f, -.38f, MathF.Cos(a) * .2f)), m.Coarse ? .08f : .030f, new Vector3(.95f, .85f, .62f) * (.7f + .5f * Dice(i, 31)));
        }
        m.Tube(Looks.Bamboo, [new(1.62f, 2.0f, .50f), new(1.72f, 3.4f, .75f), new(1.95f, 4.9f, .85f)], t => .05f - .02f * t, null, 10, null, 0, true); m.Box(Looks.Hinoki, new(.30f, .46f, .03f), Matrix4x4.CreateTranslation(0, 1.52f, .66f), Old); Signs(m, new(0, 1.52f, .678f), .2f, .38f, 2, 5, 80);
    }, 3) { Plain = 45, Casts = 0b0111 };
    /// <summary>Its head: a mask of red wood with wide eyes, and hair of straw.</summary>
    private static readonly House Head = new("straw-giant-head", (m, _, _) =>
    {
        int sides = m.Coarse ? 12 : 30; m.Turned(Looks.Straw, new(0, -.05f, -.05f), [new(.24f, 0), new(.36f, .15f), new(.40f, .40f), new(.34f, .66f), new(.18f, .82f), new(0, .86f)], new(.86f, .76f, .56f), sides);
        m.Sheet(Looks.Red, (u, v) => { float x = (u * 2 - 1), y = v * 2 - 1, r = MathF.Sqrt(MathF.Max(0, 1 - x * x * .55f - y * y * .45f)); float nose = .17f * MathF.Exp(-(x * x * 26 + (y - .02f) * (y - .02f) * 9)), brow = .07f * MathF.Exp(-(y - .38f) * (y - .38f) * 60) * MathF.Exp(-MathF.Pow(MathF.Abs(x) - .42f, 2) * 12); return new(x * .37f * MathF.Sqrt(1 - .28f * y * y), .38f + y * .47f, .13f + .26f * r + nose + brow); }, m.Coarse ? 12 : 44, m.Coarse ? 12 : 44, Vector3.UnitZ, (u, v) => new(u, v));
        foreach (int s in (int[])[-1, 1]) { var eye = new Vector3(s * .155f, .47f, .365f); m.Turned(Looks.White, eye, [new(.095f, 0), new(.085f, .028f), new(.045f, .046f), new(0, .05f)], null, 18, Quaternion.CreateFromAxisAngle(Vector3.UnitX, MathF.PI / 2)); m.Turned(Looks.Dark, eye + new Vector3(0, 0, .040f), [new(.034f, 0), new(.026f, .010f), new(0, .014f)], null, 14, Quaternion.CreateFromAxisAngle(Vector3.UnitX, MathF.PI / 2)); m.Tube(Looks.Black, [eye + new Vector3(-s * .10f, .10f, .06f), eye + new Vector3(0, .15f, .07f), eye + new Vector3(s * .13f, .19f, -.02f)], t => .022f * (1 - .5f * t), null, 7); }
        m.Box(Looks.Dark, new(.30f, .085f, .03f), new Vector3(0, .13f, .372f), null, .01f); for (int i = 0; i < 6; i++) m.Box(Looks.White, new(.036f, .045f, .02f), new Vector3(-.112f + i * .045f, .145f, .39f), null, .006f); foreach (int s in (int[])[-1, 1]) m.Turned(Looks.White, new(s * .12f, .09f, .395f), [new(.018f, 0), new(.012f, .05f), new(0, .10f)], null, 8);
        int hairs = m.Coarse ? 60 : 420; for (int i = 0; i < hairs; i++) { float a = MathF.PI + (Dice(i, 20) - .5f) * 4.7f, h = .30f + .52f * Dice(i, 21); var p = new Vector3(MathF.Sin(a) * .33f, h, MathF.Cos(a) * .33f - .05f); m.Stalk(i % 3 == 0 ? Looks.Straw : Looks.Grey, p, p + new Vector3(MathF.Sin(a) * .34f, .16f - .55f * Dice(i, 22), MathF.Cos(a) * .34f), m.Coarse ? .07f : .026f, new Vector3(.62f, .52f, .38f) * (.6f + .6f * Dice(i, 23))); }
    }, .9f) { Plain = 32, Casts = 0b0011 };

    /// <summary>A temple bell as wide as a well, green from the salt. It lies tilted in the sand, and its beam hangs from two driftwood poles.</summary>
    private static readonly House Sunk = new("sunk-bell", (m, _, _) =>
    {
        int sides = m.Coarse ? 16 : 52; var lean = Quaternion.CreateFromAxisAngle(Vector3.Normalize(new(.4f, 0, 1)), .33f); m.Turned(Bronze, new(.10f, -.55f, 0), [new(.72f, 0), new(.74f, .06f), new(.70f, .12f), new(.68f, .35f), new(.695f, .37f), new(.695f, .42f), new(.67f, .44f), new(.64f, .95f), new(.655f, .97f), new(.655f, 1.02f), new(.62f, 1.04f), new(.56f, 1.30f), new(.42f, 1.46f), new(.16f, 1.54f), new(0, 1.55f)], Green, sides, lean);
        Vector3 On(float x, float y, float z) => new Vector3(.10f, -.55f, 0) + Vector3.Transform(new Vector3(x, y, z), lean); for (int side = 0; side < 4; side++) for (int r = 0; r < 3; r++) for (int c = 0; c < 4; c++) { float a = side * MathF.PI / 2 + .4f + (c - 1.5f) * .17f, w = .59f; var n = On(MathF.Sin(a) * 1.0f, 1.1f + r * .07f, MathF.Cos(a) * 1.0f) - On(0, 1.1f + r * .07f, 0); m.Stone(Bronze, On(MathF.Sin(a) * (w - r * .02f), 1.08f + r * .07f, MathF.Cos(a) * (w - r * .02f)), new(.05f), 0, .1f, Green, m.Coarse ? 5 : 8); }
        m.Tube(Bronze, [On(-.13f, 1.50f, 0), On(-.11f, 1.70f, 0), On(0, 1.80f, 0), On(.11f, 1.70f, 0), On(.13f, 1.50f, 0)], _ => .045f, Green, 9);
        for (int i = 0; i < 22; i++) { float a = Dice(i, 24) * MathF.Tau; m.Stone(Looks.White, On(MathF.Sin(a) * .69f, .62f + .22f * Dice(i, 25), MathF.Cos(a) * .69f), new Vector3(.05f) * (.5f + Dice(i, 26)), i, .6f, new(.6f, .58f, .52f), m.Coarse ? 4 : 7); } for (int i = 0; i < 9; i++) { float a = i * .7f; m.Stone(Looks.Pebble, new(MathF.Sin(a) * 1.0f, .02f, MathF.Cos(a) * 1.0f), new Vector3(.20f, .12f, .17f) * (.6f + .7f * Dice(i, 27)), a, .3f, null, m.Coarse ? 6 : 11); }
        foreach (int s in (int[])[-1, 1]) m.Log(Looks.Grime, new(-1.55f, -.3f, s * .75f), new(-1.35f, 1.75f, s * .05f), .06f, .045f, new(.03f, 0, .02f), Bleak, .1f, m.Coarse ? 6 : 10); m.Lash(Looks.Rope, new(-1.37f, 1.62f, 0), Vector3.UnitY, .10f, .012f); m.Cord(Looks.Rope, .010f, new(-1.36f, 1.62f, 0), new(-1.33f, .74f, 0)); m.Log(Looks.Hinoki, new(-1.75f, .70f, 0), new(-.80f, .70f, 0), .055f, .05f, default, Old, .04f, m.Coarse ? 7 : 12);
    }, 2) { Plain = 28 };

    // ---------------------------------------------------------------- the picture

    public static void Draw(ProjectGame w, Canvas canvas, Action<Vector3, float, float, float, int> burn)
    {
        float t = canvas.Time; bool Near(Vector3 at, float far) => Vector3.Distance(canvas.Eye, at) < far; float hour = w.Hour, dusk = Math.Clamp(MathF.Max(8.4f - hour, hour - 17.0f) * 2, 0, 1);
        if (Near(Hats.Value, 130)) { Rack.Draw(canvas, Set(Hats.Value, South)); if (w.Fact("six") == "") Loose.Draw(canvas, Matrix4x4.CreateRotationX(MathF.PI / 2) * Set(Hats.Value + new Vector3(.35f, 1.40f, -.07f), South)); }
        if (Near(Six.Value, 130)) { Children.Draw(canvas, Set(Six.Value, South)); if (w.Fact("six") is "given" or "south" or "north" or "thanked") Loose.Draw(canvas, Matrix4x4.CreateScale(.95f) * Set(Little(5) + new Vector3(0, .63f, 0), .3f), copy: 1); }
        // Under the rain it is dark by day. Somebody keeps a light in front of the six.
        if (Near(Six.Value, 200)) { var dish = Six.Value + new Vector3(0, .16f, -.62f); burn(dish, .20f, .007f, 1.1f, 14); if (Near(dish, 30)) canvas.Lights.Add(LocalLight.Point(dish + new Vector3(0, .12f, -.1f), new Vector3(1, .52f, .20f) * .28f * (1 + .10f * MathF.Sin(t * 8.7f)), 4.5f, false)); }
        if (w.Fact("six") is "south" or "north" && Gift(w) is var gift && Near(gift, 60)) Bale.Draw(canvas, Set(gift, .5f));
        if (Near(Tree.Value, 260))
        {
            Aground.Draw(canvas, Set(Tree.Value, South)); var hook = Tree.Value + new Vector3(-2.7f, 5.57f, -1.35f); int down = Number(w, "boat.down"); burn(Tree.Value + new Vector3(-2.45f, 5.22f, -.98f), .50f, .014f, 2.2f + .8f * dusk, 12); foreach (var mesh in Globe) canvas.Scene.Batches.Add(new(mesh, [new(Matrix4x4.CreateRotationZ(.10f * MathF.Sin(t * 1.1f)) * Matrix4x4.CreateTranslation(Tree.Value + new Vector3(-2.45f, 5.22f, -.98f)), Vector4.One)]) { Passes = RenderPass.Color, Id = "find-lamp" });
            if (Near(Tree.Value, 90)) { float drop = Easing.Smooth(down / 100f), y = 4.35f - 3.85f * drop; var at = Tree.Value + new Vector3(-2.7f, y, -1.35f); Creel.Draw(canvas, Set(at, .08f * MathF.Sin(t * .9f)), RenderPass.Both, down is > 0 and < 100); if (w.Fact("boat.note") != "eaten") Fish.Draw(canvas, Set(at, .5f)); Cords(canvas, hook, at + new Vector3(0, .45f, 0), Tree.Value + new Vector3(-2.1f, .75f + .1f * MathF.Sin(t * .7f), -1.55f)); }
        }
        if (Near(Door.Value, 130))
        {
            Stump.Draw(canvas, Set(Door.Value, North)); if (w.Fact("door") != "dark")
            {
                float flicker = 1 + .06f * MathF.Sin(t * 7.3f) + .04f * MathF.Sin(t * 12.7f); var glass = Door.Value + new Vector3(.44f, .56f, 1.0f); foreach (var mesh in Window) canvas.Scene.Batches.Add(new(mesh, [new(Matrix4x4.CreateTranslation(glass), new(flicker, flicker, flicker, 1))]) { Passes = RenderPass.Color, Id = "find-window" });
                if (Near(Door.Value, 24)) canvas.Lights.Add(LocalLight.Point(glass + new Vector3(0, 0, .25f), new Vector3(1, .52f, .20f) * .12f * flicker, 2.6f, false));
            }
            if (w.Fact("door") == "thanks") Acorn.Draw(canvas, Set(Ground.On(Door.Value + new Vector3(.35f, 0, 1.65f)) + new Vector3(0, .02f, 0)));
        }
        if (Near(Wave.Value, 130)) Warning.Draw(canvas, Set(Wave.Value, North)); if (Near(Hearth.Value, 130)) Floor.Draw(canvas, Set(Hearth.Value));
        if (Near(Giant.Value, 330)) { Body.Draw(canvas, Set(Giant.Value, East)); float face = w.Fact("giant.face") == "" ? East : Number(w, "giant.face") * MathF.PI / 12; Head.Draw(canvas, Matrix4x4.CreateRotationX(.10f) * Set(Giant.Value + new Vector3(0, 3.22f, 0), face)); }
        if (Near(Bell.Value, 130)) Sunk.Draw(canvas, Set(Bell.Value, MathF.PI * .1f));
    }

    private static readonly Mesh Strand = Solid.Cylinder(1, 1, 5).With(new PbrMaterial(new(.38f, .31f, .22f, 1), 0, 1));
    /// <summary>The rope of the basket runs over the pole at the bow and down to where a hand can take it.</summary>
    private static void Cords(Canvas canvas, Vector3 hook, Vector3 basket, Vector3 hand)
    {
        Instance Line(Vector3 a, Vector3 b) { var d = b - a; float l = d.Length(); d /= l; var x = Vector3.Normalize(Vector3.Cross(d, MathF.Abs(d.Y) > .9f ? Vector3.UnitX : Vector3.UnitY)); var z = Vector3.Cross(x, d); var m = (a + b) / 2; const float r = .009f; return new(new Matrix4x4(x.X * r, x.Y * r, x.Z * r, 0, d.X * l, d.Y * l, d.Z * l, 0, z.X * r, z.Y * r, z.Z * r, 0, m.X, m.Y, m.Z, 1), Vector4.One); }
        canvas.Scene.Batches.Add(new(Strand, [Line(basket, hook), Line(hook, hand with { X = hand.X, Y = hand.Y + 1.2f }), Line(hand with { Y = hand.Y + 1.2f }, hand)]) { Id = "find-rope" });
    }
}
