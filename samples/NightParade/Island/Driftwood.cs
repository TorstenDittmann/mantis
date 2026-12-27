using System.Numerics;
using Mantis.Core;
using Mantis.Rendering;
using MantisProject.Folk;
using MantisProject.Homes;
using static MantisProject.Exact;

namespace MantisProject.Island;

/// <summary>
/// The driftwood shore. A woman sorts what the sea brings, by the ship it came from, and waits for one certain board. Four racks are full and one is empty. She lives under
/// a hull that lies on its rails. Whoever looks under her bed knows more than she says, and may tell her. Then the board burns, or it becomes the door that her house never had.
/// </summary>
internal static class Driftwood
{
    private static readonly Lazy<Vector3> Middle = new(() => Ground.On(Cove.Beach));
    /// <summary>A place on the beach, measured from its middle: X to the east, Z to the land. Without the middle added, as the shapes want it.</summary>
    private static Vector3 G(float x, float z, float up = 0) => new(x, Ground.Height(Cove.Beach.X + x, Cove.Beach.Z + z) - Middle.Value.Y + up, z);
    private static Vector3 W(float x, float z, float up = 0) => Middle.Value + G(x, z, up);
    private static float Dice(int k, uint row = 0) => Maker.Dice(k, 1021 + row);
    private static bool By(ProjectGame w, Vector3 at, float far) => Far(w.Hunter.Feet, at) < far;

    // The house: where it stands and which way its open end looks, which is over the fire and out to sea.
    private const float Hx = 15.5f /* Cove.House */, Hz = 5.5f, Facing = -2.35f, Floor = .22f;
    private static readonly Lazy<Matrix4x4> Home = new(() => Matrix4x4.CreateRotationY(Facing) * Matrix4x4.CreateTranslation(G(Hx, Hz)));
    private static Vector3 In(float x, float y, float z) => Middle.Value + Vector3.Transform(new Vector3(x, y, z), Home.Value);
    private static readonly (float X, float Z, float Turn, string Ship, Vector3 Paint)[] Racks =
    [
        (-17.5f, -1.5f, .55f, "大神丸", new(1.05f, .95f, .84f)), (-10.8f, -5.4f, .28f, "百代丸", new(1.15f, .46f, .36f)), (-3.2f, -7.2f, .05f, "千鳥丸", Vector3.One), (4.4f, -6.8f, -.20f, "八千丸", new(.42f, .60f, .74f)), (11.2f, -4.0f, -.48f, "月丸", new(.34f, .32f, .31f))
    ];
    private const float Fx = 6.6f, Fz = 1.4f;
    /// <summary>Sand, where nothing grows.</summary>
    public static bool Tended(Vector3 p) => Cove.Off(p.X, p.Z) < 36 && Cove.At(p.X, p.Z) > .35f && Cove.Off(p.X, p.Z) < 30 + 7 * MathF.Sin(p.X * .31f) * MathF.Sin(p.Z * .27f + 1) || Far(p, new(Cove.Beach.X + Hx, 0, Cove.Beach.Z + Hz)) < 6.4f;
    /// <summary>Where no tree stands: on the beach, and in front of whoever comes over the edge of the wood.</summary>
    public static bool Open(Vector3 p) => Cove.Off(p.X, p.Z) < 40 && Cove.At(p.X, p.Z) > .35f || p.Z is < -488 and > -560 && MathF.Abs(p.X + 246) < 7 + .10f * (-488 - p.Z);
    private static readonly (Vector3 At, bool Sits, float Toward) Works_ = (new(-7.0f, 0, -2.0f), false, MathF.PI + .2f), Rests = (new(8.0f, 0, 2.7f), true, -2.3f);

    // ---------------------------------------------------------------- what happens

    private static string End(ProjectGame w) => w.Fact("shore.end");
    private static bool Day(ProjectGame w) => w.Hour is > 6.2f and < 17.4f;
    /// <summary>At night she sleeps in her house, and the bed is no longer free.</summary>
    private static bool Asleep(ProjectGame w) => w.Hour is > 22.3f or < 5.4f;
    private static Vector3 Feet(ProjectGame w) => Asleep(w) ? In(-1.18f, .62f, -1.2f) : Day(w) ? W(Works_.At.X, Works_.At.Z) : W(Rests.At.X, Rests.At.Z);
    internal static Vector3? Voice(ProjectGame w, string text) => (text.Contains("says the woman") || text.Contains(" she says")) && !Asleep(w) && By(w, Middle.Value, 40) ? Feet(w) + new Vector3(0, Day(w) ? 1.4f : .80f, 0) : null;
    /// <summary>What she decided is seen only by whoever comes back.</summary>
    public static void Tick(ProjectGame w) { if (w.Tick % 60 == 0 && End(w) is "fire" or "door" && !By(w, Middle.Value, 95)) w.Facts["shore.end"] = End(w) == "fire" ? "burnt" : "hung"; }

