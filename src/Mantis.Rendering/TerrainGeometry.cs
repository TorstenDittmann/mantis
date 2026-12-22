using System.Numerics;
using Mantis.Core;

namespace Mantis.Rendering;

/// <summary>
/// Draws the resident tiles of a <see cref="Terrain"/>. Each tile picks the coarsest of six grids whose error stays
/// below the scene's <see cref="Scene.LodPixelError"/>. The edge of a tile uses only the vertices that its coarser
/// neighbor has, so tiles always meet in the same vertices and there are no cracks. Meshes are built when first
/// drawn and reused until the tile changes.
/// </summary>
public sealed class TerrainGeometry : IDisposable
{
    /// <summary>Grids per tile, with quads 1, 2, 4, 8, 16 and 32 cells wide.</summary>
    public const int Levels = 6;
    private const int Size = TerrainTile.Size, Stride = TerrainTile.Stride;

    private sealed class Entry
    {
        public readonly Vertex[]?[] Vertices = new Vertex[Levels][];
        public readonly float[] Errors = new float[Levels];
        public Vector3 Min, Max;
        public Batch Batch;
        public ShaderMaterial? Shading;
        public int Key = -1;
    }

    private readonly Terrain _terrain;
    private readonly Func<Vector3, Vector3, Vector4> _color;
    private readonly Dictionary<TerrainTile, Entry> _tiles = [];
    // Tiles with the same level and neighbors share their indices.
    private readonly Dictionary<int, uint[]> _indices = [];
    private bool _disposed;

    /// <summary>Draw with <see cref="Shading"/> or <see cref="Material"/> and no tint.</summary>
    public TerrainGeometry(Terrain terrain) : this(terrain, static (_, _) => Vector4.One) { }

    /// <param name="terrain">The terrain to draw.</param>
    /// <param name="color">Linear RGBA tint for a world position and its surface normal.</param>
    public TerrainGeometry(Terrain terrain, Func<Vector3, Vector3, Vector4> color)
    {
        ArgumentNullException.ThrowIfNull(terrain);
        ArgumentNullException.ThrowIfNull(color);
        _terrain = terrain;
        _color = color;
        terrain.Changed += Invalidate;
    }

    /// <summary>Material for every tile. Texture coordinates are world X and Z.</summary>
    public PbrMaterial? Material
    {
        get;
        set
        {
            field = value;
            Restyle();
        }
    }

    /// <summary>Project surface shader for every tile. Replaces <see cref="Material"/>.</summary>
    public ShaderMaterial? Shading
    {
        get;
        set
        {
            field = value;
            Restyle();
        }
    }

    /// <summary>
    /// Give <see cref="Shading"/> the shares of these materials. The surface shader has to declare a "2d" texture
    /// named weights. Each tile binds its own, with the first material in red, and instance colors hold what maps
    /// world X and Z into it: i.instance.zw + i.position.xz * i.instance.xy.
    /// </summary>
    public TerrainMaterials? Materials
    {
        get;
        set
        {
            field = value;
            Clear();
        }
    }

    /// <summary>Weights per terrain quad along one axis, from 1 to 4. More follow narrow paths better.</summary>
    public int WeightDetail
    {
        get;
        set
        {
            if (value is < 1 or > 4) throw new ArgumentOutOfRangeException(nameof(value), "Expected 1 to 4 weights per quad.");
            field = value;
            Clear();
        }
    } = 2;

    public int CachedTiles => _tiles.Count;

    /// <summary>Drop all cached meshes and weights, for example after changing what the color function or a mask returns.</summary>
    public void Clear() => _tiles.Clear();

    public void Dispose()
    {
        _disposed = true;
        _terrain.Changed -= Invalidate;
        Clear();
    }

    private void Restyle()
    {
        foreach (var entry in _tiles.Values) (entry.Key, entry.Shading) = (-1, null);
    }

    private void Invalidate(TerrainArea area)
    {
        if (!area.Edit)
        {
            _tiles.Remove(TerrainTile.FromQuad(area.X0, area.Z0));
            return;
        }
        // Normals and weights also depend on the samples next to a changed one.
        for (int z = (area.Z0 - 1) >> 5; z <= area.Z1 >> 5; z++)
            for (int x = (area.X0 - 1) >> 5; x <= area.X1 >> 5; x++) _tiles.Remove(new(x, z));
    }

