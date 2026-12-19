// Measure the headless developer workflow using fresh generated games and real CLI processes.
// Usage: dotnet run benchmarks/iteration.cs -- [--trials N] [--runner LABEL] [--baseline FILE] [--out FILE]
#:project ../tests/Support/Mantis.TestSupport.csproj
#:property PublishAot=false
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Mantis.TestSupport;

const string Usage = "Usage: dotnet run benchmarks/iteration.cs -- [--trials N] [--runner LABEL] [--baseline FILE] [--out FILE]";
var environment = new Dictionary<string, string>
{
    ["DOTNET_NOLOGO"] = "1", ["DOTNET_CLI_TELEMETRY_OPTOUT"] = "1", ["DOTNET_CLI_WORKLOAD_UPDATE_NOTIFY_DISABLE"] = "true",
    ["MSBUILDDISABLENODEREUSE"] = "1", ["DOTNET_CLI_USE_MSBUILD_SERVER"] = "0", ["UseSharedCompilation"] = "false", ["NuGetAudit"] = "false",
};
string[] unset = ["DISPLAY", "WAYLAND_DISPLAY", "MANTIS_ROOT"];

int trials = 5;
string? runner = null, baseline = null, output = null;
for (var i = 0; i < args.Length; i++)
{
    string Value() => i + 1 < args.Length ? args[++i] : throw new ArgumentException($"{args[i]} needs a value");
    try
    {
        switch (args[i])
        {
            case "--trials" when int.TryParse(Value(), out var n) && n is >= 1 and <= 100: trials = n; break;
            case "--runner": runner = Value(); break;
            case "--baseline": baseline = Path.GetFullPath(Value()); break;
            case "--out": output = Path.GetFullPath(Value()); break;
            default: return Refuse($"Unexpected argument {args[i]}. Trials must be 1 to 100.");
        }
    }
    catch (ArgumentException e)
    {
        return Refuse(e.Message);
    }
}
if (baseline is not null && (runner is null || trials < 5))
    return Refuse("Comparison requires --runner and at least five trials.");
if (output is not null && Path.Exists(output))
    return Refuse("Choose a new path for --out.");

try
{
    var reference = baseline is null ? null : JsonNode.Parse(File.ReadAllBytes(baseline));
    var folder = Directory.CreateTempSubdirectory("Mantis timing ").FullName;
    JsonObject report;
    try
    {
        report = Measure(folder);
    }
    finally
    {
        Directory.Delete(folder, recursive: true);
    }
    if (reference is not null)
        report["regressions"] = Iteration.Compare(reference, report);
    var payload = report.ToJsonString(new JsonSerializerOptions { WriteIndented = true });
    if (output is not null)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(output)!);
        using var file = new FileStream(output, FileMode.CreateNew);
        file.Write(Encoding.UTF8.GetBytes(payload + "\n"));
    }
    else
        Console.WriteLine(payload);
    if (report["regressions"] is JsonArray { Count: > 0 } regressions)
    {
        Console.Error.WriteLine(regressions.ToJsonString());
        return 1;
    }
    return 0;
}
catch (Exception e) when (e is IOException or BudgetError or JsonException or InvalidOperationException or NullReferenceException
    or TimeoutException or UnauthorizedAccessException)
{
    Console.Error.WriteLine($"Benchmark error. {e.Message}");
    return 2;
}

static int Refuse(string message)
{
    Console.Error.WriteLine(Usage);
    Console.Error.WriteLine(message);
    return 2;
}

static void Require(bool ok, string message)
{
    if (!ok)
        throw new BudgetError(message);
}

string FixtureHash()
{
    var game = Path.Combine(Repo.Root, "templates", "game");
    string[] files = [Path.Combine(Repo.Tests, "trace-soak-fixture.cs"), Path.Combine(game, "Game.csproj"),
        Path.Combine(game, "Assets", "manifest.json"), .. Directory.GetFiles(game, "*.cs")];
    var relative = files.Select(f => Path.GetRelativePath(Repo.Root, f).Replace('\\', '/')).Order(StringComparer.Ordinal);
    using var digest = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
    foreach (var name in relative)
    {
        digest.AppendData([.. Encoding.UTF8.GetBytes(name), 0]);
        digest.AppendData(SHA256.HashData(File.ReadAllBytes(Path.Combine(Repo.Root, name))));
    }
    return Convert.ToHexStringLower(digest.GetHashAndReset());
}

