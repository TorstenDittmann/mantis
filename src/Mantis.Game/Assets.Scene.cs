using System.Buffers.Binary;
using System.Numerics;
using System.Text.Json;
using Mantis.Rendering;

namespace Mantis.Game;

public sealed partial class Assets
{
    /// <summary>Read the default static PBR scene from a self-contained GLB 2.0 stream. The caller owns the stream.</summary>
    public static ModelScene ReadScene(Stream glb)
    {
        ArgumentNullException.ThrowIfNull(glb);
        return ReadScene(glb, new SceneBudget());
    }

    /// <summary>
    /// Read a prepared scene whose images are Mantis textures stored beside the GLB.
    /// The caller owns the GLB stream. The loader disposes streams returned by openSibling.
    /// </summary>
    public static ModelScene ReadScene(Stream glb, Func<string, Stream?> openSibling)
    {
        ArgumentNullException.ThrowIfNull(glb);
        ArgumentNullException.ThrowIfNull(openSibling);
        return ReadScene(glb, new SceneBudget { Open = openSibling });
    }

    // Charge once per distinct scene file, including every referenced slot.
    private static ModelScene ReadScene(Stream glb, SceneBudget budget) =>
        ReadContainer(glb, file => file.ImportScene(budget));

    private sealed class SceneBudget
    {
        public int Vertices = 1_000_000, Indices = 3_000_000;
        public int Nodes = 65536, Draws = 65536;
        public int EncodedBytes = 128 * 1024 * 1024, PixelBytes = 128 * 1024 * 1024;
        public long TextureBytes = 2L << 30;
        internal (int, int, int, int, int, int, long) Limits
        {
            get => (Vertices, Indices, Nodes, Draws, EncodedBytes, PixelBytes, TextureBytes);
            set => (Vertices, Indices, Nodes, Draws, EncodedBytes, PixelBytes, TextureBytes) = value;
        }
        /// <summary>Resolves prepared texture names relative to the GLB. Null for self-contained scenes.</summary>
        public Func<string, Stream?>? Open;
        /// <summary>Reads a part of a prepared texture later. Null keeps every texture whole.</summary>
        public Func<string, ReadPart>? Part;
        /// <summary>By name and span, because a scene that streams a texture and one that does not cannot share it.</summary>
        public readonly Dictionary<(string Name, float Span), (Atlas Image, TextureInfo Info)> Textures = [];
        public readonly List<(string Name, float Span)> Used = [];
    }

    internal static bool PreparedImageName(string name) =>
        name.Length == 69 && name.EndsWith(".mtex", StringComparison.Ordinal) && name[..64].All(char.IsAsciiHexDigitLower);

    // Names come from the GLB, so accept only the content-addressed form that preparation writes.
    private static Atlas ReadPreparedImage(string uri, float span, SceneBudget budget)
    {
        if (budget.Open == null)
            throw new InvalidDataException("Load prepared textures through the asset manifest or a sibling resolver.");
        if (!PreparedImageName(uri))
            throw new InvalidDataException($"Invalid prepared texture name '{uri}'.");
        if (budget.Part == null) span = 0;
        if (!budget.Used.Contains((uri, span))) budget.Used.Add((uri, span));
        if (budget.Textures.TryGetValue((uri, span), out var cached)) return cached.Image;
        using var stream = budget.Open(uri) ?? throw new InvalidDataException($"Missing prepared texture '{uri}'.");
        // The preview of a web export gets its sharper levels from the page. See StreamedImage.
        bool streams = span > 0 && stream is not AssetStream { Preview: true };
        var texture = PreparedTexture.Load(stream, streams ? 2L << 30 : budget.TextureBytes);
        var atlas = streams ? texture.Stream(budget.Part!(uri), span, name: uri) : new Atlas(texture);
        budget.TextureBytes -= atlas.Prepared!.Chains.Sum(c => (long)c.Bytes);
        budget.Textures.Add((uri, span), (atlas, TextureInfo.From(uri, texture)));
        AssetStream.Loaded(stream, atlas);
        return atlas;
    }

