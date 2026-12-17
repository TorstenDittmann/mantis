using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Mantis.LockedGate;

namespace Mantis.Cli;

internal static class ReviewPage
{
    private const string Marker = "<!doctype html>\n<!-- Mantis replay review -->\n";
    private sealed record Capture(int Tick, string View, string Build, string Driver, int Delay, GateState State,
        string? RendererBuild = null, string? RunId = null, float Yaw = 0);

    public static int Execute(string[] args, TextWriter output)
    {
        if (args.Length < 4 || args.Length % 2 != 0)
            throw new ArgumentException("Expected review BEFORE.json AFTER.json --out DIR [options].");

        var options = new Dictionary<string, string>();
        for (int i = 2; i < args.Length; i += 2)
        {
            string name = args[i];
            if (name is not ("--out" or "--tick" or "--view" or "--before-png" or "--after-png" or "--web")
                || !options.TryAdd(name, args[i + 1]) || args[i + 1].StartsWith("--", StringComparison.Ordinal))
                throw new ArgumentException($"Unknown, repeated or incomplete review option '{name}'.");
        }
        if (!options.TryGetValue("--out", out var destination))
            throw new ArgumentException("Review requires --out DIR.");

        var left = Command.ReadRun(args[0]);
        var right = Command.ReadRun(args[1]);
        var difference = Comparison.FirstDifference(left.Frames!, right.Frames!);
        var first = ReadCapture(options.GetValueOrDefault("--before-png"), left);
        var second = ReadCapture(options.GetValueOrDefault("--after-png"), right);

        int end = Math.Max(left.Tick, right.Tick);
        int tick = first?.Tick ?? second?.Tick ?? difference?.Tick ?? end;
        if (options.TryGetValue("--tick", out var requested)
            && (!int.TryParse(requested, out tick) || tick < 0 || tick > end))
            throw new ArgumentException($"--tick expects an integer from 0 to {end}.");
        string view = options.GetValueOrDefault("--view") ?? first?.View ?? second?.View ?? "3d";
        if (view is not ("2d" or "3d"))
            throw new ArgumentException("--view expects 2d or 3d.");
        float yaw = first?.Yaw ?? second?.Yaw ?? 0;
        foreach (var capture in new[] { first, second })
            if (capture != null && (capture.Tick != tick || capture.View != view || capture.Yaw != yaw))
                throw new ArgumentException("Both captures must match the review tick and camera.");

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
        string[] map = Enumerable.Range(0, GateMap.Height)
            .Select(y => new string(Enumerable.Range(0, GateMap.Width).Select(x => GateMap.TileAt(x, y)).ToArray()))
            .ToArray();

        // Embed the traces for offline use. The default JSON encoder escapes HTML, including </script>.
        string data = JsonSerializer.Serialize(new
        {
            tick,
            view,
            yaw,
            map,
            web,
            difference,
            runs = new[]
            {
                new { trace = before, run = left, capture = first, image = first != null ? AddPng("--before-png") : null },
                new { trace = after, run = right, capture = second, image = second != null ? AddPng("--after-png") : null }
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
            difference
        }, Command.Json));
        return 0;

        string AddPng(string option)
        {
            byte[] bytes = File.ReadAllBytes(options[option]);
            if (!bytes.AsSpan().StartsWith((ReadOnlySpan<byte>)[137, 80, 78, 71, 13, 10, 26, 10]))
                throw new ArgumentException($"{option} requires a PNG image.");
            return Add(bytes, ".png");
        }
    }

    private static Capture? ReadCapture(string? path, RunResult run)
    {
        if (path == null) return null;
        using var stream = File.OpenRead(path + ".json");
        var capture = JsonSerializer.Deserialize<Capture>(stream, new JsonSerializerOptions(Command.Json)
        {
            UnmappedMemberHandling = JsonUnmappedMemberHandling.Skip
        });
        if (capture == null || string.IsNullOrWhiteSpace(capture.Driver) || capture.Build != run.Build
            || capture.RunId != null && capture.RunId != run.RunId
            || capture.Delay != run.Delay || capture.Tick < 0 || capture.Tick > run.Tick
            || capture.State != run.Frames![capture.Tick].State)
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
        string[] entry = ["index.html", "main.js", "webgl.js", "style.css"];
        var assets = new Dictionary<string, byte[]>();
        var manifest = new StringBuilder();
        var runtime = Directory.EnumerateFiles(framework)
            .Where(file => Path.GetExtension(file) is ".js" or ".wasm" or ".json" or ".dat")
            .Select(file => "_framework/" + Path.GetFileName(file));
        string[] notices = ["MIT.txt", "DOTNET.txt", "THIRD-PARTY-NOTICES.txt"];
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
