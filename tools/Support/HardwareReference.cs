using System.Diagnostics;
using System.Globalization;
using System.Numerics;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

namespace Mantis.Tools;

/// <summary>A refused input or record. The tool reports it and exits with code 2.</summary>
public sealed class HardwareError(string message) : Exception(message);

/// <summary>
/// Collect fixed native frames, record a human decision and compare without a GPU. Records use the same JSON text
/// as the earlier Python tool, so existing reviews still match their records.
/// </summary>
public static partial class HardwareReference
{
    public const string Format = "mantis.desktop-frame/1";
    public const string ReviewFormat = "mantis.frame-review/1";
    public static readonly string[] Presets = ["review", "standard", "cinematic"];
    public static readonly string[] Fixed = ["scenario", "build", "rendererBuild", "seed", "runId", "tick", "state", "completed",
        "succeeded", "view", "yaw", "width", "height", "quality", "stages", "hdrStatus", "worldFormat"];
    public static readonly string[] Last = ["tick", "width", "height", "view", "yaw", "stages", "hdrStatus", "worldFormat"];
    private static readonly string[] RendererFields = ["rendererModules", "sourceRevision"];
    private static readonly string[] StageOrder = ["shadow", "opaque", "transparent", "postProcess", "hud"];
    private const string Usage = """
        usage: hardware_reference {capture,import,review,compare} ...
          capture PLAYER --tick N --quality {review,standard,cinematic} --out DIR --revision REV --os OS --driver-version V
                  [--frames N] [--view {2d,3d}] [--yaw F] [--width N] [--height N] [--seed N | --from TRACE]
                  [--exposure STOPS|off] [--confirm-physical]
          import PNG --out DIR --revision REV --os OS --driver-version V [--benchmark JSON] [--exposure STOPS|off] [--confirm-physical]
          review REFERENCE --reviewer NAME --tolerance R G B A
          compare REFERENCE CANDIDATE (--review REVIEW_SHA256 | --diagnostic R G B A) [--out DIR] [--cross-device]
        """;

    // A driver string can rule a device out. It cannot attest to a physical GPU.
    [GeneratedRegex(@"llvmpipe|lavapipe|swiftshader|softpipe|software|\bwarp\b|basic render|virtualbox|virgl|virtio|vmware|\bcpu\b|\blvp\b|swrast",
        RegexOptions.IgnoreCase)]
    internal static partial Regex Software();

    [GeneratedRegex(@"\b(unknown|unavailable|n/a|none|generic|unspecified)\b", RegexOptions.IgnoreCase)]
    private static partial Regex Unknown();

    [GeneratedRegex(@"^(?:SDL|WebGPU wgpu-native) \d+(?:\.\d+){2,3} / (vulkan|metal|d3d12) / (.+)\z", RegexOptions.IgnoreCase)]
    internal static partial Regex Driver();

    /// <summary>Runs a player command and returns its standard output. Tests replace it.</summary>
    public static Func<IReadOnlyList<string>, byte[]> Runner { get; set; } = Execute;

    public static int Main(IReadOnlyList<string> argv, TextWriter output, TextWriter error)
    {
        Options options;
        try
        {
            options = Options.Parse(argv);
        }
        catch (ArgumentException e)
        {
            error.Write(Usage);
            error.WriteLine($"hardware_reference: error: {e.Message}");
            return 2;
        }
        try
        {
            var result = options.Command switch
            {
                "capture" or "import" => Collect(options),
                "review" => Review(options),
                _ => Compare(options),
            };
            output.Write(PyJson.Serialize(result) + "\n");
            return PyJson.IsInteger(result["failedPixels"], out var failed) && failed != 0 ? 1 : 0;
        }
        catch (Exception e) when (e is HardwareError or IOException or UnauthorizedAccessException or JsonException
            or InvalidDataException or KeyNotFoundException or InvalidOperationException or FormatException or OverflowException
            or System.ComponentModel.Win32Exception or ArgumentException)
        {
            error.WriteLine($"Hardware reference error: {e.Message}");
            return 2;
        }
    }

    private static void Require(bool condition, string message)
    {
        if (!condition)
            throw new HardwareError(message);
    }

    private static bool Text(JsonNode? value) =>
        value is JsonValue v && v.GetValueKind() == JsonValueKind.String && !string.IsNullOrWhiteSpace((string?)v);

    private static bool ValidInt(JsonNode? n, BigInteger lo, BigInteger hi) => PyJson.IsInteger(n, out var v) && lo <= v && v <= hi;

