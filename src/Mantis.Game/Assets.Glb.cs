using System.Buffers.Binary;
using System.Numerics;
using System.Text.Json;
using Mantis.Core;
using Mantis.Rendering;

namespace Mantis.Game;

public sealed partial class Assets
{
    // One JSON chunk and one embedded BIN chunk. The same parser runs on desktop and WASM.
    private static Mesh ReadGlb(Stream stream) => ReadContainer(stream, static glb => glb.Flatten());

    /// <summary>
    /// Read a skinned model with its skeleton and clips from a self-contained GLB 2.0 stream, like an entry in the
    /// manifest's rigs section. Embedded PNG textures stay on the parts' meshes. Any other texture is left out
    /// and named in <see cref="SkinnedModel.Diagnostics"/>. The caller owns the stream.
    /// </summary>
    public static SkinnedModel ReadRig(Stream glb) => ReadRig(glb, materials: false);

    /// <summary>
    /// Read a rig as <see cref="ReadRig(Stream)"/> does. With materials, a part without textures keeps the factors of its
    /// glTF material and its linear vertex colors too, like <c>"materials": true</c> in the manifest. Lit scenes need that.
    /// </summary>
    public static SkinnedModel ReadRig(Stream glb, bool materials)
    {
        ArgumentNullException.ThrowIfNull(glb);
        return ReadRig(glb, new SceneBudget(), materials);
    }

    // Charge the images of every rig in a manifest to one budget.
    private static SkinnedModel ReadRig(Stream glb, SceneBudget budget, bool materials) =>
        ReadContainer(glb, file => file.Skin(budget, materials));

    private static T ReadContainer<T>(Stream stream, Func<Glb, T> import)
    {
        try
        {
            using var reader = new BinaryReader(stream, System.Text.Encoding.UTF8, leaveOpen: true);
            if (reader.ReadUInt32() != 0x46546c67 || reader.ReadUInt32() != 2)
                throw new InvalidDataException("Expected a binary glTF 2.0 file.");
            int length = reader.ReadInt32();
            int jsonSize = reader.ReadInt32();
            if (length is < 28 or > 128 * 1024 * 1024 || jsonSize is <= 0 or > 8 * 1024 * 1024 ||
                jsonSize > length - 28 || jsonSize % 4 != 0 || reader.ReadUInt32() != 0x4e4f534a)
                throw new InvalidDataException("Invalid GLB length or JSON chunk.");
            using var doc = JsonDocument.Parse(reader.ReadBytes(jsonSize), new JsonDocumentOptions { AllowDuplicateProperties = false });
            int size = reader.ReadInt32();
            if (size != length - jsonSize - 28 || size % 4 != 0 || reader.ReadUInt32() != 0x004e4942)
                throw new InvalidDataException("Expected a single embedded GLB binary buffer.");
            var data = reader.ReadBytes(size);
            if (data.Length != size || stream.ReadByte() != -1)
                throw new InvalidDataException("GLB file length differs from header.");
            return import(new Glb(doc.RootElement, data));
        }
        catch (Exception e) when (e is JsonException or InvalidOperationException or KeyNotFoundException
            or IndexOutOfRangeException or FormatException or OverflowException or EndOfStreamException or ArgumentException)
        {
            throw new InvalidDataException($"Invalid GLB data. {e.Message}");
        }
    }

    // Prefab files use the same transform convention as glTF nodes.
    private static float[] Values(JsonElement value, int count)
    {
        if (value.ValueKind != JsonValueKind.Array || value.GetArrayLength() != count)
            throw new InvalidDataException($"Expected a vector of {count} numbers.");
        var result = new float[count];
        int i = 0;
        foreach (var item in value.EnumerateArray())
        {
            if (item.ValueKind != JsonValueKind.Number || !item.TryGetSingle(out float v) || !float.IsFinite(v))
                throw new InvalidDataException("Expected a finite number.");
            result[i++] = v;
        }
        return result;
    }

