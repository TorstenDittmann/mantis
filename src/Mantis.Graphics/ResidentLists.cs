using System.Numerics;
using System.Runtime.InteropServices;
using Mantis.Rendering;
using static Mantis.Gpu.Api;

namespace Mantis.Graphics;

// Every resident page of a phase shares one set of buffers, so one dispatch per kernel culls all of them.
// Buffers of their own cost a pipeline barrier per page and kernel, far more than the culling itself.
public partial class GpuHost
{
    /// <summary>First-fit offsets inside one growing buffer.</summary>
    internal sealed class Ranges
    {
        private readonly List<(int Start, int Count)> _free = [];
        public int End { get; private set; }
        /// <summary>Elements given out and not returned.</summary>
        public int Used { get; private set; }

        public int Take(int count)
        {
            if (count == 0) return 0;
            Used += count;
            for (int i = 0; i < _free.Count; i++)
            {
                var (start, room) = _free[i];
                if (room < count) continue;
                if (room == count) _free.RemoveAt(i);
                else _free[i] = (start + count, room - count);
                return start;
            }
            int end = End;
            End = checked(End + count);
            return end;
        }

        public void Give(int start, int count)
        {
            if (count == 0) return;
            Used -= count;
            int at = 0;
            while (at < _free.Count && _free[at].Start < start) at++;
            _free.Insert(at, (start, count));
            if (at + 1 < _free.Count && start + count == _free[at + 1].Start)
            {
                _free[at] = (start, count + _free[at + 1].Count);
                _free.RemoveAt(at + 1);
            }
            if (at > 0 && _free[at - 1].Start + _free[at - 1].Count == start)
            {
                _free[at - 1] = (_free[at - 1].Start, _free[at - 1].Count + _free[at].Count);
                _free.RemoveAt(at);
            }
            if (_free.Count > 0 && _free[^1].Start + _free[^1].Count == End)
            {
                End = _free[^1].Start;
                _free.RemoveAt(_free.Count - 1);
            }
        }
    }

    // One shared buffer of equal elements. Its owner decides what survives when it grows.
    private sealed class SharedBuffer(int stride, GPUBufferUsageFlags usage)
    {
        public readonly Ranges Ranges = new();
        public readonly int Stride = stride;
        public readonly GPUBufferUsageFlags Usage = usage;
        public nint Handle;
        public long Capacity;
        public long Bytes => Capacity * Stride;
        // Without the room kept for later pages.
        public long UsedBytes => (long)Ranges.Used * Stride;
    }

    private sealed class SharedSource
    {
        public int First, Users;
        /// <summary>Those that stay as long as their page is in the scene.</summary>
        public int Keepers;
        /// <summary>Its copy is recorded, so draws can read it.</summary>
        public bool Ready;
    }

    // Uploaded once, then read by every view of a page.
    private sealed class SharedSources(int stride, GPUBufferUsageFlags usage = GPUBufferUsageFlags.Storage)
    {
        public readonly SharedBuffer Buffer = new(stride, usage);
        public readonly Dictionary<Array, SharedSource> Items = new(ReferenceEqualityComparer.Instance);
        public readonly List<Array> Fresh = [];

        public int Take(Array source, bool keeper = false)
        {
            if (!Items.TryGetValue(source, out var item))
            {
                Items.Add(source, item = new() { First = Buffer.Ranges.Take(source.Length) });
                Fresh.Add(source);
            }
            item.Users++;
            if (keeper) item.Keepers++;
            return item.First;
        }

        public void Give(Array source, bool keeper = false)
        {
            var item = Items[source];
            if (keeper) item.Keepers--;
            if (--item.Users > 0) return;
            Items.Remove(source);
            Fresh.Remove(source);
            Buffer.Ranges.Give(item.First, source.Length);
        }
    }

