using System.Numerics;
using Mantis.Rendering;

namespace MantisProject;

/// <summary>Collects boxes and quads of any color into one mesh.</summary>
internal sealed class Shape
{
    private readonly List<Vertex> _vertices = [];
    private readonly List<uint> _indices = [];

    public static Vector4 Rgb(float r, float g, float b) => new(r, g, b, 1);

    /// <summary>Four corners that run counter-clockwise when seen from the front.</summary>
    public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector4 color)
    {
        var normal = Vector3.Cross(c - a, d - b);
        if (normal.LengthSquared() < 1e-12f) return;
        normal = Vector3.Normalize(normal);
        Quad(a, b, c, d, normal, normal, color, color);
    }

    /// <summary>The same with a normal and a color for each end, for shapes that bend from <c>ab</c> to <c>cd</c>.</summary>
    public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 near, Vector3 far, Vector4 color, Vector4 farColor, Vector4 uv = default)
    {
        uint first = (uint)_vertices.Count;
        // The kerbs and painted markings use just the clean shoulder of the asphalt.
        // A constant UV leaves the anisotropic footprint undefined on these faces.
        if (uv == default) uv = new(.01f, .01f, .11f, .1f);
        _vertices.AddRange([new(a, near, color, new(uv.X, uv.Y)), new(b, near, color, new(uv.Z, uv.Y)),
            new(c, far, farColor, new(uv.Z, uv.W)), new(d, far, farColor, new(uv.X, uv.W))]);
        // Deck strips keep a continuous UV direction around banks and loops. Wind their
        // triangles toward the supplied surface normals so the mapped faces stay visible.
        Triangle(1, 2, Vector3.Cross(b - a, c - a), near);
        Triangle(2, 3, Vector3.Cross(c - a, d - a), far);

        void Triangle(uint i, uint j, Vector3 cross, Vector3 normal)
        {
            if (cross.LengthSquared() < 1e-12f) return;
            if (Vector3.Dot(cross, normal) < 0) (i, j) = (j, i);
            _indices.AddRange([first, first + i, first + j]);
        }
    }

    public void Box(Vector3 center, Vector3 size, Vector4 color, Matrix4x4? turn = null)
    {
        uint first = (uint)_vertices.Count;
        var frame = turn ?? Matrix4x4.Identity;
        foreach (var v in Geometry.Cube.Vertices)
            _vertices.Add(new(Vector3.Transform(v.Position * size, frame) + center, Vector3.TransformNormal(v.Normal, frame), color, default));
        foreach (uint i in Geometry.Cube.Indices) _indices.Add(first + i);
    }

    /// <summary>A square bar between two points.</summary>
    public void Bar(Vector3 from, Vector3 to, float width, Vector4 color)
    {
        var z = Vector3.Normalize(to - from);
        var x = Vector3.Normalize(Vector3.Cross(MathF.Abs(z.Y) > .95f ? Vector3.UnitZ : Vector3.UnitY, z));
        var y = Vector3.Cross(z, x);
        Box((from + to) / 2, new(width, width, Vector3.Distance(from, to)), color, new(x.X, x.Y, x.Z, 0, y.X, y.Y, y.Z, 0, z.X, z.Y, z.Z, 0, 0, 0, 0, 1));
    }

    /// <summary>A profile of radii and offsets that is turned around an axis from <paramref name="center"/>.</summary>
    public void Lathe(Vector3 center, Vector3 axis, int sides, Func<int, int, Vector4> color, params (float Radius, float Along)[] profile)
    {
        axis = Vector3.Normalize(axis);
        var x = Vector3.Normalize(Vector3.Cross(MathF.Abs(axis.Y) > .9f ? Vector3.UnitZ : Vector3.UnitY, axis));
        var y = Vector3.Cross(axis, x);
        for (int p = 0; p + 1 < profile.Length; p++)
            for (int s = 0; s < sides; s++)
            {
                var (r0, h0) = profile[p];
                var (r1, h1) = profile[p + 1];
                Vector3 a = Out(s), b = Out(s + 1);
                var slope = Vector2.Normalize(new(h1 - h0, r0 - r1));
                // Smooth around the axis, with a crease between two rings of the profile.
                Vector3 na = Vector3.Normalize(a * slope.X + axis * slope.Y), nb = Vector3.Normalize(b * slope.X + axis * slope.Y);
                uint first = (uint)_vertices.Count;
                var c = color(p, s);
                _vertices.AddRange([new(center + a * r0 + axis * h0, na, c, default), new(center + b * r0 + axis * h0, nb, c, default),
                    new(center + b * r1 + axis * h1, nb, c, default), new(center + a * r1 + axis * h1, na, c, default)]);
                if (r0 > 1e-5f) _indices.AddRange([first, first + 1, first + 2]);
                if (r1 > 1e-5f) _indices.AddRange([first, first + 2, first + 3]);
            }

        Vector3 Out(int side)
        {
            var (sin, cos) = MathF.SinCos(MathF.Tau * side / sides);
            return x * cos + y * sin;
        }
    }

    public Mesh Mesh(PbrMaterial material, TextureMap? texture = null) => new([.. _vertices], [.. _indices])
    {
        Material = material,
        Maps = texture == null ? null : new(texture),
        Uv1 = texture == null ? null : new Vector2[_vertices.Count]
    };
}
