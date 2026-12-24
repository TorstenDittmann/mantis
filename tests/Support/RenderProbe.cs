using System.Diagnostics;
using System.Text.Json.Nodes;
using Microsoft.Playwright;

namespace Mantis.TestSupport;

/// <summary>Build a standalone C# rendering fixture, run it natively, or run its browser probe on a private server.</summary>
public static class RenderProbe
{
    // Chromium's WebGPU falls back to SwiftShader on machines without a GPU.
    public static readonly string[] SoftwareWebGpu =
        ["--enable-unsafe-webgpu", "--enable-unsafe-swiftshader", "--use-webgpu-adapter=swiftshader"];

    /// <summary>
    /// Compile tests/&lt;name&gt;-fixture.cs into folder/dist, with any extra C# files relative to the repository,
    /// such as shared sample code.
    /// </summary>
    public static void Build(string folder, string name, bool web, bool game = false, params string[] sources)
    {
        Directory.CreateDirectory(folder);
        File.Copy(Path.Combine(Repo.Tests, $"{name}-fixture.cs"), Path.Combine(folder, "Program.cs"));
        // A folder becomes the Assets of the fixture, embedded like those of a game.
        var assets = "";
        foreach (var folderSource in sources.Where(Directory.Exists))
            assets += $"<EmbeddedResource Include=\"{folderSource}/**/*\" LogicalName=\"Assets/%(RecursiveDir)%(Filename)%(Extension)\" WithCulture=\"false\" />";
        foreach (var source in sources.Where(s => !Directory.Exists(s)))
            File.Copy(Path.Combine(Repo.Root, source), Path.Combine(folder, Path.GetFileName(source)));
        var sdk = web ? "Microsoft.NET.Sdk.WebAssembly" : "Microsoft.NET.Sdk";
        var refs = web
            ? """
              <ProjectReference Include="$(MantisRoot)/src/Mantis.Graphics/Mantis.Graphics.csproj" />
                  <Compile Include="$(MantisRoot)/src/Mantis.Web/WebRenderer.cs" Link="WebRenderer.cs" />
              """
            : """<ProjectReference Include="$(MantisRoot)/src/Mantis.Native/Mantis.Native.csproj" />""";
        if (game)
            refs += """<ProjectReference Include="$(MantisRoot)/src/Mantis.Game/Mantis.Game.csproj" />""";
        File.WriteAllText(Path.Combine(folder, "Probe.csproj"), $"""
            <Project Sdk="{sdk}">
              <PropertyGroup>
                <TargetFramework>{Repo.TargetFramework}</TargetFramework>
                <OutputType>Exe</OutputType>
                <ImplicitUsings>enable</ImplicitUsings>
                <Nullable>enable</Nullable>
                <AllowUnsafeBlocks>true</AllowUnsafeBlocks>
                <DefineConstants>{(web ? "WEB" : "NATIVE")}</DefineConstants>
                <InvariantGlobalization>true</InvariantGlobalization>
                <WasmBuildNative>false</WasmBuildNative>
                <UsingBrowserRuntimeWorkload>false</UsingBrowserRuntimeWorkload>
                <WasmFingerprintDotnetJs>false</WasmFingerprintDotnetJs>
                <CompressionEnabled>false</CompressionEnabled>
                <!-- Fixtures are thrown away after one run. Trimming them costs ~6s per publish and saves nothing. -->
                <PublishTrimmed>false</PublishTrimmed>
              </PropertyGroup>
              <ItemGroup>{refs}{assets}</ItemGroup>
            </Project>
            """);
        // Resolve the pinned SDK from the repository, also when the runner has newer SDKs.
        Run(Repo.Root, Path.GetDirectoryName(Path.GetFullPath(folder))!, TimeSpan.FromSeconds(240), capture: false, "dotnet", ["publish",
            Path.Combine(folder, "Probe.csproj"), "-c", "Release", "-o", Path.Combine(folder, "dist"),
            $"-p:MantisRoot={Repo.Root}", "-m:1", "--nologo", "--tl:off", "--disable-build-servers"]);
    }

    /// <summary>Run a built native fixture in its folder and return its standard output.</summary>
    public static string Native(string folder, TimeSpan timeout, params string[] args) =>
        Run(folder, Path.GetDirectoryName(Path.GetFullPath(folder))!, timeout, capture: true, "dotnet", ["dist/Probe.dll", .. args]);

    /// <summary>Run a built native fixture with text on its standard input and return its standard output.</summary>
    public static string NativeWithInput(string folder, TimeSpan timeout, string input, params string[] args) =>
        Run(folder, Path.GetDirectoryName(Path.GetFullPath(folder))!, timeout, capture: true, "dotnet", ["dist/Probe.dll", .. args], input);

    /// <summary>Run a windowed fixture directly on macOS or on a private X display under Linux.</summary>
    public static string NativeWindow(string folder, TimeSpan timeout, params string[] args) =>
        OperatingSystem.IsMacOS() ? Native(folder, timeout, args) :
        Run(folder, Path.GetDirectoryName(Path.GetFullPath(folder))!, timeout, capture: true, "xvfb-run",
            ["-a", "env", "MANTIS_VIDEO_DRIVER=x11", "dotnet", "dist/Probe.dll", .. args]);

