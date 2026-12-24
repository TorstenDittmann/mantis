// Prepare a game for two targets and run its exports after detaching the project.
// Usage: dotnet run tests/asset-targets-smoke.cs -- [--out NEW_DIRECTORY]
// CI web: Load selected assets from detached desktop and web bundles
#:project Support/Mantis.TestSupport.csproj
#:property PublishAot=false
using System.Buffers.Binary;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using Mantis.TestSupport;

(byte, byte, byte) full = (217, 71, 42), compact = (24, 180, 156);

return await Check.Run(async () =>
{
    var output = RenderProbe.OutDirectory(args, "asset-targets-smoke.cs");
    using var scratch = new RenderProbe.Scratch("mantis-targets-");
    var work = Paths.Real(scratch.Path);
    var project = Path.Combine(work, "Target Probe");
    var environment = new Dictionary<string, string>
    {
        ["MANTIS_ROOT"] = Repo.Root, ["XDG_RUNTIME_DIR"] = work, ["DOTNET_NOLOGO"] = "1",
        ["DOTNET_CLI_TELEMETRY_OPTOUT"] = "1", ["MSBUILDDISABLENODEREUSE"] = "1",
    };
    File.Copy(Path.Combine(Repo.Root, "global.json"), Path.Combine(work, "global.json"));

    string Execute(string file, IEnumerable<object> arguments, int code = 0, string? input = null)
    {
        var (exit, stdout, stderr) = Command.Run(file, arguments, work, environment, input);
        Check.That(exit == code, (file, string.Join(' ', arguments), exit, stderr, stdout));
        return code == 2 ? stderr : stdout;
    }
    JsonNode Mantis(params object[] arguments) => JsonNode.Parse(Execute("dotnet", [Repo.Cli, .. arguments, "--project", project]))!;
    string Rejected(params object[] arguments) => Execute("dotnet", [Repo.Cli, .. arguments, "--project", project], code: 2);
    JsonNode Stale(params object[] arguments) => JsonNode.Parse(Execute("dotnet", [Repo.Cli, .. arguments, "--project", project], code: 1))!;

    JsonNode PrepareWeb(bool check)
    {
        JsonObject[] packets =
        [
            new() { ["id"] = 1, ["method"] = "initialize", ["params"] = new JsonObject
            {
                ["protocolVersion"] = "2025-06-18", ["capabilities"] = new JsonObject(),
                ["clientInfo"] = new JsonObject { ["name"] = "targets-smoke", ["version"] = "1" },
            } },
            new() { ["method"] = "notifications/initialized", ["params"] = new JsonObject() },
            new() { ["id"] = 2, ["method"] = "tools/call", ["params"] = new JsonObject
            {
                ["name"] = "prepare", ["arguments"] = new JsonObject { ["target"] = "web", ["check"] = check },
            } },
        ];
        var request = string.Concat(packets.Select(p => new JsonObject { ["jsonrpc"] = "2.0" }.Also(p).ToJsonString() + "\n"));
        var replies = Execute("dotnet", [Repo.Cli, "mcp", "--project", project], input: request);
        var lines = replies.Split('\n', StringSplitOptions.RemoveEmptyEntries).Select(l => JsonNode.Parse(l)!).ToArray();
        Check.That(lines.Length == 2 && (int)lines[0]["id"]! == 1 && (int)lines[1]["id"]! == 2, replies);
        var result = lines[1]["result"]!;
        Check.That(!(bool)result["isError"]! && JsonNode.DeepEquals(result["structuredContent"],
            JsonNode.Parse((string)result["content"]![0]!["text"]!)), result);
        return result["structuredContent"]!;
    }

    void Blocked(string target)
    {
        var destination = Path.Combine(work, "rejected");
        var message = Rejected("export", target, "--out", destination);
        Check.That(message.Contains("prepare", StringComparison.OrdinalIgnoreCase) && !Path.Exists(destination), message);
    }

    (JsonArray Frames, string Entry) Export(string target, string variant, int width)
    {
        var trace = Mantis("run", "--trace", "--verify", "--expect-complete");
        Check.That((bool)trace["verified"]! && (int)trace["tick"]! == 60, trace["tick"]);
        var expected = new JsonObject { ["door"] = Marker(variant), ["frame"] = Marker("shared"), ["width"] = width };
        Check.That(JsonNode.DeepEquals(trace["frames"]![1]!["state"]!["art"], expected), trace["frames"]![1]);
        var folder = Path.Combine(work, target);
        var bundle = Mantis("export", target, "--out", folder);
        Check.That(Same((string)bundle["directory"]!, folder) && (long)bundle["bytes"]! > 0, bundle);
        Package(folder, variant);
        Console.WriteLine($"Exported {target} with {variant} scene and {width}px sprite.");
        return (trace["frames"]!.AsArray(), Path.Combine(folder, (string)bundle["entry"]!));
    }

    Execute("dotnet", [Repo.Cli, "new", project]);
    Fixture(project);
    var first = Mantis("prepare");
    var fullFiles = Resources(project);
    Receipt(first, "universal", [], fullFiles, ["full.gltf", "shared.gltf"]);
    Receipt(Mantis("prepare", "--target", "universal", "--check"), "universal", fullFiles, fullFiles, []);
    var web = PrepareWeb(false);
    var compactFiles = Resources(project);
    Receipt(web, "web", fullFiles, compactFiles, ["compact.gltf"]);
    Blocked("desktop");

    // Changing the active source must also block a matching-target export.
    File.WriteAllBytes(Path.Combine(project, "Art", "compact.png"), Solid(4, 4, compact));
    var stale = Stale("prepare", "--target", "web", "--check");
    Check.That(Names(stale["changed"]).SequenceEqual(["compact.png"]) && (string?)stale["status"] == "stale", stale);
    Blocked("web");
    Check.That(SameFiles(Resources(project), compactFiles), "a blocked export changed the prepared files");
    var updated = Mantis("prepare", "--target", "web");
    var ready = Resources(project);
    Receipt(updated, "web", compactFiles, ready, []);
    Check.That(Names(updated["changed"]).SequenceEqual(["compact.png"]) && (string?)updated["fingerprint"] == (string?)stale["fingerprint"], updated);
    var current = Mantis("prepare", "--target", "web", "--check");
    Check.That(JsonNode.DeepEquals(current, PrepareWeb(true)), current);
    Receipt(current, "web", ready, ready, []);
    var (webFrames, _) = Export("web", "compact", 4);

    var desktop = Mantis("prepare", "--target", "desktop");
    Receipt(desktop, "desktop", ready, fullFiles, ["full.gltf"]);
    Check.That(SameFiles(Resources(project), fullFiles)
        && new[] { first, updated, desktop }.Select(r => (string?)r["fingerprint"]).Distinct().Count() == 3, desktop);
    Blocked("web");
    var (nativeFrames, entry) = Export("desktop", "full", 16);
    // A runtime-specific export carries only its own wgpu-native library, which the capture below loads.
    var parent = Path.GetDirectoryName(entry)!;
    var wgpu = Directory.EnumerateFileSystemEntries(parent, "*wgpu_native*", SearchOption.AllDirectories)
        .Select(p => Path.GetRelativePath(parent, p).Replace('\\', '/')).ToArray();
    Check.That(wgpu.Length == 1 && Regex.IsMatch(wgpu[0], @"^runtimes/[a-z]+-(x64|arm64)/native/(lib)?wgpu_native\.\w+$"), string.Join(",", wgpu));

    // Both hosts now have to resolve all resources from the published bundles.
    Directory.Move(project, Path.Combine(work, "detached"));
    var png = Path.Combine(work, "frame.png");
    var capture = JsonNode.Parse(Execute(entry, ["capture", "--out", png, "--tick", 1, "--width", 640, "--height", 360]))!;
    Check.That(JsonNode.DeepEquals(capture["state"], nativeFrames[1]!["state"]), capture);
    Swatches(Rgb.Load(png), full, "desktop", output);
    await using (var site = await StaticSite.Start(Path.Combine(work, "web")))
    {
        var views = await Cinematic.BrowserViews(site.Url, "Target Probe", webFrames, ["opaque"], [1]);
        Swatches(views[0].Image, compact, "web", output);
    }
    Console.WriteLine("Verified packaged desktop and browser pixels and replay state with the source project detached.");
});

