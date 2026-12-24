using System.Buffers.Binary;
using System.IO.Compression;
using System.Numerics;
using System.Text;
using Mantis.Core;
using Mantis.Rendering;

namespace Mantis.Game;

/// <summary>
/// Reads .aseprite and .ase files as Aseprite and LibreSprite save them: every frame with its visible layers put together,
/// the tags as clips, and the slices. The text of a cel's user data names the events of its frame, separated by commas.
/// </summary>
public static class AsepriteFile
{
    private const int MaxBytes = 64 << 20, MaxPixels = 1 << 26;

    private sealed record Layer(int Flags, int Kind, int Level, int Blend, int Opacity, int TileSet, string Name)
    {
        public bool Shown { get; set; }
        public int GroupOpacity { get; set; } = 255;
    }

    private sealed record TileImages(int Width, int Height, int Count, bool ZeroIsEmpty, byte[] Pixels);

    // Pixels stay in the file's own color mode until they are drawn. Tiles is set for a map of tiles instead.
    private sealed record Cel(int Layer, int X, int Y, int Opacity, int Order, int Width, int Height, byte[]? Pixels, uint[]? Tiles, uint IdMask, uint XMask, uint YMask, uint DiagonalMask);

    private sealed record Tag(int First, int Last, ClipDirection Direction, int Repeat, string Name);

    // A reader that never goes past its part of the file.
    private ref struct Reader(ReadOnlySpan<byte> data)
    {
        private readonly ReadOnlySpan<byte> _data = data;
        public int At;
        public readonly int Left => _data.Length - At;

        public ReadOnlySpan<byte> Bytes(int count)
        {
            if (count < 0 || count > Left) throw new InvalidDataException("The Aseprite file ends too early.");
            At += count;
            return _data.Slice(At - count, count);
        }

        public int Byte() => Bytes(1)[0];
        public int Word() => BinaryPrimitives.ReadUInt16LittleEndian(Bytes(2));
        public int Short() => BinaryPrimitives.ReadInt16LittleEndian(Bytes(2));
        public uint Long() => BinaryPrimitives.ReadUInt32LittleEndian(Bytes(4));
        public int Int() => BinaryPrimitives.ReadInt32LittleEndian(Bytes(4));
        public string Text() => Encoding.UTF8.GetString(Bytes(Word()));

        public byte[] Unpack(int bytes)
        {
            using var stream = new ZLibStream(new MemoryStream(Bytes(Left).ToArray()), CompressionMode.Decompress);
            var pixels = new byte[bytes];
            try { stream.ReadExactly(pixels); }
            catch (EndOfStreamException) { throw new InvalidDataException("An image in the Aseprite file is incomplete."); }
            return pixels;
        }
    }

    public static SpriteSheet Load(Stream stream)
    {
        ArgumentNullException.ThrowIfNull(stream);
        using var copy = new MemoryStream();
        var part = new byte[81920];
        for (int read; (read = stream.Read(part)) > 0;)
        {
            if (copy.Length + read > MaxBytes) throw new InvalidDataException("An Aseprite file may have at most 64 MiB.");
            copy.Write(part, 0, read);
        }
        return Read(copy.GetBuffer().AsSpan(0, (int)copy.Length));
    }

