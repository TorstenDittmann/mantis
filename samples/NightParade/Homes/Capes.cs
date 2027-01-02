using System.Numerics;
using Mantis.Rendering;
using MantisProject.Pass;
using static System.MathF;
using static MantisProject.Homes.Things;

namespace MantisProject.Homes;

/// <summary>
/// The house of the capes, on the road to the shut gate: a steep roof of straw that stands on the ground, and a door in its gable that is never quite shut. Here somebody sold capes of straw to those who waited for the gate (see <see cref="Waited"/>),
/// and on each cape the price is twice that of the one before. None was sold. Now the seller has gone, the embers still glow, and in the straw is a hollow as long as a child.
/// One cape hangs loose. Whoever takes it can wear it, and the cold of the pass comes half as fast, or lay it over the hollow.
/// X runs along the gable, Z out of the door toward the road, and Y is 0 on the ground.
/// Facts: "door.capes"; "capes.cape" is "taken", "worn", "given" and then "gone"; "capes.nuts" when the chestnuts are eaten.
/// </summary>
internal static class Capes
{
    /// <summary>Half of the foot of the roof, its ridge, half of the room, how far the roof stands out over the gable, the floor, and how thick the straw is.</summary>
    private const float W = 3.35f, R = 5.9f, D = 3.0f, Out = .85f, F = .14f, Thick = .42f; private const float Door = .62f, Half = .50f, Lintel = F + 1.92f, Level = 36.62f;
    private static readonly Vector3 Fire = new(-.15f, F, -.35f), Straw = new(.35f, F, -2.02f), Loose = new(1.56f, F + 1.86f, .95f), Post = new(-1.75f, 0, 8.3f), Tags = new(-1.40f, F + 1.42f, -.3f);
    private static readonly Look Board = new("cedar", new Wear(.7f, .35f, .12f, .4f) { Uneven = 1, Tint = new(.60f, .55f, .50f, 1) }), Reeds = new("thatch", new Wear(.35f, .05f, .25f) { Uneven = .9f, Relief = 1.3f, Tint = new(1.45f, 1.12f, .78f, 1) });
    private static float Dice(int k, uint row = 0) => Maker.Dice(k, 6100 + row);

    public static readonly Homestead Home = new()
    {
        House = new("capes", (m, fine, inside) => { Roof(m, fine); Gables(m, fine); Inner(m, inside); Room(inside); }, 7) { Plain = 20, Joined = 30, Within = Shades.Rooms },
        At = new(-785.4f, 0, -464.4f), Turn = PI + .05f, Walls = Boxes, Room = new(1.9f, 0, D), Hearth = Fire + new Vector3(0, .02f, 0), Near = 20, Step = 1.2f, Daylit = .95f, Moonlit = .16f, Rise = .2f, Window = new(Door, 1.35f, D - .35f), Late = 2.2f,
        Lamps = [(Fire + new Vector3(.02f, .34f, .05f), new Vector3(1, .50f, .20f) * .60f, 10, true)]
    };
    public static bool Stands(Canvas canvas) => Vector3.Distance(canvas.Eye, Home.At with { Y = canvas.Eye.Y }) < 300;
    /// <summary>It stands on level ground. Farther out the land is as it was.</summary>
    public static float Dig(float x, float z, float land) { float dx = x - Home.At.X, dz = z - Home.At.Z, d = dx * dx + dz * dz; if (d > 100) return land; d = Sqrt(d); float t = Math.Clamp((10 - d) / 5, 0, 1); t = t * t * (3 - 2 * t); return land + (Level - land) * t; }
    public static bool Stands(Vector3 p, float more)
    {
        float dx = p.X - Home.At.X, dz = p.Z - Home.At.Z; if (dx * dx + dz * dz > 400) return false; var (s, c) = SinCos(Home.Turn); float x = dx * c - dz * s, z = dx * s + dz * c;
        return Abs(x) < W + .3f + more && Abs(z) < D + Out + .3f + more || z > 0 && z < 10.5f && x > Way(z) - 1.1f - more - Math.Clamp(z - 4, 0, 2.2f) && x < Way(z) + 1.1f + more + Math.Clamp(z - 5, 0, 1.2f);
    }
    /// <summary>The trodden way from the door to the road: where its middle is, so many metres before the house.</summary>
    private static float Way(float z) => Door - .55f * Sin((z - D) * .42f) * Math.Clamp((z - D) / 3, 0, 1);

    // ---------------------------------------------------------------- who comes in

    private const string Fact = "door.capes"; private static string State(ProjectGame w) => w.Fact("capes.cape");
    public static bool Worn(ProjectGame w) => State(w) is "taken" or "worn";
    private static bool Open(ProjectGame w) => w.Fact(Fact) == "open";
    private static Vector3 H(Vector3 p) => Home.On(p.X, p.Y, p.Z);
    private static Vector3 Local(Vector3 p) { var o = Home.On(0, 0, 0); p -= o; var x = Home.On(1, 0, 0) - o; var z = Home.On(0, 0, 1) - o; return new(Exact.Dot(p, x), p.Y, Exact.Dot(p, z)); }
    private static bool Inside(Vector3 feet) { var p = Local(feet); return Abs(p.X) < 2.4f && p.Z > -D && p.Z < D + .02f && p.Y is > -.5f and < 3; }

    public static bool Warm(ProjectGame w, Vector3 at) => Exact.Far(at, Home.At) < 3.6f && Inside(at);

