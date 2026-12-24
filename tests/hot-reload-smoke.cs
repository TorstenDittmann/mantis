// Edit a texture, model, material and surface shader while `mantis play --watch` runs on SDL.
// Usage: dotnet run tests/hot-reload-smoke.cs -- [--out FOLDER]
//
// Starts a private Xvfb unless DISPLAY is set. Needs software or hardware Vulkan, glslangValidator, naga and
// xdotool. Each edit must reload at the running tick with the recorded selection, a shader error must name its
// source line and keep the last good frame on screen, and the final reload must match a fresh capture of the
// rebuilt project at the same tick. --out keeps the project, captures and log in FOLDER.
// CI materials: Hot reload a texture, model, material and shader in a running game, then repair a shader error
#:project Support/Mantis.TestSupport.csproj
#:property PublishAot=false
using System.Collections.Concurrent;
using System.Diagnostics;
using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;
using Mantis.TestSupport;

const string Title = "Hot Reload Fixture";
object[] size = ["--width", 640, "--height", 360];
static string Glow(string color, string emissive) =>
    $"// Pedestal glow.\nvoid surface(inout Surface s, SurfaceInput i) {{\n    s.baseColor = {color};\n    s.emissive += {emissive} * .4;\n}}\n";

string? output = null;
for (var i = 0; i < args.Length; i++)
{
    if (args[i] == "--out" && i + 1 < args.Length)
        output = Path.GetFullPath(args[++i]);
    else
    {
        Console.Error.WriteLine("Usage: dotnet run tests/hot-reload-smoke.cs -- [--out FOLDER]");
        return 2;
    }
}
if (string.IsNullOrEmpty(Environment.GetEnvironmentVariable("DISPLAY")))
{
    // Use a private X server, as the other live-play checks do.
    var start = new ProcessStartInfo("xvfb-run", ["-a", "-s", "-screen 0 1280x800x24", .. Repo.Self, .. args]);
    using var nested = Process.Start(start)!;
    nested.WaitForExit();
    return nested.ExitCode;
}
foreach (var tool in new[] { "glslangValidator", "naga", "xdotool" })
{
    if (Command.Run("sh", ["-c", $"command -v {tool}"]).Code != 0)
    {
        Console.Error.WriteLine($"{tool} is required.");
        return 1;
    }
}
var environment = new Dictionary<string, string> { ["MANTIS_ROOT"] = Repo.Root, ["DOTNET_NOLOGO"] = "1", ["MANTIS_AUDIO_DRIVER"] = "dummy" };

return await Check.Run(async () =>
{
    if (output is not null)
    {
        if (Directory.Exists(output))
            Directory.Delete(output, recursive: true);
        Directory.CreateDirectory(output);
        await Run(output);
        return;
    }
    using var scratch = new RenderProbe.Scratch("mantis-hot-reload-");
    await Run(scratch.Path);
});

static byte[] Checker((byte, byte, byte, byte) a, (byte, byte, byte, byte) b)
{
    var pixels = new byte[16 * 16 * 4];
    for (var y = 0; y < 16; y++)
        for (var x = 0; x < 16; x++)
        {
            var (r, g, bl, al) = (x / 4 + y / 4) % 2 == 1 ? a : b;
            (pixels[(y * 16 + x) * 4], pixels[(y * 16 + x) * 4 + 1], pixels[(y * 16 + x) * 4 + 2], pixels[(y * 16 + x) * 4 + 3]) = (r, g, bl, al);
        }
    return PngWriter.Encode(16, 16, pixels);
}

