using System.IO.Compression;
using System.Numerics;
using System.Buffers.Binary;
using static System.MathF;

/// <summary>A surface that can be made: its name, how many metres one tile is wide and high, its pixels, and how to make it.</summary>
sealed record Recipe(string Name, string File, float Wide, float High, int Size, Action<Matter> Grow)
{
    public Matter Pour() { var m = new Matter(this); Grow(m); return m; }
}

/// <summary>Noise that repeats after one tile. Coordinates run from 0 to 1, and frequencies are whole numbers.</summary>
static class Noise
{
    public static uint Hash(int x, int y, int seed) { uint h = (uint)x * 374761393u + (uint)y * 668265263u + (uint)seed * 2246822519u; h = (h ^ h >> 13) * 1274126177u; h = (h ^ h >> 16) * 2654435761u; return h ^ h >> 15; }
    /// <summary>From 0 to 1.</summary>
    public static float Dice(int x, int y, int seed) => (Hash(x, y, seed) >> 8) * (1f / 16777216f);
    private static int Mod(int a, int n) { a %= n; return a < 0 ? a + n : a; }
    private static readonly Vector2[] Ways = [.. Enumerable.Range(0, 64).Select(i => new Vector2(Cos(i * Tau / 64), Sin(i * Tau / 64)))];
    /// <summary>Gradient noise from about -1 to 1, with fx waves across the tile and fy along it.</summary>
    public static float Wave(float u, float v, int fx, int fy, int seed)
    {
        float x = u * fx, y = v * fy; int ix = (int)Floor(x), iy = (int)Floor(y); float a = x - ix, b = y - iy;
        float G(int cx, int cy, float dx, float dy) { var g = Ways[Hash(Mod(cx, fx), Mod(cy, fy), seed) & 63]; return g.X * dx + g.Y * dy; }
        float sx = a * a * a * (a * (a * 6 - 15) + 10), sy = b * b * b * (b * (b * 6 - 15) + 10);
        float top = float.Lerp(G(ix, iy, a, b), G(ix + 1, iy, a - 1, b), sx), low = float.Lerp(G(ix, iy + 1, a, b - 1), G(ix + 1, iy + 1, a - 1, b - 1), sx); return float.Lerp(top, low, sy) * 1.5f;
    }
    public static float Fbm(float u, float v, int fx, int fy, int octaves, int seed, float gain = .5f) { float sum = 0, a = 1, all = 0; for (int o = 0; o < octaves; o++) { sum += a * Wave(u, v, fx << o, fy << o, seed + o * 17); all += a; a *= gain; } return sum / all; }
    public static float Fbm(float u, float v, int f, int octaves, int seed, float gain = .5f) => Fbm(u, v, f, f, octaves, seed, gain);
    /// <summary>Sharp crests, from 0 to 1.</summary>
    public static float Ridge(float u, float v, int fx, int fy, int octaves, int seed, float gain = .5f)
    {
        float sum = 0, a = 1, all = 0, carry = 1; for (int o = 0; o < octaves; o++) { float r = 1 - Abs(Wave(u, v, fx << o, fy << o, seed + o * 31)); r *= r; sum += a * r * carry; carry = Math.Clamp(r * 1.6f, 0, 1); all += a; a *= gain; } return sum / all;
    }
    /// <summary>Cells: the distance to the nearest point, to the second, to the border between them, and the number of the cell.</summary>
    public static (float Near, float Second, float Border, uint Id, Vector2 To) Cells(float u, float v, int nx, int ny, int seed, float jitter = 1)
    {
        float x = u * nx, y = v * ny; int ix = (int)Floor(x), iy = (int)Floor(y); float near = 9, second = 9; uint id = 0; Vector2 best = default; int bx = 0, by = 0;
        Vector2 At(int cx, int cy) { int wx = Mod(cx, nx), wy = Mod(cy, ny); return new(cx + .5f + (Dice(wx, wy, seed) - .5f) * jitter - x, cy + .5f + (Dice(wx, wy, seed + 7) - .5f) * jitter - y); }
        for (int j = -1; j <= 1; j++) for (int i = -1; i <= 1; i++) { var to = At(ix + i, iy + j); float d = to.LengthSquared(); if (d < near) { second = near; near = d; best = to; bx = ix + i; by = iy + j; id = Hash(Mod(bx, nx), Mod(by, ny), seed + 13); } else if (d < second) second = d; }
        float border = 9; for (int j = -2; j <= 2; j++) for (int i = -2; i <= 2; i++) { if (i == 0 && j == 0) continue; var to = At(bx + i, by + j); var way = to - best; if (way.LengthSquared() > 1e-6f) border = Min(border, Vector2.Dot((to + best) * .5f, Vector2.Normalize(way))); }
        return (Sqrt(near), Sqrt(second), Max(border, 0), id, best);
    }
    /// <summary>Flat faces that meet in sharp edges, like stone that somebody or the frost has chipped. About -.3 to 1.</summary>
    public static float Facets(float u, float v, int nx, int ny, int seed, float tilt, float round = 1.5f)
    {
        float x = u * nx, y = v * ny, best = -9; int ix = (int)Floor(x), iy = (int)Floor(y);
        for (int j = -2; j <= 2; j++) for (int i = -2; i <= 2; i++) { int cx = Mod(ix + i, nx), cy = Mod(iy + j, ny); float dx = x - (ix + i + Dice(cx, cy, seed)), dy = y - (iy + j + Dice(cx, cy, seed + 1)); best = Max(best, .8f * Dice(cx, cy, seed + 2) + tilt * ((Dice(cx, cy, seed + 3) - .5f) * dx + (Dice(cx, cy, seed + 4) - .5f) * dy) * 2 - round * (dx * dx + dy * dy)); }
        return best;
    }
    /// <summary>Short straight scratches in all directions, from 0 to 1. Way is their direction in turns, spread how much they differ from it, both in turns. Wide is a fraction of a cell.</summary>
    public static float Scratches(float u, float v, int n, int seed, float wide, float chance, float way = 0, float spread = 1, float ratio = 1)
    {
        float x = u * n * ratio, y = v * n, top = 0; int nx = (int)(n * ratio), ix = (int)Floor(x), iy = (int)Floor(y);
        for (int j = -2; j <= 2; j++) for (int i = -2; i <= 2; i++)
        {
            int cx = Mod(ix + i, nx), cy = Mod(iy + j, n); if (Dice(cx, cy, seed) > chance) continue; float a = Tau * (way + spread * (Dice(cx, cy, seed + 1) - .5f)), dx = x - (ix + i + Dice(cx, cy, seed + 2)), dy = y - (iy + j + Dice(cx, cy, seed + 3)), c = Cos(a), s = Sin(a), along = dx * c + dy * s, half = .35f + 1.1f * Dice(cx, cy, seed + 4);
            float t = Abs(along) / half; if (t >= 1) continue; float off = Abs(dy * c - dx * s + .10f * (Dice(cx, cy, seed + 5) - .5f) * along * along), w = wide * (.4f + Dice(cx, cy, seed + 6)) * (1 - t * t); top = Max(top, (1 - Smooth(w * .3f, w, off)) * (.4f + .6f * Dice(cx, cy, seed + 7)));
        }
        return top;
    }
    public static float Smooth(float a, float b, float x) { x = Math.Clamp((x - a) / (b - a), 0, 1); return x * x * (3 - 2 * x); }
    /// <summary>Steps with soft corners, for beds of stone. The sharper, the flatter the treads.</summary>
    public static float Steps(float x, float sharp) { float i = Floor(x), f = x - i; f = f < .5f ? .5f * Pow(2 * f, sharp) : 1 - .5f * Pow(2 - 2 * f, sharp); return i + f; }
    public static float Of(uint id, int k) => (id * (uint)(k * 2 + 1) * 2654435761u >> 9) * (1f / 8388608f);
}

