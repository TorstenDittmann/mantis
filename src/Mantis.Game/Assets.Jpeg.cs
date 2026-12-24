using System.Buffers.Binary;
using System.Runtime.InteropServices;
using System.Runtime.Intrinsics;
using Mantis.Rendering;

namespace Mantis.Game;

public sealed partial class Assets
{
    /// <summary>
    /// Read an 8-bit grayscale or color JPEG, baseline or progressive, as opaque RGBA. The caller retains ownership of the stream.
    /// </summary>
    public static Atlas ReadJpeg(Stream stream) => ReadJpeg(stream, 4096);

    /// <summary>Read a JPEG up to maxSize pixels on each side, at most 8192.</summary>
    public static Atlas ReadJpeg(Stream stream, int maxSize)
    {
        ArgumentNullException.ThrowIfNull(stream);
        ArgumentOutOfRangeException.ThrowIfLessThan(maxSize, 1);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(maxSize, PreparedTexture.MaxSize);
        int limit = (maxSize > 4096 ? 256 : 128) * 1024 * 1024;
        using var bytes = new MemoryStream();
        var part = new byte[81920];
        for (int read; (read = stream.Read(part)) > 0;)
        {
            if (read > limit - bytes.Length) throw new InvalidDataException("JPEG data exceeds its size limit.");
            bytes.Write(part, 0, read);
        }
        return Jpeg.Read(bytes.GetBuffer().AsSpan(0, (int)bytes.Length), maxSize);
    }

    private static class Jpeg
    {
        // Encoders write about ten scans. The limit bounds the work a small hostile file can ask for.
        private const int MaxScans = 256;

        private sealed class Component
        {
            public int Id, H, V, QuantSlot;
            /// <summary>Size in samples, without padding.</summary>
            public int Width, Height;
            /// <summary>Blocks that hold samples, as a scan of this component alone stores them.</summary>
            public int Across, Down;
            /// <summary>Blocks per row including the padding of interleaved scans.</summary>
            public int Stride;
            public int LastDc;
            public Huffman? Dc, Ac;
            public float[]? Quant;
            /// <summary>Coefficients gathered over all scans. Only progressive files need them.</summary>
            public short[] Coefficients = [];
            public byte[] Samples = [];
        }

        private readonly record struct Pass(bool Progressive, int First, int Last, int High, int Low);

        private sealed class Huffman
        {
            private const int FastBits = 9;
            private readonly ushort[] _fast = new ushort[1 << FastBits];
            // For each length, the first 16-bit window past its codes and the offset from code to symbol.
            private readonly int[] _end = new int[17], _offset = new int[17];
            private readonly byte[] _symbols;

            public Huffman(ReadOnlySpan<byte> counts, ReadOnlySpan<byte> symbols)
            {
                _symbols = symbols.ToArray();
                int code = 0, next = 0;
                for (int length = 1; length <= 16; length++, code <<= 1)
                {
                    int count = counts[length - 1];
                    if (code + count > 1 << length) throw Invalid("an oversubscribed Huffman table");
                    _offset[length] = next - code;
                    if (length <= FastBits)
                        for (int i = 0; i < count; i++)
                            _fast.AsSpan(code + i << FastBits - length, 1 << FastBits - length).Fill((ushort)(length << 8 | symbols[next + i]));
                    code += count;
                    next += count;
                    _end[length] = code << 16 - length;
                }
            }

            public int Read(ref BitReader bits)
            {
                int window = bits.Peek16(), entry = _fast[window >> 16 - FastBits];
                if (entry != 0)
                {
                    bits.Skip(entry >> 8);
                    return entry & 255;
                }
                for (int length = FastBits + 1; length <= 16; length++)
                    if (window < _end[length])
                    {
                        bits.Skip(length);
                        return _symbols[(window >> 16 - length) + _offset[length]];
                    }
                throw Invalid("an unknown Huffman code");
            }
        }

