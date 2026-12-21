using System.Numerics;

namespace Mantis.Rendering;

/// <summary>Builders for distant, repeated geometry. Use a project builder for authored silhouettes.</summary>
public static class LodProxy
{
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
                batch.ShadowCascades != first.ShadowCascades || batch.Data != null || batch.Bounds != null)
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
        return first with { Instances = instances };
    }
}
