using System.Runtime.InteropServices;
using Mantis.Rendering;
using Vertex = Mantis.Rendering.Vertex;
using static Mantis.Gpu.Api;

namespace Mantis.Graphics;

public partial class GpuHost
{
    private readonly Dictionary<Array, GeometryUpload> _buffers = [];
    private readonly HashSet<Array> _visible = [];
    private readonly List<(Array Source, int Offset, int Size, nint Existing, ulong Revision)> _pending = [];
    private readonly List<(Array Source, nint Buffer)> _retired = [];
    // Index arrays this frame may upload in vertex cache order, with their vertex counts, and those that must keep theirs.
    private readonly Dictionary<uint[], int> _reorderable = new(ReferenceEqualityComparer.Instance);
    private readonly HashSet<uint[]> _keepOrder = new(ReferenceEqualityComparer.Instance);
    private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<uint[], uint[]> CacheOrdered = new();
    // Meshes below this size gain nothing measurable from reordering.
    private const int ReorderTriangles = 64;
    private nint _atlas, _staging;
    private int _capacity;
    private Atlas? _texture;
    private ulong _textureRevision;
    private EnvironmentAtlas? _environmentMap;
    private nint _environment, _environmentSampler;
    private BakedLight? _bakedLight;

    /// <summary>Size of the uploaded RGBA16F environment, excluding driver padding.</summary>
    public long EnvironmentBytes => (_environmentMap?.Pixels.LongLength ?? 0) * sizeof(ushort);

    /// <summary>Unique vertex, index and instance buffers held by the most recently drawn scene.</summary>
    public int GeometryBuffers => _buffers.Count;
    /// <summary>Requested GPU storage for those buffers. Excludes driver overhead and in-flight copies.</summary>
    public long GeometryBytes { get; private set; }
    /// <summary>Capacity of the reusable upload transfer buffer, in bytes.</summary>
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

