using System.Buffers.Binary;
using System.Numerics;
using System.Text.Json;

namespace Mantis.Rendering;

public sealed partial class SplatSource
{
    private const string Extension = "KHR_gaussian_splatting";

    /// <summary>
    /// Read every primitive with KHR_gaussian_splatting from a .glb or .gltf file, placed by its nodes. Meshes in the
    /// same file are skipped. The caller owns the stream.
    /// </summary>
    /// <param name="open">Opens a buffer file that a .gltf names. Its paths come from the file, so check them.</param>
    public static SplatSource ReadGltf(Stream stream, Func<string, Stream>? open = null)
    {
        ArgumentNullException.ThrowIfNull(stream);
        try
        {
            var (json, chunk) = Container(stream);
            using var document = JsonDocument.Parse(json, new JsonDocumentOptions { AllowDuplicateProperties = false });
            return new Gltf(document.RootElement, chunk, open).Read();
        }
        catch (Exception e) when (e is JsonException or InvalidOperationException or KeyNotFoundException or IndexOutOfRangeException
            or FormatException or OverflowException or EndOfStreamException or ArgumentException)
        {
            throw new InvalidDataException($"Invalid glTF splats. {e.Message}", e);
        }
    }

    private static (byte[] Json, byte[]? Chunk) Container(Stream stream)
    {
        var head = new byte[20];
        int got = stream.ReadAtLeast(head, 20, throwOnEndOfStream: false);
        if (got < 20 || BinaryPrimitives.ReadUInt32LittleEndian(head) != 0x46546c67)
        {
            using var text = new MemoryStream();
            text.Write(head, 0, got);
            stream.CopyTo(text);
            return (text.ToArray(), null);
        }
        int size = BinaryPrimitives.ReadInt32LittleEndian(head.AsSpan(12));
        if (BinaryPrimitives.ReadUInt32LittleEndian(head.AsSpan(4)) != 2 || BinaryPrimitives.ReadUInt32LittleEndian(head.AsSpan(16)) != 0x4e4f534a ||
            size is <= 0 or > 64 * 1024 * 1024) throw new InvalidDataException("Expected a binary glTF 2.0 file.");
        var json = Exactly(stream, size);
        int next = stream.ReadAtLeast(head.AsSpan(0, 8), 8, throwOnEndOfStream: false);
        if (next == 0) return (json, null);
        size = BinaryPrimitives.ReadInt32LittleEndian(head);
        if (next < 8 || size < 0 || BinaryPrimitives.ReadUInt32LittleEndian(head.AsSpan(4)) != 0x004e4942) throw new InvalidDataException("Expected an embedded binary buffer.");
        return (json, Exactly(stream, size));
    }

    // Grow with what arrives, so that a damaged length cannot claim memory.
    private static byte[] Exactly(Stream stream, int size)
    {
        var data = new byte[Math.Min(size, 1 << 20)];
        for (int at = 0; ;)
        {
            stream.ReadExactly(data, at, data.Length - at);
            if (data.Length == size) return data;
            at = data.Length;
            Array.Resize(ref data, (int)Math.Min(size, 2L * data.Length));
        }
    }

    private sealed class Gltf(JsonElement root, byte[]? chunk, Func<string, Stream>? open)
    {
        private readonly Dictionary<int, byte[]> _buffers = [];
        private readonly List<SplatSource> _parts = [];
        private readonly HashSet<int> _visited = [];

