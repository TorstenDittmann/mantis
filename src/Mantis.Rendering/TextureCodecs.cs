using System.Buffers.Binary;

namespace Mantis.Rendering;

/// <summary>
/// CPU decoders for the block layouts that Mantis preparation writes. They supply the RGBA8
/// fallback on devices without the matching compression and act as a reference in tests.
/// BC7 accepts mode 6, ETC2 accepts the individual and differential modes, and ASTC accepts
/// one-partition 4 × 4 blocks with direct LDR RGB or RGBA endpoints.
/// </summary>
public static class TextureCodecs
{
    public static void Decode(TextureFormat format, ReadOnlySpan<byte> blocks, int width, int height, Span<byte> rgba)
    {
        if (rgba.Length != width * height * 4) throw new ArgumentException("Expected one RGBA8 pixel per texel.");
        if (format == TextureFormat.Rgba8)
        {
            blocks[..rgba.Length].CopyTo(rgba);
            return;
        }
        if (blocks.Length != PreparedTexture.LevelBytes(format, width, height))
            throw new InvalidDataException($"Unexpected {format} level size.");
        Span<byte> block = stackalloc byte[64];
        int across = (width + 3) / 4;
        for (int by = 0; by < (height + 3) / 4; by++)
            for (int bx = 0; bx < across; bx++)
            {
                var source = blocks.Slice((by * across + bx) * 16, 16);
                switch (format)
                {
                    case TextureFormat.Bc7: DecodeBc7(source, block); break;
                    case TextureFormat.Bc5:
                        DecodeBc4(source[..8], block, 0);
                        DecodeBc4(source[8..], block, 1);
                        for (int i = 0; i < 16; i++) { block[4 * i + 2] = 0; block[4 * i + 3] = 255; }
                        break;
                    case TextureFormat.Astc4x4: Astc.DecodeBlock(source, block); break;
                    case TextureFormat.Etc2Rgba:
                        DecodeEtc(source[8..], block);
                        DecodeEac(source[..8], block, 3, false);
                        break;
                    case TextureFormat.EacRg:
                        DecodeEac(source[..8], block, 0, true);
                        DecodeEac(source[8..], block, 1, true);
                        for (int i = 0; i < 16; i++) { block[4 * i + 2] = 0; block[4 * i + 3] = 255; }
                        break;
                    default: throw new ArgumentOutOfRangeException(nameof(format));
                }
                for (int y = 0; y < 4 && by * 4 + y < height; y++)
                    for (int x = 0; x < 4 && bx * 4 + x < width; x++)
                        block.Slice((y * 4 + x) * 4, 4).CopyTo(rgba.Slice(((by * 4 + y) * width + bx * 4 + x) * 4));
            }
    }

    internal static readonly int[] Bc7Weights = [0, 4, 9, 13, 17, 21, 26, 30, 34, 38, 43, 47, 51, 55, 60, 64];

    private static ulong Bits(ReadOnlySpan<byte> block, int start, int count)
    {
        ulong lo = BinaryPrimitives.ReadUInt64LittleEndian(block), hi = BinaryPrimitives.ReadUInt64LittleEndian(block[8..]);
        UInt128 all = ((UInt128)hi << 64) | lo;
        return (ulong)((all >> start) & (((UInt128)1 << count) - 1));
    }

    private static void DecodeBc7(ReadOnlySpan<byte> source, Span<byte> rgba)
    {
        if ((source[0] & 0x7f) != 0x40) throw new InvalidDataException("Only BC7 mode 6 blocks are supported.");
        Span<int> e0 = stackalloc int[4], e1 = stackalloc int[4];
        int p0 = (int)Bits(source, 63, 1), p1 = (int)Bits(source, 64, 1);
        for (int c = 0; c < 4; c++)
        {
            e0[c] = (int)Bits(source, 7 + 14 * c, 7) << 1 | p0;
            e1[c] = (int)Bits(source, 14 + 14 * c, 7) << 1 | p1;
        }
        for (int i = 0; i < 16; i++)
        {
            int index = i == 0 ? (int)Bits(source, 65, 3) : (int)Bits(source, 64 + 4 * i, 4);
            int w = Bc7Weights[index];
            for (int c = 0; c < 4; c++) rgba[4 * i + c] = (byte)(((64 - w) * e0[c] + w * e1[c] + 32) >> 6);
        }
    }

