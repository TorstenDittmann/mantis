using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

namespace Mantis.TestSupport;

/// <summary>
/// A scratch folder outside the checkout that runs the mantis CLI with a clean environment: either the Release
/// build of this checkout or a local Mantis.Cli.Local tool package installed from its own feed.
/// </summary>
public sealed class Workbench
{
    private static readonly HashSet<string> Hidden = ["MANTIS_ROOT", "MANTISROOT", "DISPLAY", "WAYLAND_DISPLAY", "PWD", "OLDPWD"];

    public Workbench(string folder, IEnumerable<string>? hide = null)
    {
        Folder = folder;
        var hidden = new HashSet<string>(Hidden.Concat(hide ?? []));
        Unset = System.Environment.GetEnvironmentVariables().Keys.Cast<string>().Where(k => hidden.Contains(k.ToUpperInvariant())).ToList();
        File.Copy(Path.Combine(Repo.Root, "global.json"), Path.Combine(folder, "global.json"));
    }

    public string Folder { get; }

    /// <summary>Variables removed from the inherited environment.</summary>
    public List<string> Unset { get; }

    /// <summary>Variables set for every command.</summary>
    public Dictionary<string, string> Environment { get; } = new()
    {
        ["DOTNET_NOLOGO"] = "1", ["DOTNET_CLI_TELEMETRY_OPTOUT"] = "1", ["MSBUILDDISABLENODEREUSE"] = "1",
        ["DOTNET_CLI_USE_MSBUILD_SERVER"] = "0", ["UseSharedCompilation"] = "false",
    };

    /// <summary>The command that starts mantis.</summary>
    public string[] Mantis { get; private set; } = ["dotnet", Repo.Cli];

    /// <summary>The installed tool package, when one is in use.</summary>
    public string? Package { get; private set; }

    /// <summary>
    /// Run a command that must exit with code. Exit code 2 returns standard error, any other standard output.
    /// Extra variables apply to this command only, and variables in without are removed for it.
    /// </summary>
    public string Execute(IEnumerable<object> command, int code = 0, string? input = null, string? cwd = null,
        IReadOnlyDictionary<string, string>? extra = null, IEnumerable<string>? without = null)
    {
        var all = command.Select(c => c.ToString()!).ToArray();
        var environment = new Dictionary<string, string>(Environment);
        foreach (var (key, value) in extra ?? new Dictionary<string, string>())
            environment[key] = value;
        var removed = Unset.Concat(without ?? []).ToList();
        foreach (var key in without ?? [])
            environment.Remove(key);
        var result = Command.Run(all[0], all[1..], cwd ?? Folder, environment, input, TimeSpan.FromSeconds(600), removed);
        Check.That(result.Code == code, (string.Join(' ', all), result.Code, result.Output, result.Error));
        return code == 2 ? result.Error : result.Output;
    }

    /// <summary>Use the Release CLI of this checkout, or install package into this folder and use that.</summary>
    public void UseCli(string? package)
    {
        if (package is null)
        {
            Environment["MANTIS_ROOT"] = Repo.Root;
            return;
        }
        package = Path.GetFullPath(package);
        var match = Regex.Match(Path.GetFileName(package), @"^Mantis\.Cli\.Local\.(.+)\.nupkg\z", RegexOptions.IgnoreCase);
        Check.That(match.Success && File.Exists(package), package);
        string tools = Path.Combine(Folder, "tools"), feed = Path.Combine(Folder, "feed");
        Directory.CreateDirectory(feed);
        File.Copy(package, Path.Combine(feed, Path.GetFileName(package)));
        Execute(["dotnet", "tool", "install", "Mantis.Cli.Local", "--tool-path", tools, "--version", match.Groups[1].Value, "--source", feed],
            extra: new Dictionary<string, string> { ["NUGET_PACKAGES"] = Path.Combine(Folder, "packages") });
        Mantis = [Path.Combine(tools, OperatingSystem.IsWindows() ? "mantis.exe" : "mantis")];
        Package = package;
    }