        public SplatSource Read()
        {
            if (root.GetProperty("asset").GetProperty("version").GetString() != "2.0") throw new InvalidDataException("Expected glTF 2.0.");
            if (root.TryGetProperty("extensionsRequired", out var required))
                foreach (var name in required.EnumerateArray())
                    if (name.GetString() is { } text && text.StartsWith(Extension + "_", StringComparison.Ordinal))
                        throw new InvalidDataException($"The file needs '{text}', which Mantis does not read. Export it without compression.");
            if (root.TryGetProperty("nodes", out var nodes))
            {
                IEnumerable<int> top;
                if (root.TryGetProperty("scenes", out var scenes))
                    top = scenes[root.TryGetProperty("scene", out var chosen) ? chosen.GetInt32() : 0].TryGetProperty("nodes", out var list)
                        ? list.EnumerateArray().Select(static n => n.GetInt32()) : [];
                else
                {
                    var children = nodes.EnumerateArray().Where(static n => n.TryGetProperty("children", out _))
                        .SelectMany(static n => n.GetProperty("children").EnumerateArray()).Select(static n => n.GetInt32()).ToHashSet();
                    top = Enumerable.Range(0, nodes.GetArrayLength()).Where(i => !children.Contains(i));
                }
                var waiting = new Stack<(int Node, Matrix4x4 Parent)>(top.Reverse().Select(static n => (n, Matrix4x4.Identity)));
                while (waiting.TryPop(out var next))
                {
                    if (!_visited.Add(next.Node)) throw new InvalidDataException($"Node {next.Node} has two parents.");
                    var node = nodes[next.Node];
                    var world = Local(node) * next.Parent;
                    if (node.TryGetProperty("mesh", out var mesh)) Mesh(root.GetProperty("meshes")[mesh.GetInt32()], world);
                    if (node.TryGetProperty("children", out var below))
                        foreach (var child in below.EnumerateArray().Reverse()) waiting.Push((child.GetInt32(), world));
                }
            }
            if (_parts.Count == 0) throw new InvalidDataException($"The file has no primitive with {Extension}.");
            return Checked(Joined(_parts));
        }

        private static Matrix4x4 Local(JsonElement node)
        {
            float[] Values(JsonElement list) => [.. list.EnumerateArray().Select(static v => v.GetSingle())];
            if (node.TryGetProperty("matrix", out var matrix))
            {
                // Reading the column-major array as rows transposes it for System.Numerics.
                var m = Values(matrix);
                return new(m[0], m[1], m[2], m[3], m[4], m[5], m[6], m[7], m[8], m[9], m[10], m[11], m[12], m[13], m[14], m[15]);
            }
            var local = Matrix4x4.Identity;
            if (node.TryGetProperty("scale", out var scale)) { var v = Values(scale); local = Matrix4x4.CreateScale(v[0], v[1], v[2]); }
            if (node.TryGetProperty("rotation", out var turn))
            {
                var q = Values(turn);
                local *= Matrix4x4.CreateFromQuaternion(Quaternion.Normalize(new(q[0], q[1], q[2], q[3])));
            }
            if (node.TryGetProperty("translation", out var move)) { var v = Values(move); local.Translation = new(v[0], v[1], v[2]); }
            return local;
        }

        private void Mesh(JsonElement mesh, in Matrix4x4 world)
        {
            foreach (var primitive in mesh.GetProperty("primitives").EnumerateArray())
            {
                if (!primitive.TryGetProperty("extensions", out var extensions) || !extensions.TryGetProperty(Extension, out var splats)) continue;
                if (!primitive.TryGetProperty("mode", out var mode) || mode.GetInt32() != 0) throw new InvalidDataException("Expected splats to be points.");
                if (splats.TryGetProperty("extensions", out var inner))
                    foreach (var name in inner.EnumerateObject())
                        if (name.Name.StartsWith(Extension + "_compression", StringComparison.Ordinal))
                            throw new InvalidDataException($"The file uses '{name.Name}', which Mantis does not read. Export it without compression.");
                string Text(string name, string fallback) => splats.TryGetProperty(name, out var value) ? value.GetString() ?? fallback : fallback;
                if (Text("kernel", "") is not "ellipse" and var kernel) throw new InvalidDataException($"Unknown splat kernel '{kernel}'.");
                if (Text("projection", "perspective") is not "perspective" and var projection) throw new InvalidDataException($"Unknown splat projection '{projection}'.");
                if (Text("sortingMethod", "cameraDistance") is not "cameraDistance" and var sorting) throw new InvalidDataException($"Unknown splat sorting '{sorting}'.");
                bool linear = Text("colorSpace", "") switch
                {
                    "srgb_rec709_display" => false, "lin_rec709_display" => true,
                    var other => throw new InvalidDataException($"Unknown splat color space '{other}'.")
                };
                var attributes = primitive.GetProperty("attributes");
                float[] Get(string name, int width) => Accessor(attributes.GetProperty(name).GetInt32(), width);
                Vector3[] Vectors(string name) => System.Runtime.InteropServices.MemoryMarshal.Cast<float, Vector3>(Get(name, 3)).ToArray();
                string Coefficient(int l, int n) => $"{Extension}:SH_DEGREE_{l}_COEF_{n}";
                var positions = Vectors("POSITION");
                int count = positions.Length, degree = 0;
                while (degree < 3 && attributes.TryGetProperty(Coefficient(degree + 1, 0), out _)) degree++;
                int each = SplatHarmonics.Count(degree);
                var harmonics = new Vector3[checked(count * each)];
                for (int l = 1, k = 0; l <= degree; l++)
                    for (int n = 0; n < 2 * l + 1; n++, k++)
                    {
                        var values = Vectors(Coefficient(l, n));
                        if (values.Length != count) throw new InvalidDataException("Splat attributes differ in length.");
                        for (int i = 0; i < count; i++) harmonics[i * each + k] = values[i];
                    }
                var rotations = System.Runtime.InteropServices.MemoryMarshal.Cast<float, Quaternion>(Get(Extension + ":ROTATION", 4)).ToArray();
                for (int i = 0; i < rotations.Length; i++)
                    rotations[i] = rotations[i].LengthSquared() > 1e-12f ? Quaternion.Normalize(rotations[i]) : Quaternion.Identity;
                var part = new SplatSource(positions, rotations, Vectors(Extension + ":SCALE"), Get(Extension + ":OPACITY", 1),
                    Array.ConvertAll(Vectors(Coefficient(0, 0)), static c => new Vector3(.5f) + SplatHarmonics.Zero * c), harmonics) { Linear = linear };
                _parts.Add(part.Transformed(world));
            }
        }

