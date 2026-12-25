using System.Collections.Concurrent;
using System.Numerics;
using static System.MathF;

/// <summary>Loose triangles with what every corner knows about itself.</summary>
sealed class Hide
{
    public Vector3[] At = [], Normal = []; public Vector2[] Uv = []; public int[] Index = [];
    public int Triangles => Index.Length / 3;
}

/// <summary>Turns clay into triangles: a fine net around the surface, thinned out where the form is calm.</summary>
static class Mesher
{
    const int B = 16;

    /// <param name="cell">Size of the net in metres.</param>
    /// <param name="budget">Triangles to keep.</param>
    /// <param name="care">How much a place matters, 1 by default. Faces and hands keep more triangles.</param>
    public static Hide Cast(Clay clay, float cell, int budget, Func<Vector3, float>? care = null)
    {
        var net = Filled(Net(clay, cell)); int before = net.Triangles;
        var small = Reducer.Reduce(net, budget, care); for (int again = 0; again < 5 && small.Triangles > budget * 1.02f; again++) { Console.WriteLine($"    again from {small.Triangles / 1000}k"); small = Reducer.Reduce(small, budget, care); } var was = (Vector3[])small.At.Clone(); Settle(clay, small, cell); Unfold(small, was);
        Console.WriteLine($"    net {before / 1000}k, kept {small.Triangles / 1000}k"); return small;
    }

    /// <summary>A hollow in the clay has a skin of its own that nobody sees. Its volume is below nothing, and by that one knows it.</summary>
    static Hide Filled(Hide h)
    {
        var root = Enumerable.Range(0, h.At.Length).ToArray(); int Root(int i) { while (root[i] != i) i = root[i] = root[root[i]]; return i; } for (int t = 0; t < h.Index.Length; t += 3) { root[Root(h.Index[t + 1])] = Root(h.Index[t]); root[Root(h.Index[t + 2])] = Root(h.Index[t]); }
        var volume = new double[h.At.Length]; for (int t = 0; t < h.Index.Length; t += 3) volume[Root(h.Index[t])] += Vector3.Dot(h.At[h.Index[t]], Vector3.Cross(h.At[h.Index[t + 1]], h.At[h.Index[t + 2]]));
        if (volume.Sum() < 0) return h; var index = h.Index.Chunk(3).Where(t => volume[Root(t[0])] > 0).SelectMany(t => t).ToArray(); if (index.Length == h.Index.Length) return h; Console.WriteLine($"    {(h.Index.Length - index.Length) / 3} triangles of hollows left out");
        var to = new int[h.At.Length]; Array.Fill(to, -1); var from = new List<int>(); foreach (int i in index) if (to[i] < 0) { to[i] = from.Count; from.Add(i); } return new() { At = [.. from.Select(i => h.At[i])], Normal = h.Normal.Length == h.At.Length ? [.. from.Select(i => h.Normal[i])] : h.Normal, Index = [.. index.Select(i => to[i])] };
    }

    /// <summary>Where a triangle was turned over when its corners were laid on the surface, they go back to where they were, or to the middle between their neighbours.</summary>
    static void Unfold(Hide h, Vector3[] was)
    {
        var bad = new HashSet<int>(); for (int round = 0; round < 12; round++)
        {
            bad.Clear(); foreach (var t in h.Index.Chunk(3)) { var m = Vector3.Cross(h.At[t[1]] - h.At[t[0]], h.At[t[2]] - h.At[t[0]]); var n = h.Normal[t[0]] + h.Normal[t[1]] + h.Normal[t[2]]; if (Vector3.Dot(m, n) < .15f * m.Length() * n.Length()) { bad.Add(t[0]); bad.Add(t[1]); bad.Add(t[2]); } }
            if (bad.Count == 0) return; if (round == 0) { foreach (int i in bad) h.At[i] = was[i]; continue; }
            var sum = bad.ToDictionary(i => i, _ => (At: Vector3.Zero, Normal: Vector3.Zero, Count: 0)); foreach (var t in h.Index.Chunk(3)) for (int k = 0; k < 3; k++) if (sum.TryGetValue(t[k], out var s)) sum[t[k]] = (s.At + h.At[t[(k + 1) % 3]] + h.At[t[(k + 2) % 3]], s.Normal + h.Normal[t[(k + 1) % 3]] + h.Normal[t[(k + 2) % 3]], s.Count + 2);
            foreach (var (i, s) in sum) { h.At[i] = Vector3.Lerp(h.At[i], s.At / s.Count, .6f); if (s.Normal.LengthSquared() > 1e-6f) h.Normal[i] = Vector3.Normalize(h.Normal[i] + s.Normal / s.Count); }
        }
    }

