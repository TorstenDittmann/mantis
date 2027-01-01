using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Mantis.Rendering;
using Vertex = Mantis.Rendering.Vertex;
using static Mantis.Gpu.Api;

namespace Mantis.Graphics;

public partial class GpuHost
{
    private readonly Dictionary<object, GeometryUpload> _buffers = [];
    // What this upload uses and _buffers did not hold when it was asked for. A buffer notes its own use.
    private readonly HashSet<object> _visible = [];
    // Instances of resident pages. Whether they need a buffer of their own depends on what else reads them.
    private readonly HashSet<Instance[]> _residentInstances = [];
    private ulong _uploads;
    private readonly List<(object Source, int Size, GeometryUpload Existing, ulong Revision, GeometryForm Form)> _pending = [];
    private readonly List<(object Source, GeometryUpload Buffer)> _retired = [];
    // Index arrays this frame may upload in vertex cache order, with their vertex counts, and those that must keep theirs.
    private readonly Dictionary<GeometryStore<uint>, int> _reorderable = [];
    private readonly HashSet<GeometryStore<uint>> _keepOrder = [];
    // Those of meshes that change too often to sort them, unless another mesh wants it.
    private readonly HashSet<GeometryStore<uint>> _unsorted = [];
    private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<GeometryStore, uint[]> CacheOrdered = new();
    // Meshes below this size gain nothing measurable from reordering.
    private const int ReorderTriangles = 64;
    private nint _atlas, _staging;
    // The size of the transfer buffer, and the bytes this frame writes straight into upload memory instead: whole buffers
    // and images. A second copy of a large area would cost a browser memory that it never gets back.
    private int _capacity, _direct;
    private Atlas? _texture;
    private ulong _textureRevision;
    private EnvironmentAtlas? _environmentMap;
    private nint _environment, _environmentSampler;
    private BakedLight? _bakedLight;

    /// <summary>Size of the uploaded RGBA16F environment, excluding driver padding.</summary>
    public long EnvironmentBytes => (_environmentMap?.Pixels.LongLength ?? 0) * sizeof(ushort);

    /// <summary>Unique vertex, index and instance buffers held by the most recently drawn scene.</summary>
    public int GeometryBuffers => _buffers.Count;
    /// <summary>Requested GPU storage for those buffers. Excludes driver overhead and in-flight copies. The instances of
    /// resident pages that GPU culling reads are in shared buffers instead, see <see cref="ResidentScratchBytes"/>.</summary>
    public long GeometryBytes { get; private set; }
    /// <summary>Number of instance buffer regions staged in this upload.</summary>
    public int InstanceUploadCopies { get; private set; }
    /// <summary>Bytes copied to instance buffers in this upload, including full replacements.</summary>
    public long InstanceUploadBytes { get; private set; }
    /// <summary>Joint palettes queued for transfer, counting a shared palette only once.</summary>
    public long PaletteUploadBytes { get; private set; }
    /// <summary>
    /// How many of the host's vertex, index and instance buffers are parts of larger GPU buffers, how many larger ones
    /// hold them, and the bytes of those with their free room.
    /// </summary>
    public (int Parts, int Chunks, long Bytes) SharedBuffers => GPUSharedBuffers(_device);
    /// <summary>Capacity of the reusable transfer buffer, in bytes. Whole buffers and images go to the GPU without it.</summary>
    public int StagingBytes => _capacity;

    private nint Texture(int width, int height, GPUTextureFormat format, GPUTextureUsageFlags usage,
        GPUSampleCount samples = GPUSampleCount.SampleCount1, uint layers = 1) =>
        Require(CreateGPUTexture(_device, new GPUTextureCreateInfo
        {
            Width = (uint)width,
            Height = (uint)height,
            LayerCountOrDepth = layers,
            NumLevels = 1,
            SampleCount = samples,
            Type = layers > 1 ? GPUTextureType.TextureType2DArray : GPUTextureType.TextureType2D,
            Format = format,
            Usage = usage
        }));

    private static GPUTextureRegion Region(nint texture, int width, int height) =>
        new() { Texture = texture, W = (uint)width, H = (uint)height, D = 1 };

    private nint Transfer(int bytes, GPUTransferBufferUsage usage) =>
        Require(CreateGPUTransferBuffer(_device, new GPUTransferBufferCreateInfo { Size = (uint)bytes, Usage = usage }));

