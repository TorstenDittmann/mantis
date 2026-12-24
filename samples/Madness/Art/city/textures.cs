#!/usr/bin/env dotnet
// Fetch the photographs of rock and snow from Poly Haven (all CC0) and keep what the mountains and the city need of them: how light a place is in red, and
// which way it leans in green and blue. The colour comes from the surface functions, because slate has almost none. Writes Art/city/stone.gltf and its pictures.
// Usage: dotnet run samples/Madness/Art/city/textures.cs
#:package SkiaSharp@3.119.1
#:package SkiaSharp.NativeAssets.Linux.NoDependencies@3.119.1
#:property PublishAot=false
using System.Runtime.CompilerServices;
using System.Security.Cryptography;
using System.Text.Json.Nodes;
using SkiaSharp;

// Name, the photograph, its size in pixels, how much its light and dark count, and the first digits of the SHA-256 of its three files.
(string Name, string Asset, int Size, float Contrast, string[] Sums)[] list =
[
    ("cliff", "marble_cliff_05", 2048, 1.25f, ["3b3cc8260290b381", "98ba11141e4d6e7e", "774b102284d810a5"]), ("slab", "dark_rock_02", 2048, 1, ["da78fb6dd90414ad", "37710c782598f158", "a2999bb18c58189e"]), ("grit", "rock_face_04", 2048, .9f, ["297035d0c9c92ae8", "56541dd68f7a6a4d", "2cb2ca78343e4e8e"]), ("snow", "snow_02", 1024, .8f, ["523a4e69c90b96d7", "9495ec680616b834", "1be6441229c6db11"]),
];
string here = Path.GetDirectoryName(Here())!, cache = Path.Combine(Path.GetTempPath(), "madness-city"); Directory.CreateDirectory(cache); using var http = new HttpClient(); bool wrong = false;
foreach (var (name, asset, size, contrast, sums) in list)
{
    string k = size == 2048 ? "2k" : "1k"; var color = await Fetch(asset, "diff", k, sums[0]); var normal = await Fetch(asset, "nor_gl", k, sums[1]); var ao = await Fetch(asset, "ao", k, sums[2]);
    var light = new float[size * size]; for (int i = 0; i < light.Length; i++) { var c = color[i]; light[i] = MathF.Pow((.3f * c.Red + .59f * c.Green + .11f * c.Blue) / 255, 2.2f) * MathF.Pow(ao[i].Red / 255f, 1.2f); }
    // Large stains would show the repetition from afar, so everything wider than an eighth of the picture goes.
    var wide = Blur(light, size, size / 16); var pixels = new byte[size * size * 4];
    for (int i = 0; i < light.Length; i++) { float v = .5f * MathF.Pow(light[i] / MathF.Max(wide[i], 1e-4f), contrast * .75f); pixels[i * 4] = (byte)Math.Clamp(v * 255 + .5f, 0, 255); pixels[i * 4 + 1] = normal[i].Red; pixels[i * 4 + 2] = normal[i].Green; pixels[i * 4 + 3] = 255; }
    using var image = new SKBitmap(new SKImageInfo(size, size, SKColorType.Rgba8888, SKAlphaType.Opaque)); System.Runtime.InteropServices.Marshal.Copy(pixels, 0, image.GetPixels(), pixels.Length);
    using var pixmap = image.PeekPixels(); using var data = pixmap.Encode(new SKJpegEncoderOptions(86, SKJpegEncoderDownsample.Downsample444, SKJpegEncoderAlphaOption.Ignore)); File.WriteAllBytes(Path.Combine(here, name + ".jpg"), data!.ToArray()); Console.WriteLine($"{name}: {data.Size / 1024} KB");
}
// A square for each, so that `mantis prepare` compresses the pictures for the graphics card.
var bytes = new MemoryStream(); using (var w = new BinaryWriter(bytes, System.Text.Encoding.UTF8, true)) { foreach (float f in (float[])[0, 0, 0, 1, 0, 0, 1, 1, 0, 0, 1, 0, 0, 0, 1, 0, 0, 1, 0, 0, 1, 0, 0, 1, 0, 1, 1, 1, 1, 0, 0, 0]) w.Write(f); foreach (ushort i in (ushort[])[0, 1, 2, 0, 2, 3]) w.Write(i); }
JsonObject View(int at, int length) => new() { ["buffer"] = 0, ["byteOffset"] = at, ["byteLength"] = length }; JsonObject Access(int view, string type, int kind, int count) => new() { ["bufferView"] = view, ["componentType"] = kind, ["count"] = count, ["type"] = type };
var positions = Access(0, "VEC3", 5126, 4); positions["min"] = new JsonArray(0, 0, 0); positions["max"] = new JsonArray(1, 1, 0);
var gltf = new JsonObject
{
    ["asset"] = new JsonObject { ["version"] = "2.0" }, ["scene"] = 0, ["scenes"] = new JsonArray(new JsonObject { ["nodes"] = new JsonArray([.. list.Select((_, i) => JsonValue.Create(i))]) }),
    ["nodes"] = new JsonArray([.. list.Select((t, i) => new JsonObject { ["name"] = t.Name, ["mesh"] = i })]), ["meshes"] = new JsonArray([.. list.Select((t, i) => new JsonObject { ["name"] = t.Name, ["primitives"] = new JsonArray(new JsonObject { ["attributes"] = new JsonObject { ["POSITION"] = 0, ["NORMAL"] = 1, ["TEXCOORD_0"] = 2 }, ["indices"] = 3, ["material"] = i }) })]),
    ["materials"] = new JsonArray([.. list.Select((t, i) => new JsonObject { ["name"] = t.Name, ["pbrMetallicRoughness"] = new JsonObject { ["metallicRoughnessTexture"] = new JsonObject { ["index"] = i } } })]),
    ["textures"] = new JsonArray([.. list.Select((_, i) => new JsonObject { ["source"] = i, ["sampler"] = 0 })]), ["samplers"] = new JsonArray(new JsonObject { ["minFilter"] = 9987, ["magFilter"] = 9729 }), ["images"] = new JsonArray([.. list.Select(t => new JsonObject { ["uri"] = t.Name + ".jpg" })]),
    ["buffers"] = new JsonArray(new JsonObject { ["byteLength"] = bytes.Length, ["uri"] = "data:application/octet-stream;base64," + Convert.ToBase64String(bytes.ToArray()) }), ["bufferViews"] = new JsonArray(View(0, 48), View(48, 48), View(96, 32), View(128, 12)),
    ["accessors"] = new JsonArray(positions, Access(1, "VEC3", 5126, 4), Access(2, "VEC2", 5126, 4), Access(3, "SCALAR", 5123, 6)),
};
File.WriteAllText(Path.Combine(here, "stone.gltf"), gltf.ToJsonString()); return wrong ? 1 : 0;

