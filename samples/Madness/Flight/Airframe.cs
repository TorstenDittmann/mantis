using System.Numerics;
using Mantis.Core;
using Mantis.Rendering;

namespace MantisProject;

/// <summary>
/// The outside of the expedition's planes: a big high-wing cabin plane of ribbed metal with three engines, of no maker that ever was. Everything is in the
/// frame that <see cref="Planes"/> describes. Pieces that a storm tears off are built apart.
/// </summary>
internal static class Airframe
{
    /// <summary>Windows of the cabin along Z. All are as high as the band from <see cref="Sill"/> to <see cref="Lintel"/>.</summary>
    public static readonly (float From, float To)[] Panes = [(-2.35f, -1.45f), (-1.05f, -.15f), (.25f, 1.15f)];
    public static readonly (float From, float To) Back = (1.95f, 2.75f), Door = (1.6f, 2.8f);
    public const float Sill = .02f, Lintel = .62f, Step = -.93f, Top = .80f;

    // Half the width, bottom, top, radius of the lower and of the upper edge, and the rise of the roof, along Z.
    private static readonly (float Z, float Wide, float Low, float High, float Round, float Roof, float Crown)[] Ribs =
    [
        (-6.72f, .40f, -.62f, .06f, .24f, .22f, .06f), (-6.4f, .56f, -.80f, .13f, .24f, .20f, .06f), (-5.9f, .80f, -.95f, .19f, .20f, .16f, .05f), (-5.35f, .98f, -1.03f, .22f, .16f, .10f, .04f), (-4.2f, 1.08f, -1.05f, .22f, .13f, .04f, .02f), (-2.9f, 1.10f, -1.05f, .22f, .12f, .02f, .0f),
        (-2.9f, 1.10f, -1.05f, 1.10f, .12f, .16f, .05f), (3.6f, 1.10f, -1.05f, 1.10f, .12f, .16f, .05f), (5.2f, .90f, -.78f, 1.08f, .16f, .20f, .05f), (7.2f, .56f, -.28f, 1.00f, .18f, .22f, .05f), (9.0f, .20f, .22f, .92f, .10f, .12f, .02f), (9.8f, .05f, .46f, .88f, .04f, .04f, 0),
    ];
    private static (float Wide, float Low, float High, float Round, float Roof, float Crown) Rib(float z, bool front)
    {
        int from = front ? 0 : 6, to = front ? 5 : Ribs.Length - 1; for (int i = from; i < to; i++) if (z <= Ribs[i + 1].Z || i == to - 1) { var (a, b) = (Ribs[i], Ribs[i + 1]); float t = Math.Clamp((z - a.Z) / (b.Z - a.Z), 0, 1); if (!front && i > 6 || front && i < 3) t = t * t * (3 - 2 * t) * .35f + t * .65f; float L(float x, float y) => x + (y - x) * t; return (L(a.Wide, b.Wide), L(a.Low, b.Low), L(a.High, b.High), L(a.Round, b.Round), L(a.Roof, b.Roof), L(a.Crown, b.Crown)); }
        return default;
    }
    // The way around half a section: 0 to 1 under the floor, to 2 around the edge, to 3 up the side, to 4 around the upper edge, to 5 over the roof.
    private static Vector3 Skin(float s, float z, bool front, float side, float inset)
    {
        var (w, low, high, round, roof, crown) = Rib(z, front); w -= inset; low += inset; high -= inset; round = MathF.Max(.01f, round - inset * .5f); roof = MathF.Max(.01f, roof - inset * .5f); float x, y;
        if (s <= 1) (x, y) = ((w - round) * s, low); else if (s <= 2) { float a = (s - 1) * MathF.PI / 2; (x, y) = (w - round + round * MathF.Sin(a), low + round - round * MathF.Cos(a)); }
        else if (s <= 3) (x, y) = (w, low + round + (high - roof - low - round) * (s - 2)); else if (s <= 4) { float a = (s - 3) * MathF.PI / 2; (x, y) = (w - roof + roof * MathF.Cos(a), high - roof + roof * MathF.Sin(a)); }
        else { float t = 5 - s; (x, y) = ((w - roof) * t, high + crown * (1 - t * t)); }
        return new(x * side, y, z);
    }
    private static float Height(float y) => 2 + (y + 1.05f - .12f) / (1.10f - .16f + 1.05f - .12f);

