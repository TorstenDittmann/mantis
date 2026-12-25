using System.Numerics;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.Json.Nodes;

/// <summary>One mesh of a head: points, colors, joints and the shapes it can take.</summary>
sealed class Part
{
    public string Name = "";
    public Vector3[] At = [], Normal = [];
    public Vector2[] Uv = [];
    public Vector4[] Paint = [], Weight = [];
    public int[] Joint = [], Index = [];
    public List<(string Name, Vector3[] By)> Shapes = [];
}

/// <summary>Reads the few glTF features that Blender writes for a head, and writes a rig again.</summary>
static class Model
{
    public static (Dictionary<string, Part> Parts, (string Name, Vector3 At)[] Joints) Read(string path)
    {
        byte[] file = File.ReadAllBytes(path);
        int length = BitConverter.ToInt32(file, 12), start = 28 + length;
        var doc = JsonNode.Parse(Encoding.UTF8.GetString(file, 20, length))!;
        float[] Numbers(int accessor)
        {
            var a = doc["accessors"]![accessor]!;
            int wide = (string)a["type"]! switch { "SCALAR" => 1, "VEC2" => 2, "VEC3" => 3, "VEC4" => 4, "MAT4" => 16, var t => throw new InvalidDataException(t) };
            var result = new float[(int)a["count"]! * wide];
            bool normalized = (bool?)a["normalized"] ?? false;
            if (a["bufferView"] is { } view) Raw((int)view, (int?)a["byteOffset"] ?? 0, (int)a["componentType"]!, result, wide, normalized);
            if (a["sparse"] is { } sparse)
            {
                int count = (int)sparse["count"]!;
                float[] places = new float[count], values = new float[count * wide];
                Raw((int)sparse["indices"]!["bufferView"]!, (int?)sparse["indices"]!["byteOffset"] ?? 0, (int)sparse["indices"]!["componentType"]!, places, 1, false);
                Raw((int)sparse["values"]!["bufferView"]!, (int?)sparse["values"]!["byteOffset"] ?? 0, (int)a["componentType"]!, values, wide, normalized);
                for (int i = 0; i < count; i++) values.AsSpan(i * wide, wide).CopyTo(result.AsSpan((int)places[i] * wide));
            }
            return result;
        }
        void Raw(int view, int offset, int type, float[] to, int wide, bool normalized)
        {
            var v = doc["bufferViews"]![view]!;
            int size = type switch { 5120 or 5121 => 1, 5122 or 5123 => 2, _ => 4 }, at = start + ((int?)v["byteOffset"] ?? 0) + offset, stride = (int?)v["byteStride"] ?? size * wide;
            for (int i = 0; i < to.Length; i++)
            {
                int p = at + i / wide * stride + i % wide * size;
                to[i] = type switch
                {
                    5121 => normalized ? file[p] / 255f : file[p], 5123 => normalized ? BitConverter.ToUInt16(file, p) / 65535f : BitConverter.ToUInt16(file, p),
                    5125 => BitConverter.ToUInt32(file, p), 5126 => BitConverter.ToSingle(file, p), _ => throw new InvalidDataException($"component {type}")
                };
            }
        }
        static T[] As<T>(float[] x) where T : unmanaged => MemoryMarshal.Cast<float, T>(x).ToArray();

        var nodes = doc["nodes"]!.AsArray();
        var skin = doc["skins"]![0]!;
        var binds = As<Matrix4x4>(Numbers((int)skin["inverseBindMatrices"]!));
        var joints = skin["joints"]!.AsArray().Select((j, i) =>
        {
            Matrix4x4.Invert(binds[i], out var place);
            return ((string)nodes[(int)j!]!["name"]!, place.Translation);
        }).ToArray();
        var parts = new Dictionary<string, Part>();
        foreach (var node in nodes)
        {
            if (node!["mesh"] is not { } index) continue;
            var mesh = doc["meshes"]![(int)index]!;
            var primitive = mesh["primitives"]![0]!;
            var a = primitive["attributes"]!;
            var part = new Part
            {
                Name = ((string)node["name"]!).Split('.')[0], At = As<Vector3>(Numbers((int)a["POSITION"]!)), Normal = As<Vector3>(Numbers((int)a["NORMAL"]!)),
                Uv = As<Vector2>(Numbers((int)a["TEXCOORD_0"]!)), Joint = [.. Numbers((int)a["JOINTS_0"]!).Select(j => (int)j)], Weight = As<Vector4>(Numbers((int)a["WEIGHTS_0"]!)),
                Index = [.. Numbers((int)primitive["indices"]!).Select(i => (int)i)]
            };
            part.Paint = a["COLOR_0"] is { } color ? As<Vector4>(Numbers((int)color)) : [.. Enumerable.Repeat(Vector4.One, part.At.Length)];
            if (primitive["targets"] is JsonArray targets)
                for (int t = 0; t < targets.Count; t++) part.Shapes.Add(((string)mesh["extras"]!["targetNames"]![t]!, As<Vector3>(Numbers((int)targets[t]!["POSITION"]!))));
            parts[part.Name] = part;
        }
        return (parts, joints);
    }

