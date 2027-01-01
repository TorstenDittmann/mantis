using System.Numerics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace Mantis.Rendering;

internal enum RangeMetric { Distance, WorldError, LocalError }

/// <summary>A half-open distance interval measured from the closest point of a world box,
/// or a projected error interval created with Detail.</summary>
public readonly record struct ResidentRange(BatchBounds Box, float From = 0, float Until = float.PositiveInfinity)
{
    internal RangeMetric Metric { get; init; }

    /// <summary>Part of a threshold over which a blending range dissolves into the next one.</summary>
    internal const float BlendShare = .2f;

    /// <summary>
    /// Dissolve at the edges of the interval instead of switching at once. The range then stays for a fifth of the
    /// distance or error beyond its end, while the next one appears in the pixels that it leaves. Set it on all adjacent
    /// levels. It applies to the main camera when the GPU selects the instances. Shadows and other views switch at once.
    /// </summary>
    public bool Blend { get; init; }

    /// <summary>
    /// Draw when the displacement allowed by Scene.LodPixelError lies in [error, nextError).
    /// Give all levels the same box and adjacent thresholds, starting at zero for the source.
    /// Supply local units and local bounds for per-instance selection, world units otherwise.
    /// A finite last threshold allows a detail to disappear. Lights default to zero error.
    /// </summary>
    public static ResidentRange Detail(BatchBounds box, float error, float nextError = float.PositiveInfinity,
        bool perInstance = false) => new(box, error, nextError)
        { Metric = perInstance ? RangeMetric.LocalError : RangeMetric.WorldError };
}

/// <summary>
/// Retained, opaque placements. Register immutable batches once. Each frame, after clearing Scene.Batches,
/// call AppendTo. Compatible batches share an upload and draw per light or camera.
/// Keep order-sensitive draws and moving instances on the ordinary batch path.
/// </summary>
public sealed class ResidentScene
{
    // Cap the cost of replacing one cell and keep the compute dispatch and storage bindings small.
    public const int PageCapacity = 65536;
    private const int MaxBlocks = 4096;

    /// <summary>Draw these pages in the early depth pass as occluders. Use for large opaque walls
    /// and roofs. Keep smaller details in a separate, ordinary ResidentScene.</summary>
    public bool Occluder { get; init; }

    /// <summary>Allow individual instance tests for custom vertex programs that never move a
    /// vertex outside that instance's transformed mesh bounds. Explicit Batch.Bounds still wins.</summary>
    public bool RefineVertexBounds { get; init; }

    /// <summary>
    /// How far vertex programs move a vertex out of its instance's transformed mesh bounds, in world units. Above zero, instances are
    /// tested one by one even with explicit Batch.Bounds, which then only bound the blocks. Needs RefineVertexBounds.
    /// </summary>
    internal float Slack { get; init; }

    /// <summary>Instances that share a page. Only a single registration may hold more. Fewer make an edit cheaper, more save draws.</summary>
    internal int PageLimit { get; init; } = PageCapacity;

    internal bool StreamPages { get; init; }

    internal readonly record struct Key(Mesh Mesh, RenderPass Passes, int Cascades, int Winding, bool Data,
        bool Bounded, string? Id, ShadowVertexMotion Motion, BakedLight? Baked, Vector3[]? Lightmap,
        int Layers, bool ReceiveSunShadow);
    internal sealed record Cell(Batch Batch, float From, float Until, BatchBounds DistanceBox, int Blocks,
        LodRange? Parent, RangeMetric Metric, bool Blend = false, float[]? Reaches = null)
    {
        // Weak in the array, so a source that nobody needs any more can go.
        private static readonly ConditionalWeakTable<Instance[], object> Origins = new();
        private Instance[] _from = Batch.Instances;
        private int _first;

        /// <summary>The registration. Read its instances through <see cref="Instances"/>.</summary>
        public Batch Batch { get; private set; } = Batch;
        public readonly int Count = Batch.Instances.Length;
        /// <summary>Equal for cells that were registered with the same array.</summary>
        public readonly object Origin = Origins.GetValue(Batch.Instances, static _ => new());
        private InstanceBlocks _bounds = InstanceBlocks.Of(Batch);
        public ReadOnlySpan<Instance> Instances => _from.AsSpan(_first, Count);

        /// <summary>The boxes of the instances. They are measured again after an edit of the mesh.</summary>
        public InstanceBlocks Bounds => _bounds.Current(Batch.Mesh, Count, Batch.InstanceRevision) ? _bounds
            : _bounds = InstanceBlocks.Of(Batch with { Instances = Instances.ToArray() });

        // A game can write to its array between two registrations, so the same array alone is not enough.
        public bool SameInstances(Cell other) => Origin == other.Origin && (_from == other._from && _first == other._first
            || MemoryMarshal.AsBytes(Instances).SequenceEqual(MemoryMarshal.AsBytes(other.Instances)));

        // The page has a copy now, so let go of the array the game registered.
        public void Move(Instance[] packed, int first)
        {
            (_from, _first) = (packed, first);
            if (Batch.Instances.Length != 0) Batch = Batch with { Instances = [] };
        }
    }
    internal sealed class Page(Key key)
    {
        public readonly Key Key = key;
        // Ordinary handles sort before the cells of a ResidentGroups, whose slots hold the group above the entry.
        public readonly SortedDictionary<long, Cell> Cells = [];
        public int Count, Blocks;
        public Batch? Packed, Previous;

