using System.Numerics;
using static System.MathF;

/// <summary>Things with an edge: cloth, straps, plates, blades and poles, laid out as functions instead of clay.</summary>
static class Sheet
{
    /// <summary>
    /// A sheet with a thickness. u runs across and v along it, both from 0 to 1. Cloth is cut where keep falls below zero,
    /// so torn hems have real edges and real shadows. Where it is not lined it has no side toward the body, which nobody sees
    /// (u runs from the front to the left and v down). Fray collects loose threads of that length along every cut below that share of the sheet.
    /// </summary>
    public static Hide Cut(int columns, int rows, Func<float, float, Vector3> shape, float thick, Func<float, float, float>? keep = null, bool closed = false, Func<float, float>? rowAt = null, Func<float, float, bool>? lined = null, float loose = 0, List<Hide>? fray = null, float below = .33f)
    {
        const float E = .002f; Vector3 At(float u, float v) => shape(closed ? u - Floor(u) : Math.Clamp(u, 0, 1), Math.Clamp(v, 0, 1));
        // Metres across and along, so that a weave keeps its size.
        float wide = 0, tall = 0; for (int i = 0; i < 48; i++) { wide += Vector3.Distance(At(i / 48f, .5f), At((i + .999f) / 48f, .5f)); tall += Vector3.Distance(At(.5f, i / 48f), At(.5f, (i + 1) / 48f)); }
        var uv = new List<Vector2>(); var tri = new List<int>(); int across = closed ? columns : columns + 1;
        for (int j = 0; j <= rows; j++) for (int i = 0; i <= columns; i++) uv.Add(new(i / (float)columns, rowAt?.Invoke(j / (float)rows) ?? j / (float)rows));
        int W = columns + 1;
        for (int j = 0; j < rows; j++) for (int i = 0; i < columns; i++) { int a = j * W + i, b = a + 1, c = a + W + 1, d = a + W; if ((i + j & 1) == 0) tri.AddRange([a, b, c, a, c, d]); else tri.AddRange([a, b, d, b, c, d]); }
        if (keep != null) Trim(uv, tri, keep);
        int n = uv.Count; var at = new Vector3[n]; var normal = new Vector3[n];
        Parallel.For(0, n, i =>
        {
            var (u, v) = (uv[i].X, uv[i].Y); at[i] = At(u, v); float u0 = closed ? u - E : Max(0, u - E), u1 = closed ? u + E : Min(1, u + E); var du = At(u1, v) - At(u0, v); var dv = At(u, Min(1, v + E)) - At(u, Max(0, v - E));
            var m = Vector3.Cross(du, dv); normal[i] = m.LengthSquared() > 1e-18f ? Vector3.Normalize(m) : Vector3.UnitY;
        });
        // Join the seam of a closed sheet, so that it has no rim there.
        var same = new int[n]; for (int i = 0; i < n; i++) same[i] = i; if (closed) { var seam = new Dictionary<int, int>(); for (int i = 0; i < n; i++) if (uv[i].X < 1e-6f) seam[(int)Round(uv[i].Y * 1e5f)] = i; for (int i = 0; i < n; i++) if (uv[i].X > 1 - 1e-6f && seam.TryGetValue((int)Round(uv[i].Y * 1e5f), out int s)) same[i] = s; }
        var P = new List<Vector3>(); var N = new List<Vector3>(); var T = new List<Vector2>(); var I = new List<int>();
        for (int side = 0; side < 2; side++) for (int i = 0; i < n; i++) { float s = side == 0 ? 1 : -1; P.Add(at[i] + normal[i] * (s * thick / 2)); N.Add(normal[i] * s); T.Add(new(uv[i].X * wide, uv[i].Y * tall)); }
        for (int t = 0; t < tri.Count; t += 3) { I.AddRange([n + tri[t], n + tri[t + 2], n + tri[t + 1]]); if (lined == null || lined(uv[tri[t]].X, uv[tri[t]].Y)) I.AddRange([tri[t], tri[t + 1], tri[t + 2]]); }
        var edges = new Dictionary<(int, int), (int, int)>();
        for (int t = 0; t < tri.Count; t += 3) for (int k = 0; k < 3; k++) { int a = tri[t + k], b = tri[t + (k + 1) % 3]; var (x, y) = (same[a], same[b]); if (!edges.Remove((y, x))) edges[(x, y)] = (a, b); }
        foreach (var (a, b) in edges.Values)
        {
            if (same[a] == same[b]) continue; var along = at[b] - at[a]; if (along.LengthSquared() < 1e-14f) continue; var o = Vector3.Normalize(Vector3.Cross(along, normal[a] + normal[b])); int s = P.Count;
            if (fray != null && uv[a].Y > below) fray.Add(Threads(at[a], at[b], normal[a], normal[b], o, loose, i: fray.Count));
            // The rim swells a little, like a hem or a turned edge.
            foreach (int v in (int[])[a, b]) { P.Add(at[v] + normal[v] * (thick / 2)); N.Add(Vector3.Normalize(o + normal[v] * .8f)); P.Add(at[v] + o * (thick * .35f)); N.Add(o); P.Add(at[v] - normal[v] * (thick / 2)); N.Add(Vector3.Normalize(o - normal[v] * .8f)); for (int k = 0; k < 3; k++) T.Add(new(uv[v].X * wide, uv[v].Y * tall)); }
            I.AddRange([s, s + 1, s + 3, s + 1, s + 4, s + 3, s + 1, s + 2, s + 4, s + 2, s + 5, s + 4]);
        }
        return Compact(new() { At = [.. P], Normal = [.. N], Uv = [.. T], Index = [.. I] });
    }

