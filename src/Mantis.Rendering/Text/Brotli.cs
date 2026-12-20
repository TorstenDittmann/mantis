using System.IO.Compression;

namespace Mantis.Rendering;

/// <summary>
/// A managed Brotli (RFC 7932) decoder. WOFF2 fonts are Brotli streams, and the runtime's native
/// decoder is missing in the browser, so both hosts decode with this one and get the same bytes.
/// The static dictionary and transform tables come from github.com/google/brotli (MIT).
/// </summary>
internal static class Brotli
{
    private const int DictionarySize = 122784, LookupSize = 2048, AffixSize = 217, AffixCount = 50, TransformCount = 121;
    private static readonly Lazy<byte[]> Tables = new(LoadTables);

    // Dictionary word lengths 4..24: index bits and the offset of the first word.
    private static readonly int[] DictionaryBits = [0, 0, 0, 0, 10, 10, 11, 11, 10, 10, 10, 10, 10, 9, 9, 8, 7, 7, 8, 7, 7, 6, 6, 5, 5];
    private static readonly int[] DictionaryOffsets = WordOffsets();

    private static readonly int[] InsertBase = [0, 1, 2, 3, 4, 5, 6, 8, 10, 14, 18, 26, 34, 50, 66, 98, 130, 194, 322, 578, 1090, 2114, 6210, 22594];
    private static readonly int[] InsertBits = [0, 0, 0, 0, 0, 0, 1, 1, 2, 2, 3, 3, 4, 4, 5, 5, 6, 7, 8, 9, 10, 12, 14, 24];
    private static readonly int[] CopyBase = [2, 3, 4, 5, 6, 7, 8, 9, 10, 12, 14, 18, 22, 30, 38, 54, 70, 102, 134, 198, 326, 582, 1094, 2118];
    private static readonly int[] CopyBits = [0, 0, 0, 0, 0, 0, 0, 0, 1, 1, 2, 2, 3, 3, 4, 4, 5, 5, 6, 7, 8, 9, 10, 24];
    private static readonly int[] BlockBase = [1, 5, 9, 13, 17, 25, 33, 41, 49, 65, 81, 97, 113, 145, 177, 209, 241, 305, 369, 497, 753, 1265, 2289, 4337, 8433, 16625];
    private static readonly int[] BlockBits = [2, 2, 2, 2, 3, 3, 3, 3, 4, 4, 4, 4, 5, 5, 5, 5, 6, 6, 7, 8, 9, 10, 11, 12, 13, 24];
    // Insert and copy code ranges for each block of 64 command symbols.
    private static readonly int[] CellInsert = [0, 0, 0, 0, 8, 8, 0, 16, 8, 16, 16];
    private static readonly int[] CellCopy = [0, 8, 0, 8, 0, 8, 16, 0, 16, 8, 16];
    private static readonly byte[] CodeLengthOrder = [1, 2, 3, 4, 0, 5, 17, 6, 16, 7, 8, 9, 10, 11, 12, 13, 14, 15];

    private static int[] WordOffsets()
    {
        var offsets = new int[25];
        for (int length = 4; length < 24; length++)
            offsets[length + 1] = offsets[length] + (length << DictionaryBits[length]);
        return offsets;
    }

    private static byte[] LoadTables()
    {
        using var stream = typeof(Brotli).Assembly.GetManifestResourceStream("Mantis.Rendering.brotli-tables.gz")
            ?? throw new InvalidOperationException("Missing the Brotli dictionary resource.");
        using var gzip = new GZipStream(stream, CompressionMode.Decompress);
        using var buffer = new MemoryStream();
        gzip.CopyTo(buffer);
        return buffer.ToArray();
    }

    /// <summary>Decode a complete stream. Throws InvalidDataException on malformed input or when the output passes limit.</summary>
    public static byte[] Decode(ReadOnlySpan<byte> input, int limit = int.MaxValue)
    {
        var decoder = new Decoder(input.ToArray(), limit);
        return decoder.Run();
    }

