using System.Numerics;
using System.Runtime.InteropServices;

namespace Mantis.Rendering;

/// <summary>How an open line, polyline or arc ends.</summary>
public enum LineCap
{
    /// <summary>Stop exactly at the end point.</summary>
    Flat,
    /// <summary>Add half a disc around the end point.</summary>
    Round
}

// Lines, arcs, rings and polygons. One instance draws a segment or an arc, and the fragment program
// finds its coverage from the distance to its center line. Polygons are triangles plus one strip per
// edge that fades over a pixel. The tags in model2.x match ui.vert.wgsl.
public sealed partial class Hud
{
    private const float LineTag = -8, ArcTag = -16, TriangleTag = -100, EdgeTag = -20;
    private const int HasPrevious = 1, HasNext = 2, FlatCaps = 4;
    private const float MiterLimit = 4;
    private readonly List<Vector2> _outline = [];
    private readonly List<Vector2> _miters = [];
    private readonly List<int> _ears = [];

    /// <summary>Draw a straight line with a width in logical units. Its edges are smooth at every scale and angle.</summary>
    public void Line(Vector2 from, Vector2 to, float width, Vector4 color, LineCap cap = LineCap.Flat) =>
        Polyline([from, to], width, color, false, cap);

    /// <summary>
    /// Draw connected lines with round joins. Neighboring segments never blend twice, so a translucent line
    /// keeps one opacity through its joins. It does blend twice where it crosses itself.
    /// </summary>
    public void Polyline(ReadOnlySpan<Vector2> points, float width, Vector4 color, bool closed = false, LineCap cap = LineCap.Flat)
    {
        CheckStroke(width, color);
        CheckCap(cap);
        CheckPoints(points);
        if (width <= 0 || color.W <= 0 || points.IsEmpty) return;
        Outline(points, closed);
        int count = _outline.Count;
        // A closed line needs an area. Two points make a plain line.
        closed &= count > 2;
        int segments = closed ? count : count - 1;
        if (segments == 0)
        {
            if (cap == LineCap.Round) Stroke(_outline[0], _outline[0], default, default, 0, width / 2, color);
            return;
        }
        for (int i = 0; i < segments; i++)
        {
            int flags = (closed || i > 0 ? HasPrevious : 0) | (closed || i < segments - 1 ? HasNext : 0) |
                (cap == LineCap.Flat ? FlatCaps : 0);
            Stroke(_outline[i], _outline[(i + 1) % count], _outline[(i + count - 1) % count],
                _outline[(i + 2) % count], flags, width / 2, color);
        }
    }

    private void Stroke(Vector2 a, Vector2 b, Vector2 previous, Vector2 next, int flags, float half, Vector4 color)
    {
        var low = Vector2.Min(a, b) - new Vector2(half);
        var high = Vector2.Max(a, b) + new Vector2(half);
        if (!Visible(low.X, low.Y, high.X, high.Y)) return;
        Segment(UiTexture.Blank, false);
        _items.Add(new(Rows(new(a, b.X, b.Y), new(previous, next.X, next.Y),
            new(LineTag - flags, half, Width, Height), ClipRect), color));
    }

    /// <summary>Draw a full circle's outline. The line's center lies on the radius.</summary>
    public void Ring(Vector2 center, float radius, float width, Vector4 color) =>
        Arc(center, radius, 0, MathF.Tau, width, color);

    /// <summary>
    /// Draw part of a circle's outline. Angles are in radians: zero points right and positive angles turn
    /// clockwise, so -π/2 starts at the top. The line's center lies on the radius. With a width of twice
    /// the radius the arc fills its sector.
    /// </summary>
    public void Arc(Vector2 center, float radius, float start, float sweep, float width, Vector4 color, LineCap cap = LineCap.Flat)
    {
        CheckStroke(width, color);
        CheckCap(cap);
        CheckPoints([center]);
        if (!(radius >= 0 && float.IsFinite(radius))) throw new ArgumentOutOfRangeException(nameof(radius));
        if (!float.IsFinite(start)) throw new ArgumentOutOfRangeException(nameof(start));
        if (!float.IsFinite(sweep)) throw new ArgumentOutOfRangeException(nameof(sweep));
        if (width <= 0 || color.W <= 0 || radius <= 0 || sweep == 0) return;
        float half = width / 2, reach = radius + half;
        if (!Visible(center.X - reach, center.Y - reach, center.X + reach, center.Y + reach)) return;
        bool full = MathF.Abs(sweep) >= MathF.Tau;
        var (middleY, middleX) = MathF.SinCos(start + sweep / 2);
        var (endY, endX) = MathF.SinCos(MathF.Abs(sweep) / 2);
        Segment(UiTexture.Blank, false);
        _items.Add(new(Rows(new(center, radius, half), new(middleX, middleY, endX, endY),
            new(full ? ArcTag : cap == LineCap.Flat ? ArcTag - 1 : ArcTag - 2, 0, Width, Height), ClipRect), color));
    }

