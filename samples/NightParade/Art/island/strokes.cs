using System.Numerics;
using static System.MathF;
using static Noise;

/// <summary>A round, tapering stroke: a needle, a twig, a stem or a leaf. Places are in metres, X to the right and Y down. Z is the height above the sheet.</summary>
readonly record struct Stroke(Vector3 A, Vector3 B, float Ra, float Rb, Vector3 Ca, Vector3 Cb)
{
    /// <summary>How flat it is. 1 is round, 0.2 a blade.</summary>
    public float Flat { get; init; } = 1;
    /// <summary>How much light goes through.</summary>
    public float Thin { get; init; }
    public float Rough { get; init; } = .6f;
}

/// <summary>
/// Draws strokes over each other with their real heights. This is how twigs, ferns and what has fallen on the ground are made. A sheet with a tile wraps around.
/// </summary>
sealed class Sheet(int size, float wide, bool wraps)
{
    public readonly int Size = size; public readonly float Wide = wide;
    public readonly float[] Z = Filled(size * size, float.NegativeInfinity), Thin = new float[size * size], Rough = new float[size * size];
    public readonly Vector3[] Color = new Vector3[size * size]; public readonly Vector2[] Slope = new Vector2[size * size];
    private readonly List<Stroke> _all = [];
    private static float[] Filled(int n, float v) { var a = new float[n]; Array.Fill(a, v); return a; }
    public void Add(Stroke s) => _all.Add(s);
    public int Count => _all.Count;

    /// <summary>Draw everything that was added.</summary>
    public void Draw()
    {
        float px = Size / Wide; const int Bands = 64; var bins = new List<Stroke>[Bands]; for (int i = 0; i < Bands; i++) bins[i] = []; int high = Size / Bands;
        foreach (var one in _all)
            for (int ox = wraps ? -1 : 0; ox <= (wraps ? 1 : 0); ox++) for (int oy = wraps ? -1 : 0; oy <= (wraps ? 1 : 0); oy++)
            {
                var by = new Vector3(ox * Wide, oy * Wide, 0); var s = one with { A = one.A + by, B = one.B + by }; float r = Max(s.Ra, s.Rb) + 1 / px;
                if (Max(s.A.X, s.B.X) + r < 0 || Min(s.A.X, s.B.X) - r > Wide) continue;
                int from = Math.Max((int)Floor((Min(s.A.Y, s.B.Y) - r) * px) / high, 0), to = Math.Min((int)((Max(s.A.Y, s.B.Y) + r) * px) / high, Bands - 1); for (int b = from; b <= to; b++) bins[b].Add(s);
            }
        Parallel.For(0, Bands, b => { foreach (var s in bins[b]) One(s, px, b * high, (b + 1) * high); }); _all.Clear();
    }
    private void One(in Stroke s, float px, int top, int end)
    {
        Vector2 a = new(s.A.X, s.A.Y), d = new Vector2(s.B.X, s.B.Y) - a; float l = Max(d.LengthSquared(), 1e-12f), r = Max(s.Ra, s.Rb), long1 = Sqrt(l); Vector2 side = new(-d.Y / long1, d.X / long1);
        int x0 = Math.Max((int)((Min(s.A.X, s.B.X) - r) * px), 0), x1 = Math.Min((int)((Max(s.A.X, s.B.X) + r) * px) + 1, Size - 1), y0 = Math.Max((int)((Min(s.A.Y, s.B.Y) - r) * px), top), y1 = Math.Min((int)((Max(s.A.Y, s.B.Y) + r) * px) + 1, end - 1);
        for (int y = y0; y <= y1; y++) for (int x = x0; x <= x1; x++)
        {
            var p = new Vector2((x + .5f) / px, (y + .5f) / px) - a; float t = Math.Clamp(Vector2.Dot(p, d) / l, 0, 1), w = float.Lerp(s.Ra, s.Rb, t); var off = p - d * t; float far = off.Length() / Max(w, 1e-6f); if (far >= 1) continue;
            float up = Sqrt(1 - far * far) * s.Flat, z = float.Lerp(s.A.Z, s.B.Z, t) + w * up; int i = y * Size + x; if (z <= Z[i]) continue;
            Z[i] = z; Color[i] = Vector3.Lerp(s.Ca, s.Cb, t) * (.86f + .14f * up / Max(s.Flat, .01f)); Thin[i] = s.Thin; Rough[i] = s.Rough; var n = off / Max(w, 1e-6f) * s.Flat; Slope[i] = new(n.X, -n.Y);
        }
    }

