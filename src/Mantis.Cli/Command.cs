using System.Reflection;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;
using Mantis.Core;
using Mantis.LockedGate;

namespace Mantis.Cli;

public static class Command
{
    // Preserve the prerelease suffix. AssemblyVersion drops it and build metadata can include a commit.
    internal static readonly string PackageVersion = typeof(Command).Assembly
        .GetCustomAttribute<AssemblyInformationalVersionAttribute>()!.InformationalVersion.Split('+')[0];

    private const string Help = """
        Mantis · game development tools
          mantis --version
          mantis doctor [--project DIR] [--json]
          mantis new DIR [--title NAME]
          mantis prepare --project DIR [--target universal|web|desktop] [--check | --rebuild]
          mantis finishes --project DIR [--target desktop|web] [--size N] [--check]
          mantis bake --project DIR [--id NAME] [--check | --force] [--no-build]
          mantis check --project DIR
          mantis audit --project DIR [--from TRACE | --seed N] [--tick N] [--view 2d|3d]
                       [--width N] [--height N] [--no-build]
          mantis pick --project DIR [--from TRACE | --seed N] [--tick N] [--view 2d|3d] [--yaw R]
                      [--width N] [--height N] [--bookmark NAME] (--x X --y Y | --map FILE) [--no-build]
          mantis bookmark --project DIR [NAME --tick N [--view 2d|3d] [--yaw R] [--width N --height N] | NAME --delete]
          mantis run --project DIR [--seed N] [--until TICK] [--stop EVENT] [--replay FILE]
                     [--verify] [--save PATH | --segments DIR] [--expect-complete] [--expect OBJECT.FIELD=JSON]
                     [--json | --trace] [--no-build]
          mantis benchmark --project DIR --headless
          mantis benchmark --project DIR [--frames N] [--quality auto|review|standard|cinematic] [--windowed] [--trace FILE.json]
          mantis capture --project DIR --out FILE.png [--tick N] [--quality PRESET] [--pass NAME] [--x X --y Y]
                         [--draw all|colliders,contacts,joints,navmesh,routes,sight,sounds,lights,shapes]
          mantis step --from TRACE --tick N [--by M]
          mantis run [locked-gate] [--until TICK] [--delay TICKS] [--replay FILE]
                     [--stop EVENT] [--save PATH] [--verify] [--expect-complete] [--json | --trace]
          mantis compare BEFORE AFTER
          mantis inspect TRACE OBJECT --tick N
          mantis play --project DIR [--bind OLD=NEW,...|reset] [--swap FIRST=SECOND,...]
                      [--player N] [--watch [--reload-captures DIR]] [--record-audio FILE.wav]
                      [--trace FILE.json] [--draw VIEWS] [--join INVITATION]
          mantis play [locked-gate|breach] [--view 2d|3d] [--from TRACE]
          mantis sequence --project DIR --out DIR [--tick N] [--until N] [--stride N] [--from TRACE] [--pass NAME]
                          [--audio FILE.wav] [--draw VIEWS]
          mantis capture [locked-gate|breach] --out FILE.png [--tick N] [--view 2d|3d] [--from TRACE]
          mantis benchmark [--actors 100|1000] [--full] [--baseline FILE]
          mantis benchmark locked-gate|breach|tiles [--frames N] [--scale 1..8] [--view 2d|3d]
          mantis review BEFORE.json AFTER.json --out DIR [--tick N] [--view 2d|3d] [--web DIR]
                        [--before-pick FILE --after-pick FILE] [--project DIR]
          mantis export web --out DIR [--aot|--no-aot] [--assets files|embedded|packs]
          mantis export desktop --project DIR --out DIR [--target all|RID,...] [--archive] [--assets embedded|packs]
          mantis live --project DIR [--port N]
          mantis live --project DIR --out DIR [--update FILE] [--note TEXT]
          mantis mcp [--project DIR]

        Use --project DIR with play, capture, benchmark and export web for custom games.
        The CLI recognizes Game.csproj in the current directory. MCP requires explicit opt-in.
        A game-owned host, a folder with one executable project on Mantis.Native, takes prepare, finishes,
        check (its assets, without building or running it), play --watch (its own arguments, --watch replaced
        by --reload SIGNAL) and export desktop.
        Only build projects you trust. Trace commands work without project source.

        Replay the built-in inputs or a JSON array of {"tick":30,"input":"use"} entries.
        --bind             Move a command game control, e.g. KeyW=KeyI. Use reset to restore defaults.
        --join             Enter an online room with the invitation its server printed.
        --swap             Exchange two assigned controls, e.g. PadSouth=PadWest.
        --player N         Whose controls --bind and --swap change in a game for several players. Defaults to 1.
        --watch            Prepare edits to Art/ and Assets/ and reload them at the running tick.
                           Prints one JSON line per reload. Failed edits keep the last good version.
        --until            Stop after this tick. Defaults to the last input.
        --segments DIR     Save project frames in indexed segments up to tick 216000.
                           Single-file --save and --trace support up to tick 36000.
        --windowed         Benchmark the replay in real time in a window instead of one frame per tick offscreen.
        --trace FILE       Write where the time of the frames around the slowest ones went.
        --delay            Ticks between using the key and moving through the gate.
        --stop             Stop after the first matching event, e.g. gate-opened.
        --before-png FILE  Include a native capture of the earlier run in a review.
        --after-png FILE   Include a native capture of the newer run in a review.
        --save             Write the complete trace to a new file.
        --verify           Repeat and check every input, state and ordered event.
        audit              Inspect geometry and textures without a GPU. Invalid or incomplete scans return 1.
        pick               Report the object, source asset, material and visibility at a pixel without a GPU.
                           --map writes every pixel for review --before-pick and --after-pick.
        bookmark           List, save or delete named cameras in the project's cameras.json.
        --bookmark NAME    Use a saved camera with pick, audit or capture.
        finishes           Bake Art/finishes.json detail maps: 4K BC for desktop, 1K BC+ASTC for web.
                           Play, capture and export run it automatically when stale.
        bake               Trace indirect light for static surfaces and probes into Assets/Baked, on the CPU.
                           Only changed parts are traced again. --check returns 1 for missing or stale light.
        --force            Trace everything again, without the cache in obj/.
        prepare            Pack assets for universal (default), web or desktop. --check returns 1 for stale outputs.
                           --rebuild replaces generated files that no longer match their receipt.
        --target           Export each runtime from this machine: win-x64, win-arm64, linux-x64, linux-arm64,
                           osx-arm64, osx-x64 or osx (universal app). all exports all but win-arm64.
        live               Serve a page that follows the replay and swaps in each edit at the running tick.
                           --out writes one build for a static host and lists the changed files instead.
        --archive          Also write a .zip or .tar.gz per target with executable permissions.
        --assets           Embed Assets/ in the game or write asset packs beside it. Packs when Assets/packs.json exists.
        --expect-complete  Fail if the exit is not reached.
        --json             Print state and the 16 most recent events as JSON.
        --trace            Include every tick in JSON. Redirect to a file for comparison.
        compare            Print the first difference as JSON. Exit 1 if different.
        """;