    private static Vector3 Rest => W(8.55f, 3.35f, .4f);
    /// <summary>What to do here now, in one plain line, and where. See Steps.</summary>
    internal static (string Do, Vector3 At)? Next(ProjectGame w)
    {
        if (w.Chapter != Chapter.Free) return null; string end = End(w); if (end is "burnt" or "hung") return w.Fact("shore.thanks") == "" ? ("[look] Look into the bowl under the board of the Chidori", Sign(2) - new Vector3(0, .75f, 0)) : null; if (end != "") return null;
        if (Asleep(w)) return ("[look] Sit down on the log and wait for the morning. The woman sleeps", Rest); var face = Feet(w) + new Vector3(0, Day(w) ? 1.4f : .80f, 0); if (w.Fact("shore.talk") == "") return ("[look] Talk to the woman on the shore", face);
        return w.Fact("shore.board") == "" ? ("[look] Look under the bed in her house", In(-.80f, .30f, -.70f)) : ("[look] Tell the woman what you found, or that her house has no door", face);
    }
    public static IEnumerable<Handle> Handles(ProjectGame w)
    {
        if (!By(w, Middle.Value, 40)) yield break; string end = End(w), talk = w.Fact("shore.talk"); if (end == "" && Asleep(w) && By(w, Rest, 3.5f)) yield return Steps.Morning("shore.morning", Rest, "The wood knocks together all night. In the grey light she comes out and counts what has come in.");
        for (int i = 0; i < Racks.Length; i++)
        {
            var (x, z, turn, _, _) = Racks[i]; var sign = Sign(i); if (!By(w, sign, 4) || w.Fact("shore.read." + i) != "" || i == 2 && end is "burnt" or "hung") continue; int k = i;
            yield return new("shore.read." + i, sign, "Read the board", g =>
            {
                g.Facts["shore.read." + k] = "1"; g.Cue("rub", sign, .3f); g.Tell(k switch { 0 => "“Ogami Maru.” Cedar from the south, all of one tree. The last board is dated nine winters ago.", 1 => "“Momoyo Maru.” Whatever was red on her is still red.", 2 => "“Chidori Maru.” The rack is empty. The sand in front of it is swept.", 3 => "“Yachi Maru.” Between the boards stick the ship's spoons, eleven of them.", _ => "“Tsuki Maru.” Tarred, and heavy, and black." }, 300);
            }) { Reach = 2.9f };
        }
        if (!Asleep(w) && Feet(w) is var her && By(w, her, 3))
        {
            var face = her + new Vector3(0, Day(w) ? 1.4f : .80f, 0); bool seen = w.Fact("shore.board") != "";
            if (end == "" && seen)
            {
                yield return new("shore.say.fire", face + Aside(w, her, -.42f), "“The Chidori has come in.”", g => { g.Facts["shore.end"] = "fire"; g.Cue("cloth", her, .6f); g.Speak("She goes in and comes back with the board. She did not have to look for it. “It is dry enough,” she says.", 420); }) { Reach = 2.9f };
                yield return new("shore.say.door", face + Aside(w, her, .42f), "“Your house has no door.”", g => { g.Facts["shore.end"] = "door"; g.Cue("rub", her, .5f); g.Speak("“For whom should I close it?” she says. Then she measures the opening with her arms, and for the first time she looks at the empty rack as if it were wood.", 460); }) { Reach = 2.9f };
            }
            else yield return new("shore.talk", face, "Talk to the woman", g =>
            {
                int n = talk == "" ? 0 : talk == "1" ? 1 : 2; if (end == "") g.Facts["shore.talk"] = Math.Min(2, n + 1).ToString();
                g.Speak(end switch { "fire" => "“It burns like any other,” she says.", "door" => "“Four hinges,” says the woman. “I have hinges from nine ships.”", "burnt" => "“Tomorrow I will take the rack down too,” she says. “There is always something else coming in.”", "hung" => "“It sticks when it rains,” says the woman. “I like that. One has to want to go out.”",
                    _ => n switch { 0 => "“By the wood, never by the paint,” says the woman. “Every ship gets a rack of her own. Then nobody lies with strangers.”", 1 => "“I wait for one board,” she says. “When it comes I will know that she is down. Until then she is late.”", _ => "“Nineteen years,” she says. “The wind is not always right.”" } }, 340);
            }) { Reach = 2.9f };
        }
        if (end == "" && w.Fact("shore.board") == "" && !Asleep(w) && In(-.80f, .30f, -.70f) is var bed && By(w, bed, 3)) yield return new("shore.board", bed, "Look under the bed", g => { g.Facts["shore.board"] = "1"; g.Cue("wood", bed, .5f); g.Tell("A board, wrapped in a child's coat. “Chidori Maru.” At one end the wood is worn smooth, as wide as a hand.", 400); }) { Reach = 2.7f };
        if (end is "burnt" or "hung" && w.Fact("shore.thanks") == "" && Sign(2) is var last && By(w, last, 4)) yield return new("shore.thanks", last - new Vector3(0, .75f, 0), "Look into the bowl", g => { g.Facts["shore.thanks"] = "1"; g.Charms++; g.Cue("paper", last, .8f); g.Tell(end == "burnt" ? "Six ship's nails, black from the fire, and a charm folded out of sailcloth." : "Six ship's nails that she did not need, and a charm folded out of sailcloth.", 320); }) { Reach = 3.2f };
    }
    private static Vector3 Aside(ProjectGame w, Vector3 at, float by) { var to = Unit(Flat(at - w.Hunter.Feet)); return new(-to.Z * by, 0, to.X * by); }
    private static Vector3 Sign(int i) { var (x, z, turn, _, _) = Racks[i]; var (s, c) = SinCos(turn); return W(x - 1.95f * c + .75f * s, z + 1.95f * s + .75f * c, 1.18f); }

    public static void Solids(Plan plan)
    {
        var clear = new Vector4(1, 1, 1, 0); void Box(float x, float z, Vector3 size) { var p = In(x, 0, z); plan.Box(Ground.On(p), size, Facing, clear); }
        foreach (int s in (int[])[-1, 1]) { Box(s * 2.15f, 1.6f, new(.34f, 2.2f, 5.4f)); Box(s * 1.75f, -2.2f, new(.40f, 2.2f, 2.4f)); Box(s * 1.45f, 4.25f, new(1.60f, 2.6f, .22f)); } Box(0, -3.7f, new(2.8f, 2.0f, .6f)); Box(-1.25f, -1.1f, new(1.0f, .5f, 2.0f)); Box(1.45f, -.4f, new(.5f, 1.4f, 2.2f));
        foreach (var (x, z, turn, _, _) in Racks) plan.Box(W(x, z), new(3.3f, 1.7f, .7f), turn, clear); for (int i = 0; i < Racks.Length; i++) plan.Post(Ground.On(Sign(i)), .07f, 1.6f);
        plan.Post(W(Mast.X, Mast.Y), .22f, 7); plan.Post(W(Fx, Fz), .55f, .5f); plan.Box(W(8.55f, 3.35f), new(1.9f, .45f, .5f), Rests.Toward, clear); for (int i = 0; i < 7; i++) { var p = Rib(i); plan.Post(Ground.On(p + new Vector3(Cx, 0, Cz)), .3f, 2); }
    }

    // ---------------------------------------------------------------- shapes

