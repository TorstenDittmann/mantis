using System.Numerics;
using System.Runtime.CompilerServices;
using Mantis.Rendering;
using Vertex = Mantis.Rendering.Vertex;

namespace Mantis.Graphics;

public partial class GpuHost
{
    /// <summary>
    /// Share vertices split at UV or normal seams for depth, shadows and motion. Opt in to an
    /// extra index buffer for each eligible static mesh with at least 20% repeated positions.
    /// </summary>
    public bool ReuseDepthVertices
    {
        get;
        set
        {
            field = value;
            if (value) _depthIndicesUsed = true;
        }
    }
    private static volatile bool _depthIndicesUsed;

    /// <summary>Bytes of additional depth indices already included in GeometryBytes.</summary>
    public long DepthIndexBytes { get; private set; }

    // Material variants can share either buffer independently. Neither key should keep a mesh alive.
    private static readonly ConditionalWeakTable<GeometryStore, ConditionalWeakTable<GeometryStore, GeometryStore<uint>>> DepthVariants = new();

    private GeometryStore<uint> DepthIndices(Mesh mesh) => ReuseDepthVertices ? PositionIndices(mesh) : mesh.IndexStore;

    internal static GeometryStore<uint> PositionIndices(Mesh mesh)
    {
        // Masks read color and UVs. Deformation can separate coincident vertices, including
        // in the previous frame used by the motion pass. Recheck revisions on every use.
        if (!Welds(mesh)) return mesh.IndexStore;
        var (vertices, indices) = (mesh.VertexStore, mesh.IndexStore);
        if (!DepthVariants.TryGetValue(vertices, out var variants) || !variants.TryGetValue(indices, out var welded))
        {
            // Without a CPU copy there is nothing to weld any more. The mesh's own indices draw the same depth.
            if (vertices.TryLoad() is not { } from || indices.TryLoad() is not { } source) return indices;
            welded = DepthVariants.GetOrAdd(vertices, static _ => new()).GetOrAdd(indices,
                static (_, data) => GeometryStore<uint>.Of(WeldPositions(data.source, data.from)), (source, from));
        }
        // The welded copy stays compressed when the mesh's own indices do.
        if (welded != indices && indices.Compact && !welded.Compact && welded.Dropped == null)
        {
            welded.Compact = true;
            GeometryCompression.Later(welded);
        }
        // It goes and comes back with the mesh's own.
        if (welded != indices && welded.Dropped == null && vertices.Dropped is { } dropped && indices.Dropped != null)
        {
            welded.Dropped = WeldAgain(dropped, vertices.Length, welded.Length);
            GeometryCompression.Later(welded);
        }
        return welded;
    }

    private static bool Welds(Mesh mesh) => mesh.VertexCount >= 6 && mesh.Skin == null && mesh.VertexRevision == 0 &&
        mesh.Shading?.Shader.Vertex == null && mesh.Impostor == null && mesh.Maps?.Alpha != AlphaMode.Mask;

    private static DroppedGeometry WeldAgain(DroppedGeometry source, int vertices, int indices) => new(vertices, indices, null)
    {
        Origin = source,
        Reload = () =>
        {
            var (v, i) = source.Read("The renderer has to upload again");
            return (v, WeldPositions(i, v));
        }
    };

    // The depth indices of geometry that just came from storage. The store never holds them, so they cost no memory
    // once they are packed. It is the mesh's own store when welding saves too little.
    private static (GeometryStore<uint> Store, uint[] Data) WeldStored(StoredGeometry stored, Vertex[] vertices, uint[] indices)
    {
        var welded = WeldPositions(indices, vertices);
        var store = DepthVariants.GetOrAdd(stored.Vertices, static _ => new()).GetOrAdd(stored.Indices, static (own, same) =>
            same ? (GeometryStore<uint>)own : new GeometryStore<uint>(own.Length), ReferenceEquals(welded, indices));
        if (store != stored.Indices) store.Dropped ??= WeldAgain(stored.Vertices.Dropped!, vertices.Length, store.Length);
        return (store, welded);
    }

    private static uint[] WeldPositions(uint[] indices, Vertex[] vertices)
    {
        var lookup = new Dictionary<Vector3, uint>(vertices.Length);
        var remap = new uint[vertices.Length];
        for (uint i = 0; i < vertices.Length; i++)
        {
            var pos = vertices[i].Position;
            if (!float.IsFinite(pos.X) || !float.IsFinite(pos.Y) || !float.IsFinite(pos.Z)) return indices;
            if (lookup.TryAdd(pos, i)) remap[i] = i;
            else remap[i] = lookup[pos];
        }
        if (lookup.Count > vertices.Length * .8f) return indices;
        var result = new uint[indices.Length];
        for (int i = 0; i < indices.Length; i++)
        {
            if (indices[i] >= vertices.Length) return indices;
            result[i] = remap[indices[i]];
        }
        return result;
    }
}
