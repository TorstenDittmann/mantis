using System.Numerics;
using static System.MathF;

/// <summary>A smooth surface through measured points. Each point pulls a rough shape to where it was measured, and everything between follows as softly as it can.</summary>
sealed class Through
{
    readonly Func<Vector3, float> _rough; readonly float[] _x, _y, _z, _w; readonly float _a, _b, _c, _d;
    const float Unit = .1f;
    /// <param name="points">Points on one half. Those away from the middle are mirrored.</param>
    /// <param name="slack">How far the surface may pass by a point to stay smooth.</param>
    public Through(Func<Vector3, float> rough, IEnumerable<Vector3> points, float slack = 2e-5f)
    {
        _rough = rough; var p = points.SelectMany(q => Abs(q.X) < 1e-5f ? new[] { q } : [q, q with { X = -q.X }]).ToArray(); int n = p.Length, m = n + 4;
        var a = new double[m, m + 1]; var out_ = p.Select(rough).ToArray(); for (int i = 0; i < n; i++) p[i] = Foot(p[i], out_[i]);
        for (int i = 0; i < n; i++)
        {
            for (int j = 0; j < n; j++) { double r = Vector3.Distance(p[i], p[j]) / Unit; a[i, j] = r * r * r; }
            a[i, i] += slack; var q = p[i] / Unit; a[i, n] = a[n, i] = 1; a[i, n + 1] = a[n + 1, i] = q.X; a[i, n + 2] = a[n + 2, i] = q.Y; a[i, n + 3] = a[n + 3, i] = q.Z; a[i, m] = -out_[i];
        }
        for (int c = 0; c < m; c++)
        {
            int best = c; for (int r = c + 1; r < m; r++) if (Math.Abs(a[r, c]) > Math.Abs(a[best, c])) best = r;
            if (best != c) for (int k = 0; k <= m; k++) (a[c, k], a[best, k]) = (a[best, k], a[c, k]);
            for (int r = c + 1; r < m; r++) { double f = a[r, c] / a[c, c]; if (f == 0) continue; for (int k = c; k <= m; k++) a[r, k] -= f * a[c, k]; }
        }
        var w = new double[m]; for (int r = m - 1; r >= 0; r--) { double s = a[r, m]; for (int k = r + 1; k < m; k++) s -= a[r, k] * w[k]; w[r] = s / a[r, r]; }
        // Two points in one place that pull apart give forces too large for these numbers, and the skin gets grain. Then it may pass by a little further.
        if (slack < .01f && w.Take(n).Max(Math.Abs) > 40) { var softer = new Through(rough, points, slack * 4); (_x, _y, _z, _w, _a, _b, _c, _d) = (softer._x, softer._y, softer._z, softer._w, softer._a, softer._b, softer._c, softer._d); return; }
        int wide = Vector<float>.Count, full = (n + wide - 1) / wide * wide; _x = new float[full]; _y = new float[full]; _z = new float[full]; _w = new float[full];
        for (int i = 0; i < n; i++) (_x[i], _y[i], _z[i], _w[i]) = (p[i].X / Unit, p[i].Y / Unit, p[i].Z / Unit, (float)w[i]); (_a, _b, _c, _d) = ((float)w[n], (float)w[n + 1], (float)w[n + 2], (float)w[n + 3]);
    }
    Vector3 Foot(Vector3 p, float d)
    {
        const float E = .0005f; var g = new Vector3(_rough(p + new Vector3(E, 0, 0)), _rough(p + new Vector3(0, E, 0)), _rough(p + new Vector3(0, 0, E))) - new Vector3(d); float l = g.Length(); return l < 1e-7f ? p : p - g * (d / l);
    }
    public float At(Vector3 p)
    {
        // The correction belongs to the skin of the rough shape and goes straight out from there, so it cannot run away in the open.
        float rough = _rough(p); if (rough > .05f) return rough - .02f;
        var q = Foot(p, rough) / Unit; var sum = Vector<float>.Zero; Vector<float> X = new(q.X), Y = new(q.Y), Z = new(q.Z);
        for (int i = 0; i < _x.Length; i += Vector<float>.Count) { var dx = new Vector<float>(_x, i) - X; var dy = new Vector<float>(_y, i) - Y; var dz = new Vector<float>(_z, i) - Z; var r2 = dx * dx + dy * dy + dz * dz; sum += new Vector<float>(_w, i) * r2 * Vector.SquareRoot(r2); }
        return rough + Vector.Sum(sum) + _a + _b * q.X + _c * q.Y + _d * q.Z;
    }
}
