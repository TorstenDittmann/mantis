#!/usr/bin/env dotnet
// Make the hide of the Old Ones out of nothing but numbers: scales that crowd and part, creases that branch between them, pores and old scars.
// Writes hide-normal.jpg (OpenGL) and hide-data.jpg (red: height, green: how rough). Both repeat without a seam. The results are in Git.
// Usage: dotnet run samples/Madness/Art/creatures/hide.cs     Needs ffmpeg
#:property PublishAot=false
using System.Diagnostics;
using System.Runtime.CompilerServices;
using static System.MathF;

const int Size = 2048; string here = Path.GetDirectoryName(Here())!; var high = new float[Size * Size]; var rough = new float[Size * Size];
Parallel.For(0, Size, y => { for (int x = 0; x < Size; x++) (high[y * Size + x], rough[y * Size + x]) = Hide(x / (float)Size, y / (float)Size); });
var normal = new byte[Size * Size * 3]; var data = new byte[Size * Size * 3]; const float Steep = 34;
Parallel.For(0, Size, y =>
{
    for (int x = 0; x < Size; x++)
    {
        float H(int dx, int dy) => high[((y + dy + Size) % Size) * Size + (x + dx + Size) % Size];
        // OpenGL: green looks up, and rows go down.
        float a = (H(-1, 0) - H(1, 0)) * Steep, b = (H(0, 1) - H(0, -1)) * Steep, l = 1 / Sqrt(a * a + b * b + 1); int i = (y * Size + x) * 3; normal[i] = Byte(a * l * .5f + .5f); normal[i + 1] = Byte(b * l * .5f + .5f); normal[i + 2] = Byte(l * .5f + .5f);
        data[i] = Byte(high[y * Size + x]); data[i + 1] = Byte(rough[y * Size + x]); data[i + 2] = 0;
    }
});
Write(normal, "hide-normal.jpg"); Write(data, "hide-data.jpg"); float mean = high.Average(); Console.WriteLine($"height {high.Min():0.00} to {high.Max():0.00}, mean {mean:0.00}, spread {Sqrt(high.Average(h => (h - mean) * (h - mean))):0.00}"); return 0;

