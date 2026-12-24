#!/usr/bin/env dotnet
// Build Art/ice/looks.glb: the photographs that the shaders of Ice read, as six squares. All of them are CC0, see ASSETS.md.
// Usage: dotnet run samples/Madness/Art/ice/looks.cs
// Each picture holds a colour in RGB and the height of its relief in alpha. "ice_snow" is different: it holds four heights, of wind-packed snow,
// of a snow field from above, of fine grain and of cracked ice. A download that is not the one from last time stops the tool.
#:package SkiaSharp@3.119.1
#:package SkiaSharp.NativeAssets.Linux.NoDependencies@3.119.1
#:property PublishAot=false
#:property AllowUnsafeBlocks=true
using System.IO.Compression;
using System.Runtime.CompilerServices;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Nodes;
using SkiaSharp;

const string Haven = "https://dl.polyhaven.org/file/ph-assets/Textures/jpg/1k/";
string here = Path.GetDirectoryName(Here())!, cache = Path.Combine(Path.GetTempPath(), "madness-ice"); Directory.CreateDirectory(cache);
var pins = new Dictionary<string, string>
{
    ["https://dl.polyhaven.org/file/ph-assets/Textures/jpg/1k/snow_02/snow_02_disp_1k.jpg"] = "aa3e8bcb3158bd27ce69c60aa6ba73370c3f15009788d4b95371e53b4d8e6214",
    ["https://dl.polyhaven.org/file/ph-assets/Textures/jpg/1k/snow_field_aerial/snow_field_aerial_height_1k.jpg"] = "4e657d6d49b4f2ca250754cad0fbeead6316d125572395ea1cc131b490b646fe",
    ["https://dl.polyhaven.org/file/ph-assets/Textures/jpg/1k/snow_floor/snow_floor_disp_1k.jpg"] = "b6f65896d06dec16924b48cc0494814428f030aaaebee2e03bc97982d46be69f",
    ["https://ambientcg.com/get?file=Ice003_1K-JPG.zip"] = "df5279cdfd8b2f9adac595086bc5a17a96492647eabd9459d2ccb77358f86325",
    ["https://dl.polyhaven.org/file/ph-assets/Textures/jpg/1k/weathered_planks/weathered_planks_diff_1k.jpg"] = "01c9a372cfd7a7bf471b59c2458ed3ccecc93448aebf7ba0cc5b3b5b6ed24349",
    ["https://dl.polyhaven.org/file/ph-assets/Textures/jpg/1k/weathered_planks/weathered_planks_disp_1k.jpg"] = "a25248e750a28aa7bdd17be12d1a45af0153cb264e20c9b5a09d812f181bca8e",
    ["https://dl.polyhaven.org/file/ph-assets/Textures/jpg/1k/hessian_230/hessian_230_diff_1k.jpg"] = "ef9ac1a0129b6d0f44b6d5beb68db7be7a0adf11e09fe52fd2cdc9370b27d4ba",
    ["https://dl.polyhaven.org/file/ph-assets/Textures/jpg/1k/hessian_230/hessian_230_disp_1k.jpg"] = "11036badefd81c129f111ef49d3b393c0f0a297bd62053f850cbcf3706006a17",
    ["https://dl.polyhaven.org/file/ph-assets/Textures/jpg/1k/rusty_metal_02/rusty_metal_02_diff_1k.jpg"] = "adaf094391518b6afe787a123942110aa88ef521c844f970b124420f5ed5d3d9",
    ["https://dl.polyhaven.org/file/ph-assets/Textures/jpg/1k/rusty_metal_02/rusty_metal_02_disp_1k.jpg"] = "1e3ea9b808de5c194d2858777936e5e54163468ad4c8510787a3daac12956ed9",
    ["https://dl.polyhaven.org/file/ph-assets/Textures/jpg/1k/gray_rocks/gray_rocks_diff_1k.jpg"] = "4c3b6fada26a9b564ca110ad47bca5921eceefc611d970159ce559c3c50728a0",
    ["https://dl.polyhaven.org/file/ph-assets/Textures/jpg/1k/gray_rocks/gray_rocks_disp_1k.jpg"] = "926e87cfcc3697bb5af9372d1506332e3cd04f42c78e9bcebd1e72692520d124",
};
using var http = new HttpClient(); http.DefaultRequestHeaders.UserAgent.ParseAdd("asset-fetch/1.0");
byte[] Fetch(string address)
{
    string file = Path.Combine(cache, Convert.ToHexStringLower(SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(address)))); var data = File.Exists(file) ? File.ReadAllBytes(file) : http.GetByteArrayAsync(address).GetAwaiter().GetResult(); string hash = Convert.ToHexStringLower(SHA256.HashData(data));
    if (!pins.TryGetValue(address, out var pin)) Console.WriteLine($"    [\"{address}\"] = \"{hash}\","); else if (pin != hash) throw new InvalidDataException($"{address} has changed: {hash}."); File.WriteAllBytes(file, data); return data;
}
byte[] Photo(string name, string map) => Fetch($"{Haven}{name}/{name}_{map}_1k.jpg");
byte[] Ice(string map) { using var zip = new ZipArchive(new MemoryStream(Fetch("https://ambientcg.com/get?file=Ice003_1K-JPG.zip"))); using var entry = zip.Entries.Single(e => e.Name.EndsWith(map + ".jpg")).Open(); var all = new MemoryStream(); entry.CopyTo(all); return all.ToArray(); }