    private static readonly Look Salt = new("cedar", new Wear(.7f, .5f, .04f) { Uneven = 1, Relief = 1.2f, Tint = new(.64f, .63f, .61f, .9f) }), Painted = new("cedar", new Wear(.55f, .5f, .03f) { Uneven = 1, Relief = 1.1f, Tint = new(.60f, .59f, .57f, .92f) }), Rust = new("castiron", new Wear(.5f, .4f) { Uneven = 1, Tint = new(.34f, .17f, .09f, .6f) }), Quilt = new("canvas", new Wear(.4f, .3f) { Both = true, Uneven = 1, Tint = new(.24f, .27f, .33f, .5f) }), Sail = new("canvas", new Wear(.5f, .2f) { Both = true, Uneven = 1, Tint = new(.70f, .64f, .54f, .4f), Thin = new(.40f, .34f, .26f) });
    private static readonly Vector3 Silver = new(1.08f, 1.06f, 1.02f), Old = new(.72f, .66f, .60f), Tar = new(.40f, .38f, .37f);
    private static readonly Vector2 Mast = new(11.6f, -.6f); private const float Cx = -25, Cz = -10.5f;

    // Her roof was a ship. T runs from the open end to the bow, S from the keel down to the rail.
    private static float Wide(float t) => 2.36f * MathF.Pow(MathF.Max(0, 1 - MathF.Pow(MathF.Max(0, (t - .30f) / .70f), 2.6f)), .62f) * (1 - .06f * (1 - t));
    private static float Top(float t) => 3.05f - .55f * t * t * t + .10f * (1 - t); private static float Rail(float t) => 1.12f - .62f * MathF.Pow(t, 2.4f);
    private static Vector3 Skin(float t, float s, float out_) { float a = s * MathF.PI / 2, w = Wide(t) + out_; return new(w * MathF.Pow(MathF.Sin(a), .86f), Rail(t) + (Top(t) - Rail(t)) * MathF.Pow(MathF.Max(0, MathF.Cos(a)), .80f) + out_ * .6f, 4.35f - 8.7f * t); }
    private static Vector3 Faded(int k) => (k % 7) switch { 0 => new(1.10f, .50f, .40f), 1 => new(.50f, .64f, .74f), 2 => new(.42f, .40f, .38f), 3 => new(1.25f, 1.22f, 1.14f), _ => Silver * (.72f + .36f * Dice(k, 1)) };