static (float High, float Rough) Hide(float u, float v)
{
    // Everything is drawn over a plane that is pulled about, so that no scale looks like the next one.
    float wu = u + .034f * (Noise(u, v, 5, 1) - .5f) + .014f * (Noise(u, v, 17, 2) - .5f), wv = v + .034f * (Noise(u, v, 5, 3) - .5f) + .014f * (Noise(u, v, 17, 4) - .5f);
    float region = Smooth(.38f, .62f, Cloud(u, v, 4, 5)), slack = Smooth(.40f, .64f, Cloud(u, v, 3, 6));
    // Plates between deep creases, scales on the plates, grains on the scales.
    var (plate, plateId) = Cells(wu, wv, 7, 13, 7); var (large, largeId) = Cells(wu, wv, 34, 40, 8); var (small, smallId) = Cells(wu, wv, 78, 92, 9); var (grain, _) = Cells(wu, wv, 210, 240, 10);
    float dome = float.Lerp(Dome(small, .30f), Dome(large, .34f), region), id = float.Lerp(smallId, largeId, region), crease = 1 - Smooth(.0f, .13f, plate), fine = Noise(u, v, 380, 11);
    float h = .40f + .23f * dome + .07f * (id - .5f) + .05f * (plateId - .5f) + .045f * Dome(grain, .45f) * dome + .10f * (Cloud(u, v, 11, 12) - .5f) + .020f * (fine - .5f);
    // Slack skin lies in long folds that cross the scales.
    float fold = Abs(2 * Noise(wu * 1, wv * 1, 13, 13) - 1), fold2 = Abs(2 * Noise(wu, wv, 27, 14) - 1); h -= .20f * slack * (1 - Smooth(0, .22f, fold)) + .10f * slack * (1 - Smooth(0, .20f, fold2)); h -= .25f * crease;
    // Pores sit where scales meet. Scars are smooth, pale and a little raised.
    var (_, poreId) = Cells(wu, wv, 60, 60, 15); float pore = Dot(wu, wv, 60, 15) * (poreId > .62f ? 1 : 0); h -= .16f * pore; float scar = 1 - Smooth(.0f, .055f, Abs(Noise(wu, wv, 3, 16) - .5f + .10f * (Noise(u, v, 19, 17) - .5f))); scar *= Smooth(.60f, .74f, Cloud(u, v, 5, 18)); h = float.Lerp(h, .60f + .05f * fine, scar * .75f);
    return (Math.Clamp(h, 0, 1), Math.Clamp(.62f - .25f * dome + .25f * crease + .25f * pore - .22f * scar + .14f * (Noise(u, v, 90, 19) - .5f), 0, 1));
}
static float Dome(float edge, float wide) { float t = Math.Clamp(edge / wide, 0, 1); return Sqrt(1 - (1 - t) * (1 - t)); }
static float Smooth(float a, float b, float x) { x = Math.Clamp((x - a) / (b - a), 0, 1); return x * x * (3 - 2 * x); }
static float Dice(int x, int y, int seed) { uint h = (uint)(x * 374761393 + y * 668265263 + seed * 1440662683); h = (h ^ h >> 13) * 1274126177; h ^= h >> 16; h *= 2246822519; return (h ^ h >> 13) / 4294967295f; }
static int Wrap(int i, int n) => (i % n + n) % n;
// Gradient noise from 0 to 1 that repeats after one unit.
static float Noise(float u, float v, int n, int seed)
{
    u *= n; v *= n; int x = (int)Floor(u), y = (int)Floor(v); float a = u - x, b = v - y, i = a * a * a * (a * (a * 6 - 15) + 10), j = b * b * b * (b * (b * 6 - 15) + 10);
    float G(int dx, int dy) { var (s, c) = SinCos(Tau * Dice(Wrap(x + dx, n), Wrap(y + dy, n), seed)); return c * (a - dx) + s * (b - dy); } float p = float.Lerp(G(0, 0), G(1, 0), i), q = float.Lerp(G(0, 1), G(1, 1), i); return Math.Clamp(.5f + .75f * float.Lerp(p, q, j), 0, 1);
}
static float Cloud(float u, float v, int n, int seed) { float sum = 0, much = .5f, all = 0; for (int i = 0; i < 4; i++) { sum += much * Noise(u, v, n << i, seed * 31 + i); all += much; much *= .5f; } return sum / all; }
// The way to the edge between a cell and the next one, in cells, and a number of the cell.
static (float Edge, float Id) Cells(float u, float v, int nu, int nv, int seed)
{
    u *= nu; v *= nv; int x = (int)Floor(u), y = (int)Floor(v); float one = 9, two = 9, id = 0;
    for (int j = -1; j <= 1; j++) for (int i = -1; i <= 1; i++) { int cx = Wrap(x + i, nu), cy = Wrap(y + j, nv); float px = x + i + .12f + .76f * Dice(cx, cy, seed) - u, py = y + j + .12f + .76f * Dice(cx, cy, seed + 500) - v, d = Sqrt(px * px + py * py); if (d < one) (two, one, id) = (one, d, Dice(cx, cy, seed + 900)); else if (d < two) two = d; }
    return (two - one, id);
}
static float Dot(float u, float v, int n, int seed) { u *= n; v *= n; int x = (int)Floor(u), y = (int)Floor(v); float best = 0; for (int j = -1; j <= 1; j++) for (int i = -1; i <= 1; i++) { int cx = Wrap(x + i, n), cy = Wrap(y + j, n); float px = x + i + .12f + .76f * Dice(cx, cy, seed) - u, py = y + j + .12f + .76f * Dice(cx, cy, seed + 500) - v; best = Max(best, Exp(-(px * px + py * py) / .012f)); } return best; }
static byte Byte(float x) => (byte)Math.Clamp((int)Round(x * 255), 0, 255);
void Write(byte[] pixels, string name)
{
    using var ffmpeg = Process.Start(new ProcessStartInfo("ffmpeg", $"-y -v error -f rawvideo -pix_fmt rgb24 -s {Size}x{Size} -i - -frames:v 1 -pix_fmt yuvj444p -q:v 6 \"{Path.Combine(here, name)}\"") { RedirectStandardInput = true })!; ffmpeg.StandardInput.BaseStream.Write(pixels); ffmpeg.StandardInput.Close(); ffmpeg.WaitForExit(); if (ffmpeg.ExitCode != 0) throw new InvalidOperationException("ffmpeg failed.");
}
static string Here([CallerFilePath] string path = "") => path;