static string Marker(string name) => $"MANTIS_asset_targets_{name}_v1";

static string[] Names(JsonNode? node) => [.. node!.AsArray().Select(n => (string)n!)];

static bool Same(string a, string b) => Paths.Real(a) == Paths.Real(b);

static byte[] Solid(int width, int height, (byte R, byte G, byte B) color)
{
    var rgba = new byte[width * height * 4];
    for (var i = 0; i < rgba.Length; i += 4)
        (rgba[i], rgba[i + 1], rgba[i + 2], rgba[i + 3]) = (color.R, color.G, color.B, 255);
    return PngWriter.Encode(width, height, rgba);
}

static void Fixture(string project)
{
    File.Delete(Path.Combine(project, "Harbor.cs"));
    File.WriteAllText(Path.Combine(project, "Game.cs"), GameSource);
    var art = Directory.CreateDirectory(Path.Combine(project, "Art")).FullName;
    var triangle = new byte[36];
    float[] corners = [0, 0, 0, 1, 0, 0, 0, 1, 0];
    for (var i = 0; i < corners.Length; i++)
        BinaryPrimitives.WriteSingleLittleEndian(triangle.AsSpan(i * 4), corners[i]);
    File.WriteAllBytes(Path.Combine(art, "triangle.bin"), triangle);
    foreach (var name in new[] { "full", "compact", "shared", "unused" })
    {
        var scene = JsonNode.Parse($$$"""
            {"asset": {"version": "2.0"}, "scene": 0, "scenes": [{"nodes": [0]}],
             "nodes": [{"name": "{{{Marker(name)}}}", "mesh": 0}],
             "meshes": [{"primitives": [{"attributes": {"POSITION": 0}}]}],
             "buffers": [{"uri": "triangle.bin", "byteLength": 36}],
             "bufferViews": [{"buffer": 0, "byteLength": 36}],
             "accessors": [{"bufferView": 0, "componentType": 5126, "count": 3, "type": "VEC3", "min": [0, 0, 0], "max": [1, 1, 0]}]}
            """)!;
        File.WriteAllText(Path.Combine(art, $"{name}.gltf"), scene.ToJsonString());
    }
    File.WriteAllBytes(Path.Combine(art, "full.png"), Solid(16, 8, ((byte)217, (byte)71, (byte)42)));
    File.WriteAllBytes(Path.Combine(art, "shared.png"), Solid(2, 2, ((byte)242, (byte)195, (byte)62)));
    File.WriteAllBytes(Path.Combine(art, "compact.png"), Solid(3, 3, ((byte)217, (byte)71, (byte)42)));
    File.WriteAllText(Path.Combine(art, "prepare.json"), """
        {"scenes": {"door": "full.gltf", "frame": "shared.gltf"}, "license": "Original fixture",
         "sprites": {"panel": "full.png", "trim": "shared.png"},
         "targets": {"web": {"scenes": {"door": "compact.gltf"}, "sprites": {"panel": "compact.png"}}}}
        """);
}

