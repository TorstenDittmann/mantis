using System.IO.Compression;
using System.Numerics;
using System.Runtime.InteropServices;
using System.Text;

namespace Mantis.Rendering;

/// <summary>
/// A dense surface as small clusters of triangles in a hierarchy of simplified groups (experimental). A group holds
/// neighbouring clusters. Together they were simplified to about half of their triangles, with the border of the group
/// kept, and cut into new clusters of the next level. So any group can be replaced by its simpler version while its
/// neighbours stay fine, and no gap opens. Groups load one by one. See docs/clusters.md.
/// </summary>
public sealed class ClusterGeometry
{
    private const uint Magic = 0x554c434d; // MCLU
    private const int HeaderSize = 32;
    internal const int MaxTriangles = 128, MaxGroups = 1 << 20, MaxGroupVertices = 65536;

    /// <summary>
    /// Clusters that load together and are drawn or replaced together. Error is how far their simplified version may lie
    /// from the source in model units, or infinity for the coarsest groups, which have none. Center and Radius enclose
    /// everything below. Outputs counts the clusters of the simplified version.
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    internal readonly record struct Group(Vector3 Center, float Radius, float Error, int First, int Count, int Vertices, int Indices,
        int Outputs, int At, int Bytes);

    /// <summary>At most 128 triangles. Finer is the group that they are the simplified version of, or -1 for the source.</summary>
    [StructLayout(LayoutKind.Sequential)]
    internal readonly record struct Cluster(Vector3 Center, float Radius, int FirstIndex, int Triangles, int Finer);

    internal sealed record Built(int Material, Group[] Groups, Cluster[] Clusters, ScanGeometry.Level[] Levels);

    private readonly ReadPart _read;
    private readonly long _start;
    private readonly float _step;
    private readonly Vector2 _uvMin, _uvSize;

    private ClusterGeometry(int material, Group[] groups, Cluster[] clusters, ReadPart read, long start, float step, Vector2 uvMin,
        Vector2 uvSize, string name)
    {
        (Material, Groups, Clusters, _read, _start, _step, _uvMin, _uvSize, Name) = (material, groups, clusters, read, start, step, uvMin, uvSize, name);
        var parents = new List<int>[groups.Length];
        Vector3 min = new(float.PositiveInfinity), max = new(float.NegativeInfinity);
        for (int g = 0; g < groups.Length; g++)
        {
            for (int c = groups[g].First; c < groups[g].First + groups[g].Count; c++)
            {
                if (clusters[c].Finer is var finer && finer < 0)
                {
                    SourceTriangles += clusters[c].Triangles;
                    continue;
                }
                var list = parents[finer] ??= [];
                if (list.Count == 0 || list[^1] != g) list.Add(g);
            }
            if (!float.IsPositiveInfinity(groups[g].Error)) continue;
            Coarsest = g + 1;
            (min, max) = (Vector3.Min(min, groups[g].Center - new Vector3(groups[g].Radius)), Vector3.Max(max, groups[g].Center + new Vector3(groups[g].Radius)));
        }
        Parents = [.. parents.Select(static p => p?.ToArray() ?? [])];
        Bounds = new(min, max);
        var vertices = new List<Vertex>();
        var indices = new List<uint>();
        for (int g = 0; g < Coarsest; g++)
        {
            var (v, i) = Load(g, default);
            foreach (uint index in i) indices.Add((uint)vertices.Count + index);
            vertices.AddRange(v);
        }
        Coarse = new([.. vertices], [.. indices]);
    }

    internal string Name { get; }
    /// <summary>Index into the materials of the scan.</summary>
    public int Material { get; }
    /// <summary>A box in model units around every level.</summary>
    public BatchBounds Bounds { get; }
    /// <summary>The coarsest groups as one mesh, always in memory. Tools that know nothing about clusters see this.</summary>
    public Mesh Coarse { get; }
    public int SourceTriangles { get; }
    public int GroupCount => Groups.Length;
    public int ClusterCount => Clusters.Length;

    // A group always comes after the groups that hold its simplified version. The first ones are the coarsest.
    internal Group[] Groups { get; }
    internal Cluster[] Clusters { get; }
    /// <summary>The groups that hold the simplified version of each group.</summary>
    internal int[][] Parents { get; }
    /// <summary>How many groups have no simpler version.</summary>
    internal int Coarsest { get; }

    /// <summary>Read one group. Any thread may call this.</summary>
    internal (Vertex[] Vertices, uint[] Indices) Load(int group, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        ref readonly var g = ref Groups[group];
        var packed = new byte[g.Bytes];
        _read(_start + g.At, packed);
        token.ThrowIfCancellationRequested();
        return ScanGeometry.Unpack(packed, g.Vertices, g.Indices / 3, _step, _uvMin, _uvSize);
    }

