#!/usr/bin/env dotnet
// Fetch the photographed surfaces of the halls and tunnels and reduce them to two pictures each: colour, and data with the slope in red and green
// (OpenGL), and height in blue. All sources are CC0 from Poly Haven, see ASSETS.md. The results are in Git, so only run this to change them.
// Usage: dotnet run samples/Madness/Art/deep/forge.cs     Needs ffmpeg. Downloads are kept in the temporary folder and checked by SHA-256.
#:property PublishAot=false
using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Security.Cryptography;
using System.Text.Json.Nodes;

var here = Path.GetDirectoryName(Here())!; var cache = Path.Combine(Path.GetTempPath(), "madness-deep"); Directory.CreateDirectory(cache);
// The name in the game, the source, its size, how much of its hue stays, its contrast and its mean brightness.
(string Name, string Source, int Size, float Hue, float Contrast, float Mean)[] surfaces =
[
    ("stone", "rock_08", 2048, .35f, 1.15f, 150), ("rock", "dark_rock_02", 2048, .5f, 1.1f, 140), ("debris", "gray_rocks", 2048, .4f, 1, 140), ("grit", "concrete_debris", 1024, .3f, 1, 140),
];
var sums = File.Exists(Path.Combine(here, "sources.json")) ? JsonNode.Parse(File.ReadAllText(Path.Combine(here, "sources.json")))!.AsObject() : [];
using var web = new HttpClient(); web.DefaultRequestHeaders.UserAgent.ParseAdd("asset-fetch/1.0");
foreach (var s in surfaces)
{
    string at = $"https://dl.polyhaven.org/file/ph-assets/Textures/jpg/2k/{s.Source}/{s.Source}_";
    var color = Read(await Fetch(at + "diff_2k.jpg"), s.Size); var normal = Read(await Fetch(at + "nor_gl_2k.jpg"), s.Size); var height = Read(await Fetch(at + "disp_2k.jpg"), s.Size);
    double r = 0, g = 0, b = 0; for (int i = 0; i < color.Length; i += 3) { r += color[i]; g += color[i + 1]; b += color[i + 2]; } double n = color.Length / 3, grey = (r + g + b) / n / 3; double[] mean = [r / n, g / n, b / n];
    var levels = new int[256]; for (int i = 0; i < height.Length; i += 3) levels[height[i]]++; int low = 0, high = 255; for (long seen = levels[0]; seen < n / 500; seen += levels[++low]) { } for (long seen = levels[255]; seen < n / 500; seen += levels[--high]) { }
    for (int i = 0; i < color.Length; i++) { double toward = (mean[i % 3] * s.Hue + grey * (1 - s.Hue)) / grey; color[i] = (byte)Math.Clamp((1 + (color[i] / mean[i % 3] - 1) * s.Contrast) * toward * s.Mean, 0, 255); }
    // A photograph can lean as a whole. A stone that is laid the other way round would then lean the other way.
    double nx = 0, ny = 0; for (int i = 0; i < normal.Length; i += 3) { nx += normal[i]; ny += normal[i + 1]; } nx = 128 - nx / n; ny = 128 - ny / n; for (int i = 0; i < normal.Length; i += 3) (normal[i], normal[i + 1]) = ((byte)Math.Clamp(normal[i] + nx, 0, 255), (byte)Math.Clamp(normal[i + 1] + ny, 0, 255));
    for (int i = 0; i < normal.Length; i += 3) normal[i + 2] = (byte)Math.Clamp((height[i] - low) * 255 / Math.Max(1, high - low), 0, 255);
    Write(color, s.Size, $"{s.Name}-color.jpg", 5); Write(normal, s.Size, $"{s.Name}-data.jpg", 4); Console.WriteLine(s.Name);
}
File.WriteAllText(Path.Combine(here, "sources.json"), sums.ToJsonString(new() { WriteIndented = true }) + "\n");
// One small glTF file, so that `mantis prepare` compresses the pictures like those of any model.
var gltf = JsonNode.Parse("""{"asset":{"version":"2.0"},"buffers":[{"byteLength":108,"uri":"surfaces.bin"}],"bufferViews":[{"buffer":0,"byteLength":108}],"accessors":[{"bufferView":0,"componentType":5126,"count":3,"type":"VEC3","min":[0,0,0],"max":[0.01,0.01,0]},{"bufferView":0,"byteOffset":36,"componentType":5126,"count":3,"type":"VEC3"},{"bufferView":0,"byteOffset":72,"componentType":5126,"count":3,"type":"VEC2"}],"samplers":[{"magFilter":9729,"minFilter":9987,"wrapS":10497,"wrapT":10497}],"images":[],"textures":[],"materials":[],"meshes":[],"nodes":[],"scenes":[{"nodes":[]}],"scene":0}""")!;
for (int i = 0; i < surfaces.Length; i++)
{
    string name = surfaces[i].Name; foreach (string kind in (string[])["color", "data"]) { gltf["images"]!.AsArray().Add(new JsonObject { ["uri"] = $"textures/{name}-{kind}.jpg" }); gltf["textures"]!.AsArray().Add(new JsonObject { ["source"] = gltf["images"]!.AsArray().Count - 1, ["sampler"] = 0 }); }
    gltf["materials"]!.AsArray().Add(new JsonObject { ["name"] = name, ["pbrMetallicRoughness"] = new JsonObject { ["baseColorTexture"] = new JsonObject { ["index"] = i * 2 }, ["metallicRoughnessTexture"] = new JsonObject { ["index"] = i * 2 + 1 } } });
    gltf["meshes"]!.AsArray().Add(new JsonObject { ["name"] = name, ["primitives"] = new JsonArray(new JsonObject { ["attributes"] = new JsonObject { ["POSITION"] = 0, ["NORMAL"] = 1, ["TEXCOORD_0"] = 2 }, ["material"] = i }) });
    gltf["nodes"]!.AsArray().Add(new JsonObject { ["name"] = name, ["mesh"] = i }); gltf["scenes"]![0]!["nodes"]!.AsArray().Add(i);
}
float[] triangle = [0, 0, 0, .01f, 0, 0, 0, .01f, 0, 0, 0, 1, 0, 0, 1, 0, 0, 1, 0, 0, 1, 0, 0, 1, 0, 0, 0]; var bytes = new byte[108]; Buffer.BlockCopy(triangle, 0, bytes, 0, 108);
File.WriteAllBytes(Path.Combine(here, "surfaces.bin"), bytes); File.WriteAllText(Path.Combine(here, "surfaces.gltf"), gltf.ToJsonString() + "\n");