    private static SpriteSheet Read(ReadOnlySpan<byte> file)
    {
        var header = new Reader(file);
        header.Int();
        if (header.Word() != 0xA5E0) throw new InvalidDataException("This is not an Aseprite file.");
        int count = header.Word(), width = header.Word(), height = header.Word(), depth = header.Word();
        uint flags = header.Long();
        header.Bytes(2 + 4 + 4);
        int transparent = header.Byte();
        header.Bytes(128 - header.At);
        if (count == 0 || width == 0 || height == 0 || depth is not (8 or 16 or 32)) throw new InvalidDataException("The Aseprite file has no pictures.");
        if ((long)width * height * count > MaxPixels) throw new InvalidDataException("The Aseprite file has more than 67 million pixels in all frames.");

        var layers = new List<Layer>();
        var sets = new Dictionary<int, TileImages>();
        var tags = new List<Tag>();
        var slices = new Dictionary<string, SpriteSlice>(StringComparer.Ordinal);
        var palette = new uint[256];
        var frames = new (int Milliseconds, List<Cel> Cels, List<string> Events, uint[] Palette)[count];
        int size = depth / 8;
        for (int f = 0; f < count; f++)
        {
            int length = header.Int();
            var frame = new Reader(header.Bytes(length - 4));
            if (frame.Word() != 0xF1FA) throw new InvalidDataException($"Frame {f} of the Aseprite file is damaged.");
            int chunks = frame.Word(), milliseconds = Math.Max(1, frame.Word());
            frame.Bytes(2);
            if (frame.Int() is > 0 and var more) chunks = more;
            var cels = new List<Cel>();
            var events = new List<string>();
            // Colors change at most once per frame. An old palette chunk only counts without a new one.
            bool changed = false;
            int about = 0;
            for (int c = 0; c < chunks; c++)
            {
                int bytes = frame.Int();
                var chunk = new Reader(frame.Bytes(bytes - 4));
                int type = chunk.Word();
                switch (type)
                {
                    case 0x0004 or 0x0011 when !changed:
                        OldPalette(ref chunk, palette, type == 0x0011);
                        break;
                    case 0x2019:
                        if (!changed) (palette, changed) = ((uint[])palette.Clone(), true);
                        NewPalette(ref chunk, ref palette);
                        break;
                    case 0x2004:
                        layers.Add(ReadLayer(ref chunk));
                        break;
                    case 0x2005:
                        cels.Add(ReadCel(ref chunk, size, f, frames));
                        break;
                    case 0x2018:
                        ReadTags(ref chunk, tags, count);
                        break;
                    case 0x2020:
                        // User data belongs to the chunk before it. Only cels make events.
                        if (about == 0x2005 && (chunk.Long() & 1) != 0)
                            events.AddRange(chunk.Text().Split([',', '\n'], StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries));
                        break;
                    case 0x2022:
                        ReadSlice(ref chunk, slices);
                        break;
                    case 0x2023:
                        ReadTiles(ref chunk, sets, size);
                        break;
                }
                // Extra information about a cel stands between it and its user data.
                if (type != 0x2006) about = type;
            }
            frames[f] = (milliseconds, cels, events, palette);
        }
        Show(layers, (flags & 1) != 0, (flags & 2) != 0);

        var pictures = new byte[count][];
        for (int f = 0; f < count; f++)
        {
            var target = new byte[width * height * 4];
            // Cels lie in the order of their layers, moved by their own order.
            foreach (var cel in frames[f].Cels.OrderBy(c => c.Layer + c.Order).ThenBy(c => c.Order))
            {
                if (cel.Layer >= layers.Count) throw new InvalidDataException("An image in the Aseprite file has no layer.");
                var layer = layers[cel.Layer];
                if (layer.Shown) Draw(target, width, height, cel, layer, sets, depth, frames[f].Palette, (layer.Flags & 8) != 0 ? -1 : transparent);
            }
            pictures[f] = target;
        }

        var (image, places) = Pack(pictures, width, height);
        ClipFrame Frame(int f) => new(f, frames[f].Milliseconds, [.. frames[f].Events]);
        var clips = new List<SpriteClip>();
        foreach (var tag in tags)
        {
            if (clips.Exists(c => c.Name == tag.Name)) throw new InvalidDataException($"Two tags are named '{tag.Name}'.");
            clips.Add(new(tag.Name, Enumerable.Range(tag.First, tag.Last - tag.First + 1).Select(Frame), tag.Direction, tag.Repeat));
        }
        if (!clips.Exists(c => c.Name == "all")) clips.Add(new("all", Enumerable.Range(0, count).Select(Frame)));
        var sheet = new SpriteSheet(image, width, height, places, clips);
        foreach (var (name, slice) in slices) sheet.Slices.Add(name, slice);
        if (slices.TryGetValue("pivot", out var pivot))
            sheet.Pivot = pivot.Pivot ?? new Vector2(pivot.Area.X + pivot.Area.Width / 2f, pivot.Area.Y + pivot.Area.Height / 2f);
        return sheet;
    }

