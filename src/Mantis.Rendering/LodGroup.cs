using System.Numerics;
using System.Runtime.InteropServices;

namespace Mantis.Rendering;

/// <summary>Submitted passes, whether the camera used the distant mesh, and whether an occluder hid the camera draw.</summary>
public readonly record struct VisibilityDecision(RenderPass Passes, bool Distant, bool Occluded)
{
    /// <summary>Zero for full detail or no camera draw. Positive values index a prepared reduction.</summary>
    public int Level { get; init; } = Distant ? 1 : 0;
}

/// <summary>
/// A spatial group of immutable instances. A distant mesh can replace the camera draw.
/// Light-visible shadows always use the original geometry.
/// </summary>
public sealed class LodGroup
{
    private readonly Batch _full;
    private readonly (Mesh Mesh, float Distance, ulong Revision)[] _reductions;
    private readonly ulong _fullRevision;
    public Vector3 Min { get; }
    public Vector3 Max { get; }

    public LodGroup(Batch full, Mesh? distant = null, float switchDistance = 0)
        : this(full, distant == null ? [] : [distant], distant == null ? [] : [switchDistance])
    {
        if (distant == null && switchDistance != 0)
            throw new ArgumentOutOfRangeException(nameof(switchDistance));
    }

    internal LodGroup(Batch full, Mesh[] reductions, float[] distances)
    {
        RenderGraph.ValidateMask(full.Passes);
        if (full.InstanceRevision != 0)
            throw new ArgumentException("LOD groups require immutable instances.", nameof(full));
        if (full.Mesh == null || full.Instances is not { Length: > 0 } ||
            full.Mesh.Surface == Surface.Sky || (full.Passes & RenderPass.Overlay) != 0)
            throw new ArgumentException("Expected a world mesh and at least one instance.", nameof(full));
        ArgumentNullException.ThrowIfNull(distances);
        if (distances.Length < reductions.Length || distances.Length >= MeshDetailSet.MaxLevels)
            throw new ArgumentException("Supply a switch distance for each available reduction, up to four.", nameof(distances));
        _reductions = new (Mesh, float, ulong)[reductions.Length];
        for (int i = 0; i < distances.Length; i++)
        {
            if (!float.IsFinite(distances[i]) || distances[i] <= (i == 0 ? 0 : distances[i - 1]))
                throw new ArgumentOutOfRangeException(nameof(distances), "Expected increasing positive distances.");
            // A protected seam can leave fewer reductions than the recipe requested.
            if (i >= reductions.Length) continue;
            var mesh = reductions[i];
            if (mesh.Surface != full.Mesh.Surface || mesh.Material != full.Mesh.Material || mesh.Shading != full.Mesh.Shading)
                throw new ArgumentException("Detail levels must share a surface and material.", nameof(reductions));
            _reductions[i] = (mesh, distances[i], mesh.VertexRevision);
        }
        _full = full;
        _fullRevision = full.Mesh.VertexRevision;

        // All silhouettes must fit. Transform all eight corners for each instance, including
        // rotations and signed, nonuniform scales. Do this once, never during frame submission.
        Vector3 low = new(float.PositiveInfinity), high = new(float.NegativeInfinity);
        Include(full.Mesh);
        foreach (var mesh in reductions) Include(mesh);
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
            if (mesh.VertexCount == 0 || mesh.IndexCount == 0)
                throw new ArgumentException("Expected nonempty detail meshes.");
            var (least, most) = InstanceBlocks.LocalBox(mesh);
            if (!Finite(least) || !Finite(most)) throw new ArgumentException("Expected finite vertices.");
            low = Vector3.Min(low, least);
            high = Vector3.Max(high, most);
        }
    }

    private static bool Finite(Vector3 p) => Vector3.AllWhereAllBitsSet(Vector3.IsFinite(p));

    /// <summary>
    /// Append visible passes using the nearest point of the combined bounds for distance.
    /// Supply voxel walls only when drawing that exact voxel geometry in this scene, and mesh
    /// occluders only inside opaque geometry drawn in this scene. Occluders hide only the camera
    /// draw. Shadow casters are selected by the light alone.
    /// </summary>
    public VisibilityDecision AppendVisible(Scene scene, Vector3 eye, IOccluder? walls = null)
    {
        ArgumentNullException.ThrowIfNull(scene);
        if (!Finite(eye)) throw new ArgumentOutOfRangeException(nameof(eye));
        const string changed = "Rebuild the detail group after changing its vertices.";
        if (_full.Mesh.VertexRevision != _fullRevision) throw new InvalidOperationException(changed);
        foreach (ref readonly var level in _reductions.AsSpan())
            if (level.Mesh.VertexRevision != level.Revision) throw new InvalidOperationException(changed);
        var cameraPass = _full.Passes & (RenderPass.Color | RenderPass.Transparent | RenderPass.Accumulate);
        bool visible = cameraPass != RenderPass.None && Geometry.Visible(Min, Max, scene.ViewProjection);
        bool occluded = visible && walls != null && walls.Occludes(scene, eye, Min, Max);
        if ((!visible || occluded) && !(cameraPass != RenderPass.None && scene.Reflects(Min, Max))) cameraPass = RenderPass.None;
        bool shadow = (_full.Passes & RenderPass.Shadow) != 0 &&
            _full.Mesh.Surface is not (Surface.Water or Surface.Smoke) &&
            scene.VisibleToLight(Min, Max);
        var passes = shadow ? cameraPass | RenderPass.Shadow : cameraPass;
        int levelIndex = 0;
        if (cameraPass != RenderPass.None && _reductions.Length != 0)
        {
            float distance = Vector3.Distance(eye, Vector3.Clamp(eye, Min, Max));
            while (levelIndex < _reductions.Length && distance >= _reductions[levelIndex].Distance) levelIndex++;
        }
        bool distant = levelIndex != 0;
        if (distant)
            Append(scene.Batches, 4 * levelIndex, cameraPass, levelIndex);
        var fullPasses = distant ? passes & RenderPass.Shadow : passes;
        if (fullPasses != RenderPass.None) Append(scene.Batches, 0, fullPasses, 0);
        return new(passes, distant, occluded) { Level = levelIndex };
    }

    // The last batches this group appended for each level. A batch is large and full of references, so build each
    // combination of passes once and copy it straight into the list.
    private void Append(List<Batch> batches, int slot, RenderPass passes, int level)
    {
        // Passes change with the view between a few combinations. Two bits spread them over a level's four slots.
        slot += ((passes & RenderPass.Shadow) != 0 ? 1 : 0) + ((passes & ~RenderPass.Shadow) != 0 ? 2 : 0);
        _appended ??= new Batch[4 * (_reductions.Length + 1)];
        ref var batch = ref _appended[slot];
        if (batch.Mesh == null || batch.Passes != passes)
            batch = level == 0 ? _full with { Passes = passes } : new Batch(_reductions[level - 1].Mesh, _full.Instances)
                { Passes = passes, Id = _full.Id, Layers = _full.Layers, ReceiveSunShadow = _full.ReceiveSunShadow, StaticTransforms = _full.StaticTransforms };
        int count = batches.Count;
        CollectionsMarshal.SetCount(batches, count + 1);
        CollectionsMarshal.AsSpan(batches)[count] = batch;
    }

    private Batch[]? _appended;
}