    private static bool ValidInt(JsonNode? n) => ValidInt(n, 0, long.MaxValue);

    private static bool Finite(JsonNode? n) => PyJson.IsNumber(n, out _);

    private static double Number(JsonNode? n) => PyJson.IsNumber(n, out var v) ? v : throw new HardwareError("Expected a number");

    private static bool Is(JsonNode? n, string text) => n is JsonValue v && v.GetValueKind() == JsonValueKind.String && (string?)v == text;

    private static bool IsBool(JsonNode? n) => n?.GetValueKind() is JsonValueKind.True or JsonValueKind.False;

    private static string Str(JsonNode? n) => n is JsonValue v && v.GetValueKind() == JsonValueKind.String ? (string)v! : throw new HardwareError("Expected a string");

    /// <summary>A field that must be present, as a Python lookup requires.</summary>
    private static JsonNode? Get(JsonNode? node, string key) =>
        node is JsonObject obj ? obj.TryGetPropertyValue(key, out var value) ? value : throw new KeyNotFoundException($"'{key}'")
            : throw new HardwareError($"Expected an object holding '{key}'");

    public static string Sha(byte[] data) => Convert.ToHexStringLower(SHA256.HashData(data));

    private static void Save(string path, byte[] data)
    {
        using var file = new FileStream(path, FileMode.CreateNew, FileAccess.Write);
        file.Write(data);
    }

    private static void Same(JsonNode? a, JsonNode? b, IEnumerable<string> keys, string source)
    {
        var mismatch = keys.Where(k => PyJson.Serialize(Get(a, k)) != PyJson.Serialize(Get(b, k))).ToList();
        Require(mismatch.Count == 0, $"{source} mismatch: {string.Join(", ", mismatch)}");
    }

    private static bool Contains(JsonNode? list, string value) => list is JsonArray a && a.Any(n => Is(n, value));

    private static void SameRenderer(JsonNode a, JsonNode b, string source)
    {
        // Omitted metadata identifies a legacy receipt. An explicit null revision means the source is unknown.
        foreach (var key in RendererFields)
            Require(a.AsObject().ContainsKey(key) == b.AsObject().ContainsKey(key) && JsonNode.DeepEquals(a[key], b[key]),
                $"{source} {key} mismatch");
    }

    private static void CheckFrame(JsonNode frame, JsonNode? exposure)
    {
        Require(frame is JsonObject o && Fixed.All(o.ContainsKey), "Incomplete desktop receipt");
        Require(Get(frame, "followingReplay")?.GetValueKind() == JsonValueKind.True && Get(frame, "state") is JsonObject && Text(Get(frame, "scenario")),
            "Expected replay-following project state");
        Require(Regex.IsMatch(Str(Get(frame, "build")), @"^[0-9a-f]{32}(/[0-9a-f]{32}){2}\z")
            && Regex.IsMatch(Str(Get(frame, "rendererBuild")), @"^[0-9a-f]{8}(-[0-9a-f]{4}){3}-[0-9a-f]{12}\z"), "Invalid game or renderer build");
        if (RendererFields.Any(frame.AsObject().ContainsKey))
            Require(frame["rendererModules"] is JsonObject modules && JsonNode.DeepEquals(modules["native"], frame["rendererBuild"])
                && new[] { "native", "graphics", "gpu" }.All(k => Text(modules[k])
                    && Guid.TryParseExact(Str(modules[k]), "D", out var id) && id != Guid.Empty), "Invalid rendererModules");
        if (frame["sourceRevision"] is { } revision)
            Require(Text(revision) && Str(revision).Length is 40 or 64 && Str(revision).All(char.IsAsciiHexDigit), "Invalid sourceRevision");
        var runId = Get(frame, "runId");
        Require(runId is null || Regex.IsMatch(Str(runId), @"^[0-9a-f]{32}\z"), "Invalid trace runId");
        Require(ValidInt(Get(frame, "tick")) && ValidInt(Get(frame, "seed"), int.MinValue, int.MaxValue)
            && IsBool(Get(frame, "completed")) && IsBool(Get(frame, "succeeded")), "Invalid replay metadata");
        Require((Is(Get(frame, "view"), "2d") || Is(Get(frame, "view"), "3d")) && Finite(Get(frame, "yaw"))
            && ValidInt(Get(frame, "width"), 320, 4096) && ValidInt(Get(frame, "height"), 180, 4096), "Invalid view");
        JsonNode? quality = Get(frame, "quality"), stages = Get(frame, "stages");
        Require(stages is JsonArray list && Contains(list, "opaque")
            && list.Count == StageOrder.Count(s => Contains(list, s))
            && list.Zip(StageOrder.Where(s => Contains(list, s))).All(p => Is(p.First, p.Second)), "Invalid render stages");
        var edge = Is(Get(quality, "preset"), "review") ? 1024 : 2048;
        var samples = Get(quality, "samples");
        Require(Presets.Any(p => Is(Get(quality, "preset"), p))
            && PyJson.IsNumber(Get(quality, "shadowSize"), out var shadow) && shadow == (Contains(stages, "shadow") ? edge : 0)
            && ValidInt(samples) && Number(samples) is 1 or 2 or 4
            && (Is(Get(quality, "preset"), "cinematic") || Number(samples) == 1), "Expected a fixed quality preset");
        var hdr = Get(frame, "hdrStatus");
        Require((exposure is null && Is(hdr, "off"))
            || (Finite(exposure) && Number(exposure) is >= -12 and <= 12 && (Is(hdr, "active") || Is(hdr, "fallback"))
                && Contains(stages, "shadow") && Contains(stages, "postProcess")), "Exposure does not match HDR mode");
        Require(Is(Get(frame, "worldFormat"), Is(hdr, "active") ? "rgba16f" : "rgba8")
            && (Is(hdr, "fallback") ? Text(Get(frame, "hdrReason")) : Get(frame, "hdrReason") is null),
            "Inconsistent HDR format or fallback reason");
    }

