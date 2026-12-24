using System.Numerics;
using Mantis.Rendering;

namespace MantisProject;

/// <summary>
/// The houses of the Old Ones, as a carver shows them: drums and stars and five-sided blocks that stand on each other and get narrower, with ledges
/// between them, tall arched windows, ribs, bridges from one to the next, and a crown. Everything is built from a number, so a town is always the same.
/// </summary>
internal sealed class Houses
{
    private readonly List<Vertex> _points = []; private readonly List<uint> _order = [];
    // The last number of a tone says what it is: 1 is laid in blocks, less is one piece of stone.
    private static readonly Vector4 Laid = Vector4.One, Hollow = new(.07f, .065f, .06f, 1), Gilt = new(1.5f, 1.35f, 1.1f, .3f), Pale = new(1.35f, 1.3f, 1.15f, 1);

    private void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector4 tone)
    {
        var up = Vector3.Cross(b - a, c - a); if (up.LengthSquared() < 1e-9f) up = Vector3.Cross(c - a, d - a); if (up.LengthSquared() < 1e-9f) return; up = Vector3.Normalize(up); uint f = (uint)_points.Count; float w = Vector3.Distance(a, b), h = Vector3.Distance(a, d);
        _points.AddRange([new(a, up, tone, new(0, 0)), new(b, up, tone, new(w, 0)), new(c, up, tone, new(w, h)), new(d, up, tone, new(0, h))]); _order.AddRange([f, f + 1, f + 2, f, f + 2, f + 3]);
    }
    private static Vector3[] Ring(Vector3 at, int kind, float wide, float turn)
    {
        int n = kind switch { 0 => 20, 1 => 10, 2 => 5, _ => 4 }; return [.. Enumerable.Range(0, n).Select(i => { var (s, c) = MathF.SinCos(turn - i * MathF.Tau / n); float r = kind == 1 && i % 2 == 1 ? wide * .62f : kind == 3 ? wide * 1.25f : wide * 1.06f; return at + new Vector3(s * r, 0, c * r); })];
    }
    /// <summary>One storey: walls that lean a little, and a lid.</summary>
    private void Drum(Vector3 at, int kind, float wide, float top, float high, float turn, Vector4 tone)
    {
        var low = Ring(at, kind, wide, turn); var up = Ring(at + new Vector3(0, high, 0), kind, top, turn); var lid = at + new Vector3(0, high, 0); int n = low.Length; for (int i = 0; i < n; i++) { int j = (i + 1) % n; Quad(low[j], low[i], up[i], up[j], tone); Quad(lid, up[j], up[i], lid, tone); }
    }
    private void Beam(Vector3 middle, Vector3 right, Vector3 up, Vector3 out_, Vector3 half, Vector4 tone)
    {
        Vector3 At(int x, int y, int z) => middle + right * (x * half.X) + up * (y * half.Y) + out_ * (z * half.Z); Quad(At(-1, -1, 1), At(1, -1, 1), At(1, 1, 1), At(-1, 1, 1), tone); Quad(At(1, -1, 1), At(1, -1, -1), At(1, 1, -1), At(1, 1, 1), tone); Quad(At(-1, -1, -1), At(-1, -1, 1), At(-1, 1, 1), At(-1, 1, -1), tone); Quad(At(-1, 1, 1), At(1, 1, 1), At(1, 1, -1), At(-1, 1, -1), tone); Quad(At(-1, -1, -1), At(1, -1, -1), At(1, -1, 1), At(-1, -1, 1), tone);
    }
    // A tall window with an arch: black inside, and a frame that stands out and catches the light.
    private void Window(Vector3 foot, Vector3 right, Vector3 up, Vector3 out_, float wide, float high)
    {
        float straight = high - wide / 2; var black = foot + out_ * .03f; Quad(black - right * (wide / 2), black + right * (wide / 2), black + right * (wide / 2) + up * straight, black - right * (wide / 2) + up * straight, Hollow); var middle = black + up * straight; Vector3 Arc(int i, float r) { var (s, c) = MathF.SinCos(i * MathF.PI / 6); return right * (c * r) + up * (s * r); }
        for (int i = 0; i < 6; i++) { Quad(middle, middle + Arc(i, wide / 2), middle + Arc(i + 1, wide / 2), middle, Hollow); float a = wide / 2, b = a * 1.45f; var front = out_ * (.05f + wide * .12f); Quad(middle + Arc(i, a) + front, middle + Arc(i, b) + front, middle + Arc(i + 1, b) + front, middle + Arc(i + 1, a) + front, Gilt); Quad(middle + Arc(i, b), middle + Arc(i + 1, b), middle + Arc(i + 1, b) + front, middle + Arc(i, b) + front, Gilt); Quad(middle + Arc(i + 1, a), middle + Arc(i, a), middle + Arc(i, a) + front, middle + Arc(i + 1, a) + front, Gilt); }
        foreach (int k in (int[])[-1, 1]) Beam(foot + right * (k * wide * .61f) + up * (straight / 2), right, up, out_, new(wide * .11f, straight / 2, .05f + wide * .12f), Pale); Beam(foot - up * (wide * .08f), right, up, out_, new(wide * .85f, wide * .10f, .1f + wide * .2f), Pale);
    }
    private static int Pick(int seed, int k, int of) => (int)((((uint)(seed * 73856093) ^ (uint)(k * 19349663)) * 2654435761u >> 16) % (uint)of);
    /// <summary>One storey with its windows, its ribs and the ledge on top.</summary>
    public Houses Storey(Vector3 foot, int kind, float r, float top, float h, float turn, int seed)
    {
        Drum(foot, kind, r, top, h, turn, Laid); float ledge = MathF.Min(.55f, h * .1f); Drum(foot + new Vector3(0, h - ledge, 0), kind, top * 1.06f, top * 1.12f, ledge, turn, Gilt);
        var low = Ring(foot, kind, r, turn); var up = Ring(foot + new Vector3(0, h, 0), kind, top, turn); int n = low.Length, each = kind == 0 ? 2 : 1; for (int i = 0; i < n; i += each)
        {
            int j = (i + 1) % n; Vector3 a = low[j], b = low[i], c = up[i], d = up[j]; var right = Vector3.Normalize(b - a); var rise = Vector3.Normalize((c + d - a - b) / 2); var out_ = Vector3.Normalize(Vector3.Cross(right, rise)); float side = Vector3.Distance(a, b); int many = side > 5 ? 2 : 1; float w = MathF.Min(side / many * .34f, h * .2f);
            if (w > .16f && Pick(seed, 20 + i, 5) != 0) for (int m = 0; m < many; m++) Window(Vector3.Lerp(a, b, (m + .5f) / many) + rise * (h * .24f), right, rise, out_, w, h * .46f);
            // A rib up every edge.
            var edge = (c - b) / 2; Beam(b + edge * .96f, right, Vector3.Normalize(edge), out_, new(r * .045f, edge.Length() * .94f, r * .05f), Pale);
        }
        return this;
    }
    /// <summary>One house. <paramref name="whole"/> is how much of it stands, from 0 to 1.</summary>
    public Houses House(Vector3 at, float wide, float high, int seed, float whole = 1)
    {
        int Pick(int k, int of) => Houses.Pick(seed, k, of); int steps = 2 + Pick(1, 3), kind = Pick(2, 4); float turn = Pick(3, 100) * .0628f, y = 0, r = wide / 2;
        Drum(at - new Vector3(0, 1, 0), kind, r * 1.25f, r * 1.18f, 1.7f, turn, Laid);
        for (int k = 0; k < steps; k++)
        {
            if (y > high * whole) break; float h = high / steps * (1.15f - .15f * k), top = r * (kind == 0 ? .86f : .93f); if (k > 0 && Pick(5 + k, 3) == 0) kind = Pick(9 + k, 3); Storey(at + new Vector3(0, y, 0), kind, r, top, h, turn, seed + k * 131);
            y += h; r = top * (.70f + .08f * Pick(30 + k, 3)); turn += kind == 1 ? .31f : 0;
        }
        if (whole < 1)
        {
            // What is left of the next storey: blocks round the edge, some of them on the ground.
            for (int i = 0; i < 14; i++) { var (s, c) = MathF.SinCos(i * MathF.Tau / 9 + turn); float far = r * (i < 9 ? .95f : 2.0f + Pick(60 + i, 9) * .12f), tall = i < 9 ? .4f + Pick(50 + i, 10) * .26f : .9f, foot = i < 9 ? y : 0; var way = new Vector3(s, 0, c); Beam(at + way * far + new Vector3(0, foot + tall / 2, 0), new(c, 0, -s), Vector3.UnitY, way, new(r * .30f, tall / 2, r * .16f), Laid); }
            return this;
        }
        var crown = at + new Vector3(0, y, 0); switch (Pick(40, 4))
        {
            // Needles of discs, a bowl, or five horns like the head of whoever lived there.
            case 0: for (int i = 0; i < 6; i++) Drum(crown + new Vector3(0, i * r * .55f, 0), 0, r * (.62f - i * .09f), r * (.50f - i * .08f), r * .42f, 0, i % 2 == 0 ? Gilt : Pale); break;
            case 1: Drum(crown, 0, r * .4f, r * .3f, r * .7f, 0, Pale); Drum(crown + new Vector3(0, r * .7f, 0), 0, r * .3f, r * 1.05f, r * .6f, 0, Gilt); break;
            case 2: Drum(crown, 2, r * .7f, r * .5f, r * .6f, turn, Laid); for (int i = 0; i < 5; i++) { var (s, c) = MathF.SinCos(turn + i * MathF.Tau / 5); Drum(crown + new Vector3(s * r * .62f, 0, c * r * .62f), 3, r * .13f, r * .02f, r * 2.1f, turn, Gilt); } break;
            default: Drum(crown, 0, r * .8f, r * .1f, r * 1.7f, 0, Laid); break;
        }
        return this;
    }
    /// <summary>A pipe of stone from one house to another, high over the street.</summary>
    public Houses Bridge(Vector3 from, Vector3 to, float wide)
    {
        var along = Vector3.Normalize(to - from); var side = Vector3.Normalize(Vector3.Cross(Vector3.UnitY, along)); int rings = Math.Max(2, (int)(Vector3.Distance(from, to) / 3)); Vector3 On(float t, int j, float r) { var (s, c) = MathF.SinCos(j * MathF.Tau / 12); return Vector3.Lerp(from, to, t) + (side * c + Vector3.UnitY * s) * r; }
        for (int j = 0; j < 12; j++) { Quad(On(0, j, wide), On(0, j + 1, wide), On(1, j + 1, wide), On(1, j, wide), Laid); for (int i = 0; i <= rings; i++) { float t = i / (float)rings, half = .22f / Vector3.Distance(from, to); Quad(On(t - half, j, wide * 1.14f), On(t - half, j + 1, wide * 1.14f), On(t + half, j + 1, wide * 1.14f), On(t + half, j, wide * 1.14f), Gilt); } } return this;
    }
    public Houses Block(Vector3 low, Vector3 high) { Beam((low + high) / 2, Vector3.UnitX, Vector3.UnitY, Vector3.UnitZ, (high - low) / 2, Laid); var (a, b) = (low, high); Quad(new(b.X, a.Y, a.Z), new(a.X, a.Y, a.Z), new(a.X, b.Y, a.Z), new(b.X, b.Y, a.Z), Laid); return this; }
    /// <summary>A piece that has broken out of a city, of a size, around zero: torn ground below, and on it whatever stood there. One mostly sees it from below.</summary>
    public Houses Torn(Vector3 size, int seed)
    {
        var h = size / 2; float ground = -h.Y + size.Y * .42f; int wide = Math.Max(3, (int)(size.X / 1.7f)), deep = Math.Max(3, (int)(size.Z / 1.7f)); for (int i = 0; i < wide; i++) for (int j = 0; j < deep; j++)
        {
            // The foundation hangs in blocks of different length, the longest in the middle.
            float x0 = -h.X + size.X * i / wide, z0 = -h.Z + size.Z * j / deep, far = MathF.Max(MathF.Abs(2 * (i + .5f) / wide - 1), MathF.Abs(2 * (j + .5f) / deep - 1)), low = -h.Y + size.Y * (.18f * far + .035f * Pick(seed, i * 17 + j, 7)); Block(new(x0 + .03f, low, z0 + .03f), new(x0 + size.X / wide - .03f, ground - .3f, z0 + size.Z / deep - .03f));
        }
        // Every second one still carries the star that they laid under a city.
        if (seed % 2 == 0) { var hub = new Vector3(0, -h.Y - .55f, 0); var rim = Ring(new(0, -h.Y - .1f, 0), 1, MathF.Min(h.X, h.Z) * .78f, seed); var root = Ring(new(0, -h.Y + size.Y * .3f, 0), 1, MathF.Min(h.X, h.Z) * .78f, seed); for (int i = 0; i < 10; i++) { int j = (i + 1) % 10; Quad(hub, rim[i], rim[j], hub, Gilt); Quad(rim[j], rim[i], root[i], root[j], Gilt); } }
        Block(new(-h.X - .12f, ground - .34f, -h.Z - .12f), new(h.X + .12f, ground, h.Z + .12f)); float left = h.Y - ground, r = MathF.Min(h.X, h.Z) * .86f;
        switch (Pick(seed, 90, 3))
        {
            case 0: Storey(new(0, ground, 0), Pick(seed, 91, 3), r, r * .92f, left, seed * .4f, seed); break;
            case 1: for (int i = 0; i < 5; i++) { var (s, c) = MathF.SinCos(i * MathF.Tau / 5 + seed); var foot = new Vector3(s * r * .8f, ground, c * r * .8f); float tall = left * (.45f + .11f * Pick(seed, 92 + i, 6)); Drum(foot, 0, .42f, .36f, tall, 0, Pale); Drum(foot, 0, .55f, .50f, .3f, 0, Gilt); if (tall > left * .85f) Drum(foot + new Vector3(0, tall - .3f, 0), 0, .42f, .6f, .3f, 0, Gilt); } break;
            default: float half = h.X * .92f; Block(new(-half, ground, -h.Z * .8f), new(half, ground + left * .9f, -h.Z * .8f + .6f)); Block(new(-half, ground, -h.Z * .8f), new(-half + .6f, ground + left * .6f, h.Z * .7f)); int many = Math.Max(2, (int)(half * 2 / 1.8f)); for (int i = 0; i < many; i++) Window(new(-half + half * 2 * (i + .5f) / many, ground + left * .15f, -h.Z * .8f + .6f), Vector3.UnitX, Vector3.UnitY, Vector3.UnitZ, .6f, left * .6f); break;
        }
        return this;
    }
    public (Vertex[], uint[]) Done() => ([.. _points], [.. _order]);
}