    // Pages culled together and all their data. Late pages wait for the depth of the early ones, so the two never
    // share a list. What one binding can hold ends a list, and so does a large buffer in use that has no more room.
    private sealed class ResidentList(bool late, bool later)
    {
        public readonly bool Late = late;
        // Another list was full when this one began.
        public readonly bool Later = later;
        // Vertex stages read the instances of compacted draws by index, and direct draws bind their page's part.
        public readonly SharedSources Sources = new(80, GPUBufferUsageFlags.Storage | GPUBufferUsageFlags.Vertex),
            Blocks = new(64), Data = new(16);
        public readonly SharedBuffer Draws = new(sizeof(uint), GPUBufferUsageFlags.Storage | GPUBufferUsageFlags.Indirect);
        // The places of the surviving instances in Sources. See ResidentTarget.VisibleWords.
        public readonly SharedBuffer Visible = new(sizeof(uint), GPUBufferUsageFlags.Storage | GPUBufferUsageFlags.Vertex);
        public readonly SharedBuffer Attributes = new(16, GPUBufferUsageFlags.Storage | GPUBufferUsageFlags.Vertex);
        // Header, one record per target, then packed work items. Integer words travel in the floats' bits.
        public Vector4[] Table = [];
        public readonly SharedBuffer TableBuffer = new(16, GPUBufferUsageFlags.Storage);
        public int Rows, Items, Targets;
        public readonly List<ResidentTarget> Work = [];
        public readonly nint[] Bound = new nint[8];
        public nint Bindings;
    }

    private const int TargetRows = 15, BlocksPerItem = 16, DrawWords = 20, MarkWords = 6;
    private readonly List<ResidentList> _residentLists = [];

    // A new list always has room: a page holds at most 65,536 instances, twice when they dissolve.
    private void Place(ResidentTarget target, bool late)
    {
        foreach (var list in _residentLists)
            if (list.Late == late && Place(target, list)) return;
        _residentLists.Add(new(late, _residentLists.Exists(list => list.Late == late)));
        if (!Place(target, _residentLists[^1])) throw new NotSupportedException("A resident page exceeds one storage binding.");
    }

    private bool Place(ResidentTarget target, ResidentList list)
    {
        // A work item has 16 bits for its page, and one dispatch reaches as many pages.
        if (list.Targets >= 65535) return false;
        var page = target.Batch.Resident!;
        target.List = list;
        list.Targets++;
        target.FirstInstance = list.Sources.Take(target.Instances, target.Keeps);
        target.FirstBlock = list.Blocks.Take(page.Blocks);
        target.FirstData = target.CullData is { } data ? list.Data.Take(data) : 0;
        target.Arguments = list.Draws.Ranges.Take(DrawWords + page.BlockCount * MarkWords);
        target.Visible = list.Visible.Ranges.Take(target.VisibleWords);
        target.Attributes = list.Attributes.Ranges.Take(target.HasData ? target.Survivors : 0);
        target.Compacted = 0;
        target.Bytes = CompactBytes(page, target.VisibleWords, target.HasData ? target.Survivors : 0);
        long limit = GPUStorageBinding(_device);
        if (Fits(list.Sources.Buffer) && Fits(list.Blocks.Buffer) && Fits(list.Data.Buffer) &&
            Fits(list.Draws) && Fits(list.Visible) && Fits(list.Attributes)) return true;
        ReleaseResident(target);
        return false;

        bool Fits(SharedBuffer buffer) => (long)buffer.Ranges.End * buffer.Stride <= limit
            && (buffer.Handle == 0 || buffer.Ranges.End <= buffer.Capacity || Grown(buffer) * buffer.Stride <= GrowthLimit());
    }

    // Making a buffer takes about 3 ms per 100 MB on Direct3D 12, whatever it held before. So only a small one is
    // replaced by a larger one during play. Pages that no longer fit a large one begin another list, whose share of all
    // lists keeps their number low.
    private const long SmallBuffer = 16L * 1024 * 1024;

    private long GrowthLimit()
    {
        long instances = 0;
        foreach (var list in _residentLists) instances += list.Sources.Buffer.Bytes;
        return Math.Max(SmallBuffer, instances / 8);
    }