        /// <summary>Draw this from now on. The cells keep their place in it instead of the arrays they came with.</summary>
        public Batch Show(in Batch packed)
        {
            Packed = packed;
            int first = 0;
            foreach (var cell in Cells.Values)
            {
                cell.Move(packed.Instances, first);
                first += cell.Count;
            }
            return packed;
        }
        public bool Fits(Cell cell, int limit) => Count + cell.Count <= limit && Blocks + cell.Blocks <= MaxBlocks;
    }
    private readonly Dictionary<Key, List<Page>> _pages = [];
    private readonly Dictionary<long, Page> _locations = [];
    private int _next;

    // The groups that own cells here. While they repack pages in the background, draws use _held.
    private ResidentGroups? _owner;
    private List<Batch>? _held;
    // Every page in draw order, or null after an edit.
    private List<Page>? _order;
    // What AppendTo adds, or null after an edit.
    private List<Batch>? _drawn;
    private bool _drawnDistance;

    /// <summary>Number of active registrations.</summary>
    public int Count => _locations.Count;

    /// <summary>
    /// Return a stable handle. A cell holds 1 to PageCapacity instances. Optional visibility interval
    /// [from, until) uses distance from Lighting.EyeTime.xyz to the nearest point of distanceBox, by
    /// default the whole cell's bounds. Give adjacent LODs the same box. Use Batch.Bounds for a shader
    /// that displaces geometry beyond its mesh bounds.
    /// </summary>
    public int Add(Batch batch, float from = 0, float until = float.PositiveInfinity, BatchBounds? distanceBox = null)
    {
        int handle = checked(++_next);
        Insert(handle, batch, from, until, distanceBox);
        return handle;
    }

    /// <summary>Require all intervals, for example a shadow mesh switch and its containing cell's reach.</summary>
    public int Add(Batch batch, ReadOnlySpan<ResidentRange> ranges) => SetLevel(0, batch, Chain(ranges));

    // Each instance disappears at its own distance from the eye to its origin. With blend it dissolves before.
    internal int Add(Batch batch, ReadOnlySpan<ResidentRange> ranges, float[] reaches, bool blend)
    {
        int handle = checked(++_next);
        var range = Chain(ranges);
        Insert(handle, batch, range?.From ?? 0, range?.Until ?? float.MaxValue, range?.Box, range?.Parent,
            range?.Metric ?? RangeMetric.Distance, blend, reaches);
        return handle;
    }

    /// <summary>Replace a registration and all its visibility tests.</summary>
    public void Replace(int handle, Batch batch, ReadOnlySpan<ResidentRange> ranges)
    {
        if (!_locations.ContainsKey(handle)) throw new ArgumentOutOfRangeException(nameof(handle));
        SetLevel(handle, batch, Chain(ranges));
    }

    private static LodRange? Chain(ReadOnlySpan<ResidentRange> ranges)
    {
        if (ranges.Length > 16) throw new ArgumentException("Expected at most 16 intervals.", nameof(ranges));
        LodRange? result = null;
        for (int i = ranges.Length - 1; i >= 0; i--)
        {
            var (box, from, until) = ranges[i];
            if (!Valid(box) || !(from >= 0 && from < until && from < float.MaxValue))
                throw new ArgumentException("Expected ordered bounds and 0 <= from < until.", nameof(ranges));
            result = new(box, from, Math.Min(until, float.MaxValue), result, ranges[i].Metric, ranges[i].Blend);
        }
        return result;
    }

    /// <summary>Replace one registration. Only affected pages are rebuilt on the next AppendTo.</summary>
    public void Replace(int handle, Batch batch, float from = 0, float until = float.PositiveInfinity, BatchBounds? distanceBox = null)
    {
        if (!_locations.ContainsKey(handle)) throw new ArgumentOutOfRangeException(nameof(handle));
        Insert(handle, batch, from, until, distanceBox);
    }

    internal void Clear()
    {
        Settle();
        _pages.Clear();
        _locations.Clear();
        _order = null;
        _drawn = null;
    }

    public bool Remove(int handle)
    {
        Settle();
        return Take(handle);
    }

    internal bool Take(long handle)
    {
        if (!_locations.Remove(handle, out var page)) return false;
        _order = null;
        _drawn = null;
        var cell = page.Cells[handle];
        page.Count -= cell.Count;
        page.Blocks -= cell.Blocks;
        page.Cells.Remove(handle);
        // Never replay cells which have been evicted.
        page.Previous = page.Packed = null;
        if (page.Count == 0)
        {
            var pages = _pages[page.Key];
            pages.Remove(page);
            if (pages.Count == 0) _pages.Remove(page.Key);
        }
        return true;
    }

