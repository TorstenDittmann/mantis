using System.Numerics;
using System.Runtime.CompilerServices;
using Mantis.Rendering;
using MantisProject.Tale;
using static System.MathF;
using static MantisProject.Homes.Things;

namespace MantisProject.Homes;

/// <summary>
/// The kitchen behind the teahouse. On the evening after the pond its back door stands open and throws light across the road. Otama sits at the hearth, sees that you are wet,
/// and says nothing. Under her tables stands in chalk what everybody owes, and on the wall behind her stands her shadow.
/// X runs along the back of the house, Z from the back door toward the street, Y up from the ground, all from the middle of the room.
/// </summary>
internal static class Kitchen
{
    public const float X = 2.68f, Z = 2.05f, Step = -.70f, Raised = .42f, Lintel = 2.02f; private const float Earth = .045f, Top = 2.56f, Set = 1.45f;
    /// <summary>The bay of the back wall that has the door, counted from the right of the house, and the door in it from one side to the other.</summary>
    public const int Bay = 3; public const float DoorFrom = -1.86f, DoorTo = -.96f;
    private static readonly Vector3 Fire = new(.60f, Raised, .05f), Seat_ = new(1.52f, Raised + .028f, .05f), Bowl_ = new(-.42f, Raised, -.62f), Cloth_ = new(-.42f, Raised, -1.12f);
    private static float Dice(int k) => Maker.Dice(k, 610);

    public static Homestead Home => _home ??= Make(); private static Homestead? _home;
    private static Homestead Make()
    {
        var (_, at) = Momiji.Tea; return new()
        {
            House = Made, At = at.On(0, 0, -Set), Turn = at.Turn, Aloft = true, Near = 8, Room = new(X, 0, Z), Daylit = .35f, Walls = Boxes, Hearth = Fire + new Vector3(0, -.10f, 0),
            Lamps = [(Fire + new Vector3(.02f, .16f, 0), new Vector3(1, .48f, .18f) * .46f, 8, true)]
        };
    }

    // ---------------------------------------------------------------- when it is open

    /// <summary>What the room remembers while somebody is in it.</summary>
    private sealed class Now { public int In; public float Long, Before; }
    private static readonly ConditionalWeakTable<ProjectGame, Now> Games = [];
    /// <summary>A new game begins, and nothing of the last one may be left.</summary>
    internal static void Forget(ProjectGame w) { Games.Remove(w); }
    private static Now Of(ProjectGame w) => Games.GetValue(w, _ => new());

    /// <summary>From the pond road until somebody has gone up to bed.</summary>
    public static bool Open(ProjectGame w) => WayBack.Dark(w) && w.Hour is > 18.4f and < 23.7f && w.Fact("night") == "" && w.Fact("kitchen") != "shut" && !Yokai.Otama.Sleeps(w) || Show.Stage is { } s && s.StartsWith("place:momiji@21", StringComparison.Ordinal);
    private static Vector3 Local(Vector3 p) { var o = Home.On(0, 0, 0); var x = Home.On(1, 0, 0) - o; var z = Home.On(0, 0, 1) - o; p -= o; return new(Exact.Dot(p, x), p.Y, Exact.Dot(p, z)); }
    public static bool Inside(ProjectGame w) { var p = Local(w.Hunter.Feet); return Math.Abs(p.X) < X && p.Z is > -Z and < Z && p.Y < 1.2f; }
    /// <summary>Where the head of her shadow is on the wall.</summary>
    private static Vector3 Shade => Home.On(X, 1.85f, -.10f);

    public static void Tick(ProjectGame w)
    {
        if (w.Chapter != Chapter.Free || Exact.Far(w.Hunter.Feet, Home.At) > 60) return; var n = Of(w); var h = w.Hunter; n.Before = n.Long;
        if (!Open(w))
        {
            // A shut door is as hard as the wall beside it.
            var p = Local(h.Feet); if (p.X is > DoorFrom - .1f and < DoorTo + .1f && p.Z is > -Z - .45f and < -Z + .6f && p.Y < 1) { h.Feet = Exact.Mix(h.Feet, Ground.On(Home.On(p.X, 0, -Z - .45f)), 1); } n.In = 0; n.Long = 0; return;
        }
        if (Upstairs.Inside(w)) { w.Facts["kitchen"] = "shut"; if (w.Fact("kitchen.soup") == "1") w.Facts["kitchen.soup"] = "owed"; return; }
        if (!Inside(w)) { if (n.In > 0) { n.In = 0; if (w.Fact("kitchen.soup") == "1") { w.Facts["kitchen.soup"] = "owed"; w.Cue("block", Home.On(-1.2f, .6f, 1.8f), .12f); } } n.Long = Math.Max(0, n.Long - .02f); return; }
        if (++n.In == 1 && w.Fact("kitchen") == "") { w.Facts["kitchen"] = "seen"; w.Cue("wood", Home.On(Fire.X, .6f, Fire.Z), .3f); }
        // It is long only while nobody looks. Whoever turns round quickly enough sees it go home.
        bool looks = Exact.Dot(h.Sight, Exact.Unit(Shade - h.Eyes)) > .90f; float was = n.Long; n.Long = Math.Clamp(n.Long + (looks ? -.030f : n.In > 120 ? .0045f : 0), 0, 1);
        if (looks && was > .45f && w.Fact("kitchen.shadow") == "") { w.Facts["kitchen.shadow"] = "1"; w.Cue("breath", Home.On(Seat_.X, 1.3f, Seat_.Z), .5f); w.Cue("growl", w.Dog.Feet, .35f); }
    }

    private static void Offers(Plan plan)
    {
        void Offer(string id, Vector3 at, string text, Func<ProjectGame, bool> when, Action<ProjectGame> use) => plan.Handles.Add(new(id, Home.On(at.X, at.Y, at.Z), text, use) { Reach = 2.1f, When = g => Open(g) && Inside(g) && when(g) });
        Offer("kitchen.cloth", Cloth_ + new Vector3(0, .06f, 0), "Dry your legs", g => g.Fact("kitchen.cloth") == "", g => { g.Facts["kitchen.cloth"] = "1"; g.Cue("cloth", g.Hunter.Feet, .9f); });
        Offer("kitchen.soup", Bowl_ + new Vector3(0, .16f, 0), "Eat the soup", g => g.Fact("kitchen.soup") == "", g => { g.Facts["kitchen.soup"] = "1"; g.Hunter.Health = 100; g.Cue("cup", g.Hunter.Eyes, .5f); g.Cue("chew", g.Hunter.Eyes, .7f); });
        Offer("kitchen.pay", Bowl_ + new Vector3(0, .10f, 0), "Two mon for the soup", g => g.Fact("kitchen.soup") == "1", g => { g.Facts["kitchen.soup"] = "paid"; Town.Pay(g, -2); });
        // His debts stand there too, and nobody has asked him for them.
        Offer("kitchen.spoon", Slab(2, .31f, 1.12f, .03f), "Put the spoon back", g => g.Fact("loot.spoon") == "has", g => { g.Facts["loot.spoon"] = "back"; g.Cue("wood", g.Hunter.Eyes, .6f); g.Tell("Under the table, in chalk that is quite fresh: “Dog, one spoon.”", 300); });
        Offer("kitchen.debts", Slab(2, .31f, 1.12f, .03f), "Read the chalk under the table", g => g.Fact("kitchen.debts") == "", g => { g.Facts["kitchen.debts"] = "read"; g.Tell("“Hunter, one soup.” Fifty-nine years old, and nobody has wiped it away.", 300); });
        Offer("kitchen.other", Slab(2, .31f, 1.12f, .03f), "Two mon for the other hunter", g => g.Fact("kitchen.debts") == "read", g => { g.Facts["kitchen.debts"] = "paid"; Town.Pay(g, -2); g.Cue("rub", Slab(g, 2), .8f); });
    }
    private static Vector3 Slab(ProjectGame _, int i) { var p = Slab(i, .31f, 1.1f, 0); return Home.On(p.X, p.Y, p.Z); }

