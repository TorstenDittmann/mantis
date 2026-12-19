// REL-05. Upgrade an actual older packaged SDK, interrupt its first build and recover on Linux.
// Usage: dotnet run tests/sdk-upgrade.cs -- [PACKAGES] [--previous 0.4.0-dev.1|0.4.0-dev.20]
//
// PACKAGES holds Mantis.Cli.Local.<current version>.nupkg (default artifacts/packages). Run from a Git clone that
// includes the previous revision. The previous releases target .NET 10, so this needs a .NET 10 SDK as well.
#:project Support/Mantis.TestSupport.csproj
#:property PublishAot=false
using System.Diagnostics;
using System.Formats.Tar;
using System.Text.Json.Nodes;
using System.Xml.Linq;
using Mantis.TestSupport;

const string Package = "Mantis.Cli.Local";
var revisions = new Dictionary<string, string>
{
    ["0.4.0-dev.1"] = "dc6743cb51a855c8c7fc37b94e253d6f18d100b2",
    ["0.4.0-dev.20"] = "75004bda1d40828778046c709f7cbfa98d4a8638",
};
var current = XElement.Load(Path.Combine(Repo.Root, "src", "Mantis.Cli", "Mantis.Cli.csproj")).Descendants("Version").First().Value;

string packages = Path.Combine(Repo.Root, "artifacts", "packages"), previous = "0.4.0-dev.1";
var positional = new List<string>();
for (var i = 0; i < args.Length; i++)
{
    if (args[i] == "--previous" && i + 1 < args.Length && revisions.ContainsKey(args[i + 1]))
        previous = args[++i];
    else if (!args[i].StartsWith("--", StringComparison.Ordinal))
        positional.Add(args[i]);
    else
        return Usage($"unrecognized argument {args[i]}");
}
if (positional.Count > 1)
    return Usage("expected at most one packages folder");
if (positional.Count == 1)
    packages = positional[0];
if (!OperatingSystem.IsLinux())
{
    Console.Error.WriteLine("Run on Linux.");
    return 2;
}
var package = Path.GetFullPath(Path.Combine(packages, $"{Package}.{current}.nupkg"));
if (!File.Exists(package))
    return Usage($"Missing tool package {package}");

var work = Directory.CreateTempSubdirectory("mantis-upgrade-").FullName;
try
{
    return await Check.Run(() => Exercise(Paths.Real(work)));
}
finally
{
    Directory.Delete(work, true);
}

int Usage(string message)
{
    Console.Error.WriteLine("Usage: dotnet run tests/sdk-upgrade.cs -- [PACKAGES] [--previous 0.4.0-dev.1|0.4.0-dev.20]");
    Console.Error.WriteLine($"sdk-upgrade: error: {message}");
    return 2;
}