    // One block for each material: a header, the packed tables, then the packed groups.
    internal static byte[] Encode(IReadOnlyList<Built> surfaces)
    {
        using var output = new MemoryStream();
        using var writer = new BinaryWriter(output, Encoding.UTF8, leaveOpen: true);
        for (int s = 0; s < surfaces.Count; s++)
        {
            var (material, groups, clusters, levels) = surfaces[s];
            var chunks = new byte[levels.Length][];
            Parallel.For(0, chunks.Length, i => chunks[i] = ScanGeometry.Pack(levels[i]));
            groups = [.. groups];
            int at = 0;
            for (int i = 0; i < groups.Length; i++)
            {
                groups[i] = groups[i] with { At = at, Bytes = chunks[i].Length };
                at = checked(at + chunks[i].Length);
            }
            using var table = new MemoryStream();
            using (var deflate = new ZLibStream(table, CompressionLevel.SmallestSize, leaveOpen: true))
            {
                deflate.Write(MemoryMarshal.AsBytes(groups.AsSpan()));
                deflate.Write(MemoryMarshal.AsBytes(clusters.AsSpan()));
            }
            foreach (int value in new[] { (int)Magic, 1, material, groups.Length, clusters.Length, (int)table.Length, at, s + 1 < surfaces.Count ? 1 : 0 })
                writer.Write(value);
            writer.Flush();
            table.WriteTo(output);
            foreach (var chunk in chunks) output.Write(chunk);
        }
        return output.ToArray();
    }

    internal static ClusterGeometry[] Read(ReadPart read, long start, long end, float step, Vector2 uvMin, Vector2 uvSize, string name)
    {
        var result = new List<ClusterGeometry>();
        for (bool more = true; more;)
        {
            var header = new int[HeaderSize / 4];
            if (start + HeaderSize > end) throw new EndOfStreamException();
            read(start, MemoryMarshal.AsBytes(header.AsSpan()));
            var (count, clusterCount, table, data) = (header[3], header[4], header[5], header[6]);
            if ((uint)header[0] != Magic || header[1] != 1 || header[2] < 0 || count is < 1 or > MaxGroups
                || clusterCount < count || clusterCount > 32L * MaxGroups || table < 1 || data < 1 || start + HeaderSize + table + (long)data > end)
                throw new InvalidDataException("Invalid cluster header.");
            var packed = new byte[table];
            read(start + HeaderSize, packed);
            var groups = new Group[count];
            var clusters = new Cluster[clusterCount];
            using (var stream = new ZLibStream(new MemoryStream(packed, false), CompressionMode.Decompress))
            {
                stream.ReadExactly(MemoryMarshal.AsBytes(groups.AsSpan()));
                stream.ReadExactly(MemoryMarshal.AsBytes(clusters.AsSpan()));
            }
            Check(groups, clusters, data);
            start += HeaderSize + table;
            result.Add(new(header[2], groups, clusters, read, start, step, uvMin, uvSize, name));
            start += data;
            more = header[7] == 1;
        }
        return [.. result];
    }

    private static void Check(Group[] groups, Cluster[] clusters, int data)
    {
        static bool Ball(Vector3 center, float radius) => float.IsFinite(center.X + center.Y + center.Z) && radius >= 0 && float.IsFinite(radius);
        var outputs = new int[groups.Length];
        int next = 0;
        bool coarsest = true;
        for (int g = 0; g < groups.Length; g++)
        {
            ref readonly var group = ref groups[g];
            // The coarsest ones come first.
            bool root = float.IsPositiveInfinity(group.Error);
            coarsest &= root;
            if (!Ball(group.Center, group.Radius) || !(group.Error > 0) || root != coarsest || root != (group.Outputs == 0) || group.First != next
                || group.Count is < 1 or > 65536 || group.First + group.Count > clusters.Length || group.Vertices is < 3 or > MaxGroupVertices
                || group.Indices is < 3 or > 3 << 20 || group.At < 0 || group.Bytes < 1 || group.At + (long)group.Bytes > data || outputs[g] != group.Outputs)
                throw new InvalidDataException($"Invalid cluster group {g}.");
            int index = 0;
            for (; next < group.First + group.Count; next++)
            {
                ref readonly var c = ref clusters[next];
                if (!Ball(c.Center, c.Radius) || c.Triangles is < 1 or > MaxTriangles || c.FirstIndex != index || c.Finer < -1 || c.Finer >= groups.Length
                    || c.Finer >= 0 && c.Finer <= g) throw new InvalidDataException($"Invalid cluster {next}.");
                index += c.Triangles * 3;
                if (c.Finer >= 0) outputs[c.Finer]++;
            }
            if (index != group.Indices) throw new InvalidDataException($"Invalid cluster group {g}.");
        }
        if (next != clusters.Length || !float.IsPositiveInfinity(groups[0].Error)) throw new InvalidDataException("Invalid cluster table.");
    }
}
