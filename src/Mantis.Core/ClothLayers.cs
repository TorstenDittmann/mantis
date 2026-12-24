using System.Numerics;
using System.Runtime.InteropServices;
using System.Runtime.Intrinsics;

namespace Mantis.Core;

/// <summary>
/// Keeps the layers of one cloth apart. It holds no state between ticks: everything follows from where the points are
/// and how fast they move, so a saved cloth continues exactly.
/// </summary>
/// <remarks>
/// Two layers can touch in two ways, a point on a triangle or an edge across an edge. For each such pair that is close,
/// the line between their nearest places at the start of a solver step tells which side is which, and the step may not
/// take them past each other along it. Where layers cross all the same, because the targets do or something squeezed the
/// cloth, holding both sides would keep the knot. Those places are let go and drawn toward the end of the crossing.
/// </remarks>
internal sealed class ClothLayers
{
    // How fast layers that are too close move apart, in units per second. Faster would throw them.
    private const float Recover = .4f;
    private const int Passes = 3, MostPasses = 16;

    // Point A against the triangle B, C, D, or the edge A, B against the edge C, D.
    // Where the edge A, B passes through the triangle C, D, E.
    private readonly record struct Knot(int Edge, int C, int D, int E, Vector4 Share, float Along, Vector3 Pull);
    private readonly record struct Pair(int A, int B, int C, int D, float Room, bool Edges);
    private readonly record struct Touch(int A, int B, int C, int D, Vector3 Way, Vector4 Share, float Apart);
    // The upper corner is negated, so that one comparison finds out whether two boxes are apart.
    private readonly record struct Box(Vector128<float> Low, Vector128<float> High)
    {
        public Box(Vector3 p, float far) : this((p - new Vector3(far)).AsVector128(), (-p - new Vector3(far)).AsVector128()) { }
        public static Box operator +(in Box a, in Box b) => new(Vector128.Min(a.Low, b.Low), Vector128.Min(a.High, b.High));
        public static bool Apart(in Box a, in Box b) => Vector128.GreaterThanAny(a.Low, -b.High) || Vector128.GreaterThanAny(b.Low, -a.High);
    }
    // A patch of cloth: a leaf with some triangles and the points and edges that it answers for, or two smaller patches.
    private readonly record struct Patch(int Left, int Right, int Triangles, int TrianglesEnd, int Points, int PointsEnd, int Edges, int EdgesEnd, bool Whole);

    private readonly Vector3[] _rest;
    private readonly int[] _triangles;
    private readonly (int A, int B)[] _edges;
    // The corners across each edge, or -1.
    private readonly (int A, int B)[] _across;
    private readonly float _room, _friction, _widest, _beside;
    // How far each point may leave its way before the pairs count as old. Fine parts of a cut allow less.
    private readonly float[] _astray;
    // The piece each point belongs to, for cuts of several pieces.
    private readonly int[] _piece;
    // Parents come before their children. Points and edges are sorted by the leaf they belong to.
    private readonly Patch[] _patches;
    private readonly int[] _order;
    private readonly ulong[] _has;
    private readonly int _words;
    private readonly Box[] _boxes, _corners, _sides, _faces;
    // The directions of Facing that all triangles of a patch look along.
    private readonly uint[] _facing;
    private readonly List<Pair> _pairs = [];
    private readonly List<Touch> _touches = [];
    private readonly List<Knot> _knots = [];
    private readonly bool[] _knotted;
    private readonly float _untie;
    private bool _fresh;
    // The pairs cover points that go on as they did when the pairs were found, give or take a little, for some steps.
    private readonly Vector3[] _from;
    private readonly Vector128<float>[] _step, _way;
    private readonly float[] _far;
    private float _half;
    private int _age, _lasts, _left;
    private static readonly Vector3[] Facing = Directions();

