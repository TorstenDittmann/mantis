// Run every check that belongs to one CI job. A check names its job in the comment at the top of its own file, so a new
// check never edits a list that other branches edit too:
//
//   // CI motion: Cross Gauntlet's lasers and blades and match every tick in WebAssembly
//   // CI headless -c Release -- --headless: Sail The Storm and repeat its lightning strike headless
//
// The word after CI is a shard of .github/workflows/visuals.yml, or "headless" for the linux job of headless.yml. Options
// for `dotnet run` come next, and the check's own arguments follow "--". A file may have several such lines.
// Usage: dotnet run tests/ci.cs -- JOB | --list
#:project Support/Mantis.TestSupport.csproj
#:property PublishAot=false
using System.Diagnostics;
using System.Text.RegularExpressions;
using Mantis.TestSupport;

return await Check.Run(() =>
{
    var workflow = File.ReadAllText(Path.Combine(Repo.Root, ".github", "workflows", "visuals.yml"));
    var shards = Regex.Match(workflow, @"^ +shard: \[([a-z, ]+)\]", RegexOptions.Multiline);
    Check.That(shards.Success, "visuals.yml has no list of shards");
    string[] jobs = ["headless", .. shards.Groups[1].Value.Split(',', StringSplitOptions.TrimEntries)];

    var checks = new List<(string Job, string File, string[] Options, string[] Arguments, string Title)>();
    var unused = new List<string>();
    foreach (var path in new[] { "tests", "tools" }.SelectMany(folder => Directory.GetFiles(Path.Combine(Repo.Root, folder), "*.cs"))
        .Where(path => Path.GetFileName(path) != "ci.cs").Order(StringComparer.Ordinal))
    {
        var file = Path.GetRelativePath(Repo.Root, path).Replace('\\', '/');
        var lines = File.ReadLines(path).TakeWhile(line => line.StartsWith("//")).Where(line => Regex.IsMatch(line, @"^//\s*CI\b")).ToArray();
        foreach (var line in lines)
        {
            // A line with a typo must not drop its check without a word.
            var match = Regex.Match(line, @"^// CI ([a-z]+)((?: [^ :]+)*): (\S.*)$");
            Check.That(match.Success, $"{file}: cannot read \"{line}\". Write \"// CI JOB: what it checks\"");
            Check.That(jobs.Contains(match.Groups[1].Value), $"{file}: no job is called {match.Groups[1].Value}. Use one of {string.Join(", ", jobs)}");
            var words = match.Groups[2].Value.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            int split = Array.IndexOf(words, "--");
            checks.Add((match.Groups[1].Value, file, split < 0 ? words : words[..split], split < 0 ? [] : words[(split + 1)..], match.Groups[3].Value));
        }
        if (lines.Length == 0 && file.EndsWith("-smoke.cs")) unused.Add(file);
    }
    foreach (var job in jobs) Check.That(checks.Any(c => c.Job == job), $"no check belongs to {job}");

    if (args is ["--list"])
    {
        foreach (var check in checks.OrderBy(c => Array.IndexOf(jobs, c.Job)))
            Console.WriteLine($"{check.Job}\t{string.Join(' ', Line(check.File, check.Options, check.Arguments))}\t{check.Title}");
        Console.Error.WriteLine($"{checks.Count} checks. These have no CI line, so CI runs them from a workflow step or not at all:\n  {string.Join("\n  ", unused)}");
        return Task.CompletedTask;
    }
    Check.That(args.Length == 1 && jobs.Contains(args[0]), $"usage: dotnet run tests/ci.cs -- {string.Join(" | ", jobs)} | --list");

    var (results, failed) = (new List<string>(), new List<string>());
    bool github = Environment.GetEnvironmentVariable("GITHUB_ACTIONS") == "true";
    foreach (var check in checks.Where(c => c.Job == args[0]))
    {
        Console.WriteLine($"{(github ? "::group::" : "")}{check.Title} ({check.File})");
        var watch = Stopwatch.StartNew();
        int code = Start(Line(check.File, check.Options, check.Arguments));
        if (github) Console.WriteLine("::endgroup::");
        var result = $"{(code == 0 ? "passed" : "FAILED")} in {watch.Elapsed.TotalSeconds:0} s";
        Console.WriteLine($"{(code != 0 && github ? "::error::" : "")}{result}: {check.Title} ({check.File})");
        results.Add($"| {result} | `{check.File}` | {check.Title} |");
        // The other checks still run, so one run shows every failure.
        if (code != 0) failed.Add(check.File);
    }
    if (Environment.GetEnvironmentVariable("GITHUB_STEP_SUMMARY") is { Length: > 0 } summary)
        File.AppendAllText(summary, $"| Result | File | Check |\n| --- | --- | --- |\n{string.Join('\n', results)}\n");
    Check.That(failed.Count == 0, $"{failed.Count} of {results.Count} checks failed: {string.Join(", ", failed)}");
    Console.WriteLine($"All {results.Count} checks of {args[0]} passed");
    return Task.CompletedTask;
});

static string[] Line(string file, string[] options, string[] arguments) =>
    ["dotnet", "run", .. options, file, .. arguments.Length > 0 ? ["--", .. arguments] : Array.Empty<string>()];

// The check writes straight to this program's output, so a check that hangs still shows how far it came.
static int Start(string[] line)
{
    Console.Out.Flush();
    var start = new ProcessStartInfo(line[0], line[1..]) { WorkingDirectory = Repo.Root };
    foreach (var name in new[] { "MSBuildExtensionsPath", "MSBuildSDKsPath", "MSBUILD_EXE_PATH", "MSBuildLoadMicrosoftTargetsReadOnly" })
        start.Environment.Remove(name);
    using var process = Process.Start(start)!;
    process.WaitForExit();
    return process.ExitCode;
}