    internal static void Bc4Palette(int r0, int r1, Span<int> palette)
    {
        palette[0] = r0;
        palette[1] = r1;
        if (r0 > r1)
            for (int i = 2; i < 8; i++) palette[i] = ((8 - i) * r0 + (i - 1) * r1 + 3) / 7;
        else
        {
            for (int i = 2; i < 6; i++) palette[i] = ((6 - i) * r0 + (i - 1) * r1 + 2) / 5;
            palette[6] = 0;
            palette[7] = 255;
        }
    }

    private static void DecodeBc4(ReadOnlySpan<byte> source, Span<byte> rgba, int channel)
    {
        Span<int> palette = stackalloc int[8];
        Bc4Palette(source[0], source[1], palette);
        ulong indices = BinaryPrimitives.ReadUInt64LittleEndian(source) >> 16;
        for (int i = 0; i < 16; i++) rgba[4 * i + channel] = (byte)palette[(int)(indices >> (3 * i)) & 7];
    }

    internal static readonly int[,] EtcModifiers =
    {
        { 2, 8 }, { 5, 17 }, { 9, 29 }, { 13, 42 }, { 18, 60 }, { 24, 80 }, { 33, 106 }, { 47, 183 }
    };

    internal static readonly int[,] EacModifiers =
    {
        { -3, -6, -9, -15, 2, 5, 8, 14 }, { -3, -7, -10, -13, 2, 6, 9, 12 }, { -2, -5, -8, -13, 1, 4, 7, 12 },
        { -2, -4, -6, -13, 1, 3, 5, 12 }, { -3, -6, -8, -12, 2, 5, 7, 11 }, { -3, -7, -9, -11, 2, 6, 8, 10 },
        { -4, -7, -8, -11, 3, 6, 7, 10 }, { -3, -5, -8, -11, 2, 4, 7, 10 }, { -2, -6, -8, -10, 1, 5, 7, 9 },
        { -2, -5, -8, -10, 1, 4, 7, 9 }, { -2, -4, -8, -10, 1, 3, 7, 9 }, { -2, -5, -7, -10, 1, 4, 6, 9 },
        { -3, -4, -7, -10, 2, 3, 6, 9 }, { -1, -2, -3, -10, 0, 1, 2, 9 }, { -4, -6, -8, -9, 3, 5, 7, 8 },
        { -3, -5, -7, -9, 2, 4, 6, 8 }
    };

    internal static int EtcModifier(int table, int index) => index switch
    {
        0 => EtcModifiers[table, 0], 1 => EtcModifiers[table, 1], 2 => -EtcModifiers[table, 0], _ => -EtcModifiers[table, 1]
    };

    // ETC words are big-endian. Pixel i = x * 4 + y, so indices run down each column.
    private static void DecodeEtc(ReadOnlySpan<byte> source, Span<byte> rgba)
    {
        ulong w = BinaryPrimitives.ReadUInt64BigEndian(source);
        bool diff = (w >> 33 & 1) != 0, flip = (w >> 32 & 1) != 0;
        Span<int> a = stackalloc int[3], b = stackalloc int[3];
        for (int c = 0; c < 3; c++)
        {
            int shift = 59 - 8 * c;
            if (diff)
            {
                int baseValue = (int)(w >> shift & 31), delta = (int)(w >> (shift - 3) & 7);
                if (delta >= 4) delta -= 8;
                int second = baseValue + delta;
                if (second is < 0 or > 31) throw new InvalidDataException("Only ETC2 individual and differential blocks are supported.");
                a[c] = baseValue << 3 | baseValue >> 2;
                b[c] = second << 3 | second >> 2;
            }
            else
            {
                int first = (int)(w >> (shift + 1) & 15), second = (int)(w >> (shift - 3) & 15);
                a[c] = first << 4 | first;
                b[c] = second << 4 | second;
            }
        }
        int t1 = (int)(w >> 37 & 7), t2 = (int)(w >> 34 & 7);
        for (int x = 0; x < 4; x++)
            for (int y = 0; y < 4; y++)
            {
                int i = x * 4 + y, index = (int)((w >> (16 + i) & 1) << 1 | (w >> i & 1));
                bool second = flip ? y >= 2 : x >= 2;
                int m = EtcModifier(second ? t2 : t1, index);
                var color = second ? b : a;
                int at = 4 * (y * 4 + x);
                for (int c = 0; c < 3; c++) rgba[at + c] = (byte)Math.Clamp(color[c] + m, 0, 255);
                rgba[at + 3] = 255;
            }
    }

