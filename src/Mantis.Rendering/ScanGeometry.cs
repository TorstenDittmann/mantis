using System.Buffers.Binary;
using System.IO.Compression;
using System.Numerics;
using System.Text;

namespace Mantis.Rendering;

/// <summary>
/// The size of one level of a <see cref="ScanPart"/>. Error is the longest distance in model units from a vertex of the
/// source to this level's surface, and zero for the source itself.
/// </summary>
public readonly record struct ScanLevel(int Vertices, int Triangles, float Error);

/// <summary>A piece of a scan that loads and changes its level on its own.</summary>
public sealed class ScanPart
{
    internal ScanPart(int material, BatchBounds bounds, ScanLevel[] levels, StoredGeometry[] stored, Mesh coarsest) =>
        (Material, Bounds, Levels, Stored, Coarsest) = (material, bounds, levels, stored, coarsest);

    /// <summary>Index into the materials of the scan.</summary>
    public int Material { get; }
    /// <summary>A box in model units around every level.</summary>
    public BatchBounds Bounds { get; }
    /// <summary>Finest first. The first one is the source.</summary>
    public IReadOnlyList<ScanLevel> Levels { get; }
    /// <summary>All levels but the last, which stay in their file until something needs them.</summary>
    public IReadOnlyList<StoredGeometry> Stored { get; }
    /// <summary>The last level, which is always in memory.</summary>
    public Mesh Coarsest { get; }
}

/// <summary>
/// The geometry of a prepared photo scan (.mscan): parts of one dense surface, each with coarser levels. Vertices on the
/// border between two parts are the same in every level, so neighbours at different levels leave no gap. All positions
/// lie on one grid. See docs/scans.md.
/// </summary>
public sealed class ScanGeometry
{
    private const uint Magic = 0x4e43534d; // MSCN
    private const int Version = 1, HeaderSize = 64;
    internal const int MaxParts = 4096, MaxLevels = 5, MaxPartVertices = 1 << 20, MaxPartTriangles = 1 << 20;
    /// <summary>Largest file.</summary>
    public const int MaxBytes = 512 * 1024 * 1024;

    private ScanGeometry(ScanPart[] parts, float step, MeshCollider? collider, byte[] materials, BatchBounds bounds, ClusterGeometry[] clusters) =>
        (Parts, Step, Collider, Materials, Bounds, Clusters) = (parts, step, collider, materials, bounds, clusters);

    public IReadOnlyList<ScanPart> Parts { get; }
    /// <summary>Distance in model units between two positions of the grid. A vertex moved by at most .87 of it.</summary>
    public float Step { get; }
    /// <summary>Collision, always in memory, or null when the recipe did not ask for it.</summary>
    public MeshCollider? Collider { get; }
    /// <summary>The material tables of the source as glTF JSON.</summary>
    public ReadOnlyMemory<byte> Materials { get; }
    public BatchBounds Bounds { get; }
    /// <summary>The same surface as clusters, one entry for each material, or empty when the recipe did not ask for them.</summary>
    public IReadOnlyList<ClusterGeometry> Clusters { get; }

    /// <summary>One vertex before it is written: grid steps, an octahedral normal, a position in the UV range and RGBA8.</summary>
    internal readonly record struct Point(int X, int Y, int Z, uint Normal, uint Uv, uint Color);
    internal sealed record Level(Point[] Points, int[] Indices, float Error);
    internal sealed record Part(int Material, Level[] Levels);

    internal static uint PackNormal(Vector3 n)
    {
        float sum = MathF.Abs(n.X) + MathF.Abs(n.Y) + MathF.Abs(n.Z);
        var p = sum > 0 ? new Vector2(n.X, n.Y) / sum : Vector2.Zero;
        if (n.Z < 0) p = new((1 - MathF.Abs(p.Y)) * (p.X < 0 ? -1 : 1), (1 - MathF.Abs(p.X)) * (p.Y < 0 ? -1 : 1));
        static uint Snorm(float f) => (ushort)(short)MathF.Round(Math.Clamp(f, -1, 1) * 32767);
        return Snorm(p.X) | Snorm(p.Y) << 16;
    }

    internal static Vector3 UnpackNormal(uint packed)
    {
        float x = (short)packed / 32767f, y = (short)(packed >> 16) / 32767f, z = 1 - MathF.Abs(x) - MathF.Abs(y);
        if (z < 0) (x, y) = ((1 - MathF.Abs(y)) * (x < 0 ? -1 : 1), (1 - MathF.Abs(x)) * (y < 0 ? -1 : 1));
        return Vector3.Normalize(new(x, y, z));
    }

