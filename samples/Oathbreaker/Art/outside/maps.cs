#!/usr/bin/env dotnet
// Carve the two tiles that every stone of Oathbreaker wears: dressed ashlar and broken cliff.
// Usage: dotnet run samples/Oathbreaker/Art/outside/maps.cs [-- --look DIR]
// Each tile repeats and holds the slope of its relief in RG, how far it stands out in B and patches of tone in A.
// The tiles travel in maps.glb, one plain quad each, so that `mantis prepare` checks them like any other picture.
#:project ../../../../tools/Support/Mantis.Tools.csproj
#:property PublishAot=false
using System.Buffers.Binary;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.Json.Nodes;
using Mantis.Tools;
using static System.MathF;

const int Size = 1024, Mask = Size - 1;
var here = Path.GetDirectoryName(Here())!;
var look = args.SkipWhile(a => a != "--look").Skip(1).FirstOrDefault();
var work = new[] { Task.Run(() => ("ashlar", Ashlar(41))), Task.Run(() => ("cliff", Cliff(97))) };
var tiles = Task.WhenAll(work).Result;
if (look != null)
    foreach (var (name, pixels) in tiles)
        for (int c = 0; c < 4; c++)
        {
            var grey = new byte[pixels.Length];
            for (int i = 0; i < pixels.Length; i += 4) (grey[i], grey[i + 1], grey[i + 2], grey[i + 3]) = (pixels[i + c], pixels[i + c], pixels[i + c], 255);
            File.WriteAllBytes(Path.Combine(look, $"{name}-{"xyha"[c]}.png"), Png.Write(new PngImage(Size, Size, 4, grey)));
        }
Pack([.. tiles.Select(t => (t.Item1, Png.Write(new PngImage(Size, Size, 4, t.Item2))))]);

// ---------------------------------------------------------------- the two reliefs

// A face dressed with a broad chisel five hundred years ago: slanted strokes, half of them weathered away, pits, flakes and hairline cracks.
static byte[] Ashlar(int seed)
{
    var random = new Random(seed); var h = new float[Size * Size];
    var broad = Fractal(5, 5, .5f, seed + 1); var rough = Fractal(24, 5, .62f, seed + 2); var fine = Fractal(170, 2, .6f, seed + 3); var worn = Fractal(4, 4, .55f, seed + 4); var flake = Fractal(6, 5, .55f, seed + 5);
    // Strokes in bands, as the mason moved along the block.
    var strokes = new float[Size * Size];
    for (int k = 0; k < 2100; k++)
    {
        float x = random.NextSingle() * Size, y = random.NextSingle() * Size, angle = 1.02f + .13f * (random.NextSingle() - .5f), length = 46 + 60 * random.NextSingle(), width = 2.2f + 2.6f * random.NextSingle(), deep = .35f + .65f * random.NextSingle();
        float c = Cos(angle), s = Sin(angle);
        for (int v = (int)(-length / 2 - 3); v <= length / 2 + 3; v++) for (int u = -8; u <= 8; u++)
        {
            int px = (int)Round(x + v * c - u * s), py = (int)Round(y + v * s + u * c), i = (py & Mask) * Size + (px & Mask);
            // A chisel leaves a groove with one steep side.
            float a = u / width, groove = a < 0 ? Max(0, 1 + a * .7f) : Max(0, 1 - a * 1.9f);
            strokes[i] = Max(strokes[i], deep * groove * Smooth(length / 2 + 3, length / 2 - 8, Abs(v)));
        }
    }
    for (int i = 0; i < h.Length; i++)
    {
        float keep = Smooth(.38f, .60f, worn[i]);
        // Flakes: the skin of the stone has come off in thin sheets with sharp rims.
        float sheet = 2.6f * Smooth(.600f, .612f, flake[i]) + 1.7f * Smooth(.685f, .695f, flake[i]) + 1.3f * Smooth(.33f, .322f, flake[i]);
        h[i] = 10 * broad[i] + 5.5f * rough[i] + 1.3f * fine[i] - 2.7f * strokes[i] * keep * (1 - .8f * Smooth(.59f, .62f, flake[i])) - sheet;
    }
    Pits(h, random, 2600, .9f, 5.2f, 2.2f); Cracks(h, random, 5, 300, 2.2f);
    return Finish(h, .36f, seed, (i, low) => .62f * low + .38f * rough[i]);
}