    public ClothLayers(ClothDesign design, float room, float friction)
    {
        _rest = design.Points.ToArray();
        (_room, _friction, _beside) = (room, friction, 4 * room * room);
        var links = design.Links.Where(l => !l.Fold).ToArray();
        double sum = 0;
        foreach (var link in links) sum += link.Length;
        float length = (float)(sum / links.Length);
        (_widest, _untie) = (.8f * length, .1f * length);
        _knotted = new bool[_rest.Length];
        int count = _rest.Length;
        (_astray, _piece) = (new float[count], [.. Enumerable.Range(0, count)]);
        var meets = new int[count];
        foreach (var link in links)
        {
            foreach (int i in (ReadOnlySpan<int>)[link.A, link.B]) (_astray[i], meets[i]) = (_astray[i] + .15f * link.Length, meets[i] + 1);
            int a = Piece(link.A), b = Piece(link.B);
            _piece[Math.Max(a, b)] = Math.Min(a, b);
        }
        for (int i = 0; i < count; i++) (_astray[i], _piece[i]) = (_astray[i] / Math.Max(1, meets[i]), Piece(i));
        (_from, _step, _way, _far) = (new Vector3[count], new Vector128<float>[count], new Vector128<float>[count], new float[count]);

        var from = design.Triangles.ToArray();
        int[] triangles = [.. Enumerable.Range(0, from.Length / 3)];
        var beside = new Dictionary<(int, int), (int A, int B)>();
        for (int k = 0; k < from.Length; k++)
        {
            int a = from[k], b = from[k - k % 3 + (k + 1) % 3], c = from[k - k % 3 + (k + 2) % 3];
            var edge = a < b ? (a, b) : (b, a);
            beside[edge] = beside.TryGetValue(edge, out var other) ? (other.A, c) : (c, -1);
        }
        var center = new Vector3[triangles.Length];
        for (int t = 0; t < center.Length; t++) center[t] = _rest[from[3 * t]] + _rest[from[3 * t + 1]] + _rest[from[3 * t + 2]];
        var patches = new List<Patch>();
        var (points, edges) = (new List<int>(), new List<(int, int)>());
        var (ownsPoint, ownsEdge) = (new HashSet<int>(), new HashSet<(int, int)>());
        Split(0, triangles.Length);
        _patches = [.. patches];
        _triangles = [.. triangles.SelectMany(t => new[] { from[3 * t], from[3 * t + 1], from[3 * t + 2] })];
        (_order, _edges) = ([.. points], [.. edges]);
        _across = [.. _edges.Select(e => beside[e])];
        (_boxes, _facing) = (new Box[_patches.Length], new uint[_patches.Length]);
        (_corners, _sides, _faces) = (new Box[count], new Box[_edges.Length], new Box[triangles.Length]);
        _words = (count + 63) / 64;
        _has = new ulong[_words * _patches.Length];
        for (int n = _patches.Length - 1; n >= 0; n--)
        {
            var patch = _patches[n];
            for (int k = patch.Triangles; k < patch.TrianglesEnd; k++) _has[n * _words + _triangles[k] / 64] |= 1ul << _triangles[k] % 64;
        }

        int Piece(int i)
        {
            while (_piece[i] != i) i = _piece[i] = _piece[_piece[i]];
            return i;
        }

        int Split(int first, int end)
        {
            int at = patches.Count;
            patches.Add(default);
            bool whole = Whole(first, end);
            if (end - first <= 3)
            {
                var (p, e) = (points.Count, edges.Count);
                for (int k = first; k < end; k++)
                    for (int j = 0; j < 3; j++)
                    {
                        int a = from[3 * triangles[k] + j], b = from[3 * triangles[k] + (j + 1) % 3];
                        if (ownsPoint.Add(a)) points.Add(a);
                        var edge = a < b ? (a, b) : (b, a);
                        if (ownsEdge.Add(edge)) edges.Add(edge);
                    }
                patches[at] = new(-1, -1, 3 * first, 3 * end, p, points.Count, e, edges.Count, whole);
                return at;
            }
            Vector3 low = center[triangles[first]], high = low;
            for (int k = first; k < end; k++) (low, high) = (Low(low, center[triangles[k]]), High(high, center[triangles[k]]));
            var size = high - low;
            int axis = size.X >= size.Y && size.X >= size.Z ? 0 : size.Y >= size.Z ? 1 : 2;
            Array.Sort(triangles, first, end - first, Comparer<int>.Create((a, b) => center[a][axis] != center[b][axis] ? center[a][axis].CompareTo(center[b][axis]) : a.CompareTo(b)));
            int middle = (first + end) / 2, left = Split(first, middle), right = Split(middle, end);
            patches[at] = new(left, right, 3 * first, 3 * end, 0, 0, 0, 0, whole);
            return at;
        }

        // Whether one can walk from each triangle to each other one.
        bool Whole(int first, int end)
        {
            var root = new Dictionary<int, int>();
            int parts = 0;
            for (int k = first; k < end; k++)
                for (int j = 0; j < 3; j++)
                {
                    int p = from[3 * triangles[k] + j];
                    if (root.TryAdd(p, p)) parts++;
                    int a = Root(p), b = Root(from[3 * triangles[k]]);
                    if (a == b) continue;
                    root[a] = b;
                    parts--;
                }
            return parts == 1;

            int Root(int p)
            {
                while (root[p] != p) p = root[p] = root[root[p]];
                return p;
            }
        }
    }

