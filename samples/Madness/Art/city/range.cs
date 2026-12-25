#!/usr/bin/env dotnet
// Raise the Mountains of Madness and let rivers of ice wear them down, then write their heights to City/range.bin for City/Range.cs.
// Usage: dotnet run samples/Madness/Art/city/range.cs [-- PICTURE.pgm]     It takes about two minutes and gives the same bytes every time.
#:property PublishAot=false
#:property AllowUnsafeBlocks=true
using System.IO.Compression;
using System.Runtime.CompilerServices;

const float X0 = -32000, Z0 = -33000, Foot = .3048f, Sea = 12000 * Foot, Peaks = 34600 * Foot - Sea, Plateau = 20000 * Foot - Sea, GapY = 23570 * Foot - Sea, GapX = 2400, GapZ = -21000;
var stopwatch = System.Diagnostics.Stopwatch.StartNew();
// The glacier that leads up to the pass and down on the other side: X, Z, the height of its bed and how wide it is to each side. Flight circles in its valley.
(float X, float Z, float Y, float Wide)[] way = [(200, -4500, 150, 500), (500, -7500, 560, 800), (900, -10000, 1250, 950), (1500, -13500, 1900, 950), (2050, -17000, 2420, 850), (2330, -20200, GapY - 185, 520), (GapX, GapZ, GapY - 160, 430), (2450, -21650, GapY - 195, 470), (2520, -22700, Plateau + 520, 620), (2700, -23900, Plateau + 170, 950), (3000, -25200, Plateau + 62, 1250), (3150, -26700, Plateau + 3, 1500)];

float[] high = []; int w = 0, d = 0; float cell = 0;
foreach (var (size, rounds) in new[] { (160f, 420), (80f, 70), (40f, 22) })
{
    int nw = (int)(64000 / size) + 1, nd = (int)(37000 / size) + 1; var next = new float[nw * nd];
    for (int j = 0; j < nd; j++) for (int i = 0; i < nw; i++) { float x = X0 + i * size, z = Z0 + j * size; next[j * nw + i] = high.Length == 0 ? Floor(x, z) + 1500 * (.5f + Rough(x / 2600, z / 2600, 6, 3)) * Wall(x, z) + Hash(i, j) * 4 : At(x, z) + (Hash(i, j) - .5f) * size * .1f; }
    (high, w, d, cell) = (next, nw, nd, size); Erode(rounds); Console.WriteLine($"{size} m: {w} x {d}, highest {high.Max():0} m, {stopwatch.Elapsed.TotalSeconds:0} s");
}
// Stretch the heights so that the highest summits near the pass have the height of the story.
float top = 0; for (int j = 0; j < d; j++) for (int i = 0; i < w; i++) { float x = X0 + i * cell; if (MathF.Abs(x - GapX) < 9000) top = MathF.Max(top, high[j * w + i] - Floor(x, Z0 + j * cell)); }
// Ridges become knife edges and gullies cut deeper, as frost does it.
var soft = Blur(high, 9); var softer = Blur(high, 28);
Parallel.For(0, d, j =>
{
    for (int i = 0; i < w; i++)
    {
        int k = j * w + i; float x = X0 + i * cell, z = Z0 + j * cell, floor = Floor(x, z), share = MathF.Max(0, high[k] - floor) / top, sharp = Smooth(.06f, .3f, share), h = floor + MathF.Pow(share, .74f) * (Peaks - floor) * .93f + sharp * (1.0f * (high[k] - soft[k]) + .8f * (high[k] - softer[k]));
        const float knee = Peaks - 1300; if (h > knee) h = knee + (h - knee) * .55f;
        // Beds of hard slate stand out as walls with ledges between them.
        float bed = 260 + 60 * Rough(x / 9000, z / 9000, 2, 40), tilt = h + x * .03f + 220 * Rough(x / 4200, z / 4200, 3, 41), at = tilt / bed, step = MathF.Floor(at), part = at - step; float hard = .28f * Smooth(500, 1500, h - floor);
        h += ((step + Smooth(.18f, .82f, part)) * bed - tilt) * hard;
        // The trough of the glacier through the pass.
        var (away, bedY, half, left) = Trough(x, z); float wide = MathF.Max(0, away - half - 120 * Rough(x / 1500, z / 1500, 3, 42)) / 520, wallY = bedY + 9 * Rough(x / 300, z / 300, 3, 43) + 900 * wide * wide; h = SoftLeast(h, wallY, 90); h = float.Lerp(h, MathF.Max(h, bedY + 9 * Rough(x / 300, z / 300, 3, 43)), Smooth(half + 260, half - 60, away) * Smooth(-15800, -19000, z));
        // Nothing beside the pass is lower than the pass.
        h = MathF.Max(h, float.Lerp(h, bedY + MathF.Max(0, away - half) * .4f + 60 * Rough(x / 240, z / 240, 4, 46), Smooth(1900, 700, MathF.Abs(z - GapZ - 100)) * Smooth(3200, 1800, away)));
        // The left wall of the pass is a sheer cliff.
        if (left) { float near = Smooth(1900, 1100, MathF.Abs(z - GapZ)) * Smooth(1700, 1000, away); h = float.Lerp(h, MathF.Max(h, bedY - 250 + (1050 + 500 * Rough(x / 500, z / 500, 4, 44)) * Smooth(545 + 60 * Rough(x / 260, z / 260, 3, 45), 660, away)), near); }
        high[j * w + i] = h;
    }
});
Console.WriteLine($"highest {high.Max():0} m over the camp, wanted {Peaks:0}; {stopwatch.Elapsed.TotalSeconds:0} s");

