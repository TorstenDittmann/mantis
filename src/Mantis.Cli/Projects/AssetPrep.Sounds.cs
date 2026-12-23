using System.Text.Json;
using System.Text.Json.Nodes;

namespace Mantis.Cli;

internal sealed partial class AssetPrep
{
    // A path, or { "path": "...", "stream": true, "loopStart": 1.5, "loopEnd": 9 }. The manifest takes the same settings.
    private static SortedDictionary<string, string> ReadSounds(JsonElement recipe, out SortedDictionary<string, JsonObject> playback)
    {
        var sounds = new SortedDictionary<string, string>(StringComparer.Ordinal);
        playback = new(StringComparer.Ordinal);
        if (!recipe.TryGetProperty("sounds", out var value)) return sounds;
        if (value.ValueKind != JsonValueKind.Object) throw Error("Expected an object in 'sounds'.");
        foreach (var entry in value.EnumerateObject())
        {
            string key = $"sounds.{entry.Name}";
            var path = entry.Value;
            if (entry.Value.ValueKind == JsonValueKind.Object)
            {
                var settings = new JsonObject();
                path = default;
                foreach (var property in entry.Value.EnumerateObject())
                    switch (property.Name)
                    {
                        case "path": path = property.Value; break;
                        case "stream" when property.Value.ValueKind is JsonValueKind.True or JsonValueKind.False:
                        case "loopStart" or "loopEnd" when property.Value.ValueKind == JsonValueKind.Number:
                            settings.Add(property.Name, JsonNode.Parse(property.Value.GetRawText()));
                            break;
                        default: throw Error($"'{key}' takes path, stream, loopStart and loopEnd. Received '{property.Name}': {property.Value.GetRawText()}.");
                    }
                if (settings.Count > 0) playback.Add(entry.Name, settings);
            }
            sounds.Add(entry.Name, Value(key + (entry.Value.ValueKind == JsonValueKind.Object ? ".path" : ""), path));
        }
        return sounds;
    }

    private Dictionary<string, object> CopySounds(SortedDictionary<string, string> sounds, SortedDictionary<string, JsonObject> playback)
    {
        var entries = new Dictionary<string, object>();
        foreach (var (id, path) in sounds)
        {
            string file = CopyFile(path);
            if (!playback.TryGetValue(id, out var settings)) { entries.Add(id, file); continue; }
            var entry = new JsonObject { ["path"] = file };
            foreach (var (name, setting) in settings) entry.Add(name, setting!.DeepClone());
            entries.Add(id, entry);
        }
        return entries;
    }
}