    static Hide Net(Clay clay, float h)
    {
        var (low, high) = clay.Bounds(); low -= new Vector3(3 * h + clay.SkinDepth); high += new Vector3(3 * h + clay.SkinDepth); float size = B * h, ball = size * .8661f;
        int nx = (int)Ceiling((high.X - low.X) / size), ny = (int)Ceiling((high.Y - low.Y) / size), nz = (int)Ceiling((high.Z - low.Z) / size);
        var made = new ConcurrentDictionary<(int, int, int), (Vector3[] At, int[] Cell, float[] Field)>();
        Parallel.For(0, nx * ny * nz, n =>
        {
            int bx = n % nx, by = n / nx % ny, bz = n / nx / ny; var corner = low + new Vector3(bx, by, bz) * size; var center = corner + new Vector3(size / 2);
            var near = clay.Near(center, ball + .008f); if (near.Length == 0) return;
            if (Abs(clay.At(center, near, false)) > ball * 1.5f + clay.SkinDepth + .004f) return;
            const int E = B + 1; var field = new float[E * E * E]; int inside = 0;
            for (int z = 0, i = 0; z < E; z++) for (int y = 0; y < E; y++) for (int x = 0; x < E; x++, i++) { field[i] = clay.At(low + new Vector3(bx * B + x, by * B + y, bz * B + z) * h, near); 
                if (field[i] < 0) inside++; }
            if (inside == 0 || inside == field.Length) return;
            var at = new List<Vector3>(); var cells = new int[B * B * B]; Array.Fill(cells, -1);
            Span<float> v = stackalloc float[8];
            for (int z = 0; z < B; z++) for (int y = 0; y < B; y++) for (int x = 0; x < B; x++)
            {
                int o = (z * E + y) * E + x, mask = 0; for (int c = 0; c < 8; c++) { v[c] = field[o + (c & 1) + (c >> 1 & 1) * E + (c >> 2) * E * E]; if (v[c] < 0) mask |= 1 << c; }
                if (mask is 0 or 255) continue;
                var sum = Vector3.Zero; int count = 0;
                for (int a = 0; a < 8; a++) for (int axis = 0; axis < 3; axis++)
                {
                    int b = a | 1 << axis; if (a == b || (v[a] < 0) == (v[b] < 0)) continue;
                    float t = v[a] / (v[a] - v[b]); var p = new Vector3(a & 1, a >> 1 & 1, a >> 2); p[axis] += t; sum += p; count++;
                }
                var q = corner + (new Vector3(x, y, z) + sum / count) * h;
                cells[(z * B + y) * B + x] = at.Count; at.Add(q);
            }
            made[(bx, by, bz)] = ([.. at], cells, field);
        });
        var blocks = made.Keys.OrderBy(k => (k.Item3, k.Item2, k.Item1)).ToArray(); var start = new Dictionary<(int, int, int), int>(); var all = new List<Vector3>();
        foreach (var k in blocks) { start[k] = all.Count; all.AddRange(made[k].At); }
        int Vertex(int x, int y, int z)
        {
            var k = (x >= 0 ? x / B : -1, y >= 0 ? y / B : -1, z >= 0 ? z / B : -1); if (!made.TryGetValue(k, out var m)) return -1;
            int i = m.Cell[(z % B * B + y % B) * B + x % B]; return i < 0 ? -1 : start[k] + i;
        }
        var index = new List<int>();
        foreach (var k in blocks)
        {
            var f = made[k].Field; const int E = B + 1;
            for (int z = 0; z < B; z++) for (int y = 0; y < B; y++) for (int x = 0; x < B; x++)
            {
                int o = (z * E + y) * E + x; bool here = f[o] < 0; int X = k.Item1 * B + x, Y = k.Item2 * B + y, Z = k.Item3 * B + z;
                if (here != f[o + 1] < 0) Quad(Vertex(X, Y - 1, Z - 1), Vertex(X, Y, Z - 1), Vertex(X, Y, Z), Vertex(X, Y - 1, Z), here);
                if (here != f[o + E] < 0) Quad(Vertex(X - 1, Y, Z - 1), Vertex(X - 1, Y, Z), Vertex(X, Y, Z), Vertex(X, Y, Z - 1), here);
                if (here != f[o + E * E] < 0) Quad(Vertex(X - 1, Y - 1, Z), Vertex(X, Y - 1, Z), Vertex(X, Y, Z), Vertex(X - 1, Y, Z), here);
            }
        }
        void Quad(int a, int b, int c, int d, bool outward)
        {
            if (a < 0 || b < 0 || c < 0 || d < 0) return; if (!outward) (b, d) = (d, b);
            if (Vector3.DistanceSquared(all[a], all[c]) <= Vector3.DistanceSquared(all[b], all[d])) index.AddRange([a, b, c, a, c, d]); else index.AddRange([a, b, d, b, c, d]);
        }
        var hide = new Hide { At = [.. all], Index = [.. index] }; Settle(clay, hide, h); return hide;
    }

