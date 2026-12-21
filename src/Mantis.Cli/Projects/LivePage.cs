using System.Diagnostics;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

namespace Mantis.Cli;

/// <summary>
/// The watch-only page of `mantis live`. Every build is a web export plus live.js, which shows what changed and
/// carries the tick into the next build. Without --out the command rebuilds after edits and serves the page on
/// this machine. With --out it writes one build for a static host and names the files that differ from the
/// build before it, so an agent in a container can update a hosted page.
/// </summary>
internal sealed partial class LivePage
{
    /// <summary>Hosts limit the size of one file. Larger ones are cut into parts that live.js joins again.</summary>
    internal const int MaxFile = 24 * 1024 * 1024;
    internal const int DefaultPort = 5170;
    private const string Marker = "id=\"mantis-live\"", Usage = "Expected live [--port N] or live --out DIR [--note TEXT].";
    private static readonly TimeSpan Interval = TimeSpan.FromMilliseconds(250);
    private readonly string _project;
    private readonly string? _engine;
    private readonly Action<string, TextWriter, CancellationToken> _export;

    /// <param name="project">The folder that holds Game.csproj.</param>
    /// <param name="engine">A source checkout whose edits also rebuild the page, or null for an installed SDK.</param>
    /// <param name="export">Writes a web export to a new directory, or throws with the reason.</param>
    internal LivePage(string project, string? engine, Action<string, TextWriter, CancellationToken> export) =>
        (_project, _engine, _export) = (project, engine, export);

    internal sealed record Options(int Port, string? Out, string? Note);

    internal static Options Parse(string[] args)
    {
        int? port = null;
        string? output = null, note = null;
        for (int i = 0; i < args.Length; i += 2)
        {
            if (i + 1 == args.Length) throw new ArgumentException(Usage);
            string value = args[i + 1];
            switch (args[i])
            {
                case "--port" when port == null:
                    port = int.TryParse(value, out int n) && n is >= 1024 and <= 65535 ? n
                        : throw new ArgumentException("--port expects an integer from 1024 to 65535.");
                    break;
                case "--out" when output == null && value.Length > 0: output = value; break;
                case "--note" when note == null && value.Length <= 200: note = value; break;
                case "--note" when note == null: throw new ArgumentException("--note holds up to 200 characters.");
                default: throw new ArgumentException(Usage);
            }
        }
        if (output == null ? note != null : port != null) throw new ArgumentException(Usage);
        return new(port ?? DefaultPort, output, note);
    }

    // One build for a static host.

    internal int Write(string destination, string? note, TextWriter output, TextWriter error, CancellationToken token)
    {
        string target = Path.TrimEndingDirectorySeparator(Path.GetFullPath(destination));
        bool update = Directory.Exists(target) && Directory.EnumerateFileSystemEntries(target).Any();
        if (File.Exists(target) || update && ReadRevision(target) == null)
            throw new ArgumentException("Choose a new directory or one that `mantis live --out` wrote.");
        var timer = Stopwatch.StartNew();
        string parent = Path.GetDirectoryName(target) ?? throw new ArgumentException("Choose an output directory.");
        Directory.CreateDirectory(parent);
        string stage = Path.Combine(parent, $".mantis-live-{Guid.NewGuid():N}"), old = stage + ".old";
        try
        {
            // Source hashes stay in obj/, so the page can name edited files without publishing anything else.
            string memory = Path.Combine(_project, "obj", "mantis", "live",
                Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(target)))[..16] + ".json");
            Refresh(token);
            var sources = Sources().ToDictionary(f => f.Name, f => Hash(f.Path));
            var known = update && File.Exists(memory)
                ? JsonSerializer.Deserialize<Dictionary<string, string>>(File.ReadAllText(memory)) : null;
            long revision = (update ? ReadRevision(target)!.Value : 0) + 1;
            _export(stage, error, token);
            Decorate(stage, new(revision, note, known == null ? [] : Edited(known, sources), Watch: false));

