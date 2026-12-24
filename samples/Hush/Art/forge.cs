// Pack the scanned furniture and surfaces of Hush. All sources are CC0, see ASSETS.md.
// Usage, from the repository root.
//   dotnet run samples/Hush/Art/forge.cs -- SOURCES samples/Hush/Art
// needs ffmpeg. Missing sources are downloaded from Poly Haven into SOURCES first.
//   dotnet run samples/Hush/Art/forge.cs -- samples/Hush/Art
// packs the surfaces of an existing Art folder for `mantis prepare`, which is all a checkout needs. It runs without ffmpeg.
#:project ../../../src/Mantis.Game/Mantis.Game.csproj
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
if (args.Length != 2) throw new ArgumentException("Usage: forge.cs [SOURCES] OUTPUT");
string sources = args[0], output = args[1];

// The name in the game, the model, the triangles to keep, the size of its pictures and the nodes to take, or all.
(string Name, string Model, int Triangles, int Size, string[]? Nodes)[] props =
[
    // Light.
    ("chandelier", "Chandelier_03", 26000, 1024, null), ("lamp", "vintage_oil_lamp", 7200, 1024, null), ("lantern", "wooden_lantern_01", 8300, 1024, null),
    ("candelabra", "brass_candleholders", 12000, 1024, ["brass_candleholder_03"]), ("candles", "brass_candleholders", 9000, 1024, ["brass_candleholder_02"]), ("candlestick", "brass_candleholders", 5000, 1024, ["brass_candleholder_01"]),
    // Large furniture.
    ("bed", "GothicBed_01", 18700, 2048, null), ("cabinet", "GothicCabinet_01", 12100, 2048, null), ("commode", "GothicCommode_01", 12000, 1024, null), ("console", "ClassicConsole_01", 12000, 1024, null),
    ("nightstand", "ClassicNightstand_01", 9000, 1024, null), ("wardrobe", "vintage_cabinet_01", 30000, 1024, null), ("armchair", "ArmChair_01", 12000, 1024, null), ("greenchair", "GreenChair_01", 12000, 1024, null),
    ("sofa", "sofa_03", 16000, 1024, null), ("settee", "Sofa_01", 14000, 1024, null), ("chesterfield", "sofa_02", 14000, 1024, null), ("rocker", "Rockingchair_01", 12000, 1024, null), ("throne", "gallinera_chair", 12000, 1024, null),
    ("chest", "gallinera_table", 14000, 1024, null), ("gothictable", "gothic_coffee_table", 14000, 1024, null), ("roundtable", "round_wooden_table_01", 7000, 1024, null), ("sidetable", "side_table_tall_01", 5000, 1024, null),
    ("table", "WoodenTable_01", 5000, 1024, null), ("clock", "vintage_grandfather_clock_01", 8500, 1024, null), ("mirror", "ornate_mirror_01", 14000, 1024, null), ("shelves", "wooden_bookshelf_worn", 9000, 1024, null),
    ("screen", "chinese_screen_panels", 9000, 1024, null), ("chinacabinet", "chinese_cabinet", 14000, 1024, null), ("chinacommode", "chinese_commode", 12000, 1024, null), ("treasure", "treasure_chest", 9000, 1024, null),
    ("ironbed", "old_bed_frame", 12000, 1024, null), ("daybed", "vintage_day_bed", 14000, 1024, null), ("spinning", "spinning_wheel_01", 14000, 1024, null), ("stove", "barrel_stove", 9000, 1024, null), ("heater", "scandinavian_masonry_heater", 9000, 1024, null),
    ("dresser", "painted_wooden_cabinet", 9000, 1024, null), ("worktable", "wooden_table_02", 3000, 1024, null), ("stool", "wooden_stool_01", 7000, 512, null), ("nurserychair", "painted_wooden_chair_01", 6000, 512, null), ("nurserytable", "painted_wooden_nightstand", 5000, 512, null),
    ("rack", "painted_wooden_shelves", 600, 1024, null), ("drawers", "vintage_wooden_drawer_01", 5300, 1024, null), ("barrel", "wine_barrel_01", 6000, 1024, null), ("crate", "wooden_crate_01", 6600, 1024, null), ("basket", "wicker_basket_01", 9000, 512, null), ("broom", "wooden_broom", 9000, 512, ["wooden_broom_handle", "wooden_broom"]),
    // On the walls.
    ("landscape", "fancy_picture_frame_01", 940, 1024, null), ("village", "fancy_picture_frame_02", 6000, 1024, null), ("oval", "hanging_picture_frame_03", 5000, 1024, null), ("bull", "bull_head", 12000, 1024, null), ("lion", "lion_head", 14000, 1024, null), ("shield", "kite_shield", 5000, 1024, null), ("sword", "antique_estoc", 5000, 1024, null),
    // On tables and floors.
    ("bust", "marble_bust_01", 16000, 1024, null), ("saint", "gothic_statue", 18000, 1024, null), ("horse", "horse_statue_01", 14000, 1024, null), ("mantelclock", "mantel_clock_01", 6000, 1024, null), ("encyclopedia", "book_encyclopedia_set_01", 12000, 1024, null), ("teaset", "tea_set_01", 16000, 1024, null), ("chess", "chess_set", 26000, 1024, null),
    ("elephant", "carved_wooden_elephant", 9000, 512, null), ("suitcases", "vintage_suitcase", 9000, 1024, null), ("plant", "potted_plant_01", 14000, 1024, null), ("pan", "brass_pan_01", 5000, 512, null),
    // What the hands take and throw.
    ("vase", "antique_ceramic_vase_01", 5000, 1024, null), ("whitevase", "ceramic_vase_01", 3000, 512, null), ("urn", "brass_vase_03", 6000, 1024, null), ("pot", "brass_pot_01", 4000, 512, null), ("jug", "jug_01", 6000, 1024, null),
    ("goblet", "brass_goblets", 3200, 1024, ["brass_goblet_01"]), ("bottle", "wine_bottles_01", 7000, 256, ["wine_bottles_01_burgundy"]), ("book", "book_encyclopedia_set_01", 3000, 1024, ["book_encyclopedia_set_01_book14"]), ("cup", "tea_set_01", 3500, 512, ["tea_set_01_cup_small_01"]),
];
// The name in the game, the texture, how much of its own hue stays, contrast, mean brightness and size. A fabric's pattern becomes the damask of a wallpaper.
(string Name, string Texture, float Hue, float Contrast, float Mean, int Size)[] surfaces =
[
    ("damask", "floral_jacquard", 0, 1, 150, 1024), ("quatrefoil", "quatrefoil_jacquard_fabric", 0, 1, 150, 1024), ("plaster", "damaged_plaster", .6f, 1, 186, 1024), ("ceiling", "white_plaster_02", .5f, 1, 186, 1024),
    ("walnut", "wood_table_worn", .3f, 1.1f, 180, 1024), ("oak", "rough_wood", .35f, 1.1f, 180, 1024), ("parquet", "herringbone_parquet", .7f, 1.1f, 150, 2048), ("boards", "old_wooden_floor_02", .7f, 1.1f, 140, 2048),
    ("tiles", "floor_tiles_06", .6f, 1.2f, 140, 2048), ("marble", "marble_01", .3f, 1, 180, 1024), ("velvet", "velour_velvet", 0, 1, 180, 1024), ("carpet", "dirty_carpet", 0, 1, 170, 1024), ("rust", "rust_coarse_01", 1, 1, 128, 1024), ("soil", "forest_ground_04", 1, 1, 120, 1024),
];

