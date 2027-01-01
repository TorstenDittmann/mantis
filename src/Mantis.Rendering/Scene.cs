using System.Numerics;
using Mantis.Core;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace Mantis.Rendering;

/// <summary>XYZ, normal (zero for unlit), linear RGBA tint, texture coordinates (origin top left).</summary>
[StructLayout(LayoutKind.Sequential)]
public readonly record struct Vertex(Vector3 Position, Vector3 Normal, Vector4 Color, Vector2 UV);

[StructLayout(LayoutKind.Sequential)]
public readonly record struct Instance(Matrix4x4 Model, Vector4 Color);

/// <summary>
/// Where a mesh came from, for inspection. Asset is the manifest ID. Part names a glTF mesh and
/// Material its material slot, when the source has them.
/// </summary>
public sealed record MeshSource(string Asset, string? Part = null, string? Material = null);

/// <summary>Reusable geometry with immutable indices and optional in-place vertex updates.</summary>
public sealed class Mesh
{
    // A surface variant can wrap the same arrays. Revisions and dropped copies follow the
    // array, and its weak key lets the last mesh release its storage normally.
    private readonly GeometryStore<Vertex> _vertices;
    private readonly GeometryStore<uint>? _indices;
    // Projection marks this mesh only. Variants over the same arrays still sort like ordinary meshes.
    internal bool ProjectedDecal { get; init; }

    public Mesh(Vertex[] vertices, uint[] indices)
    {
        _vertices = GeometryStore<Vertex>.Of(vertices);
        _indices = indices == null ? null : GeometryStore<uint>.Of(indices);
    }

    /// <summary>A mesh over the data of another one, whether or not that is still in memory.</summary>
    internal Mesh(GeometryStore<Vertex> vertices, GeometryStore<uint> indices) => (_vertices, _indices) = (vertices, indices);

    /// <summary>A mesh whose data stays in storage until something needs it. It cannot change in place.</summary>
    public Mesh(StoredGeometry stored)
    {
        ArgumentNullException.ThrowIfNull(stored);
        (Stored, _vertices, _indices) = (stored, stored.Vertices, stored.Indices);
        if (stored.Name is { Length: > 0 } name) Describe(new(name));
    }

    // Provenance follows the buffers, so a material variant or a recolored copy of an asset's
    // vertices still reports its source. Keys are weak and never keep geometry alive.
    private static readonly ConditionalWeakTable<object, MeshSource> Sources = new();

    private readonly PbrMaterial? _material;

    public Surface Surface { get; init; }
    /// <summary>
    /// Optional physically based material for lit world geometry. Use with Surface.Standard.
    /// With Shading set, this reports the shader material's factors.
    /// </summary>
    public PbrMaterial? Material { get => Shading?.Factors ?? _material; init => _material = value; }

    internal bool HasMaterial => _material.HasValue || Shading != null;

    // Factors and the choice of separate maps are immutable. Packed regions also depend on
    // both atlas dimensions. Publish them together because workers can share this mesh.
    // Zero means unchecked, -1 means no atlas region. Valid packed regions need positive sizes.
    private long _checkedSize;
    internal void ValidateFactors(Atlas atlas)
    {
        long previous = Volatile.Read(ref _checkedSize);
        if (previous == -1) return;
        long size = ((long)atlas.Width << 32) | (uint)atlas.Height;
        if (previous != 0 && previous == size) return;
        var material = Material!.Value;
        material.Validate(atlas, Maps != null);
        Volatile.Write(ref _checkedSize, material.Region.HasValue ? size : -1);
    }

    /// <summary>
    /// Optional project surface shader instance. It replaces Material for lighting. Wrap the same
    /// vertex and index arrays in several meshes to draw different instances without copying geometry.
    /// With Maps set, the function starts from the sampled maps.
    /// </summary>
    public ShaderMaterial? Shading { get; init; }
    /// <summary>
    /// Draw with the screen interface program, which reads each instance as a glyph, image or rounded
    /// panel and samples this texture with linear filtering. Overlay batches only. Hud builds these.
    /// </summary>
    public UiTexture? Ui { get; init; }
    /// <summary>Optional independent samplers for a lit material. Requires Uv1, even when all maps use UV0.</summary>
    public SurfaceMaps? Maps { get; init; }
    /// <summary>
    /// Immutable secondary coordinates, indexed like Vertices. Share the array across draws. It can be longer than the
    /// vertices, so meshes whose maps all use UV0 can share one array of zeros.
    /// </summary>
    public Vector2[]? Uv1 { get; init; }
    /// <summary>
    /// Set on the meshes of a pose in <see cref="SkinningMode.Gpu"/>. Vertices then hold the shared bind
    /// pose, and hosts draw the vertices they deform with this skin instead.
    /// </summary>
    public GpuSkin? Skin { get; init; }
    /// <summary>Where this mesh's data comes from, or null for one that was made from arrays.</summary>
    public StoredGeometry? Stored { get; }
    /// <summary>
    /// What to draw at the same places while <see cref="Scene.Details"/> loads this mesh or has no memory for it,
    /// usually the next coarser level. It can be stored too and have a standby of its own. Null draws nothing meanwhile.
    /// Only for meshes made from a <see cref="StoredGeometry"/>. Give it a similar box and the same kind of material.
    /// </summary>
    public Mesh? Standby
    {
        get;
        init
        {
            if (value != null && Stored == null) throw new ArgumentException("Only a mesh made from StoredGeometry can have a standby.");
            if (value is { Skin: not null } or { Ui: not null }) throw new ArgumentException("A standby must be a static world mesh.");
            field = value;
        }
    }
    /// <summary>The views that this card shows, or null for an ordinary mesh. See <see cref="Rendering.Impostor"/>.</summary>
    public Impostor? Impostor { get; internal init; }
    /// <summary>
    /// This mesh with the triangles of another one over the same vertices, such as a coarser level of it. Surface, material,
    /// maps and skin stay, and the vertices are shared in memory and on the GPU. It works after <see cref="DropCpuCopy"/> too.
    /// </summary>
    /// <param name="shape">A mesh that wraps the same vertex array.</param>
    public Mesh WithTriangles(Mesh shape)
    {
        ArgumentNullException.ThrowIfNull(shape);
        if (Stored != null || !ReferenceEquals(shape._vertices, _vertices)) throw new ArgumentException("Only a mesh over the same vertex array can lend its triangles.", nameof(shape));
        return new(_vertices, shape.IndexStore) { Surface = Surface, Material = _material, Shading = Shading, Ui = Ui, Maps = Maps, Uv1 = Uv1, Skin = Skin };
    }
    /// <summary>
    /// This mesh with another surface shader instance, such as one whose values change with every picture. The geometry is
    /// shared in memory and on the GPU. It works after <see cref="DropCpuCopy"/> too.
    /// </summary>
    public Mesh WithShading(ShaderMaterial shading) => Stored != null ? throw new InvalidOperationException("A stored mesh keeps its material.")
        : new(_vertices, _indices!) { Surface = Surface, Material = _material, Shading = shading, Ui = Ui, Maps = Maps, Uv1 = Uv1, Skin = Skin };
    /// <summary>
    /// Decode sRGB vertex colors to linear light on a copy of a static mesh. Alpha, geometry and texture coordinates
    /// stay the same. Call once when putting a flattened GLB from Assets.Mesh under PBR lighting. Meshes from a glTF
    /// scene already have linear colors and should skip this step.
    /// </summary>
    /// <param name="material">Optional PBR material for the copy. By default it keeps the original bindings.</param>
    public Mesh WithLinearVertexColors(PbrMaterial? material = null)
    {
        if (Stored != null || Skin != null || Ui != null || Impostor != null)
            throw new InvalidOperationException("Expected a static world mesh in memory.");
        if (material != null && (Shading != null || Surface != Surface.Standard))
            throw new InvalidOperationException("A PBR material needs a standard surface without a custom shader.");

        var source = Vertices;
        var linear = new Vertex[source.Length];
        for (int i = 0; i < source.Length; i++)
        {
            var c = source[i].Color;
            linear[i] = source[i] with { Color = new(Decode(c.X), Decode(c.Y), Decode(c.Z), c.W) };
        }
        var result = new Mesh(GeometryStore<Vertex>.Of(linear), IndexStore)
        {
            Surface = Surface, Material = material ?? _material, Shading = Shading, Maps = Maps, Uv1 = Uv1
        };
        if (Source is { } origin) result.Describe(origin);
        return result;

        static float Decode(float x) => x <= .04045f ? x / 12.92f : MathF.Pow((x + .055f) / 1.055f, 2.4f);
    }

