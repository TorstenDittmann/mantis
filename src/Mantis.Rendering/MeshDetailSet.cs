using System.Buffers.Binary;
using System.Numerics;
using System.Runtime.InteropServices;
using System.Text;

namespace Mantis.Rendering;

/// <summary>One immutable triangle mesh with a signed tangent for each vertex.</summary>
public sealed record MeshLevel(Mesh Mesh, ReadOnlyMemory<Vector4> Tangents);

/// <summary>Prepared static geometry, finest first. Collision always uses the source triangles.</summary>
public sealed class MeshDetailSet
{
    private const uint Magic = 0x444f4c4d; // MLOD
    private const int Version = 1, HeaderSize = 16;
    public const int MaxBytes = 128 * 1024 * 1024;
    public const int MaxLevels = 5;
    public IReadOnlyList<MeshLevel> Levels { get; }
    public MeshCollider? Collider { get; }
    public int EncodedSize { get; }

    public MeshDetailSet(IEnumerable<MeshLevel> levels, MeshCollider? collider = null)
    {
        ArgumentNullException.ThrowIfNull(levels);
        Levels = Array.AsReadOnly(levels.Take(MaxLevels + 1).ToArray());
        Collider = collider;
        EncodedSize = Validate();
    }

    /// <summary>Increasing distances from the group bounds. Extra distances are ignored if fewer levels were produced.</summary>
    public LodGroup CreateGroup(Instance[] instances, params float[] switchDistances) =>
        new(new Batch(Levels[0].Mesh, instances), Levels.Skip(1).Select(l => l.Mesh).ToArray(), switchDistances);

    private static int LevelSize(int vertices, int triangles, int previous)
    {
        if (vertices is < 1 or > 750_000 || triangles is < 1 or > 250_000 || triangles >= previous)
            throw new InvalidDataException("Invalid mesh size or non-decreasing triangle count.");
        return 8 + vertices * 64 + triangles * 12;
    }

    private int Validate()
    {
        if (Levels.Count is < 1 or > MaxLevels) throw new InvalidDataException("Expected 1 to 5 mesh levels.");
        int size = HeaderSize + (Collider?.EncodedSize ?? 0), previous = int.MaxValue;
        foreach (var level in Levels)
        {
            if (level?.Mesh is not Mesh m || m.Surface != default || m.Material != null || m.Maps != null || m.Uv1 != null)
                throw new InvalidDataException("Only static single-UV meshes without material bindings can be encoded.");
            int triangles = m.Indices.Length / 3;
            size += LevelSize(m.Vertices.Length, triangles, previous);
            previous = triangles;
            if (size > MaxBytes || m.Indices.Length % 3 != 0 || level.Tangents.Length != m.Vertices.Length)
                throw new InvalidDataException("Invalid mesh streams or prepared geometry exceeds 128 MiB.");
            foreach (uint index in m.Indices)
                if (index >= m.Vertices.Length) throw new InvalidDataException("Mesh index outside vertex buffer.");
            var frames = level.Tangents.Span;
            for (int i = 0; i < frames.Length; i++)
            {
                ref readonly var v = ref m.Vertices[i];
                var t = frames[i];
                if (!Vector3.AllWhereAllBitsSet(Vector3.IsFinite(v.Position)) ||
                    !Vector3.AllWhereAllBitsSet(Vector3.IsFinite(v.Normal)) || v.Normal == default ||
                    !Vector4.AllWhereAllBitsSet(Vector4.IsFinite(v.Color)) ||
                    !Vector2.AllWhereAllBitsSet(Vector2.IsFinite(v.UV)) ||
                    t.W is not (-1 or 1) || !(MathF.Abs(t.AsVector3().LengthSquared() - 1) <= .001f))
                    throw new InvalidDataException($"Invalid geometry or tangent at vertex {i}.");
                var magnitude = Vector3.Abs(v.Normal);
                var n = v.Normal / MathF.Max(magnitude.X, MathF.Max(magnitude.Y, magnitude.Z));
                if (MathF.Abs(Vector3.Dot(n, t.AsVector3())) > .001f)
                    throw new InvalidDataException($"Tangent is not perpendicular to normal at vertex {i}.");
            }
        }
        if (Collider != null && Collider.TriangleCount != Levels[0].Mesh.Indices.Length / 3)
            throw new InvalidDataException("Collision and source triangle counts differ.");
        return size;
    }

