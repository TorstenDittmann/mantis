// Check tools/hardware_reference.cs with synthetic SDL records only. No GPU, network, real player or reviewer required.
// Usage: dotnet run tests/hardware-reference.cs
#:project Support/Mantis.TestSupport.csproj
#:project ../tools/Support/Mantis.Tools.csproj
#:property PublishAot=false
using System.Text.Json.Nodes;
using Mantis.TestSupport;
using Mantis.Tools;

const string Software = "SDL 3.4.20 / vulkan / llvmpipe (LLVM 19.1.7, 256 bits)";
const string Simulated = "SDL 3.4.20 / metal / Fixture GPU";
string[] metadata = ["--revision", "fixture-1", "--os", "Fixture OS 1", "--driver-version", "1.0"];
(byte, byte, byte, byte) black = (0, 0, 0, 255);

var tests = new (string Name, Action<string> Body)[]
{
    ("channel limits and diff", ChannelLimitsAndDiff),
    ("metadata and integrity", MetadataAndIntegrity),
    ("physical and review gates", PhysicalAndReviewGates),
    ("profile and capture command", ProfileAndCaptureCommand),
    ("renderer and source compatibility", RendererCompatibility),
    ("process peak availability", ProcessPeakAvailability),
};
return await Check.Run(() =>
{
    foreach (var (name, body) in tests)
    {
        var work = Directory.CreateTempSubdirectory("mantis-hardware-").FullName;
        try
        {
            body(work);
        }
        finally
        {
            HardwareReference.Runner = _ => throw new InvalidOperationException("No player in this test");
            Directory.Delete(work, true);
        }
        Console.WriteLine($"ok {name}");
    }
    return Task.CompletedTask;
});

JsonObject Receipt(string png, string driver = Software)
{
    var build = string.Join('/', "abc".Select(c => new string(c, 32)));
    return new JsonObject
    {
        ["scenario"] = "Fixture", ["path"] = png, ["view"] = "3d", ["yaw"] = 0, ["width"] = 320, ["height"] = 180, ["tick"] = 30,
        ["state"] = new JsonObject { ["door"] = new JsonObject { ["open"] = true } }, ["completed"] = false, ["succeeded"] = false,
        ["seed"] = 0, ["runId"] = null, ["followingReplay"] = true, ["build"] = build, ["driver"] = driver,
        ["rendererBuild"] = "01234567-89ab-cdef-0123-456789abcdef", ["targetCount"] = 3, ["targetReleases"] = 0,
        ["stages"] = new JsonArray("shadow", "opaque"),
        ["quality"] = new JsonObject { ["preset"] = "review", ["shadowSize"] = 1024, ["samples"] = 1 },
        ["worldFormat"] = "rgba8", ["hdrStatus"] = "off", ["hdrReason"] = null, ["measurements"] = null, ["audio"] = null,
    };
}

JsonObject Profile(JsonObject frame)
{
    var last = new JsonObject();
    foreach (var k in HardwareReference.Last)
        last[k] = frame[k]?.DeepClone();
    last["viewProjection"] = new JsonArray([.. Enumerable.Range(0, 4).SelectMany(_ => new JsonNode[] { 1, 0, 0, 0 })]);
    last["drawCalls"] = 3;
    last["triangles"] = 6;
    last["uploadedBytes"] = 80;
    last["geometryBytes"] = 400;
    last["textures"] = new JsonObject { ["atlasBytes"] = 4, ["targetBytes"] = 4655104, ["targetCount"] = 3 };
    var profile = frame.DeepClone().AsObject();
    profile["path"] = null;
    profile["measurements"] = new JsonObject
    {
        ["lastFrame"] = last, ["frames"] = 3, ["peakWorkingSetBytes"] = 50000000, ["totalUploadBytes"] = 240, ["gpuStatus"] = "unavailable",
        ["firstFrameMs"] = 10, ["medianMs"] = 3, ["p95Ms"] = 4, ["p99Ms"] = 4, ["worstMs"] = 4,
    };
    return profile;
}

JsonNode? Cli(object[] args, int code = 0, string error = "")
{
    using StringWriter output = new(), errors = new();
    var result = HardwareReference.Main(args.Select(a => a.ToString()!).ToArray(), output, errors);
    Check.That(result == code, (string.Join(' ', args), result, output.ToString(), errors.ToString()));
    if (code == 2)
    {
        Check.That(errors.ToString().Contains(error), (error, errors.ToString()));
        return null;
    }
    return JsonNode.Parse(output.ToString());
}

