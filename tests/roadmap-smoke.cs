// Exercise only disposable checklist copies, including the split between release and 3D work.
// Usage: dotnet run tests/roadmap-smoke.cs
using System.Diagnostics;
using System.Runtime.CompilerServices;

const string Start = "<!-- progress:start -->", End = "<!-- progress:end -->";
var repository = Path.GetFullPath(Path.Combine(Path.GetDirectoryName(ThisFile())!, ".."));
var tool = Path.Combine(repository, "tools", "roadmap.cs");
var failures = 0;

Test("update is bounded and repeatable", root =>
{
    var (index, first, _) = Fixture(root);
    var source = File.ReadAllBytes(first);
    Expect(Run(root, "--check"), 1, "Stale");
    var written = Run(root, "--write");
    Expect(written, 0);
    var saved = File.ReadAllText(index);
    Assert(saved.StartsWith("Introduction\n") && saved.EndsWith("Conclusion\n"), "text outside the markers changed");
    foreach (var row in new[] { "**Release criteria** | **6** | **6**", "**High-end 3D** | **5** | **5**", "**Total** | **11** | **11**" })
        Assert(saved.Contains(row), $"missing {row}");
    var again = Run(root, "--write");
    var check = Run(root, "--check");
    Expect(check, 0);
    Assert(again.Output == check.Output && written.Output == check.Output, "summary is not repeatable");
    Assert(saved == File.ReadAllText(index), "second write changed the index");
    Assert(source.SequenceEqual(File.ReadAllBytes(first)), "checklist was modified");
});

Test("invalid evidence and malformed IDs", root =>
{
    var (index, first, _) = Fixture(root);
    var good = File.ReadAllText(first);
    foreach (var (old, replacement, reason) in new[]
    {
        ("NEXT-01", "TEST-11", "duplicate"), ("#guide", "#missing", "missing heading"),
        ("progress.md", "missing.md", "missing target"), ("[x]", "[~]", "malformed"),
        ("[test](../progress.md#guide)", "", "evidence"), ("[ ] ", "", "malformed"),
    })
    {
        File.WriteAllText(first, good.Replace(old, replacement));
        Expect(Run(root, "--write"), 1, reason);
    }
    Assert(File.ReadAllText(index).Contains("\nold\n"), "a failed refresh wrote the index");
});

Test("handoff names and links", root =>
{
    var (_, _, handoff) = Fixture(root);
    Expect(Run(root, "--write"), 0);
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

Test("omitted release area fails even during refresh", root =>
{
    var (_, first, _) = Fixture(root);
    File.Delete(first);
    Expect(Run(root, "--write"), 1, "Expected release areas");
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
    var docs = Path.Combine(root, "docs");
    var areas = Directory.CreateDirectory(Path.Combine(docs, "roadmap")).FullName;
    var index = Path.Combine(docs, "roadmap.md");
    File.WriteAllText(index, $"Introduction\n{Start}\nold\n{End}\nConclusion\n");
    foreach (var guide in new[] { Path.Combine(root, "AGENTS.md"), Path.Combine(docs, "maintainers.md"), Path.Combine(docs, "progress.md") })
        File.WriteAllText(guide, "# Guide\n");
    var handoffs = Directory.CreateDirectory(Path.Combine(docs, "progress")).FullName;
    File.WriteAllText(Path.Combine(handoffs, "README.md"), "# Handoffs\n");
    var handoff = Path.Combine(handoffs, "2026-12-18-test-01.md");
    File.WriteAllText(handoff, "**TEST-01.** See [the guide](../progress.md#guide).\n");
    for (var i = 1; i <= 11; i++)
        File.WriteAllText(Path.Combine(areas, $"{i:00}-test.md"),
            $"# Area {i}\n- [x] `TEST-{i:00}` Done [test](../progress.md#guide)\n" +
            $"- [ ] `NEXT-{i:00}` Pending\n- [Guide](../progress.md)\n" +
            "```md\n- [x] `TEST-01` Fenced example\n```\n");
    return (index, Path.Combine(areas, "01-test.md"), handoff);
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
