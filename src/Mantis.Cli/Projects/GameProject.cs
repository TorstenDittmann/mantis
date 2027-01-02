using System.Text.Json;
using System.Xml.Linq;

namespace Mantis.Cli;

/// <summary>
/// Project source is user code. Build only for explicit commands in trusted projects.
/// Comparison, stepping, inspection and static reviews need neither a build nor source.
/// </summary>
internal sealed partial class GameProject
{
    /// <summary>The framework of the engine and its host templates. A game must target the same one.</summary>
    internal const string Framework = "net11.0";

    private readonly string _path;
    private readonly string _root;
    private readonly bool _installed;
    /// <summary>A game-owned host's own executable project, or null for a Game.csproj project.</summary>
    private readonly string? _owned;
    /// <summary>The name of the published executable: Desktop for a generated host, else the owned host's assembly.</summary>
    private string Executable => _owned == null ? "Desktop" : OwnedHost.AssemblyName(_owned);
    /// <summary>The project file that holds the shipping properties.</summary>
    private string ProjectFile => _owned ?? Path.Combine(_path, "Game.csproj");

    private GameProject(string path, string source, string? owned = null)
    {
        _path = path;
        _owned = owned;
        _installed = source == InstalledSdk.Source;
        _root = _installed ? InstalledSdk.Prepare(path) : source;
    }

    internal static string FindEngine(string path)
    {
        static bool Engine(string p) => File.Exists(Path.Combine(p, "Mantis.slnx")) &&
            Directory.Exists(Path.Combine(p, "templates", "hosts"));
        if (Environment.GetEnvironmentVariable("MANTIS_ROOT") is { Length: > 0 } root)
            return Engine(root) ? Path.GetFullPath(root) : throw new ArgumentException("Invalid MANTIS_ROOT.");
        if (Directory.Exists(InstalledSdk.Source)) return InstalledSdk.Source;
        foreach (string start in new[] { AppContext.BaseDirectory, Directory.GetCurrentDirectory(), path })
            for (DirectoryInfo? dir = new(start); dir != null; dir = dir.Parent)
                if (Engine(dir.FullName)) return dir.FullName;
        string hint = Path.Combine(path, "Mantis.local.props");
        if (File.Exists(hint))
        {
            var local = XDocument.Load(hint).Descendants("MantisRoot").FirstOrDefault()?.Value;
            if (local != null && Engine(local)) return Path.GetFullPath(local);
        }
        throw new ArgumentException("Set MANTIS_ROOT to the path of your Mantis checkout.");
    }

    /// <summary>The starting points of <c>new --template NAME</c>, each a folder below templates.</summary>
    internal static readonly string[] Templates = ["duck-rescue", "first-person", "third-person", "platformer", "top-down", "driving"];

