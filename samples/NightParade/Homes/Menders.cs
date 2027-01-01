using System.Numerics;
using Mantis.Rendering;
using static System.MathF;
using static MantisProject.Homes.Things;

namespace MantisProject.Homes;

/// <summary>
/// The hut of two who row out by day and mend in the evening: one low room behind the third hut of <see cref="Harbour"/>. A net as wide as the room hangs across from the door, and there is a hole in it. Whoever ties three knots finds something before the door the next time.
/// At night a bolt is before the door. Beside it hangs a cord that goes through the wall to a bell over the bed, for whoever comes home late.
/// X runs along its front, Z toward the bay, and Y is 0 on the ground under its middle.
/// Facts: "door.menders"; "menders.net" is the number of knots, then "given" when two squid hang outside, then "taken"; "menders.squid" as long as they are in the sleeve; "menders.rung" when the cord has opened the door tonight.
/// </summary>
internal static class Menders
{
    internal const int Hut = 2; /// <summary>From so near one looks through its window instead of at lit paper.</summary>
    internal const float Real = 26;
    private const float F = .9f, X = 3.3f, Z = 1.8f, Plate = F + 2.05f, Door = -1.5f, Out = 1.15f; private static readonly (float X, float Z, float Turn, int Kind, float Size) Place = Harbour.Huts[Hut];
    private static readonly Vector3 Fire = new(.75f, F, -.05f), Hole = new(-1.50f, F + .95f, -1.45f), Cords = new(-X + .09f, F + 1.05f, -.15f), Grip = new(-.72f, F + 1.12f, Z + .20f), Bell = new(2.66f, F + 1.62f, -.95f), Print = new(X - .07f, F + 1.42f, -.62f), Gift = new(.02f, F + 1.62f, Z + .17f), Pot = Fire + new Vector3(.03f, .30f, 0);
    private static readonly Look Board = new("cedar", new Wear(.7f, .35f, .12f, .4f) { Uneven = 1, Tint = new(.64f, .63f, .61f, 1) });
    /// <summary>The cord of the bell, blue as the sea is in the evening.</summary>
    private static readonly Look Twine = new("canvas", new Wear(.1f, 0) { Uneven = .5f, Tint = new(.30f, .55f, .95f, .6f) });
    private static float Dice(int k, uint row = 0) => Maker.Dice(k, 5700 + row);

    public static readonly Homestead Home = new()
    {
        House = new("menders", (m, fine, inside) => { Harbour.Hut(m, fine, 0, true); Farmhouse.Rafters(m, inside, Harbour.Reed(0), X, Z); Floor(m); Room(inside); }, 6) { Plain = 17, Joined = 26, Within = Shades.Rooms },
        At = Harbour.On(Place.X, Place.Z), Turn = Coast.Amagaura.Turn + Place.Turn, Walls = Boxes, Room = new(X, 0, Z), Hearth = Fire + new Vector3(0, -.10f, 0), Near = 20, Step = 1.2f, Daylit = .95f, Moonlit = .16f, Rise = .6f, Window = new(1.5f, F + 1.15f, Z - .35f), Late = 2.4f,
        Lamps = [(Fire + new Vector3(.02f, .17f, .05f), new Vector3(1, .50f, .20f) * .62f, 10, true), (new(-.32f, F + .62f, -.62f), new Vector3(1, .62f, .30f) * .46f, 7, false)]
    };
    public static bool Stands(Canvas canvas) => Vector3.Distance(canvas.Eye, Home.At) < 420;

    // ---------------------------------------------------------------- who comes in

    /// <summary>The two who live here, as <see cref="Folk"/> names them: the one who mends, and the one who listens. Where each sits, and where to they look.</summary>
    internal const string Mends = "ferryman/tnet", Hears = "ferryman/snet";
    internal static (Vector3 At, Vector3 Toward) Seat(int who) { var at = Fire + (who == 0 ? new Vector3(-.15f, 0, -1.02f) : new(1.08f, 0, .12f)); return (Home.On(at.X, at.Y, at.Z), Home.On(Fire.X, at.Y, Fire.Z)); }
    /// <summary>Whether they are at home: always, but for the day, when they are out, and for the hours of a dry dusk, when they sit before the door.</summary>
    internal static bool In(ProjectGame w) => w.Hour is > 20.6f or < 7.0f || !Folk.Bailed.Rows(w) || (w.Hour > 17.36f ? Folk.Bailed.GoneIn(w) : w.Hour > 16.9f ? Skies.Air.Over(w, Coast.Bay.Village).Rain > .2f : !Folk.Bailed.Out(w, 0));
    /// <summary>In the middle of the door, and how high one stands on the way through it: on the sand, on the three steps, or on the boards.</summary>
    internal static Vector3 Step => Home.On(Door, 0, Z);
    internal static float Level(Vector3 at) { var p = Local(at); float ground = Ground.Height(at.X, at.Z), boards = Home.On(0, F, 0).Y; return Abs(p.X) > X + .2f || p.Z < -Z - .2f || p.Z > Z + 2.1f ? ground : ground + (boards - ground) * Math.Clamp((Z + 2.1f - p.Z) / 1.05f, 0, 1); }
    private const string Fact = "door.menders";
    /// <summary>Whether the door stands open. Whoever goes in or out sets it, see <see cref="Slide"/>.</summary>
    internal static bool Open(ProjectGame w) => w.Fact(Fact) == "open";
    internal static void Slide(ProjectGame w, bool open) { if (open == Open(w)) return; if (open) w.Facts[Fact] = "open"; else w.Facts.Remove(Fact); w.Cue("door", H(new(Door, F + 1, Z)), open ? .7f : .6f); }
    private static bool Bolted(ProjectGame w) => w.Hour is > 22 or < 5.2f && w.Fact("menders.rung") == "";
    private static Vector3 H(Vector3 p) => Home.On(p.X, p.Y, p.Z);
    private static Vector3 Local(Vector3 p) { var o = Home.On(0, 0, 0); p -= o; var x = Home.On(1, 0, 0) - o; var z = Home.On(0, 0, 1) - o; return new(Exact.Dot(p, x), p.Y, Exact.Dot(p, z)); }
    private static bool Inside(Vector3 feet) { var p = Local(feet); return Abs(p.X) < X && p.Z > -Z && p.Z < Z + .02f && p.Y is > .5f and < 3; }