    /// <summary>The sheet metal of the body, or with an inset the felt on its inside. The windows and the door are cut out.</summary>
    public static void Body(Smith smith, Metal metal, float inset, float worn, float tone)
    {
        bool inside = inset > 0; var stops = new SortedSet<float> { -2.9f, -2.6f, 3.6f, 3.3f }; foreach (var (a, b) in Panes.Append(Back).Append(Door)) { stops.Add(a); stops.Add(b); } if (!inside) foreach (float z in Smith.Steps(3.6f, 9.8f, 22)) stops.Add(z);
        var vs = stops.Where((z, i) => i == 0 || z - stops.ElementAt(i - 1) > .001f).ToArray(); float h = inset > 0 ? .02f : 0;
        float[] us = [.. Smith.Steps(0, 1, 2), .. Smith.Steps(1.25f, 2, 3), Height(Step), Height(-.45f), Height(Sill), Height(.3f), Height(Lintel), Height(Top), .. Smith.Steps(3, 4, 5), 4.5f, 5]; Array.Sort(us);
        foreach (float side in (float[])[-1, 1])
        {
            bool Open(int i, int j)
            {
                float u = (us[i] + us[i + 1]) / 2, z = (vs[j] + vs[j + 1]) / 2; bool band = u > Height(Sill) - .001f && u < Height(Lintel) + .001f; if (band && Panes.Any(p => z > p.From && z < p.To)) return true;
                return side > 0 ? band && z > Back.From && z < Back.To : u > Height(Step) - .002f && u < Height(Top) && z > Door.From && z < Door.To;
            }
            smith.Sheet(metal, us, vs, (u, z) => Skin(u, z, false, side, inset), (u, z) => new(Around(u, z) + inset, z), p => (new Vector3(p.X, p.Y - .1f, 0)) * (inside ? -1 : 1), worn, tone, Open);
        }
    }
    private static float Around(float s, float z) => s <= 1 ? s : s <= 2 ? 1 + (s - 1) * .2f : s <= 3 ? 1.2f + (s - 2) * 1.87f : s <= 4 ? 3.07f + (s - 3) * .25f : 3.32f + (s - 4);

