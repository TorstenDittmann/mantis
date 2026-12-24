using System.Numerics;

namespace Mantis.Rendering;

/// <summary>
/// Loads the groups of <see cref="ClusterGeometry"/> that the camera needs and keeps them within one budget
/// (experimental). Keep one object for the whole game and set it on every scene as <see cref="Scene.Clusters"/>.
/// Gameplay must not read it: what has loaded depends on the speed of the machine. See docs/clusters.md.
/// </summary>
public sealed class ClusterStream
{
    /// <summary>
    /// Most graphics memory for clusters, 128 MiB by default. A device whose storage bindings are smaller uses less. The
    /// coarsest groups are part of it and always load. When the view needs more, what would change the picture the least
    /// stays coarse.
    /// </summary>
    public long GpuBytes
    {
        get;
        set => field = value >= 1 << 20 ? value : throw new ArgumentOutOfRangeException(nameof(value));
    } = 128L << 20;

    /// <summary>Groups that load at the same time, 32 by default. A browser build loads as many with each frame.</summary>
    public int Loads
    {
        get;
        set => field = value is >= 1 and <= 256 ? value : throw new ArgumentOutOfRangeException(nameof(value));
    } = 32;

    /// <summary>Most bytes that go to the graphics memory with one frame, 4 MiB by default. At least one group always goes.</summary>
    public int BytesPerFrame
    {
        get;
        set => field = value >= 1 ? value : throw new ArgumentOutOfRangeException(nameof(value));
    } = 4 << 20;

    /// <summary>Load as if the camera were this much closer, in world units.</summary>
    public float Ahead
    {
        get;
        set => field = value >= 0 && float.IsFinite(value) ? value : throw new ArgumentOutOfRangeException(nameof(value));
    } = 1;

    /// <summary>
    /// Finish everything the frame needs before drawing it, as <see cref="DetailStream.Wait"/> does. The picture then
    /// depends on the scene alone, also when the budget is too small.
    /// </summary>
    public bool Wait { get; set; }

    /// <summary>What the renderer did up to the last draw. For displays and measurements only.</summary>
    public ClusterStats Stats { get; internal set; }
}

/// <summary>Counters of a <see cref="ClusterStream"/>.</summary>
public readonly record struct ClusterStats
{
    /// <summary>Whether the last frame drew clusters. False when the host drew ordinary levels instead.</summary>
    public bool Active { get; init; }
    /// <summary>Graphics memory of loaded groups, and of the buffer that holds them.</summary>
    public long UsedBytes { get; init; }
    public long PoolBytes { get; init; }
    /// <summary>Graphics memory of the index lists that each view draws.</summary>
    public long ListBytes { get; init; }
    /// <summary>Bytes of groups sent to the graphics memory in total.</summary>
    public long UploadedBytes { get; init; }
    /// <summary>Clusters and triangles that the main camera draws once, and those of all sun cascades.</summary>
    public int Clusters { get; init; }
    public int Triangles { get; init; }
    public int ShadowTriangles { get; init; }
    /// <summary>Groups that the view needs, and those of them that are missing. Then a coarser version draws.</summary>
    public int Needed { get; init; }
    public int Missing { get; init; }
    public int Loading { get; init; }
    public int Reads { get; init; }
    public int Evicted { get; init; }
    /// <summary>Time on the processor to choose what to load and what to draw in the last frame.</summary>
    public TimeSpan Select { get; init; }
}

/// <summary>One surface of a <see cref="ClusterScene"/>. The mesh of its batch is the coarsest version.</summary>
internal sealed class ClusterBatch(ClusterScene owner, ClusterGeometry geometry)
{
    public readonly ClusterScene Owner = owner;
    public readonly ClusterGeometry Geometry = geometry;
}

/// <summary>
/// Dense surfaces that draw as clusters (experimental). Each instance draws clusters of about the size that
/// <see cref="Scene.LodPixelError"/> allows at every place of its surface. A host without cluster drawing draws the
/// ordinary levels instead. See docs/clusters.md.
/// </summary>
public sealed class ClusterScene
{
    private readonly List<Batch> _batches = [];

    /// <summary>What hosts draw instead when they do not draw clusters.</summary>
    public ResidentScene Fallback { get; } = new();

    /// <summary>
    /// Place a surface once for each instance. Mesh has the coarsest version with its material, usually
    /// <see cref="ClusterGeometry.Coarse"/>. Its maps must all use the first UV set. Add the ordinary levels to
    /// <see cref="Fallback"/> as well. Scans do both.
    /// </summary>
    public void Add(ClusterGeometry geometry, Mesh mesh, Instance[] instances, RenderPass passes = RenderPass.Both, string? id = null)
    {
        ArgumentNullException.ThrowIfNull(geometry);
        ArgumentNullException.ThrowIfNull(mesh);
        ArgumentNullException.ThrowIfNull(instances);
        if ((passes & ~RenderPass.Both) != 0) throw new ArgumentException("Clusters draw in the color and shadow passes.", nameof(passes));
        if (mesh.Shading != null || mesh.Skin != null || mesh.Impostor != null || mesh.Ui != null)
            throw new ArgumentException("Clusters need a mesh with an ordinary material.", nameof(mesh));
        for (int i = 0; i < 5; i++)
            if (mesh.Maps?[i]?.TexCoord > 0) throw new ArgumentException("Clusters have one UV set.", nameof(mesh));
        if (instances.Length == 0) return;
        _batches.Add(new Batch(mesh, instances) { Passes = passes, Id = id, StaticTransforms = true, Clusters = new(this, geometry) });
    }

    public void AppendTo(Scene scene)
    {
        ArgumentNullException.ThrowIfNull(scene);
        scene.Batches.AddRange(_batches);
    }
}
