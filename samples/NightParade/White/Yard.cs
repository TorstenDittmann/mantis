using System.Numerics;
using Mantis.Core;
using Mantis.Rendering;
using MantisProject.Homes;
using static System.MathF;
using static MantisProject.Homes.Things;

namespace MantisProject.White;

/// <summary>
/// What stands between the houses of Tokowa. Everything there has been tended for forty years by people who had nothing else to do: wood that is split and stacked and never burnt,
/// stones that are swept, a kettle that is tied shut. X is east and Z is south, in metres from the middle of the village.
/// </summary>
internal static class Yard
{
    private static float Dice(int k) => Maker.Dice(k, 1300);
    public static Vector3 On(float x, float z, float up = 0) => Ground.On(Isle.Of("tokowa").At + new Vector3(x, 0, z), up);
    /// <summary>The same from the middle of the village, for what is drawn there.</summary>
    public static Vector3 P(float x, float z, float up = 0) => On(x, z, up) - On(0, 0);

    public static readonly Look Bronze = new("steel", new Wear(.35f, .55f) { Uneven = .7f, Tint = new(.80f, .60f, .34f, 1) }), Mirror = new("steel", new Wear(.05f, .1f) { Uneven = .3f, Tint = new(.95f, .80f, .55f, 1) });
    private static readonly Look Petal = new("washi", new Wear(.05f, 0) { Uneven = .3f, Both = true, Tint = new(.92f, .78f, .80f, .35f), Thin = new(.34f, .24f, .25f) });

    // ---------------------------------------------------------------- moss, trees and beds

    /// <summary>Where the houses stand, for the ground: how long the front of each is to both sides, and how deep it is.</summary>
    private static readonly (float X, float Z, float Turn, float Half)[] Floors = [(-20.5f, 3.2f, PI / 2, 2.7f), (8.2f, -19.5f, -.10f, 2.7f), (-22.5f, -17.5f, .92f, 3.6f), (-9.5f, 24.5f, PI - .22f, 4.5f), (22.5f, -14.5f, -.72f, 2.7f), (9.5f, 23.5f, PI + .14f, 2.7f), (-26, 18, 2.02f, 2.7f), (33.5f, 13.5f, -PI / 2 - .12f, 2.7f)];
    /// <summary>How far a point is from the earth that feet and brooms keep bare. Everything else in the village is moss, and no blade stands in it. Island.Woods asks this.</summary>
    internal static float Bare(float x, float z)
    {
        float best = Max(0, new Vector2(x - Kettle.X, z - Kettle.Y).Length() - 5.6f); best = Min(best, Max(0, new Vector2(x - Bench.X, z - Bench.Y).Length() - 3.2f)); best = Min(best, Max(0, new Vector2(x - Stood.X, z - Stood.Y).Length() - 4.5f));
        foreach (var s in Stacks) best = Min(best, Max(0, new Vector2(x - s.X, z - s.Z).Length() - s.R - 1.1f));
        best = Min(best, Max(0, Hedges.FromPath(x, z) - .75f));
        foreach (var f in Floors) { var (s, c) = MathF.SinCos(f.Turn); float dx = x - f.X, dz = z - f.Z, along = dx * c - dz * s, ahead = dx * s + dz * c, a = Max(0, Abs(along) - f.Half - .9f), b = Max(0, Abs(ahead - .7f) - 4.0f); best = Min(best, Sqrt(a * a + b * b)); }
        return best;
    }
    /// <summary>Whether a hedge may stand here: not in a house, on a bed, in a stack or against a tree.</summary>
    internal static bool Free(float x, float z)
    {
        foreach (var f in Floors) { var (s, c) = MathF.SinCos(f.Turn); float dx = x - f.X, dz = z - f.Z, along = dx * c - dz * s, ahead = dx * s + dz * c; if (Abs(along) < f.Half + .9f && ahead is > -4.6f and < 5.6f) return false; }
        foreach (var s in Stacks) if (Vector2.Distance(new(x, z), new(s.X, s.Z)) < s.R + .8f) return false; foreach (var t in Grown) if (Vector2.Distance(new(x, z), new(t.X, t.Z)) < 1.3f) return false; foreach (var h in Heaps) if (Vector2.Distance(new(x, z), new(h.X, h.Z)) < h.R + .7f) return false;
        foreach (var b in Dug) { var (s, c) = MathF.SinCos(b.Turn); float dx = x - b.X, dz = z - b.Z; if (Abs(dx * c - dz * s) < b.Wide / 2 + .8f && Abs(dx * s + dz * c) < b.Long / 2 + .8f) return false; }
        return Vector2.Distance(new(x, z), Kettle) > 7.5f && Vector2.Distance(new(x, z), Bench) > 4 && Vector2.Distance(new(x, z), new(Line.X, Line.Z)) > 2.6f;
    }
    internal static float Lawn(float x, float z) { var at = Isle.Of("tokowa").At; float far = new Vector2(x - at.X, z - at.Z).Length(); return Math.Clamp((47 - far) / 4, 0, 1) * 1.4f; }

