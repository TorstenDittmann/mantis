// Validate the roadmap guides and handoffs. Roadmap items live as GitHub issues.
// Usage: dotnet run tools/roadmap.cs -- [--check] [--root <repository>]
using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;

var root = Path.GetFullPath(Path.Combine(Path.GetDirectoryName(ThisFile())!, ".."));
for (var i = 0; i < args.Length; i++)
{
    switch (args[i])
    {
        case "--check": break;
        case "--root" when i + 1 < args.Length: root = Path.GetFullPath(args[++i]); break;
        default:
            Console.Error.WriteLine("usage: roadmap.cs [--check] [--root <repository>]");
            return 2;
    }
}

try
{
    Console.WriteLine(Roadmap.Check(root));
    return 0;
}
catch (Exception e) when (e is RoadmapException or IOException)
{
    Console.Error.WriteLine(e.Message);
    return 1;
}

static string ThisFile([CallerFilePath] string path = "") => path;

sealed class RoadmapException(string message) : Exception(message);

static partial class Roadmap
{
    // Status lives on GitHub. A checkbox in a roadmap document brings back the merge conflicts.
    [GeneratedRegex(@"^\s*[-*+]\s*\[[ xX~]?\](?!\()")] private static partial Regex Checkbox();
    [GeneratedRegex(@"\[[^\]\n]+\]\(([^)]+)\)")] private static partial Regex Link();
    // One file per handoff, so parallel branches add files instead of editing the same lines.
    [GeneratedRegex(@"^[0-9]{4}-[0-9]{2}-[0-9]{2}-[a-z0-9]+(?:-[a-z0-9]+)*\.md$")] private static partial Regex Handoff();
    [GeneratedRegex(@"^```[^\n]*\n.*?^```[ \t]*$", RegexOptions.Multiline | RegexOptions.Singleline)] private static partial Regex Fence();
    [GeneratedRegex(@"^#{1,6} (.+)$", RegexOptions.Multiline)] private static partial Regex Heading();

    static void Fail(string message) => throw new RoadmapException(message);

    // Do not flag checkboxes or parse literal link syntax in fenced examples.
    static string Prose(string markdown) =>
        Fence().Replace(markdown, m => new string('\n', m.Value.Count(c => c == '\n')));

    static string Read(string path) => File.ReadAllText(path).ReplaceLineEndings("\n");

    static string Relative(string root, string path) => Path.GetRelativePath(root, path).Replace('\\', '/');

    // Mirrors a URL split: the path drops any scheme, host, query and fragment.
    static (string Path, string Fragment) Split(string link)
    {
        var hash = link.IndexOf('#');
        var (rest, fragment) = hash < 0 ? (link, "") : (link[..hash], link[(hash + 1)..]);
        var query = rest.IndexOf('?');
        if (query >= 0)
            rest = rest[..query];
        if (External(rest))
        {
            var slash = rest.IndexOf('/', rest.IndexOf("//", StringComparison.Ordinal) + 2);
            rest = slash < 0 ? "" : rest[slash..];
        }
        return (rest, fragment);
    }

    static bool External(string link) =>
        link.StartsWith("http://", StringComparison.Ordinal) || link.StartsWith("https://", StringComparison.Ordinal);

    static void ValidateLinks(string root, string source, string contents)
    {
        foreach (Match match in Link().Matches(Prose(contents)))
        {
            var link = match.Groups[1].Value;
            if (External(link))
                continue;
            var (target, fragment) = Split(link);
            var path = target.Length > 0
                ? Path.GetFullPath(Path.Combine(Path.GetDirectoryName(source)!, Uri.UnescapeDataString(target)))
                : source;
            var inside = path == root || path.StartsWith(root + Path.DirectorySeparatorChar, StringComparison.Ordinal);
            if (!inside || !Path.Exists(path))
                Fail($"{Relative(root, source)} has a missing target {link}");
            if (fragment.Length > 0 && Path.GetExtension(path) == ".md")
            {
                var slugs = Heading().Matches(Read(path))
                    .Select(h => Regex.Replace(h.Groups[1].Value.ToLowerInvariant(), @"[^\w -]", "").Replace(' ', '-'))
                    .ToHashSet();
                if (!slugs.Contains(Uri.UnescapeDataString(fragment)))
                    Fail($"{Relative(root, source)} has a missing heading {link}");
            }
        }
    }

    public static string Check(string root)
    {
        var docs = Path.Combine(root, "docs");
        if (Path.Exists(Path.Combine(docs, "roadmap")) || Path.Exists(Path.Combine(docs, "roadmap.md")))
            Fail("docs/roadmap is gone. Track roadmap items as GitHub issues labelled roadmap");
        // Pages that describe roadmap areas. They hold goals and guidance, never status.
        string[] plans = [.. new[] { "maintainers.md", "releases.md", "high-end-3d.md" }
            .Select(name => Path.Combine(docs, name)).Where(Path.Exists)];
        foreach (var path in plans)
        {
            var lines = Prose(Read(path)).Split('\n');
            for (var number = 1; number <= lines.Length; number++)
                if (Checkbox().IsMatch(lines[number - 1]))
                    Fail($"{Relative(root, path)}:{number} has a checkbox. Track roadmap items as GitHub issues labelled roadmap");
        }
        IEnumerable<string> guides =
        [
            Path.Combine(root, "AGENTS.md"), Path.Combine(docs, "progress.md"),
            .. new[] { "install.md", "changes.md", "upgrades.md", "feedback.md" }.Select(name => Path.Combine(docs, name)).Where(Path.Exists), .. plans,
        ];
        foreach (var path in guides)
            ValidateLinks(root, path, Read(path));
        // One file per area of the engine, for the same reason as the handoffs.
        var areas = Path.Combine(docs, "areas");
        if (Directory.Exists(areas))
            foreach (var path in Directory.GetFiles(areas, "*.md").Order(StringComparer.Ordinal))
                ValidateLinks(root, path, Read(path));
        var handoffs = 0;
        foreach (var path in Directory.GetFiles(Path.Combine(docs, "progress")).Order(StringComparer.Ordinal))
        {
            var name = Path.GetFileName(path);
            if (name != "README.md" && !Handoff().IsMatch(name))
                Fail($"docs/progress/{name} needs a YYYY-MM-DD-topic.md handoff name");
            ValidateLinks(root, path, Read(path));
            handoffs++;
        }
        return $"roadmap: {plans.Length} guides and {handoffs} handoff files are valid";
    }
}