    private static Atlas ReadSceneImage(byte[] data, int offset, int length, string mimeType, SceneBudget budget)
    {
        var bytes = data.AsSpan(offset, length);
        if (mimeType == "image/jpeg")
            return Jpeg.Read(bytes, 4096, size =>
            {
                if ((budget.PixelBytes -= size) < 0) throw new InvalidDataException("Decoded glTF images exceed 128 MiB.");
            });
        if (bytes.Length < 24)
            throw new InvalidDataException("Run mantis prepare to normalize this glTF image to RGB or RGBA PNG.");
        int width = BinaryPrimitives.ReadInt32BigEndian(bytes[16..]);
        int height = BinaryPrimitives.ReadInt32BigEndian(bytes[20..]);
        if (width is < 1 or > 4096 || height is < 1 or > 4096)
            throw new InvalidDataException("Expected glTF PNG dimensions from 1 to 4096.");
        if ((budget.PixelBytes -= width * height * 4) < 0)
            throw new InvalidDataException("Decoded glTF images exceed 128 MiB.");
        using var stream = new MemoryStream(data, offset, UnpaddedPng(bytes), writable: false);
        try { return ReadPng(stream); }
        catch (InvalidDataException e)
        {
            throw new InvalidDataException($"{e.Message} Use mantis prepare for other PNG encodings.");
        }
    }

    private sealed partial class Glb
    {
        public ModelScene ImportScene(SceneBudget budget)
        {
            if ((budget.Nodes -= _nodes.Length) < 0)
                throw new InvalidDataException("More than 65536 glTF scene nodes.");
            if (root.GetProperty("asset").TryGetProperty("minVersion", out var version) && version.GetString() != "2.0")
                throw new InvalidDataException("Unsupported glTF minVersion. Expected 2.0.");
            if (root.TryGetProperty("extensionsRequired", out var required) && required.GetArrayLength() > 0)
                throw new InvalidDataException($"Unsupported required glTF extension '{required[0].GetString()}'.");
            var scene = Scene(skinned: false, textured: true);
            string[] diagnostics = ExtensionDiagnostics();
            var slots = SceneMaterials(budget);
            var nodes = new ModelNode[_nodes.Length];
            var parents = new int[nodes.Length];
            Array.Fill(parents, -1);
            for (int i = 0; i < nodes.Length; i++)
            {
                var source = _nodes[i];
                if (source.TryGetProperty("skin", out _) || source.TryGetProperty("weights", out _))
                    throw new InvalidDataException($"Skinned or morphing glTF node {i} is unsupported in static scenes.");
                if (source.TryGetProperty("matrix", out _) && (source.TryGetProperty("scale", out _) ||
                    source.TryGetProperty("translation", out _) || source.TryGetProperty("rotation", out _)))
                    throw new InvalidDataException($"glTF node {i} cannot combine a matrix with TRS components.");

                var children = Table(source, "children").Select(c => c.GetInt32()).ToArray();
                foreach (int child in children)
                {
                    if ((uint)child >= nodes.Length || parents[child] != -1)
                        throw new InvalidDataException($"Invalid or repeated glTF child {child} on node {i}.");
                    parents[child] = i;
                }
                int mesh = OptionalIndex(source, "mesh", _meshes.Length);
                nodes[i] = new(i, Name(source, $"node-{i}"), -1, Array.AsReadOnly(children),
                    mesh, Local(source), default, false);
            }

            var order = new List<int>();
            foreach (var entry in scene.GetProperty("nodes").EnumerateArray())
            {
                int index = entry.GetInt32();
                if ((uint)index >= nodes.Length || parents[index] >= 0)
                    throw new InvalidDataException($"Invalid glTF scene root {index}. Check for a hierarchy cycle.");
                VisitNode(index, true, 0);
            }
            // Preserve source indices, even for nodes belonging to other scenes.
            for (int i = 0; i < nodes.Length; i++)
                if (parents[i] == -1 && !_visited.Contains(i)) VisitNode(i, false, 0);
            if (_visited.Count != nodes.Length) throw new InvalidDataException("glTF node hierarchy contains a cycle.");

            var meshes = new ModelPrimitive[_meshes.Length][];
            var draws = new List<ModelPrimitive>();
            foreach (int index in order)
            {
                int mesh = nodes[index].MeshIndex;
                if (mesh < 0) continue;
                var primitives = meshes[mesh] ??= SceneMesh(mesh, slots, budget);
                if ((budget.Draws -= primitives.Length) < 0)
                    throw new InvalidDataException("More than 65536 glTF primitive instances.");
                foreach (var primitive in primitives) draws.Add(primitive with { NodeIndex = index });
            }
            if (draws.Count == 0) throw new InvalidDataException("No triangles in the default glTF scene.");
            return new ModelScene(Name(scene, $"scene-{Number(root, "scene")}"), nodes, draws.ToArray(),
                order.ToArray(), diagnostics);

            void VisitNode(int index, bool active, int depth)
            {
                if (depth >= 64 || !_visited.Add(index))
                    throw new InvalidDataException($"glTF node {index} repeats or exceeds 64 hierarchy levels.");
                var node = nodes[index];
                int parent = parents[index];
                var world = parent < 0 ? node.Local : node.Local * nodes[parent].World;
                if (!ModelScene.Valid(world))
                    throw new InvalidDataException($"Invalid or singular glTF transform on node {index} '{node.Name}'.");
                nodes[index] = node with { Parent = parent, World = world, Active = active };
                if (active) order.Add(index);
                foreach (int child in node.Children) VisitNode(child, active, depth + 1);
            }
        }