    internal static int EacValue(int baseValue, int multiplier, int table, int index, bool eleven)
    {
        int m = EacModifiers[table, index];
        if (!eleven) return Math.Clamp(baseValue + m * multiplier, 0, 255);
        int v = baseValue * 8 + 4 + (multiplier == 0 ? m : m * multiplier * 8);
        return Math.Clamp(v, 0, 2047);
    }

    private static void DecodeEac(ReadOnlySpan<byte> source, Span<byte> rgba, int channel, bool eleven)
    {
        ulong w = BinaryPrimitives.ReadUInt64BigEndian(source);
        int baseValue = (int)(w >> 56), multiplier = (int)(w >> 52 & 15), table = (int)(w >> 48 & 15);
        for (int x = 0; x < 4; x++)
            for (int y = 0; y < 4; y++)
            {
                int i = x * 4 + y, v = EacValue(baseValue, multiplier, table, (int)(w >> (45 - 3 * i) & 7), eleven);
                rgba[4 * (y * 4 + x) + channel] = (byte)(eleven ? (v * 255 + 1023) / 2047 : v);
            }
    }

    /// <summary>Integer sequence encoding and the single-partition 4 × 4 ASTC layout.</summary>
    internal static class Astc
    {
        // Levels, trits, quints and plain bits, in increasing order, as in the ASTC specification.
        internal static readonly (int Levels, int Trits, int Quints, int Bits)[] Ranges =
        [
            (2, 0, 0, 1), (3, 1, 0, 0), (4, 0, 0, 2), (5, 0, 1, 0), (6, 1, 0, 1), (8, 0, 0, 3), (10, 0, 1, 1),
            (12, 1, 0, 2), (16, 0, 0, 4), (20, 0, 1, 2), (24, 1, 0, 3), (32, 0, 0, 5), (40, 0, 1, 3), (48, 1, 0, 4),
            (64, 0, 0, 6), (80, 0, 1, 4), (96, 1, 0, 5), (128, 0, 0, 7), (160, 0, 1, 5), (192, 1, 0, 6), (256, 0, 0, 8)
        ];

        public static int SequenceBits(int range, int count)
        {
            var (_, trits, quints, bits) = Ranges[range];
            return count * bits + (trits != 0 ? (8 * count + 4) / 5 : quints != 0 ? (7 * count + 2) / 3 : 0);
        }

        // The highest endpoint range that fits the bits left after the weights.
        public static int ColorRange(int values, int available)
        {
            for (int range = Ranges.Length - 1; range >= 4; range--)
                if (SequenceBits(range, values) <= available) return range;
            return -1;
        }

        private static readonly byte[,] TritTable = BuildTrits(), QuintTable = BuildQuints();
        private static readonly int[] TritLayout = [2, 2, 1, 2, 1], QuintLayout = [3, 2, 2];
        // Indexed by digit count, then by the digits as a little-endian number in base 3 or 5.
        private static readonly byte[][] TritEncode = Inverses(TritTable, TritLayout, 3);
        private static readonly byte[][] QuintEncode = Inverses(QuintTable, QuintLayout, 5);

        private static int Bit(int value, int bit) => value >> bit & 1;

