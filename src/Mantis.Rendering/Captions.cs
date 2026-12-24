using System.Globalization;
using System.Net;
using System.Text;

namespace Mantis.Rendering;

/// <summary>Words said from <paramref name="Start"/> to <paramref name="End"/> seconds of a recording.</summary>
/// <param name="Text">The key of a text, or the words themselves when a file holds them.</param>
/// <param name="Speaker">The key of the speaker's name, or the name itself, or null.</param>
public readonly record struct Caption(float Start, float End, string Text, string? Speaker = null);

/// <summary>
/// What is said in one recording and when, in seconds from its start. Ask for the captions at the time the sound has
/// reached, or lay them on a <see cref="TimelineTrack{T}"/> with the same clip as the sound. Reading the time from the
/// game instead of counting along keeps them right after a pause, a seek or a skip. See docs/dialogue.md#subtitles.
/// </summary>
public sealed class Captions
{
    private const int MaxCaptions = 65536, MaxBytes = 4 << 20;
    private readonly Caption[] _captions;

    public Captions(params Caption[] captions)
    {
        ArgumentNullException.ThrowIfNull(captions);
        _captions = [.. captions];
        for (int i = 0; i < _captions.Length; i++)
        {
            var (start, end, text, _) = _captions[i];
            if (text is null) throw new ArgumentException($"Caption {i} has no text.", nameof(captions));
            if (!(start >= 0 && end > start && float.IsFinite(end))) throw new ArgumentException($"Caption {i} needs a start of zero or more and a later end.", nameof(captions));
            if (i > 0 && start < _captions[i - 1].Start) throw new ArgumentException($"Caption {i} starts before the one ahead of it. List them in order.", nameof(captions));
            Duration = MathF.Max(Duration, end);
        }
        All = Array.AsReadOnly(_captions);
    }

    public IReadOnlyList<Caption> All { get; }
    /// <summary>The end of the last caption in seconds.</summary>
    public float Duration { get; }

    /// <summary>The captions at a time, in order. More than one when people talk at once.</summary>
    public IEnumerable<Caption> At(float seconds)
    {
        foreach (var caption in _captions)
        {
            if (caption.Start > seconds) yield break;
            if (seconds < caption.End) yield return caption;
        }
    }

    /// <summary>Read a WebVTT or SubRip file. Throws InvalidDataException naming the line.</summary>
    public static Captions Load(Stream input)
    {
        ArgumentNullException.ThrowIfNull(input);
        using var copy = new MemoryStream();
        var buffer = new byte[16384];
        for (int count; (count = input.Read(buffer)) > 0;)
        {
            copy.Write(buffer, 0, count);
            if (copy.Length > MaxBytes) throw new InvalidDataException("Caption files are limited to 4 MiB.");
        }
        copy.Position = 0;
        using var reader = new StreamReader(copy, Encoding.UTF8);
        return Read(reader.ReadToEnd());
    }

    /// <summary>
    /// Read WebVTT, whose <c>&lt;v Name&gt;</c> gives the speaker, or SubRip. Each caption holds the key of a text, or
    /// words for a recording that exists in one language only. Positions, styles and notes are left out.
    /// </summary>
    public static Captions Read(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        string[] lines = text.TrimStart('\uFEFF').ReplaceLineEndings("\n").Split('\n');
        var captions = new List<Caption>();
        for (int i = 0; i < lines.Length; i++)
        {
            // A note may hold an arrow of its own.
            if (lines[i] == "NOTE" || lines[i].StartsWith("NOTE ", StringComparison.Ordinal))
            {
                while (i + 1 < lines.Length && lines[i + 1].Trim().Length > 0) i++;
                continue;
            }
            int arrow = lines[i].IndexOf("-->", StringComparison.Ordinal);
            if (arrow < 0) continue;
            int at = i + 1;
            // Settings such as the position may follow the end.
            float start = Seconds(lines[i][..arrow].Trim(), at), end = Seconds(lines[i][(arrow + 3)..].Trim().Split(' ', '\t')[0], at);
            var words = new List<string>();
            while (i + 1 < lines.Length && lines[i + 1].Trim().Length > 0) words.Add(lines[++i].Trim());
            var (said, speaker) = Plain(string.Join('\n', words));
            if (said.Length == 0) continue;
            if (captions.Count == MaxCaptions) throw new InvalidDataException($"A file is limited to {MaxCaptions} captions.");
            if (end <= start) throw new InvalidDataException($"The caption on line {at} ends before it starts.");
            captions.Add(new(start, end, said, speaker));
        }
        if (captions.Count == 0) throw new InvalidDataException("Expected captions in WebVTT or SubRip format.");
        return new([.. captions.OrderBy(static c => c.Start)]);
    }

    // 01:02:03.450, 02:03.450 or 01:02:03,450
    private static float Seconds(string time, int line)
    {
        string[] parts = time.Replace(',', '.').Split(':');
        double seconds = 0;
        bool good = parts.Length is 2 or 3;
        for (int i = 0; good && i < parts.Length; i++)
        {
            good = double.TryParse(parts[i], i == parts.Length - 1 ? NumberStyles.AllowDecimalPoint : NumberStyles.None, CultureInfo.InvariantCulture, out double part)
                && (i == 0 || part < 60);
            seconds = seconds * 60 + part;
        }
        return good ? (float)seconds : throw new InvalidDataException($"Invalid time '{time}' on line {line}.");
    }

    private static (string Text, string? Speaker) Plain(string text)
    {
        var plain = new StringBuilder();
        string? speaker = null;
        for (int i = 0; i < text.Length; i++)
        {
            int close = text[i] == '<' ? text.IndexOf('>', i) : -1;
            if (close < 0) { plain.Append(text[i]); continue; }
            string tag = text[(i + 1)..close];
            // <v Name> or <v.loud Name>
            if (tag.StartsWith('v') && tag.Length > 1 && tag[1] is ' ' or '.' && tag.IndexOf(' ') is > 0 and var space)
                speaker ??= WebUtility.HtmlDecode(tag[(space + 1)..].Trim());
            i = close;
        }
        return (WebUtility.HtmlDecode(plain.ToString()).Trim(), speaker);
    }
}
