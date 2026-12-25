using System.Text;
using System.Text.RegularExpressions;

namespace Mantis.Game;

/// <summary>
/// Gives the parameters and variables of WGSL functions short names that count from zero in every function. The converter
/// counts through a whole module instead, so that one more line in a surface function changes thousands of lines behind it.
/// With equal names, modules made from the same engine template share almost all of their text. The entry point keeps
/// its names, because the renderer looks for them.
/// </summary>
internal static partial class WgslNames
{
    public static string Shorten(string module)
    {
        var result = new StringBuilder(module.Length);
        int from = 0;
        foreach (Match match in Function().Matches(module))
        {
            if (match.Index < from) continue;
            int end = module.IndexOf("\n}\n", match.Index, StringComparison.Ordinal);
            end = end < 0 ? module.Length : end + 3;
            result.Append(module, from, match.Index - from).Append(Rename(module[match.Index..end], match.Length));
            from = end;
        }
        return result.Append(module, from, module.Length - from).ToString();
    }

    private static string Rename(string function, int header)
    {
        var taken = Taken().Matches(function).Select(m => m.Value).ToHashSet(StringComparer.Ordinal);
        var names = new Dictionary<string, string>(StringComparer.Ordinal);
        int next = 0;
        foreach (Match parameter in Parameter().Matches(function[..header])) Add(parameter.Groups[1].Value);
        foreach (Match local in Local().Matches(function, header)) Add(local.Groups[1].Value);
        // The header also holds types and names of built-in values. In the body, a name after a dot is a member and not a variable.
        return Parameter().Replace(function[..header], name => names[name.Groups[1].Value] + ": ") +
            Name().Replace(function[header..], name => names.GetValueOrDefault(name.Value, name.Value));

        void Add(string name)
        {
            if (names.ContainsKey(name)) return;
            string brief;
            do brief = "_" + next++; while (taken.Contains(brief));
            names.Add(name, brief);
        }
    }

    // The converter writes a function's whole header on one line, one declaration per line, and the last brace without indentation.
    [GeneratedRegex(@"^(?:@[^\n]*? )?fn (?!main\()\w+\([^\n]*\n", RegexOptions.Multiline)]
    private static partial Regex Function();
    [GeneratedRegex(@"(\w+): ")]
    private static partial Regex Parameter();
    [GeneratedRegex(@"^\s*(?:let|var|const) (\w+)", RegexOptions.Multiline)]
    private static partial Regex Local();
    [GeneratedRegex(@"(?<![\w.])[A-Za-z_]\w*")]
    private static partial Regex Name();
    [GeneratedRegex(@"\b_\d+\b")]
    private static partial Regex Taken();
}
