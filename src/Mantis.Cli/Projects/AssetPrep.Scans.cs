using System.Numerics;
using System.Text.Json;
using System.Text.Json.Serialization;
using Mantis.Game;
using Mantis.Rendering;

namespace Mantis.Cli;

internal sealed partial class AssetPrep
{
    // Bump when splitting, simplification or the file change.
    private const string ScanFormat = "mantis.scan/1", StreamFormat = "mantis.stream/1";
    private const int DefaultPart = 16384;

    private sealed record License(string Name, AssetCredit? Credit);

    /// <summary>What a prepared scan consists of. Levels hold the triangles of the whole scan and the largest error, in model units.</summary>
    internal sealed record ScanLevelCost(int Triangles, float Error);
    internal sealed record ScanCost(string License, int Parts, int Vertices, ScanLevelCost[] Levels, float Step, int CollisionTriangles,
        float CollisionError, long Bytes)
    {
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public ClusterBuilder.Cost? Clusters { get; init; }
    }

    private readonly Dictionary<string, PackedScene> _scanFiles = new(StringComparer.Ordinal);

    // A path, or { "source": "…", "stream": true } to load the levels of prepared textures as the camera needs them.
    private static SortedDictionary<string, string> ReadScenes(JsonElement recipe, out HashSet<string> streamed)
    {
        var files = new SortedDictionary<string, string>(StringComparer.Ordinal);
        streamed = new(StringComparer.Ordinal);
        if (!recipe.TryGetProperty("scenes", out var section)) return files;
        if (section.ValueKind != JsonValueKind.Object) throw Error("Expected an object in 'scenes'.");
        var whole = new HashSet<string>(StringComparer.Ordinal);
        foreach (var entry in section.EnumerateObject())
        {
            string path = "scenes." + entry.Name;
            var (value, stream) = (entry.Value, false);
            if (value.ValueKind == JsonValueKind.Object)
            {
                foreach (var key in value.EnumerateObject())
                    if (key.Name is not ("source" or "stream")) throw Error($"Unknown setting '{path}.{key.Name}'.");
                stream = Flag(value, path, "stream");
                if (!value.TryGetProperty("source", out value)) throw Error($"Missing '{path}.source'.");
            }
            string file = Value(path, value);
            files.Add(entry.Name, file);
            (stream ? streamed : whole).Add(file);
            if (stream && (IsSculta(file) || !recipe.TryGetProperty("textures", out _)))
                throw Error($"'{path}.stream' needs a glTF source and a 'textures' section.");
        }
        if (streamed.FirstOrDefault(whole.Contains) is { } both) throw Error($"Scenes from '{both}' must agree on 'stream'.");
        return files;
    }

    private static bool Flag(JsonElement settings, string path, string name)
    {
        if (!settings.TryGetProperty(name, out var flag)) return false;
        if (flag.ValueKind is not (JsonValueKind.True or JsonValueKind.False)) throw Error($"Expected true or false for '{path}.{name}'.");
        return flag.GetBoolean();
    }

    private static SortedDictionary<string, string> ReadScans(JsonElement recipe, out Dictionary<string, ScanBuilder.Settings> settings)
    {
        var files = new SortedDictionary<string, string>(StringComparer.Ordinal);
        settings = new(StringComparer.Ordinal);
        if (!recipe.TryGetProperty("scans", out var section)) return files;
        if (section.ValueKind != JsonValueKind.Object) throw Error("Expected an object in 'scans'.");
        foreach (var entry in section.EnumerateObject())
        {
            var value = entry.Value;
            string path = "scans." + entry.Name;
            int triangles = DefaultPart;
            float[] lod = [.25f, .06f];
            bool collision = false, clusters = false;
            if (value.ValueKind == JsonValueKind.Object)
            {
                foreach (var key in value.EnumerateObject())
                    if (key.Name is not ("source" or "triangles" or "lod" or "collision" or "clusters")) throw Error($"Unknown setting '{path}.{key.Name}'.");
                collision = Flag(value, path, "collision");
                clusters = Flag(value, path, "clusters");
                if (value.TryGetProperty("triangles", out var count) && (count.ValueKind != JsonValueKind.Number || !count.TryGetInt32(out triangles) || triangles is < 256 or > 262144))
                    throw Error($"Expected 256 to 262144 triangles per part in '{path}.triangles'.");
                if (value.TryGetProperty("lod", out var list))
                {
                    if (list.ValueKind != JsonValueKind.Array || list.GetArrayLength() is < 1 or >= ScanGeometry.MaxLevels)
                        throw Error($"Expected 1 to {ScanGeometry.MaxLevels - 1} ratios in '{path}.lod'.");
                    lod = [.. list.EnumerateArray().Select(n => n.ValueKind == JsonValueKind.Number && n.TryGetSingle(out float f) ? f : 0)];
                    if (lod.Where((f, i) => !(f > 0 && f < (i == 0 ? 1 : lod[i - 1]))).Any())
                        throw Error($"Expected strictly decreasing ratios between 0 and 1 in '{path}.lod'.");
                }
                if (!value.TryGetProperty("source", out value)) throw Error($"Missing '{path}.source'.");
            }
            files.Add(entry.Name, Value(path, value));
            settings.Add(entry.Name, new(triangles, lod, collision) { Clusters = clusters });
        }
        return files;
    }

