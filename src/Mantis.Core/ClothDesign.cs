using System.Numerics;

namespace Mantis.Core;

/// <summary>
/// The cut of a piece of cloth: its points at rest, the triangles between them and the links that keep its shape.
/// Any number of <see cref="Cloth"/> can share one. See docs/cloth.md.
/// </summary>
public sealed class ClothDesign
{
    public const int MaxPoints = 4096;

    // A link keeps two points at their distance. A fold link joins the far corners of two neighbors and resists bending.
    internal readonly record struct Link(int A, int B, float Length, bool Fold);

    private readonly Vector3[] _points;
    private readonly int[] _triangles;
    internal readonly Link[] Links;

    /// <summary>
    /// Cloth from any triangles. Vertices that share a place must share a point, or the cloth comes apart there.
    /// <c>ClothMesh</c> joins them for a loaded mesh.
    /// </summary>
    public ClothDesign(ReadOnlySpan<Vector3> points, ReadOnlySpan<int> triangles)
    {
        if (points.Length is 0 or > MaxPoints) throw new ArgumentException($"Expected 1 to {MaxPoints} points.", nameof(points));
        if (triangles.Length == 0 || triangles.Length % 3 != 0) throw new ArgumentException("Expected three points per triangle.", nameof(triangles));
        foreach (var p in points)
            if (!Finite(p)) throw new ArgumentException("Expected finite points.", nameof(points));
        _points = points.ToArray();
        _triangles = triangles.ToArray();

        // The opposite corner of the first triangle at each edge, until its neighbor turns up.
        var edges = new Dictionary<(int, int), int>();
        var links = new List<Link>();
        var linked = new HashSet<(int, int)>();
        for (int i = 0; i < _triangles.Length; i += 3)
            for (int k = 0; k < 3; k++)
            {
                int a = _triangles[i + k], b = _triangles[i + (k + 1) % 3], c = _triangles[i + (k + 2) % 3];
                if ((uint)a >= points.Length || (uint)b >= points.Length || a == b)
                    throw new ArgumentException("Expected triangles between three different points.", nameof(triangles));
                var edge = a < b ? (a, b) : (b, a);
                if (edges.TryGetValue(edge, out int other))
                {
                    if (other != c) Join(other, c, true);
                }
                else
                {
                    edges.Add(edge, c);
                    Join(a, b, false);
                }
            }
        // An edge wins over a fold between the same two points.
        Links = [.. links.Where(l => !l.Fold || !edges.ContainsKey((l.A, l.B)))];

        void Join(int a, int b, bool fold)
        {
            if (a > b) (a, b) = (b, a);
            if (!linked.Add((a, b)) && fold) return;
            float length = RigidMath.Length(_points[a] - _points[b]);
            if (!(length > 0)) throw new ArgumentException($"Points {a} and {b} share a place. Join them first.", nameof(points));
            links.Add(new(a, b, length, fold));
        }
    }

    /// <summary>
    /// A flat sheet in the XY plane, facing +Z. X runs from 0 to <paramref name="width"/> and Y from 0 down to
    /// -<paramref name="height"/>, so a flag keeps X = 0 at its pole and a banner Y = 0 at its rod.
    /// Point <c>row * (columns + 1) + column</c> lies at a column and row.
    /// </summary>
    public static ClothDesign Sheet(float width, float height, int columns, int rows)
    {
        if (!(width > 0 && height > 0 && float.IsFinite(width + height))) throw new ArgumentOutOfRangeException(nameof(width), "Expected a positive finite size.");
        if (columns < 1 || rows < 1 || (columns + 1L) * (rows + 1L) > MaxPoints) throw new ArgumentOutOfRangeException(nameof(columns), $"Expected at least one column and row and at most {MaxPoints} points.");
        var points = new Vector3[(columns + 1) * (rows + 1)];
        var triangles = new List<int>(columns * rows * 6);
        for (int y = 0; y <= rows; y++)
            for (int x = 0; x <= columns; x++)
            {
                int i = y * (columns + 1) + x, below = i + columns + 1;
                points[i] = new(width * x / columns, -height * y / rows, 0);
                if (x == columns || y == rows) continue;
                // Alternate the diagonals, so that the sheet folds alike both ways.
                if ((x + y) % 2 == 0) triangles.AddRange([i, below, below + 1, i, below + 1, i + 1]);
                else triangles.AddRange([i, below, i + 1, i + 1, below, below + 1]);
            }
        return new(points, System.Runtime.InteropServices.CollectionsMarshal.AsSpan(triangles));
    }

    /// <summary>The points at rest, in the cloth's own space.</summary>
    public ReadOnlySpan<Vector3> Points => _points;
    /// <summary>Three points per triangle, counterclockwise from the front.</summary>
    public ReadOnlySpan<int> Triangles => _triangles;

    /// <summary>The points at rest under a placement, the targets for a flag or a net.</summary>
    public void Place(in Matrix4x4 placement, Span<Vector3> targets)
    {
        if (targets.Length != _points.Length) throw new ArgumentException("Expected one target per point.", nameof(targets));
        for (int i = 0; i < _points.Length; i++) targets[i] = Transform(_points[i], placement);
    }

    internal static Vector3 Transform(Vector3 p, in Matrix4x4 m) => new(
        p.X * m.M11 + p.Y * m.M21 + p.Z * m.M31 + m.M41,
        p.X * m.M12 + p.Y * m.M22 + p.Z * m.M32 + m.M42,
        p.X * m.M13 + p.Y * m.M23 + p.Z * m.M33 + m.M43);

    internal static bool Finite(Vector3 v) => float.IsFinite(v.X) && float.IsFinite(v.Y) && float.IsFinite(v.Z);
}
