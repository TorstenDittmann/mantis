using System.Buffers.Binary;
using System.Globalization;
using System.Numerics;
using System.Text;

namespace Mantis.Cli;

/// <summary>Offline Radiance RGBE reader. Returns stored linear values, top to bottom, left to right.</summary>
internal static class Radiance
{
    public static (int Width, int Height, Vector3[] Pixels) Read(Stream source)
    {
        ArgumentNullException.ThrowIfNull(source);
        try { return Decode(source); }
        catch (EndOfStreamException e) { throw new InvalidDataException("Truncated Radiance HDR data.", e); }
    }

    private static (int, int, Vector3[]) Decode(Stream source)
    {
        // Read the ASCII lines without buffering past the resolution into the binary scanlines.
        byte[] header = new byte[16 * 1024];
        int used = 0;
        string Line()
        {
            int start = used;
            while (used < header.Length)
            {
                byte c = Next(source);
                header[used++] = c;
                if (c == '\n') return Encoding.ASCII.GetString(header, start, used - start - 1).Trim();
                if (c != '\r' && c != '\t' && (c < 32 || c > 126))
                    throw new InvalidDataException("Unsupported non-ASCII Radiance header.");
            }
            throw new InvalidDataException("Radiance header exceeds 16 KiB.");
        }

        if (Line() is not ("#?RADIANCE" or "#?RGBE"))
            throw new InvalidDataException("Unsupported HDR signature. Expected #?RADIANCE or #?RGBE.");
        bool format = false;
        while (Line() is { Length: > 0 } line)
        {
            // Comments, command lines and exposure/gamma metadata do not change stored RGBE values.
            if (!line.StartsWith("FORMAT=", StringComparison.Ordinal)) continue;
            if (format || line != "FORMAT=32-bit_rle_rgbe")
                throw new InvalidDataException("Unsupported or duplicate Radiance FORMAT. Expected 32-bit_rle_rgbe.");
            format = true;
        }
        if (!format) throw new InvalidDataException("Missing Radiance FORMAT=32-bit_rle_rgbe.");

        var parts = Line().Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
        static bool Axis(string token) => token is "-Y" or "+Y" or "+X" or "-X";
        if (parts.Length != 4 || !Axis(parts[0]) || !Axis(parts[2]) || parts[0][1] == parts[2][1])
            throw new InvalidDataException("Unsupported Radiance axes. Expected signed X and Y dimensions.");
        if (!int.TryParse(parts[1], NumberStyles.None, CultureInfo.InvariantCulture, out int rows) ||
            !int.TryParse(parts[3], NumberStyles.None, CultureInfo.InvariantCulture, out int length) ||
            rows is < 1 or > 16384 || length is < 1 or > 16384 || rows * length > 8_388_608)
            throw new InvalidDataException("Limit Radiance dimensions to 16384 per axis and 8388608 pixels total.");

        bool yFirst = parts[0][1] == 'Y';
        bool flipX = parts[yFirst ? 2 : 0] == "-X", flipY = parts[yFirst ? 0 : 2] == "+Y";
        var (width, height) = yFirst ? (length, rows) : (rows, length);
        var pixels = new Vector3[rows * length];
        var scan = new byte[4 * length];
        for (int row = 0; row < rows; row++)
        {
            source.ReadExactly(scan.AsSpan(0, 4));
            // New RLE stores four independent channels. Short scanlines are always flat.
            bool rle = length >= 8 && scan[0] == 2 && scan[1] == 2 && scan[2] < 128;
            if (rle)
            {
                if (BinaryPrimitives.ReadUInt16BigEndian(scan.AsSpan(2)) != length)
                    throw new InvalidDataException($"Radiance scanline {row} has the wrong length.");
                for (int channel = 0; channel < 4; channel++)
                    ReadChannel(source, scan.AsSpan(channel * length, length));
            }
            int step = rle ? length : 1;
            for (int i = 0; i < length; i++)
            {
                // Read flat pixels individually so a legacy repeat marker is reported before
                // an apparent short row. The first four bytes were already read above.
                if (!rle && i > 0) source.ReadExactly(scan.AsSpan(0, 4));
                int offset = rle ? i : 0;
                byte r = scan[offset], g = scan[offset + step], b = scan[offset + 2 * step], e = scan[offset + 3 * step];
                if (!rle && r == 1 && g == 1 && b == 1)
                    throw new InvalidDataException("Unsupported legacy Radiance repeat run. Use flat RGBE or channel RLE.");
                // RGBE has an exponent bias of 128 and eight fractional mantissa bits.
                var color = new Vector3(r, g, b) * (e == 0 ? 0f : MathF.ScaleB(1f, e - 136));
                if (!(color.X is >= 0 and <= 65504 && color.Y is >= 0 and <= 65504 && color.Z is >= 0 and <= 65504))
                    throw new InvalidDataException($"Radiance scanline {row} exceeds the finite RGBA16F range [0, 65504].");
                int x = yFirst ? i : row, y = yFirst ? row : i;
                if (flipX) x = width - 1 - x;
                if (flipY) y = height - 1 - y;
                pixels[y * width + x] = color;
            }
        }
        if (source.ReadByte() != -1) throw new InvalidDataException("Unexpected trailing Radiance data.");
        return (width, height, pixels);
    }

    private static void ReadChannel(Stream source, Span<byte> channel)
    {
        while (!channel.IsEmpty)
        {
            int code = Next(source);
            int count = code > 128 ? code - 128 : code;
            if (count == 0 || count > channel.Length)
                throw new InvalidDataException("Invalid Radiance run length within a scanline channel.");
            if (code > 128) channel[..count].Fill(Next(source));
            else source.ReadExactly(channel[..count]);
            channel = channel[count..];
        }
    }

    private static byte Next(Stream source)
    {
        int value = source.ReadByte();
        return value < 0 ? throw new EndOfStreamException() : (byte)value;
    }
}