    public static void Solids(Plan plan)
    {
        void Box(float x0, float x1, float z0, float z1, float low, float high) => Home.Solid(plan, (x0 + x1) / 2, (z0 + z1) / 2, x1 - x0, z1 - z0, low, high); const float t = .10f, o = D + Out;
        Box(-W, W, -D, D, -1, F); Box(Door - .6f, Door + .6f, D, D + .55f, -1, F);
        // The roof comes down to the ground in three steps.
        foreach (int s in (int[])[-1, 1]) foreach (var (a, b, top) in ((float, float, float)[])[(2.35f, W + .1f, 2.2f), (1.50f, 2.35f, 4.0f), (0, 1.50f, 6.2f)]) Box(s > 0 ? a : -b, s > 0 ? b : -a, -o, o, a > 2 ? -1 : a > 1 ? 2.05f : 3.5f, top);
        Box(-2.4f, 2.4f, -D - t, -D + t, F, 3.5f); Box(-2.4f, Door - Half, D - t, D + t, F, 3.5f); Box(Door + Half, 2.4f, D - t, D + t, F, 3.5f); Box(Door - Half, Door + Half, D - t, D + t, Lintel, 3.5f);
        Box(Fire.X - .50f, Fire.X + .50f, Fire.Z - .50f, Fire.Z + .50f, F, F + .32f); Box(-.85f, 1.45f, -D, -1.55f, F, F + .34f); Box(-2.35f, -1.42f, -1.9f, 2.2f, F, 2.05f); Box(1.42f, 2.35f, -1.9f, 1.6f, F, 2.05f); plan.Post(H(Post), .16f, 2.0f);
    }

    public static void Tick(ProjectGame w)
    {
        var h = w.Hunter; float far = Exact.Far(h.Feet, Home.At); string state = State(w); if (w.Since % 30 == 0) { if (state == "given" && far > 45) w.Facts["capes.cape"] = "gone"; if (state == "taken" && far > 12) w.Facts["capes.cape"] = "worn"; }
        if (Open(w)) { if (far > 40) w.Facts.Remove(Fact); return; } if (far > 9) return;
        // A leaf that stands a hand's breadth open still has to be pushed.
        var p = Local(h.Feet); if (Abs(p.X - Door) > .62f || p.Z < D - .36f || p.Z > D + .40f || p.Y is < -.5f or > 3) return; h.Feet = Home.On(p.X, 0, p.Z > D ? D + .40f : D - .36f) with { Y = h.Feet.Y };
    }

    public static IEnumerable<Handle> Handles(ProjectGame w)
    {
        if (w.Rival != null || Exact.Far(w.Hunter.Feet, Home.At) > 9) yield break; bool inside = Inside(w.Hunter.Feet); var door = H(new(Door - .30f, F + 1.05f, D + (inside ? -.1f : .1f))); string state = State(w);
        if (!Open(w)) yield return new("capes.open", door, "Push the door open", g => { g.Facts[Fact] = "open"; g.Cue("door", door, .7f); }) { Reach = 2.0f };
        else if (Exact.Dot(w.Hunter.Sight, Exact.Unit(door - w.Hunter.Eyes)) > .93f) yield return new("capes.shut", door, "Push the door to", g => { g.Facts.Remove(Fact); g.Cue("door", door, .6f); }) { Reach = 1.7f };
        if (!inside) yield break; var hollow = H(Straw + new Vector3(.25f, .30f, .25f));
        if (state == "") yield return new("capes.take", H(Loose - new Vector3(.05f, .55f, 0)), "Take the loose cape", g => { g.Facts["capes.cape"] = "taken"; g.Cue("straw", g.Hunter.Eyes, .9f); g.Tell("Its knot has been untied before, by small fingers, and tied again. Under it you will freeze half as fast.", 380); }) { Reach = 2.2f };
        yield return new("capes.tags", H(Tags), "Look at the prices", g => { bool first = g.Fact("capes.tags") == ""; g.Facts["capes.tags"] = "1"; g.Cue("paper", g.Hunter.Eyes, .3f); g.Tell(first ? "A bowl of rice, two, four, eight. On the last one stands a field. Eleven people waited outside in the snow, and eleven capes hang here." : "From one cape to the next the price is twice as high.", first ? 420 : 260); }) { Reach = 2.2f };
        if (Worn(w)) yield return new("capes.give", hollow, "Lay the cape over the hollow", g => { g.Facts["capes.cape"] = "given"; g.Cue("straw", hollow, .9f); g.Tell("It is warm where you lay it. Whoever sleeps here has heard you come.", 320); }) { Reach = 2.5f };
        else if (state == "gone" && w.Fact("capes.nuts") == "") yield return new("capes.nuts", hollow, "Take the chestnuts", g => { g.Facts["capes.nuts"] = "1"; g.Hunter.Health = 100; Cold.Add(g, -1); g.Cue("chew", g.Hunter.Eyes, .7f); g.Tell("Three, still hot, out of the ashes. The cape is gone, and so is whoever wore it. That was the price.", 380); }) { Reach = 2.5f };
        else if (state is "" or "gone") yield return new("capes.hollow", hollow, "Feel the hollow in the straw", g => { g.Facts["capes.hollow"] = "1"; g.Cue("straw", g.Hunter.Eyes, .5f); g.Tell(State(g) == "gone" ? "Cold. Nobody has come back here." : "Warm. It is as long as your arm and half of it again, and somebody has pulled the straw close from inside.", 340); }) { Reach = 2.5f };
    }

    /// <summary>capes:road, capes:door, capes:in, capes:rack, capes:straw and capes:back, with the state of the loose cape behind it.</summary>
    public static (Vector3 At, double Yaw) Stage(ProjectGame w, string[] words)
    {
        string which = words.Length > 1 ? words[1] : "in"; if (words.Length > 2) w.Facts["capes.cape"] = words[2]; if (which is "in" or "rack" or "straw") w.Facts[Fact] = "open";
        var (stands, to) = which switch { "road" => (new Vector3(4.5f, 0, 12.6f), new Vector3(-.4f, 0, 0)), "door" => (new(-.35f, 0, D + 3.6f), new(Door - .3f, 0, 0)), "back" => (new(7.5f, 0, -8.5f), new(0, 0, 0)), "rack" => (new(.95f, F, 1.9f), new(-1.5f, 0, -.9f)), "straw" => (new(.75f, F, -.25f), new(.35f, 0, -2.1f)), _ => (new(Door, F, D - .45f), new(-.25f, 0, -2)) };
        var at = H(stands); var d = H(to with { Y = 0 }) - H(stands with { Y = 0 }); return (which is "road" or "door" or "back" ? Ground.On(at) : at, Atan2(-d.X, -d.Z));
    }

