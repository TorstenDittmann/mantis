using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Security.Cryptography;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using System.Xml.Linq;

namespace Mantis.Tools;

/// <summary>A check that refuses its input, reported with exit code 2.</summary>
public sealed class ReleaseError(string message) : Exception(message);

/// <summary>A failed build or comparison, reported with its own exit code. Its message, if any, goes to standard error.</summary>
public sealed class ToolExit(string? message, int code = 1) : Exception(message)
{
    public int Code => code;
}

public static partial class Release
{
    public static string Root { get; } = Path.GetFullPath(Path.Combine(Path.GetDirectoryName(Here())!, "..", ".."));
    public static string CliProject => Path.Combine(Root, "src", "Mantis.Cli", "Mantis.Cli.csproj");

    [GeneratedRegex(@"^(?:0|[1-9][0-9]*)\.(?:0|[1-9][0-9]*)\.(?:0|[1-9][0-9]*)(?:-(?:beta|rc)\.(?:0|[1-9][0-9]*))?\z")]
    public static partial Regex Version { get; }

    public static string Sha(ReadOnlySpan<byte> data) => Convert.ToHexStringLower(SHA256.HashData(data));

    public static readonly JsonSerializerOptions Indented = new() { WriteIndented = true, Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };
    public static readonly JsonSerializerOptions Compact = new() { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

    /// <summary>A copy with every object's keys in ordinal order, like Python's sort_keys.</summary>
    public static JsonNode? Sorted(JsonNode? node) => node switch
    {
        JsonObject o => new JsonObject(o.OrderBy(p => p.Key, StringComparer.Ordinal).Select(p => KeyValuePair.Create(p.Key, Sorted(p.Value)))),
        JsonArray a => new JsonArray([.. a.Select(Sorted)]),
        null => null,
        _ => node.DeepClone(),
    };

    /// <summary>The expected release tag for the single SDK version in a project, optionally checked against a proposal.</summary>
    public static string Tag(string project, string? proposed = null)
    {
        var versions = XDocument.Load(project).Root!.Elements("PropertyGroup").Elements("Version").ToList();
        if (versions.Count != 1 || !Version.IsMatch(versions[0].Value))
            throw new ReleaseError("Expected one SDK version of the form X.Y.Z, X.Y.Z-beta.N or X.Y.Z-rc.N.");
        var expected = "v" + versions[0].Value;
        if (proposed is not null && proposed != expected)
            throw new ReleaseError($"Tag must match the SDK version exactly. Expected {expected}.");
        return expected;
    }

    /// <summary>A file's bytes at a Git revision.</summary>
    public static byte[] GitShow(string revision, string path)
    {
        var start = new ProcessStartInfo("git", ["show", $"{revision}:{path}"]) { WorkingDirectory = Root, RedirectStandardOutput = true };
        using var process = Process.Start(start)!;
        using var output = new MemoryStream();
        process.StandardOutput.BaseStream.CopyTo(output);
        process.WaitForExit();
        if (process.ExitCode != 0)
            throw new ToolExit($"git show {revision}:{path} failed");
        return output.ToArray();
    }

    /// <summary>
    /// The commands in the kit's bin folder. They start the unpacked tool in lib, so mise and other installers that put a
    /// release's bin folder on the PATH need no further step. The dotnet on the PATH runs it, wherever that is installed.
    /// </summary>
    public static readonly IReadOnlyDictionary<string, string> Launchers = new Dictionary<string, string>
    {
        ["bin/mantis"] = """
            #!/bin/sh
            self=$0
            while [ -h "$self" ]; do
                link=$(readlink "$self")
                case "$link" in /*) self=$link ;; *) self=$(dirname "$self")/$link ;; esac
            done
            exec dotnet "$(dirname "$self")/../lib/mantis.dll" "$@"

            """.ReplaceLineEndings("\n"),
        ["bin/mantis.cmd"] = "@dotnet \"%~dp0..\\lib\\mantis.dll\" %*\r\n",
    };

    /// <summary>The files of the packed tool as they belong in the kit's lib folder.</summary>
    public static IEnumerable<(string Name, byte[] Data)> Unpacked(byte[] package)
    {
        var zip = new Zip(package);
        return zip.Entries.Select(entry => (Entry: entry, Match: Regex.Match(entry.Name, @"^tools/[^/]+/any/(.+)\z")))
            .Where(file => file.Match.Success && file.Entry.Name[^1] != '/' && file.Match.Groups[1].Value != "DotnetToolSettings.xml")
            .Select(file => ("lib/" + Uri.UnescapeDataString(file.Match.Groups[1].Value), zip.Read(file.Entry)));
    }

    /// <summary>
    /// Package a verified, unsigned Mantis SDK with instructions from its source revision. Returns the checksum line.
    /// source reads a file at the rebuilt revision; it defaults to git show.
    /// </summary>
    public static string BetaKit(string rebuild, string destination, string? tag = null, string? commit = null,
        Func<string, string, byte[]>? source = null)
    {
        source ??= GitShow;
        var report = JsonNode.Parse(File.ReadAllBytes(Path.Combine(rebuild, "report.json")))!;
        var revision = (string)report["commit"]!;
        var version = (string)report["notices"]!["version"]!;
        if (!Regex.IsMatch(revision, @"^[0-9a-f]{40}\z") || !Version.IsMatch(version))
            throw new ReleaseError("Expected an SDK rebuild from a Git commit.");
        if (tag is not null && tag != "v" + version)
            throw new ReleaseError("The built package version does not match the release tag.");
        if (commit is not null && commit != revision)
            throw new ReleaseError("The rebuild comes from a different commit.");
        var package = $"Mantis.Cli.Local.{version}.nupkg";
        var release = report["release"]!;
        var data = File.ReadAllBytes(Path.Combine(rebuild, "release", package));
        if ((string?)release["file"] != package || (string?)release["sha256"] != Sha(data)
            || (string?)report["notices"]!["license"] != "MIT" || !(Truthy(report["identical"]) || Truthy(report["timestampOnly"]))
            || !File.ReadAllBytes(Path.Combine(rebuild, "release", "SHA256SUMS")).SequenceEqual(Encoding.UTF8.GetBytes($"{Sha(data)}  {package}\n")))
            throw new ReleaseError("The distribution package does not match the verified rebuild.");

        byte[] Source(string path) => source(revision, path);
        var build = Sorted(new JsonObject
        {
            ["commit"] = revision, ["sdk"] = report["sdk"]!.DeepClone(), ["notices"] = report["notices"]!.DeepClone(),
            ["package"] = release.DeepClone(),
        })!;
        var files = new SortedDictionary<string, byte[]>(StringComparer.Ordinal)
        {
            ["packages/" + package] = data, ["LICENSE"] = Source("LICENSE"), ["global.json"] = Source("global.json"),
            ["README.md"] = Source("docs/beta-start.md"), ["beta-compatibility.md"] = Source("docs/beta-compatibility.md"),
            ["beta-feedback.md"] = Source("docs/beta-feedback.md"),
            ["build.json"] = Encoding.UTF8.GetBytes(build.ToJsonString(Indented) + "\n"),
        };
        foreach (var (file, bytes) in Unpacked(data))
            files.Add(file, bytes);
        foreach (var (file, text) in Launchers)
            files[file] = Encoding.UTF8.GetBytes(text);
        if (!files.ContainsKey("lib/mantis.dll"))
            throw new ReleaseError("The distribution package holds no mantis.dll for the kit's bin folder.");
        var pin = new Regex(@"--version " + Regex.Escape(version) + @"(?=\s|$)", RegexOptions.Multiline);
        string readme = Encoding.UTF8.GetString(files["README.md"]), compatibility = Encoding.UTF8.GetString(files["beta-compatibility.md"]);
        if (!pin.IsMatch(readme) || !pin.IsMatch(compatibility) || !readme.Contains($"Mantis-{version}.zip.sha256"))
            throw new ReleaseError("The install instructions do not reference this package version.");
        files["SHA256SUMS"] = Encoding.UTF8.GetBytes(string.Concat(files.Select(f => $"{Sha(f.Value)}  {f.Key}\n")));
        Directory.CreateDirectory(destination);
        var name = "Mantis-" + version;
        var path = Path.Combine(destination, name + ".zip");
        var checksum = path + ".sha256";
        if (File.Exists(checksum))
            throw new IOException($"{checksum} already exists");
        // A .nupkg is itself compressed. Store it, and give each member a fixed date and mode.
        var archive = Zip.Write(files.Select(f => (name + "/" + f.Key, f.Value)), externalAttributes: 0x81A4u << 16,
            deflate: file => !file.EndsWith(".nupkg", StringComparison.Ordinal),
            attributes: file => (file == name + "/bin/mantis" ? 0x81EDu : 0x81A4u) << 16);
        using (var stream = new FileStream(path, FileMode.CreateNew))
            stream.Write(archive);
        var bundle = Zip.Open(path);
        if (files.Any(f => !bundle.Read(name + "/" + f.Key).SequenceEqual(f.Value)))
            throw new ReleaseError("SDK archive verification failed.");
        var line = $"{Sha(File.ReadAllBytes(path))}  {Path.GetFileName(path)}";
        File.WriteAllText(checksum, line + "\n");
        return line;
    }

    /// <summary>Python truthiness for a JSON value: null, false, 0, "" and empty containers are false.</summary>
    public static bool Truthy(JsonNode? node) => node switch
    {
        null => false,
        JsonArray a => a.Count > 0,
        JsonObject o => o.Count > 0,
        JsonValue v when v.TryGetValue<bool>(out var b) => b,
        JsonValue v when v.TryGetValue<string>(out var s) => s.Length > 0,
        JsonValue v when v.GetValueKind() == JsonValueKind.True => true,
        JsonValue v when v.GetValueKind() == JsonValueKind.False => false,
        JsonValue v when v.GetValueKind() == JsonValueKind.String => ((string)v!).Length > 0,
        JsonValue v when v.GetValueKind() == JsonValueKind.Number => v.ToJsonString().Trim('-', '0', '.').Length > 0,
        _ => true,
    };

    private static string Here([CallerFilePath] string path = "") => path;
}
