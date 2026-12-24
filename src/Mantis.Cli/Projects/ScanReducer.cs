using System.Numerics;
using Mantis.Rendering;
using Point = Mantis.Rendering.ScanGeometry.Point;

namespace Mantis.Cli;

/// <summary>
/// Coarser levels of one part of a scan. It removes one vertex at a time by moving it onto a neighbour, the cheapest one
/// first. Unlike <see cref="MeshReducer"/> it works on positions and carries the texture coordinates along, so the seams
/// of an automatic unwrap, which run all over a scan, get simpler as well.
/// </summary>
internal sealed class ScanReducer
{
    private const int MaxValence = 64;
    // A texture that slides by one unit counts like a surface that moves by a quarter of it.
    private const double SlideWeight = 1 / 16.0;

    private const double SpikeWeight = 4;

    private readonly record struct Double3(double X, double Y, double Z)
    {
        public static Double3 operator +(Double3 a, Double3 b) => new(a.X + b.X, a.Y + b.Y, a.Z + b.Z);
        public static Double3 operator -(Double3 a, Double3 b) => new(a.X - b.X, a.Y - b.Y, a.Z - b.Z);
        public static Double3 operator *(Double3 a, double f) => new(a.X * f, a.Y * f, a.Z * f);
        public double Dot(Double3 o) => X * o.X + Y * o.Y + Z * o.Z;
        public Double3 Cross(Double3 o) => new(Y * o.Z - Z * o.Y, Z * o.X - X * o.Z, X * o.Y - Y * o.X);
        public double Length => Math.Sqrt(Dot(this));
    }

    // Weighted squared distances to planes, all relative to the origin of the part.
    private struct Quadric
    {
        private double _xx, _xy, _xz, _yy, _yz, _zz, _x, _y, _z, _w;

        public void Add(Double3 n, Double3 point, double weight)
        {
            double d = -n.Dot(point);
            _xx += weight * n.X * n.X; _xy += weight * n.X * n.Y; _xz += weight * n.X * n.Z;
            _yy += weight * n.Y * n.Y; _yz += weight * n.Y * n.Z; _zz += weight * n.Z * n.Z;
            _x += weight * n.X * d; _y += weight * n.Y * d; _z += weight * n.Z * d;
            _w += weight * d * d;
        }

        public void Add(in Quadric o)
        {
            _xx += o._xx; _xy += o._xy; _xz += o._xz; _yy += o._yy; _yz += o._yz; _zz += o._zz;
            _x += o._x; _y += o._y; _z += o._z; _w += o._w;
        }

        public readonly double At(Double3 p) => Math.Max(0, p.X * (_xx * p.X + 2 * (_xy * p.Y + _xz * p.Z + _x))
            + p.Y * (_yy * p.Y + 2 * (_yz * p.Z + _y)) + p.Z * (_zz * p.Z + 2 * _z) + _w);
    }

    // Order of removal. The last fields make it independent of the queue.
    private readonly record struct Rank(double Cost, int From) : IComparable<Rank>
    {
        public int CompareTo(Rank o) => Cost != o.Cost ? Cost.CompareTo(o.Cost) : From.CompareTo(o.From);
    }

    private readonly Point[] _wedges;
    private readonly int[] _positionOf, _corners;
    private readonly int[] _source;
    private readonly Double3[] _positions;
    private readonly Vector2[] _uvs;
    private readonly bool[] _fixed, _dead;
    private readonly List<int>[] _faces;
    private readonly Quadric[] _quadrics;
    private readonly double[] _areas;
    private readonly int[] _versions;
    private readonly double _step, _unitsPerUv, _area;
    private readonly PriorityQueue<(int From, int To, int Version), Rank> _queue = new();
    private int _alive;

