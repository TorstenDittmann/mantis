#!/usr/bin/env dotnet
// Grow the skins of the arms from nothing but numbers: grained leather, gabardine, a knitted rib and human skin. No photographs.
// Usage: dotnet run -c Release --file skins.cs [-- leather|twill|knit|skin]     Writes NAME.png and NAME-relief.png next to this file, which tile without a seam.
// Then make JPEGs of them, which is what the game reads: for f in *.png; do ffmpeg -y -i $f -q:v 2 ${f%.png}.jpg; done; rm *.png
// The first is how light the stuff is, around the middle grey. The second is the normal in red and green and the height in blue.
#:property PublishAot=false
#:include ../../../../tools/Support/Png.cs
#:include ../../../../tools/Support/Zip.cs
using System.Runtime.CompilerServices;
using Mantis.Tools;
using static System.MathF;

const int N = 1024; var here = Path.GetDirectoryName(Here())!;
void Make(string name, float steep, Func<float, float, (float Height, float Light)> stuff)
{
    if (args.Length > 0 && !args.Contains(name)) return; var h = new float[N * N]; var l = new float[N * N]; Parallel.For(0, N, y => { for (int x = 0; x < N; x++) (h[y * N + x], l[y * N + x]) = stuff((x + .5f) / N, (y + .5f) / N); });
    float low = h.Min(), high = h.Max(), mean = l.Average(); byte B(float v) => (byte)Math.Clamp(v * 255 + .5f, 0, 255); var colour = new byte[N * N * 3]; var relief = new byte[N * N * 3]; float H(int x, int y) => h[(y + N) % N * N + (x + N) % N];
    for (int y = 0; y < N; y++) for (int x = 0; x < N; x++)
    {
        int i = y * N + x; float gx = (H(x + 1, y) - H(x - 1, y)) * steep, gy = (H(x, y + 1) - H(x, y - 1)) * steep, s = 1 / Sqrt(gx * gx + gy * gy + 1); relief[i * 3] = B(.5f - gx * s / 2); relief[i * 3 + 1] = B(.5f - gy * s / 2); relief[i * 3 + 2] = B((h[i] - low) / (high - low)); byte c = B(l[i] / mean * .58f); colour[i * 3] = colour[i * 3 + 1] = colour[i * 3 + 2] = c;
    }
    File.WriteAllBytes(Path.Combine(here, name + ".png"), Png.Write(new(N, N, 3, colour))); File.WriteAllBytes(Path.Combine(here, name + "-relief.png"), Png.Write(new(N, N, 3, relief))); Console.WriteLine(name);
}

// Leather: pebbles of uneven size that melt together, finer ones on top, pores in the furrows, and wrinkles that run through all of them.
Make("leather", 22, (u, v) =>
{
    float wx = .012f * (Cloud(u, v, 6, 3, 1) - .5f), wy = .012f * (Cloud(u, v, 6, 3, 2) - .5f); u += wx; v += wy; var a = Cells(u, v, 44, 3); var b = Cells(u, v, 88, 4); float size = Cloud(u, v, 5, 3, 7);
    float pebble = Rise(-.10f, .85f, a.Edge) * (.62f + .38f * a.Mark), small = Rise(-.10f, .85f, b.Edge) * (.6f + .4f * b.Mark), mix = Rise(.35f, .62f, size), body = pebble * (1 - .55f * mix) + small * (.28f + .45f * mix);
    float crease = Pow(1 - Abs(2 * Cloud(u, v, 7, 4, 11) - 1), 9), crease2 = Pow(1 - Abs(2 * Cloud(u, v, 13, 3, 12) - 1), 12), pore = a.Edge < .10f && a.Mark > .55f ? 1 - a.Edge / .10f : 0, fine = Cloud(u, v, 180, 2, 9);
    float height = .080f * body - .095f * crease - .050f * crease2 - .020f * pore + .010f * fine; return (height, 1.0f + .20f * body - .24f * crease - .14f * crease2 - .18f * pore + .22f * (Cloud(u, v, 4, 5, 21) - .5f) + .10f * (fine - .5f));
});