    // The faces, edges and corners of a cube.
    private static Vector3[] Directions()
    {
        var all = new List<Vector3>();
        for (int x = -1; x <= 1; x++)
            for (int y = -1; y <= 1; y++)
                for (int z = -1; z <= 1; z++)
                    if ((x, y, z) != (0, 0, 0)) all.Add(RigidMath.Normalize(new Vector3(x, y, z)));
        return [.. all];
    }

    /// <summary>Start a tick. The pairs of the last one no longer count.</summary>
    public void Begin(int steps) => (_left, _lasts, _fresh) = (steps, 0, true);

    /// <summary>Keep the layers on their sides while the points move from <paramref name="start"/> to <paramref name="at"/>.</summary>
    /// <param name="mass">The share of a push that each point takes: 0 for attached points.</param>
    public void Part(Vector3[] start, Vector3[] at, float[] mass, float h)
    {
        if (_age >= _lasts || Astray(at)) Find(start, at);
        _age++;
        _left--;
        Untie(start, at, mass);
        _touches.Clear();
        foreach (ref readonly var pair in CollectionsMarshal.AsSpan(_pairs))
        {
            Vector128<float> a = start[pair.A].AsVector128(), b = start[pair.B].AsVector128(), c = start[pair.C].AsVector128(), d = start[pair.D].AsVector128();
            var share = pair.Edges ? Across(a, b, c, d) : Onto(a, b, c, d);
            var way = Sum(share, a, b, c, d).AsVector3();
            float apart = RigidMath.Length(way);
            if (!(apart > 1e-7f)) continue;
            way = RigidMath.Scale(way, 1 / apart);
            float keep = apart >= pair.Room ? pair.Room : MathF.Min(pair.Room, apart + Recover * h);
            // A push somewhere else can still bring a pair together, so keep those that end up near.
            if (RigidMath.Dot(way, Sum(share, at[pair.A], at[pair.B], at[pair.C], at[pair.D])) > 2 * keep) continue;
            _touches.Add(new(pair.A, pair.B, pair.C, pair.D, way, share, keep));
        }
        var touches = CollectionsMarshal.AsSpan(_touches);
        // A few passes give layers their room. More follow only while some are about to pass each other.
        float worst = 1;
        for (int pass = 0; pass < (worst > .5f ? MostPasses : Passes) && worst > 0; pass++)
        {
            worst = 0;
            for (int k = 0; k < touches.Length; k++) worst = MathF.Max(worst, Push(touches[pass % 2 == 0 ? k : touches.Length - 1 - k], start, at, mass, pass == 0));
        }
    }

    // Returns how much of its room the pair had lost.
    private float Push(in Touch t, ReadOnlySpan<Vector3> start, Vector3[] at, float[] mass, bool grip)
    {
        var between = Sum(t.Share, at[t.A], at[t.B], at[t.C], at[t.D]);
        float push = t.Apart - RigidMath.Dot(t.Way, between);
        if (!(push > 0)) return 0;
        float a = mass[t.A] * t.Share.X, b = mass[t.B] * t.Share.Y, c = mass[t.C] * t.Share.Z, d = mass[t.D] * t.Share.W;
        float all = a * t.Share.X + b * t.Share.Y + c * t.Share.Z + d * t.Share.W;
        if (!(all > 1e-6f)) return 0;
        var move = RigidMath.Scale(t.Way, push);
        if (grip && _friction > 0)
        {
            var slide = between - Sum(t.Share, start[t.A], start[t.B], start[t.C], start[t.D]);
            slide -= RigidMath.Scale(t.Way, RigidMath.Dot(slide, t.Way));
            float slid = RigidMath.Length(slide);
            if (slid > 0) move -= RigidMath.Scale(slide, MathF.Min(1, _friction * push / slid));
        }
        move = RigidMath.Scale(move, 1 / all);
        at[t.A] += RigidMath.Scale(move, a);
        at[t.B] += RigidMath.Scale(move, b);
        at[t.C] += RigidMath.Scale(move, c);
        at[t.D] += RigidMath.Scale(move, d);
        return push / t.Apart;
    }