        private ref struct BitReader(ReadOnlySpan<byte> data, int position)
        {
            private readonly ReadOnlySpan<byte> _data = data;
            private ulong _bits;
            // Bits held, and how many of them are zeros added past the end of the coded data.
            private int _held, _padding;

            /// <summary>The next byte to load. It never passes a marker.</summary>
            public int Position { get; private set; } = position;

            private void Fill()
            {
                while (_held <= 48)
                {
                    uint next = 0;
                    if (Position < _data.Length && _data[Position] != 255) next = _data[Position++];
                    else if (Position + 1 < _data.Length && _data[Position + 1] == 0)
                    {
                        next = 255;
                        Position += 2;
                    }
                    else _padding += 8;
                    _bits = _bits << 8 | next;
                    _held += 8;
                }
            }

            public int Peek16()
            {
                if (_held < 16) Fill();
                return (int)(_bits >> _held - 16) & 0xffff;
            }

            public void Skip(int count)
            {
                _held -= count;
                if (_held < _padding) throw Invalid("a scan that ends early");
            }

            public int Take(int count)
            {
                if (count == 0) return 0;
                int value = Peek16() >> 16 - count;
                Skip(count);
                return value;
            }

            /// <summary>A coefficient of the given size. The lower half of the range is negative.</summary>
            public int Signed(int size)
            {
                if (size > 15) throw Invalid("a coefficient out of range");
                int value = Take(size);
                return size > 0 && value < 1 << size - 1 ? value - (1 << size) + 1 : value;
            }

            public void Restart()
            {
                _held = _padding = 0;
                _bits = 0;
                while (true)
                {
                    int marker = _data[Position..].IndexOf((byte)255);
                    if (marker < 0 || (Position += marker) + 1 >= _data.Length) throw Invalid("a missing restart marker");
                    int kind = _data[Position + 1];
                    if (kind is >= 0xd0 and <= 0xd7) break;
                    if (kind is not (0 or 255)) throw Invalid("a missing restart marker");
                    Position += kind == 0 ? 2 : 1;
                }
                Position += 2;
            }
        }

        private static ReadOnlySpan<byte> Zigzag =>
        [
            0, 1, 8, 16, 9, 2, 3, 10, 17, 24, 32, 25, 18, 11, 4, 5, 12, 19, 26, 33, 40, 48, 41, 34, 27, 20, 13, 6, 7, 14, 21, 28,
            35, 42, 49, 56, 57, 50, 43, 36, 29, 22, 15, 23, 30, 37, 44, 51, 58, 59, 52, 45, 38, 31, 39, 46, 53, 60, 61, 54, 47, 55, 62, 63
        ];

        private static InvalidDataException Invalid(string what) => new($"The JPEG has {what}.");
        private static InvalidDataException Unsupported(string what) =>
            new($"Unsupported JPEG with {what}. Export an 8-bit grayscale or YCbCr JPEG, baseline or progressive.");