    /// <summary>Run mantis with --project; exit code 2 returns standard error as a string node.</summary>
    public JsonNode Json(string project, IEnumerable<object> args, int code = 0, IReadOnlyDictionary<string, string>? extra = null,
        IEnumerable<string>? without = null)
    {
        var raw = Execute([.. Mantis, .. args, "--project", project], code, extra: extra, without: without);
        return code == 2 ? JsonValue.Create(raw) : JsonNode.Parse(raw)!;
    }

    /// <summary>
    /// Call one tool through a fresh project MCP server over standard input. An error returns its text as a string
    /// node; a result must repeat its text as structured content.
    /// </summary>
    public JsonNode Mcp(string project, string client, string name, JsonObject? arguments = null, bool error = false,
        IReadOnlyDictionary<string, string>? extra = null, IEnumerable<string>? without = null)
    {
        JsonObject[] packets =
        [
            new() { ["id"] = 1, ["method"] = "initialize", ["params"] = new JsonObject
            {
                ["protocolVersion"] = "2025-06-18", ["capabilities"] = new JsonObject(),
                ["clientInfo"] = new JsonObject { ["name"] = client, ["version"] = "1" },
            } },
            new() { ["method"] = "notifications/initialized", ["params"] = new JsonObject() },
            new() { ["id"] = 2, ["method"] = "tools/call", ["params"] = new JsonObject { ["name"] = name, ["arguments"] = arguments ?? [] } },
        ];
        var input = string.Concat(packets.Select(p =>
        {
            p.Insert(0, "jsonrpc", "2.0");
            return p.ToJsonString() + "\n";
        }));
        var stdout = Execute([.. Mantis, "mcp", "--project", project], input: input, extra: extra, without: without);
        var lines = stdout.Split('\n', StringSplitOptions.RemoveEmptyEntries);
        Check.That(lines.Length == 2, stdout);
        JsonNode hello = JsonNode.Parse(lines[0])!, reply = JsonNode.Parse(lines[1])!;
        Check.That((int)hello["id"]! == 1 && hello["result"] is not null && (int)reply["id"]! == 2 && reply["result"] is not null, stdout);
        var result = reply["result"]!;
        Check.That((bool)result["isError"]! == error, result);
        var text = (string)result["content"]![0]!["text"]!;
        if (error)
            return JsonValue.Create(text);
        Check.That(JsonNode.DeepEquals(result["structuredContent"], JsonNode.Parse(text)), result);
        return result["structuredContent"]!;
    }

    /// <summary>Check that an installed package placed its SDK inside the project.</summary>
    public static void SdkInside(string project)
    {
        var props = System.Xml.Linq.XElement.Load(Path.Combine(project, "Mantis.local.props"));
        var sdk = props.Descendants().First(e => e.Name.LocalName == "MantisRoot").Value;
        var real = Paths.Real(sdk);
        Check.That(Directory.Exists(real) && real.StartsWith(Paths.Real(project) + Path.DirectorySeparatorChar, StringComparison.Ordinal), sdk);
    }

    public static string Sha(byte[] data) => Convert.ToHexStringLower(SHA256.HashData(data));

    /// <summary>Every file and folder under root, with its write time if times is set and the hash of each file.</summary>
    public static Dictionary<string, (long Time, string? Hash)> Snapshot(string root, bool times = true) =>
        Directory.EnumerateFileSystemEntries(root, "*", SearchOption.AllDirectories).ToDictionary(
            p => Path.GetRelativePath(root, p),
            p => (times ? File.GetLastWriteTimeUtc(p).Ticks : 0, File.Exists(p) ? Sha(File.ReadAllBytes(p)) : null));

    public static bool Same(Dictionary<string, (long, string?)> a, Dictionary<string, (long, string?)> b) =>
        a.Count == b.Count && a.All(e => b.TryGetValue(e.Key, out var v) && v == e.Value);

    /// <summary>A JSON string for a node, ordered as it was written, for messages.</summary>
    public static string Text(JsonNode? node) => node?.ToJsonString(new JsonSerializerOptions { WriteIndented = false }) ?? "null";
}