    private static Vector3 Sum(Vector4 share, Vector3 a, Vector3 b, Vector3 c, Vector3 d) =>
        Sum(share, a.AsVector128(), b.AsVector128(), c.AsVector128(), d.AsVector128()).AsVector3();

    private static Vector128<float> Sum(Vector4 share, Vector128<float> a, Vector128<float> b, Vector128<float> c, Vector128<float> d) =>
        a * share.X + b * share.Y + c * share.Z + d * share.W;

    // The same order of additions as RigidMath, so that it rounds alike everywhere.
    private static float Dot(Vector128<float> a, Vector128<float> b)
    {
        var product = a * b;
        return product.ToScalar() + product.GetElement(1) + product.GetElement(2);
    }

    private bool Astray(ReadOnlySpan<Vector3> at)
    {
        for (int i = 0; i < at.Length; i++)
        {
            var off = at[i] - _from[i] - RigidMath.Scale(_step[i].AsVector3(), _age + 1);
            if (RigidMath.Dot(off, off) > _astray[i] * _astray[i]) return true;
        }
        return false;
    }

    // Find what can touch in the next steps. Points that move alike cannot meet, so a cloth that is carried along costs little.
    private void Find(ReadOnlySpan<Vector3> start, ReadOnlySpan<Vector3> next)
    {
        _pairs.Clear();
        Vector3 drift = Vector3.Zero, middle = Vector3.Zero;
        for (int i = 0; i < start.Length; i++)
        {
            (_from[i], _step[i]) = (start[i], (next[i] - start[i]).AsVector128());
            drift += next[i] - start[i];
            middle += start[i];
        }
        (drift, middle) = (RigidMath.Scale(drift, 1f / start.Length), RigidMath.Scale(middle, 1f / start.Length));
        // The turn of the cloth as a whole. Points that are close to each other share nearly all of it.
        var spin = Vector3.Zero;
        var inertia = Mat3.Zero;
        for (int i = 0; i < start.Length; i++)
        {
            var arm = start[i] - middle;
            spin += RigidMath.Cross(arm, _step[i].AsVector3() - drift);
            inertia += Mat3.Diagonal(1, 1, 1) * RigidMath.Dot(arm, arm) - Mat3.Outer(arm, arm);
        }
        spin = inertia.Inverse().Transform(spin);
        float turning = RigidMath.Length(spin);
        // A flat turn is not told apart from noise when all points lie on a line.
        if (!(turning < .2f)) (spin, turning) = (default, 0);
        float fastest = 0;
        for (int i = 0; i < start.Length; i++) fastest = MathF.Max(fastest, _far[i] = RigidMath.Length(_step[i].AsVector3() - drift - RigidMath.Cross(spin, start[i] - middle)));
        if (_fresh)
        {
            _knots.Clear();
            Array.Clear(_knotted);
        }
        // Fast cloth looks again sooner.
        (_age, _lasts) = (0, Math.Clamp((int)(2 * _widest / MathF.Max(fastest, 1e-9f)), 1, Math.Max(1, _left)));
        _half = .5f * _lasts;
        // Halfway through, nothing is farther off than half its own way.
        for (int i = 0; i < start.Length; i++) (_way[i], _far[i]) = (start[i].AsVector128() + _step[i] * _half, _half * _far[i] + (1 + 2 * _half * turning) * (.5f * _room + _astray[i]));
        for (int i = 0; i < start.Length; i++) _corners[i] = new(_way[i].AsVector3(), _far[i]);
        for (int e = 0; e < _edges.Length; e++) _sides[e] = _corners[_edges[e].A] + _corners[_edges[e].B];
        for (int t = 0; t < _faces.Length; t++) _faces[t] = _corners[_triangles[3 * t]] + _corners[_triangles[3 * t + 1]] + _corners[_triangles[3 * t + 2]];

        for (int n = _patches.Length - 1; n >= 0; n--)
        {
            ref readonly var patch = ref _patches[n];
            if (patch.Left >= 0)
            {
                _boxes[n] = _boxes[patch.Left] + _boxes[patch.Right];
                _facing[n] = _facing[patch.Left] & _facing[patch.Right];
                continue;
            }
            var box = _faces[patch.Triangles / 3];
            uint facing = ~0u >> 32 - Facing.Length;
            for (int k = patch.Triangles; k < patch.TrianglesEnd; k += 3)
            {
                Vector3 a = _way[_triangles[k]].AsVector3(), b = _way[_triangles[k + 1]].AsVector3(), c = _way[_triangles[k + 2]].AsVector3();
                box += _faces[k / 3];
                var normal = RigidMath.Cross(b - a, c - a);
                float least = .25f * RigidMath.Length(normal);
                for (int d = 0; d < Facing.Length; d++) if (!(RigidMath.Dot(normal, Facing[d]) > least)) facing &= ~(1u << d);
            }
            (_boxes[n], _facing[n]) = (box, facing);
        }
        Within(0);
        _fresh = false;
        if (_knots.Count > 0) _pairs.RemoveAll(p => p.Edges
            ? (_knotted[p.A] || _knotted[p.B]) && (_knotted[p.C] || _knotted[p.D])
            : _knotted[p.A] && (_knotted[p.B] || _knotted[p.C] || _knotted[p.D]));
    }