    internal static byte[] Encode(IReadOnlyList<Part> parts, float step, Vector2 uvMin, Vector2 uvSize, MeshCollider? collider, byte[] materials,
        byte[]? clusters = null)
    {
        var chunks = parts.Select(p => new byte[p.Levels.Length][]).ToArray();
        Parallel.For(0, parts.Count, i =>
        {
            for (int l = 0; l < chunks[i].Length; l++) chunks[i][l] = Pack(parts[i].Levels[l]);
        });
        int table = parts.Sum(p => 32 + 16 * p.Levels.Length);
        // What the game keeps comes first, so that it can stop reading there.
        long at = HeaderSize + table + materials.Length + (collider?.EncodedSize ?? 0);
        var offsets = parts.Select(p => new long[p.Levels.Length]).ToArray();
        for (int i = 0; i < parts.Count; i++) (offsets[i][^1], at) = (at, at + chunks[i][^1].Length);
        long kept = at;
        for (int i = 0; i < parts.Count; i++)
            for (int l = 0; l < chunks[i].Length - 1; l++) (offsets[i][l], at) = (at, at + chunks[i][l].Length);
        if (at + (clusters?.Length ?? 0) > MaxBytes) throw new InvalidDataException("A prepared scan exceeds 512 MiB.");

        using var output = new MemoryStream((int)at);
        using var writer = new BinaryWriter(output, Encoding.UTF8, leaveOpen: true);
        writer.Write(Magic);
        writer.Write(Version);
        writer.Write(parts.Count);
        writer.Write(table);
        writer.Write(materials.Length);
        writer.Write(collider?.TriangleCount ?? 0);
        writer.Write(at);
        writer.Write(kept);
        writer.Write(step);
        writer.Write(uvMin.X);
        writer.Write(uvMin.Y);
        writer.Write(uvSize.X);
        writer.Write(uvSize.Y);
        // Clusters follow everything else, so a file without them is the same as before.
        writer.Write(clusters?.Length ?? 0);
        for (int i = 0; i < parts.Count; i++)
        {
            Vector3 min = new(float.PositiveInfinity), max = new(float.NegativeInfinity);
            foreach (var p in parts[i].Levels.SelectMany(static l => l.Points))
                (min, max) = (Vector3.Min(min, new Vector3(p.X, p.Y, p.Z) * step), Vector3.Max(max, new Vector3(p.X, p.Y, p.Z) * step));
            writer.Write(parts[i].Material);
            writer.Write(parts[i].Levels.Length);
            foreach (float f in new[] { min.X, min.Y, min.Z, max.X, max.Y, max.Z }) writer.Write(f);
            for (int l = 0; l < chunks[i].Length; l++)
            {
                writer.Write((int)offsets[i][l]);
                writer.Write(parts[i].Levels[l].Points.Length);
                writer.Write(parts[i].Levels[l].Indices.Length / 3);
                writer.Write(parts[i].Levels[l].Error);
            }
        }
        writer.Write(materials);
        writer.Flush();
        collider?.Write(output);
        foreach (var part in chunks) output.Write(part[^1]);
        foreach (var part in chunks)
            foreach (var chunk in part.AsSpan(0, part.Length - 1)) output.Write(chunk);
        output.Write(clusters);
        return output.ToArray();
    }