    public static int New(string[] options, TextWriter output)
    {
        string usage = $"Expected new DIR [--template {string.Join('|', Templates)}] [--title NAME].";
        if (options.Length is not (1 or 3 or 5)) throw new ArgumentException(usage);
        if (options[0].StartsWith('-')) throw new ArgumentException($"Unknown option '{options[0]}'. {usage}");
        string? template = null, named = null;
        for (int i = 1; i < options.Length; i += 2)
        {
            if (options[i] == "--template" && template == null) template = options[i + 1];
            else if (options[i] == "--title" && named == null) named = options[i + 1];
            else throw new ArgumentException(usage);
        }
        template ??= Templates[0];
        if (Array.IndexOf(Templates, template) < 0)
            throw new ArgumentException($"There is no template '{template}'. Choose {string.Join(", ", Templates)}.");
        var dir = new DirectoryInfo(options[0]);
        if (dir.Exists || File.Exists(dir.FullName))
            throw new ArgumentException("Choose a new project directory.");
        string title = named ?? dir.Name;
        if (string.IsNullOrWhiteSpace(title) || title.Length > 80 || title.Any(char.IsControl))
            throw new ArgumentException("Expected a project title of 1 to 80 printable characters.");
        var root = FindEngine(dir.FullName);
        dir.Parent!.Create();
        string stage = Path.Combine(dir.Parent.FullName, Path.GetRandomFileName());
        Directory.CreateDirectory(stage);
        try
        {
            foreach (var (from, name) in TemplateFiles(Path.Combine(root, "templates"), template))
            {
                string to = Path.Combine(stage, name);
                Directory.CreateDirectory(Path.GetDirectoryName(to)!);
                // JSON escaping also gives a valid C# double-quoted string literal.
                if (name == "Game.cs")
                    File.WriteAllText(to, File.ReadAllText(from)
                        .Replace("\"__TITLE__\"", JsonSerializer.Serialize(title), StringComparison.Ordinal)
                        .Replace("__ID__", ProfileId(title), StringComparison.Ordinal));
                else File.Copy(from, to);
            }
            File.WriteAllText(Path.Combine(stage, ".gitignore"), "bin/\nobj/\nartifacts/\nMantis.local.props\n");
            Connect(stage);
            if (root == InstalledSdk.Source)
                root = Path.Combine(dir.FullName, Path.GetRelativePath(stage, InstalledSdk.Prepare(stage)));
            InstalledSdk.Hint(root).Save(Path.Combine(stage, "Mantis.local.props"));
            Directory.Move(stage, dir.FullName);
        }
        finally
        {
            if (Directory.Exists(stage)) Directory.Delete(stage, true);
        }
        output.WriteLine(JsonSerializer.Serialize(new { title, template, directory = dir.FullName, entry = "Game.cs" }));
        return 0;
    }

    /// <summary>
    /// The settings with which a coding agent that opens the project finds the tools: .mcp.json for Claude Code and
    /// .codex/config.toml for Codex. They name the command and no path, so they work for everyone who has the project.
    /// The first build and a playtest take longer than the minute that Codex waits by itself.
    /// </summary>
    private static void Connect(string project)
    {
        File.WriteAllText(Path.Combine(project, ".mcp.json"), """
            {
              "mcpServers": {
                "mantis": {
                  "command": "mantis",
                  "args": ["mcp", "--project", "."]
                }
              }
            }

            """.ReplaceLineEndings("\n"));
        Directory.CreateDirectory(Path.Combine(project, ".codex"));
        File.WriteAllText(Path.Combine(project, ".codex", "config.toml"), """
            [mcp_servers.mantis]
            command = "mantis"
            args = ["mcp", "--project", "."]
            tool_timeout_sec = 600

            """.ReplaceLineEndings("\n"));
    }

    /// <summary>
    /// What a new project gets, as source paths and names in the project: the template's own files, the project file and the
    /// agent guide that all templates share, and the files of templates/shared that the template lists in kit.txt.
    /// </summary>
    internal static IEnumerable<(string From, string Name)> TemplateFiles(string templates, string template)
    {
        string game = Path.Combine(templates, "game"), own = template == Templates[0] ? game : Path.Combine(templates, template);
        var files = new SortedDictionary<string, string>(StringComparer.Ordinal);
        foreach (string name in (string[])["Game.csproj", "AGENTS.md", "Assets/manifest.json"])
            if (File.Exists(Path.Combine(game, name))) files[name] = Path.Combine(game, name);
        string kit = Path.Combine(own, "kit.txt");
        if (File.Exists(kit))
            foreach (string name in File.ReadLines(kit).Where(line => line.Length > 0))
                files[name] = Path.Combine(templates, "shared", name);
        foreach (string path in Directory.EnumerateFiles(own, "*", SearchOption.AllDirectories))
        {
            string name = Path.GetRelativePath(own, path).Replace('\\', '/');
            // Someone may have built the template where it lies.
            if (name.StartsWith("bin/", StringComparison.Ordinal) || name.StartsWith("obj/", StringComparison.Ordinal) || name is "kit.txt" or "Mantis.local.props") continue;
            files[name] = path;
        }
        return files.Select(file => (file.Value, file.Key));
    }

