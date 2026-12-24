// Pack the scanned things and surfaces of Deepglow. All sources are CC0, see ASSETS.md.
// Usage, from the repository root.
//   dotnet run samples/Deepglow/Art/forge.cs -- SOURCES samples/Deepglow/Art
// needs ffmpeg. Missing sources are downloaded from Poly Haven into SOURCES first.
#:project ../../../src/Mantis.Game/Mantis.Game.csproj
#:property PublishAot=false
using System.Buffers.Binary;
using System.Diagnostics;
using System.Numerics;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.Json.Nodes;
using Mantis.Game;
using Mantis.Rendering;

if (args.Length != 2) throw new ArgumentException("Usage: forge.cs SOURCES OUTPUT");
string sources = args[0], output = args[1];

// The name in the game, the model, the triangles to keep and the size of its pictures.
(string Name, string Model, int Triangles, int Size)[] props =
[
    ("pick", "picke_dirty_01", 6200, 1024), ("lantern", "Lantern_01", 5200, 512), ("crate", "wooden_crate_01", 2400, 512), ("barrel", "wine_barrel_01", 3000, 512), ("bucket", "wooden_bucket_02", 2200, 512)
];
// Two pictures for each surface: brightness, height and occlusion, then the slopes and the roughness. The game gives the colors.
(string Name, string Texture)[] surfaces = [("rock", "rock_face_03"), ("floor", "rocky_trail"), ("timber", "rough_wood")];

using var web = new HttpClient();
web.DefaultRequestHeaders.UserAgent.ParseAdd("asset-fetch/1.0");
foreach (var p in props) await Fetch(p.Model, true);
foreach (var s in surfaces) await Fetch(s.Texture, false);

Directory.CreateDirectory(Path.Combine(output, "Models"));
// One file for each model, so each has the loader's whole image budget.
Parallel.ForEach(props, new() { MaxDegreeOfParallelism = 4 }, p =>
{
    var (name, model, triangles, size) = p;
    var glb = new Glb();
    glb.Model(name, Path.Combine(sources, model), model, triangles, size);
    glb.Save(Path.Combine(output, "Models", name + ".glb"));
});
var swatches = new Glb();
foreach (var (name, texture) in surfaces)
{
    Atlas Read(string kind) => Glb.Read(Path.Combine(sources, texture, kind + ".jpg"));
    var (color, normal, height, data) = (Read("color"), Read("normal"), Read("height"), Read("arm"));
    int[] light = new int[color.Pixels.Length / 4], levels = new int[256];
    for (int i = 0; i < light.Length; i++)
    {
        light[i] = (color.Pixels[i * 4] * 3 + color.Pixels[i * 4 + 1] * 6 + color.Pixels[i * 4 + 2]) / 10;
        levels[height.Pixels[i * 4]]++;
    }
    double mean = light.Average();
    // The height over its whole range, without the few loudest samples.
    int low = 0, high = 255, spare = light.Length / 500;
    for (int seen = levels[0]; seen < spare; seen += levels[++low]) { }
    for (int seen = levels[255]; seen < spare; seen += levels[--high]) { }
    for (int i = 0; i < light.Length; i++)
    {
        int k = i * 4;
        (color.Pixels[k], color.Pixels[k + 1], color.Pixels[k + 2]) = ((byte)Math.Clamp(150 + (light[i] - mean) * 1.25, 0, 255), (byte)Math.Clamp((height.Pixels[k] - low) * 255 / Math.Max(1, high - low), 0, 255), data.Pixels[k]);
        normal.Pixels[k + 2] = data.Pixels[k + 1];
    }
    int size = name == "timber" ? 512 : 1024;
    swatches.Swatch(name, swatches.Material(name, Glb.Jpeg(color, size, 3, "yuvj444p"), null, Glb.Jpeg(normal, size, 3, "yuvj444p")));
}
swatches.Save(Path.Combine(output, "Models", "surfaces.glb"));

