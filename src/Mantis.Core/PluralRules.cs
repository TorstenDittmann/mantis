namespace Mantis.Core;

/// <summary>A plural form of Unicode CLDR. Which numbers take which form depends on the language.</summary>
public enum PluralForm { Zero, One, Two, Few, Many, Other }

/// <summary>
/// The plural forms of whole numbers in one language, after the cardinal rules of Unicode CLDR. They are built in, so a
/// browser without language data picks the same words as a desktop. See docs/dialogue.md.
/// </summary>
public sealed class PluralRules
{
    private readonly Func<ulong, PluralForm> _rule;

    private PluralRules(Func<ulong, PluralForm> rule, params PluralForm[] forms)
    {
        _rule = rule;
        Forms = Array.AsReadOnly(forms);
    }

    /// <summary>
    /// The forms a translation needs. It leaves out the French, Spanish, Italian, Portuguese and Catalan form for whole
    /// millions, which reads <see cref="PluralForm.Other"/> when a text has no words for it.
    /// </summary>
    public IReadOnlyList<PluralForm> Forms { get; }

    /// <summary>The form for a count. A negative number takes the form of its amount.</summary>
    public PluralForm Of(long count) => _rule(count < 0 ? 0ul - (ulong)count : (ulong)count);

    /// <summary>
    /// The rules for a language tag such as <c>de</c> or <c>pt-PT</c>, or null for a language without built-in rules. Only
    /// the language counts, except for European Portuguese.
    /// </summary>
    public static PluralRules? For(string language)
    {
        ArgumentException.ThrowIfNullOrEmpty(language);
        string tag = language.Replace('_', '-').ToLowerInvariant();
        if (tag == "pt-pt" || tag.StartsWith("pt-pt-", StringComparison.Ordinal)) return OneOrMillions;
        return Rules.GetValueOrDefault(tag.Split('-')[0]);
    }

    private static bool In(ulong n, ulong from, ulong to) => n >= from && n <= to;
    private static bool Millions(ulong n) => n != 0 && n % 1_000_000 == 0;
    private static bool SlavicOne(ulong n) => n % 10 == 1 && n % 100 != 11;
    private static bool SlavicFew(ulong n) => In(n % 10, 2, 4) && !In(n % 100, 12, 14);