    // A connected patch whose triangles all look to one side cannot touch itself.
    private void Within(int n)
    {
        ref readonly var patch = ref _patches[n];
        if (_facing[n] != 0 && patch.Whole) return;
        if (patch.Left < 0) Meet(patch, patch, true);
        else
        {
            Within(patch.Left);
            Within(patch.Right);
            Between(patch.Left, patch.Right);
        }
    }

    private void Between(int m, int n)
    {
        if (Box.Apart(_boxes[m], _boxes[n])) return;
        ref readonly var a = ref _patches[m];
        ref readonly var b = ref _patches[n];
        // Neither can two that hang together and look to the same side.
        if ((_facing[m] & _facing[n]) != 0 && a.Whole && b.Whole && Joined(m, n)) return;
        if (a.Left < 0 && b.Left < 0) Meet(a, b, false);
        else if (b.Left < 0 || a.Left >= 0 && a.TrianglesEnd - a.Triangles >= b.TrianglesEnd - b.Triangles)
        {
            Between(a.Left, n);
            Between(a.Right, n);
        }
        else
        {
            Between(m, b.Left);
            Between(m, b.Right);
        }
    }

    private bool Joined(int m, int n)
    {
        for (int k = 0; k < _words; k++) if ((_has[m * _words + k] & _has[n * _words + k]) != 0) return true;
        return false;
    }

    private void Meet(in Patch m, in Patch n, bool same)
    {
        Land(m, n);
        if (!same) Land(n, m);
        if (_fresh)
        {
            Cross(m, n);
            if (!same) Cross(n, m);
        }
        for (int e = m.Edges; e < m.EdgesEnd; e++)
            for (int o = same ? e + 1 : n.Edges; o < n.EdgesEnd; o++)
            {
                if (Box.Apart(_sides[e], _sides[o])) continue;
                var (a, b) = _edges[e];
                var (c, d) = _edges[o];
                if (a == c || a == d || b == c || b == d || Beside(a, c) || Beside(a, d) || Beside(b, c) || Beside(b, d)) continue;
                float far = _room + MathF.Max(_astray[a], _astray[b]) + MathF.Max(_astray[c], _astray[d]) + _half * MathF.Max(Fastest(_step[a] - _step[c], _step[a] - _step[d], _step[b] - _step[c]), MathF.Sqrt(Dot(_step[b] - _step[d], _step[b] - _step[d])));
                var way = Sum(Across(_way[a], _way[b], _way[c], _way[d]), _way[a], _way[b], _way[c], _way[d]);
                if (Dot(way, way) <= far * far) Add(new(a, b, c, d, 0, true));
            }
    }

    // The points of one leaf on the triangles of another.
    private void Land(in Patch m, in Patch n)
    {
        for (int k = m.Points; k < m.PointsEnd; k++)
            for (int t = n.Triangles; t < n.TrianglesEnd; t += 3)
            {
                int p = _order[k];
                if (Box.Apart(_corners[p], _faces[t / 3])) continue;
                int a = _triangles[t], b = _triangles[t + 1], c = _triangles[t + 2];
                if (p == a || p == b || p == c || Beside(p, a) || Beside(p, b) || Beside(p, c)) continue;
                float far = _room + _astray[p] + MathF.Max(_astray[a], MathF.Max(_astray[b], _astray[c])) + _half * Fastest(_step[p] - _step[a], _step[p] - _step[b], _step[p] - _step[c]);
                var way = Sum(Onto(_way[p], _way[a], _way[b], _way[c]), _way[p], _way[a], _way[b], _way[c]);
                if (Dot(way, way) <= far * far) Add(new(p, a, b, c, 0, false));
            }
    }