        UploadCacheHits = 0;
        TrimUploads(UploadCacheLimit);
        _visible.Clear();
        _pending.Clear();
        _neededImages.Clear();
        _neededSamplers.Clear();
        _newImages.Clear();
        _neededVolumes.Clear();
        _newVolumes.Clear();
        _zeroNeeded = 0;
        _impostors = false;
        _globals = scene.Lighting.HasValue ? scene.Globals : null;
        KeepGlobals(_globals);
        _changedThisFrame.Clear();
        _reorderable.Clear();
        _keepOrder.Clear();
        _uiNeeded.Clear();
        _patches.Clear();
        EndSkinFrame();
        BeginResidentFrame();
        GeometryBytes = DepthIndexBytes = 0;
        bool depthGeometry = ReuseDepthVertices && scene.Lighting.HasValue &&
            (plan.Has(FrameStage.Depth) || plan.Has(FrameStage.Shadow) || _motionActive || scene.LocalLights.Length > 0);
        foreach (var batch in scene.Batches)
        {
            var (mesh, instances) = batch;
            if (instances.Length == 0 || mesh.Indices.Length == 0)
                continue;
            QueueGeometry(batch);
            if (batch.Resident is { } page && GpuDriven && CullInstances)
            {
                int start = _residentFrame.Count;
                PrepareResidents(scene, batch, page);
                if (start != _residentFrame.Count) Queue(page.Blocks);
                for (int i = start; i < _residentFrame.Count; i++)
                {
                    var target = _residentFrame[i];
                    Queue(target.Camera, target.Revision);
                    if (target.Data is { } attributes)
                        Queue(attributes, attributes == batch.Data ? InstanceData.RevisionOf(attributes) : 0);
                }
            }
            if (mesh.Skin is { } skin)
            {
                // The bind vertices above are the input. The palette is all that changes per pose.
                Queue(skin.Weights);
                Queue(skin.Palette, skin.Revision);
                QueueSkin(skin);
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
                Queue(mesh.Uv1!);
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
            if (mesh.Ui is { } ui && (batch.Passes & RenderPass.Overlay) != 0) _uiNeeded.Add(ui);
        }
        // Allocate scratch for active lights first. A page still in the
        // scene may re-enter its cascade. Keep its bindings and their inputs together,
        // without issuing a dispatch, a draw or a counter read for the dormant view.
        foreach (var (key, target) in _residentTargets)
        {
            if (target.Active) continue;
            if (target.View != MainView && _shadowPages.Contains(key.Page) &&
                ShadowScratchBytes + target.Bytes <= ShadowScratchLimit)
            {
                Queue(key.Page.Blocks);
                Queue(target.Camera, target.Revision);
                ShadowScratchBytes += target.Bytes;
                ResidentScratchBytes += target.Bytes;
                continue;
            }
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

        void QueueUpcoming(in Batch batch)
        {
            var (mesh, instances) = batch;
            if (instances.Length == 0 || mesh.Indices.Length == 0 || mesh.Ui != null ||
                mesh.Skin != null || mesh.VertexRevision != 0 || batch.InstanceRevision != 0) return;
            QueueGeometry(batch, preload: true);
            if (batch.Resident is { } page) Queue(page.Blocks);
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
        foreach (var indices in _keepOrder) Queue(indices);
        foreach (var indices in _reorderable.Keys) Queue(indices, 1);
        EvictSurfaces();
        if (!changed && atlas.Revision != _textureRevision)
            PatchChanges(ref size, _atlas, atlas.Pixels, atlas.Width, atlas.Height, 4, atlas.Changes, _textureRevision);
        PrepareImages(ref size);
        PrepareVolumes(ref size);
        PrepareUi(ref size);
        // Offer replaced geometry to this frame's uploads. Keep the search bounded
        // even when a scene change retires thousands of unrelated chunks at once.
        foreach (var (array, buffer) in _buffers)
        {
            if (_visible.Contains(array)) continue;
            _buffers.Remove(array);
            if (UploadCacheLimit > 0 && (array is uint[] || buffer.Revision == 0 && array is
                Vertex[] or Instance[] or System.Numerics.Vector2[] or System.Numerics.Vector3[] or System.Numerics.Vector4[] or ResidentBlock[]) &&
                Retain(new(new(array), buffer, default))) continue;
            if (_pending.Count != 0 && _retired.Count < 64) _retired.Add((array, buffer.Handle));
            else ReleaseGPUBuffer(_device, buffer.Handle);
        }
        TrimUploads(UploadCacheLimit);
        EndPreviousBuffers();
        // A one-off chunk load must not pin peak transfer storage for the rest of a session.
        // Keep small buffers warm and use hysteresis for ordinary frame-to-frame variation.
        if (_capacity > 4 * 1024 * 1024 && _capacity > 2L * size)
            ReleaseStaging();
        if (size == 0) return;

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

        Stage(changed ? atlas.Pixels : [], uploadMap ? MemoryMarshal.AsBytes(map!.Pixels.AsSpan()) : [], size);
        var pass = Require(BeginGPUCopyPass(commands));
        try
        {
            if (uploadMap)
                UploadToGPUTexture(pass, new GPUTextureTransferInfo { TransferBuffer = _staging },
                    Region(_environment, map!.Width, map.Height), false);
            if (changed)
                UploadToGPUTexture(pass, new GPUTextureTransferInfo { TransferBuffer = _staging, Offset = (uint)mapBytes },
                    Region(_atlas, atlas.Width, atlas.Height), false);
            foreach (var (source, offset, bytes, existing, revision) in _pending)
            {
                var handle = existing != 0 ? existing : TakeBuffer(source, bytes);
                _buffers[source] = new(handle, revision, bytes);
                KeepPrevious(pass, source, existing, bytes);
                // Every replacement covers the entire buffer. Cycle its backing
                // storage when an earlier frame still has this handle in flight.
                UploadToGPUBuffer(pass, new GPUTransferBufferLocation { TransferBuffer = _staging, Offset = (uint)offset },
                    new GPUBufferRegion { Buffer = handle, Size = (uint)bytes }, true);
            }
            UploadPatches(pass);
            foreach (var (key, offset) in _newImages)
            {
                var texture = _images[key];
                if (texture.Chain is not { } chain)
                {
                    UploadToGPUTexture(pass, new GPUTextureTransferInfo { TransferBuffer = _staging, Offset = (uint)offset },
                        Region(texture.Handle, key.Image.Width, key.Image.Height), false);
                    continue;
                }
                for (int level = 0; level < chain.Levels; level++)
                {
                    var region = Region(texture.Handle, Math.Max(1, chain.Width >> level), Math.Max(1, chain.Height >> level));
                    region.MipLevel = (uint)level;
                    UploadToGPUTexture(pass, new GPUTextureTransferInfo
                    {
                        TransferBuffer = _staging, Offset = (uint)(offset + chain.Offset(level))
                    }, region, false);
                }
            }
            foreach (var (volume, offset) in _newVolumes)
                UploadToGPUTexture(pass, new GPUTextureTransferInfo { TransferBuffer = _staging, Offset = (uint)offset },
                    new GPUTextureRegion { Texture = _volumes[volume], W = (uint)volume.Width, H = (uint)volume.Height,
                        D = (uint)volume.Depth }, false);
            _environmentMap = map;
            _texture = atlas;
            _textureRevision = atlas.Revision;
            UploadedBytes = size;
        }
        finally
        {
            EndGPUCopyPass(pass);
            ReleaseRetired();
        }

        // Prepared images already carry their filtered levels. Only runtime pixels need generated mips.
        foreach (var (key, _) in _newImages)
            if (_images[key] is { Chain: null, Levels: > 1 } generated) GenerateMipmapsForGPUTexture(commands, generated.Handle);
        PatchMips(commands);

        void QueueGeometry(in Batch batch, bool preload = false)
        {
            var (mesh, instances) = batch;
            Queue(mesh.Vertices, mesh.VertexRevision);
            Queue(instances, batch.InstanceRevision);
            // A hint must never change the order of a visible batch.
            if (!preload || !_reorderable.ContainsKey(mesh.Indices) && !_keepOrder.Contains(mesh.Indices))
                NoteIndexOrder(mesh, batch.Passes, scene.Lighting.HasValue);
            if (!depthGeometry || (batch.Passes & RenderPass.Both) == 0) return;
            var depth = PositionIndices(mesh);
            if (depth == mesh.Indices || _visible.Contains(depth)) return;
            Queue(depth);
            DepthIndexBytes += depth.LongLength * sizeof(uint);
        }

        void Queue<T>(T[] data, ulong revision = 0) where T : unmanaged
        {
            if (!_visible.Add(data)) return;
            int bytes = MemoryMarshal.AsBytes(data.AsSpan()).Length;
            GeometryBytes += bytes;
            if (_buffers.TryGetValue(data, out var buffer) && buffer.Revision == revision) return;
            if (buffer.Handle == 0 && _idle.Count != 0 && Reclaim(new(data), out var cached))
            {
                if (cached.Buffer.Revision == revision)
                {
                    _buffers.Add(data, cached.Buffer);
                    UploadCacheHits++;
                    return;
                }
                // A dormant revision is not a previous pose for motion vectors.
                ReleaseGPUBuffer(_device, cached.Buffer.Handle);
            }
            _pending.Add((data, size, bytes, buffer.Handle, revision));
            size = checked(size + bytes);
        }
    }

    private nint TakeBuffer(Array source, int bytes)
    {
        for (int i = 0; i < _retired.Count; i++)
        {
            var (old, handle) = _retired[i];
            if (old.Length != source.Length || old.GetType() != source.GetType()) continue;
            _retired[i] = _retired[^1];
            _retired.RemoveAt(_retired.Count - 1);
            return handle;
        }
        return Require(CreateGPUBuffer(_device, new GPUBufferCreateInfo
        {
            Size = (uint)bytes,
            Usage = source switch
            {
                uint[] => GPUBufferUsageFlags.Index,
                // Vertices may be the bind pose of a GPU skin, which the compute pass reads.
                Vertex[] or Instance[] or System.Numerics.Vector4[] => GPUBufferUsageFlags.Vertex | GPUBufferUsageFlags.Storage,
                ResidentBlock[] => GPUBufferUsageFlags.Storage,
                System.Numerics.Matrix4x4[] or SkinWeights[] => GPUBufferUsageFlags.Storage,
                _ => GPUBufferUsageFlags.Vertex
            }
        }));
    }

    private void ReleaseRetired()
    {
        foreach (var (_, handle) in _retired) ReleaseGPUBuffer(_device, handle);
        _retired.Clear();
    }

    // One mapped staging buffer per frame, cycled by SDL while earlier copies are in flight.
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
            foreach (var (key, offset) in _newImages)
                (_images[key].Chain?.Data ?? key.Image.Pixels).AsSpan().CopyTo(destination[offset..]);
            foreach (var (volume, offset) in _newVolumes)
                volume.Pixels.AsSpan().CopyTo(destination[offset..]);
            environment.CopyTo(destination);
            pixels.CopyTo(destination[environment.Length..]);
            StagePatches(destination);
            foreach (var (array, offset, length, _, _) in _pending)
            {
                ReadOnlySpan<byte> source = array switch
                {
                    System.Numerics.Vector2[] uv => MemoryMarshal.AsBytes(uv.AsSpan()),
                    System.Numerics.Vector3[] places => MemoryMarshal.AsBytes(places.AsSpan()),
                    System.Numerics.Vector4[] data => MemoryMarshal.AsBytes(data.AsSpan()),
                    Vertex[] v => MemoryMarshal.AsBytes(v.AsSpan()),
                    Instance[] i => MemoryMarshal.AsBytes(i.AsSpan()),
                    ResidentBlock[] blocks => MemoryMarshal.AsBytes(blocks.AsSpan()),
                    uint[] indices => MemoryMarshal.AsBytes(UploadOrder(indices).AsSpan()),
                    System.Numerics.Matrix4x4[] palette => MemoryMarshal.AsBytes(palette.AsSpan()),
                    SkinWeights[] weights => MemoryMarshal.AsBytes(weights.AsSpan()),
                    _ => throw new InvalidOperationException("Unsupported vertex data.")
                };
                source.CopyTo(destination.Slice(offset, length));
            }
        }
        finally { UnmapGPUTransferBuffer(_device, _staging); }
    }