        // Material extensions read by SceneSlot. Their textures and volume attenuation are not used.
        private static readonly string[] SupportedExtensions =
            ["KHR_materials_clearcoat", "KHR_materials_ior", "KHR_materials_transmission", "KHR_materials_volume"];

        private string[] ExtensionDiagnostics()
        {
            var names = new SortedSet<string>(StringComparer.Ordinal);
            foreach (var extension in Table(root, "extensionsUsed"))
                Add(extension.GetString());
            Scan(root);
            names.ExceptWith(SupportedExtensions);
            return names.Select(name => $"Ignored optional glTF extension '{name}'. Using core properties.").ToArray();

            void Add(string? name)
            {
                if (string.IsNullOrWhiteSpace(name) || name.Length > 256 || (names.Add(name) && names.Count > 256))
                    throw new InvalidDataException("Invalid or excessive glTF extension declarations.");
            }

            void Scan(JsonElement value)
            {
                if (value.ValueKind == JsonValueKind.Array)
                    foreach (var item in value.EnumerateArray()) Scan(item);
                if (value.ValueKind != JsonValueKind.Object) return;
                foreach (var field in value.EnumerateObject())
                    if (field.NameEquals("extensions"))
                    {
                        foreach (var extension in field.Value.EnumerateObject()) Add(extension.Name);
                    }
                    else if (!field.NameEquals("extras")) Scan(field.Value);
            }
        }

        private static int OptionalIndex(JsonElement source, string property, int length)
        {
            if (!source.TryGetProperty(property, out var value)) return -1;
            int index = value.GetInt32();
            if ((uint)index >= length) throw new InvalidDataException($"Invalid glTF {property} index {index}.");
            return index;
        }

        private ModelPrimitive[] SceneMesh(int meshIndex, Slot[] slots, SceneBudget budget)
        {
            var mesh = _meshes[meshIndex];
            if (mesh.TryGetProperty("weights", out _))
                throw new InvalidDataException($"Unsupported glTF morph weights on mesh {meshIndex}.");
            string name = Name(mesh, $"mesh-{meshIndex}");
            var primitives = Table(mesh, "primitives");
            if (primitives.Length == 0) throw new InvalidDataException($"Empty glTF mesh '{name}'.");
            var result = new ModelPrimitive[primitives.Length];
            for (int i = 0; i < primitives.Length; i++)
            {
                var primitive = primitives[i];
                int material = OptionalIndex(primitive, "material", slots.Length);
                var slot = material < 0 ? Slot.Default : slots[material];
                try
                {
                    var geometry = ScenePrimitive(primitive, slot, budget);
                    result[i] = new(-1, meshIndex, i, name, material, slot.Name, geometry);
                }
                catch (InvalidDataException e)
                {
                    throw new InvalidDataException($"glTF mesh '{name}', primitive {i}, material '{slot.Name}'. {e.Message}");
                }
            }
            return result;
        }

