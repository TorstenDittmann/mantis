using System.Reflection;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace Mantis.Cli;

/// <summary>
/// The guides and examples of this exact version, embedded in the tool. A game outside the engine's repository, and the
/// agent that works on it, can list, search and read them without a checkout or a network.
/// </summary>
internal static partial class Guides
{
    private const string Usage = "docs [GUIDE[#SECTION] | TYPE[.MEMBER] | search WORDS] [--all] [--json]";
    /// <summary>A longer guide answers with its introduction and its sections, unless the caller asks for all of it.</summary>
    internal const int Long = 12000;
    private const int Hits = 8;

    internal sealed record Section(string Id, string Heading, int Level, string Text);
    internal sealed record Guide(string Name, string Title, string Summary, bool Example, string Text, Section[] Sections);

    private static readonly Lazy<Guide[]> Library = new(Load);
    internal static IReadOnlyList<Guide> All => Library.Value;

    internal static int Execute(string[] args, TextWriter output)
    {
        bool json = Take("--json"), all = Take("--all");
        if (args.FirstOrDefault(a => a.StartsWith("--", StringComparison.Ordinal)) is { } unknown)
            throw new ArgumentException($"Unknown option '{unknown}'. Expected {Usage}.");
        switch (args)
        {
            case []:
                Write(new { version = Command.PackageVersion, guides = All.Where(g => !g.Example).Select(Entry), examples = All.Where(g => g.Example).Select(Entry) }, List());
                return 0;
            case ["search", .. var words] when words.Length > 0:
                var found = Search(string.Join(' ', words));
                string? note = Doubt(string.Join(' ', words));
                string results = string.Join("\n\n", found.Select(f => $"{f.Topic}\n  {f.Title}\n  {f.Excerpt}"));
                Write(note == null ? new { found = found.Select(Hit) } : new { note, found = found.Select(Hit) },
                    string.Join("\n\n", new[] { note, results }.Where(t => !string.IsNullOrEmpty(t))));
                return found.Length > 0 ? 0 : 1;
            case [var topic]:
                string text = Read(topic, all);
                Write(new { topic, text }, text);
                return 0;
            default:
                throw new ArgumentException($"Expected {Usage}.");
        }

        bool Take(string option)
        {
            int at = Array.IndexOf(args, option);
            if (at >= 0) args = [.. args[..at], .. args[(at + 1)..]];
            return at >= 0;
        }
        void Write(object data, string text) => output.WriteLine(json ? JsonSerializer.Serialize(data) : text);
        static object Hit((string Topic, string Title, string Excerpt) f) => new { topic = f.Topic, title = f.Title, excerpt = f.Excerpt };
        static object Entry(Guide g) => new { name = g.Name, summary = g.Summary };
    }

    private static string List()
    {
        var text = new StringBuilder("Read one with 'mantis docs NAME', find one with 'mantis docs search WORDS'. The name of a class works too.\n\nExamples, each a whole game in one file:\n");
        foreach (var g in All.Where(g => g.Example)) text.Append($"  {g.Name,-28} {g.Summary}\n");
        text.Append("\nGuides:\n");
        foreach (var g in All.Where(g => !g.Example)) text.Append($"  {g.Name,-28} {g.Title}\n");
        return text.ToString().TrimEnd();
    }

    /// <summary>One guide, one of its sections with everything below it, or an example's source.</summary>
    internal static string Read(string topic, bool all = false)
    {
        string[] parts = topic.Split('#', 2);
        string name = parts[0].EndsWith(".md", StringComparison.Ordinal) ? parts[0][..^3] : parts[0];
        var guide = All.FirstOrDefault(g => g.Name.Equals(name, StringComparison.OrdinalIgnoreCase));
        if (guide == null)
        {
            if (Api.Read(topic, all) is { } type) return type;
            var near = Search(name).Select(f => f.Topic).Take(3).ToArray();
            throw new ArgumentException($"No guide or type named '{name}'." + (near.Length > 0 ? $" Did you mean {string.Join(", ", near)}?" : "")
                + " Run docs without arguments for the whole list.");
        }
        if (parts.Length == 2)
        {
            int at = Array.FindIndex(guide.Sections, s => s.Id == parts[1].ToLowerInvariant());
            if (at < 0) throw new ArgumentException($"No section '{parts[1]}' in {guide.Name}. It has {string.Join(", ", guide.Sections.Skip(1).Select(s => s.Id))}.");
            int level = guide.Sections[at].Level;
            return string.Join("\n\n", guide.Sections[at..].TakeWhile((s, i) => i == 0 || s.Level > level).Select(s => s.Text)).Trim();
        }
        if (all || guide.Example || guide.Text.Length <= Long) return guide.Text;
        return guide.Sections[0].Text.Trim() + $"\n\nThis guide is long. Read one section with its name, or all {guide.Text.Length / 1000} KB with all.\n"
            + string.Concat(guide.Sections.Skip(1).Select(s => $"\n{new string(' ', 2 * (s.Level - 2))}- {guide.Name}#{s.Id}: {s.Heading}"));
    }