    private static Matrix4x4 Local(JsonElement node)
    {
        // Reading glTF's column-major array as rows transposes it for System.Numerics.
        if (node.TryGetProperty("matrix", out var matrix))
        {
            var m = Values(matrix, 16);
            if (m[3] != 0 || m[7] != 0 || m[11] != 0 || m[15] != 1)
                throw new InvalidDataException("Expected an affine node transform.");
            return new Matrix4x4(m[0], m[1], m[2], 0, m[4], m[5], m[6], 0,
                m[8], m[9], m[10], 0, m[12], m[13], m[14], 1);
        }
        var local = Matrix4x4.Identity;
        if (node.TryGetProperty("scale", out var scale))
        {
            var v = Values(scale, 3);
            local = Matrix4x4.CreateScale(v[0], v[1], v[2]);
        }
        if (node.TryGetProperty("rotation", out var rotation))
        {
            var q = Values(rotation, 4);
            var orientation = new Quaternion(q[0], q[1], q[2], q[3]);
            if (MathF.Abs(orientation.LengthSquared() - 1) > .001f)
                throw new InvalidDataException("Expected a unit quaternion in node.");
            local *= Matrix4x4.CreateFromQuaternion(Quaternion.Normalize(orientation));
        }
        if (node.TryGetProperty("translation", out var translation))
        {
            var v = Values(translation, 3);
            local.Translation = new(v[0], v[1], v[2]);
        }
        return local;
    }

    private sealed partial class Glb(JsonElement root, byte[] data)
    {
        private readonly List<Vertex> _vertices = [];
        private readonly List<uint> _indices = [];
        private readonly HashSet<int> _visited = [];
        private readonly JsonElement[] _nodes = Table(root, "nodes");
        private readonly JsonElement[] _meshes = Table(root, "meshes");
        private readonly JsonElement[] _views = Table(root, "bufferViews");
        private readonly JsonElement[] _accessors = Table(root, "accessors");
        private readonly JsonElement[] _materials = Table(root, "materials");
        private int _bufferSize;
        // A rig leaves out textures it cannot read. A static mesh never has any.
        private bool _skipTextures;

        private static JsonElement[] Table(JsonElement obj, string name)
        {
            if (!obj.TryGetProperty(name, out var items)) return [];
            if (items.GetArrayLength() > 65536) throw new InvalidDataException($"Too many GLB {name}.");
            return items.EnumerateArray().ToArray();
        }

        private static int Number(JsonElement obj, string key, int fallback = 0) =>
            obj.TryGetProperty(key, out var value) ? value.GetInt32() : fallback;

        private JsonElement Scene(bool skinned, bool textured = false)
        {
            if (root.GetProperty("asset").GetProperty("version").GetString() != "2.0")
                throw new InvalidDataException("Expected glTF 2.0 metadata.");
            foreach (string name in new[] { "textures", "images", "skins", "animations", "extensionsRequired" })
            {
                if (skinned && name is "skins" or "animations") continue;
                if (textured && name is "textures" or "images") continue;
                if (root.TryGetProperty(name, out var items) && items.GetArrayLength() != 0)
                    throw new InvalidDataException($"This GLB format cannot contain {name}.");
            }
            var buffers = root.GetProperty("buffers");
            if (buffers.GetArrayLength() != 1 || buffers[0].TryGetProperty("uri", out _))
                throw new InvalidDataException("External GLB buffers are unsupported.");
            _bufferSize = buffers[0].GetProperty("byteLength").GetInt32();
            if (_bufferSize <= 0 || _bufferSize > data.Length || data.Length - _bufferSize > 3)
                throw new InvalidDataException("Invalid GLB buffer length.");
            foreach (var view in _views)
                if ((skinned || !textured) && view.TryGetProperty("extensions", out _))
                    throw new InvalidDataException("Compressed or extended GLB buffer views are unsupported.");
            return root.GetProperty("scenes")[Number(root, "scene")];
        }

        public Mesh Flatten()
        {
            var scene = Scene(skinned: false);
            foreach (var child in scene.GetProperty("nodes").EnumerateArray())
                Visit(child.GetInt32(), Matrix4x4.Identity, 0);
            if (_indices.Count == 0)
                throw new InvalidDataException("The default GLB scene contains no triangles.");
            return new Mesh(_vertices.ToArray(), _indices.ToArray());
        }