    /// <summary>Two pictures of half the size, for cards: color with coverage, a normal map, and a map with the light that reaches a place in R, roughness in G and thinness in B.</summary>
    public void Write(string path)
    {
        int n = Size / 2; var color = new Vector4[n * n]; var facts = new byte[n * n * 3]; var normals = new byte[n * n * 3]; float px = Size / Wide; 
        Parallel.For(0, n, y => { for (int x = 0; x < n; x++)
        {
            Vector3 c = default; Vector2 s = default; float cover = 0, thin = 0, open = 0, rough = 0;
            for (int k = 0; k < 4; k++)
            {
                int xx = x * 2 + (k & 1), yy = y * 2 + (k >> 1), i = yy * Size + xx; if (Z[i] == float.NegativeInfinity) continue; cover++; c += Color[i]; s += Slope[i]; thin += Thin[i]; rough += Rough[i];
                // What stands higher around a place takes its light.
                float shut = 0; for (int w = 0; w < 12; w++) { float a = w * Tau / 12; float top = 0; for (int q = 1; q <= 4; q++) { float d = q * q * 3; int ax = Math.Clamp(xx + (int)(Cos(a) * d), 0, Size - 1), ay = Math.Clamp(yy + (int)(Sin(a) * d), 0, Size - 1); float h = Z[ay * Size + ax]; if (h != float.NegativeInfinity) top = Max(top, (h - Z[i]) / (d / px)); } shut += top / Sqrt(1 + top * top); }
                open += 1 - shut / 12;
            }
            int o = y * n + x; float each = 1 / Max(cover, 1); color[o] = new(c * each, cover / 4); s *= each; var up = Vector3.Normalize(new(s.X, s.Y, Sqrt(Max(1 - s.LengthSquared(), .05f)))); normals[o * 3] = B(up.X * .5f + .5f); normals[o * 3 + 1] = B(up.Y * .5f + .5f); normals[o * 3 + 2] = B(up.Z * .5f + .5f); facts[o * 3] = B(cover > 0 ? open * each : 1); facts[o * 3 + 1] = B(cover > 0 ? rough * each : .6f); facts[o * 3 + 2] = B(thin * each);
        } });
        Spread(color, n); var rgba = new byte[n * n * 4]; for (int i = 0; i < n * n; i++) { rgba[i * 4] = Matter.Srgb(color[i].X); rgba[i * 4 + 1] = Matter.Srgb(color[i].Y); rgba[i * 4 + 2] = Matter.Srgb(color[i].Z); rgba[i * 4 + 3] = B(color[i].W); }
        Png.Write(path + "-color.png", rgba, n, n, 4); Png.Write(path + "-normal.png", Half(normals), n / 2, n / 2); Png.Write(path + "-facts.png", Half(facts), n / 2, n / 2);
        byte[] Half(byte[] from) { int m = n / 2; var to = new byte[m * m * 3]; for (int y = 0; y < m; y++) for (int x = 0; x < m; x++) for (int c = 0; c < 3; c++) { int At(int i, int k) => from[((y * 2 + k) * n + x * 2 + i) * 3 + c]; to[(y * m + x) * 3 + c] = (byte)((At(0, 0) + At(1, 0) + At(0, 1) + At(1, 1) + 2) / 4); } return to; }
    }
    // Empty places take the color of their neighbors, or smaller pictures get dark rims.
    private static void Spread(Vector4[] all, int n)
    {
        var levels = new List<(Vector4[] C, int N)>(); var now = all.Select(c => new Vector4(new Vector3(c.X, c.Y, c.Z) * c.W, c.W)).ToArray(); int size = n;
        while (size > 1) { int h = size / 2; var next = new Vector4[h * h]; for (int y = 0; y < h; y++) for (int x = 0; x < h; x++) next[y * h + x] = now[y * 2 * size + x * 2] + now[y * 2 * size + x * 2 + 1] + now[(y * 2 + 1) * size + x * 2] + now[(y * 2 + 1) * size + x * 2 + 1]; levels.Add((next, h)); (now, size) = (next, h); }
        for (int y = 0; y < n; y++) for (int x = 0; x < n; x++) { ref var c = ref all[y * n + x]; if (c.W > 0) continue; for (int k = 0; k < levels.Count; k++) { var (a, h) = levels[k]; var v = a[(y >> k + 1) * h + (x >> k + 1)]; if (v.W > .01f) { c = new(new Vector3(v.X, v.Y, v.Z) / v.W, 0); break; } } }
    }
    private static byte B(float v) => (byte)(Math.Clamp(v, 0, 1) * 255 + .5f);
}
