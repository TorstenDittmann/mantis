// Exercise the release workflow's shell steps without a token, a remote tag or a real release.
// Usage: dotnet run tests/release.cs
#:project Support/Mantis.TestSupport.csproj
#:project ../tools/Support/Mantis.Tools.csproj
#:package YamlDotNet@18.1.2
#:property PublishAot=false
using System.Text;
using System.Text.Json.Nodes;
using Mantis.TestSupport;
using Mantis.Tools;
using YamlDotNet.RepresentationModel;

var commit = new string('a', 40);
var yaml = new YamlStream();
yaml.Load(new StringReader(File.ReadAllText(Path.Combine(Repo.Root, ".github", "workflows", "release.yml"))));
var workflow = (YamlMappingNode)yaml.Documents[0].RootNode;
var jobs = (YamlMappingNode)workflow["jobs"];

static YamlNode? Get(YamlNode node, params string[] path)
{
    foreach (var key in path)
    {
        if (node is YamlMappingNode map && map.Children.TryGetValue(new YamlScalarNode(key), out var child))
            node = child;
        else if (node is YamlSequenceNode list && int.TryParse(key, out var index) && index >= 0 && index < list.Children.Count)
            node = list.Children[index];
        else
            return null;
    }
    return node;
}
static string? Text(YamlNode node, params string[] path) => (Get(node, path) as YamlScalarNode)?.Value;
static string[] List(YamlNode node, params string[] path) => Get(node, path) switch
{
    YamlSequenceNode list => [.. list.Children.Select(c => ((YamlScalarNode)c).Value!)],
    YamlScalarNode scalar => [scalar.Value!],
    _ => [],
};

static void Throws<T>(Action action, object detail) where T : Exception
{
    try
    {
        action();
    }
    catch (T)
    {
        return;
    }
    throw new CheckFailed($"Expected {typeof(T).Name} for {detail}");
}

return await Check.Run(() =>
{
    TagMustMatchOneCanonicalVersion();
    OnlyTagCreationCanPublish();
    RejectsRebuildFromAnotherVersionOrCommit();
    CheckRelease("0.4.0-beta.1", ["--prerelease", "--latest=false"]);
    CheckRelease("1.0.0", []);
    MovedTagExistingReleaseAndCorruptionStopPublication();
    Console.WriteLine("Release checks passed.");
    return Task.CompletedTask;
});

void TagMustMatchOneCanonicalVersion()
{
    using var scratch = new Fixture();
    string Version(string version, string tag)
    {
        File.WriteAllText(scratch.Project, $"<Project><PropertyGroup><Version>{version}</Version></PropertyGroup></Project>");
        return Release.Tag(scratch.Project, tag);
    }
    foreach (var version in new[] { "0.4.0-beta.1", "1.0.0-rc.2", "1.0.0" })
        Check.Equal("v" + version, Version(version, "v" + version));
    foreach (var tag in new[] { "0.4.0-beta.1", "v0.4.0", "v0.4.0-beta.2", "v0.4.0-beta.1\nextra=value" })
        Throws<ReleaseError>(() => Version("0.4.0-beta.1", tag), tag);
    foreach (var version in new[] { "01.2.3", "1.2", "1.2.3-beta.01", "1.2.3-dev.4", "1.2.3+build", "1.2.3/other" })
        Throws<ReleaseError>(() => Version(version, "v" + version), version);
}

