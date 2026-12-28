using System.Numerics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace Mantis.Rendering;

/// <summary>
/// World bounds of consecutive runs of <see cref="Size"/> instances in one batch. Hosts test every
/// block against each projection they draw with (the camera, the depth prepass, every sun cascade and
/// every local shadow face), so a pass draws only the blocks inside its own volume. Visible blocks next
/// to each other merge into one draw, and the instance buffer is never rewritten.
/// </summary>
/// <remarks>
/// Bounds are computed once per instance array and kept until the array, its dynamic revision, the mesh's
/// vertex array or its vertex revision changes. An array that only one picture draws leaves nothing behind. They include the wind sway that lit programs apply to
/// <see cref="Surface.Foliage"/>. A program that moves vertices further than that must not be culled.
/// </remarks>
public sealed class InstanceBlocks
{
    /// <summary>Instances per block.</summary>
    public const int Size = 64;

    // Largest world-space sway the lit and shadow programs apply to foliage.
    private static readonly Vector3 FoliageSway = new(.085f, 0, .046f);

    internal sealed class MeshBounds
    {
        public ulong Revision;
        public Vector3 Min, Max, Center, Radius;
        public bool Empty;
    }

    // Arrays that lasted for more than one picture. An entry costs a handle, which the collector visits in every collection
    // and gets back only with the oldest generation. A game that fills hundreds of new arrays for every picture would
    // slow down with each minute, so those stay in the two tables below.
    private static readonly ConditionalWeakTable<Instance[], InstanceBlocks> Cache = new();
    private static readonly Lock Gate = new();
    private static Dictionary<(Instance[], GeometryStore), InstanceBlocks> _drawn = new(Pairs.Same), _before = new(Pairs.Same);
    // Without a renderer nobody says when a picture ends.
    private const int Crowd = 8192;

    private sealed class Pairs : IEqualityComparer<(Instance[] Instances, GeometryStore Vertices)>
    {
        public static readonly Pairs Same = new();
        public bool Equals((Instance[] Instances, GeometryStore Vertices) a, (Instance[] Instances, GeometryStore Vertices) b) =>
            ReferenceEquals(a.Instances, b.Instances) && ReferenceEquals(a.Vertices, b.Vertices);
        public int GetHashCode((Instance[] Instances, GeometryStore Vertices) pair) =>
            HashCode.Combine(RuntimeHelpers.GetHashCode(pair.Instances), RuntimeHelpers.GetHashCode(pair.Vertices));
    }

    // Blocks of further meshes that draw the same instances, such as the parts of a model.
    private ConditionalWeakTable<GeometryStore, InstanceBlocks>? _others;
    private GeometryStore? _vertices;
    private GpuSkin? _skin;
    private ulong _vertexRevision, _instanceRevision, _skinRevision;
    private bool _sway, _valid;
    private BatchBounds[] _blocks = [];
    private List<BoundsGroup>? _groups;
    // A sparse edit can change the winding of one block without changing its box.
    private byte[]? _mirroredByBlock;
    private int _mirrored;

    /// <summary>The middle of all instances, once <see cref="TransparentOrder"/> has asked for it.</summary>
    internal Vector3? Mean;

    private InstanceBlocks() { }

    /// <summary>Number of blocks, the instance count divided by Size and rounded up.</summary>
    public int Count { get; private set; }

    /// <summary>Number of blocks measured in the most recent bounds refresh.</summary>
    public int MeasuredBlocks { get; private set; }

    /// <summary>Lower corner of one block's world bounds.</summary>
    public Vector3 Min(int block) => _blocks[block].Min;
    /// <summary>Upper corner of one block's world bounds.</summary>
    public Vector3 Max(int block) => _blocks[block].Max;

    /// <summary>The union of all blocks.</summary>
    internal BatchBounds Box { get; private set; }

    /// <summary>
    /// 1 when no instance mirrors the mesh, -1 when every instance does and 0 when the batch mixes both.
    /// An instance mirrors when the determinant of its model matrix is negative, as the lit programs decide.
    /// </summary>
    public int Orientation { get; private set; }