    /// <summary>
    /// Read what stays in memory: sizes, materials, collision and the coarsest level of each part. The stream must hold
    /// one whole file, of which this leaves the end unread.
    /// </summary>
    /// <param name="read">Reads from the same file later. It may be called on any thread.</param>
    /// <param name="name">What errors call it, for example a path.</param>
    public static ScanGeometry Read(Stream stream, ReadPart read, string? name = null)
    {
        ArgumentNullException.ThrowIfNull(stream);
        ArgumentNullException.ThrowIfNull(read);
        try
        {
            using var reader = new BinaryReader(stream, Encoding.UTF8, leaveOpen: true);
            if (reader.ReadUInt32() != Magic || reader.ReadInt32() != Version) throw new InvalidDataException("Expected a scan of version 1.");
            int count = reader.ReadInt32(), table = reader.ReadInt32(), materialBytes = reader.ReadInt32(), triangles = reader.ReadInt32();
            long length = reader.ReadInt64(), kept = reader.ReadInt64();
            float step = reader.ReadSingle();
            Vector2 uvMin = new(reader.ReadSingle(), reader.ReadSingle()), uvSize = new(reader.ReadSingle(), reader.ReadSingle());
            int clusterBytes = reader.ReadInt32();
            if (count is < 1 or > MaxParts || table < 0 || materialBytes is < 2 or > 8 << 20 || triangles is < 0 or > MeshReducer.MaxTriangles ||
                length > MaxBytes || clusterBytes < 0 || length + clusterBytes > MaxBytes || kept > length || kept < HeaderSize || !(step > 0 && float.IsFinite(step)) ||
                !float.IsFinite(uvMin.X + uvMin.Y + uvSize.X + uvSize.Y) || stream.CanSeek && stream.Length < length + clusterBytes)
                throw new InvalidDataException("Invalid scan header.");

            var heads = new (int Material, BatchBounds Box, int[] At, ScanLevel[] Levels)[count];
            int size = 0;
            for (int i = 0; i < count; i++)
            {
                int material = reader.ReadInt32(), levels = reader.ReadInt32();
                if (material < 0 || levels is < 1 or > MaxLevels) throw new InvalidDataException($"Invalid scan part {i}.");
                var box = new BatchBounds(new(reader.ReadSingle(), reader.ReadSingle(), reader.ReadSingle()),
                    new(reader.ReadSingle(), reader.ReadSingle(), reader.ReadSingle()));
                if (!ResidentScene.Valid(box)) throw new InvalidDataException($"Invalid bounds of scan part {i}.");
                heads[i] = (material, box, new int[levels], new ScanLevel[levels]);
                for (int l = 0; l < levels; l++)
                {
                    heads[i].At[l] = reader.ReadInt32();
                    var level = heads[i].Levels[l] = new(reader.ReadInt32(), reader.ReadInt32(), reader.ReadSingle());
                    if (level.Vertices is < 3 or > MaxPartVertices || level.Triangles is < 1 or > MaxPartTriangles ||
                        heads[i].At[l] < HeaderSize || heads[i].At[l] > length ||
                        !(l == 0 ? level.Error == 0 : level.Error > heads[i].Levels[l - 1].Error && float.IsFinite(level.Error)))
                        throw new InvalidDataException($"Invalid level {l} of scan part {i}.");
                }
                size += 32 + 16 * levels;
            }
            if (size != table) throw new InvalidDataException("Invalid scan table.");
            var materials = reader.ReadBytes(materialBytes);
            if (materials.Length != materialBytes) throw new EndOfStreamException();
            MeshCollider? collider = null;
            if (triangles != 0)
            {
                var bytes = reader.ReadBytes(MeshCollider.SizeFor(triangles));
                using var part = new MemoryStream(bytes, false);
                collider = MeshCollider.Read(part, triangles);
            }

            var parts = new ScanPart[count];
            // The end of each chunk is the start of the next one in the file.
            int[] starts = [.. heads.SelectMany(static h => h.At).Append((int)length).Order()];
            int End(int at) => starts[Array.BinarySearch(starts, at) + 1];
            long position = heads[0].At[^1];
            Vector3 min = new(float.PositiveInfinity), max = new(float.NegativeInfinity);
            for (int i = 0; i < count; i++)
            {
                var (material, box, at, levels) = heads[i];
                if (at[^1] != position) throw new InvalidDataException("Scan parts are out of order.");
                var bytes = reader.ReadBytes(End(at[^1]) - at[^1]);
                position += bytes.Length;
                string label = $"{name ?? "scan"}, part {i}";
                Mesh coarsest;
                try
                {
                    var (vertices, indices) = Unpack(bytes, levels[^1].Vertices, levels[^1].Triangles, step, uvMin, uvSize);
                    foreach (ref readonly var v in vertices.AsSpan())
                        if (Vector3.Clamp(v.Position, box.Min, box.Max) != v.Position) throw new InvalidDataException("A vertex lies outside its part.");
                    coarsest = new(vertices, indices);
                }
                catch (InvalidDataException e) { throw new InvalidDataException($"Part {i}. {e.Message}", e); }
                var stored = new StoredGeometry[levels.Length - 1];
                for (int l = 0; l < stored.Length; l++)
                {
                    int start = at[l], bytesOf = End(at[l]) - at[l];
                    var level = levels[l];
                    stored[l] = new(level.Vertices, level.Triangles * 3, box, token =>
                    {
                        token.ThrowIfCancellationRequested();
                        var packed = new byte[bytesOf];
                        read(start, packed);
                        token.ThrowIfCancellationRequested();
                        return Unpack(packed, level.Vertices, level.Triangles, step, uvMin, uvSize);
                    }, $"{label}, level {l}");
                }
                parts[i] = new(material, box, levels, stored, coarsest);
                (min, max) = (Vector3.Min(min, box.Min), Vector3.Max(max, box.Max));
            }
            if (position != kept) throw new InvalidDataException("Invalid scan length.");
            var clusters = clusterBytes == 0 ? [] : ClusterGeometry.Read(read, length, length + clusterBytes, step, uvMin, uvSize, name ?? "scan");
            return new(parts, step, collider, materials, new(min, max), clusters);
        }
        catch (EndOfStreamException) { throw new InvalidDataException("Truncated scan."); }
    }

