using System.Text.Json;
using System.Text.Json.Nodes;

namespace Mantis.Game;

/// <summary>Versioned, reflection-free recording format shared with the trimmed browser player.</summary>
public static class TraceData
{
    public const string Format = "mantis.game/1";
    public const string CommandFormat = "mantis.game/2";
    /// <summary>Commands and seats of several players at one screen.</summary>
    public const string PartyFormat = "mantis.game/3";
    private const string Known = $"{Format}, {CommandFormat} or {PartyFormat}";
    public static string FormatFor(Game game) => game is PartyGame ? PartyFormat : game is CommandGame ? CommandFormat : Format;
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
        if (JsonNode.Parse(trace, documentOptions: new() { AllowDuplicateProperties = false }) is not JsonObject data)
            throw new InvalidDataException("Expected a recording object.");
        // Check the format before assuming a future writer still uses today's frame layout.
        ValidateHeader(data);
        if (data["frames"] is not JsonArray frames || frames.Count is < 1 or > MaxTick + 1
            || Required<int>(data["tick"], "tick") != frames.Count - 1)
            throw new InvalidDataException($"Expected a complete {Known} recording.");

        for (int tick = 0; tick < frames.Count; tick++)
            ValidateFrame(data, frames[tick], tick);
        return data;
    }

    internal static void ValidateHeader(JsonObject data)
    {
        string format = Required<string>(data["format"], "format");
        if (format is not (Format or CommandFormat or PartyFormat))
            throw new InvalidDataException($"Unsupported trace format '{format}'. Expected {Known}.");
        int rate = Required<int>(data["ticksPerSecond"], "ticksPerSecond");
        if (rate != Game.TicksPerSecond)
            throw new InvalidDataException($"Unsupported trace tick rate {rate}. Expected {Game.TicksPerSecond}.");
        if (!Guid.TryParseExact(Required<string>(data["runId"], "runId"), "N", out _))
            throw new InvalidDataException("Invalid trace runId.");
        Required<int>(data["seed"], "seed");
        Required<string>(data["scenario"], "scenario");
        Required<string>(data["build"], "build");
    }

    internal static void ValidateFrame(JsonObject data, JsonNode? node, int tick)
    {
        string format = data["format"]!.GetValue<string>();
        int last = data["tick"]!.GetValue<int>();
        if (node is not JsonObject frame || Required<int>(frame["tick"], "tick") != tick
            || frame["state"] is not JsonObject state
            || frame["events"] is not JsonArray events || (Required<bool>(frame["completed"], "completed") && tick < last)
            || !Idle(format, frame["input"]) && tick == 0)
            throw new InvalidDataException($"Invalid recording at tick {tick}.");
        // A game may also put a plain value under a name, such as the number of foes left.
        if (state.Any(p => string.IsNullOrWhiteSpace(p.Key)))
            throw new InvalidDataException($"State has an entry without a name at tick {tick}.");
        if (format == PartyFormat) PartySeats.Parse(frame["seats"]);
        foreach (var item in events)
        {
            if (item is not JsonObject entry || entry["reason"] is not null && !entry["reason"]!.AsValueOfString())
                throw new InvalidDataException($"Invalid event at tick {tick}.");
            Required<string>(entry["kind"], "kind");
            Required<string>(entry["objectId"], "objectId");
        }
        if (tick == last && (!JsonNode.DeepEquals(data["state"], frame["state"])
            || !JsonNode.DeepEquals(data["completed"], frame["completed"])))
            throw new InvalidDataException("Recording summary differs from the last frame.");
    }

    // Parses the input either way, so a damaged one is reported.
    private static bool Idle(string format, JsonNode? input) => format switch
    {
        PartyFormat => PartyCommand.Parse(input) == default,
        CommandFormat => PlayerCommand.Parse(input) == default,
        _ => Input(input) == GameInput.None
    };

    private static bool AsValueOfString(this JsonNode node) => node is JsonValue value && value.TryGetValue<string>(out _);
}