void OnlyTagCreationCanPublish()
{
    Check.That(List(workflow, "on", "push", "tags").SequenceEqual(["v*"]));
    var permissions = (YamlMappingNode)workflow["permissions"];
    Check.That(permissions.Children.Count == 1 && Text(permissions, "contents") == "read");
    var writers = jobs.Children.Where(j => Text(j.Value, "permissions", "contents") == "write").Select(j => ((YamlScalarNode)j.Key).Value);
    Check.That(writers.SequenceEqual(["publish"]), string.Join(',', writers));
    var publish = jobs["publish"];
    var condition = Text(publish, "if")!;
    foreach (var clause in new[] { "github.event_name == 'push'", "github.ref_type == 'tag'", "github.event.created", "!github.event.forced", "!github.event.deleted" })
        Check.That(condition.Contains(clause), clause);
    Check.That(List(publish, "needs").Contains("verify"));
    var verify = List(jobs, "verify", "needs");
    Check.That(verify.Contains("headless") && verify.Contains("visuals"));
    foreach (var job in new[] { "verify", "publish" })
        Check.Equal("${{ needs.headless.outputs.kit-id }}", Text(jobs, job, "steps", "0", "with", "artifact-ids"));
}

void RejectsRebuildFromAnotherVersionOrCommit()
{
    using var scratch = new Fixture();
    scratch.Feed("0.4.0-beta.1", commit);
    foreach (var (tag, revision) in new[] { ("v0.4.0", commit), ("v0.4.0-beta.1", new string('b', 40)) })
        Throws<ReleaseError>(() => Release.Kit(scratch.Root, scratch.Root, tag, revision), tag);
    // A release without a note of its own.
    var old = Encoding.UTF8.GetBytes("# Changes\n\n## 0.4.0-beta.0\n\n## 0.4.0-beta.1\n");
    Throws<ReleaseError>(() => Release.Kit(scratch.Root, scratch.Root, "v0.4.0-beta.1", commit, (_, _) => old), "changes.md");
}

string Kit(Fixture scratch, string version)
{
    var archive = scratch.Feed(version, commit);
    var guide = Encoding.UTF8.GetBytes($"# Changes\n\n## {version}\n\n## 0.0.1\n");
    Release.Kit(scratch.Root, scratch.Root, "v" + version, commit, (_, _) => guide);
    var build = JsonNode.Parse(Zip.Open(Path.Combine(scratch.Root, archive)).Read($"Mantis-{version}/build.json"))!;
    Check.Equal(commit, (string?)build["commit"]);
    // mise finds the command in bin and keeps the modes of the archive.
    var kit = Zip.Open(Path.Combine(scratch.Root, archive));
    Check.Equal("fixture", Encoding.UTF8.GetString(kit.Read($"Mantis-{version}/lib/mantis.dll")));
    foreach (var (file, mode) in new[] { ("bin/mantis", 0x81EDu), ("bin/mantis.cmd", 0x81A4u), ("lib/sdk/VERSION", 0x81A4u) })
        Check.Equal(mode, kit.Get($"Mantis-{version}/{file}").ExternalAttributes >> 16);
    return archive;
}

void Step(Fixture scratch, string job, string archive, string? target = null, string exists = "no", string? digest = null, bool success = true)
{
    var tag = "v" + archive["Mantis-".Length..^".zip".Length];
    var environment = new Dictionary<string, string>
    {
        ["PATH"] = $"{scratch.Root}:/usr/bin:/bin", ["GH_REPO"] = "owner/mantis", ["GITHUB_SHA"] = commit, ["GITHUB_REF_NAME"] = tag,
        ["TAG"] = tag, ["TARGET"] = target ?? commit, ["EXISTS"] = exists, ["GITHUB_STEP_SUMMARY"] = Path.Combine(scratch.Root, "summary"),
        ["SHA256"] = digest ?? Release.Sha(File.ReadAllBytes(Path.Combine(scratch.Root, archive))),
    };
    var steps = (YamlSequenceNode)jobs[job]["steps"];
    var script = Text(steps.Children[^1], "run")!;
    var result = Command.Run("/bin/bash", ["-eo", "pipefail", "-c", script], scratch.Root, environment, timeout: TimeSpan.FromSeconds(10),
        unset: [.. Environment.GetEnvironmentVariables().Keys.Cast<string>().Where(k => !environment.ContainsKey(k))]);
    Check.That(success == (result.Code == 0), (job, result.Code, result.Output, result.Error));
    Check.That((success && job == "publish") == File.Exists(scratch.Calls), (job, result.Output, result.Error));
}