    /// <summary>The cherries between the houses. The oldest stood here before the village. How thick and how flat each one is.</summary>
    private static readonly (float X, float Z, float Thick, float Tall)[] Grown = [(-1.5f, 13.5f, 1.45f, .74f), (-9.5f, -11.5f, 1.15f, .86f), (21.0f, -6.6f, 1.05f, .90f), (21.6f, 6.6f, .92f, .95f), (-34.0f, -1.5f, 1.2f, .82f), (1.5f, 36.0f, 1.1f, .88f)];
/// <summary>An old cherry has more than one stem. They grow out of one foot and make one crown.</summary>
    internal static PlacedPlant[] Cherries(float radius) => [.. Grown.SelectMany((t, i) => Enumerable.Range(0, t.Thick > 1.1f ? 3 : 2).Select(k =>
    {
        float a = i * 1.7f + k * 2.3f; var p = On(t.X + Cos(a) * .20f * t.Thick, t.Z + Sin(a) * .20f * t.Thick); float size = t.Thick * (1 - .13f * k);
        return new PlacedPlant(p.X, p.Z) { Height = p.Y - .04f, Turn = (.13f + i * .37f + k * .36f) % 1, Scale = size, Stretch = t.Tall, Tint = Vector3.Lerp(new(.98f, .78f, .83f), new(1.05f, .95f, .95f), i * .4f % 1), Rank = 0 };
    }))];

    // The green of a leaf in the look for leaves, whose own tint is dark.
    private static readonly Vector4 Blade = new(8, 6.5f, 14, 1);
    /// <summary>Beds of leeks. Every row is as straight as a cord can make it, and there is more than five people can eat.</summary>
    private static readonly (float X, float Z, float Turn, float Wide, float Long)[] Dug = [(-33.6f, 8.6f, .12f, 3.6f, 5.6f), (31.5f, -5.6f, 1.45f, 3.6f, 7.0f), (-.5f, 28.4f, .06f, 3.6f, 5.0f)];
    public static void Beds(Maker m, Maker fine)
    {
        var earth = new Vector3(.62f, .50f, .42f); int n = 0;
        foreach (var (bx, bz, turn, wide, long_) in Dug)
        {
            var (s, c) = MathF.SinCos(turn); Vector3 Q(float x, float z, float up) => P(bx + x * c + z * s, bz - x * s + z * c, up); int rows = (int)(wide / .6f); n += 1000; uint own = (uint)n;
            float High(float x, float z) { float edge = Math.Clamp((wide / 2 - Abs(x)) * 5, 0, 1) * Math.Clamp((long_ / 2 - Abs(z)) * 5, 0, 1), row = Sin((x / .6f - .25f) * Tau) * .5f + .5f; return -.05f + edge * (.09f + .13f * Pow(row, .7f) + .018f * Maker.Wave(x * 9, z * 9, own)); }
            m.Sheet(Looks.Loam, (u, v) => { float x = (u - .5f) * wide, z = (v - .5f) * long_; return Q(x, z, High(x, z)); }, rows * 7, 24, Vector3.UnitY, (u, v) => new(u * wide, v * long_), (u, v) => new(earth * (.72f + .5f * Math.Clamp(High((u - .5f) * wide, (v - .5f) * long_) * 4, 0, 1)), 1));
            for (int r = 0; r < rows; r++) for (float z = -long_ / 2 + .3f; z < long_ / 2 - .2f; z += .17f)
            {
                n++; float x = -wide / 2 + .3f + r * .6f, high = .42f + .16f * Dice(n); x += .02f * (Dice(n + 3) - .5f); if (r == rows - 1 && z > long_ / 2 - 1.1f) continue; var foot = Q(x, z, High(x, z) - .02f); var green = Vector3.Lerp(new(.13f, .34f, .20f), new(.24f, .46f, .30f), Dice(n + 1));
fine.Tube(Looks.Clean, [foot, foot + new Vector3(0, .13f, 0)], _ => .010f, new Vector3(1.0f, 1.02f, .84f), 3);
                for (int k = 0; k < 3; k++) { float a = Dice(n + 5) * 3 + k * 2.1f + .5f * Dice(n + k), lean = .10f + .10f * Dice(n + k + 7), h = high * (1 - .13f * k); var way = new Vector3(Cos(a), 0, Sin(a)) * lean; bool bent = Dice(n + k + 11) > .7f; var from = foot + new Vector3(0, .11f, 0); var mid = from + way * .45f + new Vector3(0, h * .55f, 0); var tip = from + way * (bent ? 1.5f : 1) + new Vector3(0, h * (bent ? .72f : 1), 0); var flat = new Vector3(-Sin(a), 0, Cos(a)) * .011f; var tone = new Vector4(green * (1 - .1f * k), 1); Vector2 q = default; fine.Quad(Looks.Leafy, from - flat, from + flat, mid + flat * .9f, mid - flat * .9f, -way, tone * Blade, q, q, q, q); fine.Quad(Looks.Leafy, mid - flat * .9f, mid + flat * .9f, tip + flat * .1f, tip - flat * .1f, -way, tone * Blade, q, q, q, q); }
            }
            // A fence as high as a knee, tied at each crossing. It keeps nothing out.
            float X = wide / 2 + .35f, Z = long_ / 2 + .35f; Vector2[] round = [new(-X, -Z), new(X, -Z), new(X, Z), new(.5f, Z), new(-.5f, Z), new(-X, Z)];
            for (int i = 0; i < round.Length; i++)
            {
                if (i == 3) continue; var a = round[i]; var b = round[(i + 1) % round.Length]; int posts = Math.Max(1, (int)(Vector2.Distance(a, b) / .85f)); foreach (float up in (float[])[.20f, .44f]) Plain.Pole(m, Q(a.X, a.Y, up), Q(b.X, b.Y, up), .012f);
                for (int k = 0; k <= posts; k++) { var p = Vector2.Lerp(a, b, k / (float)posts); Plain.Pole(m, Q(p.X, p.Y, -.05f), Q(p.X, p.Y, .55f), .015f); foreach (float up in (float[])[.20f, .44f]) fine.Turned(Looks.Rope, Q(p.X, p.Y, up), [new(.016f, -.012f), new(.025f, -.006f), new(.025f, .006f), new(.016f, .012f)], null, 7); }
            }
        }
    }

