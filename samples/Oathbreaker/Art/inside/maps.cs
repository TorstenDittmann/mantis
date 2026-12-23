#!/usr/bin/env dotnet
// Draw the small-scale relief of the inside's materials: tiles of slopes in red and green and of height in blue.
// `mantis prepare` compresses them for the GPU. Every pixel is computed here, nothing is photographed.
// Usage: dotnet run samples/Oathbreaker/Art/inside/maps.cs [-- --out DIR [--only NAME...]]
//   --out also writes the pictures to a folder. --only draws just the named pictures there.
#:package SkiaSharp@3.119.1
#:package SkiaSharp.NativeAssets.Linux.NoDependencies@3.119.1
#:property PublishAot=false
#:property NoWarn=CA2266
#:include Field.cs
#:include Tracery.cs
#:include Glass.cs
#:include Weave.cs
#:include Mural.cs
#:include ../../Inside/ChapelPlan.cs
using System.Numerics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.Json.Nodes;
using SkiaSharp;
using static System.MathF;

const int N = 1024;
var here = Path.GetDirectoryName(Here())!; string? shots = args.SkipWhile(a => a != "--out").Skip(1).FirstOrDefault();
var sets = new (string Name, float Tile, Func<float[]> Height)[]
{
    ("stone", 1.0f, Stone), ("oak", 1.0f, Oak), ("cloth", .25f, Cloth), ("iron", .5f, Iron), ("plaster", 1.6f, Plaster),
};
var images = new byte[sets.Length][]; if (!args.Contains("--only")) Parallel.For(0, sets.Length, i => images[i] = Encode(sets[i].Height(), sets[i].Tile, sets[i].Name));
var windows = new (string Name, int Wide, int Tall, Func<byte[]> Paint)[]
{
    ("lancet0", 512, 1744, () => Glass.Paint(512, 1744, new(-1.5f, 4.9f), new(1.5f, 15.119f), Tracery.Lancet, false, 1)), ("lancet1", 512, 1744, () => Glass.Paint(512, 1744, new(-1.5f, 4.9f), new(1.5f, 15.119f), Tracery.Lancet, false, 2)),
    ("rose", 1024, 1024, () => Glass.Paint(1024, 1024, new(-4.6f), new(4.6f), Tracery.Wheel, true, 3)),
    // The chapel's windows: most panes are gone. The second has been hit, and the third stands over the south door.
    ("lancet2", 384, 1308, () => Glass.Paint(384, 1308, new(-1.5f, 4.9f), new(1.5f, 15.119f), Tracery.Lancet, false, 4, .42f)), ("lancet3", 384, 1308, () => Glass.Paint(384, 1308, new(-1.5f, 4.9f), new(1.5f, 15.119f), Tracery.Lancet, false, 5, .55f, new(.40f, 9.89f, 1.12f, 2.80f))),
    ("lancet4", 384, 1308, () => Glass.Paint(384, 1308, new(-1.5f, 4.9f), new(1.5f, 15.119f), Tracery.Lancet, false, 6, .50f, new(-.08f, 11.60f, 1.03f, 1.90f))),
    // Cloth: gold thread is where alpha says so.
    ("banner", 640, 2560, Weave.Banner), ("runner", 1024, 1576, Weave.Runner),
    // The wall paintings on the stairs.
    ("bargain", 2048, 2002, Mural.Bargain), ("procession", 2048, 2002, Mural.Procession),
};
if (args.Contains("--only")) { foreach (var w in windows) if (args.SkipWhile(a => a != "--only").Contains(w.Name)) Painted(w.Paint(), w.Wide, w.Tall, w.Name); return; }
images = [.. images, .. windows.Select(w => Painted(w.Paint(), w.Wide, w.Tall, w.Name))];
Write(Path.Combine(here, "maps.glb"), [.. sets.Select(s => s.Name), .. windows.Select(w => w.Name)], images, sets.Length); Console.WriteLine($"maps.glb: {images.Sum(i => i.Length) / 1024} KB");