// Gabardine: a steep twill, two over and one under. Every yarn is spun, no two are equally thick, and some stand out as slubs.
Make("twill", 9, (u, v) =>
{
    const int Warp = 96, Weft = 72; u += .0016f * (Cloud(u, v, 9, 3, 1) - .5f); v += .0016f * (Cloud(u, v, 9, 3, 2) - .5f); float x = u * Warp, y = v * Weft; int i = (int)Floor(x), j = (int)Floor(y); float fx = x - i - .5f, fy = y - j - .5f; int k = Mod(i + j, 3);
    float tw = .88f + .24f * Hash(Mod(i, Warp), 1, 5), th = .88f + .24f * Hash(Mod(j, Weft), 2, 6), slub = Rise(.72f, .95f, Cloud(u, v, 24, 2, 31));
    // A warp yarn lies on top for two rows and dives for one.
    float along = (k == 0 ? fy : k == 1 ? fy + 1 : fy - 1), arch = k == 0 ? -.55f * Cos(PI * fy) : .42f * Cos(PI * (k == 1 ? fy - .5f : fy + .5f) / 2); float rw = Sqrt(Max(0, 1 - Pow(fx * 2 / tw, 2))) , warp = rw * .9f + arch, weft = Sqrt(Max(0, 1 - Pow(fy * 2 / th, 2))) * .75f + (k == 0 ? .10f * Cos(PI * fx) : -.6f); bool top = warp > weft && rw > 0;
    float spin = top ? Sin((y * 2.6f + fx * 5.5f) * 1.9f + Hash(Mod(i, Warp), 3, 3) * 6) : Sin((x * 2.6f + fy * 5.5f) * 1.9f + Hash(Mod(j, Weft), 4, 3) * 6), fuzz = Cloud(u, v, 220, 2, 17), height = Max(warp, weft) * (1 + .15f * slub) + .10f * spin + .30f * (fuzz - .5f);
    float tone = top ? .92f + .20f * Hash(Mod(i, Warp), 7, 8) : .70f + .18f * Hash(Mod(j, Weft), 9, 8); return (height * .1f, tone * (.70f + .28f * Math.Clamp(height, -.4f, 1.2f)) + .05f * spin + .10f * (fuzz - .5f));
});

// A rib, two plain and two purl, of three-ply wool with loose hairs.
Make("knit", 7, (u, v) =>
{
    const int Wales = 20, Rows = 28; float best = -9, tone = .5f; u += .004f * (Cloud(u, v, 5, 3, 1) - .5f); v += .004f * (Cloud(u, v, 5, 3, 2) - .5f); float x = u * Wales, y = v * Rows;
    for (int di = -1; di <= 1; di++) for (int dj = -1; dj <= 1; dj++) for (int leg = -1; leg <= 1; leg += 2)
    {
        int i = (int)Floor(x) + di, j = (int)Floor(y) + dj; bool plain = Mod(i, 4) < 2; float loose = .92f + .16f * Hash(Mod(i, Wales), Mod(j, Rows), 3); var (cx, cy) = (i + .5f + leg * .235f, j + .5f + .10f * (Hash(Mod(i, Wales), Mod(j, Rows), 9) - .5f)); float px = x - cx, py = (y - cy) * .84f, turn = plain ? leg * .46f : leg * 1.18f, c = Cos(turn), s = Sin(turn), a = px * s - py * c, b = px * c + py * s, bow = b - .10f * leg * a * a;
        float ra = plain ? .74f : .46f, rb = (plain ? .27f : .25f) * loose, q = 1 - a * a / (ra * ra) - bow * bow / (rb * rb); if (q <= 0) continue; float ply = Abs(Sin((a * 7.5f + bow / rb * 1.25f + leg * .7f) * 1.6f)), hight = Sqrt(q) * .75f + (plain ? .30f : -.42f) + .16f * a * (plain ? 1 : -1) + .20f * ply; if (hight > best) { best = hight; tone = .62f + .40f * ply * Sqrt(q) + .16f * (Hash(Mod(i, Wales), Mod(j, Rows), 4) - .5f) + (plain ? .08f : -.10f); }
    }
    float fuzz = Cloud(u, v, 160, 3, 8), hair = Pow(1 - Abs(2 * Cloud(u + .05f * Cloud(u, v, 11, 2, 3), v, 38, 3, 15) - 1), 14); best = Max(best, -.75f); return (.1f * (best + .30f * (fuzz - .5f) + .25f * hair), tone * (.55f + .45f * Rise(-.7f, .6f, best)) + .16f * (fuzz - .5f) + .18f * hair);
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
