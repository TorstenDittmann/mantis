using System.Numerics;
using static System.MathF;
using static MantisProject.Homes.Things;

namespace MantisProject.Homes;

/// <summary>What people have put before their houses and into their shops, in the space of one house: X along its front, Z out to the street.</summary>
internal static class Dress
{
    private const float Ken = Townhouse.Ken, Sill = Townhouse.Raised;
    private static float Dice(int k) => Maker.Dice(k, 450);

    public static void House(Townhouse h, Maker shell, Maker fine)
    {
        float x = h.X, z = h.Z; int seed = h.Seed;
        for (int i = 0; i < h.Front.Length; i++)
        {
            float a = -x + i * Ken; int k = seed * 23 + i;
            switch (h.Front[i])
            {
                case Opening.Shop: Wares(h.Trade, fine, a, z, k); break;
                case Opening.Bars when h.Outline == Outline.Headman && i < 2 || h.Outline == Outline.Washing && i == 2: break; case Opening.Bars: Before(shell, fine, a, z, k, h.Channel); break;
                case Opening.Wall: if (Dice(k) > .4f) Put(shell, new(a + .2f, 0, z + .26f), 0, m => Firewood(m, 1.4f, .92f, .36f)); else { Ladder(shell, new(a + .5f, 0, z + .55f), new(a + .56f, 2.62f, z + .10f)); Put(shell, new(a + 1.25f, 0, z + .27f), .4f, m => Tub(m, .19f, .30f)); } break;
                case Opening.Door: Put(fine, new(a + .60f, .225f, z + .60f), 1.45f + .3f * Dice(k), m => Sandal(m, .25f)); Put(fine, new(a + .74f, .225f, z + .62f), 1.62f, m => Sandal(m, .25f)); if (Dice(k + 1) > .5f) Put(shell, new(a + Ken - .12f, 0, z + .34f), .2f, Broom, -.10f); break;
            }
        }
        // Persimmons under the roof, on every third house in a long row.
        if (seed % 3 == 0) for (int i = 0; i < h.Front.Length * 6; i++) if (Dice(seed + i) > .12f && !(h.Trade == Trade.Tea && i < 6)) Put(fine, new(-x + .2f + i * .3f, Townhouse.First - .10f, z + .84f), i, m => Persimmons(m, .74f + .18f * Dice(seed * 3 + i), i + seed));
        // What stands along the side that one sees from the street.
        foreach (int s in (int[])[-1, 1])
        {
            float side = s * (x + .06f); int k = seed * 41 + s; if (Dice(k) < .45f) Put(shell, new(side + s * .22f, 0, z - .8f), PI / 2, m => Firewood(m, 1.9f, 1.25f, .38f)); else { Put(shell, new(side + s * .34f, 0, z - .7f), 1, m => Tub(m, .29f, .62f, false, .8f)); Put(shell, new(side + s * .30f, 0, z - 1.5f), 1, m => Tub(m, .22f, .34f)); }
            if (Dice(k + 5) > .4f) for (int i = 0; i < 3; i++) shell.Bamboo(Looks.Bamboo, new(side + s * (.10f + .07f * i), .02f, z - 2.6f - i * .05f), new(side + s * .05f, 3.1f + .3f * i, z - 3.1f - i * .2f), .024f, null, 7); else Hoes(shell, side, s, z);
        }
        if (h.Trade != Trade.None) Sign(shell, h.Trade, new(-x + Ken * (Array.IndexOf(h.Front, Opening.Shop) + .02f), Townhouse.First - .05f, z + 1.02f));
        if (h.Trade == Trade.Tea) { Contracts(fine, -x + .02f, z); Stair(shell, h); }
    }
    private static void Hoes(Maker m, float side, int s, float z) { for (int i = 0; i < 3; i++) Put(m, new(side + s * .30f, 0, z - 2.5f - i * .32f), i * .7f, i == 1 ? Broom : Hoe, 0, s * .16f); }