    // The edges of one leaf that pass through the triangles of another.
    private void Cross(in Patch m, in Patch n)
    {
        for (int e = m.Edges; e < m.EdgesEnd; e++)
            for (int t = n.Triangles; t < n.TrianglesEnd; t += 3)
            {
                if (Box.Apart(_sides[e], _faces[t / 3])) continue;
                var (a, b) = _edges[e];
                int c = _triangles[t], d = _triangles[t + 1], f = _triangles[t + 2];
                if (a == c || a == d || a == f || b == c || b == d || b == f) continue;
                Vector3 p = _from[a], q = _from[b], u = _from[c], v = _from[d], w = _from[f];
                var normal = RigidMath.Cross(v - u, w - u);
                float over = RigidMath.Dot(p - u, normal), under = RigidMath.Dot(q - u, normal);
                if (over > 0 == under > 0 || !(over - under != 0)) continue;
                float along = over / (over - under);
                var at = p + RigidMath.Scale(q - p, along);
                float x = RigidMath.Dot(RigidMath.Cross(w - v, at - v), normal), y = RigidMath.Dot(RigidMath.Cross(u - w, at - w), normal), z = RigidMath.Dot(RigidMath.Cross(v - u, at - u), normal);
                float all = x + y + z;
                if (!(x >= 0 && y >= 0 && z >= 0 && all > 0)) continue;
                // The crossing gets shorter fastest this way: Volino and Magnenat-Thalmann, "Resolving Surface Collisions
                // through Intersection Contour Minimization" (2006).
                var (face, edge, pull) = (RigidMath.Normalize(normal), RigidMath.Normalize(q - p), Vector3.Zero);
                float steep = RigidMath.Dot(edge, face);
                Toward(_across[e].A);
                Toward(_across[e].B);
                _knots.Add(new(e, c, d, f, new(x / all, y / all, z / all, 0), along, pull));
                _knotted[a] = _knotted[b] = _knotted[c] = _knotted[d] = _knotted[f] = true;

                void Toward(int corner)
                {
                    if (corner < 0) return;
                    var side = _from[corner] - p;
                    var line = RigidMath.Normalize(RigidMath.Cross(face, RigidMath.Cross(edge, side)));
                    side -= RigidMath.Scale(edge, RigidMath.Dot(side, edge));
                    if (RigidMath.Dot(line, side) < 0) line = -line;
                    pull += line;
                    if (MathF.Abs(steep) > .05f) pull -= RigidMath.Scale(face, 2 * RigidMath.Dot(edge, line) / steep);
                }
            }
    }

    // Moves both sides without giving them speed.
    private void Untie(Vector3[] start, Vector3[] at, float[] mass)
    {
        foreach (ref readonly var knot in CollectionsMarshal.AsSpan(_knots))
        {
            var (a, b) = _edges[knot.Edge];
            var pull = RigidMath.Scale(knot.Pull, _untie / MathF.Sqrt(RigidMath.Dot(knot.Pull, knot.Pull) + .25f));
            Move(a, 1 - knot.Along);
            Move(b, knot.Along);
            Move(knot.C, -knot.Share.X);
            Move(knot.D, -knot.Share.Y);
            Move(knot.E, -knot.Share.Z);

            void Move(int i, float share)
            {
                var move = RigidMath.Scale(pull, .5f * share * mass[i]);
                start[i] += move;
                at[i] += move;
            }
        }
    }

    private static float Fastest(Vector128<float> a, Vector128<float> b, Vector128<float> c) => MathF.Sqrt(MathF.Max(Dot(a, a), MathF.Max(Dot(b, b), Dot(c, c))));

    // Cloth cannot fold back to this distance along itself: a bend that leaves the room takes half a circle.
    private bool Beside(int a, int b)
    {
        var way = _rest[a] - _rest[b];
        return RigidMath.Dot(way, way) < _beside && _piece[a] == _piece[b];
    }