        private void Visit(int index, Matrix4x4 parent, int depth)
        {
            if (depth >= 64 || !_visited.Add(index))
                throw new InvalidDataException("GLB nodes form a cycle, repeat, or exceed 64 levels.");
            var node = _nodes[index];
            if (node.TryGetProperty("skin", out _) || node.TryGetProperty("extensions", out _))
                throw new InvalidDataException("Skinned or extended GLB nodes are unsupported.");
            var world = Local(node) * parent;
            if (node.TryGetProperty("mesh", out var mesh))
            {
                if (!Matrix4x4.Invert(world, out var inverse))
                    throw new InvalidDataException("GLB mesh transform is singular.");
                var normal = Matrix4x4.Transpose(inverse);
                foreach (var primitive in _meshes[mesh.GetInt32()].GetProperty("primitives").EnumerateArray())
                    Append(primitive, world, normal, flatIfMissing: true);
            }
            if (node.TryGetProperty("children", out var children))
                foreach (var child in children.EnumerateArray())
                    Visit(child.GetInt32(), world, depth + 1);
        }

        private Vector4 Tint(int index)
        {
            var material = _materials[index];
            if (!_skipTextures && (material.TryGetProperty("normalTexture", out _) || material.TryGetProperty("occlusionTexture", out _) ||
                material.TryGetProperty("emissiveTexture", out _)))
                throw new InvalidDataException("GLB textures are unsupported.");
            if (!material.TryGetProperty("pbrMetallicRoughness", out var pbr)) return Vector4.One;
            if (!_skipTextures && (pbr.TryGetProperty("baseColorTexture", out _) || pbr.TryGetProperty("metallicRoughnessTexture", out _)))
                throw new InvalidDataException("GLB textures are unsupported.");
            if (!pbr.TryGetProperty("baseColorFactor", out var factor)) return Vector4.One;
            var c = Values(factor, 4);
            return new(c[0], c[1], c[2], c[3]);
        }