// ---- materials, as heights in metres over one tile
float[] Stone()
{
    // Limestone: grainy, pitted, with bits of shell, and dressed with a broad chisel in patches of one direction.
    var random = new Random(4); var strokes = new float[N * N];
    for (int patch = 0; patch < 34; patch++)
    {
        float cx = random.NextSingle() * N, cy = random.NextSingle() * N, a = .75f + (random.NextSingle() - .5f) * .5f + (random.Next(5) == 0 ? 1.4f : 0);
        for (int k = 0; k < 15; k++)
        {
            float along = (k - 7) * 19 + random.NextSingle() * 7, off = (random.NextSingle() - .5f) * 40, length = 60 + 90 * random.NextSingle(), wide = 5.5f + 4 * random.NextSingle(), deep = .35f + .65f * random.NextSingle();
            float x = cx - Sin(a) * along + Cos(a) * off, y = cy + Cos(a) * along + Sin(a) * off;
            Stamp(strokes, x, y, length, wide, a + (random.NextSingle() - .5f) * .12f, (u, v) => deep * Pow(Max(0, 1 - u * u), .5f) * (v < 0 ? 1 + v : Max(0, 1 - v * 3.5f)));
        }
    }
    float[] grain = Fbm(64, 4, 1), broad = Fbm(4, 5, 2), clump = Fbm(9, 3, 3); var pits = Spots(5200, .9f, 5.5f, 5, .32f); var shells = Spots(420, 3, 13, 6, .8f, true);
    return Each(i => .00055f * grain[i] + .0016f * broad[i] - .0014f * strokes[i] * Shape.Smooth(.25f, .55f, clump[i]) - .0021f * pits[i] * Shape.Smooth(.35f, .7f, 1 - clump[i] + .2f * grain[i]) + .0006f * shells[i]);
}
float[] Oak()
{
    // Old quartered oak: grain along v, open pores, medullary flecks, checks where it has dried and worm holes.
    float[] warp = Fbm(3, 4, 11), fine = Fbm(5, 5, 12, 26), pore = Fbm(12, 3, 13, 170), wear = Fbm(6, 4, 14); var worms = Spots(260, 1.6f, 2.8f, 15, 1); var random = new Random(16); var checks = new float[N * N];
    for (int k = 0; k < 42; k++) { float a = PI / 2 + (random.NextSingle() - .5f) * .05f, deep = .4f + .6f * random.NextSingle(); Stamp(checks, random.NextSingle() * N, random.NextSingle() * N, 60 + 260 * random.NextSingle(), 1.6f + 2.4f * random.NextSingle(), a, (u, v) => deep * (1 - u * u) * Max(0, 1 - v * v)); }
    return Each(i =>
    {
        float x = (i % N) / (float)N, ring = .5f + .5f * Sin(Tau * (x * 22 + 2.6f * warp[i])); ring *= ring * ring;
        return .0010f * ring + .0007f * fine[i] - .0008f * Shape.Smooth(.62f, .85f, pore[i]) * (1 - ring) - .0042f * checks[i] - .0030f * worms[i] + .0009f * wear[i];
    });
}
float[] Cloth()
{
    // Heavy velvet, worn down to its weave along the folds. One tile is a quarter of a metre.
    float[] crush = Fbm(7, 4, 21), nap = Fbm(150, 2, 22), slub = Fbm(5, 3, 23, 90);
    return Each(i => { int x = i % N, y = i / N; const int T = 128; float u = x * T / (float)N, v = y * T / (float)N, warpUp = ((int)u + (int)v) % 2 == 0 ? 1 : 0; float a = Sin(PI * (u % 1)), b = Sin(PI * (v % 1)); return .00022f * (warpUp > 0 ? a : b) + .00016f * nap[i] + .0008f * crush[i] + .00012f * slub[i]; });
}
float[] Iron()
{
    // Wrought iron: hammer facets, scale and rust pits.
    float[] cells = Facets(16, 31), scale = Fbm(28, 4, 32), broad = Fbm(4, 3, 33); var pits = Spots(3600, 1.2f, 6, 34, .6f);
    return Each(i => .0022f * cells[i] + .0005f * scale[i] - .0012f * pits[i] * Shape.Smooth(.4f, .65f, broad[i]) + .0009f * broad[i]);
}
float[] Plaster()
{
    // Lime plaster: trowel sweeps, hairs, a net of fine cracks and shallow scabs where a coat has come off.
    float[] sweep = Fbm(3, 5, 41), grit = Fbm(90, 3, 42), scab = Fbm(7, 5, 43); var cracks = Cracks(9, 44); var fine = Cracks(26, 45);
    return Each(i => .0030f * sweep[i] + .00035f * grit[i] - .0024f * Shape.Smooth(.56f, .60f, scab[i]) - .0022f * cracks[i] - .0010f * fine[i] * Shape.Smooth(.45f, .7f, sweep[i]));
}