    internal int SetLevel(int handle, Batch batch, LodRange? range)
    {
        if (handle == 0) handle = checked(++_next);
        Insert(handle, batch, range?.From ?? 0, range?.Until ?? float.MaxValue, range?.Box, range?.Parent,
            range?.Metric ?? RangeMetric.Distance, range?.Blend ?? false);
        return handle;
    }

    internal static bool Valid(BatchBounds box) => Vector3.AllWhereAllBitsSet(Vector3.IsFinite(box.Min))
        && Vector3.AllWhereAllBitsSet(Vector3.IsFinite(box.Max)) && Vector3.Min(box.Min, box.Max) == box.Min;

    internal static BatchBounds Validate(Batch batch)
    {
        var (mesh, instances) = batch;
        if (batch.Resident != null || mesh == null || mesh.VertexCount == 0 || mesh.IndexCount == 0 ||
            instances is not { Length: > 0 and <= PageCapacity } || batch.Data != null && batch.Data.Length != instances.Length)
            throw new ArgumentException("Expected a nonempty source batch fitting one page, with matching instance data.");
        batch.Lightmap?.Validate(batch);
        if (batch.Passes is not (RenderPass.Color or RenderPass.Both or RenderPass.Shadow) || batch.SoftDistance != 0 || batch.FirstPerson ||
            mesh.Surface is Surface.Sky or Surface.Smoke or Surface.Water || mesh.Ui != null || mesh.Maps is { Translucent: true } ||
            mesh.Shading is { State: var state } && (!state.DepthTest || !state.WritesDepth(RenderPass.Color)
                || state.Blend is not (MaterialBlend.Pass or MaterialBlend.Opaque)))
            throw new ArgumentException("Only opaque world geometry can be resident.");
        if (mesh.Skin != null || batch.InstanceRevision != 0 || mesh.VertexRevision != 0 ||
            batch.Data != null && InstanceData.RevisionOf(batch.Data) != 0)
            throw new ArgumentException("Resident geometry must be immutable. Replace a registration to change it.");
        foreach (ref readonly var item in instances.AsSpan())
        {
            var m = item.Model;
            if (m.M14 != 0 || m.M24 != 0 || m.M34 != 0 || !(batch.FreeValue ? float.IsFinite(m.M44) : m.M44 == 1) ||
                !float.IsFinite(m.M11) || !float.IsFinite(m.M12) || !float.IsFinite(m.M13) ||
                !float.IsFinite(m.M21) || !float.IsFinite(m.M22) || !float.IsFinite(m.M23) ||
                !float.IsFinite(m.M31) || !float.IsFinite(m.M32) || !float.IsFinite(m.M33) ||
                !float.IsFinite(m.M41) || !float.IsFinite(m.M42) || !float.IsFinite(m.M43))
                throw new ArgumentException("Expected finite affine instance transforms.");
        }
        var box = batch.Bounds ?? InstanceBlocks.Of(batch).Box;
        if (!Valid(box)) throw new ArgumentException("Expected finite ordered bounds.");
        return box;
    }

    private void Insert(int handle, Batch batch, float from, float until, BatchBounds? distanceBox,
        LodRange? parent = null, RangeMetric metric = RangeMetric.Distance, bool blend = false, float[]? reaches = null)
    {
        if (!(from >= 0 && from < until)) throw new ArgumentException("Expected 0 <= from < until.");
        var box = Validate(batch);
        if (!Valid(distanceBox ?? box)) throw new ArgumentException("Expected finite ordered bounds.");
        var blocks = InstanceBlocks.Of(batch);
        var key = new Key(batch.Mesh, batch.Passes, batch.ShadowCascades, blocks.Orientation, batch.Data != null,
            batch.Bounds != null, batch.Id, batch.ShadowMotion, batch.Lightmap?.Source, batch.Lightmap?.Coordinates, batch.Layers, batch.ReceiveSunShadow);
        var cell = new Cell(batch, from, Math.Min(until, float.MaxValue), distanceBox ?? box, blocks.Count, parent, metric, blend, reaches);
        // Validate first. An invalid replacement must leave the old registration intact.
        Settle();
        Put(handle, key, cell);
    }