        private float[] Accessor(int index, int width)
        {
            var accessor = root.GetProperty("accessors")[index];
            if (accessor.GetProperty("type").GetString() != width switch { 1 => "SCALAR", 3 => "VEC3", _ => "VEC4" })
                throw new InvalidDataException($"Expected {width} components in accessor {index}.");
            if (accessor.TryGetProperty("sparse", out _)) throw new InvalidDataException("Sparse accessors are not supported.");
            int Number(JsonElement from, string name) => from.TryGetProperty(name, out var v) ? v.GetInt32() : 0;
            int count = accessor.GetProperty("count").GetInt32(), type = accessor.GetProperty("componentType").GetInt32();
            if (count is < 1 or > Limit) throw new InvalidDataException($"Expected 1 to {Limit} splats.");
            bool unit = accessor.TryGetProperty("normalized", out var normalized) && normalized.GetBoolean();
            int size = type switch { 5120 or 5121 => 1, 5122 or 5123 => 2, 5126 => 4, _ => throw new InvalidDataException($"Unknown component type {type}.") };
            var view = root.GetProperty("bufferViews")[accessor.GetProperty("bufferView").GetInt32()];
            int stride = Number(view, "byteStride") is > 0 and var s ? s : size * width;
            var data = Buffer(view.GetProperty("buffer").GetInt32()).AsSpan(Number(view, "byteOffset"), view.GetProperty("byteLength").GetInt32())[Number(accessor, "byteOffset")..];
            if ((count - 1L) * stride + size * width > data.Length) throw new InvalidDataException($"Accessor {index} leaves its buffer.");
            var result = new float[checked(count * width)];
            for (int i = 0; i < count; i++)
                for (int c = 0; c < width; c++)
                {
                    var at = data[(i * stride + c * size)..];
                    result[i * width + c] = type switch
                    {
                        5120 => unit ? MathF.Max((sbyte)at[0] / 127f, -1) : (sbyte)at[0],
                        5121 => unit ? at[0] / 255f : at[0],
                        5122 => BinaryPrimitives.ReadInt16LittleEndian(at) is var v && unit ? MathF.Max(v / 32767f, -1) : v,
                        5123 => BinaryPrimitives.ReadUInt16LittleEndian(at) is var v && unit ? v / 65535f : v,
                        _ => BinaryPrimitives.ReadSingleLittleEndian(at)
                    };
                }
            return result;
        }

        private byte[] Buffer(int index)
        {
            if (_buffers.TryGetValue(index, out var known)) return known;
            var buffer = root.GetProperty("buffers")[index];
            byte[] data;
            if (!buffer.TryGetProperty("uri", out var uri))
                data = index == 0 && chunk is not null ? chunk : throw new InvalidDataException($"Buffer {index} has no data.");
            else if (uri.GetString() is { } text && text.StartsWith("data:", StringComparison.Ordinal))
                data = Convert.FromBase64String(text[(text.IndexOf(',') + 1)..]);
            else
            {
                if (open is null) throw new InvalidDataException("The splats are in a separate file. Use a .glb instead.");
                using var stream = open(Uri.UnescapeDataString(uri.GetString()!));
                using var copy = new MemoryStream();
                stream.CopyTo(copy);
                data = copy.ToArray();
            }
            return _buffers[index] = data;
        }
    }
}