    private void Upload(nint commands, Scene scene, RenderPlan plan)
    {
        var atlas = scene.Texture;
        bool changed = atlas != _texture;
        int size = changed ? atlas.Pixels.Length : 0;
        if (changed && (atlas.Width <= 0 || atlas.Height <= 0 || size != checked(atlas.Width * atlas.Height * 4)))
            throw new ArgumentException("The atlas must contain one RGBA8 pixel per texel.");

        _bakedLight = scene.Lighting.HasValue ? scene.BakedLight : null;
        var map = _reflections.Atlas(scene);
        bool uploadMap = map != null && map != _environmentMap;
        if (map == null && _environment != 0) ReleaseEnvironment();
        // Place half-float texels before the RGBA8 atlas to keep the copy offset aligned.
        int mapBytes = uploadMap ? checked(map!.Pixels.Length * sizeof(ushort)) : 0;
        size = checked(size + mapBytes);
        _direct = 0;
        ContinueOrdering();

        UploadCacheHits = 0;
        TrimUploads(UploadCacheLimit);
        _visible.Clear();
        _residentInstances.Clear();
        _keptInstances = 0;
        _uploads++;
        _pending.Clear();
        _neededImages.Clear();
        _neededSamplers.Clear();
        _keptShadings.Clear();
        _newImages.Clear();
        _neededVolumes.Clear();
        _newVolumes.Clear();
        _zeroNeeded = 0;
        _impostors = false;
        _globals = scene.Lighting.HasValue ? scene.Globals : null;
        KeepGlobals(_globals);
        KeepScreen(scene.Lens?.Screen);
        foreach (var view in scene.Views) KeepScreen(view.Lens?.Screen);
        _changedThisFrame.Clear();
        _reorderable.Clear();
        _keepOrder.Clear();
        _unsorted.Clear();
        _uiNeeded.Clear();
        _patches.Clear();
        EndSkinFrame();
        CollectVisibleSkins(scene, plan);
        BeginResidentFrame();
        GeometryBytes = DepthIndexBytes = 0;
        bool depthGeometry = ReuseDepthVertices && scene.Lighting.HasValue &&
            (plan.Has(FrameStage.Depth) || plan.Has(FrameStage.Shadow) || _motionActive || scene.LocalLights.Length > 0);
        // Meshes can share vertices, so learn what all of them need before the first one is queued.
        if (CompactGeometry) foreach (ref readonly var batch in CollectionsMarshal.AsSpan(scene.Batches)) RequirePrecision(batch.Mesh);
        var batches = CollectionsMarshal.AsSpan(scene.Batches);
        for (int index = 0; index < batches.Length; index++)
        {
            ref readonly var batch = ref batches[index];
            var (mesh, instances) = batch;
            if (instances.Length == 0 || mesh.IndexCount == 0)
                continue;
            // Clusters bring their own vertices and indices.
            if (batch.Clusters != null) QueueInstances(batch);
            else QueueGeometry(batch);
            if (batch.Resident is { } page && GpuDriven && CullInstances)
            {
                int start = _residentFrame.Count;
                PrepareResidents(scene, batch, page, _sunReach[index]);
                if (start != _residentFrame.Count) Queue(page.Blocks);
                for (int i = start; i < _residentFrame.Count; i++)
                {
                    var target = _residentFrame[i];
                    if (page.Reaches is { } reaches) Queue(reaches);
                    if (target.Data is { } attributes)
                        Queue(attributes, attributes == batch.Data ? InstanceData.RevisionOf(attributes) : 0);
                }
            }
            if (mesh.Skin is { } skin && _frameSkinSet.Add(skin))
            {
                _frameSkins.Add(skin);
                // The bind vertices above are the input. The palette and the shape weights are all that change per pose.
                QueueStore(skin.WeightStore, 0);
                QueueStore(skin.MorphStore, 0);
                if (NeedsPose(skin))
                {
                    int beforePalette = _direct;
                    Queue(skin.Palette, skin.Revision);
                    PaletteUploadBytes += _direct - beforePalette;
                    Queue(skin.MorphWeights, skin.Morphs ? skin.Revision : 0);
                }
                else
                {
                    KeepBuffer(skin.Palette);
                    KeepBuffer(skin.MorphWeights);
                }
            }
            if (batch.Lightmap is { } lightmap && lightmap.Source == _bakedLight)
            {
                Queue(lightmap.Coordinates);
                Queue(lightmap.Charts);
            }
            if (mesh.Impostor is { } impostor) KeepImpostor(impostor);
            bool shaded = mesh.Shading != null && scene.Lighting.HasValue;
            if (mesh.Maps is { } maps)
            {
                if (batch.Clusters == null) Queue(mesh.Uv1!);
                // A surface shader replaces the mapped color programs. Shadows still use the cutout program.
                KeepMaps(maps, shaded ? batch.Passes & RenderPass.Shadow : batch.Passes);
            }
            if (shaded)
            {
                KeepShaded(batch, mesh.Shading!);
                if (batch.Data is { } data) Queue(data, InstanceData.RevisionOf(data));
            }
            if (shaded)
                KeepSurface(mesh.Shading!.Shader, batch.Passes, mesh.Maps != null, mesh.Shading.State,
                    MaterialFaces(batch, mesh.Shading.State));
            if (mesh.Ui is { Feed: null } ui && (batch.Passes & RenderPass.Overlay) != 0) _uiNeeded.Add(ui);
        }
        // Allocate scratch for active lights first. A page still in the
        // scene may re-enter its cascade. Keep its bindings and their inputs together,
        // without issuing a dispatch, a draw or a counter read for the dormant view.
        foreach (var (key, target) in _residentTargets)
        {
            if (target.Active) continue;
            // A page that leaves the camera's view keeps its list, so turning back costs no more than moving.
            if (target.View == MainView && _colorPages.Contains(key.Page))
            {
                Queue(key.Page.Blocks);
                if (target.CullData is { } data) Queue(data, data == target.Batch.Data ? InstanceData.RevisionOf(data) : 0);
                ResidentScratchBytes += target.Bytes;
                continue;
            }
            // Return unused secondary ranges immediately, even when the texture is still sampled.
            if (target.View >= 0 && _shadowPages.Contains(key.Page) &&
                ShadowScratchBytes + target.Bytes <= ShadowScratchLimit)
            {
                Queue(key.Page.Blocks);
                if (key.Page.Reaches is { } reaches) Queue(reaches);
                ShadowScratchBytes += target.Bytes;
                ResidentScratchBytes += target.Bytes;
                continue;
            }
            // Planning a scene must not cost the shown one its lists.
            if (_preparing) continue;
            if (UploadCacheLimit > 0) KeepInstances(commands, target);
            ReleaseResident(target);
            _residentTargets.Remove(key);
        }
        // An instance array the game replaced stays resident for one more frame as the previous transforms.
        if (_motionActive)
        {
            var replaced = _temporal.ReplacedInstances;
            for (int i = 0; i < replaced.Count; i++)
                if (replaced[i] is { } old && _buffers.TryGetValue(old, out var kept)) Queue(old, kept.Revision);
        }
        if (ZeroData() is { } zeros) Queue(zeros);
        foreach (var upcoming in scene.Upcoming.Values)
            foreach (var batch in upcoming) QueueUpcoming(batch);
        foreach (var batch in _preload ?? []) QueueUpcoming(batch);
        _preload = null;
        // The shared buffers have what the camera's lists name. A buffer that exists still serves them this frame.
        foreach (var placed in _residentInstances)
            if (!Shares(placed, out bool ready) || !ready && (_buffers.ContainsKey(placed) || _idle.ContainsKey(new(placed)))) Queue(placed);

        void QueueUpcoming(in Batch batch)
        {
            var (mesh, instances) = batch;
            if (instances.Length == 0 || mesh.IndexCount == 0 || mesh.Ui != null ||
                mesh.Skin != null || mesh.VertexRevision != 0 || batch.InstanceRevision != 0) return;
            QueueGeometry(batch, preload: true);
            if (batch.Resident is { } page)
            {
                Queue(page.Blocks);
                if (page.Reaches is { } reaches) Queue(reaches);
            }
            else if (CullInstances && batch.Bounds == null) InstanceBlocks.Of(batch);
            if (mesh.Maps is { } maps)
            {
                Queue(mesh.Uv1!);
                KeepMaps(maps, 0);
            }
            if (mesh.Impostor is { } impostor) KeepImpostor(impostor);
            if (mesh.Shading is { } shading && scene.Lighting.HasValue)
            {
                KeepShaded(batch, shading, preload: true);
                if (batch.Data is { } data && InstanceData.RevisionOf(data) == 0) Queue(data);
            }
            if (batch.Lightmap is { } lightmap && lightmap.Source == _bakedLight)
            {
                Queue(lightmap.Coordinates);
                Queue(lightmap.Charts);
            }
        }
        // Triangle order is part of the upload. A later transparent or unlit draw can
        // share the very same array with an opaque batch from an earlier camera.
        foreach (var indices in _unsorted)
            if (!_reorderable.ContainsKey(indices)) _keepOrder.Add(indices);
        foreach (var indices in _keepOrder) QueueStore(indices, 0);
        foreach (var (indices, vertices) in _reorderable) QueueStore(indices, 1, vertices);
        // What is streamed for a split screen shows in its panes.
        KeepAreas(scene.Lighting.HasValue || _panes.Exists(static pane => pane._sceneLit),
            depthGeometry || ReuseDepthVertices && _panes.Exists(static pane => pane._sceneLit));
        EvictSurfaces();
        if (!changed && atlas.Revision != _textureRevision)
            PatchChanges(ref size, _atlas, atlas.Pixels, atlas.Width, atlas.Height, 4, atlas.Changes, _textureRevision);
        PrepareImages(ref size);
        PrepareVolumes();
        PrepareUi(ref size);
        // Offer replaced geometry to this frame's uploads. Keep the search bounded
        // even when a scene change retires thousands of unrelated chunks at once.
        foreach (var (array, buffer) in _buffers)
        {
            // Planning a scene must not cost the shown one its uploads. The next draw releases what it does not use.
            if (_preparing || buffer.Used == _uploads) continue;
            _buffers.Remove(array);
            if (Pin(array, buffer)) continue;
            if (UploadCacheLimit > 0 && !(array is Instance[] placed && _residentInstances.Contains(placed)) && !_evicted.Contains(array) && (array is GeometryStore<uint> || buffer.Revision == 0 && array is
                GeometryStore<Vertex> or Instance[] or System.Numerics.Vector2[] or System.Numerics.Vector3[] or System.Numerics.Vector4[] or ResidentBlock[]) &&
                Retain(new(new(array), buffer, default))) continue;
            if (_pending.Count != 0 && _retired.Count < 64 && !IsGPUBufferShared(buffer.Handle) && IsGPUBufferHeldOnce(buffer.Handle)) _retired.Add((array, buffer));
            else ReleaseGPUBuffer(_device, buffer.Handle);
        }
        _evicted.Clear();
        TrimUploads(UploadCacheLimit);
        EndPreviousBuffers();
        SweepPinned();
        SweepUploads();
        StreamAreas(ref size);
        // A one-off chunk load must not pin peak transfer storage for the rest of a session.
        // Keep small buffers warm and use hysteresis for ordinary frame-to-frame variation.
        if (_capacity > 4 * 1024 * 1024 && _capacity > 2L * size)
            ReleaseStaging();
        if (size == 0 && _direct == 0) return;

        if (changed)
        {
            nint replacement = Texture(atlas.Width, atlas.Height, Rgba, GPUTextureUsageFlags.Sampler);
            if (_atlas != 0) ReleaseGPUTexture(_device, _atlas);
            _atlas = replacement;
        }

        if (uploadMap)
        {
            if (_environmentSampler == 0)
                _environmentSampler = Require(CreateGPUSampler(_device, new GPUSamplerCreateInfo
                {
                    MinFilter = GPUFilter.Linear, MagFilter = GPUFilter.Linear,
                    AddressModeU = GPUSamplerAddressMode.ClampToEdge,
                    AddressModeV = GPUSamplerAddressMode.ClampToEdge,
                    AddressModeW = GPUSamplerAddressMode.ClampToEdge
                }));
            nint replacement = Texture(map!.Width, map.Height, FloatColor, GPUTextureUsageFlags.Sampler);
            if (_environment != 0) ReleaseGPUTexture(_device, _environment);
            _environment = replacement;
        }

        if (size != 0) Stage(changed ? atlas.Pixels : [], uploadMap ? MemoryMarshal.AsBytes(map!.Pixels.AsSpan()) : [], size);
        var pass = Require(BeginGPUCopyPass(commands));
        try
        {
            if (uploadMap)
                UploadToGPUTexture(pass, new GPUTextureTransferInfo { TransferBuffer = _staging },
                    Region(_environment, map!.Width, map.Height), false);
            if (changed)
                UploadToGPUTexture(pass, new GPUTextureTransferInfo { TransferBuffer = _staging, Offset = (uint)mapBytes },
                    Region(_atlas, atlas.Width, atlas.Height), false);
            foreach (var (source, bytes, existing, revision, form) in _pending)
            {
                bool reuse = existing.Handle != 0 && existing.Bytes == bytes && Overwritable(source, existing, form)
                    && !(source is GeometryStore { Computed: true } && IsGPUBufferShared(existing.Handle));
                // The previous pose must have the layout that this frame's draws use.
                var (handle, baseline) = !reuse ? (TakeBuffer(source, bytes, revision, form), 0UL)
                    : existing.Form == form ? KeepPrevious(source, existing) : (existing.Handle, 0UL);
                _buffers[source] = new(handle, revision, bytes, form) { Used = _uploads };
                if (reuse) Relabel(source, handle, revision);
                if (existing.Handle != 0 && !reuse)
                {
                    ReleaseGPUBuffer(_device, existing.Handle);
                    // An earlier pose of another size has no place to go back to.
                    if (_previousBuffers.Remove(source, out var earlier)) ReleaseGPUBuffer(_device, earlier.Handle);
                }
                // Only an owner's array with known contents can replay edits into this buffer.
                if (source is Instance[] instances)
                {
                    if (baseline != 0 && instances.Length >= DynamicInstances.MinTrackedCount &&
                        DynamicInstances.Owner(instances) is { } owner && owner.Revision == revision &&
                        PatchInstances(pass, handle, instances, owner, baseline)) continue;
                    InstanceUploadCopies++;
                    InstanceUploadBytes += bytes;
                }
                var target = StageGPUBuffer(pass, new GPUBufferRegion { Buffer = handle, Size = (uint)bytes });
                if (_packed.TryGetValue(source, out var packed) && packed.Form == form && packed.Bytes == bytes) packed.Data.CopyTo(target);
                else if (source is GeometryStore store) Encode(store, form, revision == 1 ? UploadOrder(store) : null, target);
                else BytesOf(source).CopyTo(target);
            }
            UploadSlices(pass);
            UploadPatches(pass);
            foreach (var key in _newImages)
            {
                var texture = _images[key];
                if (texture.Chain is not { } chain)
                {
                    UploadToGPUTexture(pass, key.Image.Pixels, Region(texture.Handle, key.Image.Width, key.Image.Height));
                    continue;
                }
                for (int level = 0; level < chain.Levels; level++)
                {
                    var region = Region(texture.Handle, Math.Max(1, chain.Width >> level), Math.Max(1, chain.Height >> level));
                    region.MipLevel = (uint)level;
                    UploadToGPUTexture(pass, chain.Data.AsSpan(chain.Offset(level)), region);
                }
            }
            foreach (var volume in _newVolumes)
                UploadToGPUTexture(pass, volume.Pixels, new GPUTextureRegion
                {
                    Texture = _volumes[volume], W = (uint)volume.Width, H = (uint)volume.Height, D = (uint)volume.Depth
                });
            _environmentMap = map;
            _texture = atlas;
            _textureRevision = atlas.Revision;
            UploadedBytes = checked(size + _direct);
        }
        finally
        {
            EndGPUCopyPass(pass);
            ReleaseRetired();
        }

        // Prepared images already carry their filtered levels. Only runtime pixels need generated mips.
        foreach (var key in _newImages)
            if (_images[key] is { Chain: null, Levels: > 1 } generated) GenerateMipmapsForGPUTexture(commands, generated.Handle);
        LetRefinementsGo();
        FinishAreaImages(commands);
        PatchMips(commands);

        void QueueInstances(in Batch batch)
        {
            var drawn = DataInstances.Of(batch, out ulong revision);
            if (batch.Resident != null && drawn == batch.Instances && revision == 0) _residentInstances.Add(drawn);
            else Queue(drawn, revision);
            // The programs without a surface function take plain transforms.
            if (drawn != batch.Instances && (!scene.Lighting.HasValue || (batch.Passes & RenderPass.Overlay) != 0))
                Queue(batch.Instances, batch.InstanceRevision);
        }

        void QueueGeometry(in Batch batch, bool preload = false)
        {
            var mesh = batch.Mesh;
            QueueInstances(batch);
            // Detail comes when the camera needs it.
            if (preload && mesh.Stored != null && scene.Details != null) return;
            if (preload && CompactGeometry) RequirePrecision(mesh);
            QueueStore(mesh.VertexStore, mesh.VertexRevision);
            // A hint must never change the order of a visible batch.
            if (!preload || !_reorderable.ContainsKey(mesh.IndexStore) && !_keepOrder.Contains(mesh.IndexStore) && !_unsorted.Contains(mesh.IndexStore))
                NoteIndexOrder(mesh, batch.Passes, scene.Lighting.HasValue);
            if (!depthGeometry || (batch.Passes & RenderPass.Both) == 0) return;
            var depth = PositionIndices(mesh);
            if (depth == mesh.IndexStore || Uses(depth)) return;
            QueueStore(depth, 0);
            DepthIndexBytes += BytesOf(depth, FormOf(depth));
        }

        // Indices that go in vertex cache order name the vertices behind them.
        void QueueStore<T>(GeometryStore<T> store, ulong revision, int ordered = 0) where T : unmanaged
        {
            if (!FirstUse(store, out bool held, out var buffer)) return;
            held = held || Restore(store, revision, out buffer);
            if (ordered != 0 && !(held && buffer.Revision == revision) && store.Resident)
                switch (OrderNow((GeometryStore<uint>)(object)store, ordered))
                {
                    case null when held && buffer.Revision == 0:
                        // The order they came in was good, so the buffer has it already.
                        buffer = buffer with { Revision = revision, Used = _uploads };
                        _buffers[store] = buffer;
                        if (store.Compact && store.Dropped == null) _dropping.Add(store);
                        break;
                    case false:
                        // Draw them as they came until their order is ready, and keep what it is made from.
                        QueueUnordered(store, held, buffer);
                        return;
                }
            // Its data can go once this frame is submitted, uploaded now or earlier.
            if (store.Dropped != null && store.Resident) _dropping.Add(store);
            // What was uploaded stays when nothing is left to upload it from.
            if (!held && !store.Resident && store.Dropped is { CanReload: false }) held = BorrowPinned(store, out buffer);
            if (held && !store.Resident && store.Dropped is { CanReload: false })
            {
                GeometryBytes += buffer.Bytes;
                return;
            }
            var form = FormOf(store);
            int bytes = BytesOf(store, form);
            GeometryBytes += bytes;
            if (held && buffer.Revision == revision && buffer.Form == form && !(store.Computed && IsGPUBufferShared(buffer.Handle))) return;
            if (Borrow(store, buffer, bytes, revision, form)) return;
            _pending.Add((store, bytes, buffer, revision, form));
            // Its sorted indices must not stay behind at full size.
            if (store.Compact && store.Dropped == null) _dropping.Add(store);
            _direct = checked(_direct + bytes);
        }

        void QueueUnordered(GeometryStore store, bool held, in GeometryUpload buffer)
        {
            var form = FormOf((GeometryStore<uint>)store);
            int bytes = BytesOf(store, form);
            GeometryBytes += bytes;
            if (held && buffer.Revision == 0 && buffer.Form == form || Borrow(store, buffer, bytes, 0, form)) return;
            _pending.Add((store, bytes, buffer, 0, form));
            _direct = checked(_direct + bytes);
        }

        void Queue<T>(T[] data, ulong revision = 0) where T : unmanaged
        {
            if (!FirstUse(data, out bool held, out var buffer)) return;
            int bytes = MemoryMarshal.AsBytes(data.AsSpan()).Length;
            GeometryBytes += bytes;
            if (held && buffer.Revision == revision) return;
            if (!held && Restore(data, revision, out _)) return;
            if (Borrow(data, buffer, bytes, revision, default)) return;
            _pending.Add((data, bytes, buffer, revision, default));
            _direct = checked(_direct + bytes);
        }
    }