async Task<SKColor[]> Fetch(string asset, string map, string k, string sum)
{
    string file = $"{asset}_{map}_{k}.jpg", path = Path.Combine(cache, file); if (!File.Exists(path)) File.WriteAllBytes(path, await http.GetByteArrayAsync($"https://dl.polyhaven.org/file/ph-assets/Textures/jpg/{k}/{asset}/{file}"));
    string found = Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(path)))[..16]; if (found != sum) { Console.WriteLine($"{file} has the sum {found}, expected '{sum}'"); wrong = true; } using var image = SKBitmap.Decode(path); return image.Pixels;
}
static float[] Blur(float[] from, int size, int reach)
{
    var a = (float[])from.Clone(); var b = new float[a.Length];
    for (int round = 0; round < 2; round++) foreach (int step in (int[])[1, size]) { for (int line = 0; line < size; line++) { int start = step == 1 ? line * size : line; float sum = 0; for (int i = -reach; i <= reach; i++) sum += a[start + (i + size) % size * step]; for (int i = 0; i < size; i++) { b[start + i * step] = sum / (2 * reach + 1); sum += a[start + (i + reach + 1) % size * step] - a[start + (i - reach + size) % size * step]; } } (a, b) = (b, a); }
    return a;
}
static string Here([CallerFilePath] string path = "") => path;