byte[] Image((byte R, byte G, byte B, byte A)? pixel = null)
{
    var rgba = new byte[320 * 180 * 4];
    for (var i = 0; i < rgba.Length; i += 4)
        (rgba[i], rgba[i + 1], rgba[i + 2], rgba[i + 3]) = black;
    if (pixel is { } p)
    {
        var at = (15 * 320 + 17) * 4;
        (rgba[at], rgba[at + 1], rgba[at + 2], rgba[at + 3]) = p;
    }
    return Png.Write(new PngImage(320, 180, 4, rgba));
}

// Write a frame and its receipt, change receipt fields, and import it into folder.
JsonNode? Record(string work, string folder, object[]? options = null, (byte, byte, byte, byte)? pixel = null, JsonObject? benchmark = null,
    int code = 0, string error = "", string driver = Software, JsonObject? changes = null)
{
    var png = Path.Combine(work, "frame.png");
    var frame = Receipt(png, driver);
    foreach (var (k, v) in changes ?? [])
        frame[k] = v?.DeepClone();
    File.WriteAllBytes(png, Image(pixel ?? black));
    File.WriteAllText(png + ".json", frame.ToJsonString());
    var all = new List<object>(options ?? []);
    if (benchmark is not null)
    {
        var file = Path.Combine(work, "timing.json");
        File.WriteAllText(file, benchmark.ToJsonString());
        all.AddRange(["--benchmark", file]);
    }
    return Cli(["import", png, "--out", folder, .. metadata, .. all], code, error);
}

void ChannelLimitsAndDiff(string work)
{
    string Base = Path.Combine(work, "base"), other = Path.Combine(work, "other"), report = Path.Combine(work, "diff");
    Record(work, Base);
    Record(work, other, pixel: (2, 7, 1, 250));
    var result = Cli(["compare", Base, other, "--diagnostic", 2, 6, 1, 4, "--out", report], 1)!;
    Check.Equal("diagnostic", (string?)result["mode"]);
    Check.Equal("software", (string?)result["reference"]!["device"]!["source"]);
    Check.That(result["candidate"]!["profile"] is null);
    Check.Equal(1, (int)result["failedPixels"]!);
    Check.Json("[17, 15, 18, 16]", result["failedBounds"]);
    Check.That("RGBA".Select(k => (int)result["channels"]![k.ToString()]!["over"]!).SequenceEqual([0, 1, 0, 1]), result["channels"]);
    var heatmap = Png.Read(File.ReadAllBytes(Path.Combine(report, "difference.png")));
    var at = (15 * 320 + 17) * 3;
    Check.That(heatmap.Channels == 3 && heatmap.Pixels[at] == 255 && heatmap.Pixels[at + 1] == 7 && heatmap.Pixels[at + 2] == 5);
    Check.That(JsonNode.DeepEquals(JsonNode.Parse(File.ReadAllText(Path.Combine(report, "comparison.json"))), result));
    var passed = Cli(["compare", Base, other, "--diagnostic", 2, 7, 1, 5])!;
    Check.That((int)passed["changedPixels"]! == 1 && (int)passed["failedPixels"]! == 0, passed);
    Cli(["compare", Base, other, "--diagnostic", 255, 255, 255, 4], 1);
    Cli(["compare", Base, other, "--diagnostic", 0, 0, 0, 256], 2, "RGBA");
    Record(work, Base, code: 2, error: "new output");
}

void MetadataAndIntegrity(string work)
{
    var Base = Path.Combine(work, "base");
    Record(work, Base);
    var cases = new (string Field, JsonNode Value)[]
    {
        ("tick", 31), ("state", new JsonObject { ["door"] = new JsonObject { ["open"] = false } }), ("yaw", .125),
        ("runId", new string('a', 32)), ("build", string.Join('/', "def".Select(c => new string(c, 32)))),
        ("quality", new JsonObject { ["preset"] = "standard", ["shadowSize"] = 2048, ["samples"] = 1 }),
    };
    foreach (var (field, value) in cases)
    {
        var other = Path.Combine(work, field);
        Record(work, other, changes: new JsonObject { [field] = value });
        Cli(["compare", Base, other, "--diagnostic", 255, 255, 255, 255], 2, field);
    }
    Record(work, Path.Combine(work, "size"), changes: new JsonObject { ["width"] = 640 }, code: 2, error: "dimensions");
    Record(work, Path.Combine(work, "hdr"), ["--exposure", 0], code: 2, error: "Exposure");
    Record(work, Path.Combine(work, "auto"), changes: new JsonObject
    {
        ["quality"] = new JsonObject { ["preset"] = "auto", ["shadowSize"] = 1024, ["samples"] = 1 },
    }, code: 2, error: "preset");
    File.WriteAllText(Path.Combine(Base, "frame.png"), "corrupt");
    Cli(["compare", Base, Base, "--diagnostic", 0, 0, 0, 0], 2, "checksum");
}

