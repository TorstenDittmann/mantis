using System.Numerics;

namespace Mantis.Rendering;

/// <summary>
/// A lightmap layout for one mesh. Triangles that face a similar way and touch form a chart, projected onto
/// a plane. Coordinates hold a position in [0,1] across the chart's rectangle, then the chart's index.
/// The size in texels belongs to each instance, so a stretched box still gets square texels.
/// </summary>
internal sealed class LightCharts
{
    // Charts bend at most this far from their first triangle, so texels stretch by less than a third.
    private const float Bend = .78f;

    /// <summary>One chart: its origin and full-length axes in mesh space, and its triangles.</summary>
    public readonly record struct Chart(Vector3 U, Vector3 V, int[] Triangles);

    /// <summary>Source vertex of each new vertex. Vertices shared by two charts are split.</summary>
    public required int[] Remap { get; init; }
    public required uint[] Indices { get; init; }
    public required Vector3[] Coordinates { get; init; }
    public required Chart[] Charts { get; init; }
    /// <summary>True when no vertex had to be split, so the source mesh can be drawn as it is.</summary>
    public bool Shared { get; private init; }

    public static LightCharts Unwrap(Vertex[] vertices, uint[] indices, CancellationToken token = default)
    {
        int count = indices.Length / 3;
        // Weld equal positions, so faces with separate normals or texture coordinates still connect.
        var weld = new int[vertices.Length];
        var first = new Dictionary<Vector3, int>(vertices.Length);
        for (int i = 0; i < vertices.Length; i++)
        {
            // Adding zero turns -0 into 0.
            var p = vertices[i].Position + Vector3.Zero;
            if (!first.TryGetValue(p, out weld[i])) first.Add(p, weld[i] = i);
        }
        var normals = new Vector3[count];
        var edges = new Dictionary<(int, int), List<int>>(count * 2);
        for (int t = 0; t < count; t++)
        {
            Vector3 a = At(t, 0), b = At(t, 1), c = At(t, 2);
            normals[t] = Facing(vertices, indices, t, Vector3.Cross(b - a, c - a));
            if (normals[t] == Vector3.Zero) continue;
            for (int k = 0; k < 3; k++)
            {
                var key = Edge(t, k);
                if (!edges.TryGetValue(key, out var list)) edges.Add(key, list = new(2));
                list.Add(t);
            }
        }

        var owner = new int[count];
        Array.Fill(owner, -1);
        var charts = new List<Chart>();
        var remap = new List<int>(vertices.Length);
        var coordinates = new List<Vector3>(vertices.Length);
        var result = new uint[indices.Length];
        var queue = new Queue<int>();
        for (int seed = 0; seed < count; seed++)
        {
            if (owner[seed] >= 0 || normals[seed] == Vector3.Zero) continue;
            token.ThrowIfCancellationRequested();
            var n = normals[seed];
            var x = Vector3.Normalize(Vector3.Cross(MathF.Abs(n.Y) < .9f ? Vector3.UnitY : Vector3.UnitX, n));
            var y = Vector3.Cross(n, x);
            var members = new List<int>();
            var plane = new Footprint();
            queue.Enqueue(seed);
            owner[seed] = charts.Count;
            while (queue.TryDequeue(out int t))
            {
                Vector2 a = Project(t, 0), b = Project(t, 1), c = Project(t, 2);
                // A spiral or a second layer would light two places with one texel. Leave it for another chart.
                if (!plane.TryAdd(a, b, c))
                {
                    owner[t] = -1;
                    continue;
                }
                members.Add(t);
                for (int k = 0; k < 3; k++)
                    foreach (int next in edges[Edge(t, k)])
                        if (owner[next] < 0 && Vector3.Dot(normals[next], n) >= Bend)
                        {
                            owner[next] = charts.Count;
                            queue.Enqueue(next);
                        }
            }

            Vector2 Project(int t, int k) => new(Vector3.Dot(At(t, k), x), Vector3.Dot(At(t, k), y));

            var triangles = members.ToArray();
            Array.Sort(triangles);
            // Turn the rectangle to the edge direction that wastes the least area.
            var best = (Area: float.PositiveInfinity, X: x, Y: y, Low: Vector2.Zero, Size: Vector2.Zero);
            for (int i = 0; i < Math.Min(triangles.Length, 24); i++)
                for (int k = 0; k < 3; k++)
                {
                    var side = At(triangles[i], (k + 1) % 3) - At(triangles[i], k);
                    side -= n * Vector3.Dot(side, n);
                    if (side.LengthSquared() < 1e-16f) continue;
                    var u = Vector3.Normalize(side);
                    var v = Vector3.Cross(n, u);
                    Vector2 low = new(float.PositiveInfinity), high = new(float.NegativeInfinity);
                    foreach (int t in triangles)
                        for (int j = 0; j < 3; j++)
                        {
                            var p = At(t, j);
                            var q = new Vector2(Vector3.Dot(p, u), Vector3.Dot(p, v));
                            low = Vector2.Min(low, q);
                            high = Vector2.Max(high, q);
                        }
                    var size = high - low;
                    if (size.X * size.Y < best.Area * .9999f) best = (size.X * size.Y, u, v, low, size);
                }
            var extent = Vector2.Max(best.Size, new Vector2(1e-6f));
            var placed = new Dictionary<uint, uint>();
            foreach (int t in triangles)
                for (int k = 0; k < 3; k++)
                {
                    uint source = indices[3 * t + k];
                    if (!placed.TryGetValue(source, out uint index))
                    {
                        placed.Add(source, index = (uint)remap.Count);
                        remap.Add((int)source);
                        var p = vertices[source].Position;
                        var q = (new Vector2(Vector3.Dot(p, best.X), Vector3.Dot(p, best.Y)) - best.Low) / extent;
                        coordinates.Add(new(Vector2.Clamp(q, Vector2.Zero, Vector2.One), charts.Count));
                    }
                    result[3 * t + k] = index;
                }
            charts.Add(new(best.X * extent.X, best.Y * extent.Y, triangles));
        }

        // Zero-area faces draw nothing. Keep them, so triangle numbers still match the source.
        for (int t = 0; t < count; t++)
        {
            if (owner[t] >= 0) continue;
            if (remap.Count == 0) { remap.Add((int)indices[3 * t]); coordinates.Add(default); }
            result.AsSpan(3 * t, 3).Clear();
        }
        // When every source vertex went to one chart, keep the source order and share its buffers.
        var place = new int[vertices.Length];
        Array.Fill(place, -1);
        bool shared = true;
        for (int i = 0; i < remap.Count && shared; i++)
            if (place[remap[i]] < 0) place[remap[i]] = i;
            else shared = false;
        if (!shared)
            return new()
            {
                Remap = [.. remap], Indices = result, Coordinates = [.. coordinates], Charts = [.. charts]
            };
        var ordered = new Vector3[vertices.Length];
        for (int i = 0; i < place.Length; i++) ordered[i] = place[i] < 0 ? default : coordinates[place[i]];
        return new() { Remap = [], Indices = [], Coordinates = ordered, Charts = [.. charts], Shared = true };

        Vector3 At(int t, int k) => vertices[indices[3 * t + k]].Position;
        (int, int) Edge(int t, int k)
        {
            int a = weld[indices[3 * t + k]], b = weld[indices[3 * t + (k + 1) % 3]];
            return a < b ? (a, b) : (b, a);
        }
    }

