using System.Diagnostics;
using System.Formats.Tar;
using System.IO.Compression;
using System.Security;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using Mantis.Game;

namespace Mantis.Cli;

/// <summary>
/// mantis export. Without --target a desktop export targets the machine running the CLI, as before.
/// With --target it cross-publishes each runtime from this one machine: Windows, Linux, macOS and a
/// universal macOS app. The .NET SDK fetches the runtime pack and the build fetches wgpu-native for each.
/// </summary>
internal sealed partial class GameProject
{
    internal static readonly string[] Targets = ["win-x64", "win-arm64", "linux-x64", "linux-arm64", "osx-arm64", "osx-x64", "osx", XboxPackage.Target];
    // Without xbox-pc, which needs an icon and an identity of its own.
    internal static readonly string[] AllTargets = ["win-x64", "linux-x64", "linux-arm64", "osx-arm64", "osx-x64", "osx"];
    private const string ExportUsage =
        "Expected export desktop --out DIR [--target all|RID,...] [--assets embedded|packs] [--archive], " +
        "export web --out DIR [--player] [--assets files|embedded|packs] [--aot|--no-aot], " +
        "export android --out DIR [--target android-arm64,android-x64], " +
        "export ios --out DIR [--target ios-arm64|iossimulator-arm64|iossimulator-x64], " +
        "or export checker --out DIR [--target RID].";

    internal sealed record ExportOptions(string Platform, string Out, string[] Targets, string? Assets, bool Archive, bool? Aot, bool Player = false);

    internal static ExportOptions ParseExport(string[] args, bool? aot)
    {
        if (args is not ["export", "web" or "desktop" or "android" or "ios", ..]) throw new ArgumentException(ExportUsage);
        string platform = args[1];
        bool phone = Phones.Is(platform);
        string? output = null, targets = null, assets = null;
        bool archive = false, player = false;
        var seen = new HashSet<string>();
        for (int i = 2; i < args.Length; i++)
        {
            string option = args[i];
            if (!seen.Add(option)) throw new ArgumentException($"Repeated option '{option}'.");
            string Next() => ++i < args.Length && !args[i].StartsWith("--", StringComparison.Ordinal)
                ? args[i] : throw new ArgumentException($"Missing value for {option}.");
            switch (option)
            {
                case "--out": output = Next(); break;
                case "--target" when platform != "web": targets = Next(); break;
                case "--assets" when !phone: assets = Next(); break;
                case "--archive" when platform == "desktop": archive = true; break;
                case "--player" when platform == "web": player = true; break;
                case "--aot" or "--no-aot" when platform == "web" && aot == null: aot = option == "--aot"; break;
                default: throw new ArgumentException(ExportUsage);
            }
        }
        if (output == null) throw new ArgumentException(ExportUsage);
        if (assets is not (null or "embedded" or "packs") && !(assets == "files" && platform == "web"))
            throw new ArgumentException(platform == "web" ? "--assets expects files, embedded or packs." : "--assets expects embedded or packs.");
        string[] list = targets == null ? [] : targets == "all" ? AllTargets
            : targets.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
        if (phone) return new(platform, output, Phones.Targets(platform, targets), "embedded", false, null);
        foreach (string target in list)
            if (!Targets.Contains(target))
                throw new ArgumentException($"Unknown target '{target}'. Expected all or {string.Join(", ", Targets)}.");
        if (list.Distinct().Count() != list.Length) throw new ArgumentException("Name each target once.");
        if (archive && list.Length == 0) throw new ArgumentException("--archive needs --target.");
        return new(platform, output, list, assets, archive, aot, player);
    }

    private static readonly string[] CheckerTargets = ["linux-x64", "linux-arm64", "win-x64", "win-arm64", "osx-arm64", "osx-x64"];

