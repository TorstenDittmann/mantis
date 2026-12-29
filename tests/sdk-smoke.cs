// Install a packed Mantis SDK outside the checkout and exercise the installed tool.
// Usage: dotnet run tests/sdk-smoke.cs -- [PACKAGES] [--version VERSION] [--web] [--desktop]
//   PACKAGES   folder with Mantis.Cli.Local.<version>.nupkg (default artifacts/packages)
//   --web      also publish and check the WebAssembly bundle
//   --desktop  also publish and check the native bundle
#:project Support/Mantis.TestSupport.csproj
#:property PublishAot=false
using System.Text.Json.Nodes;
using System.Xml.Linq;
using Mantis.TestSupport;

const string Package = "Mantis.Cli.Local";
string[] required =
[
    "Mantis.Game/Assets.cs", "Mantis.Game/Assets.Scene.cs", "Mantis.Game/Assets.SceneMaterials.cs", "Mantis.Game/ModelScene.cs",
    "Mantis.Game/ModelPose.cs", "Mantis.Rendering/DynamicInstances.cs", "Mantis.Rendering/SurfaceMaps.cs",
    "Mantis.Rendering/EnvironmentMap.cs", "Mantis.Rendering/LocalLight.cs", "Mantis.Game/Prefab.cs", "Mantis.Game/Assets.Prefabs.cs",
    "Mantis.Rendering/MeshDetailSet.cs", "Mantis.Rendering/MeshTangents.cs", "Mantis.Rendering/MeshCollider.cs",
    "Mantis.Rendering/LodGroup.cs", "Mantis.Rendering/GeometryAudit.cs", "Mantis.Headless/GeometryCommand.cs",
    "Mantis.Rendering/PbrAtlas.cs", "Mantis.Rendering/PbrMaterial.cs", "Mantis.Rendering/RenderGraph.cs",
    "Mantis.Rendering/ParticleEmitter.cs", "Mantis.Rendering/Particles/particles.surface.gz",
    "Mantis.Graphics/FrameTargets.cs", "Mantis.Graphics/MaterialImages.cs", "Mantis.Graphics/Shaders/mapped.frag.wgsl",
    "Mantis.Graphics/Shaders/cutout.frag.wgsl", "Mantis.Graphics/Shaders/post.vert.wgsl", "Mantis.Graphics/Shaders/post.frag.wgsl",
    "Mantis.Gpu/Api.Device.cs", "Mantis.Gpu/Native/WebGpu.g.cs", "Mantis.Gpu/wgpu-native-LICENSE.txt", "Mantis.Gpu/wgpu-native-THIRD-PARTY.txt", "Mantis.Gpu/webgpu-headers-LICENSE.txt", "Mantis.Gpu/Browser/gpu.js",
    "Mantis.Gpu/Browser/layout.js", "Mantis.Web/wwwroot/webgpu.js",
    "Mantis.Rendering/Text/Font.cs", "Mantis.Rendering/Text/brotli-tables.gz", "Mantis.Rendering/Text/brotli-LICENSE.txt",
    "Mantis.Graphics/Shaders/flowxdog.frag.wgsl",
    "Mantis.Rendering/ShaderPrimitives.cs", "Mantis.Rendering/ShaderPrimitives.Materials.cs",
    "Mantis.Rendering/ShaderPrimitives.Noise.cs", "Mantis.Rendering/ShaderPrimitives.Illustration.cs",
    "Mantis.Rendering/TonalArtMap.cs", "Mantis.Rendering/vgpu-LICENSE.txt",
    "Mantis.Rendering/Ui/UiScreen.cs", "Mantis.Graphics/Shaders/ui.frag.wgsl",
    "Mantis.Rendering/Skies/DaySky.cs", "Mantis.Rendering/Skies/sky.surface.gz",
    "Mantis.Rendering/Waters/WaterGeometry.cs", "Mantis.Rendering/Waters/sea.surface.gz", "Mantis.Rendering/Waters/river.surface.gz",
    "Mantis.Rendering/Waters/below.surface.gz",
];