JsonObject Environment(string? label)
{
    static string? Read(string name) => File.Exists(name) ? File.ReadAllText(name).Trim() : null;
    string Dotnet(params object[] options)
    {
        var result = Command.Run("dotnet", options, environment: environment, unset: unset, timeout: TimeSpan.FromSeconds(30));
        Require(result.Code == 0, $"dotnet {string.Join(' ', options)} failed. {result.Error}");
        return result.Output.Trim();
    }
    var major = "Microsoft.NETCore.App " + Repo.TargetFramework["net".Length..].Split('.')[0] + ".";
    var runtimes = Dotnet("--list-runtimes").Split('\n').Where(l => l.StartsWith(major, StringComparison.Ordinal))
        .Select(l => l.Split(" [")[0].Trim());
    var cpu = (Read("/proc/cpuinfo") ?? "").Split('\n').Where(l => l.StartsWith("model name", StringComparison.Ordinal))
        .Select(l => l[(l.IndexOf(':') + 1)..].Trim()).FirstOrDefault() ?? RuntimeInformation.ProcessArchitecture.ToString();
    JsonArray? affinity = null;
    if (OperatingSystem.IsLinux() || OperatingSystem.IsWindows())
    {
        var mask = (long)Process.GetCurrentProcess().ProcessorAffinity;
        affinity = new JsonArray([.. Enumerable.Range(0, 64).Where(b => (mask >> b & 1) != 0).Select(b => (JsonNode)b)]);
    }
    return new JsonObject
    {
        ["label"] = label, ["os"] = RuntimeInformation.OSDescription, ["arch"] = RuntimeInformation.OSArchitecture.ToString(),
        ["cpu"] = cpu, ["affinity"] = affinity, ["quota"] = Read("/sys/fs/cgroup/cpu.max"), ["memory"] = Read("/sys/fs/cgroup/memory.max"),
        ["processorCount"] = System.Environment.GetEnvironmentVariable("DOTNET_PROCESSOR_COUNT"), ["sdk"] = Dotnet("--version"),
        ["runtimes"] = new JsonArray([.. runtimes.Select(r => (JsonNode)r)]), ["configuration"] = "Release", ["sharedCompilation"] = false,
    };
}

// Two deterministic 256x256 RGBA checkerboards with different palettes.
static byte[] Sprite(int phase)
{
    byte[][] colors = [[22, 76, 148, 255], [220, (byte)(137 + phase), 60, 255]];
    var pixels = new byte[256 * 256 * 4];
    for (var y = 0; y < 256; y++)
        for (var x = 0; x < 256; x++)
            colors[(x / 16 ^ y / 16) & 1].CopyTo(pixels, (y * 256 + x) * 4);
    return PngWriter.Encode(256, 256, pixels);
}

