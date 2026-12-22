using System.Numerics;
using static System.MathF;

/// <summary>
/// Fewer triangles with the same look. Edges fold away in the order in which they matter least to the shape, to the way light
/// turns over it and to the painted edge mask, so flat faces become large triangles while every arris keeps its ring of vertices.
/// </summary>
static class Reducer
{
    const double Apart = 5e-5; // Joining two stones costs as much as an error of seven millimetres.
    const int D = 7, K = D * (D + 1) / 2 + D + 2;

    /// <summary>One result for each target, given as a share of the source's triangles or as a count above one, in falling order.</summary>
    public static Solid[] Reduce(Solid s, float[] targets, float normalWeight = .012f, float edgeWeight = .008f)
    {
        int n = s.At.Length, triangles = s.Triangles; var index = (int[])s.Index.Clone(); var q = new double[n * K]; var alive = new bool[triangles]; Array.Fill(alive, true);
        var around = new List<int>[n]; for (int i = 0; i < n; i++) around[i] = new(6);
        for (int t = 0; t < triangles; t++) for (int c = 0; c < 3; c++) around[index[3 * t + c]].Add(t);
        void Read(int v, Span<double> x)
        {
            var (p, o) = (s.At[v], s.Out[v]); x[0] = p.X; x[1] = p.Y; x[2] = p.Z; x[3] = o.X * normalWeight; x[4] = o.Y * normalWeight; x[5] = o.Z * normalWeight; x[6] = s.Edge.Length > 0 ? s.Edge[v] * edgeWeight : 0;
        }
        Span<double> a = stackalloc double[D], b = stackalloc double[D], x = stackalloc double[D], e1 = stackalloc double[D], e2 = stackalloc double[D];
        for (int t = 0; t < triangles; t++)
        {
            Read(index[3 * t], x); Read(index[3 * t + 1], a); Read(index[3 * t + 2], b); double l = 0, d = 0, m = 0;
            for (int i = 0; i < D; i++) { e1[i] = a[i] - x[i]; l += e1[i] * e1[i]; } l = Math.Sqrt(l); if (l < 1e-12) continue; for (int i = 0; i < D; i++) e1[i] /= l;
            for (int i = 0; i < D; i++) d += (b[i] - x[i]) * e1[i]; for (int i = 0; i < D; i++) { e2[i] = b[i] - x[i] - d * e1[i]; m += e2[i] * e2[i]; } m = Math.Sqrt(m); if (m < 1e-12) continue; for (int i = 0; i < D; i++) e2[i] /= m;
            double w = l * m / 6, p1 = 0, p2 = 0, pp = 0; for (int i = 0; i < D; i++) { p1 += x[i] * e1[i]; p2 += x[i] * e2[i]; pp += x[i] * x[i]; }
            for (int c = 0; c < 3; c++)
            {
                var o = q.AsSpan(index[3 * t + c] * K, K); int k = 0;
                for (int i = 0; i < D; i++) for (int j = i; j < D; j++) o[k++] += w * ((i == j ? 1 : 0) - e1[i] * e1[j] - e2[i] * e2[j]);
                for (int i = 0; i < D; i++) o[k++] += w * (p1 * e1[i] + p2 * e2[i] - x[i]);
                o[k++] += w * (pp - p1 * p1 - p2 * p2); o[k] += w;
            }
        }
        // Keep open rims where they are: a wall across the rim resists every move off its line.
        var rim = new bool[n]; var sides = new Dictionary<(int, int), int>();
        for (int t = 0; t < triangles; t++) for (int c = 0; c < 3; c++) { int u = index[3 * t + c], v = index[3 * t + (c + 1) % 3]; var key = (Math.Min(u, v), Math.Max(u, v)); sides[key] = sides.GetValueOrDefault(key) + 1; }
        for (int t = 0; t < triangles; t++) for (int c = 0; c < 3; c++)
        {
            int u = index[3 * t + c], v = index[3 * t + (c + 1) % 3]; if (sides[(Math.Min(u, v), Math.Max(u, v))] == 2) continue; rim[u] = rim[v] = true;
            var face = Vector3.Cross(s.At[index[3 * t + 1]] - s.At[index[3 * t]], s.At[index[3 * t + 2]] - s.At[index[3 * t]]); var wall = Vector3.Cross(face, s.At[v] - s.At[u]); if (wall.LengthSquared() < 1e-20f) continue; wall = Vector3.Normalize(wall);
            double w = Vector3.DistanceSquared(s.At[u], s.At[v]) * 4, off = -Vector3.Dot(wall, s.At[u]); double[] r = [wall.X, wall.Y, wall.Z, 0, 0, 0, 0];
            foreach (int g in (ReadOnlySpan<int>)[u, v]) { var o = q.AsSpan(g * K, K); int k = 0; for (int i = 0; i < D; i++) for (int j = i; j < D; j++) o[k++] += w * r[i] * r[j]; for (int i = 0; i < D; i++) o[k++] += w * off * r[i]; o[k++] += w * off * off; }
        }
        var version = new int[n]; var gone = new bool[n]; var queue = new PriorityQueue<(int U, int V, int A, int B), double>();
        double Cost(int u, int v)
        {
            Span<double> y = stackalloc double[D]; Read(v, y); int k = 0, o1 = u * K, o2 = v * K; double sum = 0;
            for (int i = 0; i < D; i++) for (int j = i; j < D; j++, k++) sum += (i == j ? 1 : 2) * (q[o1 + k] + q[o2 + k]) * y[i] * y[j];
            for (int i = 0; i < D; i++, k++) sum += 2 * (q[o1 + k] + q[o2 + k]) * y[i]; sum += q[o1 + k] + q[o2 + k]; k++;
            double weight = q[o1 + k] + q[o2 + k]; return Math.Max(0, sum) / Math.Max(weight, 1e-14) + 1e-9 * Vector3.DistanceSquared(s.At[u], s.At[v]) + (s.Id.Length > 0 && s.Id[u] != s.Id[v] ? Apart : 0);
        }
        void Push(int u, int v)
        {
            // u folds into v.
            bool ok(int from, int to) => (!rim[from] || rim[to] && sides.GetValueOrDefault((Math.Min(from, to), Math.Max(from, to)), 1) != 2);
            double one = ok(u, v) ? Cost(u, v) : double.MaxValue, two = ok(v, u) ? Cost(v, u) : double.MaxValue; if (one == double.MaxValue && two == double.MaxValue) return;
            if (one <= two) queue.Enqueue((u, v, version[u], version[v]), one); else queue.Enqueue((v, u, version[v], version[u]), two);
        }
        foreach (var (u, v) in sides.Keys) Push(u, v);
        double worst = 0; int left = triangles; var results = new List<Solid>(); int next = 0; var near = new HashSet<int>(); var nearV = new HashSet<int>();
        int Goal(int i) => targets[i] <= 1 ? (int)(targets[i] * triangles) : (int)targets[i];
        void Snap()
        {
            var some = new List<int>(left * 3); for (int t = 0; t < triangles; t++) if (alive[t]) some.AddRange([index[3 * t], index[3 * t + 1], index[3 * t + 2]]);
            var made = s.Copy(s.Name); made.Index = [.. some]; made.Error = (float)Math.Sqrt(worst) * 2; results.Add(made.Compact());
        }
        while (next < targets.Length)
        {
            if (left <= Goal(next)) { Snap(); next++; continue; }
            // When nothing can fold without ruining the shape, the last level is the one that stands, if it is worth having.
            if (!queue.TryDequeue(out var e, out double price) || price > .03) { if (results.Count == 0 || left < results[^1].Triangles * .8f) Snap(); break; }
            var (u, v, va, vb) = e; if (gone[u] || gone[v] || version[u] != va || version[v] != vb) continue;
            // Fold only where the two share exactly the corners across their edge, and where no triangle turns over.
            near.Clear(); nearV.Clear(); int shared = 0; foreach (int t in around[u]) for (int c = 0; c < 3; c++) near.Add(index[3 * t + c]); foreach (int t in around[v]) for (int c = 0; c < 3; c++) nearV.Add(index[3 * t + c]);
            near.Remove(u); near.Remove(v); foreach (int w in near) if (nearV.Contains(w)) shared++; int faces = 0; bool bad = false;
            foreach (int t in around[u])
            {
                int i0 = index[3 * t], i1 = index[3 * t + 1], i2 = index[3 * t + 2]; if (i0 == v || i1 == v || i2 == v) { faces++; continue; }
                Vector3 p0 = s.At[i0], p1 = s.At[i1], p2 = s.At[i2]; var was = Vector3.Cross(p1 - p0, p2 - p0); if (i0 == u) p0 = s.At[v]; else if (i1 == u) p1 = s.At[v]; else p2 = s.At[v];
                var now = Vector3.Cross(p1 - p0, p2 - p0); float lw = was.Length(), ln = now.Length(); float longest = Max(Vector3.DistanceSquared(p0, p1), Max(Vector3.DistanceSquared(p1, p2), Vector3.DistanceSquared(p2, p0)));
                if (ln < longest * .02f || Vector3.Dot(was, now) < .35f * lw * ln) { bad = true; break; }
            }
            if (bad || shared != faces || faces == 0) continue; worst = Math.Max(worst, price);
            foreach (int t in around[u])
            {
                if (index[3 * t] == v || index[3 * t + 1] == v || index[3 * t + 2] == v) { alive[t] = false; left--; for (int c = 0; c < 3; c++) if (index[3 * t + c] != u) around[index[3 * t + c]].Remove(t); continue; }
                for (int c = 0; c < 3; c++) if (index[3 * t + c] == u) index[3 * t + c] = v; around[v].Add(t);
            }
            around[u].Clear(); gone[u] = true; version[v]++; for (int k = 0; k < K; k++) q[v * K + k] += q[u * K + k];
            near.Clear(); foreach (int t in around[v]) for (int c = 0; c < 3; c++) near.Add(index[3 * t + c]); near.Remove(v);
            foreach (int w in near) if (rim[w] && rim[v]) { int count = 0; foreach (int t in around[v]) if (index[3 * t] == w || index[3 * t + 1] == w || index[3 * t + 2] == w) count++; sides[(Math.Min(w, v), Math.Max(w, v))] = count; }
            foreach (int w in near) Push(v, w);
        }
        return [.. results];
    }
}
