// Run the window probe on every window system this machine has: X11 under Xvfb and native Wayland under a headless
// Weston on Linux, or the desktop itself on Windows and macOS.
// Usage: dotnet run tests/window-smoke.cs
// CI input: Exercise window modes, monitors, pointer, clipboard and rumble on X11 and native Wayland
#:project Support/Mantis.TestSupport.csproj
#:property PublishAot=false
using System.Diagnostics;
using Mantis.TestSupport;

return await Check.Run(() =>
{
    // Xvfb starts over when its last client leaves, and refuses a client that connects meanwhile. The probe closes one
    // window before it opens the next.
    const string Screen = "-screen 0 1280x800x24 -noreset";
    string probe = Path.Combine(Repo.Tests, "window-probe.cs");
    void Probe(string label, string file, IEnumerable<object> args, Dictionary<string, string> environment, string[]? unset = null)
    {
        var result = Command.Run(file, args, environment: environment, timeout: TimeSpan.FromMinutes(5), unset: unset);
        Console.Write(result.Output);
        Check.That(result.Code == 0, (label, result.Code, result.Output, result.Error));
        Console.WriteLine($"Passed the window probe on {label}");
    }

    if (!OperatingSystem.IsLinux())
    {
        Probe(OperatingSystem.IsWindows() ? "Windows" : "macOS", "dotnet", ["run", probe], new()
        {
            // Hosted runners have no gamepads and may refuse pointer moves from a service session.
            ["MANTIS_PROBE_POINTER"] = Environment.GetEnvironmentVariable("MANTIS_PROBE_POINTER") ?? "1",
        });
        return Task.CompletedTask;
    }

    // Software Vulkan presents WebGPU frames when no GPU is present.
    var gpu = new Dictionary<string, string>();
    string? icd = Environment.GetEnvironmentVariable("VK_DRIVER_FILES");
    if (string.IsNullOrEmpty(icd) && Directory.Exists("/usr/share/vulkan/icd.d"))
        icd = Directory.EnumerateFiles("/usr/share/vulkan/icd.d", "lvp_icd*.json").FirstOrDefault();
    if (!string.IsNullOrEmpty(icd)) (gpu["VK_DRIVER_FILES"], gpu["MANTIS_PROBE_GPU"]) = (icd, "1");

    Probe("X11", "xvfb-run", ["-a", "-s", Screen, "dotnet", "run", probe],
        new(gpu) { ["MANTIS_VIDEO_DRIVER"] = "x11", ["MANTIS_AUDIO_DRIVER"] = "dummy" }, ["WAYLAND_DISPLAY"]);
    // The same frames, submitted and presented by the optional submit thread.
    if (gpu.Count > 0)
        Probe("X11 with the submit thread", "xvfb-run", ["-a", "-s", Screen, "dotnet", "run", probe],
            new(gpu) { ["MANTIS_VIDEO_DRIVER"] = "x11", ["MANTIS_AUDIO_DRIVER"] = "dummy", ["MANTIS_SUBMIT_THREAD"] = "1" }, ["WAYLAND_DISPLAY"]);

    using var scratch = new RenderProbe.Scratch("mantis-wayland-");
    string runtime = scratch.Path;
    File.SetUnixFileMode(runtime, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
    var weston = Process.Start(new ProcessStartInfo("weston", ["--backend=headless", "--socket=mantis-probe", "--width=1024", "--height=768"])
    {
        Environment = { ["XDG_RUNTIME_DIR"] = runtime },
        RedirectStandardOutput = true,
        RedirectStandardError = true,
    })!;
    try
    {
        _ = weston.StandardOutput.ReadToEndAsync();
        var log = weston.StandardError.ReadToEndAsync();
        long deadline = Environment.TickCount64 + 10000;
        while (!File.Exists(Path.Combine(runtime, "mantis-probe")) && Environment.TickCount64 < deadline && !weston.HasExited) Thread.Sleep(50);
        Check.That(File.Exists(Path.Combine(runtime, "mantis-probe")), weston.HasExited ? log.Result : "Weston did not start");
        // Headless Weston has no seat, so there is no keyboard focus or clipboard.
        Probe("Wayland", "dotnet", ["run", probe], new(gpu)
        {
            ["MANTIS_VIDEO_DRIVER"] = "wayland", ["WAYLAND_DISPLAY"] = "mantis-probe", ["XDG_RUNTIME_DIR"] = runtime,
            ["MANTIS_PROBE_SEATLESS"] = "1", ["MANTIS_AUDIO_DRIVER"] = "dummy",
        }, ["DISPLAY"]);
    }
    finally
    {
        if (!weston.HasExited) weston.Kill();
        weston.WaitForExit();
    }
    return Task.CompletedTask;
});