    internal void Put(long handle, in Key key, Cell cell)
    {
        int instances = cell.Count;
        if (_locations.TryGetValue(handle, out var current) && current.Key == key)
        {
            var old = current.Cells[handle];
            int count = current.Count - old.Count + instances;
            int size = current.Blocks - old.Blocks + cell.Blocks;
            if (count <= PageCapacity && size <= MaxBlocks)
            {
                current.Cells[handle] = cell;
                current.Count = count;
                current.Blocks = size;
                current.Packed = null;
                _drawn = null;
                return;
            }
        }
        Take(handle);
        if (!_pages.TryGetValue(key, out var pages)) _pages[key] = pages = [];
        var page = pages.Find(p => p.Fits(cell, PageLimit));
        if (page == null) pages.Add(page = new Page(key));
        page.Cells.Add(handle, cell);
        _order = null;
        _drawn = null;
        page.Count += instances;
        page.Blocks += cell.Blocks;
        // An addition may wait for the next frame. Everything in the previous page is still valid.
        if (StreamPages) page.Previous ??= page.Packed;
        page.Packed = null;
        _locations.Add(handle, page);
    }

    // An edit made while groups repack in the background finishes their swap first, so one page never needs two packs.
    private void Settle()
    {
        if (_held != null) _owner!.Settle();
    }

    internal bool Claimable(ResidentGroups owner) => _owner == null || _owner == owner;
    internal void Claim(ResidentGroups owner)
    {
        if (_owner != owner) _order = null;
        _drawn = null;
        _owner = owner;
    }

    /// <summary>Keep drawing today's pages until <see cref="Show"/>, whatever changes.</summary>
    internal void Hold()
    {
        var shown = new List<Batch>();
        foreach (var page in Ordered()) shown.Add(page.Packed ?? page.Show(Pack(page)));
        _held = shown;
        _drawn = null;
    }

    internal void Show() => _held = _drawn = null;

    internal IEnumerable<Page> Unpacked()
    {
        foreach (var page in Ordered())
            if (page.Packed == null) yield return page;
    }

    // The order pages were created in depends on which groups changed before. Their lowest handle does not, so a
    // seek that skips those changes breaks depth ties the same way.
    private List<Page> Ordered()
    {
        if (_order != null) return _order;
        var pages = _pages.Values.SelectMany(static list => list);
        return _order = [.. _owner == null ? pages : pages.OrderBy(static page => page.Cells.Keys.First())];
    }

    internal Cell? Find(int handle) => _locations.TryGetValue(handle, out var page) ? page.Cells[handle] : null;

    // The cells of a scratch scene that a ResidentPart filled, in the order they were added.
    internal (Key Key, Cell Cell)[] Cells() =>
        [.. _locations.OrderBy(static item => item.Key).Select(static item => (item.Value.Key, item.Value.Cells[item.Key]))];

    /// <summary>Append pages, including offscreen ones, so the renderer retains their buffers.</summary>
    public void AppendTo(Scene scene)
    {
        var unlimited = new UploadBudget(long.MaxValue);
        AppendTo(scene, ref unlimited);
    }

    // Charge immutable pages, including edits to existing buffers. A page larger than the frame
    // allowance goes alone. Once a page has to wait, give it first claim on the next frame.
    internal struct UploadBudget(long bytes)
    {
        private long _used;
        public int Pending;

        public bool Take(long cost)
        {
            if (Pending != 0 || cost > bytes - _used && _used > 0)
            {
                Pending++;
                return false;
            }
            _used += cost;
            return true;
        }
    }

    internal void AppendTo(Scene scene, ref UploadBudget budget)
    {
        ArgumentNullException.ThrowIfNull(scene);
        var drawn = Drawn(ref budget);
        foreach (ref readonly var batch in CollectionsMarshal.AsSpan(drawn))
            if (batch.Mesh.VertexRevision != 0)
                throw new InvalidOperationException("A resident mesh changed. Replace it with immutable geometry.");
        if (_drawnDistance && scene.Lighting == null)
            throw new InvalidOperationException("Resident distance ranges require lighting with a camera position.");
        scene.Batches.AddRange(drawn);
    }

    // The packed pages in draw order. Kept until an edit, so that a frame copies them in one piece.
    private List<Batch> Drawn(ref UploadBudget budget)
    {
        if (_drawn != null) return _drawn;
        int before = budget.Pending;
        var drawn = _held;
        if (drawn == null)
        {
            var pages = Ordered();
            drawn = new(pages.Count);
            // Detail levels and parts of the same objects change together, and their pages hold the same instances.
            // One copy of them and their reaches serves all, in memory and on the GPU. Each level still has its own
            // bounds and visibility tests.
            Dictionary<(object, float[]?), Page>? levels = null;
            foreach (var page in pages)
            {
                if (page.Packed == null)
                {
                    // A reach buffer is padded to a vector. Charge shared data at each level,
                    // just as TerrainFoliage.InstanceBytes does, and include the culling blocks.
                    long cost = page.Count * 80L + page.Blocks * 64L;
                    if (page.Key.Passes == RenderPass.Color) cost += ((page.Count + 3) / 4) * 16L;
                    if (!budget.Take(cost))
                    {
                        if (page.Previous is { } last) drawn.Add(last);
                        continue;
                    }
                    ResidentPage? shared = null;
                    bool sameBoxes = false;
                    if (_pages.Count > 1)
                    {
                        levels ??= [];
                        var first = page.Cells.Values.First();
                        var key = (first.Origin, first.Reaches);
                        if (levels.TryGetValue(key, out var other) && SamePlants(page, other, out sameBoxes))
                            shared = other.Packed!.Value.Resident;
                        else levels[key] = page;
                    }
                    page.Show(Pack(page, shared, sameBoxes));
                    page.Previous = null;
                }
                drawn.Add(page.Packed!.Value);
            }
        }
        _drawnDistance = false;
        foreach (ref readonly var batch in CollectionsMarshal.AsSpan(drawn)) _drawnDistance |= batch.Resident!.UsesDistance;
        if (budget.Pending == before) _drawn = drawn;
        return drawn;
    }

