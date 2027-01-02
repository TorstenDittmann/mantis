using System.Numerics;
using Mantis.Core;
using Mantis.Rendering;
using MantisProject.Homes;
using static MantisProject.Exact;

namespace MantisProject.Island;

/// <summary>
/// The large things beside the roads change with what the player has done, so that one sees it from afar when one comes by again. Four of them wear what became of somebody: the scarecrow before Momiji of the ape, the gate behind
/// Amagaura of those who asked for a ladle, the wheel above Tokowa of the lord of the monkeys, and the man of snow before Yunomori of the woman who knocked there.
/// At the mast between the tea and the silk a carp more flies after the first contracts. On the stair out of Yunomori a small lantern burns for each great one whom the player has met to the end.
/// Somebody does that while nobody looks: whoever stands near it sees it as it was. Facts: "sign.now.X" for crow, gate, fish, wheel, lamps and snow, and "sign.read.X" for what one has looked at.
/// </summary>
internal static partial class Landmarks
{
    private const float Away = 240;
    private static readonly (string Name, int Spot, string Hunt)[] Worn_ = [("crow", Crow, "hunt.ape"), ("gate", Gate, "hunt.ladle"), ("wheel", Wheel, "hunt.sarugami"), ("snow", Snow, "hunt.water")];
    private static readonly (string Name, int Spot)[] Changing = [("crow", Crow), ("gate", Gate), ("fish", Carps), ("wheel", Wheel), ("lamps", Lamp), ("snow", Snow)];
    private static readonly int[] Hoisted = [0, 0, 1, 2, 4, 6];
    /// <summary>From the stair one looks down to Yunomori.</summary>
    private static readonly float Down = MathF.Atan2(-1427.1f + 1296, -302.7f + 341);

    public static void Tick(ProjectGame w)
    {
        if (w.Chapter != Chapter.Free || w.Tick % 60 != 7) return; var foot = Foot.Value; var from = w.Hunter.Feet;
        void Now(string fact, int spot, string value) { if (w.Fact(fact) != value && Far(from, foot[spot]) > Away) w.Facts[fact] = value; }
        foreach (var (name, spot, hunt) in Worn_) if (w.Fact(hunt) is ("killed" or "bound" or "settled") and var how) Now("sign.now." + name, spot, how);
        int done = Tale.Echo.Ended(w), fish = 0; foreach (int need in Hoisted) if (done >= need) fish++; if (fish > Flying(w)) Now("sign.now.fish", Carps, $"{fish}");
        int lamps = Math.Min(Tale.Eve.Met(w), Stair.Length); if (lamps > Burning(w)) Now("sign.now.lamps", Lamp, $"{lamps}");
    }

    private static House? Worn(ProjectGame w) => w.Fact("sign.now.crow") switch { "killed" => Hide, "bound" => Likeness, "settled" => Strings, _ => null };
    /// <summary>How many carps hang at the mast. The sixth is no carp, but the five ribbons above them.</summary>
    private static int Flying(ProjectGame w) => int.TryParse(w.Fact("sign.now.fish"), out int n) ? n : 2;
    private static int Burning(ProjectGame w) => int.TryParse(w.Fact("sign.now.lamps"), out int n) ? n : 0;

    private static void Set(ProjectGame w, string[] words)
    {
        if (words.Length > 2) w.Facts["sign.now." + words[1] switch { "carps" => "fish", "lamp" => "lamps", var name => name }] = words[2];
    }

    /// <summary>What there is to look at since the last time.</summary>
    private static Handle? News(ProjectGame w, Vector3 from)
    {
        foreach (var (name, spot) in Changing)
        {
            string now = w.Fact("sign.now." + name); if (now == "" || w.Fact("sign.read." + name) == now || w.Fact("sign." + spot) == "" || Far(from, Foot.Value[spot]) > 7 || Beside(spot, from) is not { } at) continue;
            var (text, sound, says) = (name, now) switch
            {
                ("crow", "killed") => ("Look up at the hide", "cloth", "They have hung it round him, hair outwards. It was meant to help. The crows sit on it, because it is warm."),
                ("crow", "bound") => ("Look at the paper on his chest", "cloth", "A child has painted it from your scroll. Everybody who goes out to the fields bows to it, and nobody says why."),
                ("crow", _) => ("Count the persimmons", "cloth", "From one string the lowest three are gone. Whoever took them has hung the stalks back up."),
                ("gate", "killed") => ("Count the white cloths", "cloth", "Six, each with a knot at the end. The whole village has tied them, and nobody has asked who they were for."),
                ("gate", "bound") => ("Look up at the ladles", "wood", "Not one of them has a bottom. When the wind comes from the sea they knock, three times."),
                ("gate", _) => ("Look up at the umbrellas", "cloth", "Six, all of them open. On the handle of the last a name has been cut, so that nobody else fetches it."),
                ("wheel", "killed") => ("Look at the torn paper", "cloth", "Small hands have done that. They have taken the colours with them, and left the sticks."),
                ("wheel", "bound") => ("Pull at one of the ropes", "cloth", "It does not give. The great wheel trembles, and the small ones turn as if they had not been told."),
                ("wheel", _) => ("Look at a monkey of cloth", "cloth", "It has no face, so that everybody can think of their own. In its belly is the stone of a pear."),
                ("snow", "killed") => ("Look at the girl of snow", "cloth", "She holds her hand over her eyes and looks down the road. Somebody in Yunomori still asks who that was."),
                ("snow", "bound") => ("Touch the ice", "stone", "So cold that it burns. Below his nose one drop hangs, and it does not fall."),
                ("snow", _) => ("Look into the cup between them", "cup", "Water, and no ice on it. She leans a little toward him, and the sun has not done that."),
                ("fish", "6") => ("Look up at the ribbons", "wood", "Five colours, for a house in which everybody came home."),
                ("fish", _) => ("Feel the newest rope", "wood", "The knot is new. Whoever tied it has cut one word into the peg: home."),
                ("lamps", "1") => ("Look down the stair", "stone", "One of the six burns. Somebody has tied a red bib round it, as one does for children."),
                ("lamps", "6") => ("Look down the stair", "stone", "All six burn. From here one sees where you have been."),
                _ => ("Look down the stair", "stone", $"{(now is "2" ? "Two" : now is "3" ? "Three" : now is "4" ? "Four" : "Five")} of the six burn now. On the newest bib the stitches are still white.")
            };
            return new("sign.news." + name, at, text, g => { g.Facts["sign.read." + name] = now; g.Cue(sound, at, .5f); g.Tell(says, 320); }) { Reach = 3.2f };
        }
        return null;
    }

