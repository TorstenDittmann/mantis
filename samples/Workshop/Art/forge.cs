// Pack the scanned tools, furniture and photographed surfaces of The Workshop. All sources are CC0, see ASSETS.md.
// Usage, from the repository root. Needs ffmpeg.
//   dotnet run samples/Workshop/Art/forge.cs -- SOURCES samples/Workshop/Assets
// Missing sources are downloaded from Poly Haven into SOURCES first.
#:project ../../../src/Mantis.Game/Mantis.Game.csproj
#:property PublishAot=false
using System.Diagnostics;
using System.Numerics;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.Json.Nodes;
using Mantis.Game;
using Mantis.Rendering;

if (args.Length != 2) throw new ArgumentException("Usage: forge.cs SOURCES OUTPUT");
string sources = args[0], output = args[1];

// The name in the game, the model, the triangles to keep, the texture size and the nodes to take, or all.
(string Name, string Model, int Triangles, int Size, string[]? Nodes)[] props =
[
    ("hammer", "wooden_hammer_01", 3600, 512, null), ("mallet", "cross_pein_hammer", 2100, 512, null), ("saw", "handsaw_wood", 2500, 512, null),
    ("plane", "hand_plane_no4", 5000, 512, null), ("drill", "vintage_hand_drill", 5000, 512, null), ("vice", "bench_vice_01", 2900, 512, null),
    ("stool", "wooden_stool_01", 5000, 512, null), ("bucket", "wooden_bucket_01", 5100, 512, null), ("crate", "wooden_crate_01", 4500, 1024, null),
    ("oilcan", "small_oil_can_01", 5000, 512, null), ("ukulele", "Ukulele_01", 8000, 1024, null), ("torch", "brass_blowtorch", 5000, 512, null),
    ("axe", "wooden_axe_03", 3000, 512, null), ("rack", "painted_wooden_shelves", 600, 512, null), ("broom", "wooden_broom", 9000, 512, ["wooden_broom_handle", "wooden_broom"]),
    ("ladder", "wooden_ladder", 6000, 512, null), ("drawers", "vintage_wooden_drawer_01", 5300, 1024, null), ("shelves", "wooden_bookshelf_worn", 5000, 1024, null),
    ("fern", "fern_02", 3000, 512, ["fern_02_b"]), ("herb", "shrub_03", 3000, 512, ["shrub_03_a"]), ("pot", "potted_plant_04", 6000, 512, null),
];
// The name in the game, the texture, how much of its own hue stays, contrast, mean brightness and size.
(string Name, string Texture, float Hue, float Contrast, float Mean, int Size)[] surfaces =
[
    ("floor", "wood_planks_dirt", .35f, .8f, 180, 1024), ("brick", "whitewashed_brick", .55f, .9f, 196, 1024),
    ("timber", "rough_wood", .3f, .9f, 200, 1024), ("bench", "wood_table_worn", .35f, .9f, 200, 1024),
    ("ground", "grass_path_2", 1, 1, 128, 1024), ("plaster", "white_plaster_rough_01", .5f, .8f, 205, 1024),
];

using var web = new HttpClient();
web.DefaultRequestHeaders.UserAgent.ParseAdd("asset-fetch/1.0");
foreach (var p in props) await Fetch(p.Model, true);
foreach (var s in surfaces) await Fetch(s.Texture, false);

var tools = new Glb();
foreach (var (name, model, triangles, size, nodes) in props) tools.Model(name, Path.Combine(sources, model), model, triangles, size, nodes);
tools.Save(Path.Combine(output, "props.glb"));
var photos = new Glb();
foreach (var (name, texture, hue, contrast, mean, size) in surfaces)
{
    string At(string kind) => Path.Combine(sources, texture, kind + ".jpg");
    var color = Neutral(Glb.Read(At("Diffuse")), hue, contrast, mean);
    photos.Swatch(name, photos.Material(name, Glb.Jpeg(color, size), Glb.Jpeg(Glb.Read(At("nor_gl")), size), Glb.Jpeg(Glb.Read(At("arm")), size / 2), false));
}
photos.Save(Path.Combine(output, "surfaces.glb"));

async Task Fetch(string id, bool model)
{
    string folder = Path.Combine(sources, id);
    if (Directory.Exists(folder)) return;
    var files = JsonNode.Parse(await web.GetStringAsync($"https://api.polyhaven.com/files/{id}"))!;
    var list = new List<(string Path, string Url)>();
    if (model)
    {
        var gltf = files["gltf"]!["1k"]!["gltf"]!;
        list.Add((id + ".gltf", (string)gltf["url"]!));
        foreach (var (path, file) in gltf["include"]!.AsObject()) list.Add((path, (string)file!["url"]!));
        if (files["Alpha"] is { } alpha) list.Add(("alpha.png", (string)alpha["1k"]!["png"]!["url"]!));
    }
    else
        foreach (string kind in (string[])["Diffuse", "nor_gl", "arm"]) list.Add((kind + ".jpg", (string)files[kind]!["1k"]!["jpg"]!["url"]!));
    foreach (var (path, url) in list)
    {
        string full = Path.GetFullPath(Path.Combine(folder, path));
        if (!full.StartsWith(Path.GetFullPath(folder) + Path.DirectorySeparatorChar, StringComparison.Ordinal)) throw new InvalidDataException(path);
        Directory.CreateDirectory(Path.GetDirectoryName(full)!);
        await File.WriteAllBytesAsync(full, await web.GetByteArrayAsync(url));
    }
    Console.WriteLine(id);
}