var looks = new (string Name, int Size, Func<byte[]>[] From)[]
{
    ("snow", 1024, [() => Photo("snow_02", "disp"), () => Photo("snow_field_aerial", "height"), () => Photo("snow_floor", "disp"), () => Ice("Displacement")]),
    ("clear", 1024, [() => Ice("Color"), () => Ice("Displacement")]),
    ("plank", 1024, [() => Photo("weathered_planks", "diff"), () => Photo("weathered_planks", "disp")]),
    ("cloth", 512, [() => Photo("hessian_230", "diff"), () => Photo("hessian_230", "disp")]),
    ("metal", 512, [() => Photo("rusty_metal_02", "diff"), () => Photo("rusty_metal_02", "disp")]),
    ("rock", 1024, [() => Photo("gray_rocks", "diff"), () => Photo("gray_rocks", "disp")]),
};
var glb = new Glb(); int position = glb.Floats([0, 0, 0, 1, 0, 0, 1, 0, 1, 0, 0, 1], "VEC3"), normal = glb.Floats([0, 1, 0, 0, 1, 0, 0, 1, 0, 0, 1, 0], "VEC3"), uv = glb.Floats([0, 0, 1, 0, 1, 1, 0, 1], "VEC2"), indices = glb.Indices([0, 2, 1, 0, 3, 2]);
foreach (var (name, size, from) in looks)
{
    var parts = from.Select(f => Pixels(f(), size)).ToArray(); var pixels = new byte[size * size * 4];
    for (int i = 0; i < size * size; i++)
        if (parts.Length == 4) for (int c = 0; c < 4; c++) pixels[i * 4 + c] = parts[c][i * 4 + 1]; else { for (int c = 0; c < 3; c++) pixels[i * 4 + c] = parts[0][i * 4 + c]; pixels[i * 4 + 3] = parts[1][i * 4 + 1]; }
    // Heights use the whole range.
    foreach (int c in parts.Length == 4 ? new[] { 0, 1, 2, 3 } : [3]) { var sorted = Enumerable.Range(0, size * size).Select(i => pixels[i * 4 + c]).Order().ToArray(); float low = sorted[sorted.Length / 200], high = sorted[^(sorted.Length / 200)]; for (int i = 0; i < size * size; i++) pixels[i * 4 + c] = (byte)Math.Clamp((pixels[i * 4 + c] - low) / Math.Max(1, high - low) * 255, 0, 255); }
    // The last bits are noise and would triple the file.
    for (int i = 0; i < pixels.Length; i++) pixels[i] = (byte)Math.Min(255, (pixels[i] + 2) & ~3);
    using var bitmap = new SKBitmap(new SKImageInfo(size, size, SKColorType.Rgba8888, SKAlphaType.Unpremul)); System.Runtime.InteropServices.Marshal.Copy(pixels, 0, bitmap.GetPixels(), pixels.Length); using var png = bitmap.PeekPixels().Encode(new SKPngEncoderOptions(SKPngEncoderFilterFlags.AllFilters, 9))!;
    int texture = glb.Picture(png.ToArray(), name), material = glb.Add("materials", new() { ["name"] = name, ["alphaMode"] = "BLEND", ["pbrMetallicRoughness"] = new JsonObject { [parts.Length == 4 ? "metallicRoughnessTexture" : "baseColorTexture"] = new JsonObject { ["index"] = texture }, ["metallicFactor"] = 0 } });
    int mesh = glb.Add("meshes", new() { ["name"] = name, ["primitives"] = new JsonArray(new JsonObject { ["attributes"] = new JsonObject { ["POSITION"] = position, ["NORMAL"] = normal, ["TEXCOORD_0"] = uv }, ["indices"] = indices, ["material"] = material }) }); glb.Add("nodes", new() { ["name"] = name, ["mesh"] = mesh });
}
string to = Path.Combine(here, "looks.glb"); glb.Save(to, looks.Length); Console.WriteLine($"{to}: {new FileInfo(to).Length / 1024} KB");

