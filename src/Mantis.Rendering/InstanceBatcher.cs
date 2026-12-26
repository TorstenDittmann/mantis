using System.Numerics;
using System.Runtime.InteropServices;

namespace Mantis.Rendering;

/// <summary>
/// Collect opaque objects into one batch per mesh and pass mask. Groups follow their first appearance,
/// and instances keep their order within a group. Do not group objects whose draw order matters.
/// Keep one batcher per set of meshes. It retains their storage for reuse across frames.
/// </summary>
public sealed class InstanceBatcher
{
    private sealed class Group(Mesh mesh, RenderPass passes)
    {
        public readonly Mesh Mesh = mesh;
        public readonly RenderPass Passes = passes;
        public readonly List<Instance> Items = [];
        public DynamicInstances? Live;
    }

    private readonly Dictionary<(Mesh, RenderPass), Group> _groups = [];
    private readonly List<Group> _active = [];

    /// <summary>Add another copy. Reuse the same Mesh object, varying the transform and tint.</summary>
    public void Add(Mesh mesh, Matrix4x4 model, Vector4 color, RenderPass passes = RenderPass.Both)
    {
        ArgumentNullException.ThrowIfNull(mesh);
        if (passes is not (RenderPass.Both or RenderPass.Color or RenderPass.Shadow))
            throw new ArgumentOutOfRangeException(nameof(passes), "Expected opaque color, shadow or both.");
        if (!_groups.TryGetValue((mesh, passes), out var group))
            _groups.Add((mesh, passes), group = new(mesh, passes));
        if (group.Items.Count == 0) _active.Add(group);
        group.Items.Add(new(model, color));
    }

    /// <summary>Take an immutable snapshot once for static scenery. Keep it or pass it to <see cref="StaticGeometry"/>.</summary>
    public Batch[] Build()
    {
        var batches = new Batch[_active.Count];
        for (int i = 0; i < batches.Length; i++)
        {
            var group = _active[i];
            batches[i] = new(group.Mesh, group.Items.ToArray()) { Passes = group.Passes };
        }
        return batches;
    }

    /// <summary>
    /// Append live batches for this frame. Reuses the instance buffers while group sizes stay the same.
    /// Finish drawing the previous frame before calling again. Use <see cref="Build"/> to keep a snapshot.
    /// </summary>
    public void AppendTo(Scene scene)
    {
        ArgumentNullException.ThrowIfNull(scene);
        foreach (var group in _active)
        {
            var items = CollectionsMarshal.AsSpan(group.Items);
            if (group.Live?.Count != items.Length)
                group.Live = new(items);
            else
                for (int i = 0; i < items.Length; i++) group.Live[i] = items[i];
            scene.Batches.Add(group.Live.Bind(group.Mesh, group.Passes));
        }
    }

    /// <summary>Start a fresh list of objects. Does not remove batches already appended to a scene.</summary>
    public void Clear()
    {
        foreach (var group in _active) group.Items.Clear();
        _active.Clear();
    }
}