    private static JsonObject? ProfileFor(JsonNode receipt, JsonNode? benchmark)
    {
        if (benchmark is null)
            return null;
        Same(receipt, benchmark, [.. Fixed, "driver", "followingReplay", "targetCount", "hdrReason"], "Benchmark");
        SameRenderer(receipt, benchmark, "Benchmark");
        var m = Get(benchmark, "measurements");
        var last = Get(m, "lastFrame");
        Same(receipt, last, Last, "Benchmark last frame");
        var matrix = Get(last, "viewProjection");
        Require(matrix is JsonArray cells && cells.Count == 16 && cells.All(Finite), "Invalid camera matrix");
        PyJson.IsInteger(Get(receipt, "tick"), out var tick);
        Require(Get(benchmark, "path") is null && ValidInt(Get(m, "frames"), 1, BigInteger.Min(36000, tick))
            && PyJson.Serialize(Get(Get(last, "textures"), "targetCount")) == PyJson.Serialize(Get(receipt, "targetCount")),
            "Inconsistent benchmark metadata");
        var peak = Get(m, "peakWorkingSetBytes");
        var reason = m!["peakWorkingSetReason"];
        Require(peak is null ? Text(reason) : ValidInt(peak, 1, long.MaxValue) && reason is null,
            "Expected positive peakWorkingSetBytes or null with a peakWorkingSetReason");
        var counts = new List<(string, JsonNode?)>();
        foreach (var k in new[] { "frames", "totalUploadBytes" })
            counts.Add((k, Get(m, k)));
        foreach (var k in new[] { "uploadedBytes", "geometryBytes", "triangles", "drawCalls" })
            counts.Add((k, Get(last, k)));
        foreach (var k in new[] { "atlasBytes", "targetBytes", "targetCount" })
            counts.Add((k, Get(Get(last, "textures"), k)));
        var times = new[] { "firstFrameMs", "medianMs", "p95Ms", "p99Ms", "worstMs" }.Select(k => (k, Get(m, k))).ToList();
        Require(counts.All(c => ValidInt(c.Item2)) && times.All(t => Finite(t.Item2) && Number(t.Item2) >= 0)
            && Number(times[1].Item2) <= Number(times[2].Item2) && Number(times[2].Item2) <= Number(times[3].Item2)
            && Number(times[3].Item2) <= Number(times[4].Item2), "Invalid memory or timing measurements");
        var profile = new JsonObject { ["peakWorkingSetBytes"] = peak?.DeepClone() };
        if (reason is not null)
            profile["peakWorkingSetReason"] = reason.DeepClone();
        foreach (var (k, v) in counts.Concat(times))
            profile[k] = v?.DeepClone();
        profile["viewProjection"] = matrix!.DeepClone();
        profile["gpuStatus"] = Get(m, "gpuStatus")?.DeepClone();
        return profile;
    }

