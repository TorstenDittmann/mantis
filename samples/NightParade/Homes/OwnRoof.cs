using System.Numerics;
using Mantis.Rendering;
using static System.MathF;
using static MantisProject.Homes.Things;

namespace MantisProject.Homes;

/// <summary>The three holes in the roof of the hut: what the rain has made of the straw, and what one puts in its place with one's own hands. All of it in the measures of <see cref="Mountain.Hermit"/>.</summary>
internal static class OwnRoof
{
    /// <summary>Where they are: X, and how far up from the eave to the ridge. The first is over the hearth, the last over the boards before the door.</summary>
    public static readonly (float X, float S, float R)[] Holes = [(.93f, .775f, .36f), (-.72f, .56f, .42f), (1.45f, .33f, .47f)];
    private static ThatchRoof Reed => Mountain.Hermit.Reed; private static float Dice(int k) => Maker.Dice(k, 2510);
    private static float Smooth(float a, float b, float x) { x = Math.Clamp((x - a) / (b - a), 0, 1); return x * x * (3 - 2 * x); }
    /// <summary>Straw of this autumn. Beside the old one it shines.</summary>
    private static readonly Look New = new("thatch", new Wear(.06f, 0) { Uneven = .5f, Relief = 1.35f, Tint = new(2.9f, 2.05f, .98f, 1) }), Rotten = new("thatch", new Wear(.6f, 0, .5f) { Uneven = 1, Relief = 1.5f, Tint = new(.42f, .34f, .24f, 1) });
    public static readonly Look Sky = new("washi", new Wear(0, 0) { Uneven = 0, Both = true, Glow = .9f, Tint = new(.72f, .86f, 1.0f, .2f) });

    /// <summary>How far the edge of a hole is from its middle in a direction. No hole is round.</summary>
    private static float Rim(int i, float a) => Holes[i].R * (1 + .20f * Sin(a * 2 + i * 1.9f) + .13f * Maker.Wave(Cos(a) * 1.8f + i * 5, Sin(a) * 1.8f, 2511) + .10f * Maker.Wave(Cos(a) * 5 + i * 5, Sin(a) * 5, 2512));
    public static float Sinks(int side, float x, float s)
    {
        if (side < 0) return 0; float most = 0; for (int i = 0; i < 3; i++) { var h = Holes[i]; float dx = x - h.X, dy = (s - h.S) * 4.07f, d = Sqrt(dx * dx + dy * dy); if (d < 1) most = Max(most, .50f * Smooth(h.R + .16f, h.R - .10f, d) + .035f * Smooth(1, .4f, d)); } return most;
    }
    /// <summary>A place round a hole: how far from its middle, in which direction, and how high over the straw.</summary>
    private static Vector3 On(int i, float r, float a, float over = 0) => Reed.Upon(1, Holes[i].X + Cos(a) * r, Holes[i].S + Sin(a) * r / Reed.Slant) + Reed.Up_(1) * over;
    public static Vector3 Middle(int i) => On(i, 0, 0, -.05f);
    /// <summary>Where the eyes are of somebody who lies on the ladder before it.</summary>
    public static Vector3 Eyes(int i) => On(i, .74f, -PI / 2 - .12f, .74f);
    /// <summary>Where the light falls in, and where the drops come from.</summary>
    public static Vector3 Beneath(int i) { var p = On(i, 0, 0); return p with { Y = Reed.Under(p.X, p.Z) - .02f }; }