    /// <summary>Writes one complete little-endian file, leaving the stream open.</summary>
    public void Write(Stream stream)
    {
        Validate();
        using var writer = new BinaryWriter(stream, Encoding.UTF8, leaveOpen: true);
        writer.Write(Magic);
        writer.Write(Version);
        writer.Write(Levels.Count);
        writer.Write(Collider == null ? 0 : 1);
        foreach (var level in Levels)
        {
            var mesh = level.Mesh;
            writer.Write(mesh.Vertices.Length);
            writer.Write(mesh.Indices.Length / 3);
            WriteBuffer(MemoryMarshal.AsBytes(mesh.Vertices.AsSpan()));
            WriteBuffer(MemoryMarshal.AsBytes(level.Tangents.Span));
            WriteBuffer(MemoryMarshal.AsBytes(mesh.Indices.AsSpan()));
        }
        Collider?.Write(stream);

        void WriteBuffer(ReadOnlySpan<byte> bytes)
        {
            if (BitConverter.IsLittleEndian) stream.Write(bytes);
            else
            {
                byte[] copy = bytes.ToArray();
                Swap(copy);
                stream.Write(copy);
            }
        }
    }

    /// <summary>Consumes one complete file and checks the byte budget before allocating each level.</summary>
    public static MeshDetailSet Read(Stream stream, int byteBudget = MaxBytes)
    {
        ArgumentNullException.ThrowIfNull(stream);
        try
        {
            using var reader = new BinaryReader(stream, Encoding.UTF8, leaveOpen: true);
            if (reader.ReadUInt32() != Magic || reader.ReadInt32() != Version)
                throw new InvalidDataException("Expected MLOD version 1.");
            int count = reader.ReadInt32(), collision = reader.ReadInt32();
            if (count is < 1 or > MaxLevels || collision is not (0 or 1))
                throw new InvalidDataException("Invalid mesh header.");
            long limit = Math.Min(byteBudget, MaxBytes);
            if (stream.CanSeek) limit = Math.Min(limit, stream.Length - stream.Position + HeaderSize);
            var levels = new MeshLevel[count];
            int size = HeaderSize, previous = int.MaxValue;
            for (int i = 0; i < count; i++)
            {
                int vertices = reader.ReadInt32(), triangles = reader.ReadInt32();
                size += LevelSize(vertices, triangles, previous);
                if (i == 0 && collision != 0) size += MeshCollider.SizeFor(triangles);
                if (size > limit) throw new InvalidDataException("Truncated geometry or prepared mesh byte budget exceeded.");
                previous = triangles;
                var data = ReadBuffer<Vertex>(vertices);
                var frames = ReadBuffer<Vector4>(vertices);
                var indices = ReadBuffer<uint>(triangles * 3);
                levels[i] = new(new Mesh(data, indices), frames);
            }
            var collider = collision != 0 ? MeshCollider.Read(stream, levels[0].Mesh.Indices.Length / 3) : null;
            if (stream.ReadByte() != -1) throw new InvalidDataException("Unexpected trailing mesh data.");
            return new MeshDetailSet(levels, collider);
        }
        catch (EndOfStreamException)
        {
            throw new InvalidDataException("Truncated prepared mesh.");
        }

        T[] ReadBuffer<T>(int count) where T : unmanaged
        {
            T[] data = new T[count];
            var bytes = MemoryMarshal.AsBytes(data.AsSpan());
            stream.ReadExactly(bytes);
            if (!BitConverter.IsLittleEndian) Swap(bytes);
            return data;
        }
    }

    // Where the vertex count of a level lies in the file.
    internal long OffsetOf(int level)
    {
        long at = HeaderSize;
        for (int i = 0; i < level; i++) at += LevelSize(Levels[i].Mesh.VertexCount, Levels[i].Mesh.IndexCount / 3, int.MaxValue);
        return at;
    }

    /// <summary>Read the geometry of one level whose sizes are known, without its tangents.</summary>
    internal static (Vertex[], uint[]) ReadLevel(ReadPart read, long at, int vertices, int indices, CancellationToken token)
    {
        Span<int> sizes = stackalloc int[2];
        Part(at, sizes);
        // The file was checked as a whole when it was opened. This finds one that was replaced since.
        if (sizes[0] != vertices || sizes[1] != indices / 3) throw new InvalidDataException("The prepared mesh changed after it was opened.");
        var data = new Vertex[vertices];
        var order = new uint[indices];
        token.ThrowIfCancellationRequested();
        Part(at + 8, data.AsSpan());
        token.ThrowIfCancellationRequested();
        Part(at + 8 + vertices * 64L, order.AsSpan());
        return (data, order);

        void Part<T>(long offset, Span<T> target) where T : unmanaged
        {
            var bytes = MemoryMarshal.AsBytes(target);
            read(offset, bytes);
            if (!BitConverter.IsLittleEndian) Swap(bytes);
        }
    }

    private static void Swap(Span<byte> bytes)
    {
        var words = MemoryMarshal.Cast<byte, int>(bytes);
        BinaryPrimitives.ReverseEndianness(words, words);
    }
}