    /// <summary>Rank sections by the words they share with a question. Rare words, titles and headings count most.</summary>
    internal static (string Topic, string Title, string Excerpt)[] Search(string question)
    {
        string[] words = [.. Words(question).Where(w => !Common.Contains(w)).Distinct()];
        if (words.Length == 0) return [];
        var index = Index.Value;
        var found = new List<(double Score, Entry Entry)>();
        foreach (var entry in index.Entries)
        {
            double score = 0;
            int matched = 0;
            foreach (string word in words)
            {
                double best = 0;
                foreach (string same in Same.TryGetValue(word, out var others) ? [word, .. others] : new[] { word })
                {
                    if (!index.Rarity.TryGetValue(same, out double rarity)) continue;
                    double count = entry.Body.GetValueOrDefault(same);
                    double body = count * 2.2 / (count + 1.2 * (.25 + .75 * entry.Length / index.Average));
                    best = Math.Max(best, rarity * (body + (entry.Heading.Contains(same) ? 2.5 : 0) + (entry.Title.Contains(same) ? 2 : 0)));
                }
                if (best <= 0) continue;
                matched++;
                score += best;
            }
            if (matched > 0) found.Add((score * matched / words.Length, entry));
        }
        // Several sections of one guide would hide the others.
        var types = Api.Search(words, 3);
        return [.. found.OrderByDescending(f => f.Score).ThenBy(f => f.Entry.Guide.Name, StringComparer.Ordinal)
            .GroupBy(f => f.Entry.Guide).SelectMany(g => g.Take(2)).OrderByDescending(f => f.Score).Take(Hits - types.Length).Select(f =>
            {
                var (guide, section) = (f.Entry.Guide, f.Entry.Section);
                bool top = section == guide.Sections[0];
                return (top ? guide.Name : $"{guide.Name}#{section.Id}", top ? guide.Title : $"{guide.Title}: {section.Heading}",
                    guide.Example ? guide.Summary : Excerpt(section.Text, words));
            }), .. types];
    }

    /// <summary>The sections and examples that name a type most often.</summary>
    internal static string[] Mentions(string type)
    {
        var word = new Regex($@"\b{Regex.Escape(type)}\b");
        return [.. All.SelectMany(g => g.Sections.Select(s => (Topic: s == g.Sections[0] ? g.Name : $"{g.Name}#{s.Id}", Count: word.Count(s.Text), g)))
            .Where(m => m.Count > 0).GroupBy(m => m.g).Select(g => g.MaxBy(m => m.Count)).OrderByDescending(m => m.Count).Take(5).Select(m => m.Topic)];
    }

    /// <summary>
    /// Says so when the results miss the point of a question: a word that no guide has, or no section that has most of the
    /// words. Otherwise an agent takes the nearest guide for an answer, or for a sign that the engine has nothing.
    /// </summary>
    internal static string? Doubt(string question)
    {
        string[] asked = [.. Words(question).Where(w => !Common.Contains(w)).Distinct()];
        var index = Index.Value;
        string[] Forms(string word) => Same.TryGetValue(word, out var others) ? [word, .. others] : [word];
        if (Api.Search(asked, 1).Length > 0) return null;
        string[] missing = [.. asked.Where(w => !Forms(w).Any(index.Rarity.ContainsKey))];
        if (asked.Length == 0 || missing.Length == asked.Length)
            return "Nothing found. Try other words, or run docs without arguments for the whole list.";
        const string Next = " If the results below do not fit, Mantis may have no ready system for it, and a few lines of game code are the way. The guide recipes has some for common needs.";
        if (missing.Length > 0) return $"No guide mentions {string.Join(" or ", missing.Select(m => $"'{Original(question, m)}'"))}.{Next}";
        double most = index.Entries.Max(e => (double)asked.Count(w => Forms(w).Any(f => e.Body.ContainsKey(f) || e.Title.Contains(f) || e.Heading.Contains(f))));
        return most / asked.Length <= .5 ? "No guide is about all of this." + Next : null;
    }

    private static string Original(string question, string stem) =>
        Token().Matches(question).Select(m => m.Value).FirstOrDefault(w => Words(w).Contains(stem)) ?? stem;

