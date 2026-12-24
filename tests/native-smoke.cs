// Exercise SDL_GPU with Lavapipe, first without a display and then in private Xvfb.
// Usage: dotnet run tests/native-smoke.cs
// CI input: Check rendered frames, wall edits and live keyboard play
#:project Support/Mantis.TestSupport.csproj
#:property PublishAot=false
using System.Diagnostics;
using System.Text.Json.Nodes;
using Mantis.TestSupport;

const int Width = 512, Height = 288;
string[] host = ["dotnet", Repo.Desktop, "--request"];

return await Check.Run(async () =>
{
    if (args.SequenceEqual(["--keyboard"]))
    {
        await Keyboard();
        return;
    }
    foreach (var name in new[] { "DISPLAY", "WAYLAND_DISPLAY", "MANTIS_VIDEO_DRIVER" })
        Environment.SetEnvironmentVariable(name, null);
    if (string.IsNullOrEmpty(Environment.GetEnvironmentVariable("VK_DRIVER_FILES")))
    {
        var icd = Directory.Exists("/usr/share/vulkan/icd.d") ? Directory.EnumerateFiles("/usr/share/vulkan/icd.d", "lvp_icd*.json").FirstOrDefault() : null;
        Check.That(icd is not null, "Install mesa-vulkan-drivers or set VK_DRIVER_FILES to the Lavapipe ICD.");
        Environment.SetEnvironmentVariable("VK_DRIVER_FILES", icd);
    }
    using var scratch = new RenderProbe.Scratch("mantis-native-");
    Environment.SetEnvironmentVariable("XDG_RUNTIME_DIR", scratch.Path);
    Gate(scratch.Path);
    Breach();
    var self = Repo.Self;
    var keyboard = Command.Run("xvfb-run", ["-a", .. self, "--keyboard"], environment: new Dictionary<string, string> { ["MANTIS_VIDEO_DRIVER"] = "x11" },
        timeout: TimeSpan.FromSeconds(75));
    Console.Write(keyboard.Output);
    Check.That(keyboard.Code == 0, keyboard.Output + keyboard.Error);
});

string Request(JsonObject fields)
{
    fields["Width"] = Width;
    fields["Height"] = Height;
    return fields.ToJsonString();
}

JsonNode Host(JsonObject fields, Dictionary<string, string>? environment = null)
{
    var run = Command.Run(host[0], host[1..], input: Request(fields), environment: environment, timeout: TimeSpan.FromSeconds(45));
    Check.That(run.Code == 0, run.Output + run.Error);
    var result = JsonNode.Parse(run.Output)!;
    var driver = ((string)result["driver"]!).ToLowerInvariant();
    Check.That(driver.Contains("vulkan") && (driver.Contains("llvmpipe") || driver.Contains("lavapipe")), driver);
    return result;
}

Rgb Pixels(string path)
{
    var bytes = File.ReadAllBytes(path);
    Check.That(bytes.AsSpan(0, 8).SequenceEqual(new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A }), path);
    var image = Rgb.FromPng(bytes);
    Check.That(image.Width == Width && image.Height == Height, path);
    return image;
}

static int Changed(Rgb before, Rgb after, (int, int, int, int)? box = null)
{
    var diff = before.Difference(after);
    if (box is var (l, t, r, b))
        diff = diff.Crop(l, t, r, b);
    return diff.CountAtLeast(24);
}

static JsonObject NativeState(JsonNode state) => new()
{
    ["X"] = state["x"]?.DeepClone(), ["Y"] = state["y"]?.DeepClone(), ["OpensAt"] = state["opensAt"]?.DeepClone(),
    ["Completed"] = state["completed"]?.DeepClone(),
    ["Key"] = Array.IndexOf(["on-floor", "held", "consumed"], (string)state["key"]!),
    ["Gate"] = Array.IndexOf(["locked", "opening", "open"], (string)state["gate"]!),
};

void Gate(string directory)
{
    var trace = Path.Combine(directory, "trace.json");
    var recorded = Command.Run("dotnet", [Repo.Cli, "run", "--trace", "--verify", "--expect-complete"], timeout: TimeSpan.FromSeconds(30));
    Check.That(recorded.Code == 0, recorded.Error);
    File.WriteAllText(trace, recorded.Output);
    var run = JsonNode.Parse(recorded.Output)!;
    var frames = run["frames"]!.AsArray();
    Check.That((bool)run["verified"]! && (bool)run["state"]!["completed"]!);
    Check.That(frames.Select(f => (int)f!["tick"]!).SequenceEqual(Enumerable.Range(0, 226)));
    // Capture each input and the initial scene through the desktop protocol.
    int[] ticks = [0, .. frames.Where(f => (string?)f!["input"] != "none").Select(f => (int)f!["tick"]!)];
    var shots = new Dictionary<string, Dictionary<int, Rgb>>();
    JsonNode reference = null!;
    foreach (var view in new[] { "2d", "3d" })
    {
        var images = shots[view] = [];
        foreach (var tick in ticks)
        {
            var path = Path.Combine(directory, $"{view}-{tick}.png");
            var expected = NativeState(frames[tick]!["state"]!);
            var result = Host(new() { ["Mode"] = "capture", ["View"] = view, ["Tick"] = tick, ["Png"] = path, ["Expected"] = expected.DeepClone() });
            Check.That((int)result["tick"]! == tick && JsonNode.DeepEquals(result["state"], expected) && (string?)result["view"] == view, result);
            if (view == "3d" && tick == 165)
                reference = result;
            images[tick] = Pixels(path);
        }
        // The player has returned to spawn after collecting the key. Compare the gate
        // once the player has stepped clear, so the character cannot mask its opening.
        Check.That(Changed(images[0], images[120], (180, 137, 233, 197)) > 80, $"{view} key");
        Check.That(Changed(images[120], images[195], (238, 98, 274, 165)) > 80, $"{view} gate");
    }
    Check.That(Changed(shots["2d"][0], shots["3d"][0]) > 3000, "identical cameras");

    // Replay a second time through the public CLI, checking pixels and provenance.
    var replay = Path.Combine(directory, "replay.png");
    var captured = Command.Run("dotnet", [Repo.Cli, "capture", "locked-gate", "--from", trace, "--out", replay, "--tick", 165, "--view", "3d",
        "--width", Width, "--height", Height], timeout: TimeSpan.FromSeconds(120));
    Check.That(captured.Code == 0, captured.Error);
    var receipt = JsonNode.Parse(captured.Output)!;
    Check.That(JsonNode.DeepEquals(receipt, JsonNode.Parse(File.ReadAllBytes(Path.ChangeExtension(replay, ".png.json")))));
    foreach (var key in new[] { "scenario", "build", "runId", "delay" })
        Check.That(JsonNode.DeepEquals(receipt[key], run[key]), key);
    foreach (var key in new[] { "driver", "rendererBuild", "width", "height", "view" })
        Check.That(JsonNode.DeepEquals(receipt[key], reference[key]), key);
    Check.That((string?)receipt["path"] == replay && (int)receipt["tick"]! == 165 && JsonNode.DeepEquals(receipt["state"], frames[165]!["state"]), receipt);
    Check.That(Pixels(replay).SameAs(shots["3d"][165]), "repeat capture");
    Console.WriteLine($"Passed gate replay and capture on {receipt["driver"]}");
}