    private sealed class Prefix
    {
        // Codes up to RootBits long resolve in one lookup. Longer codes walk the canonical counts.
        private const int RootBits = 9;
        private readonly ushort[] _root = new ushort[1 << RootBits];
        private readonly byte[] _rootLength = new byte[1 << RootBits];
        private readonly int[] _count = new int[16];
        private readonly int[] _symbols;
        private readonly int _single = -1;

        public Prefix(ReadOnlySpan<byte> lengths)
        {
            int used = 0, last = 0;
            for (int i = 0; i < lengths.Length; i++)
                if (lengths[i] != 0) { _count[lengths[i]]++; used++; last = i; }
            if (used == 1)
            {
                _single = last;
                _symbols = [last];
                return;
            }
            // Offsets of each length in the sorted symbol list.
            var offsets = new int[16];
            for (int i = 2; i < 16; i++) offsets[i] = offsets[i - 1] + _count[i - 1];
            _symbols = new int[used];
            var next = (int[])offsets.Clone();
            for (int i = 0; i < lengths.Length; i++)
                if (lengths[i] != 0) _symbols[next[lengths[i]]++] = i;
            // Canonical codes, reversed because the stream packs them from the least significant bit.
            int code = 0, index = 0;
            for (int length = 1; length < 16; length++)
            {
                for (int n = 0; n < _count[length]; n++, index++, code++)
                {
                    if (length > RootBits) continue;
                    int reversed = Reverse(code, length);
                    for (int fill = reversed; fill < 1 << RootBits; fill += 1 << length)
                    {
                        _root[fill] = (ushort)_symbols[index];
                        _rootLength[fill] = (byte)length;
                    }
                }
                code <<= 1;
            }
        }

        private static int Reverse(int code, int length)
        {
            int result = 0;
            for (int i = 0; i < length; i++) result |= (code >> i & 1) << (length - 1 - i);
            return result;
        }

        public int Read(ref BitReader bits)
        {
            if (_single >= 0) return _single;
            int peek = bits.Peek(RootBits);
            int length = _rootLength[peek];
            if (length != 0)
            {
                bits.Skip(length);
                return _root[peek];
            }
            // Walk the canonical code one bit at a time.
            int code = 0, first = 0, index = 0;
            for (int len = 1; len < 16; len++)
            {
                code |= bits.Read(1);
                int count = _count[len];
                if (code - first < count) return _symbols[index + code - first];
                index += count;
                first = (first + count) << 1;
                code <<= 1;
            }
            throw new InvalidDataException("Invalid Brotli prefix code.");
        }
    }

    private ref struct BitReader(byte[] data)
    {
        private int _position;
        private ulong _bits;
        private int _available;

        private void Fill(int needed)
        {
            while (_available < needed)
            {
                // Reading past the end yields zeros. The decoder checks the position at the end.
                ulong next = _position < data.Length ? data[_position] : 0UL;
                if (_position > data.Length + 8) throw new InvalidDataException("Truncated Brotli stream.");
                _position++;
                _bits |= next << _available;
                _available += 8;
            }
        }

        public int Peek(int count)
        {
            Fill(count);
            return (int)(_bits & ((1UL << count) - 1));
        }

        public void Skip(int count)
        {
            _bits >>= count;
            _available -= count;
        }

        public int Read(int count)
        {
            if (count == 0) return 0;
            int value = Peek(count);
            Skip(count);
            return value;
        }

        public void AlignToByte()
        {
            int pad = _available % 8;
            if (Read(pad) != 0) throw new InvalidDataException("Nonzero Brotli padding.");
        }

        /// <summary>Byte position of the next unread whole byte. Call only when aligned.</summary>
        public int TakeBytes(int count)
        {
            int start = _position - _available / 8;
            _bits = 0;
            _available = 0;
            _position = start + count;
            if (_position > data.Length) throw new InvalidDataException("Truncated Brotli stream.");
            return start;
        }

        public readonly bool Overrun => _position - _available / 8 > data.Length;
    }

    private struct Category
    {
        public int Types, Type, Previous, Remaining;
        public Prefix? TypeCode, CountCode;
    }