async Task Exercise(string work)
{
    Check.That(!work.StartsWith(Paths.Real(Repo.Root) + Path.DirectorySeparatorChar, StringComparison.Ordinal),
        "Choose a system temporary directory outside the checkout.");
    File.Copy(Path.Combine(Repo.Root, "global.json"), Path.Combine(work, "global.json"));
    string feed = Path.Combine(work, "feed"), tools = Path.Combine(work, "tools"), game = Path.Combine(work, "Duck Patrol");
    Directory.CreateDirectory(feed);
    string[] hidden = ["MANTIS_ROOT", "MANTISROOT", "PWD", "OLDPWD", "DISPLAY", "WAYLAND_DISPLAY", "MANTISUPGRADEPROBE"];
    var unset = Environment.GetEnvironmentVariables().Keys.Cast<string>().Where(k => hidden.Contains(k.ToUpperInvariant())).ToList();
    var environment = new Dictionary<string, string>
    {
        ["DOTNET_CLI_HOME"] = Path.Combine(work, "home"), ["NUGET_PACKAGES"] = Path.Combine(work, "cache"),
        ["DOTNET_NOLOGO"] = "1", ["DOTNET_CLI_TELEMETRY_OPTOUT"] = "1", ["MSBUILDDISABLENODEREUSE"] = "1",
        ["DOTNET_CLI_USE_MSBUILD_SERVER"] = "0", ["UseSharedCompilation"] = "false",
    };
    // This headless fixture needs only the SDK's own reference packs and the local tool feed.
    File.WriteAllText(Path.Combine(work, "NuGet.Config"), "<configuration><packageSources><clear /></packageSources></configuration>");

    string Execute(IEnumerable<object> command, string? cwd = null, int expected = 0)
    {
        var all = command.Select(c => c.ToString()!).ToArray();
        var (code, output, error) = Command.Run(all[0], all[1..], cwd ?? work, environment, timeout: TimeSpan.FromSeconds(600), unset: unset);
        if (code != expected)
            throw new CheckFailed($"{string.Join(' ', all)} exited {code}\n{output}\n{error}");
        return expected != 0 ? error : output;
    }

    var prior = revisions[previous];
    // Pack the prior sources without changing the current worktree. Remove the
    // snapshot before creating the game so a checkout cannot mask packaging bugs.
    var old = Directory.CreateDirectory(Path.Combine(work, "snapshot")).FullName;
    try
    {
        var archive = Path.Combine(old, "snapshot.tar");
        Execute(["git", "archive", "--format=tar", "-o", archive, prior], Repo.Root);
        await TarFile.ExtractToDirectoryAsync(archive, old, overwriteFiles: false);
        Execute(["dotnet", "pack", "src/Mantis.Cli", "-c", "Release", "-m:1", "-o", feed], old);
    }
    finally
    {
        Directory.Delete(old, true);
    }

    void Install(string command, string version, string? destination = null)
    {
        // NuGet orders beta.1 before dev.* for the same numeric version.
        string[] flags = command == "update" ? ["--allow-downgrade"] : [];
        Execute(["dotnet", "tool", command, Package, "--tool-path", destination ?? tools, "--source", feed, "--version", version, .. flags]);
    }

    var tool = Path.Combine(tools, "mantis");
    Install("install", previous);
    Execute([tool, "new", game]);
    var props = Path.Combine(game, "Mantis.local.props");
    var originalHint = File.ReadAllBytes(props);
    string Hint() => XElement.Load(props).Descendants().First(e => e.Name.LocalName == "MantisRoot").Value;
    var oldSdk = Path.TrimEndingDirectorySeparator(Hint());
    var parent = Path.Combine(game, "obj", "mantis");
    Check.That(Path.GetDirectoryName(oldSdk) == parent && Directory.Exists(oldSdk), oldSdk);
    // A user edit and an asset must survive the upgrade. The first rescue now occurs at tick 15.
    var source = Path.Combine(game, "Game.cs");
    File.WriteAllText(source, File.ReadAllText(source).Replace("RescueRange = 1", "RescueRange = 2"));
    File.WriteAllText(Path.Combine(game, "Assets", "custom.txt"), "Keep this file unchanged.");
    File.WriteAllText(Path.Combine(game, "Directory.Build.targets"), """
        <Project>
          <Target Name="PauseUpgrade" BeforeTargets="CoreCompile"
                  Condition="'$(MSBuildProjectName)' == 'Game' and '$(MantisUpgradeProbe)' == '1'">
            <WriteLinesToFile File="$(MSBuildProjectDirectory)/compiling" Lines="$(MantisRoot)" Overwrite="true" />
            <Exec Command="sleep 120" />
          </Target>
        </Project>
        """);

    JsonNode Mantis(params object[] rest) => JsonNode.Parse(Execute([tool, .. rest], game))!;

    Dictionary<string, byte[]> UserFiles() => Directory.EnumerateFiles(game, "*", SearchOption.AllDirectories)
        .Where(p => p != props && Path.GetRelativePath(game, p).Split(Path.DirectorySeparatorChar)[0] is not ("bin" or "obj"))
        .ToDictionary(p => Path.GetRelativePath(game, p), File.ReadAllBytes);

    bool SameFiles(Dictionary<string, byte[]> a, Dictionary<string, byte[]> b) =>
        a.Count == b.Count && a.All(e => b.TryGetValue(e.Key, out var v) && v.AsSpan().SequenceEqual(e.Value));

    object[] Recording(string path) => ["run", "--seed", "17", "--verify", "--expect-complete", "--save", path];
    string before = Path.Combine(game, "old recording.json"), after = Path.Combine(work, "new recording.json");
    var original = Mantis(Recording(before));
    Check.That((bool)original["verified"]! && (bool)original["succeeded"]! && (int)original["tick"]! == 210, original);
    var saved = UserFiles();
    Console.WriteLine($"Packed {prior[..7]} and recorded the edited game under {previous}.");
    var backup = Path.Combine(work, "backup");
    CopyTree(game, backup);

    File.Copy(package, Path.Combine(feed, Path.GetFileName(package)));
    Install("update", current);
    Check.Equal(current, Execute([tool, "--version"]).Trim());
    Interrupt(tool, game, environment, unset);
    Check.That(File.ReadAllBytes(props).AsSpan().SequenceEqual(originalHint) && SameFiles(UserFiles(), saved), "The interrupted upgrade changed user files");
    Check.That(Directory.Exists(oldSdk));
    var sdks = Directory.GetDirectories(parent, "sdk-*").Select(Path.TrimEndingDirectorySeparator).Where(d => d != oldSdk).ToList();
    Check.That(sdks.Count == 1, string.Join(", ", sdks));
    var sdk = sdks[0];
    Check.That((bool)Mantis("inspect", before, "duck-1", "--tick", "15")["fields"]!["rescued"]!);
    var refused = Execute([tool, "run", "--no-build"], game, 2);
    Check.That(refused.Contains("Build the headless host"), refused);

    // Exercise recovery from incomplete generated files as well as a killed compilation.
    var reference = Path.Combine(sdk, "src", "Mantis.Game", "Mantis.Game.csproj");
    File.WriteAllText(reference, "<Project");
    var check = Mantis("check");
    Check.That(check["objects"]!.AsArray().Any(o => (string?)o == "duck-1"), check);
    Check.Equal(sdk, Path.TrimEndingDirectorySeparator(Hint()));
    Execute(["dotnet", "build", "Game.csproj", "-c", "Release", "-m:1"], game);
    var assets = JsonNode.Parse(File.ReadAllBytes(Path.Combine(game, "obj", "project.assets.json")))!;
    var references = assets["project"]!["restore"]!["frameworks"]!.AsObject()
        .SelectMany(f => f.Value!["projectReferences"]!.AsObject().Select(p => Path.GetFullPath(p.Key))).ToHashSet();
    Check.That(references.SetEquals([reference]), string.Join(", ", references));
    var upgraded = Mantis([.. Recording(after), "--no-build"]);
    Check.That((bool)upgraded["verified"]! && (bool)upgraded["succeeded"]! && (string?)upgraded["build"] != (string?)original["build"], upgraded);
    Check.Json("""{"equal": true, "difference": null}""", Mantis("compare", before, after));
    Check.That(SameFiles(UserFiles(), saved) && Directory.Exists(oldSdk));
    Console.WriteLine($"Upgraded to {current}. Recovered the interrupted build and matched all 211 historical frames.");
    var rollback = Path.Combine(work, "previous-tool");
    Install("install", previous, rollback);
    var restored = Path.Combine(work, "restored.json");
    var result = JsonNode.Parse(Execute([Path.Combine(rollback, "mantis"), .. Recording(restored)], backup))!;
    Check.That((bool)result["verified"]! && (int)result["tick"]! == 210, result);
    Check.Json("""{"equal": true, "difference": null}""", Mantis("compare", before, restored));
    Check.That(SameFiles(UserFiles(), saved));
    Console.WriteLine($"Restored a backup with {previous}. All 211 replay states matched.");
}