    /// <summary>
    /// This mesh over the arrays of another one that holds the same vertices and triangles, such as a wall that was built a second
    /// time. Hosts know geometry by its arrays, so what they did for the other one is not done again: nothing is ordered or sent
    /// once more. Surface, material, maps and skin stay. It works after <see cref="DropCpuCopy"/> of the other one too.
    /// </summary>
    /// <param name="same">A mesh with equal data. Only the sizes are checked.</param>
    public Mesh WithGeometry(Mesh same)
    {
        ArgumentNullException.ThrowIfNull(same);
        if (Stored != null || same.Stored != null || same.VertexCount != VertexCount || same.IndexCount != IndexCount) throw new ArgumentException("Only a mesh with the same vertices and triangles can take the place of this one.", nameof(same));
        return new(same._vertices, same.IndexStore) { Surface = Surface, Material = _material, Shading = Shading, Ui = Ui, Maps = Maps, Uv1 = Uv1, Skin = Skin };
    }
    /// <summary>
    /// Do now what a host would do when it first draws this mesh in a lit scene, such as ordering the triangles for the graphics
    /// card. Call it on the worker that made the mesh, and the picture that shows it does not have to wait for that. It does
    /// nothing without a host.
    /// </summary>
    /// <returns>This mesh.</returns>
    public Mesh Prepare()
    {
        ResidentGroups.PrepareUpload?.Invoke(this);
        return this;
    }
    /// <summary>The same object for all meshes that wrap the same vertex array, also when the array is gone.</summary>
    public object VertexIdentity => _vertices;
    /// <summary>The same object for all meshes that wrap the same index array, also when the array is gone. Null without indices.</summary>
    public object? IndexIdentity => _indices;
    /// <summary>The vertices. After <see cref="DropCpuCopy"/> this reloads them or throws.</summary>
    public Vertex[] Vertices => _vertices.Dropped == null ? _vertices.Load() : Read("Something needs").Vertices;
    /// <summary>The indices, three per triangle. After <see cref="DropCpuCopy"/> this reloads them or throws.</summary>
    public uint[] Indices => _indices == null ? null! : _indices.Dropped == null ? _indices.Load() : ReadIndices("Something needs");

    /// <summary>Number of vertices, also without a CPU copy.</summary>
    public int VertexCount => _vertices.Length;
    /// <summary>Number of indices, also without a CPU copy.</summary>
    public int IndexCount => _indices?.Length ?? 0;
    /// <summary>Whether <see cref="DropCpuCopy"/> gave up this mesh's vertices or indices.</summary>
    public bool CpuCopyDropped => _vertices.Dropped != null || _indices?.Dropped != null;

    /// <summary>Whether Vertices and Indices return data.</summary>
    internal bool CpuCopyReadable => _vertices.Dropped is null or { Reload: not null } && _indices?.Dropped is null or { Reload: not null };

    internal GeometryStore<Vertex> VertexStore => _vertices;
    /// <summary>Say that these indices outlast many changes of the vertices. See <see cref="GeometryStore.Lasting"/>.</summary>
    internal Mesh KeepsIndices()
    {
        IndexStore.Lasting = true;
        return this;
    }
    internal GeometryStore<uint> IndexStore => _indices ?? throw new InvalidOperationException("The mesh has no indices.");

    /// <summary>
    /// Keep the vertex and index arrays compressed, without loss, at about a third of their size. Everything that reads
    /// them keeps working: <see cref="Vertices"/> and <see cref="Indices"/> expand the arrays when they are read, which
    /// takes a few milliseconds per megabyte, and let go of them again a few seconds later. The memory is only freed
    /// when the game holds no reference to the arrays either. Browser builds have no background thread and keep the
    /// arrays as they are.
    /// </summary>
    /// <param name="now">
    /// Compress before the call returns, on the calling thread. Use it on the worker that builds the mesh, so that a
    /// large map never holds all of its arrays at once. A renderer that draws the mesh soon after has to expand it.
    /// By default background threads compress the arrays a few seconds after the call.
    /// </param>
    public void CompressCpuCopy(bool now = false)
    {
        if (Skin != null) throw new InvalidOperationException("A skinned mesh needs its CPU copy.");
        if (VertexRevision != 0) throw new InvalidOperationException("A mesh whose vertices change in place needs its CPU copy.");
        var store = IndexStore;
        if (CpuCopyDropped) return;
        bool marked = _vertices.Compact && store.Compact;
        if (marked && !now) return;
        _vertices.Compact = store.Compact = true;
        if (!now)
        {
            GeometryCompression.Later(_vertices);
            GeometryCompression.Later(store);
            return;
        }
        // Whatever places the mesh next asks for its bounds, which would expand the arrays again.
        InstanceBlocks.LocalBounds(this);
        _vertices.Compress();
        store.Compress();
    }