    private static void Before(Maker shell, Maker fine, float a, float z, int k, bool channel)
    {
        // Where the water runs along the wall there is room for a bucket and for pots, and no more.
        float d = Dice(k); if (channel) { if (d < .5f) { Put(shell, new(a + .42f, 0, z + .24f), .4f, m => Tub(m, .17f, .27f, true, .7f)); Put(shell, new(a + .92f, 0, z + .23f), 1.1f, m => Tub(m, .16f, .25f, true)); } else if (d < .85f) Pots(shell, a + .5f, z - .17f); return; }
        if (d < .28f) { Put(shell, new(a + .9f, 0, z + .48f), .02f, m => Bench(m, 1.35f)); if (Dice(k + 2) > .5f) Put(fine, new(a + .55f, .40f, z + .46f), .3f, m => Flask(m)); }
        else if (d < .46f) { Put(shell, new(a + .42f, 0, z + .27f), .4f, m => Tub(m, .19f, .28f, true, .7f)); Put(shell, new(a + .95f, 0, z + .26f), 1.1f, m => Tub(m, .19f, .28f, true)); }
        else if (d < .62f) { Put(fine, new(a + .50f, 0, z + .50f), 0, m => Heap(m, .27f, .17f, k)); Put(fine, new(a + 1.12f, 0, z + .46f), 0, m => Heap(m, .23f, .15f, k + 9)); }
        else if (d < .80f) { Put(shell, new(a + .95f, .0f, z + .44f), .1f, Bale); Put(shell, new(a + 1.0f, .44f, z + .43f), -.06f, Bale); }
        else { Put(shell, new(a + .5f, 0, z + .42f), .6f, m => Jar(m, .62f)); Pots(shell, a + 1.2f, z); }
    }
    private static void Pots(Maker m, float x, float z) { for (int i = 0; i < 2; i++) { float r = .15f - .03f * i; Put(m, new(x + i * .32f, 0, z + .40f + .1f * i), i, q => { q.Turned(Looks.Jar, default, [new(0, 0), new(r * .7f, 0), new(r, r * 1.3f), new(r * 1.06f, r * 1.4f), new(r * .9f, r * 1.4f), new(r * .85f, r * 1.2f), new(0, r * 1.15f)], new Vector3(1.1f, .8f, .6f), 20); for (int s = 0; s < 26; s++) { float a = s * 2.4f, w = r * .7f * Dice(s + i * 40), hh = .18f + .16f * Dice(s + 90 + i); q.Stalk(Looks.Green, new(Cos(a) * w, r * 1.15f, Sin(a) * w), new(Cos(a) * (w + .10f), r * 1.15f + hh, Sin(a) * (w + .10f)), .004f, new(.7f, .9f, .5f), new(0, -.03f, 0)); } }); } }

