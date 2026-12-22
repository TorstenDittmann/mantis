using System.Globalization;
using System.Text.Json;

namespace Mantis.Rendering;

/// <summary>Mouth cues for a spoken line, from a lip sync tool or estimated from its text. See docs/faces.md#dialogue.</summary>
public static class MouthCues
{
    private const int MaxCues = 65536;

    /// <summary>
    /// Read the TSV or JSON output of Rhubarb Lip Sync, which times mouth shapes against a recording. The last cue is
    /// <see cref="Viseme.Rest"/> at the end of the recording.
    /// </summary>
    public static MouthCue[] ReadRhubarb(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        var cues = new List<MouthCue>();
        void Add(float seconds, string? shape)
        {
            if (!float.IsFinite(seconds) || seconds < 0 || cues.Count > 0 && seconds < cues[^1].Seconds || cues.Count == MaxCues)
                throw new InvalidDataException("Expected mouth cues in time order.");
            Viseme viseme = shape switch
            {
                "A" => Viseme.PP, "B" => Viseme.SS, "C" => Viseme.E, "D" => Viseme.AA, "E" => Viseme.OH,
                "F" => Viseme.OU, "G" => Viseme.FF, "H" => Viseme.NN, "X" => Viseme.Rest,
                _ => throw new InvalidDataException($"Unknown Rhubarb mouth shape '{shape}'.")
            };
            // Cues shorter than the format's hundredths fall on the same time. The later one is what follows.
            if (cues.Count > 0 && cues[^1].Seconds == seconds) cues.RemoveAt(cues.Count - 1);
            cues.Add(new(seconds, viseme));
        }

        if (text.AsSpan().TrimStart().StartsWith("{"))
        {
            try
            {
                using var document = JsonDocument.Parse(text);
                float end = 0;
                foreach (var cue in document.RootElement.GetProperty("mouthCues").EnumerateArray())
                {
                    Add(cue.GetProperty("start").GetSingle(), cue.GetProperty("value").GetString());
                    end = cue.GetProperty("end").GetSingle();
                }
                Add(end, "X");
            }
            catch (Exception e) when (e is JsonException or KeyNotFoundException or InvalidOperationException or FormatException)
            {
                throw new InvalidDataException($"Invalid Rhubarb JSON. {e.Message}");
            }
            return [.. cues];
        }
        foreach (var line in text.AsSpan().EnumerateLines())
        {
            var row = line.Trim();
            if (row.IsEmpty) continue;
            int tab = row.IndexOf('\t');
            if (tab < 0 || !float.TryParse(row[..tab], NumberStyles.Float, CultureInfo.InvariantCulture, out float seconds))
                throw new InvalidDataException("Expected a time, a tab and a mouth shape on each line.");
            Add(seconds, row[(tab + 1)..].Trim().ToString());
        }
        if (cues.Count == 0) throw new InvalidDataException("Expected at least one mouth cue.");
        // The last line only marks the end.
        cues[^1] = cues[^1] with { Shape = Viseme.Rest };
        return [.. cues];
    }

    // Longest spelling first. Doubled letters count once and an h is silent.
    private static readonly (string Letters, Viseme[] Shapes)[] Spellings =
    [
        ("tion", [Viseme.CH, Viseme.NN]), ("ough", [Viseme.OH]), ("tch", [Viseme.CH]), ("igh", [Viseme.AA, Viseme.IH]),
        ("th", [Viseme.TH]), ("sh", [Viseme.CH]), ("ch", [Viseme.CH]), ("ph", [Viseme.FF]), ("wh", [Viseme.OU]), ("ck", [Viseme.KK]),
        ("ng", [Viseme.NN]), ("qu", [Viseme.KK, Viseme.OU]), ("kn", [Viseme.NN]), ("wr", [Viseme.RR]),
        ("ee", [Viseme.IH]), ("ea", [Viseme.IH]), ("ie", [Viseme.IH]), ("oo", [Viseme.OU]), ("ou", [Viseme.AA, Viseme.OU]),
        ("ow", [Viseme.OH, Viseme.OU]), ("ai", [Viseme.E, Viseme.IH]), ("ay", [Viseme.E, Viseme.IH]), ("ey", [Viseme.E, Viseme.IH]),
        ("oi", [Viseme.OH, Viseme.IH]), ("oy", [Viseme.OH, Viseme.IH]), ("au", [Viseme.OH]), ("aw", [Viseme.OH]), ("oa", [Viseme.OH]),
        ("er", [Viseme.RR]), ("ir", [Viseme.RR]), ("ur", [Viseme.RR]),
        ("a", [Viseme.AA]), ("e", [Viseme.E]), ("i", [Viseme.IH]), ("o", [Viseme.OH]), ("u", [Viseme.OU]), ("y", [Viseme.IH]),
        ("b", [Viseme.PP]), ("m", [Viseme.PP]), ("p", [Viseme.PP]), ("f", [Viseme.FF]), ("v", [Viseme.FF]),
        ("t", [Viseme.DD]), ("d", [Viseme.DD]), ("n", [Viseme.NN]), ("l", [Viseme.NN]), ("k", [Viseme.KK]), ("g", [Viseme.KK]),
        ("c", [Viseme.KK]), ("x", [Viseme.KK, Viseme.SS]), ("s", [Viseme.SS]), ("z", [Viseme.SS]), ("j", [Viseme.CH]),
        ("r", [Viseme.RR]), ("w", [Viseme.OU])
    ];
    private static readonly string[] Digits = ["zero", "one", "two", "three", "four", "five", "six", "seven", "eight", "nine"];