        private void Append(JsonElement primitive, Matrix4x4 world, Matrix4x4 normals,
            List<SkinWeights>? weights = null, int paletteSize = 0, Slot? mapped = null, List<Vector2>? secondary = null,
            ShapeReader? shapes = null, bool flatIfMissing = false)
        {
            var attributes = primitive.GetProperty("attributes");
            if (Number(primitive, "mode", 4) != 4 || primitive.TryGetProperty("extensions", out _))
                throw new InvalidDataException("Expected uncompressed GLB triangles.");
            if (shapes == null && primitive.TryGetProperty("targets", out var targets) && targets.GetArrayLength() != 0)
                throw new InvalidDataException("Use rigs for a model with morph targets.");
            foreach (var attribute in attributes.EnumerateObject())
            {
                if (!attribute.Name.StartsWith("JOINTS_", StringComparison.Ordinal) &&
                    !attribute.Name.StartsWith("WEIGHTS_", StringComparison.Ordinal)) continue;
                if (weights == null || attribute.Name is not ("JOINTS_0" or "WEIGHTS_0"))
                    throw new InvalidDataException("Use rigs for a skinned model with up to four weights per vertex.");
            }
            var position = Accessor(attributes.GetProperty("POSITION"), "POSITION");
            Channel Optional(string field) => attributes.TryGetProperty(field, out var index)
                ? Accessor(index, field, position.Count) : default;
            if (shapes != null) AppendShapes(primitive, position.Count, shapes);
            var normal = Optional("NORMAL");
            var uv = Optional("TEXCOORD_0");
            var color = Optional("COLOR_0");
            var joints = Optional("JOINTS_0");
            var influence = Optional("WEIGHTS_0");
            if (weights != null && (joints.Count == 0 || influence.Count == 0))
                throw new InvalidDataException("Each skinned primitive requires JOINTS_0 and WEIGHTS_0.");
            var uv1 = mapped != null ? Optional("TEXCOORD_1") : default;
            for (int i = 0; i < 5; i++)
                if (mapped?.Maps[i] is { } map && (map.TexCoord == 0 ? uv : uv1).Count == 0)
                    throw new InvalidDataException($"Missing TEXCOORD_{map.TexCoord} for the texture of material '{mapped.Name}'.");
            // A mapped mesh keeps its factors in Mesh.Material. Any other bakes the base color into its vertices.
            var tint = mapped == null && primitive.TryGetProperty("material", out var m) ? Tint(m.GetInt32()) : Vector4.One;
            var indices = primitive.TryGetProperty("indices", out var ix) ? Accessor(ix, "indices") : default;
            int count = indices.Count == 0 ? position.Count : indices.Count;
            int start = _vertices.Count;
            if (count % 3 != 0 || count > 3_000_000 - _indices.Count || position.Count > 1_000_000 - start)
                throw new InvalidDataException("Invalid or excessive GLB triangle count.");
            for (int i = 0; i < position.Count; i++)
            {
                if (weights != null) weights.Add(Weights(joints, influence, paletteSize, i));
                var point = PortableMath.Transform(position.Vector(i), world);
                Finite(point.LengthSquared());
                var n = normal.Count == 0 ? Vector3.Zero : Unit(PortableMath.TransformNormal(normal.Vector(i), normals));
                var tex = uv.Count == 0 ? Vector2.Zero : new Vector2(uv.Float(i, 0), uv.Float(i, 1));
                var c = tint;
                if (color.Count != 0)
                    c *= new Vector4(color.Vector(i), color.Dimensions == 4 ? color.Float(i, 3) : 1);
                if (mapped == null) c = new(Srgb(c.X), Srgb(c.Y), Srgb(c.Z), c.W);
                else if (!UnitColor(c)) throw new InvalidDataException("Expected linear COLOR_0 values in [0,1].");
                _vertices.Add(new Vertex(point, n, c, tex));
                secondary?.Add(uv1.Count == 0 ? default : new(uv1.Float(i, 0), uv1.Float(i, 1)));
            }

            int Index(int offset)
            {
                uint n = indices.Count == 0 ? (uint)offset : indices.UInt(offset);
                if (n >= position.Count) throw new InvalidDataException("GLB triangle index out of bounds.");
                return start + (int)n;
            }
            bool mirrored = world.GetDeterminant() < 0;
            Dictionary<(int Index, Vector3 Normal), int>? splits = null;
            for (int i = 0; i < count; i += 3)
            {
                int a = Index(i), b = Index(i + 1), c = Index(i + 2);
                if (mirrored) (b, c) = (c, b);
                if (normal.Count == 0)
                {
                    var face = Vector3.Cross(_vertices[b].Position - _vertices[a].Position,
                        _vertices[c].Position - _vertices[a].Position);
                    if (flatIfMissing)
                    {
                        // As in the scene loader, missing glTF normals mean flat faces. Split only hard edges.
                        var n = Unit(face);
                        (a, b, c) = (Corner(a, n), Corner(b, n), Corner(c, n));
                    }
                    else
                    {
                        // A rig keeps its vertex numbering for weights and morph targets.
                        void Accumulate(int id) => _vertices[id] = _vertices[id] with { Normal = _vertices[id].Normal + face };
                        Accumulate(a);
                        Accumulate(b);
                        Accumulate(c);
                    }
                }
                _indices.Add((uint)a);
                _indices.Add((uint)b);
                _indices.Add((uint)c);
            }
            if (normal.Count == 0 && !flatIfMissing)
                for (int i = start; i < _vertices.Count; i++)
                    _vertices[i] = _vertices[i] with { Normal = Unit(_vertices[i].Normal) };

            int Corner(int index, Vector3 n)
            {
                var vertex = _vertices[index];
                if (vertex.Normal == n) return index;
                if (vertex.Normal == default)
                {
                    _vertices[index] = vertex with { Normal = n };
                    return index;
                }
                splits ??= [];
                if (splits.TryGetValue((index, n), out int copy)) return copy;
                if (_vertices.Count >= 1_000_000) throw new InvalidDataException("Too many GLB vertices after flat shading.");
                splits.Add((index, n), copy = _vertices.Count);
                _vertices.Add(vertex with { Normal = n });
                return copy;
            }
        }

        private static Vector3 Unit(Vector3 v) => Finite(v.LengthSquared()) == 0 ? Vector3.Zero : Vector3.Normalize(v);
        private static float Finite(float f) => float.IsFinite(f) ? f : throw new InvalidDataException("Non-finite GLB value.");
        private static float Srgb(float c) => c == 1 ? 1 : c <= .0031308f ? 12.92f * c : 1.055f * MathF.Pow(c, 1 / 2.4f) - .055f;