    /// <summary>
    /// Append the tiles that the camera or the sun sees. Set the scene's camera, lighting and pixel error first, and
    /// pass the render size in pixels. Returns the number of triangles for the camera.
    /// </summary>
    public int AppendVisible(Scene scene, int width, int height)
    {
        ArgumentNullException.ThrowIfNull(scene);
        ObjectDisposedException.ThrowIf(_disposed, this);
        var projection = LodProjection.Create(scene.ViewProjection, width, height, scene.LodPixelError);
        int triangles = 0;
        foreach (var tile in _terrain.Tiles)
        {
            var entry = Get(tile);
            var passes = Geometry.Visible(entry.Min, entry.Max, scene.ViewProjection) ? RenderPass.Color : RenderPass.None;
            if (scene.VisibleToLight(entry.Min, entry.Max)) passes |= RenderPass.Shadow;
            if (passes == RenderPass.None) continue;
            var batch = Build(tile, entry, projection);
            scene.Batches.Add(batch with { Passes = passes });
            if ((passes & RenderPass.Color) != 0) triangles += batch.Mesh.Indices.Length / 3;
        }
        return triangles;
    }

    /// <summary>The grid a tile uses for a camera, from 0 for full detail to 5.</summary>
    public int Level(TerrainTile tile, in LodProjection projection)
    {
        if (!_terrain.Contains(tile)) throw new ArgumentException("The tile is not resident.", nameof(tile));
        var entry = Get(tile);
        float allowed = projection.AllowedError(new(entry.Min, entry.Max));
        int level = Levels - 1;
        while (level > 0 && entry.Errors[level] > allowed) level--;
        return level;
    }

