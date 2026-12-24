#!/usr/bin/env dotnet
// Make the pictures of the polished tunnels out of nothing but arithmetic: slate that a body fifteen feet wide has slid over for a hundred million years.
// One tile is four metres, with the way that it slid from left to right, and it repeats without a seam. Three pictures:
//   bore-color   the stone itself: beds of slate, veins of quartz, rust in the cracks
//   bore-data    how the surface leans along and across the way (.5 is level, a full step is a slope of 1.25), and its height in blue, 0 to 40 mm
//   bore-wear    how smooth it is, how much light reaches the ground of a hollow, and where a piece has broken out
// and bore-fine, half a metre of grain and hairline scratches: the two slopes, and how rough each point is.
// The results are in Git. Usage: dotnet run samples/Madness/Art/deep/slate.cs [-- OUT]     Needs ffmpeg.
#:property PublishAot=false
#:property Optimize=true
using System.Diagnostics;
using System.Runtime.CompilerServices;

var here = Path.GetDirectoryName(Here())!; var to = args.Length > 0 ? args[0] : Path.Combine(here, "textures"); Directory.CreateDirectory(to);
const int N = 2048; const double Tile = 4; const double Pixel = Tile / N;
var clock = Stopwatch.StartNew();

// ---- Noise that repeats after a whole number of cells

static uint Hash(int x, int y, int seed) { uint h = (uint)x * 374761393u + (uint)y * 668265263u + (uint)seed * 2246822519u; h = (h ^ (h >> 15)) * 2246822519u; h = (h ^ (h >> 13)) * 3266489917u; return h ^ (h >> 16); }
static double Rand(int x, int y, int seed) => Hash(x, y, seed) / 4294967296.0;
static int Wrap(int v, int n) => ((v % n) + n) % n;
static double Fade(double t) => t * t * t * (t * (t * 6 - 15) + 10);
static double Step(double a, double b, double x) { double t = Math.Clamp((x - a) / (b - a), 0, 1); return t * t * (3 - 2 * t); }
static double Mix(double a, double b, double t) => a + (b - a) * t;
// Gradient noise about -1 to 1. u and v run from 0 to 1 over the tile, nu and nv are its cells.
static double Noise(double u, double v, int nu, int nv, int seed)
{
    double x = u * nu, y = v * nv; int ix = (int)Math.Floor(x), iy = (int)Math.Floor(y); double fx = x - ix, fy = y - iy;
    double Corner(int dx, int dy) { double a = Rand(Wrap(ix + dx, nu), Wrap(iy + dy, nv), seed) * Math.Tau; return Math.Cos(a) * (fx - dx) + Math.Sin(a) * (fy - dy); }
    double s = Fade(fx), t = Fade(fy); return 1.5 * Mix(Mix(Corner(0, 0), Corner(1, 0), s), Mix(Corner(0, 1), Corner(1, 1), s), t);
}
static double Cloud(double u, double v, int nu, int nv, int octaves, int seed, double gain = .5) { double sum = 0, all = 0, w = 1; for (int i = 0; i < octaves; i++) { sum += w * Noise(u, v, nu << i, nv << i, seed + i * 17); all += w; w *= gain; } return sum / all; }
// The two nearest points of a scattered grid: both distances in cells, and the number of the nearest one.
static (double F1, double F2, uint Id, double Dx, double Dy) Cells(double u, double v, int nu, int nv, int seed, double loose = .9)
{
    double x = u * nu, y = v * nv; int ix = (int)Math.Floor(x), iy = (int)Math.Floor(y); double f1 = 9, f2 = 9, bx = 0, by = 0; uint id = 0;
    for (int j = -1; j <= 1; j++) for (int i = -1; i <= 1; i++)
    {
        int cx = Wrap(ix + i, nu), cy = Wrap(iy + j, nv); double dx = ix + i + .5 + (Rand(cx, cy, seed) - .5) * loose - x, dy = iy + j + .5 + (Rand(cx, cy, seed + 1) - .5) * loose - y, d = Math.Sqrt(dx * dx + dy * dy);
        if (d < f1) { f2 = f1; f1 = d; id = Hash(cx, cy, seed + 2); (bx, by) = (dx, dy); } else if (d < f2) f2 = d;
    }
    return (f1, f2, id, bx, by);
}