    // ---------------------------------------------------------------- what hangs on the scarecrow. Measured in metres from his foot, and he looks toward Z.

    private static void Sits(Maker m, Vector3 at, float yaw, float size, int seed)
    {
        // A crow in the strokes that one makes for a crow: a drop, a ball and a wedge.
        var was = m.At; m.At = Matrix4x4.CreateScale(size) * Matrix4x4.CreateRotationY(yaw) * Matrix4x4.CreateTranslation(at); float nod = .25f * (Dice(seed, 71) - .5f); var ink = new Vector3(.60f, .66f, .85f);
        m.Turned(Looks.Coal, new(0, .10f, .05f), [new(0, -.02f), new(.12f, .05f), new(.17f, .20f), new(.13f, .38f), new(.05f, .50f), new(0, .52f)], ink, 7, Quaternion.CreateFromAxisAngle(Vector3.UnitX, .75f)); m.Stone(Looks.Coal, new(nod * .3f, .56f, .40f), new(.20f, .19f, .22f), 0, .1f, ink, 8);
        m.Turned(Looks.Coal, new(nod * .3f, .55f, .47f), [new(.045f, 0), new(.03f, .10f), new(0, .20f)], new(.45f), 5, Quaternion.CreateFromAxisAngle(Vector3.UnitX, 1.75f)); m.Quad(Looks.Coal, new(-.07f, .16f, -.02f), new(.07f, .16f, -.02f), new(.11f, -.02f, -.42f), new(-.11f, -.02f, -.42f), new(0, 1, -.5f), new(ink, 1), default, new(.2f, 0), new(.2f, .4f), new(0, .4f));
        foreach (int s in (int[])[-1, 1]) { m.Quad(Looks.Coal, new(s * .15f, .38f, .28f), new(s * .17f, .20f, .18f), new(s * .08f, .03f, -.30f), new(s * .07f, .20f, -.16f), new(s, .4f, 0), new(ink * 1.25f, 1), default, new(.2f, 0), new(.2f, .4f), new(0, .4f)); m.Tube(Looks.Coal, [new(s * .05f, .14f, .08f), new(s * .05f, -.02f, .10f)], _ => .012f, null, 3); } m.At = was;
    }

    private static readonly House Hide = new("sign-crow-hide", (m, _, _) =>
    {
        // The fur of something that was larger than he is: over both shoulders, its arms knotted before the chest and hanging down.
        Vector3 Over(float u, float v) { float a = (u - .5f) * 5.75f - MathF.PI / 2, wide = float.Lerp(1.15f, 2.75f, MathF.Sqrt(v)), deep = float.Lerp(.85f, 1.75f, MathF.Sqrt(v)), torn = v > .9f ? .55f * (Dice((int)(u * 26), 61) - .3f) : 0; return new(MathF.Cos(a) * wide, 10.25f - 3.9f * v - torn, MathF.Sin(a) * deep); }
        Vector4 Fur(float u, float v) { float k = .55f + .75f * Dice((int)(u * 26) * 7 + (int)(v * 6) * 53, 62); return new(new Vector3(.92f, .74f, .66f) * k * (1.1f - .35f * v), 1); }
        m.Sheet(Looks.Grey, Over, 26, 6, -Vector3.UnitZ, (u, v) => new(u * 6, v * 4), Fur, (u, _, n) => { float a = (u - .5f) * 5.75f - MathF.PI / 2; var d = new Vector3(MathF.Cos(a), .2f, MathF.Sin(a)); return Vector3.Dot(n, d) < 0 ? -n : n; });
        for (int i = 0; i < 64; i++) { float u = Dice(i, 63), v = .15f + .75f * Dice(i, 64); var at = Over(u, v); var out_ = Vector3.Normalize(at with { Y = 0 }); m.Stalk(Looks.Grey, at + out_ * .03f, at + out_ * .32f - new Vector3(0, .75f, 0), .20f, new Vector3(1.15f, .92f, .82f) * (.55f + .7f * Dice(i, 65)), default); }
        foreach (int s in (int[])[-1, 1]) { m.Tube(Looks.Grey, [new(s * 1.35f, 10.0f, .55f), new(s * .75f, 9.1f, 1.35f), new(s * .05f, 8.5f, 1.60f), new(-s * .42f, 7.4f, 1.62f), new(-s * .55f, 6.1f, 1.72f)], t => .26f - .06f * t, new(.85f, .68f, .60f), 7, (t, a) => 1 + .25f * MathF.Sin(a * 3 + t * 31)); m.Stone(Looks.Coal, new(-s * .57f, 5.85f, 1.74f), new(.50f, .62f, .30f), s, .4f, new(1.2f, 1.0f, .9f), 9); for (int f = 0; f < 4; f++) m.Tube(Looks.Coal, [new(-s * .57f + (f - 1.5f) * .12f, 5.68f, 1.78f), new(-s * .57f + (f - 1.5f) * .17f, 5.22f, 1.86f)], t => .06f - .03f * t, new(1.2f, 1.0f, .9f), 4); }
        (Vector3 At, float Yaw)[] all = [(new(-4.4f, 9.45f, 0), .3f), (new(-3.3f, 9.42f, 0), -.5f), (new(-2.2f, 9.40f, .05f), 2.8f), (new(3.1f, 9.50f, 0), .2f), (new(4.3f, 9.52f, 0), -1.1f), (new(.35f, 13.75f, .1f), .6f)]; for (int i = 0; i < all.Length; i++) Sits(m, all[i].At, all[i].Yaw, 1.30f + .25f * Dice(i, 72), i);
    }, 7) { Plain = 90, Casts = 0b0011 };