    // Note that this upload uses a buffer. False when it already did. Most draws repeat a buffer of the last frame, and
    // one lookup answers for those.
    private bool FirstUse(object key, out bool held, out GeometryUpload buffer)
    {
        ref var known = ref CollectionsMarshal.GetValueRefOrNullRef(_buffers, key);
        held = !Unsafe.IsNullRef(ref known);
        if (!held)
        {
            buffer = default;
            return _visible.Add(key);
        }
        buffer = known;
        if (known.Used == _uploads) return false;
        known.Used = _uploads;
        return true;
    }

    // Hold on to a buffer that no draw reads this frame, with the contents it has.
    private void KeepBuffer(object key)
    {
        ref var known = ref CollectionsMarshal.GetValueRefOrNullRef(_buffers, key);
        if (Unsafe.IsNullRef(ref known) || known.Used == _uploads) return;
        known.Used = _uploads;
        GeometryBytes += known.Bytes;
    }

    private bool Uses(object key) => _buffers.TryGetValue(key, out var buffer) ? buffer.Used == _uploads : _visible.Contains(key);

    private bool PatchInstances(nint pass, nint handle, Instance[] values, DynamicInstances owner, ulong baseline)
    {
        // Limit copy commands and include any gaps bridged by ChangesSince in the density check.
        Span<InstanceRange> ranges = stackalloc InstanceRange[values.Length < DynamicInstances.LargeCount ? 4 : 128];
        int count = owner.ChangesSince(baseline, ranges);
        int changed = 0;
        foreach (var range in ranges[..count]) changed += range.Count;
        if (changed >= values.Length / 2) return false;
        int stride = Unsafe.SizeOf<Instance>();
        foreach (var (start, length) in ranges[..count])
        {
            var data = MemoryMarshal.AsBytes(values.AsSpan(start, length));
            var region = new GPUBufferRegion { Buffer = handle, Offset = (uint)(start * stride), Size = (uint)data.Length };
            data.CopyTo(StageGPUBuffer(pass, region));
        }
        _direct -= (values.Length - changed) * stride;
        InstanceUploadCopies += count;
        InstanceUploadBytes += changed * stride;
        return true;
    }

