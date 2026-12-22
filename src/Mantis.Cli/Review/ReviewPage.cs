using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using Mantis.Game;
using Mantis.LockedGate;

namespace Mantis.Cli;

internal static class ReviewPage
{
    private const string Marker = "<!doctype html>\n<!-- Mantis replay review -->\n";
    private sealed record Capture(int Tick, string View, string Build, string Driver, JsonObject State,
        string? RendererBuild = null, string? RunId = null, float Yaw = 0,
        int? Delay = null, string? Scenario = null, int? Seed = null, bool? Completed = null);

    public static int Execute(string[] args, TextWriter output) => Export(args, output, project: false);

    public static int ExecuteProject(string[] args, TextWriter output) => Export(args, output, project: true);

    private static int Export(string[] args, TextWriter output, bool project)
    {
        if (args.Length < 4 || args.Length % 2 != 0)
            throw new ArgumentException("Expected review BEFORE.json AFTER.json --out DIR [options].");

        var options = new Dictionary<string, string>();
        for (int i = 2; i < args.Length; i += 2)
        {
            string name = args[i];
            if (name is not ("--out" or "--tick" or "--view" or "--before-png" or "--after-png" or "--web" or "--before-web"
                    or "--before-pick" or "--after-pick" or "--cameras")
                || !options.TryAdd(name, args[i + 1]) || args[i + 1].StartsWith("--", StringComparison.Ordinal))
                throw new ArgumentException($"Unknown, repeated or incomplete review option '{name}'.");
        }
        if (!options.TryGetValue("--out", out var destination))
            throw new ArgumentException("Review requires --out DIR.");

        string? beforeImage = options.GetValueOrDefault("--before-png");
        string? afterImage = options.GetValueOrDefault("--after-png");
        if (!project && (options.ContainsKey("--before-pick") || options.ContainsKey("--after-pick") || options.ContainsKey("--cameras")))
            throw new ArgumentException("Pick maps and camera bookmarks require project traces.");
        object left, right;
        int end;
        Capture? first, second;
        PickMap? beforePick = null, afterPick = null;
        JsonObject? difference;
        string[]? map = null;
        if (project)
        {
            if (Directory.Exists(args[0]) || Directory.Exists(args[1]))
                throw new ArgumentException("Web reviews embed complete JSON traces. Use inspect, step, compare or sequence for segmented recordings.");
            var a = ProjectTrace.Read(args[0]);
            var b = ProjectTrace.Read(args[1]);
            difference = ProjectTrace.Difference(a, b);
            first = ReadCapture(beforeImage, a);
            second = ReadCapture(afterImage, b);
            beforePick = ReadPick(options.GetValueOrDefault("--before-pick"), a);
            afterPick = ReadPick(options.GetValueOrDefault("--after-pick"), b);
            left = a.Data;
            right = b.Data;
            end = Math.Max(a.Tick, b.Tick);
        }
        else
        {
            var a = Command.ReadRun(args[0]);
            var b = Command.ReadRun(args[1]);
            difference = JsonSerializer.SerializeToNode(Comparison.FirstDifference(a.Frames!, b.Frames!), Command.Json)?.AsObject();
            first = ReadCapture(beforeImage, a);
            second = ReadCapture(afterImage, b);
            left = a;
            right = b;
            end = Math.Max(a.Tick, b.Tick);
            map = Enumerable.Range(0, GateMap.Height)
                .Select(y => new string(Enumerable.Range(0, GateMap.Width).Select(x => GateMap.TileAt(x, y)).ToArray()))
                .ToArray();
        }

        int tick = first?.Tick ?? second?.Tick ?? beforePick?.Tick ?? afterPick?.Tick ?? difference?["tick"]?.GetValue<int>() ?? end;
        if (options.TryGetValue("--tick", out var requested)
            && (!int.TryParse(requested, out tick) || tick < 0 || tick > end))
            throw new ArgumentException($"--tick expects an integer from 0 to {end}.");
        string view = options.GetValueOrDefault("--view") ?? first?.View ?? second?.View ?? beforePick?.View ?? afterPick?.View ?? "3d";
        if (view is not ("2d" or "3d"))
            throw new ArgumentException("--view expects 2d or 3d.");
        float yaw = first?.Yaw ?? second?.Yaw ?? beforePick?.Yaw ?? afterPick?.Yaw ?? 0;
        foreach (var capture in new[] { first, second })
            if (capture != null && (capture.Tick != tick || capture.View != view || capture.Yaw != yaw))
                throw new ArgumentException("Both captures must match the review tick and camera.");
        foreach (var pickMap in new[] { beforePick, afterPick })
            if (pickMap != null && (pickMap.Tick != tick || pickMap.View != view || pickMap.Yaw != yaw))
                throw new ArgumentException("Pick maps must match the review tick and camera.");
        if (beforePick != null && afterPick != null && (beforePick.Width != afterPick.Width || beforePick.Height != afterPick.Height))
            throw new ArgumentException("Before and after pick maps must have the same size.");
        JsonNode? cameras = null;
        if (options.TryGetValue("--cameras", out var cameraFile))
        {
            if (Path.GetFileName(cameraFile) != CameraBookmarks.FileName)
                throw new ArgumentException($"--cameras expects a project's {CameraBookmarks.FileName}.");
            var bookmarks = CameraBookmarks.Read(Path.GetDirectoryName(Path.GetFullPath(cameraFile))!);
            cameras = JsonSerializer.SerializeToNode(bookmarks, Command.Json);
        }

        string directory = Path.TrimEndingDirectorySeparator(Path.GetFullPath(destination));
        string index = Path.Combine(directory, "index.html");
        RejectLink(directory);
        if (Directory.Exists(directory) && Directory.EnumerateFileSystemEntries(directory).Any())
            ValidateIndex(index);

        var files = new Dictionary<string, byte[]>();
        string Add(byte[] data, string extension)
        {
            string name = Hash(data) + extension;
            files[name] = data;
            return name;
        }

        string before = Add(JsonSerializer.SerializeToUtf8Bytes(left, Command.Json), ".json");
        string after = Add(JsonSerializer.SerializeToUtf8Bytes(right, Command.Json), ".json");
        string? web = options.TryGetValue("--web", out var folder) ? AddWeb(folder, files) : null;
        string? beforeWeb = options.TryGetValue("--before-web", out var older) ? AddWeb(older, files) : web;

        // Embed the traces for offline use. The default JSON encoder escapes HTML, including </script>.
        string data = JsonSerializer.Serialize(new
        {
            tick,
            view,
            yaw,
            map,
            web,
            beforeWeb,
            difference,
            cameras,
            runs = new[]
            {
                new { trace = before, run = left, capture = first, image = first != null ? AddPng("--before-png") : null,
                    pick = beforePick != null ? AddPick(beforePick) : null },
                new { trace = after, run = right, capture = second, image = second != null ? AddPng("--after-png") : null,
                    pick = afterPick != null ? AddPick(afterPick) : null }
            }
        }, Command.Json);
        string template = Marker + Asset("review.html")
            .Replace("/* STYLE */", Asset("review.css"), StringComparison.Ordinal)
            .Replace("/* SCRIPT */", Asset("review.js"), StringComparison.Ordinal);
        string page = Hash(Encoding.UTF8.GetBytes(template + data)) + ".html";
        byte[] content = Encoding.UTF8.GetBytes(template.Replace("{pinned}", page, StringComparison.Ordinal)
            .Replace("/* DATA */", data, StringComparison.Ordinal));
        files[page] = content;

        Directory.CreateDirectory(directory);
        foreach (var (relative, bytes) in files)
            WriteImmutable(directory, relative, bytes);
        // The index is the only mutable file. Publish it last so a refresh sees a complete review.
        string staging = Path.Combine(directory, Path.GetRandomFileName());
        using (var stream = new FileStream(staging, FileMode.CreateNew))
            stream.Write(content);
        File.Move(staging, index, overwrite: true);

        string query = $"?tick={tick}&view={view}";
        output.WriteLine(JsonSerializer.Serialize(new
        {
            directory,
            url = "index.html" + query,
            pinned = page + query,
            tick,
            view,
            before,
            after,
            web,
            beforeWeb,
            difference
        }, Command.Json));
        return 0;

        // A script file loads from file:// URLs, unlike fetch. The page matches it by content hash.
        string AddPick(PickMap pick)
        {
            string hash = Hash(pick.Bytes);
            string name = hash + ".pick.js";
            files[name] = Encoding.UTF8.GetBytes($"mantisPick(\"{hash}\",{Encoding.UTF8.GetString(pick.Bytes)});\n");
            return name;
        }

        string AddPng(string option)
        {
            byte[] bytes = File.ReadAllBytes(options[option]);
            if (!bytes.AsSpan().StartsWith((ReadOnlySpan<byte>)[137, 80, 78, 71, 13, 10, 26, 10]))
                throw new ArgumentException($"{option} requires a PNG image.");
            return Add(bytes, ".png");
        }
    }

