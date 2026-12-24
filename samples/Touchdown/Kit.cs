namespace MantisProject;

/// <summary>Meshes that the whole town is made of. Each is about one unit large; the vertex function turns its size into metres.</summary>
public static class Forms
{
    // The colour channel tells solid.glsl the side: 0 and 1 for x, 2 and 3 for y, 4 front, 5 back. UV.x is the closeness to an edge.
    public sealed class Builder
    {
        public readonly List<Vertex> V = []; public readonly List<uint> I = [];
        public void Tri(uint a, uint b, uint c) { I.Add(a); I.Add(b); I.Add(c); }
        public uint Put(Vector3 p, Vector3 n, float side, float edge = 0) { V.Add(new(p, n, new(1, 1, 1, side), new(edge, 0))); return (uint)V.Count - 1; }

        public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, float side, float edge = 0)
        {
            var n = Vector3.Normalize(Vector3.Cross(b - a, c - a));
            uint i = Put(a, n, side, edge); Put(b, n, side, edge); Put(c, n, side, edge); Put(d, n, side, edge);
            Tri(i, i + 1, i + 2); Tri(i, i + 2, i + 3);
        }

        /// <summary>A box with bevelled edges: nothing real has a perfectly sharp one, and the bevel catches the light.</summary>
        public void Box(Vector3 lo, Vector3 hi, float bevel = 0)
        {
            Vector3 c = (lo + hi) * .5f, h = (hi - lo) * .5f;
            float b = Min(bevel, Min(h.X, Min(h.Y, h.Z)) * .4f);
            Span<Vector3> e = [Vector3.UnitX, Vector3.UnitY, Vector3.UnitZ]; Span<float> l = [h.X, h.Y, h.Z];
            for (int k = 0; k < 3; k++)
            for (int s = -1; s <= 1; s += 2)
            {
                int m = (k + 1) % 3, n = (k + 2) % 3;
                Vector3 a = e[m] * (l[m] - b), d = e[n] * (l[n] - b) * s, o = c + e[k] * l[k] * s;
                float side = k * 2 + (s > 0 ? 0 : 1);
                Quad(o - a - d, o + a - d, o + a + d, o - a + d, side);
                if (b <= 0) continue;
                // Strips along the four edges of this side, shared half and half with the neighbours: draw them for the first axis only.
                for (int q = -1; q <= 1; q += 2)
                {
                    Vector3 p0 = o + e[m] * (l[m] - b) * q, p1 = c + e[m] * l[m] * q + e[k] * (l[k] - b) * s, r = e[n] * (l[n] - b);
                    if (q * s > 0) Quad(p0 - r, p1 - r, p1 + r, p0 + r, side, 1); else Quad(p0 + r, p1 + r, p1 - r, p0 - r, side, 1);
                }
            }
        }