    private static uint Color(int r, int g, int b, int a) => (uint)(r | g << 8 | b << 16 | a << 24);

    private static void OldPalette(ref Reader chunk, uint[] palette, bool sixBits)
    {
        int at = 0;
        for (int packets = chunk.Word(); packets > 0; packets--)
        {
            at += chunk.Byte();
            int colors = chunk.Byte();
            if (colors == 0) colors = 256;
            for (; colors > 0 && at < 256; colors--)
            {
                int r = chunk.Byte(), g = chunk.Byte(), b = chunk.Byte();
                if (sixBits) (r, g, b) = (r << 2 | r >> 4, g << 2 | g >> 4, b << 2 | b >> 4);
                palette[at++] = Color(r, g, b, 255);
            }
        }
    }

    private static void NewPalette(ref Reader chunk, ref uint[] palette)
    {
        long size = chunk.Long(), first = chunk.Long(), last = chunk.Long();
        chunk.Bytes(8);
        if (size > 65536 || last < first || last >= Math.Max(size, 256)) throw new InvalidDataException("The palette of the Aseprite file is damaged.");
        if (palette.Length < size) Array.Resize(ref palette, (int)size);
        for (long i = first; i <= last; i++)
        {
            int named = chunk.Word();
            palette[i] = Color(chunk.Byte(), chunk.Byte(), chunk.Byte(), chunk.Byte());
            if ((named & 1) != 0) chunk.Text();
        }
    }

    private static Layer ReadLayer(ref Reader chunk)
    {
        int flags = chunk.Word(), kind = chunk.Word(), level = chunk.Word();
        chunk.Bytes(4);
        int blend = chunk.Word(), opacity = chunk.Byte();
        chunk.Bytes(3);
        string name = chunk.Text();
        return new(flags, kind, level, blend, opacity, kind == 2 ? chunk.Int() : -1, name);
    }

    private static void Show(List<Layer> layers, bool opacities, bool groups)
    {
        var above = new List<(bool Shown, int Opacity)>();
        for (int i = 0; i < layers.Count; i++)
        {
            var layer = layers[i];
            if (layer.Level > above.Count) throw new InvalidDataException($"Layer '{layer.Name}' has no group.");
            above.RemoveRange(layer.Level, above.Count - layer.Level);
            var (shown, opacity) = above.Count > 0 ? above[^1] : (true, 255);
            // Reference layers are only for the artist.
            shown &= (layer.Flags & 1) != 0 && (layer.Flags & 64) == 0;
            if (layer.Kind == 1)
            {
                if (groups && layer.Blend != 0 && shown) throw new InvalidDataException($"Group '{layer.Name}' has a blend mode. Set it on its layers instead.");
                above.Add((shown, groups ? Multiply(opacity, layer.Opacity) : opacity));
            }
            else above.Add((shown, opacity));
            (layer.Shown, layer.GroupOpacity) = (shown && layer.Kind != 1, opacity);
            if (!opacities) layers[i] = layer with { Opacity = 255 };
            if (layer.Shown && layer.Blend is < 0 or > 18 or (>= 12 and <= 15))
                throw new InvalidDataException($"Layer '{layer.Name}' uses the blend mode hue, saturation, color or luminosity, which is not supported.");
        }
    }