static string Crate(double height)
{
    (double X, double Y, double Z)[] corners = [(-.5, -.5, -.5), (.5, -.5, -.5), (.5, height, -.5), (-.5, height, -.5),
        (-.5, -.5, .5), (.5, -.5, .5), (.5, height, .5), (-.5, height, .5)];
    (int[] Face, (int, int, int) Normal)[] faces = [([4, 5, 6, 7], (0, 0, 1)), ([1, 0, 3, 2], (0, 0, -1)), ([5, 1, 2, 6], (1, 0, 0)),
        ([0, 4, 7, 3], (-1, 0, 0)), ([7, 6, 2, 3], (0, 1, 0)), ([0, 1, 5, 4], (0, -1, 0))];
    static string F(double v) => v.ToString(CultureInfo.InvariantCulture);
    var lines = corners.Select(c => $"v {F(c.X)} {F(c.Y)} {F(c.Z)}")
        .Concat(faces.Select(f => $"vn {f.Normal.Item1} {f.Normal.Item2} {f.Normal.Item3}"))
        .Concat(faces.Select((f, n) => "f " + string.Join(' ', f.Face.Select(i => $"{i + 1}//{n + 1}"))));
    return string.Join('\n', lines) + "\n";
}

static string Recipe(string paint) => new JsonObject
{
    ["sprites"] = new JsonObject { ["tile"] = "tile.png" }, ["meshes"] = new JsonObject { ["crate"] = "crate.obj" },
    ["materials"] = new JsonObject { ["paint"] = paint },
    ["surfaces"] = new JsonObject { ["glow"] = new JsonObject { ["source"] = "glow.glsl", ["parameters"] = new JsonObject { ["tint"] = new JsonArray(.2, .6, .9) } } },
    ["license"] = "Original test fixture",
}.ToJsonString();

(int Code, string Output, string Error) Mantis(params object[] options)
{
    var result = Command.Run("dotnet", [Repo.Cli, .. options], environment: environment, timeout: TimeSpan.FromSeconds(600));
    Check.That(result.Code == 0, (string.Join(' ', options), result.Output, result.Error));
    return result;
}

static string[] Windows(string name) => Command.Run("xdotool", ["search", "--name", name]).Output.Split((char[])['\n', ' '], StringSplitOptions.RemoveEmptyEntries);

static bool Changed(string a, string b) => !Rgb.Load(a).SameAs(Rgb.Load(b));

