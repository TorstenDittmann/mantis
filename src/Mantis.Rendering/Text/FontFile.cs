using System.Buffers.Binary;
using System.IO.Compression;
using System.Text;

namespace Mantis.Rendering;

/// <summary>Big-endian reads with bounds checks that report malformed fonts as InvalidDataException.</summary>
internal readonly struct FontBytes(byte[] data, int start = 0, int length = -1)
{
    public readonly byte[] Data = data;
    public readonly int Start = start;
    public readonly int Length = length < 0 ? data.Length - start : length;

    private int At(int offset, int size)
    {
        if (offset < 0 || size < 0 || offset > Length - size) throw new InvalidDataException("Font data is truncated.");
        return Start + offset;
    }

    public byte U8(int offset) => Data[At(offset, 1)];
    public sbyte I8(int offset) => (sbyte)Data[At(offset, 1)];
    public ushort U16(int offset) => BinaryPrimitives.ReadUInt16BigEndian(Data.AsSpan(At(offset, 2)));
    public short I16(int offset) => BinaryPrimitives.ReadInt16BigEndian(Data.AsSpan(At(offset, 2)));
    public uint U32(int offset) => BinaryPrimitives.ReadUInt32BigEndian(Data.AsSpan(At(offset, 4)));
    public int I32(int offset) => BinaryPrimitives.ReadInt32BigEndian(Data.AsSpan(At(offset, 4)));
    public ReadOnlySpan<byte> Span(int offset, int size) => Data.AsSpan(At(offset, size), size);
    public FontBytes Slice(int offset, int size = -1)
    {
        if (size < 0) size = Length - offset;
        At(offset, size);
        return new(Data, Start + offset, size);
    }
    public bool IsEmpty => Length == 0;
}

/// <summary>
/// The tables of one face from a TrueType or CFF file, a collection, WOFF or WOFF2. WOFF2 glyph and
/// metric transforms are reversed, so the outline readers see ordinary sfnt tables.
/// </summary>
internal sealed class FontFile
{
    private readonly Dictionary<string, FontBytes> _tables = new(StringComparer.Ordinal);

    public FontBytes? Table(string tag) => _tables.TryGetValue(tag, out var table) ? table : null;
    public FontBytes Require(string tag) =>
        _tables.TryGetValue(tag, out var table) ? table : throw new InvalidDataException($"The font has no '{tag.Trim()}' table.");
    public bool Has(string tag) => _tables.ContainsKey(tag);

    /// <summary>Fonts in a file: one, or the count of a collection.</summary>
    public static int Count(byte[] data)
    {
        if (data.Length < 12) throw new InvalidDataException("Font data is truncated.");
        var bytes = new FontBytes(data);
        return Tag(bytes, 0) == "ttcf" ? (int)bytes.U32(8) : 1;
    }

    public static FontFile Read(byte[] data, int index)
    {
        if (data.Length < 12) throw new InvalidDataException("Font data is truncated.");
        var bytes = new FontBytes(data);
        var file = new FontFile();
        switch (Tag(bytes, 0))
        {
            case "wOF2": file.ReadWoff2(bytes); break;
            case "wOFF": file.ReadWoff(bytes); break;
            case "ttcf":
            {
                int count = (int)bytes.U32(8);
                if ((uint)index >= count) throw new ArgumentOutOfRangeException("face", $"The collection holds {count} fonts.");
                file.ReadDirectory(bytes, (int)bytes.U32(12 + 4 * index));
                break;
            }
            case "\0\u0001\0\0" or "OTTO" or "true":
                file.ReadDirectory(bytes, 0);
                break;
            default: throw new InvalidDataException("Expected a TrueType, OpenType, WOFF or WOFF2 font.");
        }
        if (index != 0 && Tag(bytes, 0) != "ttcf") throw new ArgumentOutOfRangeException("face", "The file holds one font.");
        return file;
    }

    internal static string Tag(FontBytes bytes, int offset) => Encoding.Latin1.GetString(bytes.Span(offset, 4));

    private void ReadDirectory(FontBytes bytes, int offset)
    {
        int count = bytes.U16(offset + 4);
        for (int i = 0; i < count; i++)
        {
            int record = offset + 12 + 16 * i;
            string tag = Tag(bytes, record);
            int start = (int)bytes.U32(record + 8), length = (int)bytes.U32(record + 12);
            if (start < 0 || length < 0) throw new InvalidDataException("Font data is truncated.");
            _tables[tag] = bytes.Slice(start, length);
        }
    }