JsonObject Measure(string folder)
{
    Require(File.Exists(Repo.Cli), "Build the Release CLI first.");
    var machine = Environment(runner);
    var times = Iteration.Metrics.ToDictionary(k => k, _ => new List<double>());
    File.Copy(Path.Combine(Repo.Root, "global.json"), Path.Combine(folder, "global.json"));

    JsonNode Invoke(string? metric, params object[] options)
    {
        var clock = Stopwatch.StartNew();
        var result = Command.Run("dotnet", [Repo.Cli, .. options], folder, environment, timeout: TimeSpan.FromSeconds(240), unset: unset);
        var ms = clock.Elapsed.TotalMilliseconds;
        Require(result.Code == 0, $"{options[0]} failed. {result.Error} {result.Output[..Math.Min(1500, result.Output.Length)]}");
        if (metric is not null)
            times[metric].Add(Math.Round(ms, 3));
        return JsonNode.Parse(result.Output)!;
    }

    // Creating the archive is setup. The reported lookup includes CLI startup.
    string game = Path.Combine(folder, "Endurance"), archive = Path.Combine(folder, "hour");
    Directory.CreateDirectory(game);
    File.Copy(Path.Combine(Repo.Root, "templates", "game", "Game.csproj"), Path.Combine(game, "Game.csproj"));
    File.Copy(Path.Combine(Repo.Tests, "trace-soak-fixture.cs"), Path.Combine(game, "Game.cs"));
    CopyTree(Path.Combine(Repo.Root, "templates", "game", "Assets"), Path.Combine(game, "Assets"));
    var trace = Invoke(null, "run", "--project", game, "--verify", "--expect-complete", "--segments", archive);
    Require((bool)trace["verified"]! && (int)trace["tick"]! == 216000 && (int)trace["state"]!["agent"]!["pulses"]! == 900,
        "Endurance recording failed");

    for (var i = 0; i <= trials; i++)
    {
        Console.Error.WriteLine(i == 0 ? "Warmup" : $"Trial {i}/{trials}");
        var project = Path.Combine(folder, i.ToString(), "Duck Patrol");
        var created = Invoke("create", "new", project);
        Require((string?)created["title"] == "Duck Patrol", "Unexpected project title");
        var source = Path.Combine(project, "Game.cs");
        var original = File.ReadAllText(source);
        Require(original.Split("RescueRange = 1").Length == 2, "Unexpected starter game");

        string Run(string metric, bool rescued)
        {
            var path = Path.Combine(Path.GetDirectoryName(project)!, metric + ".json");
            var outcome = Invoke(metric, "run", "--project", project, "--seed", 17, "--verify", "--expect-complete", "--save", path);
            Require((bool)outcome["verified"]! && (bool)outcome["succeeded"]! && (int)outcome["tick"]! == 210, $"Invalid run in {metric}");
            var frames = JsonNode.Parse(File.ReadAllBytes(path))!["frames"]!;
            Require((bool?)frames[15]!["state"]!["duck-1"]!["rescued"] == rescued, $"Stale behavior in {metric}");
            return (string)outcome["build"]!;
        }

        var first = Run("coldBuild", false);
        Require(Run("noChange", false) == first, "Unchanged build has changed identity");
        File.WriteAllText(source, original.Replace("RescueRange = 1", "RescueRange = 2"));
        Require(Run("edit", true) != first, "Edited build has old identity");

        var art = Path.Combine(project, "Art");
        Directory.CreateDirectory(art);
        File.WriteAllText(Path.Combine(art, "prepare.json"), """{"sprites":{"tile":"tile.png"},"license":"MIT"}""");
        File.WriteAllBytes(Path.Combine(art, "tile.png"), Sprite(0));
        object[] prepare = ["prepare", "--project", project];
        var initial = Invoke(null, prepare);
        var atlas = Path.Combine(project, "Assets", "Prepared", "atlas.png");
        var before = File.ReadAllBytes(atlas);
        File.WriteAllBytes(Path.Combine(art, "tile.png"), Sprite(1));
        var changed = Invoke("assetChange", prepare);
        Require(!(bool)changed["cached"]! && !(bool)changed["atlasReused"]!
            && JsonNode.DeepEquals(changed["changed"], new JsonArray("tile.png"))
            && (string?)changed["fingerprint"] != (string?)initial["fingerprint"] && !File.ReadAllBytes(atlas).SequenceEqual(before),
            "Changed sprite did not rebuild the atlas");
        var cached = Invoke("assetCached", prepare);
        Require((bool)cached["cached"]! && (string?)cached["fingerprint"] == (string?)changed["fingerprint"], "Asset cache miss");
        var late = Invoke("inspectLate", "inspect", archive, "marker", "--tick", 215999);
        Require(JsonNode.DeepEquals(late["lastChange"], JsonNode.Parse("""{"tick": 240, "previous": {"active": false}}""")),
            "Incorrect late marker");
    }

    var revision = Command.Run("git", ["rev-parse", "HEAD"], timeout: TimeSpan.FromSeconds(30));
    var metrics = new JsonObject();
    foreach (var (key, values) in times)
        metrics[key] = Iteration.Summary(values[1..]);
    return new JsonObject
    {
        ["schema"] = Iteration.Schema, ["revision"] = revision.Code == 0 ? revision.Output.Trim() : null,
        ["cliSha256"] = Convert.ToHexStringLower(SHA256.HashData(File.ReadAllBytes(Repo.Cli))), ["environment"] = machine,
        ["fixture"] = FixtureHash(), ["trials"] = trials, ["warmups"] = 1, ["metrics"] = metrics,
    };
}

static void CopyTree(string source, string target)
{
    foreach (var directory in Directory.GetDirectories(source, "*", SearchOption.AllDirectories))
        Directory.CreateDirectory(Path.Combine(target, Path.GetRelativePath(source, directory)));
    Directory.CreateDirectory(target);
    foreach (var file in Directory.GetFiles(source, "*", SearchOption.AllDirectories))
        File.Copy(file, Path.Combine(target, Path.GetRelativePath(source, file)));
}
