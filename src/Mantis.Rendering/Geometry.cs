using System.Numerics;

namespace Mantis.Rendering;

public static class Geometry
{
    /// <summary>A centered unit cube with outward face normals and a white tint.</summary>
    public static Mesh Cube { get; } = MakeCube();

    /// <summary>
    /// Conservatively test a world-space box against a view-projection matrix with clip depth [0, w].
    /// Reject a box only when all eight corners lie outside the same clip plane.
    /// </summary>
    public static bool Visible(Vector3 min, Vector3 max, in Matrix4x4 viewProjection)
    {
        int mask = 63;
        for (int i = 0; i < 8 && mask != 0; i++)
        {
            var corner = new Vector3((i & 1) == 0 ? min.X : max.X,
                (i & 2) == 0 ? min.Y : max.Y, (i & 4) == 0 ? min.Z : max.Z);
            Vector4 p = Vector4.Transform(corner, viewProjection);
            mask &= (p.X < -p.W ? 1 : 0) | (p.X > p.W ? 2 : 0)
                | (p.Y < -p.W ? 4 : 0) | (p.Y > p.W ? 8 : 0)
                | (p.Z < 0 ? 16 : 0) | (p.Z > p.W ? 32 : 0);
        }
        return mask == 0;
    }

    /// <summary>
    /// Drop zero-area faces from a static mesh. Returns the source if no faces were removed.
    /// Vertices, material and texture coordinates are shared. Never use this for posed or
    /// shader-deformed meshes where an initially collapsed face may open during animation.
    /// </summary>
    public static Mesh RemoveDegenerateTriangles(Mesh source)
    {
        ArgumentNullException.ThrowIfNull(source);
        var vertices = source.Vertices;
        var indices = source.Indices;
        if (indices.Length % 3 != 0)
            throw new ArgumentException("Expected three indices per triangle.", nameof(source));
        List<uint>? filtered = null;
        for (int i = 0; i < indices.Length; i += 3)
        {
            uint a = indices[i], b = indices[i + 1], c = indices[i + 2];
            if (a >= vertices.Length || b >= vertices.Length || c >= vertices.Length)
                throw new ArgumentException($"Invalid index in triangle {i / 3}.", nameof(source));
            if (Degenerate(vertices[a].Position, vertices[b].Position, vertices[c].Position))
            {
                if (filtered == null)
                {
                    filtered = new(indices.Length);
                    filtered.AddRange(indices.AsSpan(0, i));
                }
            }
            else if (filtered != null)
            {
                filtered.Add(a);
                filtered.Add(b);
                filtered.Add(c);
            }
        }
        return filtered == null ? source : new Mesh(vertices, filtered.ToArray())
        {
            Surface = source.Surface, Material = source.Material, Shading = source.Shading, Maps = source.Maps, Uv1 = source.Uv1
        };
    }

    // Test in double precision without a scale-dependent epsilon. Very small but nonzero
    // faces in object space can still occupy many pixels after the instance transform.
    internal static bool Degenerate(Vector3 p, Vector3 q, Vector3 r)
    {
        // A single origin can hide a short edge at extreme scales. Retain the face if
        // another corner exposes any nonzero area.
        return Flat(p, q, r) && Flat(q, r, p) && Flat(r, p, q);

        static bool Flat(Vector3 a, Vector3 b, Vector3 c)
        {
            double x = (double)b.X - a.X, y = (double)b.Y - a.Y, z = (double)b.Z - a.Z;
            double u = (double)c.X - a.X, v = (double)c.Y - a.Y, w = (double)c.Z - a.Z;
            return y * w == z * v && z * u == x * w && x * v == y * u;
        }
    }

    private static Mesh MakeCube()
    {
        List<Vertex> vertices = [];
        List<uint> indices = [];
        void Face(Vector3 normal, Vector3 up)
        {
            Vector3 right = Vector3.Cross(up, normal);
            uint n = (uint)vertices.Count;
            foreach (var corner in new[] { -right - up, right - up, right + up, -right + up })
                vertices.Add(new Vertex((normal + corner) / 2, normal, Vector4.One, Vector2.Zero));
            indices.AddRange([n, n + 1, n + 2, n, n + 2, n + 3]);
        }
        foreach (int side in new[] { -1, 1 })
        {
            Face(side * Vector3.UnitX, Vector3.UnitY);
            Face(side * Vector3.UnitY, Vector3.UnitZ);
            Face(side * Vector3.UnitZ, Vector3.UnitY);
        }
        return new Mesh(vertices.ToArray(), indices.ToArray());
    }
}
