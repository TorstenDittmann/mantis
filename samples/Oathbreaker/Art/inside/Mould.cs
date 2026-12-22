using System.Numerics;
using static System.MathF;

/// <summary>
/// The outline of a moulding as a mason draws it: straight runs, rounds and hollows. The first number runs outward from the wall or the
/// shaft, the second upward. Swept around any plan, it becomes a base, a capital's abacus, a sill or a string course.
/// </summary>
sealed class Mould
{
    readonly List<Vector2> _line = [];
    Vector2[]? _done; float _low, _high, _far;
    public Mould(float x, float y) => _line.Add(new(x, y));
    public Mould To(float x, float y) { _line.Add(new(x, y)); return this; }
    /// <summary>Go to a point along an arc. Bulge is how far the arc leaves the chord, as a share of half its length: 1 is a half round, below zero a hollow.</summary>
    public Mould Arc(float x, float y, float bulge, int steps = 9)
    {
        var a = _line[^1]; var b = new Vector2(x, y); if (Abs(bulge) < 1e-4f) return To(x, y);
        float half = Vector2.Distance(a, b) / 2, sag = Abs(bulge) * half, r = (half * half + sag * sag) / (2 * sag); var along = (b - a) / (2 * half); var right = new Vector2(along.Y, -along.X) * Sign(bulge);
        var c = (a + b) / 2 + right * (sag - r); float span = 2 * Atan2(half, r - sag); if (span < 0) span += Tau;
        for (int i = 1; i <= steps; i++) { float t = span * ((float)i / steps - .5f); _line.Add(c + right * (r * Cos(t)) + along * (r * Sin(t))); }
        return this;
    }
    public Mould Close() { _done = [.. _line]; _low = _line.Min(p => p.Y); _high = _line.Max(p => p.Y); _far = _line.Max(p => p.X); return this; }
    /// <summary>Distance to the moulding, given the distance to the plan it follows and the height.</summary>
    public float At(float plan, float y)
    {
        if (_done == null) Close();
        // Far away a box is near enough.
        float rough = Max(plan - _far, Max(_low - y, y - _high)); return rough > .15f ? rough : Shape.Polygon(new(plan, y), _done);
    }
}