    /// <summary>Each non-empty line of a fixture's output parsed as JSON.</summary>
    public static JsonNode[] Lines(string output) =>
        [.. output.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).Select(l => JsonNode.Parse(l)!)];

    /// <summary>
    /// Serve a web fixture with tests/&lt;name&gt;-probe.mjs and call its run(args) once per request, each on a fresh
    /// page. Returns each request's result by key.
    /// </summary>
    public static async Task<Dictionary<string, JsonNode?>> WebGpu(string folder, string name,
        IEnumerable<(string Key, object? Args)> requests, string[]? args = null)
    {
        var site = Path.Combine(folder, "dist", "wwwroot");
        File.Copy(Path.Combine(Repo.Root, "src", "Mantis.Web", "wwwroot", "webgpu.js"), Path.Combine(site, "webgpu.js"), true);
        foreach (var script in new[] { "gpu.js", "layout.js" })
            File.Copy(Path.Combine(Repo.Root, "src", "Mantis.Gpu", "Browser", script), Path.Combine(site, script), true);
        File.Copy(Path.Combine(Repo.Tests, $"{name}-probe.mjs"), Path.Combine(site, "probe.mjs"), true);
        File.WriteAllText(Path.Combine(site, "index.html"), "<!doctype html><canvas></canvas>");
        await using var server = await StaticSite.Start(site);
        using var playwright = await Playwright.CreateAsync();
        var path = Environment.GetEnvironmentVariable("CHROMIUM_PATH");
        await using var browser = await playwright.Chromium.LaunchAsync(new()
        {
            ExecutablePath = string.IsNullOrEmpty(path) ? null : path,
            Args = args ?? SoftwareWebGpu,
        });
        var results = new Dictionary<string, JsonNode?>();
        foreach (var (key, value) in requests)
        {
            var page = await browser.NewPageAsync();
            await page.GotoAsync(server.Url);
            // Return JSON text: Playwright's own object serialization adds reference IDs to nested objects.
            var json = await page.EvaluateAsync<string>(
                "async args => JSON.stringify(await (await import('./probe.mjs')).run(JSON.parse(args)))",
                System.Text.Json.JsonSerializer.Serialize(value ?? new { }));
            results[key] = JsonNode.Parse(json);
            await page.CloseAsync();
        }
        return results;
    }

    /// <summary>Parse an optional <c>--out NEW_DIRECTORY</c> and create it. Returns null without one.</summary>
    public static string? OutDirectory(string[] args, string script)
    {
        if (args is ["--out", var dir])
        {
            var path = Path.GetFullPath(dir);
            Check.That(!Directory.Exists(path), $"{path} already exists");
            Directory.CreateDirectory(path);
            return path;
        }
        Check.That(args.Length == 0, $"usage: {script} [--out NEW_DIRECTORY]");
        return null;
    }

    /// <summary>
    /// A captured frame: from the browser result's base64 "png", which is removed from the result, or from the
    /// native fixture's file. Saves a copy as out/name.png when out is set.
    /// </summary>
    public static Rgb Frame(JsonNode result, bool web, string nativePath, string? output, string name)
    {
        byte[] png;
        if (web)
        {
            png = Convert.FromBase64String((string)result["png"]!);
            result.AsObject().Remove("png");
        }
        else
            png = File.ReadAllBytes(nativePath);
        if (output is not null)
            File.WriteAllBytes(Path.Combine(output, name + ".png"), png);
        return Rgb.FromPng(png);
    }

    /// <summary>A temporary directory that is removed on dispose.</summary>
    public sealed class Scratch : IDisposable
    {
        public Scratch(string prefix) => Path = Resolved(Directory.CreateTempSubdirectory(prefix).FullName);
        public string Path { get; }
        public void Dispose() => Directory.Delete(Path, recursive: true);

        // macOS keeps temporary folders under /var, a link to /private/var. MSBuild writes a fixture's project
        // references relative to the unresolved path, and those then climb out of /private. Use the real path.
        private static string Resolved(string path)
        {
            if (OperatingSystem.IsWindows())
                return path;
            var current = "/";
            foreach (var part in path.Split('/', StringSplitOptions.RemoveEmptyEntries))
            {
                current = System.IO.Path.Combine(current, part);
                if (new DirectoryInfo(current).ResolveLinkTarget(returnFinalTarget: true) is { } target)
                    current = target.FullName;
            }
            return current;
        }
    }

    private static string Run(string workingDirectory, string runtime, TimeSpan timeout, bool capture, string file, string[] args, string? input = null)
    {
        var start = new ProcessStartInfo(file, args)
        {
            WorkingDirectory = workingDirectory,
            RedirectStandardOutput = true,
            RedirectStandardError = !capture,
            RedirectStandardInput = true,
        };
        start.Environment["XDG_RUNTIME_DIR"] = runtime;
        // A script started with `dotnet run` passes MSBuild settings to its children. Let nested builds choose their own.
        foreach (var name in new[] { "MSBuildExtensionsPath", "MSBuildSDKsPath", "MSBUILD_EXE_PATH", "MSBuildLoadMicrosoftTargetsReadOnly" })
            start.Environment.Remove(name);
        using var process = Process.Start(start)!;
        if (input is not null)
            process.StandardInput.Write(input);
        process.StandardInput.Close();
        var output = process.StandardOutput.ReadToEndAsync();
        var errors = capture ? Task.FromResult("") : process.StandardError.ReadToEndAsync();
        if (!process.WaitForExit(timeout))
        {
            process.Kill(entireProcessTree: true);
            throw new TimeoutException($"{file} {string.Join(' ', args)} timed out");
        }
        if (process.ExitCode != 0 && !capture)
            Console.Error.WriteLine(output.Result + errors.Result);
        Check.That(process.ExitCode == 0, $"{file} {string.Join(' ', args)} exited with {process.ExitCode}");
        return capture ? output.Result : "";
    }
}
