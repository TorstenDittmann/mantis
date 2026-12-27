using System.Text;
using System.Text.RegularExpressions;

namespace Mantis.Cli;

/// <summary>
/// The classes of the engine by name, with what their documentation comments say. It reads the engine source that a build
/// of the game would use, so it always fits the installed version.
/// </summary>
internal static class Api
{
    private static readonly Lazy<Dictionary<string, ApiSource.Kind>> Library = new(() =>
    {
        // Guides work without an engine beside them, so types may be missing but never stop an answer.
        try { return ApiSource.Load(GameProject.FindEngine(Directory.GetCurrentDirectory())); }
        catch (Exception e) when (e is ArgumentException or IOException or UnauthorizedAccessException) { return []; }
    });
    internal static IReadOnlyCollection<ApiSource.Kind> All => Library.Value.Values;

    /// <summary>A type with its members, one member of it, or null when the name is neither.</summary>
    internal static string? Read(string topic, bool all)
    {
        string name = Regex.Replace(topic.Replace('#', '.'), @"[<(`].*$", "").Trim();
        foreach (string space in (string[])["Mantis.Core.", "Mantis.Game.", "Mantis.Rendering.", "Mantis.Transport."])
            if (name.StartsWith(space, StringComparison.OrdinalIgnoreCase)) name = name[space.Length..];
        if (name.Length == 0) return null;
        if (Find(name) is { Count: > 0 } types) return string.Join("\n\n", types.Select(t => Describe(t, all)));
        int dot = name.LastIndexOf('.');
        if (dot <= 0 || Find(name[..dot]) is not { Count: > 0 } owners) return null;
        string member = name[(dot + 1)..];
        var found = owners.SelectMany(o => Members(o).Where(m => m.Name.Equals(member, StringComparison.OrdinalIgnoreCase)).Select(m => (Owner: o, Member: m))).ToArray();
        // What a game overrides is often declared further down.
        if (found.Length == 0 && Bases(owners[0]) is [var below, ..]) return Read($"{below}.{member}", all);
        if (found.Length == 0)
            throw new ArgumentException($"{owners[0].Name} has no public member '{member}'. It has {string.Join(", ", owners.SelectMany(Members).Select(m => m.Name).Distinct())}.");
        return string.Join("\n\n", found.Select(f => $"# {f.Owner.Name}.{f.Member.Name}\n\n```csharp\n{f.Member.Signature}\n```\n"
            + Block(ApiSource.Plain(f.Member.Doc)) + $"\n{f.Member.File}:{f.Member.Line}"));
    }

    private static List<ApiSource.Kind> Find(string name)
    {
        var same = All.Where(t => t.Name.Equals(name, StringComparison.OrdinalIgnoreCase)).ToList();
        // A nested type is known by its own name too.
        return same.Count > 0 ? same : [.. All.Where(t => t.Name.EndsWith("." + name, StringComparison.OrdinalIgnoreCase))];
    }

    /// <summary>Its own members and the extension methods that take it first.</summary>
    private static IEnumerable<ApiSource.Member> Members(ApiSource.Kind type) => type.Members.Concat(All.SelectMany(t => t.Members)
        .Where(m => Regex.IsMatch(m.Signature, $@"\(this {Regex.Escape(type.Name)}[<\s?]")));

    private static string Describe(ApiSource.Kind type, bool all)
    {
        var text = new StringBuilder($"# {type.Name}\n\n```csharp\nusing {type.Space};\n{type.Signature}\n```\n{Block(ApiSource.Plain(type.Doc))}");
        var members = Members(type).ToArray();
        bool brief = !all && members.Sum(m => m.Signature.Length + ApiSource.Plain(m.Doc).Length + 8) > Guides.Long;
        if (members.Length > 0) text.Append("\n## Members\n\n");
        foreach (var m in members)
        {
            string doc = ApiSource.Plain(m.Doc);
            if (brief && doc.Length > 0) doc = Guides.Sentence(doc);
            text.Append($"- `{m.Signature}`{(doc.Length > 0 ? " " + doc : "")}\n");
        }
        if (brief) text.Append($"\nOnly the first sentence of each comment is shown. Read one with {type.Name}.MEMBER, or everything with all.\n");
        var inner = All.Where(t => t.Name.StartsWith(type.Name + ".", StringComparison.Ordinal) && t.Space == type.Space).Select(t => t.Name).ToArray();
        if (inner.Length > 0) text.Append($"\nTypes in it: {string.Join(", ", inner)}\n");
        if (Bases(type) is { Length: > 0 } bases) text.Append($"\nIt also has the members of {string.Join(" and ", bases)}.\n");
        string[] uses = Guides.Mentions(type.Name);
        if (uses.Length > 0) text.Append($"\nRead how to use it: {string.Join(", ", uses)}\n");
        return text.Append($"\n{type.File}:{type.Line}").ToString();
    }

    private static string[] Bases(ApiSource.Kind type)
    {
        string signature = Regex.Replace(type.Signature, @"\([^()]*\)|<[^<>]*>", "");
        int colon = signature.IndexOf(':');
        return colon < 0 || type.Signature.StartsWith("public enum", StringComparison.Ordinal) ? [] :
            [.. signature[(colon + 1)..].Split(" where ")[0].Split(',').Select(b => b.Trim()).Where(b => All.Any(t => t.Name == b))];
    }

    /// <summary>The types whose name and comment have all words of a question, those with the words in their name first.</summary>
    internal static (string Topic, string Title, string Excerpt)[] Search(string[] words, int most) => words.Length == 0 ? [] :
        [.. Index.Value.Select(e => (e.Type, Named: words.Count(e.Name.Contains), All: words.All(w => e.Name.Contains(w) || e.Doc.Contains(w)), Extra: e.Name.Count))
            .Where(e => e.All && e.Named > 0).OrderByDescending(e => e.Named).ThenBy(e => e.Extra).ThenBy(e => e.Type.Name, StringComparer.Ordinal).Take(most)
            .Select(e => (e.Type.Name, $"{e.Type.Name}: a type in {e.Type.Space}", Guides.Sentence(ApiSource.Plain(e.Type.Doc))))];

    private static readonly Lazy<(ApiSource.Kind Type, HashSet<string> Name, HashSet<string> Doc)[]> Index = new(() =>
        [.. All.Select(t => (t, Guides.Words(t.Name).ToHashSet(), Guides.Words(ApiSource.Plain(t.Doc)).ToHashSet()))]);

    private static string Block(string text) => text.Length > 0 ? $"\n{text}\n" : "";
}
