using System.Text.Json;
using System.Text.Json.Nodes;

namespace Mantis.Game;

/// <summary>Versioned, reflection-free recording format shared with the trimmed browser player.</summary>
public static class TraceData
{
    public const string Format = "mantis.game/1";
    public const int MaxTick = 36_000;
    private static readonly string[] Names = ["none", "north", "east", "south", "west", "use"];

    public static string Name(GameInput input) => Names[(int)input];

    public static GameInput Input(JsonNode? value)
    {
        int index = Array.IndexOf(Names, Required<string>(value, "input"));
        if (index < 0) throw new InvalidDataException($"Unknown input '{value}'.");
        return (GameInput)index;
    }

    public static JsonObject Event(GameEvent item) => new()
    {
        ["kind"] = item.Kind, ["objectId"] = item.ObjectId, ["reason"] = item.Reason
    };

    public static T Required<T>(JsonNode? value, string field) =>
        value is JsonValue scalar && scalar.TryGetValue<T>(out var result)
        && result is not null && !(result is string s && string.IsNullOrWhiteSpace(s))
            ? result : throw new InvalidDataException($"Missing or invalid '{field}'.");

    public static JsonObject Parse(string trace)
    {
        if (JsonNode.Parse(trace, documentOptions: new() { AllowDuplicateProperties = false }) is not JsonObject data
            || Required<string>(data["format"], "format") != Format
            || Required<int>(data["ticksPerSecond"], "ticksPerSecond") != Game.TicksPerSecond
            || !Guid.TryParseExact(Required<string>(data["runId"], "runId"), "N", out _)
            || data["frames"] is not JsonArray frames || frames.Count is < 1 or > MaxTick + 1
            || Required<int>(data["tick"], "tick") != frames.Count - 1)
            throw new InvalidDataException($"Expected a complete {Format} recording.");

        Required<int>(data["seed"], "seed");
        Required<string>(data["scenario"], "scenario");
        Required<string>(data["build"], "build");
        for (int tick = 0; tick < frames.Count; tick++)
        {
            if (frames[tick] is not JsonObject frame || Required<int>(frame["tick"], "tick") != tick
                || frame["state"] is not JsonObject objects || objects.Any(p => string.IsNullOrWhiteSpace(p.Key) || p.Value is not JsonObject)
                || frame["events"] is not JsonArray events || (Required<bool>(frame["completed"], "completed") && tick < frames.Count - 1)
                || Input(frame["input"]) != GameInput.None && tick == 0)
                throw new InvalidDataException($"Invalid recording at tick {tick}.");
            foreach (var item in events)
            {
                if (item is not JsonObject entry || entry["reason"] is not null && !entry["reason"]!.AsValueOfString())
                    throw new InvalidDataException($"Invalid event at tick {tick}.");
                Required<string>(entry["kind"], "kind");
                Required<string>(entry["objectId"], "objectId");
            }
        }
        if (!JsonNode.DeepEquals(data["state"], frames[^1]!["state"]) || !JsonNode.DeepEquals(data["completed"], frames[^1]!["completed"]))
            throw new InvalidDataException("Recording summary differs from the last frame.");
        return data;
    }

    private static bool AsValueOfString(this JsonNode node) => node is JsonValue value && value.TryGetValue<string>(out _);
}