        /// <param name="data">The complete file.</param>
        /// <param name="maxSize">Largest width and height.</param>
        /// <param name="charge">Called with the decoded bytes before any pixels are allocated.</param>
        public static Atlas Read(ReadOnlySpan<byte> data, int maxSize, Action<int>? charge = null)
        {
            if (data is not [255, 0xd8, 255, ..]) throw new InvalidDataException("Invalid JPEG signature.");
            var quants = new float[4][];
            Huffman?[] dc = new Huffman?[4], ac = new Huffman?[4];
            Component[] components = [];
            int width = 0, height = 0, maxH = 1, maxV = 1, restart = 0, scans = 0, adobe = -1;
            bool progressive = false, jfif = false;
            for (int at = 2; ;)
            {
                int skip = data[at..].IndexOf((byte)255);
                if (skip < 0 || (at += skip) + 1 >= data.Length) throw Invalid("no end marker, so the file is cut short");
                int marker = data[at + 1];
                if (marker == 0xd9) break;
                if (marker is 0 or 1 or 255 or (>= 0xd0 and <= 0xd7))
                {
                    at += marker == 255 ? 1 : 2;
                    continue;
                }
                int length = data.Length - at < 4 ? 0 : BinaryPrimitives.ReadUInt16BigEndian(data[(at + 2)..]);
                if (length < 2 || length > data.Length - at - 2) throw Invalid("a segment that is cut short");
                var body = data.Slice(at + 4, length - 2);
                at += 2 + length;
                switch (marker)
                {
                    case 0xe0:
                        jfif |= body.StartsWith("JFIF\0"u8);
                        break;
                    case 0xee:
                        if (body.Length >= 12 && body.StartsWith("Adobe"u8)) adobe = body[11];
                        break;
                    case 0xdb:
                        while (!body.IsEmpty)
                        {
                            int bytes = (body[0] >> 4) + 1, slot = body[0] & 15;
                            if (bytes > 2 || slot > 3 || body.Length < 1 + 64 * bytes) throw Invalid("an invalid quantization table");
                            // A new array each time: components keep the table that was current at their first scan.
                            var quant = quants[slot] = new float[64];
                            for (int i = 0; i < 64; i++)
                                quant[Zigzag[i]] = bytes == 1 ? body[1 + i] : BinaryPrimitives.ReadUInt16BigEndian(body[(1 + 2 * i)..]);
                            body = body[(1 + 64 * bytes)..];
                        }
                        break;
                    case 0xc4:
                        while (!body.IsEmpty)
                        {
                            int slot = body[0] & 15, count = 0;
                            if (body[0] >> 4 > 1 || slot > 3 || body.Length < 17) throw Invalid("an invalid Huffman table");
                            foreach (byte n in body.Slice(1, 16)) count += n;
                            if (count > 256 || body.Length < 17 + count) throw Invalid("an invalid Huffman table");
                            (body[0] >> 4 == 0 ? dc : ac)[slot] = new(body.Slice(1, 16), body.Slice(17, count));
                            body = body[(17 + count)..];
                        }
                        break;
                    case 0xdd:
                        if (body.Length != 2) throw Invalid("an invalid restart interval");
                        restart = BinaryPrimitives.ReadUInt16BigEndian(body);
                        break;
                    case 0xc0 or 0xc1 or 0xc2:
                        if (components.Length > 0) throw Unsupported("several frames");
                        if (body.Length < 6 || body.Length != 6 + 3 * body[5]) throw Invalid("an invalid frame header");
                        if (body[0] != 8) throw Unsupported($"{body[0]} bits per channel");
                        if (body[5] is not (1 or 3)) throw Unsupported($"{body[5]} channels");
                        progressive = marker == 0xc2;
                        height = BinaryPrimitives.ReadUInt16BigEndian(body[1..]);
                        width = BinaryPrimitives.ReadUInt16BigEndian(body[3..]);
                        if (width < 1 || width > maxSize || height < 1 || height > maxSize)
                            throw new InvalidDataException($"JPEG dimensions must be between 1 and {maxSize} pixels.");
                        charge?.Invoke(width * height * 4);
                        components = new Component[body[5]];
                        for (int i = 0; i < components.Length; i++)
                        {
                            var c = components[i] = new()
                            {
                                Id = body[6 + 3 * i], H = body[7 + 3 * i] >> 4, V = body[7 + 3 * i] & 15, QuantSlot = body[8 + 3 * i]
                            };
                            if (c.H is 0 or > 4 || c.V is 0 or > 4 || c.QuantSlot > 3) throw Invalid("an invalid frame header");
                            (maxH, maxV) = (Math.Max(maxH, c.H), Math.Max(maxV, c.V));
                        }
                        foreach (var c in components)
                        {
                            (c.Width, c.Height) = (Ceiling(width * c.H, maxH), Ceiling(height * c.V, maxV));
                            (c.Across, c.Down) = (Ceiling(c.Width, 8), Ceiling(c.Height, 8));
                            c.Stride = Ceiling(width, 8 * maxH) * c.H;
                            int blocks = c.Stride * Ceiling(height, 8 * maxV) * c.V;
                            c.Samples = new byte[blocks * 64];
                            if (progressive) c.Coefficients = new short[blocks * 64];
                        }
                        break;
                    case 0xda:
                        if (components.Length == 0) throw Invalid("a scan before its frame header");
                        if (++scans > MaxScans) throw Invalid($"more than {MaxScans} scans");
                        if (body.IsEmpty || body[0] is < 1 or > 3 || body.Length != 4 + 2 * body[0]) throw Invalid("an invalid scan header");
                        var scan = new Component[body[0]];
                        for (int i = 0; i < scan.Length; i++)
                        {
                            int id = body[1 + 2 * i], tables = body[2 + 2 * i];
                            var c = Array.Find(components, c => c.Id == id);
                            if (c == null || Array.IndexOf(scan, c) >= 0 || tables >> 4 > 3 || (tables & 15) > 3)
                                throw Invalid("an invalid scan header");
                            c.Quant ??= quants[c.QuantSlot] ?? throw Invalid("a missing quantization table");
                            (c.Dc, c.Ac) = (dc[tables >> 4], ac[tables & 15]);
                            scan[i] = c;
                        }
                        var rest = body[(1 + 2 * scan.Length)..];
                        var pass = progressive ? new Pass(true, rest[0], rest[1], rest[2] >> 4, rest[2] & 15) : new Pass(false, 0, 63, 0, 0);
                        if (pass.Last > 63 || pass.First > pass.Last || pass.Low > 13 ||
                            progressive && (pass.First == 0 ? pass.Last != 0 : scan.Length != 1))
                            throw Invalid("an invalid scan header");
                        at = Scan(new BitReader(data, at), scan, pass, restart, Ceiling(width, 8 * maxH), Ceiling(height, 8 * maxV));
                        break;
                    case 0xd8:
                        throw Invalid("a second start marker");
                    case 0xc3 or (>= 0xc5 and <= 0xcf):
                        throw Unsupported("lossless, hierarchical or arithmetic coding");
                }
            }
            if (components.Length == 0) throw Invalid("no picture");
            foreach (var c in components)
            {
                if (c.Quant == null) throw Invalid("a channel without data");
                if (!progressive) continue;
                for (int y = 0; y < c.Down; y++)
                    for (int x = 0; x < c.Across; x++)
                        Transform(c.Coefficients.AsSpan((y * c.Stride + x) * 64, 64), c.Quant, c.Samples, (y * c.Stride * 8 + x) * 8, c.Stride * 8);
                c.Coefficients = [];
            }
            // Adobe's marker names the color space. Without it or JFIF's, the channel names may.
            bool rgb = components.Length == 3 && (adobe >= 0 ? adobe == 0 : !jfif && components is [{ Id: 'R' }, { Id: 'G' }, { Id: 'B' }]);
            return new Atlas(width, height, Pixels(components, width, height, maxH, maxV, rgb));
        }

