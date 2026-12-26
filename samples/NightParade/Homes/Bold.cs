using System.Numerics;
using static System.MathF;
using static MantisProject.Homes.Things;

namespace MantisProject.Homes;

/// <summary>The three houses of Momiji that somebody built by himself, and that one knows by their outline.</summary>
internal enum Outline { None, Headman, Lamps, Washing }

/// <summary>
/// The same plan as every house of the street, but with the hand of somebody who took the thickest trunks he had: posts as they grew on stones as large as a sheep, boards of which no two are equal, few bars, and a deep roof of thatch whose eaves hang low.
/// The headman has a loaf as broad as a barn, whoever lights the lamps a crooked hat, and over the washing the ridge has sunk in under its smoke hood.
/// </summary>
internal sealed partial class Townhouse
{
    public Outline Outline;
    private bool Hat => Outline == Outline.Lamps; private bool Sunk => Outline == Outline.Washing; private bool Great => Outline == Outline.Headman;
    private static readonly Vector3 Trunk = new(.56f, .55f, .52f), Brown = new(.42f, .36f, .33f), Silver = new(.80f, .70f, .62f);
    private float Roll(int k) => Maker.Dice(seed * 91 + k, 430);

    /// <summary>How far its eaves stand out in front and at the sides, how steep it is, and how thick the straw lies.</summary>
    private (float Out, float Wide, float Steep, float Thick, float Top, float Gable) Straw => Outline switch { Outline.Headman => (1.15f, 1.35f, .92f, .82f, .62f, .60f), Outline.Lamps => (1.10f, 1.20f, 1.26f, .78f, .26f, .74f), _ => (1.20f, 1.40f, .80f, .92f, .60f, .62f) };
    private ThatchRoof Reeds
    {
        get
        {
            var s = Straw; float deep = Z + s.Out, eave = Plate + .16f + s.Thick - (s.Out - .22f) * s.Steep, ridge = eave + (deep - .24f) * s.Steep;
            return new() { Long = X + s.Wide, Deep = deep, Eave = eave, Ridge = ridge, Gable = float.Lerp(eave, ridge, s.Gable), Top = X * s.Top, Thick = s.Thick, Hand = .42f };
        }
    }
    private const float Flue = -.45f;
    /// <summary>Where the smoke comes out above the washing.</summary>
    public Vector3 Hood => Grown(new(Flue, Reeds.Ridge + .72f, 0));
    /// <summary>What the years have done to the roof: one leans, one hangs, one has sunk in.</summary>
    private Vector3 Grown(Vector3 p)
    {
        var r = Reeds; float up = Math.Clamp((p.Y - r.Eave) / (r.Ridge - r.Eave), 0, 1.3f), far = Math.Clamp(p.X / r.Long, -1.1f, 1.1f), low = Math.Clamp(1 - up * 2.2f, 0, 1);
        if (Hat) return p + new Vector3(1.05f * up * up, -.10f * far * (1 - up) + .10f * Sin(p.X * 1.1f) * low, .16f * up * up);
        if (Sunk) return p + new Vector3(0, -.62f * up * Exp(-Pow((far + .10f) / .34f, 2)) + .10f * up - .22f * far * far * low - .10f * Max(0, far) * low, 0);
        return p + new Vector3(0, -.30f * up * (1 - far * far * 1.6f) + .24f * Pow(Abs(far), 3) * low, 0);
    }

