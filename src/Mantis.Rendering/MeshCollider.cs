using System.Buffers.Binary;
using System.Numerics;
using System.Runtime.InteropServices;
using System.Security.Cryptography;

namespace Mantis.Rendering;

/// <summary>Mesh-local hit. Triangle is the original zero-based face index. Normal follows source winding.</summary>
public readonly record struct MeshHit(int Triangle, float Distance, Vector3 Position, Vector3 Normal);

/// <summary>Immutable, two-sided CPU collider for a static mesh, independent of subsequent visual edits.</summary>
public sealed class MeshCollider
{
    private const int MaxTriangles = 250_000;
    private const int LeafSize = 8;
    private const int Version = 1;

    [StructLayout(LayoutKind.Sequential)]
    private readonly record struct Triangle(Vector3 A, Vector3 B, Vector3 C, int Index);

    [StructLayout(LayoutKind.Sequential)]
    private readonly record struct Bounds(Vector3 Min, Vector3 Max)
    {
        public Bounds Union(Bounds other) => new(Vector3.Min(Min, other.Min), Vector3.Max(Max, other.Max));

        public static Bounds Enclose(ReadOnlySpan<Triangle> faces)
        {
            var min = faces[0].A;
            var max = min;
            foreach (ref readonly var f in faces)
            {
                min = Vector3.Min(min, Vector3.Min(f.A, Vector3.Min(f.B, f.C)));
                max = Vector3.Max(max, Vector3.Max(f.A, Vector3.Max(f.B, f.C)));
            }
            return new(min, max);
        }
    }

    // Complete binary tree in breadth-first order. Counts and offsets are implicit,
    // so external data never controls recursion depth, child links or array slices.
    private readonly int _leaves;
    private readonly byte[] _payload;
    private int BoundsBytes => _payload.Length - 40 * TriangleCount;
    private static int LeafCount(int count) => (int)BitOperations.RoundUpToPowerOf2((uint)((count + LeafSize - 1) / LeafSize));
    private static int PayloadSize(int count) => (2 * LeafCount(count) - 1) * 24 + count * 40;
    private Span<Bounds> Nodes => MemoryMarshal.Cast<byte, Bounds>(_payload.AsSpan(0, BoundsBytes));
    private Span<Triangle> Faces => MemoryMarshal.Cast<byte, Triangle>(_payload.AsSpan(BoundsBytes));
    public int TriangleCount { get; }
    /// <summary>Length of this collider's complete binary record, including header and checksum.</summary>
    public int EncodedSize => SizeFor(TriangleCount);

    internal static int SizeFor(int triangles)
    {
        if (triangles is < 1 or > MaxTriangles) throw new ArgumentOutOfRangeException(nameof(triangles));
        return 12 + PayloadSize(triangles) + SHA256.HashSizeInBytes;
    }

    private MeshCollider(int count)
    {
        TriangleCount = count;
        _leaves = LeafCount(count);
        _payload = new byte[PayloadSize(count)];
    }

    /// <summary>Snapshot source positions and build the BVH offline. Zero-area faces retain IDs but never hit.</summary>
    public static MeshCollider Build(Mesh mesh, CancellationToken token = default)
    {
        ArgumentNullException.ThrowIfNull(mesh);
        token.ThrowIfCancellationRequested();
        if (mesh.Vertices.Length is < 1 or > 750_000 || mesh.Indices is null || mesh.Indices.Length is < 3 or > 3 * MaxTriangles
            || mesh.Indices.Length % 3 != 0)
            throw new ArgumentException("Expected 1..750000 vertices and 1..250000 complete triangles.", nameof(mesh));
        for (int i = 0; i < mesh.Vertices.Length; i++)
        {
            if ((i & 1023) == 0) token.ThrowIfCancellationRequested();
            if (!Finite(mesh.Vertices[i].Position))
                throw new ArgumentException($"Nonfinite position at vertex {i}.", nameof(mesh));
        }
        foreach (uint index in mesh.Indices)
            if (index >= mesh.Vertices.Length)
                throw new ArgumentException("Triangle index outside vertex array.", nameof(mesh));

        var collider = new MeshCollider(mesh.Indices.Length / 3);
        var faces = collider.Faces;
        for (int i = 0; i < faces.Length; i++)
        {
            if ((i & 1023) == 0) token.ThrowIfCancellationRequested();
            faces[i] = new(mesh.Vertices[mesh.Indices[3 * i]].Position,
                mesh.Vertices[mesh.Indices[3 * i + 1]].Position,
                mesh.Vertices[mesh.Indices[3 * i + 2]].Position, i);
        }
        collider.Prepare(1, faces, validate: false, token);
        return collider;
    }

    private static bool Finite(Vector3 p) => float.IsFinite(p.X) && float.IsFinite(p.Y) && float.IsFinite(p.Z);