    // ---------------------------------------------------------------- the roof

    /// <summary>A place on one slope: u along the ridge from the back to the front, v from the foot to the ridge, and how deep in the straw.</summary>
    private static Vector3 Slope(int s, float u, float v, float deep)
    {
        float long_ = D + Out + .12f * Sin(PI * v), z = float.Lerp(-long_, long_, u), x = W * (1 - v) + .13f * Sin(PI * v), y = v * R - .10f; x += -deep * .87f; y += -deep * .48f * (deep > 0 ? 1 : 0);
        float rough = deep > 0 ? 0 : 1; x += rough * (.045f * Maker.Wave(z * .6f, v * 4 + s * 9, 6101) + .020f * Maker.Wave(z * 2.3f, v * 11 + s * 9, 6102) + .035f * ((v * 8 + .3f * Maker.Wave(z * .5f, v * 8, 6103)) is var c ? .5f - (c - Floor(c)) : 0) * (1 - v)); return new(s * Max(x, 0), y, z);
    }
    private static readonly float Slant = Sqrt(W * W + R * R);
    private static void Roof(Maker m, Maker fine)
    {
        float wide = (D + Out) * 2; var verge = new Vector4(1.05f, 1, .92f, 1);
        foreach (int s in (int[])[-1, 1])
        {
            var up = Vector3.Normalize(new(s * R, W, 0)); m.Sheet(Reeds, (u, v) => Slope(s, u, v, 0), 34, 34, up, (u, v) => new(u * wide, (1 - v) * Slant), (u, v) => { float old = .5f + .5f * Maker.Wave(u * 4, v * 4 + s * 9, 6104), t = .72f + .36f * old; return new(t, t * .97f, t * .90f, .4f + .4f * v); });
            foreach (int e in (int[])[0, 1]) { int end = e; m.Sheet(Looks.Ends, (u, v) => { var p = Slope(s, end, u, 0); var q = Slope(s, end, u, Thick); return Vector3.Lerp(p, q, v) + new Vector3(0, 0, (end * 2 - 1) * .05f * Sin(PI * v)); }, 26, 4, new(0, 0, e * 2 - 1), (u, v) => new(u * Slant, v * Thick), (_, v) => verge * (1 - .40f * v)); }
            for (int i = 0; i < 90; i++) { float v = Dice(i, 1), u = i % 3 == 0 ? Dice(i, 2) : i % 2; var p = Slope(s, u, v, .05f * Dice(i, 3)); var way = new Vector3(s * .32f, -.62f, (u - .5f) * .8f + .4f * (Dice(i, 4) - .5f)); fine.Stalk(Dice(i, 5) > .4f ? Looks.Straw : Looks.Grey, p, p + way * (.20f + .22f * Dice(i, 6)), .020f, Vector3.One * (.65f + .7f * Dice(i, 7))); }
        }
        // The ridge: a roll of straw under crossed poles, with the longest over the gable, where one sees them from the road.
        float y0 = R - .28f, top = D + Out + .18f; m.Sheet(Looks.Thatch, (u, v) => { float a = (v - .5f) * PI * 1.15f, z = float.Lerp(-top, top, u); return new(Sin(a) * .50f, y0 + .42f * Cos(a) + .03f * Maker.Wave(z * 1.4f, v * 2, 6105), z); }, 30, 9, Vector3.UnitY, (u, v) => new(u * wide, v * 1.4f), (_, _) => new(.66f, .58f, .48f, .4f)); foreach (int e in (int[])[-1, 1]) m.Sheet(Looks.Ends, (u, v) => { float a = (u - .5f) * PI * 1.15f; return new(Sin(a) * .50f * v, y0 + .42f * Cos(a) * v, e * (top - .01f)); }, 14, 3, new(0, 0, e), (u, v) => new(u, v * .5f), (_, _) => new(.85f, .78f, .68f, 1));
        for (int i = 0; i < 6; i++) { float z = -top + .25f + i * (top * 2 - .5f) / 5, over = i == 5 ? 1.15f : i == 0 ? .8f : .46f + .16f * Dice(i, 8); foreach (int s in (int[])[-1, 1]) { Vector3 foot = new(s * .78f, y0 - .62f, z + s * .05f), head = new(-s * over * .58f, y0 + .52f + over, z + s * .05f); m.Log(Looks.Cedar, foot, head, .062f, .046f, new(s * .04f, 0, 0), new(.72f, .68f, .62f), .07f, 9); } m.Lash(Looks.Rope, new(0, y0 + .56f, z), Vector3.UnitZ, .085f, .016f, 4); }
    }
    /// <summary>The straw from below, black with smoke, and what carries it.</summary>
    private static void Inner(Maker m, Maker inside)
    {
        foreach (int s in (int[])[-1, 1])
        {
            m.Sheet(Looks.Reed, (u, v) => Slope(s, u, v, Thick), 16, 16, Vector3.Normalize(new(-s * R, -W, 0)), (u, v) => new(u * 7.7f, v * Slant), (_, v) => new(Vector3.One * (1.55f - .7f * v), 1));
            for (float z = -D + .12f; z < D + .5f; z += .96f) { float u = (z + D + Out) / (2 * (D + Out)); m.Log(Looks.Smoked, Slope(s, u, .02f, Thick + .07f) - new Vector3(0, .2f, 0), Slope(s, u, .955f, Thick + .07f), .068f, .055f, new(s * .03f, 0, 0), new(1.15f, 1.0f, .88f), .06f, 8); }
            for (int i = 1; i < 9; i++) { float v = i * .098f; inside.Tube(Looks.Cane, [Slope(s, .07f, v, Thick + .02f), Slope(s, .93f, v, Thick + .02f)], _ => .024f, new(1.3f, 1.1f, .9f), 5); }
        }
        // A beam from slope to slope in each second pair, and on them lies what has to stay dry.
        foreach (float z in (float[])[-1.80f, .12f, 2.04f]) m.Log(Looks.Smoked, new(-1.35f, 2.86f, z), new(1.35f, 2.90f, z), .075f, .070f, new(0, .05f, 0), new(1.1f, .95f, .84f), .05f, 9); foreach (float x in (float[])[-.5f, -.1f, .35f]) m.Bamboo(Looks.Cane, new(x, 2.97f, -2.5f), new(x + .05f, 2.99f, 2.5f), .028f, new(1.1f, .9f, .7f)); for (int i = 0; i < 4; i++) Put(inside, new(-.38f + .03f * i, 3.02f + .11f * i, -1.1f), PI / 2 + .1f * i, q => { for (int k = 0; k < 26; k++) { float a = k * 2.4f, r = .085f * Sqrt(k / 26f); q.Stalk(Looks.Straw, new(-.55f, r * Sin(a), r * Cos(a)), new(.55f, r * Sin(a) * 1.3f, r * Cos(a) * 1.3f), .030f, Vector3.One * (.9f + .5f * Dice(k + i * 30, 9))); } q.Lash(Looks.Rope, default, Vector3.UnitX, .095f, .010f, 2, false); });
        // Beaten earth, darker where the snow melts from shoes.
        m.Sheet(Looks.Doma, (u, v) => { float x = (u - .5f) * 2 * 2.9f, z = (v - .5f) * 2 * (D + .02f); return new(x, F + .010f * Maker.Wave(x * 1.9f, z * 1.9f, 6106), z); }, 24, 26, Vector3.UnitY, (u, v) => new(u * 5.8f, v * 6), (u, v) => { float x = (u - .5f) * 5.8f, z = (v - .5f) * 6, wet = Exp(-Pow((x - Door) / .5f, 2) - Pow((z - D) / 1.1f, 2)), w = .5f + .5f * Maker.Wave(x * 1.3f, z * 1.3f, 6107); return new(new Vector3(1.20f, 1.06f, .92f) * (.82f + .22f * w - .30f * wet), 1); });
    }