    private void Strong(Maker shell, Maker fine, Maker day, Maker night)
    {
        float x = X, z = Z, plate = Plate; int n = front.Length; bool spare = shell.Spare; shell.Spare = true;
        // Every post is a trunk with its own bend, thick at the foot, on a stone of its own.
        void Post(float px, float pz, int k, bool door) { Foot(shell, new(px, 0, pz), k); float r = (door ? .125f : .150f) + .035f * Roll(k); shell.Log(Looks.Pillar, new(px + .05f * (Roll(k + 1) - .5f), .24f, pz), new(px, plate + .1f, pz), r * 1.12f, r * .78f, door ? new(0, 0, .03f) : new(.10f * (Roll(k + 2) - .5f), 0, Sign(pz) * .05f), Trunk * (.85f + .3f * Roll(k + 3)), .09f, 9); }
        for (int i = 0; i <= n; i++) foreach (int s in (int[])[-1, 1]) Post(-x + i * Ken, s * (z + .05f), i * 7 + s + 9, s > 0 && (i < n && front[i] == Opening.Door || i > 0 && front[i - 1] == Opening.Door));
        for (int i = 1; i < Deep; i++) foreach (int s in (int[])[-1, 1]) Post(s * (x + .05f), -z + i * Ken, i * 7 + s + 120, false);
        // Sills, and beams that one had to turn until they lay: they come out past the corners.
        foreach (int s in (int[])[-1, 1])
        {
            shell.Timber(Looks.Damp, new(-x - .1f, .27f, s * z), new(x + .1f, .25f, s * z), .22f, .20f, Vector3.UnitZ, Brown * 1.3f, .010f, new(0, -.03f, 0)); shell.Timber(Looks.Damp, new(s * x, .27f, -z), new(s * x, .25f, z), .20f, .20f, Vector3.UnitX, Brown * 1.3f, .010f, new(0, -.03f, 0));
            shell.Log(Looks.Pillar, new(-x - .62f, plate, s * (z + .06f)), new(x + .70f, plate + .02f, s * (z + .06f)), .20f, .15f, new(0, .06f, 0), Trunk * .8f, .08f, 10); shell.Log(Looks.Pillar, new(s * (x + .02f), plate - .12f, -z - .55f), new(s * (x + .02f), plate - .10f, z + .62f), .17f, .20f, new(0, -.05f, 0), Trunk * .8f, .08f, 10);
        }
        // One trunk over the whole front. It is the largest thing the house has, and it goes its own way.
        bool left = Roll(4) > .5f; float thick = Great ? .27f : .22f, y0 = Tall ? First - .02f : Lintel + .29f; shell.Log(Looks.Pillar, new(left ? -x - .78f : x + .78f, y0 + .04f, z + .17f), new(left ? x + .66f : -x - .66f, y0 - .02f, z + .17f), thick, thick * .66f, new(0, Great ? .20f : .13f, .03f), Trunk * 1.1f, .10f, 12);
        // The sides: broad boards below, a wall above, and one crooked brace across it.
        float wall = plate + .16f; foreach (int s in (int[])[-1, 1])
        {
            for (int i = 0; i < Deep; i++) { var b = s < 0 ? Farmhouse.Left(-z + i * Ken, -x) : Farmhouse.Right(z - i * Ken, x); float board = Great ? 1.75f : 1.45f; Planks(shell, b, board, i * 13 + s * 5 + 40); Plaster(shell, b, board - .1f, wall); }
            shell.Log(Looks.Pillar, new(s * (x + .05f), 1.7f, -z + .2f), new(s * (x + .05f), plate - .1f, z - .3f), .10f, .13f, new(0, .26f, 0), Trunk * .75f, .09f, 8); if (Tall) shell.Log(Looks.Pillar, new(s * (x + .04f), First, -z), new(s * (x + .04f), First + .06f, z), .14f, .16f, new(0, .08f, 0), Trunk * .75f, .08f, 8);
        }
        for (int i = 0; i < n; i++) { var b = Farmhouse.Back(x - i * Ken, -z); Planks(shell, b, 1.75f, i * 11 + 90); Plaster(shell, b, 1.65f, wall); }
        for (int i = 0; i < n; i++)
        {
            var b = Farmhouse.Front(-x + i * Ken, z); switch (front[i])
            {
                case Opening.Bars: Few(shell, day, night, b, i); break;
                case Opening.Wall: Planks(shell, b, 1.25f, i * 17 + 3); Plaster(shell, b, 1.15f, First); break;
                default: Bay(shell, fine, day, night, i); break;
            }
            if (!Tall) Plaster(shell, b, First - .05f, wall);
        }
        if (Tall) { Lids(shell); Above(shell, day, night); }
        shell.Spare = spare; Thatched(shell, fine);
    }
    private static float Sign(float v) => v < 0 ? -1 : 1;

    /// <summary>A field stone, half in the earth. Moss sits on some.</summary>
    private void Foot(Maker m, Vector3 at, int k) { float r = .86f + .36f * Roll(k + 300); m.Stone(Looks.Field, at + new Vector3(.08f * (Roll(k + 301) - .5f), .06f + .03f * Roll(k + 302), .10f * Sign(at.Z) * Roll(k + 303)), new(r, .54f + .12f * Roll(k + 304), r * (.72f + .2f * Roll(k + 305))), Roll(k + 306) * 6, .85f, new Vector3(.95f, .98f, 1.04f) * (.8f + .35f * Roll(k + 307)), 9); }

