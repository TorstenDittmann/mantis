// Crash a real desktop game in a tick, in Draw, on a worker thread and in an audio effect, and read what is left.
// Usage: dotnet run tests/crash-smoke.cs
// Needs Xvfb and a Vulkan driver, such as lavapipe. The first two crashes also run in a trimmed export.
// CI input: Crash a game on the main, worker and audio threads, read the reports and play one again
#:project Support/Mantis.TestSupport.csproj
#:property PublishAot=false
using System.Text.Json.Nodes;
using Mantis.TestSupport;

return await Check.Run(async () =>
{
    using var scratch = new RenderProbe.Scratch("mantis-crash-");
    string work = scratch.Path, home = Path.Combine(work, "home", "jane doe");
    Directory.CreateDirectory(home);
    Directory.CreateDirectory(Path.Combine(work, "Assets"));
    File.WriteAllText(Path.Combine(work, "Assets", "manifest.json"), "{}");
    File.WriteAllText(Path.Combine(work, "Game.csproj"), File.ReadAllText(Path.Combine(Repo.Root, "templates", "game", "Game.csproj"))
        .Replace("</Project>", "  <PropertyGroup><Version>1.2.3</Version></PropertyGroup>\n</Project>"));
    File.Copy(Path.Combine(Repo.Tests, "crash-fixture.cs"), Path.Combine(work, "Game.cs"));
    var environment = new Dictionary<string, string> { ["MANTIS_ROOT"] = Repo.Root, ["MANTIS_AUDIO_DRIVER"] = "dummy", ["MANTIS_VIDEO_DRIVER"] = "x11" };
    if (string.IsNullOrEmpty(Environment.GetEnvironmentVariable("VK_DRIVER_FILES")))
        environment["VK_DRIVER_FILES"] = Directory.EnumerateFiles("/usr/share/vulkan/icd.d", "lvp_icd*.json").First();

    // The capture builds the development host, and the export builds the player's.
    var export = Path.Combine(work, "export");
    foreach (var build in new object[][] { ["capture", "--tick", 1, "--out", Path.Combine(work, "shot.png")], ["export", "desktop", "--out", export] })
    {
        var result = Command.Run("dotnet", [Repo.Cli, .. build, "--project", work], environment: environment, timeout: TimeSpan.FromSeconds(360));
        Check.That(result.Code == 0, (build[0], result.Output, result.Error));
    }
    string[] development = ["dotnet", Path.Combine(work, "obj", "mantis", "desktop", "bin", "Release", Repo.TargetFramework, "Desktop.dll")];
    string[] exported = [Path.Combine(export, "Desktop")];

    // Each kind has its own data folder, so the runs do not see each other's reports.
    // xvfb-run sends standard error to standard output, so both arrive as one text. Without -noreset, the X server
    // signals xvfb-run again when the game leaves, and xvfb-run can then exit with 5 instead of the game's code.
    async Task<(int Code, string Text, string Folder)> Play(string[] host, string data, string kind, int frames = 0)
    {
        var variables = new Dictionary<string, string>(environment)
        {
            ["HOME"] = home, ["XDG_DATA_HOME"] = Path.Combine(work, data), ["CRASH_ON"] = kind, ["DOTNET_DbgEnableMiniDump"] = "0"
        };
        if (frames > 0) variables["MANTIS_STARTUP_FRAMES"] = frames.ToString();
        var result = await Task.Run(() => Command.Run("xvfb-run", ["-a", "-s", "-screen 0 1280x1024x24 -noreset", .. host, "play", "--width", 320, "--height", 180],
            environment: variables, timeout: TimeSpan.FromSeconds(60)));
        return (result.Code, result.Output + result.Error, Path.Combine(work, data, "Mantis", "Crashes", "crash-probe"));
    }

    JsonNode Only(string folder, string prefix)
    {
        var files = Directory.Exists(folder) ? Directory.GetFiles(folder, prefix + "*.json") : [];
        Check.That(files.Length == 1, $"Expected one {prefix} report in {folder}, found {files.Length}");
        string text = File.ReadAllText(files[0]);
        Check.That(!text.Contains("jane", StringComparison.OrdinalIgnoreCase), "A report names the user's folder:\n" + text);
        Check.That(new FileInfo(files[0]).Length < 32 * 1024, "The report is larger than 32 KB");
        return JsonNode.Parse(text)!;
    }

    async Task Crash(string name, string[] host, string kind, string thread, int code)
    {
        var run = await Play(host, name, kind);
        Check.That(run.Code == code, (name, run.Code, run.Text));
        Check.That(run.Text.Contains("Crash report: "), run.Text);
        var report = Only(run.Folder, "crash-");
        Check.Equal("System.InvalidOperationException", (string?)report["error"]!["type"]);
        Check.Equal(thread, (string?)report["thread"]!["name"]);
        Check.That((int)report["tick"]! >= 20, report["tick"]!.ToJsonString());
        Check.That(((string)report["game"]!["version"]!).StartsWith("1.2.3"), report["game"]!.ToJsonString());
        Check.That(((string)report["mantis"]!["version"]!).StartsWith("0."), report["mantis"]!.ToJsonString());
        Check.That(((string)report["graphics"]!["device"]!).Contains("vulkan"), report["graphics"]!.ToJsonString());
        Check.That(report["frames"]!["recent"]!.AsArray() is { Count: > 0 } frames && frames[^1]!["phaseMs"] is not null, "No frame times");
        Check.That(report["log"]!.AsArray().Any(line => ((string)line!).Contains("Reached tick 10 in ~/probe")), report["log"]!.ToJsonString());
        Check.That(report["error"]!["stack"]!.AsArray().Count > 1, "No stack");
        // The next start hears about it once.
        for (int start = 0; start < 2; start++)
        {
            var next = await Play(host, name, "nothing", frames: 5);
            Check.That(next.Code == 0, (name, next.Code, next.Text));
            Check.Equal(start == 0, next.Text.Contains($"previous crash: System.InvalidOperationException on {thread} at tick"));
        }
        Console.WriteLine($"{name}: {report["error"]!["message"]} at tick {report["tick"]}");
    }

    async Task Audio()
    {
        var run = await Play(development, "audio", "audio", frames: 60);
        Check.That(run.Code == 0, ("audio", run.Code, run.Text));
        Check.Equal(1, (int)JsonNode.Parse(run.Text.Split('\n').Last(line => line.StartsWith('{')))!["audio"]!["faults"]!);
        var report = Only(run.Folder, "audio-");
        Check.Equal("audio", (string?)report["thread"]!["name"]);
        Check.Equal(false, (bool)report["fatal"]!);
        Check.Equal("Delay effect on bus 0", (string?)report["error"]!["source"]);
        Check.That(Directory.GetFiles(run.Folder, "crash-*").Length == 0, "A broken effect was reported as a crash");
        Console.WriteLine("audio: the game drew 60 frames past a broken effect");
    }

    await Crash("main", development, "main", "main", 2);
    await Task.WhenAll(Crash("draw", development, "draw", "main", 2), Crash("worker", development, "worker", "Probe worker", 134), Audio());
    await Task.WhenAll(Crash("exported-main", exported, "main", "main", 2), Crash("exported-worker", exported, "worker", "Probe worker", 134));

    // The simulation's crash happens again without a window. The drawing one does not.
    foreach (var (name, reproduced) in new[] { ("main", true), ("draw", false) })
    {
        string file = Directory.GetFiles(Path.Combine(work, name, "Mantis", "Crashes", "crash-probe"), "crash-*.json").Single();
        var result = Command.Run("dotnet", [Repo.Cli, "run", "--project", work, "--replay", file],
            environment: new Dictionary<string, string>(environment) { ["CRASH_ON"] = name }, timeout: TimeSpan.FromSeconds(120));
        Check.Equal(reproduced ? 1 : 0, result.Code);
        Check.Equal(reproduced, (bool)JsonNode.Parse(result.Output)!["reproduced"]!);
    }
    Console.WriteLine("Passed crash reports, the next-start message and crash replay.");
});