    /// <summary>Lay every corner exactly on the surface and take its normal from there.</summary>
    static void Settle(Clay clay, Hide hide, float h)
    {
        const float Room = .04f; hide.Normal = new Vector3[hide.At.Length]; var rooms = new ConcurrentDictionary<(int, int, int), int[]>();
        Parallel.For(0, hide.At.Length, i =>
        {
            var p = hide.At[i]; var key = ((int)Floor(p.X / Room), (int)Floor(p.Y / Room), (int)Floor(p.Z / Room)); var near = rooms.GetOrAdd(key, k => clay.Near(new Vector3(k.Item1 + .5f, k.Item2 + .5f, k.Item3 + .5f) * Room, Room)); var g = Slope(p, h * .35f);
            for (int k = 0; k < 3; k++) { float d = clay.At(p, near); var step = g * (d / Max(g.LengthSquared(), .25f)); float l = step.Length(); if (l > h * .7f) step *= h * .7f / l; p -= step; if (l < 1e-5f) break; g = Slope(p, h * .35f); }
            hide.At[i] = p; g = Slope(p, h * .30f); hide.Normal[i] = g.LengthSquared() > 1e-12f ? Vector3.Normalize(g) : Vector3.UnitY;
            Vector3 Slope(Vector3 q, float e)
            {
                float a = clay.At(q + new Vector3(e, -e, -e), near), b = clay.At(q + new Vector3(-e, -e, e), near), c = clay.At(q + new Vector3(-e, e, -e), near), d = clay.At(q + new Vector3(e, e, e), near);
                return new Vector3(a - b - c + d, -a - b + c + d, -a + b - c + d) / (4 * e);
            }
        });
    }
}

/// <summary>Collapses edges, the least visible first.</summary>
static class Reducer
{
    struct Q
    {
        double a, b, c, d, e, f, g, h, i, j;
        public static Q Plane(double x, double y, double z, double w, double k) => new() { a = x * x * k, b = x * y * k, c = x * z * k, d = x * w * k, e = y * y * k, f = y * z * k, g = y * w * k, h = z * z * k, i = z * w * k, j = w * w * k };
        public static Q operator +(in Q p, in Q q) => new() { a = p.a + q.a, b = p.b + q.b, c = p.c + q.c, d = p.d + q.d, e = p.e + q.e, f = p.f + q.f, g = p.g + q.g, h = p.h + q.h, i = p.i + q.i, j = p.j + q.j };
        public readonly double Cost(Vector3 p) { double x = p.X, y = p.Y, z = p.Z; return a * x * x + 2 * b * x * y + 2 * c * x * z + 2 * d * x + e * y * y + 2 * f * y * z + 2 * g * y + h * z * z + 2 * i * z + j; }
        public readonly bool Best(out Vector3 p)
        {
            double det = a * (e * h - f * f) - b * (b * h - f * c) + c * (b * f - e * c); p = default; double size = a + e + h; if (Math.Abs(det) < 1e-7 * size * size * size) return false;
            double x = -(d * (e * h - f * f) - b * (g * h - f * i) + c * (g * f - e * i)) / det, y = -(a * (g * h - i * f) - d * (b * h - c * f) + c * (b * i - g * c)) / det, z = -(a * (e * i - f * g) - b * (b * i - g * c) + d * (b * f - e * c)) / det;
            p = new((float)x, (float)y, (float)z); return true;
        }
    }

