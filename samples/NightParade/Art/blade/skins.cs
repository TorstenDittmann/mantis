#!/usr/bin/env dotnet
// Grow the skins of the arms from nothing but numbers: hemp and human skin. No photographs.
// Usage: dotnet run -c Release --file skins.cs [-- hemp|skin]     Writes NAME.jpg and NAME-relief.jpg next to this file with ffmpeg, which tile without a seam.
// The first is how light the stuff is, around the middle grey. The second is the normal in red and green and the height in blue.
#:property PublishAot=false
#:include ../../../../tools/Support/Png.cs
#:include ../../../../tools/Support/Zip.cs
using System.Runtime.CompilerServices;
using Mantis.Tools;
using static System.MathF;

const int N = 1024; var here = Path.GetDirectoryName(Here())!;
void Save(string name, byte[] pixels)
{
    string png = Path.Combine(here, name + ".png"); File.WriteAllBytes(png, Png.Write(new(N, N, 3, pixels)));
    using var run = System.Diagnostics.Process.Start("ffmpeg", ["-v", "error", "-y", "-i", png, "-q:v", "2", Path.ChangeExtension(png, ".jpg")]); run.WaitForExit(); File.Delete(png); if (run.ExitCode != 0) throw new InvalidDataException("ffmpeg failed.");
}
void Make(string name, float steep, Func<float, float, (float Height, float Light)> stuff)
{
    if (args.Length > 0 && !args.Contains(name)) return; var h = new float[N * N]; var l = new float[N * N]; Parallel.For(0, N, y => { for (int x = 0; x < N; x++) (h[y * N + x], l[y * N + x]) = stuff((x + .5f) / N, (y + .5f) / N); });
    float low = h.Min(), high = h.Max(), mean = l.Average(); byte B(float v) => (byte)Math.Clamp(v * 255 + .5f, 0, 255); var colour = new byte[N * N * 3]; var relief = new byte[N * N * 3]; float H(int x, int y) => h[(y + N) % N * N + (x + N) % N];
    for (int y = 0; y < N; y++) for (int x = 0; x < N; x++)
    {
        int i = y * N + x; float gx = (H(x + 1, y) - H(x - 1, y)) * steep, gy = (H(x, y + 1) - H(x, y - 1)) * steep, s = 1 / Sqrt(gx * gx + gy * gy + 1); relief[i * 3] = B(.5f - gx * s / 2); relief[i * 3 + 1] = B(.5f - gy * s / 2); relief[i * 3 + 2] = B((h[i] - low) / (high - low)); byte c = B(l[i] / mean * .58f); colour[i * 3] = colour[i * 3 + 1] = colour[i * 3 + 2] = c;
    }
    Save(name, colour); Save(name + "-relief", relief); Console.WriteLine(name);
}

// Hemp, spun by hand and woven plainly: thick and thin yarns over and under each other, with slubs and loose hairs.
Make("hemp", 8, (u, v) =>
{
    const int Warp = 64, Weft = 56; u += .0030f * (Cloud(u, v, 9, 3, 1) - .5f); v += .0030f * (Cloud(u, v, 9, 3, 2) - .5f); float x = u * Warp, y = v * Weft; int i = (int)Floor(x), j = (int)Floor(y); float fx = x - i - .5f, fy = y - j - .5f;
    float slubX = Rise(.62f, .85f, Value(u, v * 3, Warp / 2, 31)), slubY = Rise(.62f, .85f, Value(u * 3, v, Weft / 2, 33)), tw = .74f + .34f * Hash(Mod(i, Warp), 1, 5) + .2f * slubX, th = .74f + .34f * Hash(Mod(j, Weft), 2, 6) + .2f * slubY; bool odd = Mod(i + j, 2) == 0;
    float rw = Sqrt(Max(0, 1 - Pow(fx * 2 / tw, 2))), rh = Sqrt(Max(0, 1 - Pow(fy * 2 / th, 2))), warp = rw > 0 ? rw * .8f + (odd ? .5f : -.5f) * Cos(PI * fy) : -1, weft = rh > 0 ? rh * .8f - (odd ? .5f : -.5f) * Cos(PI * fx) : -1; bool top = warp > weft;
    float spin = top ? Sin((y * 2.2f + fx * 5) * 1.9f + Hash(Mod(i, Warp), 3, 3) * 6) : Sin((x * 2.2f + fy * 5) * 1.9f + Hash(Mod(j, Weft), 4, 3) * 6), fuzz = Cloud(u, v, 200, 2, 17), hair = Pow(1 - Abs(2 * Cloud(u + .04f * Cloud(u, v, 9, 2, 3), v, 30, 3, 15) - 1), 16), height = Max(Max(warp, weft), -.6f) + .12f * spin + .25f * (fuzz - .5f) + .25f * hair;
    float tone = (top ? .86f + .28f * Hash(Mod(i, Warp), 7, 8) : .80f + .28f * Hash(Mod(j, Weft), 9, 8)) * (.62f + .30f * Math.Clamp(height, -.5f, 1.3f)); return (height * .1f, tone + .05f * spin + .10f * (fuzz - .5f) + .12f * hair);
});