        public Mesh Mesh(ShaderMaterial shading) => new([.. V], [.. I]) { Shading = shading };
        public (Vertex[], uint[]) Done => ([.. V], [.. I]);
    }

    public static float Noise(float x, float y, int seed)
    {
        static float H(int x, int y, int s) { uint h = (uint)(x * 374761393 + y * 668265263 + s * 974634777); h = (h ^ h >> 13) * 1274126177u; h ^= h >> 16; return (h & 0xffff) / 65535f; }
        int i = (int)Floor(x), j = (int)Floor(y); float u = x - i, v = y - j; u = u * u * (3 - 2 * u); v = v * v * (3 - 2 * v);
        float a = H(i, j, seed), b = H(i + 1, j, seed), c = H(i, j + 1, seed), d = H(i + 1, j + 1, seed);
        return a + (b - a) * u + (c - a) * v + (a - b - c + d) * u * v;
    }

    public readonly record struct Shard((Vertex[] V, uint[] I) Form, Vector2 Centre, Vector2 Half, float Share);
    static readonly Dictionary<(int, int, int), Shard[]> Cracked = [];

    /// <summary>
    /// A unit square plate, broken into cells whose ragged borders fit each other and the next plate, so an unbroken
    /// wall shows no seam. Rows larger than one break it along the grain into long pieces.
    /// </summary>
    public static Shard[] Plate(int pattern, int cells, int rows)
    {
        if (Cracked.TryGetValue((pattern, cells, rows), out var done)) return done;
        var dice = new Dice((uint)(pattern * 77 + cells * 13 + rows * 5 + 3));
        var seeds = new Vector2[cells]; int across = (cells + rows - 1) / rows;
        for (int i = 0; i < cells; i++)
            seeds[i] = cells == 1 ? new(.5f) : new((i % across + dice.In(.2f, .8f)) / across, (i / across + dice.In(.25f, .75f)) / rows);
        // The same offset at the same place, on the border as well, whichever cell asks. It repeats with the plate.
        static Vector2 Rag(Vector2 p, int rows)
        {
            float Wave(float a, float b, int s) { a -= Floor(a); b -= Floor(b); a = a > .9999f ? 0 : a; b = b > .9999f ? 0 : b; return Noise(a * 97.3f + b * 41.7f, b * 89.1f + a * 17.9f, s) - .5f; }
            return new Vector2(Wave(p.X, p.Y, 1), Wave(p.X, p.Y, 2) / rows) * .055f;
        }
        var shards = new Shard[cells];
        for (int i = 0; i < cells; i++)
        {
            List<Vector2> poly = [new(0, 0), new(1, 0), new(1, 1), new(0, 1)];
            for (int j = 0; j < cells; j++)
            {
                if (j == i) continue;
                Vector2 n = seeds[j] - seeds[i], mid = (seeds[i] + seeds[j]) * .5f; n.Y *= rows * rows; // Cells stretched along the grain.
                var next = new List<Vector2>();
                for (int k = 0; k < poly.Count; k++)
                {
                    Vector2 a = poly[k], b = poly[(k + 1) % poly.Count]; float da = Vector2.Dot(a - mid, n), db = Vector2.Dot(b - mid, n);
                    if (da <= 0) next.Add(a);
                    if (da * db < 0) next.Add(a + (b - a) * (da / (da - db)));
                }
                poly = next;
            }
            // Points at fixed steps of the plate, so that neighbours split a shared border at the same places.
            var rim = new List<Vector2>();
            for (int k = 0; k < poly.Count; k++)
            {
                Vector2 a = poly[k], b = poly[(k + 1) % poly.Count]; bool flip = a.X > b.X + 1e-5f || Abs(a.X - b.X) < 1e-5f && a.Y > b.Y;
                int steps = Math.Max(1, (int)Round(Vector2.Distance(a, b) / .09f));
                for (int s = 0; s < steps; s++)
                {
                    var p = flip ? b + (a - b) * ((steps - s) / (float)steps) : a + (b - a) * (s / (float)steps);
                    p += Rag(new(Round(p.X * 512) / 512, Round(p.Y * 512) / 512), rows);
                    rim.Add(p);
                }
            }
            var centre = Vector2.Zero; float area = 0;
            for (int k = 0; k < rim.Count; k++) { var a = rim[k]; var b = rim[(k + 1) % rim.Count]; float c = a.X * b.Y - a.Y * b.X; area += c; centre += (a + b) * c; }
            centre /= 3 * area; area *= .5f;
            var build = new Builder(); Vector2 half = default;
            for (int face = 0; face < 2; face++)
            {
                float z = face == 0 ? .5f : -.5f; var n = new Vector3(0, 0, z * 2);
                uint middle = build.Put(new(0, 0, z), n, 4 + face);
                uint first = middle + 1;
                foreach (var p in rim) { var q = p - centre; half = Vector2.Max(half, Vector2.Abs(q)); build.Put(new(q.X, q.Y, z), n, 4 + face, .6f); }
                for (uint k = 0; k < rim.Count; k++)
                {
                    uint a = first + k, b = first + (k + 1) % (uint)rim.Count;
                    if (face == 0) build.Tri(middle, a, b); else build.Tri(middle, b, a);
                }
            }
            for (int k = 0; k < rim.Count; k++)
            {
                Vector2 a = rim[k] - centre, b = rim[(k + 1) % rim.Count] - centre;
                build.Quad(new(a.X, a.Y, -.5f), new(b.X, b.Y, -.5f), new(b.X, b.Y, .5f), new(a.X, a.Y, .5f), 2, 1);
            }
            shards[i] = new(build.Done, centre, half, area);
        }
        return Cracked[(pattern, cells, rows)] = shards;
    }

    /// <summary>A board along y whose ends are splintered. End 0 is sawn at both ends.</summary>
    public static (Vertex[], uint[]) Board(int kind)
    {
        var b = new Builder();
        if (kind == 0) { b.Box(new(-.5f), new(.5f), 0); return b.Done; }
        const int n = 7; var dice = new Dice((uint)kind + 40);
        var top = new float[n + 1]; for (int i = 0; i <= n; i++) top[i] = .5f - (i % 2 == 0 ? dice.In(0, .02f) : dice.In(.03f, .11f));
        for (int s = -1; s <= 1; s += 2)
        for (int i = 0; i < n; i++)
        {
            float x0 = -.5f + i / (float)n, x1 = -.5f + (i + 1f) / n, z = .5f * s;
            Vector3 p = new(x0, -.5f, z), q = new(x1, -.5f, z), r = new(x1, top[i + 1], z), t = new(x0, top[i], z);
            if (s > 0) b.Quad(p, q, r, t, 4); else b.Quad(q, p, t, r, 5);
            if (s > 0) b.Quad(new(x0, top[i], .5f), new(x1, top[i + 1], .5f), new(x1, top[i + 1], -.5f), new(x0, top[i], -.5f), 2, 1);
        }
        b.Quad(new(.5f, -.5f, .5f), new(.5f, -.5f, -.5f), new(.5f, top[n], -.5f), new(.5f, top[n], .5f), 0);
        b.Quad(new(-.5f, -.5f, -.5f), new(-.5f, -.5f, .5f), new(-.5f, top[0], .5f), new(-.5f, top[0], -.5f), 1);
        b.Quad(new(-.5f, -.5f, -.5f), new(.5f, -.5f, -.5f), new(.5f, -.5f, .5f), new(-.5f, -.5f, .5f), 3, 1);
        return b.Done;
    }

    /// <summary>A whole sheet with enough rows of points to bend.</summary>
    public static readonly Shard[] Leaf = [new(Sheeted(), new(.5f), new(.5f), 1)];
    static (Vertex[], uint[]) Sheeted()
    {
        var b = new Builder(); const int n = 10;
        for (int i = 0; i < n; i++)
        {
            float y0 = -.5f + i / (float)n, y1 = -.5f + (i + 1f) / n;
            b.Quad(new(-.5f, y0, .5f), new(.5f, y0, .5f), new(.5f, y1, .5f), new(-.5f, y1, .5f), 4); b.Quad(new(.5f, y0, -.5f), new(-.5f, y0, -.5f), new(-.5f, y1, -.5f), new(.5f, y1, -.5f), 5);
        }
        return b.Done;
    }

    public static (Vertex[], uint[]) Box(float bevel) { var b = new Builder(); b.Box(new(-.5f), new(.5f), bevel); return b.Done; }

    /// <summary>A box whose front and back carry a picture.</summary>
    public static (Vertex[], uint[]) Placard()
    {
        var b = new Builder(); b.Box(new(-.5f), new(.5f));
        for (int i = 0; i < b.V.Count; i++) { var v = b.V[i]; b.V[i] = v with { UV = new(v.Position.X + .5f, .5f - v.Position.Y) }; }
        return b.Done;
    }

    /// <summary>A sash window in a unit opening: casing, sill, sash and a cross bar. The glass is a piece of its own.</summary>
    public static (Vertex[], uint[]) Window()
    {
        var b = new Builder(); const float c = .07f;
        b.Box(new(-.5f - c, -.5f, -.4f), new(-.5f + .02f, .5f, .75f), .008f); b.Box(new(.5f - .02f, -.5f, -.4f), new(.5f + c, .5f, .75f), .008f);
        b.Box(new(-.5f - c, .5f - .02f, -.4f), new(.5f + c, .5f + c * 1.2f, .85f), .008f); b.Box(new(-.5f - c * 1.4f, -.5f - .045f, -.4f), new(.5f + c * 1.4f, -.5f + .01f, 1.35f), .008f);
        b.Box(new(-.48f, -.03f, -.1f), new(.48f, .02f, .42f), .006f);
        b.Box(new(-.48f, -.49f, -.1f), new(-.44f, .49f, .3f), .005f); b.Box(new(.44f, -.49f, -.1f), new(.48f, .49f, .3f), .005f);
        b.Box(new(-.44f, .45f, -.1f), new(.44f, .49f, .3f), .005f); b.Box(new(-.44f, -.49f, -.1f), new(.44f, -.44f, .3f), .005f);
        return b.Done;
    }

    /// <summary>One of twelve sheets around a cone, cut into rings: the part from one share of the slope to another, about its own middle, seen from both sides.</summary>
    public static (Vertex[], uint[]) Gore(float from, float to)
    {
        var b = new Builder(); const int N = 3; const float A = PI / 6; var middle = GoreMiddle(from, to);
        for (int s = -1; s <= 1; s += 2) for (int i = 0; i < N; i++)
        {
            float a = (i / (float)N - .5f) * A * 1.01f, c = ((i + 1) / (float)N - .5f) * A * 1.01f; var lift = new Vector3(0, s * .004f, 0) - middle;
            Vector3 P(float q, float t) => new Vector3(Sin(q) * .5f * t, .5f - t, Cos(q) * .5f * t) + lift; Vector3 N1(float q) => Vector3.Normalize(new Vector3(Sin(q), .5f, Cos(q))) * s;
            uint k = b.Put(P(a, from), N1(a), 4, .2f); b.Put(P(a, to), N1(a), 4, 0); b.Put(P(c, to), N1(c), 4, 0); b.Put(P(c, from), N1(c), 4, .2f);
            if (s > 0) { b.Tri(k, k + 1, k + 2); if (from > 0) b.Tri(k, k + 2, k + 3); } else { b.Tri(k, k + 2, k + 1); if (from > 0) b.Tri(k, k + 3, k + 2); }
        }
        return b.Done;
    }
    public static Vector3 GoreMiddle(float from, float to) { float t = (from + to) * .5f; return new(0, .5f - t, .5f * t); }

    /// <summary>A tube along y from -0.5 to 0.5.</summary>
    public static (Vertex[], uint[]) Tube(int sides, float top = 1, bool caps = true)
    {
        var b = new Builder();
        for (int i = 0; i <= sides; i++)
        {
            float a = i * 2 * PI / sides; var n = Vector3.Normalize(new(Cos(a), (1 - top) * .5f, Sin(a)));
            b.Put(new(Cos(a) * .5f, -.5f, Sin(a) * .5f), n, 6); b.Put(new(Cos(a) * .5f * top, .5f, Sin(a) * .5f * top), n, 6);
            if (i == sides) break;
            uint k = (uint)i * 2; b.Tri(k, k + 1, k + 2); b.Tri(k + 1, k + 3, k + 2);
        }
        if (caps) for (int s = -1; s <= 1; s += 2)
        {
            float r = s > 0 ? top : 1; uint m = b.Put(new(0, .5f * s, 0), new(0, s, 0), s > 0 ? 2 : 3);
            for (int i = 0; i < sides; i++) { float a = i * 2 * PI / sides; b.Put(new(Cos(a) * .5f * r, .5f * s, Sin(a) * .5f * r), new(0, s, 0), s > 0 ? 2 : 3); }
            for (uint i = 0; i < sides; i++) { uint p = m + 1 + i, q = m + 1 + (i + 1) % (uint)sides; if (s > 0) b.Tri(m, q, p); else b.Tri(m, p, q); }
        }
        return b.Done;
    }

    /// <summary>A lump of masonry with uneven faces.</summary>
    public static (Vertex[], uint[]) Lump(int seed)
    {
        var b = new Builder(); var dice = new Dice((uint)seed + 9); const int n = 7, m = 5; var p = new Vector3[(m + 1) * n];
        for (int j = 0; j <= m; j++) for (int i = 0; i < n; i++)
        {
            float a = i * 2 * PI / n + j * .4f, e = j * PI / m, r = dice.In(.36f, .56f); p[j * n + i] = new Vector3(Sin(e) * Cos(a), Cos(e), Sin(e) * Sin(a)) * r;
        }
        for (int j = 0; j < m; j++) for (int i = 0; i < n; i++)
        {
            Vector3 a = p[j * n + i], c = p[j * n + (i + 1) % n], d = p[(j + 1) * n + (i + 1) % n], e = p[(j + 1) * n + i];
            void T(Vector3 x, Vector3 y, Vector3 z) { var f = Vector3.Cross(y - x, z - x); if (f.LengthSquared() < 1e-9f) return; f = Vector3.Normalize(f); var g = Vector3.Abs(f); float side = g.X > g.Y && g.X > g.Z ? 0 : g.Y > g.Z ? 2 : 4; uint k = b.Put(x, f, side); b.Put(y, f, side); b.Put(z, f, side); b.Tri(k, k + 1, k + 2); }
            T(a, c, d); T(a, d, e);
        }
        return b.Done;
    }
}