    private static readonly House Likeness = new("sign-crow-paper", (m, _, _) =>
    {
        // A sheet as large as a door, from his chest down to the hem, and on it a face in six strokes of a broad brush.
        Vector3 On(float x, float y, float off = 0) => new(x * 1.45f, 9.15f - y * 4.1f, 1.42f + .34f * y + .10f * MathF.Sin(y * 7 + x * 2) + off);
        m.Sheet(Looks.Linen, (u, v) => On(u * 2 - 1, v), 6, 10, Vector3.UnitZ, (u, v) => new(u * 2, v * 3), (u, v) => new(new Vector3(1.55f, 1.50f, 1.38f) * (.88f + .2f * Dice((int)(u * 6) + (int)(v * 10) * 9, 73)), 1));
        foreach (float y in (float[])[0, 1]) m.Log(Looks.Bamboo, On(-1.12f, y, .03f), On(1.12f, y, .03f), .09f, .09f, default, null, .02f, 7); foreach (int s in (int[])[-1, 1]) m.Tube(Looks.Rope, [On(s * .9f, 0), new(s * .55f, 10.0f, .9f), new(0, 10.15f, .5f)], _ => .05f, null, 5);
        void Ink(float wide, params (float X, float Y)[] way) { var line = new Vector3[(way.Length - 1) * 4 + 1]; for (int i = 0; i < line.Length; i++) { int k = Math.Min(i / 4, way.Length - 2); float t = i / 4f - k; var (a, b, c, d) = (way[Math.Max(k - 1, 0)], way[k], way[k + 1], way[Math.Min(k + 2, way.Length - 1)]); float P(float p, float q, float r, float s) => .5f * (2 * q + (r - p) * t + (2 * p - 5 * q + 4 * r - s) * t * t + (3 * q - p - 3 * r + s) * t * t * t); line[i] = On(P(a.X, b.X, c.X, d.X), P(a.Y, b.Y, c.Y, d.Y), .04f); } m.Tube(Looks.Dark, line, t => wide * (1.15f - .65f * t), null, 5, null, 0, true); }
        Ink(.115f, (-.10f, .10f), (-.62f, .16f), (-.80f, .36f), (-.66f, .58f), (-.30f, .70f), (.16f, .71f), (.60f, .60f), (.80f, .38f), (.64f, .17f), (.12f, .09f)); // the head
        foreach (int s in (int[])[-1, 1]) { Ink(.10f, (s * .10f, .30f), (s * .34f, .23f), (s * .60f, .28f)); Ink(.085f, (s * .44f, .33f), (s * .26f, .36f), (s * .32f, .41f), (s * .46f, .39f), (s * .42f, .34f)); Ink(.055f, (s * .08f, .45f), (s * .14f, .49f)); }
        Ink(.06f, (0, .25f), (-.30f, .19f), (-.62f, .25f), (-.60f, .40f), (-.44f, .48f), (-.52f, .58f), (-.30f, .67f)); Ink(.06f, (0, .25f), (.30f, .19f), (.62f, .25f), (.60f, .40f), (.44f, .48f), (.52f, .58f), (.30f, .67f));
        Ink(.085f, (-.46f, .56f), (-.20f, .53f), (.20f, .53f), (.48f, .56f), (.22f, .63f), (-.20f, .63f), (-.45f, .57f)); foreach (float x in (float[])[-.26f, .26f]) Ink(.05f, (x, .54f), (x * 1.1f, .60f)); for (int i = 0; i < 19; i++) { float a = -3.6f + i * .225f, far = 1.02f + .10f * Dice(i, 74); Ink(.075f, (.78f * MathF.Cos(a), .38f + .29f * MathF.Sin(a)), (far * .9f * MathF.Cos(a), .38f + .385f * far * MathF.Sin(a))); }
        m.Box(Looks.Red, new(.52f, .52f, .03f), On(.58f, .88f, .03f), new(1.6f, 1.3f, 1.2f)); for (int i = 0; i < 3; i++) Ink(.05f, (-.62f + i * .26f, .80f), (-.64f + i * .26f, .94f));
    }, 7) { Plain = 90, Casts = 0b0011 };

    private static readonly House Strings = new("sign-crow-fruit", (m, _, _) =>
    {
        // Strings of persimmons from both arms, as they hang under the eaves in late autumn. From one the lowest have been eaten.
        for (int i = 0; i < 12; i++)
        {
            int s = i % 2 == 0 ? 1 : -1, k = i / 2; float x = s * (1.9f + .50f * k + .12f * Dice(i, 81)), z = .10f + .32f * (Dice(i, 82) - .3f), step = .47f, top = 8.15f - .18f * (k % 3); int many = 5 + (int)(4 * Dice(i, 83)); m.Tube(Looks.Rope, [new(x, 9.35f, z), new(x, top, z), new(x + .03f, top - step * many, z)], _ => .025f, null, 3);
            for (int n = 0; n < many - (i == 3 ? 3 : 0); n++) { float r = .25f * (.88f + .24f * Dice(i * 11 + n, 84)); var tint = Vector3.Lerp(new(1.05f, .25f, .02f), new(.98f, .42f, .035f), Dice(i * 7 + n, 85)); m.Turned(Looks.Fruit, new(x + .05f * (Dice(n + i * 5, 86) - .5f), top - step * n, z), [new(0, -r * .85f), new(r * .72f, -r * .55f), new(r, 0), new(r * .70f, r * .55f), new(0, r * .62f)], tint, 8); m.Turned(Looks.Leafy, new(x, top - step * n + r * .56f, z), [new(r * .55f, 0), new(0, .06f)], new(1.4f), 5); }
        }
        // And a wreath of them round his hat.
        for (int i = 0; i < 16; i++) { float a = i * MathF.Tau / 16; m.Stone(Looks.Fruit, new(MathF.Cos(a) * 1.72f, 12.62f + .17f * MathF.Cos(a), MathF.Sin(a) * 1.72f - .05f), new(.40f, .36f, .40f), i, .1f, Vector3.Lerp(new(1.05f, .25f, .02f), new(.98f, .42f, .035f), Dice(i, 87)), 7); }
    }, 7) { Plain = 90, Casts = 0b0011 };

