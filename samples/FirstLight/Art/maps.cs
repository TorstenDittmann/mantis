// Build Art/maps.glb from the Poly Haven texture sets the original First Light viewer used.
// Usage: dotnet run --file samples/FirstLight/Art/maps.cs [-- --pin]
//
// Each set becomes one textured quad named after the material. `mantis prepare` compresses the
// images into GPU formats, and Look.cs lends each quad's maps to the film's meshes. The maps are
// CC0 (see CREDITS.md). Downloads are checked against Art/maps.json and cached in Art/.maps, which
// Git ignores. --pin records the checksum of a download that maps.json does not list yet.
#:project ../../../tools/Support/Mantis.Tools.csproj
#:package SkiaSharp@3.119.1
#:package SkiaSharp.NativeAssets.Linux.NoDependencies@3.119.1
#:property PublishAot=false
using System.Buffers.Binary;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Nodes;
using Mantis.Tools;
using SkiaSharp;

const string Base = "https://dl.polyhaven.org/file/ph-assets/Textures/jpg/1k";
const int Size = 1024;
var root = Path.GetDirectoryName(Here())!;
// Name in Look.cs, Poly Haven asset, colour file suffix, metallic, extra maps.
(string Name, string Asset, string Colour, int Metal, string[] Extra)[] sets =
[
    ("bark", "bark_willow_02", "diff", 0, []),
    ("ground", "forrest_ground_01", "diff", 0, []),
    ("plate", "metal_plate_02", "diff", 1, []),
    ("linen", "rough_linen", "diff", 0, []),
    ("leather", "brown_leather", "albedo", 0, []),
    ("moss", "mossy_rock", "diff", 0, []),
    ("leaves", "forest_leaves_02", "diffuse", 0, []),
    ("cliff", "cliff_side", "diff", 0, ["ao"]),
];

var refresh = args.Contains("--pin");
var pins = Path.Combine(root, "maps.json");
var digests = File.Exists(pins)
    ? JsonNode.Parse(File.ReadAllText(pins))!.AsObject().ToDictionary(p => p.Key, p => (string)p.Value!)
    : [];
var images = new List<byte[]>();
JsonArray materials = [], meshes = [], nodes = [];
try
{
    foreach (var (index, (name, asset, colour, metal, extra)) in sets.Index())
    {
        using var colourMap = Fetch($"{asset}_{colour}_1k.jpg");
        using var normal = Fetch($"{asset}_nor_gl_1k.jpg");
        var rough = Gray(Fetch($"{asset}_rough_1k.jpg"));
        // glTF reads occlusion from red, roughness from green and metalness from blue.
        var ao = extra.Contains("ao") ? Gray(Fetch($"{asset}_ao_1k.jpg")) : Enumerable.Repeat((byte)255, Size * Size).ToArray();
        using var orm = new SKBitmap(new SKImageInfo(Size, Size, SKColorType.Rgba8888, SKAlphaType.Opaque));
        var pixels = new byte[Size * Size * 4];
        for (var i = 0; i < Size * Size; i++)
            (pixels[4 * i], pixels[4 * i + 1], pixels[4 * i + 2], pixels[4 * i + 3]) = (ao[i], rough[i], (byte)(metal != 0 ? 255 : 0), 255);
        System.Runtime.InteropServices.Marshal.Copy(pixels, 0, orm.GetPixels(), pixels.Length);
        var first = images.Count;
        images.AddRange([Jpeg(colourMap), Jpeg(normal, 92), Jpeg(orm, 92)]);
        var material = new JsonObject
        {
            ["name"] = name,
            ["pbrMetallicRoughness"] = new JsonObject
            {
                ["baseColorTexture"] = new JsonObject { ["index"] = first, ["texCoord"] = 1 },
                ["metallicFactor"] = (double)metal, ["roughnessFactor"] = 1.0,
                ["metallicRoughnessTexture"] = new JsonObject { ["index"] = first + 2, ["texCoord"] = 1 },
            },
            ["normalTexture"] = new JsonObject { ["index"] = first + 1, ["texCoord"] = 1 },
        };
        if (extra.Contains("ao"))
            material["occlusionTexture"] = new JsonObject { ["index"] = first + 2, ["texCoord"] = 1 };
        materials.Add(material);
        meshes.Add(new JsonObject
        {
            ["name"] = name,
            ["primitives"] = new JsonArray(new JsonObject
            {
                ["attributes"] = new JsonObject { ["POSITION"] = 0, ["NORMAL"] = 1, ["TEXCOORD_0"] = 2, ["TEXCOORD_1"] = 2 },
                ["indices"] = 3, ["material"] = index,
            }),
        });
        nodes.Add(new JsonObject { ["name"] = name, ["mesh"] = index, ["translation"] = new JsonArray(index * 1.5, 0, 0) });
    }
}
catch (InvalidOperationException failure)
{
    Console.Error.WriteLine(failure.Message);
    return 1;
}
File.WriteAllText(pins, "{\n" + string.Join(",\n", digests.OrderBy(d => d.Key, StringComparer.Ordinal)
    .Select(d => $"  \"{d.Key}\": \"{d.Value}\"")) + "\n}\n");

