using System.Collections;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Xml;
using System.Xml.Linq;

namespace Mantis.Cli;

/// <summary>
/// Records what a successful host build read and wrote, so that the next command can skip MSBuild when nothing
/// changed. An evaluation of the engine and game projects takes seconds even when it compiles nothing.
/// Anything this class cannot account for, such as a custom target or a path outside the game, gets a normal build.
/// </summary>
internal sealed class BuildStamp
{
    private const int MaxFiles = 20_000;

    // These change between shells and commands. No build reads them.
    private static readonly HashSet<string> Volatile = new(StringComparer.OrdinalIgnoreCase)
        { "_", "PWD", "OLDPWD", "SHLVL", "COLUMNS", "LINES", "TERM", "TERM_SESSION_ID", "WINDOWID", "TRACEPARENT" };

    // Files that MSBuild, NuGet and the SDK look for in the folders above a project.
    private static readonly string[] Ambient =
        ["Directory.Build.props", "Directory.Build.targets", "Directory.Build.rsp", "Directory.Packages.props",
         "MSBuild.rsp", "global.json", "nuget.config", "NuGet.config", "NuGet.Config", ".editorconfig", ".globalconfig"];

    private static readonly HashSet<string> Known = new(StringComparer.OrdinalIgnoreCase)
        { "MantisRoot", "MANTIS_ROOT", "MantisAssetPacks", "DefineConstants", "NoWarn", "Configuration", "TargetFramework", "OS" };

    private sealed record Record(string Inputs, string Restore, string Restored, string Outputs);

    private readonly string _file, _host, _game, _root;
    private readonly string _inputs, _restore;

    /// <summary>The build would change nothing, because its inputs and outputs are as the last one left them.</summary>
    public bool Current { get; }

    /// <summary>No project file changed since the last restore.</summary>
    public bool Restored { get; }

    private BuildStamp(string game, string host, string root, string inputs, string restore)
    {
        (_game, _host, _root, _inputs, _restore) = (game, host, root, inputs, restore);
        _file = Path.Combine(host, "build.json");
        Record? last = null;
        try { last = JsonSerializer.Deserialize<Record>(File.ReadAllBytes(_file)); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException) { }
        if (last == null) return;
        Restored = last.Restore == restore && last.Restored == RestoredFiles();
        Current = Restored && last.Inputs == inputs && last.Outputs == Outputs();
    }

    /// <summary>Fingerprint the inputs before a build. Null when this project needs MSBuild to decide.</summary>
    public static BuildStamp? Read(string game, string host, string root)
    {
        try
        {
            var files = new List<FileInfo>();
            var projects = new List<FileInfo>();
            foreach (string folder in Ancestors(host).Concat(Ancestors(Path.Combine(root, "src"))).Distinct(StringComparer.Ordinal))
                foreach (string name in Ambient)
                    if (new FileInfo(Path.Combine(folder, name)) is { Exists: true } file) projects.Add(file);
            // The SDK muxer reads global.json from the working directory.
            foreach (string folder in Ancestors(Directory.GetCurrentDirectory()))
                if (new FileInfo(Path.Combine(folder, "global.json")) is { Exists: true } file) projects.Add(file);
            foreach (string name in new[] { "Game.csproj", "Mantis.local.props" })
                if (new FileInfo(Path.Combine(game, name)) is { Exists: true } file) projects.Add(file);
            if (!projects.Where(f => f.Extension is ".csproj" or ".props" or ".targets").All(f => Understood(f.FullName))) return null;

            // Captures and notes in a game folder are no part of its build.
            if (!Collect(new(game), files, generated: true, "artifacts")) return null;
            files.RemoveAll(f => f.Extension == ".md");
            foreach (string name in new[] { "VERSION", "REVISION" })
                if (new FileInfo(Path.Combine(root, name)) is { Exists: true } metadata) files.Add(metadata);
            foreach (var file in new DirectoryInfo(host).EnumerateFiles())
                if (file.Name != "build.json") files.Add(file);
            foreach (var project in new DirectoryInfo(Path.Combine(root, "src")).EnumerateDirectories())
                if (!Collect(project, files, generated: true)) return null;
            projects.AddRange(files.Where(f => f.Extension is ".csproj" or ".props" or ".targets" or ".config" or ".rsp" ||
                f.Name is "global.json" or "packages.lock.json"));

            var common = new StringBuilder();
            common.AppendLine(typeof(BuildStamp).Module.ModuleVersionId.ToString()).AppendLine(root);
            foreach (var (key, value) in Environment.GetEnvironmentVariables().Cast<DictionaryEntry>()
                .Select(e => ((string)e.Key, (string?)e.Value)).Where(e => !Volatile.Contains(e.Item1)).OrderBy(e => e.Item1, StringComparer.Ordinal))
                common.Append(key).Append('=').AppendLine(value);
            if (!Toolchain(common)) return null;
            string restore = Hash(common + List(projects));
            // The SDK writes the commit into each assembly, and the assembly's identity is the build ID.
            return new(game, host, root, Hash(restore + Commit(game) + Commit(root) + List(files)), restore);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or XmlException)
        {
            return null;
        }
    }

    /// <summary>Forget the last build. An interrupted or failed build must never look current.</summary>
    public static void Clear(string host) => File.Delete(Path.Combine(host, "build.json"));

    /// <summary>Call after a build succeeds. Inputs keep the state from before the build, so an edit during it counts.</summary>
    public void Write() =>
        File.WriteAllBytes(_file, JsonSerializer.SerializeToUtf8Bytes(new Record(_inputs, _restore, RestoredFiles(), Outputs())));

    private string Outputs()
    {
        var files = new List<FileInfo>();
        var bin = new DirectoryInfo(Path.Combine(_host, "bin", "Release"));
        return bin.Exists && Collect(bin, files, generated: false) ? Hash(List(files)) : "";
    }