async Task Run(string work)
{
    string project = Path.Combine(work, "project"), captures = Path.Combine(work, "captures"), trace = Path.Combine(work, "trace.json");
    var art = Path.Combine(project, "Art");
    Directory.CreateDirectory(art);
    Directory.CreateDirectory(Path.Combine(project, "Assets"));
    File.Copy(Path.Combine(Repo.Tests, "hot-reload-fixture.cs"), Path.Combine(project, "Game.cs"));
    File.Copy(Path.Combine(Repo.Root, "templates", "game", "Game.csproj"), Path.Combine(project, "Game.csproj"));
    File.WriteAllText(Path.Combine(project, "Assets", "manifest.json"), "{}\n");
    File.WriteAllBytes(Path.Combine(art, "tile.png"), Checker((240, 200, 40, 255), (30, 90, 220, 255)));
    File.WriteAllText(Path.Combine(art, "crate.obj"), Crate(.5));
    File.WriteAllText(Path.Combine(art, "glow.glsl"), Glow("tint.rgb", "tint.rgb"));
    File.WriteAllText(Path.Combine(art, "prepare.json"), Recipe("#c04020"));
    Mantis("prepare", "--project", project);
    Mantis("run", "--project", project, "--save", trace);

    using var player = new Player(project, trace, captures, size, environment);
    var deadline = Stopwatch.StartNew();
    while (Windows(Title).Length == 0)
    {
        Check.That(!player.Process.HasExited && deadline.Elapsed < TimeSpan.FromSeconds(300), $"No game window. {player.ErrorText}");
        await Task.Delay(500);
    }
    await Task.Delay(3000); // Let the recording pass its last selection change at tick 130.

    var edits = new (string Kind, Action Edit)[]
    {
        ("texture", () => File.WriteAllBytes(Path.Combine(art, "tile.png"), Checker((20, 200, 60, 255), (220, 30, 160, 255)))),
        ("model", () => File.WriteAllText(Path.Combine(art, "crate.obj"), Crate(1.2))),
        ("material", () => File.WriteAllText(Path.Combine(art, "prepare.json"), Recipe("#2050e0"))),
        ("shader", () => File.WriteAllText(Path.Combine(art, "glow.glsl"), Glow("tint.bgr", "tint.bgr"))),
    };
    var results = new JsonArray();
    string? previous = null;
    var revision = 0;
    JsonObject Result(string kind, JsonNode e)
    {
        var item = new JsonObject { ["kind"] = kind };
        foreach (var (key, value) in e.AsObject())
            item[key] = value?.DeepClone();
        return item;
    }
    foreach (var (kind, edit) in edits)
    {
        edit();
        var e = await player.Event(++revision);
        Check.That((string?)e["event"] == "reloaded", (kind, e));
        Check.That((int)e["tick"]! > 130, e); // After every recorded selection change.
        Check.Json("""{"selection": {"index": 1, "marked": [false, true, true]}}""", e["state"]);
        if (previous is not null)
            Check.That(Changed(previous, (string)e["capture"]!), $"{kind} reload drew the same frame");
        previous = (string)e["capture"]!;
        results.Add(Result(kind, e));
        await Task.Delay(600);
    }

    // A syntax error on line 3 is reported where glslang finds it and keeps the last good frame.
    File.WriteAllText(Path.Combine(art, "glow.glsl"), Glow("tint.rgb", "tint.rgb").Replace("baseColor = tint.rgb;", "baseColor = tint.rgb"));
    var broken = await player.Event(++revision);
    Check.That((string?)broken["event"] == "rejected", broken);
    var error = (string)broken["error"]!;
    Check.That(error.Contains("Art/glow.glsl:4:") && error.Contains("syntax error"), broken);
    Check.That(!Changed(previous!, (string)broken["capture"]!), "A failed reload changed the frame");
    Check.That(Windows("reload failed").Length > 0, "The window title does not report the failure");
    Check.That(player.Errors.Any(l => l.Contains("Art/glow.glsl:4:")), player.ErrorText);
    results.Add(Result("shader error", broken));
    await Task.Delay(600);

    File.WriteAllText(Path.Combine(art, "glow.glsl"), Glow("vec3(.9, .5, .1)", "vec3(.9, .5, .1)"));
    var repaired = await player.Event(++revision);
    Check.That((string?)repaired["event"] == "reloaded", repaired);
    Check.That(Changed(previous!, (string)repaired["capture"]!));
    var wait = Stopwatch.StartNew();
    while (Windows("reload failed").Length > 0 && wait.Elapsed < TimeSpan.FromSeconds(5))
        await Task.Delay(200);
    Check.That(Windows("reload failed").Length == 0, "The window still reports a failure after the repair");
    results.Add(Result("repair", repaired));

    // Quit normally. The receipt follows the reload lines.
    var window = Windows(Title)[0];
    Command.Run("xdotool", ["windowfocus", "--sync", window], timeout: TimeSpan.FromSeconds(30));
    var escape = Command.Run("xdotool", ["key", "--window", window, "Escape"], timeout: TimeSpan.FromSeconds(30));
    Check.That(escape.Code == 0, escape.Error);
    if (!player.Process.WaitForExit(30_000))
    {
        player.Process.Kill();
        throw new CheckFailed("The player did not quit on Escape.");
    }
    player.Process.WaitForExit();
    Check.That(player.Process.ExitCode == 0, player.ErrorText);
    var receipt = await player.Next(TimeSpan.FromSeconds(5));
    Check.That((string?)receipt["scenario"] == Title && (int)receipt["tick"]! >= (int)repaired["tick"]!, receipt);

    // The reloaded frame equals a fresh build and capture of the edited project at the same tick.
    var tick = (int)repaired["tick"]!;
    var reference = Path.Combine(work, "reference.png");
    Mantis(["capture", "--project", project, "--from", trace, "--tick", tick, "--out", reference, .. size]);
    Check.That(!Changed(reference, (string)repaired["capture"]!), "The reloaded frame differs from a fresh capture");
    var state = JsonNode.Parse(Mantis("run", "--project", project, "--until", tick, "--json", "--no-build").Output)!["state"];
    Check.That(JsonNode.DeepEquals(state, repaired["state"]), (state, repaired["state"]));
    var report = new JsonObject { ["reloads"] = results, ["reference"] = reference, ["receiptTick"] = receipt["tick"]!.DeepClone() };
    File.WriteAllText(Path.Combine(work, "hot-reload.json"), report.ToJsonString(new JsonSerializerOptions { WriteIndented = true }) + "\n");
    foreach (var item in results)
    {
        var detail = item!.AsObject().ContainsKey("method") ? $" by {item["method"]} in {item["elapsedMs"]} ms"
            : $" ({((string)item["error"]!)[..Math.Min(60, ((string)item["error"]!).Length)]}...)";
        Console.WriteLine($"{(string)item["kind"]!,12}: {item["event"]} at tick {item["tick"]}{detail}");
    }
    Console.WriteLine("hot reload smoke passed");
}

