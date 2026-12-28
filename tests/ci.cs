#!/usr/bin/env dotnet
// Run every check that belongs to one CI job. A check names its job in the comment at the top of its own file, so a new
// check never edits a list that other branches edit too:
//
//   // CI motion: Cross Gauntlet's lasers and blades and match every tick in WebAssembly
//   // CI headless (Storm) -c Release -- --headless: Sail The Storm and repeat its lightning strike headless
//
// The word after CI is a shard of .github/workflows/visuals.yml, or "headless" or "showcases" in headless.yml. Options
// for `dotnet run` come next, and the check's own arguments follow "--". A file may have several such lines.
//
//   // CI motion (Gauntlet): Cross Gauntlet's lasers and blades and match every tick in WebAssembly
//
// --quick leaves demo playthroughs (checks marked with a sample name and the showcases job) to manual
// and release runs. --since narrows engine checks to those affected by a change. --plan chooses whole jobs.
// Usage: dotnet run tests/ci.cs -- JOB | --plan | --list [--quick] [--since REVISION]
#:include Support/Check.cs
#:include Support/Command.cs
#:include Support/Repo.cs
#:property PublishAot=false
using System.Diagnostics;
using System.Text.Json;
using System.Text.RegularExpressions;
using Mantis.TestSupport;

