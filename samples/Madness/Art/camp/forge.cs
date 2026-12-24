// Pack the scanned things and surfaces of Lake's camp. All sources are CC0 from Poly Haven, see ASSETS.md. The writer comes from samples/Hush.
// Usage, from the repository root.
//   dotnet run samples/Madness/Art/camp/forge.cs -- SOURCES samples/Madness/Art/camp [NAME...]
// needs ffmpeg. Missing sources are downloaded into SOURCES first. With names it makes only these.
//   dotnet run samples/Madness/Art/camp/forge.cs -- samples/Madness/Art/camp
// packs the surfaces for `mantis prepare`, which is all a checkout needs. It runs without ffmpeg. Art/recipes.cs does it when the file is missing.
#:project ../../../../src/Mantis.Game/Mantis.Game.csproj
#:property PublishAot=false
using System.Buffers.Binary;
using System.Diagnostics;
using System.IO.Compression;
using System.Numerics;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.Json.Nodes;
using Mantis.Game;
using Mantis.Rendering;

if (args.Length == 1) { Pack(args[0]); return; }
string sources = args[0], output = args[1]; var some = args[2..];

// The name in the game, the model, the triangles to keep, the size of its pictures and the nodes to take, or all.
(string Name, string Model, int Triangles, int Size, string[]? Nodes)[] props =
[
    ("crate", "wooden_crate_01", 5000, 1024, null), ("chest", "wooden_crate_02", 5000, 1024, null), ("case", "old_military_crate", 7000, 1024, null), ("barrel", "wooden_barrels_01", 8000, 1024, null), ("jerrycan", "metal_jerrycan", 5000, 512, null),
    ("lamp", "Lantern_01", 7000, 1024, null), ("oillamp", "vintage_oil_lamp", 7000, 512, null), ("stove", "barrel_stove", 9000, 1024, null), ("blowtorch", "brass_blowtorch", 7000, 512, null), ("wireless", "vintage_radio_transceiver", 14000, 1024, null),
    ("microscope", "vintage_microscope", 10000, 1024, null), ("binoculars", "vintage_binocular", 7000, 512, null), ("filmcamera", "vintage_video_camera", 9000, 512, null), ("watch", "vintage_pocket_watch", 6000, 512, null), ("compass", "seadogs_compass", 7000, 512, null), ("spectacles", "round_spectacles", 4000, 512, null),
    ("table", "wooden_table_02", 3000, 1024, null), ("stool", "folding_wooden_stool", 4000, 512, null), ("books", "book_encyclopedia_set_01", 6000, 1024, null), ("tins", "russian_food_cans_01", 9000, 1024, null), ("cup", "pot_enamel_01", 4000, 512, null), ("chemistry", "chemistry_set", 14000, 1024, null), ("suitcase", "vintage_suitcase", 7000, 1024, null),
    ("pick", "picke_dirty_01", 2500, 512, null), ("spade", "rusted_spade_01", 2500, 512, null), ("sledgehammer", "sledgehammer_01", 2500, 512, null), ("hatchet", "hatchet", 3000, 512, null), ("saw", "handsaw_wood", 2500, 512, null), ("bucket", "wooden_bucket_01", 4000, 512, null), ("toolbox", "metal_toolbox", 5000, 512, null),
    ("rock1", "namaqualand_boulder_03", 9000, 1024, null), ("rock2", "namaqualand_boulder_05", 9000, 1024, null), ("rock3", "stone_01", 5000, 1024, null),
];
// The name in the game, the texture, how much of its own hue stays, contrast, mean brightness and size.
(string Name, string Texture, float Hue, float Contrast, float Mean, int Size)[] surfaces =
[
    ("canvas", "denim_fabric_04", 0, 1, 175, 1024), ("wool", "terry_cloth", 0, 1, 170, 1024), ("planks", "weathered_planks", .7f, 1.1f, 160, 1024), ("timber", "rough_wood", .6f, 1.1f, 165, 1024), ("steel", "rusty_metal_02", 1, 1, 140, 1024), ("snow", "snow_02", .3f, 1, 205, 1024),
    ("lime", "worn_rock_natural_01", .5f, 1, 175, 2048), ("flow", "marble_cliff_01", .4f, 1, 180, 1024), ("rubble", "rocks_ground_05", .6f, 1, 150, 2048),
];