    public static void Solids(Plan plan)
    {
        void Box(float x0, float x1, float z0, float z1, float low, float high) => Home.Solid(plan, (x0 + x1) / 2, (z0 + z1) / 2, x1 - x0, z1 - z0, low, high); const float t = .10f;
        Box(-X, X, -Z, Z, -1, F); Box(-X, X, Z, Z + Out, -1, F + .03f); for (int i = 0; i < 3; i++) Box(Door - .5f, Door + .5f, Z + 1.13f + i * .30f, Z + 1.43f + i * .30f, -1, F - .23f - i * .27f);
        Box(-X - t, X + t, -Z - t, -Z + t, F, Plate); foreach (int s in (int[])[-1, 1]) Box(s * X - t, s * X + t, -Z, Z, F, Plate); Box(-X, Door - .5f, Z - t, Z + t, F, Plate); Box(Door + .5f, X, Z - t, Z + t, F, Plate); Box(Door - .5f, Door + .5f, Z - t, Z + t, F + 1.88f, Plate); Box(-X, X, -Z, Z, Plate + .6f, Plate + 2.6f);
        Box(Fire.X - .46f, Fire.X + .46f, Fire.Z - .46f, Fire.Z + .46f, F, F + .5f); Box(-3.05f, -.25f, -Z, -1.42f, F, F + 1.2f); Box(2.16f, X, -Z, .20f, F, F + .25f); Box(2.05f, X, 1.15f, Z, F, F + .80f); Box(-X, -2.70f, -.75f, .95f, F, F + .6f); Box(2.3f, 2.95f, Z + .4f, Z + 1.05f, F, F + .5f); Box(-.28f, .08f, -1.36f, -1.0f, F, F + .5f);
    }

    public static void Tick(ProjectGame w)
    {
        var h = w.Hunter; float far = Exact.Far(h.Feet, Home.At);
        // What they have hung up for you you bite on when it is needed most.
        if (w.Fact("menders.squid") != "" && h.Health is > 0 and < 30) { w.Facts.Remove("menders.squid"); h.Health += 45; w.Cue("chew", h.Eyes, .8f); w.Tell("You bite on the dried squid. Salt, and the smoke of their hearth.", 300); }
        if (w.Since % 60 == 0) { if (far > 60 && w.Fact("menders.net") == "3") w.Facts["menders.net"] = "given"; if (w.Hour is > 6 and < 21) w.Facts.Remove("menders.rung"); }
        if (Open(w)) { if (far > 45) w.Facts.Remove(Fact); return; } if (far > 9) return;
        // A shut door is as hard as the wall beside it.
        var p = Local(h.Feet); if (Abs(p.X - Door) > .62f || p.Z < Z - .36f || p.Z > Z + .40f || p.Y is < .5f or > 3) return; h.Feet = Home.On(p.X, 0, p.Z > Z ? Z + .40f : Z - .36f) with { Y = h.Feet.Y };
    }

    private static void Ring(ProjectGame w)
    {
        w.Cue("rope", w.Hunter.Eyes, .5f); w.Cue("eaves-bell", H(Bell), .9f); _rings = 1; if (Open(w)) return;
        if (!In(w)) { w.Tell(w.Hour is > 17 ? "It rings inside. Both of them laugh: they sit before the door." : "It rings inside. They are out with the boats.", 260); return; }
        if (w.Hour is > 20.6f or < 5.2f) { w.Facts["menders.rung"] = "1"; w.Speak("“You are late,” says somebody behind the wall. “Good. Come in.”", 280); } else w.Speak("“It is open,” says somebody behind the wall.", 220);
        Slide(w, true);
    }