    // One matching cell is only a hint. Mesh parts can split across pages at different places.
    internal static bool SamePlants(Page a, Page b, out bool sameBoxes)
    {
        sameBoxes = true;
        if (a.Cells.Count != b.Cells.Count) return false;
        using var other = b.Cells.Values.GetEnumerator();
        foreach (var cell in a.Cells.Values)
        {
            if (!other.MoveNext() || !cell.SameInstances(other.Current) || cell.Reaches != other.Current.Reaches)
                return false;
            sameBoxes &= cell.DistanceBox == other.Current.DistanceBox;
        }
        return true;
    }

    internal Batch Pack(Page page) => Pack(page, null, false);

    internal Batch Pack(Page page, ResidentPage? shared, bool sameBoxes)
    {
        // Each cell fills its entire slice before the new immutable array is published.
        var instances = shared?.Instances ?? GC.AllocateUninitializedArray<Instance>(page.Count);
        var data = page.Key.Data ? new Vector4[page.Count] : null;
        var charts = page.Key.Lightmap != null ? new Vector4[page.Count] : null;
        var records = new ResidentBlock[page.Blocks];
        Vector4[]? reaches = shared?.Reaches;
        // Store shared ancestor tests after the draw blocks in the same storage binding.
        // Flat registrations have no trailer. Index zero always denotes the end of a chain.
        Dictionary<LodRange, int>? indices = null;
        List<ResidentBlock>? parents = null;
        int ParentIndex(LodRange? range)
        {
            if (range == null) return 0;
            indices ??= [];
            if (indices.TryGetValue(range, out int index)) return index;
            int next = ParentIndex(range.Parent);
            parents ??= [];
            index = page.Blocks + parents.Count;
            parents.Add(new(default, 0, default, ResidentBlock.Pack(0, next, range.Metric, range.Blend),
                range.Box.Min, range.From, range.Box.Max, range.Until));
            indices.Add(range, index);
            return index;
        }
        Vector3 low = new(float.PositiveInfinity), high = new(float.NegativeInfinity);
        int first = 0, index = 0;
        foreach (var cell in page.Cells.Values)
        {
            var batch = cell.Batch;
            if (shared == null) cell.Instances.CopyTo(instances.AsSpan(first));
            batch.Data?.CopyTo(data!, first);
            batch.Lightmap?.Charts.CopyTo(charts!, first);
            if (shared == null && cell.Reaches != null)
            {
                if (reaches == null) Array.Fill(reaches = new Vector4[(page.Count + 3) / 4], new(float.MaxValue));
                cell.Reaches.CopyTo(MemoryMarshal.Cast<Vector4, float>(reaches.AsSpan())[first..]);
            }
            var blocks = batch.Bounds == null ? cell.Bounds : null;
            int parent = ParentIndex(cell.Parent);
            for (int i = 0; i < cell.Blocks; i++)
            {
                var bounds = batch.Bounds ?? new BatchBounds(blocks!.Min(i), blocks.Max(i));
                low = Vector3.Min(low, bounds.Min);
                high = Vector3.Max(high, bounds.Max);
                int offset = i * InstanceBlocks.Size;
                int count = Math.Min(InstanceBlocks.Size, cell.Count - offset);
                records[index++] = new(bounds.Min, first + offset, bounds.Max, ResidentBlock.Pack(count, parent, cell.Metric, cell.Blend),
                    cell.DistanceBox.Min, cell.From, cell.DistanceBox.Max, cell.Until);
            }
            first += cell.Count;
        }
        if (parents != null)
        {
            Array.Resize(ref records, page.Blocks + parents.Count);
            parents.CopyTo(records, page.Blocks);
        }
        var key = page.Key;
        var packed = new Batch(key.Mesh, instances)
        {
            Data = data, Passes = key.Passes, ShadowCascades = key.Cascades, Id = key.Id, StaticTransforms = true,
            ShadowMotion = key.Motion, Layers = key.Layers, ReceiveSunShadow = key.ReceiveSunShadow, Lightmap = charts == null ? null : new(key.Baked!, key.Lightmap!, charts)
        };
        return packed with
        {
            Resident = new ResidentPage(this, packed, records, page.Blocks, new(low, high), Occluder,
                (!key.Bounded || Slack > 0) && key.Mesh.Surface != Surface.Foliage
                && (RefineVertexBounds || key.Mesh.Shading?.Shader.Vertex == null), Slack, reaches, sameBoxes && reaches != null ? shared?.Spans : null)
        };
    }
}