using var web = new HttpClient();
web.DefaultRequestHeaders.UserAgent.ParseAdd("asset-fetch/1.0");
props = [.. props.Where(p => some.Length == 0 || some.Contains(p.Name))]; surfaces = [.. surfaces.Where(p => some.Length == 0 || some.Contains(p.Name))];
foreach (var p in props) await Fetch(p.Model, true, p.Size > 1024 ? "2k" : "1k");
foreach (var s in surfaces) await Fetch(s.Texture, false, "2k");

Directory.CreateDirectory(Path.Combine(output, "props"));
// One file for each model, so each has the loader's whole image budget.
Parallel.ForEach(props, new() { MaxDegreeOfParallelism = 4 }, p =>
{
    var (name, model, triangles, size, nodes) = p;
    var glb = new Glb();
    glb.Model(name, Path.Combine(sources, model + (size > 1024 ? "-2k" : "")), model, triangles, size, nodes);
    glb.Save(Path.Combine(output, "props", name + ".glb"));
});
Directory.CreateDirectory(Path.Combine(output, "surfaces"));
Parallel.For(0, surfaces.Length, new() { MaxDegreeOfParallelism = 4 }, k =>
{
    var (name, texture, hue, contrast, mean, size) = surfaces[k];
    Atlas Read(string kind) => Glb.Read(Path.Combine(sources, texture + "-2k", kind + ".jpg"));
    var (color, normal, height, data) = (Neutral(Read("Diffuse"), hue, contrast, mean), Read("nor_gl"), Read("Displacement"), Read("arm"));
    // Three photos: the color, then slopes and roughness, then height over its whole range and occlusion.
    var levels = new int[256];
    for (int i = 0; i < height.Pixels.Length; i += 4) levels[height.Pixels[i]]++;
    int low = 0, high = 255, spare = height.Pixels.Length / 4 / 500;
    for (int seen = levels[0]; seen < spare; seen += levels[++low]) { }
    for (int seen = levels[255]; seen < spare; seen += levels[--high]) { }
    for (int i = 0; i < data.Pixels.Length; i += 4)
    {
        (byte occlusion, byte rough) = (data.Pixels[i], data.Pixels[i + 1]);
        normal.Pixels[i + 2] = rough;
        byte level = (byte)Math.Clamp((height.Pixels[i] - low) * 254 / Math.Max(1, high - low) + 1, 1, 255);
        (data.Pixels[i], data.Pixels[i + 1], data.Pixels[i + 2]) = (level, Math.Max((byte)1, occlusion), level);
    }
    foreach (var (kind, atlas) in (ReadOnlySpan<(string, Atlas)>)[("color", color), ("normal", normal), ("data", data)])
        File.WriteAllBytes(Path.Combine(output, "surfaces", $"{name}-{kind}.jpg"), Glb.Jpeg(atlas, size));
});
Pack(output);

// Each surface becomes two pictures: color with height in its alpha, and slopes, roughness and occlusion. The preparer compresses them.
static void Pack(string output)
{
    string[] names = [.. Directory.GetFiles(Path.Combine(output, "surfaces"), "*-color.jpg").Select(f => Path.GetFileName(f)[..^10]).Order(StringComparer.Ordinal)];
    var pictures = new (byte[] Color, byte[] Data)[names.Length];
    Parallel.For(0, names.Length, new() { MaxDegreeOfParallelism = 4 }, k =>
    {
        Atlas Read(string kind) => Glb.Read(Path.Combine(output, "surfaces", $"{names[k]}-{kind}.jpg"));
        var (color, normal, data) = (Read("color"), Read("normal"), Read("data"));
        for (int i = 0; i < color.Pixels.Length; i += 4) (color.Pixels[i + 3], normal.Pixels[i + 3]) = (Math.Max((byte)1, data.Pixels[i]), Math.Max((byte)1, data.Pixels[i + 1]));
        pictures[k] = (Glb.Png(color), Glb.Png(normal));
    });
    var walls = new Glb();
    for (int k = 0; k < names.Length; k++) walls.Swatch(names[k], walls.Material(names[k], pictures[k].Color, null, pictures[k].Data, false));
    walls.Save(Path.Combine(output, "surfaces.glb"));
}