    /// <summary>
    /// Estimate the cues of an English line from its spelling, spread over its length in seconds. Punctuation pauses.
    /// The mouth moves with the words without a recording to analyze, but it drifts from the sounds of a real one. The
    /// last cue is <see cref="Viseme.Rest"/> at the end.
    /// </summary>
    public static MouthCue[] FromText(string text, float seconds)
    {
        ArgumentNullException.ThrowIfNull(text);
        if (!(seconds > 0 && float.IsFinite(seconds))) throw new ArgumentOutOfRangeException(nameof(seconds));
        var shapes = new List<(Viseme Shape, float Length)>();
        void Add(Viseme shape, float length)
        {
            if (shapes.Count > 0 && shapes[^1].Shape == shape) shapes[^1] = (shape, MathF.Max(shapes[^1].Length, length));
            else shapes.Add((shape, length));
            if (shapes.Count > MaxCues) throw new ArgumentException("The line is too long.", nameof(text));
        }
        string lower = text.ToLowerInvariant();
        for (int i = 0; i < lower.Length;)
        {
            if (char.IsAsciiDigit(lower[i])) Word(Digits[lower[i++] - '0']);
            else if (char.IsLetter(lower[i]))
            {
                int start = i;
                while (i < lower.Length && (char.IsLetter(lower[i]) || lower[i] is '\'' or '’')) i++;
                Word(lower[start..i]);
            }
            else
            {
                // A pause at either end would only delay the line.
                float pause = lower[i++] switch { '.' or '!' or '?' or '…' or '\n' => 4, ',' or ';' or ':' or '–' or '—' => 2.5f, _ => 0 };
                if (pause > 0 && shapes.Count > 0) Add(Viseme.Rest, pause);
            }
        }
        while (shapes.Count > 0 && shapes[^1].Shape == Viseme.Rest) shapes.RemoveAt(shapes.Count - 1);
        // The mouth closes in the time of one more sound.
        float total = shapes.Sum(s => s.Length) + 1, at = 0;
        var cues = new MouthCue[shapes.Count + 1];
        for (int i = 0; i < shapes.Count; i++)
        {
            cues[i] = new(at / total * seconds, shapes[i].Shape);
            at += shapes[i].Length;
        }
        cues[^1] = new(seconds, Viseme.Rest);
        return cues;

        void Word(string word)
        {
            for (int i = 0; i < word.Length;)
            {
                // A final e is silent, unless it is the word's only vowel.
                if (word[i] == 'e' && i == word.Length - 1 && word.AsSpan(0, i).IndexOfAny("aeiouy") >= 0) break;
                if (word[i] == 'c' && i + 1 < word.Length && (word[i + 1] is 'e' or 'i' or 'y'))
                {
                    Add(Viseme.SS, 1);
                    i++;
                    continue;
                }
                bool found = false;
                foreach (var (letters, sounds) in Spellings)
                {
                    if (!word.AsSpan(i).StartsWith(letters, StringComparison.Ordinal)) continue;
                    foreach (var sound in sounds) Add(sound, sound >= Viseme.AA ? 1.6f : 1);
                    i += letters.Length;
                    found = true;
                    break;
                }
                if (found) continue;
                // An accented or foreign letter is most likely a vowel. An h or an apostrophe has no shape.
                if (word[i] > 127 && char.IsLetter(word[i])) Add(Viseme.E, 1.6f);
                i++;
            }
        }
    }
}
