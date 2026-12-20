namespace Mantis.Rendering;

/// <summary>Closed contours of one glyph in font units, Y up. Quadratic and cubic segments stay curves.</summary>
internal sealed class GlyphOutline
{
    public const byte Move = 0, Line = 1, Quad = 2, Cubic = 3;
    public readonly List<byte> Verbs = [];
    public readonly List<float> Points = [];
    public float MinX = float.MaxValue, MinY = float.MaxValue, MaxX = float.MinValue, MaxY = float.MinValue;
    private float _x, _y, _startX, _startY;
    private bool _open;

    public bool IsEmpty => Verbs.Count == 0;

    private void Add(float x, float y)
    {
        Points.Add(x);
        Points.Add(y);
        MinX = MathF.Min(MinX, x); MaxX = MathF.Max(MaxX, x);
        MinY = MathF.Min(MinY, y); MaxY = MathF.Max(MaxY, y);
    }

    public void MoveTo(float x, float y)
    {
        Close();
        Verbs.Add(Move);
        Add(x, y);
        (_x, _y, _startX, _startY, _open) = (x, y, x, y, true);
    }

    public void LineTo(float x, float y)
    {
        if (!_open) MoveTo(_x, _y);
        Verbs.Add(Line);
        Add(x, y);
        (_x, _y) = (x, y);
    }

    public void QuadTo(float cx, float cy, float x, float y)
    {
        if (!_open) MoveTo(_x, _y);
        Verbs.Add(Quad);
        Add(cx, cy);
        Add(x, y);
        (_x, _y) = (x, y);
    }

    public void CubicTo(float ax, float ay, float bx, float by, float x, float y)
    {
        if (!_open) MoveTo(_x, _y);
        Verbs.Add(Cubic);
        Add(ax, ay);
        Add(bx, by);
        Add(x, y);
        (_x, _y) = (x, y);
    }

    /// <summary>Close the current contour back to its start.</summary>
    public void Close()
    {
        if (!_open) return;
        if (_x != _startX || _y != _startY) LineTo(_startX, _startY);
        _open = false;
    }
}

/// <summary>Reads quadratic outlines from glyf and loca, including transformed composite glyphs.</summary>
internal sealed class TrueTypeOutlines(FontBytes glyf, FontBytes loca, bool longOffsets, int glyphs)
{
    private (int Start, int End) Range(int glyph)
    {
        if ((uint)glyph >= glyphs) return (0, 0);
        int start = longOffsets ? (int)loca.U32(4 * glyph) : loca.U16(2 * glyph) * 2;
        int end = longOffsets ? (int)loca.U32(4 * glyph + 4) : loca.U16(2 * glyph + 2) * 2;
        if (end < start || end > glyf.Length) throw new InvalidDataException("Invalid loca entry.");
        return (start, end);
    }

    public void Read(int glyph, GlyphOutline outline) => Read(glyph, outline, System.Numerics.Matrix3x2.Identity, 0);

    private void Read(int glyph, GlyphOutline outline, System.Numerics.Matrix3x2 transform, int depth)
    {
        if (depth > 8) throw new InvalidDataException("Composite glyphs nest too deeply.");
        var (start, end) = Range(glyph);
        if (end == start) return;
        var data = glyf.Slice(start, end - start);
        int contours = data.I16(0);
        if (contours >= 0) Simple(data, contours, outline, transform);
        else Composite(data, outline, transform, depth);
    }

    private static void Simple(FontBytes data, int contours, GlyphOutline outline, System.Numerics.Matrix3x2 transform)
    {
        if (contours == 0) return;
        var ends = new int[contours];
        for (int i = 0; i < contours; i++) ends[i] = data.U16(10 + 2 * i);
        int count = ends[^1] + 1;
        int at = 10 + 2 * contours;
        at += 2 + data.U16(at);
        var flags = new byte[count];
        for (int i = 0; i < count;)
        {
            byte flag = data.U8(at++);
            flags[i++] = flag;
            if ((flag & 8) != 0)
            {
                int repeat = data.U8(at++);
                for (int r = 0; r < repeat && i < count; r++) flags[i++] = flag;
            }
        }
        var xs = new int[count];
        var ys = new int[count];
        int value = 0;
        for (int i = 0; i < count; i++)
        {
            byte flag = flags[i];
            if ((flag & 2) != 0) { int d = data.U8(at++); value += (flag & 16) != 0 ? d : -d; }
            else if ((flag & 16) == 0) { value += data.I16(at); at += 2; }
            xs[i] = value;
        }
        value = 0;
        for (int i = 0; i < count; i++)
        {
            byte flag = flags[i];
            if ((flag & 4) != 0) { int d = data.U8(at++); value += (flag & 32) != 0 ? d : -d; }
            else if ((flag & 32) == 0) { value += data.I16(at); at += 2; }
            ys[i] = value;
        }
        int first = 0;
        foreach (int last in ends)
        {
            if (last < first || last >= count) throw new InvalidDataException("Invalid glyph contour.");
            Contour(xs, ys, flags, first, last, outline, transform);
            first = last + 1;
        }
    }