    private static (JsonObject Summary, PngImage Image) Inspect(JsonObject record, byte[] png)
    {
        Require(Is(Get(record, "format"), Format) && Is(Get(record, "pngSha256"), Sha(png)), "Wrong format or PNG checksum");
        var receipt = Get(record, "capture")!;
        Require(Text(Get(receipt, "path")) && Get(receipt, "measurements") is null && ValidInt(Get(receipt, "targetCount")),
            "Expected a desktop capture sidecar");
        CheckFrame(receipt, Get(record, "exposureStops"));
        var match = Driver().Match(Str(Get(receipt, "driver")));
        Require(match.Success && !string.IsNullOrWhiteSpace(match.Groups[2].Value), "Expected a native Vulkan, Metal or D3D12 driver and adapter");
        Require(new[] { "os", "driverVersion", "revision" }.All(k => Text(Get(record, k))) && IsBool(Get(record, "physicalConfirmed")),
            "Missing device or revision metadata");
        var adapter = match.Groups[2].Value;
        var source = Software().IsMatch(adapter) ? "software" : "unverified";
        if (Get(record, "physicalConfirmed")!.GetValueKind() == JsonValueKind.True)
        {
            Require(source != "software" && !Unknown().IsMatch(adapter) && !Unknown().IsMatch(Str(Get(record, "driverVersion"))),
                "Cannot confirm software or an unidentified adapter/driver");
            source = "operator-confirmed";
        }
        var device = new JsonObject
        {
            ["os"] = Get(record, "os")!.DeepClone(), ["driverVersion"] = Get(record, "driverVersion")!.DeepClone(),
            ["driver"] = Get(receipt, "driver")!.DeepClone(), ["backend"] = match.Groups[1].Value.ToLowerInvariant(),
            ["adapter"] = adapter, ["source"] = source,
        };
        PngImage image;
        try
        {
            image = Png.Read(png);
        }
        catch (InvalidDataException e)
        {
            throw new HardwareError($"Expected one RGBA8 PNG matching receipt dimensions ({e.Message})");
        }
        PyJson.IsInteger(Get(receipt, "width"), out var width);
        PyJson.IsInteger(Get(receipt, "height"), out var height);
        Require(image.Width == width && image.Height == height && image.Channels == 4 && png[24] == 8,
            "Expected one RGBA8 PNG matching receipt dimensions");
        var frame = new JsonObject();
        foreach (var k in Fixed.Where(k => k != "state"))
            frame[k] = Get(receipt, k)?.DeepClone();
        foreach (var k in RendererFields)
            if (receipt.AsObject().ContainsKey(k))
                frame[k] = receipt[k]?.DeepClone();
        var summary = new JsonObject
        {
            ["recordSha256"] = Sha(PyJson.Bytes(record)), ["pngSha256"] = Sha(png), ["device"] = device,
            ["revision"] = Get(record, "revision")!.DeepClone(), ["exposureStops"] = Get(record, "exposureStops")?.DeepClone(),
            ["frame"] = frame, ["stateSha256"] = Sha(PyJson.Bytes(Get(receipt, "state"))),
            ["hdrReason"] = Get(receipt, "hdrReason")?.DeepClone(), ["profile"] = ProfileFor(receipt, Get(record, "benchmark")),
        };
        return (summary, image);
    }

    private static (JsonNode Capture, JsonObject Summary, PngImage Image) Load(string directory)
    {
        var record = PyJson.ParseObject(File.ReadAllBytes(Path.Combine(directory, "record.json")));
        var (summary, image) = Inspect(record, File.ReadAllBytes(Path.Combine(directory, "frame.png")));
        return (Get(record, "capture")!, summary, image);
    }

    private static byte[] Execute(IReadOnlyList<string> command)
    {
        var start = new ProcessStartInfo(command[0], command.Skip(1)) { RedirectStandardOutput = true, UseShellExecute = false };
        using var process = Process.Start(start)!;
        using var output = new MemoryStream();
        var copy = process.StandardOutput.BaseStream.CopyToAsync(output);
        if (!process.WaitForExit(TimeSpan.FromSeconds(1800)))
        {
            process.Kill(entireProcessTree: true);
            throw new HardwareError($"Command '{string.Join(' ', command)}' timed out after 1800 seconds");
        }
        copy.Wait();
        if (process.ExitCode != 0)
            throw new HardwareError($"Command '{string.Join(' ', command)}' returned non-zero exit status {process.ExitCode}.");
        return output.ToArray();
    }