// Rock that split along its joints: tilted facets of every size, thin beds and open cracks.
static byte[] Cliff(int seed)
{
    var random = new Random(seed); var h = new float[Size * Size];
    var warpX = Fractal(6, 5, .55f, seed + 1); var warpY = Fractal(6, 5, .55f, seed + 2); var rough = Fractal(40, 5, .66f, seed + 3); var beds = Fractal(7, 4, .5f, seed + 4);
    float[][] facets = [Facets(5, 7, 1.0f, seed + 11), Facets(13, 20, 1.0f, seed + 12), Facets(39, 55, .9f, seed + 13)];
    Parallel.For(0, Size, y =>
    {
        for (int x = 0; x < Size; x++)
        {
            int i = y * Size + x; float dx = (warpX[i] - .5f) * 26, dy = (warpY[i] - .5f) * 26;
            float Read(float[] f, float k) => f[((y + (int)(dy * k)) & Mask) * Size + ((x + (int)(dx * k)) & Mask)];
            // Beds lie nearly flat, so they are ledges on a wall. They run right around the tile.
            float layer = y / (float)Size * 9 + 1.6f * (beds[i] - .5f) * 2, step = layer - Floor(layer), bed = Smooth(0, .16f, step) * (1 - .55f * step);
            h[i] = 120 * Read(facets[0], 1) + 52 * Read(facets[1], .8f) + 15 * Read(facets[2], .5f) + 7 * bed + 6 * rough[i];
        }
    });
    Pits(h, random, 700, 1, 4, 2.4f); Cracks(h, random, 13, 520, 7);
    return Finish(h, .30f, seed, (i, low) => .7f * low + .3f * rough[i]);
}

// ---------------------------------------------------------------- tools

static float Smooth(float a, float b, float x) { float t = Math.Clamp((x - a) / (b - a), 0, 1); return t * t * (3 - 2 * t); }

static uint Mix(int a, int b, int c)
{
    uint v = unchecked((uint)a * 1597334677u ^ (uint)b * 3812015801u ^ (uint)c * 2654435761u);
    v = unchecked((v ^ v >> 16) * 2246822519u); v = unchecked((v ^ v >> 13) * 3266489917u); return v ^ v >> 16;
}
static float Hash(int a, int b, int c) => (Mix(a, b, c) & 0xffffff) / 16777216f;

// Gradient noise that repeats, spread over 0 to 1.
static float[] Fractal(int cells, int octaves, float fade, int seed)
{
    var sum = new float[Size * Size];
    Parallel.For(0, Size, y =>
    {
        for (int x = 0; x < Size; x++)
        {
            float total = 0, gain = 1; int n = cells;
            for (int o = 0; o < octaves; o++, n *= 2, gain *= fade)
            {
                float fx = x * (float)n / Size, fy = y * (float)n / Size; int i = (int)fx, j = (int)fy; float u = fx - i, v = fy - j;
                float Corner(int a, int b)
                {
                    float angle = Hash((i + a) % n, (j + b) % n, seed * 31 + o) * Tau; return Cos(angle) * (u - a) + Sin(angle) * (v - b);
                }
                float su = u * u * u * (u * (u * 6 - 15) + 10), sv = v * v * v * (v * (v * 6 - 15) + 10);
                total += gain * float.Lerp(float.Lerp(Corner(0, 0), Corner(1, 0), su), float.Lerp(Corner(0, 1), Corner(1, 1), su), sv);
            }
            sum[y * Size + x] = total;
        }
    });
    return Spread(sum);
}

static float[] Spread(float[] a)
{
    float low = a.Min(), high = a.Max(); for (int i = 0; i < a.Length; i++) a[i] = (a[i] - low) / (high - low); return a;
}

// The upper hull of many tilted planes, one for each point of a jittered grid: flat facets that meet in sharp ridges.
static float[] Facets(int across, int down, float tilt, int seed)
{
    var h = new float[Size * Size];
    Parallel.For(0, Size, y =>
    {
        for (int x = 0; x < Size; x++)
        {
            float fx = x * (float)across / Size, fy = y * (float)down / Size, best = -9; int i = (int)fx, j = (int)fy;
            for (int b = -3; b <= 3; b++) for (int a = -3; a <= 3; a++)
            {
                int ci = (i + a + 2 * across) % across, cj = (j + b + 2 * down) % down;
                float dx = fx - (i + a + .15f + .7f * Hash(ci, cj, seed)), dy = fy - (j + b + .15f + .7f * Hash(ci, cj, seed + 1));
                float plane = .5f * Hash(ci, cj, seed + 2) + tilt * ((Hash(ci, cj, seed + 3) - .5f) * dx + (Hash(ci, cj, seed + 4) - .5f) * dy) - .30f * (dx * dx + dy * dy);
                best = Max(best, plane);
            }
            h[y * Size + x] = best;
        }
    });
    return Spread(h);
}