// ---- tools that repeat at the edges of the tile
static int Wrap(int x) => (x % N + N) % N;
static float[] Each(Func<int, float> f) { var h = new float[N * N]; Parallel.For(0, N, y => { for (int x = 0; x < N; x++) h[y * N + x] = f(y * N + x); }); return h; }
static float[] Fbm(int cells, int octaves, int seed, int cellsX = 0)
{
    var sum = new float[N * N]; float gain = 1; int cx = cellsX > 0 ? cellsX : cells, cy = cells; var random = new Random(seed);
    for (int o = 0; o < octaves; o++, cx *= 2, cy *= 2, gain *= .52f)
    {
        int nx = cx, ny = cy; var slope = new Vector2[nx * ny]; for (int i = 0; i < slope.Length; i++) { float a = random.NextSingle() * Tau; slope[i] = new(Cos(a), Sin(a)); } float g = gain;
        Parallel.For(0, N, y => { for (int x = 0; x < N; x++)
        {
            float fx = x * (float)nx / N, fy = y * (float)ny / N; int i = (int)fx, j = (int)fy; float u = fx - i, v = fy - j, s = u * u * u * (u * (u * 6 - 15) + 10), t = v * v * v * (v * (v * 6 - 15) + 10);
            float D(int a, int b) => Vector2.Dot(slope[(j + b) % ny * nx + (i + a) % nx], new(u - a, v - b));
            sum[y * N + x] += g * float.Lerp(float.Lerp(D(0, 0), D(1, 0), s), float.Lerp(D(0, 1), D(1, 1), s), t);
        } });
    }
    float low = sum.Min(), high = sum.Max(); for (int i = 0; i < sum.Length; i++) sum[i] = (sum[i] - low) / (high - low); return sum;
}
static void Stamp(float[] into, float cx, float cy, float halfLength, float halfWide, float angle, Func<float, float, float> f)
{
    int r = (int)Ceiling(Sqrt(halfLength * halfLength + halfWide * halfWide)); var (s, c) = SinCos(angle);
    for (int y = -r; y <= r; y++) for (int x = -r; x <= r; x++)
    {
        float u = (x * c + y * s) / halfLength, v = (y * c - x * s) / halfWide; if (Abs(u) >= 1 || Abs(v) >= 1) continue; float h = f(u, v);
        ref float at = ref into[Wrap((int)cy + y) * N + Wrap((int)cx + x)]; if (h > at) at = h;
    }
}
static float[] Spots(int count, float small, float large, int seed, float strength, bool ring = false)
{
    var h = new float[N * N]; var random = new Random(seed);
    for (int k = 0; k < count; k++)
    {
        float r = small + (large - small) * Pow(random.NextSingle(), 4), deep = strength * (.5f + .5f * random.NextSingle()), squash = .55f + .45f * random.NextSingle();
        Stamp(h, random.NextSingle() * N, random.NextSingle() * N, r, r * squash, random.NextSingle() * Tau, (u, v) => { float d = u * u + v * v; return d >= 1 ? 0 : ring ? deep * (1 - Pow(Abs(2 * Sqrt(d) - 1), 2)) : deep * (1 - d * d); });
    }
    return h;
}
static (float Near, float Next, int Id) Cell(float x, float y, Vector2[] points, int cells)
{
    int i = (int)Floor(x), j = (int)Floor(y); float a = 9, b = 9; int id = 0;
    for (int v = j - 1; v <= j + 1; v++) for (int u = i - 1; u <= i + 1; u++)
    {
        int k = (v % cells + cells) % cells * cells + (u % cells + cells) % cells; float d = Vector2.Distance(new(x, y), new Vector2(u, v) + points[k]); if (d < a) { b = a; a = d; id = k; } else if (d < b) b = d;
    }
    return (a, b, id);
}
static Vector2[] Scatter(int cells, int seed) { var r = new Random(seed); return [.. Enumerable.Range(0, cells * cells).Select(_ => new Vector2(r.NextSingle(), r.NextSingle()))]; }
static float[] Facets(int cells, int seed) { var p = Scatter(cells, seed); return Each(i => { var c = Cell((i % N) * (float)cells / N, (i / N) * (float)cells / N, p, cells); return c.Near * c.Near; }); }
static float[] Cracks(int cells, int seed)
{
    var p = Scatter(cells, seed); var bend = Fbm(cells * 2, 3, seed + 100); var keep = Fbm(4, 3, seed + 200);
    return Each(i => { float w = (bend[i] - .5f) * .9f; var c = Cell((i % N) * (float)cells / N + w, (i / N) * (float)cells / N + w, p, cells); float wide = .035f * Shape.Smooth(.38f, .62f, keep[i]); return wide < .002f ? 0 : Max(0, 1 - (c.Next - c.Near) / wide); });
}

