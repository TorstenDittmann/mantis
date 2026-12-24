using System.Numerics;

namespace Mantis.Rendering;

/// <summary>A fixed 5×7 typeface. ASCII lowercase uses capital shapes. Unknown symbols draw a question mark.</summary>
public static class PixelFont
{
    public const int Advance = 6, LineHeight = 9;

    /// <summary>Text bounds in logical units, excluding the final column and row gaps.</summary>
    public static Vector2 Measure(ReadOnlySpan<char> text, float scale = 1)
    {
        CheckScale(scale);
        if (text.IsEmpty) return Vector2.Zero;
        int columns = 0, lines = 0;
        foreach (var line in text.EnumerateLines())
        {
            columns = Math.Max(columns, line.Length);
            lines++;
        }
        return new Vector2(LineWidth(columns), LineHeight * lines - 2) * scale;
    }

    internal static float LineWidth(int length) => Math.Max(0, (float)Advance * length - 1);

    internal static void CheckScale(float scale)
    {
        if (!float.IsFinite(scale) || scale <= 0) throw new ArgumentOutOfRangeException(nameof(scale));
    }

    /// <summary>Visit each continuous vertical stroke as (x, y, height). Useful for world-space signs.</summary>
    public static void Runs(ReadOnlySpan<char> text, Action<int, int, int> draw)
    {
        ArgumentNullException.ThrowIfNull(draw);
        int y = 0;
        foreach (var line in text.EnumerateLines())
        {
            int x = 0;
            foreach (var c in line)
            {
                if (c != ' ')
                {
                    var glyph = Columns(c);
                    for (int col = 0; col < 5; col++)
                    {
                        int bits = glyph[col];
                        for (int row = 0; row < 7;)
                        {
                            if ((bits & 1 << row) == 0) { row++; continue; }
                            int start = row++;
                            while ((bits & 1 << row) != 0) row++;
                            draw(x + col, y + start, row - start);
                        }
                    }
                }
                x += Advance;
            }
            y += LineHeight;
        }
    }

    /// <summary>The five columns of a letter, one bit per pixel, low bit at the top.</summary>
    internal static ReadOnlySpan<byte> Columns(char c)
    {
        int index = Symbols.IndexOf(c is >= 'a' and <= 'z' ? (char)(c - 32) : c);
        if (index < 0) index = Symbols.IndexOf('?');
        return Font.AsSpan(index * 5, 5);
    }

    private const string Symbols = "ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789" +
        "!?.,:;+-*/=<>%()[]_#&'\"@$\\^{|}~" + "\u0060";

    // Uppercase 5x7 letterforms, one bit per pixel, low bit at the top.
    private static readonly byte[] Font =
    [
        126,9,9,9,126, 127,73,73,73,54, 62,65,65,65,34, 127,65,65,34,28,
        127,73,73,73,65, 127,9,9,9,1, 62,65,73,73,122, 127,8,8,8,127,
        65,65,127,65,65, 32,64,65,63,1, 127,8,20,34,65, 127,64,64,64,64,
        127,2,12,2,127, 127,4,8,16,127, 62,65,65,65,62, 127,9,9,9,6,
        62,65,81,33,94, 127,9,25,41,70, 38,73,73,73,50, 1,1,127,1,1,
        63,64,64,64,63, 31,32,64,32,31, 127,32,24,32,127, 99,20,8,20,99,
        7,8,112,8,7, 97,81,73,69,67,
        62,81,73,69,62, 0,66,127,64,0, 98,81,73,73,70, 34,65,73,73,54,
        24,20,18,127,16, 39,69,69,69,57, 62,73,73,73,50, 1,113,9,5,3,
        54,73,73,73,54, 38,73,73,73,62,
        0,0,95,0,0, 2,1,81,9,6, 0,96,96,0,0, 0,64,48,0,0,       // ! ? . ,
        0,54,54,0,0, 0,64,54,0,0, 8,8,62,8,8, 8,8,8,8,8,      // : ; + -
        20,8,62,8,20, 64,48,8,6,1, 20,20,20,20,20, 8,20,34,0,0,
        0,0,34,20,8, 99,19,8,100,99, 0,28,34,65,0, 0,65,34,28,0,
        0,127,65,65,0, 0,65,65,127,0, 64,64,64,64,64, 20,127,20,127,20,
        54,73,85,34,80, 0,0,3,0,0, 0,3,0,3,0, 62,65,93,85,94,
        36,42,127,42,18, 1,6,8,48,64, 4,2,1,2,4, 8,54,65,65,0,
        0,0,127,0,0, 0,65,65,54,8, 8,4,8,16,8, 0,1,2,0,0
    ];
}
