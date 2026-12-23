using System.Numerics;
using Mantis.Rendering;
using static System.MathF;

namespace MantisProject;

/// <summary>Collects boxes, tubes and curved sheets into one mesh, with texture coordinates in meters.</summary>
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

    /// <summary>A box whose grain runs along its longest side.</summary>
    public Shapes Box(Vector3 center, Vector3 size, Vector3 color, Quaternion? turn = null)
    {
        var q = turn ?? Quaternion.Identity;
        int longest = size.X >= size.Y && size.X >= size.Z ? 0 : size.Y >= size.Z ? 1 : 2;
        Span<Vector3> axes = [Vector3.UnitX, Vector3.UnitY, Vector3.UnitZ];
        for (int axis = 0; axis < 3; axis++)
            foreach (float side in (ReadOnlySpan<float>)[-1, 1])
            {
                int along = axis == longest ? (axis + 1) % 3 : longest, other = 3 - axis - along;
                Vector3 n = axes[axis] * side, u = axes[along];
                var v = Vector3.Cross(n, u);
                Vector3 hu = u * size[along] / 2, hv = v * size[other] / 2, middle = n * size[axis] / 2;
                Vector3 At(Vector3 p) => center + Vector3.Transform(p, q);
                Quad(At(middle - hu - hv), At(middle + hu - hv), At(middle + hu + hv), At(middle - hu + hv), color, new(size[along], size[other]));
            }
        return this;
    }

    /// <summary>A round bar or cone from one point to another.</summary>
    public Shapes Tube(Vector3 from, Vector3 to, float start, float end, Vector3 color, int sides = 10, bool capped = true)
    {
        var along = Vector3.Normalize(to - from);
        var x = Vector3.Normalize(Vector3.Cross(along, Abs(along.Y) > .9f ? Vector3.UnitX : Vector3.UnitY));
        var z = Vector3.Cross(x, along);
        float length = Vector3.Distance(from, to);
        uint n = (uint)_vertices.Count;
        for (int i = 0; i <= sides; i++)
        {
            float a = Tau * i / sides;
            var out1 = x * Cos(a) + z * Sin(a);
            var normal = Vector3.Normalize(out1 + along * ((start - end) / length));
            _vertices.Add(new(from + out1 * start, normal, new(color, 1), new(0, a * Max(start, end))));
            _vertices.Add(new(to + out1 * end, normal, new(color, 1), new(length, a * Max(start, end))));
        }
        for (uint i = 0; i < sides; i++) _indices.AddRange([n + 2 * i, n + 2 * i + 2, n + 2 * i + 3, n + 2 * i, n + 2 * i + 3, n + 2 * i + 1]);
        if (!capped) return this;
        foreach (var (at, radius, normal) in (ReadOnlySpan<(Vector3, float, Vector3)>)[(from, start, -along), (to, end, along)])
        {
            if (radius < .001f) continue;
            uint m = (uint)_vertices.Count;
            _vertices.Add(new(at, normal, new(color, 1), default));
            for (int i = 0; i <= sides; i++)
            {
                float a = Tau * i / sides;
                _vertices.Add(new(at + (x * Cos(a) + z * Sin(a)) * radius, normal, new(color, 1), new Vector2(Cos(a), Sin(a)) * radius));
            }
            for (uint i = 1; i <= sides; i++) _indices.AddRange(normal == along ? [m, m + i, m + i + 1] : [m, m + i + 1, m + i]);
        }
        return this;
    }

    /// <summary>A ring, such as a tyre or a lifebuoy.</summary>
    public Shapes Ring(Vector3 center, Vector3 axis, float radius, float thick, Vector3 color, Vector3? second = null)
    {
        axis = Vector3.Normalize(axis);
        var x = Vector3.Normalize(Vector3.Cross(axis, Abs(axis.Y) > .9f ? Vector3.UnitX : Vector3.UnitY));
        var y = Vector3.Cross(axis, x);
        const int Around = 20, Sides = 8;
        return Sheet(Around, Sides, (u, v) =>
        {
            var spoke = x * Cos(u * Tau) + y * Sin(u * Tau);
            return center + spoke * (radius + thick * Cos(v * Tau)) + axis * (thick * Sin(v * Tau));
        }, (u, _) => second is { } other && (int)(u * 8) % 2 == 0 ? other : color, new(radius * Tau, thick * Tau));
    }

    public Shapes Ball(Vector3 center, Vector3 radius, Vector3 color) => Sheet(14, 9, (u, v) =>
        center + new Vector3(Cos(u * Tau) * Sin(v * PI), Cos(v * PI), Sin(u * Tau) * Sin(v * PI)) * radius, (_, _) => color, new(3 * radius.X, 2 * radius.Y));

    /// <summary>A smooth surface over two parameters from 0 to 1. Every strip between two rows can have its own color.</summary>
    public Shapes Sheet(int across, int down, Func<float, float, Vector3> at, Func<float, float, Vector3> color, Vector2 size, bool flip = false)
    {
        Vertex Make(float u, float v, Vector3 tint)
        {
            const float e = .004f;
            var du = at(Min(u + e, 1), v) - at(Max(u - e, 0), v);
            var dv = at(u, Min(v + e, 1)) - at(u, Max(v - e, 0));
            var normal = Vector3.Cross(dv, du);
            if (!(normal.LengthSquared() >= 1e-14f)) normal = at(u, v) - at(u, v < .5f ? 1 : 0);
            if (!(normal.LengthSquared() >= 1e-14f)) normal = Vector3.UnitY;
            return new(at(u, v), Vector3.Normalize(flip ? -normal : normal), new(tint, 1), new Vector2(u, v) * size);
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
                _indices.AddRange(flip ? [n + 2 * i, n + 2 * i + 2, n + 2 * i + 1, n + 2 * i + 1, n + 2 * i + 2, n + 2 * i + 3]
                    : [n + 2 * i, n + 2 * i + 1, n + 2 * i + 2, n + 2 * i + 1, n + 2 * i + 3, n + 2 * i + 2]);
        }
        return this;
    }

    public Mesh Build(PbrMaterial material, SurfaceMaps? maps = null, float scale = 1)
    {
        Vertex[] vertices = [.. _vertices.Select(v => v with { UV = v.UV * scale })];
        // Poles and closed ends collapse some triangles to nothing.
        return Geometry.RemoveDegenerateTriangles(new(vertices, [.. _indices]) { Material = material, Maps = maps, Uv1 = maps == null ? null : new Vector2[vertices.Length] });
    }
}