/// <summary>One number for each pixel of a tile. Everything wraps around.</summary>
sealed class Field(int size)
{
    public readonly int Size = size; public readonly float[] V = new float[size * size];
    public float this[int x, int y] { get => V[(y & Size - 1) * Size + (x & Size - 1)]; set => V[(y & Size - 1) * Size + (x & Size - 1)] = value; }
    public static Field From(int size, Func<float, float, float> f) { var r = new Field(size); Parallel.For(0, size, y => { for (int x = 0; x < size; x++) r.V[y * size + x] = f((x + .5f) / size, (y + .5f) / size); }); return r; }
    public Field Map(Func<float, float> f) { var r = new Field(Size); Parallel.For(0, Size, y => { for (int i = y * Size; i < (y + 1) * Size; i++) r.V[i] = f(V[i]); }); return r; }
    public Field With(Field o, Func<float, float, float> f) { var r = new Field(Size); Parallel.For(0, Size, y => { for (int i = y * Size; i < (y + 1) * Size; i++) r.V[i] = f(V[i], o.V[i]); }); return r; }
    /// <summary>A soft blur of this many pixels, across and along.</summary>
    public Field Blur(float rx, float ry = -1) { if (ry < 0) ry = rx; var a = this; for (int pass = 0; pass < 3; pass++) a = a.Box((int)Round(rx * .58f), true).Box((int)Round(ry * .58f), false); return a; }
    private Field Box(int r, bool across)
    {
        if (r < 1) return this; var o = new Field(Size); int n = Size, m = n - 1; float k = 1f / (2 * r + 1);
        Parallel.For(0, n, line => { double sum = 0; float At(int i) => across ? V[line * n + (i & m)] : V[(i & m) * n + line]; for (int i = -r; i <= r; i++) sum += At(i); for (int i = 0; i < n; i++) { float v = (float)(sum * k); if (across) o.V[line * n + i] = v; else o.V[i * n + line] = v; sum += At(i + r + 1) - At(i - r); } });
        return o;
    }
    /// <summary>Stretch to the range from 0 to 1, without the outermost thousandth.</summary>
    public Field Even() { var some = new float[Size * Size / 16]; for (int i = 0; i < some.Length; i++) some[i] = V[i * 16 + i % 16]; Array.Sort(some); float a = some[some.Length / 1000], b = some[^(some.Length / 1000 + 1)]; return Map(v => Math.Clamp((v - a) / Max(b - a, 1e-9f), 0, 1)); }
    /// <summary>Comb the values along a direction, given as an angle for each pixel, over this many pixels to both sides. It turns specks into fibres.</summary>
    public Field Comb(Field angle, int reach)
    {
        var o = new Field(Size); Parallel.For(0, Size, y =>
        {
            for (int x = 0; x < Size; x++)
            {
                float sum = V[y * Size + x], all = 1;
                for (int side = -1; side <= 1; side += 2) { float px = x, py = y, last = angle.V[y * Size + x]; for (int k = 1; k <= reach; k++) { px += side * Cos(last); py += side * Sin(last); int at = ((int)Round(py) & Size - 1) * Size + ((int)Round(px) & Size - 1); last = angle.V[at]; float w = 1 - (float)k / (reach + 1); sum += V[at] * w; all += w; } }
                o.V[y * Size + x] = sum / all;
            }
        }); return o;
    }
    /// <summary>The value between pixels.</summary>
    public float Sample(float u, float v) { float x = u * Size - .5f, y = v * Size - .5f; int ix = (int)Floor(x), iy = (int)Floor(y); float a = x - ix, b = y - iy; return float.Lerp(float.Lerp(this[ix, iy], this[ix + 1, iy], a), float.Lerp(this[ix, iy + 1], this[ix + 1, iy + 1], a), b); }
}

