using System.Numerics;
using Mantis.Core;
using Mantis.Game;
using Mantis.Rendering;

namespace MantisProject;

/// <summary>Collects boxes, stones and turned shapes of any color into one mesh.</summary>
internal sealed class Shape
{
    private readonly List<Vertex> _vertices = [];
    private readonly List<uint> _indices = [];
    // Where a block's faces lie on their surface maps, by vertex.
    private readonly Dictionary<int, Vector2> _maps = [];

    public int Count => _vertices.Count;

    public static Vector4 Rgb(float r, float g, float b) => new(r, g, b, 1);

    /// <summary>A flat polygon with its corners in any winding around an inner point.</summary>
    public void Face(Vector3 inner, Vector4 color, params ReadOnlySpan<Vector3> points)
    {
        var normal = Vector3.Cross(points[1] - points[0], points[^1] - points[0]);
        if (normal.LengthSquared() < 1e-12f) return;
        normal = Vector3.Normalize(normal);
        bool turned = Vector3.Dot(normal, points[0] - inner) < 0;
        if (turned) normal = -normal;
        uint first = (uint)_vertices.Count;
        foreach (var p in points) _vertices.Add(new(p, normal, color, default));
        for (uint i = 2; i < points.Length; i++) _indices.AddRange(turned ? [first, first + i, first + i - 1] : [first, first + i - 1, first + i]);
    }

    public void Triangle(Vertex a, Vertex b, Vertex c)
    {
        uint first = (uint)_vertices.Count;
        _vertices.AddRange([a, b, c]);
        _indices.AddRange([first, first + 1, first + 2]);
    }

    public void Box(Vector3 center, Vector3 size, Vector4 color, Quaternion? turn = null)
    {
        uint first = (uint)_vertices.Count;
        var q = turn ?? Quaternion.Identity;
        foreach (var v in Geometry.Cube.Vertices)
            _vertices.Add(new(Vector3.Transform(v.Position * size, q) + center, Vector3.Transform(v.Normal, q), color, default));
        foreach (uint i in Geometry.Cube.Indices) _indices.Add(first + i);
    }

