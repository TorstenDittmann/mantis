using System.Numerics;
using System.Text.Json;
using Mantis.Rendering;

namespace Mantis.Cli;

internal sealed partial class AssetPrep
{
    // Bump when merging, packing or the file change.
    private const string SplatFormat = "mantis.splats/1";

    /// <summary>How a capture is placed and what is kept. The file is only opened after the whole recipe was checked.</summary>
    private sealed record SplatSettings(int Degree, float MinOpacity, float[] Placement, float[]? Crop, float[][] Colliders)
    {
        internal Matrix4x4 Model() => Placed(Placement.AsSpan(1, 3), Placement.AsSpan(4, 3), Placement[0]);

        internal SplatCollider[] Boxes() => [.. Colliders.Select(static c =>
            new SplatCollider(new(c.AsSpan(0, 3)), new Vector3(c.AsSpan(3, 3)) / 2, Turned(c.AsSpan(6, 3))))];

        private static Matrix4x4 Placed(ReadOnlySpan<float> turn, ReadOnlySpan<float> move, float scale) =>
            Matrix4x4.CreateScale(scale) * Matrix4x4.CreateFromQuaternion(Turned(turn)) * Matrix4x4.CreateTranslation(new(move));

        // Around X, then Y, then Z, like the prefabs of an editor. Quarter turns come out exact enough for upright boxes.
        private static Quaternion Turned(ReadOnlySpan<float> degrees)
        {
            var (x, y, z) = (float.DegreesToRadians(degrees[0]), float.DegreesToRadians(degrees[1]), float.DegreesToRadians(degrees[2]));
            return Quaternion.Normalize(Quaternion.CreateFromAxisAngle(Vector3.UnitZ, z) *
                Quaternion.CreateFromAxisAngle(Vector3.UnitY, y) * Quaternion.CreateFromAxisAngle(Vector3.UnitX, x));
        }
    }

    internal sealed record SplatCost(string License, int SourceSplats, SplatLevel[] Levels, int Degree, int Colliders, long Bytes);

    private readonly Dictionary<string, PackedScene> _splatFiles = new(StringComparer.Ordinal);

    private static SortedDictionary<string, string> ReadSplats(JsonElement recipe, out Dictionary<string, SplatSettings> settings)
    {
        var files = new SortedDictionary<string, string>(StringComparer.Ordinal);
        settings = new(StringComparer.Ordinal);
        if (!recipe.TryGetProperty("splats", out var section)) return files;
        if (section.ValueKind != JsonValueKind.Object) throw Error("Expected an object in 'splats'.");
        foreach (var entry in section.EnumerateObject())
        {
            string path = "splats." + entry.Name;
            var value = entry.Value;
            if (value.ValueKind != JsonValueKind.Object)
            {
                files.Add(entry.Name, Value(path, value));
                settings.Add(entry.Name, new(3, new SplatOptions().MinOpacity, [1, 0, 0, 0, 0, 0, 0], null, []));
                continue;
            }
            Known(value, path, "source", "degree", "minOpacity", "scale", "turn", "move", "crop", "colliders");
            if (!value.TryGetProperty("source", out var source)) throw Error($"Missing '{path}.source'.");
            int degree = 3;
            if (value.TryGetProperty("degree", out var d) && (d.ValueKind != JsonValueKind.Number || !d.TryGetInt32(out degree) || degree is < 0 or > 3))
                throw Error($"Expected 0 to 3 for '{path}.degree'.");
            float scale = Number(value, path, "scale", 1), opacity = Number(value, path, "minOpacity", new SplatOptions().MinOpacity);
            if (!(scale > 0)) throw Error($"Expected a positive number for '{path}.scale'.");
            if (!(opacity is >= 0 and < 1)) throw Error($"Expected 0 to below 1 for '{path}.minOpacity'.");
            float[]? crop = null;
            if (value.TryGetProperty("crop", out var box))
            {
                Known(box, path + ".crop", "min", "max");
                crop = [.. Three(box, path + ".crop", "min", null), .. Three(box, path + ".crop", "max", null)];
                if (!(crop[0] < crop[3] && crop[1] < crop[4] && crop[2] < crop[5])) throw Error($"Expected 'max' above 'min' in '{path}.crop'.");
            }
            var colliders = new List<float[]>();
            if (value.TryGetProperty("colliders", out var list))
            {
                if (list.ValueKind != JsonValueKind.Array || list.GetArrayLength() > SplatCloud.MaxColliders)
                    throw Error($"Expected a list of at most {SplatCloud.MaxColliders} boxes in '{path}.colliders'.");
                foreach (var item in list.EnumerateArray())
                {
                    string at = $"{path}.colliders[{colliders.Count}]";
                    Known(item, at, "center", "size", "turn");
                    float[] size = Three(item, at, "size", null);
                    if (!size.All(static s => s > 0)) throw Error($"Expected three positive numbers for '{at}.size'.");
                    colliders.Add([.. Three(item, at, "center", null), .. size, .. Three(item, at, "turn", [0, 0, 0])]);
                }
            }
            files.Add(entry.Name, Value(path + ".source", source));
            settings.Add(entry.Name, new(degree, opacity,
                [scale, .. Three(value, path, "turn", [0, 0, 0]), .. Three(value, path, "move", [0, 0, 0])], crop, [.. colliders]));
        }
        return files;

        static void Known(JsonElement value, string path, params string[] names)
        {
            if (value.ValueKind != JsonValueKind.Object) throw Error($"Expected an object in '{path}'.");
            foreach (var key in value.EnumerateObject())
                if (!names.Contains(key.Name)) throw Error($"Unknown setting '{path}.{key.Name}'.");
        }

        static float Number(JsonElement value, string path, string name, float standard)
        {
            if (!value.TryGetProperty(name, out var number)) return standard;
            return number.ValueKind == JsonValueKind.Number && number.TryGetSingle(out float f) && float.IsFinite(f)
                ? f : throw Error($"Expected a number for '{path}.{name}'.");
        }

        static float[] Three(JsonElement value, string path, string name, float[]? standard)
        {
            if (!value.TryGetProperty(name, out var list)) return standard ?? throw Error($"Missing '{path}.{name}'.");
            if (list.ValueKind == JsonValueKind.Array && list.GetArrayLength() == 3)
            {
                float[] found = [.. list.EnumerateArray().Select(static n => n.ValueKind == JsonValueKind.Number && n.TryGetSingle(out float f) ? f : float.NaN)];
                if (found.All(float.IsFinite)) return found;
            }
            throw Error($"Expected three numbers for '{path}.{name}'.");
        }
    }