// Skin: small rhombs between fine furrows that cross, with deeper lines every few of them.
Make("skin", 9, (u, v) =>
{
    float w = .020f * (Cloud(u, v, 5, 4, 1) - .5f), z = .020f * (Cloud(u, v, 5, 4, 2) - .5f); var a = Cells(u + w, v + z, 70, 5); var b = Cells(u + w, v + z, 26, 6); float plate = Rise(0, .38f, a.Edge), wide = Rise(0, .16f, b.Edge), pore = a.Mark > .93f ? Rise(.30f, .05f, a.Near) : 0, fine = Cloud(u, v, 200, 2, 9);
    return (.034f * plate + .040f * wide - .045f * pore + .012f * fine, .86f + .09f * plate + .08f * wide - .14f * pore + .16f * (Cloud(u, v, 6, 5, 14) - .5f) + .05f * (fine - .5f));
});

static float Rise(float a, float b, float x) { float t = Math.Clamp((x - a) / (b - a), 0, 1); return t * t * (3 - 2 * t); }
static int Mod(int a, int n) => (a % n + n) % n;
static float Hash(int x, int y, int seed) { uint h = (uint)(x * 374761393 + y * 668265263 + seed * 974634777); h = (h ^ h >> 13) * 1274126177; h ^= h >> 16; h *= 2654435769; return (h >> 8) / 16777216f; }
// Noise that repeats after one tile.
static float Value(float u, float v, int n, int seed) { float x = u * n, y = v * n; int i = (int)Floor(x), j = (int)Floor(y); float a = Rise(0, 1, x - i), b = Rise(0, 1, y - j); float H(int p, int q) => Hash(Mod(p, n), Mod(q, n), seed); return (H(i, j) * (1 - a) + H(i + 1, j) * a) * (1 - b) + (H(i, j + 1) * (1 - a) + H(i + 1, j + 1) * a) * b; }
static float Cloud(float u, float v, int n, int octaves, int seed) { float sum = 0, all = 0, w = 1; for (int o = 0; o < octaves; o++) { sum += w * Value(u, v, n << o, seed + o * 57); all += w; w *= .5f; } return sum / all; }
// Uneven cells: how far the edge is, how far the middle, and a number for each.
static (float Edge, float Near, float Mark) Cells(float u, float v, int n, int seed)
{
    float x = u * n, y = v * n, first = 9, second = 9, mark = 0; int i = (int)Floor(x), j = (int)Floor(y);
    for (int a = -2; a <= 2; a++) for (int b = -2; b <= 2; b++) { int p = Mod(i + a, n), q = Mod(j + b, n); float dx = i + a + .12f + .76f * Hash(p, q, seed) - x, dy = j + b + .12f + .76f * Hash(p, q, seed + 1) - y, d = Sqrt(dx * dx + dy * dy); if (d < first) (second, first, mark) = (first, d, Hash(p, q, seed + 2)); else if (d < second) second = d; }
    return (second - first, first, mark);
}
static string Here([CallerFilePath] string path = "") => path;