    /// <summary>Four or five boards, and no two equal: each has its own width, its own end and its own lean.</summary>
    private void Planks(Maker m, Farmhouse.Bay b, float high, int k)
    {
        for (float q = .03f; q < Ken - .10f;)
        {
            k++; float w = .20f + .27f * Roll(k + 400); if (q + w > Ken - .22f) w = Ken - .03f - q; float lean = .035f * (Roll(k + 401) - .5f), top = high + .16f * (Roll(k + 402) - .5f), off = .060f + .026f * Roll(k + 403);
            m.Timber(Boards, b.On(q + w / 2 - lean, .20f + .07f * Roll(k + 404), off), b.On(q + w / 2 + lean, top, off), w - .012f, .045f, b.Along, Silver * (.60f + .62f * Roll(k + 405)), .005f); q += w;
        }
        m.Timber(Looks.Smoked, b.On(-.02f, high - .20f, .115f), b.On(Ken + .02f, high - .17f + .05f * Roll(k), .115f), .13f, .07f, Vector3.UnitY, Trunk * 1.3f, .008f, new(0, .03f, 0));
    }
    /// <summary>A wall in one plane, brighter in its middle. Rain has splashed its foot.</summary>
    private void Plaster(Maker m, Farmhouse.Bay b, float low, float high) => m.Flat(Wall, b.On(0, low, .020f), b.Along * Ken, new(0, high - low, 0), b.Out, null, 3, 3, .012f, p => { float v = Math.Clamp((p.Y - low) / Max(.2f, high - low), 0, 1); return new(Vector3.Lerp(new(.88f, .82f, .76f), new(1.02f, 1, .97f), v) * (1 - .22f * v * v), 1); });

    /// <summary>A window of bars that one can count: thick, bent a little, with different gaps.</summary>
    private void Few(Maker m, Maker day, Maker night, Farmhouse.Bay b, int i)
    {
        const float o = .15f; int k = i * 19 + 500; Planks(m, b, .66f, k); Glow(day, night, b, .05f, .72f, Ken - .10f, First - .92f, .03f, .55f + .45f * Maker.Dice(seed * 17 + i, 402));
        m.Timber(Looks.Smoked, b.On(-.04f, .74f, o + .03f), b.On(Ken + .04f, .72f + .04f * Roll(k), o + .03f), .16f, .26f, Vector3.UnitY, Trunk * 1.5f, .010f, new(0, -.02f, 0)); m.Timber(Looks.Smoked, b.On(0, 1.52f + .1f * Roll(k + 1), o - .03f), b.On(Ken, 1.50f + .1f * Roll(k + 2), o - .03f), .10f, .07f, Vector3.UnitY, Trunk * 1.2f, .006f);
        int bars = 6 + (int)(2 * Roll(k + 3)); for (int j = 0; j < bars; j++) { float q = .16f + (Ken - .32f) * (j + .55f * (Roll(k + 10 + j) - .5f)) / (bars - 1), lean = .05f * (Roll(k + 30 + j) - .5f); m.Timber(Looks.Smoked, b.On(q - lean, .78f, o + .03f), b.On(q + lean, First - .08f, o + .03f), .066f + .055f * Roll(k + 50 + j), .06f, b.Along, Brown * (1.5f + .9f * Roll(k + 70 + j)), .006f, b.Along * (.04f * (Roll(k + 90 + j) - .5f))); }
    }

