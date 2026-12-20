using System.Collections.Concurrent;
using System.Text;

namespace Mantis.Rendering;

/// <summary>
/// One face of a TrueType or OpenType font (TTF, OTF, TTC) or a web font (WOFF, WOFF2). Outlines
/// rasterize on demand, so a large CJK face costs only the glyphs a game draws. Metrics are in font
/// units; divide by <see cref="UnitsPerEm"/> and multiply by the size for logical units.
/// Text shaping covers character mapping and pair kerning. Ligatures, contextual forms and
/// right-to-left scripts are not shaped.
/// </summary>
public sealed class Font
{
    private readonly FontFile _file;
    private readonly int[] _advances;
    private readonly TrueTypeOutlines? _glyf;
    private readonly CffOutlines? _cff;
    private readonly Func<int, int> _cmap;
    private readonly Dictionary<int, int> _cache = [];
    private readonly ConcurrentDictionary<int, GlyphOutline> _outlines = new();
    private readonly FontKerning _kerning;
    private static int _serial;

    /// <summary>Distinguishes faces in glyph caches. Assigned in load order.</summary>
    internal int Serial { get; } = Interlocked.Increment(ref _serial);

    public string Family { get; }
    /// <summary>The subfamily name, such as "Bold Italic".</summary>
    public string Style { get; }
    /// <summary>CSS weight from 100 (thin) to 900 (black). 400 is regular and 700 bold.</summary>
    public int Weight { get; }
    /// <summary>Width class from 1 (ultra-condensed) to 9 (ultra-expanded). 5 is normal.</summary>
    public int Stretch { get; }
    public bool Italic { get; }
    public int UnitsPerEm { get; }
    /// <summary>Distance from the baseline to the top of the line box, in font units, positive up.</summary>
    public int Ascender { get; }
    /// <summary>Distance from the baseline to the bottom of the line box, in font units, usually negative.</summary>
    public int Descender { get; }
    public int LineGap { get; }
    public int GlyphCount { get; }

    /// <summary>Faces in a font file: the count of a collection, otherwise one.</summary>
    public static int CountFaces(byte[] data)
    {
        ArgumentNullException.ThrowIfNull(data);
        return FontFile.Count(data);
    }

    /// <summary>Read a face. Throws InvalidDataException for malformed or unsupported data.</summary>
    public static Font Load(byte[] data, int face = 0)
    {
        ArgumentNullException.ThrowIfNull(data);
        try { return new Font(FontFile.Read(data, face)); }
        catch (Exception e) when (e is IndexOutOfRangeException or OverflowException)
        {
            throw new InvalidDataException("The font data is malformed.", e);
        }
    }

    public static Font Load(Stream stream, int face = 0)
    {
        ArgumentNullException.ThrowIfNull(stream);
        using var buffer = new MemoryStream();
        stream.CopyTo(buffer);
        return Load(buffer.ToArray(), face);
    }

    private Font(FontFile file)
    {
        _file = file;
        var head = file.Require("head");
        UnitsPerEm = head.U16(18);
        if (UnitsPerEm is < 16 or > 16384) throw new InvalidDataException("Invalid unitsPerEm.");
        var maxp = file.Require("maxp");
        GlyphCount = maxp.U16(4);
        var hhea = file.Require("hhea");
        int metrics = hhea.U16(34);
        var hmtx = file.Require("hmtx");
        if (metrics == 0 || metrics > GlyphCount) throw new InvalidDataException("Invalid horizontal metrics count.");
        _advances = new int[GlyphCount];
        for (int i = 0; i < GlyphCount; i++) _advances[i] = hmtx.U16(4 * Math.Min(i, metrics - 1));

        int ascender = hhea.I16(4), descender = hhea.I16(6), gap = hhea.I16(8);
        int weight = 400, stretch = 5;
        bool italic = (head.U16(44) & 2) != 0;
        if (file.Table("OS/2") is { Length: >= 78 } os2)
        {
            weight = Math.Clamp((int)os2.U16(4), 1, 1000);
            stretch = Math.Clamp((int)os2.U16(6), 1, 9);
            int selection = os2.U16(62);
            italic |= (selection & 1) != 0;
            // USE_TYPO_METRICS, or a font with no usable horizontal header metrics.
            if ((selection & 128) != 0 || ascender == 0 && descender == 0)
                (ascender, descender, gap) = (os2.I16(68), os2.I16(70), os2.I16(72));
        }
        (Ascender, Descender, LineGap, Weight, Stretch, Italic) = (ascender, descender, Math.Max(0, gap), weight, stretch, italic);

        (Family, Style) = Names(file);
        _cmap = CharacterMap.Read(file.Require("cmap"));
        if (file.Table("glyf") is { } glyf)
            _glyf = new TrueTypeOutlines(glyf, file.Require("loca"), head.I16(50) != 0, GlyphCount);
        else if (file.Table("CFF ") is { } cff) _cff = new CffOutlines(cff);
        else if (file.Has("CFF2")) throw new InvalidDataException("Variable CFF2 fonts are not supported. Export a static instance.");
        else throw new InvalidDataException("The font has no glyf or CFF outlines.");
        _kerning = new FontKerning(file);
    }