    private sealed class Decoder(byte[] input, int limit)
    {
        private byte[] _output = new byte[Math.Min(limit, Math.Max(256, input.Length * 4))];
        private int _length;
        private readonly int[] _distances = [16, 15, 11, 4];
        private int _distanceIndex = 3;
        private int _window;
        private readonly byte[] _tables = Tables.Value;

        private void Emit(byte value)
        {
            if (_length == _output.Length)
            {
                if (_length >= limit) throw new InvalidDataException("Brotli output exceeds the limit.");
                Array.Resize(ref _output, (int)Math.Min(limit, Math.Max(16L, (long)_length * 2)));
            }
            _output[_length++] = value;
        }

        public byte[] Run()
        {
            var bits = new BitReader(input);
            _window = ReadWindow(ref bits);
            while (true)
            {
                bool last = bits.Read(1) == 1;
                if (last && bits.Read(1) == 1) break;
                int nibbles = bits.Read(2) switch { 3 => 0, var n => n + 4 };
                if (nibbles == 0)
                {
                    if (bits.Read(1) != 0) throw new InvalidDataException("Reserved Brotli bit set.");
                    int skipBytes = bits.Read(2), skip = 0;
                    for (int i = 0; i < skipBytes; i++) skip |= bits.Read(8) << (8 * i);
                    if (skipBytes > 1 && skip >> (8 * (skipBytes - 1)) == 0)
                        throw new InvalidDataException("Invalid Brotli metadata length.");
                    if (skipBytes > 0) skip++;
                    bits.AlignToByte();
                    bits.TakeBytes(skip);
                    if (last) break;
                    continue;
                }
                int length = 0;
                for (int i = 0; i < nibbles; i++)
                {
                    int nibble = bits.Read(4);
                    if (i == nibbles - 1 && nibbles > 4 && nibble == 0)
                        throw new InvalidDataException("Invalid Brotli meta-block length.");
                    length |= nibble << (4 * i);
                }
                length++;
                if (!last && bits.Read(1) == 1)
                {
                    bits.AlignToByte();
                    int start = bits.TakeBytes(length);
                    for (int i = 0; i < length; i++) Emit(input[start + i]);
                    continue;
                }
                MetaBlock(ref bits, length);
                if (last) break;
            }
            if (bits.Overrun) throw new InvalidDataException("Truncated Brotli stream.");
            Array.Resize(ref _output, _length);
            return _output;
        }

        private static int ReadWindow(ref BitReader bits)
        {
            if (bits.Read(1) == 0) return 16;
            int n = bits.Read(3);
            if (n != 0) return 17 + n;
            n = bits.Read(3);
            if (n == 1) throw new InvalidDataException("Large-window Brotli streams are not supported.");
            return n != 0 ? 8 + n : 17;
        }

        private static int VarLength(ref BitReader bits)
        {
            if (bits.Read(1) == 0) return 0;
            int n = bits.Read(3);
            return n == 0 ? 1 : (1 << n) + bits.Read(n);
        }

