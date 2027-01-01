// Check tools/route_check.cs with a simulated CLI. No GPU, project or display required.
// CI export: Check route recording and regression diagnostics with a simulated CLI
// Usage: dotnet run tests/route-check.cs
#:project Support/Mantis.TestSupport.csproj
#:project ../tools/Support/Mantis.Tools.csproj
#:property PublishAot=false
using System.Text.Json.Nodes;
using Mantis.TestSupport;
using Mantis.Tools;

var tests = new (string Name, Action<string> Body)[]
{
    ("unchanged route passes", Unchanged),
    ("first changed frame and channel", FirstFrame),
    ("first slower pass and a new pass", FirstPass),
    ("devices, tampering and allowances", Devices),
    ("routes and receipts are validated", Validation),
};
return await Check.Run(() =>
{
    foreach (var (name, body) in tests)
    {
        var work = Directory.CreateTempSubdirectory("mantis-route-check-").FullName;
        try
        {
            Fake.Reset();
            body(work);
        }
        finally
        {
            Directory.Delete(work, true);
        }
        Console.WriteLine($"ok {name}");
    }
    return Task.CompletedTask;
});

void Unchanged(string work)
{
    var route = Route(work);
    Record(route, Path.Combine(work, "a"));
    Fake.Jitter = 1.1; // 10 % slower everywhere stays under the 25 % threshold.
    Record(route, Path.Combine(work, "b"));
    var (code, report, _) = Compare(Path.Combine(work, "a"), Path.Combine(work, "b"), "--out", Path.Combine(work, "cmp"));
    Check.Equal(0, code);
    Check.Equal("passed", (string)report!["verdict"]!);
    Check.That(report["firstFrame"] is null && report["firstPass"] is null && report["firstStateChange"] is null, report);
    foreach (var file in new[] { "comparison.json", "summary.md", "baseline-record.json", "candidate-record.json" })
        Check.That(File.Exists(Path.Combine(work, "cmp", file)), file);
    var record = JsonNode.Parse(File.ReadAllText(Path.Combine(work, "a", "record.json")))!;
    Check.Equal("fake-1", (string)record["revision"]!);
    Check.Equal("software", (string)record["hardware"]!["source"]!);
    Check.Equal("llvmpipe (LLVM 20.1.2, 256 bits)", (string)record["hardware"]!["adapter"]!);
    Check.Equal("Fixture OS", (string)record["hardware"]!["os"]!);
    // Three segments: two frames, three frames, one frame; each with the frame and two debug channels.
    var segments = record["segments"]!.AsArray();
    Check.Equal(3, segments.Count);
    var costs = segments[0]!["benchmark"]!;
    Check.Equal(38, (int)costs["p99Ms"]!);
    Check.Equal(10, (int)costs["worstTick"]!);
    Check.Equal(500, (int)costs["totalLocalLightBytes"]!);
    Check.Equal(1024, (int)costs["totalTransfers"]!["stagingBytes"]!);
    Check.Equal(new string('a', 40), (string)costs["sourceRevision"]!);
    Check.That(costs["peakWorkingSetBytes"] is null && (string?)costs["peakWorkingSetReason"] == "No process peak", costs);
    Check.That(costs["gpuStageSamples"] is null, costs);
    Check.That(segments.Select(s => s!["channels"]!["frame"]!["frames"]!.AsArray().Count).SequenceEqual([2, 3, 1]), segments);
    Check.That(segments.All(s => s!["channels"]!.AsObject().Select(p => p.Key).SequenceEqual(["frame", "shadows", "direct"])), segments);
    // Benchmarks measure exactly each segment's ticks.
    var benchmarks = Fake.Commands.Where(c => c.Contains("benchmark")).Take(3).Select(c => (Arg(c, "--tick"), Arg(c, "--frames"))).ToArray();
    Check.That(benchmarks.SequenceEqual([("0", "10"), ("99", "21"), ("199", "1")]), string.Join(' ', benchmarks));
    Check.That(Fake.Commands.All(c => Arg(c, "--width") == "320" && Arg(c, "--quality") == "review" && Arg(c, "--seed") == "0"), "common options");
    Check.That(File.ReadAllText(Path.Combine(work, "cmp", "summary.md")).Contains("Every frame and debug channel is within the tolerance."));
}