    private static (string Family, string Style) Names(FontFile file)
    {
        if (file.Table("name") is not { } name) return ("", "");
        int count = name.U16(2), strings = name.U16(4);
        string? Find(params int[] ids)
        {
            foreach (int id in ids)
            {
                string? best = null;
                for (int i = 0; i < count; i++)
                {
                    int record = 6 + 12 * i;
                    int platform = name.U16(record), encoding = name.U16(record + 2), language = name.U16(record + 4);
                    if (name.U16(record + 6) != id) continue;
                    var bytes = name.Span(strings + name.U16(record + 10), name.U16(record + 8));
                    if (platform == 3 && encoding is 1 or 10 || platform == 0)
                    {
                        string text = Encoding.BigEndianUnicode.GetString(bytes);
                        if (platform == 3 && language == 0x409) return text;
                        best ??= text;
                    }
                    else if (platform == 1 && encoding == 0) best ??= Encoding.Latin1.GetString(bytes);
                }
                if (best != null) return best;
            }
            return null;
        }
        return (Find(16, 1) ?? "", Find(17, 2) ?? "");
    }

    /// <summary>The glyph for a Unicode scalar value, or 0 (.notdef) when the face lacks it.</summary>
    public int GlyphIndex(int codepoint)
    {
        lock (_cache)
        {
            if (_cache.TryGetValue(codepoint, out int glyph)) return glyph;
            glyph = _cmap(codepoint);
            if ((uint)glyph >= GlyphCount) glyph = 0;
            _cache[codepoint] = glyph;
            return glyph;
        }
    }

    public bool HasGlyph(int codepoint) => GlyphIndex(codepoint) != 0;

    /// <summary>Horizontal advance in font units.</summary>
    public int Advance(int glyph) => (uint)glyph < GlyphCount ? _advances[glyph] : 0;

    /// <summary>Pair kerning from the GPOS 'kern' feature or the legacy kern table, in font units.</summary>
    public int Kerning(int left, int right) => _kerning.Get(left, right);

    internal GlyphOutline Outline(int glyph) => _outlines.GetOrAdd(glyph, g =>
    {
        var outline = new GlyphOutline();
        try
        {
            if (_glyf != null) _glyf.Read(g, outline);
            else _cff!.Read(g, outline);
        }
        catch (Exception e) when (e is not InvalidDataException)
        {
            throw new InvalidDataException($"Glyph {g} of {Family} is malformed.", e);
        }
        outline.Close();
        return outline;
    });

    /// <summary>
    /// Rasterize a glyph to coverage at a size in pixels per em, for text baked into textures or for
    /// tests. Left and Top place the bitmap's top-left corner relative to the pen on the baseline, Y down.
    /// </summary>
    public GlyphBitmap Rasterize(int glyph, float pixelsPerEm)
    {
        if (!float.IsFinite(pixelsPerEm) || pixelsPerEm <= 0 || pixelsPerEm > 2048) throw new ArgumentOutOfRangeException(nameof(pixelsPerEm));
        var outline = Outline(glyph);
        if (outline.IsEmpty) return new(0, 0, 0, 0, []);
        float scale = pixelsPerEm / UnitsPerEm;
        int left = (int)MathF.Floor(outline.MinX * scale), top = (int)MathF.Floor(-outline.MaxY * scale);
        int width = (int)MathF.Ceiling(outline.MaxX * scale) - left, height = (int)MathF.Ceiling(-outline.MinY * scale) - top;
        var lines = GlyphRaster.Flatten(outline, scale, -left, -top);
        return new(width, height, left, top, GlyphRaster.Coverage(lines, width, height));
    }

    /// <summary>Drop cached outlines of glyphs that are already rasterized.</summary>
    internal void ForgetOutline(int glyph) => _outlines.TryRemove(glyph, out _);

    public override string ToString() => $"{Family} {Style} ({Weight}, width {Stretch})";
}

/// <summary>Glyph coverage in [0, 1], row by row from the top. Left and Top offset it from the pen, Y down.</summary>
public sealed record GlyphBitmap(int Width, int Height, int Left, int Top, float[] Coverage);

