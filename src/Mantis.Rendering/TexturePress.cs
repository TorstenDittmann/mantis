using System.Runtime.Intrinsics;

namespace Mantis.Rendering;

/// <summary>
/// A lossy form of the sharp levels of a prepared texture, for downloads. GPU blocks hold 8 bits per texel and hardly
/// compress. A pressed texture holds 0.5 to 3. The page restores the pixels and encodes the blocks itself, see
/// textures.js, which mirrors <see cref="Decode"/>.
/// </summary>
/// <remarks>
/// Each level is a grid of 8 × 8 cosine transforms. The largest level is coded as it is and every other one as the
/// difference to the halved level above it. An adaptive binary range coder stores the coefficients. Its probabilities
/// depend on the higher frequencies of the same block and on the blocks to the left and above.
/// </remarks>
public static class TexturePress
{
    private const uint Magic = 0x4853504d; // "MPSH"
    private const int HeaderBytes = 16;

    /// <summary>Largest quantizer step, in steps of an 8-bit channel.</summary>
    public const int MaxStep = 64;

    /// <summary>Press RGBA8 levels, largest first. Each has half the size of the one before.</summary>
    /// <param name="step">The quantizer's step. The error stays near a third of it, so 8 keeps colors and 16 noisy data.</param>
    public static byte[] Encode(IReadOnlyList<byte[]> levels, int width, int height, TextureRole role, int step)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(step, 1);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(step, MaxStep);
        if (width is < 1 or > PreparedTexture.MaxSize || height is < 1 or > PreparedTexture.MaxSize || levels.Count is < 1 or > 13)
            throw new ArgumentException("Invalid size or number of levels.");
        for (int level = 0; level < levels.Count; level++)
            if (levels[level].Length != Math.Max(1, width >> level) * Math.Max(1, height >> level) * 4)
                throw new ArgumentException("A level does not have the size that follows from the first.");
        // Channels that never change travel in the header.
        int planes = 0;
        Span<byte> constant = stackalloc byte[4];
        for (int c = 0; c < 4; c++)
        {
            constant[c] = levels[0][c];
            foreach (byte[] level in levels)
                for (int i = c; i < level.Length; i += 4)
                    if (level[i] != constant[c]) { planes |= 1 << c; i = level.Length; }
        }
        // Colors are coded as brightness and two differences, which needs all three.
        bool color = role == TextureRole.Color && (planes & 7) != 0;
        if (color) planes |= 7;
        var header = new byte[HeaderBytes];
        BitConverter.TryWriteBytes(header, Magic);
        BitConverter.TryWriteBytes(header.AsSpan(4), (ushort)width);
        BitConverter.TryWriteBytes(header.AsSpan(6), (ushort)height);
        (header[8], header[9], header[10], header[11]) = ((byte)levels.Count, (byte)planes, (byte)step, (byte)(color ? 1 : 0));
        constant.CopyTo(header.AsSpan(12));
        var coder = new Encoder();
        Run(coder, header, levels, null);
        return [.. header, .. coder.Finish()];
    }

    /// <summary>The RGBA8 levels, largest first, with the size of the first one.</summary>
    public static (int Width, int Height, byte[][] Levels) Decode(ReadOnlySpan<byte> data)
    {
        if (data.Length < HeaderBytes || BitConverter.ToUInt32(data) != Magic) throw new InvalidDataException("Expected a pressed texture.");
        byte[] header = data[..HeaderBytes].ToArray();
        int width = BitConverter.ToUInt16(header, 4), height = BitConverter.ToUInt16(header, 6);
        if (width is < 1 or > PreparedTexture.MaxSize || height is < 1 or > PreparedTexture.MaxSize || header[8] is < 1 or > 13 || header[9] > 15 || header[10] is < 1 or > MaxStep)
            throw new InvalidDataException("Invalid header of a pressed texture.");
        var levels = new byte[header[8]][];
        for (int level = 0; level < levels.Length; level++) levels[level] = new byte[Math.Max(1, width >> level) * Math.Max(1, height >> level) * 4];
        Run(new Decoder(data[HeaderBytes..].ToArray()), header, null, levels);
        return (width, height, levels);
    }

    // Both directions walk the same blocks. Encoding also restores each level, because the next one is a difference to it.
    private static void Run(Coder coder, byte[] header, IReadOnlyList<byte[]>? source, byte[][]? target)
    {
        int width = BitConverter.ToUInt16(header, 4), height = BitConverter.ToUInt16(header, 6), count = header[8];
        bool color = header[11] != 0;
        int[] planes = [.. Enumerable.Range(0, 4).Where(c => (header[9] >> c & 1) != 0)];
        var steps = new float[64];
        for (int i = 0; i < 64; i++) steps[i] = header[10] * (1 + .5f * ((i & 7) + (i >> 3)) / 14);
        byte[]? guess = null;
        Model[]? models = null;
        Span<float> block = stackalloc float[4 * 64], parts = stackalloc float[64];
        for (int level = 0; level < count; level++)
        {
            int w = Math.Max(1, width >> level), h = Math.Max(1, height >> level), across = (w + 7) / 8, down = (h + 7) / 8;
            // Differences behave unlike the image itself, so they start over with other probabilities.
            if (level < 2) models = [.. Enumerable.Range(0, 4).Select(_ => new Model())];
            foreach (var model in models!) model.Start(across);
            byte[] restored = target?[level] ?? new byte[w * h * 4];
            for (int by = 0; by < down; by++)
                for (int bx = 0; bx < across; bx++)
                {
                    if (source != null)
                    {
                        for (int y = 0; y < 8; y++)
                            for (int x = 0; x < 8; x++)
                            {
                                int at = (Math.Min(by * 8 + y, h - 1) * w + Math.Min(bx * 8 + x, w - 1)) * 4, i = y * 8 + x;
                                for (int c = 0; c < 4; c++) block[c * 64 + i] = source[level][at + c] - (guess != null ? guess[at + c] : 128);
                                if (!color) continue;
                                float r = block[i], g = block[64 + i], b = block[128 + i];
                                (block[i], block[64 + i], block[128 + i]) = ((r + 2 * g + b) / 4, (r - b) / 2, (2 * g - r - b) / 4);
                            }
                    }
                    foreach (int c in planes)
                    {
                        var plane = block.Slice(c * 64, 64);
                        int[] q = models[c].Values;
                        if (source != null)
                        {
                            Transform(plane, parts, forward: true);
                            for (int i = 0; i < 64; i++)
                            {
                                float v = parts[i] / steps[i];
                                q[i] = i == 0 ? (int)MathF.Round(v) : (int)(MathF.Abs(v) + .4f) * MathF.Sign(v);
                            }
                        }
                        models[c].Code(coder, bx);
                        for (int i = 0; i < 64; i++) parts[i] = q[i] * steps[i];
                        Transform(parts, plane, forward: false);
                    }
                    for (int y = 0; y < 8 && by * 8 + y < h; y++)
                        for (int x = 0; x < 8 && bx * 8 + x < w; x++)
                        {
                            int at = ((by * 8 + y) * w + bx * 8 + x) * 4, i = y * 8 + x;
                            if (color)
                            {
                                float v = block[i], p = block[64 + i], g = block[128 + i];
                                (block[i], block[64 + i], block[128 + i]) = (v - g + p, v + g, v - g - p);
                            }
                            for (int c = 0; c < 4; c++)
                                restored[at + c] = (header[9] >> c & 1) == 0 ? header[12 + c]
                                    : (byte)Math.Clamp((int)MathF.Floor(block[c * 64 + i] + (guess != null ? guess[at + c] : 128) + .5f), 0, 255);
                        }
                }
            if (level + 1 < count) guess = Half(restored, w, h);
        }
    }

    // A plain average of the stored values. What the real mip filter does differently is part of the coded difference.
    private static byte[] Half(byte[] source, int width, int height)
    {
        int w = Math.Max(1, width / 2), h = Math.Max(1, height / 2);
        var result = new byte[w * h * 4];
        for (int y = 0, to = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                int a = (Math.Min(2 * y, height - 1) * width + Math.Min(2 * x, width - 1)) * 4, right = width > 1 ? 4 : 0, below = height > 1 ? width * 4 : 0;
                for (int c = 0; c < 4; c++, to++, a++) result[to] = (byte)((source[a] + source[a + right] + source[a + below] + source[a + below + right] + 2) / 4);
            }
        return result;
    }

    private static readonly float[] Cosines = [.. Enumerable.Range(0, 64).Select(i => MathF.Cos((2 * (i & 7) + 1) * (i >> 3) * MathF.PI / 16) * (i < 8 ? MathF.Sqrt(.125f) : .5f))];

    private static readonly float[] Turned = [.. Enumerable.Range(0, 64).Select(i => Cosines[(i & 7) * 8 + (i >> 3)])];

    // The orthonormal 8 × 8 cosine transform and its inverse, as a product with the matrix on both sides.
    private static void Transform(ReadOnlySpan<float> source, Span<float> target, bool forward)
    {
        Span<Vector256<float>> half = stackalloc Vector256<float>[8];
        ReadOnlySpan<float> across = forward ? Turned : Cosines, down = forward ? Cosines : Turned;
        for (int row = 0; row < 8; row++)
        {
            var sum = Vector256<float>.Zero;
            for (int i = 0; i < 8; i++) sum += Vector256.Create(source[row * 8 + i]) * Vector256.Create(across.Slice(i * 8, 8));
            half[row] = sum;
        }
        for (int row = 0; row < 8; row++)
        {
            var sum = Vector256<float>.Zero;
            for (int i = 0; i < 8; i++) sum += Vector256.Create(down[row * 8 + i]) * half[i];
            sum.CopyTo(target[(row * 8)..]);
        }
    }

    // From low to high frequencies.
    private static readonly int[] Order = [.. Enumerable.Range(0, 64).OrderBy(i => (i & 7) + (i >> 3)).ThenBy(i => ((i & 7) + (i >> 3)) % 2 == 0 ? i & 7 : i >> 3)];
    // Sums of neighbouring magnitudes in sixteen classes.
    private static readonly byte[] Classes = [.. Enumerable.Range(0, 91).Select(n => (byte)(n < 6 ? n : n < 8 ? 6 : n < 10 ? 7 : n < 13 ? 8 : n < 17 ? 9 : n < 22 ? 10 : n < 30 ? 11 : n < 42 ? 12 : n < 60 ? 13 : n < 90 ? 14 : 15))];

    /// <summary>The probabilities of one channel and what they depend on.</summary>
    private sealed class Model
    {
        private const int Unary = 14;
        public readonly int[] Values = new int[64];
        private readonly ushort[] _zero = Even(64 * 16), _size = Even(2 * 16 * 16), _end = Even(5 * 64), _first = Even(8 * 16), _sign = Even(1);
        private readonly int[] _left = new int[64], _own = new int[100];
        private int[] _above = [], _endAbove = [], _firstAbove = [];
        private int _endLeft, _firstLeft, _firstCorner;

        private static ushort[] Even(int count)
        {
            var result = new ushort[count];
            Array.Fill(result, (ushort)32768);
            return result;
        }

        public void Start(int across)
        {
            (_above, _endAbove, _firstAbove) = (new int[across * 64], new int[across], new int[across]);
            Array.Fill(_endAbove, 32);
        }

        /// <summary>Code <see cref="Values"/>, or fill them. Blocks come row by row.</summary>
        public void Code(Coder coder, int bx)
        {
            int[] q = Values;
            if (bx == 0)
            {
                Array.Clear(_left);
                (_endLeft, _firstLeft, _firstCorner) = (_endAbove[0], _firstAbove[0], _firstAbove[0]);
            }
            // The average brightness follows its neighbours along whichever side changes less.
            int up = _firstAbove[bx], guess = Math.Clamp(_firstLeft + up - _firstCorner, Math.Min(_firstLeft, up), Math.Max(_firstLeft, up));
            int unrest = Math.Min(7, (Math.Abs(_firstLeft - _firstCorner) + Math.Abs(up - _firstCorner) + 1) / 2) * 16, delta = q[0] - guess;
            if (coder.Bit(_first, unrest, delta != 0) != 0)
            {
                bool less = coder.Bit(_sign, 0, delta < 0) != 0;
                delta = Magnitude(coder, _first, unrest + 1, Math.Abs(delta)) * (less ? -1 : 1);
            }
            else delta = 0;
            q[0] = guess + delta;
            (_firstCorner, _firstLeft, _firstAbove[bx]) = (up, q[0], q[0]);

            // The highest frequency that is not zero.
            int end = 0;
            if (coder.Writes) for (int i = 63; i > 0 && end == 0; i--) if (q[Order[i]] != 0) end = i;
            int about = (_endLeft + _endAbove[bx]) / 2, group = (about == 0 ? 0 : about < 8 ? 1 : about < 24 ? 2 : about < 48 ? 3 : 4) * 64, node = 1;
            for (int i = 5; i >= 0; i--) node = node * 2 | coder.Bit(_end, group + node, (end >> i & 1) != 0);
            end = node - 64;
            (_endLeft, _endAbove[bx]) = (end, end);

            Array.Clear(_own);
            if (!coder.Writes) Array.Clear(q, 1, 63);
            for (int i = end; i > 0; i--)
            {
                int at = Order[i], x = at & 7, y = at >> 3, a = y * 10 + x;
                int near = 2 * (_own[a + 1] + _own[a + 10]) + _own[a + 11] + _own[a + 2] + _own[a + 20] + _above[bx * 64 + at] + _left[at];
                int kind = Classes[Math.Min(near, 90)];
                if (i != end && coder.Bit(_zero, at * 16 + kind, q[at] != 0) == 0) continue;
                bool less = coder.Flat(q[at] < 0) != 0;
                int size = Magnitude(coder, _size, ((x + y < 4 ? 16 : 0) + kind) * 16, Math.Abs(q[at]));
                (q[at], _own[a]) = (less ? -size : size, size);
            }
            for (int i = 1; i < 64; i++) _above[bx * 64 + i] = _left[i] = Math.Min(Math.Abs(q[i]), 40);
        }

        // One or more. Small ones count up, large ones follow as an exponent and its bits.
        private static int Magnitude(Coder coder, ushort[] odds, int at, int value)
        {
            for (int n = 1; n < Unary; n++) if (coder.Bit(odds, at + n - 1, value > n) == 0) return n;
            int rest = value - Unary + 1, bits = 0;
            while (coder.Flat(rest >> bits > 1) != 0) if (++bits > 24) throw new InvalidDataException("A pressed texture is damaged.");
            int result = 1;
            for (int i = bits - 1; i >= 0; i--) result = result * 2 | coder.Flat((rest >> i & 1) != 0);
            return result + Unary - 1;
        }
    }

    /// <summary>One bit at a time, with the probability of a zero in 1/65536. An encoder writes the bit, a decoder ignores it and reads.</summary>
    private abstract class Coder
    {
        public abstract bool Writes { get; }
        public abstract int Bit(ushort[] odds, int at, bool bit);
        public abstract int Flat(bool bit);
    }

    private sealed class Encoder : Coder
    {
        private readonly List<byte> _bytes = [];
        private ulong _low;
        private uint _range = uint.MaxValue;
        private byte _held;
        private long _pending = 1;
        public override bool Writes => true;

        public override int Bit(ushort[] odds, int at, bool bit)
        {
            uint bound = (_range >> 16) * odds[at];
            if (bit) { _low += bound; _range -= bound; odds[at] -= (ushort)(odds[at] >> 5); }
            else { _range = bound; odds[at] += (ushort)((65535 - odds[at]) >> 5); }
            return Settle(bit);
        }

        public override int Flat(bool bit)
        {
            _range >>= 1;
            if (bit) _low += _range;
            return Settle(bit);
        }

        private int Settle(bool bit)
        {
            for (; _range < 1 << 24; _range <<= 8) Shift();
            return bit ? 1 : 0;
        }

        private void Shift()
        {
            if ((uint)_low < 0xff000000 || _low >> 32 != 0)
            {
                byte carry = (byte)(_low >> 32), next = _held;
                do { _bytes.Add((byte)(next + carry)); next = 0xff; } while (--_pending != 0);
                _held = (byte)(_low >> 24);
            }
            _pending++;
            _low = (_low & 0x00ffffff) << 8;
        }

        public byte[] Finish()
        {
            for (int i = 0; i < 5; i++) Shift();
            return [.. _bytes];
        }
    }

    private sealed class Decoder : Coder
    {
        private readonly byte[] _bytes;
        private int _at;
        private uint _range = uint.MaxValue, _code;
        public override bool Writes => false;

        public Decoder(byte[] bytes)
        {
            _bytes = bytes;
            for (int i = 0; i < 5; i++) Next();
        }

        private void Next() => _code = _code << 8 | (_at < _bytes.Length ? _bytes[_at++] : 0u);

        public override int Bit(ushort[] odds, int at, bool bit)
        {
            uint bound = (_range >> 16) * odds[at];
            bit = _code >= bound;
            if (bit) { _code -= bound; _range -= bound; odds[at] -= (ushort)(odds[at] >> 5); }
            else { _range = bound; odds[at] += (ushort)((65535 - odds[at]) >> 5); }
            return Settle(bit);
        }

        public override int Flat(bool bit)
        {
            _range >>= 1;
            bit = _code >= _range;
            if (bit) _code -= _range;
            return Settle(bit);
        }

        private int Settle(bool bit)
        {
            for (; _range < 1 << 24; _range <<= 8) Next();
            return bit ? 1 : 0;
        }
    }
}
