using System.Numerics;
using System.Runtime.Intrinsics;
using static Mantis.Core.RigidMath;

namespace Mantis.Core;

/// <summary>
/// The shape of a soft body at rest: points inside a solid, joined into tetrahedra. Build it once and share it between any number of
/// bodies in a <see cref="SoftWorld"/>. The same input gives the same bits on every platform. See docs/soft-bodies.md.
/// </summary>
public sealed class SoftDesign
{
    public const int MaxPoints = 8192;

    // Four tetrahedra without a common point, so they can move at once. Spare places hold one that nothing can move.
    internal struct Quad
    {
        // Points A of the four, then B, C and D.
        public Lanes A, B, C, D;
        // The inverse of the edges from A at rest, by edge and axis.
        public Vector128<float> E00, E01, E02, E10, E11, E12, E20, E21, E22;
        // One over the volume, and how easily a unit of density changes that volume at rest.
        public Vector128<float> Volume, Ease;
    }

    [System.Runtime.CompilerServices.InlineArray(4)]
    internal struct Lanes
    {
        private int _first;
    }

    private readonly Vector3[] _points;
    private readonly int[] _tetrahedra, _triangles, _surface;
    // The shares of the mass, which add up to one.
    internal readonly float[] Share;
    internal readonly Quad[] Quads;
    // The volume of the tetrahedra alone, without the skin.
    internal readonly float Core;
    internal readonly ulong Hash;

    private SoftDesign(List<Vector3> points, List<int> tetrahedra, float spacing, float skin, float volume)
    {
        // Leave out points without a tetrahedron.
        var renumber = new int[points.Count];
        Array.Fill(renumber, -1);
        var kept = new List<Vector3>();
        _tetrahedra = new int[tetrahedra.Count];
        for (int i = 0; i < _tetrahedra.Length; i++)
        {
            ref int to = ref renumber[tetrahedra[i]];
            if (to < 0)
            {
                to = kept.Count;
                kept.Add(points[tetrahedra[i]]);
            }
            _tetrahedra[i] = to;
        }
        if (kept.Count > MaxPoints) throw new ArgumentException($"The body needs {kept.Count} points. Use a larger spacing for at most {MaxPoints}.", nameof(spacing));
        _points = [.. kept];
        (Spacing, Skin, Volume) = (spacing, skin, volume);

        // A face with a tetrahedron on one side only lies on the surface.
        var faces = new Dictionary<(int, int, int), (int A, int B, int C, int Times)>();
        Share = new float[_points.Length];
        for (int t = 0; t < _tetrahedra.Length; t += 4)
        {
            int a = _tetrahedra[t], b = _tetrahedra[t + 1], c = _tetrahedra[t + 2], d = _tetrahedra[t + 3];
            float size = Size(_points[a], _points[b], _points[c], _points[d]);
            Core += size;
            for (int k = 0; k < 4; k++) Share[_tetrahedra[t + k]] += size / 4;
            foreach (var (x, y, z) in (ReadOnlySpan<(int, int, int)>)[(a, c, b), (a, b, d), (a, d, c), (b, c, d)])
            {
                int low = Math.Min(x, Math.Min(y, z)), high = Math.Max(x, Math.Max(y, z));
                var key = (low, x + y + z - low - high, high);
                faces[key] = faces.TryGetValue(key, out var seen) ? seen with { Times = 2 } : (x, y, z, 1);
            }
        }
        for (int i = 0; i < Share.Length; i++) Share[i] /= Core;
        _triangles = [.. faces.Values.Where(f => f.Times == 1).SelectMany(f => (int[])[f.A, f.B, f.C])];
        _surface = [.. _triangles.Distinct().Order()];
        Quads = Pack();
        ulong hash = 14695981039346656037;
        void Mix(uint value) => hash = (hash ^ value) * 1099511628211;
        foreach (var p in _points)
            for (int axis = 0; axis < 3; axis++) Mix(BitConverter.SingleToUInt32Bits(p[axis]));
        foreach (int i in _tetrahedra) Mix((uint)i);
        Mix(BitConverter.SingleToUInt32Bits(skin));
        Hash = hash;
    }

    /// <summary>The points at rest, in the body's own space.</summary>
    public ReadOnlySpan<Vector3> Points => _points;