// ---- Scratches: long hairlines that something hard has drawn, in the way that it goes

static float[] Scratches(int size, int count, double longest, double tilt, double widest, int seed)
{
    var depth = new float[size * size]; var random = new Random(seed);
    for (int k = 0; k < count; k++)
    {
        double x = random.NextDouble() * size, y = random.NextDouble() * size, length = longest * size * Math.Pow(random.NextDouble(), 2) + 12, lean = (random.NextDouble() * 2 - 1) * tilt * (random.NextDouble() < .12 ? 5 : 1), bow = (random.NextDouble() * 2 - 1) * .00012 / size * 2048, wide = .5 + widest * Math.Pow(random.NextDouble(), 4), deep = .25 + .75 * Math.Pow(random.NextDouble(), 2);
        for (double s = 0; s < length; s++) { double px = x + s, py = y + lean * s + bow * s * s, fade = Math.Min(1, Math.Min(s, length - s) / (length * .2)); int reach = (int)Math.Ceiling(wide) + 1, iy = (int)Math.Floor(py); for (int j = -reach; j <= reach; j++) { double d = Math.Abs(iy + j - py); if (d > wide + .7) continue; int at = Wrap(iy + j, size) * size + Wrap((int)px, size); depth[at] = Math.Max(depth[at], (float)(deep * fade * Step(wide + .7, wide * .3, d))); } }
    }
    return depth;
}

// ---- The surface

var height = new float[N * N]; var raw = new float[N * N]; var bed = new float[N * N]; var veins = new float[N * N]; var cracks = new float[N * N]; var marks = Scratches(N, 900, .9, .018, 2.2, 5);
Parallel.For(0, N, y =>
{
    for (int x = 0; x < N; x++)
    {
        double u = (x + .5) / N, v = (y + .5) / N; int at = y * N + x;
        // The beds of the slate run along the tunnel and are bent. A cut through a bent bed is a map of its folds.
        double bend = .13 * Cloud(u, v, 2, 3, 4, 100) + .035 * Cloud(u, v, 7, 9, 3, 130), fold = v + bend, layer = 0;
        foreach (var (lines, share) in ((int, double)[])[(7, .42), (19, .30), (47, .18), (120, .10)]) { double f = fold * lines + 1000; int k = (int)Math.Floor(f); layer += share * Mix(Rand(Wrap(k, lines), lines, 7), Rand(Wrap(k + 1, lines), lines, 7), Step(.3, .7, f - k)); }
        bed[at] = (float)layer;
        // Soft beds lie deeper. The body has worn long flutes, and in them cups with sharp rims between them, as water does.
        double flute = Cloud(u, v, 1, 6, 3, 210), wu = u + .045 * Cloud(u, v, 5, 6, 4, 300), wv = v + .038 * Cloud(u, v, 5, 7, 4, 320);
        var cup = Cells(wu, wv, 9, 17, 340, .95); var small = Cells(wu, wv, 21, 37, 360, .95); double hollow = Math.Min(1, cup.F1 * cup.F1 * 1.5), rim = 1 - Step(0, .30, cup.F2 - cup.F1), lean = Math.Clamp(cup.Dx, -.6, .6);
        double h = 18 + 9 * flute + (10.5 * (hollow - .4) - 3.6 * lean - 3.4 * rim * hollow) * Step(-.45, .3, Cloud(u, v, 3, 4, 2, 370)) + 2.8 * (Math.Min(1, small.F1 * small.F1 * 1.4) - .4) * Step(-.2, .5, Cloud(u, v, 4, 6, 2, 380)) + 2.4 * (layer - .5) + .9 * Cloud(u, v, 24, 30, 3, 390);
        // Cracks: the borders of large broken cells, open only here and there.
        double cu = u + .035 * Cloud(u, v, 6, 6, 4, 400), cv = v + .035 * Cloud(u, v, 6, 6, 4, 420); var plate = Cells(cu, cv, 4, 5, 440, 1); double open = Step(.02, .3, Cloud(u, v, 3, 4, 3, 460)), gap = plate.F2 - plate.F1, line = Step(.016, .002, gap) * open; var twig = Cells(cu, cv, 11, 13, 470, 1); line = Math.Max(line, .55 * Step(.02, .003, twig.F2 - twig.F1) * Step(.18, .45, Cloud(u, v, 5, 5, 3, 480)));
        cracks[at] = (float)line; h -= 5.5 * line;
        // Where a flake has broken out the stone is raw: a shallow shell with steps in it, and no polish.
        var flake = Cells(u + .02 * Cloud(u, v, 14, 14, 3, 500), v + .02 * Cloud(u, v, 14, 14, 3, 520), 13, 15, 540, 1); double chance = (flake.Id & 0xffff) / 65535.0, near = Step(.16, .02, gap) * open; bool broken = chance < .012 + .5 * near * near && flake.Id % 5 != 0;
        double inside = broken ? Step(.02, .10, flake.F2 - flake.F1) : 0; double shell = (.5 + .5 * Math.Cos((flake.F1 * 5 + Cloud(u, v, 30, 30, 2, 560) * .35) * Math.Tau)) * .55; raw[at] = (float)inside;
        h -= inside * (3.2 + 4.2 * chance * 6 % 3 + shell) - inside * (1.5 * Cloud(u, v, 60, 60, 4, 580, .6));
        // Quartz fills old cracks that run across the beds. It is harder and stands out by a hair.
        double q = Math.Abs(Cloud(u, v, 4, 1, 3, 600, .35) + .05 * Cloud(u, v, 16, 16, 3, 620)), wide = .003 + .011 * Step(-.1, .6, Cloud(u, v, 4, 4, 2, 640)), there = Step(.12, .42, Cloud(u, v, 3, 3, 2, 660)); double thread = Math.Abs(Cloud(u, v, 6, 2, 3, 680, .4)) + .003; double vein = Math.Max(Step(wide, wide * .55, q) * there, .7 * Step(.008, .003, thread) * Step(.1, .4, Cloud(u, v, 4, 3, 2, 700)));
        veins[at] = (float)vein; h += .7 * vein * (1 - inside); h -= .55 * marks[at] * (1 - inside);
        height[at] = (float)h;
    }
});