    /// <summary>A name for the player's saved file that no other game on the machine or the web page has.</summary>
    private static string ProfileId(string title)
    {
        string name = string.Concat(title.ToLowerInvariant().Select(c => char.IsAsciiLetterOrDigit(c) ? c : '-')).Trim('-');
        if (name.Length > 40) name = name[..40];
        return $"{(name.Length == 0 ? "game" : name)}-{Guid.NewGuid().ToString("N")[..6]}";
    }

    public static int? Dispatch(ref string[] args, TextWriter output, TextWriter error, bool discover, CancellationToken token)
    {
        int index = Array.IndexOf(args, "--project");
        string? path = null;
        if (index >= 0)
        {
            if (index + 1 == args.Length || args[index + 1].StartsWith("--", StringComparison.Ordinal)
                || Array.LastIndexOf(args, "--project") != index)
                throw new ArgumentException("Supply --project DIR once.");
            path = args[index + 1];
            args = [.. args[..index], .. args[(index + 2)..]];
        }
        if (args is ["new", .. var options] && path == null) return New(options, output);
        if (args.Length == 0 || args[0] is "help" or "--help" or "-h" || args is ["run", "--help"]) return null;
        if (args[0] is "review" && path != null && !args.Contains("--cameras")
            && File.Exists(CameraBookmarks.PathFor(Path.GetFullPath(path))))
            args = [.. args, "--cameras", CameraBookmarks.PathFor(Path.GetFullPath(path))];
        if (args[0] is "step" or "compare" or "inspect" or "review") return null;
        if (args is ["doctor", ..])
        {
            if (args is not (["doctor"] or ["doctor", "--json"]))
                throw new ArgumentException("Expected doctor [--project DIR] [--json].");
            return Doctor.Execute(path, discover, args.Length == 2, output, token);
        }
        if (path == null && discover && File.Exists("Game.csproj") && args[0] != "mcp") path = ".";
        if (args is ["prepare", .. var prepare])
            return AssetPrep.Execute(path ?? throw new ArgumentException("Expected prepare --project DIR."), prepare, output, token);
        if (args is ["finishes", .. var finishes])
            return Finishes.Execute(path ?? throw new ArgumentException("Expected finishes --project DIR."), finishes, output, token);
        if (path == null) return null;
        path = Path.GetFullPath(path);
        if (!File.Exists(Path.Combine(path, "Game.csproj")))
        {
            // A game-owned host (docs/game-loop.md) is an ordinary executable with its own loop and arguments.
            if (OwnedHost.Find(path) is { } owned)
                return args switch
                {
                    ["export", ..] => ExportOwned(path, owned, args, output, error, token),
                    ["check"] => OwnedHost.Check(path, owned, output, token),
                    ["play", ..] when args.Contains("--watch") => WatchOwned(path, owned, args, output, error, token),
                    _ => throw new ArgumentException(
                        "A game-owned host supports prepare, finishes, check, play --watch and export desktop. Run its executable for anything else.")
                };
            throw new ArgumentException($"Expected Game.csproj in '{path}'.");
        }
        if (args is ["bookmark", .. var bookmark])
            return CameraBookmarks.Execute(path, bookmark, output);
        if (args[0] is "pick" or "audit" or "capture")
            args = CameraBookmarks.Expand(path, args);
        // A stale SDK selection should still allow the agent to call doctor.
        if (args is ["mcp"])
            return AgentServer.Serve(Console.In, output, error, path);
        string source = FindEngine(path);
        if (args is ["live", .. var live])
            return Live(path, source, live, output, error, token);

        // Keep SDK staging, builds and their consumers together. Do not hold a project lock
        // while waiting on stdin or reading an immutable recording.
        using var lease = ProjectLease.Acquire(path, token);
        var project = new GameProject(path, source);
        bool? aot = Hosts.AotOption(ref args);
        if (args is ["export", "checker", .. var checker])
            return project.ExportChecker(checker, output, error, token);
        if (args is ["export", ..])
        {
            var export = ParseExport(args, aot);
            string assets = Phones.Is(export.Platform) ? "phone" : export.Platform;
            AssetPrep.CheckExport(path, assets, token);
            Finishes.Ensure(path, assets, token);
            int status = project.Invoke("headless", ["check"], TextWriter.Null, error, token);
            if (status != 0) return status;
            return project.Export(export, output, error, token);
        }
        // Steps are played without a window. The run and the route are the only things they write.
        if (args[0] == "play" && args.Contains("--steps"))
            return project.Invoke("headless", args, output, error, token);
        if (args[0] is "play" or "capture" or "sequence" || (args[0] == "benchmark" && !args.Contains("--headless")))
            Finishes.Ensure(path, "desktop", token);
        if (args[0] == "play" && args.Contains("--watch"))
            return project.Watch([.. args.Where(a => a != "--watch")], output, error, token);
        return args[0] switch
        {
            "benchmark" when args.Contains("--headless") => project.Invoke("headless", args, output, error, token),
            "bake" => project.Invoke("headless", [.. args, "--project-directory", path], output, error, token),
            "playtest" => project.Playtest(args, output, error, token),
            "score" when args.Contains("-") => throw new ArgumentException("mantis score reads a file. An exported checker also reads standard input."),
            "run" or "score" or "check" or "audit" or "pick" => project.Invoke("headless", args, output, error, token),
            "play" or "capture" or "sequence" or "benchmark" => project.Invoke("desktop", args, output, error, token),
            _ => throw new ArgumentException("Unknown project operation. See --help.")
        };
    }

