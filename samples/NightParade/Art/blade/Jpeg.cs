/// <summary>Writes a plain JPEG without any other program, so that a fresh checkout can prepare its pictures anywhere. Colour is kept at full size, because a relief needs it.</summary>
static class Jpeg
{
    private static readonly int[] Zigzag = [0, 1, 8, 16, 9, 2, 3, 10, 17, 24, 32, 25, 18, 11, 4, 5, 12, 19, 26, 33, 40, 48, 41, 34, 27, 20, 13, 6, 7, 14, 21, 28, 35, 42, 49, 56, 57, 50, 43, 36, 29, 22, 15, 23, 30, 37, 44, 51, 58, 59, 52, 45, 38, 31, 39, 46, 53, 60, 61, 54, 47, 55, 62, 63];
    private static readonly int[] Coarse = [16, 11, 10, 16, 24, 40, 51, 61, 12, 12, 14, 19, 26, 58, 60, 55, 14, 13, 16, 24, 40, 57, 69, 56, 14, 17, 22, 29, 51, 87, 80, 62, 18, 22, 37, 56, 68, 109, 103, 77, 24, 35, 55, 64, 81, 104, 113, 92, 49, 64, 78, 87, 103, 121, 120, 101, 72, 92, 95, 98, 112, 100, 103, 99];
    // The usual tables of the standard: how many codes have each length, and what they mean.
    private static readonly byte[] DcCounts = [0, 1, 5, 1, 1, 1, 1, 1, 1, 0, 0, 0, 0, 0, 0, 0], DcMeans = [0, 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11], AcCounts = [0, 2, 1, 3, 3, 2, 4, 3, 5, 5, 4, 4, 0, 0, 1, 0x7d];
    private static readonly byte[] AcMeans = Convert.FromHexString("01020300041105122131410613516107227114328191A1082342B1C11552D1F02433627282090A161718191A25262728292A3435363738393A434445464748494A535455565758595A636465666768696A737475767778797A838485868788898A92939495969798999AA2A3A4A5A6A7A8A9AAB2B3B4B5B6B7B8B9BAC2C3C4C5C6C7C8C9CAD2D3D4D5D6D7D8D9DAE1E2E3E4E5E6E7E8E9EAF1F2F3F4F5F6F7F8F9FA");

    /// <param name="quality">From 1 to 100.</param>
    public static byte[] Write(int width, int height, byte[] rgb, int quality)
    {
        var file = new MemoryStream(); int scale = quality < 50 ? 5000 / quality : 200 - quality * 2; var step = Coarse.Select(c => Math.Clamp((c * scale + 50) / 100, 1, 255)).ToArray();
        void Part(byte kind, params byte[] body) { file.Write([0xff, kind, (byte)((body.Length + 2) >> 8), (byte)(body.Length + 2)]); file.Write(body); }
        file.Write([0xff, 0xd8]); Part(0xe0, (byte)'J', (byte)'F', (byte)'I', (byte)'F', 0, 1, 1, 0, 0, 1, 0, 1, 0, 0); Part(0xdb, [0, .. Zigzag.Select(z => (byte)step[z])]);
        Part(0xc0, 8, (byte)(height >> 8), (byte)height, (byte)(width >> 8), (byte)width, 3, 1, 0x11, 0, 2, 0x11, 0, 3, 0x11, 0); Part(0xc4, [0, .. DcCounts, .. DcMeans]); Part(0xc4, [0x10, .. AcCounts, .. AcMeans]); Part(0xda, 3, 1, 0, 2, 0, 3, 0, 0, 63, 0);
        var dc = Codes(DcCounts, DcMeans); var ac = Codes(AcCounts, AcMeans); uint held = 0; int bits = 0;
        void Put(int value, int length) { for (int i = length - 1; i >= 0; i--) { held = held << 1 | (uint)(value >> i & 1); if (++bits == 8) { file.WriteByte((byte)held); if ((byte)held == 0xff) file.WriteByte(0); bits = 0; held = 0; } } }
        static int Size(int v) { v = Math.Abs(v); int n = 0; while (v > 0) { n++; v >>= 1; } return n; }
        var cos = new float[8, 8]; for (int k = 0; k < 8; k++) for (int x = 0; x < 8; x++) cos[k, x] = MathF.Cos((2 * x + 1) * k * MathF.PI / 16) * (k == 0 ? MathF.Sqrt(.125f) : .5f);
        var before = new int[3]; var block = new float[64]; var half = new float[64]; var level = new int[64];
        for (int by = 0; by < height; by += 8) for (int bx = 0; bx < width; bx += 8) for (int c = 0; c < 3; c++)
        {
            for (int y = 0; y < 8; y++) for (int x = 0; x < 8; x++)
            {
                int i = (Math.Min(by + y, height - 1) * width + Math.Min(bx + x, width - 1)) * 3; float r = rgb[i], g = rgb[i + 1], b = rgb[i + 2];
                block[y * 8 + x] = c == 0 ? .299f * r + .587f * g + .114f * b - 128 : c == 1 ? -.168736f * r - .331264f * g + .5f * b : .5f * r - .418688f * g - .081312f * b;
            }
            for (int y = 0; y < 8; y++) for (int k = 0; k < 8; k++) { float s = 0; for (int x = 0; x < 8; x++) s += block[y * 8 + x] * cos[k, x]; half[y * 8 + k] = s; }
            for (int k = 0; k < 8; k++) for (int x = 0; x < 8; x++) { float s = 0; for (int y = 0; y < 8; y++) s += half[y * 8 + x] * cos[k, y]; level[k * 8 + x] = (int)MathF.Round(s / step[k * 8 + x]); }
            int off = level[0] - before[c], size = Size(off); before[c] = level[0]; Put(dc[size].Code, dc[size].Length); Put(off < 0 ? off + (1 << size) - 1 : off, size); int zeros = 0;
            for (int k = 1; k < 64; k++)
            {
                int v = level[Zigzag[k]]; if (v == 0) { zeros++; continue; }
                for (; zeros > 15; zeros -= 16) Put(ac[0xf0].Code, ac[0xf0].Length);
                size = Size(v); var code = ac[zeros << 4 | size]; Put(code.Code, code.Length); Put(v < 0 ? v + (1 << size) - 1 : v, size); zeros = 0;
            }
            if (zeros > 0) Put(ac[0].Code, ac[0].Length);
        }
        if (bits > 0) Put(0x7f, 8 - bits); file.Write([0xff, 0xd9]); return file.ToArray();
    }

    private static (int Code, int Length)[] Codes(byte[] counts, byte[] means)
    {
        var all = new (int, int)[256]; int code = 0, next = 0; for (int length = 1; length <= 16; length++) { for (int i = 0; i < counts[length - 1]; i++) all[means[next++]] = (code++, length); code <<= 1; }
        return all;
    }
}