// How much light reaches a point: its height against the mean height around it, at two sizes.
float[] Blur(float[] a, int r) { var b = new float[N * N]; var c = new float[N * N]; Parallel.For(0, N, y => { double sum = 0; for (int i = -r; i <= r; i++) sum += a[y * N + Wrap(i, N)]; for (int x = 0; x < N; x++) { b[y * N + x] = (float)(sum / (2 * r + 1)); sum += a[y * N + Wrap(x + r + 1, N)] - a[y * N + Wrap(x - r, N)]; } }); Parallel.For(0, N, x => { double sum = 0; for (int i = -r; i <= r; i++) sum += b[Wrap(i, N) * N + x]; for (int y = 0; y < N; y++) { c[y * N + x] = (float)(sum / (2 * r + 1)); sum += b[Wrap(y + r + 1, N) * N + x] - b[Wrap(y - r, N) * N + x]; } }); return c; }
var close = Blur(Blur(height, 3), 3); var broad = Blur(Blur(height, 14), 14);
var color = new byte[N * N * 3]; var data = new byte[N * N * 3]; var wear = new byte[N * N * 3];
static byte Byte(double v) => (byte)Math.Clamp(v * 255 + .5, 0, 255);
// Linear light to the numbers of a picture.
static byte Tone(double v) { v = Math.Clamp(v, 0, 1); return Byte(v <= .0031308 ? v * 12.92 : 1.055 * Math.Pow(v, 1 / 2.4) - .055); }
Parallel.For(0, N, y =>
{
    for (int x = 0; x < N; x++)
    {
        int at = y * N + x; double u = (x + .5) / N, v = (y + .5) / N; float H(int dx, int dy) => height[Wrap(y + dy, N) * N + Wrap(x + dx, N)];
        double su = (H(1, 0) - H(-1, 0)) / 2000 / Pixel, sv = (H(0, 1) - H(0, -1)) / 2000 / Pixel; data[at * 3] = Byte(.5 + su * .4); data[at * 3 + 1] = Byte(.5 + sv * .4); data[at * 3 + 2] = Byte(height[at] / 40);
        double cavity = Math.Clamp(1 + (height[at] - close[at]) * .32, 0, 1.2) * Math.Clamp(1 + (height[at] - broad[at]) * .085, .4, 1.15), l = bed[at], broken = raw[at];
        // Blue-grey, green-grey and nearly black beds, each with a little of its own.
        double hue = Cloud(u, v, 3, 4, 3, 800), speck = Rand(x, y, 9), grain = .5 + .5 * Cloud(u, v, 256, 256, 2, 820); double r = Mix(.030, .150, l * l), g = Mix(.036, .158, l * l), b = Mix(.043, .160, l * l);
        double green = Step(.05, .5, hue) * .5; r *= 1 - .22 * green; b *= 1 - .20 * green; double warm = Step(.0, .5, -hue) * .5; b *= 1 - .22 * warm; r *= 1 + .10 * warm; double k = .72 + .42 * grain + .22 * (speck - .5); (r, g, b) = (r * k, g * k, b * k);
        // Mica: single bright points in the dark beds.
        if (Rand(x / 2, y / 2, 11) > .9985) { r += .10; g += .11; b += .11; }
        double pale = .55 + .45 * grain; double dust = .035 * pale; (r, g, b) = (Mix(r, dust + r * 1.15, broken), Mix(g, dust + g * 1.15, broken), Mix(b, dust * .95 + b * 1.12, broken));
        double q = veins[at], milk = .75 + .35 * Cloud(u, v, 40, 40, 3, 840); (r, g, b) = (Mix(r, .30 * milk, q * .85), Mix(g, .305 * milk, q * .85), Mix(b, .285 * milk, q * .85));
        // Iron that has come out of the cracks and run a little way.
        double rust = Math.Clamp(cracks[at] * .9 + .0, 0, 1) + .55 * Step(.25, .65, Cloud(u, v, 4, 6, 4, 860)) * Step(.42, .62, l); rust = Math.Min(1, rust) * .5; (r, g, b) = (Mix(r, .115 * pale, rust), Mix(g, .066 * pale, rust), Mix(b, .036 * pale, rust));
        double dirt = Math.Clamp(cavity, 0, 1); dirt = .35 + .65 * dirt; color[at * 3] = Tone(r * dirt); color[at * 3 + 1] = Tone(g * dirt); color[at * 3 + 2] = Tone(b * dirt);
        // High places are the smoothest. Soft beds take less polish than hard ones, and a broken place has none.
        double high = Math.Clamp(.5 + (height[at] - broad[at]) * .16, 0, 1), rough = .13 + .16 * (1 - high) + .13 * l + .07 * (.5 + .5 * Cloud(u, v, 9, 14, 4, 880)) + .16 * marks[at] - .05 * q; rough = Mix(rough, .82, Math.Max(broken, cracks[at])); wear[at * 3] = Byte(rough); wear[at * 3 + 1] = Byte(cavity * .8); wear[at * 3 + 2] = Byte(broken);
    }
});