// Steps of four are finer than what is left after compression for the GPU, and make the file half as large.
byte Even(float x) => (byte)(Byte(x) & 0xfc | 2);
byte[] Encode(float[] h, float tile, string name)
{
    float step = tile / N, low = h.Min(), high = h.Max(); var pixels = new byte[N * N * 4]; var sorted = (float[])h.Clone(); Array.Sort(sorted); low = sorted[N * N / 200]; high = sorted[N * N - N * N / 200];
    Parallel.For(0, N, y => { for (int x = 0; x < N; x++)
    {
        float H(int a, int b) => h[Wrap(y + b) * N + Wrap(x + a)];
        float sx = (H(1, 0) - H(-1, 0)) / (2 * step), sy = (H(0, 1) - H(0, -1)) / (2 * step); int at = (y * N + x) * 4;
        pixels[at] = Even(.5f + sx * .5f); pixels[at + 1] = Even(.5f + sy * .5f); pixels[at + 2] = Even((h[y * N + x] - low) / (high - low)); pixels[at + 3] = 255;
    } });
    var bitmap = new SKBitmap(new SKImageInfo(N, N, SKColorType.Rgba8888, SKAlphaType.Opaque)); Marshal.Copy(pixels, 0, bitmap.GetPixels(), pixels.Length);
    using var png = SKImage.FromBitmap(bitmap).Encode(SKEncodedImageFormat.Png, 100); byte[] data = png.ToArray();
    if (shots != null) { Directory.CreateDirectory(shots); File.WriteAllBytes(Path.Combine(shots, name + ".png"), data); } return data;
}
byte[] Painted(byte[] pixels, int wide, int tall, string name)
{
    var bitmap = new SKBitmap(new SKImageInfo(wide, tall, SKColorType.Rgba8888, SKAlphaType.Unpremul)); Marshal.Copy(pixels, 0, bitmap.GetPixels(), pixels.Length); using var png = SKImage.FromBitmap(bitmap).Encode(SKEncodedImageFormat.Png, 90); byte[] data = png.ToArray();
    if (shots != null) { Directory.CreateDirectory(shots); File.WriteAllBytes(Path.Combine(shots, name + ".png"), data); } return data;
}
static byte Byte(float x) => (byte)Math.Clamp((int)Round(x * 255), 0, 255);

