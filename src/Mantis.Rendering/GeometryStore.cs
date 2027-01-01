using System.Runtime.CompilerServices;

namespace Mantis.Rendering;

/// <summary>
/// The identity of one vertex or index array, shared by every mesh that wraps it. Hosts and caches key their data on
/// the store, so it outlives the array when <see cref="Mesh.DropCpuCopy"/> lets the array go.
/// </summary>
internal abstract class GeometryStore : GeometryCompression.IWaiting
{
    public int Length { get; protected init; }
    /// <summary>In-place edits so far.</summary>
    public ulong Revision;
    /// <summary>Set once the game gave up the CPU copy. Only a renderer that has yet to upload it may read it then.</summary>
    public DroppedGeometry? Dropped;
    /// <summary>Whether the data is still in memory, as an array or compressed.</summary>
    public abstract bool Resident { get; }
    /// <summary>Let go of a dropped array. Called once it is on the GPU.</summary>
    public abstract void Release();
    /// <summary>Set once the game asked to keep the CPU copy compressed. It stays readable.</summary>
    public bool Compact;
    /// <summary>Compress an array that is kept that way, or a dropped one that is still waiting for a renderer.</summary>
    public abstract void Compress();
    void GeometryCompression.IWaiting.Idle() => Compress();

    /// <summary>The box of these vertices, for <see cref="InstanceBlocks"/>.</summary>
    public InstanceBlocks.MeshBounds? Bounds;
    /// <summary>What a renderer found out about this data. It never changes for unrevised data.</summary>
    public object? Encoding;
    /// <summary>The most precise GPU form any mesh over this data needs. It never goes back.</summary>
    public GeometryPrecision Precision;
    /// <summary>
    /// The game draws this mesh now with revised and now with unrevised data, which hosts store in different layouts.
    /// Preparing it plans the pipelines of both.
    /// </summary>
    public bool Morphs;
    /// <summary>
    /// The vertices change to show the same thing in another detail, such as ground between two grids. Nothing in the
    /// world moves, so renderers give them no motion of their own.
    /// </summary>
    public bool Still;
    /// <summary>
    /// Set for indices that stay while the vertices over them change in place, as those of a character do. Renderers
    /// then take the time to sort them. New indices with every change are not worth it.
    /// </summary>
    public bool Lasting;
    /// <summary>
    /// Set for the bind pose of a skin and for the table of its shapes, which is no list of indices. A compute pass may
    /// read it, which needs a GPU buffer of its own.
    /// </summary>
    public bool Computed;
    /// <summary>
    /// A skin deforms these vertices in a compute pass, which reads the full form. The mesh can be uploaded for a while
    /// before anything poses it, and may have given up its CPU copy by then.
    /// </summary>
    public void Bind() => (Computed, Precision) = (true, GeometryPrecision.Full);
    public void Require(GeometryPrecision precision)
    {
        if (precision > Precision) Precision = precision;
    }
}

/// <summary>How closely a compact GPU copy must follow the CPU data.</summary>
internal enum GeometryPrecision : byte
{
    /// <summary>Colors may round as an 8-bit texture does.</summary>
    Color,
    /// <summary>A surface shader may read the color as data.</summary>
    Data,
    /// <summary>A program reads the full vertex.</summary>
    Full
}

internal sealed class GeometryStore<T> : GeometryStore where T : unmanaged
{
    // Weak keys: a store lives as long as a mesh or its array does.
    private static readonly ConditionalWeakTable<T[], GeometryStore<T>> Stores = new();
    private T[]? _data;
    // The array in use again, if any, stays shared. Readers index it through the mesh, so it also stays for a moment.
    private byte[]? _compressed;
    // Most stores never need it, and a game that builds meshes for every picture would leave a handle behind for each.
    private WeakReference<T[]>? _again;
    private readonly Lock _gate = new();

    private GeometryStore(T[] data) => (_data, Length) = (data, data.Length);
    /// <summary>Data that is still in storage. The caller sets Dropped to say how it loads.</summary>
    public GeometryStore(int length) => Length = length;

    public static GeometryStore<T> Of(T[] data) => Stores.GetValue(data, static source => new(source));