    /// <summary>Four points for each tetrahedron.</summary>
    public ReadOnlySpan<int> Tetrahedra => _tetrahedra;

    /// <summary>Three points for each triangle of the surface, counterclockwise from outside.</summary>
    public ReadOnlySpan<int> Triangles => _triangles;

    /// <summary>The points on the surface, in ascending order.</summary>
    public ReadOnlySpan<int> Surface => _surface;

    /// <summary>The volume at rest, in cubic world units, with the skin.</summary>
    public float Volume { get; }

    /// <summary>The distance between points that was asked for.</summary>
    public float Spacing { get; }

    /// <summary>How far the shape reaches beyond the points on its surface. Things stop at this distance from them.</summary>
    public float Skin { get; }

    /// <summary>A ball around the origin.</summary>
    /// <param name="spacing">The distance between points. A third of the radius gives about 90 points.</param>
    public static SoftDesign Ball(float radius, float spacing)
    {
        if (!(radius > 0 && float.IsFinite(radius))) throw new ArgumentOutOfRangeException(nameof(radius));
        return Fill(new CapsuleForm(0, radius), spacing, 4f / 3 * MathF.PI * radius * radius * radius);
    }

    /// <summary>A capsule that stands along Y. Its straight part is twice <paramref name="halfLength"/> long.</summary>
    public static SoftDesign Capsule(float halfLength, float radius, float spacing)
    {
        if (!(halfLength > 0 && float.IsFinite(halfLength))) throw new ArgumentOutOfRangeException(nameof(halfLength));
        if (!(radius > 0 && float.IsFinite(radius))) throw new ArgumentOutOfRangeException(nameof(radius));
        return Fill(new CapsuleForm(halfLength, radius), spacing, MathF.PI * radius * radius * (2 * halfLength + 4f / 3 * radius));
    }

    /// <summary>A box around the origin. It keeps its corners, unlike a box that comes from a mesh.</summary>
    public static SoftDesign Box(Vector3 halfSize, float spacing)
    {
        if (!Physics3D.Finite(halfSize) || !(MathF.Min(halfSize.X, MathF.Min(halfSize.Y, halfSize.Z)) > 0)) throw new ArgumentOutOfRangeException(nameof(halfSize));
        CheckSpacing(spacing);
        float skin = MathF.Min(.1f * spacing, .25f * MathF.Min(halfSize.X, MathF.Min(halfSize.Y, halfSize.Z)));
        var half = halfSize - new Vector3(skin);
        int Cells(float size) => Math.Max(1, (int)MathF.Min(MathF.Floor(2 * size / spacing + .5f), 1000));
        int nx = Cells(half.X), ny = Cells(half.Y), nz = Cells(half.Z);
        CheckCells(nx, ny, nz);
        Vector3 At(float x, float y, float z) => new(half.X * (2 * x / nx - 1), half.Y * (2 * y / ny - 1), half.Z * (2 * z / nz - 1));
        var points = new List<Vector3>();
        for (int z = 0; z <= nz; z++)
            for (int y = 0; y <= ny; y++)
                for (int x = 0; x <= nx; x++) points.Add(At(x, y, z));
        int Corner(int x, int y, int z) => (z * (ny + 1) + y) * (nx + 1) + x;
        var tetrahedra = new List<int>();
        Span<int> face = stackalloc int[4];
        for (int z = 0; z < nz; z++)
            for (int y = 0; y < ny; y++)
                for (int x = 0; x < nx; x++)
                {
                    int middle = points.Count;
                    points.Add(At(x + .5f, y + .5f, z + .5f));
                    for (int axis = 0; axis < 3; axis++)
                        for (int side = 0; side < 2; side++)
                        {
                            for (int k = 0; k < 4; k++)
                            {
                                int u = k is 1 or 2 ? 1 : 0, v = k >> 1;
                                face[k] = axis == 0 ? Corner(x + side, y + u, z + v) : axis == 1 ? Corner(x + v, y + side, z + u) : Corner(x + u, y + v, z + side);
                            }
                            // Neighbors split the face between them the same way, and the pattern alternates.
                            int from = (x + y + z + side) & 1;
                            Join(points, tetrahedra, middle, face[from], face[from + 1], face[from + 2]);
                            Join(points, tetrahedra, middle, face[from], face[from + 2], face[(from + 3) & 3]);
                        }
                }
        return new(points, tetrahedra, spacing, skin, 8 * halfSize.X * halfSize.Y * halfSize.Z);
    }

