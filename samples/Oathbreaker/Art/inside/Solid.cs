using System.Collections.Concurrent;
using System.Numerics;
using static System.MathF;

/// <summary>Triangles with what a painter would mask by hand: openness to light, the sharpness of an edge and a number for each stone.</summary>
sealed class Solid
{
    public required string Name; public required Vector3[] At, Out; public required int[] Index;
    public float[] Edge = [], Open = []; public byte[] Id = [], Mix = [];
    /// <summary>How far this level may stray from the finest one, in metres.</summary>
    public float Error;
    public int Triangles => Index.Length / 3;

    const int B = 16;

    /// <summary>
    /// Turn a field into triangles (surface nets, then pulled onto the surface). Only blocks near the surface are read, so the field
    /// must never claim more distance than <paramref name="slack"/> times the truth.
    /// </summary>
    public static Solid Mesh(string name, Field f, Vector3 low, Vector3 high, float cell, float slack = 1.35f)
    {
        var size = (high - low) / cell; int nx = (int)Ceiling(size.X / B), ny = (int)Ceiling(size.Y / B), nz = (int)Ceiling(size.Z / B);
        float reach = (B * .5f * Sqrt(3) + 1) * cell * slack; const int S = B + 1;
        var blocks = new ConcurrentDictionary<int, (List<Vector3> At, int[] Cell, bool[] In)>();
        Parallel.For(0, nx * ny * nz, b =>
        {
            int bx = b % nx, by = b / nx % ny, bz = b / nx / ny; var origin = low + new Vector3(bx, by, bz) * (B * cell);
            if (Abs(f(origin + new Vector3(B * .5f * cell))) > reach) return;
            var d = new float[S * S * S]; bool any = false, all = true;
            for (int k = 0, a = 0; k < S; k++) for (int j = 0; j < S; j++) for (int i = 0; i < S; i++, a++)
            {
                d[a] = f(origin + new Vector3(i, j, k) * cell); if (d[a] < 0) any = true; else all = false;
            }
            if (!any || all) return;
            var at = new List<Vector3>(); var map = new int[B * B * B]; Array.Fill(map, -1); var inside = new bool[S * S * S]; for (int a = 0; a < d.Length; a++) inside[a] = d[a] < 0;
            Span<float> c = stackalloc float[8];
            for (int k = 0; k < B; k++) for (int j = 0; j < B; j++) for (int i = 0; i < B; i++)
            {
                int bits = 0; for (int v = 0; v < 8; v++) { c[v] = d[(k + (v >> 2)) * S * S + (j + (v >> 1 & 1)) * S + i + (v & 1)]; if (c[v] < 0) bits |= 1 << v; }
                if (bits is 0 or 255) continue;
                var sum = Vector3.Zero; int n = 0;
                for (int axis = 0; axis < 3; axis++) for (int v = 0; v < 8; v++)
                {
                    int w = v | 1 << axis; if (w == v || (bits >> v & 1) == (bits >> w & 1)) continue;
                    var q = new Vector3(v & 1, v >> 1 & 1, v >> 2); q[axis] = c[v] / (c[v] - c[w]); sum += q; n++;
                }
                var home = origin + new Vector3(i + .5f, j + .5f, k + .5f) * cell; var p = origin + (new Vector3(i, j, k) + sum / n) * cell;
                for (int step = 0; step < 3; step++)
                {
                    float v = f(p); var g = Slope(f, p, cell * .2f); float l = g.LengthSquared(); if (l < .05f || Abs(v) < 1e-5f) break;
                    p -= g * (v / l); p = Vector3.Clamp(p, home - new Vector3(cell * .62f), home + new Vector3(cell * .62f));
                }
                map[(k * B + j) * B + i] = at.Count; at.Add(p);
            }
            blocks[b] = (at, map, inside);
        });
        var keys = blocks.Keys.Order().ToArray(); var start = new Dictionary<int, int>(); int total = 0;
        foreach (int b in keys) { start[b] = total; total += blocks[b].At.Count; }
        var points = new Vector3[total]; foreach (int b in keys) blocks[b].At.CopyTo(points, start[b]);
        int Vertex(int x, int y, int z)
        {
            if (x < 0 || y < 0 || z < 0) return -1;
            int b = (z / B * ny + y / B) * nx + x / B; if (x / B >= nx || y / B >= ny || !blocks.TryGetValue(b, out var block)) return -1;
            int v = block.Cell[((z % B) * B + y % B) * B + x % B]; return v < 0 ? -1 : start[b] + v;
        }
        var faces = new List<int>[keys.Length];
        Parallel.For(0, keys.Length, n =>
        {
            int b = keys[n], bx = b % nx, by = b / nx % ny, bz = b / nx / ny; var inside = blocks[b].In; var list = faces[n] = [];
            for (int k = 0; k < B; k++) for (int j = 0; j < B; j++) for (int i = 0; i < B; i++)
            {
                int a = (k * S + j) * S + i; bool here = inside[a]; int x = bx * B + i, y = by * B + j, z = bz * B + k;
                for (int axis = 0; axis < 3; axis++)
                {
                    if (inside[a + (axis == 0 ? 1 : axis == 1 ? S : S * S)] == here) continue;
                    var (p, q, r, s) = axis switch
                    {
                        0 => (Vertex(x, y - 1, z - 1), Vertex(x, y, z - 1), Vertex(x, y, z), Vertex(x, y - 1, z)),
                        1 => (Vertex(x - 1, y, z - 1), Vertex(x - 1, y, z), Vertex(x, y, z), Vertex(x, y, z - 1)),
                        _ => (Vertex(x - 1, y - 1, z), Vertex(x, y - 1, z), Vertex(x, y, z), Vertex(x - 1, y, z)),
                    };
                    if (p < 0 || q < 0 || r < 0 || s < 0) continue;
                    if (!here) (q, s) = (s, q);
                    if (Vector3.DistanceSquared(points[p], points[r]) <= Vector3.DistanceSquared(points[q], points[s])) list.AddRange([p, q, r, p, r, s]); else list.AddRange([p, q, s, q, r, s]);
                }
            }
        });
        int[] index = [.. faces.SelectMany(l => l)]; var normal = new Vector3[total];
        Parallel.For(0, total, i => { var g = Slope(f, points[i], cell * .45f); normal[i] = g.LengthSquared() > 1e-8f ? Vector3.Normalize(g) : Vector3.UnitY; });
        return new() { Name = name, At = points, Out = normal, Index = index };
    }