    /// <summary>The blocks of a batch, refreshed if its mesh or instances changed since the last call.</summary>
    public static InstanceBlocks Of(in Batch batch) => Of(batch, false);

    /// <summary>Measures a batch that later pictures draw, such as one that a worker prepares.</summary>
    internal static void Measure(in Batch batch) => Of(batch, true);

    private static InstanceBlocks Of(in Batch batch, bool lasts)
    {
        var blocks = Kept(batch) ?? Drawn(batch, lasts);
        // ResidentGroups measures new batches on a worker, which can share arrays with the frame being drawn.
        if (!blocks.Current(batch.Mesh, batch.Instances.Length, batch.InstanceRevision))
            lock (blocks) blocks.Refresh(batch.Mesh, batch.Instances, batch.InstanceRevision);
        return blocks;
    }

    /// <summary>How many pictures renderers have completed. What an earlier one showed may be written again.</summary>
    internal static long Pictures => Volatile.Read(ref _pictures);
    private static long _pictures;

    /// <summary>A picture is complete. What is drawn again in the next one is worth keeping for longer.</summary>
    internal static void EndPicture()
    {
        Interlocked.Increment(ref _pictures);
        Turn();
    }

    private static void Turn()
    {
        lock (Gate)
        {
            (_drawn, _before) = (_before, _drawn);
            _drawn.Clear();
        }
    }

    private static InstanceBlocks? Kept(in Batch batch)
    {
        if (!Cache.TryGetValue(batch.Instances, out var blocks)) return null;
        if (ReferenceEquals(blocks._vertices, batch.Mesh.VertexStore)) return blocks;
        return Volatile.Read(ref blocks._others) is { } others && others.TryGetValue(batch.Mesh.VertexStore, out var other) ? other : null;
    }

    private static InstanceBlocks Drawn(in Batch batch, bool lasts)
    {
        var (instances, vertices) = (batch.Instances, batch.Mesh.VertexStore);
        lock (Gate)
        {
            if (!lasts && _drawn.TryGetValue((instances, vertices), out var blocks)) return blocks;
            if (_before.TryGetValue((instances, vertices), out blocks) || lasts)
            {
                // Another thread may have come first.
                if (Kept(batch) is { } kept) return kept;
                blocks ??= new() { _vertices = vertices };
                var first = Cache.GetValue(instances, _ => blocks);
                if (first != blocks) (first._others ??= new()).AddOrUpdate(vertices, blocks);
                return blocks;
            }
            if (_drawn.Count >= Crowd) Turn();
            blocks = new() { _vertices = vertices };
            _drawn.Add((instances, vertices), blocks);
            return blocks;
        }
    }

    /// <summary>Whether these are still the boxes of that many instances of the mesh.</summary>
    internal bool Current(Mesh mesh, int instances, ulong revision) =>
        SameGeometry(mesh, instances) && _instanceRevision == revision;

    private bool SameGeometry(Mesh mesh, int instances) =>
        Volatile.Read(ref _valid) && ReferenceEquals(_vertices, mesh.VertexStore) && _vertexRevision == mesh.VertexRevision &&
        ReferenceEquals(_skin, mesh.Skin) && _skinRevision == (mesh.Skin?.Revision ?? 0) &&
        _sway == (mesh.Surface == Surface.Foliage) && Count == (instances + Size - 1) / Size;

