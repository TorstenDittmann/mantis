using System.Collections.Concurrent;
using System.Numerics;
using Mantis.Rendering;
using static Mantis.Gpu.Api;

namespace Mantis.Graphics;

/// <summary>
/// The uploads of a part of the world that the game is about to show, sent a little with every frame. See
/// <see cref="GpuHost.Stream"/>. Use it on the thread that draws.
/// </summary>
public sealed class UploadArea : IDisposable
{
    internal readonly List<Batch> Batches;
    internal GpuHost.AreaWork? Work;
    internal bool Done;
    // Goes with the next frame, whatever the budget.
    internal bool Urgent;

    internal UploadArea(IEnumerable<Batch> batches) => Batches = [.. batches];

    /// <summary>
    /// True once everything is on the GPU. The area can then be drawn without uploading it. Throws when preparing it failed.
    /// </summary>
    public bool Ready
    {
        get
        {
            if (Work?.Error is { } error) throw new InvalidOperationException($"Preparing an upload area failed: {error.Message}", error);
            return Done && !Disposed;
        }
    }

    /// <summary>Bytes sent so far. What was already on the GPU does not count.</summary>
    public long UploadedBytes { get; internal set; }
    internal bool Disposed { get; private set; }

    /// <summary>
    /// Stop streaming and stop holding what was sent. Batches in the scene keep their buffers. The rest goes with the
    /// next draw, within <see cref="GpuHost.UploadCacheLimit"/>.
    /// </summary>
    public void Dispose()
    {
        Disposed = true;
        Batches.Clear();
        Work?.Cancel();
    }

    internal void Submitted()
    {
        if (Work is { Finished: true }) Done = true;
    }
}

public partial class GpuHost
{
    /// <summary>Most bytes that streamed areas upload with one frame, together. 4 MiB by default, 64 KiB at least.</summary>
    public int StreamBytesPerFrame
    {
        get;
        set
        {
            ArgumentOutOfRangeException.ThrowIfLessThan(value, 64 * 1024);
            field = value;
        }
    } = 4 << 20;

    /// <summary>Bytes that streamed areas uploaded with the last frame. Included in UploadedBytes.</summary>
    public int StreamedBytes { get; private set; }

    /// <summary>
    /// Upload batches ahead of showing them, at most <see cref="StreamBytesPerFrame"/> with each draw. Large buffers and
    /// images are sent in pieces. Triangle order and compact vertices are prepared on a worker thread. Ask
    /// <see cref="UploadArea.Ready"/> before adding the batches to a scene: a batch that is drawn earlier uploads whatever
    /// it still misses with that frame. The area holds its uploads until it is disposed, so dispose it once the scene
    /// draws the batches. It covers what <see cref="Preload"/> covers, in the lighting mode of the next draw.
    /// </summary>
    public UploadArea Stream(IEnumerable<Batch> batches)
    {
        ArgumentNullException.ThrowIfNull(batches);
        ObjectDisposedException.ThrowIf(_disposed, this);
        var area = new UploadArea(batches);
        _areas.Add(area);
        return area;
    }

    private readonly List<UploadArea> _areas = [];
    private readonly List<(byte[]? Data, object? Source, int From, int Bytes, int Offset, nint Buffer, int To,
        GPUTextureRegion Region)> _slices = [];
    private readonly List<nint> _areaMips = [];

    // One buffer or image on its way to the GPU.
    internal sealed class AreaItem
    {
        // A geometry store or a plain array, or null for an image.
        public object? Source;
        public ulong Revision;
        // Vertices behind an index array that goes in vertex cache order.
        public int Vertices;
        internal byte[]? Encoded;
        public int Bytes, Sent;
        public nint Handle;
        internal object? Form, Image;
        public bool Mips;
        public int Level, Row;
        // The levels of a streamed image, in place of those its Atlas holds.
        public TextureChain? Chain;
        public GPUTextureFormat Format;
    }

    // An area's items, prepared on a worker a few megabytes ahead of the frames that send them.
    internal sealed class AreaWork(IEnumerable<AreaItem> items, long ahead)
    {
        private readonly ConcurrentQueue<AreaItem> _ready = [];
        private readonly CancellationTokenSource _stop = new();
        private readonly SemaphoreSlim _taken = new(0);
        private IEnumerator<AreaItem>? _inline;
        private long _waiting;
        private volatile bool _produced;
        public volatile Exception? Error;
        public AreaItem? Current;
        // What this area sent or found on the GPU, which stays there until the area goes.
        public readonly List<object> Held = [];
        public readonly Dictionary<object, bool> Images = [];
        public bool Finished => _produced && _ready.IsEmpty && Current == null && Error == null;