    /// <summary>
    /// Fill a closed triangle mesh, such as the model that is drawn. Shells may overlap, and triangles that share a place need not share a
    /// vertex. Parts thinner than the spacing get no points of their own and follow the nearest ones. Sharp edges come out blunt.
    /// </summary>
    public static SoftDesign FromMesh(ReadOnlySpan<Vector3> vertices, ReadOnlySpan<int> indices, float spacing)
    {
        var form = new MeshForm(new TriangleMesh(vertices, indices));
        if (!(form.Volume > 0)) throw new ArgumentException("Expected a closed mesh whose triangles run counterclockwise from outside.", nameof(indices));
        return Fill(form, spacing, form.Volume);
    }

    /// <summary>
    /// The tetrahedron around a place at rest, or the nearest one, as four points and their weights. The weighted sum of the points
    /// follows the body wherever it goes.
    /// </summary>
    public (int A, int B, int C, int D, Vector4 Weights) Bind(Vector3 place)
    {
        if (!Physics3D.Finite(place)) throw new ArgumentException("Expected a finite place.", nameof(place));
        int best = -1;
        float most = float.NegativeInfinity;
        Vector4 weights = default;
        // Look near the place first, and everywhere only when nothing is there.
        for (int pass = 0; pass < 2 && best < 0; pass++)
        for (int t = 0; t < _tetrahedra.Length; t += 4)
        {
            Vector3 a = _points[_tetrahedra[t]], b = _points[_tetrahedra[t + 1]], c = _points[_tetrahedra[t + 2]], d = _points[_tetrahedra[t + 3]];
            if (pass == 0 && Length(place - a) > 2 * Spacing) continue;
            float size = Size(a, b, c, d);
            var w = new Vector4(Size(place, b, c, d) / size, Size(a, place, c, d) / size, Size(a, b, place, d) / size, Size(a, b, c, place) / size);
            float least = MathF.Min(MathF.Min(w.X, w.Y), MathF.Min(w.Z, w.W));
            if (least > most) (most, best, weights) = (least, t, w);
            if (least >= 0) break;
        }
        return (_tetrahedra[best], _tetrahedra[best + 1], _tetrahedra[best + 2], _tetrahedra[best + 3], weights);
    }

    private static void CheckSpacing(float spacing)
    {
        if (!(spacing > 1e-4f && float.IsFinite(spacing))) throw new ArgumentOutOfRangeException(nameof(spacing), "Expected a positive spacing.");
    }

    private static void CheckCells(long x, long y, long z)
    {
        if (x * y * z > 4L * MaxPoints) throw new ArgumentException($"The spacing is too small for at most {MaxPoints} points.", "spacing");
    }

    private static float Size(Vector3 a, Vector3 b, Vector3 c, Vector3 d) => Dot(b - a, Cross(c - a, d - a)) / 6;

    private static void Join(List<Vector3> points, List<int> tetrahedra, int a, int b, int c, int d) =>
        tetrahedra.AddRange(Size(points[a], points[b], points[c], points[d]) > 0 ? [a, b, c, d] : [a, c, b, d]);