// Four 16-byte rows, shared with resident.comp.wgsl. Keep cell boundaries even across partial blocks.
[StructLayout(LayoutKind.Sequential)]
internal readonly record struct ResidentBlock(Vector3 Min, int First, Vector3 Max, int CountAndParent,
    Vector3 Low, float From, Vector3 High, float Until)
{
    // Seven bits count instances and one says that the range blends. The next 22 index the trailer, the high two
    // select the metric.
    internal static int Pack(int count, int parent, RangeMetric metric, bool blend = false) =>
        count | (blend ? 128 : 0) | parent << 8 | (int)metric << 30;
    internal int Count => CountAndParent & 127;
    internal bool Blend => (CountAndParent & 128) != 0;
    internal int Parent => (CountAndParent >>> 8) & 0x3fffff;
    internal RangeMetric Metric => (RangeMetric)(CountAndParent >>> 30);

    // The end of the range while the GPU dissolves it into the next one.
    internal float BlendUntil => Blend && Until < float.MaxValue ? Until * (1 + ResidentRange.BlendShare) : Until;

    internal bool InRange(Vector3 eye, in LodProjection lod, in Matrix4x4 model, bool blend = false)
    {
        float value = Metric switch
        {
            RangeMetric.WorldError => lod.Limit((Low + High) * .5f, (High - Low) * .5f),
            RangeMetric.LocalError => lod.LocalLimit((Low + High) * .5f, (High - Low) * .5f, model),
            _ => Vector3.Distance(eye, Vector3.Clamp(eye, Low, High))
        };
        return value >= From && (Until == float.MaxValue || value < (blend ? BlendUntil : Until));
    }
}

/// <summary>The range tests of one placement, for a draw that must show and hide with it.</summary>
internal sealed record ResidentVisibility(BatchBounds Box, float From, float Until, RangeMetric Metric, LodRange? Parent, Matrix4x4 Model)
{
    // The model only matters to per-instance error, so other placements with equal ranges compare equal.
    internal static ResidentVisibility? Of(ResidentScene.Cell cell, in Matrix4x4 model) =>
        cell is { From: 0, Until: float.MaxValue, Parent: null } ? null :
        new(cell.DistanceBox, cell.From, cell.Until, cell.Metric, cell.Parent, PerInstance(cell) ? model : Matrix4x4.Identity);

    private static bool PerInstance(ResidentScene.Cell cell)
    {
        bool local = cell.Metric == RangeMetric.LocalError;
        for (var range = cell.Parent; range != null; range = range.Parent) local |= range.Metric == RangeMetric.LocalError;
        return local;
    }

    internal bool InRange(Vector3 eye, in LodProjection lod)
    {
        if (!Test(Box, From, Until, Metric, eye, lod)) return false;
        for (var range = Parent; range != null; range = range.Parent)
            if (!Test(range.Box, range.From, range.Until, range.Metric, eye, lod)) return false;
        return true;
    }

    private bool Test(BatchBounds box, float from, float until, RangeMetric metric, Vector3 eye, in LodProjection lod) =>
        new ResidentBlock(default, 0, default, ResidentBlock.Pack(0, 0, metric), box.Min, from, box.Max, until).InRange(eye, lod, Model);
}

