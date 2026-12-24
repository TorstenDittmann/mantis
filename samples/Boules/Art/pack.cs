// Build Assets/terrain.glb from CC0 photographs of Poly Haven, and Assets/garden.glb from props of The Courtyard.
// Usage: dotnet run samples/Boules/Art/pack.cs
#:property PublishAot=false
using System.Buffers.Binary;
using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Text.Json.Nodes;

string art = Path.GetDirectoryName(Here())!, assets = Path.Combine(art, "..", "Assets");
static string Here([CallerFilePath] string path = "") => path;

// One small square per surface. The game takes the pictures and gives them to its own geometry.
using var http = new HttpClient();
http.DefaultRequestHeaders.UserAgent.ParseAdd("asset-fetch/1.0");
Task<byte[]> Fetch(string name, string map) =>
    http.GetByteArrayAsync($"https://dl.polyhaven.org/file/ph-assets/Textures/jpg/1k/{name}/{name}_{map}_1k.jpg");
var ground = new Glb();
var square = new float[] { 0, 0, 0, 1, 0, 0, 1, 0, 1, 0, 0, 1 };
int position = ground.Accessor(square, "VEC3", bounds: true), normal = ground.Accessor([0, 1, 0, 0, 1, 0, 0, 1, 0, 0, 1, 0], "VEC3");
int uv = ground.Accessor([0, 0, 1, 0, 1, 1, 0, 1], "VEC2"), indices = ground.Indices([0, 2, 1, 0, 3, 2]);
foreach (var (name, photo) in new[] { ("gravel", "stadium_limestone_gravel_floor"), ("wall", "yellow_stone_wall"), ("timber", "rough_wood") })
{
    int color = ground.Texture(await Fetch(photo, "diff"), "image/jpeg", name), relief = ground.Texture(await Fetch(photo, "nor_gl"), "image/jpeg", name + "-normal");
    int surface = ground.Texture(await Fetch(photo, "arm"), "image/jpeg", name + "-surface");
    int material = ground.Add("materials", new JsonObject
    {
        ["name"] = name, ["normalTexture"] = Index(relief), ["occlusionTexture"] = Index(surface),
        ["pbrMetallicRoughness"] = new JsonObject { ["baseColorTexture"] = Index(color), ["metallicRoughnessTexture"] = Index(surface), ["metallicFactor"] = 0 }
    });
    int mesh = ground.Add("meshes", new JsonObject
    {
        ["name"] = name, ["primitives"] = new JsonArray(new JsonObject
        {
            ["attributes"] = new JsonObject { ["POSITION"] = position, ["NORMAL"] = normal, ["TEXCOORD_0"] = uv }, ["indices"] = indices, ["material"] = material
        })
    });
    ground.Add("nodes", new JsonObject { ["name"] = name, ["mesh"] = mesh });
}
ground.Save(Path.Combine(assets, "terrain.glb"));

// The Courtyard's scans are already reduced. Copy a few whole nodes with everything they use.
var source = Source.Read(Path.Combine(art, "..", "..", "Courtyard", "Assets", "scenery.glb"));
var garden = new Glb();
foreach (string name in new[] { "olive", "geranium", "arum", "fern", "jug", "chest", "can", "barrel" }) source.Copy(name, garden);
garden.Save(Path.Combine(assets, "garden.glb"));

static JsonObject Index(int i) => new() { ["index"] = i };

internal sealed class Glb
{
    private readonly MemoryStream _data = new();
    private readonly JsonObject _json = new() { ["asset"] = new JsonObject { ["version"] = "2.0", ["generator"] = "pack.cs" }, ["scene"] = 0 };

    public int Add(string list, JsonObject item)
    {
        if (_json[list] is not JsonArray items) _json[list] = items = [];
        items.Add((JsonNode)item);
        return items.Count - 1;
    }

    public int View(ReadOnlySpan<byte> bytes)
    {
        while (_data.Length % 4 != 0) _data.WriteByte(0);
        int at = (int)_data.Length;
        _data.Write(bytes);
        return Add("bufferViews", new() { ["buffer"] = 0, ["byteOffset"] = at, ["byteLength"] = bytes.Length });
    }

    public int Accessor(float[] values, string type, bool bounds = false)
    {
        var bytes = new byte[values.Length * 4];
        for (int i = 0; i < values.Length; i++) BinaryPrimitives.WriteSingleLittleEndian(bytes.AsSpan(i * 4), values[i]);
        int size = type == "VEC3" ? 3 : 2;
        var accessor = new JsonObject { ["bufferView"] = View(bytes), ["componentType"] = 5126, ["count"] = values.Length / size, ["type"] = type };
        if (bounds)
        {
            JsonArray Each(Func<IEnumerable<float>, float> pick) =>
                new([.. Enumerable.Range(0, size).Select(k => (JsonNode)pick(values.Where((_, i) => i % size == k)))]);
            (accessor["min"], accessor["max"]) = (Each(v => v.Min()), Each(v => v.Max()));
        }
        return Add("accessors", accessor);
    }