void FirstFrame(string work)
{
    var route = Route(work);
    Record(route, Path.Combine(work, "a"));
    // From tick 110 the shadow channel loses a block; from tick 120 the frame darkens there too.
    Fake.Broken = (channel, tick) => channel == "shadows" && tick >= 110 || channel == "frame" && tick >= 120;
    Record(route, Path.Combine(work, "b"));
    var (code, report, _) = Compare(Path.Combine(work, "a"), Path.Combine(work, "b"), "--out", Path.Combine(work, "cmp"));
    Check.Equal(1, code);
    var first = report!["firstFrame"]!;
    Check.Equal("approach", (string)first["segment"]!);
    Check.Equal(110, (int)first["tick"]!);
    Check.Json("""["shadows"]""", first["channels"]);
    Check.Json("[8,8,24,24]", first["details"]!["shadows"]!["failedBounds"]);
    Check.Equal(256, (int)first["details"]!["shadows"]!["failedPixels"]!);
    var later = report["visual"]!.AsArray();
    Check.Equal(3, later.Count);
    Check.Json("""["frame","shadows"]""", later[1]!["channels"]);
    Check.Equal(200, (int)later[2]!["tick"]!);
    foreach (var file in new[] { "difference", "baseline", "candidate" })
        Check.That(File.Exists(Path.Combine(work, "cmp", "visual", "01-approach", $"000110-shadows-{file}.png")), file);
    Check.That(File.Exists(Path.Combine(work, "cmp", "visual", "01-approach", "000120-frame-difference.png")));
    Check.That(!File.Exists(Path.Combine(work, "cmp", "visual", "01-approach", "000120-frame-baseline.png")), "only the first frame keeps both images");
    var heat = Png.Read(File.ReadAllBytes(Path.Combine(work, "cmp", "visual", "01-approach", "000110-shadows-difference.png")));
    Check.Equal(255, (int)heat.Pixels[(10 * 320 + 10) * 3]);
    Check.Equal(0, (int)heat.Pixels[(2 * 320 + 2) * 3]);
    Check.That(report["firstPass"] is null, report["firstPass"]);
    Check.That(File.ReadAllText(Path.Combine(work, "cmp", "summary.md")).Contains("segment `approach`, tick 110"));
}

void FirstPass(string work)
{
    var route = Route(work);
    Record(route, Path.Combine(work, "a"));
    // The approach doubles its shadow pass and gains an atmosphere pass; the frames stay the same.
    Fake.Cost = (segmentTick, stage) => segmentTick >= 100 ? stage switch { "shadow" => 2.0, _ => 1.0 } : 1.0;
    Fake.Extra = segmentTick => segmentTick >= 100 ? ("atmosphere", 6.0) : null;
    Record(route, Path.Combine(work, "b"));
    var (code, report, _) = Compare(Path.Combine(work, "a"), Path.Combine(work, "b"));
    Check.Equal(1, code);
    Check.That(report!["firstFrame"] is null, report["firstFrame"]);
    var pass = report["firstPass"]!;
    Check.Equal("shadow", (string)pass["stage"]!);
    Check.Equal("approach", (string)pass["segment"]!);
    Check.Json("[100,120]", pass["ticks"]);
    Check.Close(2.0, (double)pass["ratio"]!, 1e-9);
    var stages = report["timing"]![1]!["stages"]!.AsArray();
    var atmosphere = stages.Single(s => (string)s!["stage"]! == "atmosphere")!;
    Check.That(atmosphere["baselineMs"] is null && (bool)atmosphere["regressed"]!, atmosphere);
    Check.That(!(bool)stages.Single(s => (string)s!["stage"]! == "opaque")!["regressed"]!, stages);
    Check.That(report["timing"]![0]!["stages"]!.AsArray().All(s => !(bool)s!["regressed"]!), "The entrance kept its cost");
    // Thresholds from the command line override the route's.
    (code, report, _) = Compare(Path.Combine(work, "a"), Path.Combine(work, "b"), "--ratio", "1.5", "--min-ms", "7");
    Check.Equal(0, code);
    Check.That(report!["firstPass"] is null, report["firstPass"]);
}