return await Check.Run(() =>
{
    string[] cpu = ["headless", "showcases"];
    // Put the longest jobs first so they can start while runners are available.
    string[] visuals = ["games", "adventures", "environments", "post", "geometry", "weather", "scenes", "input", "export", "web", "materials", "motion", "lighting", "physics"];
    string[] jobs = [.. cpu, .. visuals];

    var checks = new List<(string Job, string? Sample, string File, string[] Options, string[] Arguments, string Title)>();
    var unused = new List<string>();
    foreach (var path in new[] { "tests", "tools" }.SelectMany(folder => Directory.GetFiles(Path.Combine(Repo.Root, folder), "*.cs"))
        .Where(path => Path.GetFileName(path) != "ci.cs").Order(StringComparer.Ordinal))
    {
        var file = Path.GetRelativePath(Repo.Root, path).Replace('\\', '/');
        var lines = File.ReadLines(path).TakeWhile(line => line.StartsWith("//")).Where(line => Regex.IsMatch(line, @"^//\s*CI\b")).ToArray();
        foreach (var line in lines)
        {
            // A line with a typo must not drop its check without a word.
            var match = Regex.Match(line, @"^// CI ([a-z]+)(?: \(([\w.]+)\))?((?: [^ :()]+)*): (\S.*)$");
            Check.That(match.Success, $"{file}: cannot read \"{line}\". Write \"// CI JOB: what it checks\" or \"// CI JOB (Sample): what it checks\"");
            Check.That(jobs.Contains(match.Groups[1].Value), $"{file}: no job is called {match.Groups[1].Value}. Use one of {string.Join(", ", jobs)}");
            var sample = match.Groups[2].Success ? match.Groups[2].Value : null;
            Check.That(sample is null || Directory.Exists(Path.Combine(Repo.Root, "samples", sample)), $"{file}: no sample is called {sample}");
            var words = match.Groups[3].Value.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            int split = Array.IndexOf(words, "--");
            checks.Add((match.Groups[1].Value, sample, file, split < 0 ? words : words[..split], split < 0 ? [] : words[(split + 1)..], match.Groups[4].Value));
        }
        if (lines.Length == 0 && file.EndsWith("-smoke.cs")) unused.Add(file);
    }
    foreach (var job in jobs) Check.That(checks.Any(c => c.Job == job), $"no check belongs to {job}");

    bool quick = args.Contains("--quick");
    if (quick) args = args.Where(a => a != "--quick").ToArray();
    int since = Array.IndexOf(args, "--since");
    string? revision = since >= 0 && since + 1 < args.Length ? args[since + 1] : null;
    string[] rest = revision is null ? args : [.. args[..since], .. args[(since + 2)..]];
    Check.That(rest.Length == 1 && (rest[0] is "--plan" or "--list" || jobs.Contains(rest[0])),
        $"usage: dotnet run tests/ci.cs -- {string.Join(" | ", jobs)} | --plan | --list [--quick] [--since REVISION]");
    var change = Change.Since(revision);
    var chosen = checks.Where(c => (!quick || c.Sample is null && c.Job != "showcases")
        && (cpu.Contains(c.Job) || change.Affects(c.File, c.Sample))).ToArray();

    if (rest[0] == "--list")
    {
        foreach (var check in chosen.OrderBy(c => Array.IndexOf(jobs, c.Job)))
            Console.WriteLine($"{check.Job}{(check.Sample is null ? "" : $" ({check.Sample})")}\t{string.Join(' ', Line(check.File, check.Options, check.Arguments))}\t{check.Title}");
        Console.Error.WriteLine($"{chosen.Length} checks. These have no CI line, so CI runs them from a workflow step or not at all:\n  {string.Join("\n  ", unused)}");
        return Task.CompletedTask;
    }

    if (rest[0] == "--plan")
    {
        // A whole job of a workflow runs when a script, a sample or a tool that its steps name has changed.
        var lines = new List<string>();
        bool steps = false;
        foreach (var name in new[] { "headless.yml", "visuals.yml" })
        {
            var text = File.ReadAllText(Path.Combine(Repo.Root, ".github", "workflows", name));
            foreach (Match job in Regex.Matches(text[text.IndexOf("\njobs:")..], @"^  ([a-z-]+):\n((?:(?:    .*|  #.*)?\n)*)", RegexOptions.Multiline))
                if (job.Groups[1].Value is var id and not "plan")
                {
                    bool runs = change.AffectsJob(id, job.Groups[2].Value);
                    steps |= runs && id == "software-rendering";
                    lines.Add($"{id}={(runs ? "true" : "false")}");
                }
        }
        // The export shard has steps of its own besides its checks.
        var shards = visuals.Where(job => job == "export" && steps || chosen.Any(c => c.Job == job));
        lines.Add($"shards={JsonSerializer.Serialize(shards)}");
        lines.Add($"suites={JsonSerializer.Serialize(cpu.Where(job => chosen.Any(c => c.Job == job)))}");
        if (quick) lines.Add("demos=manual or release only");
        Console.WriteLine($"{change.Reason}\n{string.Join('\n', lines)}");
        if (Environment.GetEnvironmentVariable("GITHUB_OUTPUT") is { Length: > 0 } outputs) File.AppendAllLines(outputs, lines);
        if (Environment.GetEnvironmentVariable("GITHUB_STEP_SUMMARY") is { Length: > 0 } page)
            File.AppendAllText(page, $"{change.Reason}\n\n```\n{string.Join('\n', lines)}\n```\n");
        return Task.CompletedTask;
    }

    var (results, failed) = (new List<string>(), new List<string>());
    bool github = Environment.GetEnvironmentVariable("GITHUB_ACTIONS") == "true";
    if (quick && rest[0] == "headless")
    {
        // Compile changed demos and their dependents without generating art or replaying entire games.
        foreach (var project in change.SampleProjects())
        {
            Console.WriteLine($"Building {project}");
            bool built = Command.Live("dotnet", "build", project, "-c", "Release") == 0;
            results.Add($"| {(built ? "passed" : "FAILED")} | `{Path.GetRelativePath(Repo.Root, project)}` | Build sample |");
            if (!built) failed.Add(project);
        }
    }
    foreach (var check in chosen.Where(c => c.Job == rest[0]))
    {
        Console.WriteLine($"{(github ? "::group::" : "")}{check.Title} ({check.File})");
        var watch = Stopwatch.StartNew();
        int code = Command.Live(Line(check.File, check.Options, check.Arguments));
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
    Console.WriteLine($"All {results.Count} checks of {rest[0]} passed. {change.Reason}");
    return Task.CompletedTask;
});

static string[] Line(string file, string[] options, string[] arguments) =>
    ["dotnet", "run", .. options, file, .. arguments.Length > 0 ? ["--", .. arguments] : Array.Empty<string>()];

/// <summary>The files that changed since a revision, and what they can affect.</summary>
sealed class Change
{
    private readonly HashSet<string> _samples = [];
    // Files in tests and tools that a check or a workflow may use, without their folders.
    private readonly List<string> _files = [];
    private bool _everything, _unitTests, _models;

    /// <summary>Whether every check of the engine has to run.</summary>
    public bool Engine { get; private set; }
    /// <summary>Whether anything but documents changed.</summary>
    public bool Code => Engine || _unitTests || _samples.Count > 0 || _files.Count > 0;
    public string Reason { get; private set; } = "Everything runs.";

    public IEnumerable<string> SampleProjects() => _samples
        .Select(name => Path.Combine(Repo.Root, "samples", name)).Where(Directory.Exists)
        .SelectMany(folder => Directory.GetFiles(folder, "*.csproj")).Order();

    public static Change Since(string? revision)
    {
        if (revision is null) return new Change { _everything = true, Engine = true };
        // Both names of a moved file count.
        var git = Command.Run("git", ["-c", "core.quotePath=false", "diff", "--name-only", "--no-renames", revision, "HEAD"]);
        Check.That(git.Code == 0, git.Error);
        var change = new Change();
        foreach (var path in git.Output.Split('\n', StringSplitOptions.RemoveEmptyEntries)) change.Add(path);
        // Some samples compile files of another one.
        var projects = Directory.GetDirectories(Path.Combine(Repo.Root, "samples"))
            .ToDictionary(folder => Path.GetFileName(folder)!, folder => string.Concat(Directory.GetFiles(folder, "*.csproj").Select(File.ReadAllText)));
        for (int count = -1; count != change._samples.Count;)
        {
            count = change._samples.Count;
            foreach (var (name, project) in projects)
                if (change._samples.Any(other => Regex.IsMatch(project, $@"\.\.[/\\]{Regex.Escape(other)}[/\\]"))) change._samples.Add(name);
        }
        if (change._everything) return change;
        if (!change.Engine)
            change.Reason = change.Code
                ? $"The engine did not change. Samples: {Names(change._samples)}. Tests and tools: {Names(change._files)}{(change._unitTests ? ", unit tests" : "")}."
                : "Only documents changed.";
        else change.Reason += $" Changed samples and dependents: {Names(change._samples)}.";
        return change;

        static string Names(IEnumerable<string> names) => names.Any() ? string.Join(", ", names.Order()) : "none";
    }

    private void Add(string path)
    {
        var parts = path.Split('/');
        if (parts[0] is "docs" or "website" || path is "LICENSE" or "README.md" or "AGENTS.md" ||
            parts[0] is "samples" or "tests" && path.EndsWith(".md")) return;
        if (parts[0] == "samples" && parts.Length > 2)
        {
            _samples.Add(parts[1]);
            _models |= parts[2] is "Art" or "Assets";
        }
        else if (path.StartsWith("tests/Mantis.Tests/")) _unitTests = true;
        // The showcases job always runs these.
        else if (path.StartsWith("tests/Examples/")) _files.Add("examples-smoke.cs");
        else if (parts[0] is "tests" or "tools" && parts.Length > 1 && parts[1] != "Support" && path != "tests/ci.cs")
            // A folder of fixtures or of a tool counts as one name.
            _files.Add(parts.Length == 2 ? parts[1] : parts[1] == "fixtures" ? parts[2] : parts[1] + "/");
        else if (parts[0] is "src" or "templates" or "benchmarks")
        {
            if (!Engine) Reason = $"Every engine check runs because of {path}.";
            Engine = true;
        }
        else
        {
            // The workflows, this program, the support library, the pinned tools and whatever is new here.
            if (!_everything) Reason = $"Everything runs because of {path}.";
            _everything = Engine = true;
        }
    }

    /// <summary>Whether a check has to run. A check of one sample does not run for the engine alone.</summary>
    public bool Affects(string script, string? sample)
    {
        if (_everything || Engine && sample is null) return true;
        var (name, stem) = (Path.GetFileName(script), Path.GetFileNameWithoutExtension(script));
        if (stem.EndsWith("-smoke")) stem = stem[..^"-smoke".Length];
        // A check comes with files of the same name, such as fog-box-smoke.cs, fog-box-fixture.cs and fog-box-probe.mjs.
        string[] own = [.. Directory.GetFiles(Path.Combine(Repo.Root, Path.GetDirectoryName(script)!))
            .Where(path => Path.GetFileName(path) == name || Path.GetFileName(path) == stem + ".cs" ||
                path.EndsWith(".cs") && Path.GetFileName(path).StartsWith(stem + "-") && !Path.GetFileName(path).EndsWith("-smoke.cs"))];
        if (_files.Any(file => file.StartsWith(stem + "-") || file == stem + ".cs" || file == name)) return true;
        return sample is not null && _samples.Contains(sample) || own.Any(path => Uses(File.ReadAllText(path)));
    }

    /// <summary>Whether a job of a workflow has to run, from the text of its steps.</summary>
    public bool AffectsJob(string name, string steps)
    {
        if (Engine) return true;
        if (name == "linux") return Code;
        if (name == "sculta" && _models || _unitTests && steps.Contains("dotnet test") || Uses(steps)) return true;
        return Regex.Matches(steps, @"\b(?:tests|tools|benchmarks)/[\w-]+\.cs\b").Select(match => match.Value).Where(file => file != "tests/ci.cs")
            .Select(file => Path.Combine(Repo.Root, file)).Any(path => File.Exists(path) && Uses(File.ReadAllText(path)));
    }

    // Look for the name of a changed sample or script. A mention in a comment runs a check too often, never too rarely.
    private bool Uses(string text) =>
        _files.Any(file => Regex.IsMatch(text, $@"(?<![\w-]){Regex.Escape(file.TrimEnd('/'))}(?![\w-])")) ||
        _samples.Any(sample => Regex.IsMatch(text, $@"samples[^\w]{{1,6}}{Regex.Escape(sample)}(?!\w)|""{Regex.Escape(sample)}"""));
}