        private static int Ceiling(int value, int divisor) => (value + divisor - 1) / divisor;

        /// <summary>Reads one scan and returns where its data ends.</summary>
        private static int Scan(BitReader bits, Component[] scan, Pass pass, int restart, int across, int down)
        {
            foreach (var c in scan)
            {
                if (pass.First == 0 && pass.High == 0 && c.Dc == null || pass.Last > 0 && c.Ac == null) throw Invalid("a missing Huffman table");
                c.LastDc = 0;
            }
            // A component alone has one block per unit and no padding blocks.
            bool alone = scan.Length == 1;
            if (alone) (across, down) = (scan[0].Across, scan[0].Down);
            Span<short> block = stackalloc short[64];
            int left = restart, run = 0;
            for (int y = 0; y < down; y++)
                for (int x = 0; x < across; x++)
                {
                    if (restart > 0 && left-- == 0)
                    {
                        bits.Restart();
                        (left, run) = (restart - 1, 0);
                        foreach (var c in scan) c.LastDc = 0;
                    }
                    foreach (var c in scan)
                    {
                        int h = alone ? 1 : c.H, v = alone ? 1 : c.V;
                        for (int by = y * v; by < (y + 1) * v; by++)
                            for (int bx = x * h; bx < (x + 1) * h; bx++)
                            {
                                if (pass.Progressive)
                                {
                                    Block(ref bits, c, c.Coefficients.AsSpan((by * c.Stride + bx) * 64, 64), pass, ref run);
                                    continue;
                                }
                                block.Clear();
                                Block(ref bits, c, block, pass, ref run);
                                Transform(block, c.Quant!, c.Samples, (by * c.Stride * 8 + bx) * 8, c.Stride * 8);
                            }
                    }
                }
            return bits.Position;
        }

