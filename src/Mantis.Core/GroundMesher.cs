using System.Numerics;

namespace Mantis.Core;

/// <summary>The surface of one chunk of ground, in cells from its low corner.</summary>
internal sealed class GroundMesh
{
    public Vector3[] Positions = [];
    public int[] Indices = [];
    /// <summary>Indices of the chunk's own triangles. The rest lie across its border.</summary>
    public int Owned;
}

/// <summary>
/// Turns samples into triangles with surface nets: one vertex in each cell that the surface crosses, at the average of the
/// crossings on its edges. A chunk also gets a vertex in each square of its sides and on each cell edge of its own edges
/// that the surface crosses, found from the samples there alone. Both chunks beside a side therefore end in the same line.
/// Where they have different levels, the finer one takes the squares of the coarser. It first puts its samples on that
/// side onto the coarse ones, so that its own fine squares cross where the coarse ones do, and then moves the vertex of
/// each fine square into the coarse square around it. Triangles that collapse disappear and nothing stays open.
/// </summary>
internal sealed class GroundMesher
{
    public const int Levels = 4;
    private const int Size = GroundChunk.Size;
    // Samples are multiplied by this, so that values between coarse samples stay whole.
    private const int Whole = 512;

    [ThreadStatic] private static GroundMesher? _shared;
    private static GroundMesher Shared => _shared ??= new();

    private const int Pad = Size + 3;
    private readonly int[] _samples = new int[Pad * Pad * Pad];
    private readonly int[] _cells = new int[Pad * Pad * Pad];
    private readonly int[][] _squares = [.. Enumerable.Range(0, 6).Select(_ => new int[Pad * Pad])];
    private readonly int[][] _spans = [.. Enumerable.Range(0, 12).Select(_ => new int[Size])];
    private readonly int[] _sideLevels = new int[6], _edgeLevels = new int[12];
    private readonly List<Vector3> _positions = [];
    private readonly List<Vector4> _colors = [];
    private readonly List<int> _own = [], _across = [];
    private short[] _distances = [];
    private byte[]? _materials;
    private Vector4[]? _palette;
    private int _level, _count;

    // The level of the chunk at an offset of -1, 0 or 1 along each axis. Chunks without a mesh have level 0.
    public static int Neighbor(int x, int y, int z) => (z + 1) * 9 + (y + 1) * 3 + x + 1;

    /// <summary>
    /// The levels that shape a chunk's mesh, in one number: its own, that of its 6 sides and that of its 12 edges, each the
    /// coarsest of the chunks around it.
    /// </summary>
    public static long Shape(ReadOnlySpan<int> neighbors)
    {
        int own = neighbors[Neighbor(0, 0, 0)];
        long key = own;
        Span<int> at = stackalloc int[3];
        for (int side = 0; side < 6; side++)
        {
            at.Clear();
            at[side >> 1] = (side & 1) * 2 - 1;
            key = key << 2 | (long)Math.Max(own, neighbors[Neighbor(at[0], at[1], at[2])]);
        }
        for (int edge = 0; edge < 12; edge++)
        {
            int axis = edge >> 2, u = (axis + 1) % 3, v = (axis + 2) % 3, du = (edge & 1) * 2 - 1, dv = (edge & 2) - 1, most = own;
            for (int i = 1; i < 4; i++)
            {
                at.Clear();
                if ((i & 1) != 0) at[u] = du;
                if ((i & 2) != 0) at[v] = dv;
                most = Math.Max(most, neighbors[Neighbor(at[0], at[1], at[2])]);
            }
            key = key << 2 | (long)most;
        }
        return key;
    }

    /// <summary>The mesh for a shape key, with a color for each vertex mixed from the materials of the solid samples around it.</summary>
    public static (GroundMesh Mesh, Vector4[] Colors) Build(short[] distances, byte[] materials, long shape, Vector4[] palette)
    {
        var m = Shared;
        for (int i = 11; i >= 0; i--, shape >>= 2) m._edgeLevels[i] = (int)(shape & 3);
        for (int i = 5; i >= 0; i--, shape >>= 2) m._sideLevels[i] = (int)(shape & 3);
        (m._distances, m._materials, m._palette) = (distances, materials, palette);
        return (m.Run((int)shape, false), [.. m._colors]);
    }