/// <summary>The watched game, with its JSON lines collected as they arrive.</summary>
sealed class Player : IDisposable
{
    private readonly BlockingCollection<string> _lines = [];
    private readonly ConcurrentQueue<string> _errors = new();

    public Player(string project, string trace, string captures, object[] size, Dictionary<string, string> environment)
    {
        var start = new ProcessStartInfo("dotnet", [Repo.Cli, "play", "--project", project, "--watch", "--from", trace,
            "--reload-captures", captures, .. size.Select(s => s.ToString()!)])
        {
            RedirectStandardOutput = true,
            RedirectStandardError = true,
        };
        foreach (var name in new[] { "MSBuildExtensionsPath", "MSBuildSDKsPath", "MSBUILD_EXE_PATH", "MSBuildLoadMicrosoftTargetsReadOnly" })
            start.Environment.Remove(name);
        foreach (var (key, value) in environment)
            start.Environment[key] = value;
        Process = Process.Start(start)!;
        Process.OutputDataReceived += (_, e) =>
        {
            if (e.Data is null)
                _lines.CompleteAdding();
            else
                _lines.Add(e.Data);
        };
        Process.ErrorDataReceived += (_, e) =>
        {
            if (e.Data is not null)
                _errors.Enqueue(e.Data);
        };
        Process.BeginOutputReadLine();
        Process.BeginErrorReadLine();
    }

    public Process Process { get; }
    public IEnumerable<string> Errors => _errors;
    public string ErrorText => string.Join('\n', _errors);

    public async Task<JsonNode> Next(TimeSpan timeout)
    {
        await Task.Yield();
        Check.That(_lines.TryTake(out var line, timeout), "No further line from the player");
        return JsonNode.Parse(line!)!;
    }

    public async Task<JsonNode> Event(int revision, int timeoutSeconds = 90)
    {
        var clock = Stopwatch.StartNew();
        while (clock.Elapsed < TimeSpan.FromSeconds(timeoutSeconds))
        {
            if (Process.HasExited && _lines.Count == 0)
                throw new CheckFailed($"Player exited with {Process.ExitCode}: {ErrorText}");
            if (!_lines.TryTake(out var line, 500))
            {
                await Task.Yield();
                continue;
            }
            var data = JsonNode.Parse(line)!;
            if (data["revision"] is JsonValue r && (int)r == revision)
                return data;
            throw new CheckFailed($"Unexpected line before revision {revision}: {line}");
        }
        throw new CheckFailed($"No reload event {revision} within {timeoutSeconds}s. {ErrorText}");
    }

    public void Dispose()
    {
        if (!Process.HasExited)
            Process.Kill(entireProcessTree: true);
        Process.Dispose();
    }
}