    private static readonly House Hut = new("shore-hut", (m, fine, inside) =>
    {
        const int strakes = 8; int along = m.Coarse ? 14 : 46;
        foreach (int s in (int[])[-1, 1])
        {
            for (int k = 0; k < strakes; k++)
            {
                int n = k; var tone = Vector3.One * (.74f + .26f * Dice(k + s * 9, 2)) * (k > 5 ? new Vector3(.95f, .62f, .52f) : new Vector3(.66f, .63f, .60f));
                // Each board lies over the one below it, as on every hull, only that now it keeps out the rain.
                m.Sheet(Salt, (u, v) => { var p = Skin(u, (n + v * 1.10f) / strakes * .995f, .022f * v + .006f * Maker.Wave(u * 6, n + s * 3, 1040)); return p with { X = p.X * s }; }, along, m.Coarse ? 1 : 3, new(s, .8f, 0), (u, v) => new(u * 8.7f, v * .42f + n * .5f), (u, v) => new(tone * (.80f + .22f * Maker.Wave(u * 9 + s, n * 3 + v, 1041)) * (1 - .35f * MathF.Pow(v, 6)), 1), (_, _, q) => q.X * s < 0 || q.Y < 0 && MathF.Abs(q.X) < .2f ? -q : q);
            }
            inside.Sheet(Salt, (u, v) => { var p = Skin(u, v, -.05f); return p with { X = p.X * s }; }, along, m.Coarse ? 3 : 9, new(-s, -.8f, 0), (u, v) => new(u * 8.7f, v * 3.2f), (u, v) => new(Tar * (.75f + .3f * Maker.Wave(u * 8, v * 7 + s, 1042)), 1), (_, _, q) => q.X * s > 0 ? -q : q);
            var rail = new Vector3[25]; for (int i = 0; i < 25; i++) { var p = Skin(i / 24f, 1, .03f); rail[i] = p with { X = p.X * s, Y = p.Y - .02f }; } for (int i = 0; i < 24; i++) m.Timber(Salt, rail[i], rail[i + 1] + (rail[i + 1] - rail[i]) * .03f, .10f, .07f, Vector3.UnitY, Old, .003f);
            // The walls below the rail are boards from every ship that ever came in here.
            for (int i = 0; i < 40; i++) { float t = .015f + i * .0243f; var p = Skin(t, 1, -.02f); var q = Skin(t + .022f, 1, -.02f); p.X *= s; q.X *= s; var mid = (p + q) / 2; m.Timber(Painted, new(mid.X * 1.02f, -.35f, mid.Z), new(mid.X, mid.Y + .03f, mid.Z), Vector3.Distance(p, q) * .97f, .026f, q - p, Faded(i * 3 + s + 20), .004f); }
            for (int i = 0; i < 9; i++) { float x = .70f + i * .205f; if (x > Wide(0) - .05f) break; float high = Section(x); m.Timber(Painted, new(s * x, -.3f, 4.28f), new(s * (x + .02f * (Dice(i + s, 3) - .5f)), high - .04f, 4.28f), .20f, .026f, Vector3.UnitX, Faded(i * 5 + s * 2 + 40), .004f); }
            m.Timber(Salt, new(s * .62f, -.2f, 4.26f), new(s * .62f, 2.02f, 4.26f), .13f, .11f, Vector3.UnitX, Old, .005f);
        }
        m.Timber(Salt, new(-.95f, 2.04f, 4.28f), new(.95f, 2.04f, 4.28f), .15f, .12f, Vector3.UnitY, Old, .006f); for (int i = 0; i < 5; i++) { float x = -.42f + i * .21f; m.Timber(Painted, new(x, 2.08f, 4.28f), new(x, Section(MathF.Abs(x)) - .04f, 4.28f), .20f, .026f, Vector3.UnitX, Faded(i + 70), .004f); }
        // The keel, and ropes with stones that hold the roof when it storms.
        m.Timber(Salt, new(0, Top(0) + .06f, 4.6f), new(0, Top(.5f) + .06f, 0), .13f, .20f, Vector3.UnitX, Old, .006f); m.Tube(Salt, [new(0, Top(.5f) + .06f, 0), new(0, Top(.8f) + .05f, -2.6f), new(0, Top(1) - .15f, -4.25f), new(0, .7f, -4.62f), new(0, -.2f, -4.55f)], _ => .085f, Old, m.Coarse ? 6 : 10);
        foreach (float t in (float[])[.18f, .47f, .72f]) { var line = new Vector3[33]; for (int i = 0; i < 33; i++) { float q = i / 16f - 1; var p = Skin(t, MathF.Abs(q), .05f); line[i] = p with { X = p.X * MathF.Sign(q), Y = p.Y + .01f }; } m.Tube(Looks.Rope, line, _ => .017f, null, m.Coarse ? 4 : 7); foreach (int s in (int[])[-1, 1]) { var p = line[s < 0 ? 0 : 32]; m.Cord(Looks.Rope, .014f, p, p + new Vector3(s * .05f, -.45f, .01f)); m.Stone(Looks.Pebble, p + new Vector3(s * .10f, -.62f, .01f), new(.28f, .32f, .26f), t * 9, .3f, null, m.Coarse ? 7 : 14); } }
        // Glass floats and a net hang beside the opening.
        for (int i = 0; i < 5; i++) { var p = new Vector3(1.28f + .12f * (i % 2), 1.72f - i * .17f, 4.36f); fine.Stone(Looks.Celadon, p, new(.13f), 0, 0, new(.5f, .9f, .8f), 14); fine.Cord(Looks.Hemp, .004f, p, new(1.34f, 1.95f, 4.33f)); }
        Things.Put(fine, new(-1.05f, .02f, 4.52f), .4f, Things.Broom, -.16f); Things.Put(fine, new(-1.5f, .0f, 4.75f), 0, q => Things.Tub(q, .22f, .30f, false, .22f)); fine.Slab(Looks.Field, new(0, .03f, 4.62f), new(1.1f, .16f, .5f), 0, null, 5, null, 24);

        // ---- the room: the ribs of the ship, a floor, her bed, and one shelf for what belongs to nobody
        for (int i = 1; i < 8; i++) { float t = i * .115f; var rib = new Vector3[17]; for (int k = 0; k < 17; k++) { float q = k / 8f - 1; var p = Skin(t, MathF.Abs(q), -.09f); rib[k] = p with { X = p.X * MathF.Sign(q) }; } inside.Tube(Salt, rib, _ => .045f, Old * .7f, m.Coarse ? 4 : 7); }
        for (int i = 0; i < 26; i++) { float z = 4.1f - i * .325f, w = Wide(MathF.Min(1, (4.35f - z) / 8.7f)) - .04f; if (w > .1f) inside.Timber(Painted, new(-w, Floor - .02f, z), new(w, Floor - .02f, z), .315f, .035f, Vector3.UnitZ, Faded(i * 2 + 90) * .85f, .004f); }
        foreach (float z in (float[])[-1.95f, -.30f]) inside.Log(Salt, new(-1.72f, Floor + .12f, z), new(-.78f, Floor + .12f, z), .10f, .09f, default, Old, .08f, m.Coarse ? 6 : 12);
        for (int i = 0; i < 4; i++) inside.Timber(Painted, new(-1.62f + i * .24f, Floor + .26f, -2.1f), new(-1.62f + i * .24f, Floor + .26f, -.12f), .23f, .035f, Vector3.UnitX, Faded(i + 130), .004f);
        inside.Sheet(Looks.Straw, (u, v) => new(-1.70f + u * .90f, Floor + .30f + .03f * MathF.Sin(u * MathF.PI) + .006f * Maker.Wave(u * 9, v * 14, 1043), -2.05f + v * 1.88f), m.Coarse ? 4 : 14, m.Coarse ? 4 : 26, Vector3.UnitY, (u, v) => new(u * .9f, v * 1.9f));
        inside.Sheet(Quilt, (u, v) => { float x = u * 2 - 1; return new(-1.25f + x * .50f, Floor + .36f + .05f * (1 - x * x) + .022f * Maker.Wave(u * 5, v * 6, 1044) - .16f * MathF.Pow(MathF.Abs(x), 8), -1.55f + v * 1.42f); }, m.Coarse ? 6 : 26, m.Coarse ? 6 : 30, Vector3.UnitY, (u, v) => new(u, v * 1.4f)); inside.Box(Looks.Hinoki, new(.34f, .10f, .13f), new Vector3(-1.25f, Floor + .36f, -1.84f), Old, .03f);
        for (int r = 0; r < 3; r++) { float y = Floor + .35f + r * .42f; inside.Timber(Salt, new(1.55f, y, -1.4f), new(1.55f, y, .65f), .34f, .03f, Vector3.UnitX, Old, .004f); for (int i = 0; i < 9; i++) { var p = new Vector3(1.53f, y + .016f, -1.25f + i * .22f); int kind = (int)(Dice(i + r * 9, 5) * 5); if (kind == 0) Things.Put(inside, p, 0, q => Things.Bowl(q, i % 2 == 0 ? Looks.Celadon : Looks.Red, .062f, .05f)); else if (kind == 1) inside.Turned(Looks.Jar, p, [new(0, 0), new(.045f, 0), new(.055f, .07f), new(.02f, .12f), new(.024f, .16f), new(.018f, .16f)], null, 14); else if (kind == 2) inside.Stone(Looks.Pebble, p + new Vector3(0, .03f, 0), new(.10f, .06f, .08f), i, .1f, null, 10); else if (kind == 3) inside.Box(Looks.Rubbed, new(.03f, .10f, .13f), p + new Vector3(0, .05f, 0), null, .008f); else inside.Stone(Looks.Celadon, p + new Vector3(0, .05f, 0), new(.10f), 0, 0, new(.6f, 1, .8f), 12); } }
        foreach (float z in (float[])[-1.38f, .63f]) inside.Timber(Salt, new(1.55f, Floor, z), new(1.55f, 1.62f, z), .07f, .07f, null, Old, .004f); inside.Cord(Looks.Rope, .005f, new(0, Top(.45f) - .10f, .5f), new(0, 1.90f, .5f)); Things.Put(inside, new(.62f, Floor, 2.6f), .3f, q => Things.Basket(q, .24f, .20f)); Things.Put(inside, new(-1.6f, Floor, 1.7f), 1.2f, q => Things.Chest(q, .7f, .42f, .4f));
    }, 5.2f) { Plain = 34, Casts = 0b0111 };
    /// <summary>How high the open end is at a distance from its middle.</summary>
    private static float Section(float x) { float low = 0, high = 1; for (int k = 0; k < 12; k++) { float mid = (low + high) / 2; if (Skin(0, mid, 0).X < x) low = mid; else high = mid; } return Skin(0, low, 0).Y; }

