using System.Numerics;
using System.Text;

namespace Mantis.Rendering;

/// <summary>A run of text with its own color inside one layout. Null keeps the style's color.</summary>
public readonly record struct TextSpan(string Text, Vector4? Color = null);

/// <summary>How a layout draws: the fallback chain, size in logical units and the face to match.</summary>
public sealed record TextStyle(Typeface Typeface, float Size = 16)
{
    public Vector4 Color { get; init; } = Vector4.One;
    /// <summary>CSS weight 100–900. A face lighter than requested is emboldened when it is at least 200 lighter.</summary>
    public int Weight { get; init; } = 400;
    /// <summary>Width class 1–9. Condensed faces are 3 or lower.</summary>
    public int Stretch { get; init; } = 5;
    /// <summary>Request an italic face. Upright faces are slanted when the family has none.</summary>
    public bool Italic { get; init; }
    /// <summary>Line advance as a multiple of Size. Null uses the primary face's ascender, descender and gap.</summary>
    public float? LineHeight { get; init; }
    /// <summary>Extra space after every character, in logical units.</summary>
    public float LetterSpacing { get; init; }
    public TextAlign Align { get; init; } = TextAlign.Left;

    internal void Check()
    {
        ArgumentNullException.ThrowIfNull(Typeface);
        if (!float.IsFinite(Size) || Size <= 0) throw new ArgumentOutOfRangeException(nameof(Size));
        if (LineHeight is { } line && !(float.IsFinite(line) && line > 0)) throw new ArgumentOutOfRangeException(nameof(LineHeight));
        if (!float.IsFinite(LetterSpacing)) throw new ArgumentOutOfRangeException(nameof(LetterSpacing));
    }
}

/// <summary>One positioned glyph. X is the pen position and Baseline the line's baseline, both in layout units.</summary>
public readonly record struct PlacedGlyph(Font Font, int Glyph, float X, float Baseline, float Size, Vector4 Color,
    int Index, int Line)
{
    /// <summary>The face is lighter than the style asks for, so the program thickens it.</summary>
    public bool Embolden { get; init; }
    /// <summary>The face is upright but the style asks for italic, so the program slants it.</summary>
    public bool Slant { get; init; }
}

/// <summary>A laid-out line: the source characters it holds, its offset for alignment and its box.</summary>
public readonly record struct TextLine(int Start, int End, float Left, float Width, float Top, float Baseline, float Height);

/// <summary>
/// Measured, wrapped and aligned text. Lines break at spaces, after hyphens and between CJK
/// characters, keep closing punctuation off a line's start and opening punctuation off its end, and
/// break inside a word only when the word alone is wider than the limit. Draw it with Hud.Text.
/// </summary>
public sealed class TextLayout
{
    private readonly float[] _caret;
    private readonly int[] _caretLine;

    public string Text { get; }
    public TextStyle Style { get; }
    public float MaxWidth { get; }
    /// <summary>The widest line without trailing spaces.</summary>
    public float Width { get; }
    /// <summary>The sum of line heights.</summary>
    public float Height { get; }
    /// <summary>The width lines align within: MaxWidth when finite, otherwise Width.</summary>
    public float BoxWidth { get; }
    public IReadOnlyList<TextLine> Lines { get; }
    public IReadOnlyList<PlacedGlyph> Glyphs { get; }

    public static TextLayout Create(string text, TextStyle style, float maxWidth = float.PositiveInfinity) =>
        Create([new TextSpan(text ?? throw new ArgumentNullException(nameof(text)))], style, maxWidth);

    public static TextLayout Create(IReadOnlyList<TextSpan> spans, TextStyle style, float maxWidth = float.PositiveInfinity)
    {
        ArgumentNullException.ThrowIfNull(spans);
        ArgumentNullException.ThrowIfNull(style);
        style.Check();
        if (float.IsNaN(maxWidth) || maxWidth <= 0) throw new ArgumentOutOfRangeException(nameof(maxWidth));
        return new TextLayout(spans, style, maxWidth);
    }