internal static class CharacterMap
{
    public static Func<int, int> Read(FontBytes cmap)
    {
        int count = cmap.U16(2);
        int best = -1, bestRank = int.MaxValue;
        for (int i = 0; i < count; i++)
        {
            int record = 4 + 8 * i;
            int platform = cmap.U16(record), encoding = cmap.U16(record + 2);
            int offset = (int)cmap.U32(record + 4);
            int format = cmap.U16(offset);
            int rank = (platform, encoding, format) switch
            {
                (3, 10, 12) or (0, 4, 12) or (0, 6, 12) => 0,
                (0, _, 12) => 1,
                (3, 1, 4) or (0, 3, 4) => 2,
                (0, _, 4) => 3,
                (3, 0, 4) => 4,
                (_, _, 6) or (_, _, 0) when platform is 0 or 3 => 5,
                (1, 0, 0) or (1, 0, 6) => 6,
                _ => int.MaxValue
            };
            if (rank < bestRank) (best, bestRank) = (offset, rank);
        }
        if (best < 0) throw new InvalidDataException("The font has no Unicode character map.");
        int formatOf = cmap.U16(best);
        var table = cmap.Slice(best);
        return formatOf switch
        {
            0 => c => c is >= 0 and < 256 ? table.U8(6 + c) : 0,
            4 => Format4(table),
            6 => Format6(table),
            12 => Format12(table),
            _ => throw new InvalidDataException($"Unsupported cmap format {formatOf}.")
        };
    }

    private static Func<int, int> Format4(FontBytes table)
    {
        int segments = table.U16(6) / 2;
        int ends = 14, starts = ends + 2 * segments + 2, deltas = starts + 2 * segments, ranges = deltas + 2 * segments;
        return c =>
        {
            if (c is < 0 or > 0xFFFF) return 0;
            int lo = 0, hi = segments - 1;
            while (lo < hi)
            {
                int mid = (lo + hi) / 2;
                if (table.U16(ends + 2 * mid) < c) lo = mid + 1;
                else hi = mid;
            }
            int start = table.U16(starts + 2 * lo);
            if (c < start || c > table.U16(ends + 2 * lo)) return 0;
            int delta = table.I16(deltas + 2 * lo);
            int range = table.U16(ranges + 2 * lo);
            if (range == 0) return (c + delta) & 0xFFFF;
            int at = ranges + 2 * lo + range + 2 * (c - start);
            int glyph = table.U16(at);
            return glyph == 0 ? 0 : (glyph + delta) & 0xFFFF;
        };
    }

    private static Func<int, int> Format6(FontBytes table)
    {
        int first = table.U16(6), count = table.U16(8);
        return c => c >= first && c < first + count ? table.U16(10 + 2 * (c - first)) : 0;
    }

    private static Func<int, int> Format12(FontBytes table)
    {
        int groups = (int)table.U32(12);
        return c =>
        {
            int lo = 0, hi = groups - 1;
            while (lo <= hi)
            {
                int mid = (lo + hi) / 2;
                int at = 16 + 12 * mid;
                uint start = table.U32(at), end = table.U32(at + 4);
                if ((uint)c < start) hi = mid - 1;
                else if ((uint)c > end) lo = mid + 1;
                else return (int)(table.U32(at + 8) + ((uint)c - start));
            }
            return 0;
        };
    }
}

/// <summary>Pair adjustments from GPOS lookups of the 'kern' feature, falling back to a format 0 kern table.</summary>
internal sealed class FontKerning
{
    private readonly List<FontBytes> _subtables = [];
    private readonly Dictionary<(int, int), short> _pairs = [];
    private readonly Dictionary<(int, int), short> _cache = [];

    public FontKerning(FontFile file)
    {
        if (file.Table("GPOS") is { } gpos)
        {
            try { CollectGpos(gpos); }
            catch (InvalidDataException) { _subtables.Clear(); }
        }
        if (_subtables.Count == 0 && file.Table("kern") is { } kern) ReadKern(kern);
    }

    private void CollectGpos(FontBytes gpos)
    {
        var features = gpos.Slice(gpos.U16(6));
        var lookups = gpos.Slice(gpos.U16(8));
        var indices = new SortedSet<int>();
        int featureCount = features.U16(0);
        for (int i = 0; i < featureCount; i++)
        {
            if (FontFile.Tag(features, 2 + 6 * i) != "kern") continue;
            var feature = features.Slice(features.U16(2 + 6 * i + 4));
            int count = feature.U16(2);
            for (int j = 0; j < count; j++) indices.Add(feature.U16(4 + 2 * j));
        }
        int lookupCount = lookups.U16(0);
        foreach (int index in indices)
        {
            if (index >= lookupCount) continue;
            var lookup = lookups.Slice(lookups.U16(2 + 2 * index));
            int type = lookup.U16(0), subtables = lookup.U16(4);
            for (int s = 0; s < subtables; s++)
            {
                var subtable = lookup.Slice(lookup.U16(6 + 2 * s));
                int kind = type;
                if (type == 9)
                {
                    kind = subtable.U16(2);
                    subtable = subtable.Slice((int)subtable.U32(4));
                }
                if (kind == 2) _subtables.Add(subtable);
            }
        }
    }