        // `run` counts the blocks still covered by a progressive end-of-band run.
        private static void Block(ref BitReader bits, Component c, scoped Span<short> block, Pass pass, ref int run)
        {
            int k = pass.First;
            if (k == 0)
            {
                if (pass.High == 0)
                {
                    c.LastDc += bits.Signed(c.Dc!.Read(ref bits));
                    block[0] = (short)(c.LastDc << pass.Low);
                }
                else if (bits.Take(1) == 1) block[0] |= (short)(1 << pass.Low);
                k = 1;
            }
            if (k > pass.Last) return;
            if (pass.High > 0)
            {
                Refine(ref bits, c.Ac!, block, pass, ref run);
                return;
            }
            if (run > 0)
            {
                run--;
                return;
            }
            for (; k <= pass.Last; k++)
            {
                int code = c.Ac!.Read(ref bits), zeros = code >> 4, size = code & 15;
                if (size == 0)
                {
                    if (zeros < 15)
                    {
                        if (pass.Progressive) run = (1 << zeros) - 1 + bits.Take(zeros);
                        return;
                    }
                    k += 15;
                    continue;
                }
                k += zeros;
                if (k > pass.Last) throw Invalid("a block with too many coefficients");
                block[Zigzag[k]] = (short)(bits.Signed(size) << pass.Low);
            }
        }

        // Adds one bit to the coefficients that are already set and places the ones that first appear at this precision.
        private static void Refine(ref BitReader bits, Huffman codes, scoped Span<short> block, Pass pass, ref int run)
        {
            short bit = (short)(1 << pass.Low);
            int k = pass.First;
            if (run == 0)
                for (; k <= pass.Last; k++)
                {
                    int code = codes.Read(ref bits), zeros = code >> 4;
                    short fresh = 0;
                    if ((code & 15) != 0) fresh = bits.Take(1) == 1 ? bit : (short)-bit;
                    else if (zeros < 15)
                    {
                        run = (1 << zeros) + bits.Take(zeros);
                        break;
                    }
                    for (; k <= pass.Last; k++)
                    {
                        ref short value = ref block[Zigzag[k]];
                        if (value != 0) Correct(ref bits, ref value, bit);
                        else if (zeros-- == 0)
                        {
                            value = fresh;
                            break;
                        }
                    }
                }
            if (run == 0) return;
            for (; k <= pass.Last; k++)
            {
                ref short value = ref block[Zigzag[k]];
                if (value != 0) Correct(ref bits, ref value, bit);
            }
            run--;
        }

        private static void Correct(ref BitReader bits, ref short value, short bit)
        {
            if (bits.Take(1) == 1 && (value & bit) == 0) value += value > 0 ? bit : (short)-bit;
        }

        // Entry [u * 8 + x] is the weight of frequency u at sample x.
        private static readonly float[] Basis = [.. Enumerable.Range(0, 64).Select(i =>
            (float)((i < 8 ? Math.Sqrt(.125) : .5) * Math.Cos((2 * (i % 8) + 1) * (i / 8) * Math.PI / 16)))];

        // The inverse cosine transform as two products of 8 x 8 matrices, eight values at a time in two halves. A browser has
        // no wider vectors and would emulate them.
        private static void Transform(ReadOnlySpan<short> block, float[] quant, byte[] samples, int offset, int stride)
        {
            Span<Vector128<float>> low = stackalloc Vector128<float>[8], high = stackalloc Vector128<float>[8];
            low.Clear();
            high.Clear();
            var used = Vector128<short>.Zero;
            for (int v = 0; v < 8; v++)
            {
                var row = Vector128.Create(block.Slice(v * 8, 8));
                // Most high frequencies are zero.
                if (row == Vector128<short>.Zero) continue;
                used |= row;
                var left = Vector128.ConvertToSingle(Vector128.WidenLower(row)) * Vector128.Create<float>(quant.AsSpan(v * 8, 4));
                var right = Vector128.ConvertToSingle(Vector128.WidenUpper(row)) * Vector128.Create<float>(quant.AsSpan(v * 8 + 4, 4));
                for (int y = 0; y < 8; y++)
                {
                    float weight = Basis[v * 8 + y];
                    low[y] += left * weight;
                    high[y] += right * weight;
                }
            }
            int columns = 8;
            while (columns > 1 && used[columns - 1] == 0) columns--;
            for (int y = 0; y < 8; y++)
            {
                var frequencies = MemoryMarshal.Cast<Vector128<float>, float>(low.Slice(y, 1));
                var left = Vector128.Create(128.5f);
                var right = left;
                for (int u = 0; u < columns; u++)
                {
                    if (u == 4) frequencies = MemoryMarshal.Cast<Vector128<float>, float>(high.Slice(y, 1));
                    float amount = frequencies[u & 3];
                    left += Vector128.Create<float>(Basis.AsSpan(u * 8, 4)) * amount;
                    right += Vector128.Create<float>(Basis.AsSpan(u * 8 + 4, 4)) * amount;
                }
                var words = Vector128.Narrow(Whole(left), Whole(right)).AsUInt16();
                BinaryPrimitives.WriteUInt64LittleEndian(samples.AsSpan(offset + y * stride), Vector128.Narrow(words, words).AsUInt64()[0]);
            }

            // In range, so the conversion of the machine is exact.
            static Vector128<int> Whole(Vector128<float> sum) =>
                Vector128.ConvertToInt32Native(Vector128.Min(Vector128.Max(sum, Vector128<float>.Zero), Vector128.Create(255f)));
        }