    public static Vector3 Slope(Field f, Vector3 p, float e)
    {
        // Four corners of a tetrahedron are enough for a gradient.
        float a = f(p + new Vector3(e, -e, -e)), b = f(p + new Vector3(-e, -e, e)), c = f(p + new Vector3(-e, e, -e)), d = f(p + new Vector3(e, e, e));
        return new Vector3(a - b - c + d, -a - b + c + d, -a + b - c + d) / (4 * e);
    }

    /// <summary>Convex edges above a half, hollows below. The field's mean around a point rises over an edge and falls in a corner.</summary>
    public Solid Edges(Field f, float radius)
    {
        Edge = new float[At.Length]; float t = .577f * radius;
        Vector3[] ring = [new(t, t, t), new(t, t, -t), new(t, -t, t), new(t, -t, -t), new(-t, t, t), new(-t, t, -t), new(-t, -t, t), new(-t, -t, -t), new(radius, 0, 0), new(-radius, 0, 0), new(0, radius, 0), new(0, -radius, 0), new(0, 0, radius), new(0, 0, -radius)];
        Parallel.For(0, At.Length, i => { float sum = 0; foreach (var r in ring) sum += f(At[i] + r); Edge[i] = Math.Clamp(.5f + 1.25f * sum / ring.Length / radius, 0, 1); });
        return this;
    }
    public Solid Mark(Func<Vector3, int> id, Func<Vector3, float>? mix = null)
    {
        Id = [.. At.Select((p, i) => (byte)id(p - Out[i] * .004f))]; Mix = [.. At.Select(p => (byte)Math.Clamp((mix?.Invoke(p) ?? 0) * 255, 0, 255))]; return this;
    }
    /// <summary>Leave out what nobody will ever see, such as the back of a stone in a wall.</summary>
    public Solid Without(Func<Vector3, Vector3, bool> hidden)
    {
        var keep = new List<int>(); for (int t = 0; t < Index.Length; t += 3)
        {
            var c = (At[Index[t]] + At[Index[t + 1]] + At[Index[t + 2]]) / 3; var n = Vector3.Normalize(Vector3.Cross(At[Index[t + 1]] - At[Index[t]], At[Index[t + 2]] - At[Index[t]]) + new Vector3(1e-20f));
            if (!hidden(c, n)) keep.AddRange([Index[t], Index[t + 1], Index[t + 2]]);
        }
        Index = [.. keep]; return Compact();
    }
    /// <summary>Leave out crumbs that hang in the air, where thin bars of the field met by chance.</summary>
    public Solid Whole(int least)
    {
        var up = Enumerable.Range(0, At.Length).ToArray(); int Root(int i) { while (up[i] != i) i = up[i] = up[up[i]]; return i; } for (int t = 0; t < Index.Length; t += 3) { up[Root(Index[t])] = Root(Index[t + 1]); up[Root(Index[t + 1])] = Root(Index[t + 2]); }
        var many = new int[At.Length]; for (int t = 0; t < Index.Length; t += 3) many[Root(Index[t])]++; Index = [.. Index.Chunk(3).Where(t => many[Root(t[0])] >= least).SelectMany(t => t)]; return Compact();
    }
    public Solid Compact()
    {
        var map = new int[At.Length]; Array.Fill(map, -1); int n = 0; foreach (int i in Index) if (map[i] < 0) map[i] = n++;
        T[] Pick<T>(T[] all) { if (all.Length == 0) return all; var some = new T[n]; for (int i = 0; i < map.Length; i++) if (map[i] >= 0) some[map[i]] = all[i]; return some; }
        (At, Out, Edge, Open, Id, Mix) = (Pick(At), Pick(Out), Pick(Edge), Pick(Open), Pick(Id), Pick(Mix)); Index = [.. Index.Select(i => map[i])]; return this;
    }
    /// <summary>The same sheet with a second side behind it.</summary>
    public Solid Doubled(float thick) => new()
    {
        Name = Name, At = [.. At.Select((p, i) => p + Out[i] * thick / 2), .. At.Select((p, i) => p - Out[i] * thick / 2)], Out = [.. Out, .. Out.Select(o => -o)], Edge = [.. Edge, .. Edge], Id = [.. Id, .. Id], Mix = [.. Mix, .. Mix], Error = Error,
        Index = [.. Index, .. Enumerable.Range(0, Index.Length).Select(i => At.Length + Index[i % 3 == 0 ? i : i % 3 == 1 ? i + 1 : i - 1])],
    };
    public Solid Copy(string name) => new() { Name = name, At = [.. At], Out = [.. Out], Index = [.. Index], Edge = [.. Edge], Open = [.. Open], Id = [.. Id], Mix = [.. Mix], Error = Error };

