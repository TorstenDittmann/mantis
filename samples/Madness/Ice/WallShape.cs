using System.Numerics;
using Mantis.Core;

namespace MantisProject;

/// <summary>
/// How the face of the barrier is broken. Ice that falls into the sea leaves flat planes with sharp edges, so the face is made of slabs in four sizes, each
/// leaning its own way. Clefts cut through it from top to bottom, fresh falls leave wide hollows of blue ice, and the sea has eaten caves into the foot.
/// </summary>
internal static class WallShape
{
    /// <summary>One place of the face.</summary>
    /// <param name="Out">Metres that it stands before the plain line, never less than .3.</param>
    /// <param name="Blue">How old and clear the ice is that one sees, from 0 to 1.</param>
    /// <param name="Shade">How much of the sky it sees, from 0 to 1.</param>
    /// <param name="Ledge">How much a slab sticks out over what is around it, where snow stays.</param>
    internal readonly record struct Place(float Out, float Blue, float Shade, float Ledge);

    private readonly record struct Slab(float Id, float Plane, float Edge, float Side);
    // The slab that a point is part of. Its plane leans, and its edge is a straight line toward the next one.
    private static Slab Split(Vector2 p, Vector2 size, Vector2 lean, uint seed)
    {
        var q = p / size; int x0 = (int)MathF.Floor(q.X), y0 = (int)MathF.Floor(q.Y); float near = 99, next = 99; Vector2 at = default, other = default; int bx = 0, by = 0;
        for (int y = y0 - 1; y <= y0 + 1; y++) for (int x = x0 - 1; x <= x0 + 1; x++) { var c = new Vector2(x + .1f + .8f * SeededNoise.At(x, y, 1, seed), y + .1f + .8f * SeededNoise.At(x, y, 2, seed)); float dx = c.X - q.X, dy = c.Y - q.Y, d = dx * dx + dy * dy; if (d < near) { (next, other) = (near, at); (near, at, bx, by) = (d, c, x, y); } else if (d < next) (next, other) = (d, c); }
        var way = other - at; float edge = (next - near) / (2 * MathF.Max(.01f, MathF.Sqrt(way.X * way.X + way.Y * way.Y))); var off = (q - at) * size; return new(SeededNoise.At(bx, by, 3, seed), off.X * lean.X * (2 * SeededNoise.At(bx, by, 4, seed) - 1) + off.Y * lean.Y * (2 * SeededNoise.At(bx, by, 5, seed) - 1), edge * MathF.Min(size.X, size.Y), MathF.Abs(way.X * size.X) / MathF.Max(.01f, MathF.Abs(way.X * size.X) + MathF.Abs(way.Y * size.Y)));
    }
    private static float Smooth(float a, float b, float x) => South.Smooth(a, b, x);

    private static readonly float _great = South.Along(Calving.Side);
    /// <summary>Which of the pieces that come down a place of the great one belongs to.</summary>
    public static int Piece(float s, float y)
    {
        var q = new Vector2((s - _great + 2.2f * SeededNoise.Fractal(new Vector2(s / 7, y / 7), 3, 616)) / 11.5f, (y + 2.2f * SeededNoise.Fractal(new Vector2(s / 6, y / 8), 3, 617)) / 17); int x0 = (int)MathF.Floor(q.X), y0 = (int)MathF.Floor(q.Y), best = 0; float near = 99;
        for (int b = y0 - 1; b <= y0 + 1; b++) for (int a = x0 - 1; a <= x0 + 1; a++) { float dx = a + .1f + .8f * SeededNoise.At(a, b, 1, 618) - q.X, dy = b + .1f + .8f * SeededNoise.At(a, b, 2, 618) - q.Y, d = dx * dx + dy * dy; if (d < near) (near, best) = (d, (b + 10) * 100 + a + 50); } return best;
    }
    /// <summary>A fresh fall: how far inside of one a place is, from 0 to 1. They lie some hundred metres apart.</summary>
    public static float Fall(float s, float y)
    {
        // The one that falls while somebody looks.
        float own = MathF.Abs(s - _great) / 31; if (own < 1.4f) return 1 - Smooth(.8f, 1, own + .12f * SeededNoise.Fractal(new Vector2(y / 9, 3), 3, 611));
        float cell = s / 96; int k = (int)MathF.Floor(cell); float middle = (k + .3f + .4f * SeededNoise.At(k, 0, 1, 610)) * 96, wide = 13 + 13 * SeededNoise.At(k, 0, 2, 610); if (SeededNoise.At(k, 0, 3, 610) > .72f) return 0;
        float lean = middle + (y - 30) * .22f * (SeededNoise.At(k, 0, 4, 610) - .5f) + 5 * SeededNoise.Fractal(new Vector2(y / 13, k), 3, 611); return 1 - Smooth(.72f, 1, MathF.Abs(s - lean) / (wide * (.62f + .55f * Smooth(0, 60, y))));
    }
    /// <summary>A cave at the foot: 1 inside, 0 outside, low and wide with a broken roof, as the tide eats them. Nothing here is round, so that the one round hole in the gully is seen for what it is.</summary>
    public static float Cave(float s, float y)
    {
        float cell = s / 71; int k = (int)MathF.Floor(cell); if (SeededNoise.At(k, 0, 1, 612) > .62f) return 0; float middle = (k + .25f + .5f * SeededNoise.At(k, 0, 2, 612)) * 71, wide = 4 + 7 * SeededNoise.At(k, 0, 3, 612), high = 1.6f + wide * (.16f + .26f * SeededNoise.At(k, 0, 4, 612));
        float x = (s - middle) / wide + .12f * SeededNoise.Fractal(new Vector2(s / 5, y / 5), 3, 613), v = (y - 1 + 1.5f * SeededNoise.Fractal(new Vector2(s / 3.4f, k), 4, 614)) / high; return 1 - Smooth(.80f, 1, MathF.Sqrt(x * x + MathF.Max(0, v) * MathF.Max(0, v)));
    }