        private static byte[] Pixels(Component[] components, int width, int height, int maxH, int maxV, bool rgb)
        {
            var pixels = new byte[width * height * 4];
            var rows = components.Select(c => new RowReader(c, width, maxH, maxV)).ToArray();
            for (int y = 0; y < height; y++)
            {
                var to = pixels.AsSpan(y * width * 4, width * 4);
                var first = rows[0].Read(y);
                if (rows.Length == 1)
                {
                    for (int x = 0; x < width; x++) Write(to, x, first[x], first[x], first[x]);
                    continue;
                }
                ReadOnlySpan<byte> second = rows[1].Read(y), third = rows[2].Read(y);
                if (rgb)
                {
                    for (int x = 0; x < width; x++) Write(to, x, first[x], second[x], third[x]);
                    continue;
                }
                for (int x = 0; x < width; x++)
                {
                    // BT.601 in 16-bit fixed point.
                    int luma = (first[x] << 16) + 32768, blue = second[x] - 128, red = third[x] - 128;
                    Write(to, x, luma + 91881 * red >> 16, luma - 22554 * blue - 46802 * red >> 16, luma + 116130 * blue >> 16);
                }
            }
            return pixels;

            static void Write(Span<byte> row, int x, int r, int g, int b)
            {
                var pixel = row.Slice(x * 4, 4);
                pixel[3] = 255;
                pixel[2] = (byte)Math.Clamp(b, 0, 255);
                pixel[1] = (byte)Math.Clamp(g, 0, 255);
                pixel[0] = (byte)Math.Clamp(r, 0, 255);
            }
        }

        // Color is usually stored at half resolution. Blend between sample centers, in exact 48ths for every allowed ratio.
        private sealed class RowReader
        {
            private const int One = 48;
            private readonly Component _source;
            private readonly int _maxV;
            private readonly bool _whole;
            private readonly byte[] _row = [];
            private readonly int[] _blend = [], _left = [], _weight = [];

            public RowReader(Component source, int width, int maxH, int maxV)
            {
                (_source, _maxV) = (source, maxV);
                if (_whole = source.H == maxH && source.V == maxV) return;
                (_row, _blend) = (new byte[width], new int[source.Width + 1]);
                (_left, _weight) = (new int[width], new int[width]);
                for (int x = 0; x < width; x++) (_left[x], _weight[x]) = Place(x, source.H, maxH, source.Width);
            }

            private static (int First, int Weight) Place(int at, int factor, int max, int size)
            {
                int position = Math.Clamp((2 * at + 1) * (One / 2) * factor / max - One / 2, 0, (size - 1) * One);
                return (position / One, position % One);
            }

            public ReadOnlySpan<byte> Read(int y)
            {
                int stride = _source.Stride * 8;
                if (_whole) return _source.Samples.AsSpan(y * stride, stride);
                var (top, down) = Place(y, _source.V, _maxV, _source.Height);
                var above = _source.Samples.AsSpan(top * stride, _source.Width);
                var below = _source.Samples.AsSpan(Math.Min(top + 1, _source.Height - 1) * stride, _source.Width);
                for (int x = 0; x < above.Length; x++) _blend[x] = above[x] * (One - down) + below[x] * down;
                _blend[^1] = _blend[^2];
                for (int x = 0; x < _row.Length; x++)
                {
                    int left = _left[x], weight = _weight[x];
                    _row[x] = (byte)((_blend[left] * (One - weight) + _blend[left + 1] * weight + One * One / 2) / (One * One));
                }
                return _row;
            }
        }
    }
}