    private string RestoredFiles()
    {
        var files = new List<FileInfo>();
        foreach (string folder in new[] { _game, _host }.Concat(Directory.GetDirectories(Path.Combine(_root, "src"))))
            if (new DirectoryInfo(Path.Combine(folder, "obj")) is { Exists: true } obj)
                files.AddRange(obj.EnumerateFiles().Where(f => f.Name == "project.assets.json" || f.Name.Contains(".nuget.g.", StringComparison.Ordinal)));
        return Hash(List(files));
    }

    // Skips the generated folders of a project and Git's own. A link could lead anywhere, so it needs a normal build.
    private static bool Collect(DirectoryInfo folder, List<FileInfo> files, bool generated, string? except = null)
    {
        foreach (var entry in folder.EnumerateFileSystemInfos())
        {
            if ((entry.Attributes & FileAttributes.ReparsePoint) != 0) return false;
            if (entry is FileInfo file)
            {
                files.Add(file);
                if (files.Count > MaxFiles) return false;
            }
            else if (entry.Name != ".git" && entry.Name != except && !(generated && entry.Name is "bin" or "obj") &&
                !Collect((DirectoryInfo)entry, files, generated: false)) return false;
        }
        return true;
    }

    private static string List(List<FileInfo> files)
    {
        var text = new StringBuilder();
        foreach (var file in files.DistinctBy(f => f.FullName).OrderBy(f => f.FullName, StringComparer.Ordinal))
            text.Append(file.FullName).Append('|').Append(file.Length).Append('|').Append(file.LastWriteTimeUtc.Ticks).Append('\n');
        return text.ToString();
    }

    // Only plain projects whose files all sit in the game or the engine. The generated Game.csproj is one.
    internal static bool Understood(string path)
    {
        var document = XDocument.Load(path);
        foreach (var element in document.Descendants())
        {
            string name = element.Name.LocalName;
            if (name is "Target" or "UsingTask" or "ImportGroup" or "Sdk" or "Choose") return false;
            if (name == "Import" && element.Attribute("Project")?.Value != "Mantis.local.props") return false;
            // The build passes MantisRoot, so a project's own fallback for it is never used.
            if (name == "MantisRoot") continue;
            foreach (var attribute in element.Attributes())
                if (!Local(attribute.Value, attribute.Name.LocalName == "Condition")) return false;
            if (!element.HasElements && !Local(element.Value, false)) return false;
        }
        return true;
    }

    private static bool Local(string text, bool condition)
    {
        if (text.Contains("..", StringComparison.Ordinal) || text.Contains("$([", StringComparison.Ordinal)) return false;
        for (int at = 0; (at = text.IndexOf("$(", at, StringComparison.Ordinal)) >= 0; at += 2)
        {
            int end = text.IndexOf(')', at);
            if (end < 0 || !Known.Contains(text[(at + 2)..end])) return false;
        }
        return condition || text.Split(';', StringSplitOptions.TrimEntries).All(part =>
            !Path.IsPathRooted(part) && !(part.Length > 1 && part[1] == ':'));
    }

    private static IEnumerable<string> Ancestors(string path)
    {
        for (DirectoryInfo? folder = new(path); folder != null; folder = folder.Parent) yield return folder.FullName;
    }

    // Installing or removing an SDK can change the one a build selects.
    private static bool Toolchain(StringBuilder text)
    {
        string name = OperatingSystem.IsWindows() ? "dotnet.exe" : "dotnet";
        string? found = (Environment.GetEnvironmentVariable("PATH") ?? "").Split(Path.PathSeparator)
            .Where(p => p.Length > 0).Select(p => Path.Combine(p, name)).FirstOrDefault(File.Exists);
        if (found == null) return false;
        found = File.ResolveLinkTarget(found, returnFinalTarget: true)?.FullName ?? found;
        text.AppendLine(found);
        foreach (string kind in new[] { "sdk", "sdk-manifests", "packs", Path.Combine("shared", "Microsoft.NETCore.App") })
            if (new DirectoryInfo(Path.Combine(Path.GetDirectoryName(found)!, kind)) is { Exists: true } folder)
                foreach (var version in folder.EnumerateDirectories().OrderBy(d => d.Name, StringComparer.Ordinal))
                    text.Append(kind).Append('/').Append(version.Name).Append('|').Append(version.LastWriteTimeUtc.Ticks).Append('\n');
        string settings = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".nuget", "NuGet", "NuGet.Config");
        if (File.Exists(settings)) text.Append(File.ReadAllText(settings));
        return true;
    }

    private static string Commit(string path)
    {
        foreach (string folder in Ancestors(path))
        {
            string git = Path.Combine(folder, ".git");
            if (File.Exists(git)) // A worktree or submodule names its real folder.
                git = Path.GetFullPath(Path.Combine(folder, File.ReadAllText(git).Replace("gitdir:", "", StringComparison.Ordinal).Trim()));
            else if (!Directory.Exists(git)) continue;
            string head = File.ReadAllText(Path.Combine(git, "HEAD")).Trim();
            if (!head.StartsWith("ref: ", StringComparison.Ordinal)) return head;
            string common = Path.Combine(git, "commondir");
            string store = File.Exists(common) ? Path.GetFullPath(Path.Combine(git, File.ReadAllText(common).Trim())) : git;
            string loose = Path.Combine(store, head[5..]), packed = Path.Combine(store, "packed-refs");
            return head + (File.Exists(loose) ? File.ReadAllText(loose) : File.Exists(packed) ? File.ReadAllText(packed) : "");
        }
        return "";
    }

    private static string Hash(string text) => Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(text)));
}