using var web = new HttpClient();
web.DefaultRequestHeaders.UserAgent.ParseAdd("asset-fetch/1.0");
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

// What the game needs to know about the models without loading them: their size, and where their flames burn.
var table = new StringBuilder("""
    using System.Collections.Frozen;
    using System.Numerics;

    namespace MantisProject;

    /// <summary>The size of every scanned model and the places of its flames. Written by Art/forge.cs.</summary>
    internal readonly record struct Model(Vector3 Min, Vector3 Max, params Vector3[] Flames)
    {
        public static readonly FrozenDictionary<string, Model> All = new Dictionary<string, Model>
        {

    """);
foreach (var (name, facts) in Glb.Facts.OrderBy(f => f.Key, StringComparer.Ordinal))
{
    static string V(Vector3 v) => FormattableString.Invariant($"new({v.X:0.###}f, {v.Y:0.###}f, {v.Z:0.###}f)");
    table.Append($"        [\"{name}\"] = new({V(facts.Min)}, {V(facts.Max)}{(facts.Flames.Length == 0 ? "" : $", [{string.Join(", ", facts.Flames.Select(V))}]")}),\n");
}
table.Append("    }.ToFrozenDictionary();\n}\n");
File.WriteAllText(Path.Combine(output, "../Models.cs"), table.ToString());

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
            ["asset"] = new JsonObject { ["version"] = "2.0", ["generator"] = "Mantis Hush forge" }, ["scene"] = 0,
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
