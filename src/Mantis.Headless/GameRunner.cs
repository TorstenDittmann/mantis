using System.Text.Json;
using System.Text.Json.Nodes;
using Mantis.Core;
using Mantis.Game;
using Project = Mantis.Game.Game;

namespace Mantis.Headless;

/// <summary>Runs in a child process so a long-lived agent can load edited games on every run.</summary>
public static class GameRunner
{
    public static int MainFor(string[] args, Func<Project> create)
    {
        try
        {
            // Keep incidental project logging out of the CLI and MCP result stream.
            var output = Console.Out;
            Console.SetOut(Console.Error);
            var game = create();
            var assets = Assets.Load(game.GetType().Assembly);
            if (args is ["benchmark", "--headless"])
                return ReplayBenchmark.Run(game, output);
            if (args is ["check"])
            {
                var session = new GameSession(game);
                var initial = session.Snapshot();
                foreach (bool depth in new[] { false, true })
                {
                    var scene = game.Draw(depth, 16f / 9f, 0);
                    if (scene.Texture.Pixels.LongLength != 4L * scene.Texture.Width * scene.Texture.Height
                        || scene.Batches.Any(b => b.Mesh.Indices.Length % 3 != 0
                            || b.Mesh.Indices.Any(i => i >= b.Mesh.Vertices.Length)))
                        throw new InvalidDataException("Invalid scene texture or mesh indices.");
                    if (!JsonNode.DeepEquals(initial, session.Snapshot()))
                        throw new InvalidDataException("Draw changed the simulation at tick 0.");
                }
                output.WriteLine(JsonSerializer.Serialize(new { scenario = game.Title, build = game.Build,
                    assets = assets.Metadata, replayTicks = session.LastTick, objects = game.State.Select(p => p.Key) }));
                return 0;
            }
            if (args.Length == 0 || args[0] != "run")
                throw new ArgumentException("Expected check, benchmark --headless, or run [options].");
            return Run(args, game, create, output, Console.Error);
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine(ex.GetBaseException().Message);
            return 2;
        }
    }