    private static void Pit(Maker m, Maker fine, int i)
    {
        const float wide = .24f; float U(float v, float a) => v * (Rim(i, a) + wide);
        m.Sheet(Reed.Straw, (u, v) => { float a = u * Tau, r = U(v, a), rim = Rim(i, a), d = r - rim; float deep = .46f * Smooth(.03f, -.13f, d) , lip = .045f * Smooth(-.02f, .04f, d) * Smooth(wide, .06f, d) + .012f - .045f * Smooth(.12f, wide, d); return On(i, r, a, lip - deep + .012f * Maker.Wave(a * 6, r * 24, 2513)); }, 72, 26, Reed.Up_(1),
            (u, v) => { float a = u * Tau, r = U(v, a); return new(Holes[i].X + Cos(a) * r, -Sin(a) * r); }, (u, v) => { float a = u * Tau, r = U(v, a), d = r - Rim(i, a); float dark = Smooth(-.09f, .05f, d), away = Smooth(.02f, .15f, d); var old = Reed.Shade(On(i, r, a), 1); return new(Vector3.Lerp(new(.05f, .045f, .04f), Vector3.Lerp(new(.50f, .42f, .30f), new(old.X, old.Y, old.Z), away), dark), float.Lerp(.30f, old.W, away) * dark); }, (u, v, n) => Vector3.Dot(n, Reed.Up_(1)) < 0 ? -n : n);
        // The bones of the roof: two rafters, and across them cane, one of it broken.
        for (int k = 0; k < 4; k++) { float y = -.30f + k * .19f; if (k == 1) { m.Bamboo(Looks.Cane, On(i, 0, 0, -.24f) + new Vector3(-.5f, 0, 0) + (On(i, y, PI / 2) - On(i, 0, 0)), On(i, 0, 0, -.27f) + new Vector3(-.06f, 0, 0) + (On(i, y, PI / 2) - On(i, 0, 0)), .014f); continue; } var o = On(i, y, PI / 2) - On(i, 0, 0); m.Bamboo(Looks.Cane, On(i, 0, 0, -.24f) + o - Vector3.UnitX * .55f, On(i, 0, 0, -.24f) + o + Vector3.UnitX * .55f, .015f); }
        foreach (float x in (float[])[-.17f, .21f]) m.Log(Looks.Smoked, On(i, .6f, -PI / 2, -.31f) + Vector3.UnitX * x, On(i, .6f, PI / 2, -.31f) + Vector3.UnitX * x, .034f, .032f, default, new(.8f), .06f, 8);
        // Broken stalks round the edge. They all lean down the slope, and those above hang into the hole.
        var down = Vector3.Normalize(On(i, .5f, -PI / 2) - On(i, 0, 0)); var up = Reed.Up_(1);
        for (int k = 0; k < 900; k++) { float a = Dice(k + i * 1000) * Tau, r = Rim(i, a) + .07f * (Dice(k + i * 1000 + 4000) - .45f); var p = On(i, r, a, -.03f - .10f * Dice(k + 8000)); var inward = Sin(a) > 0 ? down * .7f - up * .75f * Dice(k + 9000) : down * .4f + up * .45f; float l = .06f + .17f * Dice(k + 10000) * (Sin(a) > 0 ? 1.4f : .7f); var way = Vector3.Normalize(inward + new Vector3(Dice(k + 11000) - .5f, 0, 0) * .7f); fine.Stalk(k % 3 == 0 ? Looks.Straw : Looks.Grey, p, p + way * l, .0040f, new Vector3(.95f, .82f, .62f) * (.30f + .55f * Dice(k + 12000)), -up * (.03f * Dice(k + 13000))); }
    }
    /// <summary>What still lies in it: black, wet, and full of seedlings. A fern has begun to live there.</summary>
    private static void Rot(Maker m, Maker fine, int i)
    {
        var up = Reed.Up_(1); var down = Vector3.Normalize(On(i, .5f, -PI / 2) - On(i, 0, 0));
        m.Sheet(Rotten, (u, v) => { float a = u * Tau, r = v * Rim(i, a) * (.62f + .22f * Maker.Wave(Cos(a) * 2, Sin(a) * 2 + i, 2514)); return On(i, r, a, -.16f - .10f * v * v + .05f * Maker.Wave(Cos(a) * r * 14, Sin(a) * r * 9 + i * 3, 2515)) + down * .10f; }, 44, 12, up, (u, v) => new(Cos(u * Tau) * v * .4f, Sin(u * Tau) * v * .4f), (u, v) => new(Vector3.One * (.75f + .35f * Maker.Wave(u * 20, v * 6, 2516)), .5f), (u, v, n) => Vector3.Dot(n, up) < 0 ? -n : n);
        for (int k = 0; k < 420; k++) { float a = Dice(k + i * 700 + 20000) * Tau, r = Rim(i, a) * .85f * Sqrt(Dice(k + 21000)); var p = On(i, r, a, -.19f) + down * .06f; var way = Vector3.Normalize(down * (.5f + Dice(k + 22000)) + new Vector3(Dice(k + 23000) - .5f, 0, 0) + up * (.5f * Dice(k + 24000) - .1f)); fine.Stalk(Looks.Grey, p, p + way * (.10f + .20f * Dice(k + 25000)), .0045f, new Vector3(.9f, .75f, .55f) * (.18f + .35f * Dice(k + 26000)), -up * .03f); }
        for (int f = 0; f < 7; f++) { float a = f * .95f + i; var root = On(i, .06f, a, -.12f); var way = Vector3.Normalize(new Vector3(Cos(a), 0, 0) + down * (.5f * Sin(a)) + up * 1.1f); float l = .20f + .10f * Dice(f + i * 9 + 27000); for (int k = 0; k < 14; k++) { float t = k / 14f; var p = root + way * (l * t) - up * (l * .55f * t * t); var side = Vector3.Normalize(Vector3.Cross(way, up)); foreach (int s in (int[])[-1, 1]) fine.Stalk(Looks.Green, p, p + (side * s + way * .5f) * (.055f * (1 - t) + .008f), .0065f * (1.1f - t), new(.9f, 1.15f, .6f), -up * .012f); } }
    }
    /// <summary>New straw. First as it was pushed in, then beaten even, then tied down.</summary>
    private static void Patch(Maker m, Maker fine, int i, bool even, bool tied, float grey = 0)
    {
        // Sun and rain take the yellow out of it within days.
        var sheet = Vector3.Lerp(Vector3.One, new(.50f, .56f, .74f), grey); var stalks = Vector3.Lerp(new(2.0f, 1.55f, .82f), new(.98f, .90f, .74f), grey);
        var up = Reed.Up_(1); var down = Vector3.Normalize(On(i, .5f, -PI / 2) - On(i, 0, 0)); float Reaches(float a) => Rim(i, a) + (even ? .17f : .10f) + .05f * Maker.Wave(Cos(a) * 4, Sin(a) * 4 + i, 2517) + (Sin(a) < 0 ? .10f * -Sin(a) : 0);
        float Over(float a, float v) => even ? .058f * Pow(1 - v * v, .5f) + .030f * Smooth(1, .93f, v) - .010f : .13f * (1 - v * v) + .055f * Maker.Wave(Cos(a) * v * 6, Sin(a) * v * 2.4f + i, 2518) * (1 - v * .6f) + .01f;
        m.Sheet(New, (u, v) => { float a = u * Tau; return On(i, v * Reaches(a), a, Over(a, v) - (v > .99f ? .05f : 0) + (tied ? -.022f * Tied(Sin(a) * v * Reaches(a)) : 0)); }, 64, 22, up, (u, v) => { float a = u * Tau, r = v * Reaches(a); return new(Holes[i].X + Cos(a) * r, -Sin(a) * r); }, (u, v) => new(sheet * (.80f + .24f * Maker.Wave(Cos(u * Tau) * v * 9, Sin(u * Tau) * v * 2, 2519)), 0), (u, v, n) => Vector3.Dot(n, up) < 0 ? -n : n);
        for (int k = 0; k < (even ? 900 : 1300); k++)
        {
            float a = Dice(k + i * 900 + 30000) * Tau, v = Sqrt(Dice(k + i * 900 + 32000)), r = v * Reaches(a); bool edge = k % 3 == 0; if (edge) { v = .97f; r = Reaches(a) * v; } var p = On(i, r, a, Over(a, v)); float wild = even ? .16f : .75f; var way = Vector3.Normalize(down + new Vector3((Dice(k + 34000) - .5f) * wild * 2, 0, 0) + up * (wild * (.75f * Dice(k + 36000) - .12f)));
            fine.Stalk(Looks.Straw, p - way * .04f, p + way * ((even ? .07f : .12f) + (even ? .07f : .20f) * Dice(k + 38000)), .0034f, stalks * (.55f + .55f * Dice(k + 40000)), -up * (even ? .008f : .03f));
        }
        if (!tied) return;
        foreach (float y in Rows) { var a = On(i, y, PI / 2, .075f) - Vector3.UnitX * (Holes[i].R + .30f); var b = On(i, y, PI / 2, .075f) + Vector3.UnitX * (Holes[i].R + .30f); m.Bamboo(Looks.Bamboo, a, b, .0135f, new(1.25f, 1.15f, .85f), 9); for (int k = 0; k < 3; k++) { var p = Vector3.Lerp(a, b, .2f + .3f * k); m.Lash(Looks.Rope, p, Vector3.UnitX, .019f, .0048f, 3); foreach (int s in (int[])[-1, 1]) fine.Tube(Looks.Rope, [p + up * .02f, p + up * .035f + down * (.03f * s) + new Vector3(.02f * s, 0, 0), p + up * .008f + down * (.06f + .02f * s) + new Vector3(.05f * s, 0, 0)], _ => .0035f, null, 6); } }
    }
    private static readonly float[] Rows = [-.20f, .16f]; private static float Tied(float y) { float n = 0; foreach (float r in Rows) n += Exp(-Pow((y - r) / .05f, 2)); return n; }