    /// <summary>A shallow basket heaped with persimmons.</summary>
    private static void Heap(Maker m, float r, float high, int seed)
    {
        m.Turned(Looks.Bamboo, default, [new(0, .01f), new(r * .72f, 0), new(r * .92f, high * .6f), new(r, high), new(r * .97f, high), new(r * .88f, high * .55f), new(0, .03f)], new(.8f, .72f, .62f), 26); m.Lash(Looks.Bamboo, new(0, high - .01f, 0), Vector3.UnitY, r * .985f, .006f, 2, false);
        for (int i = 0; i < 34; i++) { float q = Sqrt((i + .5f) / 34), a = i * 2.399f + seed; var at = new Vector3(Cos(a) * q * r * .86f, high * .62f + (1 - q * q) * high * .62f + .02f * Dice(seed + i), Sin(a) * q * r * .86f); One(m, at, .034f + .006f * Dice(seed * 3 + i), seed + i); }
    }
    /// <summary>A dish with persimmons.</summary>
    public static void Five(Maker m) { m.Turned(Looks.Bowl, default, [new(0, .004f), new(.05f, 0), new(.10f, .020f), new(.102f, .024f), new(.05f, .010f), new(0, .010f)], null, 24); for (int i = 0; i < 4; i++) One(m, new Vector3(.042f * Cos(i * 2.09f), .045f, .042f * Sin(i * 2.09f)) * (i == 3 ? 0 : 1) + new Vector3(0, i == 3 ? .09f : 0, 0), .034f, i + 5); }
    private static void One(Maker m, Vector3 at, float s, int k)
    {
        var tint = Vector3.Lerp(new(.86f, .20f, .018f), new(.72f, .30f, .03f), Dice(k * 5)); m.Turned(Looks.Fruit, at, [new(0, -.78f * s), new(.6f * s, -.66f * s), new(.98f * s, -.15f * s), new(.96f * s, .25f * s), new(.6f * s, .62f * s), new(0, .56f * s)], tint, 8, Quaternion.CreateFromYawPitchRoll(k, .7f * (Dice(k) - .5f), .7f * (Dice(k + 3) - .5f)));
        m.Turned(Looks.Leafy, at + new Vector3(0, s * .60f, 0), [new(0, 0), new(s * .44f, -.02f * s), new(s * .40f, .03f * s), new(0, .08f * s)], null, 5);
    }
    private static void Ladder(Maker m, Vector3 a, Vector3 b) { var side = new Vector3(.19f, 0, 0); foreach (int s in (int[])[-1, 1]) m.Bamboo(Looks.Bamboo, a + side * s, b + side * s * .85f, .022f, null, 7); for (float t = .1f; t < .97f; t += .125f) { var p = Vector3.Lerp(a, b, t) + new Vector3(0, 0, .02f); m.Log(Looks.Hinoki, p - side * 1.15f, p + side * 1.15f, .014f, .013f, default, new(.8f, .7f, .6f), .03f, 6); foreach (int s in (int[])[-1, 1]) m.Lash(Looks.Rope, p + side * s * .96f, Vector3.UnitY, .024f, .004f, 2, false); } }

    // ---------------------------------------------------------------- shops