    private static (byte[] Png, JsonObject Receipt, JsonObject? Benchmark) Acquire(Options args, string work)
    {
        var player = Path.GetFullPath(args.Player!);
        Require(File.Exists(player), $"No such file: '{player}'");
        string[] prefix = string.Equals(Path.GetExtension(player), ".dll", StringComparison.OrdinalIgnoreCase) ? ["dotnet", player] : [player];
        var common = new List<string> { "--width", args.Width.ToString(CultureInfo.InvariantCulture), "--height", args.Height.ToString(CultureInfo.InvariantCulture),
            "--view", args.View, "--yaw", PyJson.Float(args.Yaw), "--quality", args.Quality! };
        if (args.Trace is not null)
        {
            var trace = Path.GetFullPath(args.Trace);
            Require(File.Exists(trace), $"No such file: '{trace}'");
            common.AddRange(["--from", trace]);
        }
        else
            common.AddRange(["--seed", args.Seed.ToString(CultureInfo.InvariantCulture)]);
        Require(args.Frames >= 0 && args.Frames <= Math.Min(args.Tick, 36000), "Expected 0 <= frames <= tick and frames <= 36000");
        JsonObject Invoke(params string[] command) => PyJson.ParseObject(Runner([.. prefix, .. command, .. common]));

        var png = Path.Combine(work, "frame.png");
        var receipt = Invoke("capture", "--tick", args.Tick.ToString(CultureInfo.InvariantCulture), "--out", png);
        Require(Path.GetFullPath(Str(Get(receipt, "path"))) == Path.GetFullPath(png)
            && JsonNode.DeepEquals(receipt, PyJson.ParseObject(File.ReadAllBytes(png + ".json"))), "Capture path, stdout and sidecar disagree");
        var yaw = Number(Get(receipt, "yaw"));
        var runId = Get(receipt, "runId");
        Require(PyJson.IsInteger(Get(receipt, "tick"), out var tick) && tick == args.Tick && Is(Get(Get(receipt, "quality"), "preset"), args.Quality!)
            && Math.Abs(yaw - args.Yaw) <= Math.Max(1e-6 * Math.Max(Math.Abs(yaw), Math.Abs(args.Yaw)), 1e-7)
            && PyJson.IsNumber(Get(receipt, "width"), out var w) && w == args.Width && PyJson.IsNumber(Get(receipt, "height"), out var h) && h == args.Height
            && Is(Get(receipt, "view"), args.View)
            && (args.Trace is not null ? runId is not null
                : runId is null && PyJson.IsNumber(Get(receipt, "seed"), out var seed) && seed == args.Seed),
            "Desktop capture did not honor the requested replay or view");
        JsonObject? benchmark = null;
        if (args.Frames != 0)
        {
            benchmark = Invoke("benchmark", "--tick", (args.Tick - args.Frames).ToString(CultureInfo.InvariantCulture), "--frames",
                args.Frames.ToString(CultureInfo.InvariantCulture));
            Require(PyJson.IsNumber(Get(Get(benchmark, "measurements"), "frames"), out var frames) && frames == args.Frames,
                "Unexpected measured frame count");
        }
        return (File.ReadAllBytes(png), receipt, benchmark);
    }

    private static JsonObject Collect(Options args)
    {
        Require(!Path.Exists(args.Out!), "Choose a new output directory");
        byte[] png;
        JsonObject receipt;
        JsonObject? benchmark;
        if (args.Command == "capture")
        {
            var work = Directory.CreateTempSubdirectory("mantis-reference-").FullName;
            try
            {
                (png, receipt, benchmark) = Acquire(args, work);
            }
            finally
            {
                Directory.Delete(work, true);
            }
        }
        else
        {
            png = File.ReadAllBytes(args.Png!);
            receipt = PyJson.ParseObject(File.ReadAllBytes(args.Png + ".json"));
            Require(Str(Get(receipt, "path")).Replace('\\', '/').Split('/')[^1] == Path.GetFileName(args.Png!), "PNG name and receipt disagree");
            benchmark = args.Benchmark is null ? null : PyJson.ParseObject(File.ReadAllBytes(args.Benchmark));
        }
        var record = new JsonObject
        {
            ["format"] = Format, ["capture"] = receipt, ["benchmark"] = benchmark, ["pngSha256"] = Sha(png),
            ["os"] = args.Os, ["driverVersion"] = args.DriverVersion, ["revision"] = args.Revision,
            ["exposureStops"] = args.Exposure == "off" ? null : JsonValue.Create(ParseFloat(args.Exposure)),
            ["physicalConfirmed"] = args.ConfirmPhysical,
        };
        var (summary, _) = Inspect(record, png);
        Directory.CreateDirectory(args.Out!);
        Save(Path.Combine(args.Out!, "frame.png"), png);
        Save(Path.Combine(args.Out!, "record.json"), PyJson.Bytes(record));
        return summary;
    }

