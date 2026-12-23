using System.Numerics;
using Mantis.Rendering;
using static System.MathF;

namespace MantisProject;

/// <summary>Collects flat and curved sheets into one mesh, with texture coordinates in meters.</summary>
internal sealed class Shapes
{
    private readonly List<Vertex> _vertices = [];
    private readonly List<uint> _indices = [];

    public Shapes Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 color, Vector2 size)
    {
        var normal = Vector3.Normalize(Vector3.Cross(c - a, d - b));
        uint n = (uint)_vertices.Count;
        _vertices.AddRange([new(a, normal, new(color, 1), new(0, size.Y)), new(b, normal, new(color, 1), size), new(c, normal, new(color, 1), new(size.X, 0)), new(d, normal, new(color, 1), default)]);
        _indices.AddRange([n, n + 1, n + 2, n, n + 2, n + 3]);
        return this;
    }

    public Shapes Ball(Vector3 center, Vector3 radius, Vector3 color) => Sheet(14, 9, (u, v) =>
        center + new Vector3(Cos(u * Tau) * Sin(v * PI), Cos(v * PI), Sin(u * Tau) * Sin(v * PI)) * radius, (_, _) => color, new(3 * radius.X, 2 * radius.Y));

    /// <summary>A smooth surface over two parameters from 0 to 1. Every strip between two rows can have its own color.</summary>
    public Shapes Sheet(int across, int down, Func<float, float, Vector3> at, Func<float, float, Vector3> color, Vector2 size, Func<Vector3, Vector2>? map = null)
    {
        Vertex Make(float u, float v, Vector3 tint)
        {
            const float e = .004f;
            var du = at(Min(u + e, 1), v) - at(Max(u - e, 0), v);
            var dv = at(u, Min(v + e, 1)) - at(u, Max(v - e, 0));
            var normal = Vector3.Cross(dv, du);
            if (!(normal.LengthSquared() >= 1e-14f)) normal = at(u, v) - at(u, v < .5f ? 1 : 0);
            if (!(normal.LengthSquared() >= 1e-14f)) normal = Vector3.UnitY;
            return new(at(u, v), Vector3.Normalize(normal), new(tint, 1), map?.Invoke(at(u, v)) ?? new Vector2(u, v) * size);
        }
        for (int j = 0; j < down; j++)
        {
            uint n = (uint)_vertices.Count;
            float v0 = (float)j / down, v1 = (float)(j + 1) / down;
            for (int i = 0; i <= across; i++)
            {
                float u = (float)i / across;
                var tint = color(Min((i + .5f) / across, 1), (v0 + v1) / 2);
                _vertices.Add(Make(u, v0, tint));
                _vertices.Add(Make(u, v1, tint));
            }
            for (uint i = 0; i < across; i++)
                _indices.AddRange([n + 2 * i, n + 2 * i + 1, n + 2 * i + 2, n + 2 * i + 1, n + 2 * i + 3, n + 2 * i + 2]);
        }
        return this;
    }

    public Mesh Build(PbrMaterial material, SurfaceMaps? maps = null)
    {
        // Poles and closed ends collapse some triangles to nothing.
        return Geometry.RemoveDegenerateTriangles(new([.. _vertices], [.. _indices]) { Material = material, Maps = maps, Uv1 = maps == null ? null : new Vector2[_vertices.Count] });
    }
}