    /// <summary>
    /// Publish the program that checks scores on a server: the game without its hosts, in one file that needs no .NET.
    /// </summary>
    private int ExportChecker(string[] args, TextWriter output, TextWriter error, CancellationToken token)
    {
        string? folder = null, target = null;
        for (int i = 0; i < args.Length; i += 2)
        {
            if (i + 1 == args.Length || args[i + 1].StartsWith("--", StringComparison.Ordinal)) throw new ArgumentException($"Missing value for {args[i]}.");
            if (args[i] == "--out" && folder == null) folder = args[i + 1];
            else if (args[i] == "--target" && target == null) target = args[i + 1];
            else throw new ArgumentException("Expected export checker --out DIR [--target RID].");
        }
        if (folder == null) throw new ArgumentException("Expected export checker --out DIR [--target RID].");
        target ??= System.Runtime.InteropServices.RuntimeInformation.RuntimeIdentifier;
        if (!CheckerTargets.Contains(target))
            throw new ArgumentException($"Unknown target '{target}'. Expected one of {string.Join(", ", CheckerTargets)}.");
        string destination = Path.TrimEndingDirectorySeparator(Path.GetFullPath(folder));
        if (Path.Exists(destination)) throw new ArgumentException("Choose a new output directory for the checker.");
        var timer = Stopwatch.StartNew();
        AssetPrep.CheckExport(_path, "desktop", token);
        // The game's own replay has to pass, or every player would be refused.
        using var result = new StringWriter();
        int status = Invoke("headless", ["score"], result, error, token);
        if (status != 0)
        {
            error.WriteLine($"The checker does not accept the game's own replay. {result.ToString().Trim()}".Trim());
            return status;
        }
        string project = Prepare("checker");
        string parent = Path.GetDirectoryName(destination) ?? throw new ArgumentException("Choose an output directory.");
        Directory.CreateDirectory(parent);
        string stage = Path.Combine(parent, $".mantis-{Guid.NewGuid():N}");
        try
        {
            // Each check starts the program, so compile ahead of time instead of at every start.
            Publish(PublishArguments(project, target, stage, singleFile: true, ["-p:PublishReadyToRun=true"]), target, token);
            string extension = target.StartsWith("win", StringComparison.Ordinal) ? ".exe" : "", entry = "checker" + extension;
            // In two steps, because some file systems take both names for one.
            File.Move(Path.Combine(stage, "Checker" + extension), Path.Combine(stage, "checker.tmp"));
            File.Move(Path.Combine(stage, "checker.tmp"), Path.Combine(stage, entry));
            ReadNotices(token).Write(stage);
            token.ThrowIfCancellationRequested();
            var files = Directory.GetFiles(stage, "*", SearchOption.AllDirectories);
            long bytes = files.Sum(f => new FileInfo(f).Length);
            Directory.Move(stage, destination);
            output.WriteLine(new JsonObject
            {
                ["directory"] = destination, ["entry"] = entry, ["target"] = target, ["files"] = files.Length, ["bytes"] = bytes,
                ["elapsedMs"] = timer.ElapsedMilliseconds
            }.ToJsonString());
            return 0;
        }
        finally
        {
            if (Directory.Exists(stage)) Directory.Delete(stage, true);
        }
    }

    private int Export(ExportOptions options, TextWriter output, TextWriter error, CancellationToken token, params string[] extra)
    {
        if (Phones.Is(options.Platform)) return ExportPhone(options, output, token);
        bool grouped = File.Exists(Path.Combine(_path, "Assets", AssetGroups.FileName));
        bool separable = File.ReadAllText(ProjectFile).Contains("MantisAssetPacks", StringComparison.Ordinal);
        // Older projects embed their assets in every build. Those without groups keep exporting that way.
        string kind = options.Assets ?? (options.Platform == "web" && (separable || grouped) ? "files" : grouped ? "packs" : "embedded");
        bool packs = kind == "packs", files = kind == "files";
        if (kind != "embedded" && !separable)
            throw new ArgumentException($"{Path.GetFileName(ProjectFile)} embeds Assets/ in every build. Add Condition=\"'$(MantisAssetPacks)' != 'true'\" " +
                "to its EmbeddedResource, as in a new project, to export assets outside the game.");
        if (kind != "embedded" && ReadsResources())
            error.WriteLine("This game reads its assembly's resources, but the export keeps Assets/ outside the assembly. " +
                "Read those files with Assets.Open(assembly, path), or pass --assets embedded.");
        string project = Prepare(options.Platform);
        string[] properties = [.. extra, .. kind != "embedded" ? (string[])["-p:MantisAssetPacks=true"] : [],
            .. files ? (string[])["-p:MantisAssetFiles=true"] : []];
        // Compile a generated desktop host ahead of time, so its first frames do not wait for the JIT. Pass this only
        // here, because in the host project it would add the compiler package to every development build's restore.
        if (options.Platform == "desktop" && _owned == null &&
            !File.ReadAllText(ProjectFile).Contains("<PublishReadyToRun>false<", StringComparison.OrdinalIgnoreCase))
            properties = [.. properties, "-p:PublishReadyToRun=true"];
        var notices = ReadNotices(token);
        if (options.Targets.Length == 0)
        {
            return Hosts.Export(options.Platform, options.Out, output, project, _root, token, options.Aot, error, properties,
                directory =>
                {
                    if (options.Platform == "web") Page(directory, options.Player ? Path.Combine(_path, "Web") : null, options.Player ? ShipInfo.Read(_path, ProjectFile).Name : "");
                    notices.Write(directory);
                    if (packs) ReadAssets(assets => AssetPacks.Write(assets, Path.Combine(directory, AssetPacks.Folder)), token);
                    if (files) ReadAssets(assets => Link(Path.Combine(directory, "index.html"),
                        AssetFiles.Write(assets, Path.Combine(directory, AssetPacks.Folder))), token);
                    // `mantis live` moves the runtime to another folder and serves it from this computer.
                    // The browser keeps compiled shaders for each game.
                    if (options.Platform == "web")
                        Mark(Path.Combine(directory, "index.html"), "mantis-game", System.Net.WebUtility.HtmlEncode(Path.GetFileName(Path.TrimEndingDirectorySeparator(_path))));
                    if (options.Platform == "web" && !properties.Contains("-p:MantisLive=true")) Preload(directory);
                },
                kind, Executable);
        }
        return ExportTargets(options, project, properties, packs, notices, output, token);
    }

