using System.Buffers.Binary;
using System.IO.Compression;
using Mantis.Game;
using Mantis.Rendering;

namespace Mantis.Cli;

internal sealed partial class AssetPrep
{
    private const int Side = 4096;

    private Sheet Pack(SortedDictionary<string, string> sprites, int pad)
    {
        var tiles = new Dictionary<string, Atlas>(StringComparer.Ordinal);
        int remaining = Side * (Side - 1); // Reserve a white texel in the first row for untextured models.
        foreach (var (id, path) in sprites)
        {
            if (tiles.ContainsKey(path)) continue;
            using var stream = new MemoryStream(_inputs[path], false);
            Atlas tile;
            try { tile = Assets.ReadPng(stream); }
            catch (Exception e) when (e is IOException or InvalidDataException)
            {
                throw Error($"Sprite '{id}' (Art/{path}) failed to load. {e.Message}");
            }
            int w = tile.Width + 2 * pad, h = tile.Height + 2 * pad;
            remaining -= w * h;
            if (remaining < 0 || w > Side || h >= Side) throw Full($"Sprite '{id}' ({path}) exceeds the budget.");
            tiles.Add(path, tile);
        }

        // Tallest first. Try several shelf widths, trim unused columns, prefer the smallest area.
        var order = tiles.OrderByDescending(t => t.Value.Height).ThenByDescending(t => t.Value.Width)
            .ThenBy(t => t.Key, StringComparer.Ordinal).ToArray();
        int area = int.MaxValue, width = 0, height = 0;
        Dictionary<string, int[]>? best = null;
        for (int limit = 1; limit <= Side; limit *= 2)
        {
            if (limit < order.Max(t => t.Value.Width) + pad * 2) continue;
            int x = 0, y = 1, row = 0, used = 0;
            var layout = new Dictionary<string, int[]>();
            foreach (var (path, tile) in order)
            {
                int w = tile.Width + 2 * pad, h = tile.Height + 2 * pad;
                if (x + w > limit)
                {
                    y += row;
                    x = row = 0;
                }
                layout.Add(path, [x + pad, y + pad, tile.Width, tile.Height]);
                x += w;
                used = Math.Max(used, x);
                row = Math.Max(row, h);
            }
            int rows = y + row;
            if (rows > Side || used * rows >= area) continue;
            area = used * rows;
            width = used;
            height = rows;
            best = layout;
        }
        if (best == null) throw Full("No shelf layout fits.");

        var pixels = new byte[area * 4];
        pixels.AsSpan(0, 4).Fill(255);
        foreach (var (path, rect) in best)
        {
            var image = tiles[path];
            // Extrude the outermost pixels into the gutter without changing the sprite rectangle.
            for (int y = -pad; y < image.Height + pad; y++)
            {
                int sy = Math.Clamp(y, 0, image.Height - 1);
                var src = image.Pixels.AsSpan(sy * image.Width * 4, image.Width * 4);
                int start = ((rect[1] + y) * width + rect[0]) * 4;
                src.CopyTo(pixels.AsSpan(start));
                for (int i = 0; i < pad; i++)
                {
                    src[..4].CopyTo(pixels.AsSpan(start - (i + 1) * 4));
                    src[^4..].CopyTo(pixels.AsSpan(start + (image.Width + i) * 4));
                }
            }
        }
        _outputs.Add(Texture, Png(width, height, pixels));
        var info = new Dictionary<string, Sprite>();
        foreach (var (id, path) in sprites)
        {
            var r = best[path];
            info.Add(id, new(path, r, [r[0] / (float)width, r[1] / (float)height,
                (r[0] + r[2]) / (float)width, (r[1] + r[3]) / (float)height]));
        }
        return new(width, height, pad, info);

        static InvalidDataException Full(string reason) =>
            Error($"{reason} Reduce sprite dimensions, count or padding to fit one 4096 × 4096 atlas.");
    }

    // RGBA8, top to bottom, one zlib stream. No platform encoders, timestamps or source metadata.
    internal static byte[] Png(int width, int height, byte[] rgba)
    {
        using var output = new MemoryStream();
        output.Write([137, 80, 78, 71, 13, 10, 26, 10]);
        Span<byte> header = stackalloc byte[13];
        header.Clear();
        BinaryPrimitives.WriteInt32BigEndian(header, width);
        BinaryPrimitives.WriteInt32BigEndian(header[4..], height);
        header[8] = 8;
        header[9] = 6;
        Chunk("IHDR"u8, header);
        using var compressed = new MemoryStream();
        using (var z = new ZLibStream(compressed, CompressionLevel.Optimal, leaveOpen: true))
            for (int y = 0; y < height; y++)
            {
                z.WriteByte(0);
                z.Write(rgba, y * width * 4, width * 4);
            }
        Chunk("IDAT"u8, compressed.GetBuffer().AsSpan(0, (int)compressed.Length));
        Chunk("IEND"u8, []);
        return output.ToArray();

        void Chunk(ReadOnlySpan<byte> type, ReadOnlySpan<byte> bytes)
        {
            Span<byte> word = stackalloc byte[4];
            BinaryPrimitives.WriteInt32BigEndian(word, bytes.Length);
            output.Write(word);
            int start = (int)output.Position;
            output.Write(type);
            output.Write(bytes);
            uint crc = uint.MaxValue;
            foreach (byte b in output.GetBuffer().AsSpan(start, type.Length + bytes.Length))
                crc = Crc[(crc ^ b) & 255] ^ (crc >> 8);
            BinaryPrimitives.WriteUInt32BigEndian(word, ~crc);
            output.Write(word);
        }
    }

    private static readonly uint[] Crc = Enumerable.Range(0, 256).Select(i =>
    {
        uint value = (uint)i;
        for (int n = 0; n < 8; n++)
            value = (value >> 1) ^ ((value & 1) == 0 ? 0 : 0xedb88320u);
        return value;
    }).ToArray();
}