// Halt the first upgrade at a real MSBuild boundary. The marker proves the new
// SDK was already selected. Never use a timing guess to choose when to kill it.
static void Interrupt(string tool, string project, Dictionary<string, string> environment, List<string> unset)
{
    var marker = Path.Combine(project, "compiling");
    var start = new ProcessStartInfo(tool, ["check"]) { WorkingDirectory = project };
    foreach (var name in new[] { "MSBuildExtensionsPath", "MSBuildSDKsPath", "MSBUILD_EXE_PATH", "MSBuildLoadMicrosoftTargetsReadOnly" }.Concat(unset))
        start.Environment.Remove(name);
    foreach (var (key, value) in environment)
        start.Environment[key] = value;
    start.Environment["MantisUpgradeProbe"] = "1";
    using var process = Process.Start(start)!;
    try
    {
        var deadline = Stopwatch.StartNew();
        while (!File.Exists(marker))
        {
            Check.That(!process.HasExited, "Upgrade exited before reaching the build probe.");
            Check.That(deadline.Elapsed < TimeSpan.FromSeconds(300), "Timed out waiting for the first upgrade build.");
            Thread.Sleep(50);
        }
    }
    finally
    {
        if (!process.HasExited)
            process.Kill(entireProcessTree: true);
        process.WaitForExit(30000);
    }
    // 128 + SIGKILL: the process was killed, not finished.
    Check.Equal(137, process.ExitCode);
    File.Delete(marker);
}

// Copy a tree without build output or the SDK hint, at any depth.
static void CopyTree(string source, string target)
{
    Directory.CreateDirectory(target);
    foreach (var entry in Directory.EnumerateFileSystemEntries(source))
    {
        var name = Path.GetFileName(entry);
        if (name is "bin" or "obj" or "Mantis.local.props")
            continue;
        if (Directory.Exists(entry))
            CopyTree(entry, Path.Combine(target, name));
        else
            File.Copy(entry, Path.Combine(target, name));
    }
}
