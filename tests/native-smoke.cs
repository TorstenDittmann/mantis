// Exercise SDL_GPU with Lavapipe, first without a display and then in private Xvfb.
// Usage: dotnet run tests/native-smoke.cs
// CI input: Check rendered frames, wall edits and live keyboard play
#:project Support/Mantis.TestSupport.csproj
#:property PublishAot=false
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text.Json.Nodes;
using Mantis.TestSupport;

const int Width = 512, Height = 288;
// The host that the captures of LockedGate built.
string[] host = ["dotnet", Path.Combine(Repo.Root, "samples", "LockedGate", "obj", "mantis", "desktop", "bin", "Release", Repo.TargetFramework, "Desktop.dll"),
    "play", "--view", "2d", "--width", $"{Width}", "--height", $"{Height}"];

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

JsonNode Mantis(string command, string sample, params object[] options) => Run(null, command, sample, options);

JsonNode Run(Dictionary<string, string>? environment, string command, string sample, params object[] options)
{
    var run = Command.Run("dotnet", [Repo.Cli, command, "--project", Path.Combine(Repo.Root, "samples", sample), .. options],
        environment: environment, timeout: TimeSpan.FromSeconds(120));
    Check.That(run.Code == 0, run.Output + run.Error);
    var result = JsonNode.Parse(run.Output)!;
    if (command == "run") return result;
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

void Gate(string directory)
{
    var trace = Path.Combine(directory, "trace.json");
    var run = Mantis("run", "LockedGate", "--trace", "--verify", "--expect-complete");
    File.WriteAllText(trace, run.ToJsonString());
    var frames = run["frames"]!.AsArray();
    Check.That((bool)run["verified"]! && (bool)run["succeeded"]!);
    Check.That(frames.Select(f => (int)f!["tick"]!).SequenceEqual(Enumerable.Range(0, 226)));
    bool built = false;
    JsonNode Capture(string path, int tick, string view)
    {
        object[] build = built ? ["--no-build"] : [];
        built = true;
        var receipt = Mantis("capture", "LockedGate", [.. build, "--from", trace, "--out", path, "--tick", tick, "--view", view, "--width", Width, "--height", Height]);
        Check.That((int)receipt["tick"]! == tick && (string?)receipt["view"] == view && JsonNode.DeepEquals(receipt["state"], frames[tick]!["state"]), receipt);
        return receipt;
    }

    // Capture the initial scene and every input in both cameras.
    int[] ticks = [0, .. frames.Where(f => (string?)f!["input"] != "none").Select(f => (int)f!["tick"]!)];
    var shots = new Dictionary<string, Dictionary<int, Rgb>>();
    foreach (var view in new[] { "2d", "3d" })
    {
        var images = shots[view] = [];
        foreach (var tick in ticks)
        {
            var path = Path.Combine(directory, $"{view}-{tick}.png");
            Capture(path, tick, view);
            images[tick] = Pixels(path);
        }
        // The player has returned to spawn after collecting the key. Compare the gate
        // once the player has stepped clear, so the character cannot mask its opening.
        Check.That(Changed(images[0], images[120], (180, 137, 233, 197)) > 80, $"{view} key");
        Check.That(Changed(images[120], images[195], (238, 98, 274, 165)) > 80, $"{view} gate");
    }
    Check.That(Changed(shots["2d"][0], shots["3d"][0]) > 3000, "identical cameras");

    // Capture one tick again and compare its pixels and its receipt.
    var replay = Path.Combine(directory, "replay.png");
    var again = Capture(replay, 165, "3d");
    Check.That(JsonNode.DeepEquals(again, JsonNode.Parse(File.ReadAllBytes(replay + ".json"))));
    foreach (var key in new[] { "scenario", "build", "runId", "seed" })
        Check.That(JsonNode.DeepEquals(again[key], run[key]), key);
    Check.That((string?)again["path"] == replay && (int)again["width"]! == Width && (int)again["height"]! == Height, again);
    Check.That(Pixels(replay).SameAs(shots["3d"][165]), "repeat capture");
    Console.WriteLine($"Passed gate replay and capture on {again["driver"]}");
}

void Breach()
{
    // The replay breaks the wall at tick 60. These six frames include it.
    object[] options = ["--tick", 57, "--frames", 6, "--width", Width, "--height", Height];
    var whole = Run(new() { ["MANTIS_CULL_INSTANCES"] = "0" }, "benchmark", "Breach", options)["measurements"]!;
    var result = Mantis("benchmark", "Breach", options);
    var stats = result["measurements"]!;
    double M(string key) => (double)stats[key]!;
    Check.That((bool)result["state"]!["wall"]!["canCross"]!, result["state"]!);
    // Block culling skips the hidden stones of a visible chunk.
    JsonNode last = stats["lastFrame"]!, all = whole["lastFrame"]!;
    Check.That((int)all["culledInstances"]! == 0 && (int)last["culledInstances"]! > 0, last);
    Check.That((int)last["triangles"]! < (int)all["triangles"]!, last);
    // Breaking the wall uploads the instances of its one chunk, not the whole courtyard.
    Check.That(M("totalUploadBytes") is > 0 and < 100_000 && M("totalUploadBytes") == (double)whole["totalUploadBytes"]!, stats);
    Check.That(M("frames") == 6 && M("framesPerSecond") > 0, stats);
    Check.That(0 < M("medianMs") && M("medianMs") <= M("p95Ms") && M("p95Ms") <= M("p99Ms") && M("p99Ms") <= M("worstMs"), stats);
    Console.WriteLine("Passed breach culling and single chunk upload");
}

// The loading bar is a thin line on a nearly black window. Play fills the window.
void PlayBegun(nint window)
{
    nint display = XOpenDisplay(null);
    Check.That(display != 0, "Open the display to look at the window.");
    var since = Stopwatch.StartNew();
    int bright;
    do
    {
        Check.That(since.Elapsed < TimeSpan.FromSeconds(30), "The window still shows the loading bar.");
        Thread.Sleep(20);
        nint image = XGetImage(display, window, 0, 0, Width, Height, nuint.MaxValue, 2);
        Check.That(image != 0, "Read the window.");
        bright = 0;
        for (int y = 9; y < Height; y += 18)
            for (int x = 16; x < Width; x += 32)
            {
                nuint pixel = XGetPixel(image, x, y);
                if ((pixel & 255) > 40 || (pixel >> 8 & 255) > 40 || (pixel >> 16 & 255) > 40) bright++;
            }
    }
    while (bright < 16 * 16 / 4);
    XCloseDisplay(display);

    [DllImport("libX11.so.6")] static extern nint XOpenDisplay(string? name);
    [DllImport("libX11.so.6")] static extern int XCloseDisplay(nint display);
    [DllImport("libX11.so.6")] static extern nint XGetImage(nint display, nint window, int x, int y, uint width, uint height, nuint planes, int format);
    [DllImport("libX11.so.6")] static extern nuint XGetPixel(nint image, int x, int y);
}

async Task Keyboard()
{
    var start = new ProcessStartInfo(host[0], host[1..]) { RedirectStandardOutput = true };
    foreach (var name in new[] { "MSBuildExtensionsPath", "MSBuildSDKsPath", "MSBUILD_EXE_PATH", "MSBuildLoadMicrosoftTargetsReadOnly" })
        start.Environment.Remove(name);
    using var process = Process.Start(start)!;
    try
    {
        var output = process.StandardOutput.ReadToEndAsync();
        var search = Command.Run("xdotool", ["search", "--sync", "--onlyvisible", "--all", "--pid", process.Id, "--name", "^The Locked Gate$"],
            timeout: TimeSpan.FromSeconds(25));
        Check.That(search.Code == 0, search.Error);
        var window = search.Output.Trim();
        // Keys pressed behind the loading bar do not count, and on a busy machine the bar stays for over a second.
        PlayBegun(nint.Parse(window));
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
        Check.That((string?)result["view"] == "3d" && (bool)result["succeeded"]! && (int)state["player"]!["x"]! == 5 && (int)state["player"]!["y"]! == 2, result);
        Console.WriteLine("Passed live SDL keyboard playthrough and clean shutdown");
    }
    finally
    {
        if (!process.HasExited)
            process.Kill();
    }
}