    /// <summary>The small roof over the ground floor: planks as long as a man in two layers, weighted with stones that two men carried.</summary>
    private void Lids(Maker m)
    {
        const float reach = 1.42f, fall = .46f; float y = First + .50f, end = X + .55f; for (int i = 0; i <= front.Length; i++) { float px = -X + i * Ken; m.Log(Looks.Pillar, new(px, First + .26f, Z), new(px + .06f * (Roll(i + 600) - .5f), First - .10f, Z + reach - .12f), .10f, .08f, new(0, .05f, 0), Trunk * .8f, .06f, 7); m.Log(Looks.Pillar, new(px, First - .72f, Z + .10f), new(px, First - .08f, Z + .92f), .085f, .070f, new(0, -.13f, .03f), Trunk * .8f, .06f, 7); }
        m.Log(Looks.Pillar, new(-end - .1f, First - .02f, Z + reach - .28f), new(end + .16f, First + .02f, Z + reach - .28f), .085f, .11f, new(0, .05f, 0), Trunk, .08f, 8);
        for (int layer = 0; layer < 2; layer++) for (float q = -end; q < end - .1f;)
        {
            int k = 700 + layer * 200 + (int)((q + end) * 9); float w = Min(.30f + .34f * Roll(k), end - q + .02f), a = layer == 0 ? .44f : 0, b = layer == 0 ? 1 + .09f * (Roll(k + 1) - .3f) : .58f + .10f * Roll(k + 1), up = layer * .062f + .02f * Roll(k + 2), warp = .03f * (Roll(k + 3) - .4f);
            m.Timber(Looks.Cedar, new(q + w / 2, y - fall * a + up, Z + .02f + reach * a), new(q + w / 2 + .03f * (Roll(k + 4) - .5f), y - fall * b + up + warp, Z + .02f + reach * b), w - .015f, .055f, Vector3.UnitX, new Vector3(.92f, .82f, .76f) * (.55f + .60f * Roll(k + 5)), .005f); q += w;
        }
        for (int i = 0; i < front.Length + 1; i++) { float t = .50f + .06f * Roll(i + 940), r = .30f + .20f * Roll(i + 950), px = -X + .3f + i * (X * 2 - .6f) / front.Length + .7f * (Roll(i + 960) - .5f); m.Stone(Looks.Field, new(px, y - fall * t + .13f, Z + reach * t), new(r * 1.35f, r * .72f, r), i * 1.7f, .8f, new Vector3(.95f, .98f, 1.04f) * (.85f + .3f * Roll(i + 970)), 8); }
        m.Log(Looks.Bamboo, new(-end + .1f, y - fall * .62f + .13f, Z + .02f + reach * .62f), new(end - .2f, y - fall * .60f + .13f, Z + .02f + reach * .60f), .05f, .04f, default, null, .02f, 7);
    }
    /// <summary>The upper floor of the headman: white wall between trunks, and windows only where somebody sleeps.</summary>
    private void Above(Maker m, Maker day, Maker night)
    {
        float low = First + .92f, high = Plate - .30f; for (int i = 0; i < front.Length; i++)
        {
            var b = Farmhouse.Front(-X + i * Ken, Z); int k = i * 23 + 1000; Plaster(m, b, First - .1f, Plate + .16f); if (i % 3 == 2) { m.Log(Looks.Pillar, b.On(.1f, First + .55f, .05f), b.On(Ken - .1f, Plate - .1f, .05f), .10f, .08f, new(0, .20f, 0), Trunk * .75f, .08f, 7); continue; }
            Glow(day, night, b, .16f, low, Ken - .32f, high - low, .035f, Maker.Dice(seed * 9 + i, 407)); foreach (float y in (float[])[low - .02f, high]) m.Timber(Looks.Smoked, b.On(.02f, y, .10f), b.On(Ken - .02f, y + .03f, .10f), .13f, .15f, Vector3.UnitY, Trunk * 1.3f, .008f); for (int j = 0; j < 5; j++) { float q = .25f + j * .325f + .06f * (Roll(k + j) - .5f); m.Timber(Looks.Smoked, b.On(q, low, .10f), b.On(q + .03f * (Roll(k + j + 9) - .5f), high, .10f), .070f + .05f * Roll(k + j + 18), .05f, b.Along, Brown * (1.5f + .7f * Roll(k + j + 27)), .005f); }
        }
    }

