using System.Text.Json;
using Mantis.Game;
using Mantis.Rendering;

namespace Mantis.Cli;

internal sealed partial class AssetPrep
{
    private const string MeshFilter = "mantis.mesh/1";
    private sealed record MeshRecipe(float[] Lod, bool Collision)
    {
        // How the game loads the file. It does not change the file.
        [System.Text.Json.Serialization.JsonIgnore]
        public bool Stream { get; init; }
    }

    private static SortedDictionary<string, string> ReadMeshes(JsonElement recipe, out Dictionary<string, MeshRecipe> settings)
    {
        var files = new SortedDictionary<string, string>(StringComparer.Ordinal);
        settings = new(StringComparer.Ordinal);
        if (!recipe.TryGetProperty("meshes", out var section)) return files;
        if (section.ValueKind != JsonValueKind.Object) throw Error("Expected an object in 'meshes'.");
        foreach (var entry in section.EnumerateObject().OrderBy(e => e.Name, StringComparer.Ordinal))
        {
            var value = entry.Value;
            string path = "meshes." + entry.Name;
            if (value.ValueKind == JsonValueKind.Object)
            {
                foreach (var key in value.EnumerateObject())
                    if (key.Name is not ("source" or "lod" or "collision" or "stream"))
                        throw Error($"Unknown setting '{path}.{key.Name}'.");
                bool Flag(string name)
                {
                    if (!entry.Value.TryGetProperty(name, out var flag)) return false;
                    if (flag.ValueKind is not (JsonValueKind.True or JsonValueKind.False))
                        throw Error($"Expected true or false for '{path}.{name}'.");
                    return flag.GetBoolean();
                }
                bool collision = Flag("collision"), stream = Flag("stream");
                List<float> lod = [];
                if (value.TryGetProperty("lod", out var array))
                {
                    if (array.ValueKind != JsonValueKind.Array || array.GetArrayLength() >= MeshDetailSet.MaxLevels)
                        throw Error($"Expected up to {MeshDetailSet.MaxLevels - 1} ratios in '{path}.lod'.");
                    foreach (var item in array.EnumerateArray())
                    {
                        if (item.ValueKind != JsonValueKind.Number || !item.TryGetSingle(out float ratio) ||
                            !(ratio > 0 && ratio < (lod.Count == 0 ? 1 : lod[^1])))
                            throw Error($"Expected strictly decreasing ratios between 0 and 1 in '{path}.lod'.");
                        lod.Add(ratio);
                    }
                }
                if (!value.TryGetProperty("source", out value)) throw Error($"Missing '{path}.source'.");
                if (stream && lod.Count == 0) throw Error($"'{path}.stream' needs coarser levels in '{path}.lod' to show while it loads.");
                settings.Add(entry.Name, new(lod.ToArray(), collision) { Stream = stream });
            }
            files.Add(entry.Name, Value(path, value));
        }
        return files;
    }

    private Dictionary<string, object> BakeMeshes(SortedDictionary<string, string> meshes,
        Dictionary<string, MeshRecipe> settings, Metadata? old, List<string> bakes, CancellationToken token)
    {
        var paths = new Dictionary<string, object>();
        int remaining = MeshDetailSet.MaxBytes;
        foreach (var (id, source) in meshes)
        {
            token.ThrowIfCancellationRequested();
            bool generated = IsSculta(source);
            if (!settings.TryGetValue(id, out var recipe) && !generated)
            {
                paths.Add(id, CopyFile(source));
                continue;
            }
            if (recipe == null)
            {
                // A raw mesh can share its GLB with a named scene. Only the runtime import differs.
                byte[] glb = ModelBytes(source, token);
                string output = $"Prepared/{Digest(glb)}.glb";
                _outputs.TryAdd(output, glb);
                _sources.TryAdd(output, source);
                paths.Add(id, output);
                continue;
            }
            string hash = Digest(Encode(new
            {
                MeshFilter, source = _dependencies[source].Sha256,
                extension = Path.GetExtension(source).ToLowerInvariant(), recipe
            }));
            if (generated) hash = Digest(Encode(new { hash, ScultaFilter }));
            string name = $"Prepared/{hash}.mlod";
            paths.Add(id, recipe.Stream ? new { path = name, stream = true } : name);
            if (_outputs.ContainsKey(name)) continue;
            _sources.Add(name, source);
            // The limit is for what a game keeps in memory. A streamed mesh keeps its coarsest level.
            int limit = recipe.Stream ? MeshDetailSet.MaxBytes : remaining;
            if (old?.Files.ContainsKey(name) == true)
            {
                _outputs[name] = ReadSmall(SafePath(_assets, name), limit);
            }
            else
            {
                try
                {
                    // Use the same flat import path and validation as a raw asset.
                    string path = generated ? "model.glb" : source;
                    var single = new Dictionary<string, string> { [id] = path };
                    using var manifest = new MemoryStream(Encode(new { meshes = single }), false);
                    var bytesIn = ModelBytes(source, token);
                    var model = Assets.Load(manifest, _ => new MemoryStream(bytesIn, false)).Mesh(id);
                    var details = PrepareMesh(model, recipe, token);
                    if (details.EncodedSize > limit) throw new InvalidDataException("Prepared meshes exceed 128 MiB.");
                    byte[] bytes = new byte[details.EncodedSize];
                    using var output = new MemoryStream(bytes);
                    details.Write(output);
                    _outputs[name] = bytes;
                    bakes.Add(id);
                }
                catch (Exception e) when (e is InvalidDataException or ArgumentException)
                {
                    throw Error($"Mesh '{id}' in Art/{source}. {e.Message.Replace("Assets/" + source, "Art/" + source, StringComparison.Ordinal)}");
                }
            }
            if (!recipe.Stream) remaining -= _outputs[name].Length;
        }
        return paths;
    }

    private static MeshDetailSet PrepareMesh(Mesh original, MeshRecipe recipe, CancellationToken token)
    {
        int triangles = original.Indices.Length / 3;
        if (triangles is < 1 or > MeshReducer.MaxTriangles || original.Vertices.Length > MeshReducer.MaxVertices)
            throw new InvalidDataException("Expected 1–250000 triangles and at most 750000 vertices.");
        var collider = recipe.Collision ? MeshCollider.Build(original, token) : null;
        var levels = new List<MeshLevel> { Frame(original) };
        var current = original;
        foreach (float ratio in recipe.Lod)
        {
            // Keep the unsplit topology between reductions. Tangent splits must never create
            // extra open edges for the next pass or change the collider's triangle IDs.
            int target = Math.Max(1, (int)MathF.Round(triangles * ratio));
            var next = MeshReducer.Simplify(current, target, token);
            if (next.Indices.Length >= current.Indices.Length) continue;
            levels.Add(Frame(next));
            current = next;
        }
        return new(levels, collider);

        MeshLevel Frame(Mesh mesh)
        {
            var (framed, tangents) = MeshTangents.Generate(mesh, 0, token);
            return new(framed, tangents);
        }
    }
}