// 16 bits a point, each as the difference to what its neighbours foretell, high and low bytes apart, deflated.
const float Low = -400, Step = .125f; var code = new ushort[w * d]; for (int i = 0; i < code.Length; i++) code[i] = (ushort)Math.Clamp((int)MathF.Round((high[i] - Low) / Step), 0, 65535);
var bytes = new byte[code.Length * 2]; for (int j = 0, n = 0; j < d; j++) for (int i = 0; i < w; i++, n++) { int a = i > 0 ? code[n - 1] : 0, b = j > 0 ? code[n - w] : 0, c = i > 0 && j > 0 ? code[n - w - 1] : 0; int e = (short)(code[n] - (a + b - c)); uint zig = (uint)(ushort)(e << 1 ^ e >> 15); bytes[n] = (byte)(zig >> 8); bytes[code.Length + n] = (byte)zig; }
string to = Path.Combine(Path.GetDirectoryName(Here())!, "..", "..", "City", "range.bin");
using (var file = File.Create(to)) { using var writer = new BinaryWriter(file); writer.Write(w); writer.Write(d); writer.Write(X0); writer.Write(Z0); writer.Write(cell); writer.Write(Low); writer.Write(Step); writer.Flush(); using var pack = new DeflateStream(file, CompressionLevel.SmallestSize); pack.Write(bytes); }
Console.WriteLine($"{new FileInfo(to).Length / 1024} KB in City/range.bin, {stopwatch.Elapsed.TotalSeconds:0} s");
if (args.Length > 0) { using var picture = File.Create(args[0]); picture.Write(System.Text.Encoding.ASCII.GetBytes($"P5 {w} {d} 255\n")); for (int j = 0; j < d; j++) for (int i = 0; i < w; i++) { int l = Math.Max(0, i - 1), u = Math.Max(0, j - 1); float sx = (high[j * w + i] - high[j * w + l]) / cell, sz = (high[j * w + i] - high[u * w + i]) / cell; picture.WriteByte((byte)Math.Clamp(255 * (.15f + .75f * (.5f * sx + .5f * sz + .7f) / MathF.Sqrt(1 + sx * sx + sz * sz)), 0, 255)); } }