    // ---------------------------------------------------------------- the ribbons over the carps, and the bibs of the small lanterns

    private static readonly House Streamer = new("sign-streamer", (m, _, _) =>
    {
        Vector3[] dyes = [new(.10f, .38f, .22f), new(1.1f, .08f, .05f), new(1.15f, .66f, .08f), new(1.5f, 1.45f, 1.35f), new(.07f, .12f, .46f)];
        m.Tube(Looks.Rope, [.. Enumerable.Range(0, 13).Select(i => { float a = i * MathF.Tau / 12; return new Vector3(0, MathF.Cos(a) * .6f, MathF.Sin(a) * .6f); })], _ => .05f, null, 4);
        for (int k = 0; k < 5; k++) { float a = k * MathF.Tau / 5 + .3f; m.Sheet(Cloth, (u, v) => new(8.2f * u * (1 - .03f * k), MathF.Cos(a) * .6f * (1 - .4f * u) + .32f * u * MathF.Sin(u * 9 + k * 1.3f), MathF.Sin(a) * .6f + (v - .5f) * .85f * (1 - .2f * u) + .45f * u * MathF.Sin(u * 7 + k * 2.1f)), 16, 1, Vector3.UnitY, (u, v) => new(u * 8, v * .5f), (u, _) => new(dyes[k] * (1.25f - .45f * MathF.Abs(MathF.Sin(u * 9 + k * 1.3f))), 1)); }
    }, 5) { Throws = false };
    private static void Streams(Canvas canvas, Vector3 foot, float blows) { float t = canvas.Time; Streamer.Draw(canvas, Matrix4x4.CreateRotationX(.25f * MathF.Sin(t * 1.3f)) * Matrix4x4.CreateRotationZ(-.06f + .06f * MathF.Sin(t * .9f)) * Matrix4x4.CreateRotationY(blows + .12f * MathF.Sin(t * .7f) - MathF.PI / 2) * Matrix4x4.CreateTranslation(foot + new Vector3(0, Mast - .9f, 0)), RenderPass.Color, moves: true); }

    private static readonly House Bib = new("sign-bib", (m, _, _) =>
    {
        m.Tube(Looks.Dyed, [.. Enumerable.Range(0, 13).Select(i => { float a = i * MathF.Tau / 12; return new Vector3(MathF.Cos(a) * .29f, 1.22f, MathF.Sin(a) * .29f); })], _ => .035f, null, 5);
        m.Sheet(Looks.Dyed, (u, v) => { float a = MathF.PI / 2 + (u - .5f) * (1.9f - .5f * v); float r = .30f + .13f * v; return new(MathF.Cos(a) * r, 1.22f - .58f * v * (1 - .5f * (u * 2 - 1) * (u * 2 - 1) * v), MathF.Sin(a) * r); }, 8, 4, Vector3.UnitZ, (u, v) => new(u * .8f, v * .6f), (_, v) => new(Vector3.One * (1.25f - .3f * v), 1));
    }, 1) { Casts = 0b0001 };

    // ---------------------------------------------------------------- what hangs in the gate, in its own metres: X goes across the road and -Z to the ferry

    private const float Under = 7.75f, Behind = .05f;
    private static void Hangs(Canvas canvas, ProjectGame w, Matrix4x4 at)
    {
        float t = canvas.Time; switch (w.Fact("sign.now.gate"))
        {
            case "settled": Umbrellas.Draw(canvas, at); break;
            case "bound": Ladles.Draw(canvas, at); break;
            case "": Blessed.Draw(canvas, at); break;
            case "killed": Cloths.Draw(canvas, Matrix4x4.CreateTranslation(0, -Under, -Behind) * Matrix4x4.CreateRotationX(.10f * MathF.Sin(t * .7f) + .05f * MathF.Sin(t * 1.9f)) * Matrix4x4.CreateTranslation(0, Under, Behind) * at, RenderPass.Color, moves: true); break;
        }
    }
    private static float Place6(int i) => (i - 2.5f) * .84f;

    private static readonly House Umbrellas = new("sign-gate-umbrellas", (m, _, _) =>
    {
        // Six open umbrellas of oiled paper, tied to the beam like wheels, so that one sees them from both sides of the gate.
        Vector3[] dyes = [new(.10f, .20f, .52f), new(1.25f, .74f, .10f), new(.95f, .10f, .05f), new(.16f, .46f, .28f), new(1.35f, 1.25f, 1.05f), new(.46f, .16f, .42f)]; m.Log(Looks.Bamboo, new(-4.2f, Under - .05f, Behind), new(4.2f, Under - .05f, Behind), .07f, .07f, default, null, .02f, 7);
        for (int i = 0; i < 6; i++)
        {
            float wide = .84f + .08f * Dice(i, 91); var mid = new Vector3(Place6(i) + (i % 2 == 0 ? .21f : -.21f), Under - 1.0f - 1.30f * (i % 2), Behind); var lean = Quaternion.CreateFromYawPitchRoll(.22f * (Dice(i, 92) - .5f), .24f, i); Vector3 P(float a, float r) => mid + Vector3.Transform(new(MathF.Cos(a) * r * wide, MathF.Sin(a) * r * wide, -.30f * (1 - r)), lean);
            for (int k = 0; k < 16; k++) { float a = k * MathF.Tau / 16, b = a + MathF.Tau / 16; float[] rows = [0, .30f, .62f, .90f, 1]; for (int j = 0; j < 4; j++) { float tone = (j == 3 ? .42f : j == 1 && i % 2 == 1 ? 1.35f : 1) * (k % 2 == 0 ? 1.12f : .84f) * (.9f + .2f * Dice(i * 97 + k * 5 + j, 93)); m.Quad(Cloth, P(a, rows[j]), P(a, rows[j + 1]), P(b, rows[j + 1]), P(b, rows[j]), Vector3.Transform(-Vector3.UnitZ, lean), new(dyes[i] * tone, 1), new(k * .2f, rows[j]), new(k * .2f, rows[j + 1]), new(k * .2f + .2f, rows[j + 1]), new(k * .2f + .2f, rows[j])); } if (k % 2 == 0) m.Tube(Looks.Bamboo, [P(a, .05f) + new Vector3(0, 0, .03f), P(a, 1.02f) + new Vector3(0, 0, .03f)], _ => .014f, null, 3); }
            m.Log(Looks.Bamboo, mid + Vector3.Transform(new(0, 0, -.40f), lean), mid + Vector3.Transform(new(0, 0, .62f), lean), .035f, .030f, default, null, 0, 6); m.Tube(Looks.Rope, [mid, new(mid.X, Under, Behind)], _ => .022f, null, 3);
        }
    }, 6) { Plain = 90, Casts = 0b0011 };