    /// <summary>The name of a ship, cut and painted on a board that once stood at her bow.</summary>
    private static void Name(Maker m) { m.Timber(Painted, new(-.62f, 0, 0), new(.62f, 0, 0), .24f, .045f, Vector3.UnitY, new(.95f, .90f, .82f), .006f); for (int i = 0; i < 3; i++) Brushed.Write(m, "千鳥丸"[i].ToString(), new(-.42f + i * .30f, .095f, .026f), new(.19f, 0, 0), new(0, -.19f, 0), .13f); }
    private static readonly House Board = new("shore-board", (m, _, _) => { Name(m); m.Sheet(Looks.Dyed, (u, v) => { float a = v * MathF.Tau; return new(.18f + u * .40f, MathF.Cos(a) * .135f + .01f * MathF.Sin(u * 20), MathF.Sin(a) * .045f); }, 8, 14, Vector3.UnitY, (u, v) => new(u * .4f, v * .5f)); }, .8f), Bare = new("shore-name", (m, _, _) => Name(m), .8f);
    private static readonly House Door = new("shore-door", (m, _, _) => { for (int i = 0; i < 5; i++) m.Timber(Painted, new(.115f + i * .222f, .10f, 0), new(.115f + i * .222f, 1.96f, 0), .215f, .034f, Vector3.UnitX, Faded(i * 2 + 3), .004f); foreach (float y in (float[])[.42f, 1.62f]) m.Timber(Salt, new(.03f, y, -.03f), new(1.10f, y, -.03f), .12f, .035f, Vector3.UnitY, Old, .004f); foreach (float y in (float[])[.42f, 1.0f, 1.3f, 1.62f]) m.Box(Rust, new(.26f, .05f, .012f), new Vector3(.14f, y, .024f), null, .004f); m.Join(Drawn(Name), Matrix4x4.CreateScale(.86f) * Matrix4x4.CreateTranslation(.56f, 1.33f, .035f)); }, 1.4f);
    private static readonly House Rag = new("shore-rag", (m, _, _) => m.Sheet(Sail, (u, v) => new(-.52f + u * 1.0f, 1.96f - v * (1.05f + .22f * MathF.Sin(u * 9) + .07f * MathF.Sin(u * 47)), .03f * MathF.Sin(u * 16 + v * 2) * (.3f + v)), m.Coarse ? 10 : 60, m.Coarse ? 4 : 14, Vector3.UnitZ, (u, v) => new(u, v)), 1.2f);
    private static Maker Drawn(Action<Maker> make) { var m = new Maker(); make(m); return m; }