    private sealed record PickMap(int Tick, string View, float Yaw, int Width, int Height, byte[] Bytes);

    // A pick map comes from `pick --map` for one build, run and tick. Check it against the trace like a capture.
    private static PickMap? ReadPick(string? path, ProjectTrace run)
    {
        if (path == null) return null;
        RejectLink(path);
        if (new FileInfo(path).Length > 64 * 1024 * 1024) throw new ArgumentException($"Pick map '{path}' exceeds 64 MiB.");
        byte[] bytes = File.ReadAllBytes(path);
        JsonObject? map;
        try { map = JsonNode.Parse(bytes) as JsonObject; }
        catch (JsonException) { map = null; }
        int tick = -1;
        bool valid = map != null && map["format"]?.GetValue<string>() == "mantis.pick/1"
            && map["build"]?.GetValue<string>() == run.Build
            && (map["runId"] is null || map["runId"]!.GetValue<string>() == run.RunId)
            && map["scenario"]?.GetValue<string>() == run.Scenario && map["seed"]?.GetValue<int>() == run.Seed
            && map["tick"]?.GetValue<int>() is int t && (tick = t) >= 0 && tick <= run.Tick
            && JsonNode.DeepEquals(map["state"], run.Frame(tick)["state"])
            && JsonNode.DeepEquals(map["completed"], run.Frame(tick)["completed"])
            && map["objects"] is JsonArray && map["signatures"] is JsonArray && map["pixels"] is JsonArray;
        if (!valid)
            throw new ArgumentException($"Pick map '{path}' does not match the trace. Create it with pick --map from the same build and run.");
        return new(tick, map!["view"]!.GetValue<string>(), map["yaw"]!.GetValue<float>(),
            map["width"]!.GetValue<int>(), map["height"]!.GetValue<int>(), Encoding.UTF8.GetBytes(map.ToJsonString()));
    }