    public ScanReducer(Point[] points, int[] corners, int[] ids, bool[] shared, float step, Vector2 uvMin, Vector2 uvSize)
    {
        _step = step;
        _corners = new int[corners.Length];
        var wedges = new Dictionary<int, int>();
        var positions = new Dictionary<int, int>();
        var global = new List<int>();
        for (int i = 0; i < corners.Length; i++)
            if (!wedges.TryGetValue(corners[i], out _corners[i]))
            {
                wedges.Add(corners[i], _corners[i] = global.Count);
                global.Add(corners[i]);
            }
        _wedges = [.. global.Select(i => points[i])];
        _positionOf = new int[_wedges.Length];
        var origin = _wedges[0];
        var place = new List<Double3>();
        var pinned = new List<bool>();
        for (int i = 0; i < _wedges.Length; i++)
            if (!positions.TryGetValue(ids[global[i]], out _positionOf[i]))
            {
                positions.Add(ids[global[i]], _positionOf[i] = place.Count);
                place.Add(new Double3((double)_wedges[i].X - origin.X, (double)_wedges[i].Y - origin.Y, (double)_wedges[i].Z - origin.Z) * step);
                pinned.Add(shared[ids[global[i]]]);
            }
        _positions = [.. place];
        _fixed = [.. pinned];
        _uvs = [.. _wedges.Select(w => uvMin + uvSize * new Vector2(w.Uv & 0xffff, w.Uv >> 16) / 65535)];
        _source = (int[])_corners.Clone();
        _alive = corners.Length / 3;
        _dead = new bool[_alive];
        _faces = [.. _positions.Select(static _ => new List<int>(8))];
        _quadrics = new Quadric[_positions.Length];
        _areas = new double[_positions.Length];
        _versions = new int[_positions.Length];

        double surface = 0, chart = 0;
        for (int t = 0; t < _alive; t++)
        {
            var (a, b, c) = (P(t, 0), P(t, 1), P(t, 2));
            var normal = (_positions[b] - _positions[a]).Cross(_positions[c] - _positions[a]);
            double twice = normal.Length;
            surface += twice;
            chart += Math.Abs(Area(_uvs[W(t, 0)], _uvs[W(t, 1)], _uvs[W(t, 2)]));
            foreach (int p in (ReadOnlySpan<int>)[a, b, c])
            {
                _faces[p].Add(t);
                _quadrics[p].Add(normal * (1 / twice), _positions[a], twice / 6);
                _areas[p] += twice / 6;
            }
        }
        _unitsPerUv = chart > 0 ? Math.Sqrt(surface / chart) : 0;
        _area = surface / 2 / _positions.Length;
        HoldEdges();
    }

    private int W(int face, int corner) => _corners[face * 3 + corner];
    private int P(int face, int corner) => _positionOf[_corners[face * 3 + corner]];
    private static double Area(Vector2 a, Vector2 b, Vector2 c) => ((double)b.X - a.X) * ((double)c.Y - a.Y) - ((double)b.Y - a.Y) * ((double)c.X - a.X);

    // Open edges and seams also resist sideways movement, and an edge with more than two faces does not move at all.
    private void HoldEdges()
    {
        var edges = new Dictionary<(int, int), (int Face, int Corner, int Count)>();
        for (int t = 0; t < _alive; t++)
            for (int c = 0; c < 3; c++)
            {
                int a = P(t, c), b = P(t, (c + 1) % 3);
                var key = a < b ? (a, b) : (b, a);
                if (!edges.TryGetValue(key, out var known))
                {
                    edges.Add(key, (t, c, 1));
                    continue;
                }
                edges[key] = known with { Count = known.Count + 1 };
                if (known.Count > 1) _fixed[a] = _fixed[b] = true;
                int wa = W(t, c), wb = W(t, (c + 1) % 3), ka = W(known.Face, known.Corner), kb = W(known.Face, (known.Corner + 1) % 3);
                if (_positionOf[ka] != a) (ka, kb) = (kb, ka);
                // Two faces that run along the edge in the same direction do not belong together.
                else _fixed[a] = _fixed[b] = true;
                if (wa != ka || wb != kb)
                {
                    Hold(t, a, b, .25);
                    Hold(known.Face, a, b, .25);
                }
            }
        foreach (var ((a, b), (face, _, count)) in edges)
            if (count == 1) Hold(face, a, b, 1);

        void Hold(int face, int a, int b, double weight)
        {
            var along = _positions[b] - _positions[a];
            var normal = (_positions[P(face, 1)] - _positions[P(face, 0)]).Cross(_positions[P(face, 2)] - _positions[P(face, 0)]);
            var side = along.Cross(normal);
            double length = side.Length;
            if (length == 0) return;
            weight *= along.Dot(along);
            _quadrics[a].Add(side * (1 / length), _positions[a], weight);
            _quadrics[b].Add(side * (1 / length), _positions[a], weight);
        }
    }