    private static void Wares(Trade trade, Maker m, float a, float z, int k)
    {
        float y = Sill + .02f; switch (trade)
        {
            case Trade.Dye:
                // Bolts of cloth on two shelves, and folded piles at the front.
                foreach (float s in (float[])[.55f, 1.10f]) { m.Timber(Looks.Smoked, new(a + .08f, y + s, z - 1.52f), new(a + Ken - .08f, y + s, z - 1.52f), .30f, .03f, Vector3.UnitZ, null, .001f); for (int i = 0; i < 12; i++) if (Dice(k * 3 + i + (int)(s * 9)) > .15f) { float r = .045f + .015f * Dice(k + i); m.Tube(Tone(k + i + (int)(s * 7)), [new(a + .18f + i * .128f, y + s + .015f + r, z - 1.66f), new(a + .18f + i * .128f, y + s + .015f + r, z - 1.38f + .03f * Dice(i))], _ => r, null, 12, (t, turn) => 1 + .02f * Sin(turn * 9), 0, true); } }
                for (int i = 0; i < 3; i++) for (int j = 0; j < 3 + (int)(4 * Dice(k + i)); j++) m.Box(Tone(k + i * 5 + j), new(.36f, .036f, .28f), new Vector3(a + .36f + i * .54f, y + .018f + j * .036f, z - .42f), null, .015f, .05f * (Dice(k + i + j * 3) - .5f)); break;
            case Trade.Paper:
                for (int i = 0; i < 4; i++) { float h = .06f + .20f * Dice(k + i); for (int j = 0; j < 4; j++) m.Box(Looks.Sheet, new(.33f, h / 4 - .002f, .24f), new Vector3(a + .26f + i * .42f, y + h / 4 * (j + .5f), z - .40f), new Vector3(.95f, .88f, .74f) * (.85f + .2f * Dice(i + j)), .003f, .05f * (Dice(k + i * 3 + j) - .5f)); }
                for (int i = 0; i < 9; i++) m.Tube(Looks.Sheet, [new(a + .25f + .16f * i, y, z - 1.40f), new(a + .22f + .165f * i, y + .75f + .2f * Dice(i + k), z - 1.56f)], _ => .028f, new(.92f, .86f, .72f), 10, null, 0, true); foreach (float p in (float[])[.55f, 1.3f]) { Lantern(m, new(a + p, Townhouse.First - .52f, z - .7f), .16f, Looks.Pane); } break;
            case Trade.Pots:
                for (int i = 0; i < 9; i++) { float s = .10f + .12f * Dice(k + i); int row = i % 3; Put(m, new(a + .25f + (i / 3) * .62f + .1f * Dice(i), y, z - .30f - row * .42f), i, q => { if (i % 2 == 0) Bowl(q, i % 4 == 0 ? Looks.Celadon : Looks.Bowl, s * .8f, s * .7f); else Flask(q, s * 1.7f, i % 3 == 0 ? Looks.Celadon : null); }); } break;
            case Trade.Tea:
                foreach (int s in (int[])[0, 1]) Put(m, new(a + .52f + s * .85f, y, z - 1.05f), 0, Seat); if (a > -2) Put(m, new(a + .95f, y, z - .50f), .1f, q => Tray(q, false)); m.Turned(Looks.Stove, new(a + .30f, y, z - .34f), [new(0, 0), new(.15f, 0), new(.17f, .12f), new(.16f, .22f), new(.13f, .22f), new(.12f, .12f), new(0, .10f)], null, 24); Put(m, new(a + .30f, y + .30f, z - .34f), .6f, TeaKettle);
                for (int i = 0; i < 6; i++) Put(m, new(a + .7f + i * .14f, y + 1.10f, z - 1.54f), i, q => Flask(q, .15f + .06f * Dice(i + k))); m.Timber(Looks.Smoked, new(a + .08f, y + 1.09f, z - 1.54f), new(a + Ken - .08f, y + 1.09f, z - 1.54f), .22f, .03f, Vector3.UnitZ, null, .001f); break;
            case Trade.Combs: Combs(m, a, z); break;
        }
    }
    private static Look Tone(int k) => (k * 7 % 5) switch { 0 => Looks.Indigo, 1 => Looks.Dyed, 2 => Looks.Linen, 3 => Looks.Plum, _ => Looks.Dyed };