    /// <summary>What a curious player still has to do here, one after the other: where to stand, and what to look at.</summary>
    public static (string Id, Vector3 Stand, Vector3 Look)? Next(ProjectGame w, bool gives)
    {
        if (!Open(w) || w.Fact("kitchen.done") != "" || Exact.Far(w.Hunter.Feet, Home.At) > 16) return null; Vector3 At(Vector3 p) => Home.On(p.X, p.Y, p.Z); var door = Home.On((DoorFrom + DoorTo) / 2, 0, -Z - 1.2f);
        if (!Inside(w)) { var corner = Home.On(-6.4f, 0, -Z - 1.6f); if (w.Fact("kitchen.debts") != "") { if (Local(w.Hunter.Feet).X < -5.6f) { w.Facts["kitchen.done"] = "1"; return null; } return ("", Local(w.Hunter.Feet).Z > -Z - .55f ? door : corner, corner); } var p = Local(w.Hunter.Feet); if (p.Z > -Z - .3f && p.X < -X) return ("", Home.On(-X - 1.6f, 0, -Z - 1.2f), door); return p.Z < -Z - 1.9f || Math.Abs(p.X - (DoorFrom + DoorTo) / 2) > .35f ? ("", door, Home.On(0, 1, 0)) : ("", Home.On((DoorFrom + DoorTo) / 2, 0, -Z + .9f), Home.On(0, 1, 0)); }
        if (w.Fact("kitchen.cloth") == "") return ("kitchen.cloth", Home.On(-1.25f, 0, -1.0f), At(Cloth_ + new Vector3(0, .06f, 0)));
        if (w.Fact("kitchen.soup") == "") return ("kitchen.soup", Home.On(-1.25f, 0, -.8f), At(Bowl_ + new Vector3(0, .16f, 0)));
        if (Of(w).In < 480) return ("", Home.On(-1.25f, 0, -.8f), At(Bowl_)); if (Of(w).In < 620) return ("", Home.On(-1.25f, 0, -.8f), Shade);
        if (w.Fact("kitchen.debts") == "") return ("kitchen.debts", Home.On(-1.2f, 0, .35f), Slab(w, 2));
        if (gives && w.Fact("kitchen.debts") == "read") return ("kitchen.other", Home.On(-1.2f, 0, .35f), Slab(w, 2));
        if (gives && w.Fact("kitchen.soup") == "1") return ("kitchen.pay", Home.On(-1.25f, 0, -.8f), At(Bowl_ + new Vector3(0, .10f, 0)));
        return ("", Home.On((DoorFrom + DoorTo) / 2, 0, -Z - 1.2f), Home.On(0, 1, 0));
    }

    // ---------------------------------------------------------------- the room

    public static readonly House Made = new("kitchen", (shell, fine, inside) => { Hounds.Few.Steps(shell, fine, inside); Room(shell); Hearth(inside); Round(inside); Stove(inside); Tables(fine); Goods(fine); }, 3.4f) { Plain = 15 };
    private static readonly House Pot = new("kitchen-pot", (m, _, _) => Over(m), 1.5f), Lamp_ = new("kitchen-lamp", (m, _, _) => { Dress.Lantern(m, default, .15f, Looks.Lit, .30f); }, 1);
    private static readonly Vector3 Hung = new(-1.42f, 2.02f, -.35f);
    private static readonly House Leaf = new("kitchen-door", (m, _, _) => Door(m), 1.2f), Folded = Small("kitchen-cloth", m => Cloth(m, false)), Used = Small("kitchen-cloth-used", m => Cloth(m, true)), Full = Small("kitchen-soup", m => Soup(m, true)), Empty = Small("kitchen-soup-eaten", m => Soup(m, false)), Paid = Small("kitchen-coins", Coins), Yours = Small("kitchen-chalk", m => Line(m, 1)), Struck = Small("kitchen-struck", m => Strike(m));
    private static House Small(string id, Action<Maker> make) => new(id, (m, _, _) => make(m), 3) { Casts = 1 };

    private static readonly Look Chalk = new("washi", new Wear(.25f, 0) { Uneven = .8f, Both = true, Tint = new(1.25f, 1.20f, 1.08f, .1f) }), Dim = new("washi", new Wear(.5f, 0) { Uneven = 1, Both = true, Tint = new(.62f, .57f, .48f, .1f) }), Broth = new("ash", default) { Plain = new(new(.085f, .045f, .018f, 1), 0, .10f) }, Damp = new("canvas", new Wear(.35f, 0, 0, .5f) { Both = true, Tint = new(.42f, .38f, .32f, .4f) });
    // Forty years of smoke: darkest under the ceiling and over the stove.
    private static Vector4 Smoke(Vector3 p) { float w = .5f + .5f * Maker.Wave(p.X * 1.3f + p.Z * 1.7f, p.Y * 1.4f, 611), high = Math.Clamp((p.Y - 1.35f + .3f * w) / 1.3f, 0, 1), stove = Exp(-Pow((p.X + X) / .8f, 2) - Pow((p.Z + .15f) / 1.0f, 2)) * Math.Clamp(p.Y - .5f, 0, 1); return new(new Vector3(1.30f, 1.20f, 1.06f) * (.84f + .22f * w) * (1 - .74f * high * high) * (1 - .72f * stove), 1); }