/// <summary>A surface while it is made. Height is in metres, color is linear light.</summary>
sealed class Matter(Recipe recipe)
{
    public Recipe Recipe { get; } = recipe; public int Size => Recipe.Size;
    public Field Height = new(recipe.Size), Rough = new(recipe.Size), Metal = new(recipe.Size); public Vector3[] Color = new Vector3[recipe.Size * recipe.Size];
    /// <summary>How much of the hollows' darkness goes into the picture of occlusion.</summary>
    public float Shade = 1;
    public void Each(Action<float, float, int> f) => Parallel.For(0, Size, y => { for (int x = 0; x < Size; x++) f((x + .5f) / Size, (y + .5f) / Size, y * Size + x); });
    public Field Grow(Func<float, float, float> f) => Field.From(Size, f);

    /// <summary>How deep each place lies below what surrounds it, from 0 on a crest to 1 in a deep crack. Reach is in metres.</summary>
    public Field Hollow(float reach) { float r = reach / Recipe.Wide * Size, ry = reach / Recipe.High * Size; var around = Height.Blur(r, ry); return Height.With(around, (h, a) => Math.Clamp((a - h) / reach * 2.2f, 0, 1)); }
    /// <summary>How far each place stands out, from 0 to 1.</summary>
    public Field Crest(float reach) { float r = reach / Recipe.Wide * Size, ry = reach / Recipe.High * Size; var around = Height.Blur(r, ry); return Height.With(around, (h, a) => Math.Clamp((h - a) / reach * 2.2f, 0, 1)); }