    // The elements that a buffer holds once it has room for what it has given out, and a little for later pages.
    private long Grown(SharedBuffer buffer)
    {
        // Bound even by a scene without attributes.
        long needed = Math.Max(buffer.Ranges.End, 1), limit = GPUStorageBinding(_device) / buffer.Stride;
        return Math.Clamp(needed + needed / 4, needed, Math.Max(needed, limit));
    }

    // The room that a new buffer for instances gets beyond that. A later list takes more pages before it grows itself. The
    // first one has room for shadows that come with the first lamp or explosion, as far as the pages' own size justifies it.
    private long Reserve(ResidentList list, SharedBuffer buffer)
    {
        if (buffer.Handle != 0) return 0;
        long used = (long)buffer.Ranges.End * buffer.Stride;
        // Indices take a small part of the instances they name.
        long room = list.Later ? (buffer == list.Visible ? SmallBuffer / 16 : SmallBuffer) - used
            : buffer == list.Visible && !list.Late && GpuDrivenShadows ? Math.Min(ShadowScratchLimit - ShadowScratchBytes, used) : 0;
        return Math.Max(0, room) / buffer.Stride;
    }

    private void ReleaseResident(ResidentTarget target)
    {
        if (target.List is not { } list) return;
        var page = target.Batch.Resident!;
        list.Sources.Give(target.Instances, target.Keeps);
        list.Blocks.Give(page.Blocks);
        if (target.CullData is { } data) list.Data.Give(data);
        list.Draws.Ranges.Give(target.Arguments, DrawWords + page.BlockCount * MarkWords);
        list.Visible.Ranges.Give(target.Visible, target.VisibleWords);
        if (target.HasData) list.Attributes.Ranges.Give(target.Attributes, target.Survivors);
        target.List = null;
        list.Targets--;
    }

    // Where the draws of a page find its geometry, once in the color passes and once in those that only write depth or
    // motion, which can use other indices. Compute writes it into their arguments, so the buffers they share with others
    // stay bound. A buffer that no start fits begins at the page's own offset instead, as before.
    private readonly record struct ResidentStarts(GPUIndirectStart Color, GPUIndirectStart Depth);

    private ResidentStarts StartsOf(ResidentTarget target)
    {
        ref readonly var batch = ref target.Batch;
        var mesh = batch.Mesh;
        var vertices = _buffers.TryGetValue(mesh.VertexStore, out var held) ? held : default;
        // Second coordinates lie at another place in their buffer.
        uint vertex = mesh.Maps != null || vertices.Handle == 0 ? 0
            : GPUBufferElement(vertices.Handle, (uint)GPUVertexSize(vertices.Form.Layout));
        uint instance = _firstInstances ? (uint)target.Visible : 0;
        // So do the attributes that color programs read for each instance.
        bool plain = mesh.Shading == null && batch.Lightmap == null;
        return new(new(First(mesh.IndexStore), batch.Lightmap == null ? vertex : 0, plain ? instance : 0),
            new(First(_sceneLit ? DepthIndices(mesh) : mesh.IndexStore), vertex, instance));

        uint First(GeometryStore<uint> indices) => _buffers.TryGetValue(indices, out var buffer) && buffer.Handle != 0
            ? GPUBufferElement(buffer.Handle, buffer.Form.Short ? 2u : 4u) : 0;
    }
    private bool _firstInstances;

