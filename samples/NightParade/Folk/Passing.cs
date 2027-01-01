using System.Numerics;
using Mantis.Rendering;
using MantisProject.Hounds;
using MantisProject.Homes;
using static System.MathF;
using static MantisProject.Homes.Things;

namespace MantisProject.Folk;

/// <summary>
/// Six more on the roads, of whom one knows nothing but what they carry. They have no errand with the hunter, and still one sees on them what the hunter has done last: as long as nothing has been done they go to the edge of the road and look down.
/// Whoever has killed is bowed to, whoever has bound something is given a wide berth because of the scroll, and whoever has settled something has a hand raised to him from afar. Two of them are still out when it gets dark, and carry a light.
/// </summary>
internal static partial class Travellers
{
    // Made when All is made, and not before: the gate must be known by then.
    private static Goer[] Passing =>
    [
        new("woodman", "the man with the firewood", [1, 2], "den", "monastery", 9.2f, 1.05f, [("lanterns", .2f)]) { Round = true, Late = .4f, End = Gate, Plain = true },
        new("palmer", "the pilgrim", [-5], "yunomori", "momiji", 11.6f, 1.2f, [], true) { Late = .4f, Plain = true },
        new("goatgirl", "the girl with the goat", [4], "momiji", "foxgate", 9.2f, .85f, []) { Round = true, Late = .4f, Plain = true },
        new("oilman", "the oil seller", [-7], "tokowa", "amagaura", 7.4f, 1.3f, []) { Round = true, Late = .4f, Hurries = 17.5f, Plain = true },
        new("midwife", "the midwife", [4], "momiji", "salt", 16.4f, 1.45f, []) { Late = .3f, Plain = true },
        new("burner", "the charcoal man", [9, 10], "tokowa", "castle", 7.5f, 1.0f, [], true) { Late = .4f, Plain = true },
    ];
    private static bool Dark(ProjectGame? w) => w != null && w.Hour is > 17 or < 6.2f;
    private static bool Lights(string id) => id is "midwife" or "palmer";

    // ---------------------------------------------------------------- what the hunter has done last

    /// <summary>How the last great contract has ended, and "" as long as there is none. The fact "roads.ends" keeps which have been counted, so that the last one is known.</summary>
    private static string Last(ProjectGame w) => w.Fact("roads.last") is { Length: > 0 } last ? last[(last.IndexOf(':') + 1)..] : "";
    /// <summary>What one of them says. What the hunter has done last comes first, from whoever is met first, and nobody repeats it.</summary>
    private static string Word(ProjectGame w, string id)
    {
        string last = w.Fact("roads.last"), own = "told.road"; if (last == "") { if (w.Facts.TryAdd(own, "none")) return Words.Of("passing.none"); }
        else if (w.Fact(own) != last) { w.Facts[own] = last; string key = "passing." + last.Replace(':', '.'); if (Words.Knows(key)) return Words.Of(key); }
        if (id == "burner" && w.Fact("said.burner") != "" && w.Fact("castle.end") == "thaw") return Words.Of("burner.thaw"); return Words.Next(w, id);
    }
    private static void Learns(ProjectGame w)
    {
        if (w.Tick % 90 != 7) return; string known = w.Fact("roads.ends"); foreach (var (hunt, _, _, how) in Tale.Leaves.Ended(w)) if (!known.Split(' ').Contains(hunt)) { known = (known + " " + hunt).Trim(); w.Facts["roads.ends"] = known; w.Facts["roads.last"] = hunt + ":" + how; }
    }
    /// <summary>How far to the edge somebody goes when the hunter comes near.</summary>
    private static float Berth(ProjectGame w, Walker a, float near) => a.Way.Plain && near < 13 ? Last(w) switch { "" => 1.0f, "bound" => 1.5f, _ => 0 } : 0;
    private static void Passes(ProjectGame w, Walker a, float near)
    {
        string how = Last(w); var to = Exact.Flat(w.Hunter.Feet - a.Feet); bool before = Exact.Dot(Exact.Unit(to), a.Ahead) > .2f; if (a.Way.Id == "goatgirl") Leads(w, a); if (near > 30) a.Met = 0; if (a.Met > 0) a.Met++;
        if (a.Met == 0 && !a.Sits && before && near < (how == "settled" ? 11 : how == "bound" ? 7 : 5.5f)) { a.Met = 1; if (how == "killed") (a.Stops, a.Looks) = (200, true); }
    }
    /// <summary>The goat goes where she goes, one and a half metres behind her. Now and then it finds something at the edge of the road, and then she waits. Nobody leads anybody there.</summary>
    private static void Leads(ProjectGame w, Walker a)
    {
        var side = Exact.Scale(Exact.Right(a.Ahead), a.Aside >= 0 ? .55f : -.55f); var place = a.Feet - Exact.Scale(a.Ahead, 1.35f) + side; if (a.Goat == null) { a.Goat = new(Kin.Goat, 3); a.Goat.Place(Ground.On(place), a.Ahead); }
        var goat = a.Goat; if (Exact.Far(goat.Feet, a.Feet) > 6) goat.Place(Ground.On(place), a.Ahead); goat.Begin(); int turn = w.Tick % 1500; if (turn == 0) a.Eats = 430; if (a.Eats > 0) a.Eats--; bool eats = a.Eats > 0; float far = Exact.Far(goat.Feet, a.Feet);
        goat.Graze = Exact.Mix(goat.Graze, eats && goat.Pace < .1f ? 1 : 0, .04f); goat.Watch = !eats && Exact.Far(goat.Feet, w.Hunter.Feet) < 6 ? w.Hunter.Eyes : null;
        if (eats) { if (a.Eats > 400) goat.Walk(Ground.On(place + side), .8f); else goat.Halt(); if (far > 1.9f) a.Stops = Math.Max(a.Stops, 12); } else if (a.Pace > .05f || far > 2.1f) goat.Walk(Ground.On(place), Math.Clamp(a.Pace + (far - 1.45f) * 1.1f, .25f, 2.2f)); else goat.Halt(); goat.Settle(w, false);
    }
    /// <summary>A hand that goes up and comes down again, or a back that bends. Both begin slowly.</summary>
    private static float Ease(float t, float up, float stays, float down) { float s = t < up ? t / up : t < up + stays ? 1 : 1 - (t - up - stays) / down; s = Math.Clamp(s, 0, 1); return s * s * (3 - 2 * s); }