    /// <summary>
    /// Give up the vertex and index arrays, which are usually most of a static mesh's memory. The renderer lets go of
    /// them once they are on the GPU. Until then, meshes that nothing draws yet wait compressed. Drawing, culling and
    /// shadows need nothing else. From this call on, on every host, code that reads <see cref="Vertices"/> or
    /// <see cref="Indices"/> gets the arrays from <paramref name="reload"/>, or an exception that names the mesh when there is none. That covers picking, decals, colliders, simplification
    /// and light baking. This applies to every mesh that wraps the same arrays. The memory is only freed when the game
    /// holds no reference to the arrays either.
    /// <para>
    /// With <paramref name="reload"/>, the GPU buffers are released and loaded again like those of any other mesh. The
    /// function must return equal data each time and may run on any thread. Without it the renderer keeps the buffers
    /// for as long as the mesh lives, and a second renderer cannot draw the mesh.
    /// </para>
    /// </summary>
    public void DropCpuCopy(Func<(Vertex[] Vertices, uint[] Indices)>? reload = null)
    {
        if (Skin != null) throw new InvalidOperationException("The meshes of a pose share the geometry of their rig. Call SkinnedModel.DropCpuCopy.");
        if (VertexRevision != 0) throw new InvalidOperationException("A mesh whose vertices change in place needs its CPU copy.");
        var store = IndexStore;
        if (_vertices.Dropped is { } earlier && ReferenceEquals(earlier, store.Dropped))
        {
            earlier.Reload = reload ?? earlier.Reload;
            return;
        }
        // Culling keeps the bounds, so measure them while the vertices are here.
        InstanceBlocks.LocalBounds(this);
        var dropped = new DroppedGeometry(VertexCount, IndexCount, Source is { } source ? source.Part ?? source.Asset : null) { Reload = reload };
        _vertices.Dropped ??= dropped;
        store.Dropped ??= dropped;
        GeometryCompression.Later(_vertices);
        GeometryCompression.Later(store);
    }

    // The vertices and indices can have been dropped with different meshes, which reload one of the two arrays.
    private (Vertex[] Vertices, uint[] Indices) Read(string why) => _vertices.Dropped!.Read(why);
    private uint[] ReadIndices(string why) => _indices!.Dropped!.Read(why).Indices;

    /// <summary>
    /// The asset this geometry came from, or null for generated geometry. Meshes that wrap the same
    /// vertex array, or copy vertices but keep the index array, report the same source.
    /// </summary>
    public MeshSource? Source =>
        Sources.TryGetValue(_vertices, out var source) || _indices != null && Sources.TryGetValue(_indices, out source) ? source : null;

    /// <summary>
    /// Record where this mesh's buffers came from. The first description of a buffer is kept, so
    /// shared geometry keeps the asset that loaded it. Asset loaders call this. Games rarely need to.
    /// </summary>
    public void Describe(MeshSource source)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentException.ThrowIfNullOrWhiteSpace(source.Asset);
        Sources.TryAdd(_vertices, source);
        if (_indices != null) Sources.TryAdd(_indices, source);
    }

    /// <summary>Changes are shared by all meshes wrapping the same vertex array.</summary>
    public ulong VertexRevision => _vertices.Revision;

    /// <summary>
    /// Call after modifying Vertices, before submitting the scene. Multiple updates between draws
    /// require just one upload. Use a new mesh to change topology or resize either array.
    /// </summary>
    public void MarkVerticesChanged()
    {
        if (_vertices.Dropped != null)
            throw new InvalidOperationException("DropCpuCopy gave up these vertices, so they cannot change. Use a new mesh.");
        if (_vertices.Compact)
            throw new InvalidOperationException("CompressCpuCopy packed these vertices, so they cannot change. Use a new mesh.");
        _vertices.Revision++;
    }
}

public sealed class Atlas
{
    private byte[]? _pixels;

    public Atlas(int width, int height, byte[] pixels)
    {
        Width = width;
        Height = height;
        _pixels = pixels;
        Changes = new(width, height);
    }

    /// <summary>
    /// An offline-prepared image with its own mip chain and GPU encodings. Pixels decodes the
    /// first level on first use. Hosts upload the prepared levels instead of generating mipmaps.
    /// </summary>
    public Atlas(PreparedTexture prepared)
    {
        Prepared = prepared;
        Width = prepared.Width;
        Height = prepared.Height;
        Changes = new(Width, Height);
    }

    /// <summary>
    /// A prepared image whose sharper levels stay in storage. Width, Height and Pixels describe the preview.
    /// <see cref="Scene.Details"/> loads the other levels as the view needs them.
    /// </summary>
    public Atlas(PreparedTexture preview, StoredLevels stored) : this(preview)
    {
        ArgumentNullException.ThrowIfNull(stored);
        stored.Check(preview);
        Stored = stored;
        AnyStored = true;
    }

    // Lets renderers skip the search for such images in games that have none.
    internal static volatile bool AnyStored;

    /// <summary>The levels above <see cref="Prepared"/> that are still in storage, or null.</summary>
    public StoredLevels? Stored { get; }

    public int Width { get; }
    public int Height { get; }
    /// <summary>RGBA8 rows from the top. After <see cref="DropCpuCopy"/> this can load the image again.</summary>
    public byte[] Pixels => Volatile.Read(ref _pixels) ?? (_dropped != null ? _dropped.Read()
        : Prepared is null ? null! : _pixels = Prepared.Fallback.Level(0).ToArray());
    // Whether there are pixels for the whole size, without reading them again.
    internal bool Complete => Prepared != null || _dropped != null || _pixels?.LongLength == Width * Height * 4L;
    public PreparedTexture? Prepared { get; }
    /// <summary>The render texture this image stands for. Hosts bind its GPU image instead of these pixels.</summary>
    public RenderTexture? Feed { get; internal init; }
    /// <summary>Changes whenever <see cref="Update"/> or <see cref="MarkPixelsChanged()"/> reports new pixels.</summary>
    public ulong Revision => Changes.Revision;
    internal ImageChanges Changes { get; }