void Devices(string work)
{
    var route = Route(work);
    Record(route, Path.Combine(work, "a"));
    Fake.Driver = "WebGPU wgpu-native 29.0.1.1 / metal / Apple M4";
    Fake.Cost = (_, _) => 3.0;
    Fake.Broken = (channel, tick) => channel == "frame" && tick == 0;
    Record(route, Path.Combine(work, "b"), "--confirm-physical", "--driver-version", "macOS 26.2");
    var record = JsonNode.Parse(File.ReadAllText(Path.Combine(work, "b", "record.json")))!;
    Check.Equal("operator-confirmed", (string)record["hardware"]!["source"]!);
    Check.Equal("metal", (string)record["hardware"]!["backend"]!);
    var (code, _, error) = Compare(Path.Combine(work, "a"), Path.Combine(work, "b"));
    Check.That(code == 2 && error.Contains("--cross-device"), error);
    // Across devices pixels still compare, but a slower device is not a slower revision.
    (code, var report, _) = Compare(Path.Combine(work, "a"), Path.Combine(work, "b"), "--cross-device");
    Check.Equal(1, code);
    Check.That(report!["firstPass"] is null && !(bool)report["thresholds"]!["timingJudged"]!, report["thresholds"]);
    Check.Equal(0, (int)report["firstFrame"]!["tick"]!);
    (code, report, _) = Compare(Path.Combine(work, "a"), Path.Combine(work, "b"), "--cross-device", "--failed-pixels", "256");
    Check.Equal(0, code);
    // A software adapter cannot be confirmed as physical.
    Fake.Reset();
    var refused = Run(["record", route, "--cli", "mantis.dll", "--revision", "fake-1", "--confirm-physical", "--out", Path.Combine(work, "c")]);
    Check.That(refused.Code == 2 && refused.Error.Contains("software adapter"), refused.Error);
    Check.That(!Directory.Exists(Path.Combine(work, "c")), "a refused record leaves no directory");
    // A frame edited after recording is refused.
    var png = Path.Combine(work, "a", "segments", "00-entrance", "frame", "000000.png");
    File.WriteAllBytes(png, Png.Write(new PngImage(32, 32, 4, new byte[32 * 32 * 4])));
    Fake.Driver = Fake.Software;
    Fake.Broken = (channel, tick) => channel == "frame" && tick == 0;
    Record(route, Path.Combine(work, "e"));
    (code, _, error) = Compare(Path.Combine(work, "a"), Path.Combine(work, "e"));
    Check.That(code == 2 && error.Contains("changed after it was recorded"), error);
}

void Validation(string work)
{
    var route = Route(work);
    var (code, _, error) = Run(["record", route]);
    Check.That(code == 2 && error.Contains("--out"), error);
    (code, _, error) = Run(["compare", "a"]);
    Check.That(code == 2 && error.Contains("baseline and a candidate"), error);
    (code, _, error) = Run(["record", route, "--width", "640", "--out", Path.Combine(work, "x")]);
    Check.That(code == 2 && error.Contains("together"), error);
    foreach (var (change, message) in new (Action<JsonObject>, string)[]
    {
        (r => r["segments"]![1]!["tick"] = 5, "forward without overlap"),
        (r => r["passes"] = new JsonArray("motion"), "Debug passes"),
        (r => r["quality"] = "auto", "fixed review"),
        (r => r["format"] = "mantis.route/0", "format"),
        (r => r["segments"] = new JsonArray(), "at least one segment"),
        (r => r["segments"]![0]!["until"] = 0, "after zero"),
    })
    {
        var file = Route(work, change);
        (code, _, error) = Run(["record", file, "--cli", "mantis.dll", "--revision", "r", "--out", Path.Combine(work, "x")]);
        Check.That(code == 2 && error.Contains(message), (message, error));
    }
    // A replay that ends inside the route stops the sequence early.
    Fake.LastTick = 110;
    (code, _, error) = Run(["record", route, "--cli", "mantis.dll", "--revision", "r", "--out", Path.Combine(work, "x")]);
    Check.That(code == 2 && error.Contains("longer than the replay"), error);
    Check.That(!Directory.Exists(Path.Combine(work, "x")), "no record from a short replay");
    // A CLI without sequence --pass draws the plain frame and is refused.
    Fake.Reset();
    Fake.IgnorePass = true;
    (code, _, error) = Run(["record", route, "--cli", "mantis.dll", "--revision", "r", "--out", Path.Combine(work, "y")]);
    Check.That(code == 2 && error.Contains("sequence --pass"), error);
    // Records of different routes do not compare.
    Fake.Reset();
    Record(route, Path.Combine(work, "a"));
    Record(Route(work, r => r["width"] = 640), Path.Combine(work, "b"));
    (code, _, error) = Compare(Path.Combine(work, "a"), Path.Combine(work, "b"));
    Check.That(code == 2 && error.Contains("different routes"), error);
}