    private void ReadWoff(FontBytes bytes)
    {
        int count = bytes.U16(12);
        for (int i = 0; i < count; i++)
        {
            int record = 44 + 20 * i;
            string tag = Tag(bytes, record);
            int start = (int)bytes.U32(record + 4), compressed = (int)bytes.U32(record + 8), original = (int)bytes.U32(record + 12);
            var source = bytes.Slice(start, compressed);
            if (compressed == original)
            {
                _tables[tag] = source;
                continue;
            }
            // Deflate shrinks data by a factor of 1,032 at most, so a larger claim is damage and not worth the memory.
            if (compressed > original || original > compressed * 1032L) throw new InvalidDataException("Invalid WOFF table length.");
            using var input = new MemoryStream(source.Data, source.Start, source.Length, false);
            using var zlib = new ZLibStream(input, CompressionMode.Decompress);
            var table = new byte[original];
            try { zlib.ReadExactly(table); }
            catch (IOException e) { throw new InvalidDataException("The WOFF table data is damaged.", e); }
            _tables[tag] = new FontBytes(table);
        }
    }

    private static readonly string[] KnownTags =
    [
        "cmap", "head", "hhea", "hmtx", "maxp", "name", "OS/2", "post", "cvt ", "fpgm", "glyf", "loca", "prep", "CFF ",
        "VORG", "EBDT", "EBLC", "gasp", "hdmx", "kern", "LTSH", "PCLT", "VDMX", "vhea", "vmtx", "BASE", "GDEF", "GPOS",
        "GSUB", "EBSC", "JSTF", "MATH", "CBDT", "CBLC", "COLR", "CPAL", "SVG ", "sbix", "acnt", "avar", "bdat", "bloc",
        "bsln", "cvar", "fdsc", "feat", "fmtx", "fvar", "gvar", "hsty", "just", "lcar", "mort", "morx", "opbd", "prop",
        "trak", "Zapf", "Silf", "Glat", "Gloc", "Feat", "Sill"
    ];

    private static int Base128(FontBytes bytes, ref int offset)
    {
        uint value = 0;
        for (int i = 0; i < 5; i++)
        {
            byte b = bytes.U8(offset++);
            if (i == 0 && b == 0x80) throw new InvalidDataException("Invalid WOFF2 number.");
            if ((value & 0xFE000000) != 0) throw new InvalidDataException("Invalid WOFF2 number.");
            value = value << 7 | (uint)(b & 0x7F);
            if ((b & 0x80) == 0) return value > int.MaxValue ? throw new InvalidDataException("Invalid WOFF2 number.") : (int)value;
        }
        throw new InvalidDataException("Invalid WOFF2 number.");
    }

    private void ReadWoff2(FontBytes bytes)
    {
        if (Tag(bytes, 4) == "ttcf") throw new InvalidDataException("WOFF2 collections are not supported. Convert the face to its own file.");
        int count = bytes.U16(12);
        int compressedSize = (int)bytes.U32(20);
        int offset = 48;
        var entries = new (string Tag, int Version, int Original, int Stored)[count];
        long total = 0;
        for (int i = 0; i < count; i++)
        {
            byte flags = bytes.U8(offset++);
            int known = flags & 63;
            string tag;
            if (known == 63)
            {
                tag = Tag(bytes, offset);
                offset += 4;
            }
            else tag = known < KnownTags.Length ? KnownTags[known] : throw new InvalidDataException("Invalid WOFF2 table tag.");
            int version = flags >> 6;
            int original = Base128(bytes, ref offset);
            bool transformed = tag is "glyf" or "loca" ? version == 0 : version != 0;
            int stored = transformed ? Base128(bytes, ref offset) : original;
            entries[i] = (tag, version, original, stored);
            total += stored;
        }
        if (total > 256 << 20) throw new InvalidDataException("The WOFF2 font is too large.");
        var data = Brotli.Decode(bytes.Span(offset, compressedSize), (int)total);
        if (data.Length != total) throw new InvalidDataException("The WOFF2 table data has the wrong length.");
        var raw = new Dictionary<string, (FontBytes Data, int Version, bool Transformed)>(StringComparer.Ordinal);
        int position = 0;
        foreach (var (tag, version, original, stored) in entries)
        {
            bool transformed = tag is "glyf" or "loca" ? version == 0 : version != 0;
            raw[tag] = (new FontBytes(data, position, stored), version, transformed);
            position += stored;
        }
        foreach (var (tag, entry) in raw)
            if (!entry.Transformed) _tables[tag] = entry.Data;

        int[]? xMin = null;
        if (raw.TryGetValue("glyf", out var glyf) && glyf.Transformed)
        {
            if (!raw.ContainsKey("loca")) throw new InvalidDataException("The WOFF2 font has glyf without loca.");
            var (glyphs, loca, minimums) = Woff2Glyphs.Rebuild(glyf.Data);
            _tables["glyf"] = new FontBytes(glyphs);
            _tables["loca"] = new FontBytes(loca);
            xMin = minimums;
            // The rebuilt loca uses 32-bit offsets.
            var head = Require("head");
            var patched = head.Span(0, head.Length).ToArray();
            BinaryPrimitives.WriteInt16BigEndian(patched.AsSpan(50), 1);
            _tables["head"] = new FontBytes(patched);
        }
        if (raw.TryGetValue("hmtx", out var hmtx) && hmtx.Transformed)
        {
            if (hmtx.Version != 1 || xMin == null) throw new InvalidDataException("Unsupported WOFF2 hmtx transform.");
            _tables["hmtx"] = new FontBytes(Woff2Glyphs.RebuildMetrics(hmtx.Data, Require("hhea").U16(34), xMin));
        }
        foreach (var (tag, entry) in raw)
            if (entry.Transformed && tag is not ("glyf" or "loca" or "hmtx"))
                throw new InvalidDataException($"Unsupported WOFF2 transform of '{tag}'.");
    }
}