        private Channel Accessor(JsonElement index, string field, int expected = 0)
        {
            var accessor = _accessors[index.GetInt32()];
            if (accessor.TryGetProperty("sparse", out _)) throw new InvalidDataException("Sparse GLB accessors are unsupported.");
            int count = accessor.GetProperty("count").GetInt32();
            int type = accessor.GetProperty("componentType").GetInt32();
            bool normalized = accessor.TryGetProperty("normalized", out var norm) && norm.GetBoolean();
            int dimensions = accessor.GetProperty("type").GetString() switch
            {
                "SCALAR" => 1, "VEC2" => 2, "VEC3" => 3, "VEC4" => 4, "MAT4" => 16, _ => 0
            };
            bool floats = type == 5126 && !normalized;
            bool valid = field switch
            {
                "inverseBindMatrices" => dimensions == 16 && floats,
                "JOINTS_0" => dimensions == 4 && !normalized && type is 5121 or 5123,
                "WEIGHTS_0" => dimensions == 4 && (floats || normalized && type is 5121 or 5123),
                "time" => dimensions == 1 && floats,
                "rotation" => dimensions == 4 && (floats || normalized && type is 5120 or 5121 or 5122 or 5123),
                "weights" => dimensions == 1 && (floats || normalized && type is 5120 or 5121 or 5122 or 5123),
                "indices" => dimensions == 1 && !normalized && type is 5121 or 5123 or 5125,
                "COLOR_0" => dimensions is 3 or 4 && (floats || normalized && type is 5121 or 5123),
                "TEXCOORD_0" or "TEXCOORD_1" => dimensions == 2 && (floats || normalized && type is 5121 or 5123),
                "TANGENT" => dimensions == 4 && floats,
                _ => dimensions == 3 && floats
            };
            if (!valid || count <= 0 || expected != 0 && count != expected)
                throw new InvalidDataException($"Invalid GLB {field} format or count.");

            return Range(accessor.GetProperty("bufferView"), Number(accessor, "byteOffset"), count, type, dimensions, field);
        }

        private Channel Range(JsonElement index, int offset, int count, int type, int dimensions, string field)
        {
            var view = _views[index.GetInt32()];
            int component = type is 5120 or 5121 ? 1 : type is 5122 or 5123 ? 2 : 4;
            int size = dimensions * component;
            int stride = Number(view, "byteStride", size);
            int baseOffset = Number(view, "byteOffset");
            int length = view.GetProperty("byteLength").GetInt32();
            if (view.GetProperty("buffer").GetInt32() != 0 || stride < size || stride > 252 || stride % component != 0 ||
                baseOffset < 0 || offset < 0 || length <= 0 || baseOffset > _bufferSize - length ||
                baseOffset % component != 0 || offset % component != 0 ||
                view.TryGetProperty("byteStride", out _) && (stride < 4 || stride % 4 != 0) ||
                offset + (long)(count - 1) * stride + size > length)
                throw new InvalidDataException($"GLB {field} buffer range is invalid.");
            return new Channel(data, baseOffset + offset, count, stride, component, dimensions, type is 5120 or 5122);
        }

        private readonly record struct Channel(byte[] Data, int Offset, int Count, int Stride, int Size, int Dimensions, bool Signed)
        {
            public uint UInt(int i, int component = 0)
            {
                var b = Data.AsSpan(Offset + i * Stride + component * Size);
                return Size switch { 1 => b[0], 2 => BinaryPrimitives.ReadUInt16LittleEndian(b), _ => BinaryPrimitives.ReadUInt32LittleEndian(b) };
            }

            public float Float(int i, int component)
            {
                var b = Data.AsSpan(Offset + i * Stride + component * Size);
                return Size switch
                {
                    1 when Signed => MathF.Max(-1, unchecked((sbyte)b[0]) / 127f),
                    2 when Signed => MathF.Max(-1, BinaryPrimitives.ReadInt16LittleEndian(b) / 32767f),
                    1 => b[0] / 255f,
                    2 => BinaryPrimitives.ReadUInt16LittleEndian(b) / 65535f,
                    _ => Finite(BinaryPrimitives.ReadSingleLittleEndian(b))
                };
            }

            public Vector3 Vector(int i) => new(Float(i, 0), Float(i, 1), Float(i, 2));
        }
    }
}