        private static Prefix ReadPrefix(ref BitReader bits, int alphabet)
        {
            var lengths = new byte[alphabet];
            int kind = bits.Read(2);
            if (kind == 1)
            {
                int bitsPerSymbol = 0;
                while (1 << bitsPerSymbol < alphabet) bitsPerSymbol++;
                int count = bits.Read(2) + 1;
                Span<int> symbols = stackalloc int[4];
                for (int i = 0; i < count; i++)
                {
                    symbols[i] = bits.Read(bitsPerSymbol);
                    if (symbols[i] >= alphabet) throw new InvalidDataException("Invalid Brotli simple code.");
                    for (int j = 0; j < i; j++)
                        if (symbols[j] == symbols[i]) throw new InvalidDataException("Repeated Brotli symbol.");
                }
                ReadOnlySpan<byte> pattern = count switch
                {
                    1 => [0],
                    2 => [1, 1],
                    3 => [1, 2, 2],
                    _ => bits.Read(1) == 0 ? [2, 2, 2, 2] : [1, 2, 3, 3]
                };
                if (count == 1) return new Prefix(Single(alphabet, symbols[0]));
                for (int i = 0; i < count; i++) lengths[symbols[i]] = pattern[i];
                return new Prefix(lengths);
            }

            // A complex code: first the lengths of the code length code, in a fixed order.
            Span<byte> codeLengths = stackalloc byte[18];
            int space = 32, nonzero = 0;
            for (int i = kind; i < 18 && space > 0; i++)
            {
                int peek = bits.Peek(4);
                (int size, int value) = (peek & 3) switch
                {
                    0 => (2, 0),
                    1 => (2, 4),
                    2 => (2, 3),
                    _ => (peek & 4) == 0 ? (3, 2) : (peek & 8) == 0 ? (4, 1) : (4, 5)
                };
                bits.Skip(size);
                codeLengths[CodeLengthOrder[i]] = (byte)value;
                if (value != 0)
                {
                    space -= 32 >> value;
                    nonzero++;
                }
            }
            if (nonzero != 1 && space != 0) throw new InvalidDataException("Invalid Brotli code length code.");
            var lengthCode = new Prefix(codeLengths);

            int symbol = 0, previous = 8, repeat = 0, repeatLength = 0;
            int remaining = 32768;
            while (symbol < alphabet && remaining > 0)
            {
                int code = lengthCode.Read(ref bits);
                if (code < 16)
                {
                    repeat = 0;
                    lengths[symbol++] = (byte)code;
                    if (code != 0)
                    {
                        previous = code;
                        remaining -= 32768 >> code;
                    }
                    continue;
                }
                int extraBits = code == 16 ? 2 : 3;
                int newLength = code == 16 ? previous : 0;
                if (repeatLength != newLength)
                {
                    repeat = 0;
                    repeatLength = newLength;
                }
                int old = repeat;
                if (repeat > 0) repeat = (repeat - 2) << extraBits;
                repeat += bits.Read(extraBits) + 3;
                int delta = repeat - old;
                if (symbol + delta > alphabet) throw new InvalidDataException("Brotli code lengths overflow the alphabet.");
                for (int i = 0; i < delta; i++) lengths[symbol++] = (byte)repeatLength;
                if (repeatLength != 0) remaining -= delta * (32768 >> repeatLength);
            }
            if (remaining != 0) throw new InvalidDataException("Incomplete Brotli prefix code.");
            return new Prefix(lengths);
        }

        private static byte[] Single(int alphabet, int symbol)
        {
            var lengths = new byte[alphabet];
            lengths[symbol] = 1;
            return lengths;
        }

        private static int BlockCount(ref BitReader bits, Prefix code)
        {
            int symbol = code.Read(ref bits);
            return BlockBase[symbol] + bits.Read(BlockBits[symbol]);
        }

        private static Category ReadCategory(ref BitReader bits)
        {
            var category = new Category { Types = VarLength(ref bits) + 1, Type = 0, Previous = 1, Remaining = 1 << 24 };
            if (category.Types >= 2)
            {
                category.TypeCode = ReadPrefix(ref bits, category.Types + 2);
                category.CountCode = ReadPrefix(ref bits, 26);
                category.Remaining = BlockCount(ref bits, category.CountCode);
            }
            return category;
        }

        private static void Switch(ref BitReader bits, ref Category category)
        {
            int symbol = category.TypeCode!.Read(ref bits);
            int type = symbol switch
            {
                0 => category.Previous,
                1 => (category.Type + 1) % category.Types,
                _ => symbol - 2
            };
            if (type >= category.Types) throw new InvalidDataException("Invalid Brotli block type.");
            category.Previous = category.Type;
            category.Type = type;
            category.Remaining = BlockCount(ref bits, category.CountCode!);
        }