    // After the frame's buffers are known and before its first compute pass.
    private void ListResidents()
    {
        // An unloaded level must not keep its share of the buffers.
        for (int i = _residentLists.Count - 1; i >= 0; i--)
            if (_residentLists[i].Targets == 0)
            {
                ReleaseShared(_residentLists[i]);
                _residentLists.RemoveAt(i);
            }
        _firstInstances = GPUIndirectFirstInstance(_device);
        foreach (var target in _residentFrame)
        {
            var starts = StartsOf(target);
            if (starts == target.Starts) continue;
            target.Starts = starts;
            // The arguments of an earlier frame name the old places.
            target.Compacted = 0;
        }
        foreach (var list in _residentLists)
        {
            // Results in a buffer that is about to be replaced have to be made again.
            bool grows = Grows(list.Draws) || Grows(list.Visible) || Grows(list.Attributes);
            if (grows)
                foreach (var target in _residentTargets.Values)
                    if (target.List == list) target.Compacted = 0;
            list.Work.Clear();
            int items = 0;
            foreach (var target in _residentFrame)
            {
                // A stationary camera can still see an opening when a wall moves or is destroyed.
                if (target.List != list || !list.Late && target.Compacted == target.Revision) continue;
                list.Work.Add(target);
                items += (target.Batch.Resident!.BlockCount + BlocksPerItem - 1) / BlocksPerItem;
            }
            list.Items = items;
            if (list.Work.Count == 0) continue;
            int firstItem = 1 + list.Work.Count * TargetRows;
            int rows = firstItem + (items + 3) / 4;
            if (list.Table.Length < rows) list.Table = new Vector4[Math.Max(64, rows + rows / 4)];
            list.Rows = rows;
            var table = MemoryMarshal.Cast<Vector4, uint>(list.Table.AsSpan());
            table[0] = (uint)firstItem;
            table[1] = (uint)items;
            var item = table[(firstItem * 4)..];
            int next = 0;
            for (int t = 0; t < list.Work.Count; t++)
            {
                var target = list.Work[t];
                int row = 1 + t * TargetRows;
                target.Camera.CopyTo(list.Table.AsSpan(row));
                var words = table[((row + 11) * 4)..];
                int blocks = target.Batch.Resident!.BlockCount;
                words[0] = (uint)target.FirstInstance;
                words[1] = (uint)target.FirstBlock;
                words[2] = (uint)target.FirstData;
                words[3] = (uint)target.Arguments;
                words[4] = (uint)target.Visible;
                words[5] = (uint)target.Attributes;
                words[6] = (uint)blocks;
                words[7] = target.FadeOffset;
                Write(words[8..], target.Starts.Color);
                Write(words[12..], target.Starts.Depth);
                for (int chunk = 0; chunk * BlocksPerItem < blocks; chunk++) item[next++] = (uint)(t | chunk << 16);
            }
        }

        void Write(Span<uint> words, in GPUIndirectStart start) =>
            (words[0], words[1], words[2], words[3]) = (start.Index, start.Vertex, start.Instance, start.Instance != 0 ? 1u : 0);

        static bool Grows(SharedBuffer buffer) => buffer.Ranges.End > buffer.Capacity;
    }