    private static double ParseFloat(string text)
    {
        var trimmed = text.Trim();
        if (double.TryParse(trimmed, NumberStyles.Float, CultureInfo.InvariantCulture, out var value))
            return value;
        return trimmed.ToLowerInvariant() switch
        {
            "nan" or "+nan" or "-nan" => double.NaN,
            "inf" or "+inf" or "infinity" or "+infinity" => double.PositiveInfinity,
            "-inf" or "-infinity" => double.NegativeInfinity,
            _ => throw new HardwareError($"could not convert string to float: '{text}'"),
        };
    }

    private static int[] Tolerance(JsonNode? values)
    {
        Require(values is JsonArray list && list.Count == 4 && list.All(x => ValidInt(x, 0, 255)),
            "Each RGBA tolerance must be an integer from 0 to 255");
        return values!.AsArray().Select(x => (int)Number(x)).ToArray();
    }

    private static JsonArray Ints(IEnumerable<int> values) => new([.. values.Select(v => (JsonNode)v)]);

    private static void Eligible(JsonNode receipt, JsonObject summary) =>
        Require(Is(Get(Get(summary, "device"), "source"), "operator-confirmed") && !Is(Get(receipt, "hdrStatus"), "fallback"),
            "Only explicitly confirmed physical devices without HDR fallback can use a reviewed comparison");

    private static JsonObject Review(Options args)
    {
        var (receipt, summary, _) = Load(args.Reference!);
        Eligible(receipt, summary);
        Require(!string.IsNullOrWhiteSpace(args.Reviewer), "Provide the actual reviewer");
        var decision = new JsonObject
        {
            ["format"] = ReviewFormat, ["recordSha256"] = Get(summary, "recordSha256")!.DeepClone(), ["reviewer"] = args.Reviewer,
            ["utc"] = DateTimeOffset.UtcNow.ToString("yyyy-MM-dd'T'HH:mm:ss.ffffff'+00:00'", CultureInfo.InvariantCulture),
            ["tolerance"] = Ints(Tolerance(Ints(args.Tolerance!))),
        };
        var raw = PyJson.Bytes(decision);
        Save(Path.Combine(args.Reference!, "review.json"), raw);
        var result = new JsonObject { ["reviewSha256"] = Sha(raw) };
        foreach (var (k, v) in decision)
            result[k] = v?.DeepClone();
        return result;
    }

    private static (JsonObject Result, PngImage Heatmap) Diff(PngImage left, PngImage right, int[] limits)
    {
        Require(left.Width == right.Width && left.Height == right.Height, "images do not match");
        var area = left.Width * left.Height;
        var peak = new byte[area];
        var failed = new byte[area];
        var alpha = new byte[area];
        var channels = new JsonObject();
        for (var c = 0; c < 4; c++)
        {
            int max = 0, over = 0;
            long sum = 0;
            for (var i = 0; i < area; i++)
            {
                var e = Math.Abs(left.Pixels[4 * i + c] - right.Pixels[4 * i + c]);
                max = Math.Max(max, e);
                sum += e;
                if (e > limits[c])
                {
                    over++;
                    failed[i] = 255;
                }
                peak[i] = (byte)Math.Max(peak[i], e);
                if (c == 3)
                    alpha[i] = (byte)e;
            }
            channels["RGBA"[c].ToString()] = new JsonObject { ["max"] = max, ["over"] = over, ["meanAbsolute"] = (double)sum / area };
        }
        int x0 = int.MaxValue, y0 = int.MaxValue, x1 = -1, y1 = -1, failures = 0;
        for (var i = 0; i < area; i++)
            if (failed[i] != 0)
            {
                failures++;
                int x = i % left.Width, y = i / left.Width;
                (x0, y0, x1, y1) = (Math.Min(x0, x), Math.Min(y0, y), Math.Max(x1, x), Math.Max(y1, y));
            }
        var result = new JsonObject
        {
            ["channels"] = channels, ["changedPixels"] = peak.Count(p => p != 0), ["failedPixels"] = failures,
            ["failedBounds"] = failures == 0 ? null : Ints([x0, y0, x1 + 1, y1 + 1]),
        };
        var heatmap = new byte[area * 3];
        for (var i = 0; i < area; i++)
            (heatmap[3 * i], heatmap[3 * i + 1], heatmap[3 * i + 2]) = (failed[i], peak[i], alpha[i]);
        return (result, new PngImage(left.Width, left.Height, 3, heatmap));
    }