    // Threads that hang out of a cut, as a card whose second coordinate runs from 0 at the cloth to 1 at the tips.
    static Hide Threads(Vector3 a, Vector3 b, Vector3 na, Vector3 nb, Vector3 outward, float length, int i)
    {
        float l = length * (.55f + .9f * Forms.Hash(i, 3, 1)), x = i * .173f % 7, wide = Vector3.Distance(a, b) * 1.15f; Vector3 Way(Vector3 n, int k) { var d = outward * .75f - Vector3.UnitY * .8f + n * (.5f * (Forms.Hash(i + k, 5, 2) - .35f)); return Vector3.Normalize(d) * l; }
        Vector3 wa = Way(na, 0), wb = Way(nb, 1); return Card([a - wa * .15f, b - wb * .15f, a + wa * .5f + na * (l * .06f), b + wb * .5f + nb * (l * .06f), a + wa * .95f, b + wb * .95f], [na, nb, na, nb, na, nb], x, wide);
    }
    /// <summary>A strip of points in pairs, seen from both sides, for fibres. Across it is in metres and along it runs from 0 to 1.</summary>
    public static Hide Card(Vector3[] pairs, Vector3[] normals, float from, float wide)
    {
        int rows = pairs.Length / 2; var index = new List<int>(); for (int j = 0; j + 1 < rows; j++) { int a = j * 2; index.AddRange([a, a + 1, a + 3, a, a + 3, a + 2, a, a + 3, a + 1, a, a + 2, a + 3]); }
        return new() { At = pairs, Normal = normals, Uv = [.. pairs.Select((_, i) => new Vector2(from + i % 2 * wide, i / 2 / (rows - 1f)))], Index = [.. index] };
    }