// One unit quad facing +Z shared by every material.
var positions = Floats(0, 0, 0, 1, 0, 0, 1, 1, 0, 0, 1, 0);
var normals = Floats(0, 0, 1, 0, 0, 1, 0, 0, 1, 0, 0, 1);
var uvs = Floats(0, 1, 1, 1, 1, 0, 0, 0);
byte[] indices = [0, 0, 1, 0, 2, 0, 0, 0, 2, 0, 3, 0, 0, 0];
using var blob = new MemoryStream();
var views = new List<JsonObject>();
foreach (var chunk in new[] { positions, normals, uvs, indices }.Concat(images))
{
    views.Add(new JsonObject { ["buffer"] = 0, ["byteOffset"] = (int)blob.Length, ["byteLength"] = chunk.Length });
    blob.Write(chunk);
    blob.Write(new byte[(4 - blob.Length % 4) % 4]);
}
foreach (var view in views[..3])
    view["target"] = 34962;
views[3]["target"] = 34963;
views[3]["byteLength"] = 12;
var gltf = new JsonObject
{
    ["asset"] = new JsonObject { ["version"] = "2.0", ["generator"] = "First Light Art/maps.cs" },
    ["scene"] = 0, ["scenes"] = new JsonArray(new JsonObject { ["nodes"] = new JsonArray([.. Enumerable.Range(0, nodes.Count).Select(i => (JsonNode)i)]) }),
    ["nodes"] = nodes, ["meshes"] = meshes, ["materials"] = materials,
    ["accessors"] = new JsonArray(
        new JsonObject { ["bufferView"] = 0, ["componentType"] = 5126, ["count"] = 4, ["type"] = "VEC3", ["min"] = new JsonArray(0, 0, 0), ["max"] = new JsonArray(1, 1, 0) },
        new JsonObject { ["bufferView"] = 1, ["componentType"] = 5126, ["count"] = 4, ["type"] = "VEC3" },
        new JsonObject { ["bufferView"] = 2, ["componentType"] = 5126, ["count"] = 4, ["type"] = "VEC2" },
        new JsonObject { ["bufferView"] = 3, ["componentType"] = 5123, ["count"] = 6, ["type"] = "SCALAR" }),
    ["bufferViews"] = new JsonArray([.. views]),
    ["images"] = new JsonArray([.. images.Select((_, i) => (JsonNode)new JsonObject { ["bufferView"] = 4 + i, ["mimeType"] = "image/jpeg" })]),
    ["samplers"] = new JsonArray(new JsonObject { ["magFilter"] = 9729, ["minFilter"] = 9987, ["wrapS"] = 10497, ["wrapT"] = 10497 }),
    ["textures"] = new JsonArray([.. images.Select((_, i) => (JsonNode)new JsonObject { ["source"] = i, ["sampler"] = 0 })]),
    ["buffers"] = new JsonArray(new JsonObject { ["byteLength"] = (int)blob.Length }),
};
var text = Encoding.UTF8.GetBytes(PyJson.Compact(gltf)).ToList();
while (text.Count % 4 != 0)
    text.Add((byte)' ');