void Breach()
{
    // Without instance block culling every visible chunk is one draw, plus one static gatehouse batch.
    JsonObject Benchmark() => new() { ["Mode"] = "benchmark", ["Scene"] = "breach", ["Scale"] = 2, ["Frames"] = 6 };
    var whole = Host(Benchmark(), new() { ["MANTIS_CULL_INSTANCES"] = "0" });
    Check.That((int)whole["measurements"]!["drawCalls"]! == (int)whole["breach"]!["visibleChunks"]! + 1, whole);
    var result = Host(Benchmark());
    JsonNode scene = result["breach"]!, stats = result["measurements"]!;
    int S(string key) => (int)scene[key]!;
    double M(string key) => (double)stats[key]!;
    Check.That(JsonNode.DeepEquals(scene, whole["breach"]), (scene, whole["breach"]));
    Check.That((bool)scene["canCross"]! && S("rebuiltChunks") == 1, scene);
    Check.That(0 < S("visibleChunks") && S("visibleChunks") < S("totalChunks"), scene);
    // Block culling can skip a chunk's hidden blocks or split its visible ones into several draws.
    Check.That(0 < M("drawCalls") && M("drawCalls") <= S("visibleChunks") + 1 + S("visibleInstances") / 64, stats);
    Check.That(0 < S("visibleInstances") && S("visibleInstances") < S("totalInstances"), scene);
    Check.That(0 < M("totalUploadBytes") && M("totalUploadBytes") == M("breachUploadBytes") && M("breachUploadBytes") == S("changedBytes"), stats);
    Check.That(M("frames") == 6 && M("framesPerSecond") > 0 && M("breachMs") > 0, stats);
    Check.That(0 < M("p95Ms") && M("p95Ms") <= M("p99Ms") && M("p99Ms") <= M("worstMs"), stats);
    Console.WriteLine("Passed breach culling and single chunk upload");
}

async Task Keyboard()
{
    var start = new ProcessStartInfo(host[0], host[1..]) { RedirectStandardInput = true, RedirectStandardOutput = true };
    foreach (var name in new[] { "MSBuildExtensionsPath", "MSBuildSDKsPath", "MSBUILD_EXE_PATH", "MSBuildLoadMicrosoftTargetsReadOnly" })
        start.Environment.Remove(name);
    using var process = Process.Start(start)!;
    try
    {
        process.StandardInput.Write(Request(new() { ["Mode"] = "play", ["View"] = "2d" }));
        process.StandardInput.Close();
        var output = process.StandardOutput.ReadToEndAsync();
        var search = Command.Run("xdotool", ["search", "--sync", "--onlyvisible", "--all", "--pid", process.Id, "--name", "^Mantis$"],
            timeout: TimeSpan.FromSeconds(25));
        Check.That(search.Code == 0, search.Error);
        var window = search.Output.Trim();
        // Repeated steps cover the 15-tick opening delay even when several keys
        // arrive during the same slow software-rendered frame.
        var keys = Command.Run("xdotool", ["key", "--window", window, "--delay", 65, "Down", "Up", "Tab", "space", .. Enumerable.Repeat("Right", 18)],
            timeout: TimeSpan.FromSeconds(10));
        Check.That(keys.Code == 0, keys.Error);
        await Task.Delay(600);
        // SDL destroys the window on key-down. A subsequent key-up can
        // reach X11 after destruction on fast runners and produce BadWindow.
        var escape = Command.Run("xdotool", ["keydown", "--window", window, "Escape"], timeout: TimeSpan.FromSeconds(5));
        Check.That(escape.Code == 0, escape.Error);
        using var wait = new CancellationTokenSource(TimeSpan.FromSeconds(15));
        await process.WaitForExitAsync(wait.Token);
        Check.Equal(0, process.ExitCode);
        var result = JsonNode.Parse(await output)!;
        var state = result["state"]!;
        Check.That((string?)result["view"] == "3d" && (bool)state["Completed"]! && (int)state["X"]! == 5 && (int)state["Y"]! == 2, result);
        Console.WriteLine("Passed live SDL keyboard playthrough and clean shutdown");
    }
    finally
    {
        if (!process.HasExited)
            process.Kill();
    }
}