    // ---------------------------------------------------------------- the gables

    /// <summary>Half of the room at a height, up to the straw.</summary>
    private static float At(float y) => Max(0, W * (1 - (y + .10f) / R) - Thick * .87f + .10f);
    private static readonly (float X0, float X1, float Y0, float Y1) Pane = (-1.20f, -.30f, F + .95f, F + 1.62f);
    private static void Gables(Maker m, Maker fine)
    {
        foreach (int e in (int[])[-1, 1])
        {
            const float step = .232f; int n = (int)(5.4f / step); for (int i = 0; i < n; i++)
            {
                float x = -2.7f + (i + .5f) * step, top = (1 - (Abs(x) + .25f) / W) * R - .30f; if (top < .4f) continue; top = Min(top, 3.95f); var tone = Vector3.Lerp(new(1.25f, 1.12f, .98f), new(.66f, .60f, .54f), Dice(i + (e + 1) * 40, 10)); float z = e * (D + .008f * (Dice(i, 11) - .5f));
                void Plank(float a, float b) { if (b - a > .05f) { m.Timber(Board, new(x, a, z), new(x, b, z), step - .008f, .034f, Vector3.UnitX, tone, .0035f); } } bool door = e > 0 && Abs(x - Door) < Half + .06f, pane = e > 0 && x > Pane.X0 && x < Pane.X1; float foot = -.25f;
                if (door) Plank(Lintel + .04f, top); else if (pane) { Plank(foot, Pane.Y0); Plank(Pane.Y1, top); } else Plank(foot, top);
            }
            float zz = e * D; foreach (float y in (float[])[F + .10f, Lintel + .10f]) { float w = At(y) + .05f; if (e > 0 && y < 1) { m.Timber(Looks.Smoked, new(-w, y, zz + .03f), new(Door - Half, y, zz + .03f), .15f, .11f, Vector3.UnitY, null, .004f); m.Timber(Looks.Smoked, new(Door + Half, y, zz + .03f), new(w, y, zz + .03f), .15f, .11f, Vector3.UnitY, null, .004f); } else m.Timber(Looks.Smoked, new(-w, y, zz), new(w, y, zz), .17f, .13f, Vector3.UnitY, null, .004f); }
            // Above the boards a dark triangle where the smoke goes out, with three slats.
            m.Sheet(Looks.Dark, (u, v) => new((u - .5f) * 2 * At(3.9f) * (1 - v) * 1.15f, float.Lerp(3.9f, 5.25f, v), e * (D - .10f)), 2, 2, new(0, 0, e), (u, v) => new(u, v)); for (int i = 0; i < 3; i++) { float y = 4.02f + i * .36f, w = At(y) + .06f; m.Timber(Looks.Smoked, new(-w, y, zz), new(w, y, zz), .09f, .05f, Vector3.UnitY, new(.9f, .8f, .7f), .003f); }
            // From inside the straw closes the corners between the boards and the slope.
            m.Sheet(Looks.Dark, (u, v) => new((u - .5f) * 5.6f * (1 - v), v * 4.9f, e * (D + .06f)), 2, 2, new(0, 0, -e), (u, v) => new(u, v), null, null, e > 0 ? (_, _) => true : null);
        }
        // The frame of the door, a stone before it, and a window of paper beside it.
        foreach (int s in (int[])[-1, 1]) m.Log(Looks.Smoked, new(Door + s * (Half + .05f), -.2f, D + .05f), new(Door + s * (Half + .05f), Lintel + .12f, D + .05f), .085f, .075f, new(.02f * s, 0, 0), new(1.15f, 1.0f, .86f), .07f, 10); m.Log(Looks.Smoked, new(Door - Half - .42f, Lintel + .08f, D + .10f), new(Door + Half + .38f, Lintel + .14f, D + .10f), .095f, .085f, new(0, .05f, 0), new(1.15f, 1.0f, .86f), .07f, 10); m.Slab(Looks.Field, new(Door, F - .04f, D + .36f), new(1.15f, .20f, .50f), .05f, new(.85f));
        foreach (float x in (float[])[Pane.X0, Pane.X1]) m.Timber(Looks.Smoked, new(x, Pane.Y0 - .05f, D + .03f), new(x, Pane.Y1 + .05f, D + .03f), .07f, .09f, Vector3.UnitX, null, .003f); foreach (float y in (float[])[Pane.Y0, Pane.Y1]) m.Timber(Looks.Smoked, new(Pane.X0 - .08f, y, D + .035f), new(Pane.X1 + .08f, y, D + .035f), .07f, .10f, Vector3.UnitY, null, .003f); for (int i = 1; i < 4; i++) m.Timber(Looks.Smoked, new(Pane.X0 + i * .225f, Pane.Y0, D + .05f), new(Pane.X0 + i * .225f, Pane.Y1, D + .05f), .030f, .026f, Vector3.UnitX, null, .001f); m.Timber(Looks.Smoked, new(Pane.X0, (Pane.Y0 + Pane.Y1) / 2, D + .05f), new(Pane.X1, (Pane.Y0 + Pane.Y1) / 2, D + .05f), .026f, .022f, Vector3.UnitY, null, .001f);
        // By the road a pole wears what is sold here: a hat and a cape. In the dusk one greets it.
        m.Log(Looks.Damp, Post - new Vector3(0, .4f, 0), Post + new Vector3(.02f, 1.78f, 0), .050f, .040f, new(.02f, 0, 0), null, .07f, 9); m.Log(Looks.Damp, Post + new Vector3(-.42f, 1.34f, 0), Post + new Vector3(.42f, 1.38f, 0), .028f, .024f, default, null, .05f, 7); Put(m, Post + new Vector3(0, .40f, .03f), -.5f, q => Mino(q, 0), 0, 0, 1.10f); Put(m, Post + new Vector3(0, .40f, -.03f), PI - .5f, Cape, 0, 0, 1.10f); Put(m, Post + new Vector3(.01f, 1.68f, 0), 0, Hat, -PI / 2 + .10f, .08f, 1.5f);
        Icy(fine);
    }
    private static void Icy(Maker fine) { foreach (int s in (int[])[-1, 1]) for (int i = 0; i < 13; i++) { var p = Slope(s, 1, .16f + i * .055f, Thick * .7f) + new Vector3(0, 0, .01f); float l = .08f + .34f * Dice(i + s * 20, 12) * Dice(i, 13); fine.Tube(Pass.Snow.Ice, [p, p - new Vector3(0, l * .5f, 0), p - new Vector3(0, l, 0)], t => (.010f + .028f * l) * (1 - t) + .001f, new(.5f, 0, 0), 7); } }