    /// <summary>One ship: her boards sorted by length, a plate with her name, and in front of it her small things.</summary>
    private static void Rack(Maker m, Maker fine, int i)
    {
        var (_, _, _, ship, paint) = Racks[i]; bool empty = i == 2; int sides = m.Coarse ? 6 : 10;
        foreach (int s in (int[])[-1, 1]) { m.Log(Salt, new(s * 1.45f, -.35f, -.30f), new(s * 1.42f, 1.62f, -.30f), .060f, .048f, default, Silver * .8f, .07f, sides); m.Log(Salt, new(s * 1.45f, -.3f, -.95f), new(s * 1.44f, 1.25f, -.33f), .045f, .035f, default, Silver * .7f, .07f, sides); fine.Lash(Looks.Rope, new(s * 1.43f, 1.38f, -.28f), Vector3.UnitY, .062f, .008f, 5); }
        m.Log(Salt, new(-1.75f, 1.40f, -.22f), new(1.75f, 1.38f, -.22f), .042f, .036f, default, Silver * .8f, .06f, sides);
        if (!empty) for (int k = 0; k < 15; k++)
        {
            float high = 2.55f - .085f * k - .10f * Dice(k + i * 20, 6), x = -1.30f + k * .186f, foot = .22f + .10f * Dice(k + i * 20, 7); var tone = paint * (.72f + .42f * Dice(k + i * 20, 8)); if (Dice(k + i * 20, 9) > .72f) tone = Silver * .85f;
            var a = new Vector3(x, -.05f, foot); var b = new Vector3(x + .05f * (Dice(k + i * 20, 10) - .5f), high, foot - .32f * high); m.Timber(Painted, a, b, .15f + .06f * Dice(k + i * 20, 11), .034f, Vector3.UnitX, tone, .008f, new(0, 0, .02f * (Dice(k, 12) - .5f)));
            if (k % 3 == 0) fine.Box(Rust, new(.014f, .014f, .05f), Vector3.Lerp(a, b, .3f + .4f * Dice(k, 13)) + new Vector3(.03f, 0, .03f), null, .003f);
        }
        m.Log(Salt, new(-1.95f, -.35f, .72f), new(-1.95f, 1.62f, .72f), .038f, .032f, default, Silver * .8f, .07f, sides); m.Timber(Painted, new(-1.95f, .84f, .765f), new(-1.95f, 1.54f, .765f), .27f, .028f, Vector3.UnitX, new(1.55f, 1.50f, 1.38f), .003f); float size = ship.Length > 2 ? .19f : .22f; Brushed.Write(m, ship, new(-1.95f - size / 2, 1.50f, .781f), new(size, 0, 0), new(0, -size, 0), .13f);
        if (empty) { Things.Put(fine, new(1.05f, .02f, -.02f), .2f, Things.Broom, .10f); return; }
        // Her small things, each kind for itself.
        fine.Sheet(Looks.Mat, (u, v) => new(-.8f + u * 1.6f, .02f, .55f + v * .62f), 1, 1, Vector3.UnitY, (u, v) => new(u * 1.6f, v * .6f)); for (int k = 0; k < 12; k++) fine.Box(Rust, new(.012f, .012f, .16f - .008f * k), new Vector3(-.66f + k * .055f, .032f, .74f), null, .003f);
        for (int t = 0; t < 4; t++) { var ring = new Vector3[25]; for (int k = 0; k < 25; k++) { float a = k * MathF.Tau / 24, r = .15f - .008f * t; ring[k] = new(.42f + MathF.Cos(a) * r, .045f + t * .026f, .88f + MathF.Sin(a) * r); } fine.Tube(Looks.Rope, ring, _ => .017f, null, 7); }
        if (i == 0) { m.Timber(Salt, new(2.35f, -.2f, .1f), new(2.15f, 2.5f, -.35f), .16f, .08f, Vector3.UnitX, Silver * .8f, .01f); m.Timber(Salt, new(2.50f, .1f, .12f), new(2.36f, 1.25f, -.08f), .55f, .05f, Vector3.UnitX, Silver * .7f, .01f); }
        if (i == 1) for (int k = 0; k < 3; k++) m.Tube(Salt, [new(1.95f + k * .16f, -.05f, .25f), new(1.98f + k * .15f, 1.6f, -.12f), new(1.9f + k * .16f, 3.0f + .2f * k, -.42f)], t => .032f - .008f * t, paint * .8f, 8, (t, u) => t < .33f ? 1 + 1.6f * MathF.Abs(MathF.Cos(u * MathF.Tau)) * (1 - t * 3) : 1);
        if (i == 3) { for (int k = 0; k < 11; k++) fine.Tube(Looks.Rubbed, [new(-.55f + k * .06f, .035f, 1.10f), new(-.55f + k * .06f, .035f, .96f), new(-.55f + k * .06f, .04f, .91f)], t => .006f + (t > .6f ? .014f : 0), null, 6); Things.Put(m, new(2.2f, .02f, .1f), 0, q => Things.Tub(q, .30f, .52f)); Things.Put(m, new(2.25f, .15f, .85f), 1.2f, q => Things.Tub(q, .22f, .4f), 1.45f); }
        if (i == 4) { var hook = new Vector3(2.3f, .0f, .3f); m.Tube(Rust, [hook + new Vector3(0, -.05f, 0), hook + new Vector3(.12f, .75f, -.1f), hook + new Vector3(.2f, 1.45f, -.2f)], _ => .045f, null, 9, null, 0, true); for (int k = 0; k < 4; k++) { float a = k * MathF.PI / 2 + .4f; var o = new Vector3(MathF.Cos(a), 0, MathF.Sin(a)); m.Tube(Rust, [hook, hook + o * .28f + new Vector3(0, .02f, 0), hook + o * .46f + new Vector3(0, .20f, 0), hook + o * .48f + new Vector3(0, .38f, 0)], t => .04f - .022f * t, null, 8, null, 0, true); } }
    }
    private static Vector3 Rib(int i) { float z = -3.6f + i * 1.25f; return Vector3.Transform(new Vector3(0, 0, z), Matrix4x4.CreateRotationY(.62f)); }