    private static void Room(Maker m)
    {
        // Walls of loam, and posts that stand in them.
        void Wall(Vector3 a, Vector3 b, float low, float high, Vector3 toward) { var way = b - a; float wide = way.Length(); m.Flat(Looks.Room, a + new Vector3(0, low, 0), way, new(0, high - low, 0), toward, null, Math.Max(2, (int)(wide / .22f)), Math.Max(2, (int)((high - low) / .22f)), .006f, Smoke); }
        Wall(new(X, 0, -Z), new(X, 0, Z), 0, Top + .1f, -Vector3.UnitX); Wall(new(-X, 0, -Z), new(-X, 0, Z), 0, Top + .1f, Vector3.UnitX); Wall(new(-X, 0, Z), new(X, 0, Z), 0, Top + .1f, -Vector3.UnitZ); const float back = -Z - .04f;
        Wall(new(-X, 0, back), new(DoorFrom, 0, back), 0, Top + .1f, Vector3.UnitZ); Wall(new(DoorTo, 0, back), new(X, 0, back), 0, Top + .1f, Vector3.UnitZ); Wall(new(DoorFrom, 0, back), new(DoorTo, 0, back), Lintel, Top + .1f, Vector3.UnitZ);
        foreach (var (x, z) in ((float, float)[])[(-X + .02f, -Z), (-.90f, -Z), (.90f, -Z), (X - .02f, -Z), (-X + .02f, 0), (-X + .02f, Z - .02f), (-.70f, Z - .02f), (.90f, Z - .02f), (X - .02f, Z - .02f)]) m.Timber(Looks.Smoked, new(x, 0, z), new(x, Top, z), .125f, .125f, Vector3.UnitX, null, .004f, default, .009f);
        // Boards up to the knee, where buckets knock.
        for (int i = 0; i < 12; i++) { float x = DoorTo + .30f + i * .28f; if (x > X - .1f) break; m.Timber(Looks.Smoked, new(x, Raised, back + .03f), new(x, Raised + .62f, back + .03f), .274f, .018f, Vector3.UnitX, new Vector3(1) * (.8f + .4f * Dice(i)), .001f); } m.Timber(Looks.Smoked, new(DoorTo + .1f, Raised + .64f, back + .04f), new(X, Raised + .64f, back + .04f), .05f, .035f, Vector3.UnitY, null, .002f);
        // The ceiling: boards on joists that are black from smoke, and a trunk across them.
        for (int i = 0; i < 20; i++) m.Timber(Looks.Smoked, new(-X + .135f + i * .27f, Top + .11f, -Z - .05f), new(-X + .135f + i * .27f, Top + .11f, Z + .05f), .266f, .02f, Vector3.UnitX, new Vector3(1.3f, 1.2f, 1.1f) * (.7f + .5f * Dice(i + 20)), .001f); for (int i = 0; i < 6; i++) m.Log(Looks.Smoked, new(-X + .35f + i * .95f, Top + .045f, -Z), new(-X + .33f + i * .95f, Top + .045f, Z), .050f, .044f, default, null, .05f, 10); m.Log(Looks.Smoked, new(-X, Top - .09f, .30f), new(X, Top - .06f, .22f), .115f, .10f, new(0, .07f, 0), null, .06f, 16);
        // Beaten earth, wet where you stand, and three planks up to the fire.
        m.Sheet(Looks.Doma, (u, v) => { float x = float.Lerp(-X, Step + .05f, u), z = float.Lerp(-Z - .12f, Z, v); return new(x, Earth + .012f * Maker.Wave(x * 1.9f, z * 1.9f, 612) - .014f * Exp(-Pow((x + 1.35f) / .35f, 2)), z); }, 26, 44, Vector3.UnitY, (u, v) => new(u * 2, v * 4.2f), (u, v) => { float x = float.Lerp(-X, Step, u), z = float.Lerp(-Z, Z, v), way = Exp(-Pow((x + 1.35f) / .45f, 2)) * (.5f + .5f * Math.Clamp(-z, -1, 1)); return new(new Vector3(1.15f, 1.05f, .95f) * (1 - .25f * way), 1); });
        for (int i = 0; i < 18; i++) { float z = -Z + .115f + i * .23f, seam = Step + 3.38f * (.3f + .4f * Dice(i + 50)); foreach (var (a, b) in ((float, float)[])[(Step, seam - .002f), (seam + .002f, X)]) { float worn = Exp(-Pow((z + .85f) / .7f, 2)) * (a < 0 ? 1 : .4f); m.Timber(Looks.Floor, new(a, Raised - .018f, z), new(b, Raised - .018f, z), .2262f, .036f, Vector3.UnitZ, new Vector3(1.05f, .88f, .74f) * (.75f + .35f * Dice(i * 2 + (a < 0 ? 1 : 0) + 70) + .35f * worn), .0012f); } }
        m.Timber(Looks.Pillar, new(Step - .01f, Raised - .07f, -Z), new(Step - .01f, Raised - .07f, Z), .15f, .14f, Vector3.UnitX, new(1.2f, 1.05f, .92f), .003f, default, .016f); m.Flat(Looks.Dark, new(Step + .02f, 0, -Z), new(0, 0, Z * 2), new(0, Raised - .1f, 0), -Vector3.UnitX); foreach (float z in (float[])[-1.4f, 0, 1.4f]) m.Stone(Looks.Field, new(Step - .01f, .07f, z), new(.24f, .20f, .22f), z, .6f, null, 12); m.Slab(Looks.Granite, new(Step - .34f, .07f, -.85f), new(.46f, .22f, .92f), 0, new(.8f, .76f, .7f), 5, p => .12f * Exp(-Pow(p.Z * 2.6f, 2)));
        // The frame of the door, and a sill that feet have hollowed.
        foreach (float x in (float[])[DoorFrom - .03f, DoorTo + .03f]) m.Timber(Looks.Smoked, new(x, 0, -Z - .10f), new(x, Lintel + .02f, -Z - .10f), .07f, .17f, Vector3.UnitX, null, .003f, default, .006f); m.Timber(Looks.Smoked, new(DoorFrom - .06f, Lintel + .03f, -Z - .10f), new(DoorTo + .06f, Lintel + .03f, -Z - .10f), .18f, .09f, Vector3.UnitZ, null, .003f); m.Timber(Looks.Pillar, new(DoorFrom, .055f, -Z - .10f), new(DoorTo, .055f, -Z - .10f), .19f, .08f, Vector3.UnitZ, new(1.2f, 1.05f, .9f), .004f, new(0, -.018f, 0));
        // Paper doors to the shop, dark at this hour.
        foreach (int s in (int[])[0, 1]) { float x0 = -.62f + s * .74f, z = Z - .055f - s * .035f; m.Flat(Looks.Sheet, new(x0 + .03f, Raised + .34f, z), new(.70f, 0, 0), new(0, 1.24f, 0), -Vector3.UnitZ, new(.34f, .28f, .21f), 5, 8, .002f); foreach (float x in (float[])[x0 + .02f, x0 + .74f]) m.Timber(Looks.Smoked, new(x, Raised, z - .008f), new(x, Raised + 1.64f, z - .008f), .035f, .028f, Vector3.UnitX, null, .001f); foreach (float y in (float[])[.02f, .33f, 1.62f]) m.Timber(Looks.Smoked, new(x0, Raised + y, z - .008f), new(x0 + .76f, Raised + y, z - .008f), .04f, .026f, Vector3.UnitY, null, .001f); m.Timber(Looks.Smoked, new(x0 + .38f, Raised + .04f, z - .004f), new(x0 + .38f, Raised + .32f, z - .004f), .70f, .010f, Vector3.UnitX, new(1.2f), .001f); for (int i = 1; i < 5; i++) m.Timber(Looks.Hinoki, new(x0 + i * .15f, Raised + .34f, z - .008f), new(x0 + i * .15f, Raised + 1.60f, z - .008f), .012f, .012f, Vector3.UnitX, new(.4f, .33f, .27f), .0003f); for (int i = 1; i < 6; i++) m.Timber(Looks.Hinoki, new(x0, Raised + .34f + i * .21f, z - .009f), new(x0 + .76f, Raised + .34f + i * .21f, z - .009f), .012f, .012f, Vector3.UnitY, new(.4f, .33f, .27f), .0003f); }
        m.Timber(Looks.Smoked, new(-.70f, Raised + 1.70f, Z - .07f), new(.90f, Raised + 1.70f, Z - .07f), .12f, .14f, Vector3.UnitY, null, .003f);
    }