    // ---------------------------------------------------------------- the room

    private static void Room(Maker m)
    {
        // The fire on the floor: nine stones, ash, and embers under the last two logs. A pot hangs over it from the beam.
        for (int i = 0; i < 10; i++) { float a = i * Tau / 10 + .15f * Dice(i, 14); m.Stone(Looks.Field, Fire + new Vector3(Cos(a) * .44f, .05f, Sin(a) * .44f), new Vector3(.25f, .18f, .20f) * (.85f + .3f * Dice(i, 15)), a, .7f, new(.62f), 12); } m.Sheet(Looks.Ash, (u, v) => { float a = u * Tau; return Fire + new Vector3(Cos(a) * v * .37f, .05f * (1 - v * v) + .010f * Maker.Wave(Cos(a) * v * 5, Sin(a) * v * 5, 6108) + .01f, Sin(a) * v * .37f); }, 24, 6, Vector3.UnitY, (u, v) => new(u, v));
        for (int i = 0; i < 9; i++) { float a = i * 2.4f, d = .03f + .018f * i; m.Stone(Looks.Ember, Fire + new Vector3(Cos(a) * d, .062f, Sin(a) * d), new(.060f, .038f, .050f), a, .8f, null, 8); } foreach (float a in (float[])[.4f, 2.3f]) m.Log(Looks.Dark, Fire + new Vector3(Cos(a) * .32f, .10f, Sin(a) * .32f), Fire - new Vector3(Cos(a) * .10f, -.10f, Sin(a) * .10f), .046f, .038f, default, null, .1f, 8);
        m.Cord(Looks.Rope, .012f, new Vector3(Fire.X, 2.86f, .12f), new Vector3(Fire.X, 1.5f, Fire.Z + .04f), new Vector3(Fire.X, F + .80f, Fire.Z)); m.Log(Looks.Smoked, new(Fire.X, F + .86f, Fire.Z), new(Fire.X + .02f, F + 1.45f, Fire.Z), .024f, .020f, default, null, .05f, 7); Put(m, Fire + new Vector3(0, .50f, 0), .6f, q => Kettle(q, .155f));
        // Ten capes on two poles, and on each a tag. They hang close, and in the light of the embers they look like people who wait.
        foreach (int s in (int[])[-1, 1])
        {
            m.Log(Looks.Cane, new(s * 1.56f, F + 1.94f, -2.0f), new(s * 1.56f, F + 1.97f, 2.35f), .030f, .026f, default, new(1.2f, 1.0f, .8f), .04f, 7); int n = s < 0 ? 6 : 4; for (int i = 0; i < n; i++)
            {
                int k = (s < 0 ? 0 : 6) + i; float z = -1.62f + i * (s < 0 ? .70f : .62f); var at = new Vector3(s * 1.56f, F + 1.92f - 1.08f * Big, z); Put(m, at, -s * PI / 2 + .25f * (Dice(k, 16) - .5f), q => Mino(q, k), .03f * (Dice(k, 17) - .5f), 0, Big); Tag(m, at + new Vector3(-s * .27f, .80f, 0), s, k);
            }
        }
        // The straw in which they plaited, heaped up at the back wall. In the middle it has been pressed down by somebody who sleeps curled up.
        m.Sheet(Looks.Straw, (u, v) => { float x = (u - .5f) * 2.3f, z = (v - .5f) * 1.5f, e = Max(0, 1 - Pow(Abs(u * 2 - 1), 3)) * Max(0, 1 - Pow(Abs(v * 2 - 1), 4)), hole = Exp(-Pow((x - .25f) / .58f, 2) - Pow((z - .18f) / .36f, 2)); return Straw + new Vector3(x - .05f, .03f + .42f * Sqrt(e) * (1 - .74f * hole) + .045f * Dice((int)(u * 60) * 41 + (int)(v * 40), 18) * e, z); }, 60, 40, Vector3.UnitY, (u, v) => new(u * 2.3f, v * 1.5f), (u, v) => { float x = (u - .5f) * 2.3f, z = (v - .5f) * 1.5f, hole = Exp(-Pow((x - .25f) / .50f, 2) - Pow((z - .18f) / .31f, 2)); return new(new Vector3(1.75f, 1.45f, .92f) * (.62f + .6f * Dice((int)(u * 60) * 43 + (int)(v * 40), 19)) * (1 - .55f * hole), 1); });
        for (int i = 0; i < 260; i++) { float a = Dice(i, 20) * Tau, r = Sqrt(Dice(i, 21)), x = -.05f + Cos(a) * r * 1.20f, z = Sin(a) * r * .80f; float e = Max(0, 1 - Pow(Abs(x) / 1.15f, 3)) * Max(0, 1 - Pow(Abs(z) / .75f, 4)), hole = Exp(-Pow((x - .20f) / .58f, 2) - Pow((z - .18f) / .36f, 2)); if (hole > .36f) continue; var p = Straw + new Vector3(x, .05f + .42f * Sqrt(e) * (1 - .74f * hole), z); float b = Dice(i, 22) * Tau, l = .16f + .18f * Dice(i, 23); m.Stalk(Looks.Straw, p, p + new Vector3(Cos(b) * l, .03f + .07f * Dice(i, 24), Sin(b) * l), .020f, Vector3.One * (1.1f + .8f * Dice(i, 25))); }
        // A piece of blue cloth in it still has the shape of a shoulder and of two knees.
        m.Sheet(Looks.Hemp, (u, v) => { float x = (u - .5f) * .92f, z = (v - .5f) * .50f, e = Max(Abs(u * 2 - 1), Abs(v * 2 - 1)); return Straw + new Vector3(.20f + x + .03f * Maker.Wave(u * 4, v * 3, 6120), .165f + .17f * e * e * e + .06f * Exp(-Pow((x + .22f) / .12f, 2) - Pow((z + .04f) / .12f, 2)) + .035f * Maker.Wave(u * 7, v * 5, 6121), .18f + z + .03f * Maker.Wave(u * 3, v * 6, 6122)); }, 26, 18, Vector3.UnitY, (u, v) => new(u * .9f, v * .5f), (u, v) => new((v > .86f || u > .62f && v < .45f ? new Vector3(.95f, .85f, .62f) : new Vector3(.20f, .34f, .66f)) * (.85f + .25f * Maker.Wave(u * 8, v * 8, 6123)), 1));
        // What the seller left: the block for beating straw, the mallet, a half made cape on the frame, and a stool.
        Put(m, new(1.02f, F, -1.05f), .4f, q => { q.Log(Looks.Cedar, default, new(0, .30f, 0), .17f, .16f, default, new(1.2f, 1.0f, .78f), .05f, 14); q.Log(Looks.Hinoki, new(-.10f, .36f, .02f), new(.14f, .36f, .05f), .065f, .062f, default, new(.9f, .75f, .58f), .03f, 10); q.Log(Looks.Hinoki, new(.14f, .36f, .05f), new(.40f, .35f, .08f), .018f, .016f, default, null, .03f, 7); }); Put(m, new(-.85f, F, .55f), .3f, Seat); Put(m, new(-.90f, F, -1.15f), 0, q => Firewood(q, .72f, .36f, .34f));
        // By the embers a bowl that is far too small for whoever plaited all this, and a pair of sandals set to dry.
        Put(m, Fire + new Vector3(.62f, 0, .34f), .2f, q => Bowl(q, Looks.Red, .050f, .045f)); foreach (int s in (int[])[-1, 1]) { int e = s; Put(m, Fire + new Vector3(.58f + e * .045f, .005f, -.18f), PI / 2 + .1f * e, q => Sandal(q, .145f)); }
    }
    /// <summary>A cape on its stick, with a collar of cloth in the colour of whoever ordered it.</summary>
    private static void Mino(Maker q, int k)
    {
        Cape(q); var dye = ((Vector3[])[new(.16f, .30f, .62f), new(1.9f, .95f, .18f), new(.26f, .62f, .50f), new(2.1f, 2.0f, 1.75f), new(.52f, .26f, .50f)])[k % 5]; q.Tube(Looks.Hemp, [new(-.185f, .965f, -.01f), new(-.155f, .95f, .12f), new(-.06f, .905f, .195f), new(.06f, .905f, .195f), new(.155f, .95f, .12f), new(.185f, .965f, -.01f)], _ => .036f, dye, 8, null, k, true);
        q.Log(Looks.Cane, new(-.30f, .985f, .02f), new(.30f, .985f, .02f), .013f, .012f, default, new(1.5f, 1.2f, .8f), .02f, 6); foreach (int s in (int[])[-1, 1]) q.Tube(Looks.Hemp, [new(s * .05f, .89f, .20f), new(s * .065f, .74f, .245f), new(s * .05f, .62f, .265f)], t => .014f - .004f * t, dye * 1.15f, 6);
    }
    private const float Big = 1.14f;
    /// <summary>A strip of paper with a price: one stroke more on each, and the last has a red field on it.</summary>
    private static void Tag(Maker m, Vector3 at, int s, int k)
    {
        float turn = .12f * (Dice(k, 26) - .5f); Vector3 P(float z, float y, float off) => at + new Vector3(-s * (off + .012f), y, z + y * turn); m.Sheet(Looks.Sheet, (u, v) => P((u - .5f) * .125f, -v * .32f, .006f * Sin(v * 5)), 2, 6, new(-s, 0, 0), (u, v) => new(u * .1f, v * .3f), (_, _) => new(1.75f, 1.65f, 1.40f, 1)); m.Cord(Looks.Rope, .003f, P(0, .10f, -.04f), P(0, 0, 0));
        for (int i = 0; i <= Min(k, 6); i++) m.Box(Looks.Dark, new(.002f, .012f, .080f - .012f * (i % 2)), P(.004f * (i % 2), -.045f - i * .036f, .005f), null, .0003f);
    }

