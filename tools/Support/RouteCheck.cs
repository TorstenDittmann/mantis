using System.Diagnostics;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace Mantis.Tools;

/// <summary>A refused route, record or command. The tool reports it and exits with code 2.</summary>
public sealed class RouteError(string message) : Exception(message);

/// <summary>
/// Record a showcase route on one device and find where a later revision first changed its pixels or its pass costs.
/// A record holds every frame of the route, the debug channels the route names, a benchmark of each segment and the
/// hardware that drew them. A comparison walks two records in route order. See docs/route-checks.md.
/// </summary>
public static class RouteCheck
{
    public const string RouteFormat = "mantis.route/1";
    public const string RecordFormat = "mantis.route-record/1";
    public const string ComparisonFormat = "mantis.route-comparison/1";
    private static readonly string[] Presets = ["review", "standard", "cinematic"];
    private static readonly string[] Channels = ["albedo", "normals", "roughness", "depth", "ids", "direct", "indirect", "reflections", "shadows", "overdraw", "probes"];
    // Benchmark pass keys that predate the render plan's stage names.
    private static readonly Dictionary<string, string> StageOfPass = new() { ["color"] = "opaque", ["overlay"] = "hud" };
    private static readonly JsonSerializerOptions Indented = new() { WriteIndented = true };

    private const string Usage = """
        usage: route_check {record,compare} ...
          record ROUTE.json --out DIR [--cli MANTIS] [--project DIR] [--revision REV] [--width N --height N]
                 [--os OS] [--driver-version V] [--confirm-physical] [--note TEXT]
          compare BASELINE CANDIDATE [--out DIR] [--cross-device] [--tolerance R G B A] [--failed-pixels N]
                  [--ratio F] [--min-ms F]
        """;

    /// <summary>Runs a Mantis CLI command and returns its standard output. Tests replace it.</summary>
    public static Func<IReadOnlyList<string>, byte[]> Runner { get; set; } = Execute;

    /// <summary>Describes the machine for a record. Tests replace it.</summary>
    public static Func<JsonObject> Machine { get; set; } = DescribeMachine;

    public static int Main(IReadOnlyList<string> argv, TextWriter output, TextWriter error)
    {
        Options options;
        try
        {
            options = Options.Parse(argv);
        }
        catch (ArgumentException e)
        {
            error.WriteLine(Usage.TrimEnd());
            error.WriteLine($"route_check: error: {e.Message}");
            return 2;
        }
        try
        {
            if (options.Command == "record")
            {
                var record = Record(options, error);
                output.WriteLine(Summary(record).ToJsonString());
                return 0;
            }
            var report = Compare(options);
            output.WriteLine(report.ToJsonString());
            return Is(report["verdict"], "passed") ? 0 : 1;
        }
        catch (Exception e) when (e is RouteError or IOException or UnauthorizedAccessException or JsonException
            or InvalidDataException or KeyNotFoundException or InvalidOperationException or FormatException
            or System.ComponentModel.Win32Exception)
        {
            error.WriteLine($"Route check error: {e.Message}");
            return 2;
        }
    }

    private static void Require(bool condition, string message)
    {
        if (!condition)
            throw new RouteError(message);
    }

    private static bool Is(JsonNode? node, string text) =>
        node is JsonValue v && v.GetValueKind() == JsonValueKind.String && v.GetValue<string>() == text;

    private static string Text(JsonNode? node, string what) =>
        node is JsonValue v && v.GetValueKind() == JsonValueKind.String && !string.IsNullOrWhiteSpace(v.GetValue<string>())
            ? v.GetValue<string>() : throw new RouteError($"Expected text for {what}");

    private static int Int(JsonNode? node, string what, int min = 0, int max = int.MaxValue) =>
        node is JsonValue v && v.TryGetValue(out int n) && n >= min && n <= max ? n
            : throw new RouteError($"Expected {what} to be an integer from {min} to {max}");

    private static double Number(JsonNode? node, string what) =>
        node is JsonValue v && v.GetValueKind() == JsonValueKind.Number && double.IsFinite(v.GetValue<double>()) ? v.GetValue<double>()
            : throw new RouteError($"Expected {what} to be a number");

    private static double? Optional(JsonNode? node) =>
        node is JsonValue v && v.GetValueKind() == JsonValueKind.Number ? v.GetValue<double>() : null;

    public static string Sha(byte[] data) => Convert.ToHexStringLower(SHA256.HashData(data));

    private static JsonObject Read(string path) =>
        JsonNode.Parse(File.ReadAllBytes(path)) as JsonObject ?? throw new RouteError($"Expected a JSON object in {path}");

