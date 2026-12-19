// Refresh the roadmap summary and validate the Markdown handoff.
// Usage: dotnet run tools/roadmap.cs -- [--check | --write] [--root <repository>]
using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;

string? mode = null;
var root = Path.GetFullPath(Path.Combine(Path.GetDirectoryName(ThisFile())!, ".."));
for (var i = 0; i < args.Length; i++)
{
    switch (args[i])
    {
        case "--check" or "--write" when mode is null: mode = args[i]; break;
        case "--root" when i + 1 < args.Length: root = Path.GetFullPath(args[++i]); break;
        default:
            Console.Error.WriteLine("usage: roadmap.cs [--check | --write] [--root <repository>]");
            return 2;
    }
}

try
{
    Console.WriteLine(Roadmap.Refresh(root, write: mode == "--write", check: mode == "--check"));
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
    const string Start = "<!-- progress:start -->", End = "<!-- progress:end -->";

    [GeneratedRegex(@"^- \[([ x])\] `([A-Z]+-[0-9]{2,})` (\S.*)$")] private static partial Regex Item();
    [GeneratedRegex(@"\[[^\]\n]+\]\(([^)]+)\)")] private static partial Regex Link();
    // One file per handoff, so parallel branches add files instead of editing the same lines.
    [GeneratedRegex(@"^[0-9]{4}-[0-9]{2}-[0-9]{2}-[a-z0-9]+(?:-[a-z0-9]+)*\.md$")] private static partial Regex Handoff();
    [GeneratedRegex(@"^```[^\n]*\n.*?^```[ \t]*$", RegexOptions.Multiline | RegexOptions.Singleline)] private static partial Regex Fence();
    [GeneratedRegex(@"^\s*[-*+]\s*(?:\[[^\]]?\](?!\()|`?[A-Z]+-[0-9]+)")] private static partial Regex ListEntry();
    [GeneratedRegex(@"^#{1,6} (.+)$", RegexOptions.Multiline)] private static partial Regex Heading();
    [GeneratedRegex(@"^([0-9]{2})-")] private static partial Regex AreaPrefix();

    static void Fail(string message) => throw new RoadmapException(message);

    // Do not count sample tasks or parse literal link syntax in fenced examples.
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

    public static string Refresh(string root, bool write = false, bool check = false)
    {
        var docs = Path.Combine(root, "docs");
        var index = Path.Combine(docs, "roadmap.md");
        var original = Read(index);
        var startAt = original.IndexOf(Start, StringComparison.Ordinal);
        var endAt = startAt < 0 ? -1 : original.IndexOf(End, startAt, StringComparison.Ordinal);
        var count = (string marker) => Regex.Matches(original, Regex.Escape(marker)).Count;
        if (count(Start) != 1 || count(End) != 1 || endAt < 0)
            Fail("Expected one ordered pair of progress markers in docs/roadmap.md");
        var before = original[..startAt];
        var after = original[(endAt + End.Length)..];

        var files = Directory.GetFiles(Path.Combine(docs, "roadmap"), "*.md").Order(StringComparer.Ordinal).ToArray();
        if (files.Length == 0)
            Fail("No checklists found in docs/roadmap");
        var table = new List<string> { "| Area | Verified | Open | First open item |", "| --- | ---: | ---: | --- |" };
        var ids = new HashSet<string>();
        var areas = new HashSet<int>();
        var total = 0;
        (int Done, int Open) release = default;
        foreach (var path in files)
        {
            var name = Path.GetFileName(path);
            var prefix = AreaPrefix().Match(name);
            if (!prefix.Success || !areas.Add(int.Parse(prefix.Groups[1].Value)))
                Fail($"{name} needs a unique two-digit area number");
            var area = int.Parse(prefix.Groups[1].Value);
            var contents = Read(path);
            var title = contents.Split('\n', 2)[0];
            if (!title.StartsWith("# ", StringComparison.Ordinal) || title[2..].Trim().Length == 0)
                Fail($"{name} needs a title");
            var done = 0;
            var pending = new List<string>();
            var lines = Prose(contents).Split('\n');
            for (var number = 1; number <= lines.Length; number++)
            {
                var line = lines[number - 1];
                // A list of related links is legal. Also flag an ID whose box was deleted.
                if (!ListEntry().IsMatch(line))
                    continue;
                var where = $"{name}:{number}";
                var match = Item().Match(line);
                if (!match.Success)
                    Fail($"{where} malformed checklist entry");
                var (state, key, description) = (match.Groups[1].Value, match.Groups[2].Value, match.Groups[3].Value);
                if (!ids.Add(key))
                    Fail($"{where} duplicate ID {key}");
                if (state == "x")
                {
                    if (!Link().Matches(description).Any(l => Split(l.Groups[1].Value).Path.Length > 0))
                        Fail($"{where} {key} needs an evidence link");
                    done++;
                }
                else
                    pending.Add(key);
            }
            if (done == 0 && pending.Count == 0)
                Fail($"{name} has no checklist entries");
            total += done;
            var next = pending.Count > 0 ? $"`{pending[0]}`" : "—";
            table.Add($"| [{title[2..]}](roadmap/{name}) | {done} | {pending.Count} | {next} |");
            if (area == 6)
            {
                release = (total, ids.Count - total);
                table.Add($"| **Release criteria** | **{release.Done}** | **{release.Open}** | |");
            }
        }
        if (!Enumerable.Range(1, 11).All(areas.Contains) || areas.Contains(0))
            Fail("Expected release areas 01–06 and high-end 3D areas 07–11");
        table.Add($"| **High-end 3D** | **{total - release.Done}** | **{ids.Count - total - release.Open}** | |");
        table.Add($"| **Total** | **{total}** | **{ids.Count - total}** | |");
        var summary = string.Join("\n", table);
        var updated = before + Start + "\n\n" + summary + "\n\n" + End + after;

        ValidateLinks(root, index, updated);
        IEnumerable<string> guides =
        [
            Path.Combine(root, "AGENTS.md"), Path.Combine(docs, "maintainers.md"), Path.Combine(docs, "progress.md"),
            .. Directory.GetFiles(docs, "beta*.md").Order(StringComparer.Ordinal), .. files,
        ];
        foreach (var path in guides)
            ValidateLinks(root, path, Read(path));
        foreach (var path in Directory.GetFiles(Path.Combine(docs, "progress")).Order(StringComparer.Ordinal))
        {
            var name = Path.GetFileName(path);
            if (name != "README.md" && !Handoff().IsMatch(name))
                Fail($"docs/progress/{name} needs a YYYY-MM-DD-topic.md handoff name");
            ValidateLinks(root, path, Read(path));
        }
        if (original != updated)
        {
            if (check)
                Fail("Stale progress table. Run dotnet run tools/roadmap.cs -- --write");
            if (write)
                File.WriteAllText(index, updated);
        }
        return summary;
    }
}