    private static void Hearth(Maker m)
    {
        var f = Fire; const float r = .42f; for (int k = 0; k < 4; k++) { float a = k * PI / 2; var o = new Vector3(Cos(a), 0, Sin(a)); var s = new Vector3(-Sin(a), 0, Cos(a)); m.Timber(Looks.Pillar, f + o * (r - .05f) - s * (r - k % 2 * .10f) + new Vector3(0, .006f, 0), f + o * (r - .05f) + s * (r - k % 2 * .10f) + new Vector3(0, .006f, 0), .10f, .065f, o, new(1.2f, 1.1f, 1), .001f, default, .008f); }
        m.Sheet(Looks.Ash, (u, v) => { float x = (u - .5f) * (r - .09f) * 2, z = (v - .5f) * (r - .09f) * 2, d = Sqrt(x * x + z * z); return f + new Vector3(x, .012f + .040f * Exp(-Pow((d - .18f) / .08f, 2)) - .012f * Exp(-d * d * 60) + .006f * Maker.Wave(x * 14, z * 14, 613), z); }, 34, 34, Vector3.UnitY, (u, v) => new(u * .7f, v * .7f));
        for (int i = 0; i < 20; i++) { float a = Dice(i + 100) * Tau, d = .11f * Sqrt(Dice(i + 130)); var p = f + new Vector3(d * Cos(a), .028f + .03f * Dice(i + 160), d * Sin(a)); var way = new Vector3(Cos(a * 3), .35f * Dice(i + 190), Sin(a * 3)); m.Tube(i % 2 == 0 ? Looks.Ember : Looks.Coal, [p - way * .032f, p, p + way * .032f], _ => .011f + .006f * Dice(i + 220), null, 7, (t, turn) => 1 + .22f * Maker.Wave(turn * 2, t * 4 + i, 614), 0, true); }
        for (int i = 0; i < 4; i++) { float a = i * PI / 2 + .6f; var d = new Vector3(Cos(a), 0, Sin(a)); m.Log(Looks.Cedar, f + d * .06f + new Vector3(0, .062f, 0), f + d * .29f + new Vector3(0, .052f, 0), .020f, .026f, default, new(.5f, .4f, .32f), .1f, 8); }
    }
    /// <summary>The hook, the wooden fish on it, and the soup. The flames go round the pot, so it throws no shadow, or half of the room would be black.</summary>
    private static void Over(Maker m)
    {
        var f = Fire;
        m.Bamboo(Looks.Cane, new(f.X, Top, f.Z), new(f.X, f.Y + .95f, f.Z), .023f, new(.6f, .55f, .5f)); m.Tube(Looks.Iron, [f + new Vector3(0, 1.0f, 0), f + new Vector3(0, .62f, 0), f + new Vector3(.012f, .545f, 0), f + new Vector3(.034f, .535f, 0), f + new Vector3(.045f, .565f, 0)], _ => .007f, null, 8, null, 0, true);
        m.Sheet(Looks.Pillar, (u, v) => { float x = (u - .52f) * .34f, a = v * Tau, body = .046f * Pow(Max(0, Sin(PI * Pow(u, .72f))), .7f) + (u > .86f ? (u - .86f) * .30f : 0) + .004f; return f + new Vector3(x, .84f + .03f * Sin(u * 4) + body * Cos(a), body * (u > .86f ? .22f : .44f) * Sin(a)); }, 36, 16, Vector3.UnitY, (u, v) => new(u * .4f, v * .2f), null, (u, v, n) => { float a = v * Tau; return Vector3.Dot(n, new(0, Cos(a), Sin(a))) < 0 ? -n : n; });
        Put(m, f + new Vector3(.034f, .285f, 0), .9f, q => Kettle(q, .165f, false)); m.Sheet(Broth, (u, v) => f + new Vector3(.034f + Cos(u * Tau) * v * .148f, .44f, Sin(u * Tau) * v * .148f), 24, 1, Vector3.UnitY, (u, v) => new(u, v));
    }
    private static void Round(Maker m)
    {
        var f = Fire; Put(m, Seat_ with { Y = Raised }, .4f, Seat); Put(m, new(f.X + .02f, Raised, f.Z + .78f), 2, Seat); Put(m, new(1.02f, Raised, -.52f), .7f, q => { q.Turned(Looks.Jar, default, [new(0, 0), new(.055f, 0), new(.065f, .05f), new(.058f, .13f), new(.062f, .14f), new(.054f, .14f), new(.05f, .05f), new(0, .02f)], null, 24); for (int i = 0; i < 5; i++) q.Tube(Looks.Hinoki, [new(.01f * i - .02f, .03f, 0), new(.03f * i - .06f, .27f + .02f * Dice(i), .02f * Sin(i * 2))], _ => .0045f, new(.6f, .45f, .35f), 6, null, 0, true); });
    }

    /// <summary>The stove along the left wall: clay with two mouths, one still warm, a rice pot with a lid as heavy as a door.</summary>
    private static void Stove(Maker m)
    {
        const float z0 = -1.10f, z1 = .86f, xf = -1.98f, top = .70f; float[] mouths = [-.62f, .38f]; float Mouth(float z, float y) { float d = 9; foreach (float q in mouths) d = Min(d, Sqrt(Pow((z - q) / .17f, 2) + Pow(Max(0, y - .19f) / .20f, 2))); return y < .06f ? 9 : d; }
        m.Sheet(Looks.Stove, (u, v) => { float z = float.Lerp(z0, z1, u), end = Pow(Abs(u * 2 - 1), 10), x, y; if (v < .45f) { float t = v / .45f; y = .04f + t * (top - .14f); x = xf - .05f * t; } else if (v < .55f) { float a = (v - .45f) / .10f * PI / 2; y = top - .10f + .10f * Sin(a); x = xf - .05f - .10f * (1 - Cos(a)); } else { y = top; x = float.Lerp(xf - .15f, -X, (v - .55f) / .45f); } y -= end * .12f * (y / top); x -= end * .08f; if (v < .47f && Mouth(z, y) < 1) x -= .26f; return new(x + .014f * Maker.Wave(z * 3, y * 4, 615), y + .012f * Maker.Wave(x * 4, z * 4, 616), z); }, 56, 22, new(1, .5f, 0), (u, v) => new(u * 2, v * 1.5f), (u, v) => { float z = float.Lerp(z0, z1, u), y = v < .45f ? .04f + v / .45f * .56f : .70f, soot = v < .47f ? Math.Clamp(1.7f - Mouth(z, y), 0, 1) * .9f : 0; return new(Vector3.Lerp(new(1, .95f, .88f), new(.05f, .04f, .035f), soot), 1); });
        foreach (int s in (int[])[-1, 1]) m.Flat(Looks.Stove, new(-X, .02f, s < 0 ? z0 : z1), new(X + xf - .1f, 0, 0), new(0, .57f, 0), new(0, 0, s), null, 5, 5, .012f);
        // A lip of clay round each mouth, smoothed by hand and black on the inside.
        foreach (float z in mouths) { var lip = new Vector3[25]; for (int i = 0; i < lip.Length; i++) { float f = i / 24f, a = (f - .2f) / .6f * PI; float y = f < .2f ? float.Lerp(.03f, .19f, f / .2f) : f > .8f ? float.Lerp(.19f, .03f, (f - .8f) / .2f) : .19f + .205f * Sin(a), w = f < .2f ? 1 : f > .8f ? -1 : Cos(a); lip[i] = new(xf + .004f - .05f * y / .60f, y, z + .178f * w); } m.Tube(Looks.Stove, lip, f => .034f + .005f * Maker.Wave(f * 9, z, 618), new Vector3(.42f, .37f, .32f), 10); }
        foreach (float z in mouths) { m.Flat(Looks.Dark, new(xf - .30f, .05f, z - .22f), new(0, 0, .44f), new(0, .40f, 0), Vector3.UnitX); m.Sheet(Looks.Ash, (u, v) => new(xf - .29f + v * .40f, .062f + .05f * (1 - v) * (1 - Abs(u * 2 - 1)), z + (u - .5f) * .30f), 12, 10, Vector3.UnitY, (u, v) => new(u * .4f, v * .5f)); }
        for (int i = 0; i < 9; i++) { var p = new Vector3(xf - .20f + .10f * Dice(i + 250), .105f + .02f * Dice(i + 260), mouths[0] - .09f + .18f * Dice(i + 270)); m.Tube(i % 3 == 0 ? Looks.Coal : Looks.Ember, [p, p + new Vector3(.03f, .01f, .03f * (Dice(i + 280) - .5f)), p + new Vector3(.055f, .004f, .02f)], _ => .011f, null, 7, null, 0, true); }
        Put(m, new(-2.36f, top + .01f, mouths[0]), .2f, q => { Kettle(q, .21f, false); q.Turned(Looks.Floor, new(0, .215f, 0), [new(0, .035f), new(.205f, .035f), new(.215f, .025f), new(.215f, 0), new(0, 0)], new(1.3f, 1.1f, .9f), 28); foreach (int s in (int[])[-1, 1]) q.Timber(Looks.Floor, new(-.17f, .262f, s * .07f), new(.17f, .262f, s * .07f), .035f, .035f, null, new(1.1f, .95f, .8f), .002f); }); Put(m, new(-2.36f, top + .01f, mouths[1]), 1.1f, q => Kettle(q, .17f)); Put(m, new(-1.72f, Earth, .72f), PI / 2, q => Firewood(q, .50f, .36f, .36f));
        for (int i = 0; i < 3; i++) m.Log(Looks.Cedar, new(xf - .10f, .10f + i % 2 * .02f, mouths[0] - .05f + i * .05f), new(xf + .36f + .08f * i, .085f, mouths[0] - .10f + i * .10f), .020f, .024f, default, new(.55f, .42f, .32f), .1f, 7);
        // The jar with water, a ladle over it, and the tub in which bowls are washed.
        Put(m, new(-2.36f, Earth, -1.66f), 0, q => Jar(q, .66f)); Put(m, new(-2.36f, Earth + .70f, -1.62f), .8f, Ladle); Put(m, new(-2.32f, Earth, 1.32f), .4f, q => Tub(q, .22f, .24f, true, .62f));
        // Shelves over it: jars, stacked bowls, a flask on its side.
        foreach (float y in (float[])[1.42f, 1.78f]) { m.Timber(Looks.Smoked, new(-X + .15f, y, -.95f), new(-X + .15f, y, 1.10f), .27f, .026f, Vector3.UnitX, null, .002f); foreach (float z in (float[])[-.85f, .10f, 1.0f]) m.Timber(Looks.Smoked, new(-X + .02f, y - .18f, z), new(-X + .25f, y - .014f, z), .035f, .03f, Vector3.UnitZ, null, .001f); }
        for (int i = 0; i < 13; i++) { float z = -.83f + i * .15f; int stack = 1 + (int)(4 * Dice(i + 300)); for (int k = 0; k < stack; k++) { int kk = k; Put(m, new(-X + .15f + .02f * Dice(i * 5 + k + 320), 1.434f + k * .020f, z), i + k, q => Bowl(q, i % 4 == 0 ? Looks.Celadon : i % 4 == 2 ? Looks.Red : Looks.Bowl, .064f - .002f * kk, .056f)); } }
        for (int i = 0; i < 8; i++) { float s = .16f + .10f * Dice(i + 340); Put(m, new(-X + .15f, 1.794f, -.80f + i * .25f), i, q => { if (i % 3 == 1) Flask(q, s * 1.15f, i % 2 == 0 ? Looks.Celadon : null); else Jar(q, s, i % 2 == 0); }); }
    }