static Dictionary<string, byte[]> Resources(string project)
{
    var assets = Path.Combine(project, "Assets");
    return Directory.EnumerateFiles(assets, "*", SearchOption.AllDirectories)
        .Where(p => Path.GetExtension(p) is ".glb" or ".png" || Path.GetFileName(p) == "manifest.json")
        .ToDictionary(p => Path.GetRelativePath(assets, p).Replace('\\', '/'), File.ReadAllBytes);
}

static bool SameFiles(Dictionary<string, byte[]> a, Dictionary<string, byte[]> b) =>
    a.Count == b.Count && a.All(p => b.TryGetValue(p.Key, out var other) && other.AsSpan().SequenceEqual(p.Value));

static void Receipt(JsonNode report, string target, Dictionary<string, byte[]> before, Dictionary<string, byte[]> after, string[] packed)
{
    Check.That((string?)report["target"] == target && !string.IsNullOrEmpty((string?)report["toolVersion"]), report);
    Check.That(Names(report["scenesPacked"]).Order(StringComparer.Ordinal).SequenceEqual(packed.Order(StringComparer.Ordinal)), report);
    Check.That((bool)report["cached"]! == SameFiles(before, after), report);
    Check.Equal(4, after.Count);
    var same = after.Keys.Where(n => before.TryGetValue(n, out var old) && old.AsSpan().SequenceEqual(after[n])).ToHashSet();
    string[] Sorted(IEnumerable<string> names) => [.. names.Order(StringComparer.Ordinal)];
    var expected = new JsonObject
    {
        ["written"] = new JsonArray([.. Sorted(after.Keys.Except(same)).Select(n => (JsonNode)n)]),
        ["reused"] = new JsonArray([.. Sorted(same).Select(n => (JsonNode)n)]),
        ["removed"] = new JsonArray([.. Sorted(before.Keys.Except(after.Keys)).Select(n => (JsonNode)n)]),
    };
    Check.That(JsonNode.DeepEquals(report["outputs"], expected), (report.ToJsonString(), expected.ToJsonString()));
}