    /// <summary>The full mesh in world space, which knows the triangles beside its border. Null without a surface.</summary>
    public static TriangleMesh? Collision(short[] distances, Vector3 origin, float cellSize)
    {
        var m = Shared;
        Array.Clear(m._sideLevels);
        Array.Clear(m._edgeLevels);
        (m._distances, m._materials, m._palette) = (distances, null, null);
        var mesh = m.Run(0, true);
        if (mesh.Owned == 0) return null;
        for (int i = 0; i < mesh.Positions.Length; i++) mesh.Positions[i] = origin + mesh.Positions[i] * cellSize;
        return TriangleMesh.Join(mesh.Positions, mesh.Indices, mesh.Owned / 3);
    }

    private int Raw(int x, int y, int z) => _distances[SculptedGround.Offset(x, y, z)];

    private int RawAt(int axis, int t, int u, int v)
    {
        // Axes follow each other in a circle.
        return axis == 0 ? Raw(t, u, v) : axis == 1 ? Raw(v, t, u) : Raw(u, v, t);
    }

    private static int Place(int axis, int t, int u, int v) => axis switch
    {
        0 => ((v + 1) * Pad + u + 1) * Pad + t + 1,
        1 => ((u + 1) * Pad + t + 1) * Pad + v + 1,
        _ => ((t + 1) * Pad + v + 1) * Pad + u + 1
    };

    private static Vector3 Point(int axis, float t, float u, float v) => axis == 0 ? new(t, u, v) : axis == 1 ? new(v, t, u) : new(u, v, t);

    private GroundMesh Run(int level, bool across)
    {
        (_level, _count) = (level, Size >> level);
        _positions.Clear();
        _colors.Clear();
        _own.Clear();
        _across.Clear();
        ReadSamples(across);
        Array.Fill(_cells, -1);
        foreach (var square in _squares) Array.Fill(square, -1);
        foreach (var span in _spans) Array.Fill(span, -1);
        for (int axis = 0; axis < 3; axis++)
            for (int v = 0; v <= _count; v++)
                for (int u = 0; u <= _count; u++)
                    for (int t = 0; t < _count; t++)
                    {
                        int a = _samples[Place(axis, t, u, v)], b = _samples[Place(axis, t + 1, u, v)];
                        if (a < 0 != b < 0) Cross(axis, t, u, v, a < 0, across);
                    }
        int owned = _own.Count;
        _own.AddRange(_across);
        return new() { Positions = [.. _positions], Indices = [.. _own], Owned = owned };
    }

    private void ReadSamples(bool across)
    {
        int n = _count, step = 1 << _level, from = across ? -1 : 0, to = across ? n + 1 : n;
        for (int z = from; z <= to; z++)
            for (int y = from; y <= to; y++)
                for (int x = from; x <= to; x++)
                    _samples[Place(0, x, y, z)] = Raw(x * step, y * step, z * step) * Whole;
        for (int side = 0; side < 6; side++)
        {
            int axis = side >> 1, on = (side & 1) * n;
            if (_sideLevels[side] == _level && Alike(side)) continue;
            for (int v = 0; v <= n; v++)
                for (int u = 0; u <= n; u++) _samples[Place(axis, on, u, v)] = OnSide(side, u * step, v * step);
        }
    }

    // Whether the four edges around a side have the chunk's own level too.
    private bool Alike(int side)
    {
        for (int i = 0; i < 4; i++)
            if (_edgeLevels[EdgeOf(side, i)] != _level) return false;
        return true;
    }

    // The edges of a side in the order low u, high u, low v, high v. The first two run along v and the others along u.
    private static int EdgeOf(int side, int which)
    {
        int axis = side >> 1, end = side & 1;
        // Along v = axis + 2, whose u is this axis and whose v is this u. Along u = axis + 1, whose u is this v and whose v is this axis.
        return which < 2 ? (axis + 2) % 3 << 2 | end | which << 1 : (axis + 1) % 3 << 2 | which - 2 | end << 1;
    }

    // The value on an edge at a place from 0 to 16, on the line between the samples of the coarsest chunk around it.
    private int OnEdge(int edge, int t)
    {
        int axis = edge >> 2, u = (edge & 1) * Size, v = (edge >> 1) % 2 * Size, wide = 1 << _edgeLevels[edge], low = t & -wide, part = t - low;
        int a = RawAt(axis, low, u, v);
        return part == 0 ? a * Whole : (a * (wide - part) + RawAt(axis, low + wide, u, v) * part) * (Whole / wide);
    }