    /// <param name="s">Metres along the wall.</param>
    /// <param name="y">Metres above its foot.</param>
    /// <param name="fine">Whether the small breaks are worth their cost here.</param>
    /// <param name="before">As it was before the great piece fell.</param>
    public static Place At(float s, float y, bool fine = true, bool before = false)
    {
        // Nothing that breaks is quite straight.
        var p = new Vector2(s + 1.5f * SeededNoise.Fractal(new Vector2(s / 11, y / 8), 3, 601) + .13f * y * Exact.SinCos(s / 57).Sin, y + 1.2f * SeededNoise.Fractal(new Vector2(s / 9, y / 12), 3, 602));
        float bay = 9 * SeededNoise.Value(s / 62, 603) + 3.5f * SeededNoise.Value(s / 23, 604), fall = before ? 0 : Fall(s, y), cave = Cave(s, y);
        var big = Split(p, new(17, 38), new(.20f, .085f), 605); var mid = Split(p + new Vector2(0, 9 * big.Id), new(6.3f, 10.5f), new(.30f, .16f), 606); var small = fine ? Split(p, new(2.1f, 2.9f), new(.34f, .26f), 607) : new(.5f, 0, 1, 1);
        float slabs = 5.4f * big.Id + 1.5f * big.Plane + (1.5f * mid.Id + .8f * mid.Plane) + (.42f * small.Id + .8f * small.Plane);
        // Where a fall was, the ice came off in one curved piece.
        float bowl = -4.8f + .9f * mid.Id + .35f * mid.Plane + .25f * small.Id + .5f * small.Plane + 1.1f * SeededNoise.Value(new Vector2(s / 7, y / 11), 608); float face = float.Lerp(slabs, bowl, fall);
        // Clefts: some of the edges between the largest slabs go deep.
        float deep = SeededNoise.Value(new Vector2(s / 19, y / 60), 609), cleft = !fine ? 0 : (1 - Smooth(.15f, .55f + 1.5f * (y / 60) * deep, big.Edge)) * Smooth(.42f, .62f, deep) * Smooth(.45f, .8f, big.Side) * (1 - fall), seam = 1 - Smooth(.0f, .22f, mid.Edge);
        face -= 5.5f * cleft + .35f * seam * (1 - fall);
        // Summers and winters. The upper layers are snow that has only begun to turn into ice, and they weather apart.
        float year = SeededNoise.Value(y * 1.15f + 1.6f * SeededNoise.Value(s / 37, 614), 615); face += (.10f + .30f * Smooth(30, 55, y)) * (year - .5f);
        // The top hangs over a little, the sea gnaws at the foot.
        face += 1.3f * Smooth(56, 60, y) - 1.5f * Smooth(4.2f, 1.2f, y); float whole = 6.6f + bay + face, hollow = float.Lerp(whole, MathF.Min(whole, .4f + .5f * mid.Id), cave);
        float inside = Smooth(0, 9, whole - hollow), blue = .16f + .22f * (big.Id - .5f) + .62f * fall * (.7f + .3f * year) + .75f * cleft + .22f * seam + .75f * inside + .25f * Smooth(5, 0, y) + .26f * (mid.Id - .5f);
        return new(MathF.Max(.3f, hollow), Math.Clamp(blue, 0, 1), Math.Clamp(1 - .72f * cleft - .80f * inside - .28f * seam * (1 - cleft) - .16f * fall, .06f, 1), Smooth(.2f, 1.2f, small.Edge) * Smooth(.5f, .9f, mid.Id));
    }

    // How far inside the face the solid ground may rise without being seen: as far as the most hollow place above it. Each metre is measured when somebody first asks for it.
    private const int Reach = 480; private static readonly float[] _foots = new float[Reach * 2 + 1];
    private static float Hollow(int i) { if (_foots[i] > 0) return _foots[i]; float s = South.Along(i - Reach), least = 99; for (float y = .5f; y < 60; y += 1.7f) least = MathF.Min(least, At(s, y, false).Out); return _foots[i] = least; }
    /// <summary>Metres before the plain line where the ice stops whoever walks there.</summary>
    public static float Foot(float x) { float f = x + Reach; int i = (int)MathF.Floor(f); if (i < 0 || i >= _foots.Length - 1) return .3f; return MathF.Min(Hollow(i), Hollow(i + 1)); }
}
