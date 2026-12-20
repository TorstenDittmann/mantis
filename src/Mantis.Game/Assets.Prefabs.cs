using System.Numerics;
using System.Text.Json;

namespace Mantis.Game;

public sealed partial class Assets
{
    private readonly Dictionary<string, Prefab> _prefabs = new(StringComparer.Ordinal);
    public Prefab Prefab(string id) => Lookup(static a => a._prefabs, "prefab", id);

    private void CompilePrefabs(Dictionary<string, string> paths, Func<string, Stream?> open)
    {
        const int maxDepth = 32, maxBytes = 1024 * 1024;
        int remainingBytes = 8 * maxBytes, remainingParts = 65536;
        var stack = new List<string>();
        var buffer = new byte[maxBytes + 1];
        foreach (string id in paths.Keys) Compile(id);

        JsonDocument Read(Stream stream)
        {
            int length = stream.ReadAtLeast(buffer, buffer.Length, throwOnEndOfStream: false);
            if (length > maxBytes || (remainingBytes -= length) < 0)
                throw new InvalidDataException("Limit prefab JSON to 1 MiB per file and 8 MiB in total.");
            try
            {
                // A parent document stays live while the same buffer reads its children.
                return JsonDocument.Parse(buffer.AsSpan(0, length).ToArray(),
                    new JsonDocumentOptions { AllowDuplicateProperties = false });
            }
            catch (JsonException e) { throw new InvalidDataException($"Invalid prefab JSON. {e.Message}"); }
        }

        Prefab Compile(string id)
        {
            if (_prefabs.TryGetValue(id, out var compiled)) return compiled;
            if (!paths.TryGetValue(id, out var path) && Parent != null) return Parent.Prefab(id);
            if (path == null) throw new InvalidDataException($"Unknown prefab '{id}'.");
            if (stack.Contains(id))
                throw new InvalidDataException($"Prefab cycle {string.Join(" -> ", stack.Append(id))}.");
            if (stack.Count >= maxDepth) throw new InvalidDataException($"Prefab depth exceeds {maxDepth}.");
            stack.Add(id);
            using var doc = Decode(id, path, open, Read);
            var root = doc.RootElement;
            string source = $"Prefab '{id}' (Assets/{path})";
            if (root.ValueKind != JsonValueKind.Object || !root.TryGetProperty("nodes", out var nodes) ||
                root.EnumerateObject().Count() != 1 || nodes.ValueKind != JsonValueKind.Array ||
                nodes.GetArrayLength() is < 1 or > 4096)
                throw new InvalidDataException($"{source} needs a single 'nodes' array with 1 to 4096 entries.");

            var names = new HashSet<string>(StringComparer.Ordinal);
            var parts = new List<PrefabPart>();
            int depth = 1, index = -1;
            foreach (var node in nodes.EnumerateArray())
            {
                index++;
                string? name = null;
                try
                {
                    if (node.ValueKind != JsonValueKind.Object || !node.TryGetProperty("id", out var key))
                        throw new InvalidDataException("Expected a node with an ID.");
                    name = Identifier(key, "id");
                    if (!names.Add(name)) throw new InvalidDataException("Duplicate node ID.");
                    var (kind, assetId) = PrefabTarget(node);
                    var local = Local(node);
                    if (!Mantis.Game.Prefab.IsAffine(local)) throw new InvalidDataException("Transform overflow.");
                    if (kind == "prefab")
                    {
                        var child = Compile(assetId);
                        depth = Math.Max(depth, child.Depth + 1);
                        if (depth > maxDepth) throw new InvalidDataException($"Prefab depth exceeds {maxDepth}.");
                        Reserve(child.Parts.Length);
                        AppendChild(parts, name, node, local, child);
                    }
                    else
                    {
                        Reserve(1);
                        var mesh = kind == "mesh" ? Mesh(assetId) : Sprite(assetId);
                        string? mat = node.TryGetProperty("material", out var tint) ? Identifier(tint, "material") : null;
                        parts.Add(new(name, kind, assetId, mesh, local, mat, mat == null ? Vector4.One : Material(mat)));
                    }
                }
                catch (InvalidDataException e)
                {
                    throw new InvalidDataException($"{source}, nodes[{index}] '{name}'. {e.Message}");
                }
            }
            stack.RemoveAt(stack.Count - 1);
            compiled = new Prefab(id, parts.ToArray(), depth);
            _prefabs.Add(id, compiled);
            return compiled;
        }

        void Reserve(int count)
        {
            // Charge each expanded copy, including when its definition was compiled earlier.
            if ((remainingParts -= count) < 0)
                throw new InvalidDataException("Expanded prefabs exceed 65536 parts across the manifest.");
        }
    }

    private static (string Kind, string Id) PrefabTarget(JsonElement node)
    {
        string? kind = null, id = null;
        foreach (var property in node.EnumerateObject())
        {
            switch (property.Name)
            {
                case "mesh" or "sprite" or "prefab":
                    if (kind != null) throw new InvalidDataException("Expected exactly one mesh, sprite or prefab.");
                    kind = property.Name;
                    id = Identifier(property.Value, kind);
                    break;
                case "id" or "material" or "overrides" or "matrix" or "translation" or "rotation" or "scale":
                    break;
                default:
                    throw new InvalidDataException($"Unknown property '{property.Name}'.");
            }
        }
        if (kind == null || id == null) throw new InvalidDataException("Expected exactly one mesh, sprite or prefab.");
        if (kind == "prefab" && node.TryGetProperty("material", out _))
            throw new InvalidDataException("Use overrides on prefab references.");
        if (kind != "prefab" && node.TryGetProperty("overrides", out _))
            throw new InvalidDataException("Only prefab references accept overrides.");
        if (node.TryGetProperty("matrix", out _) && (node.TryGetProperty("translation", out _) ||
            node.TryGetProperty("rotation", out _) || node.TryGetProperty("scale", out _)))
            throw new InvalidDataException("Use either matrix or translation, rotation and scale.");
        return (kind, id);
    }

    private void AppendChild(List<PrefabPart> parts, string name, JsonElement node, Matrix4x4 local, Prefab child)
    {
        Dictionary<string, string>? changes = null;
        if (node.TryGetProperty("overrides", out var replacements))
        {
            if (replacements.ValueKind != JsonValueKind.Object)
                throw new InvalidDataException("Expected an object of part paths to material IDs in overrides.");
            changes = new(StringComparer.Ordinal);
            foreach (var entry in replacements.EnumerateObject())
            {
                _ = child[entry.Name]; // Reject stale overrides even if an outer instance replaces them.
                changes.Add(entry.Name, Identifier(entry.Value, "material"));
            }
        }
        foreach (ref readonly var part in child.Parts)
        {
            var transform = part.Transform * local;
            if (!Mantis.Game.Prefab.IsAffine(transform))
                throw new InvalidDataException($"Transform overflow at '{part.Id}'.");
            string partId = name + "/" + part.Id;
            if (partId.Length > 512) throw new InvalidDataException("Part path exceeds 512 characters.");
            var copy = part with { Id = partId, Transform = transform };
            if (changes != null && changes.TryGetValue(part.Id, out string? replacement))
                copy = copy with { MaterialId = replacement, Tint = Material(replacement) };
            parts.Add(copy);
        }
    }

    private static string Identifier(JsonElement value, string field)
    {
        string? id = value.ValueKind == JsonValueKind.String ? value.GetString() : null;
        if (id is null || id.Length > 128 || !ValidId(id))
            throw new InvalidDataException($"Expected a valid '{field}' ID of up to 128 characters.");
        return id;
    }
}