    // Bring back a buffer that left the scene but is still on the GPU.
    private bool Restore(object key, ulong revision, out GeometryUpload buffer)
    {
        if (Unpin(key, out buffer)) _buffers.Add(key, buffer with { Used = _uploads });
        else
        {
            if (_idle.Count == 0 || !Reclaim(new(key), out var cached)) return false;
            buffer = cached.Buffer;
            if (buffer.Revision != revision)
            {
                // A dormant revision is not a previous pose for motion vectors.
                ReleaseGPUBuffer(_device, buffer.Handle);
                buffer = default;
                return false;
            }
            _buffers.Add(key, buffer with { Used = _uploads });
        }
        UploadCacheHits++;
        return true;
    }

    private static GPUBufferUsageFlags UsageOf(object source) => source switch
    {
        GeometryStore<uint> { Computed: false } => GPUBufferUsageFlags.Index,
        // Vertices may be the bind pose of a GPU skin, which the compute pass reads.
        GeometryStore<Vertex> or Instance[] or System.Numerics.Vector4[] => GPUBufferUsageFlags.Vertex | GPUBufferUsageFlags.Storage,
        ResidentBlock[] => GPUBufferUsageFlags.Storage,
        System.Numerics.Matrix4x4[] or GeometryStore<SkinWeights> or GeometryStore<uint> or float[] => GPUBufferUsageFlags.Storage,
        _ => GPUBufferUsageFlags.Vertex
    };