    // ---------------------------------------------------------------- the wood

    /// <summary>Where the round stacks stand, how wide and how high each is. The last one is not finished, and never will be.</summary>
    public static readonly (float X, float Z, float R, float High)[] Stacks = [(-31.5f, -7.5f, 1.75f, 2.9f), (15.6f, -26.5f, 1.65f, 2.7f), (-19.5f, 30.5f, 1.8f, 3.1f), (20.5f, 27.5f, 1.6f, 2.6f), (-12.8f, -21.5f, 1.55f, .95f)];
    /// <summary>One stack: split logs that lie like the spokes of a wheel, ends out, row over row, and a roof of bark over it.</summary>
    private static void Stack(Maker m, float R, float high, int seed, bool whole)
    {
        float row = m.Coarse ? .21f : .108f, wide = m.Coarse ? .24f : .118f; int rows = (int)(high / row); m.Turned(Looks.Dark, default, [new(R - .10f, 0), new(R - .10f, high), new(0, high)], null, 24);
        for (int r = 0; r < rows; r++)
        {
            float y = (r + .5f) * row, belly = R + .05f * Sin(PI * r / rows); int n = (int)(Tau * belly / wide);
            for (int i = 0; i < n; i++)
            {
                int k = seed * 7919 + r * 211 + i; float a = (i + r % 2 * .5f + .24f * (Dice(k) - .5f)) / n * Tau, w = wide * (.43f + .06f * Dice(k + 1)), h = row * (.44f + .06f * Dice(k + 2)), off = .045f * (Dice(k + 3) - .5f); var o = new Vector3(Cos(a), 0, Sin(a)); var s = new Vector3(-Sin(a), 0, Cos(a)); var c = o * (belly + off) + new Vector3(0, y + .012f * (Dice(k + 4) - .5f), 0);
                // Quarters and halves: one side is narrower, and every log has been turned so that it fits.
                float up = Dice(k + 5) > .5f ? 1 : .42f + .4f * Dice(k + 6), low = up < 1 ? 1 : .42f + .4f * Dice(k + 7); Vector3 A = c - s * w * low - Vector3.UnitY * h, B = c + s * w * low - Vector3.UnitY * h, C = c + s * w * up + Vector3.UnitY * h, D = c - s * w * up + Vector3.UnitY * h; var back = -o * .14f;
                // Forty years lie between the lowest row and the highest.
                float age = 1 - r / (float)rows; var tone = Vector3.Lerp(new(1.12f, .92f, .70f), new(.50f, .48f, .45f), Math.Clamp(age * 1.25f + .3f * (Dice(k + 8) - .5f), 0, 1)) * (.72f + .5f * Dice(k + 9)); float u = Dice(k + 10) * 5;
                m.Quad(Looks.Clean, A, B, C, D, o, new(tone, 1), new(u, u), new(u + .03f, u), new(u + .03f, u + .1f), new(u, u + .1f)); if (m.Coarse) continue; var bark = new Vector4(new Vector3(.50f, .42f, .35f) * (.6f + .6f * Dice(k + 11)), 1);
                m.Quad(Looks.Cedar, D, C, C + back, D + back, Vector3.UnitY, bark, new(u, 0), new(u, .1f), new(u + .14f, .1f), new(u + .14f, 0)); m.Quad(Looks.Cedar, A, D, D + back, A + back, -s, bark, new(u, 0), new(u, .1f), new(u + .14f, .1f), new(u + .14f, 0)); m.Quad(Looks.Cedar, B, C, C + back, B + back, s, bark, new(u, 0), new(u, .1f), new(u + .14f, .1f), new(u + .14f, 0));
            }
        }
        if (!whole) return; const float rise = .62f; float from = R + .22f; int rings = m.Coarse ? 4 : 8;
        // The roof: splits with their bark up, laid like shingles, and a stone on the top.
        for (int r = 0; r < rings; r++)
        {
            float r0 = from * (1 - r / (float)rings), r1 = Max(.02f, from * (1 - (r + 1.55f) / rings)); int n = Math.Max(5, (int)(Tau * r0 / (m.Coarse ? .34f : .17f)));
            for (int i = 0; i < n; i++)
            {
                int k = seed * 4001 + r * 97 + i; float a = (i + r % 2 * .5f + .2f * (Dice(k) - .5f)) / n * Tau, w = Tau / n * .47f, l0 = r0 + .06f * (Dice(k + 1) - .5f); Vector3 At(float q, float b, float lift) => new(Cos(b) * q, high + (from - q) * rise + lift, Sin(b) * q); float lip = .030f + .012f * Dice(k + 2); Vector3 A = At(l0, a - w, lip), B = At(l0, a + w, lip), C = At(r1, a + w, .004f), D = At(r1, a - w, .004f); var o = new Vector3(Cos(a), 0, Sin(a)); var tone = new Vector3(.66f, .60f, .54f) * (.55f + .6f * Dice(k + 3)); float u = Dice(k + 4) * 6;
                m.Quad(Looks.Shingle, A, B, C, D, Vector3.UnitY, new(tone, 1), new(u, 0), new(u, .17f), new(u + .5f, .17f), new(u + .5f, 0)); if (!m.Coarse) m.Quad(Looks.Shingle, A, B, B - new Vector3(0, .032f, 0), A - new Vector3(0, .032f, 0), o, new(tone * .55f, 1), new(u, 0), new(u, .17f), new(u + .03f, .17f), new(u + .03f, 0));
            }
        }
        m.Stone(Looks.Field, new(0, high + from * rise + .03f, 0), new(.34f, .17f, .30f), seed, .4f, null, 12);
    }
    public static readonly House[] Wood = [.. Stacks.Select((s, i) => new House("tokowa-wood-" + i, (m, fine, _) =>
    {
        Stack(m, s.R, s.High, i + 1, s.High > 2); if (s.High > 2) return;
        // The block, an axe in it, and what was split this morning.
        m.Log(Looks.Damp, new(2.7f, -.05f, .5f), new(2.7f, .46f, .5f), .27f, .26f, default, new(.7f, .62f, .54f), .05f, 16); m.Turned(Looks.Clean, new(2.7f, .455f, .5f), [new(0, .006f), new(.25f, 0)], new(.85f, .74f, .6f), 20); if (m.Coarse) return;
        Put(m, new(2.68f, .47f, .5f), .6f, q => { q.Log(Looks.Hinoki, new(0, .06f, 0), new(0, .30f, .72f), .017f, .019f, new(0, .02f, 0), new(.72f, .58f, .44f), .02f, 8); q.Box(Looks.Steel, new(.022f, .16f, .085f), Matrix4x4.CreateRotationX(-.35f) * Matrix4x4.CreateTranslation(0, .055f, -.005f), new(.75f, .75f, .78f), .006f); });
        for (int k = 0; k < 11; k++) { float a = 1.2f + k * .53f, r = .55f + .5f * Dice(k + 40), t = Dice(k + 60) * PI; var c = new Vector3(2.7f + Cos(a) * r, .055f, .5f + Sin(a) * r); var d = new Vector3(Cos(t), .06f * (Dice(k + 80) - .5f), Sin(t)) * .21f; m.Timber(Looks.Clean, c - d, c + d, .11f, .075f, null, new(1.05f, .82f, .60f), .008f); }
        for (int k = 0; k < 40; k++) { float a = Dice(k + 100) * Tau, r = .35f + 1.1f * Dice(k + 140); var c = new Vector3(2.7f + Cos(a) * r, .012f, .5f + Sin(a) * r); var d = new Vector3(Cos(a * 3), 0, Sin(a * 3)) * (.018f + .015f * Dice(k + 180)); fine.Timber(Looks.Clean, c - d, c + d, .018f, .006f, null, new(1.1f, .88f, .64f), 0); }
    }, s.R + 1.6f) { Plain = 26 })];

