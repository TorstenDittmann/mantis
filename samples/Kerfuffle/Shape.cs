using System.Numerics;
using Mantis.Rendering;
using static System.Numerics.Vector3;

namespace MantisProject;

/// <summary>Collects boxes, turned parts, tubes, leaves and lumps of any color into one mesh.</summary>
/// <param name="detail">Bends and rounds have this share of their steps, for a mesh that is seen from far away.</param>
internal sealed class Shape(float detail = 1)
{
    private readonly List<Vertex> _vertices = [];
    private readonly List<uint> _indices = [];

    public static Vector4 Rgb(float r, float g, float b) => new(r, g, b, 1);
    public static Vector4 Tone(Vector4 color, float by) => new(color.X * by, color.Y * by, color.Z * by, color.W);

    /// <summary>Four corners that run counter-clockwise when seen from the front.</summary>
    public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector4 color)
    {
        var normal = Cross(c - a, d - b);
        if (normal.LengthSquared() < 1e-12f) return;
        normal = Normalize(normal);
        Quad(a, b, c, d, normal, normal, color, color);
    }

    /// <summary>The same with a normal and a color for each end, for shapes that bend from <c>ab</c> to <c>cd</c>.</summary>
    public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 near, Vector3 far, Vector4 color, Vector4 farColor)
    {
        uint first = (uint)_vertices.Count;
        _vertices.AddRange([new(a, near, color, default), new(b, near, color, default), new(c, far, farColor, default), new(d, far, farColor, default)]);
        if (Cross(b - a, c - a).LengthSquared() > 1e-12f) _indices.AddRange([first, first + 1, first + 2]);
        if (Cross(c - a, d - a).LengthSquared() > 1e-12f) _indices.AddRange([first, first + 2, first + 3]);
    }

    public void Box(Vector3 center, Vector3 size, Vector4 color, Matrix4x4? turn = null)
    {
        uint first = (uint)_vertices.Count;
        var frame = turn ?? Matrix4x4.Identity;
        foreach (var v in Geometry.Cube.Vertices)
            _vertices.Add(new(Transform(v.Position * size, frame) + center, TransformNormal(v.Normal, frame), color, default));
        foreach (uint i in Geometry.Cube.Indices) _indices.Add(first + i);
    }

    /// <summary>Keep the vertex colors unless a replacement is supplied.</summary>
    public void Add(Mesh mesh, Matrix4x4 frame, Vector4? color = null)
    {
        uint first = (uint)_vertices.Count;
        foreach (var v in mesh.Vertices) _vertices.Add(new(Transform(v.Position, frame), Normalize(TransformNormal(v.Normal, frame)), color ?? v.Color, v.UV));
        foreach (uint i in mesh.Indices) _indices.Add(first + i);
    }

    /// <summary>A profile of radii and offsets that is turned around an axis from <paramref name="center"/>. It is smooth where the profile bends little.</summary>
    public void Lathe(Vector3 center, Vector3 axis, int sides, Func<int, int, Vector4> color, params (float Radius, float Along)[] profile)
    {
        if (detail < 1) sides = Math.Max(4, (int)(sides * detail));
        axis = Normalize(axis);
        var x = Normalize(Cross(MathF.Abs(axis.Y) > .9f ? UnitZ : UnitY, axis));
        var y = Cross(axis, x);
        Vector2 Slope(int p)
        {
            var d = new Vector2(profile[p + 1].Along - profile[p].Along, profile[p].Radius - profile[p + 1].Radius);
            return d.LengthSquared() > 1e-12f ? Vector2.Normalize(d) : Vector2.UnitY;
        }
        for (int p = 0; p + 1 < profile.Length; p++)
        {
            var own = Slope(p);
            Vector2 low = p > 0 && Vector2.Dot(Slope(p - 1), own) > .75f ? Vector2.Normalize(Slope(p - 1) + own) : own;
            Vector2 high = p + 2 < profile.Length && Vector2.Dot(Slope(p + 1), own) > .75f ? Vector2.Normalize(Slope(p + 1) + own) : own;
            var (r0, h0) = profile[p];
            var (r1, h1) = profile[p + 1];
            for (int s = 0; s < sides; s++)
            {
                Vector3 a = Out(s), b = Out(s + 1);
                uint first = (uint)_vertices.Count;
                var c = color(p, s);
                _vertices.AddRange([new(center + a * r0 + axis * h0, a * low.X + axis * low.Y, c, default), new(center + b * r0 + axis * h0, b * low.X + axis * low.Y, c, default),
                    new(center + b * r1 + axis * h1, b * high.X + axis * high.Y, c, default), new(center + a * r1 + axis * h1, a * high.X + axis * high.Y, c, default)]);
                if (r0 > 1e-5f) _indices.AddRange([first, first + 1, first + 2]);
                if (r1 > 1e-5f) _indices.AddRange([first, first + 2, first + 3]);
            }
        }

        Vector3 Out(int side)
        {
            var (sin, cos) = MathF.SinCos(MathF.Tau * (side % sides) / sides);
            return x * cos + y * sin;
        }
    }

    /// <summary>
    /// A bent sheet or a closed surface from a function of two numbers from 0 to 1, with smooth normals. <paramref name="round"/>
    /// joins its two sides.
    /// </summary>
    public void Sheet(int along, int across, Func<float, float, Vector3> at, Func<float, float, Vector4> color, bool round = false)
    {
        if (detail < 1) (along, across) = (Math.Max(round ? 4 : 2, (int)(along * detail)), Math.Max(round ? 6 : 1, (int)(across * detail)));
        Surface(along, across, at, color, round);
    }

    private void Surface(int along, int across, Func<float, float, Vector3> at, Func<float, float, Vector4> color, bool round)
    {
        var points = new Vector3[(along + 1) * (across + 1)];
        var normals = new Vector3[points.Length];
        for (int i = 0, n = 0; i <= along; i++)
            for (int j = 0; j <= across; j++) points[n++] = at(i / (float)along, round && j == across ? 0 : j / (float)across);
        uint first = (uint)_vertices.Count;
        for (int i = 0; i < along; i++)
            for (int j = 0; j < across; j++)
            {
                int a = i * (across + 1) + j, b = a + 1, c = a + across + 1, d = c + 1;
                foreach (var (p, q, r) in (ReadOnlySpan<(int, int, int)>)[(a, b, d), (a, d, c)])
                {
                    var normal = Cross(points[q] - points[p], points[r] - points[p]);
                    if (normal.LengthSquared() < 1e-12f) continue;
                    normals[p] += normal; normals[q] += normal; normals[r] += normal;
                    _indices.AddRange([first + (uint)p, first + (uint)q, first + (uint)r]);
                }
            }
        for (int i = 0; i <= along; i++)
        {
            int left = i * (across + 1), right = left + across;
            if (round) normals[left] = normals[right] = normals[left] + normals[right];
            // The points of a pole share one normal.
            if (round && (i == 0 || i == along) && (points[left] - points[left + across / 2]).LengthSquared() < 1e-8f)
            {
                var sum = Zero;
                for (int j = 0; j <= across; j++) sum += normals[left + j];
                for (int j = 0; j <= across; j++) normals[left + j] = sum;
            }
        }
        for (int i = 0, n = 0; i <= along; i++)
            for (int j = 0; j <= across; j++, n++)
                _vertices.Add(new(points[n], normals[n].LengthSquared() > 1e-14f ? Normalize(normals[n]) : UnitY, color(i / (float)along, j / (float)across), new(i / (float)along, j / (float)across)));
    }

    /// <summary>A ball with a radius for each axis. <paramref name="dent"/> scales it by the direction from its middle.</summary>
    public void Ball(Vector3 center, Vector3 radius, Vector4 color, int sides = 20, Func<Vector3, float>? dent = null, Func<Vector3, Vector4>? paint = null, Matrix4x4? turn = null)
    {
        var frame = turn ?? Matrix4x4.Identity;
        Vector3 Way(float u, float v)
        {
            var (sin, cos) = MathF.SinCos(MathF.PI * u);
            var (s, c) = MathF.SinCos(MathF.Tau * v);
            return new(sin * s, -cos, sin * c);
        }
        Sheet(sides / 2, sides, (u, v) => { var way = Way(u, v); return center + TransformNormal(way * radius * (dent?.Invoke(way) ?? 1), frame); },
            (u, v) => paint?.Invoke(Way(u, v)) ?? color, round: true);
    }

    /// <summary>A round rod through some points, which can grow thinner.</summary>
    public void Rod(ReadOnlySpan<Vector3> points, float from, float to, Vector4 color, int sides = 8)
    {
        if (detail < 1)
        {
            sides = Math.Max(3, (int)(sides * detail));
            if (points.Length > 3) points = (Vector3[])[points[0], points[points.Length / 2], points[^1]];
        }
        var path = points.ToArray();
        Vector3 At(int i) => path[Math.Clamp(i, 0, path.Length - 1)];
        var side = Normalize(Cross(At(1) - At(0), MathF.Abs(Normalize(At(1) - At(0)).Y) > .9f ? UnitZ : UnitY));
        var frames = new (Vector3 X, Vector3 Y)[path.Length];
        for (int i = 0; i < path.Length; i++)
        {
            var way = Normalize(At(i + 1) - At(i - 1));
            side = Normalize(side - way * Dot(side, way));
            frames[i] = (side, Cross(way, side));
        }
        Surface(path.Length - 1, sides, (u, v) =>
        {
            int i = (int)MathF.Round(u * (path.Length - 1));
            var (sin, cos) = MathF.SinCos(MathF.Tau * v);
            return path[i] + (frames[i].X * cos + frames[i].Y * sin) * float.Lerp(from, to, u);
        }, (_, _) => color, true);
        foreach (int end in (ReadOnlySpan<int>)[0, path.Length - 1])
            Lathe(path[end], end == 0 ? At(0) - At(1) : At(end) - At(end - 1), sides, (_, _) => color, (end == 0 ? from : to, 0), (0, (end == 0 ? from : to) * .5f));
    }

    public Mesh Painted(float metallic, float roughness, Vector3 emissive = default) => new([.. _vertices], [.. _indices]) { Material = new PbrMaterial(Vector4.One, metallic, roughness, emissive) };
    public Mesh Mesh(ShaderMaterial material) => new([.. _vertices], [.. _indices]) { Shading = material };
}