    private void Thatched(Maker shell, Maker fine)
    {
        // Large planes need few steps. What the strokes of the brush do, no triangle has to do.
        var roof = new Maker { Coarse = Coarse, Across = shell.Across, Spare = true }; var stalks = new Maker { Coarse = Coarse, Across = shell.Across }; Reeds.Build(roof, stalks, Coarse || shell.Across ? 0 : Great ? 420 : 260); if (Sunk) Vent(roof);
        // A second, short coat over the ridge, whose lower edge is cut in steps. From far away it is the bright line on top.
        var r = Reeds; foreach (int s in (int[])[-1, 1]) roof.Sheet(Looks.Thatch, (u, v) => { float px = (u * 2 - 1) * (r.Top - .05f), notch = .62f + .10f * (int)(u * 9 % 2) + .05f * Maker.Wave(u * 7, s, 433); var p = r.Upon(s, px, 1 - v * notch * .42f); return p + r.Up_(s) * (v > .99f ? .02f : .15f); }, Great ? 40 : 24, 4, r.Up_(s), (u, v) => new(u * r.Top * 2, v * 1.6f), (u, v) => new(new Vector3(1.22f, 1.08f, .86f) * (v > .99f ? .45f : 1.05f - .18f * v), .8f));
        // Forty winters: the straw is grey where rain runs, green where it stays, and gold only where somebody has mended it.
        Vector3 Age(Vector3 p) { float wet = Math.Clamp(.5f + .9f * Maker.Wave(p.X * .42f + seed, p.Y * .55f + p.Z * .30f, 434) + (p.Z < 0 ? .30f : 0), 0, 1), moss = Math.Clamp(1.7f * Maker.Wave(p.X * .6f + 7, p.Y * .8f - p.Z * .4f, 435) - .30f + (p.Z < 0 ? .4f : 0), 0, 1); return Vector3.Lerp(Vector3.Lerp(new(.84f, .80f, 1.0f), new(.62f, .66f, 1.12f), wet), new(.46f, .62f, .78f), moss * .8f); }
        roof.Tone(Age); stalks.Tone(Age); roof.Bend(Grown); stalks.Bend(Grown); shell.Take(roof); fine.Take(stalks);
    }
    /// <summary>A little roof on the roof, open below, from which the steam of the washing goes.</summary>
    private void Vent(Maker m)
    {
        float y = Reeds.Ridge + .12f; const float x = Flue; foreach (int s in (int[])[-1, 1]) foreach (int e in (int[])[-1, 1]) m.Log(Looks.Pillar, new(x + s * .78f, y - .5f, e * .42f), new(x + s * .74f, y + .52f, e * .40f), .085f, .07f, default, Trunk * .7f, .08f, 6);
        m.Flat(Looks.Dark, new(x - .74f, y - .1f, 0), new(1.48f, 0, 0), new(0, .62f, 0), Vector3.UnitZ); m.Flat(Looks.Dark, new(x - .74f, y - .1f, 0), new(1.48f, 0, 0), new(0, .62f, 0), -Vector3.UnitZ);
        foreach (int s in (int[])[-1, 1]) for (int i = 0; i < 5; i++) { float w = .30f + .12f * Roll(i + s + 1100), q = x - 1.02f + i * .42f; m.Timber(Looks.Cedar, new(q + .2f, y + .96f + .03f * Roll(i + 1110), 0), new(q + .2f + .05f * (Roll(i + 1120) - .5f), y + .40f - .08f * Roll(i + 1130), s * .98f), w + .08f, .07f, Vector3.UnitX, new Vector3(.9f, .8f, .74f) * (.6f + .5f * Roll(i * 2 + s + 1140)), .006f); }
        m.Log(Looks.Pillar, new(x - 1.2f, y + 1.02f, 0), new(x + 1.24f, y + 1.0f, 0), .10f, .08f, new(0, -.05f, 0), Trunk, .1f, 8);
    }

    /// <summary>The shadow of such a roof: two slopes and two hips.</summary>
    private void Covers(Maker m)
    {
        var r = Reeds; float low = r.Eave - r.Thick * .5f; Vector3 At(float x, float y, float z) => Grown(new(x, y, z)); foreach (int s in (int[])[-1, 1])
        {
            m.Sheet(Looks.Dark, (u, v) => At((u * 2 - 1) * float.Lerp(r.Long - .1f, r.Top, v), float.Lerp(low, r.Ridge, v), s * float.Lerp(r.Deep - .1f, .05f, v)), 4, 2, new(0, 1, s), (_, _) => default); m.Sheet(Looks.Dark, (u, v) => At(s * float.Lerp(r.Long - .1f, r.Top, v), float.Lerp(low, r.Ridge, v), (u * 2 - 1) * float.Lerp(r.Deep - .1f, .05f, v)), 2, 2, new(s, 1, 0), (_, _) => default);
        }
    }
}
