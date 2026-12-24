using System.Numerics;

namespace Mantis.Rendering;

/// <summary>
/// Turns a glyph outline into a single-channel signed distance field. Coverage comes from an exact
/// area rasterizer, and distances are measured to the flattened outline, so the same field serves
/// every text size. Values are 0.5 on the edge, larger inside, and span <see cref="Spread"/> pixels each way.
/// </summary>
internal static class GlyphRaster
{
    /// <summary>A field covers this many raster pixels on each side of the edge.</summary>
    public const int Spread = 6;

    public readonly record struct Field(int Width, int Height, byte[] Values, float Left, float Top);

    /// <summary>
    /// Rasterize at <paramref name="scale"/> pixels per font unit. Left and Top give the field's
    /// top-left corner relative to the glyph origin in pixels, with Y down.
    /// </summary>
    public static Field? Render(GlyphOutline outline, float scale)
    {
        if (outline.IsEmpty || !(outline.MaxX > outline.MinX) || !(outline.MaxY > outline.MinY)) return null;
        int left = (int)MathF.Floor(outline.MinX * scale) - Spread, right = (int)MathF.Ceiling(outline.MaxX * scale) + Spread;
        int top = (int)MathF.Floor(-outline.MaxY * scale) - Spread, bottom = (int)MathF.Ceiling(-outline.MinY * scale) + Spread;
        int width = right - left, height = bottom - top;
        if (width > 4096 || height > 4096) throw new InvalidDataException("The glyph is too large to rasterize.");
        var lines = Flatten(outline, scale, -left, -top);
        var coverage = Coverage(lines, width, height, out bool overlaps);
        var values = Distances(overlaps ? Outline(lines) : lines, coverage, width, height);
        return new Field(width, height, values, left, top);
    }

    /// <summary>Line segments in field pixels, Y down.</summary>
    internal static List<(Vector2 A, Vector2 B)> Flatten(GlyphOutline outline, float scale, float dx, float dy)
    {
        var lines = new List<(Vector2, Vector2)>();
        var points = outline.Points;
        Vector2 P(int i) => new(points[2 * i] * scale + dx, -points[2 * i + 1] * scale + dy);
        int at = 0;
        Vector2 current = default;
        foreach (var verb in outline.Verbs)
        {
            switch (verb)
            {
                case GlyphOutline.Move:
                    current = P(at++);
                    break;
                case GlyphOutline.Line:
                {
                    var end = P(at++);
                    lines.Add((current, end));
                    current = end;
                    break;
                }
                case GlyphOutline.Quad:
                {
                    Vector2 c = P(at), end = P(at + 1);
                    at += 2;
                    int steps = Steps(Vector2.Distance(current, c) + Vector2.Distance(c, end));
                    var previous = current;
                    for (int i = 1; i <= steps; i++)
                    {
                        float t = (float)i / steps, u = 1 - t;
                        var p = i == steps ? end : u * u * current + 2 * u * t * c + t * t * end;
                        lines.Add((previous, p));
                        previous = p;
                    }
                    current = end;
                    break;
                }
                case GlyphOutline.Cubic:
                {
                    Vector2 a = P(at), b = P(at + 1), end = P(at + 2);
                    at += 3;
                    int steps = Steps(Vector2.Distance(current, a) + Vector2.Distance(a, b) + Vector2.Distance(b, end));
                    var previous = current;
                    for (int i = 1; i <= steps; i++)
                    {
                        float t = (float)i / steps, u = 1 - t;
                        var p = i == steps ? end : u * u * u * current + 3 * u * u * t * a + 3 * u * t * t * b + t * t * t * end;
                        lines.Add((previous, p));
                        previous = p;
                    }
                    current = end;
                    break;
                }
            }
        }
        return lines;
    }

    // About one segment per one and a half pixels of control polygon, which keeps the chord error far below a pixel.
    private static int Steps(float length) => Math.Clamp((int)MathF.Ceiling(length / 1.5f), 1, 64);

    /// <summary>Exact area coverage with the nonzero rule approximated by clamping accumulated winding area.</summary>
    internal static float[] Coverage(List<(Vector2 A, Vector2 B)> lines, int width, int height) => Coverage(lines, width, height, out _);