    /// <summary>
    /// Replace a rectangle of texels between draws. Pixels holds its RGBA8 rows from the top, each stride
    /// bytes after the one before, or tightly packed when stride is zero. Hosts upload about that area and
    /// rebuild the same part of the smaller mip levels. Prepared images and render textures cannot change.
    /// </summary>
    public void Update(ImageRegion region, ReadOnlySpan<byte> pixels, int stride = 0)
    {
        CheckMutable();
        Changes.Write(_pixels!, 4, region, pixels, stride);
    }

    /// <summary>
    /// Call after writing into Pixels. Hosts then copy the whole image again into the same GPU texture, so a
    /// picture that changes every frame needs no new Atlas.
    /// </summary>
    public void MarkPixelsChanged()
    {
        CheckMutable();
        Changes.Mark();
    }

    /// <summary>Call after writing into Pixels inside one rectangle. Hosts upload about that area.</summary>
    public void MarkPixelsChanged(ImageRegion region)
    {
        CheckMutable();
        Changes.Mark(region);
    }

    private DroppedImage? _dropped;
    private bool _released;

    /// <summary>
    /// Give up the pixels, and every encoding of a prepared image. The renderer lets go of them once the image is on the
    /// graphics card as a material texture. Whatever reads them later, such as picking through a cutout, light baking or
    /// the next upload after the image left the scene, gets them from <paramref name="reload"/>. Call it on images that
    /// only materials draw. The memory is only freed when the game holds no reference to the arrays either.
    /// </summary>
    /// <param name="reload">
    /// Reads the image again and returns a new one with the same size, encodings and bytes. It can run on any thread, also
    /// in the middle of a draw, so it should be quick. The result stays for a few seconds.
    /// </param>
    public void DropCpuCopy(Func<Atlas> reload)
    {
        ArgumentNullException.ThrowIfNull(reload);
        if (Feed != null) throw new InvalidOperationException("A render texture has no CPU copy to drop.");
        if (ReferenceEquals(this, White)) throw new InvalidOperationException("Atlas.White is shared and keeps its pixel.");
        if (!Complete) throw new InvalidOperationException("The image must have one RGBA8 pixel per texel.");
        Func<byte[]> read;
        if (Prepared is { } prepared)
        {
            prepared.Drop(() => reload().Prepared ?? throw new InvalidOperationException("Reloading a prepared image returned one without its encodings."));
            read = () => prepared.Fallback.Level(0).ToArray();
        }
        else read = () => reload() is var again && ReferenceEquals(again, this) ? throw SameImage()
            : again.Width == Width && again.Height == Height ? again.Pixels
            : throw new InvalidOperationException($"Reloading an image returned {again.Width} × {again.Height} texels instead of {Width} × {Height}.");
        if (_dropped != null) _dropped.Reload = read;
        else _dropped = new(checked(Width * Height * 4), read);
    }

    internal static InvalidOperationException SameImage() =>
        new("The reload function returned the image that gave up its pixels. It must read a new one.");

    /// <summary>Whether <see cref="DropCpuCopy"/> was called and the bytes are still here.</summary>
    internal bool Releasable => _dropped != null && !_released;

    internal void Release()
    {
        if (_dropped == null) return;
        _released = true;
        Volatile.Write(ref _pixels, null);
        Prepared?.Release();
    }

    private void CheckMutable()
    {
        if (_dropped != null) throw new InvalidOperationException("DropCpuCopy gave up these pixels, so they cannot change. Use a new image.");
        if (Prepared != null) throw new InvalidOperationException("A prepared image cannot change. Create an Atlas from RGBA8 pixels.");
        if (Feed != null) throw new InvalidOperationException("Hosts draw a render texture. Its pixels cannot change.");
        if (ReferenceEquals(this, White)) throw new InvalidOperationException("Atlas.White is shared and cannot change.");
    }

    public static Atlas White { get; } = new(1, 1, [255, 255, 255, 255]);
}

[Flags]
public enum RenderPass
{
    None = 0, Color = 1, Shadow = 2, Both = Color | Shadow,
    /// <summary>Draw after the world with an identity camera, fresh depth buffer and the basic shader.</summary>
    Overlay = 4,
    /// <summary>
    /// Alpha blend after opaque draws, testing existing depth without writing it. Submit back to front,
    /// for example with <see cref="Scene.SortTransparent"/>.
    /// </summary>
    Transparent = 8,
    /// <summary>
    /// Add into the accumulation layer after the transparent pass instead of drawing into the world.
    /// Each fragment adds the vertex color times the instance color, weighted by a soft round
    /// footprint over the mesh UV square and tested against the camera depth. The layer never writes
    /// depth. The scene's <see cref="Scene.Resolve"/> function reads it. Combines with no other pass.
    /// See docs/accumulation.md.
    /// </summary>
    Accumulate = 16
}

/// <summary>Inputs that can change a custom vertex program's shadow silhouette between frames.</summary>
public enum ShadowVertexMotion
{
    /// <summary>Time, wind or other frame inputs can move vertices. Always redraw.</summary>
    Dynamic,
    /// <summary>Only the immutable mesh, material and instances, and <see cref="Scene.Season"/>, determine the silhouette.</summary>
    Fixed,
    /// <summary>The silhouette also depends on the world-space eye, for example distance-faded cards.</summary>
    Eye
}

