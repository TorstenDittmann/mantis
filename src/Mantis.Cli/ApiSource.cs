using System.Net;
using System.Text;
using System.Text.RegularExpressions;

namespace Mantis.Cli;

/// <summary>
/// Reads the public types of the engine from its C# source, which every copy of the tool has beside it. It knows only as
/// much of the language as declarations need: it goes over bodies, strings and comments without looking into them.
/// </summary>
internal sealed partial class ApiSource
{
    internal sealed record Member(string Name, string Signature, string Doc, string File, int Line);
    internal sealed class Kind(string name, string space, string signature, string file, int line)
    {
        public string Name { get; } = name;
        public string Space { get; } = space;
        public string Signature { get; set; } = signature;
        public string Doc { get; set; } = "";
        public bool Open { get; set; }
        public string File { get; set; } = file;
        public int Line { get; set; } = line;
        public List<Member> Members { get; } = [];
    }

    /// <summary>The projects that a game's own code uses.</summary>
    private static readonly string[] Projects = ["Mantis.Core", "Mantis.Rendering", "Mantis.Game", "Mantis.Transport"];

    internal static Dictionary<string, Kind> Load(string root)
    {
        var types = new Dictionary<string, Kind>(StringComparer.Ordinal);
        foreach (string project in Projects)
        {
            string folder = Path.Combine(root, "src", project);
            if (!Directory.Exists(folder)) continue;
            foreach (string path in Directory.EnumerateFiles(folder, "*.cs", SearchOption.AllDirectories).Order(StringComparer.Ordinal))
            {
                string name = Path.GetRelativePath(root, path).Replace('\\', '/');
                if (name.Contains("/obj/", StringComparison.Ordinal) || name.Contains("/bin/", StringComparison.Ordinal)) continue;
                Read(File.ReadAllText(path), name, types);
            }
        }
        return Public(types);
    }

    /// <summary>The types that a game can reach. Only one part of a partial type has to say that it is public.</summary>
    internal static Dictionary<string, Kind> Public(Dictionary<string, Kind> types) => types.Where(t =>
    {
        for (string name = t.Key; ; name = name[..name.LastIndexOf('.')])
        {
            if (!types.TryGetValue(name, out var type)) return true;
            if (!type.Open) return false;
        }
    }).ToDictionary(StringComparer.Ordinal);

    internal static void Read(string text, string file, Dictionary<string, Kind> types) =>
        new ApiSource(text.ReplaceLineEndings("\n"), file, types).Scope(null);

    private readonly string _text, _file;
    private readonly Dictionary<string, Kind> _types;
    private string _space = "";
    private int _at, _line = 1, _counted;

    private ApiSource(string text, string file, Dictionary<string, Kind> types) => (_text, _file, _types) = (text, file, types);

    private char Now => _at < _text.Length ? _text[_at] : '\0';
    private bool Is(string text) => string.CompareOrdinal(_text, _at, text, 0, text.Length) == 0;

    /// <summary>The declarations up to the closing brace of a file, a namespace or a type.</summary>
    private void Scope(Kind? owner, bool contract = false)
    {
        var doc = new StringBuilder();
        while (true)
        {
            while (char.IsWhiteSpace(Now)) _at++;
            if (Now == '\0') return;
            if (Now == '}') { _at++; return; }
            if (Is("///")) { doc.Append(Line()[3..].Trim()).Append('\n'); continue; }
            if (Now == '#') { Line(); continue; }
            if (Comment()) continue;
            if (Now is '[') { Pair(); continue; }
            if (Now is ';' or ',') { _at++; continue; }

            int line = LineAt(_at);
            string header = Header();
            Declare(owner, header, doc.ToString(), line, contract);
            doc.Clear();
        }
    }