    /// <summary>What one sees through the door and the windows of a plane that stands: felt on the walls, boards, ribs, a bench, and what is left of the freight.</summary>
    /// <param name="full">With the drill's boxes in it, or stripped for the pass.</param>
    /// <param name="seed">After a storm: how everything has been thrown about. Zero is in order.</param>
    public static void Hold(Smith s, bool full, int seed)
    {
        Body(s, Metal.Felt, .05f, .4f, .35f); for (int i = 0; i < 7; i++) s.Slab(Metal.Wood, new(-.84f + i * .28f, -.955f, .35f), new(.268f, .03f, 6.4f), Quaternion.Identity, .004f, .75f, .1f + .25f * Aloft.Noise(i * 1.7f, 3, 1));
        foreach (float z in (float[])[-2.75f, -1.25f, .05f, 1.4f, 2.95f]) { foreach (float x in (float[])[-1, 1]) if (x > 0 || z is < 1.3f or > 2.9f) s.Slab(Metal.Smooth, new(x * 1.01f, .02f, z), new(.05f, 1.9f, .05f), Quaternion.Identity, .008f, .3f, 2); s.Slab(Metal.Smooth, new(0, 1.0f, z), new(1.98f, .05f, .05f), Quaternion.Identity, .008f, .3f, 2); }
        // The bulkhead before the tail, with a net on it.
        s.Slab(Metal.Wood, new(0, 0, 3.55f), new(2.02f, 1.98f, .02f), Quaternion.Identity, .003f, .3f, .4f); for (int i = 0; i < 9; i++) { s.Rod(Metal.Web, new(-.8f + i * .2f, -.6f, 3.50f), new(-.8f + i * .2f, .7f, 3.50f), .006f, 5); if (i < 7) s.Rod(Metal.Web, new(-.8f, -.55f + i * .2f, 3.50f), new(.8f, -.55f + i * .2f, 3.50f), .006f, 5); }
        // A bench of canvas on tubes along the right side.
        s.Slab(Metal.Leather, new(.76f, -.50f, -1.0f), new(.44f, .05f, 2.6f), Quaternion.Identity, .02f, .8f, .1f); foreach (float z in (float[])[-2.2f, -1.0f, .2f]) { s.Rod(Metal.Iron, new(.56f, -.94f, z), new(.56f, -.5f, z), .014f, 8, .5f); s.Rod(Metal.Iron, new(.56f, -.53f, z), new(.98f, -.53f, z), .012f, 8, .5f); }
        float H(int k) => Aloft.Noise(k * 7.31f, seed * 3.7f, 5); void Crate(int k, Vector3 at, Vector3 size, float turn)
        {
            var q = Quaternion.CreateFromAxisAngle(Vector3.UnitY, turn); if (seed != 0) { q = Quaternion.CreateFromYawPitchRoll(turn + 2 * H(k), .5f * H(k + 20), .9f * H(k + 40)); at += new Vector3(.35f * H(k + 60), .06f, .5f * H(k + 80)); } Vector3 P(float x, float y, float z) => at + Vector3.Transform(new(x * size.X, y * size.Y, z * size.Z), q);
            s.Slab(Metal.Wood, at, size, q, .006f, .5f, .15f + .2f * H(k)); foreach (float x in (float[])[-.42f, .42f]) foreach (float z in (float[])[-.505f, .505f]) s.Slab(Metal.Wood, P(x, 0, z), new(size.X * .12f, size.Y * .98f, .018f), q, .004f, .7f, .3f); foreach (float x in (float[])[-.3f, .3f]) s.Slab(Metal.Wood, P(x, .51f, 0), new(size.X * .1f, .018f, size.Z), q, .004f, .7f, .3f);
        }
        if (full) { Crate(1, new(.45f, -.64f, 2.95f), new(.95f, .58f, .7f), .03f); Crate(2, new(.50f, -.13f, 3.0f), new(.7f, .42f, .55f), -.12f); Crate(3, new(-.55f, -.70f, 3.15f), new(.6f, .46f, .5f), .08f); Crate(4, new(-.70f, -.68f, .75f), new(.5f, .5f, .8f), 0); Crate(5, new(-.72f, -.72f, -.4f), new(.46f, .42f, .9f), .05f); }
        else { Crate(1, new(.62f, -.72f, 3.05f), new(.6f, .42f, .6f), .1f); foreach (var (x, z) in ((float, float)[])[(-.72f, 3.2f), (-.40f, 3.24f), (-.70f, .9f)]) { s.Slab(Metal.Enamel, new(x, -.70f, z), new(.26f, .46f, .18f), Quaternion.CreateFromAxisAngle(Vector3.UnitY, x), .03f, .5f, .6f); s.Lathe(Metal.Brass, new(x + .06f, -.47f, z), Vector3.UnitY, [new(.03f, 0), new(.03f, .03f), new(0, .032f)], 12, .5f); } }
        // Rope on a peg, and two sleeping bags rolled up.
        for (int k = 0; k < 4; k++) s.Pipe(Metal.Web, [.. Enumerable.Range(0, 20).Select(i => new Vector3(.96f - .015f * k, .12f + (.21f + .012f * k) * MathF.Cos(i * MathF.Tau / 20), 1.62f + (.12f + .01f * k) * MathF.Sin(i * MathF.Tau / 20)))], .012f, 6, .3f, 0, true);
        for (int k = 0; k < 2; k++) { var at = new Vector3(.70f, -.33f, -.1f - k * .5f); s.Lathe(Metal.Wool, at - new Vector3(.30f, 0, 0), Vector3.UnitX, [new(0, 0), new(.10f, .01f), new(.145f, .04f), new(.15f, .16f), new(.13f, .20f), new(.15f, .24f), new(.15f, .42f), new(.13f, .46f), new(.145f, .56f), new(.10f, .59f), new(0, .60f)], 18, .4f, .3f + .5f * k); }
    }
    /// <summary>What lies before the cabin: the tub with the cockpit in it, the deck over the instruments, the frames of the glass and the roof.</summary>
    public static void Nose(Smith smith)
    {
        float[] vs = [.. Smith.Steps(-6.72f, -5.35f, 9), -4.8f, -4.2f, -3.5f, -2.9f], us = [.. Smith.Steps(0, 1, 3), .. Smith.Steps(1.2f, 2, 4), 2.5f, .. Smith.Steps(3, 4, 5), 4.33f, 4.66f, 5];
        // Behind the glass the tub is open at the top.
        foreach (float side in (float[])[-1, 1]) smith.Sheet(Metal.Ribbed, us, vs, (u, z) => Skin(u, z, true, side, 0), (u, z) => new(Around(u, z), z), p => new(p.X, p.Y + .4f, -.02f), .1f, 0, (i, j) => us[i] >= 3.99f && vs[j] >= -5.36f);
        smith.Sheet(Metal.Smooth, Smith.Steps(-1, 1, 12), [-3.05f, -3.0f, -2.6f], (u, z) => new(u * 1.09f, 1.10f + .05f * (1 - u * u) - .16f * MathF.Pow(MathF.Abs(u), 8), z), (u, z) => new(u, z), _ => Vector3.UnitY);
        // The roof over the seats, in one curve from the glass to the wing.
        smith.Sheet(Metal.Smooth, Smith.Steps(-1, 1, 14), Smith.Steps(-4.84f, -2.85f, 6), Roof, (u, z) => new(u, z), _ => Vector3.UnitY, .1f);
        smith.Sheet(Metal.Enamel, Smith.Steps(-1, 1, 14), Smith.Steps(-4.80f, -2.9f, 6), (u, z) => Roof(u * .97f, z) - new Vector3(0, .035f, 0), (u, z) => new(u, z), _ => -Vector3.UnitY, .1f);
        // Frames: feet along the sill, posts, and rails under the roof.
        foreach (var (a, b, r) in Frame) foreach (float side in (float[])[-1, 1]) smith.Rod(Metal.Smooth, a with { X = a.X * side }, b with { X = b.X * side }, r, 8, .3f, 2);
        // The wall between the cockpit and the cabin, seen from the front above the tub.
        smith.Quad(Metal.Smooth, new(-1.08f, .2f, -2.905f), new(-.36f, .2f, -2.905f), new(-.36f, 1.1f, -2.905f), new(-1.08f, 1.1f, -2.905f), -Vector3.UnitZ); smith.Quad(Metal.Smooth, new(1.08f, .2f, -2.905f), new(.36f, .2f, -2.905f), new(.36f, 1.1f, -2.905f), new(1.08f, 1.1f, -2.905f), -Vector3.UnitZ);
    }
    private static Vector3 Roof(float u, float z) { float t = (z + 4.84f) / 1.99f; return new(u * (.93f + .16f * MathF.Min(1, t * 1.4f)), 1.02f + .10f * t + .05f * (1 - u * u) - .10f * MathF.Pow(MathF.Abs(u), 7), z - .10f * (1 - u * u) * (1 - t)); }
    /// <summary>The corners of the glass on the right side: base and head of the middle post, of the corner post, of the side post and of the back.</summary>
    public static readonly Vector3 A0 = new(0, .25f, -5.50f), A1 = new(0, 1.07f, -4.95f), B0 = new(.97f, .24f, -5.18f), B1 = new(.92f, .98f, -4.84f), C0 = new(1.05f, .24f, -4.02f), C1 = new(1.05f, 1.0f, -4.02f), D0 = new(1.08f, .24f, -2.92f), D1 = new(1.08f, 1.02f, -2.92f);
    public static readonly (Vector3, Vector3, float)[] Frame = [(A0, A1, .018f), (B0, B1, .026f), (C0, C1, .020f), (D0, D1, .022f), (A0, B0, .022f), (A1, B1, .022f), (B0, C0, .022f), (B1, C1, .020f), (C0, D0, .022f), (C1, D1, .020f)];

