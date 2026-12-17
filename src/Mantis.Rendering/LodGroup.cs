using System.Numerics;

namespace Mantis.Rendering;

/// <summary>Submitted passes, whether the camera used the distant mesh, and whether a wall hid the camera draw.</summary>
public readonly record struct VisibilityDecision(RenderPass Passes, bool Distant, bool Occluded);

/// <summary>
/// A spatial group of immutable instances. A distant mesh can replace the camera draw.
/// Light-visible shadows always use the original geometry.
/// </summary>
public sealed class LodGroup
{
    private readonly Batch _full;
    private readonly Mesh? _distant;
    private readonly float _switchDistance;
    private readonly ulong _fullRevision, _distantRevision;
    public Vector3 Min { get; }
    public Vector3 Max { get; }

    public LodGroup(Batch full, Mesh? distant = null, float switchDistance = 0)
    {
        RenderGraph.ValidateMask(full.Passes);
        if (full.InstanceRevision != 0)
            throw new ArgumentException("LOD groups require immutable instances.", nameof(full));
        if (full.Mesh == null || full.Instances is not { Length: > 0 } ||
            full.Mesh.Surface == Surface.Sky || (full.Passes & RenderPass.Overlay) != 0)
            throw new ArgumentException("Expected a world mesh and at least one instance.", nameof(full));
        if (distant != null && (distant.Surface != full.Mesh.Surface || distant.Material != full.Mesh.Material))
            throw new ArgumentException("Detail levels must share a surface and material.", nameof(distant));
        if (!float.IsFinite(switchDistance) || (distant == null ? switchDistance != 0 : switchDistance <= 0))
            throw new ArgumentOutOfRangeException(nameof(switchDistance));
        _full = full;
        _distant = distant;
        _switchDistance = switchDistance;
        _fullRevision = full.Mesh.VertexRevision;
        _distantRevision = distant?.VertexRevision ?? 0;

        // Both silhouettes must fit. Transform all eight corners for each instance, including
        // rotations and signed, nonuniform scales. Do this once, never during frame submission.
        Vector3 low = new(float.PositiveInfinity), high = new(float.NegativeInfinity);
        Include(full.Mesh);
        if (distant != null) Include(distant);
        Vector3 min = new(float.PositiveInfinity), max = new(float.NegativeInfinity);
        foreach (ref readonly var instance in full.Instances.AsSpan())
        {
            var m = instance.Model;
            if (m.M14 != 0 || m.M24 != 0 || m.M34 != 0 || m.M44 != 1)
                throw new ArgumentException("Expected affine instance transforms.", nameof(full));
            for (int i = 0; i < 8; i++)
            {
                Vector3 p = new((i & 1) == 0 ? low.X : high.X, (i & 2) == 0 ? low.Y : high.Y,
                    (i & 4) == 0 ? low.Z : high.Z);
                var point = Vector3.Transform(p, m);
                if (!Finite(point)) throw new ArgumentException("Expected finite world bounds.", nameof(full));
                min = Vector3.Min(min, point);
                max = Vector3.Max(max, point);
            }
        }
        // Maximum world-space foliage displacement in the color and shadow shaders.
        var wind = full.Mesh.Surface == Surface.Foliage ? new Vector3(.085f, 0, .046f) : Vector3.Zero;
        Min = min - wind;
        Max = max + wind;

        void Include(Mesh mesh)
        {
            if (mesh.Vertices.Length == 0 || mesh.Indices.Length == 0)
                throw new ArgumentException("Expected nonempty detail meshes.");
            foreach (ref readonly var vertex in mesh.Vertices.AsSpan())
            {
                if (!Finite(vertex.Position)) throw new ArgumentException("Expected finite vertices.");
                low = Vector3.Min(low, vertex.Position);
                high = Vector3.Max(high, vertex.Position);
            }
        }
    }

    private static bool Finite(Vector3 p) => Vector3.AllWhereAllBitsSet(Vector3.IsFinite(p));

    /// <summary>
    /// Append visible passes using the nearest point of the combined bounds for distance.
    /// Supply walls only when drawing that exact voxel geometry in this scene.
    /// </summary>
    public VisibilityDecision AppendVisible(Scene scene, Vector3 eye, VoxelGeometry? walls = null)
    {
        ArgumentNullException.ThrowIfNull(scene);
        if (!Finite(eye)) throw new ArgumentOutOfRangeException(nameof(eye));
        if (_full.Mesh.VertexRevision != _fullRevision || (_distant?.VertexRevision ?? 0) != _distantRevision)
            throw new InvalidOperationException("Rebuild the detail group after changing its vertices.");
        var cameraPass = _full.Passes & (RenderPass.Color | RenderPass.Transparent);
        bool visible = cameraPass != RenderPass.None && Geometry.Visible(Min, Max, scene.ViewProjection);
        bool occluded = visible && walls != null && walls.Occludes(scene, eye, Min, Max);
        if (!visible || occluded) cameraPass = RenderPass.None;
        bool shadow = (_full.Passes & RenderPass.Shadow) != 0 &&
            _full.Mesh.Surface is not (Surface.Water or Surface.Smoke) &&
            scene.VisibleToLight(Min, Max);
        var passes = shadow ? cameraPass | RenderPass.Shadow : cameraPass;
        bool distant = cameraPass != RenderPass.None && _distant != null &&
            Vector3.Distance(eye, Vector3.Clamp(eye, Min, Max)) >= _switchDistance;
        if (distant)
            scene.Batches.Add(new Batch(_distant!, _full.Instances) { Passes = cameraPass });
        var fullPasses = distant ? passes & RenderPass.Shadow : passes;
        if (fullPasses != RenderPass.None) scene.Batches.Add(_full with { Passes = fullPasses });
        return new(passes, distant, occluded);
    }
}