    // ---------------------------------------------------------------- what they carry

    private static readonly House Wood = new("road-wood", (m, _, _) =>
    {
        Frame(m); Bands(m, Looks.Hemp, 1.20f, .90f, -.175f, .023f); int k = 0;
        // Split wood, laid across the frame in rows. No two pieces are equally long, and the heap is higher than his head.
        for (int row = 0; row < 11; row++) for (int i = 0; i < 5; i++, k++)
            {
                float half = .29f + .05f * Maker.Dice(k, 9411), x = .035f * (Maker.Dice(k, 9412) - .5f), y = .800f + row * .072f, z = -.235f - i * .068f - .02f * (row % 2), tip = .05f * (Maker.Dice(k, 9413) - .5f); var tone = Vector3.Lerp(new(.62f, .42f, .27f), new(1.25f, .95f, .62f), Maker.Dice(k, 9414));
                m.Timber(Looks.Cedar, new(x - half, y - tip, z), new(x + half, y + tip, z + tip), .066f + .012f * Maker.Dice(k, 9415), .058f, Vector3.UnitY, tone, .004f);
            }
        foreach (int s in (int[])[-1, 1]) m.Tube(Looks.Rope, [new(s * .15f, .76f, -.20f), new(s * .15f, 1.10f, -.185f), new(s * .15f, 1.60f, -.20f), new(s * .15f, 1.625f, -.37f), new(s * .15f, 1.60f, -.56f), new(s * .15f, 1.10f, -.585f), new(s * .15f, .76f, -.56f)], _ => .010f, new(.95f, .80f, .55f), 5);
    }, 1.1f) { Plain = 18 };
    private static readonly House Coal = new("road-coal", (m, _, _) =>
    {
        // A tall basket with charcoal in it, and a skin over the shoulders against the soot.
        Bands(m, Looks.Hemp, 1.20f, .90f, -.175f, .023f); var at = new Vector3(0, .70f, -.37f);
        m.Sheet(Looks.Cane, (u, v) => { float a = u * Tau, r = .155f + .065f * v + .005f * Sin(a * 14 + (int)(v * 12) * PI); return at + new Vector3(Cos(a) * r, .58f * v, Sin(a) * r * .88f); }, m.Coarse ? 12 : 42, m.Coarse ? 4 : 24, Vector3.UnitY, (u, v) => new(u * 1.6f, v * .9f), (u, v) => new(new Vector3(.92f, .68f, .42f) * (.72f + .30f * Sin(v * 75) * Sin(u * Tau * 14)), 1)); m.Tube(Looks.Cane, [.. Enumerable.Range(0, 17).Select(i => at + new Vector3(Cos(i * Tau / 16) * .223f, .58f, Sin(i * Tau / 16) * .196f))], _ => .013f, new(1.0f, .74f, .46f), 6);
        for (int i = 0; i < 26; i++) { float a = i * 2.4f, r = .19f * Sqrt((i + .5f) / 26); m.Log(Looks.Black, at + new Vector3(Cos(a) * r, .48f, Sin(a) * r * .88f), at + new Vector3(Cos(a) * r * 1.1f + .03f * Sin(i), .66f + .09f * (1 - r / .19f) + .03f * Sin(i * 1.7f), Sin(a) * r), .024f, .021f, default, new(1.1f, 1.05f, 1.2f), .05f, 6); }
    }, 1.1f) { Plain = 18 };
    private static readonly House Tubs = new("road-oil-pole", (m, _, _) => m.Bamboo(Looks.Bamboo, new(-.117f, 1.085f, .84f), new(-.140f, 1.425f, -.88f), .020f, null, 12), 1.2f) { Plain = 18 };
    /// <summary>One tub with its lid, a ladle on it, and the three ropes that it hangs on. Its middle is where the ropes meet.</summary>
    private static readonly House Tub = new("road-oil-tub", (m, _, _) =>
    {
        m.Turned(Looks.Hinoki, new(0, -.80f, 0), [new(.120f, 0), new(.128f, .002f), new(.155f, .300f), new(.145f, .300f), new(.143f, .285f), new(0, .285f)], new(1.15f, .74f, .40f), 22); foreach (float y in (float[])[.05f, .22f]) m.Tube(Looks.Cane, [.. Enumerable.Range(0, 17).Select(i => new Vector3(Cos(i * Tau / 16) * (.132f + y * .09f), -.80f + y, Sin(i * Tau / 16) * (.132f + y * .09f)))], _ => .008f, new(.55f, .40f, .22f), 5);
        m.Turned(Looks.Cedar, new(0, -.505f, 0), [new(0, .030f), new(.150f, .028f), new(.153f, .014f), new(.150f, 0), new(0, 0)], new(.80f, .50f, .28f), 20); m.Log(Looks.Cedar, new(-.13f, -.470f, 0), new(.13f, -.470f, 0), .012f, .012f, default, new(.6f, .4f, .25f), .01f, 6);
        for (int i = 0; i < 3; i++) { float a = i * Tau / 3; m.Cord(Looks.Rope, .006f, new(0, 0, 0), new(Cos(a) * .148f, -.50f, Sin(a) * .148f), new(Cos(a) * .140f, -.79f, Sin(a) * .140f)); }
    }, .9f) { Plain = 18 };
    /// <summary>A staff taller than a head, with a bell and two rings at its upper end, by which one hears somebody coming. Its foot is the middle.</summary>
    private static readonly House Staff = new("road-staff", (m, _, _) =>
    {
        m.Log(Looks.Hinoki, default, new(.01f, 1.52f, 0), .017f, .014f, new(.008f, 0, .004f), new(.95f, .72f, .48f), .03f, 8); m.Turned(Looks.Brass, new(.01f, 1.50f, 0), [new(0, 0), new(.022f, 0), new(.022f, .05f), new(.012f, .07f), new(0, .075f)], new(1, .8f, .45f), 12);
        m.Tube(Looks.Brass, [.. Enumerable.Range(0, 17).Select(i => new Vector3(.01f + Sin(i * Tau / 16) * .062f, 1.635f - Cos(i * Tau / 16) * .072f, 0))], _ => .0065f, new(1, .8f, .45f), 6); foreach (int s in (int[])[-1, 1]) m.Tube(Looks.Brass, [.. Enumerable.Range(0, 11).Select(i => new Vector3(.01f + s * .058f + Sin(i * Tau / 10) * .026f, 1.605f - .026f + Cos(i * Tau / 10) * .026f, .004f * s))], _ => .004f, new(1, .85f, .5f), 5);
        m.Sheet(Looks.Dyed, (u, v) => new(.01f + Cos(u * Tau) * .019f, 1.36f + .07f * v, Sin(u * Tau) * .019f), 10, 2, Vector3.UnitY, (u, v) => new(u, v));
    }, 1.8f) { Plain = 16 };
    private static readonly House Cloth = Knotted("road-bundle-plum", Looks.Indigo, new(1.25f)), Bundle = Knotted("road-bundle", Looks.Hemp, new(.80f, .50f, .24f));
    private static House Knotted(string id, Look look, Vector3 tint) => new(id, (m, _, _) =>
    {
        // Everything that she needs, in one dyed cloth, with the knot on top.
        m.Sheet(look, (u, v) => { float a = u * Tau, b = v * PI, r = .150f * Sin(b) * (1 + .07f * Sin(a * 4 + 1) * Sin(b)); return new(Cos(a) * r * 1.15f, 1.06f - Cos(b) * .115f, -.235f + Sin(a) * r * .72f); }, m.Coarse ? 10 : 26, m.Coarse ? 5 : 14, Vector3.UnitY, (u, v) => new(u, v * .6f), (u, v) => new(tint * (.85f + .2f * Sin(u * Tau * 4)), 1)); Bands(m, look, 1.20f, .98f, -.175f, .026f);
    }, .8f) { Plain = 18 };