    private void Refresh(Mesh mesh, Instance[] instances, ulong revision)
    {
        bool same = SameGeometry(mesh, instances.Length);
        if (same && _instanceRevision == revision) return;
        Volatile.Write(ref _valid, false);
        MeasuredBlocks = 0;
        Mean = null;
        _vertexRevision = mesh.VertexRevision;
        _skin = mesh.Skin;
        _skinRevision = _skin?.Revision ?? 0;
        _sway = mesh.Surface == Surface.Foliage;
        Count = (instances.Length + Size - 1) / Size;
        if (_blocks.Length < Count) _blocks = new BatchBounds[Count];

        var bounds = Bounds(mesh);
        if (same && _mirroredByBlock != null && DynamicInstances.Owner(instances) is { } owner)
        {
            // A short edit list avoids scanning a large array of block revisions.
            // For longer gaps, walk the dirty blocks without a limit on their number.
            Span<InstanceRange> ranges = stackalloc InstanceRange[128];
            int next = 0;
            if (revision - _instanceRevision <= (ulong)ranges.Length)
            {
                int runs = owner.ChangesSince(_instanceRevision, ranges);
                foreach (var (start, length) in ranges[..runs])
                {
                    int first = Math.Max(next, start / Size), end = (start + length + Size - 1) / Size;
                    if (first < end) Update(first, end);
                }
            }
            else
            {
                while (owner.NextChangedBlocks(_instanceRevision, next, out int first, out int end))
                    Update(first, end);
            }

            void Update(int first, int end)
            {
                MeasureBlocks(instances, bounds, first, end);
                if (_groups != null) BoundsGroup.Refit(CollectionsMarshal.AsSpan(_groups), _blocks, first, end);
                next = end;
            }
        }
        else
        {
            // Small pools track uploads too, but have at most four blocks to measure.
            if (revision != 0 && instances.Length >= DynamicInstances.LargeCount) _mirroredByBlock ??= new byte[Count];
            if (_mirroredByBlock == null) _mirrored = 0;
            MeasureBlocks(instances, bounds, 0, Count);
            _groups = bounds.Empty ? null : BoundsGroup.Build(_blocks.AsSpan(0, Count), _groups);
        }
        Box = _groups == null ? BoundsGroup.Union(_blocks.AsSpan(0, Count)) : _groups[0].Bounds;
        Orientation = _mirrored == 0 ? 1 : _mirrored == instances.Length ? -1 : 0;
        _instanceRevision = revision;
        Volatile.Write(ref _valid, true);
    }

    private void MeasureBlocks(Instance[] instances, (Vector3 Center, Vector3 Radius, bool Empty) bounds, int first, int end)
    {
        MeasuredBlocks += end - first;
        var pad = _sway ? FoliageSway : Vector3.Zero;
        var (c, r, empty) = bounds;
        // Read the matrices in place, testing winding and transforming bounds in the same pass.
        var models = MemoryMarshal.Cast<Instance, float>(instances.AsSpan());
        const int Stride = 20;
        for (int block = first; block < end; block++)
        {
            var min = new Vector3(float.PositiveInfinity);
            var max = new Vector3(float.NegativeInfinity);
            int mirrored = 0, limit = Math.Min(instances.Length, (block + 1) * Size);
            for (int i = block * Size; i < limit; i++)
            {
                var m = models.Slice(i * Stride, 16);
                var x = new Vector3(m[0], m[1], m[2]);
                var y = new Vector3(m[4], m[5], m[6]);
                var z = new Vector3(m[8], m[9], m[10]);
                if (Vector3.Dot(x, Vector3.Cross(y, z)) < 0) mirrored++;
                if (empty) continue;
                var center = x * c.X + y * c.Y + z * c.Z + new Vector3(m[12], m[13], m[14]);
                var extent = Vector3.Abs(x) * r.X + Vector3.Abs(y) * r.Y + Vector3.Abs(z) * r.Z + pad;
                min = Vector3.Min(min, center - extent);
                max = Vector3.Max(max, center + extent);
            }
            // A non-finite transform cannot be bounded. Keep it visible rather than guess.
            if (!float.IsFinite(min.X + min.Y + min.Z + max.X + max.Y + max.Z) && !empty)
            {
                min = new Vector3(float.NegativeInfinity);
                max = new Vector3(float.PositiveInfinity);
            }
            _blocks[block] = new(min, max);
            if (_mirroredByBlock != null)
            {
                _mirrored -= _mirroredByBlock[block];
                _mirroredByBlock[block] = (byte)mirrored;
            }
            _mirrored += mirrored;
        }
    }