    // Grow the shared buffers and copy what this frame's pages read for the first time.
    private void ShareResidents(nint commands)
    {
        nint copy = 0;
        try
        {
            foreach (var list in _residentLists)
            {
                if (Share(list.Sources, Reserve(list, list.Sources.Buffer)) | Share(list.Blocks) | Share(list.Data) |
                    Grow(list.Draws) | Grow(list.Visible, reserve: Reserve(list, list.Visible)) | Grow(list.Attributes)) DropBindings(list);
                if (list.Work.Count == 0) continue;
                var table = list.TableBuffer;
                if (table.Capacity < list.Rows)
                {
                    ReleaseGPUBuffer(_device, table.Handle);
                    table.Capacity = list.Table.Length;
                    table.Handle = Require(CreateGPUBuffer(_device, new GPUBufferCreateInfo { Size = (uint)table.Bytes, Usage = table.Usage }));
                    DropBindings(list);
                }
                var bytes = MemoryMarshal.AsBytes(list.Table.AsSpan(0, list.Rows));
                bytes.CopyTo(StageGPUBuffer(Copy(), new GPUBufferRegion { Buffer = table.Handle, Size = (uint)bytes.Length }));
                UploadedBytes += bytes.Length;
            }
        }
        finally { if (copy != 0) EndGPUCopyPass(copy); }

        bool Share(SharedSources sources, long reserve = 0)
        {
            var buffer = sources.Buffer;
            nint old = buffer.Handle;
            long kept = buffer.Bytes;
            bool grown = Grow(buffer, release: false, reserve);
            if (grown && old != 0)
            {
                CopyGPUBufferToBuffer(Copy(), new() { Buffer = old }, new() { Buffer = buffer.Handle }, (uint)kept, false);
                ReleaseGPUBuffer(_device, old);
            }
            for (int i = sources.Fresh.Count - 1; i >= 0; i--)
            {
                var source = sources.Fresh[i];
                var item = sources.Items[source];
                var region = new GPUBufferRegion
                {
                    Buffer = buffer.Handle, Offset = (uint)((long)item.First * buffer.Stride), Size = (uint)((long)source.Length * buffer.Stride)
                };
                GPUBufferBinding there = _buffers.TryGetValue(source, out var uploaded) ? new() { Buffer = uploaded.Handle }
                    : source is Instance[] placed ? FindShared(placed) : default;
                if (there.Buffer != 0)
                    CopyGPUBufferToBuffer(Copy(), new() { Buffer = there.Buffer, Offset = there.Offset },
                        new() { Buffer = region.Buffer, Offset = region.Offset }, region.Size, false);
                else if (source is Instance[] instances && item.Keepers > 0)
                {
                    // A buffer of its own would only live until the next frame.
                    MemoryMarshal.AsBytes(instances.AsSpan()).CopyTo(StageGPUBuffer(Copy(), region));
                    UploadedBytes += (int)region.Size;
                    InstanceUploadCopies++;
                    InstanceUploadBytes += region.Size;
                }
                // A page can leave before the frame that would have uploaded it.
                else continue;
                item.Ready = true;
                sources.Fresh.RemoveAt(i);
            }
            return grown;
        }

        nint Copy() => copy != 0 ? copy : copy = Require(BeginGPUCopyPass(commands));

        bool Grow(SharedBuffer buffer, bool release = true, long reserve = 0)
        {
            if (Math.Max(buffer.Ranges.End, 1) <= buffer.Capacity) return false;
            long limit = GPUStorageBinding(_device) / buffer.Stride;
            buffer.Capacity = Math.Max(Grown(buffer), Math.Min(Grown(buffer) + reserve, limit));
            if (release) ReleaseGPUBuffer(_device, buffer.Handle);
            buffer.Handle = Require(CreateGPUBuffer(_device, new GPUBufferCreateInfo
                { Size = (uint)buffer.Bytes, Usage = buffer.Usage }));
            ResidentAllocatedBytes += buffer.Bytes;
            return true;
        }
    }

    // Bind the places of the instances that a page keeps, or of those that dissolve, and the instances themselves.
    private static GPUBufferBinding VisibleInstances(nint pass, ResidentTarget target, bool dissolving = false)
    {
        var list = target.List!;
        SetGPUInstanceLayout(pass, dissolving ? GPUInstanceLayout.IndexAndParts : GPUInstanceLayout.Index, list.Sources.Buffer.Handle);
        return new() { Buffer = list.Visible.Handle, Offset = (uint)((long)target.Visible + (dissolving ? target.FadeWords : 0)) * sizeof(uint) };
    }

    // The instances of a direct draw: their own buffer, or their part of one that resident pages share.
    private GPUBufferBinding PlainInstances(nint pass, Instance[] instances)
    {
        SetGPUInstanceLayout(pass, GPUInstanceLayout.Full);
        return InstancesOf(instances);
    }

    private GPUBufferBinding InstancesOf(Instance[] instances)
    {
        if (_buffers.TryGetValue(instances, out var own)) return new() { Buffer = own.Handle };
        foreach (var list in _residentLists)
            if (list.Sources.Items.TryGetValue(instances, out var item) && item.Ready) return Part(list, item);
        throw new KeyNotFoundException("These instances were not uploaded.");
    }