// Even out a photo so that it multiplies the colors that the room gives its walls and boards.
static Atlas Neutral(Atlas image, float hue, float contrast, float mean)
{
    var p = image.Pixels;
    var sum = Vector3.Zero;
    for (int i = 0; i < p.Length; i += 4) sum += new Vector3(p[i], p[i + 1], p[i + 2]);
    var average = sum / (p.Length / 4);
    float gray = (average.X + average.Y + average.Z) / 3;
    var toward = (average * hue + new Vector3(gray) * (1 - hue)) / gray;
    var result = new byte[p.Length];
    for (int i = 0; i < p.Length; i += 4)
    {
        var c = (Vector3.One + (new Vector3(p[i], p[i + 1], p[i + 2]) / average - Vector3.One) * contrast) * toward * mean;
        for (int k = 0; k < 3; k++) result[i + k] = (byte)Math.Clamp(c[k], 0, 255);
        result[i + 3] = 255;
    }
    return new(image.Width, image.Height, result);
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

    // The cutout masks are 16-bit grayscale PNGs of 1024 pixels, which only ffmpeg reads.
    private static Atlas Mask(string path)
    {
        using var ffmpeg = Process.Start(new ProcessStartInfo("ffmpeg", ["-v", "error", "-i", path, "-vf", "scale=1024:1024", "-pix_fmt", "rgba", "-f", "rawvideo", "-"]) { RedirectStandardOutput = true })!;
        using var result = new MemoryStream();
        ffmpeg.StandardOutput.BaseStream.CopyTo(result);
        return new(1024, 1024, result.ToArray());
    }

    public static byte[] Jpeg(Atlas image, int size) => Encode(image, size, "-c:v mjpeg -q:v 3 -pix_fmt yuvj420p -f image2pipe");
    private static byte[] Png(Atlas image, int size) => Encode(image, size, "-c:v png -pix_fmt rgba -f image2pipe");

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

    public int Material(string name, byte[] color, byte[] normal, byte[] surface, bool cutout)
    {
        var packed = Texture(surface);
        var m = new JsonObject
        {
            ["name"] = name, ["normalTexture"] = Texture(normal), ["occlusionTexture"] = packed.DeepClone(), ["doubleSided"] = cutout,
            ["pbrMetallicRoughness"] = new JsonObject { ["baseColorTexture"] = Texture(color), ["metallicRoughnessTexture"] = packed }
        };
        if (cutout) (m["alphaMode"], m["alphaCutoff"]) = ("MASK", .4);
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

    public void Model(string name, string folder, string model, int triangles, int size, string[]? only)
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
            if (node["mesh"] is not { } mesh || only != null && !only.Contains((string?)node["name"])) continue;
            // A skinned mesh is stored in its rest pose. A single plant out of a row moves to the origin.
            var world = node["skin"] != null || only is { Length: 1 } ? Matrix4x4.Identity : World(i);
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
        int total = parts.Values.Sum(p => p.Indices.Count / 3);
        var made = new List<(Mesh, int)>();
        foreach (var (material, (vertices, indices)) in parts)
        {
            var m = doc["materials"]![material]!;
            var pbr = m["pbrMetallicRoughness"]!;
            byte[] Picture(JsonNode? slot, float other)
            {
                if (slot == null) return Jpeg(new(8, 8, Enumerable.Repeat((byte)(other * 255), 256).ToArray()), 8);
                string uri = (string)doc["images"]![(int)doc["textures"]![(int)slot["index"]!]!["source"]!]!["uri"]!;
                var image = Read(Path.Combine(folder, uri));
                // A lone roughness picture has no metal and no occlusion in its other channels.
                if (uri.Contains("_rough_", StringComparison.Ordinal))
                    for (int i = 0; i < image.Pixels.Length; i += 4) (image.Pixels[i], image.Pixels[i + 2]) = (255, 0);
                return Jpeg(image, size);
            }
            bool cutout = File.Exists(Path.Combine(folder, "alpha.png"));
            byte[] color;
            if (cutout)
            {
                string uri = (string)doc["images"]![(int)doc["textures"]![(int)pbr["baseColorTexture"]!["index"]!]!["source"]!]!["uri"]!;
                var (picture, mask) = (Read(Path.Combine(folder, uri)), Mask(Path.Combine(folder, "alpha.png")));
                for (int i = 0; i < mask.Pixels.Length; i += 4) picture.Pixels[i + 3] = mask.Pixels[i];
                color = Png(picture, size);
            }
            else color = Picture(pbr["baseColorTexture"], 1);
            var source = new Mesh([.. vertices], [.. indices]);
            int target = Math.Max(1, (int)((long)triangles * (indices.Count / 3) / total));
            var kept = target < indices.Count / 3 ? MeshReducer.Simplify(source, target) : source;
            kept = Geometry.RemoveDegenerateTriangles(kept);
            Console.WriteLine($"{name}: {indices.Count / 3} to {kept.IndexCount / 3} triangles, {kept.Vertices.Select(v => v.Position).Aggregate(Vector3.Min):F3} {kept.Vertices.Select(v => v.Position).Aggregate(Vector3.Max):F3}");
            made.Add((kept, Material(name + (made.Count == 0 ? "" : "-" + made.Count), color, Picture(m["normalTexture"], .5f), Picture(pbr["metallicRoughnessTexture"], 1), cutout)));
        }
        Add(name, made);
    }

    public void Save(string path)
    {
        while (_blob.Length % 4 != 0) _blob.WriteByte(0);
        var doc = new JsonObject
        {
            ["asset"] = new JsonObject { ["version"] = "2.0", ["generator"] = "Mantis Workshop forge" }, ["scene"] = 0,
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