    internal static readonly JsonSerializerOptions Json = new()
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

    public static int Execute(string[] args, TextWriter output, TextWriter error, bool discover = true, CancellationToken token = default)
    {
        try
        {
            if (args is ["--version"])
            {
                output.WriteLine(PackageVersion);
                return 0;
            }
            // A project's own arguments after play are its own business.
            if (args is [not "play", .., "--help" or "-h"])
            {
                output.WriteLine(Help);
                return 0;
            }
            if (GameProject.Dispatch(ref args, output, error, discover, token) is int code) return code;
            switch (args)
            {
                case [] or ["--help"] or ["-h"] or ["help"] or ["run", "--help"]:
                    output.WriteLine(Help);
                    return 0;
                case ["run", .. var options]:
                    return Run(options, output, error);
                case ["mcp"]:
                    return AgentServer.Serve(Console.In, output, error);
                case ["step", .. var step]:
                    int from = Array.IndexOf(step, "--from");
                    return Step.Execute(step, output, from >= 0 && from + 1 < step.Length && ProjectTrace.IsProject(step[from + 1]));
                case ["review", .. var review]:
                    if (review.Length >= 2 && ProjectTrace.IsProject(review[0]))
                        return ReviewPage.ExecuteProject(review, output);
                    return ReviewPage.Execute(review, output);
                case ["benchmark", .. var bench] when bench.Length == 0 || bench[0].StartsWith("--", StringComparison.Ordinal):
                    return Mantis.Benchmarks.TileBenchmark.Execute(bench, output, error);
                case ["capture" or "play" or "benchmark" or "export", ..]:
                    return Hosts.Execute(args, output, error);
                case ["inspect", var file, var id, "--tick", var tick]:
                    if (ProjectTrace.IsProject(file))
                        return ProjectTrace.Read(file).Inspect(id, Number(tick, 0, Mantis.Game.TraceArchive.MaxTick, "--tick"), output);
                    return Inspector.Inspect(ReadRun(file), id, Number(tick, 0, Headless.MaxTick, "--tick"), output);
                case ["compare", var before, var after]:
                    if (ProjectTrace.IsProject(before))
                    {
                        var change = ProjectTrace.Difference(ProjectTrace.Read(before), ProjectTrace.Read(after));
                        output.WriteLine(JsonSerializer.Serialize(new { equal = change == null, difference = change }));
                        return change == null ? 0 : 1;
                    }
                    return Compare(ReadRun(before).Frames!, ReadRun(after).Frames!, output);
                default:
                    throw new ArgumentException("Invalid command or arguments. See --help.");
            }
        }
        catch (Exception e) when (e is ArgumentException or IOException or UnauthorizedAccessException or JsonException or InvalidDataException or System.Xml.XmlException)
        {
            error.WriteLine($"mantis: {e.Message}");
            return 2;
        }
    }

