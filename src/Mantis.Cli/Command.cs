using System.Reflection;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;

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
          mantis new DIR [--template duck-rescue|first-person|third-person|platformer|top-down|driving] [--title NAME]
          mantis docs [GUIDE[#SECTION] | TYPE[.MEMBER] | search WORDS] [--all] [--json]
          mantis prepare --project DIR [--target universal|web|desktop|phone] [--check | --rebuild]
          mantis finishes --project DIR [--target desktop|web|phone] [--size N] [--check]
          mantis bake --project DIR [--id NAME] [--check | --force] [--no-build]
          mantis check --project DIR
          mantis audit --project DIR [--from TRACE | --seed N] [--tick N] [--view 2d|3d]
                       [--width N] [--height N] [--no-build]
          mantis pick --project DIR [--from TRACE | --seed N] [--tick N] [--view 2d|3d] [--yaw R]
                      [--width N] [--height N] [--bookmark NAME] (--x X --y Y | --map FILE) [--no-build]
          mantis bookmark --project DIR [NAME --tick N [--view 2d|3d] [--yaw R] [--width N --height N] | NAME --delete]
          mantis run --project DIR [--seed N] [--until TICK] [--stop EVENT] [--replay FILE]
                     [--verify] [--save PATH | --segments DIR] [--expect-complete] [--expect OBJECT[.FIELD]=JSON]
                     [--json | --trace] [--no-build]
          mantis score --project DIR [RUN | --save FILE] [--seed N|any] [--seconds N] [--max-ticks N] [--no-build]
          mantis benchmark --project DIR --headless
          mantis benchmark --project DIR [--frames N] [--quality auto|review|standard|cinematic] [--windowed] [--trace FILE.json]
          mantis capture --project DIR --out FILE.png [--tick N] [--quality PRESET] [--pass NAME] [--x X --y Y]
                         [--draw all|colliders,contacts,joints,navmesh,routes,sight,sounds,lights,shapes]
          mantis step --from TRACE --tick N [--by M]
          mantis compare BEFORE AFTER
          mantis inspect TRACE OBJECT --tick N
          mantis play --project DIR [--bind OLD=NEW,...|reset] [--swap FIRST=SECOND,...]
                      [--player N] [--watch [--reload-captures DIR]] [--record-audio FILE.wav]
                      [--trace FILE.json] [--draw VIEWS] [--join INVITATION]
          mantis play --project DIR --steps FILE|JSON [--from TRACE [--tick N]] [--seed N] [--object ID]
                      [--save PATH] [--route FILE]
          mantis sequence --project DIR --out DIR [--tick N] [--until N] [--stride N] [--from TRACE] [--pass NAME]
                          [--audio FILE.wav] [--draw VIEWS]
          mantis review BEFORE.json AFTER.json --out DIR [--tick N] [--view 2d|3d] [--web DIR]
                        [--before-pick FILE --after-pick FILE] [--project DIR]
          mantis export web --project DIR --out DIR [--player] [--aot|--no-aot] [--assets files|embedded|packs]
          mantis export desktop --project DIR --out DIR [--target all|RID,...] [--archive] [--assets embedded|packs]
          mantis export android --project DIR --out DIR [--target android-arm64,android-x64]
          mantis export ios --project DIR --out DIR [--target ios-arm64|iossimulator-arm64|iossimulator-x64]
          mantis export checker --project DIR --out DIR [--target linux-x64|linux-arm64|win-x64|win-arm64|osx-arm64|osx-x64]
          mantis live --project DIR [--port N]
          mantis live --project DIR --out DIR [--update FILE] [--note TEXT]
          mantis mcp --project DIR

        Without --project, the CLI uses the Game.csproj of the current directory. MCP requires explicit opt-in.
        A game-owned host, a folder with one executable project on Mantis.Native, takes prepare, finishes,
        check (its assets, without building or running it), play --watch (its own arguments, --watch replaced
        by --reload SIGNAL) and export desktop.
        Only build projects you trust. Trace commands work without project source.

        Runs replay the game's own inputs, or with --replay a JSON array of {"tick":30,"input":"use"} entries.
        docs               List, search and read the guides, examples and classes of this version, without a network.
        --bind             Move a command game control, e.g. KeyW=KeyI. Use reset to restore defaults.
        --join             Enter an online room with the invitation its server printed.
        --swap             Exchange two assigned controls, e.g. PadSouth=PadWest.
        --steps            Play without a window: walk to places, look at things and press buttons, e.g.
                           '[{"walkTo":"door"},{"press":["interact"]}]'. Goes on from the end of --from and prints
                           what happened. --route writes a file for run --replay and the game. See docs agent-play.
        --player N         Whose controls --bind and --swap change in a game for several players. Defaults to 1.
        --watch            Prepare edits to Art/ and Assets/ and reload them at the running tick.
                           Prints one JSON line per reload. Failed edits keep the last good version.
        --until            Stop after this tick. Defaults to the last input.
        --segments DIR     Save project frames in indexed segments up to tick 216000.
                           Single-file --save and --trace support up to tick 36000.
        --windowed         Benchmark the replay in real time in a window instead of one frame per tick offscreen.
        --trace FILE       Write where the time of the frames around the slowest ones went.
        --stop             Stop after the first matching event, e.g. gate-opened.
        --before-png FILE  Include a native capture of the earlier run in a review.
        --after-png FILE   Include a native capture of the newer run in a review.
        --save             Write the complete trace to a new file.
        --verify           Repeat and check every input, state and ordered event.
        audit              Inspect geometry and textures without a GPU, and find faces that overlap and flicker.
                           Invalid or incomplete scans return 1.
        pick               Report the object, source asset, material and visibility at a pixel without a GPU.
                           --map writes every pixel for review --before-pick and --after-pick.
        bookmark           List, save or delete named cameras in the project's cameras.json.
        --bookmark NAME    Use a saved camera with pick, audit or capture.
        finishes           Bake Art/finishes.json detail maps: 4K BC for desktop, 1K BC+ASTC for web, 1K ASTC for phone.
                           Play, capture and export run it automatically when stale.
        bake               Trace indirect light for static surfaces and probes into Assets/Baked, on the CPU.
                           Only changed parts are traced again. --check returns 1 for missing or stale light.
        --force            Trace everything again, without the cache in obj/.
        score              Play the inputs of a run that a player sent and accept only the score they give. Without RUN it
                           checks the game's own replay, which --save writes as a run. Returns 1 for a refused run.
        export checker     Write the same check as one program for a server. See docs high-scores.
        playtest           Play the game's replay and report likely faults as JSON: crashes, flicker, black pictures, surfaces
                           that overlap or face the wrong way, broken sound, slow spots and a stuck player. Writes a sheet of
                           pictures over time. Three players who know only the goal that the game shows also try it,
                           or as many as --players says. In an online game, or with --cheater on, a cheating player
                           looks for what the rules let through. --web also loads the exported page. Returns 1 when it finds a fault.
        prepare            Pack assets for universal (default), web, desktop or phone. --check returns 1 for stale outputs.
                           --rebuild replaces generated files that no longer match their receipt.
        --target           Export each runtime from this machine: win-x64, win-arm64, linux-x64, linux-arm64,
                           osx-arm64, osx-x64 or osx (universal app). all exports all but win-arm64.
                           Phones default to android-arm64 and ios-arm64. The others are for emulators and simulators.
        live               Serve a page that follows the replay and swaps in each edit at the running tick.
                           --out writes one build for a static host and lists the changed files instead.
        --player           Export the page for players: the game alone, without replay and debug controls. The files in
                           the project's Web/ folder become the page.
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
            if (args is ["docs", .. var docs]) return Guides.Execute(docs, output);
            if (GameProject.Dispatch(ref args, output, error, discover, token) is int code) return code;
            switch (args)
            {
                case [] or ["--help"] or ["-h"] or ["help"] or ["run", "--help"]:
                    output.WriteLine(Help);
                    return 0;
                case ["step", .. var step]:
                    return Step.Execute(step, output);
                case ["review", .. var review]:
                    return ReviewPage.Execute(review, output);
                case ["inspect", var file, var id, "--tick", var tick]:
                    return ProjectTrace.Read(file).Inspect(id, Number(tick, 0, Mantis.Game.TraceArchive.MaxTick, "--tick"), output);
                case ["compare", var before, var after]:
                    var change = ProjectTrace.Difference(ProjectTrace.Read(before), ProjectTrace.Read(after));
                    output.WriteLine(JsonSerializer.Serialize(new { equal = change == null, difference = change }));
                    return change == null ? 0 : 1;
                case ["run" or "play" or "capture" or "benchmark" or "sequence" or "export" or "mcp" or "check" or "audit" or "pick" or "bookmark" or "bake" or "live" or "playtest" or "score", ..]:
                    throw new ArgumentException($"No game to {args[0]}. Add --project DIR or start in a folder with a Game.csproj. " +
                        "Create one with 'mantis new DIR', or try samples/LockedGate in the engine's repository.");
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

    private static int Number(string value, int min, int max, string option) =>
        int.TryParse(value, out int n) && n >= min && n <= max
            ? n : throw new ArgumentException($"{option} expects an integer from {min} to {max}.");
}
