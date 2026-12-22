namespace Mantis.Rendering;

/// <summary>Faces of one family in several weights, widths and slopes. Matching follows CSS font matching.</summary>
public sealed class FontFamily
{
    private readonly Font[] _faces;
    public IReadOnlyList<Font> Faces => _faces;
    public string Name => _faces[0].Family;

    public FontFamily(params Font[] faces)
    {
        ArgumentNullException.ThrowIfNull(faces);
        if (faces.Length == 0) throw new ArgumentException("A family needs at least one face.", nameof(faces));
        foreach (var face in faces) ArgumentNullException.ThrowIfNull(face);
        _faces = (Font[])faces.Clone();
    }

    private sealed record Matched(int Weight, int Stretch, bool Italic, Font Face);
    // Every character of a layout asks for the same face.
    private volatile Matched? _matched;

    /// <summary>The face closest to the request: width first, then slope, then weight (CSS Fonts 4, 5.2).</summary>
    public Font Match(int weight = 400, int stretch = 5, bool italic = false)
    {
        if (_matched is { } last && last.Weight == weight && last.Stretch == stretch && last.Italic == italic) return last.Face;
        var face = Find(weight, stretch, italic);
        _matched = new(weight, stretch, italic, face);
        return face;
    }

    private Font Find(int weight, int stretch, bool italic)
    {
        // Width: exact, else narrower for normal and condensed requests, wider for expanded ones.
        var widths = _faces.Select(f => f.Stretch).Distinct().ToArray();
        int width = stretch;
        if (!widths.Contains(stretch))
        {
            var narrower = widths.Where(w => w < stretch).ToArray();
            var wider = widths.Where(w => w > stretch).ToArray();
            width = stretch <= 5
                ? narrower.Length > 0 ? narrower.Max() : wider.Min()
                : wider.Length > 0 ? wider.Min() : narrower.Max();
        }
        IEnumerable<Font> candidates = _faces.Where(f => f.Stretch == width).ToArray();
        if (candidates.Any(f => f.Italic == italic)) candidates = candidates.Where(f => f.Italic == italic).ToArray();
        return candidates.MinBy(f => WeightDistance(weight, f.Weight))!;
    }

    // Lower ranks first. Exact, then the CSS search order for the requested weight.
    private static int WeightDistance(int desired, int actual)
    {
        if (actual == desired) return 0;
        if (desired is >= 400 and <= 500)
        {
            if (actual > desired && actual <= 500) return actual - desired;
            if (actual < desired) return 1000 + desired - actual;
            return 2000 + actual - desired;
        }
        if (desired < 400) return actual < desired ? desired - actual : 1000 + actual - desired;
        return actual > desired ? actual - desired : 1000 + desired - actual;
    }
}

/// <summary>
/// An ordered fallback chain of families. Each character takes the first family whose matched face
/// has a glyph for it, so a Latin face can fall back to a Cyrillic, CJK or Georgian face per glyph.
/// </summary>
public sealed class Typeface
{
    private readonly FontFamily[] _families;
    public IReadOnlyList<FontFamily> Families => _families;

    public Typeface(params FontFamily[] families)
    {
        ArgumentNullException.ThrowIfNull(families);
        if (families.Length == 0) throw new ArgumentException("A typeface needs at least one family.", nameof(families));
        foreach (var family in families) ArgumentNullException.ThrowIfNull(family);
        _families = (FontFamily[])families.Clone();
    }

    /// <summary>One family per face, in fallback order.</summary>
    public Typeface(params Font[] faces) : this(faces.Select(f => new FontFamily(f)).ToArray()) { }

    /// <summary>The face that draws a character, and its glyph. Falls back to the first face's .notdef box.</summary>
    public (Font Font, int Glyph) Resolve(int codepoint, int weight = 400, int stretch = 5, bool italic = false)
    {
        Font? first = null;
        foreach (var family in _families)
        {
            var face = family.Match(weight, stretch, italic);
            first ??= face;
            int glyph = face.GlyphIndex(codepoint);
            if (glyph != 0) return (face, glyph);
        }
        return (first!, 0);
    }

    public Font Primary(int weight = 400, int stretch = 5, bool italic = false) => _families[0].Match(weight, stretch, italic);
}