    public T[]? Data => Volatile.Read(ref _data);
    /// <summary>The array for a renderer, which may still read a dropped copy before it is on the GPU.</summary>
    public T[] Load() => TryLoad() ?? (T[])(object)(typeof(T) == typeof(uint) ? Dropped!.Read(Again).Indices
        : typeof(T) == typeof(SkinWeights) ? Dropped!.ReadWeights(Again) : Dropped!.Read(Again).Vertices);
    private const string Again = "The renderer has to upload again";
    /// <summary>The array if it is still in memory in some form.</summary>
    public T[]? TryLoad()
    {
        if (Data is { } data) return data;
        lock (_gate)
        {
            if (_data is { } other) return other;
            if (_compressed == null) return null;
            if (_again == null || !_again.TryGetTarget(out var again))
            {
                again = new T[Length];
                GeometryCompression.Expand(_compressed, again);
                (_again ??= new(again)).SetTarget(again);
                // A mesh over the expanded array is a variant of this one, not new geometry.
                Stores.Add(again, this);
            }
            Volatile.Write(ref _data, again);
            GeometryCompression.Later(this);
            return again;
        }
    }
    public override bool Resident => Data != null || Volatile.Read(ref _compressed) != null;
    public override void Release()
    {
        if (Dropped == null) return;
        lock (_gate)
        {
            _compressed = null;
            Volatile.Write(ref _data, null);
        }
    }
    public override void Compress()
    {
        // Browser builds have one thread, and stalling it would cost more than the memory.
        if (OperatingSystem.IsBrowser() || Dropped == null && !Compact || Data is not { } data) return;
        // An array that was only expanded for a reader still has its compressed form.
        var compressed = Volatile.Read(ref _compressed) ?? GeometryCompression.Compress(data);
        lock (_gate)
        {
            // A renderer can have uploaded and released it in the meantime.
            if (compressed == null || _data == null) return;
            (_again ??= new(data)).SetTarget(data);
            Volatile.Write(ref _compressed, compressed);
            Volatile.Write(ref _data, null);
        }
    }
}

/// <summary>What a mesh without a CPU copy can still do: read its data again, or say why it cannot.</summary>
internal sealed class DroppedGeometry(int vertices, int indices, string? name) : GeometryCompression.IWaiting
{
    private readonly object _gate = new();
    private readonly WeakReference<Vertex[]> _vertices = new(null!);
    private readonly WeakReference<uint[]> _indices = new(null!);
    // Readers index the arrays through the mesh, so a reload also stays for a moment.
    private (Vertex[], uint[])? _held;
    void GeometryCompression.IWaiting.Idle()
    {
        lock (_gate) _held = null;
    }
    public Func<(Vertex[] Vertices, uint[] Indices)>? Reload;
    /// <summary>For data derived from a dropped mesh: that mesh, which decides whether it can load again.</summary>
    public DroppedGeometry? Origin;
    public bool CanReload => Origin?.CanReload ?? Reload != null;

    /// <summary>A rig's weights cannot come back, so this always says why.</summary>
    public SkinWeights[] ReadWeights(string why = "Something needs") => throw Gone(why);

    private InvalidOperationException Gone(string why) =>
        new($"{why} the CPU copy of {(name == null ? "a mesh" : $"mesh '{name}'")} ({vertices} vertices), which Mesh.DropCpuCopy gave up. "
            + "Keep the copy, use a separate mesh for this work, or pass DropCpuCopy a function that loads it again.");

    /// <summary>The game's data again. The result stays shared while anything uses it, and for a moment longer.</summary>
    public (Vertex[] Vertices, uint[] Indices) Read(string why)
    {
        lock (_gate)
        {
            if (_held is { } held) return held;
            if (_vertices.TryGetTarget(out var heldVertices) && _indices.TryGetTarget(out var heldIndices))
                return (heldVertices, heldIndices);
            string mesh = name == null ? "a mesh" : $"mesh '{name}'";
            if (Reload == null) throw Gone(why);
            var (v, i) = Reload();
            if (v?.Length != vertices || i?.Length != indices)
                throw new InvalidOperationException($"Reloading {mesh} returned {v?.Length ?? 0} vertices and {i?.Length ?? 0} indices, "
                    + $"but the dropped copy had {vertices} and {indices}.");
            _vertices.SetTarget(v);
            _indices.SetTarget(i);
            _held = (v, i);
            GeometryCompression.Later(this);
            return (v, i);
        }
    }
}