    public static int Run(string[] args, Project game, Func<Project> create, TextWriter output, TextWriter error)
    {
        int seed = 0;
        int? until = null;
        string? stop = null, save = null;
        Expectation? expectation = null;
        Replay<GameInput>? replay = null;
        var flags = new HashSet<string>();
        for (int i = 1; i < args.Length; i++)
        {
            var option = args[i];
            if (!flags.Add(option)) throw new ArgumentException($"Repeated option '{option}'.");
            string Next() => ++i < args.Length && !args[i].StartsWith("--", StringComparison.Ordinal)
                ? args[i] : throw new ArgumentException($"Missing value for {option}.");
            int Number() => int.TryParse(Next(), out int n) ? n : throw new ArgumentException($"Expected integer for {option}.");
            switch (option)
            {
                case "--expect": expectation = Expectation.Parse(Next()); break;
                case "--seed": seed = Number(); break;
                case "--until": until = Number(); break;
                case "--replay": replay = ReadInputs(Next()); break;
                case "--stop": stop = Next(); break;
                case "--save": save = Next(); break;
                case "--verify" or "--expect-complete" or "--trace" or "--json": break;
                default: throw new ArgumentException($"Unknown project run option '{option}'.");
            }
        }
        bool trace = flags.Contains("--trace"), verify = flags.Contains("--verify");
        if (trace && flags.Contains("--json")) throw new ArgumentException("Choose either --json or --trace.");
        var session = new GameSession(game, seed, replay);
        int end = until ?? session.LastTick;
        if (end is < 0 or > TraceData.MaxTick)
            throw new ArgumentException($"Expected 0..{TraceData.MaxTick} ticks.");

        var second = verify ? new GameSession(create(), seed, replay) : null;
        var frames = trace || save != null ? new JsonArray() : null;
        var recent = new Queue<(int Tick, GameEvent Event)>(16);
        bool stopped = false;
        while (true)
        {
            var frame = frames != null || verify ? session.Snapshot() : null;
            if (second != null && !JsonNode.DeepEquals(frame, second.Snapshot()))
            {
                output.WriteLine(new JsonObject
                {
                    ["verified"] = false, ["scenario"] = game.Title, ["build"] = game.Build,
                    ["tick"] = game.Tick, ["seed"] = seed, ["expected"] = frame, ["actual"] = second.Snapshot()
                }.ToJsonString());
                error.WriteLine($"Replay diverged at tick {game.Tick}.");
                return 1;
            }
            frames?.Add(frame);
            foreach (var item in game.Events)
            {
                if (recent.Count == 16) recent.Dequeue();
                recent.Enqueue((game.Tick, item));
                if (item.Kind == stop) stopped = true;
            }
            if (stopped || game.Tick >= end || !session.Step()) break;
            second?.Step();
        }

        var history = new JsonArray();
        foreach (var (tick, item) in recent)
            history.Add(new JsonObject { ["tick"] = tick, ["event"] = TraceData.Event(item) });
        var summary = new JsonObject
        {
            ["format"] = TraceData.Format, ["scenario"] = game.Title, ["runId"] = Guid.NewGuid().ToString("N"),
            ["build"] = game.Build, ["seed"] = seed, ["ticksPerSecond"] = Project.TicksPerSecond,
            ["tick"] = game.Tick, ["completed"] = game.IsComplete, ["succeeded"] = game.Succeeded, ["state"] = game.State,
            ["verified"] = verify, ["recentEvents"] = history, ["frames"] = frames
        };
        string? failure = null;
        if (stop != null && !stopped) failure = $"Event '{stop}' did not occur by tick {game.Tick}.";
        else if (flags.Contains("--expect-complete") && !(game.IsComplete && game.Succeeded))
            failure = $"Expected successful completion by tick {end}.";
        else if (expectation != null && expectation.Check(summary["state"]!.AsObject()) is { } mismatch)
        {
            summary["failure"] = mismatch;
            failure = $"Expectation failed for {expectation.ObjectId}.{expectation.Field} at tick {game.Tick}.";
        }
        if (save != null)
        {
            using var stream = new FileStream(save, FileMode.CreateNew, FileAccess.Write);
            using var writer = new Utf8JsonWriter(stream);
            summary.WriteTo(writer);
        }
        if (!trace) summary.Remove("frames");
        output.WriteLine(summary.ToJsonString());
        if (failure == null) return 0;
        error.WriteLine(failure);
        return 1;
    }

    private sealed record Expectation(string ObjectId, string Field, JsonNode? Expected)
    {
        public static Expectation Parse(string text)
        {
            int dot = text.IndexOf('.');
            int equal = text.IndexOf('=');
            if (dot < 1 || equal <= dot + 1 || equal == text.Length - 1)
                throw new ArgumentException("Expected --expect OBJECT.FIELD=JSON.");
            return new(text[..dot], text[(dot + 1)..equal], JsonNode.Parse(text[(equal + 1)..]));
        }

        public JsonObject? Check(JsonObject state)
        {
            JsonNode? value = null;
            bool found = state[ObjectId] is JsonObject fields && fields.TryGetPropertyValue(Field, out value);
            if (found && JsonNode.DeepEquals(value, Expected)) return null;
            return new JsonObject
            {
                ["objectId"] = ObjectId, ["field"] = Field, ["expected"] = Expected, ["actual"] = value?.DeepClone(),
                ["missing"] = !found
            };
        }
    }

    private static Replay<GameInput> ReadInputs(string path)
    {
        if (JsonNode.Parse(File.ReadAllText(path), documentOptions: new() { AllowDuplicateProperties = false }) is not JsonArray array)
            throw new InvalidDataException("Expected a JSON array of replay inputs.");
        var inputs = new List<ScheduledInput<GameInput>>();
        foreach (var node in array)
        {
            if (node is not JsonObject item || item.Count != 2)
                throw new InvalidDataException("A replay entry needs tick and input.");
            int tick = TraceData.Required<int>(item["tick"], "tick");
            if (tick > TraceData.MaxTick) throw new InvalidDataException($"Replay exceeds {TraceData.MaxTick} ticks.");
            inputs.Add(new(tick, TraceData.Input(item["input"])));
        }
        return new Replay<GameInput>(inputs.ToArray());
    }
}