    public ScanGeometry.Level[] Levels(float[] ratios, CancellationToken token)
    {
        int source = _alive;
        var levels = new List<ScanGeometry.Level> { Take(0) };
        if (ratios.Length == 0) return [.. levels];
        for (int p = 0; p < _positions.Length; p++) Offer(p);
        foreach (float ratio in ratios)
        {
            int before = levels[^1].Indices.Length / 3;
            Reduce(Math.Max(1, (int)MathF.Round(source * ratio)), token);
            // A level that saves next to nothing costs more than it brings.
            if (_alive > before * .9f) continue;
            float error = (float)Deviation(token);
            levels.Add(Take(MathF.Max(error, MathF.Max(levels[^1].Error * 1.001f, (float)_step))));
        }
        return [.. levels];
    }

    private void Reduce(int target, CancellationToken token)
    {
        for (int i = 0; _alive > target && _queue.TryDequeue(out var move, out _); i++)
        {
            if ((i & 1023) == 0) token.ThrowIfCancellationRequested();
            if (move.Version != _versions[move.From]) continue;
            Collapse(move.From, move.To);
        }
    }

    // Queue the best move of a position, and forget the one before.
    private void Offer(int from)
    {
        _versions[from]++;
        if (_fixed[from] || _faces[from].Count is 0 or > MaxValence) return;
        Span<int> around = stackalloc int[MaxValence * 2], counts = stackalloc int[MaxValence * 2];
        int n = Neighbours(from, around, counts), open = 0;
        for (int i = 0; i < n; i++)
            if (counts[i] == 1) open++;
            else if (counts[i] > 2) return;
        // An open border passes a position once. Two borders that touch there must not come apart.
        if (open is not (0 or 2)) return;
        int best = -1;
        double cost = double.PositiveInfinity;
        for (int i = 0; i < n; i++)
        {
            if (counts[i] != (open == 0 ? 2 : 1)) continue;
            double found = Cost(from, around[i], counts[i], around[..n]);
            if (found < cost || found == cost && around[i] < best) (best, cost) = (around[i], found);
        }
        if (best >= 0 && double.IsFinite(cost)) _queue.Enqueue((from, best, _versions[from]), new(cost, from));
    }

    private int Neighbours(int position, Span<int> found, Span<int> counts)
    {
        int n = 0;
        foreach (int t in _faces[position])
            for (int c = 0; c < 3; c++)
            {
                int other = P(t, c);
                if (other == position) continue;
                int at = found[..n].IndexOf(other);
                if (at < 0) (found[n], counts[n++]) = (other, 1);
                else counts[at]++;
            }
        return n;
    }

    // Which wedge of the target each wedge of a position becomes. The faces on the edge between them decide.
    private int Pairs(int from, int to, Span<(int From, int To)> pairs)
    {
        int n = 0;
        foreach (int t in _faces[from])
        {
            int a = -1, b = -1;
            for (int c = 0; c < 3; c++)
                if (P(t, c) == from) a = W(t, c);
                else if (P(t, c) == to) b = W(t, c);
            if (b < 0) continue;
            for (int i = 0; i < n; i++)
                if (pairs[i].From == a)
                {
                    if (pairs[i].To != b) return -1;
                    a = -1;
                    break;
                }
            if (a >= 0) pairs[n++] = (a, b);
        }
        return n;
    }