/// <summary>Reverses the WOFF2 glyf, loca and hmtx transforms (W3C WOFF2, section 5).</summary>
internal static class Woff2Glyphs
{
    private static int Read255(FontBytes bytes, ref int offset)
    {
        int code = bytes.U8(offset++);
        switch (code)
        {
            case 253:
                offset += 2;
                return bytes.U16(offset - 2);
            case 255: return 253 + bytes.U8(offset++);
            case 254: return 506 + bytes.U8(offset++);
            default: return code;
        }
    }

    public static (byte[] Glyf, byte[] Loca, int[] XMin) Rebuild(FontBytes table)
    {
        int glyphs = table.U16(4);
        int at = 36;
        FontBytes Stream(int size) { var s = table.Slice(at, size); at += size; return s; }
        var contours = Stream((int)table.U32(8));
        var points = Stream((int)table.U32(12));
        var flags = Stream((int)table.U32(16));
        var data = Stream((int)table.U32(20));
        var composite = Stream((int)table.U32(24));
        var boxes = Stream((int)table.U32(28));
        var instructions = Stream((int)table.U32(32));
        int bitmapSize = 4 * ((glyphs + 31) / 32);
        int contourAt = 0, pointAt = 0, flagAt = 0, dataAt = 0, compositeAt = 0, boxAt = bitmapSize, instructionAt = 0;

        using var output = new MemoryStream();
        var loca = new byte[4 * (glyphs + 1)];
        var xMin = new int[glyphs];
        var ends = new List<int>();
        var coordinates = new List<(int X, int Y, bool On)>();
        var word = new byte[2];
        void Write16(int value) { BinaryPrimitives.WriteInt16BigEndian(word, (short)value); output.Write(word); }

        for (int glyph = 0; glyph < glyphs; glyph++)
        {
            BinaryPrimitives.WriteUInt32BigEndian(loca.AsSpan(4 * glyph), (uint)output.Length);
            int count = contours.I16(contourAt);
            contourAt += 2;
            bool explicitBox = (boxes.U8(glyph >> 3) & (0x80 >> (glyph & 7))) != 0;
            if (count == 0)
            {
                if (explicitBox) throw new InvalidDataException("An empty WOFF2 glyph has a bounding box.");
                continue;
            }
            (int X0, int Y0, int X1, int Y1) box = default;
            if (explicitBox)
            {
                box = (boxes.I16(boxAt), boxes.I16(boxAt + 2), boxes.I16(boxAt + 4), boxes.I16(boxAt + 6));
                boxAt += 8;
            }
            if (count < 0)
            {
                if (!explicitBox) throw new InvalidDataException("A WOFF2 composite glyph needs a bounding box.");
                int start = compositeAt;
                bool more = true, hasInstructions = false;
                while (more)
                {
                    int componentFlags = composite.U16(compositeAt);
                    compositeAt += 4 + ((componentFlags & 1) != 0 ? 4 : 2);
                    if ((componentFlags & 8) != 0) compositeAt += 2;
                    else if ((componentFlags & 0x40) != 0) compositeAt += 4;
                    else if ((componentFlags & 0x80) != 0) compositeAt += 8;
                    more = (componentFlags & 0x20) != 0;
                    hasInstructions |= (componentFlags & 0x100) != 0;
                }
                Write16(-1);
                Write16(box.X0); Write16(box.Y0); Write16(box.X1); Write16(box.Y1);
                output.Write(composite.Span(start, compositeAt - start));
                if (hasInstructions)
                {
                    int length = Read255(data, ref dataAt);
                    Write16(length);
                    output.Write(instructions.Span(instructionAt, length));
                    instructionAt += length;
                }
                xMin[glyph] = box.X0;
            }
            else
            {
                ends.Clear();
                coordinates.Clear();
                int total = 0;
                for (int c = 0; c < count; c++)
                {
                    total += Read255(points, ref pointAt);
                    ends.Add(total - 1);
                }
                int x = 0, y = 0;
                for (int p = 0; p < total; p++)
                {
                    int flag = flags.U8(flagAt++);
                    bool on = flag >> 7 == 0;
                    flag &= 0x7F;
                    int dx, dy;
                    static int Sign(int f, int value) => (f & 1) != 0 ? value : -value;
                    if (flag < 10)
                    {
                        dx = 0;
                        dy = Sign(flag, ((flag & 14) << 7) + data.U8(dataAt));
                        dataAt += 1;
                    }
                    else if (flag < 20)
                    {
                        dx = Sign(flag, (((flag - 10) & 14) << 7) + data.U8(dataAt));
                        dy = 0;
                        dataAt += 1;
                    }
                    else if (flag < 84)
                    {
                        int b0 = flag - 20, b1 = data.U8(dataAt);
                        dx = Sign(flag, 1 + (b0 & 0x30) + (b1 >> 4));
                        dy = Sign(flag >> 1, 1 + ((b0 & 0x0C) << 2) + (b1 & 0x0F));
                        dataAt += 1;
                    }
                    else if (flag < 120)
                    {
                        int b0 = flag - 84;
                        dx = Sign(flag, 1 + ((b0 / 12) << 8) + data.U8(dataAt));
                        dy = Sign(flag >> 1, 1 + (((b0 % 12) >> 2) << 8) + data.U8(dataAt + 1));
                        dataAt += 2;
                    }
                    else if (flag < 124)
                    {
                        int b2 = data.U8(dataAt + 1);
                        dx = Sign(flag, (data.U8(dataAt) << 4) + (b2 >> 4));
                        dy = Sign(flag >> 1, ((b2 & 0x0F) << 8) + data.U8(dataAt + 2));
                        dataAt += 3;
                    }
                    else
                    {
                        dx = Sign(flag, (data.U8(dataAt) << 8) + data.U8(dataAt + 1));
                        dy = Sign(flag >> 1, (data.U8(dataAt + 2) << 8) + data.U8(dataAt + 3));
                        dataAt += 4;
                    }
                    x += dx;
                    y += dy;
                    coordinates.Add((x, y, on));
                }
                if (!explicitBox && total > 0)
                {
                    box = (int.MaxValue, int.MaxValue, int.MinValue, int.MinValue);
                    foreach (var (px, py, _) in coordinates)
                        box = (Math.Min(box.X0, px), Math.Min(box.Y0, py), Math.Max(box.X1, px), Math.Max(box.Y1, py));
                }
                int instructionLength = Read255(data, ref dataAt);
                Write16(count);
                Write16(box.X0); Write16(box.Y0); Write16(box.X1); Write16(box.Y1);
                foreach (var end in ends) Write16(end);
                Write16(instructionLength);
                output.Write(instructions.Span(instructionAt, instructionLength));
                instructionAt += instructionLength;
                // Every coordinate as a signed 16-bit delta keeps the encoding simple.
                foreach (var (_, _, on) in coordinates) output.WriteByte(on ? (byte)1 : (byte)0);
                int previous = 0;
                foreach (var (px, _, _) in coordinates) { Write16(px - previous); previous = px; }
                previous = 0;
                foreach (var (_, py, _) in coordinates) { Write16(py - previous); previous = py; }
                xMin[glyph] = box.X0;
            }
            // Keep each glyph on a four-byte boundary.
            while (output.Length % 4 != 0) output.WriteByte(0);
        }
        BinaryPrimitives.WriteUInt32BigEndian(loca.AsSpan(4 * glyphs), (uint)output.Length);
        return (output.ToArray(), loca, xMin);
    }

    public static byte[] RebuildMetrics(FontBytes table, int metrics, int[] xMin)
    {
        int glyphs = xMin.Length;
        int flags = table.U8(0);
        bool lsb = (flags & 1) == 0, monoLsb = (flags & 2) == 0;
        var result = new byte[4 * metrics + 2 * (glyphs - metrics)];
        int at = 1;
        var advances = new int[metrics];
        for (int i = 0; i < metrics; i++, at += 2) advances[i] = table.U16(at);
        for (int i = 0; i < metrics; i++)
        {
            int bearing = lsb ? table.I16(at) : xMin[i];
            if (lsb) at += 2;
            BinaryPrimitives.WriteUInt16BigEndian(result.AsSpan(4 * i), (ushort)advances[i]);
            BinaryPrimitives.WriteInt16BigEndian(result.AsSpan(4 * i + 2), (short)bearing);
        }
        for (int i = metrics; i < glyphs; i++)
        {
            int bearing = monoLsb ? table.I16(at) : xMin[i];
            if (monoLsb) at += 2;
            BinaryPrimitives.WriteInt16BigEndian(result.AsSpan(4 * metrics + 2 * (i - metrics)), (short)bearing);
        }
        return result;
    }
}