    /// <summary>The room as boxes, for the light that bounces.</summary>
    private static IEnumerable<(Vector3 At, Vector3 Size, float Pitch, Vector3 Color)> Boxes()
    {
        Vector3 wood = new(.13f, .085f, .055f), earth = new(.14f, .11f, .085f), straw = new(.13f, .095f, .055f), snow = new(.5f, .52f, .56f); const float t = .08f;
        (Vector3, Vector3, float, Vector3) Box(float x0, float x1, float y0, float y1, float z0, float z1, Vector3 c) => (new((x0 + x1) / 2, (y0 + y1) / 2, (z0 + z1) / 2), new(x1 - x0, y1 - y0, z1 - z0), 0, c);
        yield return Box(-12, 12, -.6f, 0, -12, 12, snow); yield return Box(-3, 3, -.2f, F, -D, D, earth); yield return Box(-3, 3, F, 5, -D - t, -D + t, wood); yield return Box(-3, Pane.X0, F, 5, D - t, D + t, wood); yield return Box(Pane.X0, Pane.X1, F, Pane.Y0, D - t, D + t, wood); yield return Box(Pane.X0, Pane.X1, Pane.Y1, 5, D - t, D + t, wood); yield return Box(Pane.X1, Door - Half, F, 5, D - t, D + t, wood); yield return Box(Door + Half, 3, F, 5, D - t, D + t, wood); yield return Box(Door - Half, Door + Half, Lintel, 5, D - t, D + t, wood);
        // The slopes as steps of six boxes each.
        for (int i = 0; i < 6; i++) { float y = i * .9f, x = At(y + .45f); foreach (int s in (int[])[-1, 1]) yield return Box(s > 0 ? x : -x - .5f, s > 0 ? x + .5f : -x, y, y + .9f, -D - Out, D + Out, straw); }
    }

