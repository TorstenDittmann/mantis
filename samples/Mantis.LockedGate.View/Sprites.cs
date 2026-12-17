namespace Mantis.LockedGate.View;

internal sealed partial class PixelArt
{
    private const int Ink = 0x14122e;
    private const int Gold = 0xffb64a;
    private const int Shine = 0xfff5ae;
    private const int Mint = 0x62f6d5;

    private void DrawPlayer()
    {
        Oval(18, 30, 12, 3, Ink, 145);
        Rect(12, 25, 5, 6, Ink);
        Rect(20, 25, 5, 6, Ink);
        Rect(13, 26, 3, 3, 0x85484b);
        Rect(21, 26, 3, 3, 0x85484b);
        Rect(11, 20, 15, 7, Ink);
        Rect(12, 20, 13, 5, 0xd65a35);
        Rect(13, 20, 9, 5, Gold);
        Rect(16, 20, 2, 5, 0xffdf76);
        Rect(22, 20, 5, 4, 0xb83a3a);
        Oval(18, 13, 11, 10, Ink);
        Oval(18, 13, 10, 9, 0xb49cb0);
        Oval(17, 12, 9, 8, 0xf9d8a1);
        Oval(16, 11, 7, 7, 0xfffbe2);
        Oval(20, 15, 8, 6, Ink);
        Oval(21, 15, 6, 4, 0x272138);
        Rect(18, 13, 2, 4, 0xfff7a1);
        Rect(24, 13, 2, 4, 0xfff7a1);
        Rect(12, 20, 13, 2, 0xff7733);
        Rect(11, 19, 8, 2, Gold);
        for (int i = 0; i < 12; i++)
        {
            int y = 20 - i / 4 + (i > 8 ? 2 : 0);
            Rect(12 - i, y - 1, 1, 6, Ink);
            Rect(12 - i, y, 1, 4, 0xff6735);
            Pixel(12 - i, y, Gold);
        }
        Rect(8, 4, 5, 2, 0x2c8a77);
        Rect(7, 2, 4, 3, Mint);
        Rect(13, 0, 3, 5, 0x298973);
        Rect(14, 0, 4, 3, Mint);
    }

    private void DrawKey()
    {
        Oval(18, 32, 9, 2, Ink, 170);
        for (int i = 0; i < 14; i++)
        {
            Rect(6 + i, 23 - i, 5, 5, 0xab4f25);
            Rect(6 + i, 22 - i, 5, 4, Gold);
            Rect(6 + i, 22 - i, 3, 2, Shine);
        }
        Rect(8, 26, 5, 4, Gold);
        Rect(13, 21, 4, 5, Gold);
        Pixel(13, 22, Shine);
        Oval(23, 12, 8, 8, 0x9c4b26);
        Oval(23, 11, 8, 8, Shine);
        Oval(23, 12, 7, 7, Gold);
        Oval(23, 12, 4, 4, 0xc36a2f);
        Oval(23, 11, 3, 3, 0, 0);
        Rect(24, 5, 3, 2, 0xfffdf0);
    }

    private void DrawBars(int open)
    {
        // The lit center line remains until collision clears the passage.
        Rect(11, 0, 2, 32, 0xff8a35);
        Rect(11, 0, 1, 32, Shine);
        for (int i = 0; i < 14 - open * 2; i++)
            foreach (int y in new[] { i, 31 - i })
            {
                Rect(7, y, 10, 1, 0x2d2039);
                Rect(9, y, 6, 1, 0x81403a);
                Rect(10, y, 2, 1, Gold);
                if (i % 5 == 0)
                {
                    Rect(5, y, 14, 1, 0xc3753a);
                    Rect(7, y, 3, 1, Shine);
                }
            }
    }

    private void DrawLock()
    {
        Oval(8, 6, 5, 6, Ink);
        Oval(8, 6, 4, 5, Shine);
        Oval(8, 6, 2, 3, 0x754038);
        Rect(1, 5, 14, 11, Ink);
        Rect(2, 6, 12, 9, 0xe37e28);
        Rect(2, 6, 12, 7, Gold);
        Rect(2, 6, 12, 1, Shine);
        Oval(8, 10, 2, 2, Ink);
        Rect(7, 10, 3, 4, Ink);
    }

    private void DrawLabel(string label)
    {
        // Five-by-seven alphabet stored as columns, least significant bit at the top.
        static int[] Glyph(char c) => c switch
        {
            'A' => [126, 9, 9, 9, 126],
            'C' => [62, 65, 65, 65, 34],
            'D' => [127, 65, 65, 34, 28],
            'E' => [127, 73, 73, 73, 65],
            'F' => [127, 9, 9, 9, 1],
            'G' => [62, 65, 73, 73, 122],
            'I' => [0, 65, 127, 65, 0],
            'K' => [127, 8, 20, 34, 65],
            'L' => [127, 64, 64, 64, 64],
            'M' => [127, 2, 12, 2, 127],
            'N' => [127, 2, 4, 8, 127],
            'O' => [62, 65, 65, 65, 62],
            'P' => [127, 9, 9, 9, 6],
            'R' => [127, 9, 25, 41, 70],
            'S' => [70, 73, 73, 73, 49],
            'T' => [1, 1, 127, 1, 1],
            'U' => [63, 64, 64, 64, 63],
            'V' => [31, 32, 64, 32, 31],
            'W' => [127, 32, 24, 32, 127],
            'Y' => [3, 4, 120, 4, 3],
            _ => [0, 0, 0, 0, 0]
        };
        int width = 20 + 6 * label.Length;
        int accent = label is "GATE CLEARED" or "OPEN" ? Mint : 0xffd28a;
        Rect(2, 0, width - 4, 16, 0x10132e);
        Rect(0, 2, width, 12, 0x10132e);
        for (int k = 0; k < 2; k++)
            Rect(k == 0 ? 3 : width - 5, 7, 2, 2, accent);
        for (int i = 0; i < label.Length; i++)
        {
            int[] columns = Glyph(label[i]);
            for (int x = 0; x < 5; x++)
                for (int y = 0; y < 7; y++)
                    if ((columns[x] & (1 << y)) != 0)
                        Pixel(10 + 6 * i + x, 4 + y, accent);
        }
    }
}