// ---- Half a metre of the finest things

const int M = 1024; const double FinePixel = .5 / M; var lines2 = Scratches(M, 1500, 1.2, .03, 1.2, 77); var fineHeight = new float[M * M]; var fine = new byte[M * M * 3];
Parallel.For(0, M, y => { for (int x = 0; x < M; x++) { double u = (x + .5) / M, v = (y + .5) / M; var pit = Cells(u, v, 90, 90, 900, 1); double hole = (pit.Id & 255) < 38 ? Step(.42, .12, pit.F1) : 0; fineHeight[y * M + x] = (float)(.10 * Cloud(u, v, 20, 60, 5, 910, .62) - .055 * lines2[y * M + x] - .20 * hole); } });
Parallel.For(0, M, y => { for (int x = 0; x < M; x++) { int at = y * M + x; float H(int dx, int dy) => fineHeight[Wrap(y + dy, M) * M + Wrap(x + dx, M)]; double su = (H(1, 0) - H(-1, 0)) / 2000 / FinePixel, sv = (H(0, 1) - H(0, -1)) / 2000 / FinePixel; fine[at * 3] = Byte(.5 + su * .8); fine[at * 3 + 1] = Byte(.5 + sv * .8); fine[at * 3 + 2] = Byte(.5 + .5 * Cloud((x + .5) / M, (y + .5) / M, 40, 70, 4, 930) + .35 * lines2[at]); } });