    // ---------------------------------------------------------------- what moves, and the snow

    private static readonly House Leaf = new("capes-door", (m, _, _) => { for (int i = 0; i < 4; i++) { float x = -Half + (i + .5f) * .25f; m.Timber(Board, new(x, .02f, 0), new(x, 1.88f, 0), .245f, .032f, Vector3.UnitX, new Vector3(1.7f, 1.45f, 1.2f) * (.75f + .35f * Dice(i, 27)), .004f); } foreach (float y in (float[])[.28f, 1.0f, 1.62f]) foreach (int s in (int[])[-1, 1]) m.Timber(Looks.Smoked, new(-Half, y, s * .024f), new(Half, y, s * .024f), .09f, .022f, Vector3.UnitY, null, .003f); m.Box(Looks.Dark, new(.035f, .16f, .060f), new Vector3(-Half + .12f, 1.12f, 0)); }, 1.3f),
        Hung = new("capes-loose", (m, _, _) => { Mino(m, 10); m.Cord(Looks.Hemp, .008f, new Vector3(0, 1.08f, .02f), new Vector3(.05f, .98f, .16f), new Vector3(.03f, .78f, .20f)); }, 1) { Casts = 1 }, Laid = new("capes-laid", (m, _, _) => Put(m, default, 0, q => Mino(q, 10), -PI / 2 + .12f), 1) { Casts = 1 },
        Nuts = new("capes-nuts", (m, _, _) => { m.Sheet(Looks.Leafy, (u, v) => { float a = u * Tau, r = v * (.11f + .03f * Cos(a * 2)); return new(Cos(a) * r, .008f + .02f * v * v, Sin(a) * r); }, 16, 4, Vector3.UnitY, (u, v) => new(u, v), (_, _) => new(9, 4.5f, 1.5f, 1)); for (int i = 0; i < 3; i++) m.Stone(Looks.Black, new(.040f * Cos(i * 2.1f), .035f, .040f * Sin(i * 2.1f)), new(.058f, .046f, .050f), i, .1f, new(5.5f, 2.6f, 1.1f), 12); }, .3f) { Casts = 1 };
    private static House Paper(string id, Look look) => new(id, (m, _, _) => m.Flat(look, new(Pane.X0, Pane.Y0, D + .012f), new(Pane.X1 - Pane.X0, 0, 0), new(0, Pane.Y1 - Pane.Y0, 0), Vector3.UnitZ, null, 4, 3), 1) { Throws = false };
    private static readonly House Lit = Paper("capes-lit", Looks.Lit), Dull = Paper("capes-pane", Looks.Pane);