    private static GPUBufferBinding Part(ResidentList list, SharedSource item) =>
        new() { Buffer = list.Sources.Buffer.Handle, Offset = (uint)((long)item.First * list.Sources.Buffer.Stride) };

    // Where this host or another pane already shares these instances.
    private GPUBufferBinding FindShared(Instance[] instances)
    {
        foreach (var host in _family)
            foreach (var list in host._residentLists)
                if (list.Sources.Items.TryGetValue(instances, out var item) && item.Ready) return Part(list, item);
        return default;
    }

    // Whether the shared buffers hold these instances for as long as their page is in the scene, or will from this frame
    // on. They need no buffer of their own then.
    private bool Shares(Instance[] instances, out bool ready)
    {
        bool shares = ready = false;
        foreach (var list in _residentLists)
        {
            if (!list.Sources.Items.TryGetValue(instances, out var item) || item.Keepers == 0) continue;
            shares = true;
            ready |= item.Ready;
        }
        return shares;
    }

    // With an upload cache, a page that leaves the scene gets a buffer of its own back, so that its return uploads nothing.
    private void KeepInstances(nint commands, ResidentTarget target)
    {
        var instances = target.Instances;
        long bytes = instances.LongLength * GPUFullInstanceSize;
        if (!target.Keeps || target.List is not { } list || _evicted.Contains(instances) || _keptInstances + bytes > UploadCacheLimit) return;
        var item = list.Sources.Items[instances];
        if (!item.Ready || item.Keepers > 1 || Uses(instances) || _buffers.ContainsKey(instances) || _idle.ContainsKey(new(instances))) return;
        var from = Part(list, item);
        nint handle = CreateBuffer(instances, (int)bytes, 0, default);
        var copy = Require(BeginGPUCopyPass(commands));
        CopyGPUBufferToBuffer(copy, new() { Buffer = from.Buffer, Offset = from.Offset }, new() { Buffer = handle }, (uint)bytes, false);
        EndGPUCopyPass(copy);
        _keptInstances += bytes;
        if (!Retain(new(new(instances), new(handle, 0, (int)bytes), default))) ReleaseGPUBuffer(_device, handle);
    }
    private long _keptInstances;

    private static GPUBufferBinding VisibleAttributes(ResidentTarget target) =>
        new() { Buffer = target.List!.Attributes.Handle, Offset = (uint)((long)target.Attributes * target.List.Attributes.Stride) };

    private nint ResidentBindings(ResidentList list)
    {
        // All kernels declare the same explicit group layout. The early pages have no depth to test against.
        nint table = list.TableBuffer.Handle;
        ReadOnlySpan<nint> wanted = [table, list.Blocks.Buffer.Handle, list.Sources.Buffer.Handle, list.Data.Buffer.Handle,
            list.Late ? _hierarchy : table, list.Draws.Handle, list.Visible.Handle, list.Attributes.Handle];
        if (list.Bindings != 0 && wanted.SequenceEqual(list.Bound)) return list.Bindings;
        ReleaseGPUComputeBindings(list.Bindings);
        wanted.CopyTo(list.Bound);
        return list.Bindings = Require(CreateGPUComputeBindings(_device, _residentKernels[0], wanted));
    }

    private static void DropBindings(ResidentList list)
    {
        ReleaseGPUComputeBindings(list.Bindings);
        list.Bindings = 0;
    }

    private void ReleaseShared()
    {
        foreach (var list in _residentLists) ReleaseShared(list);
        _residentLists.Clear();
    }

    private void ReleaseShared(ResidentList list)
    {
        DropBindings(list);
        foreach (var buffer in (ReadOnlySpan<SharedBuffer>)[list.Sources.Buffer, list.Blocks.Buffer, list.Data.Buffer,
            list.Draws, list.Visible, list.Attributes, list.TableBuffer]) ReleaseGPUBuffer(_device, buffer.Handle);
    }
}