        private static byte[] ContextMap(ref BitReader bits, int size, int trees)
        {
            var map = new byte[size];
            if (trees < 2) return map;
            int runMax = bits.Read(1) == 1 ? bits.Read(4) + 1 : 0;
            var code = ReadPrefix(ref bits, trees + runMax);
            for (int i = 0; i < size;)
            {
                int symbol = code.Read(ref bits);
                if (symbol == 0) map[i++] = 0;
                else if (symbol <= runMax)
                {
                    int run = (1 << symbol) + bits.Read(symbol);
                    if (i + run > size) throw new InvalidDataException("Brotli context map run overflows.");
                    i += run;
                }
                else map[i++] = (byte)(symbol - runMax);
            }
            if (bits.Read(1) == 1)
            {
                // Inverse move-to-front.
                Span<byte> order = stackalloc byte[256];
                for (int i = 0; i < 256; i++) order[i] = (byte)i;
                for (int i = 0; i < size; i++)
                {
                    int index = map[i];
                    byte value = order[index];
                    map[i] = value;
                    for (int j = index; j > 0; j--) order[j] = order[j - 1];
                    order[0] = value;
                }
            }
            foreach (var tree in map)
                if (tree >= trees) throw new InvalidDataException("Invalid Brotli context map.");
            return map;
        }

        private void MetaBlock(ref BitReader bits, int length)
        {
            var literal = ReadCategory(ref bits);
            var command = ReadCategory(ref bits);
            var distance = ReadCategory(ref bits);
            int postfix = bits.Read(2);
            int direct = bits.Read(4) << postfix;
            var modes = new byte[literal.Types];
            for (int i = 0; i < modes.Length; i++) modes[i] = (byte)bits.Read(2);
            int literalTrees = VarLength(ref bits) + 1;
            var literalMap = ContextMap(ref bits, 64 * literal.Types, literalTrees);
            int distanceTrees = VarLength(ref bits) + 1;
            var distanceMap = ContextMap(ref bits, 4 * distance.Types, distanceTrees);
            var literalCodes = new Prefix[literalTrees];
            for (int i = 0; i < literalTrees; i++) literalCodes[i] = ReadPrefix(ref bits, 256);
            var commandCodes = new Prefix[command.Types];
            for (int i = 0; i < command.Types; i++) commandCodes[i] = ReadPrefix(ref bits, 704);
            int distanceAlphabet = 16 + direct + (48 << postfix);
            var distanceCodes = new Prefix[distanceTrees];
            for (int i = 0; i < distanceTrees; i++) distanceCodes[i] = ReadPrefix(ref bits, distanceAlphabet);

            int end = _length + length;
            if (end > limit) throw new InvalidDataException("Brotli output exceeds the limit.");
            int postfixMask = (1 << postfix) - 1;
            int maxWindow = (1 << _window) - 16;
            while (_length < end)
            {
                if (command.Remaining == 0) Switch(ref bits, ref command);
                command.Remaining--;
                int symbol = commandCodes[command.Type].Read(ref bits);
                int cell = symbol >> 6;
                int insertCode = CellInsert[cell] + (symbol >> 3 & 7), copyCode = CellCopy[cell] + (symbol & 7);
                int insert = InsertBase[insertCode] + bits.Read(InsertBits[insertCode]);
                int copy = CopyBase[copyCode] + bits.Read(CopyBits[copyCode]);
                for (int i = 0; i < insert; i++)
                {
                    if (literal.Remaining == 0) Switch(ref bits, ref literal);
                    literal.Remaining--;
                    int p1 = _length > 0 ? _output[_length - 1] : 0, p2 = _length > 1 ? _output[_length - 2] : 0;
                    int lut = DictionarySize + (modes[literal.Type] << 9);
                    int context = _tables[lut + p1] | _tables[lut + 256 + p2];
                    Emit((byte)literalCodes[literalMap[64 * literal.Type + context]].Read(ref bits));
                    if (_length > end) throw new InvalidDataException("Brotli literals overflow the meta-block.");
                }
                if (_length >= end)
                {
                    if (_length > end) throw new InvalidDataException("Brotli literals overflow the meta-block.");
                    break;
                }
                int value;
                bool implicitLast = symbol < 128;
                int distanceCode = 0;
                if (implicitLast) value = _distances[_distanceIndex];
                else
                {
                    if (distance.Remaining == 0) Switch(ref bits, ref distance);
                    distance.Remaining--;
                    int context = copy > 4 ? 3 : copy - 2;
                    distanceCode = distanceCodes[distanceMap[4 * distance.Type + context]].Read(ref bits);
                    value = Distance(ref bits, distanceCode, direct, postfix, postfixMask);
                }
                int maxDistance = Math.Min(maxWindow, _length);
                if (value > maxDistance)
                {
                    Word(value - maxDistance - 1, copy);
                }
                else
                {
                    if (!implicitLast && distanceCode != 0)
                    {
                        _distanceIndex = (_distanceIndex + 1) & 3;
                        _distances[_distanceIndex] = value;
                    }
                    if (_length + copy > end) throw new InvalidDataException("Brotli copy overflows the meta-block.");
                    for (int i = 0; i < copy; i++) Emit(_output[_length - value]);
                }
            }
        }

