using System.Diagnostics;
using System.Globalization;
using System.Text.Json;
using Mantis.Core;
using Mantis.Desktop;
using Mantis.LockedGate;

namespace Mantis.Cli;

/// <summary>Development hosts are built on demand. Plain runs and trace inspection have no GPU or WASM dependencies.</summary>
internal static class Hosts
{
    public static int Execute(string[] args, TextWriter output, TextWriter? error = null)
    {
        if (args[0] == "export")
        {
            bool? aot = AotOption(ref args);
            if (args is not ["export", "web", "--out", var destination])
                throw new ArgumentException("Expected export web --out DIR [--aot|--no-aot].");
            return Export("web", destination, output, Project("Mantis.Web"), aot: aot, error: error);
        }

        var request = Parse(args, out var trace);
        string project = Project("Mantis.Desktop");
        Dotnet(["build", project, "-c", "Release", "--nologo", "-v:q"]);
        string dll = Path.Combine(project, "bin", "Release", GameProject.Framework, "Mantis.Desktop.dll");
        string result = Dotnet([dll, "--request"], JsonSerializer.Serialize(request));

        if (request.Png is not null)
        {
            using var data = JsonDocument.Parse(result);
            var root = data.RootElement;
            var receipt = new
            {
                scenario = request.Scene,
                path = request.Png,
                request.View,
                request.Yaw,
                request.Width,
                request.Height,
                request.Delay,
                tick = root.GetProperty("tick").GetInt32(),
                state = root.GetProperty("state").Deserialize<GateState?>(),
                driver = root.GetProperty("driver").GetString(),
                rendererBuild = root.GetProperty("rendererBuild").GetString(),
                build = trace?.Build ?? Headless.Build,
                trace?.RunId,
                breach = root.GetProperty("breach")
            };
            result = JsonSerializer.Serialize(receipt, Command.Json);
            using var sidecar = new StreamWriter(new FileStream(request.Png + ".json", FileMode.CreateNew));
            sidecar.WriteLine(result);
        }
        output.WriteLine(result.Trim());
        return 0;
    }

    internal static HostRequest Parse(string[] args, out RunResult? trace)
    {
        string mode = args[0];
        bool hasScene = args.Length > 1 && !args[1].StartsWith("--", StringComparison.Ordinal);
        string scene = hasScene ? args[1] : Headless.Scenario;
        if (scene is not ("locked-gate" or "breach" or "tiles") || scene == "tiles" && mode != "benchmark")
            throw new ArgumentException("Expected locked-gate or breach, or tiles for benchmarking.");

        var options = new Dictionary<string, string>();
        for (int i = hasScene ? 2 : 1; i < args.Length; i++)
        {
            var key = args[i];
            string value = key == "--breached" ? "true"
                : ++i < args.Length && !args[i].StartsWith("--", StringComparison.Ordinal) ? args[i]
                : throw new ArgumentException($"Expected a value for {key}.");
            if (!options.TryAdd(key, value))
                throw new ArgumentException($"Repeated option '{key}'.");
        }

        string? Take(string key) => options.Remove(key, out var value) ? value : null;
        int Number(string key, int fallback, int min, int max)
        {
            if (Take(key) is not string value) return fallback;
            if (int.TryParse(value, out int n) && n >= min && n <= max) return n;
            throw new ArgumentException($"{key} expects an integer from {min} to {max}.");
        }

        string view = Take("--view") ?? "3d";
        if (view is not ("2d" or "3d") || scene == "breach" && view != "3d")
            throw new ArgumentException("Expected 2d or 3d. Breach supports 3d only.");
        float yaw = 0;
        if (Take("--yaw") is { } angle &&
            (!float.TryParse(angle, CultureInfo.InvariantCulture, out yaw) || !float.IsFinite(yaw)))
            throw new ArgumentException("--yaw expects a finite angle in radians.");

        string? png = null;
        if (mode == "capture")
        {
            png = Path.GetFullPath(Take("--out") ?? throw new ArgumentException("Expected --out FILE.png."));
            if (!png.EndsWith(".png", StringComparison.OrdinalIgnoreCase) || File.Exists(png) || File.Exists(png + ".json"))
                throw new ArgumentException("Choose a new PNG path for --out.");
        }

        trace = null;
        string? traceFile = null;
        ScheduledInput<GateInput>[]? inputs = null;
        int tick = 0, delay = GateGame.DefaultDelay;
        if (scene == Headless.Scenario)
        {
            if (Take("--from") is { } path)
            {
                trace = Command.ReadRun(path);
                delay = trace.Delay;
                traceFile = Path.GetFullPath(path);
            }
            else
            {
                delay = Number("--delay", delay, 1, 1_000_000);
                if (Take("--replay") is { } replay)
                    inputs = Command.ReadReplay(replay).Inputs.ToArray();
            }
            tick = Number("--tick", mode == "capture" ? trace?.Tick ?? 0 : 0, 0, trace?.Tick ?? Headless.MaxTick);
        }

        int actors = scene == "tiles" ? Number("--actors", 100, 100, 1000) : 100;
        if (actors is not (100 or 1000)) throw new ArgumentException("Expected 100 or 1000 actors.");
        var request = new HostRequest(mode, scene, view,
            Number("--width", 1280, 320, 4096), Number("--height", 720, 180, 4096), tick, delay,
            scene == "breach" ? Number("--scale", 1, 1, 8) : 1,
            scene == "breach" && mode != "benchmark" && Take("--breached") != null, yaw,
            mode == "benchmark" ? Number("--frames", 120, 3, 36000) : 0, actors,
            png, inputs, trace?.Frames![tick].State, traceFile);
        if (options.Count != 0)
            throw new ArgumentException($"Unsupported option '{options.First().Key}' for {mode} {scene}.");
        return request;
    }