    public static IEnumerable<Handle> Handles(ProjectGame w)
    {
        if (w.Rival != null || Exact.Far(w.Hunter.Feet, Home.At) > 8) yield break; bool inside = Inside(w.Hunter.Feet); var door = H(new(Door + .36f, F + 1.05f, Z + (inside ? -.1f : .08f)));
        if (!Open(w)) yield return new("menders.open", door, "Slide the door open", g => { if (!inside && Bolted(g)) { g.Cue("wood", door, .5f); g.Tell("There is a bolt before it. Beside the door hangs a cord.", 240); return; } Slide(g, true); }) { Reach = 2.0f };
        else if (Exact.Dot(w.Hunter.Sight, Exact.Unit(door - w.Hunter.Eyes)) > .93f) yield return new("menders.shut", door, "Slide the door shut", g => Slide(g, false)) { Reach = 1.7f };
        if (!inside)
        {
            yield return new("menders.cord", H(Grip), "Pull the cord", Ring) { Reach = 2.0f };
            if (w.Fact("menders.net") == "given") yield return new("menders.gift", H(Gift - new Vector3(0, .25f, 0)), "Take the two squid", g => { g.Facts["menders.net"] = "taken"; g.Facts["menders.squid"] = "1"; g.Cue("straw", g.Hunter.Eyes, .6f); g.Tell("They are tied with the new twine, in your knot. When nothing else helps, you will bite on them.", 360); }) { Reach = 2.0f };
            yield break;
        }
        if (Knots(w) < 3) yield return new("menders.net", H(Hole), Knots(w) == 0 ? "Tie a knot in the net" : "Tie another knot", g =>
        {
            int n = Knots(g) + 1; g.Facts["menders.net"] = n.ToString(); g.Cue("rope-grip", H(Hole), .5f); g.Cue("cloth", H(Hole), .5f); bool sees = In(g);
            if (n == 1) g.Tell("Something has gone through here that was as broad as a door. The twine lies ready.", 280); else if (n == 2) { if (sees) g.Speak("“Tighter. It is older than both of you.”", 240); else g.Tell("The old knots are all tied by the left hand, and the new ones by the right.", 280); } else if (sees) g.Speak("“That one holds,” says the one who mends, and pulls at it for a long time.", 300); else g.Tell("It holds. In the evening they will wonder.", 240);
        }) { Reach = 2.5f };
        yield return new("menders.cords", H(Cords), "Feel the cords", g => { bool first = g.Fact("menders.cords") == ""; g.Facts["menders.cords"] = "1"; g.Cue("rub", g.Hunter.Eyes, .3f); g.Tell(first ? "Six boats, six cords, and a knot for each evening on which one came home. The fifth stops halfway. Somebody has wiped the dust off it." : "Six cords. On five of them the last knot is new.", first ? 420 : 240); }) { Reach = 1.9f };
        yield return new("menders.print", H(Print), "Look at the black fish", g => { bool first = g.Fact("menders.print") == ""; g.Facts["menders.print"] = "1"; g.Cue("paper", g.Hunter.Eyes, .3f); g.Tell(first ? "They have rubbed the fish with ink and laid the paper on it. It is as long as a child. They say that it was glad when they let it go." : "One sees each scale. It looks as if it knew you.", first ? 400 : 220); }) { Reach = 2.5f };
        if (w.Hunter.Health < 100) yield return new("menders.pot", H(Pot + new Vector3(0, .12f, 0)), "Eat from the pot", g => { g.Hunter.Health = 100; g.Cue("dish", H(Pot), .5f); g.Cue("gulp", g.Hunter.Eyes, .6f); g.Tell("Heads and tails, with ginger. The good pieces they have sold, and it is better without them.", 300); }) { Reach = 2.2f };
    }
    private static int Knots(ProjectGame w) => w.Fact("menders.net") is var n && n == "" ? 0 : int.TryParse(n, out int k) ? k : 3;

    /// <summary>"menders:out", "menders:door", "menders:in", "menders:net", "menders:cords" and "menders:bed". A number behind it is how many knots are tied.</summary>
    public static (Vector3 At, double Yaw) Stage(ProjectGame w, string[] words)
    {
        w.Facts["hunt.ladle"] = "settled"; w.Facts["ladle.shed"] = "1"; w.Facts["coast.seat"] = "1"; if (words.Length > 2) w.Facts["menders.net"] = words[2]; string which = words.Length > 1 ? words[1] : "in"; if (which is not "out") w.Facts[Fact] = "open";
        var (stands, to) = which switch { "out" => (new Vector3(-3.6f, 0, 7.4f), new Vector3(-.3f, 0, 0)), "door" => (new(Door - .1f, F, Z + .75f), new(Door + .5f, 0, -Z)), "net" => (new(-1.1f, F, .75f), new(-1.6f, 0, -Z)), "cords" => (new(-1.2f, F, -.10f), new(-X, 0, .0f)), "bed" => (new(.1f, F, 1.1f), new(X, 0, -.8f)), _ => (new(-2.35f, F, 1.25f), new(1.3f, 0, -.9f)) };
        var at = H(stands); var way = H(to with { Y = 0 }) - H(stands with { Y = 0 }); return (which == "out" ? Ground.On(at) : at, Atan2(-way.X, -way.Z));
    }

    // ---------------------------------------------------------------- the picture