    /// <summary>The same part with fewer triangles, for people across a room. Every corner that stays keeps all that it knew, and open edges stay where they are.</summary>
    public static Part Thin(Part p, int budget)
    {
        if (p.Hide.Triangles <= budget) return p; bool[]? seam = p.Name == "silk" ? [.. p.Hide.Uv.Select(u => Abs(Abs(u.X) - Kimono.Half) < 1e-4f)] : null; // where the front meets the back the pattern turns round, so a corner of that seam goes only into another one
        var h = Reduce(p.Hide, budget, null, true, seam); int[] of = Kept;
        return new Part(p.Name, new() { At = h.At, Normal = [.. of.Select(i => p.Hide.Normal[i])], Uv = p.Hide.Uv.Length == p.Hide.At.Length ? [.. of.Select(i => p.Hide.Uv[i])] : [], Index = h.Index }) { Paint = [.. of.Select(i => p.Paint[i])], Joint = [.. of.Select(i => p.Joint[i])], Weight = [.. of.Select(i => p.Weight[i])], Shapes = [.. p.Shapes.Select(s => (s.Name, of.Select(i => s.By[i]).ToArray()))] };
    }
    /// <summary>Which corners the last thinning kept.</summary>
    static int[] Kept = [];

    public static Hide Reduce(Hide hide, int budget, Func<Vector3, float>? care = null, bool still = false, bool[]? seam = null)
    {
        int n = hide.At.Length, live = hide.Triangles; if (live <= budget) return hide;
        var at = (Vector3[])hide.At.Clone(); var tri = (int[])hide.Index.Clone(); var q = new Q[n]; var fan = new List<int>[n]; var age = new int[n]; var gone = new bool[tri.Length / 3];
        for (int i = 0; i < n; i++) fan[i] = new(8);
        for (int t = 0; t < tri.Length; t += 3)
        {
            var (a, b, c) = (tri[t], tri[t + 1], tri[t + 2]); var m = Vector3.Cross(at[b] - at[a], at[c] - at[a]); float l = m.Length(); fan[a].Add(t / 3); fan[b].Add(t / 3); fan[c].Add(t / 3);
            if (l < 1e-16f) continue; m /= l; var p = Q.Plane(m.X, m.Y, m.Z, -(double)m.X * at[a].X - (double)m.Y * at[a].Y - (double)m.Z * at[a].Z, l * (care?.Invoke(at[a]) ?? 1)); q[a] += p; q[b] += p; q[c] += p;
        }
        if (still)
        {
            // A wall stands on every open edge, so that it is not eaten.
            var open = new Dictionary<(int, int), int>(); for (int t = 0; t < tri.Length; t += 3) for (int k = 0; k < 3; k++) { int a = tri[t + k], b = tri[t + (k + 1) % 3]; var key = (Math.Min(a, b), Math.Max(a, b)); open[key] = open.TryGetValue(key, out _) ? -1 : t; }
            foreach (var ((a, b), t) in open) { if (t < 0) continue; var up = Vector3.Cross(at[tri[t + 1]] - at[tri[t]], at[tri[t + 2]] - at[tri[t]]); var wall = Vector3.Cross(at[b] - at[a], up); float l = wall.Length(); if (l < 1e-16f) continue; wall /= l; var p = Q.Plane(wall.X, wall.Y, wall.Z, -(double)Vector3.Dot(wall, at[a]), 6 * Vector3.DistanceSquared(at[a], at[b])); q[a] += p; q[b] += p; }
        }
        var heap = new PriorityQueue<(int A, int B, int AgeA, int AgeB, Vector3 To), double>(live * 2);
        void Offer(int a, int b)
        {
            var sum = q[a] + q[b]; var middle = (at[a] + at[b]) / 2; float length = Vector3.Distance(at[a], at[b]);
            if (still) { bool first = seam != null && seam[a] != seam[b] ? seam[a] : sum.Cost(at[a]) <= sum.Cost(at[b]); heap.Enqueue((first ? a : b, first ? b : a, age[first ? a : b], age[first ? b : a], first ? at[a] : at[b]), Math.Max(0, first ? sum.Cost(at[a]) : sum.Cost(at[b])) + 1e-9 * length * length); return; }
            if (!sum.Best(out var to) || Vector3.Distance(to, middle) > length) { double x = sum.Cost(at[a]), y = sum.Cost(at[b]), z = sum.Cost(middle); to = z <= x && z <= y ? middle : x < y ? at[a] : at[b]; }
            double cost = Math.Max(0, sum.Cost(to)); if (!double.IsFinite(cost)) (to, cost) = (middle, 0); // one that is not a number would spoil the order of all
            heap.Enqueue((a, b, age[a], age[b], to), cost + 1e-9 * length * length);
        }
        for (int t = 0; t < tri.Length; t += 3) for (int k = 0; k < 3; k++) { int a = tri[t + k], b = tri[t + (k + 1) % 3]; if (a < b) Offer(a, b); }
        var ring = new HashSet<int>(); var other = new HashSet<int>();
        while (live > budget && heap.TryDequeue(out var e, out _))
        {
            var (a, b) = (e.A, e.B); if (age[a] != e.AgeA || age[b] != e.AgeB || age[a] < 0 || age[b] < 0) continue;
            if (Turns(a, b, e.To) || Turns(b, a, e.To)) continue;
            Ring(a, ring); Ring(b, other); int shared = 0; foreach (int v in ring) if (other.Contains(v)) shared++; if (shared != 2 && !(still && shared == 1)) continue;
            foreach (int t in fan[b])
            {
                if (gone[t]) continue; if (tri[3 * t] == a || tri[3 * t + 1] == a || tri[3 * t + 2] == a) { gone[t] = true; live--; continue; }
                for (int k = 0; k < 3; k++) if (tri[3 * t + k] == b) tri[3 * t + k] = a; fan[a].Add(t);
            }
            fan[a].RemoveAll(t => gone[t]); fan[b] = []; at[a] = e.To; q[a] += q[b]; age[b] = -1; age[a]++;
            Ring(a, ring); foreach (int v in ring) Offer(Math.Min(a, v), Math.Max(a, v));
        }
        void Ring(int v, HashSet<int> set) { set.Clear(); foreach (int t in fan[v]) if (!gone[t]) for (int k = 0; k < 3; k++) set.Add(tri[3 * t + k]); set.Remove(v); }
        bool Turns(int v, int with, Vector3 to)
        {
            foreach (int t in fan[v])
            {
                if (gone[t]) continue; int a = tri[3 * t], b = tri[3 * t + 1], c = tri[3 * t + 2]; if (a == with || b == with || c == with) continue;
                var old = Vector3.Cross(at[b] - at[a], at[c] - at[a]); Vector3 A = a == v ? to : at[a], B = b == v ? to : at[b], C = c == v ? to : at[c]; var now = Vector3.Cross(B - A, C - A);
                float l = now.Length(); if (l < 1e-14f || Vector3.Dot(old, now) < .5f * l * old.Length()) return true; if (hide.Normal.Length == n) { var up = hide.Normal[a] + hide.Normal[b] + hide.Normal[c]; if (Vector3.Dot(up, now) < .3f * l * up.Length()) return true; }
                float longest = Max(Vector3.DistanceSquared(A, B), Max(Vector3.DistanceSquared(B, C), Vector3.DistanceSquared(C, A))); if (l < .06f * longest) return true;
            }
            return false;
        }
        var map = new int[n]; Array.Fill(map, -1); var points = new List<Vector3>(); var index = new List<int>();
        for (int t = 0; t < gone.Length; t++) if (!gone[t]) for (int k = 0; k < 3; k++) { int v = tri[3 * t + k]; if (map[v] < 0) { map[v] = points.Count; points.Add(at[v]); } index.Add(map[v]); }
        if (still) { Kept = new int[points.Count]; for (int v = 0; v < n; v++) if (map[v] >= 0) Kept[map[v]] = v; }
        var result = new Hide { At = [.. points], Index = [.. index], Normal = new Vector3[points.Count] };
        if (hide.Normal.Length == n) for (int v = 0; v < n; v++) if (map[v] >= 0) result.Normal[map[v]] = hide.Normal[v];
        return result;
    }
}
