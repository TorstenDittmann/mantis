using System.Numerics;
using Mantis.Rendering;
using static System.MathF;

namespace MantisProject.Island;

/// <summary>Collects the points and triangles of a plant or a stone.</summary>
internal sealed class Shape
{
    private readonly List<Vertex> _points = [];
    private readonly List<uint> _corners = [];
    public int Triangles => _corners.Count / 3;

    public int Points => _points.Count;
    /// <summary>Colour everything from one point on.</summary>
    public void Dye(int from, Vector3 by) { for (int i = from; i < _points.Count; i++) { var p = _points[i]; _points[i] = new(p.Position, p.Normal, p.Color * new Vector4(by, 1), p.UV); } }
    public uint Point(Vector3 at, Vector3 normal, Vector4 color, Vector2 uv) { _points.Add(new(at, normal, color, uv)); return (uint)_points.Count - 1; }
    public void Face(uint a, uint b, uint c) { _corners.Add(a); _corners.Add(b); _corners.Add(c); }

    /// <summary>A sheet of points in rows. Its light follows its form. A closed one meets itself after the last column.</summary>
    public void Grid(int columns, int rows, bool closed, Func<int, int, (Vector3 At, Vector4 Color, Vector2 UV)> point)
    {
        var all = new (Vector3 At, Vector4 Color, Vector2 UV)[columns + 1, rows + 1]; for (int j = 0; j <= rows; j++) for (int i = 0; i <= columns; i++) all[i, j] = point(i, j);
        uint first = (uint)_points.Count;
        for (int j = 0; j <= rows; j++) for (int i = 0; i <= columns; i++)
        {
            int l = i > 0 ? i - 1 : closed ? columns - 1 : 0, r = i < columns ? i + 1 : closed ? 1 : columns; var across = all[r, j].At - all[l, j].At; if (closed && i is 0) across = all[1, j].At - all[columns - 1, j].At; if (closed && i == columns) across = all[1, j].At - all[columns - 1, j].At;
            var along = all[i, Math.Min(j + 1, rows)].At - all[i, Math.Max(j - 1, 0)].At; var n = Vector3.Cross(along, across); var p = all[i, j]; Point(p.At, n.LengthSquared() > 1e-14f ? Vector3.Normalize(n) : Vector3.UnitY, p.Color, p.UV);
        }
        for (int j = 0; j < rows; j++) for (int i = 0; i < columns; i++) { uint a = first + (uint)(j * (columns + 1) + i), b = a + 1, c = a + (uint)columns + 1, d = c + 1; Face(a, c, b); Face(b, c, d); }
    }

    /// <summary>For shadows only: no surface, no picture.</summary>
    public Mesh Plain() => new([.. _points], [.. _corners]) { Material = new PbrMaterial(Vector4.One, 0, 1) };

    public Mesh Done(ShaderMaterial shading, SurfaceMaps? maps = null) => new([.. _points], [.. _corners]) { Shading = shading, Maps = maps, Uv1 = maps == null ? null : [.. _points.Select(p => p.UV)] };
}

/// <summary>Plain dice for shapes. The same seed gives the same plant.</summary>
internal sealed class Dice(uint seed)
{
    private uint _state = seed * 2654435761u + 77;
    public float Next() { _state ^= _state << 13; _state ^= _state >> 17; _state ^= _state << 5; return (_state >> 8) * (1f / 16777216f); }
    public float Between(float a, float b) => a + (b - a) * Next();
    /// <summary>From -1 to 1.</summary>
    public float Around() => Next() * 2 - 1;
}