    /// <summary>The room as boxes, for the light that bounces.</summary>
    private static IEnumerable<(Vector3 At, Vector3 Size, float Pitch, Vector3 Color)> Boxes()
    {
        Vector3 wood = new(.13f, .085f, .055f), floor = new(.20f, .125f, .08f), earth = new(.12f, .11f, .10f), straw = new(.055f, .040f, .028f); const float t = .06f; var (wx, wy, ww, wh) = Harbour.Windows(0)[0]; var reed = Harbour.Reed(0);
        (Vector3, Vector3, float, Vector3) Box(float x0, float x1, float y0, float y1, float z0, float z1, Vector3 c) => (new((x0 + x1) / 2, (y0 + y1) / 2, (z0 + z1) / 2), new(x1 - x0, y1 - y0, z1 - z0), 0, c);
        yield return Box(-15, 15, -.6f, 0, -15, 15, earth); yield return Box(-X, X, F - .12f, F, -Z, Z + Out, floor); yield return Box(-X, X, F, Plate, -Z - t, -Z + t, wood); foreach (int s in (int[])[-1, 1]) yield return Box(s * X - t, s * X + t, F, Plate + .4f, -Z, Z, wood);
        yield return Box(-X, Door - .5f, F, Plate, Z - t, Z + t, wood); yield return Box(Door + .5f, wx, F, Plate, Z - t, Z + t, wood); yield return Box(wx + ww, X, F, Plate, Z - t, Z + t, wood); yield return Box(wx, wx + ww, F, wy, Z - t, Z + t, wood); yield return Box(wx, wx + ww, wy + wh, Plate, Z - t, Z + t, wood); yield return Box(Door - .5f, Door + .5f, F + 1.88f, Plate, Z - t, Z + t, wood);
        float rise = reed.Ridge - reed.Eave, run = reed.Deep, slope = Sqrt(rise * rise + run * run), pitch = Atan2(rise, run); foreach (int s in (int[])[-1, 1]) yield return (new(0, (reed.Ridge + reed.Eave) / 2 - .1f, s * run / 2), new(reed.Long * 2 - 1.5f, .3f, slope), s * pitch, straw);
    }

    private static void Floor(Maker m)
    {
        // Boards along the room, rubbed by knees, and a hole for the hearth.
        const float pit = .41f; int n = 0; for (float z = -Z; z < Z - .02f; n++)
        {
            float w = Min(.22f + .10f * Dice(n), Z - z); if (z < Fire.Z - pit - .01f && z + w > Fire.Z - pit) w = Fire.Z - pit - z; else if (z > Fire.Z - pit - .01f && z < Fire.Z + pit - .01f) w = Min(w, Fire.Z + pit - z); bool hole = z + w / 2 > Fire.Z - pit && z + w / 2 < Fire.Z + pit;
            void Laid(float a, float b) { m.Flat(Looks.Floor, new(a, F, z + w), new(b - a, 0, 0), new(0, 0, -w), Vector3.UnitY, new Vector3(1.05f, .95f, .86f) * (.66f + .50f * Dice(n, 1)), 6); m.Flat(Board, new(a, F - .05f, z + w), new(b - a, 0, 0), new(0, 0, -w), -Vector3.UnitY); } if (hole) { Laid(-X, Fire.X - pit); Laid(Fire.X + pit, X); } else Laid(-X, X); z += w;
        }
        foreach (int s in (int[])[-1, 1]) { m.Timber(Board, new(-X - .2f, F - .12f, s * Z), new(X + .2f, F - .12f, s * Z), .16f, .14f, Vector3.UnitZ); m.Timber(Board, new(s * X, F - .13f, -Z), new(s * X, F - .13f, Z), .16f, .14f, Vector3.UnitX); } m.Timber(Looks.Floor, new(Door - .48f, F + .012f, Z), new(Door + .48f, F + .012f, Z), .16f, .03f, Vector3.UnitZ, new(1.2f, 1.1f, 1), .001f);
    }