    /// <summary>How much of the open sky each point sees within reach, with the stones around it in the way.</summary>
    public Solid Shade(Tree around, float far, int rays = 96)
    {
        Open = new float[At.Length];
        Parallel.For(0, At.Length, i =>
        {
            var up = Out[i]; var side = Vector3.Normalize(Abs(up.Y) < .9f ? Vector3.Cross(up, Vector3.UnitY) : Vector3.Cross(up, Vector3.UnitX)); var other = Vector3.Cross(up, side);
            var from = At[i] + up * .003f; float open = 0, turn = i * 2.399963f % Tau;
            for (int r = 0; r < rays; r++)
            {
                float u = (r + .5f) / rays, radius = Sqrt(u), angle = r * 2.399963f + turn;
                float hit = around.Cast(from, side * (radius * Cos(angle)) + other * (radius * Sin(angle)) + up * Sqrt(1 - u), far); float t = hit / far; open += hit >= far ? 1 : t * t * .8f;
            }
            Open[i] = open / rays;
        });
        return this;
    }
}

/// <summary>A bounding volume tree over loose triangles, for rays that only need the nearest distance.</summary>
sealed class Tree
{
    readonly Vector3[] _corner; readonly int[] _order; readonly List<(Vector3 Min, Vector3 Max, int Start, int Count, int Right)> _nodes = [];
    public Tree(IEnumerable<(Solid Solid, Matrix4x4 Place)> parts) : this([.. parts.SelectMany(p => p.Solid.Index.Select(i => Vector3.Transform(p.Solid.At[i], p.Place)))]) { }
    public Tree(Vector3[] corners)
    {
        _corner = corners; int n = corners.Length / 3; _order = [.. Enumerable.Range(0, n)];
        var center = new Vector3[n]; for (int i = 0; i < n; i++) center[i] = (corners[3 * i] + corners[3 * i + 1] + corners[3 * i + 2]) / 3;
        if (n > 0) Build(0, n, center);
    }
    int Build(int start, int count, Vector3[] center)
    {
        Vector3 min = new(float.MaxValue), max = new(float.MinValue);
        for (int i = start; i < start + count; i++) for (int k = 0; k < 3; k++) { var p = _corner[3 * _order[i] + k]; min = Vector3.Min(min, p); max = Vector3.Max(max, p); }
        int node = _nodes.Count; _nodes.Add((min, max, start, count, 0)); if (count <= 4) return node;
        var size = max - min; int axis = size.X > size.Y && size.X > size.Z ? 0 : size.Y > size.Z ? 1 : 2;
        var keys = new float[count]; for (int i = 0; i < count; i++) keys[i] = center[_order[start + i]][axis];
        var slice = _order.AsSpan(start, count); keys.AsSpan().Sort(slice);
        int half = count / 2; Build(start, half, center); int right = Build(start + half, count - half, center); _nodes[node] = (min, max, start, 0, right); return node;
    }
    public float Cast(Vector3 from, Vector3 ray, float far) => Cast(from, ray, far, out _);
    public float Cast(Vector3 from, Vector3 ray, float far, out int triangle)
    {
        triangle = -1; if (_nodes.Count == 0) return far;
        Span<int> stack = stackalloc int[64]; int top = 0; stack[top++] = 0; var inverse = Vector3.One / new Vector3(Safe(ray.X), Safe(ray.Y), Safe(ray.Z));
        var nodes = System.Runtime.InteropServices.CollectionsMarshal.AsSpan(_nodes);
        while (top > 0)
        {
            int index = stack[--top]; ref readonly var node = ref nodes[index]; var a = (node.Min - from) * inverse; var b = (node.Max - from) * inverse; var low = Vector3.Min(a, b); var high = Vector3.Max(a, b);
            if (Max(0, Max(low.X, Max(low.Y, low.Z))) > Min(far, Min(high.X, Min(high.Y, high.Z)))) continue;
            if (node.Count == 0) { stack[top++] = index + 1; stack[top++] = node.Right; continue; }
            for (int i = node.Start; i < node.Start + node.Count; i++)
            {
                int t = 3 * _order[i]; var p = _corner[t]; var e = _corner[t + 1] - p; var f = _corner[t + 2] - p; var h = Vector3.Cross(ray, f); float d = Vector3.Dot(e, h); if (Abs(d) < 1e-14f) continue;
                var s = from - p; float u = Vector3.Dot(s, h) / d; if (u < 0 || u > 1) continue; var q = Vector3.Cross(s, e); float v = Vector3.Dot(ray, q) / d; if (v < 0 || u + v > 1) continue;
                float hit = Vector3.Dot(f, q) / d; if (hit > 0 && hit < far) { far = hit; triangle = _order[i]; }
            }
        }
        return far;
    }
    static float Safe(float x) => Abs(x) < 1e-12f ? 1e-12f : x;
}