    private void ReadKern(FontBytes kern)
    {
        if (kern.U16(0) != 0) return;
        int tables = kern.U16(2), at = 4;
        for (int t = 0; t < tables; t++)
        {
            int length = kern.U16(at + 2), coverage = kern.U16(at + 4);
            // Format 0, horizontal, not cross-stream or minimum.
            if (coverage >> 8 == 0 && (coverage & 7) == 1)
            {
                int pairs = kern.U16(at + 6);
                for (int p = 0; p < pairs; p++)
                {
                    int record = at + 14 + 6 * p;
                    _pairs.TryAdd((kern.U16(record), kern.U16(record + 2)), kern.I16(record + 4));
                }
            }
            at += length;
        }
    }

    public int Get(int left, int right)
    {
        if (_subtables.Count == 0) return _pairs.TryGetValue((left, right), out var legacy) ? legacy : 0;
        lock (_cache)
        {
            if (_cache.TryGetValue((left, right), out var cached)) return cached;
            short value = 0;
            try
            {
                foreach (var subtable in _subtables)
                    if (Pair(subtable, left, right) is { } found) { value = found; break; }
            }
            catch (InvalidDataException) { }
            _cache[(left, right)] = value;
            return value;
        }
    }

    private static int ValueSize(int format) => 2 * System.Numerics.BitOperations.PopCount((uint)format & 0xFF);

    // The XAdvance of the first glyph's value record, when the format has one.
    private static short? Advance(FontBytes table, int at, int format)
    {
        if ((format & 4) == 0) return 0;
        int offset = 2 * System.Numerics.BitOperations.PopCount((uint)format & 3);
        return table.I16(at + offset);
    }

    private static short? Pair(FontBytes table, int left, int right)
    {
        int format = table.U16(0);
        int coverage = Coverage(table.Slice(table.U16(2)), left);
        if (coverage < 0) return null;
        int format1 = table.U16(4), format2 = table.U16(6);
        int size1 = ValueSize(format1), size2 = ValueSize(format2);
        if (format == 1)
        {
            if (coverage >= table.U16(8)) return null;
            var set = table.Slice(table.U16(10 + 2 * coverage));
            int count = set.U16(0), record = 2 + size1 + size2;
            int lo = 0, hi = count - 1;
            while (lo <= hi)
            {
                int mid = (lo + hi) / 2;
                int glyph = set.U16(2 + record * mid);
                if (glyph < right) lo = mid + 1;
                else if (glyph > right) hi = mid - 1;
                else return Advance(set, 2 + record * mid + 2, format1);
            }
            return null;
        }
        if (format == 2)
        {
            int class1 = ClassOf(table.Slice(table.U16(8)), left);
            int class2 = ClassOf(table.Slice(table.U16(10)), right);
            int count1 = table.U16(12), count2 = table.U16(14);
            if (class1 >= count1 || class2 >= count2) return null;
            int at = 16 + (class1 * count2 + class2) * (size1 + size2);
            var value = Advance(table, at, format1);
            return value == 0 ? null : value;
        }
        return null;
    }

    private static int Coverage(FontBytes table, int glyph)
    {
        int format = table.U16(0), count = table.U16(2);
        int lo = 0, hi = count - 1;
        while (lo <= hi)
        {
            int mid = (lo + hi) / 2;
            if (format == 1)
            {
                int value = table.U16(4 + 2 * mid);
                if (value < glyph) lo = mid + 1;
                else if (value > glyph) hi = mid - 1;
                else return mid;
            }
            else
            {
                int at = 4 + 6 * mid;
                int start = table.U16(at), end = table.U16(at + 2);
                if (end < glyph) lo = mid + 1;
                else if (start > glyph) hi = mid - 1;
                else return table.U16(at + 4) + glyph - start;
            }
        }
        return -1;
    }

    private static int ClassOf(FontBytes table, int glyph)
    {
        int format = table.U16(0);
        if (format == 1)
        {
            int start = table.U16(2), count = table.U16(4);
            return glyph >= start && glyph < start + count ? table.U16(6 + 2 * (glyph - start)) : 0;
        }
        int ranges = table.U16(2), lo = 0, hi = ranges - 1;
        while (lo <= hi)
        {
            int mid = (lo + hi) / 2, at = 4 + 6 * mid;
            if (table.U16(at + 2) < glyph) lo = mid + 1;
            else if (table.U16(at) > glyph) hi = mid - 1;
            else return table.U16(at + 4);
        }
        return 0;
    }
}