    // Bytes of one element when a buffer can share a larger one: it keeps its contents, and only draws read it.
    private static uint StrideOf(object source, ulong revision, GeometryForm form) => source switch
    {
        GeometryStore<uint> { Computed: false } => form.Short ? 2u : 4u,
        _ when revision != 0 => 0,
        GeometryStore<Vertex> { Computed: false } => (uint)GPUVertexSize(form.Layout),
        Instance[] => 80,
        System.Numerics.Vector4[] => 16,
        System.Numerics.Vector3[] => 12,
        System.Numerics.Vector2[] => 8,
        _ => 0
    };

    private nint CreateBuffer(object source, int bytes, ulong revision, GeometryForm form)
    {
        uint stride = StrideOf(source, revision, form);
        return Require(CreateGPUBuffer(_device, new GPUBufferCreateInfo
        {
            Size = (uint)bytes,
            Stride = stride,
            Usage = stride == 0 ? UsageOf(source) : source is GeometryStore<uint> ? GPUBufferUsageFlags.Index : GPUBufferUsageFlags.Vertex
        }));
    }

    private nint TakeBuffer(object source, int bytes, ulong revision, GeometryForm form)
    {
        if (StrideOf(source, revision, form) != 0) return CreateBuffer(source, bytes, revision, form);
        for (int i = 0; i < _retired.Count; i++)
        {
            var (old, buffer) = _retired[i];
            if (buffer.Bytes != bytes || UsageOf(old) != UsageOf(source)) continue;
            _retired[i] = _retired[^1];
            _retired.RemoveAt(_retired.Count - 1);
            return buffer.Handle;
        }
        return CreateBuffer(source, bytes, revision, form);
    }