    private static readonly House Shore = new("shore-ships", (m, fine, _) =>
    {
        for (int i = 0; i < Racks.Length; i++) if (i != 2) { var (x, z, turn, _, _) = Racks[i]; var at = Matrix4x4.CreateRotationY(turn) * Matrix4x4.CreateTranslation(G(x, z)); (m.At, fine.At) = (at, at); Rack(m, fine, i); } m.At = fine.At = Matrix4x4.Identity;
        int sides = m.Coarse ? 7 : 14;
        // The mast of one of them with half a sail. It is what one sees first from the edge of the wood.
        var foot = G(Mast.X, Mast.Y); var top = foot + new Vector3(-.35f, 8.6f, -.25f); m.Log(Salt, foot - new Vector3(0, .8f, 0), top, .17f, .10f, new(.05f, 0, .03f), Silver * .85f, .05f, sides); var yard = Vector3.Lerp(foot, top, .84f); var way = new Vector3(.90f, .16f, .42f); m.Log(Salt, yard - way * 2.3f + new Vector3(0, 0, -.16f), yard + way * 2.0f + new Vector3(0, 0, -.16f), .070f, .050f, default, Silver * .8f, .05f, sides); m.Lash(Looks.Rope, yard, Vector3.UnitY, .15f, .018f, 5);
        // It is torn from below, in strips along the seams.
        static float Left(float u) { int strip = (int)(u * 7); float in_ = u * 7 - strip; return (1.5f + 2.7f * Dice(strip, 40)) * (1 - .22f * MathF.Pow(MathF.Abs(in_ * 2 - 1), 3)) + .16f * MathF.Sin(u * 61) + .09f * MathF.Sin(u * 143); }
        m.Sheet(Sail, (u, v) => { float x = float.Lerp(-2.2f, 1.9f, u); float drop = v * Left(u); return yard + way * x + new Vector3(-.03f * drop, -drop, -.18f - .42f * MathF.Sin(drop * .7f) * MathF.Sin(MathF.Min(1, u * 1.1f) * MathF.PI) + .05f * MathF.Sin(u * 19 + drop)); }, m.Coarse ? 28 : 140, m.Coarse ? 6 : 22, Vector3.UnitZ, (u, v) => new(u * 4, v * Left(u)), (u, v) => new(Vector3.One * (.85f + .15f * Maker.Wave(u * 6, v * 5, 1046)) * (MathF.Abs(u * 7 % 1 - .5f) > .46f ? .72f : 1), 1));
        foreach (var (x, z) in ((float, float)[])[(-4.2f, 1.6f), (2.8f, -3.6f), (3.2f, 3.0f)]) { var peg = G(Mast.X + x, Mast.Y + z, .1f); m.Tube(Looks.Rope, [top - new Vector3(0, .7f, 0), Vector3.Lerp(top, peg, .5f) - new Vector3(0, .22f, 0), peg], _ => .016f, null, m.Coarse ? 4 : 6); m.Stone(Looks.Field, peg, new(.5f, .36f, .44f), x, .4f, null, m.Coarse ? 7 : 16); }
        // The bones of the largest one lie where she ran aground.
        var bed = Matrix4x4.CreateRotationZ(.12f) * Matrix4x4.CreateRotationY(.62f) * Matrix4x4.CreateTranslation(G(Cx, Cz, -.1f)); (m.At, fine.At) = (bed, bed); m.Timber(Salt, new(0, .05f, -5.4f), new(0, -.05f, 4.9f), .26f, .34f, Vector3.UnitX, Tar * 1.4f, .02f); m.Tube(Salt, [new(0, 0, -5.2f), new(0, .5f, -6.1f), new(0, 1.7f, -6.7f), new(0, 3.1f, -6.95f)], t => .17f - .05f * t, Tar * 1.5f, sides, null, 3, true);
        for (int i = 0; i < 12; i++) foreach (int s in (int[])[-1, 1])
        {
            float z = -4.5f + i * .78f, w = 1.95f * MathF.Sqrt(MathF.Max(.05f, 1 - MathF.Pow((z - .3f) / 5.6f, 2))), broken = Dice(i * 2 + s, 14), high = broken > .74f ? .9f : 2.5f - .5f * Dice(i * 2 + s, 15) + .05f * i * (s + 1); int cut = high < 1 ? 3 : 5; Vector3[] line = [new(0, .1f, z), new(s * w * .62f, .22f, z), new(s * w * .96f, .85f, z), new(s * w * 1.06f, 1.6f, z + .04f), new(s * w * 1.02f, high, z + .08f)];
            m.Tube(Salt, line.AsSpan(0, cut), t => .085f - .025f * t, Tar * (1.1f + .7f * Dice(i * 2 + s, 16)), m.Coarse ? 5 : 9, (_, u) => 1 + .2f * MathF.Abs(MathF.Cos(u * MathF.Tau * 2)), i, true);
        }
        foreach (int s in (int[])[-1, 1]) for (int k = 0; k < 3; k++) { if (s > 0 && k == 2) continue; var line = new Vector3[13]; float from = -4.4f + 1.2f * Dice(k + s * 5, 17), to = 3.9f - 3 * Dice(k + s * 5, 18); for (int j = 0; j < 13; j++) { float z = float.Lerp(from, to, j / 12f), w = 1.95f * MathF.Sqrt(MathF.Max(.05f, 1 - MathF.Pow((z - .3f) / 5.6f, 2))); line[j] = new(s * w * (k == 0 ? .86f : k == 1 ? 1.05f : 1.12f), .42f + k * .48f, z); } for (int j = 0; j < 12; j++) m.Timber(Painted, line[j], line[j + 1] + (line[j + 1] - line[j]) * .02f, .34f, .04f, Vector3.UnitY, new Vector3(.80f, .72f, .62f) * (.8f + .3f * Dice(k, 19)), .006f); }
        m.At = fine.At = Matrix4x4.Identity;
        // What came in this week and is not sorted yet lies along the edge of the water.
        for (int i = 0; i < 46; i++)
        {
            float x = -30 + i * 1.32f + Dice(i, 20), z = -6; while (z > -34 && Ground.Height(Cove.Beach.X + x, Cove.Beach.Z + z) > Isle.Sea + .30f + .5f * Dice(i, 21)) z -= .25f; if (Vector2.Distance(new(x, z), new(Cx, Cz)) < 5) continue; float a = (Dice(i, 22) - .5f) * 1.5f, l = .5f + 2.6f * Dice(i, 23) * Dice(i, 24) + .3f, r = .03f + .13f * Dice(i, 25) * MathF.Min(1, l / 1.5f); var o = new Vector3(MathF.Cos(a), 0, MathF.Sin(a)); var tone = Silver * (.7f + .5f * Dice(i, 26));
            if (i % 4 == 0) { var p = G(x, z, .03f); var e = G(x + o.X * l * .7f, z + o.Z * l * .7f, .08f); m.Timber(Painted, p, e, .16f, .04f, Vector3.UnitY.Cross(o), Faded(i), .012f); continue; }
            Vector3 P(float t, float up) => G(x + o.X * l * t - o.Z * .18f * MathF.Sin(t * 5 + i), z + o.Z * l * t + o.X * .18f * MathF.Sin(t * 5 + i), r * .6f + up); m.Tube(Salt, [P(0, 0), P(.33f, .03f), P(.66f, .05f), P(1, .04f + .3f * Dice(i, 27))], t => r * (1 - .55f * t) * (1 + .12f * MathF.Sin(t * 17 + i)), tone, sides, (t, u) => 1 + .10f * MathF.Sin(u * MathF.Tau * 3 + t * 6 + i), i, true);
            if (l > 1.2f) for (int k = 0; k < 2; k++) { float t = .4f + .25f * k; var p = P(t, 0); m.Tube(Salt, [p, p + new Vector3(o.Z * .25f * (k * 2 - 1), .28f, -o.X * .2f), p + new Vector3(o.Z * .4f * (k * 2 - 1), .62f + .3f * Dice(i, 28), -o.X * .1f)], q => r * .45f * (1 - .7f * q), tone, m.Coarse ? 4 : 7, null, i, true); }
        }
        for (int i = 0; i < 90; i++) { float x = -28 + 56 * Dice(i, 29), z = -5 - 14 * Dice(i, 30); if (Ground.Height(Cove.Beach.X + x, Cove.Beach.Z + z) < Isle.Sea - .2f) continue; m.Stone(Looks.Pebble, G(x, z, .01f), new Vector3(.20f, .11f, .16f) * (.35f + 1.3f * Dice(i, 31) * Dice(i, 32)), i, .15f, Vector3.One * (.7f + .5f * Dice(i, 33)), m.Coarse ? 5 : 10); }
        // Her fire, with a trunk to sit on.
        for (int i = 0; i < 9; i++) { float a = i * MathF.Tau / 9; m.Stone(Looks.Pebble, G(Fx + MathF.Cos(a) * .50f, Fz + MathF.Sin(a) * .50f, .05f), new(.27f, .20f, .22f), a, .3f, null, sides); } for (int i = 0; i < 6; i++) { float a = i * 1.05f + .3f; m.Log(Looks.Coal, G(Fx + MathF.Cos(a) * .36f, Fz + MathF.Sin(a) * .36f, .06f), G(Fx, Fz, .30f), .035f, .025f, default, null, .1f, 7); }
        var seat = G(8.55f, 3.35f, .16f); var across = new Vector3(MathF.Cos(-Rests.Toward), 0, MathF.Sin(-Rests.Toward)); m.Tube(Salt, [seat - across * 1.05f, seat, seat + across * 1.1f], t => .20f - .03f * t, Silver, sides + 4, (t, u) => 1 + .06f * MathF.Sin(u * MathF.Tau * 4 + t * 4), 5, true); Things.Put(fine, G(5.35f, 2.3f), .6f, q => Things.Firewood(q, .8f, .4f, .4f)); Things.Put(fine, G(7.35f, .45f), 0, Things.TeaKettle);
    }, 34) { Joined = 40, Casts = 0b0111, Plain = 34 };
    /// <summary>The rack that waits. It is gone when she no longer does.</summary>
    private static readonly House Waits = new("shore-empty", (m, fine, _) => Rack(m, fine, 2), 2.5f) { Plain = 22 }, Nails = new("shore-nails", (m, _, _) => { Things.Bowl(m, Looks.Bowl, .10f, .07f); for (int i = 0; i < 6; i++) m.Box(Rust, new(.012f, .012f, .15f), Matrix4x4.CreateRotationX(.5f) * Matrix4x4.CreateRotationY(i * 1.1f) * Matrix4x4.CreateTranslation(0, .06f, 0), null, .003f); }, .3f);