    public static readonly House[] Pits = [.. Enumerable.Range(0, 3).Select(i => new House("own-hole-" + i, (m, fine, _) => { if (i >= 0) Moved(m, fine, i, () => Pit(m, fine, i)); }, 1.2f) { Throws = false })],
        Rots = [.. Enumerable.Range(0, 3).Select(i => new House("own-rot-" + i, (m, fine, _) => Moved(m, fine, i, () => Rot(m, fine, i)), 1.2f) { Throws = false })],
        Stuffed = [.. Enumerable.Range(0, 3).Select(i => new House("own-straw-" + i, (m, fine, _) => Moved(m, fine, i, () => Patch(m, fine, i, false, false)), 1.2f) { Throws = false })],
        Beaten = [.. Enumerable.Range(0, 3).Select(i => new House("own-beaten-" + i, (m, fine, _) => Moved(m, fine, i, () => Patch(m, fine, i, true, false)), 1.2f) { Throws = false })],
        // Three holes when they are new, then the same after a day, and after three.
        Held = [.. Enumerable.Range(0, 9).Select(k => new House("own-tied-" + k, (m, fine, _) => Moved(m, fine, k % 3, () => Patch(m, fine, k % 3, true, true, k / 3 * .5f)), 1.2f) { Throws = false })];
    // Each is made round its own middle, so that it is left out when one does not see it.
    private static void Moved(Maker m, Maker fine, int i, Action make) { var by = Matrix4x4.CreateTranslation(-Middle(i)); (m.At, fine.At) = (by, by); make(); (m.At, fine.At) = (Matrix4x4.Identity, Matrix4x4.Identity); }