void PhysicalAndReviewGates(string work)
{
    object[] review = ["--reviewer", "Simulated reviewer", "--tolerance", 2, 0, 0, 0];
    string Base = Path.Combine(work, "base"), other = Path.Combine(work, "other");
    Record(work, other);
    Cli(["review", other, .. review], 2, "physical");
    foreach (var name in new[] { "llvmpipe", "lavapipe", "SwiftShader", "Microsoft Basic Render Driver", "unknown" })
        Record(work, Base, ["--confirm-physical"], driver: "SDL 3.4.20 / vulkan / " + name, code: 2, error: "Cannot confirm");
    var fallback = Path.Combine(work, "fallback");
    Record(work, fallback, ["--confirm-physical", "--exposure", "0"], driver: Simulated, changes: new JsonObject
    {
        ["hdrStatus"] = "fallback", ["hdrReason"] = "Unavailable", ["stages"] = new JsonArray("shadow", "opaque", "postProcess"),
    });
    Cli(["review", fallback, .. review], 2, "fallback");
    Record(work, Base, ["--confirm-physical"], driver: Simulated);
    var pin = (string)Cli(["review", Base, .. review])!["reviewSha256"]!;
    Cli(["review", Base, .. review], 2);
    Cli(["compare", Base, other, "--cross-device", "--review", pin], 2, "physical");
    var rerun = Path.Combine(work, "rerun");
    Record(work, rerun, ["--confirm-physical", "--driver-version", "2.0"], driver: Simulated, pixel: (2, 0, 0, 255));
    Cli(["compare", Base, rerun, "--review", pin], 2, "driverVersion");
    object[] compare = ["compare", Base, rerun, "--cross-device", "--review", pin];
    Check.Equal("reviewed-comparison", (string?)Cli(compare)!["mode"]);
    var reviewFile = Path.Combine(Base, "review.json");
    var raw = File.ReadAllBytes(reviewFile);
    File.WriteAllBytes(reviewFile, [.. raw, (byte)' ']);
    Cli(compare, 2, "Review hash");
    File.WriteAllBytes(reviewFile, raw);
    var recordFile = Path.Combine(Base, "record.json");
    var record = JsonNode.Parse(File.ReadAllText(recordFile))!;
    record["driverVersion"] = "edited";
    File.WriteAllText(recordFile, record.ToJsonString());
    Cli(compare, 2, "reference mismatch");
}

void ProfileAndCaptureCommand(string work)
{
    string Base = Path.Combine(work, "base"), other = Path.Combine(work, "other");
    var png = Path.Combine(work, "frame.png");
    var benchmark = Profile(Receipt(png));
    var bad = benchmark.DeepClone().AsObject();
    bad["tick"] = 29;
    Record(work, Base, benchmark: bad, code: 2, error: "Benchmark mismatch");
    var differentRenderer = benchmark.DeepClone().AsObject();
    differentRenderer["rendererModules"] = new JsonObject { ["gpu"] = Guid.NewGuid().ToString() };
    Record(work, Base, benchmark: differentRenderer, code: 2, error: "Benchmark rendererModules mismatch");
    var camera = benchmark["measurements"]!["lastFrame"]!["viewProjection"]!.AsArray();
    camera[0] = 2;
    Record(work, other, benchmark: benchmark);
    var player = Path.Combine(work, "Desktop.dll");
    File.WriteAllBytes(player, []);

    HardwareReference.Runner = argv =>
    {
        Check.That(argv[0] == "dotnet" && argv[1] == player, string.Join(' ', argv));
        var tick = int.Parse(argv[argv.ToList().IndexOf("--tick") + 1]);
        if (argv[2] == "capture")
        {
            Check.Equal(30, tick);
            var output = argv[argv.ToList().IndexOf("--out") + 1];
            File.WriteAllBytes(output, Image());
            var frame = Receipt(output).ToJsonString();
            File.WriteAllText(output + ".json", frame);
            return System.Text.Encoding.UTF8.GetBytes(frame);
        }
        Check.Equal("benchmark", argv[2]);
        Check.Equal(27, tick);
        return System.Text.Encoding.UTF8.GetBytes(Profile(Receipt(png)).ToJsonString());
    };
    var numbers = Cli(["capture", player, "--tick", 30, "--frames", 3, "--quality", "review", "--width", 320, "--height", 180,
        "--out", Base, .. metadata])!["profile"]!;
    Check.Equal(400, (int)numbers["geometryBytes"]!);
    Check.Equal(50000000, (int)numbers["peakWorkingSetBytes"]!);
    Cli(["compare", Base, other, "--diagnostic", 0, 0, 0, 0], 2, "viewProjection");
    camera[0] = 1;
    var last = benchmark["measurements"]!["lastFrame"]!;
    last["geometryBytes"] = (int)last["geometryBytes"]! + 32;
    var matched = Path.Combine(work, "matched");
    Record(work, matched, benchmark: benchmark);
    var delta = Cli(["compare", Base, matched, "--diagnostic", 0, 0, 0, 0])!["measurementDelta"]!;
    Check.Equal(32, (int)delta["geometryBytes"]!);
    Check.Equal(0, (int)delta["peakWorkingSetBytes"]!);
}