void CheckRelease(string version, string[] flags)
{
    using var scratch = new Fixture();
    var archive = Kit(scratch, version);
    Step(scratch, "verify", archive);
    Step(scratch, "publish", archive);
    var arguments = File.ReadAllText(scratch.Calls).Split('\n', StringSplitOptions.RemoveEmptyEntries);
    string[] expected = ["v" + version, "--verify-tag", "--generate-notes", "--title", "Mantis " + version, .. flags, archive, archive + ".sha256"];
    Check.That(arguments.SequenceEqual(expected), string.Join(' ', arguments));
}

void MovedTagExistingReleaseAndCorruptionStopPublication()
{
    using var scratch = new Fixture();
    var archive = Kit(scratch, "0.4.0-beta.1");
    Step(scratch, "publish", archive, target: new string('b', 40), success: false);
    Step(scratch, "publish", archive, exists: "yes", success: false);
    var path = Path.Combine(scratch.Root, archive);
    var expected = Release.Sha(File.ReadAllBytes(path));
    File.WriteAllBytes(path, Encoding.UTF8.GetBytes("changed"));
    foreach (var job in new[] { "verify", "publish" })
        Step(scratch, job, archive, digest: expected, success: false);
    File.WriteAllText(path + ".sha256", $"{Release.Sha(Encoding.UTF8.GetBytes("changed"))}  {archive}\n");
    Step(scratch, "publish", archive, digest: expected, success: false);
}

/// <summary>A temporary release folder with a GitHub CLI stub. The stub is used even where gh is installed and never inherits credentials.</summary>
sealed class Fixture : IDisposable
{
    public Fixture()
    {
        Root = Directory.CreateTempSubdirectory("mantis-release-").FullName;
        var gh = Path.Combine(Root, "gh");
        File.WriteAllText(gh, """
            #!/bin/bash
            set -eu
            case "$1 $2" in
                "api repos/owner/mantis/commits/refs/tags/$TAG") echo "$TARGET" ;;
                "release view") test "$EXISTS" = yes ;;
                "release create") shift 2; printf '%s\n' "$@" > created ;;
                *) exit 2 ;;
            esac

            """);
        if (!OperatingSystem.IsWindows())
            File.SetUnixFileMode(gh, (UnixFileMode)0b111_101_101);
    }

    public string Root { get; }
    public string Project => Path.Combine(Root, "Tool.csproj");
    public string Calls => Path.Combine(Root, "created");

    /// <summary>A verified rebuild report and release feed for one version. Returns the kit's archive name.</summary>
    public string Feed(string version, string commit)
    {
        var feed = Path.Combine(Root, "release");
        Directory.CreateDirectory(feed);
        var package = $"Mantis.Cli.Local.{version}.nupkg";
        var payload = Zip.Write([("tools/net11.0/any/mantis.dll", Encoding.UTF8.GetBytes("fixture")), ("tools/net11.0/any/sdk/VERSION", [])]);
        var digest = Release.Sha(payload);
        File.WriteAllBytes(Path.Combine(feed, package), payload);
        File.WriteAllText(Path.Combine(feed, "SHA256SUMS"), $"{digest}  {package}\n");
        var report = new JsonObject
        {
            ["commit"] = commit, ["sdk"] = "11.0.101", ["identical"] = true,
            ["notices"] = new JsonObject { ["version"] = version, ["license"] = "MIT" },
            ["release"] = new JsonObject { ["file"] = package, ["sha256"] = digest },
        };
        File.WriteAllText(Path.Combine(Root, "report.json"), report.ToJsonString());
        return $"Mantis-{version}.zip";
    }

    public void Dispose() => Directory.Delete(Root, recursive: true);
}