    /// <summary>Thickness and height of the wing at a place from -1 (left end) to 1 and from its front edge 0 to its back edge 1.</summary>
    internal static Vector3 Foil(float span, float around)
    {
        // Around 0 to 1 over the top from back to front, 1 to 2 below from front to back.
        float s = MathF.Abs(span), end = MathF.Min(1, (1 - s) / .055f), tip = MathF.Sqrt(MathF.Max(0, 1 - (1 - end) * (1 - end))), chord = float.Lerp(3.8f, 2.5f, MathF.Max(0, (s - .28f) / .72f)), thick = float.Lerp(.56f, .20f, MathF.Max(0, (s - .2f) / .8f)) * (.12f + .88f * tip);
        bool over = around <= 1; float t = over ? 1 - around : around - 1; t = t * t * (3 - 2 * t) * .4f + t * .6f; if (t < .5f) t = t * t * 2 * .6f + t * .4f; float half = 2.2f * MathF.Sqrt(MathF.Max(0, t)) * (1 - t) * (1 + .35f * t), y = over ? half * .56f * thick : -half * .27f * thick;
        float front = -3.1f + (s - .28f) * .75f * (s > .28f ? 1 : 0), inset = (1 - tip) * chord * .28f; return new(span * 13.5f, 1.24f + s * .22f + y + .06f * thick / .5f, front + inset + t * (chord - 2 * inset));
    }
    /// <summary>The wing from one place of its span to another.</summary>
    public static void Wing(Smith smith, float from, float to)
    {
        int steps = (int)(MathF.Abs(to - from) * 26) + 4; var us = new List<float>(Smith.Steps(from, to, steps)); foreach (float t in (float[])[-.995f, -.985f, -.97f, .97f, .985f, .995f]) if (t > MathF.Min(from, to) && t < MathF.Max(from, to)) us.Add(t); us.Sort();
        smith.Sheet(Metal.Ribbed, us.ToArray(), Smith.Steps(0, 2, 40), Foil, (u, v) => new(u * 13.5f, (v <= 1 ? v : 2 - v) * 3.4f), p => { float mid = 1.24f + MathF.Abs(p.X) / 13.5f * .22f; return new(p.X * .0f, p.Y - mid + .01f, MathF.Abs(p.Y - mid) < .03f ? p.Z + 1.2f : 0); }, .1f, 1);
    }

    public static void Tail(Smith smith)
    {
        // A tailplane and a rounded fin with its rudder.
        Vector3 Plane(float u, float a) { float s = MathF.Abs(u), tip = MathF.Sqrt(MathF.Max(0, 1 - MathF.Pow(s, 6))), chord = (1.9f - .7f * s) * tip, t = a <= 1 ? 1 - a : a - 1, y = .32f * MathF.Sqrt(t) * (1 - t) * (.35f + .65f * tip) * (a <= 1 ? 1 : -1); return new(u * 4.3f, .64f + y, 7.85f + .35f * s + (1 - tip) * .6f + t * chord); }
        smith.Sheet(Metal.Ribbed, Smith.Steps(-1, 1, 34), Smith.Steps(0, 2, 20), Plane, (u, v) => new(u * 4.3f, v), p => new(0, p.Y - .64f, 0), .1f, 1);
        Vector3 Fin(float u, float a) { float shape = MathF.Sqrt(MathF.Max(0, 1 - MathF.Pow(u, 3.2f))), chord = .5f + 1.75f * shape * (1 - .25f * u), t = a <= 1 ? 1 - a : a - 1, x = .26f * MathF.Sqrt(t) * (1 - t) * (.3f + .7f * shape) * (a <= 1 ? 1 : -1); return new(x, .55f + u * 2.5f, 10.15f - chord + t * chord - .1f * u); }
        smith.Sheet(Metal.Ribbed, Smith.Steps(0, 1, 24), Smith.Steps(0, 2, 20), Fin, (u, v) => new(v, u * 2.5f), p => new(p.X, 0, 0), .1f, 1);
        foreach (float s in (float[])[-1, 1]) { smith.Rod(Metal.Iron, new(s * .2f, .1f, 8.4f), new(s * 2.4f, .60f, 8.6f), .022f); smith.Rod(Metal.Iron, new(s * 2.4f, .68f, 8.6f), new(.0f, 2.1f, 9.0f), .008f, 5); }
        smith.Pipe(Metal.Iron, [new(0, .05f, 7.3f), new(0, -.75f, 7.55f), new(0, -1.05f, 7.7f)], .045f); smith.Slab(Metal.Wood, new(0, -1.19f, 7.65f), new(.2f, .05f, .75f), Quaternion.CreateFromAxisAngle(Vector3.UnitX, .06f), .02f, .6f);
    }

