// Exit a real prepare process at each rename, then restart using the Release CLI.
// Usage: dotnet run tests/prepare-recovery-smoke.cs
// CI headless: Stop and recover asset publication after each file move
#:project Support/Mantis.TestSupport.csproj
#:property PublishAot=false
using System.Text.Json.Nodes;
using Mantis.TestSupport;

const string Pending = ".mantis-prepare";
const int Exit = 97;

return await Check.Run(() =>
{
    Check.That(File.Exists(Repo.Cli), "Build the Release CLI first.");
    using var scratch = new RenderProbe.Scratch("mantis publication ");
    var root = Paths.Real(scratch.Path);
    var crash = Instrument(root);

    JsonNode? Run(string game, int stop = 0, bool check = false, bool error = false, Func<string, bool>? message = null)
    {
        object[] args = [stop > 0 ? crash : Repo.Cli, "prepare", "--project", game, .. check ? new object[] { "--check" } : []];
        var result = Command.Run("dotnet", args, Path.GetDirectoryName(game), new Dictionary<string, string> { ["RENAME_LIMIT"] = stop.ToString() },
            timeout: TimeSpan.FromSeconds(60));
        var expected = stop > 0 ? Exit : error ? 2 : 0;
        Check.That(result.Code == expected, (string.Join(' ', args), stop, result.Code, result.Output, result.Error));
        if (stop > 0)
            return null;
        if (error)
        {
            Check.That(message?.Invoke(result.Error) ?? true, result.Error);
            return null;
        }
        return JsonNode.Parse(result.Output);
    }
    void Refused(string game, string expected) => Run(game, error: true, message: m => m.Contains(expected));

    void Recipe(string game, string color) => File.WriteAllText(Path.Combine(game, "Art", "prepare.json"),
        new JsonObject
        {
            ["materials"] = new JsonObject { ["paint"] = color }, ["meshes"] = new JsonObject { ["boat"] = "boat.obj" }, ["license"] = "fixture",
        }.ToJsonString());

    void Initial(string game, string kind)
    {
        Directory.CreateDirectory(Path.Combine(game, "Art"));
        File.WriteAllText(Path.Combine(game, "Game.csproj"), "<Project/>");
        if (kind != "empty")
        {
            Directory.CreateDirectory(Path.Combine(game, "Assets"));
            File.WriteAllText(Path.Combine(game, "Assets", "leave alone.txt"), "mine");
        }
        File.WriteAllText(Path.Combine(game, "Art", "boat.obj"), "v 0 0 0\nv 1 0 0\nv 0 1 0\nf 1 2 3");
        if (kind == "starter")
            File.WriteAllBytes(Path.Combine(game, "Assets", "manifest.json"), " {}\r\n"u8.ToArray());
        else if (kind == "existing")
        {
            Recipe(game, "#008888");
            Run(game);
        }
        Recipe(game, "#ff8800");
    }

    void Interrupted(string game)
    {
        var before = Snapshot(game, timestamps: true);
        Run(game, check: true, error: true, message: m => m.Contains("Interrupted") && m.Contains(Pending) && m.Contains("--check"));
        Check.That(Same(before, Snapshot(game, timestamps: true)), "A read-only check modified the project");
    }

    void Refuse(string game)
    {
        var original = Snapshot(game, timestamps: true);
        Run(game, error: true);
        Check.That(Same(Snapshot(game, timestamps: true), original), game);
    }

    // Forward recovery: activation, optional backup moves, new directory, commit, retirement.
    foreach (var (kind, commit) in new[] { ("empty", 3), ("starter", 4), ("existing", 5) })
    {
        var source = Path.Combine(root, kind);
        Initial(source, kind);
        var old = Snapshot(Path.Combine(source, "Assets"));
        var good = Copy(source, Path.Combine(root, kind + "-reference"));
        Run(good);
        var next = Snapshot(Path.Combine(good, "Assets"));
        Check.That(!Same(old, next), kind);
        for (var stop = 1; stop <= commit + 1; stop++)
        {
            var game = Copy(source, Path.Combine(root, $"{kind} {stop}"));
            Run(game, stop: stop);
            if (stop <= commit)
                Interrupted(game);
            else
            {
                Check.That((bool)Run(game, check: true)!["cached"]!, (kind, stop));
                Check.Equal(1, Directory.GetFileSystemEntries(game, ".mantis-prepare-*").Length);
            }
            // Force a recipe error so a rebuild cannot conceal an incorrect recovery.
            File.WriteAllBytes(Path.Combine(game, "Art", "prepare.json"), "{"u8.ToArray());
            Refused(game, "Art/prepare.json");
            Check.That(!Path.Exists(Path.Combine(game, Pending)), (kind, stop));
            Check.That(Same(Snapshot(Path.Combine(game, "Assets")), stop < commit ? old : next), (kind, stop));
            Recipe(game, "#ff8800");
            Check.That((bool)Run(game)!["cached"]! == (stop >= commit), (kind, stop));
            Check.That(Same(Snapshot(Path.Combine(game, "Assets")), next), (kind, stop));
        }
    }

    // Rollback: both originals saved, new Prepared installed, no manifest yet.
    var broken = Copy(Path.Combine(root, "existing"), Path.Combine(root, "interrupted"));
    Run(broken, stop: 4);
    for (var stop = 1; stop < 5; stop++)
    {
        var game = Copy(broken, Path.Combine(root, $"rollback {stop}"));
        File.Delete(Path.Combine(game, "Art", "prepare.json"));
        Run(game, stop: stop);
        if (stop < 4)
            Interrupted(game);
        Refused(game, "Art/prepare.json");
        Check.That(!Path.Exists(Path.Combine(game, Pending)), stop);
        Check.That(Same(Snapshot(Path.Combine(game, "Assets")), Snapshot(Path.Combine(root, "existing", "Assets"))), stop);
    }

    // Damaged transactions.
    string[] cases = ["before/Prepared/metadata.json", "before/manifest.json", "after/manifest.json", "before/Prepared/my-file.txt",
        "after/notes", "publication.json", "personal", "intruder"];
    for (var i = 0; i < cases.Length; i++)
    {
        var game = Copy(broken, Path.Combine(root, $"edited {i}"));
        var path = cases[i] == "intruder" ? Path.Combine(game, "Assets", "manifest.json") : Path.Combine(game, Pending, cases[i]);
        File.WriteAllBytes(path, "hand-edited"u8.ToArray());
        Refuse(game);
    }
    {
        // A valid receipt for another generation is insufficient.
        var game = Copy(broken, Path.Combine(root, "substitution"));
        var backup = Path.Combine(game, Pending, "before");
        Directory.Move(backup, Path.Combine(game, "saved"));
        Copy(Path.Combine(root, "existing-reference", "Assets"), backup);
        File.Delete(Path.Combine(backup, "leave alone.txt"));
        Refuse(game);
    }
    {
        // Editing a committed generation must also preserve the old backup.
        var game = Copy(Path.Combine(root, "existing"), Path.Combine(root, "committed"));
        Run(game, stop: 5);
        File.WriteAllBytes(Directory.GetFiles(Path.Combine(game, "Assets", "Prepared"), "*.obj")[0], "edited"u8.ToArray());
        Refuse(game);
    }
    if (!OperatingSystem.IsWindows())
    {
        string[] links = ["", "before", "before/Prepared", "publication.json", "after/manifest.json"];
        for (var i = 0; i < links.Length; i++)
        {
            var game = Copy(broken, Path.Combine(root, $"link {i}"));
            var path = Path.TrimEndingDirectorySeparator(Path.Combine(game, Pending, links[i]));
            var other = Path.Combine(game, "moved");
            if (Directory.Exists(path))
            {
                Directory.Move(path, other);
                Directory.CreateSymbolicLink(path, other);
            }
            else
            {
                File.Move(path, other);
                File.CreateSymbolicLink(path, other);
            }
            Refuse(game);
        }
    }
    Console.WriteLine("Verified 15 publish exits, 4 interrupted rollbacks and refusal of modified transactions.");
    return Task.CompletedTask;
});