    /// <summary>The sky in the reed, as one sees it from the mat, round its own middle.</summary>
    public static readonly House[] Gaps = [.. Enumerable.Range(0, 3).Select(i => new House("own-gap-" + i, (m, _, _) => { var up = Reed.Up_(1); var along = Vector3.Normalize(Vector3.Cross(Vector3.UnitX, up)); foreach (var (x, y, r) in ((float, float, float)[])[(0, 0, .55f), (.24f, .10f, .16f), (-.20f, -.17f, .20f)]) m.Sheet(Sky, (u, v) => { float a = u * Tau, q = v * Holes[i].R * r * (1 + .28f * Maker.Wave(Cos(a) * 2.5f + x * 9, Sin(a) * 2.5f + i * 3, 2520)); return Vector3.UnitX * (x + Cos(a) * q) + along * (y + Sin(a) * q); }, 40, 3, -up, (u, v) => new(u, v), (_, v) => new(Vector3.One, 1)); }, .5f) { Throws = false, Layers = 1 << 5 })];

    /// <summary>Reed that hangs out from under the bark of the ridge. Only whoever climbs up there sees it.</summary>
    public static readonly House Skirt = new("own-skirt", (m, _, _) => { var up = Reed.Up_(1); var down = Vector3.Normalize(On(0, .5f, -PI / 2) - On(0, 0, 0)); for (int k = 0; k < 1500; k++) { float x = (Dice(k + 60000) * 2 - 1) * (Reed.Top + .10f); var p = new Vector3(x, Reed.Ridge - .27f + .05f * Dice(k + 62000), .60f + .05f * Dice(k + 64000)); m.Stalk(Looks.Straw, p, p + Vector3.Normalize(down + up * (.10f * Dice(k + 66000)) + new Vector3(.22f * (Dice(k + 68000) - .5f), 0, 0)) * (.17f + .15f * Dice(k + 70000)), .0048f, new Vector3(1.0f, .80f, .52f) * (.45f + .55f * Dice(k + 72000)), up * -.015f); } }, 3) { Throws = false };

    // ---------------------------------------------------------------- the ladder, and straw

