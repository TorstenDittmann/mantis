using System.Numerics;

namespace Mantis.Rendering;

/// <summary>
/// Endpoint-only quadric reduction for static triangles, used by <c>mantis prepare</c> and at load time for
/// <see cref="ShadowProxy"/>. The triangle target is best effort. Boundaries, split attributes, mirrored UVs
/// and hard creases stay fixed.
/// </summary>
public static class MeshReducer
{
    public const int MaxTriangles = 250_000, MaxVertices = MaxTriangles * 3;
    private const int MaxPasses = 24, MaxValence = 64;

    /// <summary>
    /// A depth-only copy of <paramref name="source"/> for distant shadow cascades, with about
    /// <paramref name="fraction"/> of its triangles. Vertices at the same position are joined first, since split
    /// normals, colors and UVs do not change depth, and the copy drops the material, maps and shading. Draw it
    /// only where the original casts no cutout and no vertex function moves it, with
    /// <see cref="Batch.ShadowCascades"/> choosing the cascades. Takes a few milliseconds per 10,000 triangles.
    /// </summary>
    public static Mesh ShadowProxy(Mesh source, float fraction, float maxDeviation = float.PositiveInfinity)
    {
        ArgumentNullException.ThrowIfNull(source);
        if (!(fraction is > 0 and <= 1)) throw new ArgumentOutOfRangeException(nameof(fraction), "Expected a fraction above 0, at most 1.");
        if (!(maxDeviation > 0)) throw new ArgumentOutOfRangeException(nameof(maxDeviation), "Expected a positive deviation.");
        var welded = new Dictionary<Vector3, uint>();
        var vertices = new List<Vertex>();
        var indices = new uint[source.Indices.Length];
        for (int i = 0; i < indices.Length; i++)
        {
            var position = source.Vertices[source.Indices[i]].Position;
            if (!welded.TryGetValue(position, out uint index))
            {
                welded.Add(position, index = (uint)vertices.Count);
                vertices.Add(new(position, Vector3.UnitY, Vector4.One, default));
            }
            indices[i] = index;
        }
        var depth = new Mesh(vertices.ToArray(), indices);
        // Depth has no shading to protect, so creases may move and faces may turn up to 84 degrees or grow long
        // and thin. The deviation keeps the silhouette.
        return Simplify(depth, Math.Max(1, (int)MathF.Ceiling(indices.Length / 3 * fraction)),
            new Limits(-2, .1f, (double)maxDeviation * maxDeviation, 1e-4));
    }

    // Movable vertices need neighbouring faces within CreaseCosine of each other. A collapse may turn a face
    // by at most TurnCosine, leave its vertex at most MaxCost, a mean squared distance, from the original planes
    // and leave no face whose doubled area is below MinShape of its summed squared sides.
    private readonly record struct Limits(double CreaseCosine, float TurnCosine, double MaxCost, double MinShape);
    private static readonly Limits Shaded = new(.5, .96f, double.PositiveInfinity, .04);

    public static Mesh Simplify(Mesh source, int targetTriangles, CancellationToken token = default) =>
        Simplify(source, targetTriangles, Shaded, token);