    /// <summary>
    /// Remove a trailing --aot or --no-aot from a web export. Null keeps the default: compile ahead of time
    /// when the wasm-tools workload is installed and interpret IL otherwise.
    /// </summary>
    internal static bool? AotOption(ref string[] args)
    {
        if (args is not ["export", "web", .., "--aot" or "--no-aot"]) return null;
        bool aot = args[^1] == "--aot";
        args = args[..^1];
        return aot;
    }

    /// <summary>
    /// Publish a web or desktop bundle. Web builds compile the game and engine to WebAssembly ahead of time
    /// by default, which needs the wasm-tools workload. Without the workload the default falls back to the
    /// IL interpreter with a note on <paramref name="error"/>. <paramref name="aot"/> true requires AOT and
    /// false always interprets.
    /// </summary>
    internal static int Export(string platform, string destination, TextWriter output, string project, string? root = null,
        CancellationToken token = default, bool? aot = null, TextWriter? error = null, string[]? properties = null,
        Action<string>? finish = null, string? assets = null, string executable = "Desktop")
    {
        string target = Path.TrimEndingDirectorySeparator(Path.GetFullPath(destination));
        if (Path.Exists(target))
            throw new ArgumentException($"Choose a new output directory for the {platform} bundle.");
        var timer = Stopwatch.StartNew();
        // Stage beside the target. Only a complete verified directory becomes visible to the caller.
        string parent = Path.GetDirectoryName(target) ?? throw new ArgumentException("Choose an output directory.");
        Directory.CreateDirectory(parent);
        string stage = Path.Combine(parent, $".mantis-{Guid.NewGuid():N}");
        Directory.CreateDirectory(stage);
        try
        {
            string publish = Path.Combine(stage, "publish");
            string[] native = ["--self-contained", "true", "-p:PublishSingleFile=true", "-p:DebugType=None"];
            if (aot != null && platform != "web") throw new ArgumentException("--aot and --no-aot apply to web exports.");
            bool compiled = platform == "web" && aot != false;
            string[] Publish(bool ahead) => ["publish", project, "-c", "Release", "-o", publish, "--nologo", "-v:q",
                .. platform == "desktop" ? native : Array.Empty<string>(),
                .. ahead ? WebAot : Array.Empty<string>(),
                .. root == null ? Array.Empty<string>() : new[] { $"-p:MantisRoot={root}" },
                .. properties ?? []];
            var (status, result, messages) = Launch(Publish(compiled), token: token);
            if (status != 0 && compiled && aot == null && MissingWasmTools(result + messages))
            {
                // Keep the CPU-only workflow working on machines without the workload.
                error?.WriteLine("The wasm-tools workload is not installed, so this web export interprets IL. " +
                    "Run 'dotnet workload install wasm-tools' for a faster ahead-of-time build, or pass --no-aot to skip this check.");
                compiled = false;
                (status, result, messages) = Launch(Publish(false), token: token);
            }
            if (status != 0 && compiled && MissingWasmTools(result + messages))
                throw new ArgumentException("--aot needs the wasm-tools workload. Run 'dotnet workload install wasm-tools' or pass --no-aot.");
            if (status != 0)
                throw new IOException($"Host failed ({status}). {Failure(Publish(compiled), messages, result)}".Trim());
            var source = new DirectoryInfo(platform == "web" ? Path.Combine(publish, "wwwroot") : publish);
            string entry = platform == "web" ? "index.html" : OperatingSystem.IsWindows() ? executable + ".exe" : executable;
            if (!File.Exists(Path.Combine(source.FullName, entry)))
                throw new IOException($"Publish produced no {entry}.");
            if (platform == "web") SizeRuntime(Path.Combine(source.FullName, "_framework"));
            finish?.Invoke(source.FullName);
            var files = source.GetFiles("*", SearchOption.AllDirectories);
            long size = files.Sum(f => f.Length);
            token.ThrowIfCancellationRequested();
            Directory.Move(source.FullName, target);
            output.WriteLine(JsonSerializer.Serialize(new
            {
                directory = target, entry, files = files.Length, bytes = size, elapsedMs = timer.ElapsedMilliseconds,
                aot = platform == "web" ? compiled : (bool?)null, assets
            }, ExportJson));
        }
        finally
        {
            Directory.Delete(stage, recursive: true);
        }
        return 0;
    }