    // The net. It hangs from three pegs, and its meshes are squares that stand on a corner.
    private const int Across = 17, Down = 11;
    private static Vector3 Mesh(float u, float v) { float hang = .17f * Abs(Sin(u * PI * 2)), fold = .05f * Sin(u * 21) * (.3f + .7f * v); return new(float.Lerp(-3.08f, -.24f, u), F + 1.92f - hang * (1 - .5f * v) - v * (1.52f + .10f * Sin(u * 7)), -Z + .24f + fold + .10f * Sin(v * PI)); }
    private static bool Torn(Vector2 p) { var d = (p - new Vector2(.56f, .50f)) / new Vector2(.15f, .27f); return d.X * d.X * (1 + .5f * Sin(p.Y * 40)) + d.Y * d.Y < 1; }
    /// <summary>All cords of it as pieces between two knots that lie on one line: those that are whole, or those that are missing.</summary>
    private static IEnumerable<List<(Vector2 P, int V)>> Runs(bool torn)
    {
        for (int i = -Down; i <= Across; i++) foreach (int s in (int[])[-1, 1])
        {
            List<(Vector2, int)> run = []; Vector2 P(int j) => new((s > 0 ? i + j : Across - i - j) / (float)Across, j / (float)Down);
            for (int j = 0; j < Down; j++) { Vector2 a = P(j), b = P(j + 1); bool there = Min(a.X, b.X) >= -.001f && Max(a.X, b.X) <= 1.001f && Torn((a + b) / 2) == torn; if (!there) { if (run.Count > 1) yield return run; run = []; continue; } if (run.Count == 0) run.Add((a, j)); run.Add((b, j)); } if (run.Count > 1) yield return run;
        }
    }
    private static void Net(Maker m)
    {
        var old = new Vector3(2.7f, 2.25f, 1.75f); foreach (var run in Runs(false)) m.Tube(Looks.Rope, [.. run.Select(r => Mesh(r.P.X, r.P.Y))], _ => .0075f, old, 4, null, 0, false, .02f);
        // Torn ends hang down round the hole.
        int k = 0; foreach (var run in Runs(true)) foreach (var (p, _) in (((Vector2, int)[])[run[0], run[^1]])) { var at = Mesh(p.X, p.Y); k++; m.Tube(Looks.Rope, [at, at + new Vector3(.02f * (Dice(k, 2) - .5f), -.05f, .02f), at + new Vector3(.06f * (Dice(k, 3) - .5f), -.09f - .08f * Dice(k, 4), .025f)], t => .0075f - .004f * t, old, 4); }
        foreach (float v in (float[])[0, 1]) m.Tube(Looks.Rope, [.. Enumerable.Range(0, 41).Select(i => Mesh(i / 40f, v))], _ => .015f, new(1.3f, 1.15f, .9f), 6, null, 0, false, .05f);
        for (int i = 0; i < 9; i++) m.Box(Looks.Hinoki, new(.19f, .085f, .060f), Matrix4x4.CreateRotationZ(.5f * (Dice(i, 5) - .5f)) * Matrix4x4.CreateTranslation(Mesh((i + .5f) / 9, 0) + new Vector3(0, -.01f, .03f)), new Vector3(1.15f, .55f, .17f) * (.8f + .4f * Dice(i, 6)), .022f); for (int i = 0; i < 8; i++) m.Stone(Looks.Field, Mesh((i + .5f) / 8, 1) - new Vector3(0, .04f, 0), new Vector3(.075f, .095f, .07f) * (.8f + .4f * Dice(i, 7)), i, .4f, new(.9f), 8);
        foreach (float u in (float[])[0, .5f, 1]) m.Log(Looks.Smoked, Mesh(u, 0) with { Z = -Z + .02f } + new Vector3(0, .02f, 0), Mesh(u, 0) + new Vector3(0, .07f, .06f), .024f, .018f, default, null, 0, 7);
    }
    /// <summary>A third of what is missing, of new twine: from above, from below, and then the middle.</summary>
    private static readonly House[] Patch = [.. Enumerable.Range(0, 3).Select(part => new House("menders-knot" + part, (m, _, _) =>
    {
        foreach (var run in Runs(true)) for (int i = 1; i < run.Count; i++) { int v = run[i].V; if ((v < 4 ? 0 : v > 6 ? 1 : 2) != part) continue; Vector3 a = Mesh(run[i - 1].P.X, run[i - 1].P.Y), b = Mesh(run[i].P.X, run[i].P.Y); m.Tube(Looks.Hemp, [a, b], _ => .0095f, new(2.3f, 2.2f, 1.9f), 5); foreach (var p in (Vector3[])[a, b]) m.Stone(Looks.Hemp, p, new(.034f, .034f, .034f), 0, 0, new(2.3f, 2.2f, 1.9f), 6); }
    }, 1.6f) { Casts = 1 })];

