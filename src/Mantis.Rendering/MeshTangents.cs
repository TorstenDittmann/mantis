using System.Numerics;

namespace Mantis.Rendering;

/// <summary>Offline tangent frames for indexed triangle meshes. B = W * cross(N, T).</summary>
public static class MeshTangents
{
    /// <summary>
    /// Builds one tangent per output vertex using UV0 or UV1. The first valid orientation keeps
    /// its original index. Mirrored corners share one appended copy per conflicting vertex.
    /// Reuses the source mesh when no seam splits or zero-normal repairs are needed.
    /// </summary>
    public static (Mesh Mesh, Vector4[] Tangents) Generate(Mesh source, int texCoord = 0) =>
        Generate(source, texCoord, CancellationToken.None);

    /// <summary>Generates frames with cooperative cancellation during offline preparation.</summary>
    public static (Mesh Mesh, Vector4[] Tangents) Generate(Mesh source, int texCoord, CancellationToken token)
    {
        ArgumentNullException.ThrowIfNull(source);
        token.ThrowIfCancellationRequested();
        if (texCoord is not (0 or 1)) throw new ArgumentOutOfRangeException(nameof(texCoord));
        var vertices = source.Vertices;
        var indices = source.Indices;
        var uv1 = source.Uv1;
        if (vertices == null || indices == null || indices.Length % 3 != 0)
            throw new ArgumentException("Expected an indexed triangle mesh.", nameof(source));
        if ((texCoord == 1 || uv1 != null) && uv1?.Length != vertices.Length)
            throw new ArgumentException("Expected one UV1 coordinate per vertex.", nameof(source));
        for (int i = 0; i < indices.Length; i++)
        {
            if ((i & 1023) == 0) token.ThrowIfCancellationRequested();
            if (indices[i] >= vertices.Length)
                throw new ArgumentException($"Vertex index {indices[i]} is out of range.", nameof(source));
        }

        Vector2 UV(int i) => texCoord == 0 ? vertices[i].UV : uv1![i];
        bool missingNormals = false;
        for (int i = 0; i < vertices.Length; i++)
        {
            if ((i & 1023) == 0) token.ThrowIfCancellationRequested();
            ref readonly var v = ref vertices[i];
            if (!Finite(v.Position) || !Finite(v.Normal) || !Vector4.AllWhereAllBitsSet(Vector4.IsFinite(v.Color)) ||
                !Vector2.AllWhereAllBitsSet(Vector2.IsFinite(v.UV)) ||
                uv1 != null && !Vector2.AllWhereAllBitsSet(Vector2.IsFinite(uv1[i])))
                throw new ArgumentException($"Non-finite geometry at vertex {i}.", nameof(source));
            missingNormals |= v.Normal == default;
        }
        if (missingNormals) vertices = RepairNormals(vertices, indices, token);

        var frames = new Vector4[vertices.Length];
        var copies = new Dictionary<int, int>();
        var extra = new List<Vector4>();
        for (int i = 0; i < indices.Length; i += 3)
        {
            if ((i & 1023) == 0) token.ThrowIfCancellationRequested();
            int a = (int)indices[i], b = (int)indices[i + 1], c = (int)indices[i + 2];
            var s = UV(a);
            var t = UV(b);
            var u = UV(c);
            double dv1 = (double)t.Y - s.Y, dv2 = (double)u.Y - s.Y;
            double determinant = ((double)t.X - s.X) * dv2 - ((double)u.X - s.X) * dv1;
            if (determinant == 0) continue;

            var ab = new Edge(vertices[a].Position, vertices[b].Position);
            var ac = new Edge(vertices[a].Position, vertices[c].Position);
            var face = ab.Cross(ac, out double area2);
            if (area2 == 0) continue;

            // Normalizing dP/dU removes the magnitude of the reciprocal determinant.
            int orientation = Math.Sign(determinant);
            var tangent = orientation * Unit(ab.X * dv2 - ac.X * dv1, ab.Y * dv2 - ac.Y * dv1,
                ab.Z * dv2 - ac.Z * dv1, out _);

            // Weight each corner by its angle. All three edge pairs share the same cross magnitude.
            var bc = new Edge(vertices[b].Position, vertices[c].Position);
            Accumulate(i, a, (float)Math.Atan2(area2, ab.Dot(ac)));
            Accumulate(i + 1, b, (float)Math.Atan2(area2, -ab.Dot(bc)));
            Accumulate(i + 2, c, (float)Math.Atan2(area2, ac.Dot(bc)));

            void Accumulate(int corner, int vertex, float weight)
            {
                var normal = Unit(vertices[vertex].Normal);
                var projected = Project(normal, tangent);
                if (projected == default || weight <= 0) return;
                int sign = Vector3.Dot(face, normal) < 0 ? -orientation : orientation;
                ref var frame = ref frames[vertex];
                if (frame.W == 0 || frame.W == sign)
                {
                    frame = new(frame.AsVector3() + projected * weight, sign);
                    return;
                }
                if (!copies.TryGetValue(vertex, out int copy))
                {
                    copy = extra.Count;
                    copies.Add(vertex, copy);
                    extra.Add(default);
                }
                extra[copy] = new(extra[copy].AsVector3() + projected * weight, sign);
                if (indices == source.Indices) indices = (uint[])indices.Clone();
                indices[corner] = (uint)(vertices.Length + copy);
            }
        }

        if (copies.Count > 0)
        {
            int count = vertices.Length;
            Array.Resize(ref vertices, checked(count + copies.Count));
            Array.Resize(ref frames, vertices.Length);
            extra.CopyTo(frames, count);
            if (uv1 != null) Array.Resize(ref uv1, vertices.Length);
            foreach (var (original, copy) in copies)
            {
                if ((copy & 1023) == 0) token.ThrowIfCancellationRequested();
                vertices[count + copy] = vertices[original];
                if (uv1 != null) uv1[count + copy] = uv1[original];
            }
        }
        for (int i = 0; i < frames.Length; i++)
        {
            if ((i & 1023) == 0) token.ThrowIfCancellationRequested();
            ref var frame = ref frames[i];
            frame = new(Orthogonal(Unit(vertices[i].Normal), frame.AsVector3()), frame.W < 0 ? -1 : 1);
        }
        var mesh = vertices == source.Vertices ? source : new Mesh(vertices, indices)
        {
            Surface = source.Surface, Material = source.Material, Shading = source.Shading, Maps = source.Maps, Uv1 = uv1
        };
        return (mesh, frames);
    }