    private static readonly PluralRules None = new(static _ => PluralForm.Other, PluralForm.Other);
    private static readonly PluralRules One = new(static n => n == 1 ? PluralForm.One : PluralForm.Other, PluralForm.One, PluralForm.Other);
    private static readonly PluralRules ZeroOrOne = new(static n => n <= 1 ? PluralForm.One : PluralForm.Other, PluralForm.One, PluralForm.Other);
    private static readonly PluralRules OneOrMillions = new(static n => n == 1 ? PluralForm.One : Millions(n) ? PluralForm.Many : PluralForm.Other,
        PluralForm.One, PluralForm.Other);
    private static readonly PluralRules ZeroOneOrMillions = new(static n => n <= 1 ? PluralForm.One : Millions(n) ? PluralForm.Many : PluralForm.Other,
        PluralForm.One, PluralForm.Other);
    private static readonly PluralRules LastDigitOne = new(static n => SlavicOne(n) ? PluralForm.One : PluralForm.Other, PluralForm.One, PluralForm.Other);
    private static readonly PluralRules EastSlavic = new(static n => SlavicOne(n) ? PluralForm.One : SlavicFew(n) ? PluralForm.Few : PluralForm.Many,
        PluralForm.One, PluralForm.Few, PluralForm.Many);
    private static readonly PluralRules SouthSlavic = new(static n => SlavicOne(n) ? PluralForm.One : SlavicFew(n) ? PluralForm.Few : PluralForm.Other,
        PluralForm.One, PluralForm.Few, PluralForm.Other);
    private static readonly PluralRules Polish = new(static n => n == 1 ? PluralForm.One : SlavicFew(n) ? PluralForm.Few : PluralForm.Many,
        PluralForm.One, PluralForm.Few, PluralForm.Many);
    private static readonly PluralRules Czech = new(static n => n == 1 ? PluralForm.One : In(n, 2, 4) ? PluralForm.Few : PluralForm.Other,
        PluralForm.One, PluralForm.Few, PluralForm.Other);
    private static readonly PluralRules Slovenian = new(static n => (n % 100) switch
    {
        1 => PluralForm.One, 2 => PluralForm.Two, 3 or 4 => PluralForm.Few, _ => PluralForm.Other
    }, PluralForm.One, PluralForm.Two, PluralForm.Few, PluralForm.Other);
    private static readonly PluralRules Lithuanian = new(static n => In(n % 100, 11, 19) || n % 10 == 0 ? PluralForm.Other
        : n % 10 == 1 ? PluralForm.One : PluralForm.Few, PluralForm.One, PluralForm.Few, PluralForm.Other);
    private static readonly PluralRules Latvian = new(static n => n % 10 == 0 || In(n % 100, 11, 19) ? PluralForm.Zero
        : n % 10 == 1 ? PluralForm.One : PluralForm.Other, PluralForm.Zero, PluralForm.One, PluralForm.Other);
    private static readonly PluralRules Romanian = new(static n => n == 1 ? PluralForm.One : n == 0 || In(n % 100, 1, 19) ? PluralForm.Few : PluralForm.Other,
        PluralForm.One, PluralForm.Few, PluralForm.Other);
    private static readonly PluralRules Hebrew = new(static n => n switch { 1 => PluralForm.One, 2 => PluralForm.Two, _ => PluralForm.Other },
        PluralForm.One, PluralForm.Two, PluralForm.Other);
    private static readonly PluralRules Arabic = new(static n => n switch
    {
        0 => PluralForm.Zero, 1 => PluralForm.One, 2 => PluralForm.Two,
        _ => In(n % 100, 3, 10) ? PluralForm.Few : n % 100 >= 11 ? PluralForm.Many : PluralForm.Other
    }, PluralForm.Zero, PluralForm.One, PluralForm.Two, PluralForm.Few, PluralForm.Many, PluralForm.Other);
    private static readonly PluralRules Irish = new(static n => n switch
    {
        1 => PluralForm.One, 2 => PluralForm.Two, >= 3 and <= 6 => PluralForm.Few, >= 7 and <= 10 => PluralForm.Many, _ => PluralForm.Other
    }, PluralForm.One, PluralForm.Two, PluralForm.Few, PluralForm.Many, PluralForm.Other);
    private static readonly PluralRules Welsh = new(static n => n switch
    {
        0 => PluralForm.Zero, 1 => PluralForm.One, 2 => PluralForm.Two, 3 => PluralForm.Few, 6 => PluralForm.Many, _ => PluralForm.Other
    }, PluralForm.Zero, PluralForm.One, PluralForm.Two, PluralForm.Few, PluralForm.Many, PluralForm.Other);
    private static readonly PluralRules Gaelic = new(static n => n switch
    {
        1 or 11 => PluralForm.One, 2 or 12 => PluralForm.Two, >= 3 and <= 19 => PluralForm.Few, _ => PluralForm.Other
    }, PluralForm.One, PluralForm.Two, PluralForm.Few, PluralForm.Other);
    private static readonly PluralRules Maltese = new(static n => n switch
    {
        1 => PluralForm.One, 2 => PluralForm.Two, _ => n == 0 || In(n % 100, 3, 10) ? PluralForm.Few
            : In(n % 100, 11, 19) ? PluralForm.Many : PluralForm.Other
    }, PluralForm.One, PluralForm.Two, PluralForm.Few, PluralForm.Many, PluralForm.Other);

    // Last, because the initializers above run in order.
    private static readonly Dictionary<string, PluralRules> Rules = Build(
        ("id ja ko lo ms my th vi yue zh", None),
        ("af an ast az bg da de el en eo et eu fi fo fy gl ha hu ia ka kk kl ku ky lb ml mn mr nb ne nl nn no om or ps rm sd so sq sv sw ta te tk tr ug ur uz xh yi", One),
        ("am as bn fa gu hi hy kn pa si ti zu", ZeroOrOne),
        ("ca es it", OneOrMillions), ("fr pt", ZeroOneOrMillions), ("is mk", LastDigitOne),
        ("be ru uk", EastSlavic), ("bs hr sh sr", SouthSlavic), ("pl", Polish), ("cs sk", Czech), ("sl", Slovenian),
        ("lt", Lithuanian), ("lv", Latvian), ("ro", Romanian), ("he iw", Hebrew), ("ar", Arabic), ("ga", Irish), ("cy", Welsh),
        ("gd", Gaelic), ("mt", Maltese));

    private static Dictionary<string, PluralRules> Build(params (string Languages, PluralRules Rules)[] groups) =>
        groups.SelectMany(static g => g.Languages.Split(' '), static (g, language) => (language, g.Rules))
            .ToDictionary(static p => p.language, static p => p.Rules, StringComparer.Ordinal);
}
