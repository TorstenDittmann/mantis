using System.Globalization;
using System.Numerics;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace Mantis.Tools;

/// <summary>
/// JSON with the exact text of Python's <c>json.dumps(value, sort_keys=True, ensure_ascii=False, allow_nan=False)</c>,
/// so that hashes of records written by the earlier Python tools stay valid. Integers and floats stay distinct:
/// a parsed number is a float when its text has a fraction or exponent, and a created one when it holds a double.
/// </summary>
public static class PyJson
{
    /// <summary>Parse one JSON object, rejecting duplicate keys at any depth.</summary>
    public static JsonObject ParseObject(ReadOnlySpan<byte> data)
    {
        using (var document = JsonDocument.Parse(data.ToArray()))
            Unique(document.RootElement);
        return JsonNode.Parse(data) as JsonObject ?? throw new InvalidDataException("Expected a JSON object");
    }

    private static void Unique(JsonElement element)
    {
        if (element.ValueKind == JsonValueKind.Object)
        {
            var names = new HashSet<string>(StringComparer.Ordinal);
            foreach (var property in element.EnumerateObject())
            {
                if (!names.Add(property.Name))
                    throw new InvalidDataException("Duplicate JSON keys");
                Unique(property.Value);
            }
        }
        else if (element.ValueKind == JsonValueKind.Array)
            foreach (var item in element.EnumerateArray())
                Unique(item);
    }

    public static string Serialize(JsonNode? node)
    {
        var text = new StringBuilder();
        Write(text, node, Sorted);
        return text.ToString();
    }

    /// <summary>
    /// The text of <c>json.dumps(value, separators=(",", ":"))</c>: keys in insertion order, no spaces and non-ASCII
    /// characters escaped.
    /// </summary>
    public static string Compact(JsonNode? node)
    {
        var text = new StringBuilder();
        Write(text, node, CompactStyle);
        return text.ToString();
    }

    private sealed record Style(bool SortKeys, string ItemSeparator, string KeySeparator, bool EnsureAscii);

    private static readonly Style Sorted = new(true, ", ", ": ", false);
    private static readonly Style CompactStyle = new(false, ",", ":", true);

    /// <summary>The serialized text with a final newline, as UTF-8.</summary>
    public static byte[] Bytes(JsonNode? node) => Encoding.UTF8.GetBytes(Serialize(node) + "\n");

    /// <summary>Whether the node is a JSON integer, not a float or a boolean.</summary>
    public static bool IsInteger(JsonNode? node, out BigInteger value)
    {
        value = default;
        if (node is not JsonValue v)
            return false;
        if (v.TryGetValue<JsonElement>(out var e))
            return e.ValueKind == JsonValueKind.Number && IsIntegerText(e.GetRawText()) && BigInteger.TryParse(e.GetRawText(), CultureInfo.InvariantCulture, out value);
        if (v.TryGetValue<int>(out var i)) { value = i; return true; }
        if (v.TryGetValue<long>(out var l)) { value = l; return true; }
        return false;
    }

    /// <summary>Whether the node is a finite JSON number, integer or float.</summary>
    public static bool IsNumber(JsonNode? node, out double value)
    {
        value = 0;
        if (IsInteger(node, out var integer))
        {
            value = (double)integer;
            return true;
        }
        if (node is JsonValue v && (v.TryGetValue<JsonElement>(out var e) ? e.ValueKind == JsonValueKind.Number && e.TryGetDouble(out value)
            : v.TryGetValue(out value) || (v.TryGetValue<float>(out var f) && (value = f) == f)))
            return double.IsFinite(value);
        return false;
    }

    private static bool IsIntegerText(string text) => text.IndexOfAny(['.', 'e', 'E']) < 0;

    private static void Write(StringBuilder text, JsonNode? node, Style style)
    {
        switch (node)
        {
            case null:
                text.Append("null");
                break;
            case JsonObject obj:
                text.Append('{');
                var first = true;
                foreach (var (key, value) in style.SortKeys ? obj.OrderBy(p => p.Key, StringComparer.Ordinal) : obj.AsEnumerable())
                {
                    if (!first)
                        text.Append(style.ItemSeparator);
                    first = false;
                    String(text, key, style);
                    text.Append(style.KeySeparator);
                    Write(text, value, style);
                }
                text.Append('}');
                break;
            case JsonArray array:
                text.Append('[');
                for (var i = 0; i < array.Count; i++)
                {
                    if (i > 0)
                        text.Append(style.ItemSeparator);
                    Write(text, array[i], style);
                }
                text.Append(']');
                break;
            case JsonValue value:
                Value(text, value, style);
                break;
        }
    }