        private int Distance(ref BitReader bits, int code, int direct, int postfix, int postfixMask)
        {
            if (code < 16)
            {
                int Last(int back) => _distances[(_distanceIndex - back) & 3];
                int value = code switch
                {
                    0 => Last(0), 1 => Last(1), 2 => Last(2), 3 => Last(3),
                    4 => Last(0) - 1, 5 => Last(0) + 1, 6 => Last(0) - 2, 7 => Last(0) + 2, 8 => Last(0) - 3, 9 => Last(0) + 3,
                    10 => Last(1) - 1, 11 => Last(1) + 1, 12 => Last(1) - 2, 13 => Last(1) + 2, 14 => Last(1) - 3,
                    _ => Last(1) + 3
                };
                if (value <= 0) throw new InvalidDataException("Invalid Brotli distance.");
                return value;
            }
            if (code < 16 + direct) return code - 15;
            int rest = code - direct - 16;
            int extra = 1 + (rest >> (postfix + 1));
            int high = rest >> postfix, low = rest & postfixMask;
            long offset = ((2L + (high & 1)) << extra) - 4;
            long distance = ((offset + bits.Read(extra)) << postfix) + low + direct + 1;
            if (distance > int.MaxValue) throw new InvalidDataException("Invalid Brotli distance.");
            return (int)distance;
        }

        private void Word(int id, int length)
        {
            if (length is < 4 or > 24) throw new InvalidDataException("Invalid Brotli dictionary reference.");
            int bitsForLength = DictionaryBits[length];
            int index = id & ((1 << bitsForLength) - 1), transform = id >> bitsForLength;
            if (transform >= TransformCount) throw new InvalidDataException("Invalid Brotli dictionary transform.");
            int word = DictionaryOffsets[length] + index * length;
            int affixes = DictionarySize + LookupSize, map = affixes + AffixSize, transforms = map + 2 * AffixCount;
            int prefix = Affix(map, _tables[transforms + 3 * transform]);
            int type = _tables[transforms + 3 * transform + 1];
            int suffix = Affix(map, _tables[transforms + 3 * transform + 2]);
            for (int i = 0; i < _tables[affixes + prefix]; i++) Emit(_tables[affixes + prefix + 1 + i]);
            int start = word, count = length;
            if (type <= 9) count -= type;
            else if (type >= 12)
            {
                int skip = type - 11;
                start += skip;
                count -= skip;
            }
            int first = _length;
            for (int i = 0; i < Math.Max(0, count); i++) Emit(_tables[start + i]);
            if (type == 10 && count > 0) Upper(first);
            else if (type == 11)
                for (int at = first; at < _length;) at += Upper(at);
            for (int i = 0; i < _tables[affixes + suffix]; i++) Emit(_tables[affixes + suffix + 1 + i]);
        }

        private int Affix(int map, int id) => _tables[map + 2 * id] | _tables[map + 2 * id + 1] << 8;

        // The format's simplified uppercase model for UTF-8.
        private int Upper(int at)
        {
            byte b = _output[at];
            if (b < 0xC0)
            {
                if (b is >= (byte)'a' and <= (byte)'z') _output[at] ^= 32;
                return 1;
            }
            if (b < 0xE0)
            {
                if (at + 1 < _length) _output[at + 1] ^= 32;
                return 2;
            }
            if (at + 2 < _length) _output[at + 2] ^= 5;
            return 3;
        }
    }
}
