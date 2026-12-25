using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace Mantis.Game;

/// <summary>
/// Prepared shaders for a web export. Each repeats the engine's template, so the export writes every line once into a file
/// that all share, and each shader as the numbers of its lines.
/// </summary>
internal sealed class AssetLines
{
    private readonly byte[] _text;
    private readonly int[] _starts;

    /// <summary>Read the shared lines that <see cref="Split"/> wrote.</summary>
    public AssetLines(byte[] text)
    {
        _text = text;
        var starts = new List<int> { 0 };
        for (int i = 0; i < text.Length; i++) if (text[i] == '\n') starts.Add(i + 1);
        _starts = [.. starts];
    }

    public static bool Holds(string path) => Path.GetExtension(path) is ".surface" or ".screen" or ".resolve";

    /// <summary>The shared lines and the content of each file. <see cref="Join"/> gives back <see cref="Tidy"/> of a file.</summary>
    public static (byte[] Text, byte[][] Files) Split(IReadOnlyList<byte[]> files)
    {
        var known = new Dictionary<string, int>(StringComparer.Ordinal);
        var pairs = new Dictionary<(string, string), int>();
        var lines = new List<string>();
        var parts = new byte[files.Count][];
        for (int f = 0; f < files.Count; f++)
        {
            var runs = new List<(int First, int Count)>();
            string[] own = [.. Cut(files[f])];
            for (int i = 0; i < own.Length; i++)
            {
                string line = own[i];
                // Go on in the shared lines where that is possible, because short lines occur many times.
                if (runs.Count > 0 && runs[^1] is var (first, count) && first + count < lines.Count && lines[first + count] == line)
                {
                    runs[^1] = (first, count + 1);
                    continue;
                }
                // Two lines find the right place better than one, which may be only a brace.
                if (i + 1 < own.Length && pairs.TryGetValue((line, own[i + 1]), out int at)) { runs.Add((at, 1)); continue; }
                if (!known.TryGetValue(line, out at))
                {
                    known.Add(line, at = lines.Count);
                    lines.Add(line);
                    if (at > 0) pairs.TryAdd((lines[at - 1], line), at - 1);
                    if (runs.Count > 0 && runs[^1].First + runs[^1].Count == at) { runs[^1] = runs[^1] with { Count = runs[^1].Count + 1 }; continue; }
                }
                runs.Add((at, 1));
            }
            using var part = new MemoryStream();
            using (var writer = new BinaryWriter(part))
            {
                int last = 0;
                foreach (var (first, count) in runs)
                {
                    int step = first - last;
                    writer.Write7BitEncodedInt(step << 1 ^ step >> 31);
                    writer.Write7BitEncodedInt(count);
                    last = first + count;
                }
            }
            parts[f] = part.ToArray();
        }
        return (Encoding.UTF8.GetBytes(string.Join('\n', lines)), parts);
    }

    public byte[] Join(byte[] file)
    {
        using var result = new MemoryStream();
        using var reader = new BinaryReader(new MemoryStream(file, false));
        int at = 0;
        while (reader.BaseStream.Position < file.Length)
        {
            int step = reader.Read7BitEncodedInt(), count = reader.Read7BitEncodedInt();
            at += step >> 1 ^ -(step & 1);
            if (at < 0 || count < 1 || at + count > _starts.Length) throw new InvalidDataException("A shader names lines that the export does not hold.");
            // A line of the file ends in the two characters of an escaped line feed and has no real one behind it.
            for (int i = 0; i < count; i++, at++)
                result.Write(_text.AsSpan(_starts[at], (at + 1 < _starts.Length ? _starts[at + 1] - 1 : _text.Length) - _starts[at]));
        }
        return result.ToArray();
    }

    /// <summary>The same shader without indentation in its JSON and with short names in its WGSL.</summary>
    public static byte[] Tidy(byte[] file)
    {
        var root = JsonNode.Parse(file)!.AsObject();
        Shorten(root);
        return JsonSerializer.SerializeToUtf8Bytes(root);

        static void Shorten(JsonObject part)
        {
            foreach (var (name, value) in part.ToArray())
                if (value is JsonObject inner) Shorten(inner);
                else if (name != "glsl" && value is JsonValue text && text.TryGetValue(out string? module) && module.Contains("fn main(", StringComparison.Ordinal))
                    part[name] = WgslNames.Shorten(module);
        }
    }

    // The JSON holds a module as one long line, so its escaped line feeds end the pieces.
    private static IEnumerable<string> Cut(byte[] file)
    {
        string text = Encoding.UTF8.GetString(file);
        for (int from = 0; from < text.Length;)
        {
            int end = text.IndexOf("\\n", from, StringComparison.Ordinal);
            end = end < 0 ? text.Length : end + 2;
            yield return text[from..end];
            from = end;
        }
    }
}