    /// <summary>
    /// Lay out text inside a box. Text that needs more room than the box has gets smaller until it fits, so a long
    /// translation never leaves it. The result's Style has the size used.
    /// </summary>
    public static TextLayout Fit(IReadOnlyList<TextSpan> spans, TextStyle style, float width, float height)
    {
        if (!(width > 0)) throw new ArgumentOutOfRangeException(nameof(width));
        if (!(height > 0)) throw new ArgumentOutOfRangeException(nameof(height));
        var layout = Create(spans, style, width);
        while (layout.Height > height || layout.Width > width)
        {
            // A step of the size changes the lines too, so measure again after each one. Close in on a far one at once.
            float over = MathF.Max(layout.Height / height / 4, layout.Width / width);
            style = style with { Size = style.Size / Math.Clamp(over, 1.04f, 2) };
            layout = Create(spans, style, width);
        }
        return layout;
    }

    private TextLayout(IReadOnlyList<TextSpan> spans, TextStyle style, float maxWidth)
    {
        var builder = new StringBuilder();
        var colors = new List<(int End, Vector4 Color)>();
        foreach (var span in spans)
        {
            ArgumentNullException.ThrowIfNull(span.Text);
            builder.Append(span.Text);
            colors.Add((builder.Length, span.Color ?? style.Color));
        }
        Text = builder.ToString();
        Style = style;
        MaxWidth = maxWidth;
        _caret = new float[Text.Length + 1];
        _caretLine = new int[Text.Length + 1];

        var primary = style.Typeface.Primary(style.Weight, style.Stretch, style.Italic);
        float em = style.Size / primary.UnitsPerEm;
        float ascent = primary.Ascender * em, descent = -primary.Descender * em;
        float lineHeight = style.LineHeight is { } multiple ? multiple * style.Size : (primary.Ascender - primary.Descender + primary.LineGap) * em;
        float baselineOffset = (lineHeight - ascent - descent) / 2 + ascent;

        var glyphs = new List<PlacedGlyph>(Text.Length);
        var lines = new List<TextLine>();
        var advances = new List<float>(Text.Length);
        int colorIndex = 0;
        Vector4 ColorAt(int index)
        {
            while (colorIndex < colors.Count - 1 && index >= colors[colorIndex].End) colorIndex++;
            while (colorIndex > 0 && index < colors[colorIndex - 1].End) colorIndex--;
            return colors.Count == 0 ? style.Color : colors[colorIndex].Color;
        }

        int lineStart = 0, lineGlyphs = 0;
        int i = 0;
        float x = 0;
        // The last place this line may break: the character after it, glyphs before it, and the width before it.
        (int Index, int Glyphs, float Width)? breakAt = null;
        int previous = -1;
        Font? previousFont = null;
        int previousGlyph = 0;
        float top = 0;
        float widest = 0;

        void EndLine(int end, int next, float width)
        {
            lines.Add(new TextLine(lineStart, end, 0, width, top, top + baselineOffset, lineHeight));
            for (int k = lineStart; k <= end && k < _caret.Length; k++) _caretLine[k] = lines.Count - 1;
            widest = MathF.Max(widest, width);
            top += lineHeight;
            lineStart = next;
            lineGlyphs = glyphs.Count;
            x = 0;
            breakAt = null;
            previous = -1;
            previousFont = null;
        }

        float TrailingTrim(int endGlyphs)
        {
            // Width of the line up to endGlyphs, without trailing spaces.
            float width = 0;
            for (int g = lineGlyphs; g < endGlyphs; g++)
            {
                int c = Scalar(Text, glyphs[g].Index);
                if (!IsSpace(c)) width = glyphs[g].X + advances[g];
            }
            return width;
        }

        while (i < Text.Length)
        {
            int c = Scalar(Text, i);
            int length = c > 0xFFFF ? 2 : 1;
            if (c == '\r' || c == '\n' || c == 0x2028 || c == 0x2029)
            {
                _caret[i] = x;
                int next = i + (c == '\r' && i + 1 < Text.Length && Text[i + 1] == '\n' ? 2 : 1);
                EndLine(i, next, TrailingTrim(glyphs.Count));
                i = next;
                continue;
            }
            if (previous >= 0 && CanBreak(previous, c)) breakAt = (i, glyphs.Count, x);

            var (font, glyph) = style.Typeface.Resolve(c == '\t' ? ' ' : c, style.Weight, style.Stretch, style.Italic);
            float scale = style.Size / font.UnitsPerEm;
            if (previousFont == font) x += font.Kerning(previousGlyph, glyph) * scale;
            float advance = font.Advance(glyph) * scale * (c == '\t' ? 4 : 1) + style.LetterSpacing;
            bool embolden = style.Weight - font.Weight >= 200;
            if (embolden) advance += style.Size / 24;

            if (x + advance > maxWidth && !IsSpace(c) && glyphs.Count > lineGlyphs)
            {
                if (breakAt is { } at && at.Glyphs > lineGlyphs)
                {
                    glyphs.RemoveRange(at.Glyphs, glyphs.Count - at.Glyphs);
                    advances.RemoveRange(at.Glyphs, advances.Count - at.Glyphs);
                    int end = at.Index;
                    _caret[end] = at.Width;
                    EndLine(end, end, TrailingTrim(glyphs.Count));
                    i = end;
                    continue;
                }
                // The word alone is too wide: break inside it.
                _caret[i] = x;
                EndLine(i, i, TrailingTrim(glyphs.Count));
                continue;
            }

            _caret[i] = x;
            if (length == 2) _caret[i + 1] = x;
            glyphs.Add(new PlacedGlyph(font, glyph, x, 0, style.Size, ColorAt(i), i, lines.Count)
            {
                Embolden = embolden, Slant = style.Italic && !font.Italic
            });
            advances.Add(advance);
            x += advance;
            previous = c;
            previousFont = font;
            previousGlyph = glyph;
            i += length;
        }
        _caret[Text.Length] = x;
        EndLine(Text.Length, Text.Length, TrailingTrim(glyphs.Count));

        Width = widest;
        Height = top;
        BoxWidth = float.IsFinite(maxWidth) ? maxWidth : widest;
        float anchor = style.Align switch { TextAlign.Center => .5f, TextAlign.Right => 1, _ => 0 };
        for (int l = 0; l < lines.Count; l++)
            lines[l] = lines[l] with { Left = (BoxWidth - lines[l].Width) * anchor };
        for (int g = 0; g < glyphs.Count; g++)
        {
            var line = lines[glyphs[g].Line];
            glyphs[g] = glyphs[g] with { X = glyphs[g].X + line.Left, Baseline = line.Baseline };
        }
        for (int k = 0; k < _caret.Length; k++) _caret[k] += lines[_caretLine[k]].Left;
        Lines = lines;
        Glyphs = glyphs;
    }

