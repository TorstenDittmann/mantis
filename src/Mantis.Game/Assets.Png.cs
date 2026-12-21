using System.Buffers.Binary;
using System.IO.Compression;
using System.Text;
using Mantis.Rendering;

namespace Mantis.Game;

public sealed partial class Assets
{
    /// <summary>Read a static 8-bit RGB, RGBA or indexed PNG. The caller retains ownership of the stream.</summary>
    public static Atlas ReadPng(Stream stream) => ReadPng(stream, 4096);

    /// <summary>Read a PNG up to maxSize pixels on each side, at most 8192 for offline texture preparation.</summary>
    public static Atlas ReadPng(Stream stream, int maxSize)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(maxSize, 1);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(maxSize, PreparedTexture.MaxSize);
        Span<byte> header = stackalloc byte[8];
        stream.ReadExactly(header);
        if (header[0] != 137 || !header[1..].SequenceEqual("PNG\r\n\x1a\n"u8))
            throw new InvalidDataException("Invalid PNG signature.");

        int width = 0, height = 0, channels = 0;
        byte[]? palette = null;
        bool transparency = false, started = false;
        using var compressed = new MemoryStream();
        Span<byte> checksum = stackalloc byte[4];
        while (true)
        {
            stream.ReadExactly(header);
            int size = BinaryPrimitives.ReadInt32BigEndian(header);
            string kind = Encoding.ASCII.GetString(header[4..]);
            if (size < 0 || size > (maxSize > 4096 ? 256 : 128) * 1024 * 1024 - compressed.Length)
                throw new InvalidDataException("PNG data exceeds its size limit.");
            // Read the image chunks directly into the zlib input to avoid a second copy of a large atlas.
            int start = (int)compressed.Length;
            if (kind == "IDAT")
                compressed.SetLength(start + size);
            Span<byte> data = kind == "IDAT" ? compressed.GetBuffer().AsSpan(start, size) : new byte[size];
            stream.ReadExactly(data);
            stream.ReadExactly(checksum);
            uint crc = UpdateCrc(UpdateCrc(uint.MaxValue, header[4..]), data);
            if (~crc != BinaryPrimitives.ReadUInt32BigEndian(checksum))
                throw new InvalidDataException($"PNG checksum failure in {kind}.");
            if (width == 0 && kind != "IHDR")
                throw new InvalidDataException("Missing PNG header.");
            switch (kind)
            {
                case "IHDR":
                    if (width != 0 || size != 13 || data[8] != 8 || data[9] is not (2 or 3 or 6) ||
                        data[10] != 0 || data[11] != 0 || data[12] != 0)
                        throw new InvalidDataException("Expected a non-interlaced, 8-bit RGB, RGBA or indexed PNG.");
                    width = BinaryPrimitives.ReadInt32BigEndian(data);
                    height = BinaryPrimitives.ReadInt32BigEndian(data[4..]);
                    if (width < 1 || width > maxSize || height < 1 || height > maxSize)
                        throw new InvalidDataException($"PNG dimensions must be between 1 and {maxSize} pixels.");
                    channels = data[9] switch { 3 => 1, 6 => 4, _ => 3 };
                    break;
                case "PLTE" when channels == 1:
                    if (started || palette != null || size is < 3 or > 768 || size % 3 != 0)
                        throw new InvalidDataException("Invalid indexed PNG palette.");
                    palette = new byte[size / 3 * 4];
                    for (int i = 0; i < size / 3; i++)
                    {
                        data.Slice(i * 3, 3).CopyTo(palette.AsSpan(i * 4));
                        palette[i * 4 + 3] = 255;
                    }
                    break;
                case "tRNS" when channels == 1:
                    if (started || transparency || palette == null || size > palette.Length / 4)
                        throw new InvalidDataException("Invalid indexed PNG transparency.");
                    // A short alpha table leaves the remaining colours opaque.
                    for (int i = 0; i < size; i++) palette[i * 4 + 3] = data[i];
                    transparency = true;
                    break;
                case "IDAT":
                    if (channels == 1 && palette == null)
                        throw new InvalidDataException("Missing indexed PNG palette.");
                    started = true;
                    break;
                case "IEND":
                    if (size != 0 || compressed.Length == 0 || stream.ReadByte() != -1)
                        throw new InvalidDataException("Invalid PNG ending or missing pixel data.");
                    compressed.Position = 0;
                    return Pixels(compressed, width, height, channels, palette);
                case "PLTE": // Optional suggested palette for truecolor images.
                    break;
                default:
                    if (char.IsAsciiLetterUpper(kind[0]) || kind is "tRNS" or "acTL")
                        throw new InvalidDataException($"Unsupported PNG chunk '{kind}'. Export as static RGBA.");
                    break;
            }
        }
    }

    private static Atlas Pixels(Stream compressed, int width, int height, int channels, byte[]? palette)
    {
        using var zlib = new ZLibStream(compressed, CompressionMode.Decompress);
        var rgba = new byte[width * height * 4];
        var row = new byte[width * channels];
        var previous = new byte[row.Length];
        for (int y = 0; y < height; y++)
        {
            int filter = zlib.ReadByte();
            zlib.ReadExactly(row);
            // Filtering applies to the indices themselves, before looking up RGBA.
            for (int i = 0; i < row.Length; i++)
            {
                int left = i < channels ? 0 : row[i - channels];
                int above = previous[i];
                int prediction = filter switch
                {
                    0 => 0,
                    1 => left,
                    2 => above,
                    3 => (left + above) >> 1,
                    4 => Paeth(left, above, i < channels ? 0 : previous[i - channels]),
                    _ => throw new InvalidDataException($"Invalid PNG filter {filter}.")
                };
                row[i] = unchecked((byte)(row[i] + prediction));
            }
            int offset = y * width * 4;
            if (channels == 4)
                row.CopyTo(rgba, offset);
            else if (palette != null)
                for (int x = 0; x < width; x++)
                {
                    int entry = row[x] * 4;
                    if (entry >= palette.Length)
                        throw new InvalidDataException("Pixel outside the indexed PNG palette.");
                    palette.AsSpan(entry, 4).CopyTo(rgba.AsSpan(offset + x * 4));
                }
            else
                for (int x = 0; x < width; x++)
                {
                    row.AsSpan(3 * x, 3).CopyTo(rgba.AsSpan(offset + 4 * x));
                    rgba[offset + 4 * x + 3] = 255;
                }
            (row, previous) = (previous, row);
        }
        if (zlib.ReadByte() != -1)
            throw new InvalidDataException("Unexpected extra PNG pixel data.");
        return new Atlas(width, height, rgba);
    }

    private static int Paeth(int left, int above, int diagonal)
    {
        int p = left + above - diagonal;
        int a = Math.Abs(p - left), b = Math.Abs(p - above), c = Math.Abs(p - diagonal);
        return a <= b && a <= c ? left : b <= c ? above : diagonal;
    }

    private static readonly uint[] CrcTable = MakeCrcTable();

    private static uint[] MakeCrcTable()
    {
        var table = new uint[256];
        for (uint i = 0; i < table.Length; i++)
        {
            uint value = i;
            for (int bit = 0; bit < 8; bit++)
                value = (value >> 1) ^ ((value & 1) == 0 ? 0 : 0xedb88320u);
            table[i] = value;
        }
        return table;
    }

    private static uint UpdateCrc(uint crc, ReadOnlySpan<byte> bytes)
    {
        foreach (byte value in bytes)
            crc = CrcTable[(crc ^ value) & 255] ^ (crc >> 8);
        return crc;
    }
}