        /// <summary>Work whose items are all prepared.</summary>
        public static AreaWork Of(AreaItem[] prepared)
        {
            var work = new AreaWork([], 0) { _produced = true };
            foreach (var item in prepared) work._ready.Enqueue(item);
            return work;
        }

        public void Start()
        {
            // Browser builds have one thread. They prepare an item when its turn comes.
            if (OperatingSystem.IsBrowser()) _inline = items.GetEnumerator();
            else _ = Task.Run(Produce);
        }

        private async Task Produce()
        {
            try
            {
                foreach (var item in items)
                {
                    _stop.Token.ThrowIfCancellationRequested();
                    _ready.Enqueue(item);
                    long weight = item.Encoded?.Length ?? 0;
                    while (Interlocked.Add(ref _waiting, weight) > ahead)
                    {
                        weight = 0;
                        await _taken.WaitAsync(_stop.Token).ConfigureAwait(false);
                    }
                }
                _produced = true;
            }
            catch (OperationCanceledException) { }
            catch (Exception error) { Error = error; }
        }

        public AreaItem? Next()
        {
            if (Current != null) return Current;
            if (_inline != null && _ready.IsEmpty && !_produced && Error == null)
                try
                {
                    if (_inline.MoveNext()) return Current = _inline.Current;
                    _produced = true;
                }
                catch (Exception error) { Error = error; }
            if (!_ready.TryDequeue(out var item)) return null;
            Interlocked.Add(ref _waiting, -(item.Encoded?.Length ?? 0));
            _taken.Release();
            return Current = item;
        }

        public void Cancel() => _stop.Cancel();
    }

    // The items of an area, in draw order. Runs on a worker, so it only touches the batches and the caches of their
    // meshes. Encoding what is on the GPU already would be wasted work, so those items carry no data.
    private IEnumerable<AreaItem> Prepare(Batch[] batches, bool lit, bool depth, BakedLight? baked, HashSet<object> known)
    {
        var seen = new HashSet<object>(ReferenceEqualityComparer.Instance);
        var images = new Dictionary<ImageKey, bool>();
        var keepOrder = new HashSet<GeometryStore>();
        foreach (var batch in batches)
        {
            if (!Reorders(batch.Mesh, batch.Passes, lit)) keepOrder.Add(batch.Mesh.IndexStore);
            if (batch.Mesh.Maps is { } maps)
                for (int slot = 0; slot < 5; slot++) Image(maps[slot], slot is 0 or 4);
            if (batch.Mesh.Shading is not { } shading || !lit) continue;
            for (int i = 0; i < shading.Shader.Textures.Count; i++)
                if (shading.Shader.Textures[i].Kind != MaterialTextureKind.Volume)
                    Image(shading.TextureAt(i) as TextureMap ?? White, shading.Shader.Textures[i].Kind == MaterialTextureKind.Color);
        }

        foreach (var batch in batches)
        {
            var mesh = batch.Mesh;
            // Welding reads the vertices, so it comes before anything that could let them go.
            var welded = depth && (batch.Passes & RenderPass.Both) != 0 ? PositionIndices(mesh) : null;
            if (CullInstances && batch.Resident == null && batch.Bounds == null) InstanceBlocks.Of(batch);
            if (seen.Add(mesh.VertexStore)) yield return Store(mesh.VertexStore, 0, null);
            if (seen.Add(mesh.IndexStore))
            {
                // A browser prepares areas between two frames. It draws a large piece as it came first, and orders it in steps.
                bool reorder = !keepOrder.Contains(mesh.IndexStore) &&
                    (!OrdersLater || !OrdersAlone || mesh.IndexCount <= OrderedPerFrameAlone * 3 || CacheOrdered.TryGetValue(mesh.IndexStore, out _));
                yield return Store(mesh.IndexStore, reorder ? 1ul : 0, reorder ? mesh : null);
            }
            if (welded != null && seen.Add(welded)) yield return Store(welded, 0, null);
            Array?[] arrays =
            [
                lit ? DataInstances.Of(batch) : batch.Instances, batch.Resident?.Blocks, mesh.Maps != null ? mesh.Uv1 : null,
                mesh.Shading != null && lit && batch.Data is { } data && InstanceData.RevisionOf(data) == 0 ? data : null,
                batch.Lightmap?.Source == baked ? batch.Lightmap?.Coordinates : null,
                batch.Lightmap?.Source == baked ? batch.Lightmap?.Charts : null
            ];
            foreach (var array in arrays)
                if (array != null && seen.Add(array)) yield return new() { Source = array, Bytes = BytesOf(array).Length };
        }

        foreach (var (key, mips) in images)
        {
            // Decode a missing encoding here rather than on the thread that draws.
            if (key.Image.Prepared is { } prepared && !known.Contains(key)) ChooseEncoding(prepared, key.Srgb);
            yield return new() { Image = key, Mips = mips };
        }

        void Image(TextureMap? map, bool srgb)
        {
            if (map == null || map.Image.Feed != null) return;
            var key = new ImageKey(map.Image, srgb);
            images[key] = map.MinFilter >= 9984 || images.GetValueOrDefault(key);
        }

        AreaItem Store(GeometryStore store, ulong revision, Mesh? reorder)
        {
            var item = new AreaItem { Source = store, Revision = revision, Vertices = reorder?.VertexCount ?? 0 };
            if (known.Contains(store)) return item;
            try { EncodeItem(item, store); }
            catch (InvalidOperationException) when (store is { Resident: false, Dropped.CanReload: false })
            {
                // A frame drew the mesh in the meantime, uploaded its dropped arrays and let them go.
                item.Encoded = null;
            }
            return item;
        }
    }