    // A text, or { "title", "author", "license", "source", "licenseUrl", "changes" }, which the game can show.
    private static SortedDictionary<string, License> ReadLicenses(JsonElement recipe)
    {
        var entries = new SortedDictionary<string, License>(StringComparer.Ordinal);
        if (!recipe.TryGetProperty("licenses", out var section)) return entries;
        if (section.ValueKind != JsonValueKind.Object) throw Error("Expected an object in 'licenses'.");
        foreach (var entry in section.EnumerateObject())
        {
            string path = "licenses." + entry.Name;
            var value = entry.Value;
            if (value.ValueKind != JsonValueKind.Object)
            {
                entries.Add(entry.Name, new(Value(path, value), null));
                continue;
            }
            foreach (var key in value.EnumerateObject())
                if (key.Name is not ("title" or "author" or "license" or "source" or "licenseUrl" or "changes")) throw Error($"Unknown setting '{path}.{key.Name}'.");
            string? Optional(string name) => value.TryGetProperty(name, out var text) ? Value($"{path}.{name}", text) : null;
            string Needed(string name) => Optional(name) ?? throw Error($"Missing '{path}.{name}'.");
            var credit = new AssetCredit(Needed("title"), Needed("author"), Needed("license"))
            {
                Source = Optional("source"), LicenseUrl = Optional("licenseUrl"), Changes = Optional("changes")
            };
            entries.Add(entry.Name, new(credit.License, credit));
        }
        return entries;
    }

    private Dictionary<string, float> SpansOf(string source, byte[] glb, out ModelScene scene)
    {
        using var stream = new MemoryStream(glb, false);
        try { return Assets.TextureSpans(stream, name => new MemoryStream(_outputs["Prepared/" + name], false), out scene); }
        catch (InvalidDataException e) { throw Error($"Art/{source}. {e.Message}"); }
    }

    private delegate byte[] PackSource(string path, HashSet<string> sources, Func<byte[], GltfPack.ImageUse, string>? prepare);

    private void PackScans(SortedDictionary<string, string> scans, Dictionary<string, ScanBuilder.Settings> settings, TextureSettings textures,
        Metadata? old, List<string> packed, PackSource pack, Func<PackedScene?, string, string, string, bool> current, CancellationToken token)
    {
        foreach (var (id, path) in scans)
        {
            token.ThrowIfCancellationRequested();
            string format = $"{ScanFormat};{Digest(Encode(settings[id]))};{TextureFilter};{Digest(Encode(textures))}";
            var prior = old?.Scans?.GetValueOrDefault(id);
            bool same = current(prior, path, format, ".mscan");
            var sources = new HashSet<string>(StringComparer.Ordinal) { path };
            var prepared = new SortedSet<string>(StringComparer.Ordinal);
            byte[]? glb = same ? null : pack(path, sources, (png, use) =>
            {
                string file = PrepareTexture(path, png, use, textures, old, token);
                prepared.Add("Prepared/" + file);
                return file;
            });
            // Reading the source came first, so that a wrong path is reported as such.
            if (_dependencies[path].Credit is not { Source: not null } credit)
                throw Error($"Scan '{id}' needs an entry for '{path}' in 'licenses' with title, author, license and source, so that its credit reaches the players.");
            if (credit.Changes == null)
                _dependencies[path] = _dependencies[path] with { Credit = credit with { Changes = "Split into parts with simplified levels, textures compressed." } };
            if (same)
            {
                _scanFiles.Add(id, prior! with { Scan = prior!.Scan! with { License = credit.License } });
                continue;
            }
            var spans = SpansOf(path, glb!, out var scene);
            foreach (var part in scene.Primitives)
            {
                var maps = part.Mesh.Maps!;
                if (maps.Translucent) throw Error($"Scan '{id}' has a blended material '{part.MaterialName}'. Scans can be opaque or cut out.");
                if (Enumerable.Range(0, 5).Any(i => maps[i]?.TexCoord == 1)) throw Error($"Material '{part.MaterialName}' of scan '{id}' uses a second UV set. Scans have one.");
            }
            int materials = scene.Primitives.Max(static p => p.MaterialIndex) + 1;
            byte[] tables = GltfPack.Materials(glb!, spans);
            using (var doc = JsonDocument.Parse(tables))
                if (doc.RootElement.TryGetProperty("materials", out var list)) materials = list.GetArrayLength();
            ScanBuilder.Result built;
            try
            {
                built = ScanBuilder.Build([.. scene.Primitives.Select(p => new ScanBuilder.Input(p.Mesh, scene.Nodes[p.NodeIndex].World,
                    p.MaterialIndex < 0 ? materials : p.MaterialIndex))], settings[id], tables, token);
            }
            catch (InvalidDataException e) { throw Error($"Scan '{id}' in Art/{path}. {e.Message}"); }
            string output = $"Prepared/{Digest(built.Bytes)}.mscan";
            _outputs.TryAdd(output, built.Bytes);
            _scanFiles.Add(id, new(format, [.. sources.Order(StringComparer.Ordinal)], output)
            {
                Textures = prepared.Count > 0 ? [.. prepared] : null,
                Scan = new(credit.License, built.Parts, built.SourceVertices,
                    [.. built.LevelTriangles.Zip(built.LevelErrors, static (t, e) => new ScanLevelCost(t, e))], built.Step,
                    built.CollisionTriangles, built.CollisionError, built.Bytes.Length) { Clusters = built.Clusters }
            });
            packed.Add(path);
        }
    }
}