string Route(string work, Action<JsonObject>? change = null)
{
    var project = Path.Combine(work, "Project");
    Directory.CreateDirectory(project);
    var route = new JsonObject
    {
        ["format"] = "mantis.route/1", ["name"] = "fixture", ["project"] = "Project", ["quality"] = "review", ["width"] = 320, ["height"] = 180,
        ["passes"] = new JsonArray("shadows", "direct"),
        ["segments"] = new JsonArray(
            new JsonObject { ["name"] = "entrance", ["tick"] = 0, ["until"] = 10, ["stride"] = 10 },
            new JsonObject { ["name"] = "approach", ["tick"] = 100, ["until"] = 120, ["stride"] = 10 },
            new JsonObject { ["name"] = "far", ["tick"] = 200 }),
        ["timing"] = new JsonObject { ["ratio"] = .25, ["minMs"] = 1.0 },
    };
    change?.Invoke(route);
    var file = Path.Combine(work, $"route-{Guid.NewGuid():N}.json");
    File.WriteAllText(file, route.ToJsonString());
    return file;
}

void Record(string route, string output, params string[] extra)
{
    var (code, _, error) = Run(["record", route, "--cli", "mantis.dll", "--revision", "fake-1", "--out", output, .. extra]);
    Check.That(code == 0, error);
}

(int Code, JsonNode? Report, string Error) Compare(string a, string b, params string[] extra)
{
    var (code, output, error) = Run(["compare", a, b, .. extra]);
    return (code, output.Length > 0 ? JsonNode.Parse(output) : null, error);
}

(int Code, string Output, string Error) Run(string[] argv)
{
    using StringWriter output = new(), error = new();
    var code = RouteCheck.Main(argv, output, error);
    return (code, output.ToString(), error.ToString());
}

static string? Arg(IReadOnlyList<string> command, string name)
{
    var i = command.ToList().IndexOf(name);
    return i >= 0 && i + 1 < command.Count ? command[i + 1] : null;
}

/// <summary>A stand-in for the mantis CLI: patterned frames and benchmarks whose costs the tests choose.</summary>
static class Fake
{
    public const string Software = "WebGPU wgpu-native 29.0.1.1 / vulkan / llvmpipe (LLVM 20.1.2, 256 bits)";
    public static List<IReadOnlyList<string>> Commands = [];
    public static string Driver = Software;
    public static Func<string, int, bool> Broken = (_, _) => false;
    public static Func<int, string, double> Cost = (_, _) => 1.0;
    public static Func<int, (string, double)?> Extra = _ => null;
    public static double Jitter = 1.0;
    public static int LastTick = 10_000;
    public static bool IgnorePass;
    private static readonly Dictionary<string, double> Stages = new() { ["shadow"] = 8, ["opaque"] = 20, ["postProcess"] = .5, ["hud"] = .2 };

    public static void Reset()
    {
        Commands = [];
        Driver = Software;
        Broken = (_, _) => false;
        Cost = (_, _) => 1.0;
        Extra = _ => null;
        Jitter = 1.0;
        LastTick = 10_000;
        IgnorePass = false;
        RouteCheck.Runner = Run;
        RouteCheck.Machine = () => new JsonObject
        {
            ["os"] = "Fixture OS", ["architecture"] = "x64", ["processor"] = "Fixture CPU", ["logicalProcessors"] = 4, ["memoryBytes"] = 1L << 34,
        };
    }