    private static Cel ReadCel(ref Reader chunk, int size, int frame, (int, List<Cel> Cels, List<string>, uint[])[] frames)
    {
        int layer = chunk.Word(), x = chunk.Short(), y = chunk.Short(), opacity = chunk.Byte(), kind = chunk.Word(), order = chunk.Short();
        chunk.Bytes(5);
        if (kind == 1)
        {
            int from = chunk.Word();
            var linked = from < frame ? frames[from].Cels.Find(c => c.Layer == layer) : null;
            return linked == null ? throw new InvalidDataException($"Frame {frame} links to a missing image.")
                : linked with { X = x, Y = y, Opacity = opacity, Order = order };
        }
        int width = chunk.Word(), height = chunk.Word();
        if ((long)width * height > MaxPixels) throw new InvalidDataException("An image in the Aseprite file is too large.");
        if (kind is 0 or 2)
            return new(layer, x, y, opacity, order, width, height, kind == 0 ? chunk.Bytes(width * height * size).ToArray() : chunk.Unpack(width * height * size), null, 0, 0, 0, 0);
        if (kind != 3) throw new InvalidDataException($"The Aseprite file has an image of the unknown kind {kind}.");
        if (chunk.Word() != 32) throw new InvalidDataException("Expected tiles of 32 bits.");
        uint id = chunk.Long(), flipX = chunk.Long(), flipY = chunk.Long(), diagonal = chunk.Long();
        chunk.Bytes(10);
        var data = chunk.Unpack(width * height * 4);
        var tiles = new uint[width * height];
        for (int i = 0; i < tiles.Length; i++) tiles[i] = BinaryPrimitives.ReadUInt32LittleEndian(data.AsSpan(i * 4));
        return new(layer, x, y, opacity, order, width, height, null, tiles, id, flipX, flipY, diagonal);
    }

    private static void ReadTags(ref Reader chunk, List<Tag> tags, int frames)
    {
        int count = chunk.Word();
        chunk.Bytes(8);
        for (int i = 0; i < count; i++)
        {
            int first = chunk.Word(), last = chunk.Word(), direction = chunk.Byte(), repeat = chunk.Word();
            chunk.Bytes(6 + 3 + 1);
            string name = chunk.Text();
            if (first > last || last >= frames || direction > 3 || string.IsNullOrWhiteSpace(name)) throw new InvalidDataException($"Tag '{name}' is damaged.");
            tags.Add(new(first, last, (ClipDirection)direction, repeat, name));
        }
    }

    private static void ReadSlice(ref Reader chunk, Dictionary<string, SpriteSlice> slices)
    {
        uint keys = chunk.Long(), flags = chunk.Long();
        chunk.Bytes(4);
        string name = chunk.Text();
        if (keys == 0) return;
        // Slices rarely move. The first place counts for all frames.
        chunk.Bytes(4);
        int x = chunk.Int(), y = chunk.Int();
        uint width = chunk.Long(), height = chunk.Long();
        if ((flags & 1) != 0) chunk.Bytes(16);
        Vector2? pivot = (flags & 2) != 0 ? new Vector2(x + chunk.Int(), y + chunk.Int()) : null;
        slices[name] = new(new(x, y, (int)Math.Min(width, 65535), (int)Math.Min(height, 65535)), pivot);
    }

    private static void ReadTiles(ref Reader chunk, Dictionary<int, TileImages> sets, int size)
    {
        int id = chunk.Int();
        uint flags = chunk.Long();
        int count = chunk.Int(), width = chunk.Word(), height = chunk.Word();
        chunk.Bytes(2 + 14);
        string name = chunk.Text();
        if ((flags & 1) != 0) chunk.Bytes(8);
        if ((flags & 2) == 0) throw new InvalidDataException($"Tile set '{name}' lies in another file. Embed it before saving.");
        if (count < 0 || (long)count * width * height > MaxPixels) throw new InvalidDataException($"Tile set '{name}' is too large.");
        var pixels = new Reader(chunk.Bytes(chunk.Int()));
        sets[id] = new(width, height, count, (flags & 4) != 0, pixels.Unpack(count * width * height * size));
    }

    private static int Multiply(int a, int b)
    {
        int t = a * b + 128;
        return (t >> 8) + t >> 8;
    }

    private static uint Pixel(ReadOnlySpan<byte> pixels, int index, int depth, uint[] palette, int transparent)
    {
        if (depth == 32) return BinaryPrimitives.ReadUInt32LittleEndian(pixels[(index * 4)..]);
        if (depth == 16) return Color(pixels[index * 2], pixels[index * 2], pixels[index * 2], pixels[index * 2 + 1]);
        int color = pixels[index];
        return color == transparent || color >= palette.Length ? 0 : palette[color];
    }