    // ---------------------------------------------------------------- the kettle

    /// <summary>The kettle in which it was cooked. It stands where the three roads meet.</summary>
    public static readonly Vector2 Kettle = new(-6.2f, 1.6f);
    private const float Out = 4.7f, In = 1.75f;
    public static readonly House Shrine = new("tokowa-kettle", (m, fine, _) =>
    {
        var wood = new Vector3(.62f, .56f, .50f); const float w = 1.25f, eave = 2.30f;
        for (int i = 0; i < 4; i++) { float x = i % 2 * 2 - 1, z = i / 2 * 2 - 1; m.Slab(Looks.Granite, new(x * w, .03f, z * w), new(.42f, .22f, .42f), 0, null, 6, null, 18); m.Timber(Looks.Pillar, new(x * w, .12f, z * w), new(x * w, eave, z * w), .15f, .15f, Vector3.UnitX, wood * 1.2f, .004f, default, .012f); }
        foreach (int s in (int[])[-1, 1]) { m.Timber(Looks.Cedar, new(-w - .45f, eave, s * w), new(w + .45f, eave, s * w), .15f, .17f, Vector3.UnitZ, wood, .005f); m.Timber(Looks.Cedar, new(s * w, eave - .15f, -w - .25f), new(s * w, eave - .15f, w + .25f), .10f, .14f, Vector3.UnitX, wood, .005f); m.Timber(Looks.Cedar, new(s * w, eave, 0), new(s * w, eave + .82f, 0), .11f, .11f, null, wood, .004f); }
        var hand = new Townhouse(141, [Opening.Wall]) { Coarse = m.Coarse }; const float run = 1.95f, fall = 1.02f, top = eave + 1.02f; m.Timber(Looks.Cedar, new(-w - .75f, top - .06f, 0), new(w + .75f, top - .06f, 0), .14f, .16f, Vector3.UnitZ, wood, .004f);
        foreach (int s in (int[])[-1, 1])
        {
            hand.Shingles(m, new(-w - .72f, top + .02f, 0), Vector3.UnitX * (w * 2 + 1.44f), new(0, -fall, s * run), 5 + s); m.Flat(Looks.Reed, new(-w - .72f, top - .02f, 0), Vector3.UnitX * (w * 2 + 1.44f), new(0, -fall, s * run), -Vector3.UnitY, new(2, 1.8f, 1.6f), 4, 3); for (float q = -w - .6f; q <= w + .65f; q += .42f) m.Timber(Looks.Cedar, new(q, top - .06f, s * .05f), new(q, top - .06f - fall * .97f, s * run * .97f), .055f, .07f, Vector3.UnitX, wood, .001f);
            foreach (int e in (int[])[-1, 1]) m.Timber(Looks.Cedar, new(e * (w + .73f), top + .01f, 0), new(e * (w + .73f), top + .01f - fall, s * run), .16f, .035f, new(0, 1, s * .52f), wood, .003f);
        }
        m.Log(Looks.Bamboo, new(-w - .8f, top + .10f, 0), new(w + .8f, top + .10f, 0), .055f, .052f, default, null, .02f, 8);
        // The hearth under it is a ring of stones without one grain of ash.
        for (int i = 0; i < 11; i++) { float a = i * Tau / 11 + .1f; m.Stone(Looks.Field, new(Cos(a) * .74f, .15f, Sin(a) * .74f), new(.40f, .40f, .30f), -a, .55f, new(.8f, .78f, .76f), 16); } m.Turned(Looks.Loam, new(0, .02f, 0), [new(.72f, 0), new(0, .02f)], new(.75f, .68f, .6f), 20);
        Put(m, new(0, .74f, 0), .3f, q => Things.Kettle(q, .70f));
        // Rope over the lid, crosswise and twice round the belly, and knots that nobody has opened since.
        for (int k = 0; k < 4; k++) { float a = k * PI / 4 + .2f; var o = new Vector3(Cos(a), 0, Sin(a)); float R(float r) => r * .70f; m.Cord(Looks.Rope, .017f, -o * R(1.10f) + new Vector3(0, .74f - .10f, 0), -o * R(1.27f) + new Vector3(0, .79f, 0), -o * R(1.06f) + new Vector3(0, 1.085f, 0), new Vector3(0, 1.105f + .02f * k, 0), o * R(1.06f) + new Vector3(0, 1.085f, 0), o * R(1.27f) + new Vector3(0, .79f, 0), o * R(1.10f) + new Vector3(0, .74f - .10f, 0)); }
        m.Lash(Looks.Rope, new(0, 1.16f, 0), Vector3.UnitY, .05f, .018f, 3); m.Lash(Looks.Rope, new(0, .70f, 0), Vector3.UnitY, .725f, .016f, 2); if (m.Coarse) return;
        // A straw rope between the posts, with strips of paper. Each year a new one was hung over the old ones.
        for (int side = 0; side < 4; side++) { float a = side * PI / 2; var o = new Vector3(Sin(a), 0, Cos(a)); var s = new Vector3(Cos(a), 0, -Sin(a)); var l = o * (w + .09f); for (int k = 0; k < 3; k++) m.Cord(Looks.Rope, .020f - .004f * k, l - s * w + new Vector3(0, 1.98f - .05f * k, 0), l + new Vector3(0, 1.80f - .10f * k, 0) + o * .02f * k, l + s * w + new Vector3(0, 1.98f - .05f * k, 0)); foreach (float q in (float[])[-.62f, 0, .62f]) Put(fine, l + s * q + o * .035f + new Vector3(0, 1.80f + .15f * q * q, 0), a, Strip3); }
    }, 3.2f) { Plain = 13 };
    private static void Strip3(Maker m) => Strip(m, .34f);

