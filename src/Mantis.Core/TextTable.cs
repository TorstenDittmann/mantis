using System.Globalization;
using System.Text;
using System.Text.Json;

namespace Mantis.Core;

/// <summary>What fills a placeholder: a number, words that need no translation, or another text of the table.</summary>
public readonly record struct TextValue
{
    private readonly string? _words;
    private readonly bool _key;

    private TextValue(long number, string? words, bool key) => (Number, _words, _key) = (number, words, key);

    /// <summary>The number, or 0 for words.</summary>
    public long Number { get; }
    public bool IsNumber => _words is null;
    /// <summary>The key of the text that fills the placeholder in the reader's language, or null.</summary>
    public string? Key => _key ? _words : null;

    public static implicit operator TextValue(long number) => new(number, null, false);
    public static implicit operator TextValue(int number) => new(number, null, false);
    /// <summary>Words that read the same in every language, such as the player's name.</summary>
    public static implicit operator TextValue(string words) => new(0, words ?? throw new ArgumentNullException(nameof(words)), false);
    /// <summary>Another text by its key, such as the name of an item.</summary>
    public static TextValue Text(string key) => new(0, key ?? throw new ArgumentNullException(nameof(key)), true);

    internal string In(TextTable table, int depth) => _words is null ? Number.ToString(CultureInfo.InvariantCulture)
        : _key ? table.Get(_words, default, depth + 1) : _words;
}

/// <summary>
/// The texts of one language by key, with placeholders and plural forms. A text that this language lacks comes from its
/// fallback language. Tables are presentation: keep keys and numbers in game state and look the words up in Draw, so
/// that a change of language changes nothing in the game. See docs/dialogue.md.
/// </summary>
public sealed class TextTable
{
    private const int MaxTexts = 65536;
    private readonly Dictionary<string, Entry> _texts;

    /// <summary>A plain text has one form and no plural.</summary>
    internal sealed record Entry(string? By, Message[] Forms, (long Number, Message Text)[] Exact, Message Other)
    {
        public IEnumerable<Message> All => Forms.Where(static f => f is not null).Concat(Exact.Select(static e => e.Text)).Append(Other);

        /// <summary>Placeholders in any form, with the number that picks the form.</summary>
        public SortedSet<string> Names()
        {
            var names = new SortedSet<string>(StringComparer.Ordinal);
            if (By != null) names.Add(By);
            foreach (var form in All)
                foreach (var part in form.Parts)
                    if (part.Placeholder) names.Add(part.Text);
            return names;
        }
    }

    internal sealed record Message((string Text, bool Placeholder)[] Parts);

    private TextTable(string language, string name, string? fallbackLanguage, PluralRules? plurals, Dictionary<string, Entry> texts, TextTable? fallback)
    {
        (Language, Name, FallbackLanguage, Plurals, _texts, Fallback) = (language, name, fallbackLanguage, plurals, texts, fallback);
    }

    /// <summary>The language tag, such as <c>de</c> or <c>pt-BR</c>.</summary>
    public string Language { get; }
    /// <summary>What a language menu shows: the language's own name.</summary>
    public string Name { get; }
    /// <summary>The language that fills in for a missing text, or null for the one the game was written in.</summary>
    public string? FallbackLanguage { get; }
    /// <summary>The table of <see cref="FallbackLanguage"/>, once a <see cref="TextCatalog"/> holds both.</summary>
    public TextTable? Fallback { get; }
    public PluralRules? Plurals { get; }
    /// <summary>The keys this language has itself, without those of its fallback.</summary>
    public IReadOnlyCollection<string> Keys => _texts.Keys;

    internal Entry? Find(string key) => _texts.GetValueOrDefault(key);
    internal TextTable Over(TextTable? fallback) => new(Language, Name, FallbackLanguage, Plurals, _texts, fallback);

    /// <summary>Whether this language or its fallback has the text.</summary>
    public bool Has(string key)
    {
        ArgumentNullException.ThrowIfNull(key);
        for (var table = this; table != null; table = table.Fallback)
            if (table._texts.ContainsKey(key)) return true;
        return false;
    }

    /// <summary>
    /// The text for a key with its placeholders filled: <c>texts.Get("inn.rooms", ("count", 3))</c>. A key that no
    /// language has comes back unchanged, and a placeholder without a value stays in its braces, so a mistake shows on
    /// screen and never stops the game.
    /// </summary>
    public string Get(string key, params ReadOnlySpan<(string Name, TextValue Value)> values) => Get(key, values, 0);

    internal string Get(string key, ReadOnlySpan<(string Name, TextValue Value)> values, int depth)
    {
        ArgumentNullException.ThrowIfNull(key);
        for (var table = this; table != null; table = table.Fallback)
        {
            if (table.Find(key) is not { } entry) continue;
            var message = entry.Other;
            // The words are in the table's language, so its rules pick the form.
            if (entry.By != null && Value(values, entry.By) is { IsNumber: true } count)
            {
                message = entry.Forms[(int)table.Plurals!.Of(count.Number)] ?? message;
                foreach (var (number, text) in entry.Exact)
                    if (number == count.Number) message = text;
            }
            if (message.Parts is [{ Placeholder: false } only]) return only.Text;
            var words = new StringBuilder();
            foreach (var (text, placeholder) in message.Parts)
            {
                if (!placeholder) words.Append(text);
                // Texts that name each other end here instead of running forever.
                else if (depth < 4 && Value(values, text) is { } value) words.Append(value.In(this, depth));
                else words.Append('{').Append(text).Append('}');
            }
            return words.ToString();
        }
        return key;
    }