    // A body-centered lattice: cubes with a point at each corner and one in the middle. Its tetrahedra are all alike and nearly
    // regular. Those with their middle inside the shape stay, and their outer points move onto its surface.
    private static SoftDesign Fill(Form form, float spacing, float volume)
    {
        CheckSpacing(spacing);
        // Neighbors on the diagonal are .87 of a cube apart.
        float cell = spacing, skin = .1f * spacing;
        var size = form.Max - form.Min;
        int Cells(float length) => (int)MathF.Min(MathF.Ceiling(length / cell), 10000) + 2;
        int nx = Cells(size.X), ny = Cells(size.Y), nz = Cells(size.Z);
        CheckCells(nx - 2, ny - 2, nz - 2);
        var origin = Scale(form.Min + form.Max - new Vector3(nx * cell, ny * cell, nz * cell), .5f);
        var points = new List<Vector3>();
        for (int middle = 0; middle < 2; middle++)
            for (int z = 0; z <= nz; z++)
                for (int y = 0; y <= ny; y++)
                    for (int x = 0; x <= nx; x++) points.Add(origin + Scale(new Vector3(x, y, z) + new Vector3(.5f * middle), cell));
        int At(int middle, int x, int y, int z) => ((middle * (nz + 1) + z) * (ny + 1) + y) * (nx + 1) + x;
        var tetrahedra = new List<int>();
        Span<int> ring = stackalloc int[4];
        for (int z = 0; z < nz; z++)
            for (int y = 0; y < ny; y++)
                for (int x = 0; x < nx; x++)
                    for (int axis = 0; axis < 3; axis++)
                    {
                        int a = At(1, x, y, z), b = axis == 0 ? At(1, x + 1, y, z) : axis == 1 ? At(1, x, y + 1, z) : At(1, x, y, z + 1);
                        if ((axis == 0 ? x + 1 == nx : axis == 1 ? y + 1 == ny : z + 1 == nz)) continue;
                        for (int k = 0; k < 4; k++)
                        {
                            int u = k is 1 or 2 ? 1 : 0, v = k >> 1;
                            ring[k] = axis == 0 ? At(0, x + 1, y + u, z + v) : axis == 1 ? At(0, x + v, y + 1, z + u) : At(0, x + u, y + v, z + 1);
                        }
                        for (int k = 0; k < 4; k++)
                        {
                            int c = ring[k], d = ring[(k + 1) & 3];
                            if (form.Inside(Scale(points[a] + points[b] + points[c] + points[d], .25f))) Join(points, tetrahedra, a, b, c, d);
                        }
                    }
        if (tetrahedra.Count == 0) throw new ArgumentException("The shape is thinner than the spacing everywhere. Use a smaller one.", nameof(spacing));
        Shrink(form, points, tetrahedra, skin, cell);
        return new(points, tetrahedra, spacing, skin, volume);
    }

    // Move the outer points onto the surface, less the skin, and even out the rest, but never at the price of a flat tetrahedron.
    private static void Shrink(Form form, List<Vector3> points, List<int> tetrahedra, float skin, float cell)
    {
        var around = new List<int>?[points.Count];
        var faces = new Dictionary<(int, int, int), int>();
        Span<int> face = stackalloc int[3];
        for (int t = 0; t < tetrahedra.Count; t += 4)
            for (int k = 0; k < 4; k++)
            {
                (around[tetrahedra[t + k]] ??= []).Add(t);
                for (int i = 0, n = 0; i < 4; i++)
                    if (i != k) face[n++] = tetrahedra[t + i];
                face.Sort();
                var key = (face[0], face[1], face[2]);
                faces[key] = faces.GetValueOrDefault(key) + 1;
            }
        var outer = new bool[points.Count];
        var beside = new HashSet<int>?[points.Count];
        foreach (var ((a, b, c), times) in faces)
        {
            foreach (var (from, to) in (ReadOnlySpan<(int, int)>)[(a, b), (b, c), (c, a), (b, a), (c, b), (a, c)])
                if (times == 1) (beside[from] ??= []).Add(to);
            if (times == 1) outer[a] = outer[b] = outer[c] = true;
        }
        float Quality(int t)
        {
            Vector3 a = points[tetrahedra[t]], b = points[tetrahedra[t + 1]], c = points[tetrahedra[t + 2]], d = points[tetrahedra[t + 3]];
            Vector3 ab = b - a, ac = c - a, ad = d - a, bc = c - b, bd = d - b, cd = d - c;
            float mean = MathF.Sqrt((Dot(ab, ab) + Dot(ac, ac) + Dot(ad, ad) + Dot(bc, bc) + Dot(bd, bd) + Dot(cd, cd)) / 6);
            return 8.485281f * Size(a, b, c, d) / (mean * mean * mean);
        }
        float Worst(int point)
        {
            float worst = float.PositiveInfinity;
            foreach (int t in around[point]!) worst = MathF.Min(worst, Quality(t));
            return worst;
        }
        void Move(int point, Vector3 to, float enough)
        {
            var from = points[point];
            float before = Worst(point);
            for (float share = 1; share > .1f; share *= .5f)
            {
                points[point] = from + Scale(to - from, share);
                float after = Worst(point);
                if (after >= enough || after >= before) return;
            }
            points[point] = from;
        }
        for (int pass = 0; pass < 8; pass++)
            for (int i = 0; i < points.Count; i++)
            {
                if (around[i] is not { } own) continue;
                Vector3 middle = default;
                if (!outer[i])
                {
                    foreach (int t in own)
                        for (int k = 0; k < 4; k++) middle += points[tetrahedra[t + k]];
                    Move(i, Scale(middle - Scale(points[i], own.Count), 1f / (3 * own.Count)), .5f);
                    continue;
                }
                // Slide along the surface toward the middle of the neighbors on it, then back onto it.
                foreach (int j in beside[i]!.Order()) middle += points[j];
                middle = Scale(middle, 1f / beside[i]!.Count);
                var start = pass is 0 or 7 ? points[i] : points[i] + Scale(middle - points[i], .5f);
                var (on, normal) = form.Nearest(start, cell);
                Move(i, on - Scale(normal, skin), .25f);
            }
    }