static byte[] Pixels(byte[] file, int size)
{
    using var whole = (SKBitmap.Decode(file) ?? throw new InvalidDataException("A picture cannot be read.")).Copy(SKColorType.Rgba8888); using var small = whole.Resize(new SKImageInfo(size, size, SKColorType.Rgba8888, SKAlphaType.Unpremul), new SKSamplingOptions(SKFilterMode.Linear, SKMipmapMode.Linear)); return small.Bytes;
}
static string Here([CallerFilePath] string path = "") => path;

/// <summary>Writes a binary glTF file.</summary>
internal sealed class Glb
{
    private readonly MemoryStream _data = new(); private readonly JsonObject _json = new() { ["asset"] = new JsonObject { ["version"] = "2.0", ["generator"] = "looks.cs" }, ["scene"] = 0 };
    public int Add(string list, JsonObject item) { if (_json[list] is not JsonArray items) _json[list] = items = []; items.Add((JsonNode)item); return items.Count - 1; }
    private int View(byte[] bytes) { while (_data.Length % 4 != 0) _data.WriteByte(0); int at = (int)_data.Length; _data.Write(bytes); return Add("bufferViews", new() { ["buffer"] = 0, ["byteOffset"] = at, ["byteLength"] = bytes.Length }); }
    public int Floats(float[] values, string type)
    {
        int width = type == "VEC3" ? 3 : 2; var bytes = new byte[values.Length * 4]; Buffer.BlockCopy(values, 0, bytes, 0, bytes.Length); var item = new JsonObject { ["bufferView"] = View(bytes), ["componentType"] = 5126, ["count"] = values.Length / width, ["type"] = type };
        if (width == 3) { item["min"] = new JsonArray([.. Enumerable.Range(0, 3).Select(c => JsonValue.Create(values.Where((_, i) => i % 3 == c).Min()))]); item["max"] = new JsonArray([.. Enumerable.Range(0, 3).Select(c => JsonValue.Create(values.Where((_, i) => i % 3 == c).Max()))]); } return Add("accessors", item);
    }
    public int Indices(ushort[] values) { var bytes = new byte[values.Length * 2]; Buffer.BlockCopy(values, 0, bytes, 0, bytes.Length); return Add("accessors", new() { ["bufferView"] = View(bytes), ["componentType"] = 5123, ["count"] = values.Length, ["type"] = "SCALAR" }); }
    public int Picture(byte[] png, string name) { int image = Add("images", new() { ["name"] = name, ["bufferView"] = View(png), ["mimeType"] = "image/png" }); if (_json["samplers"] == null) Add("samplers", new() { ["magFilter"] = 9729, ["minFilter"] = 9987 }); return Add("textures", new() { ["source"] = image, ["sampler"] = 0 }); }
    public void Save(string path, int nodes)
    {
        while (_data.Length % 4 != 0) _data.WriteByte(0); _json["scenes"] = new JsonArray(new JsonObject { ["nodes"] = new JsonArray([.. Enumerable.Range(0, nodes).Select(i => JsonValue.Create(i))]) }); _json["buffers"] = new JsonArray(new JsonObject { ["byteLength"] = _data.Length });
        var json = JsonSerializer.SerializeToUtf8Bytes(_json); int pad = (4 - json.Length % 4) % 4; using var file = new BinaryWriter(File.Create(path)); file.Write(0x46546C67); file.Write(2); file.Write((int)(12 + 8 + json.Length + pad + 8 + _data.Length)); file.Write(json.Length + pad); file.Write(0x4E4F534A); file.Write(json); for (int i = 0; i < pad; i++) file.Write((byte)' '); file.Write((int)_data.Length); file.Write(0x004E4942); _data.WriteTo(file.BaseStream);
    }
}