    private double Cost(int from, int to, int edgeFaces, ReadOnlySpan<int> around)
    {
        const double Never = double.PositiveInfinity;
        if (_alive <= edgeFaces || _faces[to].Count + _faces[from].Count > MaxValence) return Never;
        // Only the faces on the edge may connect both ends, or the result would touch itself.
        Span<int> other = stackalloc int[MaxValence * 2], counts = stackalloc int[MaxValence * 2];
        int n = Neighbours(to, other, counts), common = 0;
        foreach (int p in around)
            if (other[..n].Contains(p)) common++;
        if (common != edgeFaces) return Never;
        Span<(int From, int To)> pairs = stackalloc (int, int)[2];
        int count = Pairs(from, to, pairs);
        if (count < 1) return Never;

        var (old, target) = (_positions[from], _positions[to]);
        Span<double> near = [Never, Never], slide = [0, 0];
        foreach (int t in _faces[from])
        {
            int corner = P(t, 0) == from ? 0 : P(t, 1) == from ? 1 : 2;
            int b = W(t, (corner + 1) % 3), c = W(t, (corner + 2) % 3), wedge = W(t, corner);
            if (_positionOf[b] == to || _positionOf[c] == to) continue;
            int pair = pairs[0].From == wedge ? 0 : count > 1 && pairs[1].From == wedge ? 1 : -1;
            if (pair < 0) return Never;
            int moved = pairs[pair].To;
            var (pb, pc) = (_positions[_positionOf[b]], _positions[_positionOf[c]]);
            Double3 before = (pb - old).Cross(pc - old), after = (pb - target).Cross(pc - target);
            double lengthBefore = before.Length, lengthAfter = after.Length;
            if (!(before.Dot(after) > .35 * lengthBefore * lengthAfter)) return Never;
            double Shape(double area, Double3 p) => area / ((pb - p).Dot(pb - p) + (pc - p).Dot(pc - p) + (pc - pb).Dot(pc - pb));
            double shape = Shape(lengthAfter, target);
            if (shape < .04 && shape < Shape(lengthBefore, old)) return Never;
            double chart = Area(_uvs[wedge], _uvs[b], _uvs[c]);
            if (chart != 0 && !(Area(_uvs[moved], _uvs[b], _uvs[c]) * chart > 0)) return Never;
            // Where the old position lies on the new face, and how far the texture is off there.
            double distance = Closest(old, target, pb, pc, out double u, out double v);
            if (distance >= near[pair]) continue;
            near[pair] = distance;
            var uv = _uvs[moved] * (float)(1 - u - v) + _uvs[b] * (float)u + _uvs[c] * (float)v;
            slide[pair] = Vector2.DistanceSquared(uv, _uvs[wedge]) * _unitsPerUv * _unitsPerUv;
        }
        var both = _quadrics[from];
        both.Add(_quadrics[to]);
        // Flat places have no error at all. Then short moves come first, which keeps the triangles even.
        // The planes weigh a place by its area, so a narrow spike would vanish first. The second term holds on to it.
        double lost = 0;
        foreach (double d in near) if (double.IsFinite(d)) lost = Math.Max(lost, d);
        return both.At(target) + _area * lost * SpikeWeight + _areas[from] * (Math.Max(slide[0], slide[1]) * SlideWeight + 1e-6 * (target - old).Dot(target - old));
    }

    private void Collapse(int from, int to)
    {
        Span<(int From, int To)> pairs = stackalloc (int, int)[2];
        int count = Pairs(from, to, pairs);
        foreach (int t in _faces[from])
        {
            if (P(t, 0) == to || P(t, 1) == to || P(t, 2) == to)
            {
                _dead[t] = true;
                _alive--;
                for (int c = 0; c < 3; c++)
                    if (P(t, c) != from) _faces[P(t, c)].Remove(t);
                continue;
            }
            for (int c = 0; c < 3; c++)
                if (P(t, c) == from) _corners[t * 3 + c] = count > 1 && pairs[1].From == W(t, c) ? pairs[1].To : pairs[0].To;
            _faces[to].Add(t);
        }
        _faces[from].Clear();
        _versions[from]++;
        _quadrics[to].Add(_quadrics[from]);
        _areas[to] += _areas[from];
        Span<int> around = stackalloc int[MaxValence * 2], counts = stackalloc int[MaxValence * 2];
        int n = Neighbours(to, around, counts);
        Offer(to);
        for (int i = 0; i < n; i++) Offer(around[i]);
    }