    /// <summary>The bowls of all who ate, washed and turned over. There are forty three on the boards, and a ring in the dust where the last one stood.</summary>
    public static readonly House Bowls = new("tokowa-bowls", (m, fine, _) =>
    {
        var wood = new Vector3(.70f, .62f, .54f); foreach (int s in (int[])[-1, 1]) { m.Timber(Looks.Cedar, new(s * .92f, -.05f, -.16f), new(s * .92f, 1.02f, -.16f), .075f, .075f, null, wood, .003f); m.Timber(Looks.Cedar, new(s * .92f, -.05f, .16f), new(s * .92f, 1.02f, .16f), .075f, .075f, null, wood, .003f); }
        for (int k = 0; k < 4; k++) m.Timber(Looks.Floor, new(-1.02f, .24f + k * .25f, 0), new(1.02f, .24f + k * .25f, 0), .38f, .032f, Vector3.UnitZ, new(.95f, .84f, .72f), .002f); if (m.Coarse) return;
        for (int i = 0; i < 44; i++) { int k = i / 11, c = i % 11; var at = new Vector3(-.89f + c * .178f, .258f + k * .25f, .02f * (Dice(i + 300) - .5f)); if (i == 37) { fine.Turned(Looks.Dark, at, [new(.052f, .0012f), new(.058f, .0016f), new(.064f, .0012f)], null, 24); continue; } float r = .070f + .008f * Dice(i + 340); var tint = Vector3.Lerp(new(.95f, .92f, .86f), new(.70f, .74f, .70f), Dice(i + 380)); fine.Turned(i % 3 == 0 ? Looks.Red : i % 3 == 1 ? Looks.Celadon : Looks.Bowl, at, [new(r, 0), new(r * .97f, .010f), new(r * .80f, .038f), new(r * .46f, .056f), new(r * .44f, .064f), new(r * .38f, .064f), new(r * .36f, .058f), new(0, .057f)], i % 3 == 0 ? null : tint, 16); }
    }, 1.2f) { Plain = 14 };
    public static Matrix4x4 BowlsAt => Matrix4x4.CreateRotationY(PI / 2 + .25f) * Matrix4x4.CreateTranslation(On(Kettle.X - 3.1f, Kettle.Y - 1.0f));

    // ---------------------------------------------------------------- the ground