    private void EncodeItem(AreaItem item, GeometryStore store)
    {
        var order = item.Revision == 1 ? CacheOrder((GeometryStore<uint>)store, item.Vertices) : null;
        var form = store is GeometryStore<Vertex> vertices ? FormOf(vertices) : FormOf((GeometryStore<uint>)store);
        item.Form = form;
        item.Encoded = new byte[BytesOf(store, form)];
        item.Bytes = item.Encoded.Length;
        Encode(store, form, order, item.Encoded);
    }

    // Before anything unused goes: hold what the areas sent, and start new ones.
    private void KeepAreas(bool lit, bool depth)
    {
        for (int i = _areas.Count - 1; i >= 0; i--)
            if (_areas[i].Disposed)
            {
                Abandon(_areas[i]);
                _areas.RemoveAt(i);
            }
        foreach (var area in _areas)
        {
            if (area.Work == null)
            {
                var batches = area.Batches.Where(static b => b.Instances.Length != 0 && b.Mesh.IndexCount != 0 && b.Mesh.Ui == null &&
                    b.Mesh.Skin == null && b.Mesh.VertexRevision == 0 && b.InstanceRevision == 0).ToArray();
                if (CompactGeometry) foreach (var batch in batches) RequirePrecision(batch.Mesh);
                area.Work = new AreaWork(Prepare(batches, lit, depth, _bakedLight, Known(batches)), 4L * StreamBytesPerFrame);
                area.Work.Start();
            }
            foreach (var key in area.Work.Held)
                if (!(key is Instance[] placed && Shares(placed, out bool ready) && ready) && FirstUse(key, out bool there, out var held) && there)
                {
                    GeometryBytes += held.Bytes;
                    if (key is GeometryStore { Dropped: not null, Resident: true } store) _dropping.Add(store);
                }
            foreach (var (key, mips) in area.Work.Images)
                if (!_neededImages.TryAdd((ImageKey)key, mips) && mips) _neededImages[(ImageKey)key] = true;
        }
    }

    // What the GPU has of these batches already. A scene can hold tens of thousands of buffers, so ask only for theirs.
    private HashSet<object> Known(Batch[] batches)
    {
        var known = new HashSet<object>();
        foreach (var key in _images.Keys) known.Add(key);
        foreach (var batch in batches)
        {
            var (vertices, indices) = (batch.Mesh.VertexStore, batch.Mesh.IndexStore);
            Look(vertices);
            Look(indices);
            if (DepthVariants.TryGetValue(vertices, out var variants) && variants.TryGetValue(indices, out var welded)) Look(welded);
        }
        return known;

        void Look(object key)
        {
            if (_buffers.ContainsKey(key) || _idle.ContainsKey(new(key)) || _pins.Count != 0 && _pinned.TryGetValue(key, out _)) known.Add(key);
        }
    }