        private static byte[,] BuildTrits()
        {
            var table = new byte[256, 5];
            for (int t = 0; t < 256; t++)
            {
                int c, t3, t4, t2, t1, t0;
                if ((t >> 2 & 7) == 7)
                {
                    c = (t >> 5 & 7) << 2 | (t & 3);
                    t4 = t3 = 2;
                }
                else
                {
                    c = t & 31;
                    if ((t >> 5 & 3) == 3) { t4 = 2; t3 = Bit(t, 7); }
                    else { t4 = Bit(t, 7); t3 = t >> 5 & 3; }
                }
                if ((c & 3) == 3) { t2 = 2; t1 = Bit(c, 4); t0 = Bit(c, 3) << 1 | (Bit(c, 2) & ~Bit(c, 3) & 1); }
                else if ((c >> 2 & 3) == 3) { t2 = 2; t1 = 2; t0 = c & 3; }
                else { t2 = Bit(c, 4); t1 = c >> 2 & 3; t0 = Bit(c, 1) << 1 | (Bit(c, 0) & ~Bit(c, 1) & 1); }
                table[t, 0] = (byte)t0; table[t, 1] = (byte)t1; table[t, 2] = (byte)t2;
                table[t, 3] = (byte)t3; table[t, 4] = (byte)t4;
            }
            return table;
        }

        private static byte[,] BuildQuints()
        {
            var table = new byte[128, 3];
            for (int q = 0; q < 128; q++)
            {
                int q0, q1, q2;
                if ((q >> 1 & 3) == 3 && (q >> 5 & 3) == 0)
                {
                    q2 = Bit(q, 0) << 2 | (Bit(q, 4) & ~Bit(q, 0) & 1) << 1 | (Bit(q, 3) & ~Bit(q, 0) & 1);
                    q1 = q0 = 4;
                }
                else
                {
                    int c;
                    if ((q >> 1 & 3) == 3) { q2 = 4; c = (q >> 3 & 3) << 3 | (~(q >> 5) & 3) << 1 | Bit(q, 0); }
                    else { q2 = q >> 5 & 3; c = q & 31; }
                    if ((c & 7) == 5) { q1 = 4; q0 = c >> 3 & 3; }
                    else { q1 = c >> 3 & 3; q0 = c & 7; }
                }
                table[q, 0] = (byte)q0; table[q, 1] = (byte)q1; table[q, 2] = (byte)q2;
            }
            return table;
        }

        // A short final group omits its upper code bits, which then read as zero. Pick the first
        // code that fits the written bits and decodes to the requested leading digits.
        private static byte[][] Inverses(byte[,] table, int[] layout, int radix)
        {
            var result = new byte[layout.Length + 1][];
            for (int n = 1; n <= layout.Length; n++)
            {
                int bits = layout.Take(n).Sum(), count = (int)Math.Pow(radix, n);
                var inverse = new byte[count];
                var seen = new bool[count];
                for (int code = 0; code < 1 << bits; code++)
                {
                    int key = 0;
                    for (int d = n - 1; d >= 0; d--) key = key * radix + table[code, d];
                    if (!seen[key]) { seen[key] = true; inverse[key] = (byte)code; }
                }
                if (seen.Contains(false)) throw new InvalidOperationException("Incomplete ASTC integer table.");
                result[n] = inverse;
            }
            return result;
        }

        public static void Write(Span<byte> block, ref int position, int value, int count, bool reversed)
        {
            for (int i = 0; i < count; i++, position++)
                if ((value >> i & 1) != 0)
                {
                    int bit = reversed ? 127 - position : position;
                    block[bit >> 3] |= (byte)(1 << (bit & 7));
                }
        }

        public static int Read(ReadOnlySpan<byte> block, ref int position, int count, bool reversed)
        {
            int value = 0;
            for (int i = 0; i < count; i++, position++)
            {
                int bit = reversed ? 127 - position : position;
                value |= (block[bit >> 3] >> (bit & 7) & 1) << i;
            }
            return value;
        }