    /// <summary>Converts a decoded signed tangent-space normal into a unit mesh-local normal.</summary>
    public static Vector3 Apply(Vector3 normal, Vector4 tangent, Vector3 tangentSpaceNormal)
    {
        if (!Finite(normal) || normal == default) throw new ArgumentOutOfRangeException(nameof(normal));
        if (!Finite(tangent.AsVector3()) || tangent.W is not (1 or -1))
            throw new ArgumentOutOfRangeException(nameof(tangent));
        if (!Finite(tangentSpaceNormal)) throw new ArgumentOutOfRangeException(nameof(tangentSpaceNormal));
        var n = Unit(normal);
        var t = Orthogonal(n, Unit(tangent.AsVector3()));
        var b = Vector3.Cross(n, t) * tangent.W;
        var sample = Unit(tangentSpaceNormal);
        return sample == default ? n : Unit(t * sample.X + b * sample.Y + n * sample.Z);
    }

    private static Vertex[] RepairNormals(Vertex[] vertices, uint[] indices, CancellationToken token)
    {
        var sums = new Vector3[vertices.Length];
        var result = (Vertex[])vertices.Clone();
        for (int i = 0; i < indices.Length; i += 3)
        {
            if ((i & 1023) == 0) token.ThrowIfCancellationRequested();
            uint a = indices[i], b = indices[i + 1], c = indices[i + 2];
            if (vertices[a].Normal != default && vertices[b].Normal != default && vertices[c].Normal != default) continue;
            var ab = new Edge(vertices[a].Position, vertices[b].Position);
            var ac = new Edge(vertices[a].Position, vertices[c].Position);
            var face = ab.Cross(ac, out _);
            if (face == default) continue;
            for (int j = i; j < i + 3; j++)
            {
                uint index = indices[j];
                sums[index] += face;
                // Keep the first valid face if opposing neighbours cancel.
                if (result[index].Normal == default) result[index] = result[index] with { Normal = face };
            }
        }
        for (int i = 0; i < result.Length; i++)
        {
            if ((i & 1023) == 0) token.ThrowIfCancellationRequested();
            if (vertices[i].Normal != default) continue;
            if (sums[i].LengthSquared() >= 1e-12f) result[i] = result[i] with { Normal = Unit(sums[i]) };
            else if (result[i].Normal == default) result[i] = result[i] with { Normal = Vector3.UnitZ };
        }
        return result;
    }

    private static Vector3 Project(Vector3 n, Vector3 v)
    {
        var p = Vector3.Cross(Vector3.Cross(n, v), n);
        return p.LengthSquared() < 1e-12f ? default : Vector3.Normalize(p);
    }

    private static Vector3 Orthogonal(Vector3 n, Vector3 v)
    {
        var t = Project(n, v);
        // Isolated vertices, collapsed UVs and cancelling contributions still get a complete frame.
        return t != default ? t : Project(n, MathF.Abs(n.X) < .9f ? Vector3.UnitX : Vector3.UnitY);
    }

    private static bool Finite(Vector3 v) => Vector3.AllWhereAllBitsSet(Vector3.IsFinite(v));
    private static Vector3 Unit(Vector3 v) => Unit(v.X, v.Y, v.Z, out _);

    private static Vector3 Unit(double x, double y, double z, out double length)
    {
        length = Math.Sqrt(x * x + y * y + z * z);
        return length == 0 ? default : new((float)(x / length), (float)(y / length), (float)(z / length));
    }

    // Widen before subtracting so finite float coordinates at either scale extreme remain usable.
    private readonly record struct Edge(double X, double Y, double Z)
    {
        public Edge(Vector3 a, Vector3 b) : this((double)b.X - a.X, (double)b.Y - a.Y, (double)b.Z - a.Z) { }
        public double Dot(Edge v) => X * v.X + Y * v.Y + Z * v.Z;
        public Vector3 Cross(Edge v, out double length) =>
            Unit(Y * v.Z - Z * v.Y, Z * v.X - X * v.Z, X * v.Y - Y * v.X, out length);
    }
}