    /// <summary>A leg with its ski, on the left (-1) or right side.</summary>
    public static void Leg(Smith smith, float side)
    {
        Vector3 S(float x, float y, float z) => new(x * side, y, z); var foot = S(2.1f, -2.12f, -1.1f);
        smith.Rod(Metal.Iron, S(1.02f, -.86f, -1.7f), foot, .048f, 12, .3f, 1); smith.Rod(Metal.Iron, S(1.02f, -.86f, .2f), foot, .042f, 12, .3f, 1); smith.Rod(Metal.Smooth, S(2.55f, 1.05f, -1.4f), S(2.13f, -.9f, -1.13f), .062f, 14, .2f, 2); smith.Rod(Metal.Iron, S(2.13f, -.9f, -1.13f), foot, .036f, 12, .6f); smith.Rod(Metal.Leather, S(2.14f, -1.25f, -1.13f), S(2.11f, -.85f, -1.12f), .075f, 12, .6f);
        // The ski: a trough of ash with a steel sole, turned up in front.
        Vector3 Ski(float u, float t) { float nose = MathF.Max(0, .22f - t) / .22f, tail = MathF.Max(0, t - .92f) / .08f, w = .34f * (1 - .55f * nose * nose - .15f * tail); return S(2.1f + u * w, -2.33f + .52f * nose * nose + .05f * tail * tail + .012f * u * u, -3.05f + 3.95f * t); }
        float[] ts = [.. Smith.Steps(0, .26f, 12), .. Smith.Steps(.35f, .9f, 6), 1]; smith.Sheet(Metal.Wood, Smith.Steps(-1, 1, 6), ts, (u, t) => Ski(u, t) + new Vector3(0, .055f, 0), (u, t) => new(u * .34f, t * 3.95f), _ => Vector3.UnitY, .7f, .5f); smith.Sheet(Metal.Iron, Smith.Steps(-1, 1, 6), ts, Ski, (u, t) => new(u * .34f, t * 3.95f), _ => -Vector3.UnitY, .9f, .3f);
        foreach (float e in (float[])[-1, 1]) smith.Sheet(Metal.Wood, [0, 1], ts, (h, t) => Ski(e, t) + new Vector3(0, h * .055f, 0), (h, t) => new(h * .06f, t * 3.95f), p => new((p.X - 2.1f * side), 0, 0), 1, .5f);
        smith.Box(Metal.Iron, S(2.1f, -2.28f, -1.5f) - new Vector3(.06f, 0, 0), S(2.1f, -2.05f, -.7f) + new Vector3(.06f, 0, 0), .02f, .5f); foreach (float z in (float[])[-2.65f, .55f]) smith.Rod(Metal.Iron, S(2.1f, -2.2f, z), S(2.1f, -1.35f, -1.1f), .007f, 5, .3f);
    }

