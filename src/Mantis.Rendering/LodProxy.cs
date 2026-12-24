using System.Numerics;

namespace Mantis.Rendering;

/// <summary>Builders for distant geometry. Use a project builder for authored silhouettes.</summary>
public static class LodProxy
{
    /// <summary>
    /// Snap a static triangle mesh to a local grid and drop collapsed triangles. Retains corner
    /// attributes. Returns null if no smaller, nonempty mesh remains. MaxDisplacement measures
    /// vertex movement before removing faces. Thin features can disappear, creases can change and
    /// independently snapped borders can separate. Inspect silhouettes before choosing thresholds.
    /// </summary>
    public static (Mesh Mesh, float MaxDisplacement)? SnapToGrid(Mesh source, float step)
    {
        ArgumentNullException.ThrowIfNull(source);
        if (!(step > 0 && float.IsFinite(step))) throw new ArgumentOutOfRangeException(nameof(step));
        if (source.Skin != null || source.Ui != null || source.VertexRevision != 0 ||
            source.Indices.Length % 3 != 0 || source.Uv1 != null && source.Uv1.Length != source.Vertices.Length)
            throw new ArgumentException("Expected a static triangle mesh with matching attributes.", nameof(source));

        var grid = new Vector3[source.Vertices.Length];
        var remap = new uint[grid.Length];
        Array.Fill(remap, uint.MaxValue);
        float maxSquared = 0;
        for (int i = 0; i < grid.Length; i++)
        {
            var p = source.Vertices[i].Position;
            grid[i] = Vector3.Round(p / step) * step;
            maxSquared = MathF.Max(maxSquared, Vector3.DistanceSquared(p, grid[i]));
        }
        if (!float.IsFinite(maxSquared)) throw new ArgumentException("Expected finite grid positions.");

        var vertices = new List<Vertex>();
        List<Vector2>? uv = source.Uv1 == null ? null : [];
        var indices = new List<uint>();
        for (int i = 0; i < source.Indices.Length; i += 3)
        {
            uint a = source.Indices[i], b = source.Indices[i + 1], c = source.Indices[i + 2];
            if (a >= grid.Length || b >= grid.Length || c >= grid.Length)
                throw new ArgumentException("Mesh index out of bounds.", nameof(source));
            if (Geometry.Degenerate(grid[a], grid[b], grid[c])) continue;
            Add(a);
            Add(b);
            Add(c);
        }
        if (indices.Count == 0 || indices.Count == source.Indices.Length) return null;
        var mesh = new Mesh([.. vertices], [.. indices])
        {
            Surface = source.Surface, Material = source.Material, Shading = source.Shading,
            Maps = source.Maps, Uv1 = uv?.ToArray()
        };
        if (source.Source is { } provenance) mesh.Describe(provenance);
        return (mesh, MathF.Sqrt(maxSquared));

        void Add(uint index)
        {
            if (remap[index] == uint.MaxValue)
            {
                remap[index] = (uint)vertices.Count;
                vertices.Add(source.Vertices[index] with { Position = grid[index] });
                uv?.Add(source.Uv1![index]);
            }
            indices.Add(remap[index]);
        }
    }

    private struct Cluster(Instance first, Vector3 min, Vector3 max)
    {
        public Instance First = first;
        public Vector3 Min = min, Max = max;
        public bool Merged;
    }

    /// <summary>
    /// Fit one axis-aligned copy of the shared mesh to each occupied grid cell's combined bounds.
    /// Group by transformed mesh center, keep the first tint, and retain singleton transforms exactly.
    /// Use for contiguous volumes. This approximation fills gaps and can enlarge rotated details.
    /// </summary>
    public static Batch Clustered(IReadOnlyList<Batch> children, float cellSize)
    {
        ArgumentNullException.ThrowIfNull(children);
        if (children.Count == 0) throw new ArgumentException("Expected at least one child.");
        if (!(cellSize > 0 && float.IsFinite(cellSize))) throw new ArgumentOutOfRangeException(nameof(cellSize));
        var first = children[0];
        var (center, radius) = InstanceBlocks.LocalBounds(first.Mesh);
        if (radius.X <= 0 || radius.Y <= 0 || radius.Z <= 0)
            throw new ArgumentException("A volume proxy needs a three-dimensional mesh.");
        var bins = new Dictionary<Vector3, Cluster>();
        foreach (var batch in children)
        {
            if (batch.Mesh != first.Mesh || batch.Id != first.Id || batch.Passes != first.Passes ||
                batch.ShadowCascades != first.ShadowCascades || batch.Layers != first.Layers || batch.ReceiveSunShadow != first.ReceiveSunShadow || batch.Data != null || batch.Bounds != null)
                throw new ArgumentException("Cluster matching batches without custom bounds or instance attributes.");
            foreach (ref readonly var instance in batch.Instances.AsSpan())
            {
                var m = instance.Model;
                var c = Vector3.Transform(center, m);
                var r = Vector3.Abs(new Vector3(m.M11, m.M12, m.M13)) * radius.X
                      + Vector3.Abs(new Vector3(m.M21, m.M22, m.M23)) * radius.Y
                      + Vector3.Abs(new Vector3(m.M31, m.M32, m.M33)) * radius.Z;
                var cell = c / cellSize;
                var key = new Vector3(MathF.Floor(cell.X), MathF.Floor(cell.Y), MathF.Floor(cell.Z));
                if (!bins.TryGetValue(key, out var bin)) bins.Add(key, new(instance, c - r, c + r));
                else
                {
                    bin.Min = Vector3.Min(bin.Min, c - r);
                    bin.Max = Vector3.Max(bin.Max, c + r);
                    bin.Merged = true;
                    bins[key] = bin;
                }
            }
        }
        if (bins.Count > ResidentScene.PageCapacity) throw new ArgumentException("Proxy exceeds one resident page.");
        var instances = new Instance[bins.Count];
        int i = 0;
        foreach (var bin in bins.Values)
        {
            var scale = (bin.Max - bin.Min) * .5f / radius;
            var offset = (bin.Min + bin.Max) * .5f - center * scale;
            instances[i++] = !bin.Merged ? bin.First :
                new(Matrix4x4.CreateScale(scale) * Matrix4x4.CreateTranslation(offset), bin.First.Color);
        }
        return first with { Instances = instances, Lightmap = null };
    }
}