    private static readonly string[] Years = ["七", "十四", "二十一", "二十八", "三十五", "四十二", "四十九"];
    /// <summary>Granny Suma's shop: combs on a cloth, tools, and on the wall seven pegs with nothing on them, each with its year. In the drawer below lies the eighth.</summary>
    private static void Combs(Maker m, float a, float z)
    {
        float y = Sill + .02f; m.Box(Looks.Border, new(1.1f, .012f, .44f), new Vector3(a + .95f, y + .006f, z - .36f), new(3, 2.4f, 2.6f), .004f); for (int i = 0; i < 10; i++) { var at = new Vector3(a + .52f + i % 5 * .20f, y + .016f, z - .26f - i / 5 * .19f); Put(m, at, .2f * (Dice(i + 60) - .5f), q => Hairpiece(q, .085f + .035f * Dice(i + 70), new Vector3(1.05f, .92f, .78f) * (.6f + .5f * Dice(i + 80))), -PI / 2 + .06f); }
        // The board is a lighter piece of wood, wiped every day.
        m.Timber(Looks.Clean, new(a + .14f, y + 0.86f, z - 1.665f), new(a + Ken - .14f, y + 0.86f, z - 1.665f), .52f, .025f, Vector3.UnitY, new(.92f, .80f, .64f), .001f); for (int i = 0; i < 7; i++) { float px = a + .30f + i * .20f; m.Tube(Looks.Hinoki, [new(px, y + 0.98f, z - 1.65f), new(px, y + 1.00f, z - 1.585f)], _ => .0075f, new(.7f, .55f, .4f), 8, null, 0, true); m.Flat(Looks.Sheet, new(px - .035f, y + .665f, z - 1.6515f), new(.07f, 0, 0), new(0, .23f, 0), Vector3.UnitZ, new(.92f, .84f, .66f)); string t = Years[i] + "年"; float s = .20f / t.Length / 1.12f; Brushed.Write(m, t, new(px - s / 2, y + 0.88f, z - 1.6505f), new(s, 0, 0), new(0, -s, 0), .13f); }
        // The chest with its lowest drawer pulled out a hand wide.
        Put(m, new(a + .52f, y, z - 1.42f), 0, q => Chest(q, .62f, .46f, .34f)); m.Box(Looks.Floor, new(.54f, .012f, .16f), new Vector3(a + .52f, y + .075f, z - 1.17f), new(1.0f, .78f, .6f)); foreach (int s in (int[])[-1, 1]) m.Box(Looks.Floor, new(.012f, .07f, .16f), new Vector3(a + .52f + s * .264f, y + .10f, z - 1.17f), new(1.0f, .78f, .6f)); m.Box(Looks.Floor, new(.54f, .085f, .018f), new Vector3(a + .52f, y + .10f, z - 1.085f), new(1.25f, .95f, .72f)); Put(m, new(a + .52f, y + .086f, z - 1.15f), .12f, q => Hairpiece(q, .11f), -PI / 2 + .1f); m.Flat(Looks.Sheet, new(a + .62f, y + .084f, z - 1.23f), new(.05f, 0, 0), new(0, 0, .11f), Vector3.UnitY); Brushed.Write(m, "千代", new(a + .626f, y + .0845f, z - 1.225f), new(.038f, 0, 0), new(0, 0, .044f), .14f);
        // The low bench at which she saws teeth, with shavings round it.
        m.Box(Looks.Floor, new(.46f, .12f, .26f), new Vector3(a + 1.34f, y + .06f, z - 1.05f), null, .006f); m.Box(Looks.Comb, new(.13f, .014f, .07f), new Vector3(a + 1.32f, y + .127f, z - 1.03f), null, .003f, .3f); m.Timber(Looks.Steel, new(a + 1.18f, y + .125f, z - 1.12f), new(a + 1.42f, y + .125f, z - 1.14f), .035f, .003f, Vector3.UnitZ); m.Tube(Looks.Hinoki, [new(a + 1.42f, y + .126f, z - 1.14f), new(a + 1.53f, y + .128f, z - 1.15f)], _ => .011f, null, 8, null, 0, true); for (int i = 0; i < 90; i++) { float q = Dice(i + 300) * Tau, r = .30f * Sqrt(Dice(i + 400)); var p = new Vector3(a + 1.34f + Cos(q) * r, y + .003f, z - .92f + Sin(q) * r * .7f); m.Stalk(Looks.Comb, p, p + new Vector3(.02f * Sin(i), .006f * Dice(i), .02f * Cos(i)), .0016f, new(1, .9f, .7f)); } Put(m, new(a + 1.36f, y, z - .74f), 0, Seat);
    }