    /// <summary>One engine on its bearers, its front at the origin and forward -Z: nine cylinders, a ring that takes the smoke, and a cowl behind them.</summary>
    public static void Engine(Smith smith, bool pod)
    {
        smith.Lathe(Metal.Smooth, new(0, 0, .55f), -Vector3.UnitZ, [new(.23f, 0), new(.235f, .22f), new(.20f, .30f), new(.17f, .33f), new(.15f, .46f), new(.09f, .52f), new(.055f, .53f), new(.055f, .60f), new(0, .60f)], 24, .3f, .4f);
        for (int i = 0; i < 9; i++)
        {
            float a = i * MathF.Tau / 9 + MathF.PI / 2; var way = new Vector3(MathF.Cos(a), MathF.Sin(a), 0); var side = new Vector3(-way.Y, way.X, 0); var at = new Vector3(0, 0, .30f); var fins = new List<Vector2> { new(.075f, .20f) };
            for (int k = 0; k < 9; k++) { float y = .245f + k * .022f, r = k > 5 ? .10f : .088f; fins.AddRange([new(.066f, y), new(r, y + .002f), new(r, y + .008f), new(.066f, y + .010f)]); } fins.AddRange([new(.07f, .455f), new(.055f, .475f), new(0, .48f)]); smith.Lathe(Metal.Iron, at, way, fins.ToArray(), 12, .15f, .2f);
            // Rockers, pushrods, the spark leads and a pipe to the ring.
            smith.Box(Metal.Smooth, at + way * .485f - new Vector3(.03f), at + way * .485f + new Vector3(.03f), .01f, .4f, .4f); foreach (float s in (float[])[-1, 1]) smith.Rod(Metal.Iron, at + way * .21f + side * s * .03f + new Vector3(0, 0, -.12f), at + way * .48f + side * s * .045f + new Vector3(0, 0, -.07f), .008f, 6, .7f);
            smith.Pipe(Metal.Burnt, [at + way * .44f + new Vector3(0, 0, -.06f), at + way * .47f + new Vector3(0, 0, -.16f), at + way * .53f + new Vector3(0, 0, -.18f)], .026f, 8, .5f); smith.Pipe(Metal.Brass, [at + way * .24f + side * .05f + new Vector3(0, 0, .05f), at + way * .4f + side * .09f + new Vector3(0, 0, .03f), at + way * .45f + side * .05f], .005f, 5);
        }
        // A ring of sheet around the cylinders keeps the snow off and guides the air.
        smith.Lathe(Metal.Smooth, new(0, 0, -.13f), Vector3.UnitZ, [new(.574f, .05f), new(.574f, .012f), new(.584f, -.004f), new(.597f, -.008f), new(.610f, .004f), new(.622f, .05f), new(.624f, .12f), new(.616f, .22f), new(.602f, .30f), new(.598f, .30f), new(.600f, .22f), new(.590f, .12f), new(.574f, .05f)], 56, .25f); for (int k = 0; k < 9; k++) { float a = (k + .5f) * MathF.Tau / 9; var way = new Vector3(MathF.Sin(a), MathF.Cos(a), 0); smith.Rod(Metal.Iron, way * .30f + new Vector3(0, 0, .14f), way * .595f + new Vector3(0, 0, .06f), .009f, 6, .5f); smith.Lathe(Metal.Iron, way * .620f + new Vector3(0, 0, -.02f), way, [new(.011f, 0), new(.009f, .006f), new(0, .007f)], 8, .8f); }
        smith.Pipe(Metal.Burnt, [.. Enumerable.Range(0, 16).Select(k => new Vector3(.54f * MathF.Cos(k * MathF.PI / 8), .54f * MathF.Sin(k * MathF.PI / 8), .13f))], .034f, 12, 0, 0, true); smith.Pipe(Metal.Burnt, [new(.38f, -.38f, .12f), new(.46f, -.46f, .35f), new(.45f, -.47f, 1.0f), new(.45f, -.48f, 1.5f)], .045f, 12, .5f);
        if (!pod) return;
        smith.Lathe(Metal.Smooth, new(0, 0, .46f), Vector3.UnitZ, [new(0, 0), new(.40f, 0), new(.44f, .05f), new(.46f, .4f), new(.45f, .9f), new(.38f, 1.4f), new(.24f, 1.95f), new(.08f, 2.4f), new(0, 2.45f)], 28, .1f, 0); smith.Rod(Metal.Brass, new(0, .44f, 1.0f), new(0, .49f, 1.0f), .05f, 12);
    }
    /// <summary>An engine as one sees it from far away, with two still blades.</summary>
    public static void Plain(Smith smith, bool pod, float turn)
    {
        smith.Lathe(Metal.Smooth, new(0, 0, .55f), -Vector3.UnitZ, [new(.23f, 0), new(.20f, .30f), new(.09f, .52f), new(0, .60f)], 10, .3f, .4f); smith.Lathe(Metal.Smooth, new(0, 0, -.13f), Vector3.UnitZ, [new(.59f, .05f), new(.61f, .004f), new(.624f, .12f), new(.602f, .30f), new(.59f, .05f)], 18, .25f);
        for (int i = 0; i < 9; i++) { float a = i * MathF.Tau / 9 + MathF.PI / 2; smith.Lathe(Metal.Iron, new(0, 0, .30f), new(MathF.Cos(a), MathF.Sin(a), 0), [new(.09f, .2f), new(.09f, .46f), new(0, .48f)], 6, .15f, .2f); }
        foreach (float s in (float[])[-1, 1]) smith.Slab(Metal.Iron, new(s * .75f * MathF.Cos(turn), s * .75f * MathF.Sin(turn), -.12f), new(1.4f, .19f, .03f), Quaternion.CreateFromAxisAngle(Vector3.UnitZ, turn), .005f, .1f, .4f);
        if (pod) smith.Lathe(Metal.Smooth, new(0, 0, .46f), Vector3.UnitZ, [new(0, 0), new(.44f, .05f), new(.46f, .4f), new(.45f, .9f), new(.38f, 1.4f), new(.24f, 1.95f), new(0, 2.45f)], 14, .1f, 0);
    }
    /// <summary>What holds the engines under the wing, on one side.</summary>
    public static void Bearers(Smith smith, float side)
    {
        Vector3 S(float x, float y, float z) => new(x * side, y, z); foreach (float x in (float[])[3.88f, 4.52f]) { smith.Rod(Metal.Smooth, S(x, .25f, -3.0f), S(x - .1f, 1.2f, -2.5f), .035f, 10, .2f, 2); smith.Rod(Metal.Smooth, S(x, .25f, -2.6f), S(x - .1f, 1.15f, -1.3f), .03f, 10, .2f, 2); } smith.Rod(Metal.Smooth, S(1.05f, -.75f, -1.5f), S(3.95f, -.2f, -2.4f), .035f, 10, .2f, 2); smith.Rod(Metal.Smooth, S(3.9f, -.25f, -2.3f), S(2.6f, 1.05f, -1.4f), .03f, 10, .2f, 2);
        // The long struts to the wing.
        foreach (float z in (float[])[-2.1f, -.3f]) smith.Rod(Metal.Smooth, S(1.06f, -.8f, z * .8f - .2f), S(7.6f, 1.18f, z + .15f), .05f, 12, .15f, 2);
    }
    /// <summary>Two blades of metal, thinner and flatter toward their ends, around the origin and forward -Z.</summary>
    public static void Propeller(Smith smith)
    {
        smith.Lathe(Metal.Smooth, new(0, 0, .10f), -Vector3.UnitZ, [new(0, 0), new(.10f, 0), new(.105f, .10f), new(.07f, .18f), new(.03f, .24f), new(0, .25f)], 20, .5f, .5f);
        foreach (float s in (float[])[-1, 1]) smith.Sheet(Metal.Smooth, Smith.Steps(.06f, 1.45f, 26), Smith.Steps(0, 2, 14), (r, a) => { float f = r / 1.45f, c = .10f + .13f * MathF.Sin(MathF.Min(1, f * 1.25f) * 2.2f) * MathF.Sqrt(MathF.Max(.0f, 1 - MathF.Pow(f, 9))), pitch = 1.15f - .85f * f, thick = .045f * (1 - f) + .007f, x = (a <= 1 ? a * 2 - 1 : 3 - 2 * a) * c / 2, y = (a <= 1 ? 1 : -.25f) * thick * (1 - MathF.Pow(MathF.Abs(a <= 1 ? a * 2 - 1 : 3 - 2 * a), 2)); if (f < .12f) (x, y) = (x * .5f, y + (a <= 1 ? 1 : -1) * .02f); return new(r * s, (x * MathF.Cos(pitch) - y * MathF.Sin(pitch)) * s, -(x * MathF.Sin(pitch) + y * MathF.Cos(pitch))); }, (r, a) => new(r, a), p => new(0, -MathF.Sin(1.15f - .85f * MathF.Abs(p.X) / 1.45f) * 0, 0), .4f, .6f);
    }
    /// <summary>Small things that make it a machine: steps, rails, a mast with its wire, the tube that feels the speed, and a name on the side.</summary>
    public static IEnumerable<float> Fittings(Smith smith, Font font)
    {
        smith.Rod(Metal.Iron, new(0, 1.5f, -.6f), new(0, 2.15f, -.5f), .02f, 8); smith.Rod(Metal.Iron, new(0, 2.12f, -.5f), new(0, 3.0f, 9.3f), .004f, 4); smith.Rod(Metal.Iron, new(-8.2f, 1.36f, -2.6f), new(-8.2f, 1.30f, -3.5f), .014f, 8); smith.Rod(Metal.Brass, new(-8.2f, 1.30f, -3.5f), new(-8.2f, 1.30f, -3.68f), .010f, 8);
        foreach (float s in (float[])[-1, 1]) { smith.Pipe(Metal.Iron, [new(s * 1.1f, .92f, -2.6f), new(s * 1.16f, .92f, -2.4f), new(s * 1.16f, .92f, 1.2f), new(s * 1.1f, .92f, 1.4f)], .011f, 6); foreach (float y in (float[])[-.55f, -.05f]) smith.Pipe(Metal.Iron, [new(s * 1.06f, y, -3.5f), new(s * 1.16f, y - .03f, -3.5f), new(s * 1.16f, y - .03f, -3.25f), new(s * 1.08f, y, -3.25f)], .012f, 6); }
        smith.Box(Metal.Iron, new(-1.45f, -1.28f, 1.85f), new(-1.08f, -1.24f, 2.55f), .01f, .7f); foreach (float z in (float[])[1.9f, 2.5f]) smith.Rod(Metal.Iron, new(-1.4f, -1.26f, z), new(-1.02f, -.95f, z), .012f, 6);
        void Name(string text, float size, float y, float z, float side) => smith.Letters(Metal.Chalk, text, font, size, .004f, Matrix4x4.CreateRotationY(side * MathF.PI / 2) * Matrix4x4.CreateTranslation(side * 1.106f, y, z), .6f, 1);
        foreach (float s in (float[])[-1, 1]) { Name("MISKATONIC UNIVERSITY", .20f, .74f, s > 0 ? -.05f : -.6f, s); yield return .5f + s * .3f; Name("ANTARCTIC EXPEDITION 1930-31", .15f, -.19f, -.6f, s); yield return .7f + s * .3f; }
    }
    /// <summary>The door of the cabin, hinged in front. An angle of zero is shut.</summary>
    public static void Hatch(Smith smith, float angle)
    {
        var old = smith.At; smith.At = Matrix4x4.CreateTranslation(0, 0, -Door.From) * Matrix4x4.CreateRotationY(angle) * Matrix4x4.CreateTranslation(-1.09f, 0, Door.From) * old;
        smith.Sheet(Metal.Ribbed, [Step + .01f, .1f, .56f, Top - .01f], [Door.From + .01f, 1.85f, 2.55f, Door.To - .01f], (y, z) => new(-.014f, y, z), (y, z) => new(y, z), _ => -Vector3.UnitX, .3f, 0, (i, j) => i == 1 && j == 1); smith.Sheet(Metal.Enamel, [Step + .01f, .1f, .56f, Top - .01f], [Door.From + .01f, 1.85f, 2.55f, Door.To - .01f], (y, z) => new(.02f, y, z), (y, z) => new(y, z), _ => Vector3.UnitX, .3f, .6f, (i, j) => i == 1 && j == 1);
        smith.Rod(Metal.Brass, new(-.05f, -.1f, 2.68f), new(-.05f, -.1f, 2.52f), .012f, 8, .7f); smith.Rod(Metal.Brass, new(.05f, -.1f, 2.68f), new(.05f, -.1f, 2.52f), .012f, 8, .7f); smith.Rod(Metal.Brass, new(-.05f, -.1f, 2.66f), new(.05f, -.1f, 2.66f), .010f, 8, .7f); smith.At = old;
    }
    /// <summary>Frames around the windows of the cabin.</summary>
    public static void Frames(Smith smith)
    {
        foreach (float s in (float[])[-1, 1]) foreach (var (a, b) in s > 0 ? Panes.Append(Back) : Panes)
        {
            float x0 = s * 1.03f, x1 = s * 1.112f; void Bar(Vector3 p, Vector3 q) => smith.Box(Metal.Smooth, Vector3.Min(p, q), Vector3.Max(p, q), .006f, .3f, 2);
            Bar(new(x0, Sill - .025f, a - .025f), new(x1, Sill + .012f, b + .025f)); Bar(new(x0, Lintel - .012f, a - .025f), new(x1, Lintel + .025f, b + .025f)); Bar(new(x0, Sill, a - .025f), new(x1, Lintel, a + .012f)); Bar(new(x0, Sill, b - .012f), new(x1, Lintel, b + .025f));
        }
        void Edge(Vector3 p, Vector3 q) => smith.Box(Metal.Smooth, Vector3.Min(p, q), Vector3.Max(p, q), .006f, .5f, 2); Edge(new(-1.115f, Step - .03f, Door.From - .03f), new(-1.02f, Step, Door.To + .03f)); Edge(new(-1.115f, Top, Door.From - .03f), new(-1.02f, Top + .03f, Door.To + .03f)); Edge(new(-1.115f, Step, Door.From - .03f), new(-1.02f, Top, Door.From)); Edge(new(-1.115f, Step, Door.To), new(-1.02f, Top, Door.To + .03f));
    }