// The land without mountains: a plain that rises from the camp, and the plateau behind.
float Floor(float x, float z) => float.Lerp(520 * Smooth(-1800, -11000, z), Plateau, Smooth(-15000, -24000, z));
// How much the land rises: a wall of massifs, with lower saddles between them.
float Wall(float x, float z)
{
    float bend = 1500 * Rough(x / 11000, .5f, 3, 11), middle = GapZ + 1500 + bend * Smooth(2500, 7000, MathF.Abs(x - GapX)), across = (z - middle) / (z > middle ? 9500 : 4600);
    float ridge = MathF.Max(0, 1 - across * across); float massif = .85f + .8f * Rough(x / 6500, z / 9000, 3, 12);
    // Two mountains guard the pass like pylons, and it is the lowest place far and wide.
    float a = (x - GapX + 3300) / 2300, b = (x - GapX - 3500) / 2500, side = MathF.Exp(-a * a) + MathF.Exp(-b * b), gap = (x - GapX) / 1700; float deep = (z + 20000) / 6500;
    return ridge * MathF.Max(.42f, massif) * (1 - .72f * MathF.Exp(-gap * gap)) + .75f * side * MathF.Exp(-deep * deep) * ridge;
}
(float Away, float Bed, float Wide, bool Left) Trough(float x, float z)
{
    float best = float.MaxValue, bed = 0, broad = 0; bool left = false; for (int i = 1; i < way.Length; i++) { var (a, b) = (way[i - 1], way[i]); float ux = b.X - a.X, uz = b.Z - a.Z, t = Math.Clamp(((x - a.X) * ux + (z - a.Z) * uz) / (ux * ux + uz * uz), 0, 1), px = x - a.X - ux * t, pz = z - a.Z - uz * t, far = MathF.Sqrt(px * px + pz * pz); if (far < best) (best, bed, broad, left) = (far, float.Lerp(a.Y, b.Y, t), float.Lerp(a.Wide, b.Wide, t), px < 0); }
    return (best, bed, broad, left);
}

// Rock rises, water and ice carry it off along the way down, and no slope stays steeper than the rock can hold.
void Erode(int rounds)
{
    int n = w * d; var up = new float[n]; var fix = new bool[n]; var hold = new float[n]; var least = new float[n]; var soft = new float[n]; int[] order = new int[n], to = new int[n]; var length = new float[n]; var area = new float[n]; var seen = new bool[n]; float diagonal = cell * MathF.Sqrt(2);
    for (int j = 0; j < d; j++) for (int i = 0; i < w; i++) { float x = X0 + i * cell, z = Z0 + j * cell; int k = j * w + i; up[k] = 8 * Wall(x, z) * (1 + 1.3f * Rough(x / 1900, z / 1900, 4, 22)); soft[k] = .1f * MathF.Exp(2.2f * Rough(x / 1300, z / 1300, 4, 23)); fix[k] = j == 0 || j == d - 1 || z > -2200 || z < -28200; hold[k] = 1.05f + 1.5f * Smooth(.25f, .75f, .5f + Rough(x / 2300, z / 2300, 4, 21)); least[k] = Floor(x, z); if (fix[k]) high[k] = least[k]; }
    var queue = new PriorityQueue<int, float>(n / 4);
    for (int round = 0; round < rounds; round++)
    {
        // Flood from the edges, so that every point has a way down.
        Array.Clear(seen); int count = 0; queue.Clear(); for (int k = 0; k < n; k++) if (fix[k]) { to[k] = k; seen[k] = true; if (Border(k)) queue.Enqueue(k, high[k]); else order[count++] = k; }
        var filled = (float[])high.Clone();
        while (queue.TryDequeue(out int k, out _))
        {
            order[count++] = k; int i = k % w, j = k / w;
            for (int e = -1; e <= 1; e++) for (int c = -1; c <= 1; c++) { int x = i + c, z = j + e; if (x < 0 || z < 0 || x >= w || z >= d) continue; int m = z * w + x; if (seen[m]) continue; seen[m] = true; filled[m] = MathF.Max(filled[m], filled[k] + .01f); to[m] = k; length[m] = c != 0 && e != 0 ? diagonal : cell; queue.Enqueue(m, filled[m]); }
        }
        // The steepest way down where there is one.
        Parallel.For(1, d - 1, j => { for (int i = 1; i < w - 1; i++) { int k = j * w + i; if (fix[k]) continue; float best = 0; for (int e = -1; e <= 1; e++) for (int c = -1; c <= 1; c++) if ((c | e) != 0) { int m = k + e * w + c; float l = c != 0 && e != 0 ? diagonal : cell, s = (filled[k] - filled[m]) / l; if (s > best) (best, to[k], length[k]) = (s, m, l); } } });
        Array.Sort(filled, order); Array.Fill(area, cell * cell); for (int k = n - 1; k >= 0; k--) if (to[order[k]] != order[k]) area[to[order[k]]] += area[order[k]];
        for (int q = 0; q < n; q++) { int k = order[q]; if (fix[k] || to[k] == k) continue; float below = high[to[k]], f = soft[k] * MathF.Pow(area[k], .45f) / length[k]; float h = (high[k] + up[k] + f * below) / (1 + f); high[k] = MathF.Max(MathF.Min(h, below + hold[k] * length[k]), least[k]); }
    }
    bool Border(int k) { int i = k % w, j = k / w; return i > 0 && i < w - 1 && j > 0 && j < d - 1 && !(fix[k - 1] && fix[k + 1] && fix[k - w] && fix[k + w]); }
}