    private static JsonNode Subtract(JsonNode? a, JsonNode? b)
    {
        if (PyJson.IsInteger(a, out var x) && PyJson.IsInteger(b, out var y))
            return JsonValue.Create((long)(x - y));
        return JsonValue.Create(Number(a) - Number(b));
    }

    private static JsonObject Compare(Options args)
    {
        var (before, reference, left) = Load(args.Reference!);
        var (after, candidate, right) = Load(args.Candidate!);
        Same(before, after, Fixed, "Frame");
        SameRenderer(before, after, "Frame");
        Same(reference, candidate, ["revision", "exposureStops"], "Source");
        if (!args.CrossDevice)
            Same(Get(reference, "device"), Get(candidate, "device"), Get(reference, "device")!.AsObject().Select(p => p.Key).ToList(), "Device");
        JsonObject? delta = null;
        if (Get(reference, "profile") is JsonObject profile && profile.Count > 0)
        {
            var other = Get(candidate, "profile") as JsonObject;
            Require(other is { Count: > 0 }, "The reference includes a benchmark. Supply a matching candidate benchmark.");
            Same(profile, other, ["viewProjection", "frames"], "Camera or workload");
            Require((profile["peakWorkingSetBytes"] is null) == (other!["peakWorkingSetBytes"] is null),
                "Process peak availability mismatch");
            delta = new JsonObject();
            foreach (var (key, value) in profile)
                if (key.EndsWith("Ms", StringComparison.Ordinal) || key.EndsWith("Bytes", StringComparison.Ordinal))
                    delta[key] = value is null ? null : Subtract(Get(other, key), value);
        }
        int[] limits;
        if (args.ReviewSha is not null)
        {
            Eligible(before, reference);
            Eligible(after, candidate);
            var raw = File.ReadAllBytes(Path.Combine(args.Reference!, "review.json"));
            var decision = PyJson.ParseObject(raw);
            Require(Sha(raw) == args.ReviewSha && Is(Get(decision, "format"), ReviewFormat) && Text(Get(decision, "reviewer"))
                && PyJson.Serialize(Get(decision, "recordSha256")) == PyJson.Serialize(Get(reference, "recordSha256")),
                "Review hash or reference mismatch");
            limits = Tolerance(Get(decision, "tolerance"));
        }
        else
            limits = Tolerance(Ints(args.Diagnostic!));
        var (result, heatmap) = Diff(left, right, limits);
        var report = new JsonObject
        {
            ["mode"] = args.ReviewSha is not null ? "reviewed-comparison" : "diagnostic", ["reviewSha256"] = args.ReviewSha,
            ["reference"] = reference, ["candidate"] = candidate, ["tolerance"] = Ints(limits), ["measurementDelta"] = delta,
        };
        foreach (var (k, v) in result.ToList())
        {
            result.Remove(k);
            report[k] = v;
        }
        if (args.Out is not null)
        {
            if (Path.Exists(args.Out))
                throw new IOException($"File exists: '{args.Out}'");
            Directory.CreateDirectory(args.Out);
            Save(Path.Combine(args.Out, "difference.png"), Png.Write(heatmap));
            Save(Path.Combine(args.Out, "comparison.json"), PyJson.Bytes(report));
        }
        return report;
    }

    private sealed class Options
    {
        public string Command = "";
        public string? Player, Png, Benchmark, Out, Revision, Os, DriverVersion, Trace, Quality, Reference, Candidate, Reviewer, ReviewSha;
        public string Exposure = "off", View = "3d";
        public bool ConfirmPhysical, CrossDevice;
        public int Tick, Frames, Width = 1280, Height = 720, Seed;
        public double Yaw;
        public int[]? Tolerance, Diagnostic;