    private static void Draw(byte[] target, int width, int height, Cel cel, Layer layer, Dictionary<int, TileImages> sets, int depth, uint[] palette, int transparent)
    {
        int opacity = Multiply(Multiply(cel.Opacity, layer.Opacity), layer.GroupOpacity);
        if (cel.Tiles == null)
        {
            for (int y = Math.Max(0, -cel.Y); y < Math.Min(cel.Height, height - cel.Y); y++)
                for (int x = Math.Max(0, -cel.X); x < Math.Min(cel.Width, width - cel.X); x++)
                    Blend(target, ((cel.Y + y) * width + cel.X + x) * 4, Pixel(cel.Pixels, y * cel.Width + x, depth, palette, transparent), opacity, layer.Blend);
            return;
        }
        if (!sets.TryGetValue(layer.TileSet, out var set)) throw new InvalidDataException($"Layer '{layer.Name}' has no tile set.");
        for (int i = 0; i < cel.Tiles.Length; i++)
        {
            uint tile = cel.Tiles[i], id = tile & cel.IdMask;
            if (id == 0 && set.ZeroIsEmpty || tile == uint.MaxValue || id >= (uint)set.Count) continue;
            bool flipX = (tile & cel.XMask) != 0, flipY = (tile & cel.YMask) != 0, diagonal = (tile & cel.DiagonalMask) != 0;
            for (int y = 0; y < set.Height; y++)
                for (int x = 0; x < set.Width; x++)
                {
                    int px = cel.X + i % cel.Width * set.Width + x, py = cel.Y + i / cel.Width * set.Height + y;
                    if ((uint)px >= (uint)width || (uint)py >= (uint)height) continue;
                    int u = flipX ? set.Width - 1 - x : x, v = flipY ? set.Height - 1 - y : y;
                    if (diagonal && set.Width == set.Height) (u, v) = (v, u);
                    Blend(target, (py * width + px) * 4, Pixel(set.Pixels, ((int)id * set.Height + v) * set.Width + u, depth, palette, transparent), opacity, layer.Blend);
                }
        }
    }

    // One pixel over another as Aseprite does it, in whole numbers.
    private static void Blend(byte[] target, int at, uint source, int opacity, int mode)
    {
        int alpha = Multiply((int)(source >> 24), opacity);
        if (alpha == 0) return;
        int under = target[at + 3];
        Span<int> color = [(int)(source & 255), (int)(source >> 8 & 255), (int)(source >> 16 & 255)];
        if (mode != 0 && under != 0)
            for (int i = 0; i < 3; i++)
            {
                // Where nothing is behind, the color stays as it is.
                int mixed = Mix(mode, target[at + i], color[i]);
                color[i] = Multiply(color[i], 255 - under) + Multiply(mixed, under);
            }
        int result = alpha + under - Multiply(alpha, under);
        for (int i = 0; i < 3; i++) target[at + i] = under == 0 ? (byte)Math.Min(255, color[i]) : (byte)Math.Clamp(target[at + i] + (color[i] - target[at + i]) * alpha / result, 0, 255);
        target[at + 3] = (byte)result;
    }

    private static int Mix(int mode, int b, int s) => mode switch
    {
        1 => Multiply(b, s),
        2 => b + s - Multiply(b, s),
        3 => Hard(s, b),
        4 => Math.Min(b, s),
        5 => Math.Max(b, s),
        6 => b == 0 ? 0 : b >= 255 - s ? 255 : b * 255 / (255 - s),
        7 => b == 255 ? 255 : 255 - b >= s ? 0 : 255 - (255 - b) * 255 / s,
        8 => Hard(b, s),
        9 => Soft(b / 255f, s / 255f),
        10 => Math.Abs(b - s),
        11 => b + s - 2 * Multiply(b, s),
        16 => Math.Min(255, b + s),
        17 => Math.Max(0, b - s),
        18 => b == 0 ? 0 : b >= s ? 255 : b * 255 / s,
        _ => s
    };