    static void Trim(List<Vector2> uv, List<int> tri, Func<float, float, float> keep)
    {
        var value = uv.Select(p => keep(p.X, p.Y)).ToList(); var made = new Dictionary<(int, int), int>(); var next = new List<int>();
        int Between(int a, int b)
        {
            var key = a < b ? (a, b) : (b, a); if (made.TryGetValue(key, out int m)) return m; var (p, q) = (uv[key.Item1], uv[key.Item2]); float x = value[key.Item1], t = .5f, lo = 0, hi = 1;
            for (int i = 0; i < 9; i++) { t = (lo + hi) / 2; var r = Vector2.Lerp(p, q, t); if (keep(r.X, r.Y) > 0 == x > 0) lo = t; else hi = t; }
            uv.Add(Vector2.Lerp(p, q, t)); value.Add(0); return made[key] = uv.Count - 1;
        }
        for (int t = 0; t < tri.Count; t += 3)
        {
            int a = tri[t], b = tri[t + 1], c = tri[t + 2], inside = (value[a] > 0 ? 1 : 0) + (value[b] > 0 ? 1 : 0) + (value[c] > 0 ? 1 : 0);
            if (inside == 3) { next.AddRange([a, b, c]); continue; } if (inside == 0) continue;
            for (int k = 0; k < 2 && !(inside == 1 ? value[a] > 0 : value[a] <= 0); k++) (a, b, c) = (b, c, a);
            int x = Between(a, b), y = Between(a, c); if (inside == 1) next.AddRange([a, x, y]); else next.AddRange([x, b, c, x, c, y]);
        }
        tri.Clear(); tri.AddRange(next);
    }

    /// <summary>A solid drawn along a path from rings of points, closed at both ends. Sharp corners stay sharp.</summary>
    public static Hide Loft(int around, int along, Func<float, float, Vector3> ring, float crease = .75f, bool tipA = false, bool tipB = false)
    {
        var corners = new List<Vector3>(); var uv = new List<Vector2>(); Vector3 R(int i, int j) => ring(i % around / (float)around, j / (float)along);
        void Tri(Vector3 a, Vector3 b, Vector3 c, Vector2 x, Vector2 y, Vector2 z) { if (Vector3.Cross(b - a, c - a).LengthSquared() < 1e-18f) return; corners.AddRange([a, b, c]); uv.AddRange([x, y, z]); }
        float round = 0, tall = 0; for (int i = 0; i < around; i++) round += Vector3.Distance(R(i, along / 2), R(i + 1, along / 2)); for (int j = 0; j < along; j++) tall += Vector3.Distance(R(0, j), R(0, j + 1));
        Vector2 At(int i, int j) => new(i / (float)around * round, j / (float)along * tall);
        for (int j = 0; j < along; j++) for (int i = 0; i < around; i++) { Tri(R(i, j), R(i + 1, j), R(i + 1, j + 1), At(i, j), At(i + 1, j), At(i + 1, j + 1)); Tri(R(i, j), R(i + 1, j + 1), R(i, j + 1), At(i, j), At(i + 1, j + 1), At(i, j + 1)); }
        foreach (int j in (int[])[0, along])
        {
            if (j == 0 ? tipA : tipB) continue; var c = Vector3.Zero; for (int i = 0; i < around; i++) c += R(i, j) / around;
            for (int i = 0; i < around; i++) if (j == 0) Tri(c, R(i + 1, j), R(i, j), At(i, j), At(i, j), At(i, j)); else Tri(c, R(i, j), R(i + 1, j), At(i, j), At(i, j), At(i, j));
        }
        return Shade([.. corners], [.. uv], crease);
    }

    /// <summary>A tube through points with a round or flat section, for ropes, straps and branches.</summary>
    public static Hide Rope(Vector4[] path, int around, int smooth, Func<float, float, float>? bump = null, float flat = 1, Vector3 up = default)
    {
        var p = Tube.Spline(path, smooth); int n = p.Length; var frame = new (Vector3 X, Vector3 Y)[n]; var last = up == default ? Vector3.UnitY : up;
        for (int i = 0; i < n; i++) { var t = Vector3.Normalize((p[Math.Min(n - 1, i + 1)] - p[Math.Max(0, i - 1)]).AsVector3()); var y = last - t * Vector3.Dot(last, t); if (y.LengthSquared() < 1e-5f) y = Vector3.Cross(t, Vector3.UnitX); y = Vector3.Normalize(y); frame[i] = (Vector3.Cross(y, t), y); if (up == default) last = y; }
        return Loft(around, n - 1, (u, v) => { int i = (int)Round(v * (n - 1)); float a = u * Tau, r = p[i].W * (1 + (bump?.Invoke(u, v) ?? 0)); return p[i].AsVector3() + frame[i].X * (Cos(a) * r) + frame[i].Y * (Sin(a) * r * flat); }, .5f);
    }

