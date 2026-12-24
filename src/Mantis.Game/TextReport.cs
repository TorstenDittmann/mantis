using Mantis.Core;

namespace Mantis.Game;

/// <summary>
/// The state of a game's translations as the command line reports it. <paramref name="Missing"/> counts the texts each
/// language lacks. <paramref name="Problems"/> lists at most <see cref="Limit"/> of all <paramref name="Total"/>.
/// </summary>
public sealed record TextReport(IReadOnlyList<string> Languages, int Texts, IReadOnlyDictionary<string, int> Missing, int Total, IReadOnlyList<TextReport.Problem> Problems)
{
    public const int Limit = 200;

    public sealed record Problem(string Language, string Kind, string Key, string Detail);

    /// <summary>The report over the core assets and their groups, or null for a game without texts.</summary>
    public static TextReport? Of(params IEnumerable<Assets> sets)
    {
        var all = sets.ToArray();
        var catalogs = all.Select(static a => a.OwnTexts).OfType<TextCatalog>().ToArray();
        if (catalogs.Length == 0) return null;
        var problems = all.SelectMany(static a => a.TextProblems).ToArray();
        string[] languages = [.. catalogs.SelectMany(static c => c.Tables).Select(static t => t.Language).Distinct()];
        return new(languages, catalogs.Sum(static c => c.Source.Keys.Count),
            languages.ToDictionary(static l => l, l => problems.Count(p => p.Language == l && p.Kind == TextProblemKind.Missing)), problems.Length,
            [.. problems.Take(Limit).Select(static p => new Problem(p.Language, p.Kind.ToString().ToLowerInvariant(), p.Key, p.Detail))]);
    }

    /// <summary>One warning per language and kind, short enough for a build log.</summary>
    public static IEnumerable<string> Warnings(params IEnumerable<Assets> sets) => sets.SelectMany(static a => a.TextProblems)
        .GroupBy(static p => (p.Language, p.Kind)).Select(static g =>
        {
            string keys = string.Join(", ", g.Take(5).Select(static p => p.Key)) + (g.Count() > 5 ? $" and {g.Count() - 5} more" : "");
            return $"Texts in '{g.Key.Language}': " + g.Key.Kind switch
            {
                TextProblemKind.Missing => $"{g.Count()} missing, shown in the fallback language: {keys}.",
                TextProblemKind.Unused => $"{g.Count()} that the game's own language does not have: {keys}.",
                TextProblemKind.Placeholders => $"{g.Count()} with other placeholders: {keys}.",
                _ => $"{g.Count()} without every plural form: {keys}."
            };
        });
}