/// <summary>Arrays are immutable by default. For frequent changes use DynamicInstances.Bind.</summary>
public readonly record struct Batch(Mesh Mesh, Instance[] Instances)
{
    public RenderPass Passes { get; init; } = RenderPass.Both;
    internal ResidentPage? Resident { get; init; }
    // Draw only while a resident placement does. Decals set it, so a mark hides with the level it lies on.
    internal ResidentVisibility? Shown { get; init; }
    // Hosts that draw clusters choose them for each instance. For everything else the mesh is the coarsest version.
    internal ClusterBatch? Clusters { get; init; }
    /// <summary>
    /// The instances stay in place even when visibility changes the batch's draw slot. Exclude these
    /// transforms from motion history matching in both directions. Camera and vertex motion still apply.
    /// ResidentScene sets this automatically. Leave it false for moving objects.
    /// </summary>
    public bool StaticTransforms { get; init; }
    /// <summary>Opt a custom vertex program into SunShadows.ReuseTiles. The default redraws
    /// every frame. Does not override skinning, dynamic arrays or built-in foliage motion.</summary>
    public ShadowVertexMotion ShadowMotion { get; init; }
    /// <summary>
    /// Soft edge of a transparent draw in world units, zero for a hard edge. Alpha fades out over this
    /// distance in front of opaque geometry, so mist, smoke and light shafts do not show a seam where
    /// they cut through the ground or a prop. Requires RenderPass.Transparent and Scene.Lighting, at most
    /// <see cref="MaxSoftDistance"/>. The camera depth prepass runs while any drawable batch sets it.
    /// On a RenderPass.Accumulate batch it fades the added values the same way.
    /// </summary>
    public float SoftDistance { get; init; }
    public const float MaxSoftDistance = 1000;
    /// <summary>
    /// Optional object ID reported by picking, ideally a key of Game.State. Renderers ignore it.
    /// Imported scenes default to the node name.
    /// </summary>
    public string? Id { get; init; }
    /// <summary>
    /// Optional world box that holds every vertex of every instance, for a vertex function that moves instances
    /// away from their transforms. Hosts then test this box for each pass instead of the instance blocks, and
    /// skip the batch outside it. <see cref="ParticleEmitter"/> sets it.
    /// </summary>
    public BatchBounds? Bounds { get; init; }
    /// <summary>
    /// Optional second vec4 per instance, one per entry of Instances, which a surface or unlit function reads as
    /// <c>i.data</c>, and so does a vertex function in every pass. Batches without it read zero. Call <see cref="InstanceData.MarkChanged"/> after editing the
    /// array in place. Only meshes with <see cref="Mesh.Shading"/> use it.
    /// </summary>
    public Vector4[]? Data { get; init; }
    /// <summary>
    /// Draw this batch in front of the world in the main camera, for the hands and the weapon of a first-person view. It
    /// keeps the nearest part of the depth range for itself, so it never sinks into a wall that the camera stands at.
    /// It is lit, shadowed and fogged where it really is, and neither casts nor takes contact shadows.
    /// Other cameras and orthographic ones draw it like any batch. See docs/render-graph.md.
    /// </summary>
    public bool FirstPerson { get; init; }
    /// <summary>
    /// Set to false to light this batch as if nothing stood between it and the sun: no shadow map and no contact shadow.
    /// For the hands and the weapon of a first-person view, which are finer than the texels of a shadow map. Clouds and smoke
    /// still dim the sun, local lights keep their shadows, and <see cref="Passes"/> decides whether the batch casts.
    /// </summary>
    public bool ReceiveSunShadow { get; init; } = true;
    /// <summary>
    /// Baked indirect light on this batch's surfaces, set by <see cref="BakedLight.Apply(IEnumerable{Batch})"/>. It draws only while
    /// <see cref="Scene.BakedLight"/> is the light it came from.
    /// </summary>
    public BatchLightmap? Lightmap { get; init; }
    /// <summary>
    /// The sun cascades this batch casts into: bit i for cascade i, nearest first. All by default. Submit a detailed
    /// mesh for the near cascades and a cheaper proxy, such as <see cref="MeshReducer.ShadowProxy"/>, for the far
    /// ones, whose texels are wider. Local light shadows ignore it. See docs/sun-shadows.md.
    /// </summary>
    public int ShadowCascades { get; init; } = AllCascades;
    /// <summary>
    /// The layers this batch belongs to, one bit each. A <see cref="LocalLight"/> lights the batch when they share a
    /// layer, and the batch casts into the light's shadow when it shares one with <see cref="LocalLight.ShadowLayers"/>.
    /// Layer 1, the default, also holds the fog and bounced light. The sun ignores layers. See docs/local-lights.md.
    /// </summary>
    public int Layers { get; init; } = 1;
    /// <summary>Every sun cascade.</summary>
    public const int AllCascades = (1 << SunShadows.MaxCascades) - 1;
    /// <summary>The last number of each transform is free for the vertex function. Everything else takes it as 1.</summary>
    internal bool FreeValue { get; init; }
    /// <summary>How far this mesh may lie above the ground that it stands for. The rain map lowers it by as much.</summary>
    internal float HeightError { get; init; }
    /// <summary>Zero for immutable arrays. Dynamic arrays share their revision across all batches.</summary>
    public ulong InstanceRevision => DynamicInstances.RevisionOf(Instances);
    /// <summary>
    /// Eligible for the default sun cache when its instance array is
    /// immutable, its vertices were never marked changed, it is not skinned on the GPU, the vertex program
    /// does not sway it, it has no vertex function and its resident page has no distance ranges.
    /// Live cutouts still redraw. SunShadows.ReuseTiles can also admit ranged pages and
    /// custom vertex functions with an explicit ShadowMotion contract.
    /// </summary>
    public bool StaticShadow => Resident is not { UsesDistance: true } && InstanceRevision == 0 && Mesh.VertexRevision == 0 && Mesh.Skin == null
        && Mesh.Shading?.Shader.Vertex == null
        && !(Mesh.Surface == Surface.Foliage && Mesh.Maps == null && Mesh.Shading == null && Mesh.Material == null);
}

/// <summary>An axis-aligned world box from Min to Max.</summary>
public readonly record struct BatchBounds(Vector3 Min, Vector3 Max);

/// <summary>Indirect illumination of PBR materials from a prepared radiance map. Rotation is in radians about Y.</summary>
public readonly record struct EnvironmentLighting(EnvironmentMap Map, float Rotation = 0, float Intensity = 1)
{
    /// <summary>
    /// Brightness of the reflections as a share of <see cref="Intensity"/>, from 0 to 1. One by default. When a game raises the intensity to
    /// fill its shadows, water and polished things would mirror a sky brighter than the drawn one. Set this to one over the
    /// intensity to keep them alike.
    /// </summary>
    public float Reflections { get; init; } = 1;
}