    private static Capture? ReadCapture(string? path, RunResult run) =>
        ReadCapture(path, run.Tick, run.Build, run.RunId, c => c.Delay == run.Delay
            && JsonNode.DeepEquals(c.State, JsonSerializer.SerializeToNode(run.Frames![c.Tick].State, Command.Json)));

    private static Capture? ReadCapture(string? path, ProjectTrace run) =>
        ReadCapture(path, run.Tick, run.Build, run.RunId, c => c.Scenario == run.Scenario && c.Seed == run.Seed
            && (c.Completed == null || c.Completed == run.Frame(c.Tick)["completed"]!.GetValue<bool>())
            && JsonNode.DeepEquals(c.State, run.Frame(c.Tick)["state"]));

    private static Capture? ReadCapture(string? path, int lastTick, string build, string? runId, Func<Capture, bool> matches)
    {
        if (path == null) return null;
        using var stream = File.OpenRead(path + ".json");
        var capture = JsonSerializer.Deserialize<Capture>(stream, new JsonSerializerOptions(Command.Json)
        {
            UnmappedMemberHandling = JsonUnmappedMemberHandling.Skip
        });
        if (capture == null || string.IsNullOrWhiteSpace(capture.Driver) || capture.Build != build
            || capture.RunId != null && capture.RunId != runId
            || capture.Tick < 0 || capture.Tick > lastTick || !matches(capture))
            throw new ArgumentException($"Native capture metadata does not match the trace for '{path}'.");
        return capture;
    }

    private static string Asset(string name)
    {
        using var reader = new StreamReader(typeof(ReviewPage).Assembly.GetManifestResourceStream(name)!);
        return reader.ReadToEnd();
    }

    private static string Hash(byte[] bytes) => Convert.ToHexStringLower(SHA256.HashData(bytes));