    private static Mesh Simplify(Mesh source, int targetTriangles, Limits limits, CancellationToken token = default)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(targetTriangles);
        token.ThrowIfCancellationRequested();
        if (source.Indices.Length is 0 or > MaxTriangles * 3 || source.Indices.Length % 3 != 0 ||
            source.Vertices.Length > MaxVertices)
            throw new InvalidDataException($"Expected 1–{MaxTriangles} triangles and at most {MaxVertices} vertices.");
        if (source.Uv1 != null && source.Uv1.Length != source.Vertices.Length)
            throw new InvalidDataException("Secondary UVs must match the vertex count.");
        foreach (uint index in source.Indices)
            if (index >= source.Vertices.Length)
                throw new InvalidDataException("Mesh index out of bounds.");
        for (int i = 0; i < source.Vertices.Length; i++)
        {
            if ((i & 4095) == 0) token.ThrowIfCancellationRequested();
            ref readonly Vertex v = ref source.Vertices[i];
            if (!Vector3.AllWhereAllBitsSet(Vector3.IsFinite(v.Position)) ||
                !Vector3.AllWhereAllBitsSet(Vector3.IsFinite(v.Normal)) ||
                !Vector4.AllWhereAllBitsSet(Vector4.IsFinite(v.Color)) ||
                !Vector2.AllWhereAllBitsSet(Vector2.IsFinite(v.UV)) ||
                source.Uv1 != null && !Vector2.AllWhereAllBitsSet(Vector2.IsFinite(source.Uv1[i])))
                throw new InvalidDataException("Mesh attributes must be finite.");
        }
        source = Geometry.RemoveDegenerateTriangles(source);
        token.ThrowIfCancellationRequested();
        if (source.Indices.Length == 0)
            throw new InvalidDataException("Static mesh has no triangles with nonzero area.");
        if (source.Indices.Length / 3 <= targetTriangles) return source;
        return new Reduction(source, limits, token).Run(targetTriangles);
    }

    // Sum of squared distances to the original incident planes. Each quadric is
    // expressed relative to its current vertex to retain precision far from the origin.
    private struct Quadric
    {
        private double _xx, _xy, _xz, _yy, _yz, _zz, _x, _y, _z, _constant;
        /// <summary>The number of planes summed.</summary>
        public int Planes { get; private set; }

        public void Add(Vector3 normal)
        {
            Planes++;
            double x = normal.X, y = normal.Y, z = normal.Z;
            _xx += x * x; _xy += x * y; _xz += x * z;
            _yy += y * y; _yz += y * z; _zz += z * z;
        }

        public readonly (double Cost, double LengthSquared) Score(Vector3 from, Vector3 to, in Quadric destination)
        {
            double x = (double)to.X - from.X, y = (double)to.Y - from.Y, z = (double)to.Z - from.Z;
            return (Math.Max(0, Evaluate(x, y, z) + destination._constant), x * x + y * y + z * z);
        }

        private readonly double Evaluate(double x, double y, double z) =>
            _constant + x * (2 * _x + _xx * x + 2 * _xy * y + 2 * _xz * z)
                      + y * (2 * _y + _yy * y + 2 * _yz * z) + z * (2 * _z + _zz * z);

        public void Merge(in Quadric other, Vector3 from, Vector3 to)
        {
            double x = (double)to.X - from.X, y = (double)to.Y - from.Y, z = (double)to.Z - from.Z;
            Planes += other.Planes;
            _constant += other.Evaluate(x, y, z);
            _x += other._x + other._xx * x + other._xy * y + other._xz * z;
            _y += other._y + other._xy * x + other._yy * y + other._yz * z;
            _z += other._z + other._xz * x + other._yz * y + other._zz * z;
            _xx += other._xx; _xy += other._xy; _xz += other._xz;
            _yy += other._yy; _yz += other._yz; _zz += other._zz;
        }
    }

    // A total order (including vertex indices) makes ties independent of hash
    // order. Short edges win on flat surfaces, where plane errors are equal.
    private readonly record struct Edge(double Cost, double LengthSquared, int From, int To) : IComparable<Edge>
    {
        public int CompareTo(Edge other) =>
            Cost != other.Cost ? (Cost < other.Cost ? -1 : 1) :
            LengthSquared != other.LengthSquared ? (LengthSquared < other.LengthSquared ? -1 : 1) :
            From != other.From ? From.CompareTo(other.From) : To.CompareTo(other.To);
    }

    private sealed class Reduction(Mesh mesh, Limits limits, CancellationToken token)
    {
        private readonly Vertex[] _vertices = mesh.Vertices;
        private readonly int[] _corners = new int[mesh.Indices.Length];
        private readonly Vector3[] _originalNormals = new Vector3[mesh.Indices.Length / 3];
        private readonly Quadric[] _quadrics = new Quadric[mesh.Vertices.Length];
        private readonly bool[] _fixed = new bool[mesh.Vertices.Length];
        private readonly bool[] _busy = new bool[mesh.Vertices.Length];
        private readonly int[] _map = new int[mesh.Vertices.Length];
        private readonly int[] _degree = new int[mesh.Vertices.Length];
        private readonly int[] _first = new int[mesh.Vertices.Length];
        private readonly int[] _next = new int[mesh.Indices.Length];
        private readonly int[] _scratch = new int[mesh.Vertices.Length];
        private int _count = mesh.Indices.Length;

        public Mesh Run(int target)
        {
            Weld();
            for (int i = 0; i < _count; i += 3)
            {
                int a = _corners[i], b = _corners[i + 1], c = _corners[i + 2];
                Vector3 normal = Normal(_vertices[a].Position, _vertices[b].Position, _vertices[c].Position);
                _originalNormals[i / 3] = normal;
                _quadrics[a].Add(normal);
                _quadrics[b].Add(normal);
                _quadrics[c].Add(normal);
            }

            List<Edge> edges = new(_count);
            // Test every fan once. Later passes only revisit the vertices around a collapse.
            Array.Fill(_busy, true);
            for (int pass = 0; pass < MaxPasses && _count / 3 >= target + 2; pass++)
            {
                token.ThrowIfCancellationRequested();
                BuildAdjacency();
                edges.Clear();
                for (int c = 0; c < _count; c++)
                {
                    int from = _corners[c], to = _corners[Next(c)];
                    if (_fixed[from] || _fixed[to]) continue;
                    var score = _quadrics[from].Score(_vertices[from].Position, _vertices[to].Position, _quadrics[to]);
                    // The mean squared distance to the planes both ends carry.
                    if (score.Cost > limits.MaxCost * Math.Max(1, _quadrics[from].Planes + _quadrics[to].Planes)) continue;
                    edges.Add(new(score.Cost, score.LengthSquared, from, to));
                }
                token.ThrowIfCancellationRequested();
                edges.Sort();
                int remaining = _count / 3;
                Array.Clear(_busy);
                Array.Clear(_scratch);
                for (int i = 0; i < edges.Count && remaining >= target + 2; i++)
                {
                    if ((i & 4095) == 0) token.ThrowIfCancellationRequested();
                    var (_, _, from, to) = edges[i];
                    if (_busy[from] || _busy[to] || !CanCollapse(from, to, i + 1)) continue;
                    _map[from] = to;
                    _quadrics[to].Merge(_quadrics[from], _vertices[from].Position, _vertices[to].Position);
                    // Keep the affected vertex fans disjoint until adjacency is rebuilt.
                    Reserve(from);
                    Reserve(to);
                    remaining -= 2;
                }
                if (remaining == _count / 3) break;
                ApplyCollapses();
            }
            token.ThrowIfCancellationRequested();
            return _count == mesh.Indices.Length ? mesh : Compact();
        }

        private void Weld()
        {
            // Weld triangle soup only when *all* attributes agree. Pin every copy
            // of a split position so independent charts cannot pull apart.
            Dictionary<Vector3, int> positions = new(Math.Min(_vertices.Length, _count));
            Dictionary<(Vertex, Vector2), int> splits = [];
            Array.Fill(_map, -1);
            for (int i = 0; i < _count; i++)
            {
                if ((i & 4095) == 0) token.ThrowIfCancellationRequested();
                int index = (int)mesh.Indices[i];
                if (_map[index] < 0)
                {
                    Vertex v = _vertices[index];
                    if (!positions.TryGetValue(v.Position, out int canonical))
                        positions.Add(v.Position, canonical = index);
                    else if (v != _vertices[canonical] || mesh.Uv1?[index] != mesh.Uv1?[canonical])
                    {
                        _fixed[canonical] = true;
                        var key = (v, mesh.Uv1?[index] ?? default);
                        if (!splits.TryGetValue(key, out canonical)) splits.Add(key, canonical = index);
                        _fixed[canonical] = true;
                    }
                    _map[index] = canonical;
                }
                _corners[i] = _map[index];
            }
        }

        private static int Next(int corner) => corner % 3 == 2 ? corner - 2 : corner + 1;
        private static int Previous(int corner) => corner % 3 == 0 ? corner + 2 : corner - 1;

        private void BuildAdjacency()
        {
            Array.Fill(_first, -1);
            Array.Clear(_degree);
            Array.Fill(_scratch, -1);
            for (int i = 0; i < _count; i++)
            {
                int index = _corners[i];
                _next[i] = _first[index];
                _first[index] = i;
                _degree[index]++;
                _map[index] = index;
            }
            for (int i = 0; i < _vertices.Length; i++)
            {
                if ((i & 4095) == 0) token.ThrowIfCancellationRequested();
                if (_busy[i] && !_fixed[i] && !ClosedFan(i)) _fixed[i] = true;
            }
        }

        // A movable vertex must have exactly one closed cycle of consistently wound
        // triangles. Store outgoing half-edges by their destination to walk the cycle.
        private bool ClosedFan(int vertex)
        {
            if (_degree[vertex] is < 3 or > MaxValence) return false;
            int start = _first[vertex];
            for (int c = start; c >= 0; c = _next[c])
            {
                int neighbor = _corners[Next(c)];
                int old = _scratch[neighbor];
                if (old >= 0 && _corners[old] == vertex) return false;
                _scratch[neighbor] = c;
                if (!SameUvWinding(vertex, c, start)) return false;
            }
            int current = start;
            for (int i = 0; i < _degree[vertex]; i++)
            {
                int opposite = _scratch[_corners[Previous(current)]];
                if (opposite < 0 || _corners[opposite] != vertex ||
                    Vector3.Dot(_originalNormals[current / 3], _originalNormals[opposite / 3]) < limits.CreaseCosine)
                    return false;
                current = opposite;
                if (current == start) return i == _degree[vertex] - 1;
            }
            return false;
        }

        private bool CanCollapse(int from, int to, int stamp)
        {
            // The two faces on this edge must account for the entire shared link.
            // Collapsing a tetrahedron would leave two copies of the same triangle.
            if (_degree[from] == 3 && _degree[to] == 3) return false;
            for (int c = _first[to]; c >= 0; c = _next[c])
                _scratch[_corners[Next(c)]] = stamp;
            int common = 0;
            for (int c = _first[from]; c >= 0; c = _next[c])
            {
                int b = _corners[Next(c)], d = _corners[Previous(c)];
                if (_scratch[b] == stamp && ++common > 2) return false;
                if (b == to || d == to) continue;
                // Compare to the input face, so repeated collapses cannot accumulate winding drift.
                Vector3 normal = Normal(_vertices[to].Position, _vertices[b].Position,
                    _vertices[d].Position, limits.MinShape);
                if (Vector3.Dot(normal, _originalNormals[c / 3]) < limits.TurnCosine || !SameUvWinding(to, c, c))
                    return false;
            }
            return common == 2;
        }

        private bool SameUvWinding(int replacement, int corner, int reference)
        {
            int a = _corners[reference], b = _corners[Next(reference)], c = _corners[Previous(reference)];
            int u = _corners[Next(corner)], v = _corners[Previous(corner)];
            return Sign(_vertices[a].UV, _vertices[b].UV, _vertices[c].UV)
                == Sign(_vertices[replacement].UV, _vertices[u].UV, _vertices[v].UV)
                && (mesh.Uv1 is not { } uv || Sign(uv[a], uv[b], uv[c]) == Sign(uv[replacement], uv[u], uv[v]));

            static int Sign(Vector2 a, Vector2 b, Vector2 c) => Math.Sign(
                ((double)b.X - a.X) * ((double)c.Y - a.Y) - ((double)b.Y - a.Y) * ((double)c.X - a.X));
        }

        private void Reserve(int vertex)
        {
            _busy[vertex] = true;
            for (int c = _first[vertex]; c >= 0; c = _next[c])
                _busy[_corners[Next(c)]] = true;
        }

        private void ApplyCollapses()
        {
            int write = 0;
            for (int read = 0; read < _count; read += 3)
            {
                int a = _map[_corners[read]], b = _map[_corners[read + 1]], c = _map[_corners[read + 2]];
                if (a == b || b == c || a == c) continue;
                _originalNormals[write / 3] = _originalNormals[read / 3];
                _corners[write++] = a;
                _corners[write++] = b;
                _corners[write++] = c;
            }
            _count = write;
        }

        private Mesh Compact()
        {
            Array.Fill(_map, -1);
            var indices = new uint[_count];
            int count = 0;
            for (int i = 0; i < _count; i++)
            {
                int index = _corners[i];
                if (_map[index] < 0) _map[index] = count++;
                indices[i] = (uint)_map[index];
            }
            var vertices = new Vertex[count];
            var uv = mesh.Uv1 != null ? new Vector2[count] : null;
            for (int i = 0; i < _vertices.Length; i++)
            {
                if (_map[i] < 0) continue;
                vertices[_map[i]] = _vertices[i];
                if (uv != null) uv[_map[i]] = mesh.Uv1![i];
            }
            return new(vertices, indices) { Surface = mesh.Surface, Material = mesh.Material, Maps = mesh.Maps, Uv1 = uv };
        }

        // Compute in double precision across the full float coordinate range. Treat
        // a near-collinear result as unusable for a proposed replacement triangle.
        private static Vector3 Normal(Vector3 a, Vector3 b, Vector3 c, double minShape = 0)
        {
            double x = (double)b.X - a.X, y = (double)b.Y - a.Y, z = (double)b.Z - a.Z;
            double u = (double)c.X - a.X, v = (double)c.Y - a.Y, w = (double)c.Z - a.Z;
            double nx = y * w - z * v, ny = z * u - x * w, nz = x * v - y * u;
            double length = Math.Sqrt(nx * nx + ny * ny + nz * nz);
            if (length == 0) return default;
            if (minShape > 0)
            {
                double sides = x * x + y * y + z * z + u * u + v * v + w * w +
                    (x - u) * (x - u) + (y - v) * (y - v) + (z - w) * (z - w);
                // Ratio of doubled area to sum of squared sides, independent of model units.
                if (length < minShape * sides) return default;
            }
            return new((float)(nx / length), (float)(ny / length), (float)(nz / length));
        }
    }
}