/// <summary>One ordered draw list with an immutable RGBA8 nearest/clamped atlas.</summary>
public sealed class Scene
{
    /// <summary>
    /// Values and textures that every shader material of this scene reads through the project's global names.
    /// Null reads zero values and white textures.
    /// </summary>
    public MaterialGlobals? Globals { get; set; }
    /// <summary>Opt in to a lit, shadow-mapped world. Null preserves the basic textured pipeline.</summary>
    public Lighting? Lighting { get; set; }
    /// <summary>
    /// Linear color and brightness of direct sunlight on physical materials, in fog and on clouds. One lights a
    /// white surface that faces the sun to a radiance of one. <see cref="DaySky"/> sets it for the time of day.
    /// Legacy display-color surfaces ignore it.
    /// </summary>
    public Vector3 SunLight { get; set; } = Vector3.One;
    /// <summary>
    /// Broaden subpixel highlights from the sun and local lights on glossy physical materials.
    /// Uses the variation of the interpolated or mapped normal across a pixel. Off by default.
    /// </summary>
    public bool SpecularAntialiasing { get; set; }
    /// <summary>
    /// Display color of the haze away from the sun, a pale blue by default. The haze shades from the color in
    /// <see cref="Lighting.Haze"/> toward the sun to 74% of this one. Set it to that color for the same haze all round.
    /// Without a sun direction it has no effect.
    /// </summary>
    public Vector3 HazeAway { get; set; } = DefaultHazeAway;
    /// <summary>
    /// Display color added to the haze around the sun, gold by default. Zero turns the glow off, for example around a
    /// moon.
    /// </summary>
    public Vector3 HazeGlow { get; set; } = DefaultHazeGlow;
    internal static readonly Vector3 DefaultHazeAway = new(.53f, .645f, .728f), DefaultHazeGlow = new(1, .725f, .386f);
    /// <summary>
    /// Use this frame's opaque depth to cull resident pages. Lit scenes only. Ordinary batches and
    /// resident occluders draw depth first. The remaining pages test the hierarchical maximum depth.
    /// </summary>
    public bool HierarchicalDepth { get; set; }

    /// <summary>Allowed projected geometric error in render pixels for screen-space detail ranges.
    /// Zero selects their finest geometry. Distance ranges and shadow maps are independent.</summary>
    public float LodPixelError
    {
        get;
        set => field = value >= 0 && float.IsFinite(value) ? value : throw new ArgumentOutOfRangeException(nameof(value));
    } = 1;
    /// <summary>
    /// Captured scenes made of Gaussian splats, at most <see cref="SplatInstance.Limit"/>. They need Lighting and a
    /// perspective camera, keep the light they were captured in, and hide and are hidden by meshes. Camera views do not
    /// show them. See docs/splats.md.
    /// </summary>
    public List<SplatInstance> Splats { get; } = [];
    /// <summary>Allowed error of coarser splats in render pixels. Zero always selects the finest ones.</summary>
    public float SplatPixelError
    {
        get;
        set => field = value >= 0 && float.IsFinite(value) ? value : throw new ArgumentOutOfRangeException(nameof(value));
    } = 1;
    /// <summary>
    /// Most splats to draw in a frame, from 65,536 to 4,194,304. A view with more of them allows a larger error until they
    /// fit, so the whole picture gets softer rather than losing a part.
    /// </summary>
    public int SplatBudget
    {
        get;
        set => field = value is >= 65536 and <= 1 << 22 ? value : throw new ArgumentOutOfRangeException(nameof(value));
    } = 1_500_000;
    internal bool DrawsSplats => Splats.Count != 0 && !Debugged;
    /// <summary>Optional diffuse and specular illumination. A null environment retains constant ambient light.</summary>
    public EnvironmentLighting? Environment { get; set; }
    /// <summary>
    /// Optional indirect light from an offline bake. PBR surfaces with a <see cref="Batch.Lightmap"/> read their
    /// lightmap, and other PBR surfaces read the irradiance probes, in place of the diffuse light of
    /// Environment. Reflections keep using Environment and fade where the bake is darker. See docs/baked-light.md.
    /// </summary>
    public BakedLight? BakedLight { get; set; }
    /// <summary>
    /// Linear scale of all baked light. A bake holds one position of the sun, so a scene whose sun moves dims and
    /// tints it here. <see cref="DaySky.Frame.BakedTint"/> gives the value for a time of day.
    /// </summary>
    public Vector3 BakedLightTint { get; set; } = Vector3.One;
    /// <summary>
    /// Optional indirect light that follows the scene as it changes, in place of <see cref="BakedLight"/>. Requires
    /// Lighting. PBR surfaces read its probes in place of the diffuse light of Environment. Keep one object and assign
    /// it every frame. See docs/live-light.md.
    /// </summary>
    public LiveLight? LiveLight { get; set; }
    /// <summary>Up to 1024 local sources for PBR materials. Any of them may ask for a shadow. Assign before selecting visible clusters.</summary>
    public LocalLight[] LocalLights { get; set; } = [];
    /// <summary>
    /// Opt into cascaded sun shadows fitted to ViewProjection. Null keeps the single map in
    /// Lighting.LightViewProjection. Assign the camera and lighting before selecting visible clusters.
    /// </summary>
    public SunShadows? SunShadows { get; set; }
    /// <summary>
    /// Most local shadow projections per frame: six per point light, one per spotlight, at most
    /// <see cref="LocalLight.ShadowFaceLimit"/>. The lights that are brightest and largest on screen win. A shadow
    /// fades out as its light comes close to losing its place, so none pops. The others still light the scene
    /// unshadowed. The shadow atlas grows with a budget above the default 24. See docs/local-lights.md#budget-shadows.
    /// </summary>
    public int LocalShadowBudget { get; set; } = LocalLightBuffer.MinRows * LocalLightBuffer.Columns;
    /// <summary>
    /// Edge of one local shadow projection in pixels: 128, 256 or 512. Zero follows the render quality, 128 for review
    /// and 256 above. Twice the edge takes four times the memory. See docs/local-lights.md#budget-shadows.
    /// </summary>
    public int LocalShadowSize { get; set; }

    private readonly ShadowCascade[] _fitted = new ShadowCascade[SunShadows.MaxCascades];
    private (Matrix4x4 Camera, Vector3 Eye, Vector3 Sun, SunShadows Settings) _fitKey;
    private int _fitCount;