// Use a temporary MSBuild override. No fault-injection code ships with Mantis.
static string Instrument(string work)
{
    var code = File.ReadAllText(Path.Combine(Repo.Root, "src", "Mantis.Cli", "Projects", "AssetPrep.Output.cs"))
        .Replace("Directory.Move(", "StopAfter.DirectoryMove(").Replace("File.Move(", "StopAfter.FileMove(");
    const string Probe = """

        internal static class StopAfter
        {
            private static int _remaining = int.Parse(Environment.GetEnvironmentVariable("RENAME_LIMIT")!);
            private static void Moved()
            {
                if (--_remaining == 0) Environment.Exit(97);
            }
            public static void DirectoryMove(string from, string to) { Directory.Move(from, to); Moved(); }
            public static void FileMove(string from, string to) { File.Move(from, to); Moved(); }
        }

        """;
    File.WriteAllText(Path.Combine(work, "probe.cs"), code + Probe);
    var targets = Path.Combine(work, "probe.targets");
    File.WriteAllText(targets, """
        <Project>
          <ItemGroup Condition="'$(MSBuildProjectName)' == 'Mantis.Cli'">
            <Compile Remove="Projects/AssetPrep.Output.cs" />
            <Compile Include="$(MSBuildThisFileDirectory)probe.cs" />
          </ItemGroup>
        </Project>
        """);
    var output = Path.Combine(work, "artifacts");
    var build = Command.Run("dotnet", ["build", "src/Mantis.Cli", "-c", "Release", "--artifacts-path", output,
        $"-p:CustomAfterMicrosoftCommonTargets={targets}", "--nologo", "-v:q"], Repo.Root);
    Check.That(build.Code == 0, build.Output + build.Error);
    return Path.Combine(output, "bin", "Mantis.Cli", "release", "mantis.dll");
}