var output = Path.Combine(root, "maps.glb");
using (var file = File.Create(output))
{
    void Int(int value)
    {
        Span<byte> bytes = stackalloc byte[4];
        BinaryPrimitives.WriteInt32LittleEndian(bytes, value);
        file.Write(bytes);
    }
    Int(0x46546C67);
    Int(2);
    Int(12 + 8 + text.Count + 8 + (int)blob.Length);
    Int(text.Count);
    Int(0x4E4F534A);
    file.Write([.. text]);
    Int((int)blob.Length);
    Int(0x004E4942);
    file.Write(blob.ToArray());
}
Console.WriteLine($"Wrote Art/maps.glb with {sets.Length} materials, {new FileInfo(output).Length / 1e6:F1} MB");
return 0;

SKBitmap Fetch(string name)
{
    var cache = Directory.CreateDirectory(Path.Combine(root, ".maps")).FullName;
    var path = Path.Combine(cache, name);
    var asset = sets.First(s => name.StartsWith(s.Asset + "_", StringComparison.Ordinal)).Asset;
    if (!File.Exists(path))
    {
        Console.WriteLine($"Fetching {name}");
        var start = new ProcessStartInfo("curl", ["--fail", "--location", "--proto", "=https", "--silent", "--show-error", "--retry", "3",
            "--max-time", "120", "--user-agent", "Mantis-FirstLight/1.0", "--output", path, $"{Base}/{asset}/{name}"]);
        using var curl = Process.Start(start)!;
        curl.WaitForExit();
        if (curl.ExitCode != 0)
            throw new InvalidOperationException($"Download of {name} failed.");
    }
    var digest = Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(path)));
    if (!digests.TryGetValue(name, out var pinned))
    {
        if (!refresh)
            throw new InvalidOperationException($"{name} is not pinned in maps.json. Run with --pin after checking the download.");
        digests[name] = digest;
    }
    else if (pinned != digest)
        throw new InvalidOperationException($"Checksum failed for {name}. Delete Art/.maps/{name} and run again.");
    return SKBitmap.Decode(path) ?? throw new InvalidOperationException($"Cannot decode {name}.");
}

// Opaque RGB at the map size.
static SKBitmap Fit(SKBitmap image)
{
    var info = new SKImageInfo(Size, Size, SKColorType.Rgba8888, SKAlphaType.Opaque);
    var fitted = new SKBitmap(info);
    using var canvas = new SKCanvas(fitted);
    canvas.Clear(SKColors.Black);
    using var source = SKImage.FromBitmap(image);
    canvas.DrawImage(source, new SKRect(0, 0, Size, Size), new SKSamplingOptions(SKCubicResampler.CatmullRom));
    return fitted;
}

static byte[] Jpeg(SKBitmap image, int quality = 88)
{
    using var fitted = Fit(image);
    using var pixmap = fitted.PeekPixels()!;
    using var data = pixmap.Encode(new SKJpegEncoderOptions(quality, SKJpegEncoderDownsample.Downsample420, SKJpegEncoderAlphaOption.Ignore))!;
    return data.ToArray();
}

// ITU-R 601 luma, as an 8-bit grey map at the map size.
static byte[] Gray(SKBitmap image)
{
    using (image)
    using (var fitted = Fit(image))
    {
        var rgba = fitted.Bytes;
        var grey = new byte[Size * Size];
        for (var i = 0; i < grey.Length; i++)
            grey[i] = (byte)((rgba[4 * i] * 19595 + rgba[4 * i + 1] * 38470 + rgba[4 * i + 2] * 7471 + 0x8000) >> 16);
        return grey;
    }
}

static byte[] Floats(params float[] values)
{
    var bytes = new byte[values.Length * 4];
    for (var i = 0; i < values.Length; i++)
        BinaryPrimitives.WriteSingleLittleEndian(bytes.AsSpan(4 * i), values[i]);
    return bytes;
}

static string Here([CallerFilePath] string path = "") => path;