// One small quad for each material, so that `prepare` finds the images in a scene.
static void Write(string path, string[] names, byte[][] images, int reliefs)
{
    using var blob = new MemoryStream(); var views = new JsonArray();
    int View(byte[] data) { views.Add(new JsonObject { ["buffer"] = 0, ["byteOffset"] = (int)blob.Length, ["byteLength"] = data.Length }); blob.Write(data); while (blob.Length % 4 != 0) blob.WriteByte(0); return views.Count - 1; }
    byte[] Floats(params float[] v) => MemoryMarshal.AsBytes(v.AsSpan()).ToArray();
    View(Floats(0, 0, 0, 1, 0, 0, 1, 1, 0, 0, 1, 0)); View(Floats(0, 0, 1, 0, 0, 1, 0, 0, 1, 0, 0, 1)); View(Floats(0, 1, 1, 1, 1, 0, 0, 0)); View([0, 0, 1, 0, 2, 0, 0, 0, 2, 0, 3, 0]);
    foreach (var image in images) View(image);
    JsonArray All(Func<int, JsonNode> make) => new([.. Enumerable.Range(0, names.Length).Select(make)]);
    var gltf = new JsonObject
    {
        ["asset"] = new JsonObject { ["version"] = "2.0", ["generator"] = "Oathbreaker Art/inside/maps.cs" }, ["scene"] = 0, ["scenes"] = new JsonArray(new JsonObject { ["nodes"] = All(i => i) }),
        ["nodes"] = All(i => new JsonObject { ["name"] = names[i], ["mesh"] = i, ["translation"] = new JsonArray(i * 1.5, 0, 0) }),
        ["meshes"] = All(i => new JsonObject { ["name"] = names[i], ["primitives"] = new JsonArray(new JsonObject { ["attributes"] = new JsonObject { ["POSITION"] = 0, ["NORMAL"] = 1, ["TEXCOORD_0"] = 2, ["TEXCOORD_1"] = 2 }, ["indices"] = 3, ["material"] = i }) }),
        ["materials"] = All(i => i >= reliefs ? new JsonObject { ["name"] = names[i], ["alphaMode"] = "MASK", ["pbrMetallicRoughness"] = new JsonObject { ["baseColorTexture"] = new JsonObject { ["index"] = i, ["texCoord"] = 1 } } } : new JsonObject { ["name"] = names[i], ["pbrMetallicRoughness"] = new JsonObject { ["metallicRoughnessTexture"] = new JsonObject { ["index"] = i, ["texCoord"] = 1 } } }),
        ["accessors"] = new JsonArray(new JsonObject { ["bufferView"] = 0, ["componentType"] = 5126, ["count"] = 4, ["type"] = "VEC3", ["min"] = new JsonArray(0, 0, 0), ["max"] = new JsonArray(1, 1, 0) },
            new JsonObject { ["bufferView"] = 1, ["componentType"] = 5126, ["count"] = 4, ["type"] = "VEC3" }, new JsonObject { ["bufferView"] = 2, ["componentType"] = 5126, ["count"] = 4, ["type"] = "VEC2" }, new JsonObject { ["bufferView"] = 3, ["componentType"] = 5123, ["count"] = 6, ["type"] = "SCALAR" }),
        ["bufferViews"] = views, ["images"] = All(i => new JsonObject { ["bufferView"] = 4 + i, ["mimeType"] = "image/png" }), ["samplers"] = new JsonArray(new JsonObject { ["magFilter"] = 9729, ["minFilter"] = 9987, ["wrapS"] = 10497, ["wrapT"] = 10497 }),
        ["textures"] = All(i => new JsonObject { ["source"] = i, ["sampler"] = 0 }), ["buffers"] = new JsonArray(new JsonObject { ["byteLength"] = (int)blob.Length }),
    };
    byte[] json = Encoding.UTF8.GetBytes(gltf.ToJsonString()); int padded = (json.Length + 3) & ~3; using var file = new BinaryWriter(File.Create(path));
    file.Write(0x46546C67u); file.Write(2u); file.Write((uint)(28 + padded + blob.Length)); file.Write((uint)padded); file.Write(0x4E4F534Au); file.Write(json); for (int i = json.Length; i < padded; i++) file.Write((byte)' ');
    file.Write((uint)blob.Length); file.Write(0x004E4942u); file.Write(blob.ToArray());
}
static string Here([CallerFilePath] string path = "") => path;