    /// <summary>Where the ladder of the carpenter stands: its foot, and where it meets the eave.</summary>
    public const float LadderX = -1.74f; public static Vector3 Foot => new(LadderX, Mountain.Hermit.Low(LadderX, Mountain.Hermit.Reed.Deep + .95f), Reed.Deep + .95f); public static Vector3 Head => Reed.Upon(1, LadderX, 0) + new Vector3(0, .06f, .05f);
    private static void Rungs(Maker m, Vector3 from, Vector3 to, Vector3 side, float wide, int many) { foreach (int s in (int[])[-1, 1]) m.Bamboo(Looks.Bamboo, from + side * (s * wide), to + side * (s * wide * .86f), .024f, new(1.05f, .95f, .75f), 9); for (int i = 0; i < many; i++) { float t = (i + .7f) / many; var p = Vector3.Lerp(from, to, t); float w = float.Lerp(wide, wide * .86f, t); m.Log(Looks.Hinoki, p - side * (w + .05f), p + side * (w + .05f), .017f, .016f, default, new(.85f, .72f, .58f), .03f, 8); foreach (int s in (int[])[-1, 1]) m.Lash(Looks.Rope, p + side * (s * w), Vector3.UnitX, .030f, .0052f, 4); } }
    public static readonly House Leans = new("own-ladder", (m, _, _) => { var way = Vector3.Normalize(Head - Foot); Rungs(m, Foot - way * .08f, Head + way * .62f, Vector3.UnitX, .22f, 10); }, 4),
        // A bundle of six, tied with straw, and a mallet like a comb with which one beats it even.
        Bundle = new("own-bundle", (m, fine, _) => Sheaf(m, fine), .7f), Mallet = new("own-mallet", (m, _, _) => { m.Timber(Looks.Hinoki, new(-.17f, .03f, 0), new(.17f, .03f, 0), .19f, .045f, Vector3.UnitZ, new(1.1f, .95f, .75f), .001f); for (int i = 0; i < 7; i++) m.Timber(Looks.Cedar, new(-.15f + i * .05f, .003f, -.09f), new(-.15f + i * .05f, .003f, .09f), .018f, .012f, null, new(.8f), .0005f); m.Log(Looks.Hinoki, new(0, .05f, 0), new(0, .30f, .52f), .015f, .014f, default, new(1.0f, .85f, .66f), .02f, 9); }, .4f);
    /// <summary>The roof ladder: two canes that hang by hooks from the ridge, up to one of the holes.</summary>
    public static readonly House[] Lies = [.. Enumerable.Range(0, 3).Select(i => new House("own-roof-ladder-" + i, (m, _, _) => { float x = Holes[i].X, top = Holes[i].S - (Holes[i].R + .16f) / Reed.Slant; Rungs(m, Reed.Upon(1, x, .01f) + Reed.Up_(1) * .075f, Reed.Upon(1, x, top) + Reed.Up_(1) * .075f, Vector3.UnitX, .19f, 4 + (int)(top * 9)); foreach (int s in (int[])[-1, 1]) m.Tube(Looks.Rope, [Reed.Upon(1, x + s * .17f, top) + Reed.Up_(1) * .08f, Reed.Upon(1, x + s * (Holes[i].R + .22f), Holes[i].S) + Reed.Up_(1) * .06f, Reed.Upon(1, x + s * (Holes[i].R + .18f), .97f) + Reed.Up_(1) * .10f], _ => .007f, null, 6); }, 4) { Throws = false })];
    private static void Sheaf(Maker m, Maker fine)
    {
        const float half = .62f; m.Sheet(New, (u, v) => { float a = v * Tau, x = (u * 2 - 1) * half, r = .125f * (1 - .20f * Exp(-Pow((x + .02f) / .07f, 2)) - .12f * Exp(-Pow((x - .34f) / .06f, 2)) + .28f * Pow(Abs(u * 2 - 1), 3)) * (1 + .05f * Maker.Wave(x * 5, a * 2, 2521)); return new(x, .125f + Sin(a) * r, Cos(a) * r); }, 26, 22, Vector3.UnitY, (u, v) => new(v * .8f, u * half * 2), (_, _) => new(.9f, .9f, .9f, 0), (u, v, n) => Vector3.Dot(n, new(0, Sin(v * Tau), Cos(v * Tau))) < 0 ? -n : n);
        for (int k = 0; k < 420; k++) { int s = k % 2 * 2 - 1; float a = Dice(k + 50000) * Tau, r = .155f * Sqrt(Dice(k + 51000)); bool skin = k % 5 == 0; var p = skin ? new Vector3((Dice(k + 52000) * 2 - 1) * half * .8f, .125f + Sin(a) * .125f, Cos(a) * .125f) : new Vector3(s * half * .96f, .125f + Sin(a) * r, Cos(a) * r); fine.Stalk(Looks.Straw, p, p + new Vector3(s * (.05f + .14f * Dice(k + 53000)), .03f * Sin(a), .03f * Cos(a)), .0034f, new Vector3(2.0f, 1.55f, .82f) * (.5f + .6f * Dice(k + 54000)), new(0, -.006f, 0)); }
        foreach (float x in (float[])[-.02f, .34f]) m.Lash(Looks.Rope, new(x, .125f, 0), Vector3.UnitX, .108f, .007f, 3);
    }
}