    private void Declare(Kind? owner, string header, string doc, int line, bool contract)
    {
        if (Now == '{' && Namespace().Match(header) is { Success: true } block)
        {
            (string outer, _space) = (_space, block.Groups[1].Value);
            _at++;
            Scope(null);
            _space = outer;
            return;
        }
        if (Namespace().Match(header) is { Success: true } line1) { _space = line1.Groups[1].Value; return; }
        // A game derives from classes such as CommandGame, so what they leave to it counts as well.
        bool open = Opened().IsMatch(header) || contract && !Hidden().IsMatch(header) || owner != null && Derived().IsMatch(header);
        if (TypeName().Match(header) is { Success: true } match)
        {
            string name = (owner == null ? "" : owner.Name + ".") + match.Groups[2].Value;
            string key = $"{_space}.{name}";
            if (!_types.TryGetValue(key, out var type)) _types[key] = type = new(name, _space, Clean(header), _file, line);
            else if (header.Contains(':') || header.Contains('(')) type.Signature = Clean(header);
            // The part with the comment is where a reader starts.
            if (doc.Length > 0) (type.Doc, type.File, type.Line) = (doc, _file, line);
            type.Open |= open;
            if (Now != '{') { Skip(); return; }
            _at++;
            if (match.Groups[1].Value == "enum") Values(type);
            else Scope(type, match.Groups[1].Value == "interface");
            return;
        }
        if (Delegate().Match(header) is { Success: true } shape)
        {
            string name = (owner == null ? "" : owner.Name + ".") + shape.Groups[1].Value;
            _types[$"{_space}.{name}"] = new(name, _space, Clean(header), _file, line) { Doc = doc, Open = open };
            Skip();
            return;
        }
        string rest = "";
        if (Now == '{')
        {
            int from = _at;
            Pair();
            // A property says what a caller may do with it. The body of a method is its own business.
            if (!header.Contains('(') || header.Contains("this[", StringComparison.Ordinal)) rest = Accessors(_text[from.._at]);
            int back = _at;
            while (char.IsWhiteSpace(Now)) _at++;
            if (Now == '=') Skip(); else _at = back;
        }
        else
        {
            if (Now == '=' && !Is("=>") && Constant().IsMatch(header))
            {
                int from = _at;
                Skip();
                rest = " " + Clean(_text[from..(_at - 1)]);
            }
            else Skip();
        }
        if (owner == null || !open) return;
        string signature = Clean(header);
        if (signature.Contains("operator", StringComparison.Ordinal)) return;
        string called = signature.Contains("this[", StringComparison.Ordinal) ? "this" : MemberName().Match(signature).Groups[1].Value;
        if (called.Length > 0) owner.Members.Add(new(called, signature + rest, doc, _file, line));
    }

    private void Values(Kind type)
    {
        var doc = new StringBuilder();
        while (Now is not ('\0' or '}'))
        {
            if (char.IsWhiteSpace(Now) || Now == ',') _at++;
            else if (Is("///")) doc.Append(Line()[3..].Trim()).Append('\n');
            else if (Now == '#') Line();
            else if (Comment()) { }
            else if (Now == '[') Pair();
            else
            {
                int from = _at, line = LineAt(_at);
                while (Now is not ('\0' or ',' or '}')) if (!Comment()) _at++;
                string value = Clean(_text[from.._at]);
                type.Members.Add(new(value.Split(' ', '=')[0], value, doc.ToString(), _file, line));
                doc.Clear();
            }
        }
        _at++;
    }

    /// <summary>A declaration up to its body, its value or its end. Stops at that character.</summary>
    private string Header()
    {
        var header = new StringBuilder();
        while (Now != '\0' && Now is not ('{' or ';' or '}'))
        {
            if (Comment()) { header.Append(' '); continue; }
            // An operator such as == has the sign in its name.
            if (Now == '=' && !Operator().IsMatch(header.ToString())) break;
            int from = _at;
            if (Now is '(' or '[') Pair();
            else if (!Text()) _at++;
            header.Append(_text, from, _at - from);
        }
        return header.ToString();
    }

    /// <summary>Goes over a value or an expression body, up to and with its semicolon.</summary>
    private void Skip()
    {
        while (Now is not ('\0' or ';'))
        {
            if (Now == '}') return;
            if (Comment() || Text()) continue;
            if (Now is '(' or '[' or '{') Pair(); else _at++;
        }
        if (Now == ';') _at++;
    }

    private void Pair()
    {
        int depth = 0;
        do
        {
            if (Now == '\0') return;
            if (Comment() || Text()) continue;
            if (Now == '#' && LineStart()) { Line(); continue; }
            if (Now is '(' or '[' or '{') depth++;
            else if (Now is ')' or ']' or '}') depth--;
            _at++;
        } while (depth > 0);
    }

    private bool LineStart()
    {
        int back = _at - 1;
        while (back >= 0 && _text[back] is ' ' or '\t') back--;
        return back < 0 || _text[back] == '\n';
    }

    private string Line()
    {
        int from = _at;
        while (Now is not ('\0' or '\n')) _at++;
        return _text[from.._at];
    }

    private bool Comment()
    {
        if (Is("//")) { Line(); return true; }
        if (!Is("/*")) return false;
        int end = _text.IndexOf("*/", _at + 2, StringComparison.Ordinal);
        _at = end < 0 ? _text.Length : end + 2;
        return true;
    }