async Task Fetch(string id, bool model)
{
    const string resolution = "1k";
    string folder = Path.Combine(sources, id);
    if (Directory.Exists(folder)) return;
    var files = JsonNode.Parse(await web.GetStringAsync($"https://api.polyhaven.com/files/{id}"))!;
    var list = new List<(string Path, string Url)>();
    if (model)
    {
        var gltf = files["gltf"]![resolution]!["gltf"]!;
        list.Add((id + ".gltf", (string)gltf["url"]!));
        foreach (var (path, file) in gltf["include"]!.AsObject()) list.Add((path, (string)file!["url"]!));
    }
    else
        foreach (var (kind, file) in ((string, string)[])[("Diffuse", "color"), ("nor_gl", "normal"), ("arm", "arm"), ("Displacement", "height")]) list.Add((file + ".jpg", (string)files[kind]![resolution]!["jpg"]!["url"]!));
    foreach (var (path, url) in list)
    {
        string full = Path.GetFullPath(Path.Combine(folder, path));
        if (!full.StartsWith(Path.GetFullPath(folder) + Path.DirectorySeparatorChar, StringComparison.Ordinal)) throw new InvalidDataException(path);
        Directory.CreateDirectory(Path.GetDirectoryName(full)!);
        await File.WriteAllBytesAsync(full, await web.GetByteArrayAsync(url));
    }
    Console.WriteLine(id);
}

/// <summary>A small GLB writer with one buffer and embedded images.</summary>
sealed class Glb
{
    private readonly MemoryStream _blob = new();
    private readonly JsonArray _views = [], _accessors = [], _images = [], _textures = [], _materials = [], _meshes = [], _nodes = [];

    public static Atlas Read(string path)
    {
        using var file = File.OpenRead(path);
        return Assets.ReadJpeg(file);
    }

    public static byte[] Jpeg(Atlas image, int size, int quality = 4, string format = "yuvj420p") => Encode(image, size, $"-c:v mjpeg -q:v {quality} -pix_fmt {format} -f image2pipe");
    public static byte[] Png(Atlas image, int size) => Encode(image, size, "-c:v png -pix_fmt rgba -f image2pipe");

    private static byte[] Encode(Atlas image, int size, string how)
    {
        var start = new ProcessStartInfo("ffmpeg", $"-v error -f rawvideo -pix_fmt rgba -s {image.Width}x{image.Height} -i - -vf scale={size}:{size}:flags=area -frames:v 1 {how} -")
        {
            RedirectStandardInput = true, RedirectStandardOutput = true
        };
        using var ffmpeg = Process.Start(start)!;
        var written = Task.Run(() =>
        {
            ffmpeg.StandardInput.BaseStream.Write(image.Pixels);
            ffmpeg.StandardInput.Close();
        });
        using var result = new MemoryStream();
        ffmpeg.StandardOutput.BaseStream.CopyTo(result);
        written.Wait();
        ffmpeg.WaitForExit();
        return ffmpeg.ExitCode == 0 ? result.ToArray() : throw new InvalidOperationException("ffmpeg failed");
    }

    private int View(ReadOnlySpan<byte> data)
    {
        while (_blob.Length % 4 != 0) _blob.WriteByte(0);
        _views.Add(new JsonObject { ["buffer"] = 0, ["byteOffset"] = _blob.Length, ["byteLength"] = data.Length });
        _blob.Write(data);
        return _views.Count - 1;
    }

    private JsonObject Texture(byte[] data)
    {
        _images.Add(new JsonObject { ["bufferView"] = View(data), ["mimeType"] = data[0] == 0x89 ? "image/png" : "image/jpeg" });
        _textures.Add(new JsonObject { ["source"] = _images.Count - 1, ["sampler"] = 0 });
        return new() { ["index"] = _textures.Count - 1 };
    }

    public int Material(string name, byte[] color, byte[]? normal, byte[] surface)
    {
        var packed = Texture(surface);
        var m = new JsonObject
        {
            ["name"] = name, 
            ["pbrMetallicRoughness"] = new JsonObject { ["baseColorTexture"] = Texture(color), ["metallicRoughnessTexture"] = packed }
        };
        if (normal != null) (m["normalTexture"], m["occlusionTexture"]) = (Texture(normal), packed.DeepClone());
        _materials.Add(m);
        return _materials.Count - 1;
    }

    private int Accessor<T>(ReadOnlySpan<T> data, string type, int component, Vector3[]? bounds = null) where T : unmanaged
    {
        var a = new JsonObject { ["bufferView"] = View(MemoryMarshal.AsBytes(data)), ["componentType"] = component, ["count"] = data.Length, ["type"] = type };
        if (bounds != null)
        {
            (a["min"], a["max"]) = (Three(bounds.Aggregate(Vector3.Min)), Three(bounds.Aggregate(Vector3.Max)));
            static JsonArray Three(Vector3 v) => [v.X, v.Y, v.Z];
        }
        _accessors.Add(a);
        return _accessors.Count - 1;
    }