    private static void Room(Maker m)
    {
        var reed = Harbour.Reed(0); Farmhouse.Pithole(m, Fire, Plate + .30f - F); Put(m, Pot, .4f, q => Kettle(q, .135f));
        foreach (float x in (float[])[-1.1f, 1.9f]) m.Log(Looks.Smoked, new(x, Plate + .06f, -Z - .1f), new(x, Plate + .06f, Z + .1f), .105f, .095f, new(0, .14f, 0), null, .08f, 10); m.Log(Looks.Smoked, new(-X, Plate + .30f, Fire.Z), new(X, Plate + .30f, Fire.Z), .075f, .070f, default, null, .06f, 10); foreach (int s in (int[])[-1, 1]) foreach (int e in (int[])[-1, 1]) m.Timber(Looks.Smoked, new(s * (X - .09f), F, e * (Z - .09f)), new(s * (X - .09f), Plate, e * (Z - .09f)), .12f, .12f, Vector3.UnitX, null, .005f);
        Net(m);
        // Mats round the fire, and the seat for whoever comes late.
        foreach (var (a, b, w, d) in ((float, float, float, float)[])[(Fire.X - .1f, -1.06f, 1.3f, .80f), (1.85f, -.02f, .74f, 1.1f), (Fire.X - .1f, .98f, 1.7f, .85f)]) m.Sheet(Looks.Mat, (u, v) => { float x = (u - .5f) * w, z = (v - .5f) * d; return new(a + x, F + .008f + .003f * Maker.Wave(x * 5 + a, z * 5, 5701) + Max(0, .012f * Pow(Abs(u * 2 - 1), 16) * Maker.Wave(a * 3 + v * 2, b, 5702)), b + z); }, 20, 20, Vector3.UnitY, (u, v) => w > d ? new(v * d, u * w) : new(u * w, v * d), (_, _) => new(.95f, .92f, .85f, 1)); Put(m, Fire + new Vector3(-.1f, .012f, 1.0f), .6f, Things.Seat);
        Put(m, new(-.10f, F, -1.18f), .2f, Lamp);
        // Six cords with their knots, each dyed in the colour of its boat.
        m.Log(Looks.Bamboo, new(Cords.X + .04f, F + 1.66f, Cords.Z - .78f), new(Cords.X + .04f, F + 1.68f, Cords.Z + .78f), .020f, .018f, default, null, 0, 7); var dyes = (Vector3[])[new(.35f, .55f, 1.25f), new(2.1f, 1.0f, .25f), new(2.3f, 2.1f, 1.7f), new(.40f, 1.0f, .55f), new(.55f, .50f, .48f), new(1.5f, .95f, .55f)];
        for (int i = 0; i < 6; i++)
        {
            float z = Cords.Z - .62f + i * .25f; Vector3 On(float y) => new(Cords.X + .045f + .008f * Sin(y * 9 + i), F + 1.66f - y, z + .012f * Sin(y * 6 + i * 2)); float ends = i == 4 ? .52f : 1.12f + .10f * Dice(i, 8); m.Tube(Looks.Rope, [.. Enumerable.Range(0, 13).Select(k => On(k / 12f * 1.28f))], _ => .012f, dyes[i], 6, null, 0, false, .04f);
            for (float y = .07f; y < ends; y += .062f) m.Stone(Looks.Rope, On(y), new(.050f, .040f, .050f), y * 40, 0, dyes[i] * (.9f + .25f * Dice((int)(y * 99) + i, 9)), 7); m.Tube(Looks.Rope, [On(0) + new Vector3(-.03f, 0, 0), On(-.03f) + new Vector3(-.01f, 0, 0), On(0) + new Vector3(.01f, 0, 0)], _ => .012f, dyes[i], 6);
        }
        // Under them the jars of who salts, a basket with floats, and the oars in the corner.
        for (int i = 0; i < 3; i++) { float high = .55f - .10f * i; Put(m, new(-X + .33f, F, -.45f + i * .50f), i, q => Jar(q, high, i != 1)); } Put(m, new(-2.55f, F, 1.25f), .3f, q => { Basket(q, .24f, .26f); for (int i = 0; i < 7; i++) { float a = i * 2.4f, r = i == 6 ? 0 : .12f; q.Box(Looks.Hinoki, new(.18f, .08f, .06f), Matrix4x4.CreateRotationX(Dice(i, 10) * 2) * Matrix4x4.CreateRotationY(a) * Matrix4x4.CreateTranslation(r * Cos(a), .24f + .05f * (i % 2), r * Sin(a)), new Vector3(1.15f, .55f, .17f) * (.8f + .4f * Dice(i, 11)), .02f); } });
        for (int i = 0; i < 2; i++) { float d = i * .17f; m.Log(Board, new(-X + .22f + d, F, Z - .30f), new(-X + .16f + d, F + 1.5f, Z - .14f), .030f, .026f, default, new(1.7f, 1.5f, 1.25f), .03f, 8); m.Timber(Board, new(-X + .168f + d, F + 1.30f, Z - .155f), new(-X + .14f + d, F + 2.02f, Z - .10f), .14f, .024f, Vector3.UnitX, new(1.7f, 1.5f, 1.25f), .003f, default, .008f); }
        // Their bed is made, with both pillows close together, and over it hangs the bell.
        Put(m, new(2.72f, F, -.78f), 0, q =>
        {
            q.Sheet(Looks.Hemp, (u, v) => { float e = Max(Pow(Abs(u * 2 - 1), 10), Pow(Abs(v * 2 - 1), 14)); return new((u - .5f) * 1.04f, .075f * (1 - e) + .004f, (v - .5f) * 1.86f); }, 18, 26, Vector3.UnitY, (u, v) => new(u, v * 1.8f), (_, _) => new(1.25f, 1.18f, 1.05f, 1));
            q.Sheet(Looks.Hemp, (u, v) => { float e = Max(Pow(Abs(u * 2 - 1), 12), Pow(Abs(v * 2 - 1), 16)); return new((u - .5f) * 1.12f, .014f + (.125f + .012f * Maker.Wave(u * 4, v * 5, 5703)) * (1 - e), .20f + (v - .5f) * 1.46f); }, 40, 44, Vector3.UnitY, (u, v) => new(u * 1.1f, v * 1.4f), (u, v) =>
            {
                // Indigo with waves that have been left white, row over row.
                float y = v * 9, row = MathF.Floor(y), x = u * 7 + row % 2 * .5f, r = new Vector2(x % 1 - .5f, (1 - y % 1) * .55f).Length(); bool white = r is > .40f and < .48f or > .20f and < .27f; bool edge = v < .10f; return new(edge ? new Vector3(1.9f, 1.8f, 1.55f) : white ? new Vector3(1.45f, 1.5f, 1.5f) : new Vector3(.13f, .26f, .58f), 1);
            });
            foreach (int s in (int[])[-1, 1]) q.Tube(Looks.Hemp, [new(s * .25f - .19f, .125f, -.74f), new(s * .25f, .13f, -.745f), new(s * .25f + .19f, .125f, -.74f)], t => .062f * (1 - .25f * Pow(Abs(t * 2 - 1), 4)), s < 0 ? new(1.5f, .85f, .35f) : new(.45f, .75f, .85f), 12, null, 0, true);
        });
        m.Cord(Twine, .008f, new Vector3(Bell.X, Plate + .10f, Bell.Z), new Vector3(1.9f, Plate - .12f, .4f), new Vector3(Grip.X, F + 1.98f, Z - .05f)); m.Cord(Twine, .008f, new Vector3(Bell.X, Plate + .10f, Bell.Z), Bell + new Vector3(0, .10f, 0));
        // The black fish.
        m.Sheet(Looks.Sheet, (u, v) => Print + new Vector3(-.014f - .010f * Sin(u * 9) * (1 - v), (.5f - v) * .66f, (u - .5f) * 1.34f), 88, 44, -Vector3.UnitX, (u, v) => new(u * 1.3f, v * .66f), (u, v) => new(Inked(u, v), 1)); foreach (float y in (float[])[-.34f, .34f]) m.Log(Looks.Bamboo, Print + new Vector3(-.015f, y, -.72f), Print + new Vector3(-.015f, y, .72f), .013f, .012f, default, null, 0, 7);
        // By the window a chest for what has to stay dry, with two bowls on it.
        Put(m, new(2.62f, F, Z - .36f), PI, q => Chest(q, 1.05f, .70f, .42f)); for (int i = 0; i < 2; i++) { int k = i; Put(m, new(2.45f + i * .22f, F + .705f, Z - .34f), 0, q => Bowl(q, k == 0 ? Looks.Celadon : Looks.Red, .065f, .055f, k == 0 ? null : new(.55f, .45f, .42f))); } Put(m, new(-1.02f + .30f, F + 1.35f, Z - .10f), PI, Hat);
        // What dries in the smoke hangs under the beam.
        float Line(float x) => Plate + .62f - .05f * Sin(PI * (x + 1.0f) / 2.8f); const float smoke = -.72f; m.Tube(Looks.Rope, [.. Enumerable.Range(0, 13).Select(i => { float x = -1.0f + 2.8f * i / 12; return new Vector3(x, Line(x), smoke); })], _ => .005f, null, 5); for (int i = 0; i < 8; i++) { float x = -.80f + i * .35f; Put(m, new(x, Line(x), smoke), .6f * (Dice(i, 12) - .5f), Coast.Isa.Dried, 0, .10f * (Dice(i, 13) - .5f), .85f + .3f * Dice(i, 14)); }
        foreach (float z in (float[])[.60f, .76f]) m.Bamboo(Looks.Cane, new(-X + .2f, Plate + .18f, z), new(X - .3f, Plate + .20f, z), .024f, new(.9f, .75f, .55f));
    }