return await Check.Run(() =>
{
    var packages = Path.Combine(Repo.Root, "artifacts", "packages");
    var version = XDocument.Load(Path.Combine(Repo.Root, "src", "Mantis.Cli", "Mantis.Cli.csproj")).Descendants("Version").First().Value;
    bool web = false, desktop = false;
    for (var i = 0; i < args.Length; i++)
        switch (args[i])
        {
            case "--web": web = true; break;
            case "--desktop": desktop = true; break;
            case "--version" when i + 1 < args.Length: version = args[++i]; break;
            case var folder when !folder.StartsWith('-'): packages = Path.GetFullPath(folder); break;
            default: throw new CheckFailed("usage: sdk-smoke.cs [PACKAGES] [--version VERSION] [--web] [--desktop]");
        }
    var package = Path.Combine(packages, $"{Package}.{version}.nupkg");
    Check.That(File.Exists(package), $"Missing local tool package {package}");

    string[] unset = [.. Environment.GetEnvironmentVariables().Keys.Cast<string>().Where(k => k.ToUpperInvariant() is
        "MANTIS_ROOT" or "MANTISROOT" or "PWD" or "OLDPWD" or "DISPLAY" or "WAYLAND_DISPLAY")];
    var environment = new Dictionary<string, string>
    {
        ["DOTNET_NOLOGO"] = "1", ["DOTNET_CLI_TELEMETRY_OPTOUT"] = "1", ["MSBUILDDISABLENODEREUSE"] = "1",
        ["DOTNET_CLI_USE_MSBUILD_SERVER"] = "0", ["UseSharedCompilation"] = "false",
    };
    Dictionary<string, string> With(params (string Key, string Value)[] changes)
    {
        var result = new Dictionary<string, string>(environment);
        foreach (var (key, value) in changes)
            result[key] = value;
        return result;
    }
    (int Code, string Output, string Error) Raw(string directory, string file, object[] command, Dictionary<string, string>? changed = null,
        string? input = null, int seconds = 600) =>
        Command.Run(file, command, directory, changed ?? environment, input, TimeSpan.FromSeconds(seconds), unset);
    string Execute(string directory, string file, params object[] command)
    {
        var result = Raw(directory, file, command);
        Check.That(result.Code == 0, $"{file} {string.Join(' ', command)} exited {result.Code}\n{result.Output}\n{result.Error}");
        return result.Output;
    }

    using var scratch = new RenderProbe.Scratch("mantis-sdk-");
    var work = Paths.Real(scratch.Path);
    Check.That(!work.StartsWith(Repo.Root + Path.DirectorySeparatorChar), "Use a system temp directory outside the Mantis checkout");
    // CI images may also contain a newer SDK. Pin the same .NET 11 family for the host and clients.
    File.Copy(Path.Combine(Repo.Root, "global.json"), Path.Combine(work, "global.json"));
    var tools = Path.Combine(work, "tools");
    var project = Path.Combine(work, "Duck Patrol");
    // Isolate this install from cached packages of the same version. Game builds
    // can still reuse normal .NET runtime packs and third-party dependencies.
    {
        var feed = Directory.CreateDirectory(Path.Combine(work, "feed")).FullName;
        File.Copy(package, Path.Combine(feed, Path.GetFileName(package)));
        var installed = Raw(work, "dotnet", ["tool", "install", Package, "--tool-path", tools, "--version", version, "--source", feed],
            With(("NUGET_PACKAGES", Path.Combine(work, "packages"))));
        Check.That(installed.Code == 0, installed.Output + installed.Error);
        Directory.Delete(feed, recursive: true);
    }
    var tool = Path.Combine(tools, OperatingSystem.IsWindows() ? "mantis.exe" : "mantis");
    JsonNode Mantis(string directory, params object[] command) => JsonNode.Parse(Execute(directory, tool, command))!;

    Check.Equal(version, Execute(work, tool, "--version").Trim());
    var report = Mantis(work, "doctor", "--json");
    Check.That((bool)report["ready"]! && (string?)report["version"] == version && (string?)report["engine"] == "package", report);
    // The package has the files of every host. A phone may still need a workload or a Mac, and doctor says so.
    Check.That((string?)report["project"]!["selection"] == "none"
        && report["targets"]!.AsObject().All(t => Truthy(t.Value) || t.Key is "android" or "ios" && report["missing"]!.AsObject().ContainsKey(t.Key)), report);
    Check.That(((string)report["dotnet"]!["sdk"]!).StartsWith("11.") && (string?)report["format"] == "mantis.doctor/1", report);
    // A probe must leave even an invalid project entirely untouched and keep paths out of reports.
    var probe = Directory.CreateDirectory(Path.Combine(work, "private-project-name")).FullName;
    void Diagnostic(string code, params (string, string)[] changes)
    {
        var check = Raw(work, tool, ["doctor", "--json", "--project", probe], With(changes), seconds: 60);
        Check.That(check.Error.Length == 0 && check.Code == 1, check);
        Check.That(!check.Output.Contains("private-project-name") && !check.Output.Contains(work), check.Output);
        var result = JsonNode.Parse(check.Output)!;
        Check.That(!(bool)result["ready"]! && result["issues"]!.AsArray().Any(i => (string?)i!["code"] == code), result);
    }

    Diagnostic("project.missing");
    File.WriteAllText(Path.Combine(probe, "Game.csproj"), "not an MSBuild project");
    var stale = Path.Combine(probe, "secret-checkout");
    Diagnostic("engine.override", ("MANTIS_ROOT", stale));
    // The server must still start with a bad override so an agent can diagnose it.
    var packets = """
        {"jsonrpc": "2.0", "id": 1, "method": "initialize", "params": {"protocolVersion": "2025-06-18"}}
        {"jsonrpc": "2.0", "method": "notifications/initialized"}
        {"jsonrpc": "2.0", "id": 2, "method": "tools/call", "params": {"name": "doctor", "arguments": {}}}

        """;
    var server = Raw(work, tool, ["mcp", "--project", probe], With(("MANTIS_ROOT", stale)), packets, 60);
    Check.That(server.Code == 0, server);
    Check.That(server.Error.Length == 0 && !server.Output.Contains("private-project-name") && !server.Output.Contains("secret-checkout"), server);
    var replies = server.Output.Split('\n', StringSplitOptions.RemoveEmptyEntries).Select(l => JsonNode.Parse(l)!)
        .ToDictionary(m => (int)m["id"]!, m => m["result"]!);
    Check.Equal(version, (string?)replies[1]["serverInfo"]!["version"]);
    Check.That((bool)replies[2]["isError"]! && replies[2]["structuredContent"] is null, replies[2]);
    var issue = JsonNode.Parse((string)replies[2]["content"]![0]!["text"]!)!;
    Check.That(!(bool)issue["ready"]! && (string?)issue["issues"]![0]!["code"] == "engine.override", issue);
    // The app host can still start using DOTNET_ROOT while no SDK command is on PATH.
    Diagnostic("dotnet.missing", ("PATH", probe));
    Check.That(Directory.EnumerateFileSystemEntries(probe).SequenceEqual([Path.Combine(probe, "Game.csproj")]), "the probe changed the project");

    // The guides and examples travel inside the tool. No checkout is near.
    Check.That(Mantis(work, "docs", "search", "climb a ledge", "--json")["found"]!.AsArray().Any(f => ((string)f!["topic"]!).StartsWith("physics#")), "docs search");
    Check.That(((string)Mantis(work, "docs", "example-walk", "--json")["text"]!).Contains("ProjectGame : CommandGame"), "docs example-walk");

    var created = Mantis(work, "new", project);
    Check.That(File.ReadAllText(Path.Combine(project, "AGENTS.md")).Contains("mantis doctor"), "AGENTS.md");
    Check.That(JsonNode.DeepEquals(Mantis(project, "doctor", "--json")["project"], JsonNode.Parse("""{"selection": "current", "found": true}""")),
        "doctor in the project");
    Check.Equal("Duck Patrol", (string?)created["title"]);
    var root = XDocument.Load(Path.Combine(project, "Mantis.local.props")).Descendants("MantisRoot").First().Value;
    var sdk = Paths.Real(root);
    Check.That(Directory.Exists(sdk) && sdk.StartsWith(work + Path.DirectorySeparatorChar), $"Unexpected SDK location {sdk}");
    var gameReference = Path.Combine(sdk, "src", "Mantis.Game", "Mantis.Game.csproj");
    var transport = Path.Combine(sdk, "src", "Mantis.Transport");
    void Shipped()
    {
        Check.That(File.Exists(gameReference), gameReference);
        foreach (var script in new[] { "mantis_blender.py", "mantis_reimport.py" })
            Check.That(File.Exists(Path.Combine(sdk, "tools", script)), script);
        foreach (var file in required)
            Check.That(File.Exists(Path.Combine(sdk, "src", file)), file);
        // The server-side assembly ships as source and stays out of client dependency graphs.
        Check.That(File.Exists(Path.Combine(transport, "Mantis.Transport.csproj")) && File.Exists(Path.Combine(transport, "TlsAuthority.cs")), transport);
    }
    Shipped();
    var check = Mantis(project, "check");
    Check.That(check["objects"]!.AsArray().Any(o => (string?)o == "duck-1"), check);
    var audit = Mantis(project, "audit", "--no-build", "--view", "3d", "--tick", 15);
    Check.That((int)audit["tick"]! == 15 && (int)audit["audit"]!["triangles"]! > 0 && !Truthy(audit["audit"]!["errors"]), audit);
    var restore = JsonNode.Parse(File.ReadAllText(Path.Combine(project, "obj", "project.assets.json")))!;
    var references = restore["project"]!["restore"]!["frameworks"]!.AsObject()
        .SelectMany(f => f.Value!["projectReferences"]!.AsObject().Select(r => Paths.Real(r.Key))).ToHashSet();
    Check.That(references.Contains(Paths.Real(gameReference)), string.Join(",", references));
    Check.That(!references.Any(r => r.StartsWith(transport + Path.DirectorySeparatorChar)), string.Join(",", references));

    JsonNode Verify(string name, bool rescued)
    {
        var trace = Path.Combine(work, $"{name}.json");
        var result = Mantis(project, "run", "--seed", 17, "--verify", "--expect-complete", "--save", trace);
        Check.That((bool)result["verified"]! && (bool)result["completed"]! && (int)result["tick"]! == 210, result);
        var duck = Mantis(project, "inspect", trace, "duck-1", "--tick", 15);
        Check.That((bool)duck["fields"]!["rescued"]! == rescued, duck);
        return result["build"]!;
    }

    var before = Verify("before", false);
    // A cleaned project must recover its generated SDK from the installed tool, with the feed gone.
    Directory.Move(sdk, Path.Combine(work, "previous-sdk"));
    var source = Path.Combine(project, "Game.cs");
    var original = File.ReadAllText(source);
    Check.That(original.Contains("RescueRange = 1"), "the template changed");
    File.WriteAllText(source, original.Replace("RescueRange = 1", "RescueRange = 2"));
    var after = Verify("after", true);
    Shipped();
    Check.That(!JsonNode.DeepEquals(before, after), "The installed SDK reused the old game build");
    Console.WriteLine($"{Package} {version} verified both builds and the rescue change at tick 15.");

    foreach (var (target, wanted) in new[] { ("web", web), ("desktop", desktop) })
    {
        if (!wanted)
            continue;
        var output = Path.Combine(work, target);
        var bundle = Mantis(project, "export", target, "--out", output);
        Check.That(Paths.Real((string)bundle["directory"]!) == Paths.Real(output) && (long)bundle["bytes"]! > 0, bundle);
        string entry, notices, license;
        if (target == "web")
        {
            (entry, notices, license) = ("index.html", output, "MIT.txt");
            var modules = Directory.GetFiles(Path.Combine(output, "_framework"), "*.wasm");
            Check.That(modules.Length > 0, bundle);
            var path = System.Text.Encoding.UTF8.GetBytes(work);
            foreach (var module in modules)
                Check.That(File.ReadAllBytes(module).AsSpan().IndexOf(path) < 0, $"Build path exposed in {Path.GetFileName(module)}");
            foreach (var name in new[] { "webgpu.js", "gpu.js", "layout.js" })
                Check.That(new FileInfo(Path.Combine(output, name)).Length > 0, name);
            Check.That(!File.Exists(Path.Combine(output, "webgl.js")), "webgl.js");
            foreach (var name in new[] { "brotli.txt", "vgpu.txt", "webgpu-headers.txt" })
                Check.That(new FileInfo(Path.Combine(output, name)).Length > 0, name);
        }
        else
        {
            (entry, notices, license) = (OperatingSystem.IsWindows() ? "Desktop.exe" : "Desktop", Path.Combine(output, "licenses"), "Mantis.txt");
            if (!OperatingSystem.IsWindows())
                Check.That(File.GetUnixFileMode(Path.Combine(output, entry)).HasFlag(UnixFileMode.UserExecute), bundle);
            foreach (var name in new[] { "wgpu-native.txt", "wgpu-native-third-party.txt", "webgpu-headers.txt", "brotli.txt", "vgpu.txt" })
                Check.That(new FileInfo(Path.Combine(notices, name)).Length > 0, name);
            // The renderer loads wgpu-native from disk. A single-file publish must not drop it.
            var runtimes = Path.Combine(output, "runtimes");
            Check.That(Directory.Exists(runtimes) && Directory.EnumerateFiles(runtimes, "*wgpu_native.*", SearchOption.AllDirectories)
                .Any(f => new FileInfo(f).Length > 0), bundle);
        }
        Check.That((string?)bundle["entry"] == entry && new FileInfo(Path.Combine(output, entry)).Length > 0, bundle);
        Check.That(File.ReadAllBytes(Path.Combine(notices, license)).AsSpan().SequenceEqual(File.ReadAllBytes(Path.Combine(sdk, "LICENSE"))), license);
        foreach (var name in new[] { "DOTNET.txt", "THIRD-PARTY-NOTICES.txt" })
            Check.That(new FileInfo(Path.Combine(notices, name)).Length > 0, name);
        Console.WriteLine($"Verified {target} export and license notices.");
    }
    // The other starting points come with the package too.
    var base3d = Path.Combine(work, "Third Person");
    Mantis(work, "new", base3d, "--template", "third-person");
    var finished = Mantis(base3d, "run", "--verify", "--expect-complete");
    Check.That((bool)finished["succeeded"]!, finished);
    return Task.CompletedTask;
});

static bool Truthy(JsonNode? node) => node switch
{
    null => false,
    JsonArray array => array.Count > 0,
    JsonObject obj => obj.Count > 0,
    JsonValue value when value.TryGetValue(out bool b) => b,
    JsonValue value when value.TryGetValue(out string? s) => !string.IsNullOrEmpty(s),
    JsonValue value when value.TryGetValue(out double d) => d != 0,
    _ => true,
};