    // The value on a side, bilinear between the samples of the coarser chunk beside it.
    private int OnSide(int side, int u, int v)
    {
        if (u is 0 or Size) return OnEdge(EdgeOf(side, u == 0 ? 0 : 1), v);
        if (v is 0 or Size) return OnEdge(EdgeOf(side, v == 0 ? 2 : 3), u);
        int wide = 1 << _sideLevels[side], u0 = u & -wide, v0 = v & -wide, s = u - u0, t = v - v0;
        if (s == 0 && t == 0) return RawAt(side >> 1, (side & 1) * Size, u, v) * Whole;
        long sum = (long)OnSide(side, u0, v0) * ((wide - s) * (wide - t));
        if (s > 0) sum += (long)OnSide(side, u0 + wide, v0) * (s * (wide - t));
        if (t > 0) sum += (long)OnSide(side, u0, v0 + wide) * ((wide - s) * t);
        if (s > 0 && t > 0) sum += (long)OnSide(side, u0 + wide, v0 + wide) * (s * t);
        return (int)(sum / (wide * wide));
    }

    // ---- Triangles around one edge of the grid that the surface crosses.

    private void Cross(int axis, int t, int u, int v, bool up, bool across)
    {
        bool onU = u == 0 || u == _count, onV = v == 0 || v == _count;
        Span<int> ring = stackalloc int[4];
        if (!onU && !onV)
        {
            for (int i = 0; i < 4; i++) ring[i] = Cell(axis, t, u, v, i);
            Quad(ring, up, _own);
            return;
        }
        // Sides cut the ring around the edge into halves or quarters. Those outside the chunk belong to its neighbors.
        for (int part = 0; part < 4; part++)
        {
            int du = part is 1 or 2 ? 0 : -1, dv = part >= 2 ? 0 : -1;
            // With one side, a half stands for both of its quarters.
            if (!onV && dv == 0 || !onU && du == 0) continue;
            bool inside = (!onU || u + du >= 0 && u + du < _count) && (!onV || v + dv >= 0 && v + dv < _count);
            if (!inside && !across) continue;
            if (onU && onV)
            {
                int cell = Cell(axis, t, u, v, part), besideV = SquareU(axis, t, u, v + dv), besideU = SquareV(axis, t, u + du, v), middle = Span(axis, t, u, v);
                switch (part)
                {
                    case 0: (ring[0], ring[1], ring[2], ring[3]) = (cell, besideV, middle, besideU); break;
                    case 1: (ring[0], ring[1], ring[2], ring[3]) = (besideV, cell, besideU, middle); break;
                    case 2: (ring[0], ring[1], ring[2], ring[3]) = (middle, besideU, cell, besideV); break;
                    default: (ring[0], ring[1], ring[2], ring[3]) = (besideU, middle, besideV, cell); break;
                }
            }
            else if (onU)
            {
                int low = SquareU(axis, t, u, v - 1), high = SquareU(axis, t, u, v);
                if (du < 0) (ring[0], ring[1], ring[2], ring[3]) = (Cell(axis, t, u, v, 0), low, high, Cell(axis, t, u, v, 3));
                else (ring[0], ring[1], ring[2], ring[3]) = (low, Cell(axis, t, u, v, 1), Cell(axis, t, u, v, 2), high);
            }
            else
            {
                int low = SquareV(axis, t, u - 1, v), high = SquareV(axis, t, u, v);
                if (dv < 0) (ring[0], ring[1], ring[2], ring[3]) = (Cell(axis, t, u, v, 0), Cell(axis, t, u, v, 1), high, low);
                else (ring[0], ring[1], ring[2], ring[3]) = (low, high, Cell(axis, t, u, v, 2), Cell(axis, t, u, v, 3));
            }
            Quad(ring, up, inside ? _own : _across);
        }
    }

    // The ring runs counter-clockwise as seen from the far end of the edge.
    private void Quad(ReadOnlySpan<int> ring, bool up, List<int> to)
    {
        int a = ring[0], b = up ? ring[1] : ring[3], c = ring[2], d = up ? ring[3] : ring[1];
        Vector3 ac = _positions[c] - _positions[a], bd = _positions[d] - _positions[b];
        // The shorter diagonal follows a crease.
        if (RigidMath.Dot(ac, ac) <= RigidMath.Dot(bd, bd))
        {
            Add(a, b, c);
            Add(a, c, d);
        }
        else
        {
            Add(a, b, d);
            Add(b, c, d);
        }

        void Add(int a, int b, int c)
        {
            if (a == b || b == c || c == a) return;
            to.Add(a);
            to.Add(b);
            to.Add(c);
        }
    }

    // ---- Vertices.

