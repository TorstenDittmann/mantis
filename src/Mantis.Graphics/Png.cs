using System.Buffers.Binary;
using System.IO.Compression;

namespace Mantis.Graphics;

/// <summary>Writes RGBA8 pixels, top row first, as an 8-bit RGBA PNG. Small takes longer to write.</summary>
internal static class Png
{
    public static void Save(string path, int width, int height, ReadOnlySpan<byte> rgba, bool small = false)
    {
        using var file = File.Create(path);
        file.Write([0x89, (byte)'P', (byte)'N', (byte)'G', 0x0D, 0x0A, 0x1A, 0x0A]);
        Span<byte> header = stackalloc byte[13];
        BinaryPrimitives.WriteInt32BigEndian(header, width);
        BinaryPrimitives.WriteInt32BigEndian(header[4..], height);
        header[8] = 8; // Bit depth
        header[9] = 6; // RGBA
        Chunk(file, "IHDR"u8, header);
        using var compressed = new MemoryStream();
        using (var zlib = new ZLibStream(compressed, small ? CompressionLevel.SmallestSize : CompressionLevel.Fastest, leaveOpen: true))
        {
            int stride = width * 4;
            var line = new byte[small ? stride : 0];
            for (int y = 0; y < height; y++)
            {
                if (small)
                {
                    // The difference to the pixel on the left compresses better.
                    var row = rgba.Slice(y * stride, stride);
                    row[..4].CopyTo(line);
                    for (int i = 4; i < stride; i++) line[i] = (byte)(row[i] - row[i - 4]);
                    zlib.WriteByte(1);
                    zlib.Write(line);
                    continue;
                }
                zlib.WriteByte(0); // No filter
                zlib.Write(rgba.Slice(y * stride, stride));
            }
        }
        Chunk(file, "IDAT"u8, compressed.GetBuffer().AsSpan(0, (int)compressed.Length));
        Chunk(file, "IEND"u8, []);
    }

    private static void Chunk(Stream output, ReadOnlySpan<byte> type, ReadOnlySpan<byte> data)
    {
        Span<byte> length = stackalloc byte[4];
        BinaryPrimitives.WriteInt32BigEndian(length, data.Length);
        output.Write(length);
        output.Write(type);
        output.Write(data);
        Span<byte> sum = stackalloc byte[4];
        BinaryPrimitives.WriteUInt32BigEndian(sum, ~Crc(Crc(uint.MaxValue, type), data));
        output.Write(sum);
    }

    private static readonly uint[] Table = Enumerable.Range(0, 256).Select(n =>
    {
        uint c = (uint)n;
        for (int k = 0; k < 8; k++) c = (c & 1) != 0 ? 0xEDB88320u ^ (c >> 1) : c >> 1;
        return c;
    }).ToArray();

    private static uint Crc(uint crc, ReadOnlySpan<byte> bytes)
    {
        foreach (byte b in bytes) crc = Table[(crc ^ b) & 0xFF] ^ (crc >> 8);
        return crc;
    }
}