    private void ReleaseRetired()
    {
        foreach (var (_, buffer) in _retired) ReleaseGPUBuffer(_device, buffer.Handle);
        _retired.Clear();
    }

    // What is not a whole buffer or image goes through one transfer buffer: the atlas, the environment, patches and pieces of areas.
    private unsafe void Stage(ReadOnlySpan<byte> pixels, ReadOnlySpan<byte> environment, int size)
    {
        if (_capacity < size)
        {
            nint larger = Transfer(size, GPUTransferBufferUsage.Upload);
            if (_staging != 0) ReleaseGPUTransferBuffer(_device, _staging);
            (_staging, _capacity) = (larger, size);
        }
        var mapped = Require(MapGPUTransferBuffer(_device, _staging, true));
        try
        {
            var destination = new Span<byte>((void*)mapped, size);
            environment.CopyTo(destination);
            pixels.CopyTo(destination[environment.Length..]);
            StagePatches(destination);
            StageSlices(destination);
        }
        finally { UnmapGPUTransferBuffer(_device, _staging); }
    }

    private static ReadOnlySpan<byte> BytesOf(object source) => source switch
    {
        System.Numerics.Vector2[] uv => MemoryMarshal.AsBytes(uv.AsSpan()),
        System.Numerics.Vector3[] places => MemoryMarshal.AsBytes(places.AsSpan()),
        System.Numerics.Vector4[] data => MemoryMarshal.AsBytes(data.AsSpan()),
        Instance[] i => MemoryMarshal.AsBytes(i.AsSpan()),
        ResidentBlock[] blocks => MemoryMarshal.AsBytes(blocks.AsSpan()),
        System.Numerics.Matrix4x4[] palette => MemoryMarshal.AsBytes(palette.AsSpan()),
        float[] amounts => MemoryMarshal.AsBytes(amounts.AsSpan()),
        byte[] bytes => bytes,
        _ => throw new InvalidOperationException("Unsupported vertex data.")
    };