    // ---------------------------------------------------------------- the picture

    private static readonly House Line_ = new("road-goat-rope", (m, _, _) => m.Tube(Looks.Rope, [default, new(0, 0, .5f), new(0, 0, 1)], _ => .0075f, new(1.0f, .82f, .55f), 5), 3);
    private static readonly House Collar = new("road-goat-collar", (m, _, _) => m.Tube(Looks.Rope, [.. Enumerable.Range(0, 17).Select(i => new Vector3(Sin(i * Tau / 16) * .064f, 0, Cos(i * Tau / 16) * .070f))], _ => .0085f, new(1.0f, .82f, .55f), 6), .15f);
    /// <summary>A rope that hangs between a hand and a neck. It is two metres long, and what is not needed sags.</summary>
    private static void Rope(Canvas canvas, Vector3 from, Vector3 to)
    {
        float far = Vector3.Distance(from, to), sag = MathF.Min(.30f * Sqrt(MathF.Max(.02f, 2 - far)), .38f); const int Many = 7; var all = new Instance[Many]; Vector3 At(int i) { float t = i / (float)Many; return Vector3.Lerp(from, to, t) - new Vector3(0, sag * 4 * t * (1 - t), 0); }
        for (int i = 0; i < Many; i++) { Vector3 p = At(i), z = At(i + 1) - p, x = Vector3.Normalize(Vector3.Cross(Vector3.UnitY, z)), y = Vector3.Normalize(Vector3.Cross(z, x)); all[i] = new(new(x.X, x.Y, x.Z, 0, y.X, y.Y, y.Z, 0, z.X, z.Y, z.Z, 0, p.X, p.Y, p.Z, 1), Vector4.One); }
        Line_.Many(canvas, all, "hangs");
    }
    private static House[] Loads(string id) => id switch { "woodman" => [Wood, Way], "burner" => [Coal], "oilman" => [Tubs, Tub], "palmer" => [Staff, Bundle], "midwife" => [Cloth], "goatgirl" => [Line_, Collar], _ => [] };
    private static void Plainly(Canvas canvas, ProjectGame? w, Walker a, Vector3 feet, float off)
    {
        string id = a.Way.Id; string how = w == null ? "" : Last(w); float t = a.Met > 0 ? (a.Met + canvas.Blend) / 60f : 99; bool dark = Dark(w), speaks = w != null && a.Text != "" && w.VoiceTicks > 0 && w.Voice == a.Text;
        float bow = id switch { "woodman" => .22f, "burner" => .14f, "oilman" => .05f, _ => 0 }, bows = how == "killed" ? Ease(t, .8f, 1.0f, 1.2f) * .62f : 0, hand = how == "settled" ? Ease(t, .5f, 1.1f, .7f) : 0; if (a.Sits) bow *= .3f;
        // Whoever does not know what is coming along there looks at the road. Whoever has heard of the scroll looks at it, and not into the face.
        Vector3? look = speaks || a.Looks ? canvas.Eye : off > 11 ? null : how switch { "" => feet + a.Ahead * 1.6f, "bound" => canvas.Eye - new Vector3(0, .75f, 0), _ => canvas.Eye }; if (bows > .2f) look = feet + a.Ahead * 1.2f;
        bool lamp = dark && Lights(id) && !a.Sits; float turn = Atan2(a.Ahead.X, a.Ahead.Z), step = a.S / 1.3f; bool staff = id == "palmer" && !a.Sits; float goes = Sin(step * Tau);
        var grip = new Vector3(-.245f, .985f, .245f + .060f * goes * Math.Clamp(a.Pace, 0, 1)); bool left = id == "oilman" || staff; var does = a.Sits ? Work.None : id switch { "woodman" or "burner" => Work.Straps, "oilman" => Work.Shoulders, _ => Work.None };
        Action<Stance>? stance = a.Sits ? null : s =>
        {
            if (staff) s.Hold(false, grip, new(0, 1, .03f), new(.25f, 0, .95f), 1, new(-.9f, -.6f, -.4f));
            if (hand > 0 && !(lamp && left)) s.Part(hand, q => q.Arm(left, new((left ? 1 : -1) * .30f, 1.50f + .015f * Sin(t * 9), .22f), new(left ? .1f : -.1f, 1, .05f), new(0, .1f, 1), 0, new(left ? .9f : -.9f, -.7f, -.1f)));
        };
        People.Draw(canvas, new(id, feet, a.Ahead, look, a.Sits, speaks ? a.Text : null, w == null ? 0 : (w.Tick - a.Since) / 60f, bow + bows, Speed: a.Pace, Does: does, Lamp: lamp, Idles: false, Stance: staff || hand > 0 ? stance : null));
        if (!People.Has(id)) return; var back = People.Back(id);
        if (a.Sits) { if (Loads(id) is [var load, ..] && id is "woodman" or "burner") load.Draw(canvas, Matrix4x4.CreateTranslation(0, -.66f, .3f) * Matrix4x4.CreateRotationY(turn + .4f) * Matrix4x4.CreateTranslation(Ground.On(feet + Exact.Right(a.Ahead) * .9f))); return; }
        switch (id)
        {
            case "woodman": (a.Back ? Way : Wood).Draw(canvas, back, moves: true); break;
            case "burner": Coal.Draw(canvas, back, moves: true); break;
            case "goatgirl": if (a.Goat is { } goat) { goat.Draw(canvas); Vector3 neck = goat.Collar(canvas.Blend), along = Vector3.Normalize(goat.Ahead * (.55f + goat.Graze) + new Vector3(0, .85f - goat.Graze * .9f, 0)), side = Vector3.Normalize(Vector3.Cross(along, goat.Ahead)), front = Vector3.Cross(side, along); Rope(canvas, People.Tools(id).Right.Translation, neck + front * .062f);
                Collar.Draw(canvas, new(side.X, side.Y, side.Z, 0, along.X, along.Y, along.Z, 0, front.X, front.Y, front.Z, 0, neck.X, neck.Y, neck.Z, 1)); } break;
            case "midwife": Cloth.Draw(canvas, back, moves: true); break;
            case "palmer": Bundle.Draw(canvas, back, moves: true); var fist = People.Tools(id).Right.Translation; Staff.Draw(canvas, Matrix4x4.CreateRotationX(.05f * goes) * Matrix4x4.CreateRotationY(turn) * Matrix4x4.CreateTranslation(fist with { Y = feet.Y + .05f * MathF.Max(0, goes) } - a.Ahead * (.05f * goes)), moves: true); break;
            case "oilman":
                Tubs.Draw(canvas, back, moves: true); for (int k = 0; k < 2; k++)
                {
                    // The tubs swing with every step, each a little later than the other.
                    var end = Vector3.Transform(k == 0 ? new Vector3(-.119f, 1.105f, .78f) : new Vector3(-.139f, 1.395f, -.80f), back); float swing = (.05f * Math.Clamp(a.Pace, 0, 1.3f) + .008f) * Sin(step * Tau * 2 - 1.1f - k * .5f); Tub.Draw(canvas, Matrix4x4.CreateRotationX(swing) * Matrix4x4.CreateRotationY(turn) * Matrix4x4.CreateTranslation(end), moves: true);
                }
                if (dark) Tale.Kawauso.Lamp(canvas, Vector3.Transform(new Vector3(-.119f, .93f, .90f), back)); break;
        }
    }
}