    public Vector3[] Normals()
    {
        var n = new Vector3[Size * Size]; float dx = 2 * Recipe.Wide / Size, dy = 2 * Recipe.High / Size;
        Parallel.For(0, Size, y => { for (int x = 0; x < Size; x++) n[y * Size + x] = Vector3.Normalize(new(-(Height[x + 1, y] - Height[x - 1, y]) / dx, (Height[x, y + 1] - Height[x, y - 1]) / dy, 1)); }); return n;
    }
    /// <summary>What light from above still reaches, from the slopes around each place at five distances.</summary>
    public Field Occlusion()
    {
        var o = new Field(Size); float px = Recipe.Wide / Size, py = Recipe.High / Size; (int, int)[] ways = [(1, 0), (0, 1), (-1, 0), (0, -1), (1, 1), (-1, 1), (1, -1), (-1, -1)]; int[] far = [1, 2, 4, 8, 16, 32]; var soft = far.Select(f => f < 4 ? Height : Height.Blur(f * .4f)).ToArray();
        Parallel.For(0, Size, y =>
        {
            for (int x = 0; x < Size; x++)
            {
                float h = Height[x, y], sum = 0;
                foreach (var (wx, wy) in ways) { float top = 0; for (int k = 0; k < far.Length; k++) { float d = far[k] * Sqrt(wx * wx * px * px + wy * wy * py * py); top = Max(top, (soft[k][x + wx * far[k], y + wy * far[k]] - h) / d); } sum += 1 - top / Sqrt(1 + top * top); }
                o[x, y] = float.Lerp(1, sum / ways.Length, Shade);
            }
        });
        return o;
    }
    public static byte Srgb(float c) { c = Math.Clamp(c, 0, 1); return (byte)(255 * (c <= .0031308f ? c * 12.92f : 1.055f * Pow(c, 1 / 2.4f) - .055f) + .5f); }
    public static float Light(float s) => s <= .04045f ? s / 12.92f : Pow((s + .055f) / 1.055f, 2.4f);
    /// <summary>Linear light of a color as one picks it, #rrggbb.</summary>
    public static Vector3 Hex(int c) => new(Light((c >> 16 & 255) / 255f), Light((c >> 8 & 255) / 255f), Light((c & 255) / 255f));
    public string Report() { float low = Height.V.Min(), top = Height.V.Max(); var mean = Vector3.Zero; foreach (var c in Color) mean += c; mean /= Color.Length; return $"{(top - low) * 1000:0.00} mm deep, light {.21f * mean.X + .72f * mean.Y + .07f * mean.Z:0.000}, rough {Rough.V.Average():0.00}"; }

    public void Write(string path)
    {
        int n = Size * Size; byte[] color = new byte[n * 4], facts = new byte[n * 4]; var nor = Normals(); var ao = Occlusion(); static byte B(float v) => (byte)(Math.Clamp(v, 0, 1) * 255 + .5f); var order = Height.V.Where((_, i) => i % 97 == 0).Order().ToArray(); float low = order[order.Length / 100], high = Max(order[^(order.Length / 100 + 1)], low + 1e-7f);
        Parallel.For(0, n, i => { var c = Color[i]; int k = i * 4; color[k] = Srgb(c.X); color[k + 1] = Srgb(c.Y); color[k + 2] = Srgb(c.Z); color[k + 3] = B((Height.V[i] - low) / (high - low)); var m = nor[i]; facts[k] = B(m.X * .5f + .5f); facts[k + 1] = B(m.Y * .5f + .5f); facts[k + 2] = B(Rough.V[i]); facts[k + 3] = B(ao.V[i]); });
        int w = Pixels(Recipe.Wide, 512), h = Pixels(Recipe.High, 256); Parallel.Invoke(() => Png.Write(path + "-color.png", Shrink(color, w, h, 3), w, h, 4), () => Png.Write(path + "-facts.png", Shrink(facts, w, h, 0), w, h, 4));
    }

    /// <summary>
    /// How many pixels are kept of a side. A surface grows with fine detail, but the picture needs only what an eye 40 cm away can see: about a pixel per millimetre, and more for small things in the hand.
    /// Grain is long and narrow, so timbers need far fewer pixels across than along.
    /// </summary>
    private int Pixels(float metres, int least) => Math.Clamp(1 << (int)Round(Log2(metres * (Recipe.Wide >= 1 ? 1000 : 1600))), least, Size);
    /// <summary>The mean of the pixels that fall together. The first <paramref name="bright"/> channels are averaged as light.</summary>
    private byte[] Shrink(byte[] from, int w, int h, int bright)
    {
        if (w == Size && h == Size) return from; int a = Size / w, b = Size / h; var to = new byte[w * h * 4];
        Parallel.For(0, h, y => { for (int x = 0; x < w; x++) for (int c = 0; c < 4; c++) { float sum = 0; for (int j = 0; j < b; j++) for (int i = 0; i < a; i++) { float v = from[((y * b + j) * Size + x * a + i) * 4 + c] / 255f; sum += c < bright ? Light(v) : v; } sum /= a * b; to[(y * w + x) * 4 + c] = c < bright ? Srgb(sum) : (byte)(sum * 255 + .5f); } }); return to;
    }
}