    /// <summary>A board that hangs across the way, with what they sell cut out of wood.</summary>
    private static void Sign(Maker m, Trade trade, Vector3 at)
    {
        m.Timber(Looks.Cedar, at + new Vector3(0, .02f, -.95f), at + new Vector3(0, .02f, .12f), .06f, .06f, Vector3.UnitX, new(.5f, .45f, .4f), .002f); foreach (float s in (float[])[-.18f, .0f]) m.Cord(Looks.Rope, .004f, at + new Vector3(0, 0, s), at + new Vector3(0, -.11f, s)); m.Timber(Looks.Floor, at + new Vector3(0, -.10f, -.09f), at + new Vector3(0, -.68f, -.09f), .34f, .032f, Vector3.UnitZ, new(.95f, .78f, .6f), .002f); m.Timber(Looks.Smoked, at + new Vector3(0, -.09f, -.29f), at + new Vector3(0, -.09f, .11f), .05f, .05f, Vector3.UnitY);
        string word = trade switch { Trade.Combs => "櫛", Trade.Tea => "酒", _ => "" }; foreach (int s in (int[])[-1, 1])
        {
            var out_ = new Vector3(s * .018f, 0, 0); var c = at + new Vector3(0, -.39f, -.09f) + out_; if (word != "") Brushed.Write(m, word, c + new Vector3(0, .13f, s * .13f), new(0, 0, -s * .26f), new(0, -.26f, 0), .12f); else if (trade == Trade.Dye) { for (int k = 0; k < 3; k++) m.Box(Looks.Dyed, new(.006f, .30f, .055f), c + new Vector3(0, 0, (k - 1) * .075f)); }
            else m.Add(trade == Trade.Paper ? Looks.Sheet : Looks.Celadon, Mantis.Rendering.Solid.RoundedBox(new(.008f, .22f, .16f), .003f).Mesh, Matrix4x4.CreateTranslation(c), new(.95f, .88f, .74f));
        }
    }
    /// <summary>A round lantern of paper on a cord.</summary>
    public static void Lantern(Maker m, Vector3 at, float r, Look paper, float cord = .24f)
    {
        float h = r * 1.25f; Vector3 At(float u, float v) { float a = u * Tau, y = (v * 2 - 1) * h, w = r * Sqrt(Max(.12f, 1 - .84f * Pow(y / h, 2))) + .075f * r * Abs(Sin(v * 5 * PI)); return at + new Vector3(w * Cos(a), y, w * Sin(a)); }
        m.Sheet(paper, At, m.Coarse ? 7 : 14, m.Coarse ? 5 : 15, Vector3.UnitY, (u, v) => new(u * r * 6.3f, v * h * 2), (_, v) => new(Vector3.One * (.5f + .7f * Exp(-Pow((v - .38f) * 3.2f, 2))), 1), (u, v, n) => { var o = (At(u, v) - at) with { Y = 0 }; return Vector3.Dot(n, o) < 0 ? -n : n; }); foreach (int s in (int[])[-1, 1]) m.Turned(Looks.Black, at + new Vector3(0, s * h - .010f, 0), [new(r * .36f, 0), new(r * .44f, .002f), new(r * .44f, .020f), new(r * .36f, .022f)], null, 9); m.Cord(Looks.Rope, .004f, at + new Vector3(0, h, 0), at + new Vector3(0, h + cord, 0));
    }

    // ---------------------------------------------------------------- the teahouse