    private static void Value(StringBuilder text, JsonValue value, Style style)
    {
        if (value.TryGetValue<JsonElement>(out var e))
        {
            switch (e.ValueKind)
            {
                case JsonValueKind.String: String(text, e.GetString()!, style); return;
                case JsonValueKind.True: text.Append("true"); return;
                case JsonValueKind.False: text.Append("false"); return;
                case JsonValueKind.Null: text.Append("null"); return;
                case JsonValueKind.Number:
                    var raw = e.GetRawText();
                    if (IsIntegerText(raw))
                        text.Append(BigInteger.Parse(raw, CultureInfo.InvariantCulture).ToString(CultureInfo.InvariantCulture));
                    else
                        text.Append(Float(e.GetDouble()));
                    return;
            }
            throw new InvalidDataException("Unsupported JSON value");
        }
        if (value.TryGetValue<string>(out var s)) String(text, s, style);
        else if (value.TryGetValue<bool>(out var b)) text.Append(b ? "true" : "false");
        else if (value.TryGetValue<int>(out var i)) text.Append(i.ToString(CultureInfo.InvariantCulture));
        else if (value.TryGetValue<long>(out var l)) text.Append(l.ToString(CultureInfo.InvariantCulture));
        else if (value.TryGetValue<double>(out var d)) text.Append(Float(d));
        else if (value.TryGetValue<float>(out var f)) text.Append(Float(f));
        else throw new InvalidDataException("Unsupported JSON value");
    }

    /// <summary>Python's repr of a float: the shortest round trip, in exponent form below 1e-4 or from 1e16.</summary>
    public static string Float(double value)
    {
        if (!double.IsFinite(value))
            throw new InvalidDataException("Out of range float values are not JSON compliant");
        if (value == 0)
            return double.IsNegative(value) ? "-0.0" : "0.0";
        // The shortest digits that round-trip, laid out the Python way.
        var shortest = value.ToString("R", CultureInfo.InvariantCulture);
        var negative = shortest.StartsWith('-');
        var body = negative ? shortest[1..] : shortest;
        string mantissa = body, exponentText = "0";
        var mark = body.IndexOfAny(['E', 'e']);
        if (mark >= 0)
            (mantissa, exponentText) = (body[..mark], body[(mark + 1)..]);
        var point = mantissa.IndexOf('.');
        var all = point < 0 ? mantissa : mantissa.Remove(point, 1);
        var digits = all.TrimStart('0');
        // The decimal exponent of the first significant digit.
        var exponent = int.Parse(exponentText, CultureInfo.InvariantCulture) + (point < 0 ? mantissa.Length : point) - 1 - (all.Length - digits.Length);
        digits = digits.TrimEnd('0');
        string result;
        if (exponent < -4 || exponent >= 16)
        {
            var head = digits[..1] + (digits.Length > 1 ? "." + digits[1..] : "");
            result = head + "e" + (exponent < 0 ? "-" : "+") + Math.Abs(exponent).ToString("00", CultureInfo.InvariantCulture);
        }
        else if (exponent < 0)
            result = "0." + new string('0', -exponent - 1) + digits;
        else if (digits.Length <= exponent + 1)
            result = digits + new string('0', exponent + 1 - digits.Length) + ".0";
        else
            result = digits[..(exponent + 1)] + "." + digits[(exponent + 1)..];
        return negative ? "-" + result : result;
    }

    private static void String(StringBuilder text, string value, Style style)
    {
        text.Append('"');
        foreach (var c in value)
        {
            switch (c)
            {
                case '"': text.Append("\\\""); break;
                case '\\': text.Append("\\\\"); break;
                case '\n': text.Append("\\n"); break;
                case '\r': text.Append("\\r"); break;
                case '\t': text.Append("\\t"); break;
                case '\b': text.Append("\\b"); break;
                case '\f': text.Append("\\f"); break;
                default:
                    if (c < 0x20 || (style.EnsureAscii && c > 0x7e))
                        text.Append("\\u").Append(((int)c).ToString("x4", CultureInfo.InvariantCulture));
                    else
                        text.Append(c);
                    break;
            }
        }
        text.Append('"');
    }
}