    private void Add(string name, List<(Mesh Mesh, int Material)> parts)
    {
        var list = new JsonArray();
        foreach (var (mesh, material) in parts)
        {
            var at = Array.ConvertAll(mesh.Vertices, v => v.Position);
            list.Add(new JsonObject
            {
                ["material"] = material, ["indices"] = Accessor<uint>(mesh.Indices, "SCALAR", 5125),
                ["attributes"] = new JsonObject
                {
                    ["POSITION"] = Accessor<Vector3>(at, "VEC3", 5126, at),
                    ["NORMAL"] = Accessor<Vector3>(Array.ConvertAll(mesh.Vertices, v => v.Normal), "VEC3", 5126),
                    ["TEXCOORD_0"] = Accessor<Vector2>(Array.ConvertAll(mesh.Vertices, v => v.UV), "VEC2", 5126)
                }
            });
        }
        _meshes.Add(new JsonObject { ["name"] = name, ["primitives"] = list });
        _nodes.Add(new JsonObject { ["name"] = name, ["mesh"] = _meshes.Count - 1 });
    }

    public void Swatch(string name, int material) => Add(name,
        [(new([new(new(0, 0, 0), Vector3.UnitZ, Vector4.One, default), new(new(.01f, 0, 0), Vector3.UnitZ, Vector4.One, Vector2.UnitX), new(new(0, .01f, 0), Vector3.UnitZ, Vector4.One, Vector2.UnitY)], [0, 1, 2]), material)]);

    public void Model(string name, string folder, string model, int triangles, int size)
    {
        var doc = JsonNode.Parse(File.ReadAllText(Path.Combine(folder, model + ".gltf")))!;
        var bin = File.ReadAllBytes(Path.Combine(folder, (string)doc["buffers"]![0]!["uri"]!));
        ReadOnlySpan<byte> Data(int accessor, out int type, out int count)
        {
            var a = doc["accessors"]![accessor]!;
            var v = doc["bufferViews"]![(int)a["bufferView"]!]!;
            (type, count) = ((int)a["componentType"]!, (int)a["count"]!);
            return bin.AsSpan(((int?)v["byteOffset"] ?? 0) + ((int?)a["byteOffset"] ?? 0));
        }
        var nodes = doc["nodes"]!.AsArray();
        var parent = new int[nodes.Count];
        Array.Fill(parent, -1);
        for (int i = 0; i < nodes.Count; i++)
            foreach (var child in nodes[i]!["children"]?.AsArray() ?? []) parent[(int)child!] = i;
        Matrix4x4 World(int i)
        {
            var n = nodes[i]!;
            float F(string key, int k, float other) => n[key] is { } v ? (float)(double)v[k]! : other;
            var local = Matrix4x4.CreateScale(F("scale", 0, 1), F("scale", 1, 1), F("scale", 2, 1))
                * Matrix4x4.CreateFromQuaternion(new(F("rotation", 0, 0), F("rotation", 1, 0), F("rotation", 2, 0), F("rotation", 3, 1)))
                * Matrix4x4.CreateTranslation(F("translation", 0, 0), F("translation", 1, 0), F("translation", 2, 0));
            return parent[i] < 0 ? local : local * World(parent[i]);
        }
        var parts = new SortedDictionary<int, (List<Vertex> Vertices, List<uint> Indices)>();
        for (int i = 0; i < nodes.Count; i++)
        {
            var node = nodes[i]!;
            if (node["mesh"] is not { } mesh) continue;
            var world = World(i);
            foreach (var p in doc["meshes"]![(int)mesh]!["primitives"]!.AsArray())
            {
                var at = MemoryMarshal.Cast<byte, Vector3>(Data((int)p!["attributes"]!["POSITION"]!, out _, out int count))[..count];
                var normal = MemoryMarshal.Cast<byte, Vector3>(Data((int)p["attributes"]!["NORMAL"]!, out _, out _))[..count];
                var uv = MemoryMarshal.Cast<byte, Vector2>(Data((int)p["attributes"]!["TEXCOORD_0"]!, out _, out _))[..count];
                var raw = Data((int)p["indices"]!, out int type, out int indices);
                int material = (int)p["material"]!;
                if (!parts.TryGetValue(material, out var part)) parts[material] = part = ([], []);
                uint first = (uint)part.Vertices.Count;
                for (int k = 0; k < count; k++)
                    part.Vertices.Add(new(Vector3.Transform(at[k], world), Vector3.Normalize(Vector3.TransformNormal(normal[k], world)), Vector4.One, uv[k]));
                for (int k = 0; k < indices; k++)
                    part.Indices.Add(first + (type == 5125 ? MemoryMarshal.Cast<byte, uint>(raw)[k] : MemoryMarshal.Cast<byte, ushort>(raw)[k]));
            }
        }
        // The game draws its own flame, so the glass goes.
        foreach (int material in parts.Keys.ToArray())
            if ((string?)doc["materials"]![material]!["alphaMode"] == "BLEND") parts.Remove(material);
        int total = parts.Values.Sum(p => p.Indices.Count / 3);
        var made = new List<(Mesh, int)>();
        foreach (var (material, (vertices, indices)) in parts)
        {
            var m = doc["materials"]![material]!;
            var pbr = m["pbrMetallicRoughness"] ?? new JsonObject();
            byte[] Picture(JsonNode? slot, float other, int side)
            {
                if (slot == null && side == size) return Png(new(8, 8, Enumerable.Range(0, 256).Select(i => i % 4 < 2 ? (byte)128 : (byte)255).ToArray()), 8);
                if (slot == null) return Png(new(8, 8, Enumerable.Range(0, 256).Select(i => (byte)(i % 4 == 1 ? 40 : i % 4 == 2 ? 0 : 255)).ToArray()), 8);
                string uri = (string)doc["images"]![(int)doc["textures"]![(int)slot["index"]!]!["source"]!]!["uri"]!;
                var image = Read(Path.Combine(folder, uri));
                // A lone roughness picture has no metal and no occlusion in its other channels.
                if (uri.Contains("_rough_", StringComparison.Ordinal))
                    for (int i = 0; i < image.Pixels.Length; i += 4) (image.Pixels[i], image.Pixels[i + 2]) = (255, 0);
                return Jpeg(image, side);
            }
            byte[] color = Picture(pbr["baseColorTexture"], 1, size);
            var source = new Mesh([.. vertices], [.. indices]);
            int target = Math.Max(1, (int)((long)triangles * (indices.Count / 3) / total));
            var kept = target < indices.Count / 3 ? MeshReducer.Simplify(source, target) : source;
            kept = Geometry.RemoveDegenerateTriangles(kept);
            Console.WriteLine($"{name}: {indices.Count / 3} to {kept.IndexCount / 3} triangles, {kept.Vertices.Select(v => v.Position).Aggregate(Vector3.Min):F3} {kept.Vertices.Select(v => v.Position).Aggregate(Vector3.Max):F3}");
            made.Add((kept, Material(name + (made.Count == 0 ? "" : "-" + made.Count), color, Picture(m["normalTexture"], .5f, size), Picture(pbr["metallicRoughnessTexture"], 1, size / 2))));
        }
        Add(name, made);
    }