    /// <summary>The board with contracts: strips of paper, one nail each, the oldest rained white. One of them asks if anybody is left.</summary>
    private static void Contracts(Maker m, float a, float z)
    {
        // It hangs on the bars, in front of them.
        float low = .95f, high = 2.05f, o = z + .39f; m.Box(Looks.Grime, new(1.60f, high - low, .035f), new Vector3(a + .9f, (low + high) / 2, o), new(1.5f, 1.4f, 1.3f)); m.Timber(Looks.Smoked, new(a + .04f, high + .04f, o + .05f), new(a + 1.76f, high + .04f, o + .05f), .05f, .20f, Vector3.UnitY, null, .003f); foreach (int s in (int[])[-1, 1]) m.Timber(Looks.Smoked, new(a + .9f + s * .81f, low - .08f, o), new(a + .9f + s * .81f, high + .02f, o), .06f, .06f);
        // In the middle there is room for the one that is still wanted.
        for (int i = 0; i < 15; i++)
        {
            if (i is 11 or 12) continue; float w = .105f + .05f * Dice(i + 500), h = .30f + .20f * Dice(i + 510), x = a + .24f + (i % 8) * .175f + .03f * Dice(i + 520), y = (i < 8 ? high - .07f : high - .60f) - .05f * Dice(i + 530), old = i == 13 ? 1 : Dice(i + 540), lean = .10f * (Dice(i + 550) - .5f), curl = i == 3 ? 0 : .05f * Dice(i + 560); int k = i;
            var tint = Vector3.Lerp(new(.98f, .88f, .68f), new(.62f, .60f, .55f), old); m.Sheet(Looks.Sheet, (u, v) => new(x + (u - .5f) * w + lean * v * h, y - v * h, o + .021f + .002f * (k % 3) + curl * v * v * (.4f + .6f * u)), 4, 8, Vector3.UnitZ, (u, v) => new(u * w + k, v * h), (_, v) => new(tint * (1 - .2f * v), 1)); m.Turned(Looks.Iron, new(x, y - .022f, o + .024f), [new(0, .004f), new(.005f, .003f), new(.006f, 0)], null, 8, Quaternion.CreateFromAxisAngle(Vector3.UnitX, PI / 2));
            if (i == 3) Brushed.Write(m, "頼人", new(x - .042f, y - .05f, o + .030f), new(.084f, 0, 0), new(0, -.10f, 0), .13f); else if (old < .86f) for (int c = 0; c < 2; c++) Brushed.Scrawl(m, new(x + .012f - c * .048f, y - .055f, o + .028f), new(.030f, 0, 0), new(0, -.030f, 0), i * 5 + c, 4 + (int)(3 * Dice(i + c)));
        }
    }
    /// <summary>How high the room above the teahouse lies, how far its stair runs, and in how many steps one bumps into it.</summary>
    public const float Rise = 3.18f, Run = 3.1f; public const int Steps = 8;
    /// <summary>The middle of the stair, and where its foot is.</summary>
    public static (float X, float Z) Foot(Townhouse h) => (-h.X - .62f, h.Z + .6f);
    /// <summary>The stair on the outside, up to the room that is yours, and its small landing.</summary>
    private static void Stair(Maker m, Townhouse h)
    {
        var grey = new Vector3(.62f, .56f, .5f); var (x, z) = Foot(h); Vector3 On(float t, float s) => new(x + s, t * Rise, z - t * Run); foreach (float s in (float[])[-.42f, .42f]) m.Timber(Looks.Cedar, On(0, s) + new Vector3(0, .02f, .1f), On(1, s), .05f, .24f, Vector3.UnitX, grey, .004f);
        // Each tread is worn in its middle, where everybody steps, and the ninth has been replaced.
        int n = 13; for (int i = 1; i <= n; i++) { var p = On(i / (float)n, 0); m.Timber(Looks.Floor, p + new Vector3(-.42f, -.02f, 0), p + new Vector3(.42f, -.02f, 0), .26f, .035f, Vector3.UnitZ, i == 9 ? new(1.5f, 1.32f, 1.1f) : new(1.0f, .88f, .76f), .002f); if (i != 9) m.Flat(Looks.Rubbed, p + new Vector3(-.20f, -.0015f, -.02f), new(.40f, 0, 0), new(0, 0, .148f), Vector3.UnitY, new(.62f, .54f, .46f), 4, 2); }
        foreach (float t in (float[])[.02f, .5f, 1]) m.Timber(Looks.Cedar, On(t, -.47f), On(t, -.47f) + new Vector3(0, .95f, 0), .07f, .07f, null, grey, .003f); m.Log(Looks.Floor, On(0, -.47f) + new Vector3(0, .97f, .15f), On(1, -.47f) + new Vector3(0, .97f, 0), .030f, .028f, default, new(1.0f, .86f, .72f), .02f, 9);
        // The landing on two posts, with a rail.
        float end = z - Run; for (int i = 0; i < 5; i++) m.Timber(Looks.Floor, new(x - .50f, Rise - .02f, end - .12f - i * .22f), new(x + .56f, Rise - .02f, end - .12f - i * .22f), .215f, .04f, Vector3.UnitZ, new(1.0f, .88f, .76f), .003f);
        foreach (float q in (float[])[-.05f, -1.05f]) { m.Timber(Looks.Cedar, new(x - .46f, 0, end + q), new(x - .46f, Rise + .95f, end + q), .10f, .10f, null, grey, .005f); m.Timber(Looks.Cedar, new(x + .55f, Rise - .10f, end + q), new(x - .5f, Rise - .10f, end + q), .10f, .12f, null, grey, .004f); } foreach (float y in (float[])[.5f, .93f]) { m.Timber(Looks.Cedar, new(x - .46f, Rise + y, end - .05f), new(x - .46f, Rise + y, end - 1.05f), .05f, .05f, null, grey, .002f); m.Timber(Looks.Cedar, new(x - .46f, Rise + y, end - 1.05f), new(x + .55f, Rise + y, end - 1.05f), .05f, .05f, null, grey, .002f); }
    }