    // ---------------------------------------------------------------- the tables

    /// <summary>A place under one of the three tables that lean at the wall: metres along it, metres up, and away from the wood.</summary>
    private static Vector3 Slab(int i, float along, float up, float off) { const float lean = .15f; return new(-2.12f + i * .47f - (along - .31f) * .72f, Earth + up * (1 - lean * lean / 2) + off * lean, Z - .30f + up * lean - .03f - off); }
    private static void Tables(Maker m)
    {
        for (int i = 0; i < 3; i++)
        {
            int k = i; Vector3 P(float a, float u, float o = 0) => Slab(k, a, u, o); var right = Vector3.Normalize(P(1, 0) - P(0, 0)); var out_ = Vector3.Normalize(P(0, 0, 1) - P(0, 0)); var wood = new Vector3(.52f, .42f, .34f) * (.85f + .2f * Dice(k + 400));
            m.Timber(Looks.Dark, P(.31f, .03f, -.032f), P(.31f, 1.45f, -.032f), .42f, .006f, right, null, .0001f); foreach (float a in (float[])[.105f, .31f, .515f]) m.Timber(Looks.Floor, P(a, .02f, -.014f), P(a, 1.46f, -.014f), .146f, .026f, right, wood * (.88f + .24f * Dice(k * 3 + (int)(a * 10) + 410)), .001f); foreach (float u in (float[])[.26f, 1.24f]) { m.Timber(Looks.Floor, P(.05f, u, .016f), P(.57f, u, .016f), .05f, .034f, Vector3.UnitY, wood * .8f, .001f); foreach (float a in (float[])[.075f, .545f]) m.Timber(Looks.Floor, P(a, u, .02f), P(a, u, .29f), .045f, .045f, right, wood * 1.15f, .002f, default, .006f); m.Timber(Looks.Floor, P(.075f, u, .20f), P(.545f, u, .20f), .028f, .024f, Vector3.UnitY, wood, .001f); }
        }
        void Say(int table, string word, float a, float u, float size, Look look, float brush = .14f) { var at = Slab(table, a, u, .003f); Brushed.Write(m, word, at, Slab(table, a + size / .72f, u, .003f) - at, Slab(table, a, u - size, .003f) - at, brush, look); }
        // The headman's: he comes every evening, and it is easier to write it down than to say it to him.
        Say(0, "代", .27f, 1.17f, .075f, Chalk); for (int c = 0; c < 6; c++) for (int r = 0; r < 14; r++) if (c * 14 + r < 78) Say(0, "正", .085f + c * .083f, 1.04f - r * .053f, .040f, r + c * 3 < 9 ? Dim : Chalk, .13f);
        // Everybody else's. Who has paid is crossed out.
        string[] who = ["十", "千", "九", "七人", "三"]; for (int c = 0; c < 5; c++) { float a = .07f + c * .102f; Say(1, who[c], a, 1.16f, .056f, Chalk); int many = 1 + (int)(6 * Dice(c + 430)); for (int r = 0; r < many; r++) Say(1, "正", a + .006f, .98f - r * .056f, .042f, Chalk); Say(1, r_(c), a + .006f, .98f - many * .056f, .042f, Chalk); if (c is 1 or 3) { var from = Slab(1, a + .02f, 1.18f, .004f); var to = Slab(1, a + .055f, .92f - many * .056f, .004f); m.Timber(Chalk, from, to, .008f, .001f, Vector3.Cross(to - from, Vector3.UnitZ), null, .0001f); } } static string r_(int c) => c % 2 == 0 ? "二" : "一";
        // And the oldest one: nearly gone, with a clean place round it that no sleeve has touched.
        Say(2, "狩人", .20f, 1.16f, .080f, Dim, .15f); Say(2, "一", .21f, .95f, .062f, Dim, .15f); Say(2, "五十九年", .085f, .62f, .040f, Dim, .13f);
    }
    /// <summary>Your own line beside the old one.</summary>
    private static void Line(Maker m, int cups) { void Say(string word, float a, float u, float size) { var at = Slab(2, a, u, .003f); Brushed.Write(m, word, at, Slab(2, a + size / .72f, u, .003f) - at, Slab(2, a, u - size, .003f) - at, .15f, Chalk); } Say("狩人", .37f, 1.16f, .080f); Say(cups == 1 ? "一" : "二", .38f, .95f, .062f); }
    private static void Strike(Maker m) { Vector3 a = Slab(2, .235f, 1.19f, .005f), b = Slab(2, .275f, .86f, .005f); m.Timber(Chalk, a, b, .011f, .001f, Vector3.Cross(b - a, Vector3.UnitZ), null, .0001f); Put(m, new(-1.10f, Earth, 1.50f), .3f, Coin); }

    // ---------------------------------------------------------------- what stands about