    // Differences between neighbours, with the bytes of each kind together, which deflate packs well.
    private const int VertexWords = 6;

    internal static byte[] Pack(Level level)
    {
        int vertices = level.Points.Length, corners = level.Indices.Length;
        var raw = new byte[(vertices * VertexWords + corners) * 4];
        Point last = default;
        for (int i = 0; i < vertices; i++)
        {
            var p = level.Points[i];
            Put(0, i, Zigzag(p.X - last.X));
            Put(1, i, Zigzag(p.Y - last.Y));
            Put(2, i, Zigzag(p.Z - last.Z));
            Put(3, i, Halves(p.Normal, last.Normal));
            Put(4, i, Halves(p.Uv, last.Uv));
            Put(5, i, p.Color ^ last.Color);
            last = p;
        }
        int next = 0;
        for (int i = 0; i < corners; i++)
        {
            // Vertices are numbered in the order of their first use, so a new one is always zero.
            int back = next - level.Indices[i];
            if (back < 0) throw new InvalidOperationException("Scan vertices must be in the order of their first use.");
            if (back == 0) next++;
            Bytes(vertices * VertexWords * 4, corners, i, (uint)back);
        }
        using var packed = new MemoryStream();
        using (var deflate = new ZLibStream(packed, CompressionLevel.SmallestSize, leaveOpen: true)) deflate.Write(raw);
        return packed.ToArray();

        void Put(int word, int i, uint value) => Bytes(word * vertices * 4, vertices, i, value);
        void Bytes(int start, int count, int i, uint value)
        {
            for (int b = 0; b < 4; b++) raw[start + b * count + i] = (byte)(value >> 8 * b);
        }
        static uint Zigzag(int v) => (uint)(v << 1 ^ v >> 31);
        static uint Halves(uint value, uint last) => Half(value, last) | Half(value >> 16, last >> 16) << 16;
        static uint Half(uint value, uint last)
        {
            short d = (short)(value - last);
            return (ushort)(d << 1 ^ d >> 15);
        }
    }

    internal static (Vertex[], uint[]) Unpack(byte[] packed, int vertices, int triangles, float step, Vector2 uvMin, Vector2 uvSize)
    {
        int corners = triangles * 3;
        var raw = new byte[(vertices * VertexWords + corners) * 4];
        using (var stream = new ZLibStream(new MemoryStream(packed, false), CompressionMode.Decompress))
        {
            try { stream.ReadExactly(raw); }
            catch (EndOfStreamException) { throw new InvalidDataException("Truncated scan geometry."); }
            if (stream.ReadByte() != -1) throw new InvalidDataException("Scan geometry has another size.");
        }
        var data = new Vertex[vertices];
        int x = 0, y = 0, z = 0;
        uint normal = 0, uv = 0, color = 0;
        for (int i = 0; i < vertices; i++)
        {
            x += Signed(Word(0, i));
            y += Signed(Word(1, i));
            z += Signed(Word(2, i));
            normal = Halves(Word(3, i), normal);
            uv = Halves(Word(4, i), uv);
            color ^= Word(5, i);
            data[i] = new(new Vector3(x, y, z) * step, UnpackNormal(normal),
                new Vector4(color & 255, color >> 8 & 255, color >> 16 & 255, color >> 24) / 255,
                uvMin + uvSize * new Vector2(uv & 0xffff, uv >> 16) / 65535);
        }
        var indices = new uint[corners];
        int next = 0, at = vertices * VertexWords * 4;
        for (int i = 0; i < corners; i++)
        {
            int back = (int)Bytes(at, corners, i);
            if (back < 0 || back > next) throw new InvalidDataException("A scan triangle has an invalid vertex.");
            indices[i] = (uint)(next - back);
            if (back == 0) next++;
        }
        if (next != vertices) throw new InvalidDataException("A scan has vertices without triangles.");
        return (data, indices);

        uint Word(int word, int i) => Bytes(word * vertices * 4, vertices, i);
        uint Bytes(int start, int count, int i) => (uint)(raw[start + i] | raw[start + count + i] << 8
            | raw[start + 2 * count + i] << 16 | raw[start + 3 * count + i] << 24);
        static int Signed(uint v) => (int)(v >> 1) ^ -(int)(v & 1);
        static uint Halves(uint value, uint last) => Half(value, last) | Half(value >> 16, last >> 16) << 16;
        static uint Half(uint value, uint last)
        {
            uint d = value & 0xffff;
            return (ushort)(last + (uint)(ushort)((short)(d >> 1) ^ -(short)(d & 1)));
        }
    }
}