    private static readonly House Ladles = new("sign-gate-ladles", (m, _, _) =>
    {
        // Ladles as long as a man, for those who ask for one, and through each of them one sees the sky.
        m.Log(Looks.Bamboo, new(-4.2f, Under - .05f, Behind), new(4.2f, Under - .05f, Behind), .07f, .07f, default, null, .02f, 7);
        for (int i = 0; i < 6; i++)
        {
            float x = Place6(i), low = Under - 2.55f - .30f * Dice(i, 94), lean = .10f * (Dice(i, 95) - .5f); var top = new Vector3(x, Under - .20f, Behind); var cup = new Vector3(x + lean, low, Behind); m.Lash(Looks.Rope, top + new Vector3(0, .10f, 0), Vector3.UnitY, .07f, .03f, 3); m.Log(Looks.Cedar, top, cup + new Vector3(0, .44f, 0), .055f, .060f, default, new(1.35f, 1.1f, .8f), .02f, 6);
            // The cup lies on its side, as a ladle that was hung up by its handle does not, so that one can look through.
            var turn = Quaternion.CreateFromYawPitchRoll(.5f * (Dice(i, 96) - .5f), MathF.PI / 2 - .25f, 0); Vector3 P(float a, float r, float y) => cup + Vector3.Transform(new(MathF.Cos(a) * r, y, MathF.Sin(a) * r), turn);
            foreach (int s in (int[])[1, -1]) m.Sheet(Looks.Cedar, (u, v) => P(u * MathF.Tau * s, s > 0 ? .46f : .37f, (v - .5f) * .6f), 14, 1, Vector3.UnitY, (u, v) => new(u * 2, v * .6f), (u, _) => new(new Vector3(1.45f, 1.15f, .80f) * (s > 0 ? .85f + .3f * Dice((int)(u * 14) + i * 15, 99) : .55f), 1), (u, _, n) => { var d = Vector3.Transform(new(MathF.Cos(u * MathF.Tau * s) * s, 0, MathF.Sin(u * MathF.Tau * s) * s), turn); return Vector3.Dot(n, d) < 0 ? -n : n; });
            foreach (float y in (float[])[-.29f, .29f]) m.Tube(Looks.Cedar, [.. Enumerable.Range(0, 15).Select(k => P(k * MathF.Tau / 14, .415f, y))], _ => .055f, new(1.6f, 1.25f, .85f), 5); foreach (float y in (float[])[-.18f, .18f]) m.Tube(Looks.Bamboo, [.. Enumerable.Range(0, 15).Select(k => P(k * MathF.Tau / 14, .47f, y))], _ => .03f, null, 4);
        }
    }, 6) { Plain = 90, Casts = 0b0011 };

    private static readonly House Cloths = new("sign-gate-cloths", (m, _, _) =>
    {
        // Six white cloths, each with a knot at its end.
        for (int i = 0; i < 6; i++)
        {
            float x = Place6(i), high = 2.9f + .7f * Dice(i, 97); Vector3 On(float u, float v) => new(x + (u - .5f) * (.70f - .44f * v * v * v) + .05f * MathF.Sin(v * 6 + i), Under - high * v, Behind + .10f * MathF.Sin(v * 5 + i * 1.7f) + .07f * MathF.Sin(u * 9 + v * 2));
            m.Sheet(Cloth, On, 5, 9, Vector3.UnitZ, (u, v) => new(u, v * 4), (u, v) => new(new Vector3(1.55f, 1.60f, 1.72f) * (.72f + .30f * MathF.Abs(MathF.Cos(u * 9 + i)) + .12f * Dice((int)(v * 9) + i * 11, 98)), 1)); var end = On(.5f, 1); m.Stone(Cloth, end, new(.34f, .30f, .28f), i, .3f, new(1.5f, 1.55f, 1.65f), 8); foreach (int s in (int[])[-1, 1]) m.Sheet(Cloth, (u, v) => end + new Vector3(s * (.05f + .16f * v) + (u - .5f) * (.10f + .22f * v), -.10f - .62f * v, .05f * s), 2, 3, Vector3.UnitZ, (u, v) => new(u * .3f, v), (_, v) => new(new Vector3(1.5f, 1.55f, 1.65f) * (1 - .25f * v), 1));
        }
    }, 6) { Throws = false };

    // ---------------------------------------------------------------- what has become of the great wheel for the wind. It stands in metres from its foot and looks toward Z

    private static readonly Vector2[] Pegs = [.. Enumerable.Range(0, 6).Select(i => { float a = i * MathF.Tau / 6; return new Vector2(MathF.Cos(a), MathF.Sin(a)) * (5.6f + .5f * (i % 2)); })];
    private static void Around(Canvas canvas, string how, Matrix4x4 at) { if (how == "bound") Ropes.Draw(canvas, at); if (how == "settled") Dolls.Draw(canvas, at); }