    /// <summary>What the headman wants people to see: his account book on a low desk in the porch, open at the seventh autumn.</summary>
    public static void Accounts(Maker m, float a, float z)
    {
        float y = Sill + .02f; Put(m, new(a + .9f, y, z - .75f), 0, q => { q.Box(Looks.Floor, new(.86f, .028f, .40f), new Vector3(0, .30f, 0), new(.8f, .6f, .46f), .006f); foreach (int s in (int[])[-1, 1]) q.Box(Looks.Floor, new(.03f, .29f, .34f), new Vector3(s * .36f, .145f, 0), new(.75f, .56f, .42f)); });
        foreach (int s in (int[])[-1, 1]) { m.Sheet(Looks.Sheet, (u, v) => new(a + .86f + s * u * .20f, y + .322f + .020f * Sin(u * PI * .9f) * (1 - .5f * u), z - .88f + v * .27f), 8, 4, Vector3.UnitY, (u, v) => new(u * .2f, v * .27f), (u, _) => new(new Vector3(.94f, .86f, .70f) * (.55f + .45f * Min(1, u * 5)), 1)); for (int c = 0; c < 5; c++) { float x = a + .86f + s * (.105f) + (c - 2) * .036f, u = Abs(x - a - .86f) / .20f; Brushed.Scrawl(m, new(x - .012f, y + .3245f + .020f * Sin(u * PI * .9f) * (1 - .5f * u), z - .86f), new(.024f, 0, 0), new(0, 0, .027f), 900 + c + s * 10, c == 0 && s < 0 ? 3 : 6); } } Brushed.Write(m, "櫛", new(a + .672f, y + .3345f, z - .74f), new(.030f, 0, 0), new(0, 0, .030f), .15f, Looks.Brush);
        Put(m, new(a + 1.22f, y + .314f, z - .72f), 0, Ink); Put(m, new(a + .9f, y, z - 1.25f), 0, Seat); for (int i = 0; i < 5; i++) m.Box(Looks.Border, new(.20f, .022f, .27f), new Vector3(a + .36f, y + .011f + i * .023f, z - 1.4f), new(2, 2, 2), .004f, .1f * (Dice(i + 700) - .5f)); Put(m, new(a + 1.55f, y, z - 1.35f), .3f, Lamp);
    }
    private static void Ink(Maker m) { m.Box(Looks.Black, new(.075f, .018f, .125f), new Vector3(0, .009f, 0)); m.Tube(Looks.Bamboo, [new(.055f, .006f, -.08f), new(.060f, .006f, .09f)], _ => .0042f, null, 7, null, 0, true); m.Tube(Looks.Brush, [new(.060f, .006f, .09f), new(.061f, .006f, .115f)], t => .0045f * (1.05f - t), null, 7, null, 0, true); }
}
