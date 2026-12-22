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
        if (mesh.VertexCount < 6 || mesh.Skin != null || mesh.VertexRevision != 0 ||
            mesh.Shading?.Shader.Vertex != null || mesh.Impostor != null || mesh.Maps?.Alpha == AlphaMode.Mask) return mesh.IndexStore;
        var (vertices, indices) = (mesh.VertexStore, mesh.IndexStore);
        if (!DepthVariants.TryGetValue(vertices, out var variants) || !variants.TryGetValue(indices, out var welded))
        {
            // Without a CPU copy there is nothing to weld any more. The mesh's own indices draw the same depth.
            if (vertices.TryLoad() is not { } from || indices.TryLoad() is not { } source) return indices;
            welded = DepthVariants.GetOrAdd(vertices, static _ => new()).GetOrAdd(indices,
                static (_, data) => GeometryStore<uint>.Of(WeldPositions(data.source, data.from)), (source, from));
        }
        // The welded copy goes and comes back with the mesh's own.
        if (welded != indices && welded.Dropped == null && vertices.Dropped is { } dropped && indices.Dropped != null)
        {
            welded.Dropped = new DroppedGeometry(vertices.Length, welded.Length, null)
            {
                Origin = dropped,
                Reload = () =>
                {
                    var (v, i) = dropped.Read("The renderer has to upload again");
                    return (v, WeldPositions(i, v));
                }
            };
            GeometryCompression.Later(welded);
        }
        return welded;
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
