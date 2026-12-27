using System.Text.Json;
using System.Text.Json.Nodes;
using Mantis.Core;

namespace Mantis.Game;

/// <summary>
/// A played run in a file: the steps somebody asked for and the inputs they became. <c>mantis play --steps</c> and the MCP
/// tool play write it. Return <see cref="Commands"/> or <see cref="Inputs"/> from the game to make it the recording that
/// every host follows. See docs/agent-play.md.
/// </summary>
public static class RecordedPlay
{
    public const string Format = "mantis.play/1";
    /// <summary>The file below Assets/ that a game reads unless it names another one.</summary>
    public const string DefaultPath = "replay.json";

    /// <summary>The recording of a <see cref="CommandGame"/>, from a file below its Assets/ folder.</summary>
    public static Replay<PlayerCommand> Commands(CommandGame game, string path = DefaultPath) => new([.. Entries(Open(game, path), PlayerCommand.Parse)]);

    /// <summary>The recording of a game with the six simple inputs, from a file below its Assets/ folder.</summary>
    public static Replay<GameInput> Inputs(Game game, string path = DefaultPath) => new([.. Entries(Open(game, path), TraceData.Input)]);

    private static JsonObject Open(Game game, string path)
    {
        using var stream = Assets.Open(game.GetType().Assembly, path) ?? throw new FileNotFoundException(
            $"There is no Assets/{path} yet. Play the game with mantis play --steps STEPS --route Assets/{path}, or with saveAs in the MCP tool play.", path);
        using var reader = new StreamReader(stream);
        return Parse(reader.ReadToEnd());
    }

    internal static JsonObject Parse(string text)
    {
        if (JsonNode.Parse(text, documentOptions: new() { AllowDuplicateProperties = false }) is not JsonObject data
            || data["format"] is not JsonValue format || !format.TryGetValue(out string? name) || name != Format)
            throw new InvalidDataException($"Expected a {Format} file.");
        if (data["inputs"] is not JsonArray || data["steps"] is not JsonArray) throw new InvalidDataException("A played run needs steps and inputs.");
        TraceData.Required<int>(data["seed"], "seed");
        if (TraceData.Required<int>(data["ticks"], "ticks") is < 0 or > TraceArchive.MaxTick) throw new InvalidDataException("A played run is too long.");
        return data;
    }

    /// <summary>Every tick with an input. The last tick is there even when it is idle, so the recording keeps its length.</summary>
    internal static IEnumerable<ScheduledInput<T>> Entries<T>(JsonObject data, Func<JsonNode?, T> parse) where T : struct
    {
        int last = data["ticks"]!.GetValue<int>(), next = 1;
        foreach (var item in data["inputs"]!.AsArray())
        {
            if (item is not JsonObject entry) throw new InvalidDataException("An input needs tick, ticks and input.");
            int tick = TraceData.Required<int>(entry["tick"], "tick"), ticks = TraceData.Required<int>(entry["ticks"], "ticks");
            if (tick < next || ticks < 1 || ticks > last || tick > last - ticks + 1) throw new InvalidDataException($"The input at tick {tick} is out of order.");
            var input = parse(entry["input"]);
            for (int i = 0; i < ticks; i++) yield return new(tick + i, input);
            next = tick + ticks;
        }
        if (next <= last) yield return new(last, default);
    }

    /// <summary>Write the steps and the inputs of ticks 1 to the last one, one line each. Equal neighbors share a line.</summary>
    internal static string Write(int seed, JsonArray steps, IReadOnlyList<JsonNode> inputs, Func<JsonNode, bool> idle)
    {
        var lines = new List<string>();
        for (int i = 0; i < inputs.Count;)
        {
            int from = i;
            while (++i < inputs.Count && JsonNode.DeepEquals(inputs[i], inputs[from])) { }
            if (!idle(inputs[from]))
                lines.Add(new JsonObject { ["tick"] = from + 1, ["ticks"] = i - from, ["input"] = inputs[from].DeepClone() }.ToJsonString());
        }
        return $$"""
            {"format":"{{Format}}","seed":{{seed}},"ticks":{{inputs.Count}},
            "steps":[
            {{string.Join(",\n", steps.Select(s => s!.ToJsonString()))}}
            ],
            "inputs":[
            {{string.Join(",\n", lines)}}
            ]}

            """.ReplaceLineEndings("\n");
    }
}