async Task Fetch(string id, bool model, string resolution)
{
    string folder = Path.Combine(sources, id + (resolution == "1k" ? "" : "-" + resolution));
    if (Directory.Exists(folder)) return;
    var files = JsonNode.Parse(await web.GetStringAsync($"https://api.polyhaven.com/files/{id}"))!;
    var list = new List<(string Path, string Url)>();
    if (model)
    {
        var gltf = files["gltf"]![resolution]!["gltf"]!;
        list.Add((id + ".gltf", (string)gltf["url"]!));
        foreach (var (path, file) in gltf["include"]!.AsObject()) list.Add((path, (string)file!["url"]!));
        if (files["Alpha"] is { } alpha) list.Add(("alpha.png", (string)alpha["1k"]!["png"]!["url"]!));
    }
    else
        foreach (string kind in (string[])["Diffuse", "nor_gl", "arm", "Displacement"]) list.Add((kind + ".jpg", (string)files[kind]![resolution]!["jpg"]!["url"]!));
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
    /// <summary>The bounds and the flames of every model that was packed.</summary>
    public static readonly System.Collections.Concurrent.ConcurrentDictionary<string, (Vector3 Min, Vector3 Max, Vector3[] Flames)> Facts = new();

    private readonly MemoryStream _blob = new();
    private readonly JsonArray _views = [], _accessors = [], _images = [], _textures = [], _materials = [], _meshes = [], _nodes = [];

    public static Atlas Read(string path)
    {
        using var file = File.OpenRead(path);
        return Assets.ReadJpeg(file);
    }

    // The cutout masks are 16-bit grayscale PNGs of 1024 pixels, which only ffmpeg reads.
    public static Atlas Mask(string path)
    {
        using var ffmpeg = Process.Start(new ProcessStartInfo("ffmpeg", ["-v", "error", "-i", path, "-vf", "scale=1024:1024", "-pix_fmt", "rgba", "-f", "rawvideo", "-"]) { RedirectStandardOutput = true })!;
        using var result = new MemoryStream();
        ffmpeg.StandardOutput.BaseStream.CopyTo(result);
        return new(1024, 1024, result.ToArray());
    }

    public static byte[] Jpeg(Atlas image, int size, int quality = 4, string format = "yuvj420p") => Encode(image, size, $"-c:v mjpeg -q:v {quality} -pix_fmt {format} -f image2pipe");
    public static byte[] Png(Atlas image, int size) => Encode(image, size, "-c:v png -pix_fmt rgba -f image2pipe");

    // Lossless and at its own size, without ffmpeg. Each row holds its difference from the row above.
    public static byte[] Png(Atlas image)
    {
        using var output = new MemoryStream();
        output.Write([137, 80, 78, 71, 13, 10, 26, 10]);
        byte[] header = [0, 0, 0, 0, 0, 0, 0, 0, 8, 6, 0, 0, 0];
        BinaryPrimitives.WriteInt32BigEndian(header, image.Width);
        BinaryPrimitives.WriteInt32BigEndian(header.AsSpan(4), image.Height);
        Chunk("IHDR"u8, header);
        using var packed = new MemoryStream();
        using (var z = new ZLibStream(packed, CompressionLevel.Fastest, leaveOpen: true))
        {
            int stride = image.Width * 4;
            var row = new byte[stride + 1];
            row[0] = 2;
            for (int y = 0; y < image.Height; y++)
            {
                for (int x = 0; x < stride; x++) row[x + 1] = (byte)(image.Pixels[y * stride + x] - (y == 0 ? 0 : image.Pixels[(y - 1) * stride + x]));
                z.Write(row);
            }
        }
        Chunk("IDAT"u8, packed.ToArray());
        Chunk("IEND"u8, []);
        return output.ToArray();

        void Chunk(ReadOnlySpan<byte> type, ReadOnlySpan<byte> data)
        {
            Span<byte> word = stackalloc byte[4];
            BinaryPrimitives.WriteInt32BigEndian(word, data.Length);
            output.Write(word);
            output.Write(type);
            output.Write(data);
            uint crc = uint.MaxValue;
            foreach (byte b in type) crc = Crc[(byte)(crc ^ b)] ^ (crc >> 8);
            foreach (byte b in data) crc = Crc[(byte)(crc ^ b)] ^ (crc >> 8);
            BinaryPrimitives.WriteUInt32BigEndian(word, ~crc);
            output.Write(word);
        }
    }

    private static readonly uint[] Crc = [.. Enumerable.Range(0, 256).Select(i =>
    {
        uint value = (uint)i;
        for (int n = 0; n < 8; n++) value = (value >> 1) ^ ((value & 1) == 0 ? 0 : 0xedb88320u);
        return value;
    })];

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

    public int Material(string name, byte[] color, byte[]? normal, byte[] surface, bool cutout)
    {
        var packed = Texture(surface);
        var m = new JsonObject
        {
            ["name"] = name, ["doubleSided"] = cutout,
            ["pbrMetallicRoughness"] = new JsonObject { ["baseColorTexture"] = Texture(color), ["metallicRoughnessTexture"] = packed }
        };
        if (normal != null) (m["normalTexture"], m["occlusionTexture"]) = (Texture(normal), packed.DeepClone());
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
        // Panes and flames are drawn by the game. Each separate flame leaves its place.
        var flames = new List<Vector3>();
        foreach (var (material, (vertices, _)) in parts.ToArray())
        {
            var m = doc["materials"]![material]!;
            if ((string?)m["alphaMode"] != "BLEND") continue;
            parts.Remove(material);
            if (!((string)m["name"]!).Contains("flame", StringComparison.Ordinal)) continue;
            var left = vertices.Select(v => v.Position).ToList();
            while (left.Count > 0)
            {
                var near = left.Where(p => Vector2.Distance(new(p.X, p.Z), new(left[0].X, left[0].Z)) < .03f).ToArray();
                flames.Add(new(near.Average(p => p.X), near.Min(p => p.Y), near.Average(p => p.Z)));
                left.RemoveAll(near.Contains);
            }
        }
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
            bool cutout = File.Exists(Path.Combine(folder, "alpha.png")) && (string?)m["alphaMode"] == "MASK" && name != "bottle";
            byte[] color;
            if (cutout)
            {
                string uri = (string)doc["images"]![(int)doc["textures"]![(int)pbr["baseColorTexture"]!["index"]!]!["source"]!]!["uri"]!;
                var (picture, mask) = (Read(Path.Combine(folder, uri)), Mask(Path.Combine(folder, "alpha.png")));
                for (int i = 0; i < mask.Pixels.Length; i += 4) picture.Pixels[i + 3] = mask.Pixels[i];
                color = Png(picture, size);
            }
            else if (pbr["baseColorTexture"] == null)
            {
                // Glass and wine come as a plain color.
                var flat = Enumerable.Range(0, 256).Select(i => i % 4 == 3 ? (byte)255 : (byte)(255 * MathF.Pow((float?)pbr["baseColorFactor"]?[i % 4] ?? .02f, 1 / 2.2f))).ToArray();
                color = Png(new(8, 8, flat), 8);
            }
            else color = Picture(pbr["baseColorTexture"], 1, size);
            var source = new Mesh([.. vertices], [.. indices]);
            int target = Math.Max(1, (int)((long)triangles * (indices.Count / 3) / total));
            var kept = target < indices.Count / 3 ? MeshReducer.Simplify(source, target) : source;
            kept = Geometry.RemoveDegenerateTriangles(kept);
            Console.WriteLine($"{name}: {indices.Count / 3} to {kept.IndexCount / 3} triangles, {kept.Vertices.Select(v => v.Position).Aggregate(Vector3.Min):F3} {kept.Vertices.Select(v => v.Position).Aggregate(Vector3.Max):F3}");
            made.Add((kept, Material(name + (made.Count == 0 ? "" : "-" + made.Count), color, Picture(m["normalTexture"], .5f, size), Picture(pbr["metallicRoughnessTexture"], 1, size / 2), cutout)));
        }
        Add(name, made);
        var all = made.SelectMany(p => p.Item1.Vertices).Select(v => v.Position).ToArray();
        Facts[name] = (all.Aggregate(Vector3.Min), all.Aggregate(Vector3.Max), [.. flames]);
    }

    public void Save(string path)
    {
        while (_blob.Length % 4 != 0) _blob.WriteByte(0);
        var doc = new JsonObject
        {
            ["asset"] = new JsonObject { ["version"] = "2.0", ["generator"] = "Mantis Madness camp forge" }, ["scene"] = 0,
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