    /// <summary>Ink from a sea bream on paper: each scale leaves an arc, and the rim of the eye stays white.</summary>
    private static Vector3 Inked(float u, float v)
    {
        Vector3 paper = new(1.55f, 1.42f, 1.12f), ink = new(.10f, .095f, .11f); float x = u * 1.34f - .10f, y = (v - .52f) * .66f, t = x / .92f; float Half(float s) => s is < 0 or > 1 ? 0 : .205f * Pow(Sin(PI * Pow(s, .62f)), .75f) + .028f * s;
        float half = Half(t) * (y < 0 ? 1.05f : .85f), a = Abs(y); float wear = .5f + .5f * Maker.Wave(u * 17, v * 11, 5704); var eye = new Vector2(x - .125f, y + .045f).Length(); if (eye < .016f) return ink; if (eye < .030f) return paper;
        if (a < half)
        {
            if (t < .30f) { float gill = Abs(x - .255f + y * y * 2.2f); return gill < .007f || Abs(y - .03f + x * .2f) < .004f && x < .07f ? paper : Vector3.Lerp(ink, paper, .30f * wear); }
            float row = MathF.Floor(x / .034f), q = (y / .046f + (row % 2) * .5f) % 1; q = (q + 1) % 1 - .5f; float edge = x / .034f % 1 - .18f + 1.6f * q * q; return edge is > 0 and < .26f ? Vector3.Lerp(paper, ink, .25f) : Vector3.Lerp(ink, paper, .22f * wear + (a > half - .012f ? .3f : 0));
        }
        // The fin on its back with its spines, one below, and the tail in two points.
        if (y < 0 && t is > .24f and < .80f) { float over = a - half, high = .085f * Sin(PI * Pow((t - .24f) / .56f, .6f)) * (.72f + .28f * Abs(Sin(x * 62))); if (over < high) return Sin(x * 125 + over * 30) > .1f ? ink : Vector3.Lerp(ink, paper, .55f); } if (y > 0 && t is > .60f and < .80f && a - half < .07f * Sin(PI * (t - .60f) / .20f)) return Sin(x * 125) > 0 ? ink : Vector3.Lerp(ink, paper, .5f);
        if (t is > .97f and < 1.24f) { float s = (t - .97f) / .27f; float outer = .030f + .170f * s, inner = Max(0, (s - .55f) * .30f); if (a < outer && a >= inner) return Sin(Atan2(y, x - .80f) * 46) > -.2f ? Vector3.Lerp(ink, paper, .15f * wear) : Vector3.Lerp(ink, paper, .5f); }
        return paper * (.90f + .10f * wear);
    }