    /// <summary>Raked sand round the kettle, ring in ring, and the stones that lead from it to every door.</summary>
    public static void Ground_(Maker m, Dwelling[] houses)
    {
        const int Around = 100, Rings = 54; float Edge(float a) => Out + .12f * Sin(a * 3 + 1) + .07f * Sin(a * 7);
        (Vector3 At, float Slope) Sand(float a, float q) { float r = float.Lerp(.9f, Edge(a), q), ridge = r * 38 + .35f * Sin(a * 2 + r), fade = Math.Clamp((r - In) * 3, 0, 1) * Math.Clamp((1 - q) * 14, 0, 1); return (P(Kettle.X + Cos(a) * r, Kettle.Y + Sin(a) * r, .034f + .007f * Sin(ridge) * fade - .05f * Pow(q, 30)), Cos(ridge) * fade * .42f); }
        m.Sheet(Looks.Loam, (u, v) => Sand(u * Tau, v).At, Around, Rings, Vector3.UnitY, (u, v) => { float r = float.Lerp(.9f, Out, v); return new(Cos(u * Tau) * r, Sin(u * Tau) * r); }, (u, v) => new(new Vector3(2.15f, 2.05f, 1.92f) * (.90f + .10f * Maker.Wave(Cos(u * Tau) * v * 9, Sin(u * Tau) * v * 9, 1301)), 1), (u, v, _) => { float a = u * Tau, s = Sand(a, v).Slope; return Vector3.Normalize(new(-Cos(a) * s, 1, -Sin(a) * s)); });
        bool spare = m.Spare; m.Spare = false; for (int i = 0; i < 74; i++) { float a = i * Tau / 74, r = Edge(a) + .02f; if (houses.Any(h => Vector2.Distance(Way(h, 0), new(Kettle.X + Cos(a) * r, Kettle.Y + Sin(a) * r)) < .55f)) continue; m.Slab(Looks.Field, P(Kettle.X + Cos(a) * r, Kettle.Y + Sin(a) * r, .045f), new(.30f + .10f * Dice(i + 400), .20f, .22f + .06f * Dice(i + 440)), -a + PI / 2 + .3f * (Dice(i + 480) - .5f), new(1.05f, 1.04f, 1.0f), 2.8f, null, 9); }
        // Each stone is hollow where the foot lands, and it is always the same foot.
        int k = 0; foreach (var h in houses) { float l = Long(h); int n = (int)(l / .74f); for (int i = 0; i <= n; i++) { k++; float side = (i % 2 * 2 - 1) * .11f; var p = Way(h, i / (float)n); var on = (Way(h, 1) - Way(h, 0)) / l; p += new Vector2(-on.Y, on.X) * side; m.Slab(Looks.Granite, P(p.X, p.Y, .012f), new(.56f + .12f * Dice(k + 500), .15f, .46f + .08f * Dice(k + 540)), -Atan2(on.Y, on.X) + PI / 2 + .3f * (Dice(k + 580) - .5f), new Vector3(1.04f, 1.03f, 1.0f) * (.85f + .25f * Dice(k + 620)), 4.2f, q => .10f * Exp(-Pow((q.X - .1f) * 2.2f, 2) - Pow(q.Z * 1.6f, 2)), 11); } } m.Spare = spare;
    }
    /// <summary>The way from the edge of the sand to the step of a house: 0 at the kettle.</summary>
    private static Vector2 Way(Dwelling h, float t) { var to = Door(h); var way = Vector2.Normalize(to - Kettle); return Vector2.Lerp(Kettle + way * (Out + .3f), to, t); }
    private static float Long(Dwelling h) => Vector2.Distance(Way(h, 0), Door(h));
    private static Vector2 Door(Dwelling h) { int bay = Array.IndexOf(h.House.Front, Opening.Door); var p = h.At.On(-h.House.X + (bay + .5f) * Townhouse.Ken, 0, h.House.Z + 1.15f) - Isle.Of("tokowa").At; return new(p.X, p.Z); }

