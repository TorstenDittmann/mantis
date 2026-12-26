using System.Diagnostics;
using System.Text;
using System.Text.Json;

namespace Mantis.Cli;

/// <summary>Publishes games and starts the .NET SDK. Hosts are built on demand, so runs and trace inspection need no GPU or WASM tools.</summary>
internal static class Hosts
{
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
        bool host = args[0].EndsWith(".dll", StringComparison.OrdinalIgnoreCase);
        var start = new ProcessStartInfo("dotnet")
        {
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            // The hosts of a game write UTF-8. The .NET tools use the encoding of the console.
            StandardOutputEncoding = host ? Encoding.UTF8 : null,
            StandardErrorEncoding = host ? Encoding.UTF8 : null,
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