    private Quad[] Pack()
    {
        // Give each tetrahedron the first color that none of its points has yet.
        int count = _tetrahedra.Length / 4;
        var colors = new int[count];
        var used = new HashSet<int>[_points.Length];
        int most = 0;
        for (int i = 0; i < used.Length; i++) used[i] = [];
        for (int t = 0; t < count; t++)
        {
            int color = 0;
            for (int k = 0; k < 4; k++)
                if (used[_tetrahedra[4 * t + k]].Contains(color)) (color, k) = (color + 1, -1);
            for (int k = 0; k < 4; k++) used[_tetrahedra[4 * t + k]].Add(color);
            colors[t] = color;
            most = Math.Max(most, color + 1);
        }
        var quads = new List<Quad>();
        Span<float> rest = stackalloc float[44];
        for (int color = 0; color < most; color++)
        {
            int lane = 0;
            var quad = Empty(rest);
            for (int t = 0; t < count; t++)
            {
                if (colors[t] != color) continue;
                int a = _tetrahedra[4 * t], b = _tetrahedra[4 * t + 1], c = _tetrahedra[4 * t + 2], d = _tetrahedra[4 * t + 3];
                (quad.A[lane], quad.B[lane], quad.C[lane], quad.D[lane]) = (a, b, c, d);
                Vector3 u = _points[b] - _points[a], v = _points[c] - _points[a], w = _points[d] - _points[a];
                var inverse = new Mat3(u.X, v.X, w.X, u.Y, v.Y, w.Y, u.Z, v.Z, w.Z).Inverse();
                float size = Size(_points[a], _points[b], _points[c], _points[d]);
                Vector3 g1 = new(inverse.M00, inverse.M01, inverse.M02), g2 = new(inverse.M10, inverse.M11, inverse.M12), g3 = new(inverse.M20, inverse.M21, inverse.M22);
                var g0 = -(g1 + g2 + g3);
                float ease = (Dot(g0, g0) / Share[a] + Dot(g1, g1) / Share[b] + Dot(g2, g2) / Share[c] + Dot(g3, g3) / Share[d]) / Volume;
                ReadOnlySpan<float> values = [g1.X, g1.Y, g1.Z, g2.X, g2.Y, g2.Z, g3.X, g3.Y, g3.Z, 1 / (size * Volume / Core), ease];
                for (int i = 0; i < 11; i++) rest[4 * i + lane] = values[i];
                if (++lane < 4) continue;
                quads.Add(Fill(quad, rest));
                quad = Empty(rest);
                lane = 0;
            }
            if (lane > 0) quads.Add(Fill(quad, rest));
        }
        return [.. quads];

        Quad Empty(Span<float> rest)
        {
            var quad = default(Quad);
            for (int i = 0; i < 4; i++) (quad.A[i], quad.B[i], quad.C[i], quad.D[i]) = (_points.Length, _points.Length + 1, _points.Length + 2, _points.Length + 3);
            for (int i = 0; i < 11; i++) rest.Slice(4 * i, 4).Fill(i is 0 or 4 or 8 or 9 or 10 ? 1 : 0);
            return quad;
        }

        static Quad Fill(Quad quad, ReadOnlySpan<float> rest)
        {
            quad.E00 = Vector128.Create(rest[..4]);
            quad.E01 = Vector128.Create(rest[4..8]);
            quad.E02 = Vector128.Create(rest[8..12]);
            quad.E10 = Vector128.Create(rest[12..16]);
            quad.E11 = Vector128.Create(rest[16..20]);
            quad.E12 = Vector128.Create(rest[20..24]);
            quad.E20 = Vector128.Create(rest[24..28]);
            quad.E21 = Vector128.Create(rest[28..32]);
            quad.E22 = Vector128.Create(rest[32..36]);
            quad.Volume = Vector128.Create(rest[36..40]);
            quad.Ease = Vector128.Create(rest[40..44]);
            return quad;
        }
    }