static class Png
{
    /// <summary>Only what Write has written: four bytes for a pixel, and every line as the difference to the one above.</summary>
    public static (byte[] Rgba, int W, int H) Read(string path)
    {
        var file = File.ReadAllBytes(path); int w = 0, h = 0; var packed = new MemoryStream();
        for (int at = 8; at < file.Length;) { int size = BinaryPrimitives.ReadInt32BigEndian(file.AsSpan(at)); string name = System.Text.Encoding.ASCII.GetString(file, at + 4, 4); if (name == "IHDR") (w, h) = (BinaryPrimitives.ReadInt32BigEndian(file.AsSpan(at + 8)), BinaryPrimitives.ReadInt32BigEndian(file.AsSpan(at + 12))); if (name == "IDAT") packed.Write(file, at + 8, size); at += size + 12; }
        packed.Position = 0; var to = new byte[w * h * 4]; var line = new byte[w * 4 + 1]; using var z = new ZLibStream(packed, CompressionMode.Decompress);
        for (int y = 0; y < h; y++) { z.ReadExactly(line); if (line[0] != 2) throw new InvalidDataException($"{path} is not from here."); for (int i = 0; i < w * 4; i++) to[y * w * 4 + i] = (byte)(line[i + 1] + (y > 0 ? to[(y - 1) * w * 4 + i] : 0)); }
        return (to, w, h);
    }

    public static void Write(string path, byte[] rgb, int w, int h, int each = 3)
    {
        var raw = new MemoryStream(); using (var z = new ZLibStream(raw, CompressionLevel.Fastest, true)) { int wide = w * each; var line = new byte[wide + 1]; line[0] = 2; for (int y = 0; y < h; y++) { for (int i = 0; i < wide; i++) line[i + 1] = (byte)(rgb[y * wide + i] - (y > 0 ? rgb[(y - 1) * wide + i] : 0)); z.Write(line); } }
        using var f = File.Create(path); f.Write([137, 80, 78, 71, 13, 10, 26, 10]); var head = new byte[13]; BinaryPrimitives.WriteInt32BigEndian(head, w); BinaryPrimitives.WriteInt32BigEndian(head.AsSpan(4), h); head[8] = 8; head[9] = (byte)(each == 4 ? 6 : 2); Chunk("IHDR", head); Chunk("IDAT", raw.ToArray()); Chunk("IEND", []);
        void Chunk(string name, byte[] data) { var all = new byte[data.Length + 4]; System.Text.Encoding.ASCII.GetBytes(name, all); data.CopyTo(all, 4); var n = new byte[4]; BinaryPrimitives.WriteInt32BigEndian(n, data.Length); f.Write(n); f.Write(all); uint c = ~0u; foreach (byte b in all) c = Table[(c ^ b) & 255] ^ c >> 8; BinaryPrimitives.WriteUInt32BigEndian(n, ~c); f.Write(n); }
    }
    private static readonly uint[] Table = [.. Enumerable.Range(0, 256).Select(n => { uint c = (uint)n; for (int k = 0; k < 8; k++) c = (c & 1) != 0 ? 0xEDB88320u ^ c >> 1 : c >> 1; return c; })];
}