    /// <summary>Build the watch-only page once with --out, or keep building and serving it while sources change.</summary>
    private static int Live(string path, string source, string[] args, TextWriter output, TextWriter error, CancellationToken token)
    {
        var options = LivePage.Parse(args);
        var page = new LivePage(path, source == InstalledSdk.Source ? null : source, new LiveBuilder(path, source));
        if (options.Out == null) return page.Serve(options.Port, output, error, token);
        using var lease = ProjectLease.Acquire(path, token);
        return page.Write(options.Out, options.Update, options.Note, output, error, token);
    }

    private sealed class LiveBuilder(string path, string source) : LivePage.Builder
    {
        // Packs keep a code edit from sending every asset again.
        private readonly bool _packs = File.ReadAllText(Path.Combine(path, "Game.csproj")).Contains("MantisAssetPacks", StringComparison.Ordinal);

        public void Check(CancellationToken token)
        {
            using var failure = new StringWriter();
            if (new GameProject(path, source).Invoke("headless", ["check"], TextWriter.Null, failure, token) != 0)
                throw new InvalidDataException(failure.ToString().Trim() is { Length: > 0 } reason ? reason : "The game failed its check.");
        }

        // Interpreted code builds in seconds, and only interpreted code can be swapped.
        public void Export(string directory, TextWriter error, CancellationToken token)
        {
            AssetPrep.CheckExport(path, "web", token);
            new GameProject(path, source).Export(new("web", directory, [], _packs ? "packs" : "embedded", false, false), TextWriter.Null, error, token,
                "-p:MantisLive=true");
        }

        public byte[] Compile(CancellationToken token)
        {
            var project = new GameProject(path, source);
            string[] properties = _packs ? ["-p:MantisAssetPacks=true"] : [];
            // About a second with the shared compiler, which a cancelable build does not use. The export has restored the project.
            Hosts.Dotnet(["build", project.ProjectFile, "-c", "Release", "--no-restore", "--nologo", "-v:q", $"-p:MantisRoot={project._root}", .. properties]);
            token.ThrowIfCancellationRequested();
            return File.ReadAllBytes(Path.Combine(path, "bin", "Release", Framework, "Game.dll"));
        }

        public void Pack(string directory, CancellationToken token)
        {
            AssetPrep.CheckExport(path, "web", token);
            if (_packs) new GameProject(path, source).ReadAssets(assets => Mantis.Game.AssetPacks.Write(assets, directory), token);
        }
    }