        private Mesh ScenePrimitive(JsonElement primitive, Slot slot, SceneBudget budget)
        {
            if (Number(primitive, "mode", 4) != 4 || primitive.TryGetProperty("targets", out _))
                throw new InvalidDataException("Expected glTF triangles without morph targets.");
            var attributes = primitive.GetProperty("attributes");
            foreach (var attr in attributes.EnumerateObject())
                if (attr.Name is not ("POSITION" or "NORMAL" or "TANGENT" or "COLOR_0" or "TEXCOORD_0" or "TEXCOORD_1")
                    && !attr.Name.StartsWith('_'))
                    throw new InvalidDataException($"Unsupported glTF attribute '{attr.Name}'.");
            var position = Accessor(attributes.GetProperty("POSITION"), "POSITION");
            Channel Optional(string key) => attributes.TryGetProperty(key, out var index)
                ? Accessor(index, key, position.Count) : default;
            var normal = Optional("NORMAL");
            var uv = Optional("TEXCOORD_0");
            var uv1 = Optional("TEXCOORD_1");
            var color = Optional("COLOR_0");
            _ = Optional("TANGENT"); // The surface shader derives its frame from the selected UV set.
            for (int i = 0; i < 5; i++)
                if (slot.Maps[i] is { } map && (map.TexCoord == 0 ? uv : uv1).Count == 0)
                    throw new InvalidDataException($"Missing TEXCOORD_{map.TexCoord} for the assigned texture.");
            var ix = primitive.TryGetProperty("indices", out var entry) ? Accessor(entry, "indices") : default;
            int count = ix.Count == 0 ? position.Count : ix.Count;
            if (count % 3 != 0 || count > budget.Indices || position.Count > budget.Vertices)
                throw new InvalidDataException("Invalid or excessive glTF triangle count.");
            budget.Indices -= count;
            int vertexCount = normal.Count == 0 ? Math.Max(position.Count, count) : position.Count;
            if (vertexCount > budget.Vertices)
                throw new InvalidDataException("Too many glTF vertices after flat shading.");
            budget.Vertices -= vertexCount;

            var vertices = new Vertex[position.Count];
            var secondary = new Vector2[position.Count];
            for (int i = 0; i < vertices.Length; i++)
            {
                var p = position.Vector(i);
                Finite(p.LengthSquared());
                var n = normal.Count == 0 ? Vector3.Zero : Unit(normal.Vector(i));
                var c = color.Count == 0 ? Vector4.One :
                    new Vector4(color.Vector(i), color.Dimensions == 4 ? color.Float(i, 3) : 1);
                if (!UnitColor(c)) throw new InvalidDataException("Expected linear COLOR_0 values in [0,1].");
                vertices[i] = new(p, n, c, uv.Count == 0 ? default : new Vector2(uv.Float(i, 0), uv.Float(i, 1)));
                if (uv1.Count > 0) secondary[i] = new(uv1.Float(i, 0), uv1.Float(i, 1));
            }

            // Keep indices in object space. A mirrored node can share the same mesh with its original.
            var indices = new uint[count];
            for (int i = 0; i < count; i++)
            {
                uint index = ix.Count == 0 ? (uint)i : ix.UInt(i);
                if (index >= vertices.Length) throw new InvalidDataException("glTF triangle index out of bounds.");
                indices[i] = index;
            }
            if (normal.Count == 0)
            {
                // glTF specifies flat normals when NORMAL is absent. Shared indices can straddle
                // a hard edge, so expand the corners along with both UVs and the vertex tint.
                var corners = new Vertex[count];
                var coordinates = new Vector2[count];
                for (int i = 0; i < count; i += 3)
                {
                    var p = vertices[indices[i]].Position;
                    var face = Unit(Vector3.Cross(vertices[indices[i + 1]].Position - p,
                        vertices[indices[i + 2]].Position - p));
                    for (int j = i; j < i + 3; j++)
                    {
                        corners[j] = vertices[indices[j]] with { Normal = face };
                        coordinates[j] = secondary[indices[j]];
                        indices[j] = (uint)j;
                    }
                }
                vertices = corners;
                secondary = coordinates;
            }
            return new Mesh(vertices, indices) { Material = slot.Factors, Maps = slot.Maps, Uv1 = secondary };
        }
    }
}
