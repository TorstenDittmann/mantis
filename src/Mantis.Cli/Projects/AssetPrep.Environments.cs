using System.Text.Json;
using Mantis.Rendering;

namespace Mantis.Cli;

internal sealed partial class AssetPrep
{
    // Bump when sampling, file layout or RGBE interpretation changes. Other recipe sections retain their keys.
    private const string EnvironmentFilter = "mantis.environment/1";
    private sealed record Panorama(string Source, int Size, int Samples);

    private static SortedDictionary<string, Panorama> ReadEnvironments(JsonElement recipe)
    {
        var entries = new SortedDictionary<string, Panorama>(StringComparer.Ordinal);
        if (!recipe.TryGetProperty("environments", out var section)) return entries;
        if (section.ValueKind != JsonValueKind.Object) throw Error("Expected an object in 'environments'.");
        foreach (var entry in section.EnumerateObject())
        {
            var value = entry.Value;
            int size = 32, samples = 128;
            string path = "environments." + entry.Name;
            if (value.ValueKind == JsonValueKind.Object)
            {
                foreach (var key in value.EnumerateObject())
                    if (key.Name is not ("source" or "size" or "samples"))
                        throw Error($"Unknown setting '{path}.{key.Name}'.");
                size = Option("size", size, 256);
                samples = Option("samples", samples, 4096);
                if (!value.TryGetProperty("source", out value)) throw Error($"Missing '{path}.source'.");
            }
            string source = Value(path + ".source", value);
            if (!source.EndsWith(".hdr", StringComparison.OrdinalIgnoreCase))
                throw Error($"Expected a Radiance .hdr file in '{path}'.");
            entries.Add(entry.Name, new Panorama(source, size, samples));

            int Option(string name, int fallback, int max)
            {
                if (!value.TryGetProperty(name, out var option)) return fallback;
                if (option.ValueKind != JsonValueKind.Number || !option.TryGetInt32(out int n) || n < 1 || n > max)
                    throw Error($"Expected integer '{path}.{name}' from 1 to {max}.");
                return n;
            }
        }
        return entries;
    }

    private Dictionary<string, string> BakeEnvironments(SortedDictionary<string, Panorama> environments,
        Metadata? old, List<string> bakes, CancellationToken token)
    {
        var paths = new Dictionary<string, string>();
        long remaining = 128 * MiB;
        foreach (var (id, env) in environments)
        {
            token.ThrowIfCancellationRequested();
            string hash = Digest(Encode(new
            {
                EnvironmentFilter, source = _dependencies[env.Source].Sha256, env.Size, env.Samples
            }));
            string name = $"Prepared/{hash}.mibl";
            paths.Add(id, name);
            if (_outputs.ContainsKey(name)) continue;
            remaining -= 40 + 8L * 48 * (env.Size + 2) * (env.Size + 2);
            if (remaining < 0) throw Error("Prepared environment maps exceed 128 MiB.");
            _sources.Add(name, env.Source);
            // Previous verified the metadata receipt, path ownership and every file hash.
            if (old?.Files.ContainsKey(name) == true)
            {
                _outputs[name] = ReadSmall(SafePath(_assets, name), 128 * MiB);
                continue;
            }
            try
            {
                using var input = new MemoryStream(_inputs[env.Source], false);
                var (width, height, pixels) = Radiance.Read(input);
                var map = EnvironmentMap.Bake(width, height, pixels, env.Size, env.Samples, token);
                using var output = new MemoryStream();
                map.Save(output);
                _outputs[name] = output.ToArray();
                bakes.Add(id);
            }
            catch (InvalidDataException ex)
            {
                throw Error($"Environment '{id}' in Art/{env.Source}: {ex.Message}");
            }
        }
        return paths;
    }
}