            var before = update ? Hashes(target) : [];
            var after = Hashes(stage);
            if (Directory.Exists(target)) Directory.Move(target, old);
            try { Directory.Move(stage, target); }
            catch when (Directory.Exists(old) && !Directory.Exists(target))
            {
                Directory.Move(old, target);
                throw;
            }
            Directory.CreateDirectory(Path.GetDirectoryName(memory)!);
            File.WriteAllText(memory, JsonSerializer.Serialize(sources));
            var write = after.Where(f => before.GetValueOrDefault(f.Key) != f.Value).Select(f => f.Key).Order(StringComparer.Ordinal).ToArray();
            output.WriteLine(new JsonObject
            {
                ["directory"] = target, ["entry"] = "index.html", ["revision"] = revision,
                ["changed"] = List(write), ["removed"] = List(before.Keys.Except(after.Keys).Order(StringComparer.Ordinal)),
                ["changedBytes"] = write.Sum(f => new FileInfo(Path.Combine(target, f)).Length),
                ["files"] = after.Count, ["elapsedMs"] = timer.ElapsedMilliseconds
            }.ToJsonString());
            return 0;
        }
        finally
        {
            if (Directory.Exists(stage)) Directory.Delete(stage, recursive: true);
            if (Directory.Exists(old)) Directory.Delete(old, recursive: true);
        }
    }

    // Watch and serve on this machine.

    /// <summary>What the page asks for twice a second. Replaced as a whole, so the server never sees half a state.</summary>
    private sealed record State(string? Current, string? Previous, long Revision, string Status, string? Error);
    private volatile State _state = new(null, null, 0, "building", null);

    internal int Serve(int port, TextWriter output, TextWriter error, CancellationToken token)
    {
        string folder = Path.Combine(_project, "obj", "mantis", "live", "serve");
        using var stop = CancellationTokenSource.CreateLinkedTokenSource(token);
        ConsoleCancelEventHandler interrupt = (_, e) =>
        {
            e.Cancel = true;
            stop.Cancel();
        };
        using var listener = new HttpListener();
        // The prefix also checks the Host header, so a web site cannot reach this page through its own name.
        listener.Prefixes.Add($"http://localhost:{port}/");
        try { listener.Start(); }
        catch (HttpListenerException e) { throw new IOException($"Port {port} is not available. Choose another with --port. {e.Message}", e); }
        // Only the server that owns the port may clear builds left by an earlier session.
        if (Directory.Exists(folder)) Directory.Delete(folder, recursive: true);
        Directory.CreateDirectory(folder);
        Console.CancelKeyPress += interrupt;
        var serving = Task.Run(() => Accept(listener), CancellationToken.None);
        void Report(JsonObject line)
        {
            output.WriteLine(line.ToJsonString());
            output.Flush();
        }
        try
        {
            Report(new() { ["event"] = "serving", ["url"] = $"http://localhost:{port}/" });
            Dictionary<string, string>? known = null;
            string? scan = null, settling = null;
            while (!stop.IsCancellationRequested)
            {
                string now;
                try { now = Scan(); }
                catch (IOException) { now = settling ?? ""; } // A file moved during the listing. Look again.
                if (scan != null && (now == scan || now != settling))
                {
                    // Unchanged, or wait for one quiet interval so a file saved in steps is built once.
                    settling = now == scan ? null : now;
                    stop.Token.WaitHandle.WaitOne(Interval);
                    continue;
                }
                settling = null;
                Build(folder, ref scan, ref known, Report, error, stop.Token);
            }
        }
        catch (OperationCanceledException) when (stop.IsCancellationRequested) { }
        finally
        {
            Console.CancelKeyPress -= interrupt;
            listener.Stop();
            serving.GetAwaiter().GetResult();
        }
        token.ThrowIfCancellationRequested();
        return 0;
    }

    private void Build(string folder, ref string? scan, ref Dictionary<string, string>? known, Action<JsonObject> report,
        TextWriter error, CancellationToken token)
    {
        var timer = Stopwatch.StartNew();
        long revision = _state.Revision + 1;
        string site = Path.Combine(folder, revision.ToString("D6"));
        _state = _state with { Status = "building", Error = null };
        // Hold the project only while building, so agents can run, check and capture between builds.
        // Taking the lease can wait for one of them. Look at the sources after that.
        try
        {
            using var lease = ProjectLease.Acquire(_project, token);
            string sources = Scan(assets: false);
            try { Refresh(token); }
            finally
            {
                // Preparation writes into Assets/. An edit to any other file meanwhile needs another build.
                scan = Scan(assets: false) == sources ? Scan() : "";
            }
            var hashes = Sources().ToDictionary(f => f.Name, f => Hash(f.Path));
            var edited = known == null ? [] : Edited(known, hashes);
            // Saving a file without changing it, or undoing an edit, leaves the running build as it is.
            if (known != null && edited.Length == 0)
            {
                _state = _state with { Status = "ready" };
                return;
            }
            _export(site, error, token);
            Decorate(site, new(revision, null, edited, Watch: true));
            known = hashes;
            var last = _state;
            _state = new(site, last.Current, revision, "ready", null);
            // A page that is still loading may ask for files of the previous build. Drop the one before it.
            if (last.Previous != null) Directory.Delete(last.Previous, recursive: true);
            report(new() { ["event"] = "built", ["revision"] = revision, ["changed"] = List(edited), ["elapsedMs"] = timer.ElapsedMilliseconds });
        }
        catch (Exception e) when (e is InvalidDataException or IOException or ArgumentException or UnauthorizedAccessException or JsonException)
        {
            token.ThrowIfCancellationRequested();
            scan ??= "";
            if (Directory.Exists(site)) Directory.Delete(site, recursive: true);
            string message = Relative(e.GetBaseException().Message);
            _state = _state with { Status = "failed", Error = message };
            report(new() { ["event"] = "failed", ["error"] = message, ["elapsedMs"] = timer.ElapsedMilliseconds });
        }
    }

    private async Task Accept(HttpListener listener)
    {
        while (true)
        {
            HttpListenerContext context;
            try { context = await listener.GetContextAsync().ConfigureAwait(false); }
            catch (Exception e) when (e is HttpListenerException or ObjectDisposedException or InvalidOperationException) { return; }
            _ = Task.Run(() => Respond(context));
        }
    }

    private void Respond(HttpListenerContext context)
    {
        var (request, response) = (context.Request, context.Response);
        try
        {
            response.Headers["Cache-Control"] = "no-store";
            response.Headers["X-Content-Type-Options"] = "nosniff";
            var state = _state;
            string path = Uri.UnescapeDataString(request.Url!.AbsolutePath).TrimStart('/');
            if (request.HttpMethod is not ("GET" or "HEAD")) response.StatusCode = 405;
            else if (path == "live.json")
                Send(new MemoryStream(Encoding.UTF8.GetBytes(new JsonObject
                {
                    ["revision"] = state.Revision, ["status"] = state.Status, ["error"] = state.Error
                }.ToJsonString())), ".json");
            else if (path.Length == 0 && state.Current == null)
                Send(new MemoryStream(Encoding.UTF8.GetBytes(Waiting())), ".html");
            else if (path == "live.js" && state.Current == null) Send(Resource(), ".js");
            else if (Find(state, path.Length == 0 ? "index.html" : path) is { } file)
                Send(new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.Read | FileShare.Delete), Path.GetExtension(file));
            else response.StatusCode = 404;
        }
        catch (Exception e) when (e is IOException or HttpListenerException or UnauthorizedAccessException or ObjectDisposedException)
        {
            // The browser left, or this build was replaced. The page asks again.
            context.Response.Abort();
            return;
        }
        try { response.Close(); }
        catch (Exception e) when (e is HttpListenerException or ObjectDisposedException or IOException) { }

        void Send(Stream body, string extension)
        {
            using (body)
            {
                response.ContentType = extension switch
                {
                    ".html" => "text/html; charset=utf-8", ".js" => "text/javascript; charset=utf-8", ".css" => "text/css; charset=utf-8",
                    ".json" => "application/json", ".wasm" => "application/wasm", ".txt" => "text/plain; charset=utf-8",
                    _ => "application/octet-stream"
                };
                response.ContentLength64 = body.Length;
                if (request.HttpMethod == "GET") body.CopyTo(response.OutputStream);
            }
        }
    }

    // Only files of a build are served. A path never leaves its folder.
    internal static string? Find(string root, string path)
    {
        string file = Path.GetFullPath(Path.Combine(root, path));
        return file.StartsWith(root + Path.DirectorySeparatorChar, StringComparison.Ordinal) && File.Exists(file) ? file : null;
    }

    private static string? Find(State state, string path) =>
        (state.Current == null ? null : Find(state.Current, path)) ?? (state.Previous == null ? null : Find(state.Previous, path));

    // Sources.

    private void Refresh(CancellationToken token)
    {
        if (File.Exists(Path.Combine(_project, "Art", "prepare.json"))) AssetPrep.Refresh(_project, token);
        Finishes.Ensure(_project, "web", token);
    }

    private IEnumerable<(string Name, string Path)> Sources(bool assets = true)
    {
        foreach (string file in Walk(_project))
        {
            string name = Path.GetRelativePath(_project, file).Replace('\\', '/');
            if (assets || !name.StartsWith("Assets/", StringComparison.Ordinal)) yield return (name, file);
        }
        if (_engine == null) yield break;
        foreach (string part in (string[])["src", "templates/hosts"])
            foreach (string file in Walk(Path.Combine(_engine, part)))
                yield return ("engine/" + Path.GetRelativePath(_engine, file).Replace('\\', '/'), file);
    }

    // Skip build output, artifacts and hidden folders such as .git.
    private static IEnumerable<string> Walk(string folder)
    {
        foreach (string file in Directory.EnumerateFiles(folder).Order(StringComparer.Ordinal))
            if (Path.GetFileName(file)[0] != '.') yield return file;
        foreach (string child in Directory.EnumerateDirectories(folder).Order(StringComparer.Ordinal))
            if (Path.GetFileName(child) is var name && name[0] != '.' && name is not ("bin" or "obj" or "artifacts" or "node_modules"))
                foreach (string file in Walk(child)) yield return file;
    }

    // Names, sizes and times are cheap to poll. Hashes then decide whether anything changed.
    private string Scan(bool assets = true) => string.Join('\n', Sources(assets).Select(f => new FileInfo(f.Path) is var info
        ? $"{f.Name}|{info.Length}|{info.LastWriteTimeUtc.Ticks}" : ""));

    private static string Hash(string file)
    {
        using var stream = File.OpenRead(file);
        return Convert.ToHexStringLower(SHA256.HashData(stream));
    }

    internal static string[] Edited(Dictionary<string, string> before, Dictionary<string, string> after) =>
        [.. after.Where(f => before.GetValueOrDefault(f.Key) != f.Value).Select(f => f.Key)
            .Concat(before.Keys.Except(after.Keys)).Order(StringComparer.Ordinal)];

    // The page.

    internal sealed record Details(long Revision, string? Note, string[] Edited, bool Watch);

    /// <summary>Turn a web export into a live page: add live.js and what it shows, and make every file hostable.</summary>
    internal static void Decorate(string site, Details build)
    {
        // Some hosts keep names that start with an underscore for themselves. .NET finds its files beside dotnet.js.
        string framework = Path.Combine(site, "_framework");
        if (Directory.Exists(framework)) Directory.Move(framework, Path.Combine(site, "framework"));
        string main = Path.Combine(site, "main.js");
        File.WriteAllText(main, File.ReadAllText(main).Replace("'./_framework/dotnet.js'", "'./framework/dotnet.js'", StringComparison.Ordinal));

        var parts = new JsonObject();
        foreach (string file in Directory.GetFiles(site, "*", SearchOption.AllDirectories))
            if (Split(file, MaxFile) is > 0 and int count)
                parts[Path.GetRelativePath(site, file).Replace('\\', '/')] = new JsonObject
                {
                    ["count"] = count,
                    ["bytes"] = Enumerable.Range(0, count).Sum(i => new FileInfo(Part(file, i)).Length)
                };
        using (var script = Resource())
        using (var copy = File.Create(Path.Combine(site, "live.js")))
            script.CopyTo(copy);

        string page = Path.Combine(site, "index.html"), html = File.ReadAllText(page);
        string head = Head(new()
        {
            ["revision"] = build.Revision, ["builtAt"] = DateTime.UtcNow.ToString("yyyy-MM-ddTHH:mm:ssZ"), ["note"] = build.Note,
            ["edited"] = List(build.Edited.Take(20)), ["more"] = Math.Max(0, build.Edited.Length - 20), ["watch"] = build.Watch, ["parts"] = parts
        });
        int at = html.IndexOf("</head>", StringComparison.Ordinal);
        if (at < 0) throw new InvalidDataException("The web export has no page to extend.");
        File.WriteAllText(page, html.Insert(at, head));
    }

    // The serializer escapes angle brackets, so a note cannot close the script element.
    private static string Head(JsonObject data) =>
        $"  <script type=\"application/json\" {Marker}>{data.ToJsonString()}</script>\n  <script type=\"module\" src=\"./live.js\"></script>\n";

    private static string Waiting() => "<!doctype html>\n<html lang=\"en\"><head><meta charset=\"utf-8\"><title>Mantis live</title>\n" +
        "<style>body{margin:0;background:#0b1032;color:#fff}</style>\n" +
        Head(new() { ["revision"] = 0, ["watch"] = true }) + "</head><body></body></html>\n";

    private static Stream Resource() => typeof(LivePage).Assembly.GetManifestResourceStream("live.js")!;

    /// <summary>Cut a file above the limit into numbered parts and remove it. Returns the number of parts, or 0.</summary>
    internal static int Split(string file, int limit)
    {
        if (new FileInfo(file).Length <= limit) return 0;
        int count = 0;
        var buffer = new byte[limit];
        using (var source = File.OpenRead(file))
            for (int read; (read = source.ReadAtLeast(buffer, limit, throwOnEndOfStream: false)) > 0; count++)
                using (var part = File.Create(Part(file, count)))
                    part.Write(buffer, 0, read);
        File.Delete(file);
        return count;
    }

    private static string Part(string file, int index) => $"{file}.{index}.bin";

    private static long? ReadRevision(string site)
    {
        string page = Path.Combine(site, "index.html");
        if (!File.Exists(page)) return null;
        var data = Data().Match(File.ReadAllText(page));
        return data.Success ? JsonNode.Parse(data.Groups[1].Value)?["revision"]?.GetValue<long>() : null;
    }

    [GeneratedRegex("<script type=\"application/json\" id=\"mantis-live\">(.*?)</script>", RegexOptions.Singleline)]
    private static partial Regex Data();

    private static Dictionary<string, string> Hashes(string site) => Directory.GetFiles(site, "*", SearchOption.AllDirectories)
        .ToDictionary(f => Path.GetRelativePath(site, f).Replace('\\', '/'), Hash);

    // Compiler messages name files by absolute path. The page needs only the part inside the project.
    private string Relative(string message)
    {
        message = message.Replace(_project + Path.DirectorySeparatorChar, "", StringComparison.Ordinal);
        if (_engine != null) message = message.Replace(_engine + Path.DirectorySeparatorChar, "engine/", StringComparison.Ordinal);
        return message.Length > 4000 ? message[..4000] + "…" : message;
    }

    private static JsonArray List(IEnumerable<string> items) => new([.. items.Select(i => (JsonNode?)i)]);
}