        // Each stored value is (trit or quint) << bits | low bits.
        public static void Encode(Span<byte> block, int start, int range, ReadOnlySpan<int> values, bool reversed)
        {
            var (_, trits, quints, bits) = Ranges[range];
            int position = start, mask = (1 << bits) - 1;
            if (trits == 0 && quints == 0)
            {
                foreach (int v in values) Write(block, ref position, v, bits, reversed);
                return;
            }
            int group = trits != 0 ? 5 : 3;
            var layout = trits != 0 ? TritLayout : QuintLayout;
            for (int first = 0; first < values.Length; first += group)
            {
                int key = 0, n = Math.Min(group, values.Length - first);
                for (int d = n - 1; d >= 0; d--) key = key * (trits != 0 ? 3 : 5) + (values[first + d] >> bits);
                int packed = (trits != 0 ? TritEncode : QuintEncode)[n][key], used = 0;
                for (int d = 0; d < n; d++)
                {
                    Write(block, ref position, values[first + d] & mask, bits, reversed);
                    Write(block, ref position, packed >> used, layout[d], reversed);
                    used += layout[d];
                }
            }
        }

        public static void Decode(ReadOnlySpan<byte> block, int start, int range, Span<int> values, bool reversed)
        {
            var (_, trits, quints, bits) = Ranges[range];
            int position = start;
            if (trits == 0 && quints == 0)
            {
                for (int i = 0; i < values.Length; i++) values[i] = Read(block, ref position, bits, reversed);
                return;
            }
            int group = trits != 0 ? 5 : 3;
            var layout = trits != 0 ? TritLayout : QuintLayout;
            Span<int> low = stackalloc int[5];
            for (int first = 0; first < values.Length; first += group)
            {
                int packed = 0, used = 0, n = Math.Min(group, values.Length - first);
                for (int d = 0; d < n; d++)
                {
                    low[d] = Read(block, ref position, bits, reversed);
                    packed |= Read(block, ref position, layout[d], reversed) << used;
                    used += layout[d];
                }
                for (int d = 0; d < n; d++)
                    values[first + d] = (trits != 0 ? TritTable[packed, d] : QuintTable[packed, d]) << bits | low[d];
            }
        }

        // Color endpoint unquantization from the ASTC specification.
        public static int UnquantizeColor(int range, int value)
        {
            var (_, trits, quints, bits) = Ranges[range];
            if (trits == 0 && quints == 0)
            {
                int result = 0;
                for (int shift = 8 - bits; shift > -bits; shift -= bits)
                    result |= shift >= 0 ? value << shift : value >> -shift;
                return result & 255;
            }
            int d = value >> bits, low = value & ((1 << bits) - 1);
            int a = (low & 1) != 0 ? 0x1ff : 0;
            int b = low >> 1 & 1, c2 = low >> 2 & 1, d2 = low >> 3 & 1, e = low >> 4 & 1, f = low >> 5 & 1;
            int bb, cc;
            if (trits != 0)
            {
                (bb, cc) = bits switch
                {
                    1 => (0, 204),
                    2 => (b << 8 | b << 4 | b << 2 | b << 1, 93),
                    3 => (c2 << 8 | b << 7 | c2 << 3 | b << 2 | c2 << 1 | b, 44),
                    4 => (d2 << 8 | c2 << 7 | b << 6 | d2 << 2 | c2 << 1 | b, 22),
                    5 => (e << 8 | d2 << 7 | c2 << 6 | b << 5 | e << 1 | d2, 11),
                    _ => (f << 8 | e << 7 | d2 << 6 | c2 << 5 | b << 4 | f, 5)
                };
            }
            else
            {
                (bb, cc) = bits switch
                {
                    1 => (0, 113),
                    2 => (b << 8 | b << 3 | b << 2, 54),
                    3 => (c2 << 8 | b << 7 | c2 << 2 | b << 1 | c2, 26),
                    4 => (d2 << 8 | c2 << 7 | b << 6 | d2 << 1 | c2, 13),
                    _ => (e << 8 | d2 << 7 | c2 << 6 | b << 5 | e, 6)
                };
            }
            int t = d * cc + bb;
            t ^= a;
            return (a & 0x80) | (t >> 2);
        }