    private static int ExportOwned(string path, string owned, string[] args, TextWriter output, TextWriter error, CancellationToken token)
    {
        bool? aot = Hosts.AotOption(ref args);
        var export = ParseExport(args, aot);
        if (export.Platform != "desktop")
            throw new ArgumentException("A game-owned host exports to desktop only. A phone needs a Game.csproj project. Its loop runs on Mantis.Native.");
        string source = FindEngine(path);
        using var lease = ProjectLease.Acquire(path, token);
        var project = new GameProject(path, source, owned);
        AssetPrep.CheckExport(path, export.Platform, token);
        Finishes.Ensure(path, export.Platform, token);
        return project.Export(export, output, error, token);
    }

    /// <summary>
    /// Build the game-owned host and run it with the same arguments, --watch replaced by --reload SIGNAL, while
    /// edits under Art/ and Assets/ are prepared and published as for a Game project.
    /// </summary>
    private static int WatchOwned(string path, string owned, string[] args, TextWriter output, TextWriter error, CancellationToken token)
    {
        if (args.Contains("--reload") || args.Contains("--watch-assets"))
            throw new ArgumentException("play --watch passes --reload itself. Drop --reload and --watch-assets.");
        string source = FindEngine(path);
        using var lease = ProjectLease.Acquire(path, token);
        var project = new GameProject(path, source, owned);
        Finishes.Ensure(path, "desktop", token);
        return project.Watch([.. args.Where(a => a != "--watch")], output, error, token);
    }

    // A separate, disposable host directory per target keeps game projects free of
    // native and WebAssembly dependencies. Stable paths allow incremental builds.
    private string Prepare(string target)
    {
        if (_owned != null) return _owned;
        // An installed tool must never satisfy --no-build with an older SDK's host.
        string name = _installed ? $"{target}-{Path.GetFileName(_root)}" : target;
        string folder = Path.Combine(_path, "obj", "mantis", name);
        Directory.CreateDirectory(folder);
        string? project = null;
        foreach (string file in Directory.GetFiles(Path.Combine(_root, "templates", "hosts", target)))
        {
            if (Path.GetExtension(file) is not (".csproj" or ".cs" or ".plist")) continue;
            string dest = Path.Combine(folder, Path.GetFileName(file));
            if (!File.Exists(dest) || File.ReadAllText(dest) != File.ReadAllText(file))
                File.Copy(file, dest, overwrite: true);
            if (file.EndsWith(".csproj", StringComparison.Ordinal)) project = dest;
        }
        return project ?? throw new IOException($"Missing {target} host template.");
    }

    private string Build(string target, ref string[] args, TextWriter error, CancellationToken token)
    {
        string project = Prepare(target);
        int skip = Array.IndexOf(args, "--no-build");
        if (skip >= 0) args = [.. args[..skip], .. args[(skip + 1)..]];
        else
        {
            // A game-owned host is an arbitrary project. MSBuild decides whether that one is up to date.
            string host = Path.GetDirectoryName(project)!;
            var stamp = _owned == null ? BuildStamp.Read(_path, host, _root) : null;
            if (stamp is not { Current: true })
            {
                if (_owned == null) BuildStamp.Clear(host);
                // Without reusable nodes, each parallel build starts new processes that cost more than they save.
                bool alone = token.CanBeCanceled || Environment.GetEnvironmentVariable("MSBUILDDISABLENODEREUSE") == "1";
                Hosts.Dotnet(["build", project, "-c", "Release", "--nologo", "-v:q", $"-p:MantisRoot={_root}",
                    .. alone ? ["-m:1"] : Array.Empty<string>(),
                    .. stamp is { Restored: true } ? ["--no-restore"] : Array.Empty<string>()], token: token);
                stamp?.Write();
                if (_installed) InstalledSdk.RefreshHint(_path, _root);
            }
        }
        token.ThrowIfCancellationRequested();
        string dll = Path.Combine(Path.GetDirectoryName(project)!, "bin", "Release", _owned == null ? Framework : OwnedHost.Framework(_owned),
            (_owned == null ? Path.GetFileNameWithoutExtension(project) : Executable) + ".dll");
        if (!File.Exists(dll)) throw new ArgumentException($"Build the {target} host before using --no-build.");
        // run builds the headless host and capture the desktop one, so the last build of one can be older than that of the other.
        if (skip >= 0 && _owned == null && Edited(dll))
            error.WriteLine($"The game has changed since its {target} host was built, so this is the older game. Leave out --no-build (noBuild) to see the change.");
        return dll;
    }