    /// <summary>The unit normal on the side the vertex normals face, or the winding's own without them. Zero for no area.</summary>
    internal static Vector3 Facing(Vertex[] vertices, uint[] indices, int t, Vector3 cross)
    {
        float length = cross.Length();
        if (!(length > 1e-20f)) return Vector3.Zero;
        var n = cross / length;
        var shading = vertices[indices[3 * t]].Normal + vertices[indices[3 * t + 1]].Normal + vertices[indices[3 * t + 2]].Normal;
        return Vector3.Dot(n, shading) < 0 ? -n : n;
    }

    // Triangles of one chart on its plane, in a grid of buckets, to find overlaps without testing every pair.
    private sealed class Footprint
    {
        private readonly List<(Vector2 A, Vector2 B, Vector2 C)> _faces = [];
        private readonly Dictionary<(int, int), List<int>> _cells = [];
        private float _cell;

        public bool TryAdd(Vector2 a, Vector2 b, Vector2 c)
        {
            // Shrink the face a little, so neighbors that share an edge do not count as overlapping.
            var center = (a + b + c) / 3;
            Vector2 p = Vector2.Lerp(a, center, .01f), q = Vector2.Lerp(b, center, .01f), r = Vector2.Lerp(c, center, .01f);
            var low = Vector2.Min(p, Vector2.Min(q, r));
            var high = Vector2.Max(p, Vector2.Max(q, r));
            if (_cell == 0) _cell = MathF.Max(1e-5f, 2 * MathF.Max(high.X - low.X, high.Y - low.Y));
            // A few huge faces among tiny ones would fill many buckets. Coarser buckets stay correct.
            while (MathF.Max(high.X - low.X, high.Y - low.Y) > 32 * _cell)
            {
                _cell *= 8;
                _cells.Clear();
                for (int i = 0; i < _faces.Count; i++) Index(i);
            }
            var (x0, y0, x1, y1) = Range(low, high);
            for (int y = y0; y <= y1; y++)
                for (int x = x0; x <= x1; x++)
                    if (_cells.TryGetValue((x, y), out var list))
                        foreach (int i in list)
                            if (Overlap(_faces[i], (p, q, r))) return false;
            _faces.Add((p, q, r));
            Index(_faces.Count - 1);
            return true;
        }