        public static Options Parse(IReadOnlyList<string> argv)
        {
            if (argv.Count == 0 || argv[0] is not ("capture" or "import" or "review" or "compare"))
                throw new ArgumentException("the following arguments are required: command");
            var o = new Options { Command = argv[0] };
            var positional = new List<string>();
            var seen = new HashSet<string>();
            string[] allowed = o.Command switch
            {
                "capture" => ["--tick", "--frames", "--quality", "--view", "--yaw", "--width", "--height", "--seed", "--from",
                    "--out", "--revision", "--os", "--driver-version", "--exposure", "--confirm-physical"],
                "import" => ["--benchmark", "--out", "--revision", "--os", "--driver-version", "--exposure", "--confirm-physical"],
                "review" => ["--reviewer", "--tolerance"],
                _ => ["--out", "--cross-device", "--review", "--diagnostic"],
            };
            for (var i = 1; i < argv.Count; i++)
            {
                var arg = argv[i];
                if (!arg.StartsWith("--", StringComparison.Ordinal) || arg == "--")
                {
                    if (arg != "--")
                        positional.Add(arg);
                    continue;
                }
                if (!allowed.Contains(arg))
                    throw new ArgumentException($"unrecognized arguments: {arg}");
                seen.Add(arg);
                string Next() => i + 1 < argv.Count ? argv[++i] : throw new ArgumentException($"argument {arg}: expected one argument");
                int NextInt() => int.TryParse(Next(), NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var n) ? n
                    : throw new ArgumentException($"argument {arg}: invalid int value: '{argv[i]}'");
                int[] Four() => [NextInt(), NextInt(), NextInt(), NextInt()];
                switch (arg)
                {
                    case "--tick": o.Tick = NextInt(); break;
                    case "--frames": o.Frames = NextInt(); break;
                    case "--quality":
                        o.Quality = Next();
                        if (!Presets.Contains(o.Quality))
                            throw new ArgumentException($"argument --quality: invalid choice: '{o.Quality}'");
                        break;
                    case "--view":
                        o.View = Next();
                        if (o.View is not ("2d" or "3d"))
                            throw new ArgumentException($"argument --view: invalid choice: '{o.View}'");
                        break;
                    case "--yaw":
                        o.Yaw = double.TryParse(Next(), NumberStyles.Float, CultureInfo.InvariantCulture, out var yaw) ? yaw
                            : throw new ArgumentException($"argument --yaw: invalid float value: '{argv[i]}'");
                        break;
                    case "--width": o.Width = NextInt(); break;
                    case "--height": o.Height = NextInt(); break;
                    case "--seed": o.Seed = NextInt(); break;
                    case "--from": o.Trace = Next(); break;
                    case "--out": o.Out = Next(); break;
                    case "--revision": o.Revision = Next(); break;
                    case "--os": o.Os = Next(); break;
                    case "--driver-version": o.DriverVersion = Next(); break;
                    case "--exposure": o.Exposure = Next(); break;
                    case "--confirm-physical": o.ConfirmPhysical = true; break;
                    case "--benchmark": o.Benchmark = Next(); break;
                    case "--reviewer": o.Reviewer = Next(); break;
                    case "--tolerance": o.Tolerance = Four(); break;
                    case "--cross-device": o.CrossDevice = true; break;
                    case "--review": o.ReviewSha = Next(); break;
                    case "--diagnostic": o.Diagnostic = Four(); break;
                }
            }
            void Need(params string[] names)
            {
                var missing = names.Where(n => !seen.Contains(n)).ToList();
                if (missing.Count > 0)
                    throw new ArgumentException($"the following arguments are required: {string.Join(", ", missing)}");
            }
            void Positionals(params string[] names)
            {
                if (positional.Count < names.Length)
                    throw new ArgumentException($"the following arguments are required: {string.Join(", ", names[positional.Count..])}");
                if (positional.Count > names.Length)
                    throw new ArgumentException($"unrecognized arguments: {string.Join(' ', positional[names.Length..])}");
            }
            switch (o.Command)
            {
                case "capture":
                    Positionals("player");
                    o.Player = positional[0];
                    Need("--tick", "--quality", "--out", "--revision", "--os", "--driver-version");
                    if (seen.Contains("--seed") && seen.Contains("--from"))
                        throw new ArgumentException("argument --from: not allowed with argument --seed");
                    break;
                case "import":
                    Positionals("png");
                    o.Png = positional[0];
                    Need("--out", "--revision", "--os", "--driver-version");
                    break;
                case "review":
                    Positionals("reference");
                    o.Reference = positional[0];
                    Need("--reviewer", "--tolerance");
                    break;
                default:
                    Positionals("reference", "candidate");
                    (o.Reference, o.Candidate) = (positional[0], positional[1]);
                    if (seen.Contains("--review") == seen.Contains("--diagnostic"))
                        throw new ArgumentException("one of the arguments --review --diagnostic is required");
                    break;
            }
            return o;
        }
    }
}