    /// <summary>The closest point of a triangle as weights of its second and third corner, and the squared distance to it.</summary>
    private static double Closest(Double3 p, Double3 a, Double3 b, Double3 c, out double u, out double v)
    {
        // Ericson, Real-Time Collision Detection, 5.1.5.
        Double3 ab = b - a, ac = c - a, ap = p - a, bp = p - b, cp = p - c;
        double d1 = ab.Dot(ap), d2 = ac.Dot(ap), d3 = ab.Dot(bp), d4 = ac.Dot(bp), d5 = ab.Dot(cp), d6 = ac.Dot(cp);
        double va = d3 * d6 - d5 * d4, vb = d5 * d2 - d1 * d6, vc = d1 * d4 - d3 * d2;
        if (d1 <= 0 && d2 <= 0) (u, v) = (0, 0);
        else if (d3 >= 0 && d4 <= d3) (u, v) = (1, 0);
        else if (d6 >= 0 && d5 <= d6) (u, v) = (0, 1);
        else if (vc <= 0 && d1 >= 0 && d3 <= 0) (u, v) = (d1 / (d1 - d3), 0);
        else if (vb <= 0 && d2 >= 0 && d6 <= 0) (u, v) = (0, d2 / (d2 - d6));
        else if (va <= 0 && d4 - d3 >= 0 && d5 - d6 >= 0)
        {
            v = (d4 - d3) / (d4 - d3 + (d5 - d6));
            u = 1 - v;
        }
        else
        {
            double all = 1 / (va + vb + vc);
            (u, v) = (vb * all, vc * all);
        }
        var off = a + ab * u + ac * v - p;
        return off.Dot(off);
    }

    // The largest distance from a source vertex or the middle of a source triangle to the current surface.
    private double Deviation(CancellationToken token)
    {
        var faces = Enumerable.Range(0, _dead.Length).Where(t => !_dead[t]).ToArray();
        var tree = new Tree(this, faces);
        double worst = 0;
        var moved = new HashSet<int>();
        for (int i = 0; i < _source.Length; i++)
        {
            int p = _positionOf[_source[i]];
            if (_faces[p].Count == 0 && moved.Add(p)) worst = Math.Max(worst, tree.Distance(_positions[p], worst));
        }
        token.ThrowIfCancellationRequested();
        for (int t = 0; t < _dead.Length; t++)
            if (_dead[t])
                worst = Math.Max(worst, tree.Distance((_positions[_positionOf[_source[t * 3]]] + _positions[_positionOf[_source[t * 3 + 1]]]
                    + _positions[_positionOf[_source[t * 3 + 2]]]) * (1 / 3.0), worst));
        return Math.Sqrt(worst);
    }

    private sealed class Tree
    {
        private const int Leaf = 4;
        private readonly ScanReducer _owner;
        private readonly int[] _order;
        private readonly (Double3 Min, Double3 Max)[] _boxes;

        public Tree(ScanReducer owner, int[] faces)
        {
            (_owner, _order) = (owner, faces);
            _boxes = new (Double3, Double3)[Math.Max(4, faces.Length * 4)];
            Build(0, 0, faces.Length);
        }

        private Double3 Corner(int face, int corner) => _owner._positions[_owner.P(face, corner)];

        private void Build(int node, int from, int to)
        {
            Double3 min = new(double.MaxValue, double.MaxValue, double.MaxValue), max = min * -1;
            for (int i = from; i < to; i++)
                for (int c = 0; c < 3; c++)
                {
                    var p = Corner(_order[i], c);
                    min = new(Math.Min(min.X, p.X), Math.Min(min.Y, p.Y), Math.Min(min.Z, p.Z));
                    max = new(Math.Max(max.X, p.X), Math.Max(max.Y, p.Y), Math.Max(max.Z, p.Z));
                }
            _boxes[node] = (min, max);
            if (to - from <= Leaf) return;
            var size = max - min;
            Double3 axis = size.X >= size.Y && size.X >= size.Z ? new(1, 0, 0) : size.Y >= size.Z ? new(0, 1, 0) : new(0, 0, 1);
            var keys = new double[to - from];
            for (int i = from; i < to; i++) keys[i - from] = (Corner(_order[i], 0) + Corner(_order[i], 1) + Corner(_order[i], 2)).Dot(axis);
            var part = _order.AsSpan(from, keys.Length).ToArray();
            Array.Sort(keys, part);
            part.CopyTo(_order.AsSpan(from));
            int half = (from + to) / 2;
            Build(node * 2 + 1, from, half);
            Build(node * 2 + 2, half, to);
        }

