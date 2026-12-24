using System.Numerics;
using Mantis.Rendering;
using static System.MathF;

namespace MantisProject;

/// <summary>Merges boxes and faces that share a surface. Texture coordinates are meters along each face, so photographs keep their scale.</summary>
internal sealed class Mason
{
    private readonly List<Vertex> _vertices = [];
    private readonly List<uint> _indices = [];
    private int _part;

    /// <summary>A display color as linear reflectance.</summary>
    public static Vector3 Tone(int rgb)
    {
        static float Linear(int c) => Pow(c / 255f, 2.2f);
        return new(Linear(rgb >> 16 & 255), Linear(rgb >> 8 & 255), Linear(rgb & 255));
    }

    /// <summary>Four corners in order around the face. The winding follows the normals.</summary>
    public void Quad(Vertex a, Vertex b, Vertex c, Vertex d)
    {
        uint k = (uint)_vertices.Count;
        _vertices.AddRange([a, b, c, d]);
        var face = Vector3.Cross(b.Position - a.Position, c.Position - a.Position) + Vector3.Cross(c.Position - a.Position, d.Position - a.Position);
        bool forward = Vector3.Dot(face, a.Normal + b.Normal + c.Normal + d.Normal) > 0;
        _indices.AddRange(forward ? [k, k + 1, k + 2, k, k + 2, k + 3] : [k, k + 2, k + 1, k, k + 3, k + 2]);
    }

    /// <summary>A flat field of small quads, so that its color and height can change along it.</summary>
    public void Field(Vector3 origin, Vector3 u, Vector3 v, Vector3 normal, int columns, int rows, Func<float, float, (float Rise, Vector3 Color)> shape)
    {
        Vertex At(int i, int j)
        {
            float s = i / (float)columns, t = j / (float)rows;
            var (rise, color) = shape(s * u.Length(), t * v.Length());
            return new(origin + u * s + v * t + normal * rise, normal, new(color, 1), new(s * u.Length(), -t * v.Length()));
        }
        for (int j = 0; j < rows; j++)
        for (int i = 0; i < columns; i++) Quad(At(i, j), At(i + 1, j), At(i + 1, j + 1), At(i, j + 1));
    }

    /// <summary>A beveled box. The grain runs along its longest side and every box takes another part of the photograph.</summary>
    public void Block(Matrix4x4 place, Vector3 size, Vector3 color, float bevel)
    {
        var half = size * .5f;
        var tint = new Vector4(color, 1);
        int grain = size.Y >= size.X && size.Y >= size.Z ? 1 : size.X >= size.Z ? 0 : 2;
        var part = new Vector2(_part * .7548777f % 1, _part++ * .5698403f % 1) * 7;
        Vertex At(int axis, int corner)
        {
            Span<float> sign = [(corner & 1) == 0 ? -1 : 1, (corner & 2) == 0 ? -1 : 1, (corner & 4) == 0 ? -1 : 1];
            Vector3 p = default, n = default;
            for (int i = 0; i < 3; i++) p[i] = sign[i] * (half[i] - (i == axis ? 0 : bevel));
            n[axis] = sign[axis];
            int v = axis == grain ? (axis + 1) % 3 : grain;
            return new(Vector3.Transform(p, place), Vector3.TransformNormal(n, place), tint, part + new Vector2(p[3 - axis - v], -p[v]));
        }
        for (int axis = 0; axis < 3; axis++)
        {
            int u = 1 << (axis + 1) % 3, v = 1 << (axis + 2) % 3;
            foreach (int side in (ReadOnlySpan<int>)[0, 1 << axis])
                Quad(At(axis, side), At(axis, side | u), At(axis, side | u | v), At(axis, side | v));
            int a = (axis + 1) % 3, b = (axis + 2) % 3, along = 1 << axis;
            for (int i = 0; i < 4; i++)
            {
                int corner = ((i & 1) != 0 ? u : 0) | ((i & 2) != 0 ? v : 0);
                Quad(At(a, corner), At(a, corner | along), At(b, corner | along), At(b, corner));
            }
        }
        for (int corner = 0; corner < 8; corner++)
        {
            var (a, b, c) = (At(0, corner), At(1, corner), At(2, corner));
            Quad(a, b, c, c);
        }
    }

    /// <summary>A turned profile around the vertical axis, smooth between its rings.</summary>
    public static Mesh Turn(int sides, ReadOnlySpan<Vector2> profile, PbrMaterial material)
    {
        var vertices = new List<Vertex>();
        var indices = new List<uint>();
        for (int i = 0; i < profile.Length; i++)
        {
            var along = profile[Math.Min(i + 1, profile.Length - 1)] - profile[Math.Max(i - 1, 0)];
            var lean = Vector2.Normalize(new(along.Y, -along.X));
            for (int j = 0; j <= sides; j++)
            {
                float angle = j * Tau / sides;
                vertices.Add(new(new(Sin(angle) * profile[i].X, profile[i].Y, Cos(angle) * profile[i].X),
                    new(Sin(angle) * lean.X, lean.Y, Cos(angle) * lean.X), Vector4.One, new(j / (float)sides, i / (float)(profile.Length - 1))));
                if (i == 0 || j == 0) continue;
                uint k = (uint)(i * (sides + 1) + j), under = k - (uint)sides - 1;
                indices.AddRange([under - 1, under, k, under - 1, k, k - 1]);
            }
        }
        return Geometry.RemoveDegenerateTriangles(new([.. vertices], [.. indices]) { Material = material });
    }

    public Mesh Finish(PbrMaterial material, SurfaceMaps maps, float tile)
    {
        var vertices = _vertices.Select(v => v with { UV = v.UV / tile }).ToArray();
        return Geometry.RemoveDegenerateTriangles(new(vertices, [.. _indices]) { Material = material, Maps = maps, Uv1 = Array.ConvertAll(vertices, v => v.UV) });
    }

    /// <summary>Smooth value noise from 0 to 1.</summary>
    public static float Noise(float x, float y)
    {
        static float Hash(int x, int y)
        {
            uint h = unchecked((uint)(x * 374761393 + y * 668265263));
            h = (h ^ h >> 13) * 1274126177;
            return (h ^ h >> 16) / (float)uint.MaxValue;
        }
        var (fx, fy) = (Floor(x), Floor(y));
        var (tx, ty) = (x - fx, y - fy);
        var (ix, iy) = ((int)fx, (int)fy);
        tx *= tx * (3 - 2 * tx);
        ty *= ty * (3 - 2 * ty);
        return float.Lerp(float.Lerp(Hash(ix, iy), Hash(ix + 1, iy), tx), float.Lerp(Hash(ix, iy + 1), Hash(ix + 1, iy + 1), tx), ty);
    }
}