    private void ReleaseEnvironment()
    {
        if (_environment != 0) ReleaseGPUTexture(_device, _environment);
        if (_environmentSampler != 0) ReleaseGPUSampler(_device, _environmentSampler);
        _environment = _environmentSampler = 0;
        _environmentMap = null;
    }

    // After a failed frame, uploads of earlier frames that nothing can repeat stay. Closing the host releases everything.
    private void ReleaseUploads(bool closing = false)
    {
        TrimUploads(0);
        _preload = null;
        ReleaseMaterialImages();
        ReleaseUi(pipeline: false);
        ReleaseEnvironment();
        ReleaseRetired();
        ReleaseSkins(pipeline: false);
        ReleaseLiveLight(pipelines: false);
        ReleaseLiveReflections(pipelines: false);
        ReleaseSplats(pipelines: false);
        ResetAreas(closing);
        foreach (var (key, buffer) in _buffers)
            if (closing || !Pin(key, buffer)) ReleaseGPUBuffer(_device, buffer.Handle);
        if (closing) ReleasePinned();
        _dropping.Clear();
        _droppingImages.Clear();
        _buffers.Clear();
        _visible.Clear();
        _pending.Clear();
        _texture = null;
        GeometryBytes = DepthIndexBytes = 0;
        ReleaseStaging();
        if (_atlas != 0) ReleaseGPUTexture(_device, _atlas);
        _atlas = 0;
    }

    private void ReleaseStaging()
    {
        if (_staging != 0) ReleaseGPUTransferBuffer(_device, _staging);
        _staging = 0;
        _capacity = 0;
    }

