using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;
using Mantis.Core;
using Mantis.LockedGate;

namespace Mantis.Cli;

public static class Command
{
    private const string Help = """
        Mantis · headless runner
          mantis run [locked-gate] [--until TICK] [--delay TICKS] [--replay FILE]
                     [--verify] [--expect-complete] [--json | --trace]
          mantis compare BEFORE.json AFTER.json

        Replay the built-in inputs or a JSON array of {"tick":30,"input":"use"} entries.
        --until            Stop after this tick (0..36000). Defaults to the last input.
        --delay            Ticks between using the key and moving through the gate.
        --verify           Repeat and check every input, state and ordered event.
        --expect-complete  Fail if the exit is not reached.
        --json             Print state and the 16 most recent events as JSON.
        --trace            Include every tick in JSON. Redirect to a file for comparison.
        compare            Print the first difference as JSON. Exit 1 if different.
        """;

    private static readonly JsonSerializerOptions Json = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        Converters = { new EnumNameConverter<GateInput>(), new EnumNameConverter<GatePhase>(), new EnumNameConverter<KeyStatus>() },
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
        RespectRequiredConstructorParameters = true,
        RespectNullableAnnotations = true,
        AllowDuplicateProperties = false,
        // Structs can deserialize via a parameterless constructor. Require all their
        // fields so a missing input or state value cannot silently become zero.
        TypeInfoResolver = new DefaultJsonTypeInfoResolver().WithAddedModifier(info =>
        {
            if (info.Kind == JsonTypeInfoKind.Object && info.Type.IsValueType)
                foreach (var property in info.Properties)
                    property.IsRequired = true;
        })
    };

    public static int Execute(string[] args, TextWriter output, TextWriter error)
    {
        try
        {
            switch (args)
            {
                case [] or ["--help"] or ["-h"] or ["help"] or ["run", "--help"]:
                    output.WriteLine(Help);
                    return 0;
                case ["run", .. var options]:
                    return Run(options, output, error);
                case ["compare", var before, var after]:
                    return Compare(ReadTrace(before), ReadTrace(after), output);
                default:
                    throw new ArgumentException("Expected 'run' or 'compare BEFORE.json AFTER.json'. See --help.");
            }
        }
        catch (Exception e) when (e is ArgumentException or IOException or UnauthorizedAccessException or JsonException)
        {
            error.WriteLine($"mantis: {e.Message}");
            return 2;
        }
    }

    private static int Run(string[] args, TextWriter output, TextWriter error)
    {
        int delay = GateGame.DefaultDelay;
        int? until = null;
        string? path = null;
        bool json = false, trace = false, verify = false, expectComplete = false;
        var seen = new HashSet<string>();
        for (int i = args.FirstOrDefault() == Headless.Scenario ? 1 : 0; i < args.Length; i++)
        {
            string option = args[i];
            if (!seen.Add(option))
                throw new ArgumentException($"Repeated option '{option}'.");

            switch (option)
            {
                case "--json": json = true; break;
                case "--trace": trace = true; break;
                case "--verify": verify = true; break;
                case "--expect-complete": expectComplete = true; break;
                case "--until": until = Number(Next(), 0, Headless.MaxTick, option); break;
                case "--delay": delay = Number(Next(), 1, 1_000_000, option); break;
                case "--replay": path = Next(); break;
                default: throw new ArgumentException($"Unknown option or scenario '{option}'. See --help.");
            }

            string Next() => ++i < args.Length && !args[i].StartsWith("--", StringComparison.Ordinal)
                ? args[i] : throw new ArgumentException($"Missing value for {option}.");
        }

        if (json && trace)
            throw new ArgumentException("Choose either --json or --trace.");

        var replay = ReadReplay(path);
        int end = until ?? replay.LastTick;
        var result = Headless.Run(replay, delay, end, trace || verify);
        if (verify)
        {
            var repeat = Headless.Run(replay, delay, end, record: true);
            if (Comparison.FirstDifference(result.Frames!, repeat.Frames!) is { } difference)
            {
                output.WriteLine(JsonSerializer.Serialize(new { verified = false, difference }, Json));
                return 1;
            }
        }

        if (json || trace)
            output.WriteLine(JsonSerializer.Serialize(result with { Verified = verify, Frames = trace ? result.Frames : null }, Json));
        else
            Print(result, verify, output);

        if (expectComplete && !result.State.Completed)
        {
            error.WriteLine($"mantis: expected completion by tick {end}, player at ({result.State.X}, {result.State.Y}).");
            return 1;
        }
        return 0;
    }

    private static int Number(string value, int min, int max, string option) =>
        int.TryParse(value, out int n) && n >= min && n <= max
            ? n : throw new ArgumentException($"{option} expects an integer from {min} to {max}.");

    private static Replay<GateInput> ReadReplay(string? path)
    {
        using var stream = path is null
            ? typeof(Command).Assembly.GetManifestResourceStream("locked-gate.json")!
            : File.OpenRead(path);
        var inputs = JsonSerializer.Deserialize<ScheduledInput<GateInput>[]>(stream, Json)
            ?? throw new JsonException("Expected a JSON array of inputs.");
        var replay = new Replay<GateInput>(inputs);
        if (replay.LastTick > Headless.MaxTick)
            throw new ArgumentException($"Replay exceeds {Headless.MaxTick} ticks.");
        return replay;
    }

    private static Frame[] ReadTrace(string path)
    {
        using var stream = File.OpenRead(path);
        var run = JsonSerializer.Deserialize<RunResult>(stream, Json);
        if (run is not
            {
                Scenario: Headless.Scenario, TicksPerSecond: GateGame.TicksPerSecond,
                Tick: >= 0 and <= Headless.MaxTick, Frames: { Length: > 0 } frames
            }
            || frames.Length - 1 != run.Tick || frames[^1].State != run.State)
            throw new JsonException($"Expected a complete locked-gate --trace in '{path}'.");

        for (int i = 0; i < frames.Length; i++)
            if (frames[i].Tick != i)
                throw new JsonException($"Missing or out-of-order tick {i} in '{path}'.");
        return frames;
    }

    private static int Compare(Frame[] before, Frame[] after, TextWriter output)
    {
        var difference = Comparison.FirstDifference(before, after);
        output.WriteLine(JsonSerializer.Serialize(new { equal = difference is null, difference }, Json));
        return difference is null ? 0 : 1;
    }

    private static void Print(RunResult run, bool verified, TextWriter output)
    {
        var state = run.State;
        output.WriteLine($"Mantis · {run.Scenario} · tick {run.Tick} · {(state.Completed ? "complete" : "in progress")}");
        for (int y = 0; y < GateMap.Height; y++)
        {
            for (int x = 0; x < GateMap.Width; x++)
            {
                char tile = GateMap.TileAt(x, y) switch
                {
                    'P' => '.',
                    'G' when state.Gate == GatePhase.Open => '.',
                    'K' when state.Key != KeyStatus.OnFloor => '.',
                    var cell => cell
                };
                output.Write((state.X, state.Y) == (x, y) ? 'P' : tile);
            }
            output.WriteLine();
        }
        string schedule = state.OpensAt is int opensAt ? $" (open from tick {opensAt})" : "";
        output.WriteLine($"Player ({state.X}, {state.Y}) · key {state.Key} · gate {state.Gate}{schedule}");
        foreach (var (tick, item) in run.RecentEvents)
            output.WriteLine($"{tick,5}  {item.Kind,-16} {item.ObjectId}{(item.Reason is null ? "" : $" ({item.Reason})")}");
        if (verified)
            output.WriteLine($"Verified ticks 0–{run.Tick} against a second run.");
    }
}