    /// <summary>Goes over a character or a string of any kind.</summary>
    private bool Text()
    {
        if (Now == '\'')
        {
            _at++;
            while (Now is not ('\0' or '\'' or '\n')) _at += Now == '\\' ? 2 : 1;
            _at++;
            return true;
        }
        int at = _at;
        bool holes = false, verbatim = false;
        for (; at < _text.Length && _text[at] is '$' or '@'; at++) { holes |= _text[at] == '$'; verbatim |= _text[at] == '@'; }
        if (at >= _text.Length || _text[at] != '"') return false;
        int quotes = at;
        while (quotes < _text.Length && _text[quotes] == '"') quotes++;
        if (!verbatim && quotes - at >= 3)
        {
            string end = new('"', quotes - at);
            int close = _text.IndexOf(end, quotes, StringComparison.Ordinal);
            _at = close < 0 ? _text.Length : close + end.Length;
            while (Now == '"') _at++;
            return true;
        }
        _at = at + 1;
        while (Now != '\0')
        {
            if (Now == '"' && !(verbatim && _at + 1 < _text.Length && _text[_at + 1] == '"')) { _at++; break; }
            if (Now == '"' || holes && (Is("{{") || Is("}}")) || !verbatim && Now == '\\') _at += 2;
            else if (holes && Now == '{') Pair();
            else _at++;
        }
        return true;
    }

    private int LineAt(int at)
    {
        for (; _counted < at; _counted++) if (_text[_counted] == '\n') _line++;
        return _line;
    }

    private static string Accessors(string body)
    {
        if (!Regex.IsMatch(body, @"\b(get|set|init|add)\b")) return "";
        string set = Regex.Match(body, @"(\b(?:private|internal|protected)\s+)?\b(set|init)\s*(;|=>|\{)") is { Success: true, Groups: var g } && !g[1].Success ? $" {g[2].Value};" : "";
        return $" {{ get;{set} }}";
    }

    private static string Clean(string code) => Spaces().Replace(Attributes().Replace(code, ""), " ").Trim();

    /// <summary>What a documentation comment says, without its markup.</summary>
    internal static string Plain(string doc)
    {
        string text = doc.Replace("\n", " ", StringComparison.Ordinal);
        text = Regex.Replace(text, @"<(?:see|seealso|paramref|typeparamref)\s+(?:cref|name|langword|href)=""(?:[A-Z]:)?([^""]*)""\s*(?:/>|>([^<]*)</\w+>)",
            m => m.Groups[2].Length > 0 ? m.Groups[2].Value : m.Groups[1].Value.Replace('{', '<').Replace('}', '>'));
        text = Regex.Replace(text, @"<(?:param|typeparam) name=""([^""]*)"">", " $1: ");
        text = text.Replace("<returns>", " Returns: ", StringComparison.Ordinal).Replace("<exception", " <exception", StringComparison.Ordinal);
        text = Regex.Replace(text, @"</?(?:summary|remarks|param|typeparam|returns|para|c|code|b|i|list|item|value|exception|example|inheritdoc|description|term)\b[^>]*>", "");
        return Spaces().Replace(WebUtility.HtmlDecode(text), " ").Trim();
    }

    [GeneratedRegex(@"^\s*namespace\s+([\w.]+)\s*$")] private static partial Regex Namespace();
    [GeneratedRegex(@"(?:^|\s)public\s")] private static partial Regex Opened();
    [GeneratedRegex(@"^\s*protected\s(?!.*\binternal\s)")] private static partial Regex Derived();
    [GeneratedRegex(@"(?:^|\s)(?:private|internal|protected)\s")] private static partial Regex Hidden();
    [GeneratedRegex(@"^(?:(?:public|private|internal|protected|static|sealed|abstract|partial|readonly|ref|unsafe|file|new)\s+)*(class|struct|interface|enum|record(?:\s+struct|\s+class)?)\s+(\w+)")] private static partial Regex TypeName();
    [GeneratedRegex(@"\boperator[^(]*$")] private static partial Regex Operator();
    [GeneratedRegex(@"^(?:\w+\s+)*?delegate\s[^(]*?(\w+)\s*(?:<[^(]*>)?\s*\(")] private static partial Regex Delegate();
    [GeneratedRegex(@"\bconst\s")] private static partial Regex Constant();
    [GeneratedRegex(@"(\w+)\s*(?:<[^(]*>)?\s*(?:\(.*)?$")] private static partial Regex MemberName();
    [GeneratedRegex(@"\[(?:NotNull\w*|MaybeNull\w*|CallerArgumentExpression[^\]]*|MemberNotNull[^\]]*|EnumeratorCancellation)\]\s*")] private static partial Regex Attributes();
    [GeneratedRegex(@"\s+")] private static partial Regex Spaces();
}