    private static string AddWeb(string folder, Dictionary<string, byte[]> files)
    {
        // Copy only the published Mantis.Web assets, never the containing project or its siblings.
        RejectLink(folder);
        string framework = Path.Combine(folder, "_framework");
        RejectLink(framework);
        if (!File.Exists(Path.Combine(framework, "dotnet.js")))
            throw new ArgumentException("--web requires a published Mantis.Web directory with _framework/dotnet.js.");
        string[] entry = ["index.html", "main.js", "webgpu.js", "gpu.js", "layout.js", "style.css"];
        var assets = new Dictionary<string, byte[]>();
        var manifest = new StringBuilder();
        var runtime = Directory.EnumerateFiles(framework)
            .Where(file => Path.GetExtension(file) is ".js" or ".wasm" or ".json" or ".dat")
            .Select(file => "_framework/" + Path.GetFileName(file));
        string separate = Path.Combine(folder, AssetPacks.Folder);
        if (Directory.Exists(separate))
        {
            RejectLink(separate);
            runtime = runtime.Concat(Directory.EnumerateFiles(separate)
                .Where(file => Path.GetExtension(file) is ".bin" or ".json" or AssetPack.Extension)
                .Select(file => AssetPacks.Folder + "/" + Path.GetFileName(file)));
        }
        string[] notices = ["assets.js", "commands.js", "MIT.txt", "brotli.txt", "webgpu-headers.txt", "DOTNET.txt", "THIRD-PARTY-NOTICES.txt"];
        var includedNotices = notices.Where(name => File.Exists(Path.Combine(folder, name)));
        foreach (string relative in entry.Concat(includedNotices).Concat(runtime.Order(StringComparer.Ordinal)))
        {
            string source = Path.Combine(folder, relative);
            RejectLink(source);
            byte[] bytes = File.ReadAllBytes(source);
            if (relative == "index.html" && !Encoding.UTF8.GetString(bytes).Contains("content=\"Mantis.Web\"", StringComparison.Ordinal))
                throw new ArgumentException("--web requires a Mantis.Web export.");
            assets.Add(relative, bytes);
            manifest.Append(Hash(bytes)).Append(' ').Append(relative).Append('\n');
        }
        string prefix = Hash(Encoding.UTF8.GetBytes(manifest.ToString())) + "/";
        foreach (var (relative, bytes) in assets)
            files.Add(prefix + relative, bytes);
        return prefix;
    }

    private static void RejectLink(string path)
    {
        if (new FileInfo(path).LinkTarget != null)
            throw new IOException($"Refusing symbolic link '{path}'.");
    }

    private static void ValidateIndex(string index)
    {
        // The previous index must still be an exact copy of its pinned page.
        RejectLink(index);
        string html = File.Exists(index) ? File.ReadAllText(index) : "";
        const string prefix = "data-pin=\"";
        int start = html.IndexOf(prefix, StringComparison.Ordinal);
        if (html.StartsWith(Marker, StringComparison.Ordinal) && start >= 0 && html.Length >= start + prefix.Length + 64)
        {
            string id = html.Substring(start + prefix.Length, 64);
            if (id.All(char.IsAsciiHexDigit))
            {
                string pinned = Path.Combine(Path.GetDirectoryName(index)!, id + ".html");
                RejectLink(pinned);
                if (File.Exists(pinned) && File.ReadAllText(pinned) == html)
                    return;
            }
        }
        throw new IOException("Choose an empty directory or an unmodified Mantis review for --out.");
    }

    private static void WriteImmutable(string directory, string relative, byte[] bytes)
    {
        string target = Path.Combine(directory, relative);
        string parent = Path.GetDirectoryName(target)!;
        for (string? path = parent; path != null && path != directory; path = Path.GetDirectoryName(path))
            RejectLink(path);
        Directory.CreateDirectory(parent);
        RejectLink(target);
        if (File.Exists(target))
        {
            if (!bytes.AsSpan().SequenceEqual(File.ReadAllBytes(target)))
                throw new IOException($"Refusing to replace changed review evidence '{target}'.");
            return;
        }
        using var stream = new FileStream(target, FileMode.CreateNew);
        stream.Write(bytes);
    }
}