        /// <summary>Squared distance to the surface. It may stop early below a value that does not matter.</summary>
        public double Distance(Double3 p, double enough)
        {
            double best = double.MaxValue;
            Visit(0, 0, _order.Length);
            return best;

            void Visit(int node, int from, int to)
            {
                if (best <= enough || Away(node) >= best) return;
                if (to - from <= Leaf)
                {
                    for (int i = from; i < to; i++)
                        best = Math.Min(best, Closest(p, Corner(_order[i], 0), Corner(_order[i], 1), Corner(_order[i], 2), out _, out _));
                    return;
                }
                int half = (from + to) / 2;
                if (Away(node * 2 + 1) <= Away(node * 2 + 2))
                {
                    Visit(node * 2 + 1, from, half);
                    Visit(node * 2 + 2, half, to);
                }
                else
                {
                    Visit(node * 2 + 2, half, to);
                    Visit(node * 2 + 1, from, half);
                }
            }

            double Away(int node)
            {
                var (min, max) = _boxes[node];
                double x = Math.Max(0, Math.Max(min.X - p.X, p.X - max.X)), y = Math.Max(0, Math.Max(min.Y - p.Y, p.Y - max.Y)),
                    z = Math.Max(0, Math.Max(min.Z - p.Z, p.Z - max.Z));
                return x * x + y * y + z * z;
            }
        }
    }

    // The current faces along a space-filling curve, with their vertices in the order of their first use.
    private ScanGeometry.Level Take(float error)
    {
        var faces = Enumerable.Range(0, _dead.Length).Where(t => !_dead[t]).ToArray();
        Double3 min = new(double.MaxValue, double.MaxValue, double.MaxValue), max = min * -1;
        foreach (var p in _positions)
        {
            min = new(Math.Min(min.X, p.X), Math.Min(min.Y, p.Y), Math.Min(min.Z, p.Z));
            max = new(Math.Max(max.X, p.X), Math.Max(max.Y, p.Y), Math.Max(max.Z, p.Z));
        }
        double scale = 1023 / Math.Max(1e-30, Math.Max(max.X - min.X, Math.Max(max.Y - min.Y, max.Z - min.Z)));
        var keys = Array.ConvertAll(faces, t =>
        {
            var p = ((_positions[P(t, 0)] + _positions[P(t, 1)] + _positions[P(t, 2)]) * (1 / 3.0) - min) * scale;
            return (Spread((uint)p.X) | Spread((uint)p.Y) << 1 | Spread((uint)p.Z) << 2, t);
        });
        Array.Sort(keys, faces);
        var numbers = new int[_wedges.Length];
        var points = new List<Point>();
        var indices = new int[faces.Length * 3];
        for (int i = 0; i < indices.Length; i++)
        {
            int wedge = W(faces[i / 3], i % 3);
            if (numbers[wedge] == 0)
            {
                points.Add(_wedges[wedge]);
                numbers[wedge] = points.Count;
            }
            indices[i] = numbers[wedge] - 1;
        }
        return new([.. points], indices, error);
    }

    /// <summary>Two free bits after each of the lowest ten, for the order along a space-filling curve.</summary>
    internal static uint Spread(uint v)
    {
        v = (v | v << 16) & 0x030000ff;
        v = (v | v << 8) & 0x0300f00f;
        v = (v | v << 4) & 0x030c30c3;
        return (v | v << 2) & 0x09249249;
    }
}