    /// <summary>Smooth normals weighted by area, split where two faces meet at a sharp angle.</summary>
    public static Hide Shade(Vector3[] corners, Vector2[] uv, float crease)
    {
        int n = corners.Length; var faces = new Vector3[n / 3]; var spots = new Dictionary<(int, int, int), List<int>>();
        for (int i = 0; i < n; i++) { if (i % 3 == 0) faces[i / 3] = Vector3.Cross(corners[i + 1] - corners[i], corners[i + 2] - corners[i]); var p = corners[i]; var key = ((int)Round(p.X * 5e4f), (int)Round(p.Y * 5e4f), (int)Round(p.Z * 5e4f)); (spots.TryGetValue(key, out var list) ? list : spots[key] = []).Add(i); }
        var made = new Dictionary<(Vector3, Vector3, Vector2), int>(); var at = new List<Vector3>(); var normal = new List<Vector3>(); var tex = new List<Vector2>(); var index = new int[n];
        foreach (var group in spots.Values) foreach (int i in group)
        {
            var own = faces[i / 3]; float size = own.Length(); var sum = Vector3.Zero; foreach (int j in group) { var f = faces[j / 3]; if (Vector3.Dot(f, own) >= crease * f.Length() * size) sum += f; }
            sum = Vector3.Normalize(sum.LengthSquared() > 0 ? sum : own); var key = (corners[group[0]], new Vector3(Round(sum.X, 3), Round(sum.Y, 3), Round(sum.Z, 3)), uv[i]);
            if (!made.TryGetValue(key, out index[i])) { made[key] = index[i] = at.Count; at.Add(corners[i]); normal.Add(sum); tex.Add(uv[i]); }
        }
        return new() { At = [.. at], Normal = [.. normal], Uv = [.. tex], Index = index };
    }

    static Hide Compact(Hide h)
    {
        var map = new int[h.At.Length]; Array.Fill(map, -1); var at = new List<Vector3>(); var normal = new List<Vector3>(); var uv = new List<Vector2>(); var index = new List<int>();
        for (int t = 0; t < h.Index.Length; t += 3)
        {
            Vector3 a = h.At[h.Index[t]], b = h.At[h.Index[t + 1]], c = h.At[h.Index[t + 2]]; if (Vector3.Cross(b - a, c - a).LengthSquared() < 1e-18f) continue;
            for (int k = 0; k < 3; k++) { int i = h.Index[t + k]; if (map[i] < 0) { map[i] = at.Count; at.Add(h.At[i]); normal.Add(h.Normal[i]); uv.Add(h.Uv[i]); } index.Add(map[i]); }
        }
        return new() { At = [.. at], Normal = [.. normal], Uv = [.. uv], Index = [.. index] };
    }

    public static Hide Join(params Hide[] parts)
    {
        var at = new List<Vector3>(); var normal = new List<Vector3>(); var uv = new List<Vector2>(); var index = new List<int>();
        foreach (var h in parts) { int s = at.Count; at.AddRange(h.At); normal.AddRange(h.Normal); uv.AddRange(h.Uv.Length > 0 ? h.Uv : new Vector2[h.At.Length]); index.AddRange(h.Index.Select(i => i + s)); }
        return new() { At = [.. at], Normal = [.. normal], Uv = [.. uv], Index = [.. index] };
    }
    public static Hide Moved(this Hide h, Matrix4x4 by) => new() { At = [.. h.At.Select(p => Vector3.Transform(p, by))], Normal = [.. h.Normal.Select(p => Vector3.Normalize(Vector3.TransformNormal(p, by)))], Uv = h.Uv, Index = by.GetDeterminant() < 0 ? [.. h.Index.Chunk(3).SelectMany(t => (int[])[t[0], t[2], t[1]])] : h.Index };
}