    public static void Write(string path, (string Name, int Parent, Vector3 At)[] joints, IEnumerable<Part> parts)
    {
        using var binary = new MemoryStream();
        JsonArray views = [], accessors = [], meshes = [], nodes = [];
        int View<T>(T[] data) where T : unmanaged
        {
            int from = (int)binary.Position;
            binary.Write(MemoryMarshal.AsBytes(data.AsSpan()));
            views.Add(new JsonObject { ["buffer"] = 0, ["byteOffset"] = from, ["byteLength"] = (int)binary.Position - from });
            while (binary.Position % 4 != 0) binary.WriteByte(0);
            return views.Count - 1;
        }
        JsonArray Json(Vector3 v) => [v.X, v.Y, v.Z];
        int Store<T>(T[] data, int component, string type, int count, bool normalized = false) where T : unmanaged
        {
            var a = new JsonObject { ["bufferView"] = View(data), ["componentType"] = component, ["count"] = count, ["type"] = type };
            if (normalized) a["normalized"] = true;
            if (data is Vector3[] v) (a["min"], a["max"]) = (Json(v.Aggregate(Vector3.Min)), Json(v.Aggregate(Vector3.Max)));
            accessors.Add(a);
            return accessors.Count - 1;
        }
        // Only the points that a shape moves.
        int Few(Vector3[] by)
        {
            by = Even(by, 65536);
            int[] moved = [.. Enumerable.Range(0, by.Length).Where(i => by[i].LengthSquared() > 1e-9f)];
            if (moved.Length == 0) moved = [0];
            var values = moved.Select(i => by[i]).ToArray();
            accessors.Add(new JsonObject
            {
                ["componentType"] = 5126, ["count"] = by.Length, ["type"] = "VEC3",
                ["min"] = Json(values.Aggregate(Vector3.Zero, Vector3.Min)), ["max"] = Json(values.Aggregate(Vector3.Zero, Vector3.Max)),
                ["sparse"] = new JsonObject
                {
                    ["count"] = moved.Length, ["indices"] = new JsonObject { ["bufferView"] = View(moved.Select(i => (ushort)i).ToArray()), ["componentType"] = 5123 },
                    ["values"] = new JsonObject { ["bufferView"] = View(values) }
                }
            });
            return accessors.Count - 1;
        }
        for (int j = 0; j < joints.Length; j++)
        {
            var t = joints[j].At - (joints[j].Parent < 0 ? default : joints[joints[j].Parent].At);
            var node = new JsonObject { ["name"] = joints[j].Name, ["translation"] = Json(t) };
            JsonNode[] children = [.. Enumerable.Range(0, joints.Length).Where(k => joints[k].Parent == j).Select(k => (JsonNode)k)];
            if (children.Length > 0) node["children"] = new JsonArray(children);
            nodes.Add(node);
        }
        int inverse = Store(joints.Select(j => Matrix4x4.CreateTranslation(-j.At)).ToArray(), 5126, "MAT4", joints.Length);
        foreach (var p in parts)
        {
            int n = p.At.Length;
            if (n > 65535) throw new InvalidOperationException($"{p.Name} has {n} points");
            var primitive = new JsonObject
            {
                ["attributes"] = new JsonObject
                {
                    ["POSITION"] = Store(Even(p.At, 65536), 5126, "VEC3", n), ["NORMAL"] = Store(Even(p.Normal, 512), 5126, "VEC3", n),
                    ["COLOR_0"] = Store(p.Paint.SelectMany(c => new[] { Short(c.X), Short(c.Y), Short(c.Z), Short(c.W) }).ToArray(), 5123, "VEC4", n, true),
                    ["TEXCOORD_0"] = Store(p.Uv, 5126, "VEC2", n), ["JOINTS_0"] = Store(p.Joint.Select(j => (byte)j).ToArray(), 5121, "VEC4", n), ["WEIGHTS_0"] = Store(p.Weight, 5126, "VEC4", n)
                },
                ["indices"] = Store(p.Index.Select(i => (ushort)i).ToArray(), 5123, "SCALAR", p.Index.Length)
            };
            var mesh = new JsonObject { ["name"] = p.Name, ["primitives"] = new JsonArray(primitive) };
            if (p.Shapes.Count > 0)
            {
                primitive["targets"] = new JsonArray([.. p.Shapes.Select(s => (JsonNode)new JsonObject { ["POSITION"] = Few(s.By) })]);
                mesh["extras"] = new JsonObject { ["targetNames"] = new JsonArray([.. p.Shapes.Select(s => (JsonNode)s.Name)]) };
            }
            meshes.Add(mesh);
            nodes.Add(new JsonObject { ["name"] = p.Name, ["mesh"] = meshes.Count - 1, ["skin"] = 0 });
            Console.WriteLine($"  {p.Name}: {n} points, {p.Index.Length / 3} triangles, {p.Shapes.Count} shapes");
        }
        var doc = new JsonObject
        {
            ["asset"] = new JsonObject { ["version"] = "2.0", ["generator"] = "Footlight sitter" }, ["scene"] = 0,
            ["scenes"] = new JsonArray(new JsonObject { ["nodes"] = new JsonArray([0, .. Enumerable.Range(joints.Length, meshes.Count).Select(i => (JsonNode)i)]) }),
            ["nodes"] = nodes, ["meshes"] = meshes, ["accessors"] = accessors, ["bufferViews"] = views, ["buffers"] = new JsonArray(new JsonObject { ["byteLength"] = (int)binary.Length }),
            ["skins"] = new JsonArray(new JsonObject { ["joints"] = new JsonArray([.. Enumerable.Range(0, joints.Length).Select(i => (JsonNode)i)]), ["inverseBindMatrices"] = inverse })
        };
        byte[] json = Encoding.UTF8.GetBytes(doc.ToJsonString());
        int padded = (json.Length + 3) & ~3;
        using var file = new BinaryWriter(File.Create(path));
        foreach (uint word in (ReadOnlySpan<uint>)[0x46546C67, 2, (uint)(28 + padded + binary.Length), (uint)padded, 0x4E4F534A]) file.Write(word);
        file.Write(json);
        for (int i = json.Length; i < padded; i++) file.Write((byte)' ');
        file.Write((uint)binary.Length);
        file.Write(0x004E4942u);
        file.Write(binary.ToArray());
        Console.WriteLine($"{Path.GetFileName(path)}: {file.BaseStream.Length / 1024} KB");
    }

    private static ushort Short(float x) => (ushort)MathF.Round(65535 * Math.Clamp(x, 0, 1));
    // Numbers with short tails pack to half the size.
    private static Vector3[] Even(Vector3[] v, float steps) => [.. v.Select(p => new Vector3(MathF.Round(p.X * steps), MathF.Round(p.Y * steps), MathF.Round(p.Z * steps)) / steps)];
}