    private static void Goods(Maker m)
    {
        // A cupboard with doors of slats, and what is too good for guests on it.
        Put(m, new(1.80f, Raised, Z - .26f), PI, q => { Chest(q, 1.30f, 1.06f, .42f); for (int i = 0; i < 6; i++) { float s = .13f + .06f * Dice(i + 500); Put(q, new(-.52f + i * .20f, 1.06f, .02f * Sin(i * 3)), i, b => { if (i % 2 == 0) Flask(b, s * 1.3f, i == 2 ? Looks.Celadon : null); else Jar(b, s, false); }); } });
        // Radishes that dry on a cane, dry herbs, a broom, a basket and a coat of straw.
        m.Bamboo(Looks.Bamboo, new(1.0f, 2.16f, -Z + .16f), new(2.6f, 2.18f, -Z + .16f), .014f); for (int i = 0; i < 11; i++) { float x = 1.10f + i * .135f, l = .26f + .12f * Dice(i + 520); m.Tube(Looks.Rubbed, [new(x, 2.12f, -Z + .16f), new(x + .01f, 2.08f - l * .5f, -Z + .17f), new(x + .02f * Sin(i), 2.08f - l, -Z + .16f)], t => .026f * (1.05f - .85f * t * t), new Vector3(1.6f, 1.45f, 1.05f) * (.85f + .25f * Dice(i + 540)), 10, (t, a) => 1 + .10f * Maker.Wave(t * 9, a * 2 + i, 617), 0, true); for (int k = 0; k < 7; k++) m.Stalk(Looks.Straw, new(x, 2.12f, -Z + .16f), new(x + .05f * (Dice(i * 9 + k) - .5f), 2.27f + .05f * Dice(i * 7 + k), -Z + .16f + .05f * (Dice(i * 5 + k) - .5f)), .006f, new(.55f, .60f, .30f)); }
        Put(m, new(.10f, Raised + 1.12f, -Z + .12f), 0, Cape); Put(m, new(.62f, Raised + 1.30f, -Z + .06f), 0, Hat); Put(m, new(2.38f, Raised, -1.45f), .3f, q => Basket(q, .22f, .16f)); for (int i = 0; i < 9; i++) { float a = i * 2.4f, r = .055f * Sqrt(i); Put(m, new(2.38f + Cos(a) * r, Raised + .055f + .012f * (i % 3), -1.45f + Sin(a) * r), i, q => q.Turned(Looks.Fruit, default, [new(0, .004f), new(.030f, 0), new(.043f, .022f), new(.034f, .046f), new(0, .050f)], new Vector3(1.1f, .48f, .12f) * .8f, 14)); }
        Put(m, new(DoorTo + .16f, Earth, -Z + .13f), 2.2f, Broom, .10f); Put(m, new(1.75f, Raised, -1.65f), .1f, q => { for (int i = 0; i < 3; i++) { int k = i; q.Turned(Looks.Black, new(.02f * k, .013f * k, .01f * k), [new(0, .004f), new(.17f, .004f), new(.175f, .016f), new(.168f, .016f), new(.163f, .010f), new(0, .010f)], null, 30); } });
        // Salt in a small heap on each side of the door. She does not say against whom.
        foreach (float x in (float[])[DoorFrom + .10f, DoorTo - .10f]) { m.Turned(Looks.Bowl, new(x, .095f, -Z - .05f), [new(0, .002f), new(.040f, .002f), new(.045f, .008f), new(0, .006f)], null, 18); m.Turned(Looks.Cake, new(x, .100f, -Z - .05f), [new(.032f, 0), new(.018f, .024f), new(.006f, .044f), new(0, .046f)], new(1.3f), 16, null, .06f); }
        // Two pairs of sandals under the step: hers, and a pair that nobody has worn yet.
        foreach (float d in (float[])[0, .10f]) { Put(m, new(Step - .30f, .185f, .05f + d), PI + .05f, q => Sandal(q, .22f)); Put(m, new(Step - .32f, .185f, -1.22f + d), PI, q => Sandal(q, .26f)); }
    }
    private static void Cloth(Maker m, bool used)
    {
        if (!used) { Put(m, Cloth_, .12f, q => { for (int i = 0; i < 4; i++) { int k = i; q.Sheet(Looks.Linen, (u, v) => { float a = v * Tau, c = Cos(a), s = Sin(a); return new((u - .5f) * .30f, .012f + k * .018f + Sign(s) * Pow(Abs(s), .5f) * .009f, Sign(c) * Pow(Abs(c), .35f) * .115f); }, 8, 26, Vector3.UnitY, (u, v) => new(u * .3f, v * .45f), (u, _) => new(Abs(u - .5f) is > .36f and < .40f ? new(.22f, .30f, .55f) : new(1.0f, .97f, .90f), 1), (u, v, n) => { var o = new Vector3(0, Sin(v * Tau), Cos(v * Tau)); return Vector3.Dot(n, o) < 0 ? -n : n; }); } }); return; }
        // Dropped in a heap, dark from the pond.
        Put(m, Cloth_ + new Vector3(.02f, 0, .04f), .5f, q => q.Sheet(Damp, (u, v) => { float x = (u - .5f) * .40f, z = (v - .5f) * .30f, e = Max(Abs(u * 2 - 1), Abs(v * 2 - 1)); return new(x * (.8f + .2f * Sin(v * 9)), Max(.004f, .075f * (1 - e * e) * (.55f + .45f * Maker.Wave(u * 6, v * 5, 618)) + .020f * Abs(Maker.Wave(u * 13, v * 11, 619)) + .006f), z * (.8f + .2f * Sin(u * 8 + 1))); }, 44, 36, Vector3.UnitY, (u, v) => new(u * .4f, v * .3f)));
    }
    private static void Soup(Maker m, bool full)
    {
        Put(m, Bowl_, .15f, q =>
        {
            q.Turned(Looks.Black, default, [new(0, .008f), new(.150f, .008f), new(.158f, .024f), new(.166f, .024f), new(.160f, .002f), new(0, 0)], null, 36); Put(q, new(0, .009f, 0), 0, b => Bowl(b, Looks.Red, .070f, .066f));
            // Three fingers below the rim. A bowl to the brim means something else here.
            if (full) { q.Sheet(Broth, (u, v) => new(Cos(u * Tau) * v * .0565f, .052f, Sin(u * Tau) * v * .0565f), 24, 1, Vector3.UnitY, (u, v) => new(u, v)); for (int i = 0; i < 5; i++) { float a = i * 2.4f, r = .012f + .007f * i; q.Box(i % 2 == 0 ? Looks.Cake : Looks.Leafy, new(.017f, .009f, .014f), new Vector3(Cos(a) * r, .0535f, Sin(a) * r), i % 2 == 0 ? new(1.1f, 1.05f, .95f) : new(1.4f, 1.9f, .8f), .003f, a); } } else q.Sheet(Broth, (u, v) => new(Cos(u * Tau) * v * .030f, .0215f, Sin(u * Tau) * v * .030f), 16, 1, Vector3.UnitY, (u, v) => new(u, v));
            foreach (int i in (int[])[-1, 1]) q.Tube(Looks.Hinoki, full ? [new(-.10f, .026f, .108f + i * .005f), new(.10f, .026f, .108f + i * .003f)] : [new(-.085f, .026f, .10f + i * .016f), new(.108f, .030f, .095f - i * .012f)], t => .0036f - .0014f * t, new(.55f, .34f, .28f), 6, null, 0, true);
        });
    }
    private static void Coin(Maker m) { for (int i = 0; i < 2; i++) m.Turned(Looks.Brass, new(i * .019f, i * .0016f, i * .008f), [new(.0035f, 0), new(.0120f, 0), new(.0122f, .0014f), new(.0035f, .0014f)], new(.7f, .55f, .36f), 22); }
    private static void Coins(Maker m) => Put(m, Bowl_ + new Vector3(-.10f, .009f, -.06f), .3f, Coin);

