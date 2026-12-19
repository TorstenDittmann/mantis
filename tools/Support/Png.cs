using System.Buffers.Binary;
using System.IO.Compression;
using System.Text;

namespace Mantis.Tools;

/// <summary>A decoded 8-bit PNG: RGB (color type 2) or RGBA (6), one frame.</summary>
public sealed record PngImage(int Width, int Height, int Channels, byte[] Pixels)
{
    public int ColorType => Channels == 4 ? 6 : 2;
}

/// <summary>Read and write static, non-interlaced 8-bit RGB and RGBA PNGs.</summary>
public static class Png
{
    private static readonly byte[] Signature = [137, 80, 78, 71, 13, 10, 26, 10];

    public static PngImage Read(byte[] data)
    {
        if (data.Length < 8 || !data.AsSpan(0, 8).SequenceEqual(Signature))
            throw new InvalidDataException("Not a PNG file");
        int width = 0, height = 0, channels = 0, frames = 1;
        using var compressed = new MemoryStream();
        var offset = 8;
        var ended = false;
        var first = true;
        while (!ended)
        {
            if (offset + 12 > data.Length)
                throw new InvalidDataException("Truncated PNG");
            var length = BinaryPrimitives.ReadInt32BigEndian(data.AsSpan(offset));
            if (length < 0 || offset + 12 + length > data.Length)
                throw new InvalidDataException("Truncated PNG chunk");
            var kind = Encoding.ASCII.GetString(data, offset + 4, 4);
            var body = data.AsSpan(offset + 8, length);
            if (BinaryPrimitives.ReadUInt32BigEndian(data.AsSpan(offset + 8 + length)) != Zip.Crc32(data.AsSpan(offset + 4, 4 + length)))
                throw new InvalidDataException($"Broken PNG chunk {kind}");
            if (first != (kind == "IHDR"))
                throw new InvalidDataException("PNG must start with IHDR");
            switch (kind)
            {
                case "IHDR":
                    width = BinaryPrimitives.ReadInt32BigEndian(body);
                    height = BinaryPrimitives.ReadInt32BigEndian(body[4..]);
                    if (body[8] != 8 || body[9] is not (2 or 6) || body[10] != 0 || body[11] != 0 || body[12] != 0)
                        throw new InvalidDataException("Expected a non-interlaced 8-bit RGB or RGBA PNG");
                    if (width < 1 || height < 1 || (long)width * height > 1 << 28)
                        throw new InvalidDataException("Unsupported PNG dimensions");
                    channels = body[9] == 6 ? 4 : 3;
                    break;
                case "acTL":
                    frames = BinaryPrimitives.ReadInt32BigEndian(body);
                    break;
                case "IDAT":
                    compressed.Write(body);
                    break;
                case "IEND":
                    ended = true;
                    break;
            }
            first = false;
            offset += 12 + length;
        }
        if (frames != 1)
            throw new InvalidDataException("Expected a single-frame PNG");
        var stride = width * channels;
        var raw = new byte[(stride + 1) * height];
        compressed.Position = 0;
        using (var zlib = new ZLibStream(compressed, CompressionMode.Decompress))
            zlib.ReadExactly(raw);
        var pixels = new byte[stride * height];
        for (var y = 0; y < height; y++)
        {
            var filter = raw[y * (stride + 1)];
            var line = raw.AsSpan(y * (stride + 1) + 1, stride);
            var row = pixels.AsSpan(y * stride, stride);
            var above = y > 0 ? pixels.AsSpan((y - 1) * stride, stride) : new byte[stride];
            for (var x = 0; x < stride; x++)
            {
                int a = x >= channels ? row[x - channels] : 0, b = above[x], c = x >= channels ? above[x - channels] : 0;
                row[x] = (byte)(line[x] + filter switch
                {
                    0 => 0,
                    1 => a,
                    2 => b,
                    3 => (a + b) / 2,
                    4 => Paeth(a, b, c),
                    _ => throw new InvalidDataException("Unknown PNG filter"),
                });
            }
        }
        return new PngImage(width, height, channels, pixels);
    }

    private static int Paeth(int a, int b, int c)
    {
        int p = a + b - c, pa = Math.Abs(p - a), pb = Math.Abs(p - b), pc = Math.Abs(p - c);
        return pa <= pb && pa <= pc ? a : pb <= pc ? b : c;
    }

    public static byte[] Write(PngImage image)
    {
        using var file = new MemoryStream();
        file.Write(Signature);
        var header = new byte[13];
        BinaryPrimitives.WriteInt32BigEndian(header, image.Width);
        BinaryPrimitives.WriteInt32BigEndian(header.AsSpan(4), image.Height);
        (header[8], header[9]) = (8, (byte)image.ColorType);
        Chunk(file, "IHDR", header);
        var stride = image.Width * image.Channels;
        using var data = new MemoryStream();
        using (var zlib = new ZLibStream(data, CompressionLevel.Optimal, leaveOpen: true))
            for (var y = 0; y < image.Height; y++)
            {
                zlib.WriteByte(0);
                zlib.Write(image.Pixels, y * stride, stride);
            }
        Chunk(file, "IDAT", data.ToArray());
        Chunk(file, "IEND", []);
        return file.ToArray();
    }

    private static void Chunk(Stream file, string kind, byte[] data)
    {
        var body = new byte[4 + data.Length];
        Encoding.ASCII.GetBytes(kind, body);
        data.CopyTo(body, 4);
        Span<byte> number = stackalloc byte[4];
        BinaryPrimitives.WriteInt32BigEndian(number, data.Length);
        file.Write(number);
        file.Write(body);
        BinaryPrimitives.WriteUInt32BigEndian(number, Zip.Crc32(body));
        file.Write(number);
    }
}