    // After the frame's own uploads are known, send the next pieces of the areas, oldest area first.
    private void StreamAreas(ref int size)
    {
        _slices.Clear();
        _areaMips.Clear();
        int budget = StreamBytesPerFrame, urgent = 0;
        foreach (var area in _areas)
        {
            var work = area.Work!;
            int left = area.Urgent ? int.MaxValue : budget;
            int all = left;
            while (left > 0 && work.Next() is { } item)
            {
                int before = left;
                bool whole = item.Image == null ? SendBuffer(item, ref size, ref left) : SendImage(item, ref size, ref left);
                area.UploadedBytes += before - left;
                if (!whole) break;
                work.Current = null;
                if (item.Image != null)
                {
                    work.Images[item.Image] = item.Mips;
                    if (((ImageKey)item.Image).Image is { Releasable: true } image) _droppingImages.Add(image);
                    continue;
                }
                work.Held.Add(item.Source!);
                if (item.Source is GeometryStore { Resident: true } store && (store.Dropped != null || store.Compact)) _dropping.Add(store);
            }
            if (area.Urgent) urgent += all - left;
            else budget = left;
        }
        StreamedBytes = StreamBytesPerFrame - budget + urgent;
    }

    // Send what fits. True when the buffer is complete, or the scene uploaded it in the meantime.
    private bool SendBuffer(AreaItem item, ref int size, ref int left)
    {
        object key = item.Source!;
        bool there = _visible.Contains(key) || _buffers.ContainsKey(key) || key is Instance[] placed && Shares(placed, out _);
        GeometryUpload held = default;
        if (there || item.Sent == 0 && Restore(key, item.Revision, out held))
        {
            if (!there || FirstUse(key, out _, out held)) GeometryBytes += held.Bytes;
            if (item.Handle != 0) ReleaseGPUBuffer(_device, item.Handle);
            return true;
        }
        // It was on the GPU when the area was prepared, and has gone since.
        if (item.Encoded == null && key is GeometryStore store) EncodeItem(item, store);
        if (item.Handle == 0) item.Handle = CreateBuffer(key, item.Bytes, item.Revision, item.Form is GeometryForm shape ? shape : default);
        // Buffer copies cover whole words.
        int bytes = Math.Min(item.Bytes - item.Sent, left & ~3);
        if (bytes == 0 && item.Bytes != item.Sent) return false;
        size = checked(size + 15) & ~15;
        _slices.Add((item.Encoded, item.Encoded == null ? key : null, item.Sent, bytes, size, item.Handle, item.Sent, default));
        size = checked(size + bytes);
        left -= bytes;
        item.Sent += bytes;
        if (item.Sent != item.Bytes) return false;
        _buffers.Add(key, new(item.Handle, item.Revision, item.Bytes, item.Form is GeometryForm form ? form : default) { Used = _uploads });
        GeometryBytes += item.Bytes;
        return true;
    }