        private void Index(int face)
        {
            var (a, b, c) = _faces[face];
            var (x0, y0, x1, y1) = Range(Vector2.Min(a, Vector2.Min(b, c)), Vector2.Max(a, Vector2.Max(b, c)));
            for (int y = y0; y <= y1; y++)
                for (int x = x0; x <= x1; x++)
                {
                    if (!_cells.TryGetValue((x, y), out var list)) _cells.Add((x, y), list = []);
                    list.Add(face);
                }
        }

        private (int, int, int, int) Range(Vector2 low, Vector2 high) =>
            ((int)MathF.Floor(low.X / _cell), (int)MathF.Floor(low.Y / _cell),
             (int)MathF.Floor(high.X / _cell), (int)MathF.Floor(high.Y / _cell));

        // Separating axes of two triangles.
        private static bool Overlap(in (Vector2 A, Vector2 B, Vector2 C) f, in (Vector2 A, Vector2 B, Vector2 C) g) =>
            !Separated(f.A, f.B, f.C, g) && !Separated(f.B, f.C, f.A, g) && !Separated(f.C, f.A, f.B, g) &&
            !Separated(g.A, g.B, g.C, f) && !Separated(g.B, g.C, g.A, f) && !Separated(g.C, g.A, g.B, f);

        private static bool Separated(Vector2 a, Vector2 b, Vector2 inside, in (Vector2 A, Vector2 B, Vector2 C) other)
        {
            float side = Cross(b - a, inside - a);
            float x = Cross(b - a, other.A - a), y = Cross(b - a, other.B - a), z = Cross(b - a, other.C - a);
            return side >= 0 ? x <= 0 && y <= 0 && z <= 0 : x >= 0 && y >= 0 && z >= 0;
        }

        private static float Cross(Vector2 a, Vector2 b) => a.X * b.Y - a.Y * b.X;
    }
}
