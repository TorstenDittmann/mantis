namespace Mantis.Core;

public enum TextProblemKind
{
    /// <summary>The language lacks a text and shows its fallback instead.</summary>
    Missing,
    /// <summary>The language has a text that the game's own language does not, usually after a key was renamed.</summary>
    Unused,
    /// <summary>The placeholders differ from those of the game's own language or of the dialogue that fills them.</summary>
    Placeholders,
    /// <summary>A plural text lacks a form the language uses, and shows its form "other" instead.</summary>
    Plural
}

/// <summary>Something a translator should look at. The game runs with it.</summary>
public sealed record TextProblem(string Language, string Key, TextProblemKind Kind, string Detail);

/// <summary>
/// The texts of a game in every language. One table has no fallback: the language the game was written in. Pick the
/// player's with <see cref="In"/>. A catalog never changes, so sessions can share it.
/// </summary>
public sealed class TextCatalog
{
    private readonly Dictionary<string, TextTable> _tables = new(StringComparer.OrdinalIgnoreCase);

    public TextCatalog(params IEnumerable<TextTable> tables)
    {
        ArgumentNullException.ThrowIfNull(tables);
        var given = new Dictionary<string, TextTable>(StringComparer.OrdinalIgnoreCase);
        foreach (var table in tables)
            if (!given.TryAdd(table.Language, table)) throw new InvalidDataException($"The language '{table.Language}' appears twice.");
        var sources = given.Values.Where(static t => t.FallbackLanguage == null).ToArray();
        if (sources.Length != 1)
            throw new InvalidDataException(sources.Length == 0 ? "One language needs no 'fallback': the one the game was written in."
                : $"Only one language can go without a 'fallback'. Received {string.Join(", ", sources.Select(static t => t.Language))}.");
        foreach (var table in given.Values) Link(table, 0);
        Source = _tables[sources[0].Language];
        Tables = [Source, .. _tables.Values.Where(t => t != Source).OrderBy(static t => t.Language, StringComparer.Ordinal)];

        TextTable Link(TextTable table, int depth)
        {
            if (_tables.TryGetValue(table.Language, out var linked)) return linked;
            if (depth > given.Count) throw new InvalidDataException($"The fallbacks of '{table.Language}' run in a circle.");
            TextTable? next = null;
            if (table.FallbackLanguage is { } name)
                next = Link(given.GetValueOrDefault(name) ?? throw new InvalidDataException($"'{table.Language}' falls back to '{name}', which has no texts."), depth + 1);
            return _tables[table.Language] = table.Over(next);
        }
    }

    /// <summary>The language the game was written in. Every other language falls back to it in the end.</summary>
    public TextTable Source { get; }
    /// <summary>Every language, the game's own first and the others by their tag, for a language menu.</summary>
    public IReadOnlyList<TextTable> Tables { get; }

    /// <summary>
    /// The table for a language tag. <c>de-CH</c> takes <c>de</c> when there is no closer one. A language the game does
    /// not have, or null, gives <see cref="Source"/>.
    /// </summary>
    public TextTable In(string? language)
    {
        for (string tag = language?.Replace('_', '-') ?? ""; tag.Length > 0; tag = tag[..Math.Max(0, tag.LastIndexOf('-'))])
            if (_tables.TryGetValue(tag, out var table)) return table;
        return Source;
    }

    /// <summary>
    /// What a translator should look at, by language and key. A language that falls back to another translation, such as
    /// <c>de-AT</c> to <c>de</c>, may hold only the texts that differ.
    /// </summary>
    public IReadOnlyList<TextProblem> Check()
    {
        var problems = new List<TextProblem>();
        foreach (var table in Tables)
        {
            if (table.Fallback == Source)
                foreach (string key in Source.Keys)
                    if (table.Find(key) == null) problems.Add(new(table.Language, key, TextProblemKind.Missing, $"Shows the text of '{Source.Language}'."));
            foreach (string key in table.Keys)
            {
                var entry = table.Find(key)!;
                if (entry.By != null)
                {
                    var lacks = table.Plurals!.Forms.Where(f => entry.Forms[(int)f] == null).Select(static f => TextTable.FormNames[(int)f]).ToArray();
                    if (lacks.Length > 0) problems.Add(new(table.Language, key, TextProblemKind.Plural, $"Lacks {string.Join(", ", lacks)}."));
                }
                if (table == Source) continue;
                if (Source.Find(key) is not { } source)
                {
                    problems.Add(new(table.Language, key, TextProblemKind.Unused, $"'{Source.Language}' has no such text."));
                    continue;
                }
                SortedSet<string> has = entry.Names(), wants = source.Names();
                if (!has.SetEquals(wants))
                    problems.Add(new(table.Language, key, TextProblemKind.Placeholders, Difference(has, wants)));
            }
        }
        return [.. problems.OrderBy(static p => p.Language, StringComparer.Ordinal).ThenBy(static p => p.Kind).ThenBy(static p => p.Key, StringComparer.Ordinal)];
    }

    /// <summary>
    /// The same for a dialogue: placeholders in its texts that it does not fill. Throws InvalidDataException for a text
    /// that not even the game's own language has.
    /// </summary>
    public IReadOnlyList<TextProblem> Check(Dialogue dialogue)
    {
        ArgumentNullException.ThrowIfNull(dialogue);
        var problems = new List<TextProblem>();
        foreach (var (key, names, where) in dialogue.Texts)
        {
            if (Source.Find(key) is not { } entry) throw new InvalidDataException($"{where} uses the text '{key}', which '{Source.Language}' does not have.");
            var wants = entry.Names();
            if (!wants.IsSubsetOf(names))
                problems.Add(new(Source.Language, key, TextProblemKind.Placeholders, $"{where} does not fill {string.Join(", ", wants.Except(names))}."));
        }
        return problems;
    }

    private static string Difference(SortedSet<string> has, SortedSet<string> wants)
    {
        string[] lacks = [.. wants.Except(has)], extra = [.. has.Except(wants)];
        return string.Join(" ", new[]
        {
            lacks.Length > 0 ? $"Lacks {string.Join(", ", lacks)}." : "", extra.Length > 0 ? $"Has an unknown {string.Join(", ", extra)}." : ""
        }.Where(static s => s.Length > 0));
    }
}