    /// <summary>
    /// The sun cascades for <paramref name="camera"/>, Lighting and SunShadows. Each map holds still
    /// while its slice stays inside its <see cref="SunShadows.CacheMargin"/>, so culling and both
    /// hosts see the same maps and static casters stay cached. A new sun direction, new settings or a view of
    /// another shape, as when a window or a pane is resized, refit every map. Reuse one Scene across frames to keep maps between them.
    /// </summary>
    internal ReadOnlySpan<ShadowCascade> FitSunCascades(Matrix4x4 camera)
    {
        if (Lighting is not Lighting sun || SunShadows is not { } settings) return default;
        var key = (camera, new Vector3(sun.EyeTime.X, sun.EyeTime.Y, sun.EyeTime.Z),
            new Vector3(sun.SunExposure.X, sun.SunExposure.Y, sun.SunExposure.Z), settings);
        if (_fitCount > 0 && _fitKey.Equals(key)) return _fitted.AsSpan(0, _fitCount);
        bool keep = _fitCount > 0 && _fitKey.Sun == key.Item3 && _fitKey.Settings.Equals(settings) && SameShape(_fitKey.Camera, camera);
        // Fit reads each previous map before it writes that slot.
        int count = SunCascades.Fit(camera, key.Item2, key.Item3, settings, _fitted,
            keep ? _fitted.AsSpan(0, _fitCount) : default);
        (_fitKey, _fitCount) = (key, count);
        return _fitted.AsSpan(0, count);
    }

    // Whether two cameras have the same aspect ratio. Turning, moving and zooming leave it as it is, up to rounding.
    private static bool SameShape(in Matrix4x4 a, in Matrix4x4 b)
    {
        float before = Aspect(a), now = Aspect(b);
        return MathF.Abs(now - before) <= before * 1e-3f;

        static float Aspect(in Matrix4x4 m) => new Vector3(m.M12, m.M22, m.M32).Length() / new Vector3(m.M11, m.M21, m.M31).Length();
    }

    // Whether live reflections in use show a box that the camera may not see. Hosts still leave it out of the camera's
    // draws, so geometry that culls itself can keep it in the draw list.
    internal bool Reflects(Vector3 min, Vector3 max)
    {
        foreach (var probe in LiveReflections)
            if (probe.Shows(min, max, ViewProjection) && InUse(probe)) return true;
        return false;

        bool InUse(LiveReflection probe)
        {
            if (probe.Reaches(ViewProjection)) return true;
            foreach (var view in Views)
                if (probe.Reaches(view.ViewProjection)) return true;
            return false;
        }
    }

    internal bool VisibleToLight(Vector3 min, Vector3 max)
    {
        if (Lighting is not Lighting sun) return false;
        if (SunShadows is not null)
        {
            // Clusters share one fit per camera, lighting and settings.
            foreach (ref readonly var cascade in FitSunCascades(ViewProjection))
                if (Geometry.Visible(min, max, cascade.ViewProjection)) return true;
        }
        else if (Geometry.Visible(min, max, sun.LightViewProjection)) return true;
        // A caster outside the sun's projection can still block a nearby point or spot source.
        foreach (ref readonly var light in LocalLights.AsSpan())
        {
            if (!light.Casts) continue;
            var closest = Vector3.Clamp(light.Position, min, max);
            if (Vector3.DistanceSquared(closest, light.Position) <= light.Range * light.Range) return true;
        }
        return false;
    }
    /// <summary>
    /// Optional volumetric fog, smoke, light shafts and clouds, marched after the world through the
    /// camera depth prepass. Requires Lighting. Camera views do not draw it. See docs/atmosphere.md.
    /// </summary>
    public Atmosphere? Atmosphere { get; set; }
    /// <summary>
    /// Optional shadows from smoke, on surfaces, in fog and on the smoke itself. Requires Lighting. Null, the default, lets
    /// all light through. See docs/fire-and-smoke.md#let-smoke-cast-shadows.
    /// </summary>
    public SmokeShadows? SmokeShadows { get; set; }
    /// <summary>
    /// Optional rain, snow, wet surfaces, puddles, snow cover and lightning. Requires Lighting. Surface
    /// terms apply to physical materials. Falling precipitation draws with the Atmosphere. See docs/weather.md.
    /// </summary>
    public Weather? Weather { get; set; }
    /// <summary>
    /// The wind that vertex functions read with windAt and windBend, usually <see cref="WeatherTimeline.Wind"/> for the
    /// drawn tick. Null is still air. Requires Lighting, whose EyeTime.W holds the seconds. See docs/wind.md.
    /// </summary>
    public WindField? Wind { get; set; }
    /// <summary>
    /// The time of the year that vertex functions read with seasonAt and seasonLeaf and that the cards of an
    /// <see cref="Impostor"/> with <see cref="ImpostorOptions.Season"/> follow. Null is a summer that never ends.
    /// Requires Lighting. See docs/seasons.md.
    /// </summary>
    public Season? Season { get; set; }
    /// <summary>
    /// What pushes plants aside in windBend, at most <see cref="Mantis.Core.PlantContacts.Limit"/>. A
    /// <see cref="Mantis.Core.PlantContacts"/> keeps them over time.
    /// </summary>
    public PlantContact[] PlantContacts { get; set; } = [];
    /// <summary>
    /// Optional project resolve function. It runs on every pixel of the main camera after the
    /// transparent pass, reads the layer that RenderPass.Accumulate batches add into, and blends its
    /// result over the world before the atmosphere and post-processing. Requires Lighting. Camera
    /// views do not draw it. See docs/accumulation.md.
    /// </summary>
    public ResolveEffect? Resolve { get; set; }
    /// <summary>Optional full-screen RGB multiplier in [0,1]. Applied to the world before the HUD.</summary>
    public Vector3? PostTint { get; set; }
    /// <summary>Optional full-screen effect such as pixelation. Applied after the tint, before the HUD.</summary>
    public Lens? Lens { get; set; }
    /// <summary>
    /// Secondary cameras drawn before the main camera, at most <see cref="CameraView.Limit"/>.
    /// They require Scene.Lighting. Each target may appear once per frame.
    /// </summary>
    public List<CameraView> Views { get; } = [];
    /// <summary>Opt into a linear HDR world with exposure in stops [-12,12]. Null disables HDR, zero enables it.</summary>
    public float? HdrExposure { get; set; }
    /// <summary>Optional glow around highlights brighter than a threshold. Requires HdrExposure. See docs/hdr.md#bloom.</summary>
    public Bloom? Bloom { get; set; }
    /// <summary>
    /// Optional temporal anti-aliasing of the main camera. Requires Lighting. Thin railings and
    /// masked foliage settle over a few frames. See docs/temporal-antialiasing.md.
    /// </summary>
    public TemporalAntialiasing? Temporal { get; set; }
    /// <summary>
    /// Optional automatic exposure. HdrExposure then adds compensation in stops to the metered
    /// value. Requires HdrExposure. See docs/post-effects.md#automatic-exposure.
    /// </summary>
    public AutoExposure? AutoExposure { get; set; }
    /// <summary>
    /// Optional flares of bright lights in the lens, for the sun and lamps with <see cref="LocalLight.Flare"/>. Requires
    /// HdrExposure and Lighting. See docs/post-effects.md#lens-flares.
    /// </summary>
    public LensFlares? LensFlares { get; set; }
    /// <summary>Optional white balance, contrast, saturation, lift, gamma and gain. Requires HdrExposure.</summary>
    public ColorGrading? Grading { get; set; }
    /// <summary>Optional flow-guided ink lines after grading. Requires HdrExposure.</summary>
    public FlowXdog? FlowXdog { get; set; }
    /// <summary>Optional focus blur by view depth. Requires HdrExposure. See docs/post-effects.md#depth-of-field.</summary>
    public DepthOfField? DepthOfField { get; set; }
    /// <summary>Optional blur along screen motion. Requires HdrExposure. See docs/post-effects.md#motion-blur.</summary>
    public MotionBlur? MotionBlur { get; set; }
    /// <summary>
    /// Optional screen-space ambient occlusion of the main camera. Requires Lighting. Darkens the
    /// indirect light of PBR materials where surfaces meet. See docs/reflections.md.
    /// </summary>
    public AmbientOcclusion? AmbientOcclusion { get; set; }
    /// <summary>
    /// Optional screen-space reflections of the main camera, traced against the camera depth and
    /// shaded from the previous frame. Misses fall back to ReflectionProbes and Environment.
    /// Requires Lighting. See docs/reflections.md.
    /// </summary>
    public ScreenReflections? Reflections { get; set; }
    /// <summary>
    /// Up to <see cref="ReflectionProbe.Limit"/> local environments for PBR reflections and indirect
    /// light, such as an interior seen through a window. Requires Environment. Earlier probes take
    /// precedence where they overlap.
    /// </summary>
    public List<ReflectionProbe> ReflectionProbes { get; } = [];
    /// <summary>
    /// Up to <see cref="LiveReflection.Limit"/> probes that show the scene as it is now, moving things included. PBR
    /// surfaces in their boxes reflect them in place of ReflectionProbes and Environment, and Reflections lie over
    /// them. Requires Environment. Earlier ones take precedence where they overlap.
    /// </summary>
    public List<LiveReflection> LiveReflections { get; } = [];
    /// <summary>
    /// The most faces of LiveReflections that one frame draws, six by default. One of them renews scenery and the others
    /// follow what moves. A new probe and the frame after a seek draw all six faces at once.
    /// </summary>
    public int LiveReflectionBudget { get; set; } = 6;
    /// <summary>
    /// Change this number on a camera cut, such as a new shot in a cinematic. Temporal
    /// anti-aliasing then starts a new history instead of blending with the previous view.
    /// Derive it from game state so a replay resets at the same ticks.
    /// </summary>
    public int CameraShot { get; set; }
    public Vector4 ClearColor { get; set; } = new(.045f, .065f, .13f, 1);
    public Matrix4x4 ViewProjection { get; set; } = Matrix4x4.Identity;
    public Atlas Texture { get; set; } = Atlas.White;
    /// <summary>
    /// Loads stored mesh and texture detail in the background within memory budgets. Keep one object for the whole game
    /// and set it on every scene, because a frame without it lets go of what was loaded. Null loads every stored mesh that is drawn at once, in the frame that draws it, and
    /// shows only the previews of stored textures. See docs/detail-streaming.md.
    /// </summary>
    public DetailStream? Details { get; set; }
    /// <summary>
    /// Budgets for the surfaces of a <see cref="ClusterScene"/> (experimental). Keep one object for the whole game. Null
    /// uses the defaults. See docs/clusters.md.
    /// </summary>
    public ClusterStream? Clusters { get; set; }
    public List<Batch> Batches { get; } = [];
    /// <summary>
    /// The views of a split screen, at most <see cref="PaneArea.Limit"/>. Each is drawn at the pixels it covers with
    /// everything a frame of its own would have, from sun shadows to its interface. This scene then draws under the
    /// panes, where <see cref="ClearColor"/> fills what they leave free, and its own overlay batches draw over them. Keep
    /// one scene for each player, because its histories follow it. A pane has no panes. See docs/split-screen.md.
    /// </summary>
    public List<ScenePane> Panes { get; } = [];