    /// <summary>Petals that have been swept together. They will be carried away in the evening, and in the morning there are as many.</summary>
    public static readonly (float X, float Z, float R)[] Heaps = [(12.2f, -10.6f, .62f), (1.6f, -10.4f, .48f), (-12.2f, 10.6f, .55f), (3.6f, 13.8f, .66f), (18.2f, -4.2f, .42f), (-15.8f, -7.6f, .50f), (24.6f, 13.6f, .52f)];
    public static void Petals(Maker m, Maker fine)
    {
        foreach (var ((x, z, r), i) in Heaps.Select((h, i) => (h, i)))
        {
            float High(float q, float a) => .40f * r * Pow(Max(0, 1 - q * q), 1.4f) * (1 + .16f * Sin(a * 2 + i) + .08f * Sin(a * 5)); m.Sheet(Petal, (u, v) => P(x + Cos(u * Tau) * r * v, z + Sin(u * Tau) * r * v * .86f, High(v, u * Tau) + .008f - .02f * v), 26, 9, Vector3.UnitY, (u, v) => new(Cos(u * Tau) * v * r * 2, Sin(u * Tau) * v * r * 2), (u, v) => new(Vector3.Lerp(new(1.02f, .86f, .88f), new(.80f, .60f, .60f), .5f + .5f * Maker.Wave(u * 23, v * 17, 1302)), 1));
            for (int k = 0; k < 460; k++) { float a = Dice(k * 3 + i * 1300) * Tau, q = Pow(Dice(k * 3 + 1 + i * 1300), k % 3 == 0 ? .5f : .8f) * (k % 3 == 0 ? 1.7f : 1); var c = P(x + Cos(a) * r * q, z + Sin(a) * r * q * .86f, High(Min(q, 1), a) + .012f + .012f * Dice(k + 700)); float t = Dice(k + 800) * Tau, s = .012f + .006f * Dice(k + 900); var o = new Vector3(Cos(t), .5f * (Dice(k + 1000) - .5f), Sin(t)) * s; var w = new Vector3(-Sin(t), .5f * (Dice(k + 1100) - .5f), Cos(t)) * s * .8f; float pale = .85f + .35f * Dice(k + 1200); fine.Quad(Petal, c - o, c + w, c + o * 1.1f, c - w, Vector3.UnitY, new(new Vector3(1, .88f, .90f) * pale, 1), new(k, 0), new(k, .01f), new(k + .02f, .01f), new(k + .02f, 0)); }
        }
    }
    /// <summary>A flat basket for carrying them away.</summary>
    public static readonly House Stub = new("tokowa-basket", (m, _, _) => Plain.Basket(m, .24f, .16f), .5f);
    public static void Baskets(Canvas canvas) { for (int i = 0; i < Heaps.Length; i++) { var (x, z, r) = Heaps[i]; var at = On(x - r * 1.25f, z + .3f, .02f); if (Vector3.Distance(canvas.Eye, at) < 45) Stub.Draw(canvas, Matrix4x4.CreateRotationY(i) * Matrix4x4.CreateTranslation(at), RenderPass.Color, copy: i); } }

    // ---------------------------------------------------------------- what came in the night

    /// <summary>Somebody with very small bare feet came down the north road last night. They stood before the cord for a long time, went along it, and went back.</summary>
    public static readonly Vector2 Stood = new(-11.2f, -43.9f);
    public static void Prints(Maker m)
    {
        Vector2[] way = [new(-17.6f, -57.2f), new(-15.6f, -51.6f), new(-13.0f, -46.8f), new(-11.4f, -44.2f), Stood, new(-9.6f, -44.3f), new(-6.4f, -44.6f), new(-3.6f, -45.6f), new(-4.6f, -48.6f), new(-9.0f, -52.6f), new(-14.4f, -57.0f)]; var run = Curve.Through([.. way.Select(p => new Vector3(p.X, 0, p.Y))]); int n = (int)(run.Length / .27f);
        void Foot(Vector2 at, float turn, int s)
        {
            var (sin, cos) = MathF.SinCos(turn); Vector3 Q(float x, float z) => P(at.X + x * cos + z * sin, at.Y - x * sin + z * cos, .016f); var wet = new Vector4(.30f, .29f, .28f, 1);
            void Oval(float x, float z, float a, float b, float pinch) => m.Sheet(Looks.Loam, (u, v) => { float t = u * Tau, zz = Sin(t) * b * v, xx = Cos(t) * a * v * (1 - pinch * Exp(-Pow((zz + b * .1f) / (b * .4f), 2))); return Q(x + xx, z + zz); }, a > .02f ? 14 : 6, 1, Vector3.UnitY, (u, v) => new(u, v), (_, _) => wet);
            Oval(0, 0, .030f, .066f, .32f); for (int t = 0; t < 5; t++) Oval(s * (-.021f + t * .0115f), .077f - .0035f * t * t * .55f, t == 0 ? .0092f : .0062f, t == 0 ? .0105f : .0075f, 0);
        }
        for (int i = 0; i < n; i++) { float d = i * .27f; var a = run.At(d).Position; var b = run.At(Min(run.Length, d + .1f)).Position; float turn = Atan2(b.X - a.X, b.Z - a.Z); int s = i % 2 * 2 - 1; Foot(new Vector2(a.X, a.Z) + new Vector2(Cos(turn), -Sin(turn)) * s * .055f, turn + .1f * s, s); }
        foreach (int s in (int[])[-1, 1]) Foot(Stood + new Vector2(s * .06f, .28f), .06f * s, s);
    }

    /// <summary>Where they sit at night and watch the north road, and how high its boards are.</summary>
    public static readonly Vector2 Bench = new(-15.4f, -36.2f); public const float Seat = .42f; public static readonly float Watch = Atan2(-.314f, -.949f);
    public static readonly House Boards = new("tokowa-watch", (m, fine, _) =>
    {
        for (int i = 0; i < 5; i++) m.Timber(Looks.Floor, new(-2.1f, Seat - .02f, -.40f + i * .20f), new(2.1f, Seat - .02f, -.40f + i * .20f), .195f, .04f, Vector3.UnitZ, new(1.0f, .88f, .76f), .002f); foreach (float x in (float[])[-1.85f, 0, 1.85f]) { m.Timber(Looks.Cedar, new(x, Seat - .09f, -.46f), new(x, Seat - .09f, .46f), .09f, .10f, Vector3.UnitX, new(.62f, .56f, .5f), .003f); foreach (int s in (int[])[-1, 1]) m.Timber(Looks.Cedar, new(x, -.06f, s * .38f), new(x, Seat - .1f, s * .38f), .09f, .09f, null, new(.62f, .56f, .5f), .003f); }
        if (m.Coarse) return; for (int i = 0; i < 3; i++) { float x = -1.45f + i * 1.05f; Put(m, new(x, Seat, -.05f), i, Things.Seat); Put(fine, new(x + .30f, Seat, .30f), i, q => Bowl(q, Looks.Celadon, .036f, .062f)); }
        Put(m, new(1.62f, Seat, .02f), .2f, Things.Lamp); foreach (int s in (int[])[0, 1]) Put(m, new(1.95f, .0f, .62f + .25f * s), s, q => Plain.Tub(q, .17f, .24f, .7f));
    }, 2.6f) { Plain = 20 };
    public static Vector3 Sits(int i, out Vector3 ahead) { var (s, c) = MathF.SinCos(Watch); ahead = new(s, 0, c); float x = -1.45f + i * 1.05f; var p = Bench + new Vector2(x * c - .05f * s, -x * s - .05f * c); return On(Bench.X, Bench.Y, Seat + .035f) with { X = Isle.Of("tokowa").At.X + p.X, Z = Isle.Of("tokowa").At.Z + p.Y }; }
    public static Matrix4x4 BenchAt => Matrix4x4.CreateRotationY(Watch) * Matrix4x4.CreateTranslation(On(Bench.X, Bench.Y));

