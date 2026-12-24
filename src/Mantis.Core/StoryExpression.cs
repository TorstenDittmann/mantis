using System.Globalization;

namespace Mantis.Core;

/// <summary>
/// A condition or a sum over a story's variables, in whole numbers so that every runtime agrees. It knows
/// <c>|| &amp;&amp; == != &lt; &lt;= &gt; &gt;= + - * !</c> and parentheses. True is 1 and false is 0.
/// </summary>
internal sealed class StoryExpression
{
    private const int MaxLength = 400;
    private readonly Func<StoryState, long> _value;

    private StoryExpression(string text, Func<StoryState, long> value) => (Text, _value) = (text, value);

    public string Text { get; }
    public long Value(StoryState story) => _value(story);
    public bool Holds(StoryState story) => _value(story) != 0;

    public static StoryExpression Of(long number) => new(number.ToString(CultureInfo.InvariantCulture), _ => number);

    /// <param name="known">The variables the dialogue declares.</param>
    /// <param name="where">Names the place in an error.</param>
    public static StoryExpression Parse(string text, IReadOnlySet<string> known, string where)
    {
        if (text.Length > MaxLength) throw new InvalidDataException($"The expression in {where} is longer than {MaxLength} characters.");
        var parser = new Parser(text, known, where);
        return new(text, parser.Whole());
    }

    public static bool ValidName(string? name) => name is { Length: > 0 and <= 128 } && (char.IsAsciiLetter(name[0]) || name[0] == '_')
        && name.All(static c => char.IsAsciiLetterOrDigit(c) || c is '_' or '.');

    private sealed class Parser(string text, IReadOnlySet<string> known, string where)
    {
        private static readonly string[][] Levels = [["||"], ["&&"], ["==", "!="], ["<=", ">=", "<", ">"], ["+", "-"], ["*"]];
        private int _at;

        public Func<StoryState, long> Whole()
        {
            var value = Level(0);
            Space();
            return _at == text.Length ? value : throw Error($"Did not expect '{text[_at]}'");
        }

        private Func<StoryState, long> Level(int level)
        {
            if (level == Levels.Length) return Unary();
            var left = Level(level + 1);
            while (Operator(Levels[level]) is { } symbol)
            {
                var (a, b) = (left, Level(level + 1));
                left = symbol switch
                {
                    "||" => s => a(s) != 0 || b(s) != 0 ? 1 : 0,
                    "&&" => s => a(s) != 0 && b(s) != 0 ? 1 : 0,
                    "==" => s => a(s) == b(s) ? 1 : 0,
                    "!=" => s => a(s) != b(s) ? 1 : 0,
                    "<=" => s => a(s) <= b(s) ? 1 : 0,
                    ">=" => s => a(s) >= b(s) ? 1 : 0,
                    "<" => s => a(s) < b(s) ? 1 : 0,
                    ">" => s => a(s) > b(s) ? 1 : 0,
                    "+" => s => unchecked(a(s) + b(s)),
                    "-" => s => unchecked(a(s) - b(s)),
                    _ => s => unchecked(a(s) * b(s))
                };
            }
            return left;
        }

        private Func<StoryState, long> Unary()
        {
            Space();
            if (_at == text.Length) throw Error("Expected a number or a variable at the end");
            char c = text[_at];
            if (c == '!') { _at++; var value = Unary(); return s => value(s) == 0 ? 1 : 0; }
            if (c == '-') { _at++; var value = Unary(); return s => unchecked(-value(s)); }
            if (c == '(')
            {
                _at++;
                var value = Level(0);
                Space();
                if (_at == text.Length || text[_at] != ')') throw Error("Expected a closing parenthesis");
                _at++;
                return value;
            }
            int start = _at;
            while (_at < text.Length && (char.IsAsciiLetterOrDigit(text[_at]) || text[_at] is '_' or '.')) _at++;
            string word = text[start.._at];
            if (long.TryParse(word, NumberStyles.None, CultureInfo.InvariantCulture, out long number)) return _ => number;
            if (!ValidName(word)) throw Error(word.Length > 0 ? $"'{word}' is neither a whole number nor a variable" : $"Did not expect '{c}'");
            if (!known.Contains(word)) throw Error($"'{word}' is not in 'variables'");
            return s => s[word];
        }

        private string? Operator(string[] symbols)
        {
            Space();
            foreach (string symbol in symbols)
                if (string.CompareOrdinal(text, _at, symbol, 0, symbol.Length) == 0)
                {
                    _at += symbol.Length;
                    return symbol;
                }
            return null;
        }

        private void Space() { while (_at < text.Length && text[_at] == ' ') _at++; }

        private InvalidDataException Error(string message) => new($"{message} in \"{text}\" in {where}.");
    }
}