    // The boot config names the size of every module, for the page's loading bar, except that of a relinked runtime.
    // After an ahead-of-time build that one is most of the download.
    internal static void SizeRuntime(string framework)
    {
        string config = Path.Combine(framework, "dotnet.js");
        if (!File.Exists(config)) return;
        string text = File.ReadAllText(config), sized = System.Text.RegularExpressions.Regex.Replace(text,
            @"(""wasmNative"":\s*\[\s*\{)(\s*)(?=""name"":\s*""(?<name>[^""]+)"")", m =>
            {
                var module = new FileInfo(Path.Combine(framework, m.Groups["name"].Value));
                return module.Exists ? $"{m.Groups[1].Value}{m.Groups[2].Value}\"payloadSize\": {module.Length},{m.Groups[2].Value}" : m.Value;
            });
        if (sized != text) File.WriteAllText(config, sized);
    }

    // AOT relinks the runtime with the compiled game and strips the IL bodies it replaced (the SDK default).
    // Measured on Outpost and Glasshouse, -O3 bitcode and link flags were no faster than the SDK's -O2.
    private static readonly string[] WebAot =
        ["-p:RunAOTCompilation=true", "-p:WasmBuildNative=true", "-p:UsingBrowserRuntimeWorkload=true"];

    private static readonly JsonSerializerOptions ExportJson =
        new() { DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull };

    // NETSDK1147 names the workloads a project needs. Only a missing wasm-tools workload falls back.
    internal static bool MissingWasmTools(string log) =>
        log.Contains("NETSDK1147", StringComparison.Ordinal) && log.Contains("wasm-tools", StringComparison.Ordinal);

    private static string Project(string name)
    {
        var path = Path.GetFullPath(Path.Combine("src", name));
        if (!File.Exists(Path.Combine(path, name + ".csproj")) || !File.Exists("Mantis.slnx"))
            throw new ArgumentException($"Run this command from the Mantis source root with the .NET 11 SDK ({name}).");
        return path;
    }

    internal static string Dotnet(string[] args, string? input = null, CancellationToken token = default)
    {
        var (status, result, messages) = Launch(args, input, token);
        if (status != 0)
            throw new IOException($"Host failed ({status}). {Failure(args, messages, result)}".Trim());
        return result;
    }

    // Name the command when it printed nothing, so a silent failure still says which step broke.
    private static string Failure(string[] args, string messages, string result) =>
        string.IsNullOrWhiteSpace(messages + result)
            ? $"'dotnet {string.Join(' ', args)}' printed nothing."
            : $"{messages} {result}";

    internal static (int Exit, string Output, string Error) Launch(string[] args, string? input = null, CancellationToken token = default)
    {
        var start = new ProcessStartInfo("dotnet")
        {
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false
        };
        foreach (var argument in args) start.ArgumentList.Add(argument);
        start.Environment["DOTNET_NOLOGO"] = "1";
        // Build without a resident MSBuild server. In CI a build that started right after a server
        // from an earlier step found no running server, launched a second one, reached the earlier
        // server's socket at the shared /tmp path and exited 1 with no output when that server dropped
        // the connection. Worker node reuse and the shared compiler are unaffected.
        start.Environment["DOTNET_CLI_USE_MSBUILD_SERVER"] = "0";
        token.ThrowIfCancellationRequested();
        if (token.CanBeCanceled)
        {
            // Don't leave build nodes behind or kill a compiler shared with another session.
            start.Environment["MSBUILDDISABLENODEREUSE"] = "1";
            start.Environment["UseSharedCompilation"] = "false";
        }
        using var process = new Process { StartInfo = start };
        try { process.Start(); }
        catch (System.ComponentModel.Win32Exception ex) { throw new IOException($"Could not start dotnet. {ex.Message}", ex); }
        var stdout = process.StandardOutput.ReadToEndAsync();
        var stderr = process.StandardError.ReadToEndAsync();
        if (input is not null) process.StandardInput.Write(input);
        process.StandardInput.Close();
        try
        {
            process.WaitForExitAsync(token).GetAwaiter().GetResult();
        }
        catch (OperationCanceledException)
        {
            // Reap the build and its workers before the next command acquires the project.
            try { process.Kill(entireProcessTree: true); }
            catch (InvalidOperationException) when (process.HasExited) { }
            process.WaitForExit();
            Task.WhenAll(stdout, stderr).GetAwaiter().GetResult();
            throw;
        }
        token.ThrowIfCancellationRequested();
        string messages = stderr.GetAwaiter().GetResult();
        string result = stdout.GetAwaiter().GetResult();
        return (process.ExitCode, result, messages);
    }
}
