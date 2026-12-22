using System.Numerics;

namespace Mantis.Rendering;

/// <summary>
/// Geometry that stays in storage until something draws or reads it. Make a <see cref="Mesh"/> from it, and share one
/// StoredGeometry between material variants. With <see cref="Scene.Details"/> the renderer loads it in the background
/// and draws <see cref="Mesh.Standby"/> meanwhile. See docs/detail-streaming.md.
/// </summary>
public sealed class StoredGeometry
{
    private readonly Func<CancellationToken, (Vertex[] Vertices, uint[] Indices)> _load;
    internal readonly GeometryStore<Vertex> Vertices;
    internal readonly GeometryStore<uint> Indices;

    /// <param name="vertexCount">Exact number of vertices that load returns.</param>
    /// <param name="indexCount">Exact number of indices, three per triangle.</param>
    /// <param name="bounds">A box in mesh coordinates that holds every vertex. Culling uses it before the data is there.</param>
    /// <param name="load">
    /// Reads the data. Must return equal new arrays each time and may run on any thread, also on several at once. It
    /// should stop with an OperationCanceledException when its token asks for it.
    /// </param>
    /// <param name="name">What errors call it, for example a file.</param>
    public StoredGeometry(int vertexCount, int indexCount, BatchBounds bounds,
        Func<CancellationToken, (Vertex[] Vertices, uint[] Indices)> load, string? name = null)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(vertexCount);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(indexCount);
        if (indexCount % 3 != 0) throw new ArgumentException("Expected three indices per triangle.", nameof(indexCount));
        if (!ResidentScene.Valid(bounds)) throw new ArgumentException("Expected finite ordered bounds.", nameof(bounds));
        ArgumentNullException.ThrowIfNull(load);
        (VertexCount, IndexCount, Bounds, _load, Name) = (vertexCount, indexCount, bounds, load, name);
        Vertices = new(vertexCount);
        Indices = new(indexCount);
        // From here on it behaves like a mesh that gave up its CPU copy and can load it again.
        Vertices.Dropped = Indices.Dropped = new DroppedGeometry(vertexCount, indexCount, name) { Reload = () => Load(default) };
        InstanceBlocks.Remember(Vertices, bounds);
    }

    public int VertexCount { get; }
    public int IndexCount { get; }
    public BatchBounds Bounds { get; }
    public string? Name { get; }

    /// <summary>Bytes of the arrays that load returns.</summary>
    internal long ArrayBytes => (long)VertexCount * System.Runtime.CompilerServices.Unsafe.SizeOf<Vertex>() + (long)IndexCount * sizeof(uint);

    internal (Vertex[] Vertices, uint[] Indices) Load(CancellationToken token)
    {
        var (vertices, indices) = _load(token);
        if (vertices?.Length != VertexCount || indices?.Length != IndexCount)
            throw new InvalidDataException($"Loading {Name ?? "stored geometry"} returned {vertices?.Length ?? 0} vertices and "
                + $"{indices?.Length ?? 0} indices instead of {VertexCount} and {IndexCount}.");
        foreach (uint index in indices)
            if (index >= (uint)vertices.Length) throw new InvalidDataException($"{Name ?? "Stored geometry"} has an index outside its vertices.");
        foreach (ref readonly var vertex in vertices.AsSpan())
            if (Vector3.Clamp(vertex.Position, Bounds.Min, Bounds.Max) != vertex.Position)
                throw new InvalidDataException($"{Name ?? "Stored geometry"} has a vertex outside its bounds.");
        return (vertices, indices);
    }
}

/// <summary>
/// The sharper levels of a prepared texture, which stay in storage. Give them to an <see cref="Atlas"/> together with a
/// preview that holds the remaining levels. With <see cref="Scene.Details"/> the renderer loads the levels that the
/// view needs. Without it the image shows its preview.
/// </summary>
public sealed class StoredLevels
{
    private readonly Func<TextureFormat, int, int, CancellationToken, byte[]> _load;

    /// <param name="width">Width of the sharpest level, in texels.</param>
    /// <param name="height">Height of the sharpest level.</param>
    /// <param name="span">
    /// World units that the whole image covers at an instance scale of one, for example the distance between two repeats
    /// of a bark texture. It decides which level a distance needs. Meshes that share the image share this value, so
    /// give the largest one.
    /// </param>
    /// <param name="load">
    /// Reads consecutive levels in one encoding of the preview: the encoding, the first level with zero as the sharpest,
    /// the number of levels, and a token to stop with. May run on any thread.
    /// </param>
    /// <param name="name">What errors call it, for example a file.</param>
    public StoredLevels(int width, int height, float span, Func<TextureFormat, int, int, CancellationToken, byte[]> load, string? name = null)
    {
        if (width is < 1 or > PreparedTexture.MaxSize) throw new ArgumentOutOfRangeException(nameof(width));
        if (height is < 1 or > PreparedTexture.MaxSize) throw new ArgumentOutOfRangeException(nameof(height));
        if (!(span > 0 && float.IsFinite(span))) throw new ArgumentOutOfRangeException(nameof(span));
        ArgumentNullException.ThrowIfNull(load);
        (Width, Height, Span, _load, Name) = (width, height, span, load, name);
    }

    public int Width { get; }
    public int Height { get; }
    public float Span { get; }
    public string? Name { get; }
    /// <summary>Levels of the complete image, down to one texel.</summary>
    public int Levels => PreparedTexture.LevelCount(Width, Height);

    internal void Check(PreparedTexture preview)
    {
        int drop = Levels - preview.Levels;
        if (drop <= 0 || Math.Max(1, Width >> drop) != preview.Width || Math.Max(1, Height >> drop) != preview.Height)
            throw new ArgumentException("The preview must hold the last levels of the stored image.");
    }

    // The preview with the levels before it, so that it has this many.
    internal PreparedTexture Load(PreparedTexture preview, TextureFormat format, int levels, CancellationToken token)
    {
        int first = Levels - levels, count = levels - preview.Levels;
        var bytes = _load(format, first, count, token) ?? throw new InvalidDataException($"Loading {Name ?? "stored levels"} returned nothing.");
        try { return preview.RestoreLevels(format, Math.Max(1, Width >> first), Math.Max(1, Height >> first), bytes); }
        catch (InvalidDataException error)
        {
            throw new InvalidDataException($"Loading {Name ?? "stored levels"} returned {bytes.Length} bytes for levels {first} to {first + count - 1}. {error.Message}", error);
        }
    }

    // How many levels the closest surface needs when its image covers this many pixels.
    internal int LevelsFor(float pixels, int least)
    {
        int size = Math.Max(Width, Height);
        if (!(pixels < size)) return Levels;
        // One level more than the exact one, because filtering reads between the two next to it.
        int needed = 2 + (int)MathF.Ceiling(MathF.Log2(MathF.Max(pixels, 1)));
        return Math.Clamp(needed, least, Levels);
    }
}