    // The recipe's credits as text, or null when no asset names an author, and the license texts that lie among the
    // assets or beside a font in Art/. Prepared fonts leave their license there. The manifest holds the credits, so a
    // game whose sources are elsewhere exports them too.
    private Notices ReadNotices(CancellationToken token)
    {
        string? credits = null;
        var texts = new SortedDictionary<string, byte[]>(StringComparer.Ordinal);
        ReadAssets(assets =>
        {
            Collect(assets, "Assets", _ => true);
            string manifest = Path.Combine(assets, "manifest.json");
            if (!File.Exists(manifest)) return;
            using var doc = JsonDocument.Parse(File.ReadAllBytes(manifest));
            if (doc.RootElement.ValueKind == JsonValueKind.Object && doc.RootElement.TryGetProperty("credits", out var list))
                credits = AssetCredit.Format(Assets.CreditsOf(list));
        }, token);
        Collect(Path.Combine(_path, "Art"), "Art", folder => Directory.EnumerateFiles(folder).Any(f =>
            Path.GetExtension(f).ToLowerInvariant() is ".ttf" or ".otf" or ".woff" or ".woff2"));
        return new(credits, texts);

        void Collect(string root, string name, Func<string, bool> include)
        {
            if (!Directory.Exists(root)) return;
            foreach (string file in Directory.EnumerateFiles(root, "*", SearchOption.AllDirectories))
                if (IsLicense(file) && include(Path.GetDirectoryName(file)!))
                    texts.Add(name + "/" + Path.GetRelativePath(root, file).Replace('\\', '/'), File.ReadAllBytes(file));
        }
    }

    private sealed record Notices(string? Credits, SortedDictionary<string, byte[]> Texts)
    {
        // The credits go beside the other notices, or beside the page in a web export. The texts go into licenses/.
        public void Write(string directory)
        {
            string licenses = Path.Combine(directory, "licenses");
            if (Credits != null) File.WriteAllText(Path.Combine(Directory.Exists(licenses) ? licenses : directory, "ASSETS.txt"), Credits);
            foreach (var (path, text) in Texts)
            {
                string file = Path.Combine(licenses, path);
                Directory.CreateDirectory(Path.GetDirectoryName(file)!);
                File.WriteAllBytes(file, text);
            }
        }
    }

    // Such as OFL.txt, ui-OFL.txt, LICENSE and space-grotesk-LICENSE.txt.
    private static bool IsLicense(string file) => Path.GetExtension(file).ToLowerInvariant() is "" or ".txt" or ".md" &&
        LicenseName().IsMatch(Path.GetFileNameWithoutExtension(file));

