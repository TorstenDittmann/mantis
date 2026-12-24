// Exercise only disposable copies of the roadmap guides and handoffs.
// Usage: dotnet run tests/roadmap-smoke.cs
using System.Diagnostics;
using System.Runtime.CompilerServices;

var repository = Path.GetFullPath(Path.Combine(Path.GetDirectoryName(ThisFile())!, ".."));
var tool = Path.Combine(repository, "tools", "roadmap.cs");
var failures = 0;

Test("valid documents pass and stay unchanged", root =>
{
    var (index, first, _) = Fixture(root);
    var before = File.ReadAllText(index) + File.ReadAllText(first);
    var check = Run(root, "--check");
    Expect(check, 0, "valid");
    Expect(Run(root, "--check"), 0);
    Assert(before == File.ReadAllText(index) + File.ReadAllText(first), "check changed a document");
});

Test("checkboxes belong in GitHub issues", root =>
{
    var (index, first, _) = Fixture(root);
    foreach (var path in new[] { index, first })
    {
        var good = File.ReadAllText(path);
        foreach (var box in new[] { "- [ ] `TEST-02` Pending\n", "- [x] `TEST-03` Done [test](progress.md)\n", "  * [ ] nested\n" })
        {
            File.WriteAllText(path, good + box);
            Expect(Run(root, "--check"), 1, "GitHub issues");
        }
        File.WriteAllText(path, good);
    }
    Expect(Run(root, "--check"), 0);
});

Test("roadmap Markdown stays removed", root =>
{
    Fixture(root);
    var old = Directory.CreateDirectory(Path.Combine(root, "docs", "roadmap")).FullName;
    Expect(Run(root, "--check"), 1, "docs/roadmap is gone");
    Directory.Delete(old);
    File.WriteAllText(Path.Combine(root, "docs", "roadmap.md"), "# Roadmap\n");
    Expect(Run(root, "--check"), 1, "docs/roadmap is gone");
});

Test("broken links", root =>
{
    var (_, first, _) = Fixture(root);
    var good = File.ReadAllText(first);
    foreach (var (old, replacement, reason) in new[]
    {
        ("#guide", "#missing", "missing heading"), ("progress.md)", "missing.md)", "missing target"),
    })
    {
        File.WriteAllText(first, good.Replace(old, replacement));
        Expect(Run(root, "--check"), 1, reason);
    }
});

Test("handoff names and links", root =>
{
    var (_, _, handoff) = Fixture(root);
    Expect(Run(root, "--check"), 0);
    File.WriteAllText(handoff, "[gone](../missing.md)\n");
    Expect(Run(root, "--check"), 1, "missing target");
    File.Delete(handoff);
    foreach (var name in new[] { "TEST-01.md", "2026-12-18_Test.md", "18-12-2026-test.md" })
    {
        var bad = Path.Combine(root, "docs", "progress", name);
        File.WriteAllText(bad, "# Handoff\n");
        Expect(Run(root, "--check"), 1, "handoff name");
        File.Delete(bad);
    }
});

Test("links of the area files", root =>
{
    Fixture(root);
    var areas = Directory.CreateDirectory(Path.Combine(root, "docs", "areas")).FullName;
    var area = Path.Combine(areas, "test.md");
    File.WriteAllText(area, "# Test\n\n**Checks:** [the guide](../progress.md#guide).\n");
    Expect(Run(root, "--check"), 0);
    File.WriteAllText(area, "# Test\n\n**Checks:** [gone](../missing.md).\n");
    Expect(Run(root, "--check"), 1, "missing target");
});

Console.WriteLine(failures == 0 ? "roadmap: all tests passed" : $"roadmap: {failures} failed");
return failures == 0 ? 0 : 1;

void Test(string name, Action<string> body)
{
    var root = Directory.CreateTempSubdirectory("roadmap-").FullName;
    try
    {
        body(root);
        Console.WriteLine($"ok   {name}");
    }
    catch (Exception e)
    {
        failures++;
        Console.WriteLine($"FAIL {name}: {e.Message}");
    }
    finally
    {
        Directory.Delete(root, recursive: true);
    }
}

(string Index, string First, string Handoff) Fixture(string root)
{
    var docs = Directory.CreateDirectory(Path.Combine(root, "docs")).FullName;
    var index = Path.Combine(docs, "maintainers.md");
    File.WriteAllText(index, "# Maintainers\n\nSee [the plan](high-end-3d.md#area).\n");
    File.WriteAllText(Path.Combine(root, "AGENTS.md"), "# Guide\n");
    File.WriteAllText(Path.Combine(docs, "progress.md"), "# Progress\n\n## Guide\n");
    var handoffs = Directory.CreateDirectory(Path.Combine(docs, "progress")).FullName;
    File.WriteAllText(Path.Combine(handoffs, "README.md"), "# Handoffs\n");
    var handoff = Path.Combine(handoffs, "2026-12-18-test-01.md");
    File.WriteAllText(handoff, "**TEST-01.** See [the guide](../progress.md#guide).\n");
    var first = Path.Combine(docs, "high-end-3d.md");
    File.WriteAllText(first,
        "# Plan\n\n## Area\n\n`TEST-01` is tracked on GitHub. See [the guide](progress.md#guide).\n" +
        "- [Guide](progress.md)\n" +
        "```md\n- [x] `TEST-01` Fenced example\n```\n");
    return (index, first, handoff);
}

(int Code, string Output) Run(string root, string mode)
{
    var start = new ProcessStartInfo("dotnet", ["run", tool, "--", mode, "--root", root])
    {
        RedirectStandardOutput = true,
        RedirectStandardError = true,
    };
    using var process = Process.Start(start)!;
    var stderr = process.StandardError.ReadToEndAsync();
    var stdout = process.StandardOutput.ReadToEnd();
    process.WaitForExit();
    return (process.ExitCode, stdout + stderr.Result);
}

static void Expect((int Code, string Output) result, int code, string? message = null)
{
    if (result.Code != code || (message is not null && !result.Output.Contains(message)))
        throw new Exception($"expected exit {code}{(message is null ? "" : $" with '{message}'")}, got {result.Code}: {result.Output.Trim()}");
}

static void Assert(bool condition, string message)
{
    if (!condition)
        throw new Exception(message);
}

static string ThisFile([CallerFilePath] string path = "") => path;