Save(color, N, "bore-color", 3); Save(data, N, "bore-data", 2); Save(wear, N, "bore-wear", 3); Save(fine, M, "bore-fine", 2); Console.WriteLine($"{clock.Elapsed.TotalSeconds:0} s, height {height.Min():0.0} to {height.Max():0.0} mm");

// A small glTF file, so that `mantis prepare` compresses the pictures like those of any model.
if (args.Length == 0)
{
    string Picture(int i) => $$"""{"index":{{i}}}"""; string Thing(int i, string name, string maps) => "{\"name\":\"" + name + "\",\"pbrMetallicRoughness\":{" + maps + "}}"; string[] names = ["bore", "borewear", "borefine"];
    File.WriteAllText(Path.Combine(here, "bore.gltf"), $$"""
    {"asset":{"version":"2.0"},"scene":0,"scenes":[{"nodes":[0,1,2]}],"nodes":[{{string.Join(',', names.Select((n, i) => $$"""{"name":"{{n}}","mesh":{{i}}}"""))}}],
    "meshes":[{{string.Join(',', names.Select((n, i) => $$$"""{"name":"{{{n}}}","primitives":[{"attributes":{"POSITION":0,"NORMAL":1,"TEXCOORD_0":2},"material":{{{i}}}}]}"""))}}],
    "materials":[{{Thing(0, "bore", $"\"baseColorTexture\":{Picture(0)},\"metallicRoughnessTexture\":{Picture(1)}")}},{{Thing(1, "borewear", $"\"metallicRoughnessTexture\":{Picture(2)}")}},{{Thing(2, "borefine", $"\"metallicRoughnessTexture\":{Picture(3)}")}}],
    "textures":[{"source":0,"sampler":0},{"source":1,"sampler":0},{"source":2,"sampler":0},{"source":3,"sampler":0}],"samplers":[{"magFilter":9729,"minFilter":9987,"wrapS":10497,"wrapT":10497}],
    "images":[{"uri":"textures/bore-color.jpg"},{"uri":"textures/bore-data.jpg"},{"uri":"textures/bore-wear.jpg"},{"uri":"textures/bore-fine.jpg"}],
    "buffers":[{"byteLength":108,"uri":"surfaces.bin"}],"bufferViews":[{"buffer":0,"byteLength":108}],
    "accessors":[{"bufferView":0,"componentType":5126,"count":3,"type":"VEC3","min":[0,0,0],"max":[0.01,0.01,0]},{"bufferView":0,"byteOffset":36,"componentType":5126,"count":3,"type":"VEC3"},{"bufferView":0,"byteOffset":72,"componentType":5126,"count":3,"type":"VEC2"}]}

    """);
}

void Save(byte[] pixels, int size, string name, int quality)
{
    using var ffmpeg = Process.Start(new ProcessStartInfo("ffmpeg", $"-y -v error -f rawvideo -pix_fmt rgb24 -s {size}x{size} -i - -c:v mjpeg -q:v {quality} -pix_fmt yuvj444p \"{Path.Combine(to, name + ".jpg")}\"") { RedirectStandardInput = true })!;
    ffmpeg.StandardInput.BaseStream.Write(pixels); ffmpeg.StandardInput.Close(); ffmpeg.WaitForExit(); if (ffmpeg.ExitCode != 0) throw new InvalidOperationException("ffmpeg failed");
}
static string Here([CallerFilePath] string path = "") => path;