    // A cell around an edge: low and low, high and low, high and high, low and high in u and v.
    private int Cell(int axis, int t, int u, int v, int which)
    {
        if (which is 0 or 3) u--;
        if (which < 2) v--;
        ref int index = ref _cells[Place(axis, t, u, v)];
        if (index >= 0) return index;
        var at = Point(axis, t, u, v);
        int x = (int)at.X, y = (int)at.Y, z = (int)at.Z, crossings = 0, solids = 0;
        var sum = Vector3.Zero;
        var color = Vector4.Zero;
        Span<int> s = stackalloc int[8];
        for (int i = 0; i < 8; i++)
        {
            s[i] = _samples[Place(0, x + (i & 1), y + (i >> 1 & 1), z + (i >> 2))];
            if (s[i] < 0) Tint(ref color, ref solids, x + (i & 1) << _level, y + (i >> 1 & 1) << _level, z + (i >> 2) << _level);
        }
        for (int bit = 1; bit < 8; bit <<= 1)
            for (int i = 0; i < 8; i++)
            {
                if ((i & bit) != 0 || s[i] < 0 == s[i | bit] < 0) continue;
                float part = Part(s[i], s[i | bit]);
                sum += new Vector3((i & 1) + (bit == 1 ? part : 0), (i >> 1 & 1) + (bit == 2 ? part : 0), (i >> 2) + (bit == 4 ? part : 0));
                crossings++;
            }
        return index = AddVertex((new Vector3(x, y, z) + RigidMath.Scale(sum, 1f / crossings)) * (1 << _level), color, solids);
    }

    // The square of the side at u beside an edge along the axis. In that side's own frame v comes first.
    private int SquareU(int axis, int t, int u, int v) => Square((axis + 1) % 3 << 1 | (u == 0 ? 0 : 1), v, t);

    private int SquareV(int axis, int t, int u, int v) => Square((axis + 2) % 3 << 1 | (v == 0 ? 0 : 1), t, u);

    private int Square(int side, int u, int v)
    {
        int level = _sideLevels[side], coarser = level - _level;
        (u, v) = (u >> coarser, v >> coarser);
        ref int index = ref _squares[side][(v + 1) * Pad + u + 1];
        if (index >= 0) return index;
        int axis = side >> 1, on = (side & 1) * Size, crossings = 0, solids = 0;
        Span<int> s = stackalloc int[4];
        float x = 0, y = 0;
        var color = Vector4.Zero;
        for (int i = 0; i < 4; i++)
        {
            int cu = u + (i & 1) << level, cv = v + (i >> 1) << level;
            // Squares across the border exist only at full detail.
            s[i] = cu < 0 || cv < 0 || cu > Size || cv > Size ? RawAt(axis, on, cu, cv) * Whole : OnSide(side, cu, cv);
            if (s[i] >= 0) continue;
            var at = Point(axis, on, cu, cv);
            Tint(ref color, ref solids, (int)at.X, (int)at.Y, (int)at.Z);
        }
        for (int i = 0; i < 2; i++)
        {
            if (s[2 * i] < 0 != s[2 * i + 1] < 0) (x, y, crossings) = (x + Part(s[2 * i], s[2 * i + 1]), y + i, crossings + 1);
            if (s[i] < 0 != s[i + 2] < 0) (x, y, crossings) = (x + i, y + Part(s[i], s[i + 2]), crossings + 1);
        }
        return index = AddVertex(Point(axis, on, (u + x / crossings) * (1 << level), (v + y / crossings) * (1 << level)), color, solids);
    }

    private int Span(int axis, int t, int u, int v)
    {
        int edge = axis << 2 | (u == 0 ? 0 : 1) | (v == 0 ? 0 : 2), level = _edgeLevels[edge];
        t >>= level - _level;
        ref int index = ref _spans[edge][t];
        if (index >= 0) return index;
        int low = t << level, high = t + 1 << level, a = OnEdge(edge, low), b = OnEdge(edge, high), solids = 0;
        (int x, int y) = (u == 0 ? 0 : Size, v == 0 ? 0 : Size);
        var at = Point(axis, a < 0 ? low : high, x, y);
        var color = Vector4.Zero;
        Tint(ref color, ref solids, (int)at.X, (int)at.Y, (int)at.Z);
        return index = AddVertex(Point(axis, (t + Part(a, b)) * (1 << level), x, y), color, solids);
    }

    private static float Part(int a, int b) => (float)a / (a - b);

    private int AddVertex(Vector3 position, Vector4 color, int solids)
    {
        _positions.Add(position);
        if (_palette != null) _colors.Add(color / solids);
        return _positions.Count - 1;
    }

    private void Tint(ref Vector4 color, ref int solids, int x, int y, int z)
    {
        solids++;
        if (_palette != null) color += _palette[_materials![SculptedGround.Offset(x, y, z)]];
    }
}