async Task<string> Fetch(string address)
{
    string name = address[(address.LastIndexOf('/') + 1)..], to = Path.Combine(cache, name); if (!File.Exists(to)) await File.WriteAllBytesAsync(to, await web.GetByteArrayAsync(address));
    string sum = Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(to))); if (sums[address] is { } known && (string)known! != sum) throw new InvalidDataException($"{address} has changed."); sums[address] = sum; return to;
}
static byte[] Read(string path, int size) => Run($"-v error -i {path} -vf scale={size}:{size}:flags=area -f rawvideo -pix_fmt rgb24 -", null);
void Write(byte[] pixels, int size, string name, int quality) => File.WriteAllBytes(Path.Combine(here, "textures", name), Run($"-v error -f rawvideo -pix_fmt rgb24 -s {size}x{size} -i - -c:v mjpeg -q:v {quality} -pix_fmt yuvj{(name.Contains("data") ? "444" : "420")}p -f image2pipe -", pixels));
static byte[] Run(string arguments, byte[]? input)
{
    using var ffmpeg = Process.Start(new ProcessStartInfo("ffmpeg", arguments) { RedirectStandardInput = true, RedirectStandardOutput = true })!;
    var writes = Task.Run(() => { if (input != null) ffmpeg.StandardInput.BaseStream.Write(input); ffmpeg.StandardInput.Close(); }); using var output = new MemoryStream(); ffmpeg.StandardOutput.BaseStream.CopyTo(output); writes.Wait(); ffmpeg.WaitForExit();
    return ffmpeg.ExitCode == 0 ? output.ToArray() : throw new InvalidOperationException("ffmpeg failed");
}
static string Here([CallerFilePath] string path = "") => path;