    // Quadratic contours imply an on-curve point midway between consecutive off-curve points.
    private static void Contour(int[] xs, int[] ys, byte[] flags, int first, int last, GlyphOutline outline,
        System.Numerics.Matrix3x2 transform)
    {
        int n = last - first + 1;
        if (n < 2) return;
        System.Numerics.Vector2 P(int i) => System.Numerics.Vector2.Transform(new(xs[first + i], ys[first + i]), transform);
        bool On(int i) => (flags[first + i] & 1) != 0;
        int startIndex = -1;
        for (int i = 0; i < n; i++)
            if (On(i)) { startIndex = i; break; }
        System.Numerics.Vector2 start;
        if (startIndex < 0)
        {
            start = (P(0) + P(1)) * .5f;
            startIndex = 0;
            outline.MoveTo(start.X, start.Y);
            // Every point is off the curve. Begin between the first two and walk from the second.
            System.Numerics.Vector2? control = null;
            for (int k = 1; k <= n; k++)
            {
                var p = P(k % n);
                if (control is { } c)
                {
                    var mid = (c + p) * .5f;
                    outline.QuadTo(c.X, c.Y, mid.X, mid.Y);
                }
                control = p;
            }
            var lastControl = control!.Value;
            outline.QuadTo(lastControl.X, lastControl.Y, start.X, start.Y);
            outline.Close();
            return;
        }
        start = P(startIndex);
        outline.MoveTo(start.X, start.Y);
        System.Numerics.Vector2? pending = null;
        for (int k = 1; k <= n; k++)
        {
            int i = (startIndex + k) % n;
            var p = P(i);
            if (On(i))
            {
                if (pending is { } c) outline.QuadTo(c.X, c.Y, p.X, p.Y);
                else outline.LineTo(p.X, p.Y);
                pending = null;
            }
            else
            {
                if (pending is { } c)
                {
                    var mid = (c + p) * .5f;
                    outline.QuadTo(c.X, c.Y, mid.X, mid.Y);
                }
                pending = p;
            }
        }
        outline.Close();
    }

    private void Composite(FontBytes data, GlyphOutline outline, System.Numerics.Matrix3x2 parent, int depth)
    {
        int at = 10;
        while (true)
        {
            int flags = data.U16(at);
            int component = data.U16(at + 2);
            at += 4;
            float dx, dy;
            if ((flags & 1) != 0)
            {
                dx = (flags & 2) != 0 ? data.I16(at) : 0;
                dy = (flags & 2) != 0 ? data.I16(at + 2) : 0;
                at += 4;
            }
            else
            {
                dx = (flags & 2) != 0 ? data.I8(at) : 0;
                dy = (flags & 2) != 0 ? data.I8(at + 1) : 0;
                at += 2;
            }
            float a = 1, b = 0, c = 0, d = 1;
            static float F2Dot14(short v) => v / 16384f;
            if ((flags & 8) != 0) { a = d = F2Dot14(data.I16(at)); at += 2; }
            else if ((flags & 0x40) != 0) { a = F2Dot14(data.I16(at)); d = F2Dot14(data.I16(at + 2)); at += 4; }
            else if ((flags & 0x80) != 0)
            {
                a = F2Dot14(data.I16(at)); b = F2Dot14(data.I16(at + 2));
                c = F2Dot14(data.I16(at + 4)); d = F2Dot14(data.I16(at + 6));
                at += 8;
            }
            // Offsets are unscaled unless the font asks for scaled component offsets.
            if ((flags & 0x800) != 0 && (flags & 0x1000) == 0)
            {
                (dx, dy) = (dx * a + dy * c, dx * b + dy * d);
            }
            var local = new System.Numerics.Matrix3x2(a, b, c, d, dx, dy);
            Read(component, outline, local * parent, depth + 1);
            if ((flags & 0x20) == 0) break;
        }
    }
}