    private static readonly House Ropes = new("sign-wheel-ropes", (m, _, _) =>
    {
        // Ropes from the blades down to pegs, with white paper, and one as thick as an arm round the middle: it does not turn any more.
        float hub = Stick * 3.7f; for (int i = 0; i < 6; i++)
        {
            float a = .4f + (i * 2 + 1) * MathF.Tau / 12; var top = new Vector3(MathF.Cos(a) * 3.0f, hub + MathF.Sin(a) * 3.0f, .95f); var peg = new Vector3(top.X * 1.55f, 0, i % 2 == 0 ? 3.6f : -3.2f); Vector3 On(float t) => Vector3.Lerp(top, peg + new Vector3(0, .55f, 0), t) - new Vector3(0, .8f * t * (1 - t), 0); m.Tube(Looks.Rope, [.. Enumerable.Range(0, 7).Select(k => On(k / 6f))], _ => .050f, new(1.3f, 1.25f, 1.1f), 5); m.Log(Looks.Cedar, peg - new Vector3(0, .7f, 0), peg + new Vector3(0, .75f, 0), .11f, .09f, default, null, .05f, 6);
            m.Tube(Looks.Rope, [top, new(MathF.Cos(a) * .4f, hub + MathF.Sin(a) * .4f, 1.05f)], _ => .055f, new(1.3f, 1.25f, 1.1f), 5); for (int k = 1; k < 4; k++) { var p = On(k / 5f); for (int j = 0; j < 3; j++) { float x = (j % 2 == 0 ? 1 : -1) * .13f; m.Quad(Looks.Paper, p + new Vector3(x - .18f, -.34f * j, .03f * j), p + new Vector3(x + .18f, -.34f * j, .03f * j), p + new Vector3(x + .18f, -.34f * j - .37f, .03f * j), p + new Vector3(x - .18f, -.34f * j - .37f, .03f * j), Vector3.UnitZ, new(1.25f, 1.25f, 1.25f, 1), default, new(.3f, 0), new(.3f, .4f), new(0, .4f)); } }
        }
        m.Tube(Looks.Rope, [.. Enumerable.Range(0, 17).Select(i => { float a = i * MathF.Tau / 16; return new Vector3(MathF.Cos(a) * .62f, hub + MathF.Sin(a) * .62f, 1.12f); })], _ => .17f, new(1.35f, 1.25f, 1.0f), 7, (t, a) => 1 + .15f * MathF.Sin(a * 2 + t * 50));
    }, 9) { Plain = 90, Casts = 0b0011 };

    private static readonly House Dolls = new("sign-wheel-dolls", (m, _, _) =>
    {
        // Monkeys of red cloth, as grandmothers sew them for children, on ropes from the stick down to six posts. They have no faces.
        float high = Stick * 3.7f - .55f; for (int i = 0; i < 6; i++)
        {
            var post = new Vector3(Pegs[i].X, 2.5f, Pegs[i].Y); m.Bamboo(Looks.Bamboo, post with { Y = -.6f }, post + new Vector3(0, .15f, 0), .05f, null, 6); var top = new Vector3(0, high, -.12f); Vector3 On(float t) => Vector3.Lerp(top, post, t) - new Vector3(0, 2.2f * t * (1 - t), 0); m.Tube(Looks.Rope, [.. Enumerable.Range(0, 11).Select(k => On(k / 10f))], _ => .030f, null, 4);
            for (int k = 0; k < 6; k++)
            {
                var hook = On((k + 1.1f) / 6.6f); var was = m.At; m.At = Matrix4x4.CreateScale(1.15f + .25f * Dice(i * 7 + k, 101)) * Matrix4x4.CreateRotationZ(.5f * (Dice(i * 7 + k, 102) - .5f)) * Matrix4x4.CreateRotationY(MathF.Atan2(post.X, post.Z) + .9f * (Dice(i * 7 + k, 103) - .5f) + k * MathF.PI) * Matrix4x4.CreateTranslation(hook - new Vector3(0, .22f, 0)); float tone = .85f + .4f * Dice(i * 7 + k, 104); var red = new Vector3(1.5f, .95f, .85f) * tone;
                m.Tube(Looks.Rope, [new(0, .25f, 0), new(0, 0, 0)], _ => .015f, null, 3); m.Stone(Looks.Dyed, new(0, -.13f, 0), new(.32f, .28f, .28f), k, .05f, red, 8); m.Stone(Looks.Dyed, new(0, -.43f, 0), new(.34f, .40f, .26f), k, .05f, red, 8); foreach (int s in (int[])[-1, 1]) { m.Tube(Looks.Dyed, [new(s * .08f, -.34f, 0), new(s * .40f, -.18f, .05f)], t => .085f - .05f * t, red, 5); m.Tube(Looks.Dyed, [new(s * .08f, -.54f, 0), new(s * .34f, -.86f, .05f)], t => .095f - .055f * t, red, 5); }
                m.Quad(Looks.Indigo, new(-.13f, -.30f, .145f), new(.13f, -.30f, .145f), new(.17f, -.58f, .165f), new(-.17f, -.58f, .165f), Vector3.UnitZ, new(1.1f, 1.1f, 1.2f, 1), default, new(.3f, 0), new(.3f, .3f), new(0, .3f)); m.At = was;
            }
        }
    }, 8) { Plain = 90, Casts = 0b0011 };

    // ---------------------------------------------------------------- who stands beside the man of snow. Somebody had begun a second one from the first day on