    private static float[] Coverage(List<(Vector2 A, Vector2 B)> lines, int width, int height, out bool overlaps)
    {
        overlaps = false;
        var accumulation = new float[width * height + 1];
        foreach (var (a, b) in lines) Accumulate(accumulation, width, height, a, b);
        var coverage = new float[width * height];
        for (int y = 0; y < height; y++)
        {
            float sum = 0;
            for (int x = 0; x < width; x++)
            {
                sum += accumulation[y * width + x];
                coverage[y * width + x] = MathF.Min(1, MathF.Abs(sum));
                overlaps |= MathF.Abs(sum) > 1.02f;
            }
        }
        return coverage;
    }

    /// <summary>
    /// The edge of what the contours cover together. Fonts made from a variable font keep contours that overlap, and the
    /// parts of one inside another must not count as an edge, or they show up as seams in the letter.
    /// </summary>
    internal static List<(Vector2 A, Vector2 B)> Outline(List<(Vector2 A, Vector2 B)> lines)
    {
        var edge = new List<(Vector2, Vector2)>(lines.Count);
        var cuts = new List<float>();
        foreach (var (a, b) in lines)
        {
            var along = b - a;
            float length = along.Length();
            if (!(length > 0)) continue;
            Vector2 low = Vector2.Min(a, b), high = Vector2.Max(a, b);
            cuts.Clear();
            cuts.Add(0);
            foreach (var (c, d) in lines)
            {
                if (MathF.Max(c.X, d.X) < low.X || MathF.Min(c.X, d.X) > high.X || MathF.Max(c.Y, d.Y) < low.Y || MathF.Min(c.Y, d.Y) > high.Y) continue;
                var other = d - c;
                float cross = along.X * other.Y - along.Y * other.X;
                if (cross == 0)
                {
                    // A parallel edge can cover a part of this one, so its ends cut too.
                    Cut(Vector2.Dot(c - a, along) / (length * length));
                    Cut(Vector2.Dot(d - a, along) / (length * length));
                    continue;
                }
                float u = ((c.X - a.X) * along.Y - (c.Y - a.Y) * along.X) / cross;
                if (u is >= -1e-3f and <= 1.001f) Cut(((c.X - a.X) * other.Y - (c.Y - a.Y) * other.X) / cross);
            }
            cuts.Add(1);
            cuts.Sort();
            var side = new Vector2(-along.Y, along.X) * (.01f / length);
            for (int i = 1; i < cuts.Count; i++)
            {
                if ((cuts[i] - cuts[i - 1]) * length < .02f) continue;
                var middle = a + along * (.5f * (cuts[i] + cuts[i - 1]));
                if (Winding(lines, middle + side) == 0 != (Winding(lines, middle - side) == 0)) edge.Add((a + along * cuts[i - 1], a + along * cuts[i]));
            }
        }
        return edge;

        void Cut(float t)
        {
            if (t is > 0 and < 1) cuts.Add(t);
        }
    }

    // How often the contours go around a point.
    private static int Winding(List<(Vector2 A, Vector2 B)> lines, Vector2 p)
    {
        int winding = 0;
        foreach (var (a, b) in lines)
        {
            if (a.Y <= p.Y == b.Y <= p.Y) continue;
            if (a.X + (p.Y - a.Y) / (b.Y - a.Y) * (b.X - a.X) > p.X) winding += b.Y > a.Y ? 1 : -1;
        }
        return winding;
    }

