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