    private static readonly Vector2 Second = Next(-5.0f, .9f);
    private static Vector2 Next(float x, float z) { var (at, _) = Spots[Snow]; var to = Eyes[7].Eye - at; to /= MathF.Sqrt(to.X * to.X + to.Y * to.Y); return at + new Vector2(to.Y, -to.X) * x + to * z; }
    private static void Follows(Canvas canvas, ProjectGame w, Matrix4x4 man, float yaw)
    {
        string how = w.Fact("sign.now.snow"); var foot = Ground.On(new(Second.X, 0, Second.Y)); var at = Matrix4x4.CreateRotationY(yaw) * Matrix4x4.CreateTranslation(foot); if (how == "bound") Icicles.Draw(canvas, man); if (how == "settled") { Wife.Draw(canvas, at); return; } Began.Draw(canvas, at); if (how == "killed") Girl.Draw(canvas, at);
    }
    /// <summary>A ball of snow, laid on in the same strokes as the man.</summary>
    private static void Snowball(Maker m, Vector3 at, Vector3 r, int seed, int round = 20) => m.Sheet(Heap, (u, v) => { float a = u * MathF.Tau, b = (v - .5f) * MathF.PI; var d = new Vector3(MathF.Cos(b) * MathF.Cos(a), MathF.Sin(b), MathF.Cos(b) * MathF.Sin(a)); return at + d * r * (1 + .05f * Maker.Wave(d.X * 2.3f + d.Y + seed, d.Z * 2.3f - d.Y, 1831)); }, round, round / 2, Vector3.UnitY, (u, v) => new(u * 6, v * 3), (u, v) => { float k = .82f + .26f * Dice((int)(u * round) % round * 3 + (int)(v * round / 2) * 101 + seed, 31) - .18f * (1 - v); return new(k * .94f, k * .98f, k * 1.03f, 1); }, (u, v, n) => { float a = u * MathF.Tau, b = (v - .5f) * MathF.PI; var d = new Vector3(MathF.Cos(b) * MathF.Cos(a), MathF.Sin(b), MathF.Cos(b) * MathF.Sin(a)); return Vector3.Dot(n, d) < 0 ? -n : n; });

    private static readonly House Began = new("sign-snow-ball", (m, _, _) => { Snowball(m, new(0, 1.0f, 0), new(1.32f, 1.22f, 1.32f), 11, 24); Snowball(m, new(1.15f, .15f, 1.25f), new(.42f, .38f, .42f), 12, 12); }, 2) { Plain = 60, Casts = 0b0011 };

    private static readonly House Wife = new("sign-snow-wife", (m, _, _) =>
    {
        // She is slender, leans toward him, and has hair of black straw down to the ground.
        Vector3 Axis(float y) => new(.030f * y * y, y, 0); Vector2[] rows = [new(1.32f, -.25f), new(1.28f, .45f), new(1.05f, 1.4f), new(.80f, 2.35f), new(.74f, 2.75f), new(.90f, 3.35f), new(.84f, 3.85f), new(.38f, 4.20f)];
        Vector2 Row(float v) { float k = v * (rows.Length - 1); int i = Math.Min((int)k, rows.Length - 2); return Vector2.Lerp(rows[i], rows[i + 1], k - i); }
        m.Sheet(Heap, (u, v) => { var p = Row(v); float a = u * MathF.Tau; return Axis(p.Y) + new Vector3(MathF.Cos(a) * p.X, 0, MathF.Sin(a) * p.X * .92f) * (1 + .04f * MathF.Sin(a * 5 + v * 6) * (1 - v)); }, 24, 14, Vector3.UnitY, (u, v) => new(u * 6, v * 5), (u, v) => { float k = .84f + .26f * Dice((int)(u * 24) % 24 * 3 + (int)(v * 14) * 101, 111) - .15f * (1 - v); return new(k * .94f, k * .98f, k * 1.03f, 1); }, (u, _, n) => { float a = u * MathF.Tau; return Vector3.Dot(n, new(MathF.Cos(a), .1f, MathF.Sin(a))) < 0 ? -n : n; });
        var head = Axis(4.75f) + new Vector3(.05f, 0, .05f); Snowball(m, head, new(.80f, .84f, .80f), 13, 20); var hair = new Vector3(.75f, .78f, 1.0f);
        // The hair: a cap, parted in the middle, and one long fall behind her.
        m.Sheet(Looks.Coal, (u, v) => { float round = u * MathF.Tau, face = MathF.Max(0, MathF.Cos(round)), down = v * float.Lerp(1.95f, .78f + .25f * MathF.Abs(MathF.Sin(round)), face); return head + new Vector3(MathF.Sin(round) * MathF.Sin(down) * .90f, MathF.Cos(down) * .95f, MathF.Cos(round) * MathF.Sin(down) * .90f - .03f); }, 22, 5, Vector3.UnitY, (u, v) => new(u * 5, v), (u, _) => new(hair * (.7f + .6f * Dice((int)(u * 22), 112)), 1), (u, v, n) => { var d = new Vector3(MathF.Sin(u * MathF.Tau) * v, 1.1f - v, MathF.Cos(u * MathF.Tau) * v); return Vector3.Dot(n, d) < 0 ? -n : n; });
        for (int i = 0; i < 34; i++) { float a = MathF.PI * 1.5f + (i / 33f - .5f) * 3.9f; var d = new Vector3(MathF.Cos(a), 0, MathF.Sin(a)); float low = .7f + 1.6f * MathF.Abs(i / 33f - .5f) + .3f * Dice(i, 113); var p = Row(.25f); m.Tube(Looks.Coal, [head + d * .78f + new Vector3(0, .15f, 0), Axis(3.8f) + d * .98f, Axis(2.6f) + d * .95f, Axis(low) + d * (1.34f - .12f * low)], t => .13f - .06f * t, hair * (.7f + .6f * Dice(i, 114)), 4); }
        foreach (int s in (int[])[-1, 1]) { var e = head + new Vector3(s * .28f, .06f, .745f); m.Tube(Looks.Dark, [e + new Vector3(-.13f, 0, 0), e + new Vector3(0, -.06f, .03f), e + new Vector3(.13f, 0, -.01f)], _ => .035f, null, 5); } m.Stone(Looks.Dyed, head + new Vector3(.02f, -.36f, .72f), new(.17f, .08f, .06f), 1, .1f, new(1.4f, .9f, .8f), 7); m.Stone(Looks.Cedar, head + new Vector3(.52f, .55f, .30f), new(.42f, .22f, .10f), .5f, .05f, new(1.5f, .95f, .4f), 7);
        // A towel of the bath round her neck, and a twig with a cup that she holds out to him.
        m.Tube(Looks.Indigo, [.. Enumerable.Range(0, 17).Select(i => { float a = i * MathF.Tau / 16; return Axis(4.02f) + new Vector3(MathF.Cos(a) * .72f, .05f * MathF.Sin(a * 2), MathF.Sin(a) * .70f); })], _ => .15f, new(1.5f, 1.6f, 1.9f), 7); foreach (int k in (int[])[0, 1]) m.Sheet(Looks.Indigo, (u, v) => Axis(4.0f) + new Vector3(-.18f + .34f * k + (u - .5f) * .34f, -(1.25f - .3f * k) * v, .74f + .16f * v), 2, 4, Vector3.UnitZ, (u, v) => new(u * .4f, v), (_, v) => new((v > .72f && v < .88f ? new Vector3(3.2f) : new Vector3(1.5f, 1.6f, 1.9f)), 1));
        var hand = new Vector3(1.95f, 3.55f, .95f); m.Log(Looks.Cedar, Axis(3.35f) + new Vector3(.6f, 0, .45f), hand, .075f, .05f, new(0, -.15f, 0), new(.45f, .38f, .33f), .1f, 6); for (int i = -1; i < 2; i++) m.Log(Looks.Cedar, hand - new Vector3(.15f, 0, 0), hand + new Vector3(.18f, .08f, .18f * i), .035f, .02f, default, new(.45f, .38f, .33f), .1f, 5); m.Turned(Looks.Black, hand + new Vector3(.05f, .07f, 0), [new(.12f, 0), new(.24f, .10f), new(.27f, .34f), new(.22f, .32f), new(.0f, .24f)], new(1.7f, 1.0f, .75f), 12);
    }, 3.4f) { Plain = 60, Casts = 0b0011 };