    private bool Edited(string dll)
    {
        // Below the folder of the host: bin/Release/net11.0/Host.dll.
        string stamp = Path.Combine(Path.GetDirectoryName(dll)!, "..", "..", "..", "build.json");
        var built = File.GetLastWriteTimeUtc(File.Exists(stamp) ? stamp : dll);
        IEnumerable<string> Files(string folder) => Directory.EnumerateFiles(folder)
            .Concat(Directory.EnumerateDirectories(folder).Where(d => Path.GetFileName(d) is var name && !name.StartsWith('.') && name is not ("obj" or "bin" or "artifacts")).SelectMany(Files));
        return Files(_path).Any(f => (f.EndsWith(".cs", StringComparison.Ordinal) || f.StartsWith(Path.Combine(_path, "Assets"), StringComparison.Ordinal)) && File.GetLastWriteTimeUtc(f) > built);
    }

    /// <summary>
    /// Play with hot reload. The host streams one JSON line per reload outcome, then its usual receipt.
    /// Edits to Art/ and Assets/ are prepared here while this command holds the project lease.
    /// </summary>
    private int Watch(string[] args, TextWriter output, TextWriter error, CancellationToken token)
    {
        int captures = Array.IndexOf(args, "--reload-captures");
        if (captures >= 0 && captures + 1 < args.Length)
            args[captures + 1] = Path.GetFullPath(args[captures + 1]);
        string dll = Build("desktop", ref args, error, token);
        var watch = new AssetWatch(_path);
        var start = new System.Diagnostics.ProcessStartInfo("dotnet")
        {
            RedirectStandardOutput = true, RedirectStandardError = true, UseShellExecute = false,
            StandardOutputEncoding = System.Text.Encoding.UTF8, StandardErrorEncoding = System.Text.Encoding.UTF8
        };
        foreach (var argument in (string[])[dll, .. args, "--reload", watch.SignalPath]) start.ArgumentList.Add(argument);
        start.Environment["DOTNET_NOLOGO"] = "1";
        using var host = new System.Diagnostics.Process { StartInfo = start };
        var gate = new object();
        host.OutputDataReceived += (_, line) => { if (line.Data != null) lock (gate) { output.WriteLine(line.Data); output.Flush(); } };
        host.ErrorDataReceived += (_, line) => { if (line.Data != null) lock (gate) { error.WriteLine(line.Data); error.Flush(); } };
        try { host.Start(); }
        catch (System.ComponentModel.Win32Exception ex) { throw new IOException($"Could not start dotnet. {ex.Message}", ex); }
        host.BeginOutputReadLine();
        host.BeginErrorReadLine();
        try
        {
            watch.Run(host, token);
        }
        finally
        {
            if (!host.HasExited)
            {
                try { host.Kill(entireProcessTree: true); }
                catch (InvalidOperationException) when (host.HasExited) { }
            }
            host.WaitForExit();
        }
        token.ThrowIfCancellationRequested();
        return host.ExitCode is 0 or 1 ? host.ExitCode : 2;
    }

    private int Invoke(string target, string[] args, TextWriter output, TextWriter error, CancellationToken token)
    {
        string dll = Build(target, ref args, error, token);
        // Only interrupt hosts with no side effects or request-local staging.
        var result = Hosts.Launch([dll, .. args], token: target == "headless" || args[0] == "benchmark" ? token : default);
        if (result.Output.Length > 0) output.Write(result.Output);
        if (result.Error.Length > 0) error.Write(result.Error);
        return result.Exit is 0 or 1 ? result.Exit : 2;
    }
}