    /// <summary>All panes. In a wreck most of the cockpit's are gone.</summary>
    /// <summary>A place on the glass before the pilot, from the middle post (0) to the left (1) and from the sill (0) up.</summary>
    public static Vector3 Pane(float u, float v) { Vector3 M(Vector3 p) => p with { X = -p.X }; return Vector3.Lerp(Vector3.Lerp(A0, M(B0), u), Vector3.Lerp(A1, M(B1), u), v); }
    public static Mesh Glass(ShaderMaterial look, bool broken = false, bool cockpit = true)
    {
        var points = new List<Vertex>(); var corners = new List<uint>();
        void Pane(Vector3 a, Vector3 b, Vector3 c, Vector3 d, bool front)
        {
            float w = Vector3.Distance(a, b), h = Vector3.Distance(a, d); var n = Vector3.Normalize(Vector3.Cross(b - a, d - a)); if (Vector3.Dot(n, (a + c) / 2 - new Vector3(0, 0, -4)) < 0) n = -n; uint f = (uint)points.Count; const int Cells = 6; var paint = new Vector4(MathF.Min(1, w / 2), MathF.Min(1, h / 2), front ? a.X == 0 ? b.X < 0 ? 1 : .9f : .8f : .3f, 1);
            for (int y = 0; y <= Cells; y++) for (int x = 0; x <= Cells; x++) { float u = x / (float)Cells, v = y / (float)Cells; points.Add(new(Vector3.Lerp(Vector3.Lerp(a, b, u), Vector3.Lerp(d, c, u), v), n, paint, new(u, v))); }
            for (uint y = 0; y < Cells; y++) for (uint x = 0; x < Cells; x++) { uint k = f + y * (Cells + 1) + x; corners.AddRange([k, k + 1, k + Cells + 2, k, k + Cells + 2, k + Cells + 1]); }
        }
        Vector3 M(Vector3 p, float s) => p with { X = p.X * s };
        foreach (float s in (float[])[-1, 1])
        {
            if (cockpit && !broken) { Pane(M(A0, s), M(B0, s), M(B1, s), M(A1, s), true); Pane(M(B0, s), M(C0, s), M(C1, s), M(B1, s), true); }
            if (cockpit) Pane(M(C0, s), M(D0, s), M(D1, s), M(C1, s), false); foreach (var (a, b) in s > 0 ? Panes.Append(Back) : Panes) Pane(new(s * 1.07f, Sill, a), new(s * 1.07f, Sill, b), new(s * 1.07f, Lintel, b), new(s * 1.07f, Lintel, a), false);
        }
        return new([.. points], [.. corners]) { Shading = look };
    }
}