    private void ReleaseEnvironment()
    {
        if (_environment != 0) ReleaseGPUTexture(_device, _environment);
        if (_environmentSampler != 0) ReleaseGPUSampler(_device, _environmentSampler);
        _environment = _environmentSampler = 0;
        _environmentMap = null;
    }

    private void ReleaseUploads()
    {
        TrimUploads(0);
        _preload = null;
        ReleaseMaterialImages();
        ReleaseUi(pipeline: false);
        ReleaseEnvironment();
        ReleaseRetired();
        ReleaseSkins(pipeline: false);
        foreach (var buffer in _buffers.Values) ReleaseGPUBuffer(_device, buffer.Handle);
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
        var indices = mesh.Indices;
        if (lit && (passes & ~RenderPass.Both) == 0 && indices.Length >= ReorderTriangles * 3)
            _reorderable.TryAdd(indices, mesh.Vertices.Length);
        else
            _keepOrder.Add(indices);
    }

    static GpuHost() => ResidentGroups.PrepareUpload = static mesh =>
    {
        // Workers that prepare a replacement do this work before the upload asks for it.
        if (mesh.Indices.Length >= ReorderTriangles * 3) CacheOrder(mesh.Indices, mesh.Vertices.Length);
        if (_depthIndicesUsed) PositionIndices(mesh);
    };

    private static uint[] CacheOrder(uint[] indices, int vertices) =>
        CacheOrdered.GetValue(indices, source => VertexCacheOrder.Of(source, vertices));

    private uint[] UploadOrder(uint[] indices) =>
        !_keepOrder.Contains(indices) && _reorderable.TryGetValue(indices, out int vertices)
            ? CacheOrder(indices, vertices)
            : indices;
}
