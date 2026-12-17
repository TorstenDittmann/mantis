using System.Numerics;
using Mantis.Rendering;

namespace Mantis.LockedGate.View;

/// <summary>Small flat-shaded model builder. All faces are baked once when the room is loaded.</summary>
internal sealed class ModelBuilder
{
    private readonly List<Vertex> _vertices = [];
    private readonly List<uint> _indices = [];

    public Mesh Build() => new(_vertices.ToArray(), _indices.ToArray());

    public static Vector4 Tint(int color, float a = 1) =>
        new((color >> 16) / 255f, ((color >> 8) & 255) / 255f, (color & 255) / 255f, a);

    public void Block(Vector3 center, Vector3 size, int color, bool lit = true, float tilt = 0)
    {
        float sin = MathF.Sin(tilt), cos = MathF.Cos(tilt);
        Vector3 x = new(cos, sin, 0);
        Vector3 y = new(-sin, cos, 0);
        var i = x * (size.X / 2);
        var j = y * (size.Y / 2);
        var k = Vector3.UnitZ * (size.Z / 2);
        var tint = Tint(color);
        Face(i, j, k, x);
        Face(-i, k, j, -x);
        Face(j, k, i, y);
        Face(-j, i, k, -y);
        Face(k, i, j, Vector3.UnitZ);
        Face(-k, j, i, -Vector3.UnitZ);

        void Face(Vector3 offset, Vector3 u, Vector3 v, Vector3 n)
        {
            var p = center + offset;
            Quad(p - u - v, p + u - v, p + u + v, p - u + v, lit ? n : default, tint);
        }
    }

    public void Frustum(Vector3 center, float bottom, float top, float height, int color, int sides = 8, bool lit = true)
    {
        var tint = Tint(color);
        var p = center - Vector3.UnitY * (height / 2);
        var q = p + Vector3.UnitY * height;
        for (int i = 0; i < sides; i++)
        {
            Vector3 a = Direction(i), b = Direction(i + 1);
            var n = Vector3.Normalize((a + b) * (height / 2) + Vector3.UnitY * (bottom - top));
            Quad(p + a * bottom, q + a * top, q + b * top, p + b * bottom, lit ? n : default, tint);
            if (top > 0)
                Triangle(q, q + b * top, q + a * top, lit ? Vector3.UnitY : default, tint);
        }

        Vector3 Direction(int i)
        {
            float angle = (i + .5f) * MathF.Tau / sides;
            return new(MathF.Sin(angle), 0, MathF.Cos(angle));
        }
    }

    public void Disc(Vector3 center, float rx, float rz, int color)
    {
        const int count = 14;
        for (int i = 0; i < count; i++)
            Triangle(center, Edge(i + 1), Edge(i), default, Tint(color));

        Vector3 Edge(int i)
        {
            float angle = i * MathF.Tau / count;
            return center + new Vector3(rx * MathF.Cos(angle), 0, rz * MathF.Sin(angle));
        }
    }

    private void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 normal, Vector4 tint)
    {
        uint start = (uint)_vertices.Count;
        Triangle(a, b, c, normal, tint);
        _vertices.Add(new(d, normal, tint, default));
        _indices.Add(start);
        _indices.Add(start + 2);
        _indices.Add(start + 3);
    }

    private void Triangle(Vector3 a, Vector3 b, Vector3 c, Vector3 normal, Vector4 tint)
    {
        Add(a);
        Add(b);
        Add(c);

        void Add(Vector3 p)
        {
            _indices.Add((uint)_vertices.Count);
            _vertices.Add(new(p, normal, tint, default));
        }
    }
}