    /// <summary>The back door: planks on battens, pushed aside. It runs before the wall. Zero is where it shuts.</summary>
    private static void Door(Maker m)
    {
        const float z = -Z - .265f; float w = DoorTo - DoorFrom + .06f; for (int i = 0; i < 5; i++) m.Timber(Looks.Cedar, new(DoorFrom - .03f + (i + .5f) * w / 5, .10f, z), new(DoorFrom - .03f + (i + .5f) * w / 5, Lintel - .01f, z), w / 5 - .004f, .024f, Vector3.UnitX, new Vector3(.66f, .58f, .50f) * (.85f + .3f * Dice(i + 600)), .002f); foreach (float y in (float[])[.28f, 1.05f, 1.80f]) foreach (int s in (int[])[-1, 1]) m.Timber(Looks.Cedar, new(DoorFrom - .02f, y, z + s * .022f), new(DoorTo + .02f, y, z + s * .022f), .075f, .022f, Vector3.UnitY, new(.58f, .5f, .43f), .002f);
        m.Flat(Looks.Rubbed, new(DoorTo - .10f, .98f, z - .0135f), new(-.07f, 0, 0), new(0, .19f, 0), -Vector3.UnitZ, new(.55f, .44f, .35f), 2, 4); m.Timber(Looks.Dark, new(DoorTo - .065f, 1.0f, z - .0150f), new(DoorTo - .065f, 1.13f, z - .0150f), .024f, .004f, Vector3.UnitX, null, .0001f);
    }

    /// <summary>The bay of the back wall in which the door is, as one sees it from outside. <paramref name="b"/> runs from right to left.</summary>
    public static void Back(Maker m, Farmhouse.Bay b, float plate, bool lime, Look boards)
    {
        const float ken = Townhouse.Ken; float a = -DoorTo - .9f, c = -DoorFrom - .9f; int n = 5; for (int i = 0; i < n; i++) { float w = (ken - .07f - c - .06f) / n; m.Timber(boards, b.On(c + .06f + (i + .5f) * w, .30f, .052f + i % 2 * .008f), b.On(c + .06f + (i + .5f) * w, 1.61f, .052f + i % 2 * .006f), w - .005f, .016f, b.Along, null, .0008f); }
        var look = lime ? Looks.Lime : Looks.Clay; m.Flat(look, b.On(c + .06f, 1.59f, .028f), b.Along * (ken - .11f - c), new(0, Lintel - 1.55f, 0), b.Out, null, 4, 3, .006f); m.Flat(look, b.On(.05f, Lintel + .06f, .028f), b.Along * (ken - .1f), new(0, plate - .16f - Lintel, 0), b.Out, null, 5, 8, .008f); m.Timber(Looks.Cedar, b.On(c + .05f, 1.62f, .062f), b.On(ken - .05f, 1.62f, .062f), .06f, .055f, Vector3.UnitY, new(.7f, .64f, .58f), .002f); _ = a;
        // The rail in which the door hangs, a drip board over it, and a flat stone before the sill.
        m.Timber(Looks.Smoked, b.On(-.05f, Lintel + .05f, .17f), b.On(ken + .02f, Lintel + .05f, .17f), .09f, .10f, b.Out, null, .003f); m.Timber(Looks.Shingle, b.On(-.12f, Lintel + .22f, .02f), b.On(ken + .08f, Lintel + .22f, .02f), .02f, .02f, null, null, .001f); for (int i = 0; i < 8; i++) m.Timber(Looks.Shingle, b.On(-.02f + i * .255f, Lintel + .26f, .02f), b.On(-.02f + i * .255f, Lintel + .12f, .50f), .25f, .018f, b.Along, new Vector3(.85f) * (.7f + .5f * Dice(i + 620)), .002f); for (int i = 0; i < 3; i++) m.Timber(Looks.Cedar, b.On(.02f + i * .88f, Lintel - .12f, .04f), b.On(.02f + i * .88f, Lintel + .13f, .42f), .045f, .045f, b.Along, new(.55f, .5f, .45f), .002f);
        foreach (float s in (float[])[a - .03f, c + .03f]) m.Timber(Looks.Smoked, b.On(s, .05f, .05f), b.On(s, Lintel + .04f, .05f), .078f, .097f, b.Along, null, .003f, default, .006f);
        m.Timber(Looks.Damp, b.On(c, .13f, .155f), b.On(ken, .13f, .155f), .07f, .09f, b.Out, null, .003f); m.Slab(Looks.Granite, b.On((a + c) / 2, -.02f, .52f), new(.98f, .20f, .50f), .04f, new(.85f, .82f, .78f), 5);
    }

    // ---------------------------------------------------------------- light, walls and what one bumps into

    private static IEnumerable<(Vector3 At, Vector3 Size, float Pitch, Vector3 Color)> Boxes()
    {
        Vector3 clay = new(.24f, .17f, .10f), wood = new(.12f, .075f, .045f), floor = new(.20f, .125f, .08f), earth = new(.11f, .085f, .06f); (Vector3, Vector3, float, Vector3) Box(float x0, float x1, float y0, float y1, float z0, float z1, Vector3 c) => (new((x0 + x1) / 2, (y0 + y1) / 2, (z0 + z1) / 2), new(x1 - x0, y1 - y0, z1 - z0), 0, c); const float t = .12f;
        yield return Box(-9, 9, -.4f, .03f, -9, 9, earth); yield return Box(Step, X, 0, Raised, -Z, Z, floor); yield return Box(-X, X, Top + .1f, Top + .3f, -Z, Z, wood); yield return Box(X, X + t, 0, Top + .2f, -Z, Z, clay); yield return Box(-X - t, -X, 0, Top + .2f, -Z, Z, clay); yield return Box(-X, X, 0, Top + .2f, Z, Z + t, clay);
        yield return Box(-X, DoorFrom, 0, Top + .2f, -Z - t, -Z, clay); yield return Box(DoorTo, X, 0, Top + .2f, -Z - t, -Z, clay); yield return Box(DoorFrom, DoorTo, Lintel, Top + .2f, -Z - t, -Z, clay); yield return Box(-X, -2.0f, 0, .70f, -1.1f, .86f, clay); yield return Box(1.15f, 2.45f, Raised, Raised + 1.05f, Z - .45f, Z, wood); yield return Box(-2.35f, -.9f, 0, 1.4f, Z - .28f, Z - .2f, wood);
    }

    public static void Solids(Townhouse h, Plan plan)
    {
        void Box(float x0, float x1, float z0, float z1, float low, float high) => Home.Solid(plan, (x0 + x1) / 2, (z0 + z1) / 2, x1 - x0, z1 - z0, low, high); float back = -h.Z + Set - .05f, front = h.Z - 1.75f + Set, side = h.X + .05f;
        Box(-side, -X, back, front, -.3f, Dress.Rise); Box(X, side, back, front, -.3f, h.Plate); Box(-X, X, Z, front, -.3f, Dress.Rise); Box(-X, DoorFrom, back, -Z, -.3f, Top); Box(DoorTo, X, back, -Z, -.3f, Top); Box(DoorFrom, DoorTo, back, -Z, Lintel, Top); Box(-X, X, back, Z, Top + .1f, Dress.Rise);
        Box(-X, Step, -Z - .1f, Z, -.3f, Earth); Box(Step - .08f, X, -Z, Z, -.3f, Raised); Box(Step - .57f, Step - .08f, -1.31f, -.39f, -.3f, .18f);
        Box(-X, -2.0f, -1.1f, .86f, 0, .72f); Box(-2.62f, -2.10f, -1.95f, -1.35f, 0, .72f); Box(-X, -.86f, Z - .52f, Z, 0, 1.5f); Box(-2.0f, -1.5f, .42f, 1.0f, 0, .4f); Box(1.15f, 2.45f, Z - .48f, Z, Raised, Raised + 1.1f); Box(Fire.X - .42f, Fire.X + .42f, Fire.Z - .42f, Fire.Z + .42f, Raised, Raised + .6f); Box(Seat_.X - .32f, Seat_.X + .32f, Seat_.Z - .32f, Seat_.Z + .32f, Raised, Raised + 1.0f);
        Offers(plan);
    }