    private readonly struct CenterOrder(int axis) : IComparer<Triangle>
    {
        private double Sum(Triangle f) => (double)f.A[axis] + f.B[axis] + f.C[axis];

        public int Compare(Triangle a, Triangle b)
        {
            int order = Sum(a).CompareTo(Sum(b));
            return order != 0 ? order : a.Index.CompareTo(b.Index);
        }
    }

    private Bounds Prepare(int node, Span<Triangle> faces, bool validate, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        Bounds box;
        if (node >= _leaves) box = Bounds.Enclose(faces);
        else
        {
            if (!validate)
            {
                var (min, max) = Bounds.Enclose(faces);
                double x = (double)max.X - min.X, y = (double)max.Y - min.Y, z = (double)max.Z - min.Z;
                faces.Sort(new CenterOrder(x >= y && x >= z ? 0 : y >= z ? 1 : 2));
            }
            int middle = faces.Length / 2;
            var left = Prepare(node * 2, faces[..middle], validate, token);
            var right = Prepare(node * 2 + 1, faces[middle..], validate, token);
            box = left.Union(right);
        }
        if (validate)
        {
            if (Nodes[node - 1] != box) throw new InvalidDataException("Invalid collider node bounds.");
        }
        else Nodes[node - 1] = box;
        return box;
    }

    /// <summary>Write one little-endian MCOL record, leaving the destination open.</summary>
    public void Write(Stream stream)
    {
        ArgumentNullException.ThrowIfNull(stream);
        Span<byte> header = stackalloc byte[12];
        "MCOL"u8.CopyTo(header);
        BinaryPrimitives.WriteInt32LittleEndian(header[4..], Version);
        BinaryPrimitives.WriteInt32LittleEndian(header[8..], TriangleCount);
        stream.Write(header);
        var bytes = _payload;
        if (!BitConverter.IsLittleEndian)
        {
            bytes = _payload.ToArray();
            Swap(bytes);
        }
        stream.Write(bytes);
        stream.Write(SHA256.HashData(bytes));
    }

    /// <summary>Read one collider without consuming subsequent records or closing the stream.</summary>
    public static MeshCollider Read(Stream stream) => Read(stream, null);

    // A container that already budgeted the source triangles can reject a mismatched
    // record before allocating the collider, including when the input cannot seek.
    internal static MeshCollider Read(Stream stream, int? expectedTriangles)
    {
        ArgumentNullException.ThrowIfNull(stream);
        try
        {
            Span<byte> header = stackalloc byte[12];
            stream.ReadExactly(header);
            if (!header[..4].SequenceEqual("MCOL"u8) || BinaryPrimitives.ReadInt32LittleEndian(header[4..]) != Version)
                throw new InvalidDataException("Unsupported MCOL collider format or version.");
            int count = BinaryPrimitives.ReadInt32LittleEndian(header[8..]);
            if (count is < 1 or > MaxTriangles || (expectedTriangles != null && count != expectedTriangles))
                throw new InvalidDataException("Invalid collider triangle count.");
            if (stream.CanSeek && stream.Length - stream.Position < PayloadSize(count) + SHA256.HashSizeInBytes)
                throw new InvalidDataException("Truncated collider.");
            var collider = new MeshCollider(count);
            stream.ReadExactly(collider._payload);
            Span<byte> digest = stackalloc byte[SHA256.HashSizeInBytes];
            stream.ReadExactly(digest);
            if (!digest.SequenceEqual(SHA256.HashData(collider._payload)))
                throw new InvalidDataException("Collider checksum mismatch.");
            if (!BitConverter.IsLittleEndian) Swap(collider._payload);
            var seen = new bool[count];
            foreach (ref readonly var f in collider.Faces)
            {
                if ((uint)f.Index >= count || seen[f.Index] || !Finite(f.A) || !Finite(f.B) || !Finite(f.C))
                    throw new InvalidDataException("Invalid collider triangle.");
                seen[f.Index] = true;
            }
            collider.Prepare(1, collider.Faces, validate: true, default);
            return collider;
        }
        catch (EndOfStreamException e) { throw new InvalidDataException("Truncated collider.", e); }
    }

    private static void Swap(Span<byte> bytes)
    {
        var words = MemoryMarshal.Cast<byte, int>(bytes);
        BinaryPrimitives.ReverseEndianness(words, words);
    }

    /// <summary>
    /// Find the closest hit in [0, distance] in mesh-local units. Direction need not be normalized.
    /// Coplanar rays miss. Exact ties favor the lowest original triangle index.
    /// </summary>
    public bool Raycast(Vector3 origin, Vector3 direction, float distance, out MeshHit hit)
    {
        if (!Finite(origin)) throw new ArgumentOutOfRangeException(nameof(origin));
        if (!Finite(direction) || direction == Vector3.Zero) throw new ArgumentOutOfRangeException(nameof(direction));
        if (!float.IsFinite(distance) || distance < 0) throw new ArgumentOutOfRangeException(nameof(distance));

        var ray = new Ray(origin, direction, distance);
        var nodes = Nodes;
        if (ray.Entry(nodes[0]) <= ray.Limit) Visit(1, nodes, Faces, ref ray);
        hit = ray.Hit;
        return ray.Found;
    }