    private static int Hard(int b, int s) => s < 128 ? Multiply(b, s << 1) : b + ((s << 1) - 255) - Multiply(b, (s << 1) - 255);

    private static int Soft(float b, float s)
    {
        float d = b <= .25f ? ((16 * b - 12) * b + 4) * b : MathF.Sqrt(b);
        return (int)((s <= .5f ? b - (1 - 2 * s) * b * (1 - b) : b + (2 * s - 1) * (d - b)) * 255 + .5f);
    }

    // Cut off the empty borders, keep equal pictures once, and put the rest in rows.
    private static (Atlas Image, SpritePicture[] Places) Pack(byte[][] pictures, int width, int height)
    {
        var parts = new (int X, int Y, int W, int H)[pictures.Length];
        var same = new int[pictures.Length];
        var seen = new Dictionary<(ulong, int, int), int>();
        for (int i = 0; i < pictures.Length; i++)
        {
            var p = pictures[i];
            int x0 = width, y0 = height, x1 = -1, y1 = -1;
            for (int y = 0; y < height; y++)
                for (int x = 0; x < width; x++)
                {
                    if (p[(y * width + x) * 4 + 3] == 0) continue;
                    (x0, y0, x1, y1) = (Math.Min(x0, x), Math.Min(y0, y), Math.Max(x1, x), Math.Max(y1, y));
                }
            parts[i] = x1 < 0 ? default : (x0, y0, x1 - x0 + 1, y1 - y0 + 1);
            same[i] = i;
            if (x1 < 0) continue;
            ulong hash = 14695981039346656037;
            for (int y = y0; y <= y1; y++)
                foreach (byte b in p.AsSpan((y * width + x0) * 4, parts[i].W * 4)) hash = (hash ^ b) * 1099511628211;
            if (!seen.TryAdd((hash, parts[i].W, parts[i].H), i) && Equal(seen[(hash, parts[i].W, parts[i].H)], i)) same[i] = seen[(hash, parts[i].W, parts[i].H)];
        }
        bool Equal(int a, int b)
        {
            for (int y = 0; y < parts[a].H; y++)
                if (!pictures[a].AsSpan(((parts[a].Y + y) * width + parts[a].X) * 4, parts[a].W * 4)
                    .SequenceEqual(pictures[b].AsSpan(((parts[b].Y + y) * width + parts[b].X) * 4, parts[a].W * 4))) return false;
            return true;
        }

        var order = Enumerable.Range(0, pictures.Length).Where(i => same[i] == i && parts[i].W > 0).OrderByDescending(i => parts[i].H).ThenBy(i => i).ToArray();
        long area = order.Sum(i => (long)parts[i].W * parts[i].H);
        int side = 16;
        while (side < width || (long)side * side < area) side *= 2;
        var at = new (int X, int Y)[pictures.Length];
        int left = 0, top = 0, row = 0;
        foreach (int i in order)
        {
            if (left + parts[i].W > side) (left, top, row) = (0, top + row, 0);
            at[i] = (left, top);
            left += parts[i].W;
            row = Math.Max(row, parts[i].H);
        }
        int bottom = Math.Max(1, top + row);
        if (side > 8192 || bottom > 8192) throw new InvalidDataException("The pictures of the Aseprite file do not fit an image of 8192 pixels.");
        var pixels = new byte[side * bottom * 4];
        foreach (int i in order)
            for (int y = 0; y < parts[i].H; y++)
                pictures[i].AsSpan(((parts[i].Y + y) * width + parts[i].X) * 4, parts[i].W * 4).CopyTo(pixels.AsSpan(((at[i].Y + y) * side + at[i].X) * 4));
        return (new(side, bottom, pixels), [.. Enumerable.Range(0, pictures.Length).Select(i =>
            new SpritePicture(new(at[same[i]].X, at[same[i]].Y, parts[i].W, parts[i].H), parts[i].X, parts[i].Y))]);
    }
}
