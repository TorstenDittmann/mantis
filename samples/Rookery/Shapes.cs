using System.Numerics;
using Mantis.Rendering;

namespace Rookery;

/// <summary>Builds one mesh from boxes, wedges, cylinders and flat faces, each with outward winding.</summary>
public sealed class Shapes
{
    private readonly List<Vertex> _vertices = [];
    private readonly List<uint> _indices = [];

    public int Triangles => _indices.Count / 3;

    /// <summary>A flat polygon, wound so its normal points away from <paramref name="inside"/>.</summary>
    public void Face(ReadOnlySpan<Vector3> corners, Vector3 inside, Vector4 color)
    {
        var normal = Vector3.Normalize(Vector3.Cross(corners[1] - corners[0], corners[2] - corners[0]));
        bool flip = Vector3.Dot(normal, corners[0] - inside) < 0;
        if (flip) normal = -normal;
        uint first = (uint)_vertices.Count;
        foreach (var corner in corners) _vertices.Add(new(corner, normal, color, Vector2.Zero));
        for (int i = 1; i + 1 < corners.Length; i++)
            if (flip) _indices.AddRange([first, first + (uint)i + 1, first + (uint)i]);
            else _indices.AddRange([first, first + (uint)i, first + (uint)i + 1]);
    }

    /// <summary>A unit cube centred on the origin, transformed. Leave out the bottom for things that stand on the ground.</summary>
    public void Box(Matrix4x4 transform, Vector4 color, bool bottom = true)
    {
        var inside = Vector3.Transform(Vector3.Zero, transform);
        Span<Vector3> q = stackalloc Vector3[4];
        for (int axis = 0; axis < 3; axis++)
        for (int side = -1; side <= 1; side += 2)
        {
            if (axis == 1 && side < 0 && !bottom) continue;
            for (int k = 0; k < 4; k++)
            {
                float a = (k is 1 or 2) ? .5f : -.5f, b = k < 2 ? -.5f : .5f, c = side * .5f;
                var p = axis switch { 0 => new Vector3(c, a, b), 1 => new Vector3(a, c, b), _ => new Vector3(a, b, c) };
                q[k] = Vector3.Transform(p, transform);
            }
            Face(q, inside, color);
        }
    }

    public void Box(Vector3 center, Vector3 size, Vector4 color, float turn = 0, bool bottom = true) =>
        Box(Matrix4x4.CreateScale(size) * Matrix4x4.CreateRotationY(turn) * Matrix4x4.CreateTranslation(center), color, bottom);

    /// <summary>A gable: a triangular prism with its ridge along X, base on y = 0 from z = -d/2 to d/2, apex at height h.</summary>
    public void Wedge(Vector3 baseCenter, float width, float depth, float height, Vector4 color)
    {
        float x0 = baseCenter.X - width / 2, x1 = baseCenter.X + width / 2, y = baseCenter.Y, z = baseCenter.Z;
        var inside = baseCenter + new Vector3(0, height / 3, 0);
        foreach (float x in new[] { x0, x1 })
            Face([new(x, y, z - depth / 2), new(x, y, z + depth / 2), new(x, y + height, z)], inside, color);
    }

    /// <summary>An upright cylinder or cone standing on <paramref name="bottom"/>.</summary>
    public void Cylinder(Vector3 bottom, float radius, float topRadius, float height, int sides, Vector4 color, bool cap = true)
    {
        var inside = bottom + new Vector3(0, height / 2, 0);
        Span<Vector3> q = stackalloc Vector3[4];
        for (int i = 0; i < sides; i++)
        {
            float a0 = MathF.Tau * i / sides, a1 = MathF.Tau * (i + 1) / sides;
            var d0 = new Vector3(MathF.Cos(a0), 0, MathF.Sin(a0));
            var d1 = new Vector3(MathF.Cos(a1), 0, MathF.Sin(a1));
            if (topRadius > 0)
            {
                q[0] = bottom + d0 * radius; q[1] = bottom + d1 * radius;
                q[2] = bottom + d1 * topRadius + Vector3.UnitY * height; q[3] = bottom + d0 * topRadius + Vector3.UnitY * height;
                Face(q, inside, color);
            }
            else Face([bottom + d0 * radius, bottom + d1 * radius, bottom + Vector3.UnitY * height], inside - Vector3.UnitY * height * .4f, color);
        }
        if (!cap || topRadius <= 0) return;
        var top = new Vector3[sides];
        for (int i = 0; i < sides; i++)
        {
            float a = MathF.Tau * i / sides;
            top[i] = bottom + new Vector3(MathF.Cos(a) * topRadius, height, MathF.Sin(a) * topRadius);
        }
        Face(top, inside, color);
    }

    public Mesh Build(PbrMaterial material) => new(_vertices.ToArray(), _indices.ToArray()) { Material = material };
}