    public int Indices(ushort[] values)
    {
        var bytes = new byte[values.Length * 2];
        for (int i = 0; i < values.Length; i++) BinaryPrimitives.WriteUInt16LittleEndian(bytes.AsSpan(i * 2), values[i]);
        return Add("accessors", new() { ["bufferView"] = View(bytes), ["componentType"] = 5123, ["count"] = values.Length, ["type"] = "SCALAR" });
    }

    public int Texture(ReadOnlySpan<byte> picture, string type, string? name)
    {
        if (_json["samplers"] == null)
            Add("samplers", new() { ["magFilter"] = 9729, ["minFilter"] = 9987, ["wrapS"] = 10497, ["wrapT"] = 10497 });
        int image = Add("images", new() { ["bufferView"] = View(picture), ["mimeType"] = type, ["name"] = name });
        return Add("textures", new() { ["source"] = image, ["sampler"] = 0 });
    }

    public void Save(string path)
    {
        _json["scenes"] = new JsonArray(new JsonObject { ["nodes"] = new JsonArray([.. Enumerable.Range(0, _json["nodes"]!.AsArray().Count).Select(i => (JsonNode)i)]) });
        while (_data.Length % 4 != 0) _data.WriteByte(0);
        _json["buffers"] = new JsonArray(new JsonObject { ["byteLength"] = _data.Length });
        var json = JsonSerializer.SerializeToUtf8Bytes<JsonNode>(_json).ToList();
        while (json.Count % 4 != 0) json.Add((byte)' ');
        using var file = new BinaryWriter(File.Create(path));
        file.Write("glTF"u8);
        file.Write(2);
        file.Write(12 + 8 + json.Count + 8 + (int)_data.Length);
        file.Write(json.Count);
        file.Write("JSON"u8);
        file.Write(json.ToArray());
        file.Write((int)_data.Length);
        file.Write("BIN\0"u8);
        file.Write(_data.ToArray());
        Console.WriteLine($"{Path.GetFileName(path)}: {file.BaseStream.Length:N0} bytes");
    }
}

internal sealed class Source(JsonNode json, byte[] data)
{
    private readonly Dictionary<(string, int), int> _copied = [];

    public static Source Read(string path)
    {
        var bytes = File.ReadAllBytes(path);
        int size = BinaryPrimitives.ReadInt32LittleEndian(bytes.AsSpan(12));
        return new(JsonNode.Parse(bytes.AsSpan(20, size))!, bytes[(20 + size + 8)..]);
    }

    private ReadOnlySpan<byte> View(int index)
    {
        var view = json["bufferViews"]![index]!;
        return data.AsSpan((int)view["byteOffset"]!, (int)view["byteLength"]!);
    }

    private int Once(string list, int index, Func<JsonObject, int> copy)
    {
        if (!_copied.TryGetValue((list, index), out int at)) _copied[(list, index)] = at = copy(json[list]![index]!.DeepClone().AsObject());
        return at;
    }

    public void Copy(string name, Glb target)
    {
        int Accessor(int index) => Once("accessors", index, accessor =>
        {
            accessor["bufferView"] = target.View(View((int)accessor["bufferView"]!));
            return target.Add("accessors", accessor);
        });
        void Textures(JsonNode node)
        {
            foreach (var (key, value) in node.AsObject().ToArray())
                if (key.EndsWith("Texture", StringComparison.Ordinal))
                    value!["index"] = Once("textures", (int)value["index"]!, texture =>
                    {
                        var image = json["images"]![(int)texture["source"]!]!;
                        return target.Texture(View((int)image["bufferView"]!), (string)image["mimeType"]!, (string?)image["name"]);
                    });
                else if (value is JsonObject) Textures(value);
        }
        var node = json["nodes"]!.AsArray().Single(n => (string?)n!["name"] == name)!.DeepClone().AsObject();
        node["mesh"] = Once("meshes", (int)node["mesh"]!, mesh =>
        {
            foreach (var part in mesh["primitives"]!.AsArray())
            {
                foreach (var (key, value) in part!["attributes"]!.AsObject().ToArray()) part["attributes"]![key] = Accessor((int)value!);
                part["indices"] = Accessor((int)part["indices"]!);
                part["material"] = Once("materials", (int)part["material"]!, material => { Textures(material); return target.Add("materials", material); });
            }
            return target.Add("meshes", mesh);
        });
        target.Add("nodes", node);
    }
}