    /// <summary>
    /// Fill a polygon, convex or concave, given its corners in either direction. Edges must not cross each
    /// other. A concave outline is cut into triangles on every call, so keep it to a few hundred corners.
    /// </summary>
    public void Polygon(ReadOnlySpan<Vector2> points, Vector4 color)
    {
        CheckColor(color);
        CheckPoints(points);
        if (points.Length < 3) throw new ArgumentException("A polygon needs at least three points.", nameof(points));
        if (color.W <= 0) return;
        Outline(points, closed: true);
        if (_outline.Count < 3) return;
        Vector2 low = _outline[0], high = low;
        float area = 0;
        for (int i = 0; i < _outline.Count; i++)
        {
            var point = _outline[i];
            (low, high) = (Vector2.Min(low, point), Vector2.Max(high, point));
            area += Cross(point - _outline[0], _outline[(i + 1) % _outline.Count] - _outline[0]);
        }
        if (area == 0 || !Visible(low.X, low.Y, high.X, high.Y)) return;
        // Work clockwise on the screen, where Y points down.
        if (area < 0) _outline.Reverse();
        var outline = CollectionsMarshal.AsSpan(_outline);
        int count = outline.Length;
        _miters.Clear();
        bool convex = true;
        for (int i = 0; i < count; i++)
        {
            var before = Vector2.Normalize(outline[i] - outline[(i + count - 1) % count]);
            var after = Vector2.Normalize(outline[(i + 1) % count] - outline[i]);
            convex &= Cross(before, after) >= 0;
            _miters.Add(Miter(before, after));
        }
        Segment(UiTexture.Blank, false);
        var clip = ClipRect;
        // A convex loop can still wind around twice, as a pentagram does. Ears handle that without a gap.
        if (convex && TurnsOnce(outline))
            for (int i = 1; i < count - 1; i++) Triangle(0, i, i + 1, color, clip);
        else
            CutEars(outline, color, clip);
        for (int i = 0; i < count; i++)
        {
            int next = (i + 1) % count;
            _items.Add(new(Rows(new(Place(outline[i]), Place(outline[next]).X, Place(outline[next]).Y),
                new(_miters[i], _miters[next].X, _miters[next].Y), new(EdgeTag, 0, 0, 0), clip), color));
        }
    }

    // The outward offset of a corner that moves both of its edges by one. Rounded to 1/1024 so that
    // the triangle tag can share a component with it and still give back the same number.
    private static Vector2 Miter(Vector2 before, Vector2 after)
    {
        Vector2 a = new(before.Y, -before.X), b = new(after.Y, -after.X);
        var sum = a + b;
        float length = sum.Length();
        if (length < 1e-4f) return Round(a);
        var direction = sum / length;
        return Round(direction * MathF.Min(MiterLimit, 1 / MathF.Max(1e-4f, Vector2.Dot(direction, a))));

        static Vector2 Round(Vector2 value) => new(MathF.Round(value.X * 1024) / 1024, MathF.Round(value.Y * 1024) / 1024);
    }

    private static bool TurnsOnce(ReadOnlySpan<Vector2> outline)
    {
        // Seen from the first corner, a convex polygon's corners only ever turn one way.
        for (int i = 1; i < outline.Length - 1; i++)
            if (Cross(outline[i] - outline[0], outline[i + 1] - outline[0]) < 0) return false;
        return true;
    }

    private void CutEars(ReadOnlySpan<Vector2> outline, Vector4 color, Vector4 clip)
    {
        _ears.Clear();
        for (int i = 0; i < outline.Length; i++) _ears.Add(i);
        int at = 0, misses = 0;
        while (_ears.Count > 3)
        {
            int count = _ears.Count;
            at %= count;
            int a = _ears[(at + count - 1) % count], b = _ears[at], c = _ears[(at + 1) % count];
            // After a full round without an ear the outline crosses itself. Cut anyway so the loop ends.
            if (misses < count && !IsEar(outline, a, b, c))
            {
                at++;
                misses++;
                continue;
            }
            Triangle(a, b, c, color, clip);
            _ears.RemoveAt(at);
            misses = 0;
            // Skip a corner, so triangles do not all fan out from the same one.
            at++;
        }
        Triangle(_ears[0], _ears[1], _ears[2], color, clip);
    }

    private bool IsEar(ReadOnlySpan<Vector2> outline, int a, int b, int c)
    {
        Vector2 p = outline[a], q = outline[b], r = outline[c];
        if (Cross(q - p, r - q) < 0) return false;
        foreach (int i in _ears)
        {
            var point = outline[i];
            if (i == a || i == b || i == c || point == p || point == q || point == r) continue;
            if (Cross(q - p, point - p) >= 0 && Cross(r - q, point - q) >= 0 && Cross(p - r, point - r) >= 0) return false;
        }
        return true;
    }

    private void Triangle(int a, int b, int c, Vector4 color, Vector4 clip)
    {
        Vector2 p = Place(_outline[a]), q = Place(_outline[b]), r = Place(_outline[c]);
        Vector2 m = _miters[a], n = _miters[b], o = _miters[c];
        _items.Add(new(Rows(new(p, q.X, q.Y), new(r, m.X, m.Y), new(TriangleTag + n.X, n.Y, o.X, o.Y), clip), color));
    }

    private Vector2 Place(Vector2 point) => new(point.X / Width * 2 - 1, 1 - point.Y / Height * 2);

    private static float Cross(Vector2 a, Vector2 b) => a.X * b.Y - a.Y * b.X;

    // Copy the points without repeats, which have no direction.
    private void Outline(ReadOnlySpan<Vector2> points, bool closed)
    {
        _outline.Clear();
        foreach (var point in points)
            if (_outline.Count == 0 || _outline[^1] != point) _outline.Add(point);
        while (closed && _outline.Count > 1 && _outline[^1] == _outline[0]) _outline.RemoveAt(_outline.Count - 1);
    }

    private static void CheckStroke(float width, Vector4 color)
    {
        if (!(width >= 0 && float.IsFinite(width))) throw new ArgumentOutOfRangeException(nameof(width));
        CheckColor(color);
    }

    private static void CheckCap(LineCap cap)
    {
        if (cap is not (LineCap.Flat or LineCap.Round)) throw new ArgumentOutOfRangeException(nameof(cap));
    }

    private static void CheckPoints(ReadOnlySpan<Vector2> points)
    {
        foreach (var point in points)
            if (!float.IsFinite(point.X) || !float.IsFinite(point.Y)) throw new ArgumentException("Expected finite points.", nameof(points));
    }
}