    // ---------------------------------------------------------------- the picture

    private static ParticleEmitter? _small, _large;
    public static void Draw(ProjectGame w, Canvas canvas, Action<Vector3, float, float, float, int> burn)
    {
        var middle = Middle.Value; float far = Vector3.Distance(canvas.Eye, middle), t = canvas.Time; if (far > 330) return;
        // It is made beside the game while one is still in the wood. A picture for looking at waits.
        if (Shore.Beside() | Hut.Beside() | Waits.Beside()) { if (Show.Stage == null) return; while (Shore.Ahead() | Hut.Ahead() | Waits.Ahead()) { } }
        var here = Matrix4x4.CreateTranslation(middle); string end = End(w); Matrix4x4 Set(Vector3 at, float turn) => Matrix4x4.CreateRotationY(turn) * Matrix4x4.CreateTranslation(at); Shore.Draw(canvas, here); Hut.Draw(canvas, Home.Value * here);
        var (rx, rz, turn, _, _) = Racks[2]; if (end is not ("burnt" or "hung")) Waits.Draw(canvas, Set(W(rx, rz), turn)); else if (w.Fact("shore.thanks") == "" && far < 60) Nails.Draw(canvas, Set(Ground.On(Sign(2)), 0));
        float dusk = Math.Clamp(MathF.Max(6.8f - w.Hour, w.Hour - 16.6f), 0, 1), flicker = 1 + .09f * MathF.Sin(t * 8.1f) + .05f * MathF.Sin(t * 13.3f); bool blaze = end == "fire";
        if (far < 70)
        {
            if (end is "hung") Door.Draw(canvas, Matrix4x4.CreateRotationY(Asleep(w) ? 0 : -1.25f) * Matrix4x4.CreateTranslation(-.57f, 0, 4.30f) * Home.Value * here); else Rag.Draw(canvas, Matrix4x4.CreateTranslation(-.62f, 0, 4.20f) * Matrix4x4.CreateScale(.55f, 1, 1) * Home.Value * here);
            if (end == "") Board.Draw(canvas, Matrix4x4.CreateRotationX(-1.45f) * Matrix4x4.CreateRotationY(MathF.PI / 2) * Matrix4x4.CreateTranslation(-1.12f, Floor + .05f, -1.0f) * Home.Value * here);
            if (blaze) Bare.Draw(canvas, Matrix4x4.CreateRotationZ(.55f) * Matrix4x4.CreateRotationX(-.35f) * Set(W(Fx, Fz, .36f), .7f));
        }
        // Her fire burns from the afternoon until she sleeps, and it is what one sees from the sea.
        float on = blaze ? 1 : Asleep(w) ? .25f : .45f + .55f * dusk; var flame = W(Fx, Fz, blaze ? .58f : .40f); if (far > 70) burn(flame, (blaze ? 1.25f : .80f) * (.6f + .4f * on), .006f, (blaze ? 1.7f : 1.15f) * on, 21); if (far < 90 && on > .3f) { ref var fire = ref (blaze ? ref _large : ref _small); fire ??= new(EffectLibrary.Flames(blaze ? .46f : .26f), 29, W(Fx, Fz, .12f), 0); fire.Advance(t); fire.Draw(canvas.Scene); }
        if (far < 90) canvas.Lights.Add(LocalLight.Point(flame + new Vector3(0, .25f, 0), new Vector3(1, .46f, .15f) * (blaze ? .34f : .17f) * on * flicker, blaze ? 13 : 9, false) with { Scatter = .10f });
        if (dusk > 0 && !Asleep(w)) { var lamp = In(0, 1.78f, .5f); Finds.Lantern(canvas, lamp, .55f); burn(lamp, .22f, .004f, 1.2f * dusk, 22); if (far < 60) canvas.Lights.Add(LocalLight.Point(lamp, new Vector3(1, .54f, .22f) * .17f * dusk * flicker, 6, false) with { Scatter = .10f }); }
        if (far < 120 && Feet(w) is var feet)
        {
            var eyes = w.Hunter.Eyes; bool near = Vector3.Distance(eyes, feet) < 5; float way = Day(w) ? Works_.Toward : Rests.Toward; var ahead = near && !Asleep(w) && Day(w) ? Unit(Flat(eyes - feet)) : new Vector3(MathF.Sin(way), 0, MathF.Cos(way));
            People.Draw(canvas, new("tome/shore", Asleep(w) ? In(-1.25f, Floor + .33f, -1.15f) : feet, Asleep(w) ? Vector3.TransformNormal(new(.12f, 0, 1), Home.Value) : ahead, near ? eyes : null, !Day(w), Asleep: Asleep(w), Within: true, Holds: Day(w)));
        }
    }
    private static Vector3 Cross(this Vector3 a, Vector3 b) => Vector3.Cross(a, b);
}