static void Pits(float[] h, Random random, int count, float low, float high, float deep)
{
    for (int k = 0; k < count; k++)
    {
        float x = random.NextSingle() * Size, y = random.NextSingle() * Size, r = low + (high - low) * Pow(random.NextSingle(), 5), squash = .6f + .8f * random.NextSingle(); int n = (int)Ceiling(r * 1.7f + 1);
        for (int v = -n; v <= n; v++) for (int u = -n; u <= n; u++)
        {
            float d = Sqrt(u * u * squash + v * v / squash) / r; if (d < 1.35f) h[((int)y + v & Mask) * Size + ((int)x + u & Mask)] -= deep * Min(1, r / 2.4f) * Smooth(1.35f, .55f, d);
        }
    }
}

static void Cracks(float[] h, Random random, int count, float length, float deep)
{
    var cut = new float[Size * Size];
    for (int k = 0; k < count; k++)
    {
        float x = random.NextSingle() * Size, y = random.NextSingle() * Size, angle = random.NextSingle() * Tau, run = length * (.4f + random.NextSingle()), turn = 0;
        for (float t = 0; t < run; t += .5f)
        {
            // It runs straight along one plane, then jumps to another, and always returns to its course.
            if (random.NextSingle() < .02f) turn = (random.NextSingle() - .5f) * 1.7f;
            float way = angle + turn + (random.NextSingle() - .5f) * .7f; x += Cos(way) * .5f; y += Sin(way) * .5f;
            float width = 1.5f * Sin(PI * Min(1, t / run)) + .35f, w = deep * Min(1, 4 * (1 - t / run)) * Min(1, t / 30);
            for (int v = -3; v <= 3; v++) for (int u = -3; u <= 3; u++)
            {
                float d = Sqrt(Sq(Floor(x) + u - x) + Sq(Floor(y) + v - y)); int i = ((int)Floor(y) + v & Mask) * Size + ((int)Floor(x) + u & Mask);
                cut[i] = Max(cut[i], w * Smooth(width + .9f, width * .3f, d));
            }
        }
    }
    for (int i = 0; i < h.Length; i++) h[i] -= cut[i];
}
static float Sq(float x) => x * x;

static float[] Blur(float[] a, int radius)
{
    var b = new float[a.Length]; var c = new float[a.Length]; float k = 1f / (2 * radius + 1);
    Parallel.For(0, Size, y => { float sum = 0; for (int x = -radius; x <= radius; x++) sum += a[y * Size + (x & Mask)]; for (int x = 0; x < Size; x++) { b[y * Size + x] = sum * k; sum += a[y * Size + (x + radius + 1 & Mask)] - a[y * Size + (x - radius & Mask)]; } });
    Parallel.For(0, Size, x => { float sum = 0; for (int y = -radius; y <= radius; y++) sum += b[(y & Mask) * Size + x]; for (int y = 0; y < Size; y++) { c[y * Size + x] = sum * k; sum += b[(y + radius + 1 & Mask) * Size + x] - b[(y - radius & Mask) * Size + x]; } });
    return c;
}

static byte[] Finish(float[] h, float steep, int seed, Func<int, float, float> tone)
{
    var near = Blur(h, 5); var wide = Blur(Blur(h, 26), 26); var patches = Fractal(3, 6, .6f, seed + 77); var pixels = new byte[Size * Size * 4];
    float spread = 0; for (int i = 0; i < h.Length; i++) spread += Sq(h[i] - wide[i]) + Sq(h[i] - near[i]); spread = Sqrt(spread / h.Length);
    static byte Pack(float v) => (byte)Math.Clamp((int)Round(v * 255), 0, 255);
    Parallel.For(0, Size, y =>
    {
        for (int x = 0; x < Size; x++)
        {
            int i = y * Size + x; float At(int a, int b) => h[(y + b & Mask) * Size + (x + a & Mask)];
            float sx = (At(1, 0) - At(-1, 0)) * .375f + (At(1, 1) - At(-1, 1) + At(1, -1) - At(-1, -1)) * .0625f, sy = (At(0, 1) - At(0, -1)) * .375f + (At(1, 1) - At(1, -1) + At(-1, 1) - At(-1, -1)) * .0625f;
            pixels[i * 4] = Pack(.5f + .5f * MathF.Tanh(sx * steep)); pixels[i * 4 + 1] = Pack(.5f + .5f * MathF.Tanh(sy * steep));
            pixels[i * 4 + 2] = Pack(.5f + .19f * ((h[i] - wide[i]) + (h[i] - near[i])) / spread); pixels[i * 4 + 3] = Pack(tone(i, patches[i]));
        }
    });
    return pixels;
}