    private static int Run(string[] args, TextWriter output, TextWriter error)
    {
        int delay = GateGame.DefaultDelay;
        int? until = null;
        string? path = null, save = null, stop = null;
        bool json = false, trace = false, verify = false, expectComplete = false;
        var seen = new HashSet<string>();
        for (int i = args.FirstOrDefault() == Headless.Scenario ? 1 : 0; i < args.Length; i++)
        {
            string option = args[i];
            if (!seen.Add(option))
                throw new ArgumentException($"Repeated option '{option}'.");

            switch (option)
            {
                case "--stop": stop = Next(); break;
                case "--save": save = Next(); break;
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
        var result = Headless.Run(replay, delay, end, trace || verify || save is not null, stop);
        if (verify)
        {
            var repeat = Headless.Run(replay, delay, end, record: true, stop);
            if (Comparison.FirstDifference(result.Frames!, repeat.Frames!) is { } difference)
            {
                output.WriteLine(JsonSerializer.Serialize(new { verified = false, difference }, Json));
                return 1;
            }
        }

        result = result with { Verified = verify };
        if (save is not null)
        {
            using var stream = new FileStream(save, FileMode.CreateNew, FileAccess.Write);
            JsonSerializer.Serialize(stream, result, Json);
        }

        if (json || trace)
            output.WriteLine(JsonSerializer.Serialize(result with { Frames = trace ? result.Frames : null }, Json));
        else
            Print(result, verify, output);

        if (stop is not null && !result.RecentEvents.Any(e => e.Tick == result.Tick && e.Event.Kind == stop))
        {
            error.WriteLine($"mantis: event '{stop}' did not occur by tick {result.Tick}.");
            return 1;
        }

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

    internal static Replay<GateInput> ReadReplay(string? path)
    {
        if (path is null) return GateSession.Reference;
        using var stream = File.OpenRead(path);
        var inputs = JsonSerializer.Deserialize<ScheduledInput<GateInput>[]>(stream, Json)
            ?? throw new JsonException("Expected a JSON array of inputs.");
        var replay = new Replay<GateInput>(inputs);
        if (replay.LastTick > Headless.MaxTick)
            throw new ArgumentException($"Replay exceeds {Headless.MaxTick} ticks.");
        return replay;
    }

    internal static RunResult ReadRun(string path)
    {
        using var stream = File.OpenRead(path);
        var run = JsonSerializer.Deserialize<RunResult>(stream, Json);
        if (run is not
            {
                Scenario: Headless.Scenario, TicksPerSecond: GateGame.TicksPerSecond,
                Tick: >= 0 and <= Headless.MaxTick, Delay: >= 1 and <= 1_000_000, Frames: { Length: > 0 } frames
            }
            || frames.Length - 1 != run.Tick || frames[^1].State != run.State)
            throw new JsonException($"Expected a complete locked-gate --trace in '{path}'.");

        for (int i = 0; i < frames.Length; i++)
            if (frames[i].Tick != i)
                throw new JsonException($"Missing or out-of-order tick {i} in '{path}'.");
        return run;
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