internal sealed class ResidentPage(ResidentScene owner, Batch packed, ResidentBlock[] blocks, int blockCount, BatchBounds bounds,
    bool occluder, bool refine, float slack, Vector4[]? reaches, ResidentPage.SpanCache? sharedSpans)
{
    internal readonly ResidentScene Owner = owner;
    internal readonly ResidentBlock[] Blocks = blocks;
    internal Instance[] Instances => packed.Instances;
    internal readonly int BlockCount = blockCount;
    internal readonly BatchBounds Bounds = bounds;
    internal bool Intersects(in Matrix4x4 volume) => Geometry.Visible(Bounds.Min, Bounds.Max, volume);
    internal readonly bool Occluder = occluder;
    // The distances at which the instances disappear, four to an entry, or null.
    internal readonly Vector4[]? Reaches = reaches;
    // False for the coarser levels of a mesh with several.
    internal readonly bool Finest = Array.TrueForAll(blocks, static b => b.From == 0);
    internal readonly bool Blends = Array.Exists(blocks, static b => b.Blend);
    internal readonly bool UsesDistance = reaches != null || Array.Exists(blocks, static b => b.Metric == RangeMetric.Distance &&
        (b.From != 0 || b.Until < float.MaxValue));
    internal readonly bool UsesError = Array.Exists(blocks, static b => b.Metric != RangeMetric.Distance);
    internal bool Ranged => UsesDistance || UsesError;
    internal readonly bool Refine = refine;
    internal readonly float Slack = slack;
    internal bool PerInstance => Spans != null;
    internal int MaxRuns => PerInstance || Refine ? Math.Max(BlockCount, (packed.Instances.Length + 1) / 2) : BlockCount;

    // A record copy with different buffers would reuse stale culling bounds and GPU bindings.
    internal void Validate(in Batch batch, Scene scene)
    {
        // Pack made the instances, so no DynamicInstances owns them.
        if (!Same(batch, packed) || packed.Mesh.VertexRevision != 0 || packed.Data != null && InstanceData.RevisionOf(packed.Data) != 0)
            throw new InvalidOperationException("Change resident batches through ResidentScene.Replace.");
        if (UsesDistance && scene.Lighting == null)
            throw new InvalidOperationException("Resident distance ranges require lighting with a camera position.");
    }

    // Everything but Resident, without the copy of a whole batch that comparing records takes. This runs for each page and frame.
    internal static bool Same(in Batch a, in Batch b) =>
        ReferenceEquals(a.Mesh, b.Mesh) && ReferenceEquals(a.Instances, b.Instances) && a.Passes == b.Passes &&
        ReferenceEquals(a.Data, b.Data) && a.Id == b.Id && a.Layers == b.Layers && a.ShadowCascades == b.ShadowCascades &&
        ReferenceEquals(a.Lightmap, b.Lightmap) && a.StaticTransforms == b.StaticTransforms && a.ShadowMotion == b.ShadowMotion &&
        a.SoftDistance == b.SoftDistance && a.Bounds == b.Bounds && a.FirstPerson == b.FirstPerson && a.ReceiveSunShadow == b.ReceiveSunShadow && a.FreeValue == b.FreeValue &&
        a.HeightError == b.HeightError && ReferenceEquals(a.Shown, b.Shown) && ReferenceEquals(a.Clusters, b.Clusters);

    // What the ranges of a block's instances can depend on: the box around their detail boxes and origins, the smallest and
    // largest stretch, and the largest distance at which one disappears.
    internal readonly record struct BlockSpan(Vector3 Center, Vector3 Radius, Vector3 Low, Vector3 High, float Least, float Most, float Reach);
    // Identical placements, reaches and detail boxes give identical spans. Share only these measurements,
    // so a surviving level never keeps an old sibling page or its mesh alive.
    internal sealed class SpanCache
    {
        public BlockSpan[]? Values;
    }
    internal readonly SpanCache? Spans = sharedSpans ??
        (reaches != null || Array.Exists(blocks, static b => b.Metric == RangeMetric.LocalError) ? new SpanCache() : null);

    private BlockSpan[] MeasureSpans()
    {
        var spans = new BlockSpan[BlockCount];
        for (int i = 0; i < spans.Length; i++)
        {
            ref readonly var block = ref Blocks[i];
            Vector3 center = (block.Low + block.High) * .5f, radius = (block.High - block.Low) * .5f;
            Vector3 min = new(float.PositiveInfinity), max = new(float.NegativeInfinity), low = min, high = max;
            float least = float.PositiveInfinity, most = 0, reach = Reaches == null ? float.PositiveInfinity : 0;
            for (int n = block.First; n < block.First + block.Count; n++)
            {
                var m = packed.Instances[n].Model;
                Vector3 x = new(m.M11, m.M12, m.M13), y = new(m.M21, m.M22, m.M23), z = new(m.M31, m.M32, m.M33), at = new(m.M41, m.M42, m.M43);
                var middle = x * center.X + y * center.Y + z * center.Z + at;
                var extent = Vector3.Abs(x) * radius.X + Vector3.Abs(y) * radius.Y + Vector3.Abs(z) * radius.Z;
                (min, max) = (Vector3.Min(min, middle - extent), Vector3.Max(max, middle + extent));
                (low, high) = (Vector3.Min(low, at), Vector3.Max(high, at));
                float stretch = LodProjection.Stretch(x, y, z);
                (least, most) = (MathF.Min(least, stretch), MathF.Max(most, stretch));
                if (Reaches != null) reach = MathF.Max(reach, Reaches[n >> 2][n & 3]);
            }
            spans[i] = new((min + max) * .5f, (max - min) * .5f, low, high, least, most, reach);
        }
        return spans;
    }

    /// <summary>False when no instance can be in the volume, in its range and in its reach. True says nothing.</summary>
    internal bool MayShow(in Matrix4x4 volume, Vector3 eye, in LodProjection lod)
    {
        if (!Intersects(volume)) return false;
        var spans = Spans == null ? null : (Spans.Values ??= MeasureSpans());
        for (int i = 0; i < BlockCount; i++)
        {
            ref readonly var block = ref Blocks[i];
            if (spans != null)
            {
                ref readonly var span = ref spans[i];
                if (Vector3.Distance(eye, Vector3.Clamp(eye, span.Low, span.High)) > span.Reach) continue;
                // Leave room for rounding, because the GPU computes the same with other instructions.
                if (block.Metric == RangeMetric.LocalError && span.Least > 0 &&
                    (block.Until < float.MaxValue && lod.Limit(span.Center, span.Radius) / span.Most * .999f > block.BlendUntil ||
                     lod.Most(span.Center, span.Radius) / span.Least * 1.001f < block.From)) continue;
            }
            if (!Geometry.Visible(block.Min, block.Max, volume)) continue;
            if ((block.Metric == RangeMetric.WorldError || block.Parent != 0) && !MayShowWorldLevel(i, lod)) continue;
            return true;
        }
        return false;
    }

    // A world-space threshold applies to the entire block, including when inherited from a coarser cell.
    private bool MayShowWorldLevel(int index, in LodProjection lod)
    {
        while (true)
        {
            ref readonly var level = ref Blocks[index];
            if (level.Metric == RangeMetric.WorldError)
            {
                var center = (level.Low + level.High) * .5f;
                var radius = (level.High - level.Low) * .5f;
                // Allow for cancellation near the camera when the GPU projects large coordinates.
                radius += (Vector3.Abs(center) + radius) * .00001f;
                if (level.Until < float.MaxValue && lod.Limit(center, radius) * .999f > level.BlendUntil ||
                    level.From > 0 && lod.Most(center, radius) * 1.001f < level.From) return false;
            }
            if (level.Parent == 0) return true;
            index = level.Parent;
        }
    }

    /// <summary>What the scene used when RenderGraph.ForScene last found nothing wrong with this page.</summary>
    internal RenderGraph.BatchChecks Passed;

    // With blend, whether the GPU draws any part of the instance. Otherwise the ranges switch at once.
    internal bool InRange(in ResidentBlock block, Vector3 eye, in LodProjection lod, int instance, bool blend = false)
    {
        ref readonly var item = ref packed.Instances[instance];
        if (Reaches != null && Vector3.Distance(eye, item.Model.Translation) >= Reaches[instance >> 2][instance & 3]) return false;
        if (!block.InRange(eye, lod, item.Model, blend)) return false;
        for (int i = block.Parent; i != 0; i = Blocks[i].Parent)
            if (!Blocks[i].InRange(eye, lod, item.Model, blend)) return false;
        return true;
    }

    // The longest gap between two runs that one draw covers, in instances and in triangles.
    private const int MostBeside = 64, TrianglesBeside = 1500;

    // Direct reference path, also used for secondary cameras and shadow maps. A hidden caster can
    // still reach the camera. Always test the pass's own projection.
    internal int Visible(in Matrix4x4 volume, Vector3 eye, bool cull, Span<(int First, int Count)> runs,
        in LodProjection lod = default, bool bridge = false)
    {
        int n = 0;
        // A block of plants can be far larger than the volume, so a block that reaches into it tests each instance.
        bool refine = cull && Refine;
        var (center, radius) = refine ? InstanceBlocks.LocalBounds(packed.Mesh) : default;
        // A mirror has many small runs, where one more draw costs more than some instances beside the volume, which clipping
        // drops. With bridge a run goes on over a short gap, but never over instances of another level: those would be drawn
        // twice. Kept shadow maps need the exact runs, or a caster out of their reach would redraw them.
        int gap = bridge ? Math.Min(MostBeside, 3 * TrianglesBeside / Math.Max(1, packed.Mesh.IndexCount)) : 0, beside = 0;
        foreach (ref readonly var block in Blocks.AsSpan(0, BlockCount))
        {
            if (cull && !Geometry.Visible(block.Min, block.Max, volume))
            {
                beside = Ranged ? gap + 1 : beside + block.Count;
                continue;
            }
            int step = PerInstance || refine ? 1 : block.Count;
            for (int first = block.First; first < block.First + block.Count; first += step)
            {
                if (Ranged && !InRange(block, eye, lod, first))
                {
                    beside = gap + 1;
                    continue;
                }
                if (refine && !InVolume(volume, packed.Instances[first].Model, center, radius))
                {
                    beside += step;
                    continue;
                }
                if (n != 0 && beside <= gap && runs[n - 1].First + runs[n - 1].Count + beside == first)
                    runs[n - 1].Count += beside + step;
                else runs[n++] = (first, step);
                beside = 0;
            }
        }
        return n;
    }

    // The same box around one instance as resident.comp.wgsl.
    private bool InVolume(in Matrix4x4 volume, in Matrix4x4 m, Vector3 center, Vector3 radius)
    {
        Vector3 x = new(m.M11, m.M12, m.M13), y = new(m.M21, m.M22, m.M23), z = new(m.M31, m.M32, m.M33);
        var middle = x * center.X + y * center.Y + z * center.Z + m.Translation;
        var extent = Vector3.Abs(x) * radius.X + Vector3.Abs(y) * radius.Y + Vector3.Abs(z) * radius.Z + new Vector3(Slack);
        return Geometry.Visible(middle - extent, middle + extent, volume);
    }
}
