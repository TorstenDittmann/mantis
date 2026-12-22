using System.Numerics;

namespace Mantis.Rendering;

/// <summary>Reads a part of one file: bytes from an offset, as many as the buffer holds. May run on any thread.</summary>
public delegate void ReadPart(long offset, Span<byte> buffer);

/// <summary>
/// A prepared mesh whose finer levels stay in their file. Only the coarsest level and the collider are in memory.
/// Draw it with <see cref="Scene.Details"/> set. See docs/detail-streaming.md.
/// </summary>
public sealed class StreamedMesh
{
    /// <summary>The levels in storage, finest first. Use them to make meshes with other materials.</summary>
    public IReadOnlyList<StoredGeometry> Stored { get; }
    /// <summary>The level that is always there.</summary>
    public Mesh Coarsest { get; }
    /// <summary>Collision with the original triangles. It is always in memory, so gameplay never waits for a load.</summary>
    public MeshCollider? Collider { get; }
    /// <summary>Vertices, triangles and tangents of every level, finest first.</summary>
    public IReadOnlyList<(int Vertices, int Triangles)> Sizes { get; }

    /// <summary>Keep what must stay of a set that was just read and checked.</summary>
    /// <param name="read">Reads from the same file that <see cref="MeshDetailSet.Write"/> wrote.</param>
    public StreamedMesh(MeshDetailSet details, ReadPart read, string? name = null)
    {
        ArgumentNullException.ThrowIfNull(details);
        ArgumentNullException.ThrowIfNull(read);
        Collider = details.Collider;
        Coarsest = details.Levels[^1].Mesh;
        Sizes = [.. details.Levels.Select(static l => (l.Mesh.VertexCount, l.Mesh.IndexCount / 3))];
        var stored = new StoredGeometry[details.Levels.Count - 1];
        for (int i = 0; i < stored.Length; i++)
        {
            var mesh = details.Levels[i].Mesh;
            Vector3 min = new(float.PositiveInfinity), max = new(float.NegativeInfinity);
            foreach (ref readonly var vertex in mesh.Vertices.AsSpan())
                (min, max) = (Vector3.Min(min, vertex.Position), Vector3.Max(max, vertex.Position));
            var (vertices, indices, at) = (mesh.VertexCount, mesh.IndexCount, details.OffsetOf(i));
            stored[i] = new(vertices, indices, new(min, max), token => MeshDetailSet.ReadLevel(read, at, vertices, indices, token),
                name == null ? null : $"{name}, level {i}");
        }
        Stored = stored;
    }

    /// <summary>
    /// Every level as a mesh, finest first, each with the next one as its <see cref="Mesh.Standby"/>. Call it once per
    /// material and keep the result. The data is shared between calls.
    /// </summary>
    public Mesh[] Levels(PbrMaterial? material = null, ShaderMaterial? shading = null)
    {
        var levels = new Mesh[Stored.Count + 1];
        levels[^1] = new(Coarsest.Vertices, Coarsest.Indices) { Material = material, Shading = shading };
        for (int i = Stored.Count - 1; i >= 0; i--)
            levels[i] = new(Stored[i]) { Material = material, Shading = shading, Standby = levels[i + 1] };
        return levels;
    }
}