void Pack((string Name, byte[] Image)[] pictures)
{
    static byte[] Floats(params float[] v) { var b = new byte[v.Length * 4]; Buffer.BlockCopy(v, 0, b, 0, b.Length); return b; }
    using var blob = new MemoryStream(); JsonArray views = [], images = [], textures = [], materials = [], meshes = [], nodes = [];
    byte[][] quad = [Floats(0, 0, 0, 1, 0, 0, 1, 1, 0, 0, 1, 0), Floats(0, 0, 1, 0, 0, 1, 0, 0, 1, 0, 0, 1), Floats(0, 1, 1, 1, 1, 0, 0, 0), [0, 0, 1, 0, 2, 0, 0, 0, 2, 0, 3, 0]];
    foreach (var chunk in quad.Concat(pictures.Select(p => p.Image)))
    {
        var view = new JsonObject { ["buffer"] = 0, ["byteOffset"] = (int)blob.Length, ["byteLength"] = chunk.Length };
        if (views.Count < 4) view["target"] = views.Count == 3 ? 34963 : 34962;
        views.Add(view); blob.Write(chunk); blob.Write(new byte[(4 - blob.Length % 4) % 4]);
    }
    for (int k = 0; k < pictures.Length; k++)
    {
        images.Add(new JsonObject { ["bufferView"] = 4 + k, ["mimeType"] = "image/png" }); textures.Add(new JsonObject { ["source"] = k, ["sampler"] = 0 });
        // The roughness slot keeps all four channels as plain numbers.
        materials.Add(new JsonObject { ["name"] = pictures[k].Name, ["pbrMetallicRoughness"] = new JsonObject { ["metallicFactor"] = 0, ["metallicRoughnessTexture"] = new JsonObject { ["index"] = k } } });
        meshes.Add(new JsonObject { ["name"] = pictures[k].Name, ["primitives"] = new JsonArray(new JsonObject { ["attributes"] = new JsonObject { ["POSITION"] = 0, ["NORMAL"] = 1, ["TEXCOORD_0"] = 2 }, ["indices"] = 3, ["material"] = k }) });
        nodes.Add(new JsonObject { ["name"] = pictures[k].Name, ["mesh"] = k });
    }
    var gltf = new JsonObject
    {
        ["asset"] = new JsonObject { ["version"] = "2.0", ["generator"] = "Oathbreaker Art/outside/maps.cs" }, ["scene"] = 0,
        ["scenes"] = new JsonArray(new JsonObject { ["nodes"] = new JsonArray([.. Enumerable.Range(0, nodes.Count).Select(i => (JsonNode)i)]) }),
        ["nodes"] = nodes, ["meshes"] = meshes, ["materials"] = materials, ["images"] = images, ["textures"] = textures, ["bufferViews"] = views,
        ["samplers"] = new JsonArray(new JsonObject { ["magFilter"] = 9729, ["minFilter"] = 9987, ["wrapS"] = 10497, ["wrapT"] = 10497 }),
        ["accessors"] = new JsonArray(new JsonObject { ["bufferView"] = 0, ["componentType"] = 5126, ["count"] = 4, ["type"] = "VEC3", ["min"] = new JsonArray(0, 0, 0), ["max"] = new JsonArray(1, 1, 0) },
            new JsonObject { ["bufferView"] = 1, ["componentType"] = 5126, ["count"] = 4, ["type"] = "VEC3" }, new JsonObject { ["bufferView"] = 2, ["componentType"] = 5126, ["count"] = 4, ["type"] = "VEC2" },
            new JsonObject { ["bufferView"] = 3, ["componentType"] = 5123, ["count"] = 6, ["type"] = "SCALAR" }),
        ["buffers"] = new JsonArray(new JsonObject { ["byteLength"] = (int)blob.Length }),
    };
    var text = Encoding.UTF8.GetBytes(gltf.ToJsonString()).ToList(); while (text.Count % 4 != 0) text.Add((byte)' ');
    using var file = File.Create(Path.Combine(here, "maps.glb"));
    void Int(int value) { Span<byte> b = stackalloc byte[4]; BinaryPrimitives.WriteInt32LittleEndian(b, value); file.Write(b); }
    Int(0x46546C67); Int(2); Int(28 + text.Count + (int)blob.Length); Int(text.Count); Int(0x4E4F534A); file.Write([.. text]); Int((int)blob.Length); Int(0x004E4942); file.Write(blob.ToArray());
    Console.WriteLine($"maps.glb: {string.Join(", ", pictures.Select(p => p.Name))}, {file.Length / 1e6:F1} MB");
}

static string Here([CallerFilePath] string path = "") => path;