    /// <summary>The mesh of a resident tile for a camera, with its edges matched to the resident neighbors.</summary>
    public Batch Get(TerrainTile tile, in LodProjection projection)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        return Build(tile, Get(tile), projection);
    }

    private Batch Build(TerrainTile tile, Entry entry, in LodProjection projection)
    {
        int level = Level(tile, projection), key = level;
        for (int side = 0; side < 4; side++)
        {
            var neighbor = new TerrainTile(tile.X + (side == 0 ? -1 : side == 1 ? 1 : 0), tile.Z + (side == 2 ? -1 : side == 3 ? 1 : 0));
            int other = _terrain.Contains(neighbor) ? Math.Max(level, Level(neighbor, projection)) : level;
            key = key * Levels + other;
        }
        if (entry.Key == key) return entry.Batch;
        if (!_indices.TryGetValue(key, out var indices)) _indices.Add(key, indices = Index(key));
        var origin = new Vector3((float)((double)tile.X * _terrain.TileSize), 0, (float)((double)tile.Z * _terrain.TileSize));
        var mesh = new Mesh(entry.Vertices[level] ??= Vertices(tile, 1 << level), indices) { Material = Material, Shading = Shade(tile, entry) };
        // Keep the instance array, because hosts recognize unchanged buffers by identity.
        var instances = entry.Batch.Instances ?? [new Instance(Matrix4x4.CreateTranslation(origin), Materials == null ? Vector4.One : WeightTransform(origin))];
        entry.Batch = new Batch(mesh, instances) { StaticTransforms = true };
        entry.Key = key;
        return entry.Batch;
    }

    // Weights lie on the tile's edges too, at the centers of the outer texels. Neighbors compute the same values there,
    // so filtering needs no border and leaves no seam.
    private Vector4 WeightTransform(Vector3 origin)
    {
        int quads = Size * WeightDetail, side = quads + 1;
        float scale = quads / (_terrain.TileSize * side);
        return new(scale, scale, .5f / side - origin.X * scale, .5f / side - origin.Z * scale);
    }

    private ShaderMaterial? Shade(TerrainTile tile, Entry entry)
    {
        if (Materials is not { } materials || Shading is not { } shading) return Shading;
        if (entry.Shading != null) return entry.Shading;
        int detail = WeightDetail, side = Size * detail + 1, at = 0;
        var samples = _terrain.Samples(tile);
        var pixels = new byte[side * side * 4];
        for (int z = 0; z < side; z++)
            for (int x = 0; x < side; x++)
            {
                int i = Math.Min(x / detail, Size - 1), j = Math.Min(z / detail, Size - 1);
                Terrain.Smooth(samples, i, j, (float)(x - i * detail) / detail, (float)(z - j * detail) / detail, _terrain.CellSize,
                    out float height, out var gradient);
                var weights = materials.Blend((float)((tile.X * Size + (double)x / detail) * _terrain.CellSize),
                    (float)((tile.Z * Size + (double)z / detail) * _terrain.CellSize), height, gradient.Length()) * 255 + new Vector4(.5f);
                for (int k = 0; k < 4; k++) pixels[at++] = (byte)weights[k];
            }
        var image = new Atlas(side, side, pixels);
        return entry.Shading = shading.With("weights", new TextureMap(image, 0, ClampToEdge, ClampToEdge, Linear, Linear));
    }

    private const int ClampToEdge = 33071, Linear = 9729;

    private Entry Get(TerrainTile tile)
    {
        if (_tiles.TryGetValue(tile, out var entry)) return entry;
        var (low, high) = _terrain.Range(tile);
        float size = _terrain.TileSize, x = (float)((double)tile.X * size), z = (float)((double)tile.Z * size);
        entry = new() { Min = new(x, low, z), Max = new(x + size, high, z + size) };
        Measure(_terrain.Samples(tile), entry.Errors);
        _tiles.Add(tile, entry);
        return entry;
    }

    // The largest height difference between the full grid and each coarser one. Both split their quads along the same
    // diagonal direction, so the largest difference lies on a sample.
    private static void Measure(ReadOnlySpan<float> samples, float[] errors)
    {
        for (int level = 1; level < Levels; level++)
        {
            int step = 1 << level;
            float error = errors[level - 1];
            for (int z = 0; z <= Size; z++)
                for (int x = 0; x <= Size; x++)
                {
                    int x0 = Math.Min(x & -step, Size - step), z0 = Math.Min(z & -step, Size - step);
                    float fx = (x - x0) / (float)step, fz = (z - z0) / (float)step;
                    float h00 = At(samples, x0, z0), h11 = At(samples, x0 + step, z0 + step);
                    float h = fx >= fz ? h00 + fx * (At(samples, x0 + step, z0) - h00) + fz * (h11 - At(samples, x0 + step, z0))
                        : h00 + fz * (At(samples, x0, z0 + step) - h00) + fx * (h11 - At(samples, x0, z0 + step));
                    error = MathF.Max(error, MathF.Abs(h - At(samples, x, z)));
                }
            errors[level] = error;
        }
    }

    private static float At(ReadOnlySpan<float> samples, int x, int z) => samples[(z + 1) * Stride + x + 1];

    private Vertex[] Vertices(TerrainTile tile, int step)
    {
        var samples = _terrain.Samples(tile);
        float cell = _terrain.CellSize;
        int side = Size / step + 1;
        var vertices = new Vertex[side * side];
        for (int z = 0; z < side; z++)
            for (int x = 0; x < side; x++)
            {
                int i = x * step, j = z * step;
                var position = new Vector3(i * cell, At(samples, i, j), j * cell);
                // Every grid takes its normals from the full samples, so shared vertices are lit alike.
                var normal = Vector3.Normalize(new(At(samples, i - 1, j) - At(samples, i + 1, j), 2 * cell,
                    At(samples, i, j - 1) - At(samples, i, j + 1)));
                var world = new Vector3((tile.X * Size + i) * cell, position.Y, (tile.Z * Size + j) * cell);
                vertices[z * side + x] = new(position, normal, _color(world, normal), new(world.X, world.Z));
            }
        return vertices;
    }

    private static uint[] Index(int key)
    {
        Span<int> sides = stackalloc int[4];
        for (int i = 3; i >= 0; i--, key /= Levels) sides[i] = key % Levels;
        int level = key, quads = Size >> level;
        var indices = new List<uint>(quads * quads * 6);
        for (int z = 0; z < quads; z++)
            for (int x = 0; x < quads; x++)
            {
                uint a = Corner(x, z, sides), b = Corner(x + 1, z, sides), c = Corner(x, z + 1, sides), d = Corner(x + 1, z + 1, sides);
                Add(a, d, b);
                Add(a, c, d);
            }
        return [.. indices];

        // Move an edge vertex that the coarser neighbor does not have back to the last one that it has. The triangles
        // that collapse disappear and the others close the gap.
        uint Corner(int x, int z, ReadOnlySpan<int> sides)
        {
            if (x == 0) z &= -1 << (sides[0] - level);
            else if (x == quads) z &= -1 << (sides[1] - level);
            if (z == 0) x &= -1 << (sides[2] - level);
            else if (z == quads) x &= -1 << (sides[3] - level);
            return (uint)(z * (quads + 1) + x);
        }

        void Add(uint a, uint b, uint c)
        {
            if (a != b && b != c && a != c) indices.AddRange([a, b, c]);
        }
    }
}