        // Plain-bit weights only. Expand to 0..64.
        public static int UnquantizeWeight(int bits, int value)
        {
            int v = bits switch
            {
                1 => value * 63,
                2 => value << 4 | value << 2 | value,
                3 => value << 3 | value,
                4 => value << 2 | value >> 2,
                _ => value << 1 | value >> 4
            };
            return v > 32 ? v + 1 : v;
        }

        // 4 × 4 weight grid, one plane, no partitions. H selects the high weight ranges.
        public static int BlockMode(int weightBits)
        {
            int range = weightBits switch { 1 => 0, 2 => 2, 3 => 5, 4 => 8, 5 => 11, _ => throw new ArgumentOutOfRangeException(nameof(weightBits)) };
            int high = range >= 6 ? 1 : 0, r = range - 6 * high + 2;
            return high << 9 | 2 << 5 | (r & 1) << 4 | r >> 1;
        }

        public static int WeightBits(int blockMode)
        {
            if ((blockMode & 3) == 0 || (blockMode >> 2 & 3) != 0 || (blockMode >> 5 & 3) != 2 || (blockMode >> 7 & 3) != 0
                || (blockMode >> 10 & 1) != 0) return 0;
            int r = (blockMode >> 4 & 1) | (blockMode & 3) << 1;
            int range = r - 2 + 6 * (blockMode >> 9 & 1);
            return range switch { 0 => 1, 2 => 2, 5 => 3, 8 => 4, 11 => 5, _ => 0 };
        }

        public static void DecodeBlock(ReadOnlySpan<byte> block, Span<byte> rgba)
        {
            int position = 0;
            int mode = Read(block, ref position, 11, false), weightBits = WeightBits(mode);
            int partitions = Read(block, ref position, 2, false), cem = Read(block, ref position, 4, false);
            if (weightBits == 0 || partitions != 0 || cem is not (8 or 12))
                throw new InvalidDataException("Only single-partition 4 × 4 ASTC blocks with direct LDR endpoints are supported.");
            int values = cem == 8 ? 6 : 8;
            int colorRange = ColorRange(values, 128 - 17 - 16 * weightBits);
            Span<int> endpoints = stackalloc int[8], weights = stackalloc int[16];
            Decode(block, 17, colorRange, endpoints[..values], false);
            for (int i = 0; i < values; i++) endpoints[i] = UnquantizeColor(colorRange, endpoints[i]);
            if (cem == 8) { endpoints[6] = 255; endpoints[7] = 255; }
            Span<int> e0 = stackalloc int[4], e1 = stackalloc int[4];
            Endpoints(endpoints, e0, e1);
            Decode(block, 0, weightBits switch { 1 => 0, 2 => 2, 3 => 5, 4 => 8, _ => 11 }, weights, true);
            for (int i = 0; i < 16; i++)
            {
                int w = UnquantizeWeight(weightBits, weights[i]);
                for (int c = 0; c < 4; c++)
                {
                    int a = e0[c] << 8 | e0[c], b = e1[c] << 8 | e1[c];
                    rgba[4 * i + c] = (byte)(((a * (64 - w) + b * w + 32) >> 6) >> 8);
                }
            }
        }

        // Direct endpoints are (r0, r1, g0, g1, b0, b1, a0, a1). A smaller second sum selects blue contraction.
        public static void Endpoints(ReadOnlySpan<int> v, Span<int> e0, Span<int> e1)
        {
            if (v[1] + v[3] + v[5] >= v[0] + v[2] + v[4])
            {
                for (int c = 0; c < 4; c++) { e0[c] = v[2 * c]; e1[c] = v[2 * c + 1]; }
                return;
            }
            e0[0] = (v[1] + v[5]) >> 1; e0[1] = (v[3] + v[5]) >> 1; e0[2] = v[5]; e0[3] = v[7];
            e1[0] = (v[0] + v[4]) >> 1; e1[1] = (v[2] + v[4]) >> 1; e1[2] = v[4]; e1[3] = v[6];
        }
    }
}