    private sealed record Entry(Guide Guide, Section Section, HashSet<string> Title, HashSet<string> Heading, Dictionary<string, int> Body, int Length);

    private static readonly Lazy<(Entry[] Entries, Dictionary<string, double> Rarity, double Average)> Index = new(() =>
    {
        var entries = All.SelectMany(g => g.Sections.Select(s =>
        {
            string[] body = [.. Words(s.Text)];
            return new Entry(g, s, [.. Words($"{g.Name} {g.Title} {(g.Example ? g.Summary : "")}")], [.. Words(s.Heading)],
                body.CountBy(w => w).ToDictionary(), body.Length);
        })).ToArray();
        var rarity = entries.SelectMany(e => e.Body.Keys.Union(e.Title).Union(e.Heading)).CountBy(w => w)
            .ToDictionary(w => w.Key, w => Math.Log(1 + (entries.Length - w.Value + .5) / (w.Value + .5)));
        return (entries, rarity, entries.Average(e => (double)e.Length));
    });

    private static readonly HashSet<string> Common = [.. Words("a an and are as at be by can do does for from game have how i in into is it make mantis my of on or should that the this to use want what when where which with you your")];

    // What people call things that the guides call something else.
    private static readonly Dictionary<string, string[]> Same = new[]
    {
        "enemy monster npc guard zombie:ai perception guard behavior", "see sees vision spot:sight perception", "pathfinding path:navigation route",
        "gamepad joystick:controller", "hitbox collide collider collision:collider collision contact", "cutscene cinematic:timeline cutscene",
        "texture:map texture", "procedural generate generated random:seed code noise procedural", "roguelike dungeon:dungeon seed", "score hud:hud", "volume:volume mix",
        "music song soundtrack:music", "sfx:sound", "night dark:night lamp", "fps:person", "vehicle car:vehicle car", "destroy destruction:break breakable destruction",
        "ocean lake swim:water sea swim", "ladder ledge:climb ledge", "humanoid human person:figure person character", "sword melee punch attack hit:blow impact hit",
        "multiplayer coop:multiplayer online", "checkpoint progress:save saves", "respawn die death lose:death died restart", "life lives hitpoint hp:health", "loot collect collectible pickup coin:item pick", "backpack bag:inventory", "highscore leaderboard:score best", "spawn spawner wave:wave monster", "potion heal:health item", "unlock lock locked:key door", "sidescroller tilemap:platformer tile", "bullet shoot gun projectile weapon:shot shoot raycast", "charactercontroller:capsule character",
        "gravity jump:jump", "sunset sunrise:day sun", "atmosphere mood ambience ambiance:atmosphere fog ambience", "fun polish juice juicy:feel fun"
    }.SelectMany(line => line.Split(':')[0].Split(' ').Select(from => (From: Stem(from), To: line.Split(':')[1].Split(' ').Select(Stem).ToArray())))
        .DistinctBy(p => p.From).ToDictionary(p => p.From, p => p.To);

    // "RigidWorld" is found by its own name and by "rigid" and "world", and "climbing" and "climbs" by "climb".
    internal static IEnumerable<string> Words(string text)
    {
        foreach (Match match in Token().Matches(text))
        {
            string whole = match.Value.ToLowerInvariant();
            yield return Stem(whole);
            if (Hump().Matches(match.Value) is { Count: > 1 } parts)
                foreach (Match part in parts) yield return Stem(part.Value.ToLowerInvariant());
        }
    }

    private static string Stem(string word)
    {
        if (word.Length > 5 && word.EndsWith("ies", StringComparison.Ordinal)) return word[..^3] + "y";
        foreach (string end in (string[])["ing", "ed", "es", "s"])
            if (word.Length > end.Length + 2 && word.EndsWith(end, StringComparison.Ordinal) && !word.EndsWith("ss", StringComparison.Ordinal))
            {
                word = word[..^end.Length];
                if (end is "ing" or "ed" && word.Length > 3 && word[^1] == word[^2] && word[^1] is not ('l' or 's')) word = word[..^1];
                break;
            }
        return word.Length > 3 && word[^1] == 'e' ? word[..^1] : word;
    }

    private static string Excerpt(string text, string[] words)
    {
        bool code = false;
        string best = "";
        int most = -1;
        foreach (string line in text.Split('\n').Skip(1))
        {
            if (line.StartsWith("```", StringComparison.Ordinal)) code = !code;
            if (code || line.Length < 20 || line[0] is '`' or '#' || line.StartsWith("| ---", StringComparison.Ordinal)) continue;
            int count = Words(line).Intersect(words).Count();
            if (count > most) (best, most) = (line, count);
        }
        best = Links().Replace(best, "$1").Trim('|', ' ', '-');
        return best.Length > 240 ? best[..best.LastIndexOf(' ', 240)] + " …" : best;
    }