    // ---------------------------------------------------------------- small clothes

    /// <summary>Five kimonos on a pole, none longer than a forearm. They are drawn from the middle of the pole, so that the wind can swing them.</summary>
    public static readonly House Wash = new("tokowa-wash", (m, _, _) =>
    {
        m.Bamboo(Looks.Bamboo, new(-1.75f, 0, 0), new(1.75f, 0, 0), .017f); Vector3[] dyes = [new(.62f, .09f, .07f), new(.85f, .80f, .70f), new(.22f, .30f, .42f), new(.80f, .42f, .30f), new(.52f, .50f, .24f)];
        for (int i = 0; i < 5; i++)
        {
            float x = -1.32f + i * .66f, long_ = .40f + .05f * Dice(i + 1500), wind = .05f + .05f * Dice(i + 1510); int own = i; var dye = dyes[i]; Vector4 Dye(float px, float y) { float dot = Pow(Max(0, Sin(px * 62 + own) * Sin(y * 62)), 5); var c = Vector3.Lerp(dye, new(.92f, .84f, .72f), own % 2 == 0 ? dot * .8f : Abs(Sin(y * 40)) > .96f ? .6f : 0); return new(c, 1); }
            // Over the pole and down on both sides, front and back.
            foreach (int s in (int[])[-1, 1]) { m.Sheet(Looks.Hemp, (u, v) => new(x + (u - .5f) * .25f * (1 + .08f * v), .020f - v * long_, s * (.020f + .012f * Sin(u * 14 + own) * v) + wind * v * v), 14, 16, new(0, 0, s), (u, v) => new(u * .25f, v * long_), (u, v) => v > .93f ? new(.9f, .82f, .7f, 1) : Dye(u * .25f, v * long_)); foreach (int k in (int[])[-1, 1]) m.Sheet(Looks.Hemp, (u, v) => new(x + k * (.12f + .15f * u), .020f - v * .19f - .010f * u, s * (.020f + .006f * Sin(u * 9 + v * 5)) + wind * v * v * .3f), 8, 8, new(0, 0, s), (u, v) => new(u * .15f, v * .19f), (u, v) => u > .9f ? new(.9f, .82f, .7f, 1) : Dye(.3f + u * .15f, v * .19f)); }
        }
    }, 2);
    public static readonly (float X, float Z, float Turn) Line = (15.0f, -15.4f, -.35f);
    private const float LineHigh = 1.62f;
    public static Matrix4x4 WashAt(float time) => Matrix4x4.CreateRotationX(.07f * Sin(time * 1.1f) + .04f * Sin(time * 2.7f + 1)) * Matrix4x4.CreateRotationY(Line.Turn) * Matrix4x4.CreateTranslation(On(Line.X, Line.Z, LineHigh));
    public static void Props(Maker m) { var (s, c) = MathF.SinCos(Line.Turn); foreach (float x in (float[])[-1.62f, 1.62f]) Put(m, P(Line.X + x * c, Line.Z - x * s), Line.Turn, q => { foreach (int k in (int[])[-1, 1]) q.Bamboo(Looks.Bamboo, new(0, -.05f, k * .30f), new(0, LineHigh + .12f, -k * .035f), .021f); q.Lash(Looks.Rope, new(0, LineHigh - .03f, 0), Vector3.UnitY, .036f, .007f, 4); }); }

    // ---------------------------------------------------------------- what one bumps into

    public static void Solids(Plan plan)
    {
        foreach (var (x, z, r, high) in Stacks) plan.Post(On(x, z, -.3f), r, high + .3f); plan.Post(On(Kettle.X, Kettle.Y, -.3f), .95f, 1.5f); for (int i = 0; i < 4; i++) plan.Post(On(Kettle.X + (i % 2 * 2 - 1) * 1.25f, Kettle.Y + (i / 2 * 2 - 1) * 1.25f), .10f, 2.3f);
        foreach (var t in Grown) plan.Post(On(t.X, t.Z, -.3f), .36f * t.Thick, 4);
        plan.Post(On(Stacks[4].X + 2.7f, Stacks[4].Z + .5f), .27f, .5f); var none = new Vector4(1, 1, 1, 0); plan.Box(On(Bench.X, Bench.Y, -.3f), new(4.2f, Seat + .3f, .95f), Watch, none); plan.Box(On(Kettle.X - 3.1f, Kettle.Y - 1.0f, -.2f), new(2.0f, 1.25f, .4f), PI / 2 + .25f, none);
    }
}