// Every entry below folder, without following links: its link target, file bytes or nothing for a directory,
// and optionally its modification time.
static SortedDictionary<string, string> Snapshot(string folder, bool timestamps = false)
{
    var result = new SortedDictionary<string, string>(StringComparer.Ordinal);
    void Walk(string directory)
    {
        foreach (var path in Directory.EnumerateFileSystemEntries(directory))
        {
            var info = new FileInfo(path);
            var time = timestamps ? info.LastWriteTimeUtc.Ticks.ToString() : "";
            var relative = Path.GetRelativePath(folder, path);
            if (info.LinkTarget is { } target)
                result[relative] = $"{time} link {target}";
            else if (info.Attributes.HasFlag(FileAttributes.Directory))
            {
                result[relative] = $"{time} directory";
                Walk(path);
            }
            else
                result[relative] = $"{time} file {Convert.ToHexString(File.ReadAllBytes(path))}";
        }
    }
    if (Directory.Exists(folder))
        Walk(folder);
    return result;
}

static bool Same(SortedDictionary<string, string> a, SortedDictionary<string, string> b) => a.SequenceEqual(b);

// Copy a folder like shutil.copytree, keeping modification times.
static string Copy(string source, string target)
{
    Directory.CreateDirectory(target);
    foreach (var file in Directory.EnumerateFiles(source))
    {
        var copy = Path.Combine(target, Path.GetFileName(file));
        File.Copy(file, copy);
        File.SetLastWriteTimeUtc(copy, File.GetLastWriteTimeUtc(file));
    }
    foreach (var folder in Directory.EnumerateDirectories(source))
        Copy(folder, Path.Combine(target, Path.GetFileName(folder)));
    return target;
}