    // Signed area accumulation: each segment adds its covered area to the cell it crosses and the
    // remaining height to the cell on its right. A running sum along a row yields coverage.
    private static void Accumulate(float[] acc, int width, int height, Vector2 p0, Vector2 p1)
    {
        if (p0.Y == p1.Y) return;
        float direction = 1;
        if (p0.Y > p1.Y)
        {
            (p0, p1) = (p1, p0);
            direction = -1;
        }
        float dxdy = (p1.X - p0.X) / (p1.Y - p0.Y);
        float x = p0.X;
        if (p0.Y < 0) x -= p0.Y * dxdy;
        int yStart = Math.Max(0, (int)MathF.Floor(p0.Y)), yEnd = Math.Min(height, (int)MathF.Ceiling(p1.Y));
        for (int y = yStart; y < yEnd; y++)
        {
            int row = y * width;
            float dy = MathF.Min(y + 1, p1.Y) - MathF.Max(y, p0.Y);
            float xNext = x + dxdy * dy;
            float d = dy * direction;
            (float x0, float x1) = x < xNext ? (x, xNext) : (xNext, x);
            float x0Floor = MathF.Floor(x0);
            int x0i = (int)x0Floor;
            float x1Ceil = MathF.Ceiling(x1);
            int x1i = (int)x1Ceil;
            if (x1i <= x0i + 1)
            {
                float xmf = .5f * (x + xNext) - x0Floor;
                Add(acc, row, width, x0i, d - d * xmf);
                Add(acc, row, width, x0i + 1, d * xmf);
            }
            else
            {
                float s = 1 / (x1 - x0);
                float x0f = x0 - x0Floor;
                float a0 = .5f * s * (1 - x0f) * (1 - x0f);
                float x1f = x1 - x1Ceil + 1;
                float am = .5f * s * x1f * x1f;
                Add(acc, row, width, x0i, d * a0);
                if (x1i == x0i + 2) Add(acc, row, width, x0i + 1, d * (1 - a0 - am));
                else
                {
                    float a1 = s * (1.5f - x0f);
                    Add(acc, row, width, x0i + 1, d * (a1 - a0));
                    for (int xi = x0i + 2; xi < x1i - 1; xi++) Add(acc, row, width, xi, d * s);
                    float a2 = a1 + (x1i - x0i - 3) * s;
                    Add(acc, row, width, x1i - 1, d * (1 - a2 - am));
                }
                Add(acc, row, width, x1i, d * am);
            }
            x = xNext;
        }
    }

    private static void Add(float[] acc, int row, int width, int x, float value)
    {
        // Area left of the field lands in its first column. Area right of it never affects a sum.
        if (x < 0) x = 0;
        if (x >= width) return;
        acc[row + x] += value;
    }

    /// <summary>Encode the distance from each pixel center to the nearest segment, signed by coverage.</summary>
    internal static byte[] Distances(List<(Vector2 A, Vector2 B)> lines, float[] coverage, int width, int height)
    {
        var nearest = new float[width * height];
        Array.Fill(nearest, Spread * Spread);
        foreach (var (a, b) in lines)
        {
            int x0 = Math.Max(0, (int)MathF.Floor(MathF.Min(a.X, b.X) - Spread));
            int x1 = Math.Min(width - 1, (int)MathF.Ceiling(MathF.Max(a.X, b.X) + Spread));
            int y0 = Math.Max(0, (int)MathF.Floor(MathF.Min(a.Y, b.Y) - Spread));
            int y1 = Math.Min(height - 1, (int)MathF.Ceiling(MathF.Max(a.Y, b.Y) + Spread));
            var ab = b - a;
            float length = Vector2.Dot(ab, ab);
            for (int y = y0; y <= y1; y++)
                for (int x = x0; x <= x1; x++)
                {
                    var p = new Vector2(x + .5f, y + .5f);
                    float t = length > 0 ? Math.Clamp(Vector2.Dot(p - a, ab) / length, 0, 1) : 0;
                    float d = Vector2.DistanceSquared(p, a + t * ab);
                    ref float best = ref nearest[y * width + x];
                    if (d < best) best = d;
                }
        }
        var values = new byte[width * height];
        for (int i = 0; i < values.Length; i++)
        {
            float c = coverage[i];
            float distance = MathF.Sqrt(nearest[i]);
            // Pixels the edge crosses take their offset from the exact coverage, which is smoother than the polyline distance.
            float signed = c is > 0 and < 1 && distance < 1 ? c - .5f : c >= .5f ? distance : -distance;
            values[i] = (byte)Math.Clamp((int)MathF.Round((.5f + signed / (2 * Spread)) * 255), 0, 255);
        }
        return values;
    }
}