// Node names exist only inside the source glTFs and the prepared GLBs.
// Inspect the actual single-file desktop host and uncompressed WebCIL assets.
static void Package(string directory, string variant)
{
    var prefix = "MANTIS_asset_targets_"u8.ToArray();
    var found = new SortedSet<string>(StringComparer.Ordinal);
    foreach (var file in Directory.EnumerateFiles(directory, "*", SearchOption.AllDirectories))
    {
        var data = File.ReadAllBytes(file);
        // Web exports compress their asset files.
        if (file.EndsWith(".bin", StringComparison.Ordinal) && data is [0x1f, 0x8b, ..])
        {
            using var source = new System.IO.Compression.GZipStream(new MemoryStream(data), System.IO.Compression.CompressionMode.Decompress);
            using var plain = new MemoryStream();
            source.CopyTo(plain);
            data = plain.ToArray();
        }
        for (var at = data.AsSpan().IndexOf(prefix); at >= 0;)
        {
            var start = at + prefix.Length;
            var end = start;
            while (end < data.Length && data[end] is >= (byte)'a' and <= (byte)'z')
                end++;
            if (end > start && data.AsSpan(end).StartsWith("_v1"u8))
                found.Add(Encoding.ASCII.GetString(data, start, end - start));
            var next = data.AsSpan(start).IndexOf(prefix);
            at = next < 0 ? -1 : start + next;
        }
    }
    Check.That(found.SetEquals([variant, "shared"]), (directory, string.Join(",", found)));
}

static void Swatches(Rgb image, (byte R, byte G, byte B) color, string name, string? output)
{
    Check.That(image.Width == 640 && image.Height == 360, (name, image.Width, image.Height));
    foreach (var (x, expected) in new[] { (160, color), (480, ((byte)242, (byte)195, (byte)62)) })
    {
        var actual = image.Pixel(x, 180);
        Check.That(actual == expected, (name, x, expected, actual));
    }
    if (output is not null)
        File.WriteAllBytes(Path.Combine(output, $"{name}.png"), image.Png());
}

static class Json
{
    public static JsonObject Also(this JsonObject target, JsonObject source)
    {
        foreach (var (key, value) in source)
            target[key] = value?.DeepClone();
        return target;
    }
}

partial class Program
{
    const string GameSource = """
    using System.Numerics;
    using System.Text.Json.Nodes;
    using Mantis.Core;
    using Mantis.Game;
    using Mantis.Rendering;

    namespace MantisProject;

    public sealed class ProjectGame : Game
    {
        private readonly Assets _assets = Assets.Load(typeof(ProjectGame).Assembly);
        public override string Title => "Target Probe";
        public override bool Cinematic => true;
        public override Replay<GameInput> Replay { get; } = new([new(60, GameInput.Use)]);
        public override bool IsComplete => Tick == 60;
        protected override void OnReset() { }
        protected override void OnTick(GameInput input) { }
        public override JsonObject State => new()
        {
            ["art"] = new JsonObject
            {
                ["door"] = _assets.Scene("door").Nodes[0].Name,
                ["frame"] = _assets.Scene("frame").Nodes[0].Name,
                ["width"] = _assets.Metadata.Single(a => a.Id == "panel").Width
            }
        };

        public override Scene Draw(bool is3D, float aspect, float yaw, float blend)
        {
            var scene = new Scene { Texture = _assets.Atlas };
            var scale = Matrix4x4.CreateScale(1, 2, 1);
            scene.Add(_assets.Sprite("panel"), scale * Matrix4x4.CreateTranslation(-.5f, 0, .5f), Vector4.One);
            scene.Add(_assets.Sprite("trim"), scale * Matrix4x4.CreateTranslation(.5f, 0, .5f), Vector4.One);
            return scene;
        }
    }
    """;
}