    // What the lattice needs to know about a solid.
    private abstract class Form
    {
        public Vector3 Min, Max;
        public abstract bool Inside(Vector3 p);
        // The nearest place on the surface and the direction out of the solid there.
        public abstract (Vector3 On, Vector3 Normal) Nearest(Vector3 p, float cell);
    }

    private sealed class CapsuleForm : Form
    {
        private readonly float _half, _radius;

        public CapsuleForm(float half, float radius)
        {
            (_half, _radius) = (half, radius);
            Max = new(radius, half + radius, radius);
            Min = -Max;
        }

        private Vector3 Axis(Vector3 p) => new(0, Math.Clamp(p.Y, -_half, _half), 0);

        public override bool Inside(Vector3 p) => Length(p - Axis(p)) < _radius;

        public override (Vector3 On, Vector3 Normal) Nearest(Vector3 p, float cell)
        {
            var axis = Axis(p);
            var away = RigidMath.Normalize(p - axis);
            if (away == Vector3.Zero) away = Vector3.UnitX;
            return (axis + Scale(away, _radius), away);
        }
    }

    private sealed class MeshForm : Form
    {
        private readonly TriangleMesh _mesh;
        private int[] _found = new int[64];

        public readonly float Volume;

        public MeshForm(TriangleMesh mesh)
        {
            _mesh = mesh;
            (Min, Max) = (mesh.Min, mesh.Max);
            var middle = Scale(Min + Max, .5f);
            for (int t = 0; t < mesh.TriangleCount; t++)
            {
                var (a, b, c) = mesh.Triangle(t);
                Volume += Dot(a - middle, Cross(b - middle, c - middle)) / 6;
            }
        }

        // How often a ray along X leaves the solid more than it enters it.
        public override bool Inside(Vector3 p)
        {
            int leaves = 0;
            foreach (int t in _mesh.Tree.Find(p, new(Max.X, p.Y, p.Z), ref _found))
            {
                var (a, b, c) = _mesh.Triangle(t);
                if (!(Left(a, b, p) ^ Left(b, c, p) ^ Left(c, a, p))) continue;
                var n = _mesh.Normals[t];
                if (n.X == 0) continue;
                float x = a.X - ((p.Y - a.Y) * n.Y + (p.Z - a.Z) * n.Z) / n.X;
                if (x > p.X) leaves += n.X > 0 ? 1 : -1;
            }
            return leaves > 0;
        }

        // Whether an edge passes on one side of the ray. Both triangles beside it get the same answer.
        private static bool Left(Vector3 a, Vector3 b, Vector3 p)
        {
            if (a.Y > p.Y == b.Y > p.Y) return false;
            if (a.Y > b.Y) (a, b) = (b, a);
            return a.Z + (p.Y - a.Y) * (b.Z - a.Z) / (b.Y - a.Y) > p.Z;
        }

        public override (Vector3 On, Vector3 Normal) Nearest(Vector3 p, float cell)
        {
            for (float reach = cell; ; reach *= 2)
            {
                float least = reach * reach, upright = -1;
                Vector3 on = default, normal = default;
                var room = new Vector3(reach);
                foreach (int t in _mesh.Tree.Find(p - room, p + room, ref _found))
                {
                    var (a, b, c) = _mesh.Triangle(t);
                    var n = _mesh.Normals[t];
                    var q = GroundCollision.Closest(a, b, c, n, p, out _);
                    var d = p - q;
                    float distance = Dot(d, d);
                    // On an edge, the triangle that faces the point most tells which side it is on.
                    float facing = MathF.Abs(Dot(n, d));
                    if (distance > least * 1.0001f || distance > least * .9999f && facing <= upright) continue;
                    (least, upright, on, normal) = (distance, facing, q, n);
                }
                if (upright >= 0) return (on, normal);
            }
        }
    }
}
