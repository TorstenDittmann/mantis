using System.Numerics;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.Json.Nodes;
using static System.MathF;

/// <summary>One surface of a body on its way to the game: points, the bones that carry them, and the shapes it can take.</summary>
sealed class Part(string name, Hide hide)
{
    public string Name => name; public Hide Hide => hide;
    /// <summary>Four numbers for the surface function, from 0 to 1.</summary>
    public Vector4[] Paint = [.. Enumerable.Repeat(Vector4.One, hide.At.Length)];
    public (int, int, int, int)[] Joint = new (int, int, int, int)[hide.At.Length]; public Vector4[] Weight = [.. Enumerable.Repeat(Vector4.UnitX, hide.At.Length)];
    public List<(string Name, Vector3[] By)> Shapes = [];
    public Part On(int bone) { Array.Fill(Joint, (bone, bone, bone, bone)); return this; }
}

/// <summary>Writes parts as one skinned model.</summary>
static class Glb
{
    public static void Write(string path, (string Name, int Parent, Vector3 At)[] joints, IEnumerable<Part> parts)
    {
        using var binary = new MemoryStream(); var views = new JsonArray(); var accessors = new JsonArray(); var meshes = new JsonArray(); var nodes = new JsonArray(); int triangles = 0;
        int Store<T>(T[] data, int component, string type, int count, bool normalized = false, bool range = false) where T : unmanaged
        {
            int start = (int)binary.Position; binary.Write(MemoryMarshal.AsBytes(data.AsSpan())); views.Add(new JsonObject { ["buffer"] = 0, ["byteOffset"] = start, ["byteLength"] = (int)binary.Position - start }); while (binary.Position % 4 != 0) binary.WriteByte(0);
            var a = new JsonObject { ["bufferView"] = views.Count - 1, ["componentType"] = component, ["count"] = count, ["type"] = type }; if (normalized) a["normalized"] = true;
            if (range && data is Vector3[] v) { var lo = v.Aggregate(Vector3.Min); var hi = v.Aggregate(Vector3.Max); a["min"] = new JsonArray(lo.X, lo.Y, lo.Z); a["max"] = new JsonArray(hi.X, hi.Y, hi.Z); }
            accessors.Add(a); return accessors.Count - 1;
        }
        // A shape of the face moves few corners, so only those are written.
        int Few(Vector3[] by)
        {
            by = Even(by, 32768);
            var moved = Enumerable.Range(0, by.Length).Where(i => by[i].LengthSquared() > 1.6e-9f).ToArray(); if (moved.Length == 0) moved = [0]; if (moved.Length * 16 > by.Length * 12) return Store(by, 5126, "VEC3", by.Length, false, true);
            int at = Store(moved.Select(i => (uint)i).ToArray(), 5125, "SCALAR", moved.Length), to = Store(moved.Select(i => by[i]).ToArray(), 5126, "VEC3", moved.Length); int indices = (int)accessors[at]!["bufferView"]!, values = (int)accessors[to]!["bufferView"]!; accessors.RemoveAt(to); accessors.RemoveAt(at);
            var lo = moved.Select(i => by[i]).Aggregate(Vector3.Zero, Vector3.Min); var hi = moved.Select(i => by[i]).Aggregate(Vector3.Zero, Vector3.Max);
            accessors.Add(new JsonObject { ["componentType"] = 5126, ["count"] = by.Length, ["type"] = "VEC3", ["min"] = new JsonArray(lo.X, lo.Y, lo.Z), ["max"] = new JsonArray(hi.X, hi.Y, hi.Z), ["sparse"] = new JsonObject { ["count"] = moved.Length, ["indices"] = new JsonObject { ["bufferView"] = indices, ["componentType"] = 5125 }, ["values"] = new JsonObject { ["bufferView"] = values } } }); return accessors.Count - 1;
        }
        for (int j = 0; j < joints.Length; j++)
        {
            var (bone, parent, at) = joints[j]; var t = at - (parent < 0 ? default : joints[parent].At); var node = new JsonObject { ["name"] = bone, ["translation"] = new JsonArray(t.X, t.Y, t.Z) };
            var children = Enumerable.Range(0, joints.Length).Where(k => joints[k].Parent == j).Select(k => (JsonNode)k).ToArray(); if (children.Length > 0) node["children"] = new JsonArray(children); nodes.Add(node);
        }
        int inverse = Store(joints.Select(j => Matrix4x4.CreateTranslation(-j.At)).ToArray(), 5126, "MAT4", joints.Length);
        foreach (var p in parts)
        {
            var h = p.Hide; int n = h.At.Length; triangles += h.Triangles; var paint = new ushort[n * 4]; for (int i = 0; i < n; i++) for (int c = 0; c < 4; c++) { float held = Round(255 * Forms.Clamp01(p.Paint[i][c])) / 255; paint[i * 4 + c] = c < 3 ? Linear(held) : (ushort)Round(65535 * held); }
            var joint = new byte[n * 4]; var weight = new byte[n * 4]; for (int i = 0; i < n; i++) { var (a, b, c, d) = p.Joint[i]; (joint[i * 4], joint[i * 4 + 1], joint[i * 4 + 2], joint[i * 4 + 3]) = ((byte)a, (byte)b, (byte)c, (byte)d); var w = p.Weight[i] * 255; int y = (int)Round(w.Y), z = (int)Round(w.Z), v = (int)Round(w.W); (weight[i * 4], weight[i * 4 + 1], weight[i * 4 + 2], weight[i * 4 + 3]) = ((byte)Math.Clamp(255 - y - z - v, 0, 255), (byte)y, (byte)z, (byte)v); }
            var attributes = new JsonObject
            {
                ["POSITION"] = Store(Even(h.At, 65536), 5126, "VEC3", n, false, true), ["NORMAL"] = Store(Even(h.Normal, 256), 5126, "VEC3", n), 
                ["TEXCOORD_0"] = Store(h.Uv.Length == n ? [.. h.Uv.Select(u => new Vector2(Round(u.X * 8192), Round(u.Y * 8192)) / 8192)] : new Vector2[n], 5126, "VEC2", n), ["JOINTS_0"] = Store(joint, 5121, "VEC4", n), ["WEIGHTS_0"] = Store(weight, 5121, "VEC4", n, true),
            };
            // Rows of points for hair have no colour, and white goes without saying.
            if (p.Paint.Any(c => c != Vector4.One)) attributes["COLOR_0"] = Store(paint, 5123, "VEC4", n, true);
            var primitive = new JsonObject { ["attributes"] = attributes, ["indices"] = n < 65535 ? Store(h.Index.Select(i => (ushort)i).ToArray(), 5123, "SCALAR", h.Index.Length) : Store(h.Index.Select(i => (uint)i).ToArray(), 5125, "SCALAR", h.Index.Length) }; var mesh = new JsonObject { ["name"] = p.Name, ["primitives"] = new JsonArray(primitive) };
            if (p.Shapes.Count > 0) { primitive["targets"] = new JsonArray([.. p.Shapes.Select(s => (JsonNode)new JsonObject { ["POSITION"] = Few(s.By) })]); mesh["extras"] = new JsonObject { ["targetNames"] = new JsonArray([.. p.Shapes.Select(s => (JsonNode)s.Name)]) }; }
            meshes.Add(mesh); nodes.Add(new JsonObject { ["name"] = p.Name, ["mesh"] = meshes.Count - 1, ["skin"] = 0 });
        }
        var document = new JsonObject
        {
            ["asset"] = new JsonObject { ["version"] = "2.0", ["generator"] = "Night Parade folk" }, ["scene"] = 0, ["scenes"] = new JsonArray(new JsonObject { ["nodes"] = new JsonArray([0, .. Enumerable.Range(joints.Length, meshes.Count).Select(i => (JsonNode)i)]) }), ["nodes"] = nodes, ["meshes"] = meshes,
            ["skins"] = new JsonArray(new JsonObject { ["joints"] = new JsonArray([.. Enumerable.Range(0, joints.Length).Select(i => (JsonNode)i)]), ["inverseBindMatrices"] = inverse }), ["accessors"] = accessors, ["bufferViews"] = views, ["buffers"] = new JsonArray(new JsonObject { ["byteLength"] = (int)binary.Length }),
        };
        byte[] json = Encoding.UTF8.GetBytes(document.ToJsonString()); int padded = (json.Length + 3) & ~3; using var file = new BinaryWriter(File.Create(path));
        file.Write(0x46546C67u); file.Write(2u); file.Write((uint)(28 + padded + binary.Length)); file.Write((uint)padded); file.Write(0x4E4F534Au); file.Write(json); for (int i = json.Length; i < padded; i++) file.Write((byte)' ');
        file.Write((uint)binary.Length); file.Write(0x004E4942u); file.Write(binary.ToArray()); Console.WriteLine($"{Path.GetFileName(path)}: {meshes.Count} parts, {triangles / 1000}k triangles, {(28 + padded + binary.Length) / 1024} KB");
    }
    // Sixty steps in a millimetre for places: nobody sees more, and numbers with short tails pack to half the size.
    static Vector3[] Even(Vector3[] v, float steps) => [.. v.Select(p => new Vector3(Round(p.X * steps), Round(p.Y * steps), Round(p.Z * steps)) / steps)];
    // The loader reads vertex colours as linear light and encodes them, so undo that here.
    static ushort Linear(float x) { x = Forms.Clamp01(x); return (ushort)Round(65535 * (x <= .04045f ? x / 12.92f : Pow((x + .055f) / 1.055f, 2.4f))); }
}