    private static readonly House Leaf = new("menders-door", (m, _, _) =>
    {
        for (int i = 0; i < 4; i++) { float x = -.49f + (i + .5f) * .245f; m.Timber(Board, new(x, .02f, 0), new(x, 1.86f, 0), .240f, .030f, Vector3.UnitX, new Vector3(1.5f, 1.35f, 1.15f) * (.75f + .35f * Dice(i, 15)), .004f); } foreach (float y in (float[])[.25f, .95f, 1.65f]) foreach (int s in (int[])[-1, 1]) m.Timber(Looks.Smoked, new(-.49f, y, s * .022f), new(.49f, y, s * .022f), .085f, .022f, Vector3.UnitY, null, .003f); m.Box(Looks.Dark, new(.03f, .15f, .050f), new Vector3(.38f, 1.12f, 0));
    }, 1.3f);
    private static readonly House Hung = new("menders-bell", (m, _, _) => { m.Turned(Looks.Iron, new(0, -.09f, 0), [new(.085f, 0), new(.092f, .012f), new(.070f, .05f), new(.058f, .12f), new(.040f, .16f), new(.012f, .175f), new(.010f, .20f)], new(5.5f, 3.6f, 1.3f), 20); m.Turned(Looks.Iron, new(0, -.09f, 0), [new(.080f, .002f), new(.055f, .11f), new(0, .15f)], new(.4f, .3f, .2f), 16); m.Cord(Twine, .007f, new Vector3(0, .0f, 0), new Vector3(0, -.19f, 0)); m.Flat(Looks.Sheet, new(-.035f, -.19f, 0), new(.07f, 0, 0), new(0, -.17f, .01f), Vector3.UnitZ, new(1.5f, 1.45f, 1.3f)); m.Flat(Looks.Sheet, new(-.035f, -.19f, -.001f), new(.07f, 0, 0), new(0, -.17f, .01f), -Vector3.UnitZ, new(1.5f, 1.45f, 1.3f)); }, .4f) { Casts = 1 };
    /// <summary>The end of the cord outside: a float of light wood, worn by hands.</summary>
    private static readonly House Pull = new("menders-pull", (m, _, _) => { m.Cord(Twine, .010f, new Vector3(0, .84f, -.14f), new Vector3(0, .80f, 0), new Vector3(0, 0, 0)); m.Turned(Looks.Hinoki, new(0, -.20f, 0), [new(0, 0), new(.032f, .012f), new(.045f, .06f), new(.036f, .13f), new(.026f, .17f), new(0, .20f)], new(1.25f, .60f, .18f), 14); m.Lash(Twine, new(0, -.03f, 0), Vector3.UnitY, .030f, .008f, 3, false); }, .7f) { Casts = 1 };
    private static readonly House Squids = new("menders-gift", (m, _, _) => { m.Log(Looks.Iron, new(0, .02f, -.12f), new(0, .04f, .03f), .009f, .008f, default, null, 0, 6); foreach (int s in (int[])[-1, 1]) Put(m, new(s * .05f, -.03f, .02f + s * .012f), s * .25f, Coast.Isa.Dried, 0, s * .16f, 1.25f); m.Tube(Looks.Rope, [new(-.05f, -.03f, .02f), new(0, .04f, .02f), new(.05f, -.03f, .03f)], _ => .009f, new(3.3f, 3.0f, 2.3f), 5); }, .6f) { Casts = 1 };

    public static IEnumerable<Action> Parts() { foreach (var one in (House[])[Home.House, Leaf, Hung, Pull, Squids, .. Patch]) yield return () => { while (one.Ahead()) { } }; }
    // How far the door has slid, how hard the bell still swings, and when that was.
    private static float _slid = -1, _rings, _time; private static ParticleEmitter? _smoke;
    public static void Draw(Canvas canvas, ProjectGame w)
    {
        float far = Vector3.Distance(canvas.Eye, Home.At); if (far > 140) { _slid = -1; return; } float step = Math.Clamp(canvas.Time - _time, 0, .1f), goal = Open(w) ? 1 : .10f; _time = canvas.Time; _slid = _slid < 0 ? goal : _slid < goal ? Min(goal, _slid + step * 1.9f) : Max(goal, _slid - step * 1.9f); _rings *= Exp(-step * .9f); if (_rings < .01f) _rings = 0; float swing = _rings * .5f * Sin(canvas.Time * 8);
        var at = Home.Place; if (far < 60) { Leaf.Draw(canvas, Matrix4x4.CreateTranslation(Door + _slid * 1.02f, F, Z - .085f) * at, moves: true); Pull.Draw(canvas, Matrix4x4.CreateRotationZ(.03f * Sin(canvas.Time * 1.1f) + swing * .2f) * Matrix4x4.CreateTranslation(Grip) * at, moves: true); if (w.Fact("menders.net") == "given") Squids.Draw(canvas, Matrix4x4.CreateTranslation(Gift) * at); }
        _smoke ??= new(EffectLibrary.Smoke(.42f, .34f).Layers[0].Effect, 71, Home.On(Harbour.Reed(0).Top, Harbour.Reed(0).Gable + .4f, 0), 0); _smoke.Advance(canvas.Time); _smoke.Draw(canvas.Scene); if (far > 16) return;
        Hung.Draw(canvas, Matrix4x4.CreateScale(1.45f) * Matrix4x4.CreateRotationX(swing) * Matrix4x4.CreateTranslation(Bell) * at, moves: true); for (int i = 0; i < Knots(w); i++) Patch[i].Draw(canvas, at);
        if (!In(w)) return; for (int i = 0; i < 2; i++) { if (Folk.Bailed.Walks(w, i)) continue; var (seat, toward) = Seat(i); var to = Vector3.Normalize((toward - seat) with { Y = 0 }); Folk.People.Draw(canvas, new((i == 0 ? Mends : Hears) + "/home", seat, to, i == 0 ? null : Seat(0).At + new Vector3(0, .8f, 0), true, Does: i == 0 ? Folk.Work.Mends : Folk.Work.None, Hears: i == 1, Within: true)); }
    }
}