    private static string? Arg(IReadOnlyList<string> command, string name)
    {
        var i = command.ToList().IndexOf(name);
        return i >= 0 ? command[i + 1] : null;
    }

    private static byte[] Run(IReadOnlyList<string> command)
    {
        Check.That(command[0] == "dotnet" && command[1].EndsWith("mantis.dll"), string.Join(' ', command));
        Commands.Add(command);
        var mode = command[2];
        int tick = int.Parse(Arg(command, "--tick")!);
        if (mode == "sequence")
        {
            var output = Arg(command, "--out")!;
            int until = int.Parse(Arg(command, "--until")!), stride = int.Parse(Arg(command, "--stride")!);
            var channel = IgnorePass ? "frame" : Arg(command, "--pass") ?? "frame";
            int width = int.Parse(Arg(command, "--width")!), height = int.Parse(Arg(command, "--height")!);
            Directory.CreateDirectory(output);
            var count = 0;
            for (var t = tick; t <= Math.Min(until, LastTick); t += stride)
            {
                var pixels = new byte[width * height * 4];
                for (var i = 0; i < width * height; i++)
                {
                    int x = i % width, y = i / width;
                    var value = (byte)((channel.Length * 20 + x * 3 + y + t) & 0xff);
                    var dark = Broken(channel, t) && x is >= 8 and < 24 && y is >= 8 and < 24;
                    (pixels[4 * i], pixels[4 * i + 1], pixels[4 * i + 2], pixels[4 * i + 3]) = (dark ? (byte)(value ^ 0x80) : value, value, value, 255);
                }
                File.WriteAllBytes(Path.Combine(output, $"{count++:D6}.png"), Png.Write(new PngImage(width, height, 4, pixels)));
            }
            return System.Text.Encoding.UTF8.GetBytes(new JsonObject
            {
                ["scenario"] = "Fixture", ["path"] = output, ["start"] = tick, ["frames"] = count, ["stride"] = stride, ["driver"] = Driver,
                ["build"] = "b", ["quality"] = new JsonObject { ["preset"] = Arg(command, "--quality") }, ["pass"] = channel == "frame" ? null : channel,
            }.ToJsonString());
        }
        Check.Equal("benchmark", mode);
        int frames = int.Parse(Arg(command, "--frames")!), segment = tick + 1;
        var stages = new JsonObject();
        var passes = new JsonObject();
        foreach (var (stage, ms) in Stages)
        {
            var cost = ms * Cost(segment, stage) * Jitter;
            stages[stage] = cost;
            passes[stage == "opaque" ? "color" : stage == "hud" ? "overlay" : stage] = new JsonObject
            {
                ["cpuMs"] = .1, ["gpuMs"] = cost, ["drawCalls"] = 3, ["triangles"] = (long)(1000 * Cost(segment, stage)),
            };
        }
        if (Extra(segment) is var (name, extra))
            stages[name] = extra;
        return System.Text.Encoding.UTF8.GetBytes(new JsonObject
        {
            ["scenario"] = "Fixture", ["tick"] = tick + frames, ["state"] = new JsonObject { ["tick"] = tick + frames }, ["driver"] = Driver,
            ["build"] = "b", ["stages"] = new JsonArray([.. stages.Select(s => (JsonNode)s.Key)]),
            ["sourceRevision"] = new string('a', 40),
            ["measurements"] = new JsonObject
            {
                ["frames"] = frames, ["gpuStatus"] = "timestamps", ["medianMs"] = 30, ["p95Ms"] = 32, ["worstMs"] = 40, ["firstFrameMs"] = 90,
                ["p99Ms"] = 38, ["worstTick"] = tick + frames, ["totalLocalLightBytes"] = 500,
                ["totalTransfers"] = new JsonObject { ["stagingBytes"] = 1024 },
                ["peakWorkingSetBytes"] = null, ["peakWorkingSetReason"] = "No process peak",
                ["gpuStages"] = stages, ["lastFrame"] = new JsonObject { ["passes"] = passes },
            },
        }.ToJsonString());
    }
}