    private void PackSplats(SortedDictionary<string, string> splats, Dictionary<string, SplatSettings> settings, Metadata? old, List<string> packed,
        Func<string, byte[]> read, Func<PackedScene?, string, string, string, bool> current, CancellationToken token)
    {
        foreach (var (id, path) in splats)
        {
            token.ThrowIfCancellationRequested();
            var setting = settings[id];
            string format = $"{SplatFormat};{Digest(Encode(setting))}";
            var prior = old?.Splats?.GetValueOrDefault(id);
            bool same = current(prior, path, format, ".msplat");
            byte[] data = read(path);
            if (_dependencies[path].Credit is not { Source: not null } credit)
                throw Error($"Splats '{id}' need an entry for '{path}' in 'licenses' with title, author, license and source, so that their credit reaches the players.");
            if (credit.Changes == null)
                _dependencies[path] = _dependencies[path] with { Credit = credit with { Changes = "Splats packed, with simplified levels." } };
            if (same)
            {
                _splatFiles.Add(id, prior! with { Splats = prior!.Splats! with { License = credit.License } });
                continue;
            }
            var sources = new HashSet<string>(StringComparer.Ordinal) { path };
            SplatCloud cloud;
            int count;
            try
            {
                using var stream = new MemoryStream(data, false);
                var source = Path.GetExtension(path).Equals(".ply", StringComparison.OrdinalIgnoreCase) ? SplatSource.ReadPly(stream) : SplatSource.ReadGltf(stream, name =>
                {
                    // The usual checks for a source path apply to what the file names, too.
                    string buffer = path[..(path.LastIndexOf('/') + 1)] + name;
                    sources.Add(buffer);
                    return new MemoryStream(read(buffer), false);
                });
                count = source.Count;
                source = source.Transformed(setting.Model());
                if (setting.Crop is { } c) source = source.Cropped(new(new(c.AsSpan(0, 3)), new(c.AsSpan(3, 3))));
                cloud = SplatCloud.Build(source, new() { Degree = setting.Degree, MinOpacity = setting.MinOpacity, Colliders = setting.Boxes() });
            }
            catch (InvalidDataException e) { throw Error($"Splats '{id}' in Art/{path}. {e.Message}"); }
            token.ThrowIfCancellationRequested();
            using var file = new MemoryStream();
            cloud.Save(file);
            byte[] bytes = file.ToArray();
            string output = $"Prepared/{Digest(bytes)}.msplat";
            _outputs.TryAdd(output, bytes);
            _splatFiles.Add(id, new(format, [.. sources.Order(StringComparer.Ordinal)], output)
            {
                Splats = new(credit.License, count, [.. cloud.Detail], cloud.Degree, cloud.Colliders.Count, bytes.Length)
            });
            packed.Add(path);
        }
    }
}