    private bool SendImage(AreaItem item, ref int size, ref int left)
    {
        var key = (ImageKey)item.Image!;
        if (item.Chain == null ? _images.ContainsKey(key) || item.Handle == 0 && _idle.ContainsKey(new(key.Image, key.Srgb))
            : _images.TryGetValue(key, out var there) && there.Streamed && there.Levels == item.Chain.Levels)
        {
            // The next frame asks for it by its key, which takes it out of the cache or adds missing levels.
            if (item.Handle != 0) ReleaseGPUTexture(_device, item.Handle);
            return true;
        }
        var image = key.Image;
        var prepared = image.Prepared;
        if (prepared != null && _refinements != null && _refinements.TryGetValue(image, out var refined)) prepared = refined.Image ?? prepared;
        var (chain, format) = item.Chain != null ? (item.Chain, item.Format) : prepared != null ? ChooseEncoding(prepared, key.Srgb)
            : (null, key.Srgb ? GPUTextureFormat.R8G8B8A8UnormSRGB : Rgba);
        int mips = item.Mips ? 1 + BitOperations.Log2((uint)Math.Max(image.Width, image.Height)) : 1;
        int width = chain?.Width ?? image.Width, height = chain?.Height ?? image.Height, levels = chain?.Levels ?? mips;
        if (item.Handle == 0)
        {
            // Pixels that change while the pieces are on their way upload again once the image is in use.
            item.Revision = image.Revision;
            item.Handle = Require(CreateGPUTexture(_device, new GPUTextureCreateInfo
            {
                Width = (uint)width, Height = (uint)height, Type = GPUTextureType.TextureType2D, NumLevels = (uint)levels,
                LayerCountOrDepth = 1, Format = format, SampleCount = GPUSampleCount.SampleCount1,
                Usage = GPUTextureUsageFlags.Sampler | (chain == null && levels > 1 ? GPUTextureUsageFlags.ColorTarget : 0)
            }));
        }
        // Compressed images go in rows of blocks.
        int block = chain == null || chain.Format == TextureFormat.Rgba8 ? 1 : 4, unit = block == 1 ? 4 : 16;
        byte[] data = chain?.Data ?? image.Pixels;
        for (int stored = chain?.Levels ?? 1; item.Level < stored; item.Level++, item.Row = 0)
        {
            int w = Math.Max(1, width >> item.Level), h = Math.Max(1, height >> item.Level);
            int rowBytes = (w + block - 1) / block * unit, rows = (h + block - 1) / block;
            int count = Math.Min(rows - item.Row, left / rowBytes);
            // The smallest budget holds a row of any supported texture. A tight rest of one waits for the next frame.
            if (count == 0) return false;
            int bytes = count * rowBytes;
            size = checked(size + 15) & ~15;
            var region = new GPUTextureRegion
            {
                Texture = item.Handle, MipLevel = (uint)item.Level, Y = (uint)(item.Row * block), W = (uint)w,
                H = (uint)Math.Min(count * block, h - item.Row * block), D = 1
            };
            _slices.Add((data, null, (chain?.Offset(item.Level) ?? 0) + item.Row * rowBytes, bytes, size, 0, 0, region));
            size = checked(size + bytes);
            left -= bytes;
            item.Row += count;
            if (item.Row != rows) return false;
        }
        long total = chain?.Bytes ?? 0;
        for (int level = 0; chain == null && level < levels; level++)
            total += 4L * Math.Max(1, width >> level) * Math.Max(1, height >> level);
        if (item.Chain != null)
        {
            // This frame binds its images after the uploads, so it already draws the new levels.
            if (_images.TryGetValue(key, out var before)) ReleaseGPUTexture(_device, before.Handle);
            // Its preview may have been about to go with this same frame.
            _newImages.RemoveAll(image => image.Equals(key));
            _images[key] = new(item.Handle, levels, total, null, item.Revision, Streamed: true);
            _neededImages[key] = true;
            return true;
        }
        _images.Add(key, new(item.Handle, levels, total, chain, item.Revision));
        if (chain == null && levels > 1) _areaMips.Add(item.Handle);
        return true;
    }

    private void StageSlices(Span<byte> destination)
    {
        foreach (var slice in _slices)
            (slice.Data ?? BytesOf(slice.Source!)).Slice(slice.From, slice.Bytes).CopyTo(destination[slice.Offset..]);
    }

    private void UploadSlices(nint pass)
    {
        foreach (var slice in _slices)
            if (slice.Buffer != 0)
                UploadToGPUBuffer(pass, new GPUTransferBufferLocation { TransferBuffer = _staging, Offset = (uint)slice.Offset },
                    new GPUBufferRegion { Buffer = slice.Buffer, Offset = (uint)slice.To, Size = (uint)slice.Bytes }, false);
            else
                UploadToGPUTexture(pass, new GPUTextureTransferInfo { TransferBuffer = _staging, Offset = (uint)slice.Offset },
                    slice.Region, false);
        _slices.Clear();
    }

    private void FinishAreaImages(nint commands)
    {
        foreach (var texture in _areaMips) GenerateMipmapsForGPUTexture(commands, texture);
        _areaMips.Clear();
    }

    private void Abandon(UploadArea area)
    {
        area.Work?.Cancel();
        if (area.Work?.Current is { Handle: not 0 } item)
        {
            if (item.Image != null) ReleaseGPUTexture(_device, item.Handle);
            else ReleaseGPUBuffer(_device, item.Handle);
            item.Handle = 0;
        }
        area.Work = null;
        area.Done = false;
    }

    // A failed frame lost its uploads. Start over with the next one.
    private void ResetAreas(bool closing)
    {
        foreach (var area in _areas) Abandon(area);
        ResetDetails(closing);
        if (closing) _areas.Clear();
        _slices.Clear();
        _areaMips.Clear();
    }
}