    // Lit 3D meshes upload their triangles in vertex cache order. Order still decides which of two
    // triangles at equal depth wins, and blending, overlays and unlit scenes such as 2D sprites rely on it,
    // so any batch that draws the same indices in another pass keeps the game's order for all of them.
    private void NoteIndexOrder(Mesh mesh, RenderPass passes, bool lit)
    {
        if (Reorders(mesh, passes, lit))
        {
            if (WorthSorting(mesh)) _reorderable.TryAdd(mesh.IndexStore, mesh.VertexCount);
            else _unsorted.Add(mesh.IndexStore);
        }
        else _keepOrder.Add(mesh.IndexStore);
    }

    // A mesh that changes in place often comes with new indices as well, such as a path that grows. Sorting those would
    // cost the frame more than the draw saves.
    internal static bool WorthSorting(Mesh mesh) =>
        mesh.VertexRevision == 0 || mesh.IndexStore.Lasting || CacheOrdered.TryGetValue(mesh.IndexStore, out _);

    private static bool Reorders(Mesh mesh, RenderPass passes, bool lit) =>
        lit && (passes & ~RenderPass.Both) == 0 && mesh.IndexCount >= ReorderTriangles * 3;

    static GpuHost() => ResidentGroups.PrepareUpload = static mesh =>
    {
        // Stored detail comes with its own load.
        if (mesh.Stored != null) return;
        // Workers that prepare a replacement do this work before the upload asks for it.
        if (mesh.IndexCount >= ReorderTriangles * 3) CacheOrder(mesh.IndexStore, mesh.VertexCount);
        if (_depthIndicesUsed) PositionIndices(mesh);
        if (!_compactUsed || mesh.VertexRevision != 0) return;
        CompactVertices.LayoutsOf(mesh.VertexStore);
        CompactVertices.FitsShort(mesh.IndexStore);
    };

    private static uint[] CacheOrder(GeometryStore<uint> indices, int vertices) =>
        CacheOrdered.GetValue(indices, source => VertexCacheOrder.Of(((GeometryStore<uint>)source).Load(), vertices));

    private uint[]? UploadOrder(GeometryStore store) =>
        store is GeometryStore<uint> indices && !_keepOrder.Contains(indices) && _reorderable.TryGetValue(indices, out int vertices)
            ? CacheOrder(indices, vertices) : null;

    // Geometry whose dropped arrays or sorted indices can go once this frame's commands are on their way.
    private readonly List<GeometryStore> _dropping = [];

    private void EndUploads()
    {
        foreach (var store in _dropping)
        {
            store.Release();
            CacheOrdered.Remove(store);
        }
        _dropping.Clear();
        foreach (var image in _droppingImages) image.Release();
        _droppingImages.Clear();
        _packed.Clear();
        foreach (var area in _areas) area.Submitted();
    }

    // Buffers of meshes that are out of the scene and have no other copy. They go with their mesh.
    private sealed class PinnedUpload { public GeometryUpload Buffer; }
    private readonly System.Runtime.CompilerServices.ConditionalWeakTable<object, PinnedUpload> _pinned = new();
    private readonly List<(WeakReference<object> Store, PinnedUpload Upload)> _pins = [];
    private int _pinCollections;

    /// <summary>GPU bytes held for meshes that are out of the scene and gave up their CPU copy without a reload function.</summary>
    public long PinnedBytes { get; private set; }

    private bool Pin(object key, in GeometryUpload buffer)
    {
        if (key is not GeometryStore { Resident: false, Dropped.CanReload: false }) return false;
        var pinned = new PinnedUpload { Buffer = buffer };
        _pinned.Add(key, pinned);
        _pins.Add((new(key), pinned));
        PinnedBytes += buffer.Bytes;
        return true;
    }

    private bool Unpin(object key, out GeometryUpload buffer)
    {
        buffer = default;
        if (_pins.Count == 0 || !_pinned.TryGetValue(key, out var pinned)) return false;
        buffer = pinned.Buffer;
        // The sweep drops its entry.
        pinned.Buffer = default;
        _pinned.Remove(key);
        PinnedBytes -= buffer.Bytes;
        return true;
    }

    // A mesh can only have gone when a collection ran.
    private void SweepPinned()
    {
        int collections = Collections;
        if (_pins.Count == 0 || collections == _pinCollections) return;
        _pinCollections = collections;
        _pins.RemoveAll(pin =>
        {
            if (pin.Upload.Buffer.Handle == 0) return true;
            if (pin.Store.TryGetTarget(out _)) return false;
            PinnedBytes -= pin.Upload.Buffer.Bytes;
            ReleaseGPUBuffer(_device, pin.Upload.Buffer.Handle);
            return true;
        });
    }

    private void ReleasePinned()
    {
        foreach (var (_, upload) in _pins)
            if (upload.Buffer.Handle != 0) ReleaseGPUBuffer(_device, upload.Buffer.Handle);
        _pins.Clear();
        _pinned.Clear();
        PinnedBytes = 0;
    }
}
