using System.Numerics;
using Mantis.Core;

namespace Mantis.Rendering;

public static class Geometry
{
    /// <summary>A centered unit cube with outward face normals and a white tint.</summary>
    public static Mesh Cube { get; } = MakeCube();

    /// <summary>
    /// A flat-shaded mesh of a collision hull, such as a piece of a <see cref="Structure"/>. Texture coordinates are
    /// measured in world units across each face.
    /// </summary>
    public static Mesh Hull(ConvexHull hull, PbrMaterial? material = null)
    {
        ArgumentNullException.ThrowIfNull(hull);
        // Each edge of a closed hull occurs on two faces. Each face of n corners makes n - 2 triangles.
        var vertices = new Vertex[2 * hull.EdgeCount];
        var indices = new uint[3 * (vertices.Length - 2 * hull.FaceCount)];
        int vertex = 0, index = 0;
        for (int f = 0; f < hull.FaceCount; f++)
        {
            var face = hull.Face(f, out var normal);
            var across = Vector3.Normalize(Vector3.Cross(MathF.Abs(normal.Y) > .9f ? Vector3.UnitZ : Vector3.UnitY, normal));
            var up = Vector3.Cross(normal, across);
            uint first = (uint)vertex;
            foreach (int v in face)
            {
                var p = hull.Points[v];
                vertices[vertex++] = new(p, normal, Vector4.One, new(Vector3.Dot(p, across), -Vector3.Dot(p, up)));
            }
            for (uint i = 1; i + 1 < face.Length; i++)
            {
                indices[index++] = first;
                indices[index++] = first + i;
                indices[index++] = first + i + 1;
            }
        }
        return new Mesh(vertices, indices) { Material = material };
    }

    /// <summary>
    /// Conservatively test a world-space box against a view-projection matrix with clip depth [0, w].
    /// Reject a box only when all eight corners lie outside the same clip plane.
    /// </summary>
    public static bool Visible(Vector3 min, Vector3 max, in Matrix4x4 viewProjection)
    {
        // Every clip plane is linear in the position, so its largest value over the box adds up the larger
        // product per axis. The box is outside a plane when even that value is negative.
        var w = new Vector4(viewProjection.M14, viewProjection.M24, viewProjection.M34, viewProjection.M44);
        var x = new Vector4(viewProjection.M11, viewProjection.M21, viewProjection.M31, viewProjection.M41);
        var y = new Vector4(viewProjection.M12, viewProjection.M22, viewProjection.M32, viewProjection.M42);
        var z = new Vector4(viewProjection.M13, viewProjection.M23, viewProjection.M33, viewProjection.M43);
        var center = new Vector4((min + max) * .5f, 1);
        var radius = new Vector4((max - min) * .5f, 0);
        return !(Outside(w + x) || Outside(w - x) || Outside(w + y) || Outside(w - y) || Outside(z) || Outside(w - z));

        // Rounding must never hide a box that touches the plane.
        bool Outside(Vector4 plane)
        {
            float reach = Vector4.Dot(center, plane) + Vector4.Dot(radius, Vector4.Abs(plane));
            return reach < 0 && reach < -1e-6f * (Vector4.Dot(Vector4.Abs(center) + radius, Vector4.Abs(plane)));
        }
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