    [GeneratedRegex("(^|[-_. ])(OFL|UNLICENSE|LICEN[CS]ES?|COPYING|NOTICES?)([-_. ]|$)", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex LicenseName();

    // Such a game passes its checks, which embed the assets, and then misses them in the export.
    private bool ReadsResources() => Directory.EnumerateFiles(_path, "*.cs", SearchOption.AllDirectories)
        .Where(f => !Path.GetRelativePath(_path, f).Replace('\\', '/').Split('/').Any(part => part is "obj" or "bin" or "Art"))
        .Any(f => File.ReadAllText(f).Contains("GetManifestResourceStream", StringComparison.Ordinal));

    /// <summary>
    /// Pass on the folder with everything that a development build embeds below Assets/. That is the project's own folder,
    /// unless the project names its resources itself, for example to take in the assets of another game.
    /// </summary>
    private void ReadAssets(Action<string> read, CancellationToken token)
    {
        if (!File.ReadAllText(ProjectFile).Contains("LogicalName=\"Assets/", StringComparison.Ordinal))
        {
            read(Path.Combine(_path, "Assets"));
            return;
        }
        // Without MantisAssetPacks, because that takes the resources out of the project.
        using var project = JsonDocument.Parse(Hosts.Dotnet(["msbuild", ProjectFile, "-getItem:EmbeddedResource", "-p:Configuration=Release",
            $"-p:MantisRoot={_root}"], token: token));
        string stage = Directory.CreateTempSubdirectory("mantis-assets-").FullName;
        try
        {
            foreach (var item in project.RootElement.GetProperty("Items").GetProperty("EmbeddedResource").EnumerateArray())
            {
                if (!item.TryGetProperty("LogicalName", out var name) || name.GetString()?.Replace('\\', '/') is not { } path ||
                    !path.StartsWith("Assets/", StringComparison.Ordinal)) continue;
                string copy = Path.GetFullPath(Path.Combine(stage, path[7..]));
                if (!copy.StartsWith(stage + Path.DirectorySeparatorChar, StringComparison.Ordinal)) throw new InvalidDataException($"Invalid asset path '{path}'.");
                Directory.CreateDirectory(Path.GetDirectoryName(copy)!);
                File.Copy(item.GetProperty("FullPath").GetString()!, copy);
            }
            read(stage);
        }
        finally { Directory.Delete(stage, true); }
    }

    // The page names its index, so a new release never pairs with the index of an earlier one from a cache.
    private static void Link(string page, string index)
    {
        Mark(page, "mantis-assets", $"{AssetPacks.Folder}/{index}");
    }

    /// <summary>
    /// Name in the page what it needs first. Otherwise a browser learns of the runtime, by far the largest file, only
    /// after three scripts that name each other have arrived, one round trip after the other.
    /// </summary>
    internal static void Preload(string site)
    {
        string page = Path.Combine(site, "index.html"), framework = Path.Combine(site, "_framework");
        string? Runtime(string pattern) => Directory.GetFiles(framework, pattern) is [var file] ? Path.GetFileName(file) : null;
        if (Runtime("dotnet.native*.wasm") is { } native) Mark(page, "mantis-runtime", native);
        string?[] scripts = ["page.js", "webgpu.js", "gpu.js", "layout.js", "assets.js", "commands.js", .. new[] { "dotnet.js", Runtime("dotnet.runtime*.js"), Runtime("dotnet.native*.js") }
            .Select(name => "_framework/" + name)];
        Insert(page, string.Concat(scripts.Where(script => File.Exists(Path.Combine(site, script!)))
            .Select(script => $"  <link rel=\"modulepreload\" href=\"./{script}\">\n")));
    }

    private static void Mark(string page, string name, string content) => Insert(page, $"  <meta name=\"{name}\" content=\"{content}\">\n");

    private static void Insert(string page, string head)
    {
        string html = File.ReadAllText(page);
        int at = html.IndexOf("</head>", StringComparison.Ordinal);
        if (at < 0) throw new IOException("The web export has no page to extend.");
        File.WriteAllText(page, html.Insert(at, head));
    }

    /// <summary>
    /// Leave one of the engine's two pages in a published site. With <paramref name="own"/> that is the page for players,
    /// and the files in that folder of the project take its place or lie beside it.
    /// </summary>
    internal static void Page(string site, string? own, string name)
    {
        string index = Path.Combine(site, "index.html"), style = Path.Combine(site, "style.css");
        string html = Path.Combine(site, "player.html"), css = Path.Combine(site, "player.css");
        if (own == null)
        {
            File.Delete(html);
            File.Delete(css);
            return;
        }
        File.Move(html, index, true);
        File.Move(css, style, true);
        File.WriteAllText(index, File.ReadAllText(index).Replace(">Mantis<", $">{SecurityElement.Escape(name)}<", StringComparison.Ordinal));
        if (Directory.Exists(own))
            foreach (string file in Directory.GetFiles(own, "*", SearchOption.AllDirectories))
            {
                string relative = Path.GetRelativePath(own, file), target = Path.Combine(site, relative);
                if (Path.GetExtension(file) == ".cs" || Path.GetFileName(file).StartsWith('.')) continue;
                if (File.Exists(target) && target != index && target != style)
                    throw new ArgumentException($"Web/{relative.Replace('\\', '/')} has the name of a file of the engine. Choose another.");
                Directory.CreateDirectory(Path.GetDirectoryName(target)!);
                File.Copy(file, target, true);
            }
        // The notes on the art beside the project say who made it. The license texts go into licenses/ like in every export.
        string credits = Path.Combine(own, "..", "ASSETS.md"), copy = Path.Combine(site, "CREDITS.txt");
        if (File.Exists(credits) && !File.Exists(copy)) File.Copy(credits, copy);
        Mark(index, "mantis-page", "player");
    }

    private int ExportTargets(ExportOptions options, string project, string[] properties, bool packs, Notices notices, TextWriter output, CancellationToken token)
    {
        string destination = Path.TrimEndingDirectorySeparator(Path.GetFullPath(options.Out));
        if (Path.Exists(destination)) throw new ArgumentException("Choose a new output directory for the desktop export.");
        var timer = Stopwatch.StartNew();
        var info = ShipInfo.Read(_path, ProjectFile);
        var xbox = options.Targets.Contains(XboxPackage.Target) ? XboxPackage.Read(info, ProjectFile) : null;
        string parent = Path.GetDirectoryName(destination) ?? throw new ArgumentException("Choose an output directory.");
        Directory.CreateDirectory(parent);
        string stage = Path.Combine(parent, $".mantis-{Guid.NewGuid():N}");
        string done = Path.Combine(stage, "out");
        Directory.CreateDirectory(done);
        try
        {
            string? packFolder = null;
            if (packs)
            {
                packFolder = Path.Combine(stage, "packs");
                ReadAssets(assets => AssetPacks.Write(assets, packFolder), token);
            }
            var results = new JsonArray();
            foreach (string target in options.Targets)
            {
                token.ThrowIfCancellationRequested();
                string folder = Path.Combine(done, target);
                string entry = target == XboxPackage.Target
                    ? XboxPc(xbox!, folder, Path.Combine(stage, "publish", target), project, properties, info, packFolder, notices, token)
                    : target.StartsWith("osx", StringComparison.Ordinal)
                    ? MacApp(target, folder, Path.Combine(stage, "publish", target), project, properties, info, packFolder, notices, token)
                    : Plain(target, folder, Path.Combine(stage, "publish", target), project, properties, info, packFolder, notices, token);
                RunSignHook(info, target, folder, entry, token);
                var files = Directory.GetFiles(folder, "*", SearchOption.AllDirectories);
                var result = new JsonObject
                {
                    ["target"] = target, ["directory"] = target, ["entry"] = Path.GetRelativePath(done, entry).Replace('\\', '/'),
                    ["files"] = files.Length, ["bytes"] = files.Sum(f => new FileInfo(f).Length)
                };
                if (target == XboxPackage.Target) result["placeholderIdentity"] = xbox!.Placeholder;
                if (options.Archive)
                {
                    string archive = Archive(target, folder, info, done);
                    result["archive"] = Path.GetFileName(archive);
                    result["archiveBytes"] = new FileInfo(archive).Length;
                }
                results.Add(result);
            }
            token.ThrowIfCancellationRequested();
            Directory.Move(done, destination);
            output.WriteLine(new JsonObject
            {
                ["directory"] = destination, ["name"] = info.Name, ["version"] = info.Version,
                ["assets"] = packs ? "packs" : "embedded", ["targets"] = results, ["elapsedMs"] = timer.ElapsedMilliseconds
            }.ToJsonString());
            return 0;
        }
        finally
        {
            Directory.Delete(stage, recursive: true);
        }
    }

    private string[] PublishArguments(string project, string rid, string output, bool singleFile, string[] properties) =>
        ["publish", project, "-c", "Release", "-r", rid, "--self-contained", "true", "-o", output, "--nologo", "-v:q",
         $"-p:PublishSingleFile={(singleFile ? "true" : "false")}", "-p:DebugType=None", $"-p:MantisRoot={_root}", .. properties];

    private static void Publish(string[] arguments, string rid, CancellationToken token)
    {
        var (status, result, messages) = Hosts.Launch(arguments, token: token);
        if (status != 0) throw new IOException($"Publishing {rid} failed ({status}). {messages} {result}".Trim());
    }

    // Windows and Linux: one folder with the game's executable, wgpu-native, native libraries, notices and packs.
    private string Plain(string rid, string folder, string publish, string project, string[] properties, ShipInfo info,
        string? packs, Notices notices, CancellationToken token)
    {
        Publish(PublishArguments(project, rid, publish, singleFile: true, properties), rid, token);
        bool windows = rid.StartsWith("win", StringComparison.Ordinal);
        string host = Path.Combine(publish, Executable + (windows ? ".exe" : ""));
        if (!File.Exists(host)) throw new IOException($"Publishing {rid} produced no executable.");
        string entry = Path.Combine(publish, info.FileName + (windows ? ".exe" : ""));
        if (host != entry) File.Move(host, entry);
        if (packs != null) CopyDirectory(packs, Path.Combine(publish, AssetPacks.Folder));
        notices.Write(publish);
        Directory.Move(publish, folder);
        return Path.Combine(folder, Path.GetFileName(entry));
    }

    // Xbox app on PC: the Windows folder as game/, with its configuration and logos, and the script that packs it.
    private string XboxPc(XboxPackage xbox, string folder, string publish, string project, string[] properties, ShipInfo info,
        string? packs, Notices notices, CancellationToken token)
    {
        Directory.CreateDirectory(folder);
        string entry = Plain("win-x64", Path.Combine(folder, XboxPackage.Folder), publish, project, properties, info, packs, notices, token);
        xbox.Write(folder, Path.GetFileName(entry));
        return entry;
    }

    // macOS: Name.app with Info.plist, an icon and the packs in Contents/Resources. The universal app keeps
    // each architecture in Contents/MacOS/arm64 and x64 behind one executable with both slices.
    private string MacApp(string target, string folder, string publish, string project, string[] properties, ShipInfo info,
        string? packs, Notices notices, CancellationToken token)
    {
        string app = Path.Combine(folder, info.FileName + ".app");
        string contents = Path.Combine(app, "Contents");
        string macos = Path.Combine(contents, "MacOS"), resources = Path.Combine(contents, "Resources");
        Directory.CreateDirectory(resources);
        string executable = Path.Combine(macos, info.FileName);
        if (target == "osx")
        {
            var slices = new List<string>();
            foreach (string arch in (string[])["arm64", "x64"])
            {
                string rid = "osx-" + arch, output = Path.Combine(publish, arch);
                Publish(PublishArguments(project, rid, output, singleFile: false,
                    [.. properties, $"-p:MantisLauncher={arch}/{Executable}.dll"]), rid, token);
                string launcher = Path.Combine(output, Executable + ".launcher");
                if (!File.Exists(launcher)) throw new IOException($"Publishing {rid} produced no launcher.");
                slices.Add(launcher);
            }
            Directory.CreateDirectory(macos);
            MachO.WriteUniversal(slices, executable);
            foreach (string arch in (string[])["arm64", "x64"])
            {
                string output = Path.Combine(publish, arch);
                File.Delete(Path.Combine(output, Executable + ".launcher"));
                File.Delete(Path.Combine(output, Executable));
                MoveLicenses(output, resources);
                Directory.Move(output, Path.Combine(macos, arch));
            }
        }
        else
        {
            Publish(PublishArguments(project, target, publish, singleFile: true, properties), target, token);
            string host = Path.Combine(publish, Executable);
            if (!File.Exists(host)) throw new IOException($"Publishing {target} produced no executable.");
            MoveLicenses(publish, resources);
            Directory.Move(publish, macos);
            if (Path.Combine(macos, Executable) != executable) File.Move(Path.Combine(macos, Executable), executable);
        }
        string? icon = info.Icon == null ? null : info.FileName + ".icns";
        if (icon != null) Icns.Write(info.Icon!, Path.Combine(resources, icon));
        if (packs != null) CopyDirectory(packs, Path.Combine(resources, AssetPacks.Folder));
        notices.Write(resources);
        File.WriteAllText(Path.Combine(contents, "Info.plist"), info.InfoPlist(icon));
        File.WriteAllText(Path.Combine(contents, "PkgInfo"), "APPL????");
        File.WriteAllText(Path.Combine(folder, "entitlements.plist"), ShipInfo.Entitlements);
        return app;
    }

    // Notices are not code. Keeping them out of Contents/MacOS lets codesign seal the bundle.
    private static void MoveLicenses(string publish, string resources)
    {
        string licenses = Path.Combine(publish, "licenses");
        if (!Directory.Exists(licenses)) return;
        string target = Path.Combine(resources, "licenses");
        if (Directory.Exists(target)) Directory.Delete(licenses, true);
        else Directory.Move(licenses, target);
    }

    private static void CopyDirectory(string source, string target)
    {
        Directory.CreateDirectory(target);
        foreach (string file in Directory.GetFiles(source))
            File.Copy(file, Path.Combine(target, Path.GetFileName(file)));
    }

    // A game's own script signs, notarizes or packages each target. It receives the target in the environment.
    private void RunSignHook(ShipInfo info, string target, string folder, string entry, CancellationToken token)
    {
        if (info.SignHook == null) return;
        string hook = Path.GetFullPath(Path.Combine(_path, info.SignHook));
        if (!File.Exists(hook)) throw new ArgumentException($"MantisSignHook '{info.SignHook}' does not exist.");
        var start = new ProcessStartInfo(hook) { WorkingDirectory = _path, UseShellExecute = false, RedirectStandardOutput = true, RedirectStandardError = true };
        start.Environment["MANTIS_EXPORT_TARGET"] = target;
        start.Environment["MANTIS_EXPORT_DIR"] = folder;
        start.Environment["MANTIS_EXPORT_ENTRY"] = entry;
        start.Environment["MANTIS_EXPORT_NAME"] = info.Name;
        start.Environment["MANTIS_EXPORT_VERSION"] = info.Version;
        start.Environment["MANTIS_EXPORT_BUNDLE_ID"] = info.BundleId;
        using var process = Process.Start(start) ?? throw new IOException($"Could not start {hook}.");
        var stdout = process.StandardOutput.ReadToEndAsync(token);
        var stderr = process.StandardError.ReadToEndAsync(token);
        process.WaitForExitAsync(token).GetAwaiter().GetResult();
        if (process.ExitCode != 0)
            throw new IOException($"Sign hook failed for {target} ({process.ExitCode}). {stderr.Result} {stdout.Result}".Trim());
    }

    // Archives carry Unix modes explicitly, so an export made on any machine runs after unpacking.
    private static string Archive(string target, string folder, ShipInfo info, string output)
    {
        string stem = $"{info.Slug}-{info.Version}-{target}";
        var files = Directory.GetFiles(folder, "*", SearchOption.AllDirectories)
            .Select(f => Path.GetRelativePath(folder, f).Replace('\\', '/'))
            .Where(f => f != "entitlements.plist").Order(StringComparer.Ordinal).ToArray();
        // Mac archives hold the .app. Others hold a folder named after the game.
        string Name(string file) => target.StartsWith("osx", StringComparison.Ordinal) ? file : $"{info.FileName}/{file}";
        bool Executable(string file) => !target.StartsWith("win", StringComparison.Ordinal) && IsExecutable(Path.Combine(folder, file));
        if (target.StartsWith("linux", StringComparison.Ordinal))
        {
            string path = Path.Combine(output, stem + ".tar.gz");
            using var stream = File.Create(path);
            using var gzip = new GZipStream(stream, CompressionLevel.Optimal);
            using var tar = new TarWriter(gzip, TarEntryFormat.Pax);
            foreach (string file in files)
            {
                var entry = new PaxTarEntry(TarEntryType.RegularFile, Name(file))
                {
                    Mode = Executable(file) ? (UnixFileMode)0b111_101_101 : (UnixFileMode)0b110_100_100,
                    DataStream = File.OpenRead(Path.Combine(folder, file))
                };
                tar.WriteEntry(entry);
                entry.DataStream.Dispose();
            }
            return path;
        }
        string zip = Path.Combine(output, stem + ".zip");
        using (var archive = ZipFile.Open(zip, ZipArchiveMode.Create))
            foreach (string file in files)
            {
                var entry = archive.CreateEntryFromFile(Path.Combine(folder, file), Name(file), CompressionLevel.Optimal);
                // Unix mode in the high half; macOS Archive Utility and unzip restore it.
                entry.ExternalAttributes = (int)((0x8000u | (Executable(file) ? 0b111_101_101u : 0b110_100_100u)) << 16);
            }
        return zip;
    }

    // Mach-O, ELF and PE executables and dynamic libraries. Managed assemblies need no execute bit.
    private static bool IsExecutable(string file)
    {
        Span<byte> head = stackalloc byte[4];
        using var stream = File.OpenRead(file);
        if (stream.Read(head) < 4) return false;
        uint magic = BitConverter.ToUInt32(head);
        if (magic is 0xfeedfacf or 0xbebafeca) return true; // Mach-O 64 and fat
        if (head.SequenceEqual((byte[])[0x7f, (byte)'E', (byte)'L', (byte)'F'])) return true;
        return false;
    }

    /// <summary>
    /// Shipping details from Game.csproj, or a game-owned host's project file: Product, Version, MantisBundleId,
    /// MantisIcon and MantisSignHook.
    /// </summary>
    internal sealed record ShipInfo(string Name, string Version, string BundleId, string? Icon, string? SignHook)
    {
        public string FileName => string.Concat(Name.Where(c => char.IsLetterOrDigit(c) || c is ' ' or '-' or '_' or '.')).Trim() is { Length: > 0 } n ? n : "Game";
        public string Slug => string.Join('-', FileName.ToLowerInvariant().Split(' ', StringSplitOptions.RemoveEmptyEntries));

        public static ShipInfo Read(string project, string? file = null)
        {
            var doc = XDocument.Load(file ?? Path.Combine(project, "Game.csproj"));
            string? Property(string name) => doc.Descendants(name).Select(e => e.Value.Trim()).LastOrDefault(v => v.Length > 0);
            string name = Property("Product") ?? Path.GetFileName(Path.TrimEndingDirectorySeparator(project));
            if (name.Length > 80 || name.Any(char.IsControl)) throw new ArgumentException("Product needs 1 to 80 printable characters.");
            string version = Property("Version") ?? "1.0.0";
            string numeric = version.Split('-', '+')[0];
            if (!System.Version.TryParse(numeric.Contains('.') ? numeric : numeric + ".0", out _))
                throw new ArgumentException($"Version '{version}' needs the form 1.2.3.");
            string slug = string.Concat(name.ToLowerInvariant().Where(char.IsAsciiLetterOrDigit));
            string bundle = Property("MantisBundleId") ?? $"com.example.{(slug.Length > 0 ? slug : "game")}";
            if (!bundle.All(c => char.IsAsciiLetterOrDigit(c) || c is '.' or '-'))
                throw new ArgumentException("MantisBundleId may only use letters, digits, '.' and '-'.");
            string? icon = Property("MantisIcon") is { } path ? Path.GetFullPath(Path.Combine(project, path)) : null;
            if (icon != null && !File.Exists(icon)) throw new ArgumentException($"MantisIcon '{icon}' does not exist.");
            return new(name, version, bundle, icon, Property("MantisSignHook"));
        }

        public string InfoPlist(string? icon)
        {
            string short_ = Version.Split('-', '+')[0];
            var keys = new List<(string, string)>
            {
                ("CFBundleDevelopmentRegion", "en"), ("CFBundleDisplayName", Name), ("CFBundleExecutable", FileName),
                ("CFBundleIdentifier", BundleId), ("CFBundleInfoDictionaryVersion", "6.0"), ("CFBundleName", Name),
                ("CFBundlePackageType", "APPL"), ("CFBundleShortVersionString", short_), ("CFBundleVersion", short_),
                ("LSApplicationCategoryType", "public.app-category.games"), ("LSMinimumSystemVersion", "14.0")
            };
            if (icon != null) keys.Add(("CFBundleIconFile", icon));
            var text = new StringBuilder("""
                <?xml version="1.0" encoding="UTF-8"?>
                <!DOCTYPE plist PUBLIC "-//Apple//DTD PLIST 1.0//EN" "http://www.apple.com/DTDs/PropertyList-1.0.dtd">
                <plist version="1.0">
                <dict>

                """);
            foreach (var (key, value) in keys.OrderBy(k => k.Item1, StringComparer.Ordinal))
                text.Append($"  <key>{key}</key>\n  <string>{SecurityElement.Escape(value)}</string>\n");
            text.Append("  <key>NSHighResolutionCapable</key>\n  <true/>\n</dict>\n</plist>\n");
            return text.ToString();
        }

        // The hardened runtime blocks the JIT unless these are granted. Pass this file to codesign --entitlements.
        public const string Entitlements = """
            <?xml version="1.0" encoding="UTF-8"?>
            <!DOCTYPE plist PUBLIC "-//Apple//DTD PLIST 1.0//EN" "http://www.apple.com/DTDs/PropertyList-1.0.dtd">
            <plist version="1.0">
            <dict>
              <key>com.apple.security.cs.allow-jit</key>
              <true/>
              <key>com.apple.security.cs.allow-unsigned-executable-memory</key>
              <true/>
              <key>com.apple.security.cs.disable-library-validation</key>
              <true/>
            </dict>
            </plist>

            """;
    }
}

/// <summary>Join thin Mach-O executables into one universal (fat) file, as lipo -create does.</summary>
internal static class MachO
{
    private const int Align = 14; // 16 KiB, the arm64 page size

    public static void WriteUniversal(IReadOnlyList<string> slices, string output)
    {
        var parts = slices.Select(File.ReadAllBytes).ToArray();
        var header = new List<byte>();
        void Big(uint value) { Span<byte> b = stackalloc byte[4]; System.Buffers.Binary.BinaryPrimitives.WriteUInt32BigEndian(b, value); header.AddRange(b.ToArray()); }
        Big(0xcafebabe);
        Big((uint)parts.Length);
        long offset = 1 << Align;
        var offsets = new long[parts.Length];
        for (int i = 0; i < parts.Length; i++)
        {
            var part = parts[i];
            if (part.Length < 32 || BitConverter.ToUInt32(part) != 0xfeedfacf)
                throw new IOException($"'{slices[i]}' is not a 64-bit Mach-O executable.");
            offsets[i] = offset;
            Big(BitConverter.ToUInt32(part, 4));  // cputype
            Big(BitConverter.ToUInt32(part, 8));  // cpusubtype
            Big((uint)offset);
            Big((uint)part.Length);
            Big(Align);
            offset = (offset + part.Length + (1 << Align) - 1) & ~((1L << Align) - 1);
        }
        using var stream = File.Create(output);
        stream.Write(header.ToArray());
        for (int i = 0; i < parts.Length; i++)
        {
            stream.Position = offsets[i];
            stream.Write(parts[i]);
        }
        if (!OperatingSystem.IsWindows())
            File.SetUnixFileMode(output, (UnixFileMode)0b111_101_101);
    }
}

/// <summary>Wrap one square PNG in an .icns file. macOS scales it for smaller sizes.</summary>
internal static class Icns
{
    public static void Write(string source, string output)
    {
        if (source.EndsWith(".icns", StringComparison.OrdinalIgnoreCase))
        {
            File.Copy(source, output);
            return;
        }
        byte[] png = File.ReadAllBytes(source);
        if (png.Length < 24 || !png.AsSpan(0, 8).SequenceEqual(new byte[] { 0x89, 0x50, 0x4e, 0x47, 0x0d, 0x0a, 0x1a, 0x0a }))
            throw new ArgumentException("MantisIcon must be a PNG or an .icns file.");
        int width = System.Buffers.Binary.BinaryPrimitives.ReadInt32BigEndian(png.AsSpan(16));
        int height = System.Buffers.Binary.BinaryPrimitives.ReadInt32BigEndian(png.AsSpan(20));
        string type = (width, height) switch
        {
            (1024, 1024) => "ic10", (512, 512) => "ic09", (256, 256) => "ic08", (128, 128) => "ic07",
            _ => throw new ArgumentException("MantisIcon must be a square PNG of 128, 256, 512 or 1024 pixels. 1024 is best.")
        };
        using var stream = File.Create(output);
        void Write(string tag, int length)
        {
            stream.Write(Encoding.ASCII.GetBytes(tag));
            Span<byte> b = stackalloc byte[4];
            System.Buffers.Binary.BinaryPrimitives.WriteInt32BigEndian(b, length);
            stream.Write(b);
        }
        Write("icns", 8 + 8 + png.Length);
        Write(type, 8 + png.Length);
        stream.Write(png);
    }
}