void RendererCompatibility(string work)
{
    var frame = Receipt("frame.png");
    frame["rendererModules"] = new JsonObject
    {
        ["native"] = frame["rendererBuild"]!.DeepClone(),
        ["graphics"] = Guid.NewGuid().ToString(), ["gpu"] = Guid.NewGuid().ToString(),
    };
    frame["sourceRevision"] = new string('a', 40);
    string Base = Path.Combine(work, "base"), other = Path.Combine(work, "other");
    var summary = Record(work, Base, changes: frame, benchmark: Profile(frame))!;
    Check.That(JsonNode.DeepEquals(frame["rendererModules"], summary["frame"]!["rendererModules"]));
    Check.Equal(new string('a', 40), (string?)summary["frame"]!["sourceRevision"]);
    object[] compare = ["compare", Base, other, "--diagnostic", 0, 0, 0, 0];
    Record(work, other, ["--os", "Fixture OS 2"], changes: frame, benchmark: Profile(frame));
    Cli(compare, 2, "os");
    Cli([.. compare, "--cross-device"]);
    foreach (var key in new[] { "graphics", "gpu", "sourceRevision" })
    {
        var changed = frame.DeepClone().AsObject();
        if (key == "sourceRevision")
            changed[key] = new string('b', 64);
        else
            changed["rendererModules"]![key] = Guid.NewGuid().ToString();
        var field = key == "sourceRevision" ? key : "rendererModules";
        var path = Path.Combine(work, key);
        Record(work, path, changes: frame, benchmark: Profile(changed), code: 2, error: field);
        Record(work, path, changes: changed, benchmark: Profile(changed));
        Cli(["compare", Base, path, "--diagnostic", 0, 0, 0, 0, "--cross-device"], 2, field);
    }
    var invalid = Path.Combine(work, "invalid");
    foreach (var key in new[] { "native", "graphics", "gpu" })
    {
        var broken = frame.DeepClone().AsObject();
        broken["rendererModules"]![key] = key == "native" ? Guid.NewGuid().ToString() : null;
        Record(work, invalid, changes: broken, code: 2, error: "Invalid rendererModules");
    }
    frame["sourceRevision"] = "bad";
    Record(work, invalid, changes: frame, code: 2, error: "Invalid sourceRevision");
    frame["sourceRevision"] = null;
    var unknown = Path.Combine(work, "unknown");
    Record(work, unknown, changes: frame);
    Cli(["compare", unknown, unknown, "--diagnostic", 0, 0, 0, 0]);
    frame.Remove("sourceRevision");
    var legacy = Path.Combine(work, "legacy");
    Record(work, legacy, changes: frame);
    Cli(["compare", unknown, legacy, "--diagnostic", 0, 0, 0, 0], 2, "sourceRevision");
}

void ProcessPeakAvailability(string work)
{
    string measured = Path.Combine(work, "measured"), missing = Path.Combine(work, "missing");
    var benchmark = Profile(Receipt("frame.png"));
    var m = benchmark["measurements"]!.AsObject();
    Record(work, measured, benchmark: benchmark);
    void Invalid() => Record(work, missing, benchmark: benchmark, code: 2, error: "peakWorkingSetBytes");
    m["peakWorkingSetReason"] = "unexpected";
    Invalid();
    m.Remove("peakWorkingSetReason");
    m["peakWorkingSetBytes"] = 0;
    Invalid();
    m.Remove("peakWorkingSetBytes");
    Invalid();
    m["peakWorkingSetBytes"] = null;
    Invalid();
    m["peakWorkingSetReason"] = "No process peak.";
    Record(work, missing, benchmark: benchmark);
    Cli(["compare", measured, missing, "--diagnostic", 0, 0, 0, 0], 2, "availability mismatch");
    Cli(["compare", missing, measured, "--diagnostic", 0, 0, 0, 0], 2, "availability mismatch");
    var result = Cli(["compare", missing, missing, "--diagnostic", 0, 0, 0, 0])!;
    Check.Equal("No process peak.", (string?)result["reference"]!["profile"]!["peakWorkingSetReason"]);
    Check.That(result["measurementDelta"]!.AsObject().TryGetPropertyValue("peakWorkingSetBytes", out var delta) && delta is null);
}