    // Neighbors within one piece are closer than the room in the cut itself, where its points lie close. Pieces that do,
    // such as a lining, only keep the distance they have there.
    private void Add(in Pair pair)
    {
        Vector128<float> a = _rest[pair.A].AsVector128(), b = _rest[pair.B].AsVector128(), c = _rest[pair.C].AsVector128(), d = _rest[pair.D].AsVector128();
        var way = Sum(pair.Edges ? Across(a, b, c, d) : Onto(a, b, c, d), a, b, c, d);
        float cut = MathF.Sqrt(Dot(way, way));
        if (cut * cut < _beside && _piece[pair.A] == _piece[pair.D]) return;
        _pairs.Add(pair with { Room = MathF.Min(_room, .8f * cut) });
    }

    private static Vector3 Low(Vector3 a, Vector3 b) => new(MathF.Min(a.X, b.X), MathF.Min(a.Y, b.Y), MathF.Min(a.Z, b.Z));
    private static Vector3 High(Vector3 a, Vector3 b) => new(MathF.Max(a.X, b.X), MathF.Max(a.Y, b.Y), MathF.Max(a.Z, b.Z));

    // From the nearest place on the triangle a, b, c to the point p, as shares of the four points.
    private static Vector4 Onto(Vector128<float> p, Vector128<float> a, Vector128<float> b, Vector128<float> c)
    {
        Vector128<float> ab = b - a, ac = c - a, ap = p - a;
        float d1 = Dot(ab, ap), d2 = Dot(ac, ap);
        if (d1 <= 0 && d2 <= 0) return new(1, -1, 0, 0);
        var bp = p - b;
        float d3 = Dot(ab, bp), d4 = Dot(ac, bp);
        if (d3 >= 0 && d4 <= d3) return new(1, 0, -1, 0);
        float vc = d1 * d4 - d3 * d2;
        if (vc <= 0 && d1 >= 0 && d3 <= 0 && d1 - d3 > 0)
        {
            float t = d1 / (d1 - d3);
            return new(1, t - 1, -t, 0);
        }
        var cp = p - c;
        float d5 = Dot(ab, cp), d6 = Dot(ac, cp);
        if (d6 >= 0 && d5 <= d6) return new(1, 0, 0, -1);
        float vb = d5 * d2 - d1 * d6;
        if (vb <= 0 && d2 >= 0 && d6 <= 0 && d2 - d6 > 0)
        {
            float t = d2 / (d2 - d6);
            return new(1, t - 1, 0, -t);
        }
        float va = d3 * d6 - d5 * d4;
        if (va <= 0 && d4 - d3 >= 0 && d5 - d6 >= 0 && d4 - d3 + (d5 - d6) > 0)
        {
            float t = (d4 - d3) / (d4 - d3 + (d5 - d6));
            return new(1, 0, t - 1, -t);
        }
        float sum = va + vb + vc;
        if (!(sum > 0)) return new(1, -1, 0, 0);
        float v = vb / sum, w = vc / sum;
        return new(1, v + w - 1, -v, -w);
    }

    // From the nearest place on the edge c, d to the nearest one on the edge a, b, as shares of the four points.
    private static Vector4 Across(Vector128<float> a, Vector128<float> b, Vector128<float> c, Vector128<float> d)
    {
        Vector128<float> u = b - a, v = d - c, r = a - c;
        float uu = Dot(u, u), vv = Dot(v, v), uv = Dot(u, v), ur = Dot(u, r), vr = Dot(v, r);
        float s, t;
        if (!(uu > 0)) (s, t) = (0, vv > 0 ? Math.Clamp(vr / vv, 0, 1) : 0);
        else if (!(vv > 0)) (s, t) = (Math.Clamp(-ur / uu, 0, 1), 0);
        else
        {
            float square = uu * vv - uv * uv;
            // Parallel edges are nearest all along. Any place will do.
            s = square > 1e-6f * uu * vv ? Math.Clamp((uv * vr - ur * vv) / square, 0, 1) : 0;
            t = (uv * s + vr) / vv;
            if (t < 0) (s, t) = (Math.Clamp(-ur / uu, 0, 1), 0);
            else if (t > 1) (s, t) = (Math.Clamp((uv - ur) / uu, 0, 1), 1);
        }
        return new(1 - s, s, t - 1, -t);
    }
}