    private static readonly House Girl = new("sign-snow-girl", (m, _, _) =>
    {
        // A child of snow has climbed on the ball. It holds a hand over its eyes and looks down the road.
        Snowball(m, new(0, 2.65f, 0), new(.62f, .68f, .58f), 14, 16); var head = new Vector3(.03f, 3.62f, .06f); Snowball(m, head, new(.50f, .48f, .48f), 15, 16); foreach (int s in (int[])[-1, 1]) m.Stone(Looks.Dark, head + new Vector3(s * .17f, .04f, .46f), new(.12f, .14f, .08f), s, .3f, null, 7); m.Stone(Looks.Dark, head + new Vector3(0, -.20f, .45f), new(.10f, .12f, .06f), 1, .1f, null, 7);
        m.Turned(Looks.Dyed, head + new Vector3(0, .12f, -.04f), [new(.54f, 0), new(.50f, .22f), new(.30f, .44f), new(0, .52f)], null, 14, Quaternion.CreateFromAxisAngle(Vector3.UnitX, -.25f), .02f); m.Stone(Heap, head + new Vector3(0, .66f, -.20f), new(.22f, .22f, .22f), 1, .2f, new(1.05f), 8); foreach (int s in (int[])[-1, 1]) m.Tube(Looks.Coal, [head + new Vector3(s * .44f, .10f, -.05f), head + new Vector3(s * .56f, -.25f, .06f), head + new Vector3(s * .52f, -.62f, .12f)], t => .10f - .05f * t, new(.75f, .78f, 1.0f), 5);
        void Twig(params Vector3[] way) { m.Tube(Looks.Cedar, way, t => .05f - .02f * t, new(.45f, .38f, .33f), 5); var end = way[^1]; var d = Vector3.Normalize(end - way[^2]); for (int i = -1; i < 2; i++) m.Tube(Looks.Cedar, [end, end + d * .18f + new Vector3(0, .07f * i, .05f * i)], _ => .018f, new(.45f, .38f, .33f), 4); }
        Twig(new(.50f, 2.85f, .1f), new(.98f, 3.35f, .35f), new(.34f, 3.86f, .58f)); Twig(new(-.50f, 2.80f, .1f), new(-1.05f, 2.55f, .30f), new(-1.20f, 2.20f, .55f));
    }, 2.4f) { Plain = 60, Casts = 0b0011 };

    private static readonly Look Clear = new("canvas", default) { Plain = new(new(.50f, .74f, .95f, 1), .0f, .22f) };
    private static readonly House Icicles = new("sign-snow-ice", (m, _, _) =>
    {
        // Ice hangs from the tub, from his chin and from both arms, down into the snow.
        void One(Vector3 top, float length, float thick, int k) => m.Turned(Clear, top - new Vector3(0, length, 0), [new(0, 0), new(thick * .35f, length * .30f), new(thick * .62f, length * .62f), new(thick, length)], Vector3.One * (.85f + .4f * Dice(k, 121)), 6, null, .02f);
        var tub = new Vector3(.27f, 7.43f, .05f); for (int i = 0; i < 26; i++) { float a = i * MathF.Tau / 26 + .1f * Dice(i, 122); bool face = MathF.Sin(a) > .55f; One(tub + new Vector3(MathF.Cos(a) * 1.30f, .10f - .20f * MathF.Cos(a), MathF.Sin(a) * 1.30f), face ? .35f + .35f * Dice(i, 123) : .8f + 1.6f * Dice(i, 123), .10f + .07f * Dice(i, 124), i); }
        foreach (int s in (int[])[-1, 1]) for (int i = 0; i < 9; i++) { float t = .18f + i * .095f; var p = s > 0 ? Vector3.Lerp(new(2.0f, 3.4f, .3f), new(4.3f, 5.2f, .9f), t) : Vector3.Lerp(new(-2.0f, 3.4f, .3f), new(-4.1f, 4.4f, 1.0f), t); One(p, MathF.Min(p.Y - .3f, .9f + 2.3f * Dice(i * 2 + s, 125)), .11f + .08f * Dice(i, 126), 40 + i * 2 + s); }
        for (int i = 0; i < 9; i++) { float x = (i - 4) * .30f; One(new(.12f + x, 4.62f + .05f * i % .1f, 1.55f - .12f * MathF.Abs(i - 4)), .6f + 1.1f * Dice(i, 127) * (1 - .12f * MathF.Abs(i - 4)), .11f, 80 + i); } One(new(.12f, 5.50f, 2.30f), .38f, .07f, 99);
    }, 5) { Plain = 70, Casts = 0b0011 };
}