    /// <summary>A box with cut edges whose corners are worn by a random amount, so that no two stones or planks look alike. Each lies elsewhere on its surface maps, with the grain along its longest side.</summary>
    public void Block(Vector3 center, Vector3 size, float bevel, float wear, Vector4 color, int seed, Quaternion? turn = null, float worn = 1.18f)
    {
        var q = turn ?? Quaternion.Identity;
        Span<Vector3> corners = stackalloc Vector3[8];
        for (int i = 0; i < 8; i++)
        {
            Vector3 Loss(int axis) => new(SeededNoise.At(seed, i, axis));
            var side = new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1);
            corners[i] = side * (size / 2 - Vector3.Min(new Vector3(Loss(1).X, Loss(2).X, Loss(3).X) * wear, size * .3f));
        }
        int before = _vertices.Count, along = size.X >= size.Y && size.X >= size.Z ? 0 : size.Y >= size.Z ? 1 : 2;
        var from = new Vector2(SeededNoise.At(seed, 21), SeededNoise.At(seed, 22)) * 7;
        var back = Quaternion.Conjugate(q);
        var inset = new Vector3[8, 3];
        for (int c = 0; c < 8; c++)
            for (int axis = 0; axis < 3; axis++)
            {
                var p = corners[c];
                for (int other = 0; other < 3; other++)
                    if (other != axis) p += Vector3.Normalize(corners[c ^ (1 << other)] - corners[c]) * bevel;
                inset[c, axis] = Vector3.Transform(p, q) + center;
            }
        var edge = (color * worn) with { W = color.W };
        for (int axis = 0; axis < 3; axis++)
        {
            int u = 1 << (axis + 1) % 3, v = 1 << (axis + 2) % 3, w = 1 << axis, a = (axis + 1) % 3, b = (axis + 2) % 3;
            foreach (int s in (ReadOnlySpan<int>)[0, w]) Face(center, color, inset[s, axis], inset[s | u, axis], inset[s | u | v, axis], inset[s | v, axis]);
            foreach (int e in (ReadOnlySpan<int>)[0, u, v, u | v]) Face(center, edge, inset[e, a], inset[e | w, a], inset[e | w, b], inset[e, b]);
        }
        for (int c = 0; c < 8; c++) Face(center, edge, inset[c, 0], inset[c, 1], inset[c, 2]);
        for (int i = before; i < _vertices.Count; i++)
        {
            Vector3 p = Vector3.Transform(_vertices[i].Position - center, back), n = Vector3.Abs(Vector3.Transform(_vertices[i].Normal, back));
            int facing = n.X >= n.Y && n.X >= n.Z ? 0 : n.Y >= n.Z ? 1 : 2, v = facing == along ? (along + 1) % 3 : along;
            _maps[i] = from + new Vector2(p[3 - facing - v], p[v]);
        }
    }

    /// <summary>A profile of radii and offsets that is turned around an axis from <paramref name="center"/>. Normals are smooth both ways.</summary>
    public void Lathe(Vector3 center, Vector3 axis, int sides, Func<int, Vector4> color, float flat, params (float Radius, float Along)[] profile)
    {
        axis = Vector3.Normalize(axis);
        var x = Vector3.Normalize(Vector3.Cross(MathF.Abs(axis.Z) > .9f ? Vector3.UnitX : Vector3.UnitZ, axis));
        var y = Vector3.Cross(axis, x);
        uint first = (uint)_vertices.Count;
        for (int p = 0; p < profile.Length; p++)
        {
            var a = profile[Math.Max(0, p - 1)];
            var b = profile[Math.Min(profile.Length - 1, p + 1)];
            var slope = Vector2.Normalize(new(b.Along - a.Along, a.Radius - b.Radius));
            for (int s = 0; s <= sides; s++)
            {
                var (sin, cos) = MathF.SinCos(MathF.Tau * s / sides);
                var around = x * cos + y * sin * flat;
                var normal = Vector3.Normalize((x * cos * flat + y * sin) * slope.X + axis * slope.Y);
                _vertices.Add(new(center + around * profile[p].Radius + axis * profile[p].Along, normal, color(p), default));
            }
        }
        uint row = (uint)sides + 1;
        for (uint p = 0; p + 1 < profile.Length; p++)
            for (uint s = 0; s < sides; s++)
            {
                uint a = first + p * row + s, b = a + 1, c = a + row, d = c + 1;
                // At a tip a quad is one triangle.
                if (profile[p].Radius > 0) _indices.AddRange([a, b, d]);
                if (profile[p + 1].Radius > 0) _indices.AddRange([a, d, c]);
            }
    }

    /// <summary>A round limb between two points, with a rounded end on either side.</summary>
    public void Limb(Vector3 from, Vector3 to, float start, float end, Vector4 color, float flat = 1)
    {
        float length = Vector3.Distance(from, to);
        var profile = new (float, float)[10];
        for (int i = 0; i < 5; i++)
        {
            var (s, c) = MathF.SinCos(MathF.PI / 2 * i / 4);
            profile[i] = (start * s, -start * c);
            profile[9 - i] = (end * s, length + end * c);
        }
        Lathe(from, to - from, 14, _ => color, flat, profile);
    }

    /// <summary>The mesh with surface maps that repeat every <paramref name="tile"/> units.</summary>
    public Mesh Mesh(PbrMaterial material, SurfaceMaps maps, float tile)
    {
        // Blocks bring their own places. A shape with anything else in it is projected as a whole.
        if (_maps.Count < _vertices.Count) return Finishes.Apply(Mesh(material), maps, tile);
        return new([.. _vertices], [.. _indices]) { Material = material, Maps = maps, Uv1 = [.. Enumerable.Range(0, _vertices.Count).Select(i => _maps[i] / tile)] };
    }

    public Mesh Mesh(PbrMaterial material) => new([.. _vertices], [.. _indices]) { Material = material };
}