    internal static (Vector3 Center, Vector3 Radius) LocalBounds(Mesh mesh)
    {
        var (center, radius, _) = Bounds(mesh);
        return (center, radius);
    }

    /// <summary>The corners of a mesh without a skin. A mesh keeps them when its CPU copy goes.</summary>
    internal static (Vector3 Min, Vector3 Max) LocalBox(Mesh mesh)
    {
        Bounds(mesh);
        return mesh.VertexStore.Bounds is { } bounds ? (bounds.Min, bounds.Max) : default;
    }

    /// <summary>The box of vertices that are not in memory, so that nothing loads them to measure it.</summary>
    internal static void Remember(GeometryStore vertices, BatchBounds box) => vertices.Bounds = new()
    {
        Min = box.Min, Max = box.Max, Center = (box.Min + box.Max) * .5f, Radius = (box.Max - box.Min) * .5f
    };

    private static (Vector3 Center, Vector3 Radius, bool Empty) Bounds(Mesh mesh)
    {
        // A GPU pose keeps the bind vertices. Its animated bounds come from the joint palette.
        if (mesh.Skin is { } skin)
            return ((skin.Min + skin.Max) * .5f, (skin.Max - skin.Min) * .5f, false);
        var bounds = LazyInitializer.EnsureInitialized(ref mesh.VertexStore.Bounds, static () => new() { Revision = ulong.MaxValue });
        if (Volatile.Read(ref bounds.Revision) == mesh.VertexRevision) return (bounds.Center, bounds.Radius, bounds.Empty);
        var min = new Vector3(float.PositiveInfinity);
        var max = new Vector3(float.NegativeInfinity);
        foreach (ref readonly var vertex in mesh.Vertices.AsSpan())
        {
            min = Vector3.Min(min, vertex.Position);
            max = Vector3.Max(max, vertex.Position);
        }
        bounds.Empty = mesh.VertexCount == 0;
        (bounds.Min, bounds.Max) = (min, max);
        bounds.Center = (min + max) * .5f;
        bounds.Radius = (max - min) * .5f;
        // Last, so another thread that sees the revision also sees the box. Racing threads write equal values.
        Volatile.Write(ref bounds.Revision, mesh.VertexRevision);
        return (bounds.Center, bounds.Radius, bounds.Empty);
    }

    /// <summary>
    /// Write the runs of consecutive blocks that intersect the clip volume of viewProjection, as first
    /// instance and instance count, and return how many runs there are. Depth spans 0 to w.
    /// runs must hold at least (Count + 1) / 2 entries.
    /// </summary>
    public int Visible(in Matrix4x4 viewProjection, int instances, Span<(int First, int Count)> runs)
    {
        int written = 0, start = -1, next = 0;
        var groups = CollectionsMarshal.AsSpan(_groups);
        var volume = new Geometry.ClipVolume(viewProjection);
        for (int block = 0; block < Count;)
        {
            bool seen;
            int end;
            if (next < groups.Length && groups[next].First == block)
            {
                ref readonly var group = ref groups[next++];
                if (float.IsInfinity(group.Min.X)) continue;
                seen = volume.Visible(group.Min, group.Max);
                if (seen && !volume.Contains(group.Min, group.Max)) continue;
                end = group.End;
                next = group.Next;
            }
            else
            {
                ref readonly var box = ref _blocks[block];
                seen = box.Min.X <= box.Max.X && (float.IsInfinity(box.Min.X) || volume.Visible(box.Min, box.Max));
                end = block + 1;
            }
            if (seen && start < 0) start = block;
            if (!seen && start >= 0)
            {
                runs[written++] = (start * Size, (block - start) * Size);
                start = -1;
            }
            block = end;
        }
        if (start >= 0) runs[written++] = (start * Size, instances - start * Size);
        return written;
    }
}