/// <summary>A quick picture without the engine: a sun from the left that stands low, and a grey sky.</summary>
static class Easel
{
    public static (byte[] Rgb, int W, int H) Look(Matter m)
    {
        const int T = 640; var nor = m.Normals(); var ao = m.Occlusion(); int S = m.Size; var sun = Vector3.Normalize(new(-.75f, .35f, .50f)); var eye = Vector3.Normalize(new(.10f, -.25f, 1)); var half = Vector3.Normalize(sun + eye);
        var lit = new Vector3[S * S]; Parallel.For(0, S * S, i =>
        {
            var n = nor[i]; float r = Max(m.Rough.V[i], .05f), a = r * r, metal = m.Metal.V[i], nl = Max(Vector3.Dot(n, sun), 0), nh = Max(Vector3.Dot(n, half), 0), nv = Max(Vector3.Dot(n, eye), .05f), d = nh * nh * (a * a - 1) + 1, ndf = a * a / (PI * d * d), k = (r + 1) * (r + 1) / 8;
            var f0 = Vector3.Lerp(new(.04f), m.Color[i], metal); var f = f0 + (Vector3.One - f0) * Pow(1 - Max(Vector3.Dot(eye, half), 0), 5); float g = 1 / ((nl * (1 - k) + k) * (nv * (1 - k) + k) * 4);
            var body = m.Color[i] * (1 - metal); float sky = .5f + .5f * n.Y * .4f + .1f; lit[i] = (body / PI + f * (ndf * g)) * nl * 3.6f * new Vector3(1, .95f, .86f) + (body + f0 * .6f) * ao.V[i] * sky * new Vector3(.42f, .5f, .62f);
        });
        byte[] o = new byte[T * 3 * T * 3]; void Put(int x, int y, Vector3 c) { c = new(1 - Exp(-c.X * 1.5f), 1 - Exp(-c.Y * 1.5f), 1 - Exp(-c.Z * 1.5f)); int i = (y * T * 3 + x) * 3; o[i] = Matter.Srgb(c.X); o[i + 1] = Matter.Srgb(c.Y); o[i + 2] = Matter.Srgb(c.Z); }
        float whole = Max(m.Recipe.Wide, m.Recipe.High); float[] windows = [whole * T / S / 2, whole, whole * 4];
        Parallel.For(0, T, y => { for (int k = 0; k < 3; k++) { float sx = windows[k] / T / m.Recipe.Wide * S, sy = windows[k] / T / m.Recipe.High * S; int cx = Math.Clamp((int)Ceiling(sx), 1, 16), cy = Math.Clamp((int)Ceiling(sy), 1, 16); for (int x = 0; x < T; x++) { var sum = Vector3.Zero; for (int j = 0; j < cy; j++) for (int i = 0; i < cx; i++) sum += lit[((int)((y + (j + .5f) / cy) * sy) + (k == 0 ? S / 3 : 0)) % S * S + ((int)((x + (i + .5f) / cx) * sx) + (k == 0 ? S / 3 : 0)) % S]; Put(x + T * k, y, sum / (cx * cy)); } } });
        return (o, T * 3, T);
    }
    public const int Cell = 512, Rim = 32;
    /// <summary>Many tiles on one picture, eight in a row: two rows of squares, then two rows half as high. Each lies in the middle of its cell, and a rim around it goes on with the tile, so that smaller copies of the picture do not mix neighbours.</summary>
    public static byte[] Sheet(string?[] files, bool color)
    {
        int wide = Cell * 8, high = Cell * 3, inner = Cell - 2 * Rim; var to = new byte[wide * high * 4]; float[] light = [.. Enumerable.Range(0, 256).Select(i => MathF.Pow(i / 255f, 2.2f))];
        for (int c = 0; c < 32; c++)
        {
            var from = c < files.Length && files[c] is { } file ? Png.Read(file) : (Rgba: color ? [255, 255, 255, 128] : [128, 128, 255, 255], W: 1, H: 1); var (all, w, h) = from; int tall = c < 16 ? Cell : Cell / 2, low = tall - 2 * Rim, top = c < 16 ? c / 8 * Cell : Cell * 2 + (c - 16) / 8 * tall;
            for (int y = 0; y < tall; y++) for (int x = 0; x < Cell; x++)
            {
                int u = ((x - Rim) % inner + inner) % inner, v = ((y - Rim) % low + low) % low, x0 = u * w / inner, x1 = Math.Max(x0 + 1, (u + 1) * w / inner), y0 = v * h / low, y1 = Math.Max(y0 + 1, (v + 1) * h / low), at = ((top + y) * wide + c % 8 * Cell + x) * 4, n = (x1 - x0) * (y1 - y0);
                for (int k = 0; k < 4; k++) { bool bright = color && k < 3; float sum = 0; for (int j = y0; j < y1; j++) for (int i = x0; i < x1; i++) { byte b = all[(j * w + i) * 4 + k]; sum += bright ? light[b] : b; } to[at + k] = (byte)MathF.Round(bright ? 255 * MathF.Pow(sum / n, 1 / 2.2f) : sum / n); }
            }
        }
        return to;
    }

    public static void Save(string path, List<(byte[] Rgb, int W, int H)> sheets) { int w = sheets[0].W; Png.Write(path, [.. sheets.SelectMany(s => s.Rgb)], w, sheets.Sum(s => s.H)); }
}
