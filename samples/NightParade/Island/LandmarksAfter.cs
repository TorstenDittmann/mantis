using System.Numerics;
using Mantis.Core;
using Mantis.Rendering;
using MantisProject.Homes;
using static MantisProject.Exact;

namespace MantisProject.Island;

/// <summary>
/// Three of the large things beside the roads change with what the player has done, so that one sees it from afar when one comes by again. What has become of the ape hangs on the scarecrow before Momiji.
/// At the mast between the tea and the silk a carp more flies after the first contracts. On the stair out of Yunomori a small lantern burns for each great one whom the player has met to the end.
/// Somebody does that while nobody looks: whoever stands near it sees it as it was. Facts: "sign.now.crow", "sign.now.fish", "sign.now.lamps", and "sign.read.X" for what one has looked at.
/// </summary>
internal static partial class Landmarks
{
    private const float Away = 240;
    private static readonly int[] Hoisted = [0, 0, 1, 2, 4, 6];
    /// <summary>From the stair one looks down to Yunomori.</summary>
    private static readonly float Down = MathF.Atan2(-1427.1f + 1296, -302.7f + 341);

    public static void Tick(ProjectGame w)
    {
        if (w.Chapter != Chapter.Free || w.Tick % 60 != 7) return; var foot = Foot.Value; var from = w.Hunter.Feet;
        void Now(string fact, int spot, string value) { if (w.Fact(fact) != value && Far(from, foot[spot]) > Away) w.Facts[fact] = value; }
        if (w.Fact("hunt.ape") is "killed" or "bound" or "settled") Now("sign.now.crow", Crow, w.Fact("hunt.ape"));
        int done = Tale.Echo.Ended(w), fish = 0; foreach (int need in Hoisted) if (done >= need) fish++; if (fish > Flying(w)) Now("sign.now.fish", Carps, $"{fish}");
        int lamps = Math.Min(Tale.Eve.Met(w), Stair.Length); if (lamps > Burning(w)) Now("sign.now.lamps", Lamp, $"{lamps}");
    }

    private static House? Worn(ProjectGame w) => w.Fact("sign.now.crow") switch { "killed" => Hide, "bound" => Likeness, "settled" => Strings, _ => null };
    /// <summary>How many carps hang at the mast. The sixth is no carp, but the five ribbons above them.</summary>
    private static int Flying(ProjectGame w) => int.TryParse(w.Fact("sign.now.fish"), out int n) ? n : 2;
    private static int Burning(ProjectGame w) => int.TryParse(w.Fact("sign.now.lamps"), out int n) ? n : 0;

    private static void Set(ProjectGame w, string[] words)
    {
        if (words.Length < 3) return; if (words[1] == "crow") w.Facts["sign.now.crow"] = words[2]; if (words[1] == "carps") w.Facts["sign.now.fish"] = words[2]; if (words[1] == "lamp") w.Facts["sign.now.lamps"] = words[2];
    }

    /// <summary>What there is to look at since the last time.</summary>
    private static Handle? News(ProjectGame w, Vector3 from)
    {
        var foot = Foot.Value;
        foreach (int spot in (int[])[Crow, Carps, Lamp])
        {
            var (name, now) = spot switch { Crow => ("crow", w.Fact("sign.now.crow")), Carps => ("fish", w.Fact("sign.now.fish")), _ => ("lamps", w.Fact("sign.now.lamps")) }; if (now == "" || w.Fact("sign.read." + name) == now || w.Fact("sign." + spot) == "") continue;
            var at = foot[spot]; if (Far(from, at) > 7) continue; var to = Flat(from - at); if (to.X * to.X + to.Z * to.Z < .01f) to = new(1, 0, 0); at += Scale(Unit(to), spot == Lamp ? 2.0f : spot == Crow ? .4f : .75f) + new Vector3(0, 1.25f, 0); if (Far(from, at) > 4) continue;
            var (text, sound, says) = (name, now) switch
            {
                ("crow", "killed") => ("Look up at the hide", "cloth", "They have hung it round him, hair outwards. It was meant to help. The crows sit on it, because it is warm."),
                ("crow", "bound") => ("Look at the paper on his chest", "cloth", "A child has painted it from your scroll. Everybody who goes out to the fields bows to it, and nobody says why."),
                ("crow", _) => ("Count the persimmons", "cloth", "From one string the lowest three are gone. Whoever took them has hung the stalks back up."),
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
}