    /// <summary>The caret before a character: its X, the line's top, and the line's height.</summary>
    public (float X, float Top, float Height) Caret(int index)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(index);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(index, Text.Length);
        var line = Lines[_caretLine[index]];
        return (_caret[index], line.Top, line.Height);
    }

    /// <summary>The line holding the caret before a character.</summary>
    public int LineOf(int index)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(index);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(index, Text.Length);
        return _caretLine[index];
    }

    /// <summary>The caret index nearest a point in layout units, for pointer placement in text fields.</summary>
    public int IndexAt(Vector2 point)
    {
        int line = 0;
        while (line < Lines.Count - 1 && point.Y >= Lines[line].Top + Lines[line].Height) line++;
        var l = Lines[line];
        int best = l.Start;
        float bestDistance = float.MaxValue;
        for (int k = l.Start; k <= l.End; k++)
        {
            if (k > l.Start && k < Text.Length && char.IsLowSurrogate(Text[k])) continue;
            if (_caretLine[k] != line && k != l.End) continue;
            float distance = MathF.Abs(_caret[k] - point.X);
            if (distance < bestDistance) (best, bestDistance) = (k, distance);
        }
        return best;
    }

    /// <summary>The scalar at an index, or the lone surrogate itself when the pair is broken.</summary>
    internal static int Scalar(string text, int index) =>
        char.IsHighSurrogate(text[index]) && index + 1 < text.Length && char.IsLowSurrogate(text[index + 1])
            ? char.ConvertToUtf32(text[index], text[index + 1]) : text[index];

    internal static bool IsSpace(int c) => c is ' ' or '\t' or 0x3000 or 0x00A0 or 0x2002 or 0x2003 or 0x2009;

    private static bool IsIdeographic(int c) =>
        c is >= 0x2E80 and <= 0x2FDF or >= 0x3000 and <= 0x303F or >= 0x3040 and <= 0x30FF or >= 0x3100 and <= 0x31FF
            or >= 0x3400 and <= 0x4DBF or >= 0x4E00 and <= 0x9FFF or >= 0xA000 and <= 0xA4CF or >= 0xAC00 and <= 0xD7AF
            or >= 0xF900 and <= 0xFAFF or >= 0xFE30 and <= 0xFE4F or >= 0xFF00 and <= 0xFFEF or >= 0x20000 and <= 0x3FFFF;

    // Closing punctuation, small kana and iteration marks never start a line (kinsoku).
    private const string NoBreakBefore = "、。，．：；？！）」』】〕〉》｝〙〗〟’”ー・ぁぃぅぇぉっゃゅょゎゕゖァィゥェォッャュョヮヵヶ々〻‐゠–〜～…‥,.;:!?)]}%";
    // Opening punctuation never ends a line.
    private const string NoBreakAfter = "（「『【〔〈《｛〘〖〝‘“([{";

    private static bool In(string set, int c) => c <= 0xFFFF && set.Contains((char)c);

    /// <summary>Whether a line may break between two characters.</summary>
    internal static bool CanBreak(int before, int after)
    {
        if (IsSpace(after)) return false;
        if (In(NoBreakBefore, after) || In(NoBreakAfter, before)) return false;
        if (IsSpace(before)) return before != 0x00A0;
        if ((before is '-' or 0x2010 or 0x2013 or 0x2014 or '/') && char.IsLetterOrDigit((char)Math.Min(after, 0xFFFF))) return true;
        return IsIdeographic(before) || IsIdeographic(after);
    }
}

/// <summary>
/// The last few layouts a widget asked for. One update measures at the available width and then arranges and
/// draws at the content width, so a single layout would be rebuilt several times per frame.
/// </summary>
internal sealed class TextLayoutCache
{
    private readonly record struct Entry(IReadOnlyList<TextSpan>? Spans, TextLayout Layout);
    // Most recent first.
    private readonly List<Entry> _recent = new(Capacity);
    private const int Capacity = 3;

    public TextLayout Get(string text, TextStyle style, float width, IReadOnlyList<TextSpan>? spans = null)
    {
        for (int i = 0; i < _recent.Count; i++)
        {
            var (from, layout) = _recent[i];
            if (!ReferenceEquals(from, spans) || !layout.MaxWidth.Equals(width) || layout.Text != text
                || !layout.Style.Equals(style)) continue;
            for (; i > 0; i--) _recent[i] = _recent[i - 1];
            _recent[0] = new(from, layout);
            return layout;
        }
        var created = spans != null ? TextLayout.Create(spans, style, width) : TextLayout.Create(text, style, width);
        if (_recent.Count == Capacity) _recent.RemoveAt(Capacity - 1);
        _recent.Insert(0, new(spans, created));
        return created;
    }
}