    /// <summary>Snow on both slopes, from where it has slid down at the foot to where the smoke of the fire has melted it, a drift on each side of the house, and the way that feet have trodden from the road.</summary>
    private static readonly Lazy<(Mesh Load, Mesh Ground)> White = new(() =>
    {
        var turn = Home.Place * Matrix4x4.CreateTranslation(-Home.Place.Translation); var load = new Snow { At = turn }; float ground = Ground.On(Home.At).Y;
        float Full(int s, float u, float v) { float foot = .20f + .15f * Maker.Wave(u * 3.1f + s * 7, .5f, 6109) + .05f * Maker.Wave(u * 11, 2.5f, 6109), warm = .97f - .20f * Exp(-Pow((u - .92f) / .16f, 2)) + .03f * Maker.Wave(u * 9, 1.5f, 6109); return Math.Clamp((v - foot) * 9, 0, 1) * Math.Clamp((warm - v) * 14, 0, 1) * Min(1, Min(u, 1 - u) * 18); }
        foreach (int s in (int[])[-1, 1]) load.Sheet(54, 46, (u, v) => { float q = Full(s, u, v); return Slope(s, u, v, 0) + new Vector3(s * .87f, .49f, 0) * (-.05f + .30f * Sqrt(q) * (1.25f - .5f * v)); }, (u, v) => new(1 - Math.Clamp(Full(s, u, v) * 4, 0, 1), 0, 0, 1), (u, v) => Full(s, u, v) < .03f, p => p - Vector3.TransformNormal(new(s * .87f, .49f, 0), turn));
        load.Load(-.52f, .52f, -D - Out - .1f, D + Out + .1f, (x, _) => R + .13f - x * x * .9f, .20f, 6110); load.Cap(Post + new Vector3(.01f, 1.92f, 0), .30f, .15f, 6111);
        float G(float x, float z) { var p = Home.On(x, 0, z); return Ground.Height(p.X, p.Z) - ground; }
        var floor = new Snow { At = turn }; foreach (int s in (int[])[-1, 1]) floor.Load(s > 0 ? W - .12f : -W - 1.7f, s > 0 ? W + 1.7f : -W + .12f, -D - Out - .9f, D + Out + .5f, (x, z) => G(x, z) - .06f, .85f, 6112 + (uint)s, (x, _) => Exp(-Pow((Abs(x) - W - .55f) / .75f, 2)), .9f); floor.Load(-2.9f, 2.9f, -D - 2.1f, -D - .12f, (x, z) => G(x, z) - .06f, .70f, 6115, null, .8f);
        // The way: pressed in the middle, heaped at its edges, and on it bare feet that are not as long as a hand.
        const float from = D + 1.05f, to = 10.2f; floor.Sheet(40, 150, (u, v) =>
        {
            float z = float.Lerp(from, to, v), off = (u - .5f) * 2.1f, x = Way(z) + off, ends = Min(1, Min(v, 1 - v) * 9), a = Abs(off), bank = .075f * Exp(-Pow((a - .68f) / .17f, 2)) * (1 + .5f * Maker.Wave(z * 2.1f, off > 0 ? 3 : 8, 6113)), foot = Step(off, z); return new(x, G(x, z) + (-.05f + (a < 1.02f ? .145f : 0) + bank + .012f * Maker.Wave(x * 4, z * 4, 6114) - .060f * foot) * ends - .06f * (1 - ends), z);
        }, (u, v) => { float z = float.Lerp(from, to, v), off = (u - .5f) * 2.1f; return new(0, .9f * Exp(-Pow(off / .48f, 4)), Step(off, z), 1); });
        return (load.Done(.5f), floor.Done(.6f, true));
    });
    private static float Step(float off, float z) { float k = z / .30f, n = Floor(k); int s = (int)n % 2 == 0 ? 1 : -1; float dx = (off - s * .075f + .03f * (Dice((int)n, 28) - .5f)) / .048f, dz = (k - n - .5f) * .30f / .095f; return Math.Clamp(1.4f - dx * dx - dz * dz, 0, 1); }

    public static IEnumerable<Action> Parts() { foreach (var one in (House[])[Home.House, Leaf, Hung, Laid, Nuts, Lit, Dull]) yield return () => { while (one.Ahead()) { } }; yield return () => _ = White.Value; }
    private static float _slid = -1, _time; private static ParticleEmitter? _smoke;
    public static void Draw(Canvas canvas, ProjectGame w)
    {
        float far = Vector3.Distance(canvas.Eye, Home.On(0, 0, 0)); if (far > 240) { _slid = -1; return; } var at = Home.Place; var (load, ground) = White.Value; var lies = Matrix4x4.CreateTranslation(at.Translation);
        void Add(Mesh mesh, string id) => canvas.Scene.Batches.Add(new(mesh, [new(lies, Vector4.One)]) { StaticTransforms = true, Id = id, Passes = RenderPass.Color, Layers = Shades.Fine }); if (canvas.Sees(at.Translation + new Vector3(0, 2.5f, 0), 9, 240)) { Add(load, "capes-snow"); Add(ground, "capes-ground"); }
        // A fire burns behind the paper, and by night one sees that from the first bend of the road.
        bool dark = w.Hour is > 16.6f or < 7.2f; (dark ? Lit : Dull).Draw(canvas, at, RenderPass.Color, light: dark ? Homestead.Glow(canvas) * .8f : 1); _smoke ??= new(EffectLibrary.Smoke(.40f, .34f).Layers[0].Effect, 73, Home.On(0, 5.0f, D + .3f), 0); _smoke.Advance(canvas.Time); _smoke.Draw(canvas.Scene); if (far > 60) return;
        // What falls out through the gap of the door onto the snow.
        if (dark) canvas.Lights.Add(LocalLight.Point(H(new(Door - .1f, F + 1.0f, D + .30f)), new Vector3(1, .50f, .20f) * (.20f * Homestead.Glow(canvas) * (1 + .06f * Sin(canvas.Time * 8.3f))), 6, false) with { Scatter = .3f, Falloff = 1.3f });
        float step = Math.Clamp(canvas.Time - _time, 0, .1f), goal = Open(w) ? 1 : .48f; _time = canvas.Time; _slid = _slid < 0 ? goal : _slid < goal ? Min(goal, _slid + step * 1.9f) : Max(goal, _slid - step * 1.9f); Leaf.Draw(canvas, Matrix4x4.CreateTranslation(Door + _slid * .98f, F, D - .10f) * at, moves: true); string state = State(w);
        if (far > 16) return; var wind = .03f * Sin(canvas.Time * .9f); if (state == "") Hung.Draw(canvas, Matrix4x4.CreateScale(Big) * Matrix4x4.CreateTranslation(0, -1.08f * Big, 0) * Matrix4x4.CreateRotationX(wind) * Matrix4x4.CreateRotationY(-PI / 2 - .35f) * Matrix4x4.CreateTranslation(Loose) * at, moves: true);
        else if (state == "given") Laid.Draw(canvas, Matrix4x4.CreateScale(1.05f) * Matrix4x4.CreateRotationY(PI / 2) * Matrix4x4.CreateTranslation(Straw + new Vector3(.12f, .36f, .18f)) * at); else if (state == "gone" && w.Fact("capes.nuts") == "") Nuts.Draw(canvas, Matrix4x4.CreateTranslation(Straw + new Vector3(.20f, .225f, .20f)) * at);
    }
}