    private static void Write(string path, JsonNode node)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, node.ToJsonString(Indented) + "\n");
    }

    private static string Invariant(double value) => value.ToString("R", CultureInfo.InvariantCulture);

    // ---------------------------------------------------------------- Routes

    /// <summary>A validated route. Settings holds every field two comparable records must share.</summary>
    private sealed record Route(string Name, string Project, string? Trace, JsonObject Settings)
    {
        public string Quality => Settings["quality"]!.GetValue<string>();
        public int Width => Settings["width"]!.GetValue<int>();
        public int Height => Settings["height"]!.GetValue<int>();
        public JsonArray Segments => Settings["segments"]!.AsArray();
        public IEnumerable<string> Passes => Settings["passes"]!.AsArray().Select(p => p!.GetValue<string>());
    }

    private static Route LoadRoute(string file, Options args)
    {
        var route = Read(file);
        var directory = Path.GetDirectoryName(Path.GetFullPath(file))!;
        Require(Is(route["format"], RouteFormat), $"Expected a route with format {RouteFormat}");
        var name = Text(route["name"], "name");
        var project = Path.GetFullPath(args.Project ?? Path.Combine(directory, Text(route["project"], "project")));
        Require(Directory.Exists(project), $"No project directory at {project}");
        var quality = Text(route["quality"], "quality");
        Require(Presets.Contains(quality), "A route needs a fixed review, standard or cinematic preset");
        int width = args.Width ?? Int(route["width"], "width", 320, 4096), height = args.Height ?? Int(route["height"], "height", 180, 4096);
        Require(width is >= 320 and <= 4096 && height is >= 180 and <= 4096, "Frames are 320 to 4096 wide and 180 to 4096 high");
        var view = route["view"] is null ? "3d" : Text(route["view"], "view");
        Require(view is "2d" or "3d", "view is 2d or 3d");
        var yaw = route["yaw"] is null ? 0 : Number(route["yaw"], "yaw");
        string? trace = route["from"] is null ? null : Path.GetFullPath(Path.Combine(directory, Text(route["from"], "from")));
        Require(trace is null || route["seed"] is null, "A route replays a trace or a seed, not both");
        Require(trace is null || File.Exists(trace), $"No trace at {trace}");
        var passes = route["passes"] is JsonArray p ? p.Select(n => Text(n, "pass")).ToList() : [];
        Require(passes.All(Channels.Contains) && passes.Distinct().Count() == passes.Count,
            $"Debug passes are distinct names among {string.Join(", ", Channels)}");
        Require(route["segments"] is JsonArray { Count: > 0 }, "A route needs at least one segment");
        var segments = new JsonArray();
        var names = new HashSet<string>();
        int previous = -1;
        foreach (var node in route["segments"]!.AsArray())
        {
            var label = Text(node?["name"], "segment name");
            Require(names.Add(label) && label.All(c => char.IsAsciiLetterOrDigit(c) || c is '-' or '_'),
                $"Segment names are unique letters, digits, '-' and '_': {label}");
            int tick = Int(node!["tick"], $"{label}.tick"), until = node["until"] is null ? tick : Int(node["until"], $"{label}.until");
            int stride = node["stride"] is null ? 1 : Int(node["stride"], $"{label}.stride", 1);
            Require(until >= tick && tick > previous, $"Segments run forward without overlap: {label}");
            Require(until > 0, $"{label} needs a tick after zero to measure");
            previous = until;
            segments.Add(new JsonObject { ["name"] = label, ["tick"] = tick, ["until"] = until, ["stride"] = stride });
        }
        var tolerance = route["tolerance"] is JsonArray t ? t.Select(n => Int(n, "tolerance", 0, 255)).ToArray() : [2, 2, 2, 0];
        Require(tolerance.Length == 4, "tolerance lists red, green, blue and alpha");
        var timing = route["timing"] as JsonObject;
        var settings = new JsonObject
        {
            ["name"] = name, ["quality"] = quality, ["width"] = width, ["height"] = height, ["view"] = view, ["yaw"] = yaw,
            ["seed"] = trace is null ? (route["seed"] is null ? 0 : Int(route["seed"], "seed", int.MinValue)) : null,
            ["traceSha256"] = trace is null ? null : Sha(File.ReadAllBytes(trace)),
            ["passes"] = new JsonArray([.. passes.Select(x => (JsonNode)x)]), ["segments"] = segments,
            ["tolerance"] = new JsonArray([.. tolerance.Select(x => (JsonNode)x)]),
            ["failedPixels"] = route["failedPixels"] is null ? 0 : Int(route["failedPixels"], "failedPixels"),
            ["timing"] = new JsonObject
            {
                ["ratio"] = timing?["ratio"] is null ? .25 : Number(timing["ratio"], "timing.ratio"),
                ["minMs"] = timing?["minMs"] is null ? 1.0 : Number(timing["minMs"], "timing.minMs"),
            },
        };
        return new Route(name, project, trace, settings);
    }

    // ---------------------------------------------------------------- Recording

    private static byte[] Execute(IReadOnlyList<string> command)
    {
        var start = new ProcessStartInfo(command[0], command.Skip(1)) { RedirectStandardOutput = true, UseShellExecute = false };
        using var process = Process.Start(start)!;
        using var output = new MemoryStream();
        var copy = process.StandardOutput.BaseStream.CopyToAsync(output);
        if (!process.WaitForExit(TimeSpan.FromHours(1)))
        {
            process.Kill(entireProcessTree: true);
            throw new RouteError($"'{string.Join(' ', command)}' ran for more than an hour");
        }
        copy.Wait();
        Require(process.ExitCode == 0, $"'{string.Join(' ', command)}' exited with {process.ExitCode}");
        return output.ToArray();
    }

    private static string? Git(string directory, params string[] args)
    {
        try
        {
            var start = new ProcessStartInfo("git", ["-C", directory, .. args]) { RedirectStandardOutput = true, RedirectStandardError = true };
            using var process = Process.Start(start)!;
            var text = process.StandardOutput.ReadToEnd().Trim();
            process.WaitForExit();
            return process.ExitCode == 0 ? text : null;
        }
        catch (System.ComponentModel.Win32Exception)
        {
            return null;
        }
    }

    /// <summary>The operating system, processor and memory of this machine. The adapter comes from the renderer.</summary>
    public static JsonObject DescribeMachine()
    {
        string? cpu = null;
        if (File.Exists("/proc/cpuinfo"))
            cpu = File.ReadLines("/proc/cpuinfo").FirstOrDefault(l => l.StartsWith("model name", StringComparison.Ordinal))?.Split(':', 2)[1].Trim();
        else if (OperatingSystem.IsMacOS())
            cpu = Command("sysctl", "-n", "machdep.cpu.brand_string");
        else if (OperatingSystem.IsWindows())
            cpu = Environment.GetEnvironmentVariable("PROCESSOR_IDENTIFIER");
        return new JsonObject
        {
            ["os"] = RuntimeInformation.OSDescription, ["architecture"] = RuntimeInformation.OSArchitecture.ToString().ToLowerInvariant(),
            ["processor"] = cpu, ["logicalProcessors"] = Environment.ProcessorCount,
            ["memoryBytes"] = GC.GetGCMemoryInfo().TotalAvailableMemoryBytes,
        };

        static string? Command(string file, params string[] args)
        {
            try
            {
                using var process = Process.Start(new ProcessStartInfo(file, args) { RedirectStandardOutput = true })!;
                var text = process.StandardOutput.ReadToEnd().Trim();
                process.WaitForExit();
                return process.ExitCode == 0 && text.Length > 0 ? text : null;
            }
            catch (System.ComponentModel.Win32Exception)
            {
                return null;
            }
        }
    }

    private static JsonObject Record(Options args, TextWriter log)
    {
        var route = LoadRoute(args.Route!, args);
        var output = Path.GetFullPath(args.Out!);
        Require(!Path.Exists(output), "Choose a new output directory");
        var revision = args.Revision;
        if (revision is null && Git(route.Project, "rev-parse", "HEAD") is { Length: 40 } head)
            revision = Git(route.Project, "status", "--porcelain", "--untracked-files=no") is "" ? head : head + "+dirty";
        Require(!string.IsNullOrWhiteSpace(revision), "Supply --revision: the project is not in a Git checkout");
        var cli = args.Cli ?? Environment.GetEnvironmentVariable("MANTIS_CLI") ?? "mantis";
        string[] prefix = cli.EndsWith(".dll", StringComparison.OrdinalIgnoreCase) ? ["dotnet", Path.GetFullPath(cli)] : [cli];
        var common = new List<string>
        {
            "--project", route.Project, "--quality", route.Quality, "--width", route.Width.ToString(CultureInfo.InvariantCulture),
            "--height", route.Height.ToString(CultureInfo.InvariantCulture), "--view", route.Settings["view"]!.GetValue<string>(),
            "--yaw", Invariant(route.Settings["yaw"]!.GetValue<double>()),
        };
        if (route.Trace is not null)
            common.AddRange(["--from", route.Trace]);
        else
            common.AddRange(["--seed", route.Settings["seed"]!.GetValue<int>().ToString(CultureInfo.InvariantCulture)]);
        JsonObject Invoke(string[] command) =>
            JsonNode.Parse(Runner([.. prefix, .. command, .. common])) as JsonObject ?? throw new RouteError($"{command[0]} printed no receipt");

        var work = output + ".partial";
        Require(!Path.Exists(work), $"Remove the unfinished recording at {work}");
        Directory.CreateDirectory(work);
        try
        {
            var record = Capture(args, route, work, Invoke, revision!, log);
            Directory.Move(work, output);
            return record;
        }
        catch
        {
            Directory.Delete(work, true);
            throw;
        }
    }

    private static JsonObject Capture(Options args, Route route, string work, Func<string[], JsonObject> Invoke, string revision, TextWriter log)
    {
        string? driver = null, build = null;
        var segments = new JsonArray();
        var index = 0;
        foreach (var node in route.Segments)
        {
            var segment = node!.AsObject();
            string name = segment["name"]!.GetValue<string>(), folder = $"{index++:00}-{name}";
            int tick = segment["tick"]!.GetValue<int>(), until = segment["until"]!.GetValue<int>(), stride = segment["stride"]!.GetValue<int>();
            var ticks = Enumerable.Range(0, (until - tick) / stride + 1).Select(i => tick + i * stride).ToArray();
            var channels = new JsonObject();
            foreach (var channel in new[] { "frame" }.Concat(route.Passes))
            {
                log.WriteLine($"route_check: {name} {channel} ticks {tick}-{ticks[^1]}");
                var directory = Path.Combine(work, "segments", folder, channel);
                string[] command = ["sequence", "--out", directory, "--tick", $"{tick}", "--until", $"{until}", "--stride", $"{stride}"];
                var receipt = Invoke(channel == "frame" ? command : [.. command, "--pass", channel]);
                Require(receipt["frames"]?.GetValue<int>() == ticks.Length && receipt["start"]?.GetValue<int>() == tick,
                    $"The {channel} sequence of {name} stopped early: is the route longer than the replay?");
                Require(channel == "frame" ? receipt["pass"] is null : Is(receipt["pass"], channel),
                    $"The {channel} sequence of {name} drew another channel. Does the CLI support sequence --pass?");
                Require(Is(receipt["quality"]?["preset"], route.Quality), $"The {channel} sequence of {name} changed quality");
                driver ??= Text(receipt["driver"], "driver");
                build ??= Text(receipt["build"], "build");
                Require(Is(receipt["driver"], driver) && Is(receipt["build"], build), "The driver or game build changed during the recording");
                var frames = new JsonArray();
                for (var i = 0; i < ticks.Length; i++)
                {
                    var png = Path.Combine(directory, $"{i:D6}.png");
                    var image = Png.Read(File.ReadAllBytes(png));
                    Require(image.Width == route.Width && image.Height == route.Height, $"{png} is not {route.Width} by {route.Height}");
                    frames.Add(new JsonObject
                    {
                        ["tick"] = ticks[i], ["file"] = Path.GetRelativePath(work, png).Replace('\\', '/'), ["sha256"] = Sha(File.ReadAllBytes(png)),
                    });
                }
                channels[channel] = new JsonObject { ["sequence"] = receipt, ["frames"] = frames };
            }
            // Measure exactly the segment's ticks: the benchmark advances one tick per measured frame.
            int start = Math.Max(tick - 1, 0), count = until - start;
            log.WriteLine($"route_check: {name} benchmark ticks {start + 1}-{until}");
            var benchmark = Invoke(["benchmark", "--tick", $"{start}", "--frames", $"{count}"]);
            Require(benchmark["measurements"]?["frames"]?.GetValue<int>() == count, $"The benchmark of {name} measured another frame count");
            Require(Is(benchmark["driver"], driver!) && Is(benchmark["build"], build!), "The driver or game build changed during the recording");
            Write(Path.Combine(work, "segments", folder, "benchmark.json"), benchmark);
            segments.Add(new JsonObject
            {
                ["name"] = name, ["folder"] = folder, ["tick"] = tick, ["until"] = until, ["stride"] = stride,
                ["channels"] = channels, ["benchmark"] = Measure(benchmark),
            });
        }
        var match = HardwareReference.Driver().Match(driver!);
        var adapter = match.Success ? match.Groups[2].Value : driver!;
        var source = HardwareReference.Software().IsMatch(adapter) ? "software" : args.ConfirmPhysical ? "operator-confirmed" : "unverified";
        var hardware = Machine();
        hardware["driver"] = driver;
        hardware["backend"] = match.Success ? match.Groups[1].Value.ToLowerInvariant() : null;
        hardware["adapter"] = adapter;
        hardware["driverVersion"] = args.DriverVersion;
        hardware["source"] = source;
        if (args.Os is not null)
            hardware["os"] = args.Os;
        Require(!(args.ConfirmPhysical && source == "software"), "A software adapter cannot be confirmed as physical hardware");
        var record = new JsonObject
        {
            ["format"] = RecordFormat, ["route"] = route.Settings.DeepClone(), ["routeSha256"] = Sha(Encoding.UTF8.GetBytes(route.Settings.ToJsonString())),
            ["revision"] = revision, ["build"] = build, ["recordedUtc"] = DateTimeOffset.UtcNow.ToString("yyyy-MM-dd'T'HH:mm:ss'Z'", CultureInfo.InvariantCulture),
            ["hardware"] = hardware, ["note"] = args.Note, ["segments"] = segments,
        };
        Write(Path.Combine(work, "record.json"), record);
        return record;
    }

    /// <summary>The comparable cost of one benchmark: frame percentiles, each stage's time and each pass's work.</summary>
    private static JsonObject Measure(JsonObject benchmark)
    {
        var m = benchmark["measurements"] as JsonObject ?? throw new RouteError("A benchmark printed no measurements");
        var gpu = Is(m["gpuStatus"], "timestamps");
        var stages = new JsonObject();
        if (gpu && m["gpuStages"] is JsonObject times)
            foreach (var (stage, value) in times)
                if (Optional(value) is { } ms)
                    stages[stage] = ms;
        if (!gpu && m["passes"] is JsonObject passes)
            foreach (var (pass, value) in passes)
                if (Optional(value?["cpuMs"]) is { } ms)
                    stages[StageOfPass.GetValueOrDefault(pass, pass)] = ms;
        var work = new JsonObject();
        if (m["lastFrame"]?["passes"] is JsonObject last)
            foreach (var (pass, value) in last)
                if (value is JsonObject counts)
                    work[StageOfPass.GetValueOrDefault(pass, pass)] = new JsonObject
                    {
                        ["drawCalls"] = counts["drawCalls"]?.DeepClone(), ["triangles"] = counts["triangles"]?.DeepClone(),
                        ["cascades"] = counts["cascades"]?.DeepClone(),
                    };
        return new JsonObject
        {
            ["frames"] = m["frames"]?.DeepClone(), ["clock"] = gpu ? "gpu" : "cpu", ["gpuStatus"] = m["gpuStatus"]?.DeepClone(),
            ["medianMs"] = m["medianMs"]?.DeepClone(), ["p95Ms"] = m["p95Ms"]?.DeepClone(), ["worstMs"] = m["worstMs"]?.DeepClone(),
            ["p99Ms"] = m["p99Ms"]?.DeepClone(), ["worstTick"] = m["worstTick"]?.DeepClone(),
            ["submissionMs"] = m["submissionMs"]?.DeepClone(), ["gpuStageSamples"] = m["gpuStageSamples"]?.DeepClone(),
            ["totalUploadBytes"] = m["totalUploadBytes"]?.DeepClone(), ["totalLocalLightBytes"] = m["totalLocalLightBytes"]?.DeepClone(),
            ["totalTransfers"] = m["totalTransfers"]?.DeepClone(),
            ["rendererModules"] = benchmark["rendererModules"]?.DeepClone(), ["sourceRevision"] = benchmark["sourceRevision"]?.DeepClone(),
            ["peakWorkingSetReason"] = m["peakWorkingSetReason"]?.DeepClone(),
            ["firstFrameMs"] = m["firstFrameMs"]?.DeepClone(), ["peakWorkingSetBytes"] = m["peakWorkingSetBytes"]?.DeepClone(),
            ["stages"] = stages, ["work"] = work, ["stageOrder"] = benchmark["stages"]?.DeepClone(), ["state"] = benchmark["state"]?.DeepClone(),
            ["tick"] = benchmark["tick"]?.DeepClone(),
        };
    }

    private static JsonObject Summary(JsonObject record) => new()
    {
        ["format"] = record["format"]?.DeepClone(), ["route"] = record["route"]?["name"]?.DeepClone(),
        ["revision"] = record["revision"]?.DeepClone(), ["hardware"] = record["hardware"]?.DeepClone(),
        ["segments"] = new JsonArray([.. record["segments"]!.AsArray().Select(s => (JsonNode)new JsonObject
        {
            ["name"] = s!["name"]!.DeepClone(), ["frames"] = s["channels"]!["frame"]!["frames"]!.AsArray().Count,
            ["medianMs"] = s["benchmark"]!["medianMs"]?.DeepClone(), ["stages"] = s["benchmark"]!["stages"]!.DeepClone(),
        })]),
    };

    // ---------------------------------------------------------------- Comparison

    private static (JsonObject Record, string Directory) LoadRecord(string directory)
    {
        var record = Read(Path.Combine(directory, "record.json"));
        Require(Is(record["format"], RecordFormat), $"Expected a {RecordFormat} record in {directory}");
        return (record, Path.GetFullPath(directory));
    }

    private sealed record Difference(int Failed, int Changed, int[]? Bounds, int[] Max, PngImage Heatmap);

    private static Difference Diff(PngImage a, PngImage b, int[] limits)
    {
        Require(a.Width == b.Width && a.Height == b.Height && a.Channels == b.Channels, "Frames differ in size");
        int area = a.Width * a.Height, channels = a.Channels, failed = 0, changed = 0;
        int x0 = int.MaxValue, y0 = int.MaxValue, x1 = -1, y1 = -1;
        var max = new int[4];
        var heat = new byte[area * 3];
        for (var i = 0; i < area; i++)
        {
            int peak = 0;
            var over = false;
            for (var c = 0; c < channels; c++)
            {
                var e = Math.Abs(a.Pixels[i * channels + c] - b.Pixels[i * channels + c]);
                max[c] = Math.Max(max[c], e);
                peak = Math.Max(peak, e);
                over |= e > limits[c];
            }
            if (peak > 0)
                changed++;
            // Red marks a pixel over the limits, green the largest error and blue a dimmed copy of the reference.
            heat[3 * i] = over ? (byte)255 : (byte)0;
            heat[3 * i + 1] = (byte)peak;
            heat[3 * i + 2] = (byte)(a.Pixels[i * channels] / 4);
            if (!over)
                continue;
            failed++;
            int x = i % a.Width, y = i / a.Width;
            (x0, y0, x1, y1) = (Math.Min(x0, x), Math.Min(y0, y), Math.Max(x1, x), Math.Max(y1, y));
        }
        return new(failed, changed, failed == 0 ? null : [x0, y0, x1 + 1, y1 + 1], max, new PngImage(a.Width, a.Height, 3, heat));
    }

    private static JsonArray Ints(IEnumerable<int> values) => new([.. values.Select(v => (JsonNode)v)]);

    private static JsonObject Device(JsonObject record)
    {
        var hardware = record["hardware"] as JsonObject ?? throw new RouteError("A record has no hardware");
        var device = new JsonObject();
        foreach (var key in new[] { "os", "architecture", "processor", "logicalProcessors", "driver", "adapter", "backend", "driverVersion" })
            device[key] = hardware[key]?.DeepClone();
        return device;
    }

    private static JsonObject Compare(Options args)
    {
        var (baseline, left) = LoadRecord(args.Baseline!);
        var (candidate, right) = LoadRecord(args.Candidate!);
        var settings = baseline["route"]!.AsObject();
        var shared = (JsonObject)settings.DeepClone();
        var other = (JsonObject)candidate["route"]!.DeepClone();
        foreach (var key in new[] { "tolerance", "failedPixels", "timing" })
        {
            shared.Remove(key);
            other.Remove(key);
        }
        Require(JsonNode.DeepEquals(shared, other), "The records follow different routes or settings. Record both with the same route file.");
        var sameDevice = JsonNode.DeepEquals(Device(baseline), Device(candidate));
        Require(sameDevice || args.CrossDevice, "The records come from different devices or drivers. Pass --cross-device to compare pixels only.");
        var limits = args.Tolerance ?? settings["tolerance"]!.AsArray().Select(n => n!.GetValue<int>()).ToArray();
        var allowed = args.FailedPixels ?? settings["failedPixels"]!.GetValue<int>();
        var ratio = args.Ratio ?? settings["timing"]!["ratio"]!.GetValue<double>();
        var minMs = args.MinMs ?? settings["timing"]!["minMs"]!.GetValue<double>();
        string? output = args.Out is null ? null : Path.GetFullPath(args.Out);
        Require(output is null || !Path.Exists(output), "Choose a new output directory");
        var pending = new List<(string Path, byte[] Data)>();

        JsonObject? firstFrame = null, firstPass = null, firstState = null;
        var visual = new JsonArray();
        var timing = new JsonArray();
        var segments = baseline["segments"]!.AsArray();
        for (var s = 0; s < segments.Count; s++)
        {
            JsonObject a = segments[s]!.AsObject(), b = candidate["segments"]![s]!.AsObject();
            var name = a["name"]!.GetValue<string>();
            var folder = a["folder"]!.GetValue<string>();

            // Pixels: walk the frames in order and report every channel over the limits.
            var channelNames = a["channels"]!.AsObject().Select(p => p.Key).ToList();
            var frameCount = a["channels"]!["frame"]!["frames"]!.AsArray().Count;
            for (var f = 0; f < frameCount; f++)
            {
                var tick = a["channels"]!["frame"]!["frames"]![f]!["tick"]!.GetValue<int>();
                var failedChannels = new JsonObject();
                foreach (var channel in channelNames)
                {
                    JsonObject fa = a["channels"]![channel]!["frames"]![f]!.AsObject(), fb = b["channels"]![channel]!["frames"]![f]!.AsObject();
                    if (Is(fa["sha256"], fb["sha256"]!.GetValue<string>()))
                        continue;
                    byte[] pa = Load(left, fa), pb = Load(right, fb);
                    var d = Diff(Png.Read(pa), Png.Read(pb), limits);
                    if (d.Failed <= allowed)
                        continue;
                    var stem = $"visual/{folder}/{tick:D6}-{channel}";
                    failedChannels[channel] = new JsonObject
                    {
                        ["failedPixels"] = d.Failed, ["changedPixels"] = d.Changed, ["failedBounds"] = Ints(d.Bounds!),
                        ["maxError"] = Ints(d.Max), ["difference"] = stem + "-difference.png",
                    };
                    pending.Add((stem + "-difference.png", Png.Write(d.Heatmap)));
                    if (firstFrame is null || Is(firstFrame["segment"], name) && firstFrame["tick"]!.GetValue<int>() == tick)
                    {
                        // Keep both images of the first changed frame beside the comparison.
                        pending.Add((stem + "-baseline.png", pa));
                        pending.Add((stem + "-candidate.png", pb));
                        failedChannels[channel]!["baseline"] = stem + "-baseline.png";
                        failedChannels[channel]!["candidate"] = stem + "-candidate.png";
                    }
                }
                if (failedChannels.Count == 0)
                    continue;
                var entry = new JsonObject
                {
                    ["segment"] = name, ["tick"] = tick, ["frame"] = f, ["channels"] = new JsonArray([.. failedChannels.Select(p => (JsonNode)p.Key)]),
                    ["details"] = failedChannels,
                };
                firstFrame ??= (JsonObject)entry.DeepClone();
                visual.Add(entry);
            }

            // Replay: a changed state at the end of a segment is a gameplay difference, not a rendering one.
            JsonObject ma = a["benchmark"]!.AsObject(), mb = b["benchmark"]!.AsObject();
            if (firstState is null && !JsonNode.DeepEquals(ma["state"], mb["state"]))
                firstState = new JsonObject { ["segment"] = name, ["tick"] = ma["tick"]?.DeepClone(), ["baseline"] = ma["state"]?.DeepClone(), ["candidate"] = mb["state"]?.DeepClone() };

            // Cost: every stage over both the relative and the absolute threshold, including new stages.
            var comparable = sameDevice && Is(ma["clock"], mb["clock"]!.GetValue<string>());
            var stages = new JsonArray();
            JsonObject? worst = null;
            var names = ma["stages"]!.AsObject().Select(p => p.Key).Union(mb["stages"]!.AsObject().Select(p => p.Key));
            foreach (var stage in names)
            {
                double? before = Optional(ma["stages"]![stage]), after = Optional(mb["stages"]![stage]);
                var delta = (after ?? 0) - (before ?? 0);
                var regressed = comparable && delta > minMs && (before is null || after > before * (1 + ratio));
                var row = new JsonObject
                {
                    ["stage"] = stage, ["baselineMs"] = before, ["candidateMs"] = after, ["deltaMs"] = Math.Round(delta, 4),
                    ["ratio"] = before is > 0 && after is not null ? Math.Round(after.Value / before.Value, 4) : null,
                    ["regressed"] = regressed, ["baselineWork"] = ma["work"]?[stage]?.DeepClone(), ["candidateWork"] = mb["work"]?[stage]?.DeepClone(),
                };
                stages.Add(row);
                if (regressed && (worst is null || delta > worst["deltaMs"]!.GetValue<double>()))
                    worst = row;
            }
            var frameRow = new JsonObject
            {
                ["segment"] = name, ["clock"] = ma["clock"]?.DeepClone(), ["comparable"] = comparable,
                ["medianMs"] = new JsonObject { ["baseline"] = ma["medianMs"]?.DeepClone(), ["candidate"] = mb["medianMs"]?.DeepClone() },
                ["p95Ms"] = new JsonObject { ["baseline"] = ma["p95Ms"]?.DeepClone(), ["candidate"] = mb["p95Ms"]?.DeepClone() },
                ["stages"] = stages,
            };
            timing.Add(frameRow);
            if (firstPass is null && worst is not null)
            {
                firstPass = (JsonObject)worst.DeepClone();
                firstPass["segment"] = name;
                firstPass["ticks"] = Ints([Math.Max(a["tick"]!.GetValue<int>(), 1), a["until"]!.GetValue<int>()]);
            }
        }

        var verdict = firstFrame is null && firstPass is null ? "passed" : "regressed";
        var report = new JsonObject
        {
            ["format"] = ComparisonFormat, ["verdict"] = verdict, ["route"] = settings["name"]?.DeepClone(),
            ["firstFrame"] = firstFrame, ["firstPass"] = firstPass, ["firstStateChange"] = firstState,
            ["thresholds"] = new JsonObject
            {
                ["tolerance"] = Ints(limits), ["failedPixels"] = allowed, ["ratio"] = ratio, ["minMs"] = minMs, ["timingJudged"] = sameDevice,
            },
            ["baseline"] = Side(baseline, left), ["candidate"] = Side(candidate, right), ["sameDevice"] = sameDevice,
            ["visual"] = visual, ["timing"] = timing,
        };
        if (output is not null)
        {
            var work = output + ".partial";
            Require(!Path.Exists(work), $"Remove the unfinished comparison at {work}");
            foreach (var (path, data) in pending)
            {
                Directory.CreateDirectory(Path.GetDirectoryName(Path.Combine(work, path))!);
                File.WriteAllBytes(Path.Combine(work, path), data);
            }
            // The comparison keeps both hardware records so the evidence survives the recordings.
            Directory.CreateDirectory(work);
            File.Copy(Path.Combine(left, "record.json"), Path.Combine(work, "baseline-record.json"));
            File.Copy(Path.Combine(right, "record.json"), Path.Combine(work, "candidate-record.json"));
            Write(Path.Combine(work, "comparison.json"), report);
            File.WriteAllText(Path.Combine(work, "summary.md"), Markdown(report));
            Directory.Move(work, output);
            report["path"] = output;
        }
        return report;
    }

    private static byte[] Load(string directory, JsonObject frame)
    {
        var path = Path.GetFullPath(Path.Combine(directory, frame["file"]!.GetValue<string>()));
        Require(path.StartsWith(directory + Path.DirectorySeparatorChar, StringComparison.Ordinal), $"Frame outside its record: {path}");
        var data = File.ReadAllBytes(path);
        Require(Sha(data) == frame["sha256"]!.GetValue<string>(), $"{path} changed after it was recorded");
        return data;
    }

    private static JsonObject Side(JsonObject record, string directory) => new()
    {
        ["path"] = directory, ["revision"] = record["revision"]?.DeepClone(), ["build"] = record["build"]?.DeepClone(),
        ["recordedUtc"] = record["recordedUtc"]?.DeepClone(), ["recordSha256"] = Sha(File.ReadAllBytes(Path.Combine(directory, "record.json"))),
        ["hardware"] = record["hardware"]?.DeepClone(), ["note"] = record["note"]?.DeepClone(),
    };

    private static string Markdown(JsonObject report)
    {
        var text = new StringBuilder();
        var b = report["baseline"]!;
        var c = report["candidate"]!;
        text.AppendLine($"# Route {report["route"]}: {report["verdict"]}");
        text.AppendLine();
        text.AppendLine($"Baseline {b["revision"]} ({b["recordedUtc"]}) against candidate {c["revision"]} ({c["recordedUtc"]}).");
        text.AppendLine($"Device: {b["hardware"]?["adapter"]} on {b["hardware"]?["os"]}, {b["hardware"]?["processor"]}, source {b["hardware"]?["source"]}.");
        if (report["sameDevice"]?.GetValue<bool>() != true)
            text.AppendLine($"Candidate device: {c["hardware"]?["adapter"]} on {c["hardware"]?["os"]}. Timing is not judged across devices.");
        text.AppendLine();
        if (report["firstFrame"] is JsonObject frame)
            text.AppendLine($"- First changed frame: segment `{frame["segment"]}`, tick {frame["tick"]}, channels {string.Join(", ", frame["channels"]!.AsArray().Select(n => $"`{n}`"))}.");
        else
            text.AppendLine("- Every frame and debug channel is within the tolerance.");
        if (report["firstPass"] is JsonObject pass)
            text.AppendLine($"- First slower pass: `{pass["stage"]}` in segment `{pass["segment"]}`, {(pass["baselineMs"] is null ? "absent" : Ms(pass["baselineMs"]) + " ms")} to {Ms(pass["candidateMs"])} ms ({pass["ratio"] ?? (JsonNode)"new"}×).");
        else
            text.AppendLine("- No pass grew past the timing thresholds.");
        if (report["firstStateChange"] is JsonObject state)
            text.AppendLine($"- The game state differs after segment `{state["segment"]}`: this is a gameplay change.");
        text.AppendLine();
        text.AppendLine("| Segment | Stage | Baseline ms | Candidate ms | Ratio | Regressed |");
        text.AppendLine("| --- | --- | --- | --- | --- | --- |");
        foreach (var row in report["timing"]!.AsArray())
            foreach (var stage in row!["stages"]!.AsArray())
                text.AppendLine($"| {row["segment"]} | {stage!["stage"]} | {Ms(stage["baselineMs"])} | {Ms(stage["candidateMs"])} | {stage["ratio"]} | {(stage["regressed"]!.GetValue<bool>() ? "yes" : "")} |");
        return text.ToString();

        static string Ms(JsonNode? n) => Optional(n) is { } v ? v.ToString("0.###", CultureInfo.InvariantCulture) : "";
    }

    // ---------------------------------------------------------------- Arguments

    private sealed class Options
    {
        public string Command = "";
        public string? Route, Out, Cli, Project, Revision, Os, DriverVersion, Note, Baseline, Candidate;
        public int? Width, Height, FailedPixels;
        public double? Ratio, MinMs;
        public int[]? Tolerance;
        public bool ConfirmPhysical, CrossDevice;

        public static Options Parse(IReadOnlyList<string> argv)
        {
            if (argv.Count == 0 || argv[0] is not ("record" or "compare"))
                throw new ArgumentException("expected record or compare");
            var o = new Options { Command = argv[0] };
            var positional = new List<string>();
            string[] allowed = o.Command == "record"
                ? ["--out", "--cli", "--project", "--revision", "--width", "--height", "--os", "--driver-version", "--confirm-physical", "--note"]
                : ["--out", "--cross-device", "--tolerance", "--failed-pixels", "--ratio", "--min-ms"];
            for (var i = 1; i < argv.Count; i++)
            {
                var arg = argv[i];
                if (!arg.StartsWith("--", StringComparison.Ordinal))
                {
                    positional.Add(arg);
                    continue;
                }
                if (!allowed.Contains(arg))
                    throw new ArgumentException($"unrecognized argument {arg}");
                string Next() => i + 1 < argv.Count ? argv[++i] : throw new ArgumentException($"{arg} expects a value");
                int Integer() => int.TryParse(Next(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var n) && n >= 0 ? n
                    : throw new ArgumentException($"{arg} expects a whole number");
                double Real() => double.TryParse(Next(), NumberStyles.Float, CultureInfo.InvariantCulture, out var n) && double.IsFinite(n) && n >= 0 ? n
                    : throw new ArgumentException($"{arg} expects a number");
                switch (arg)
                {
                    case "--out": o.Out = Next(); break;
                    case "--cli": o.Cli = Next(); break;
                    case "--project": o.Project = Next(); break;
                    case "--revision": o.Revision = Next(); break;
                    case "--width": o.Width = Integer(); break;
                    case "--height": o.Height = Integer(); break;
                    case "--os": o.Os = Next(); break;
                    case "--driver-version": o.DriverVersion = Next(); break;
                    case "--note": o.Note = Next(); break;
                    case "--confirm-physical": o.ConfirmPhysical = true; break;
                    case "--cross-device": o.CrossDevice = true; break;
                    case "--failed-pixels": o.FailedPixels = Integer(); break;
                    case "--ratio": o.Ratio = Real(); break;
                    case "--min-ms": o.MinMs = Real(); break;
                    case "--tolerance":
                        o.Tolerance = [Integer(), Integer(), Integer(), Integer()];
                        if (o.Tolerance.Any(t => t > 255))
                            throw new ArgumentException("--tolerance values run from 0 to 255");
                        break;
                }
            }
            if (o.Command == "record")
            {
                if (positional.Count != 1)
                    throw new ArgumentException("record takes one route file");
                if (o.Out is null)
                    throw new ArgumentException("record needs --out DIR");
                if (o.Width.HasValue != o.Height.HasValue)
                    throw new ArgumentException("use --width and --height together");
                o.Route = positional[0];
            }
            else
            {
                if (positional.Count != 2)
                    throw new ArgumentException("compare takes a baseline and a candidate record");
                (o.Baseline, o.Candidate) = (positional[0], positional[1]);
            }
            return o;
        }
    }
}
