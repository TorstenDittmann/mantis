using System.Numerics;
using Mantis.Rendering;
using MantisProject.Homes;
using static System.MathF;

namespace MantisProject.Coast;

/// <summary>
/// The boat of the reed ferry: flat, square at both ends, so that it never has to turn. The ferryman walks to the other end instead. Z runs along it, the bottom lies at 0 in
/// the middle, X is the side of the landing when it lies in the west. One seat is always kept free, and its straw is always wet.
/// </summary>
internal static class Punt
{
    public const float Half = 3.7f, Boards = .115f, End = 2.52f;
    /// <summary>The seat that nobody takes.</summary>
    public static readonly Vector3 Seat = new(.30f, .375f, -1.25f);
    private static readonly float[] Benches = [-1.25f, 1.25f];
    private static readonly Look Pale = new("hinoki", new Wear(.35f, .5f, .05f, .5f) { Uneven = .9f, Tint = new(.86f, .74f, .58f, 1) }), Wet = new("straw", new Wear(.2f, 0) { Uneven = .4f, Tint = new(.16f, .13f, .085f, .9f) });

    /// <summary>The edge of the bottom and the rail: half the width and the height. E runs from -1 to 1.</summary>
    public static Vector2 Line(float e, int k) { float a = Abs(e), plan = 1 - .28f * Pow(a, 3), rise = .34f * Pow(a, 3.4f); return k == 0 ? new(.60f * plan, rise) : new(.77f * plan, .47f + .17f * a * a); }
    private static Vector3 Side(float e, float v, int s, float inward) { var p = Vector2.Lerp(Line(e, 0), Line(e, 1), v); return new(s * (p.X - inward), p.Y, e * Half * (1 + .025f * v)); }

    /// <summary>How high one stands at a point of it. Over a bench one steps.</summary>
    public static float Deck(float z)
    {
        float a = Abs(z), y = float.Lerp(Boards, .335f, Smooth(End - .10f, End + .08f, a)); foreach (float bench in Benches) y = Max(y, .365f * (1 - Smooth(.12f, .27f, Abs(z - bench)))); return y;
    }
    public static float Room(float z) => Line(z / Half, 0).X - .16f;
    private static float Smooth(float a, float b, float x) { x = Math.Clamp((x - a) / (b - a), 0, 1); return x * x * (3 - 2 * x); }
    private static float Dice(int k) => Maker.Dice(k, 1010);