    public void Save(string path)
    {
        while (_blob.Length % 4 != 0) _blob.WriteByte(0);
        var doc = new JsonObject
        {
            ["asset"] = new JsonObject { ["version"] = "2.0", ["generator"] = "Mantis Deepglow forge" }, ["scene"] = 0,
            ["scenes"] = new JsonArray(new JsonObject { ["nodes"] = new JsonArray([.. Enumerable.Range(0, _nodes.Count).Select(i => (JsonNode)i)]) }),
            ["nodes"] = _nodes, ["meshes"] = _meshes, ["materials"] = _materials, ["accessors"] = _accessors, ["bufferViews"] = _views,
            ["buffers"] = new JsonArray(new JsonObject { ["byteLength"] = _blob.Length }), ["images"] = _images, ["textures"] = _textures,
            ["samplers"] = new JsonArray(new JsonObject { ["magFilter"] = 9729, ["minFilter"] = 9987, ["wrapS"] = 10497, ["wrapT"] = 10497 })
        };
        var json = Encoding.UTF8.GetBytes(doc.ToJsonString());
        int padded = (json.Length + 3) & ~3;
        using var file = new BinaryWriter(File.Create(path));
        file.Write(0x46546C67u);
        file.Write(2u);
        file.Write((uint)(28 + padded + _blob.Length));
        file.Write((uint)padded);
        file.Write(0x4E4F534Au);
        file.Write(json);
        for (int i = json.Length; i < padded; i++) file.Write((byte)' ');
        file.Write((uint)_blob.Length);
        file.Write(0x004E4942u);
        file.Write(_blob.ToArray());
        Console.WriteLine($"{path}: {file.BaseStream.Length / 1024} KB");
    }
}