    private static TextValue? Value(ReadOnlySpan<(string Name, TextValue Value)> values, string name)
    {
        foreach (var (key, value) in values)
            if (key == name) return value;
        return null;
    }

    /// <summary>Read a table. Throws InvalidDataException naming the setting or key.</summary>
    /// <param name="language">The language tag. It picks the plural rules unless the file names others.</param>
    public static TextTable Load(string language, Stream input)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(language);
        return StoryJson.Read(input, root => Read(language, root));
    }

    private static TextTable Read(string language, JsonElement root)
    {
        string name = language;
        string? fallback = null;
        var plurals = PluralRules.For(language);
        JsonElement texts = default;
        foreach (var setting in StoryJson.Object(root, "the text file"))
            switch (setting.Name)
            {
                case "name": name = StoryJson.Name(setting.Value, "'name'"); break;
                case "fallback": fallback = StoryJson.Name(setting.Value, "'fallback'"); break;
                case "plurals":
                    string rules = StoryJson.Name(setting.Value, "'plurals'");
                    plurals = PluralRules.For(rules) ?? throw new InvalidDataException($"No plural rules for '{rules}'.");
                    break;
                case "texts": texts = setting.Value; break;
                default: throw new InvalidDataException($"Unknown setting '{setting.Name}'. Expected name, fallback, plurals or texts.");
            }
        if (fallback == language) throw new InvalidDataException($"'{language}' cannot fall back to itself.");
        var entries = new Dictionary<string, Entry>(StringComparer.Ordinal);
        foreach (var text in StoryJson.Object(texts, "'texts'"))
        {
            if (text.Name.Length == 0) throw new InvalidDataException("A text needs a key.");
            if (entries.Count == MaxTexts) throw new InvalidDataException($"A language is limited to {MaxTexts} texts.");
            entries.Add(text.Name, text.Value.ValueKind == JsonValueKind.Object ? Plural(language, plurals, text.Name, text.Value)
                : new(null, [], [], Parse(text.Name, StoryJson.Text(text.Value, $"text '{text.Name}'"))));
        }
        return new(language, name, fallback, plurals, entries, null);
    }

    private static Entry Plural(string language, PluralRules? plurals, string key, JsonElement value)
    {
        if (plurals == null)
            throw new InvalidDataException($"Text '{key}' has plural forms, but '{language}' has no built-in rules. Name a language with the same ones in 'plurals'.");
        string by = "count";
        var forms = new Message[(int)PluralForm.Other + 1];
        var exact = new List<(long, Message)>();
        foreach (var form in value.EnumerateObject())
        {
            string words = StoryJson.Text(form.Value, $"text '{key}'");
            if (form.Name == "by") by = Placeholder(key, words);
            else if (form.Name.StartsWith('=') && long.TryParse(form.Name.AsSpan(1), NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out long number))
                exact.Add((number, Parse(key, words)));
            else
            {
                int index = Array.IndexOf(FormNames, form.Name);
                if (index < 0) throw new InvalidDataException($"Text '{key}' has an unknown form '{form.Name}'. Expected by, {string.Join(", ", FormNames)} or a number such as =0.");
                forms[index] = Parse(key, words);
            }
        }
        return new(by, forms, [.. exact], forms[^1] ?? throw new InvalidDataException($"Text '{key}' needs the form 'other'."));
    }

    internal static readonly string[] FormNames = ["zero", "one", "two", "few", "many", "other"];

    private static string Placeholder(string key, string name) =>
        name.Length > 0 && name.All(static c => char.IsAsciiLetterOrDigit(c) || c is '_' or '-' or '.')
            ? name : throw new InvalidDataException($"Text '{key}' has an invalid placeholder '{{{name}}}'. Use letters, digits, _, - and . in its name, and {{{{ for a brace.");

    // {name} is a placeholder, {{ and }} are braces.
    private static Message Parse(string key, string text)
    {
        var parts = new List<(string, bool)>();
        var words = new StringBuilder();
        for (int i = 0; i < text.Length; i++)
        {
            char c = text[i];
            if (c is '{' or '}' && i + 1 < text.Length && text[i + 1] == c) i++;
            else if (c == '{')
            {
                int end = text.IndexOf('}', i);
                if (end < 0) throw new InvalidDataException($"Text '{key}' has a brace that does not close. Write {{{{ for a brace.");
                if (words.Length > 0) parts.Add((words.ToString(), false));
                words.Clear();
                parts.Add((Placeholder(key, text[(i + 1)..end]), true));
                i = end;
                continue;
            }
            else if (c == '}') throw new InvalidDataException($"Text '{key}' closes a brace it never opened. Write }}}} for a brace.");
            words.Append(c);
        }
        if (words.Length > 0 || parts.Count == 0) parts.Add((words.ToString(), false));
        return new([.. parts]);
    }
}