    private void Visit(int node, ReadOnlySpan<Bounds> nodes, ReadOnlySpan<Triangle> faces, ref Ray ray)
    {
        if (node >= _leaves)
        {
            foreach (ref readonly var f in faces) ray.Intersect(f);
            return;
        }
        int left = node * 2, right = left + 1, mid = faces.Length / 2;
        double a = ray.Entry(nodes[left - 1]), b = ray.Entry(nodes[right - 1]);
        if (a <= b && a <= ray.Limit) Visit(left, nodes, faces[..mid], ref ray);
        if (b <= ray.Limit) Visit(right, nodes, faces[mid..], ref ray);
        if (a > b && a <= ray.Limit) Visit(left, nodes, faces[..mid], ref ray);
    }

    private struct Ray
    {
        private readonly Vector3 _origin, _direction;
        private readonly int _x, _y, _z;
        private readonly double _sx, _sy, _length;
        public double Limit;
        public bool Found;
        public MeshHit Hit;

        public Ray(Vector3 origin, Vector3 direction, float distance)
        {
            _origin = origin;
            _direction = direction;
            double x = direction.X, y = direction.Y, z = direction.Z;
            _length = Math.Sqrt(x * x + y * y + z * z);
            Limit = distance / _length;
            var d = Vector3.Abs(direction);
            _z = d.X >= d.Y && d.X >= d.Z ? 0 : d.Y >= d.Z ? 1 : 2;
            _x = (_z + 1) % 3;
            _y = (_z + 2) % 3;
            _sx = (double)direction[_x] / direction[_z];
            _sy = (double)direction[_y] / direction[_z];
        }

        public readonly double Entry(Bounds box)
        {
            double near = 0, far = Limit;
            for (int i = 0; i < 3; i++)
            {
                double o = _origin[i], d = _direction[i];
                if (d == 0)
                {
                    if (o < box.Min[i] || o > box.Max[i]) return double.PositiveInfinity;
                    continue;
                }
                double a = (box.Min[i] - o) / d, b = (box.Max[i] - o) / d;
                near = Math.Max(near, Math.Min(a, b));
                far = Math.Min(far, Math.Max(a, b));
                if (near > far) return double.PositiveInfinity;
            }
            return near;
        }

        // Shear into ray space once per vertex. Adjacent triangles evaluate their
        // shared edge with identical products (opposite sign), avoiding cracks.
        private readonly (double X, double Y, double Z) Project(Vector3 p)
        {
            double z = (double)p[_z] - _origin[_z];
            return ((double)p[_x] - _origin[_x] - _sx * z, (double)p[_y] - _origin[_y] - _sy * z, z);
        }

        public void Intersect(in Triangle f)
        {
            var a = Project(f.A);
            var b = Project(f.B);
            var c = Project(f.C);
            double u = b.X * c.Y - b.Y * c.X;
            double v = c.X * a.Y - c.Y * a.X;
            double w = a.X * b.Y - a.Y * b.X;
            if ((u < 0 || v < 0 || w < 0) && (u > 0 || v > 0 || w > 0)) return;
            double area = u + v + w;
            if (area == 0) return;
            double ax = (double)f.B.X - f.A.X, ay = (double)f.B.Y - f.A.Y, az = (double)f.B.Z - f.A.Z;
            double bx = (double)f.C.X - f.A.X, by = (double)f.C.Y - f.A.Y, bz = (double)f.C.Z - f.A.Z;
            double x = ay * bz - az * by, y = az * bx - ax * bz, z = ax * by - ay * bx;
            if (x * _direction.X + y * _direction.Y + z * _direction.Z == 0) return;
            // Constant depth is exact, including a ray that ends on a flat face.
            // Interpolating that same depth can round it just beyond the endpoint.
            double depth = a.Z == b.Z && b.Z == c.Z ? a.Z : (u * a.Z + v * b.Z + w * c.Z) / area;
            double t = depth / _direction[_z];
            if (t < 0 || t > Limit || (Found && t == Limit && f.Index >= Hit.Triangle)) return;
            double length = Math.Sqrt(x * x + y * y + z * z);
            Vector3 normal = new((float)(x / length), (float)(y / length), (float)(z / length));
            Vector3 position = new((float)((u * f.A.X + v * f.B.X + w * f.C.X) / area),
                (float)((u * f.A.Y + v * f.B.Y + w * f.C.Y) / area),
                (float)((u * f.A.Z + v * f.B.Z + w * f.C.Z) / area));
            Hit = new(f.Index, (float)(t * _length), position, normal);
            Limit = t;
            Found = true;
        }
    }
}