    /// <summary>The scenes that show the world: those of the panes, or this one without any.</summary>
    public IEnumerable<Scene> Shown => Panes.Count == 0 ? [this] : Panes.Select(static pane => pane.Scene);

    /// <summary>Throws when the panes cannot be drawn together.</summary>
    public void CheckPanes()
    {
        if (Panes.Count > PaneArea.Limit) throw new ArgumentException($"A scene accepts at most {PaneArea.Limit} panes.");
        for (int i = 0; i < Panes.Count; i++)
        {
            var (scene, area) = Panes[i];
            ArgumentNullException.ThrowIfNull(scene);
            area.Check();
            if (scene == this || scene.Panes.Count != 0) throw new ArgumentException("A pane cannot have panes of its own.");
            for (int j = 0; j < i; j++)
                if (Panes[j].Scene == scene) throw new ArgumentException("Every pane needs a scene of its own.");
        }
    }
    /// <summary>A 2D picture between the world and the HUD, or null. See docs/2d.md.</summary>
    public Canvas2D? Canvas { get; set; }
    /// <summary>Lines and labels to draw over the finished picture, or null. Game.DrawFrame sets it. See docs/debug-drawing.md.</summary>
    public DebugDraw? DebugDraw { get; set; }
    /// <summary>
    /// Batches that hosts upload with this frame without drawing them, by who asked. ResidentGroups replaces its
    /// own entry each frame until the swap that draws them.
    /// </summary>
    internal Dictionary<object, List<Batch>> Upcoming { get; } = [];
    // A debug frame has no resolve function, so its accumulation draws wait.
    internal bool Debugged { get; set; }
    public void Add(Mesh mesh, Instance[] instances) => Batches.Add(new(mesh, instances));
    /// <summary>One draw for one object. For repeated opaque objects, use <see cref="InstanceBatcher"/> or pass an instance array.</summary>
    public void Add(Mesh mesh, Matrix4x4 model, Vector4 color) => Add(mesh, [new Instance(model, color)]);
    /// <summary>
    /// Reorder the transparent batches from the farthest to the nearest eye without moving other batches.
    /// See <see cref="TransparentOrder.Sort"/>. Returns true when the order changed.
    /// </summary>
    public bool SortTransparent(Vector3 eye) => TransparentOrder.Sort(Batches, eye);
}