    private static Guide[] Load()
    {
        var assembly = typeof(Guides).Assembly;
        var guides = new List<Guide>();
        foreach (string resource in assembly.GetManifestResourceNames().Order(StringComparer.Ordinal))
        {
            bool example = resource.StartsWith("examples/", StringComparison.Ordinal);
            if (!example && !resource.StartsWith("docs/", StringComparison.Ordinal)) continue;
            using var reader = new StreamReader(assembly.GetManifestResourceStream(resource)!);
            string text = reader.ReadToEnd().ReplaceLineEndings("\n").Trim();
            string file = Path.GetFileNameWithoutExtension(resource);
            guides.Add(example ? Example(file, text) : Parse(file, text));
        }
        return [.. guides];
    }

    // An example starts with a comment. Its first sentence says what it shows.
    private static Guide Example(string file, string text)
    {
        string comment = string.Join(' ', text.Split('\n').TakeWhile(l => l.StartsWith("//", StringComparison.Ordinal)).Select(l => l[2..].Trim()));
        string name = "example-" + file, summary = comment[..(comment.IndexOf(". ", StringComparison.Ordinal) is > 0 and var end ? end + 1 : comment.Length)];
        return new(name, $"Example: {file.Replace('-', ' ')}", summary, true, text, [new("", file.Replace('-', ' '), 1, text)]);
    }

    internal static Guide Parse(string name, string text)
    {
        text = Local(text);
        var sections = new List<Section>();
        var body = new StringBuilder();
        string heading = name;
        int level = 1;
        bool code = false;
        foreach (string line in text.Split('\n'))
        {
            if (line.StartsWith("```", StringComparison.Ordinal)) code = !code;
            if (!code && Heading().Match(line) is { Success: true } match)
            {
                if (body.Length > 0) Close();
                (level, heading) = (match.Groups[1].Length, Links().Replace(match.Groups[2].Value, "$1").Replace("`", ""));
            }
            body.Append(line).Append('\n');
        }
        Close();
        string summary = sections[0].Text.Split('\n').Skip(1).FirstOrDefault(l => l.Length > 0 && char.IsLetter(l[0])) ?? "";
        return new(name, sections[0].Heading, Sentence(Links().Replace(summary, "$1")), false, text, [.. sections]);

        void Close()
        {
            string id = Slug(heading);
            int same = sections.Count(s => s.Id == id || s.Id.StartsWith(id + "-", StringComparison.Ordinal) && int.TryParse(s.Id[(id.Length + 1)..], out _));
            sections.Add(new(same == 0 ? id : $"{id}-{same}", heading, level, body.ToString().Trim()));
            body.Clear();
        }
    }

    // Pictures are not in the package. Examples have a name here. Other links out of docs/ lead to the source of this version.
    private static string Local(string text)
    {
        text = Examples().Replace(Pictures().Replace(text, ""), "](example-$1)");
        return Outside().Replace(text, $"](https://github.com/TorstenDittmann/mantis/blob/v{Command.PackageVersion}/");
    }

    internal static string Sentence(string text) => End().Match(text) is { Success: true } end ? text[..(end.Index + 1)] : text;

    // The anchors that GitHub gives to headings, which the guides already link to.
    private static string Slug(string heading) =>
        string.Concat(heading.ToLowerInvariant().Where(c => char.IsLetterOrDigit(c) || c is ' ' or '-' or '_')).Replace(' ', '-');

    [GeneratedRegex("[A-Za-z][A-Za-z0-9]+|[0-9]+[A-Za-z]+")] private static partial Regex Token();
    [GeneratedRegex("[A-Z]?[a-z0-9]+|[A-Z]+(?![a-z])")] private static partial Regex Hump();
    [GeneratedRegex(@"^(#{1,6}) (.+)$")] private static partial Regex Heading();
    [GeneratedRegex(@"\[([^\]]*)\]\([^)]*\)")] private static partial Regex Links();
    [GeneratedRegex(@"^!\[[^\]]*\]\([^)]*\)\n?", RegexOptions.Multiline)] private static partial Regex Pictures();
    [GeneratedRegex(@"\]\(\.\./examples/([a-z0-9-]+)\.cs\)")] private static partial Regex Examples();
    [GeneratedRegex(@"\]\(\.\./")] private static partial Regex Outside();
    [GeneratedRegex(@"[.:](\s|$)")] private static partial Regex End();
}