    // ---------------------------------------------------------------- the picture

    // What rises from a soup that must not boil: thin, wide, and gone before it reaches the beam.
    private static ParticleEffect Steam => new()
    {
        Capacity = 40, Rate = 9, Lifetime = new(1.7f, 2.9f), Shape = ParticleShape.Disc, ShapeSize = new(.085f), Spread = .16f, Speed = new(.16f, .26f), Gravity = new(0, .10f, 0), Drag = .35f,
        Size = new(.12f, .19f), SizeCurve = new(.6f, 1.2f, 1.9f, 2.6f), Opacity = new(0, .30f, .17f, 0), StartColor = new(.62f, .54f, .45f), EndColor = new(.46f, .39f, .32f), Look = ParticleLook.Puff, Erosion = .25f, Billows = .8f, SoftDistance = .10f
    };
    private static float _open = -1, _seen; private static ParticleEmitter[]? _steam; private static readonly Mesh Bead = Mantis.Rendering.Solid.Sphere(1, 12, 8).Mesh;
    /// <summary>True when the room is lit and can be looked into.</summary>
    public static bool Draw(Canvas canvas, ProjectGame game)
    {
        float far = Vector3.Distance(canvas.Eye, Home.On(0, 1, 0)); if (far > 200) return false; bool open = Open(game); float pass = Math.Clamp(canvas.Time - _seen, 0, 2) * .7f; _seen = canvas.Time; _open = _open < 0 || far > 40 ? open ? 1 : 0 : _open + Math.Clamp((open ? 1 : 0) - _open, -pass, pass);
        var place = Home.Place; Leaf.Draw(canvas, Matrix4x4.CreateTranslation(-_open * .86f, 0, 0) * place, RenderPass.Both, true); if (_open <= .02f || far > 70) return false;
        Made.Draw(canvas, place); Pot.Draw(canvas, place, RenderPass.Color); float sway = .03f * Sin(canvas.Time * .9f); Lamp_.Draw(canvas, Matrix4x4.CreateTranslation(0, -.42f, 0) * Matrix4x4.CreateRotationX(sway) * Matrix4x4.CreateTranslation(Hung + new Vector3(0, .42f, 0)) * place, RenderPass.Color, true, light: float.Lerp(Homestead.Glow(canvas) * .72f, .125f, Math.Clamp((2.8f - far) / 1.2f, 0, 1)));
        // One more hangs outside under the little roof, so that one sees from the road which door it is.
        var door = new Vector3(DoorTo + .16f, 1.72f, -Z - .52f); Lamp_.Draw(canvas, Matrix4x4.CreateScale(.86f) * Matrix4x4.CreateRotationX(sway * 1.4f) * Matrix4x4.CreateTranslation(door) * place, RenderPass.Color, true, 1, Homestead.Glow(canvas) * .72f); canvas.Lights.Add(LocalLight.Point(Home.On(door.X, door.Y, door.Z), new Vector3(1, .56f, .24f) * .24f * _open * Math.Clamp(Homestead.Glow(canvas) * 1.6f, .30f, 1), 9, false) with { Scatter = .3f, Falloff = 1 });
        canvas.Lights.Add(LocalLight.Point(Home.On(Hung.X, Hung.Y - .06f, Hung.Z + .42f * sway), new Vector3(1, .57f, .25f) * .15f * _open * (1 + .04f * Sin(canvas.Time * 8.3f)), 9, true) with { Scatter = .3f, Falloff = 1.2f });
        if (far > 22) return true;
        void Lay(House what) => what.Draw(canvas, place, RenderPass.Both); Lay(game.Fact("kitchen.cloth") == "" ? Folded : Used); string soup = game.Fact("kitchen.soup"); Lay(soup == "" ? Full : Empty); if (soup == "paid") Lay(Paid); if (soup == "owed" || Town.Mon(game) < 0) Lay(Yours); if (game.Fact("kitchen.debts") == "paid") Lay(Struck);
        foreach (var one in _steam ??= [new(Steam, 41, Home.On(Fire.X + .03f, Raised + .48f, Fire.Z), 0)]) { one.Advance(canvas.Time); one.Draw(canvas.Scene); }
        Woman(canvas, game); return true;
    }

    /// <summary>She sits behind the fire. First she looks at your legs, then at you, and then into the soup. What she throws on the wall is another matter.</summary>
    private static void Woman(Canvas canvas, ProjectGame game)
    {
        var n = Of(game); int t = n.In; var feet = Home.On(Seat_.X, Seat_.Y, Seat_.Z); var ahead = Vector3.Normalize(Home.On(-1, 0, 0) - Home.On(0, 0, 0)); var pot = Home.On(Fire.X, Raised + .4f, Fire.Z);
        Vector3 look = t == 0 ? pot : t < 150 ? game.Hunter.Feet + new Vector3(0, .25f, 0) : t < 330 || game.Fact("kitchen.debts") == "read" ? canvas.Eye : t % 700 < 460 ? pot : canvas.Eye;
        int first = canvas.Scene.Batches.Count; Folk.People.Draw(canvas, new("otama", feet, ahead, look, true)); for (int i = first; i < canvas.Scene.Batches.Count; i++) canvas.Scene.Batches[i] = canvas.Scene.Batches[i] with { Passes = canvas.Scene.Batches[i].Passes & ~RenderPass.Shadow };
        // Her shadow is made by itself, of beads on a string: lap, shoulders, and then as much neck as there is just now.
        float grown = float.Lerp(n.Before, n.Long, canvas.Blend), s = grown * grown * (3 - 2 * grown), time = canvas.Time; const float x = Seat_X; var beads = new List<Instance>(); void Bead_(float y, float z, float wide, float high) => beads.Add(new(Matrix4x4.CreateScale(.02f, high, wide) * Matrix4x4.CreateTranslation(x, Raised + y, Seat_.Z + z) * Home.Place, Vector4.One));
        Bead_(.14f, 0, .27f, .16f); Bead_(.36f, 0, .155f, .22f); Bead_(.55f, 0, .185f, .10f); Bead_(.46f, .10f, .07f, .16f); Bead_(.46f, -.10f, .07f, .16f);
        // Up, and then to the side along the wall, toward whoever stands at the door. It swallows now and then.
        float length = .10f + .62f * s; var p = new Vector2(0, .62f); float a = 0; const int links = 22; for (int i = 0; i <= links; i++) { float f = i / (float)links, gulp = s > .3f ? .010f * Exp(-Pow((f - time * .28f % 1.6f) * 9, 2)) : 0; Bead_(p.Y, -p.X, .036f + .008f * (1 - f) + gulp, .036f); a = s * (1.9f * Pow(f, 1.6f) + .22f * Sin(time * .7f + f * 4)); p += new Vector2(Sin(a), Cos(a)) * length / links; }
        var head = p + new Vector2(Sin(a), Cos(a)) * .085f; Matrix4x4 Turned(Vector2 at, float wide, float high) => Matrix4x4.CreateScale(.02f, high, wide) * Matrix4x4.CreateRotationX(a) * Matrix4x4.CreateTranslation(x, Raised + at.Y, Seat_.Z - at.X) * Home.Place; beads.Add(new(Turned(head, .078f, .105f), Vector4.One)); beads.Add(new(Turned(head + new Vector2(Sin(a), Cos(a)) * .135f, .046f, .040f), Vector4.One)); beads.Add(new(Turned(head + new Vector2(Sin(a), Cos(a)) * .040f, .096f, .088f), Vector4.One));
        canvas.Scene.Batches.Add(new(Bead, [.. beads]) { Passes = RenderPass.Shadow, ShadowCascades = 1, Id = "kitchen-shadow" });
    }
    private const float Seat_X = 1.72f;
}