float[] Blur(float[] from, int reach)
{
    var a = (float[])from.Clone(); var b = new float[a.Length];
    for (int round = 0; round < 2; round++) { Parallel.For(0, d, j => { for (int i = 0; i < w; i++) { float sum = 0; for (int r = -reach; r <= reach; r++) sum += a[j * w + Math.Clamp(i + r, 0, w - 1)]; b[j * w + i] = sum / (2 * reach + 1); } }); Parallel.For(0, w, i => { for (int j = 0; j < d; j++) { float sum = 0; for (int r = -reach; r <= reach; r++) sum += b[Math.Clamp(j + r, 0, d - 1) * w + i]; a[j * w + i] = sum / (2 * reach + 1); } }); }
    return a;
}
float At(float x, float z) { float u = Math.Clamp((x - X0) / cell, 0, w - 1.001f), v = Math.Clamp((z - Z0) / cell, 0, d - 1.001f); int i = (int)u, j = (int)v; u -= i; v -= j; int k = j * w + i; return float.Lerp(float.Lerp(high[k], high[k + 1], u), float.Lerp(high[k + w], high[k + w + 1], u), v); }
static float SoftLeast(float a, float b, float k) { float h = MathF.Max(0, 1 - MathF.Abs(a - b) / k); return MathF.Min(a, b) - h * h * k / 4; }
static float Smooth(float a, float b, float x) { x = Math.Clamp((x - a) / (b - a), 0, 1); return x * x * (3 - 2 * x); }
static float Hash(int x, int z) { uint h = (uint)(x * 374761393 + z * 668265263); h = (h ^ h >> 13) * 1274126177; return (h ^ h >> 16) / 4294967295f; }
static float Noise(float x, float z) { int ix = (int)MathF.Floor(x), iz = (int)MathF.Floor(z); float u = x - ix, v = z - iz; u = u * u * u * (u * (u * 6 - 15) + 10); v = v * v * v * (v * (v * 6 - 15) + 10); float a = Hash(ix, iz), b = Hash(ix + 1, iz), c = Hash(ix, iz + 1), e = Hash(ix + 1, iz + 1); return a + (b - a) * u + (c - a) * v + (a - b - c + e) * u * v; }
// Around zero, between about -0.5 and 0.5.
static float Rough(float x, float z, int octaves, int seed) { float sum = 0, much = .5f; for (int i = 0; i < octaves; i++) { sum += much * (Noise(x + seed * 17.3f, z - seed * 9.1f) - .5f); (x, z) = (x * 1.62f - z * 1.2f, x * 1.2f + z * 1.62f); much *= .5f; } return sum * 1.6f; }
static string Here([CallerFilePath] string path = "") => path;