    public static void Build(Maker m, Maker fine)
    {
        foreach (int s in (int[])[-1, 1])
        {
            // Two broad planks on each side. The lower one has been in the water for thirty years.
            m.Sheet(Boat.Hull, (u, v) => Side(u * 2 - 1, v, s, -.004f * Maker.Wave(u * 9, v * 3 + s, 1011) - (v > .5f ? .008f : 0)), 56, 6, new(s, 0, 0), (u, v) => new(u * 7.4f, v * .55f), (u, v) => new(new Vector3(1, .97f, .92f) * (.42f + .55f * Smooth(.18f, .42f, v + .05f * Maker.Wave(u * 14, 3, 1012)) + .16f * Maker.Wave(u * 5, v * 3 + s, 1013)), 1), (_, _, n) => n.X * s < 0 ? -n : n);
            m.Sheet(Boat.Hull, (u, v) => Side(u * 2 - 1, v, s, .034f), 50, 4, new(-s, 0, 0), (u, v) => new(u * 7.4f + 2, v * .55f), (u, v) => new(new Vector3(1.10f, 1.02f, .92f) * (.60f + .28f * v + .14f * Maker.Wave(u * 6, v * 2 + s, 1014)), 1), (_, _, n) => n.X * s > 0 ? -n : n);
            for (int i = 0; i < 28; i++) { float a = i / 14f - 1, b = (i + 1.04f) / 14f - 1; m.Timber(Boat.Hull, Side(a, 1, s, .012f), Side(b, 1, s, .012f), .072f, .036f, Vector3.UnitX, new Vector3(1.4f, 1.28f, 1.12f) * (.82f + .25f * Dice(i / 7 + s * 9 + 40)), .0008f, default, .010f); }
            // Where the pole goes over the rail at each end it has eaten into the wood, and somebody has nailed a piece of bamboo over it.
            foreach (int e in (int[])[-1, 1]) if (e == s) { var p = Side(e * -.78f, 1, -s, .012f); fine.Bamboo(Looks.Bamboo, p + new Vector3(0, .022f, -.24f), p + new Vector3(0, .022f, .26f), .030f, new(.9f, .82f, .66f)); }
            for (int i = 0; i < 26; i++) { var p = Side(-.92f + i * .0736f, .30f, s, -.012f); fine.Box(Boat.Hull, new(.010f, .022f, .036f), p, new(.34f, .32f, .30f), .002f); }
        }
        foreach (int up in (int[])[-1, 1]) m.Sheet(Boat.Hull, (u, v) => { var p = Line(u * 2 - 1, 0); return new((v * 2 - 1) * (p.X - (up > 0 ? .02f : 0)), p.Y + (up > 0 ? .035f : 0), (u * 2 - 1) * Half); }, 44, 5, new(0, up, 0), (u, v) => new(u * 7.4f, v * 1.2f), (u, v) => new(new Vector3(.52f, .49f, .45f) * (.8f + .3f * Maker.Wave(u * 9, v * 4, 1015)), 1));
        // The boards that close it, a cap over them, and a ring on each.
        foreach (int e in (int[])[-1, 1])
        {
            Vector2 low = Line(e, 0), top = Line(e, 1); foreach (int inner in (int[])[0, 1]) { float z = e * (Half - inner * .035f); m.Sheet(Boat.Hull, (u, v) => { var p = Vector2.Lerp(low, top, v); return new((u * 2 - 1) * p.X, p.Y, z + e * .09f * v); }, 8, 4, new(0, 0, inner == 0 ? e : -e), (u, v) => new(u * 1.1f, v * .3f + .3f), (u, v) => new(new Vector3(.95f, .90f, .82f) * (.62f + .3f * v), 1)); }
            m.Timber(Boat.Hull, new(-top.X - .05f, top.Y + .004f, e * (Half + .075f)), new(top.X + .05f, top.Y + .004f, e * (Half + .075f)), .105f, .040f, Vector3.UnitZ, new(1.25f, 1.14f, 1.0f), .002f, default, .010f);
            // The draught marks: a strip of pale wood with a cut for each finger's breadth. The dirt of the lake reaches higher on it than any load that was ever paid for.
            float reach = top.Y - low.Y; m.Sheet(Pale, (u, v) => new((u - .5f) * .105f, low.Y + v * (reach - .02f), e * (Half + .014f + .09f * v)), 2, 24, new(0, 0, e), (u, v) => new(u * .1f, v * .3f), (_, v) => new(Vector3.Lerp(new(.20f, .19f, .13f), new(1.05f, .98f, .86f), Smooth(.60f, .74f, v)), 1));
            for (int i = 1; i < 9; i++) { float v = i / 9.5f; fine.Box(Looks.Dark, new(i % 3 == 0 ? .088f : .052f, .0055f, .004f), new Vector3(i % 3 == 0 ? 0 : -.016f, low.Y + v * (reach - .02f), e * (Half + .016f + .09f * v)), null, .001f); }
            // Boards at the end, on which he stands. His feet have made two hollows there.
            for (int i = 0; i < 8; i++) { float z = e * (End + .06f + i * .142f), w = Line(z / Half, 1).X - .055f; m.Timber(Boat.Hull, new(-w, .318f, z), new(w, .318f, z), .134f, .028f, Vector3.UnitZ, new Vector3(1.35f, 1.24f, 1.08f) * (.72f + .30f * Dice(i + 60 + 10 * e)), .003f, default, .006f); }
        }
        foreach (float z in Benches) { float w = Line(z / Half, 1).X - .02f; m.Timber(Boat.Hull, new(-w, .342f, z), new(w, .342f, z), .27f, .036f, Vector3.UnitZ, z < 0 ? new(.95f, .88f, .78f) : new(1.4f, 1.28f, 1.1f), .003f, default, .010f); foreach (int s in (int[])[-1, 1]) m.Timber(Boat.Hull, new(s * (w - .10f), .03f, z), new(s * (w - .10f), .33f, z), .16f, .034f, Vector3.UnitZ, new(.8f, .74f, .66f), .003f); }
        // Loose boards over the water that always stands in it.
        for (int i = -3; i <= 3; i++) foreach (var (a, b) in ((float, float)[])[(-End + .02f, -1.12f), (-1.10f, 1.10f), (1.12f, End - .02f)]) { float x = i * .142f, y = .098f + .02f * Pow(Max(Abs(a), Abs(b)) / 2.5f, 3); m.Timber(Boat.Hull, new(x, y, a + .02f * Dice(i + 90)), new(x, y, b - .02f * Dice(i + 100)), .132f, .022f, Vector3.UnitX, new Vector3(1.15f, 1.06f, .94f) * (.70f + .34f * Dice(i * 3 + (int)(a * 5) + 120)), .003f); }
        // Straw to sit on: a dry one, and the one on the seat that is kept.
        Things.Put(fine, new(-.20f, .360f, 1.25f), .5f, Things.Seat, 0, 0, .82f); Things.Put(fine, Seat with { Y = .360f }, 1.9f, Soaked, 0, 0, .82f);
    }
    /// <summary>The same straw, dark, flat and full of water.</summary>
    private static void Soaked(Maker m) => m.Sheet(Wet, (u, v) => { float a = u * Tau, r = .235f * Min(1, v * 1.12f), ring = r / .235f * 11 % 1, edge = v > .9f ? (v - .9f) * 10 : 0; return new(Cos(a) * (r + .014f * Sin(edge * PI)), (.020f + .004f * Abs(Sin(PI * ring))) * (1 - edge) - .010f * Exp(-r * r * 60), Sin(a) * (r + .014f * Sin(edge * PI))); }, 48, 18, Vector3.UnitY, (u, v) => new(u * 1.4f, v * 1.3f), (_, v) => new(new Vector3(.92f, .88f, .78f) * (.7f + .3f * Abs(Sin(PI * v * 12.3f))), 1), (u, v, n) => v < .9f && n.Y < 0 ? -n : n);

    /// <summary>The bent stick at the end that goes first, with a hook for the lamp.</summary>
    public static readonly Vector3 Lamp = new(0, 1.40f, 3.62f);
    public static void Crook(Maker m)
    {
        m.Tube(Looks.Smoked, [new(0, .10f, 3.40f), new(0, .80f, 3.40f), new(.01f, 1.45f, 3.36f), new(0, 1.70f, 3.44f), new(0, 1.70f, 3.62f), new(0, 1.62f, 3.68f)], t => .020f - .010f * t, new(.9f, .82f, .74f), 8, null, 0, true); m.Cord(Looks.Rope, .003f, new Vector3(0, 1.66f, 3.62f), new Vector3(0, 1.54f, 3.62f)); m.Lash(Looks.Rope, new(0, .52f, 3.40f), Vector3.UnitY, .024f, .006f, 5);
    }
}
