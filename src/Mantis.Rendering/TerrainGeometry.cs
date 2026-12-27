using System.Buffers;
using System.Numerics;
using System.Runtime.InteropServices;
using System.Runtime.Intrinsics;
using Mantis.Core;

namespace Mantis.Rendering;

/// <summary>
/// Draws the resident tiles of a <see cref="Terrain"/>. Each tile picks the coarsest of six grids whose error stays
/// below the scene's <see cref="Scene.LodPixelError"/>. The edge of a tile uses only the vertices that its coarser
/// neighbor has, so tiles always meet in the same vertices and there are no cracks. Before a tile changes its grid, its
/// vertices move to where the next grid has its surface, so the change does not show. Shadows come from grids that do
/// not depend on the camera.
/// </summary>
public sealed class TerrainGeometry : IDisposable
{
    /// <summary>Grids per tile, with quads 1, 2, 4, 8, 16 and 32 cells wide.</summary>
    public const int Levels = 6;
    private const int Size = TerrainTile.Size, Stride = TerrainTile.Stride;
    // Vertices move in this many steps, each at most a sixteenth of the allowed error. A tile between two grids gets new
    // vertices only when it reaches another step.
    private const int Steps = 16;

    private sealed class Entry
    {
        public readonly Vertex[]?[] Vertices = new Vertex[Levels][];
        /// <summary>The height error of each grid, and what counts for the camera, which may mind colors too.</summary>
        public readonly float[] Errors = new float[Levels], Seen = new float[Levels];
        public Vector3 Min, Max;
        public readonly Drawn Color = new(), Shadow = new();
        public Instance[]? Instances, Sunk;
        public ShaderMaterial? Shading, Preview;
        public TextureMap? Prefetched;
        public bool Pinned, Visible, Casting;
    }

    // What a tile last drew, and the grids of itself and its neighbors that it was made for.
    private sealed class Drawn
    {
        public Batch Batch;
        public long Key = -1;
        public long Selection, Built;
        public int Step;
        // The last mesh between two grids and the picture that showed this one. The next picture writes into its vertices again.
        public Mesh? Moving;
        public long Picture;
    }

    private readonly Terrain _terrain;
    private readonly Func<Vector3, Vector3, Vector4> _color;
    private readonly Dictionary<TerrainTile, Entry> _tiles = [];
    private readonly Dictionary<TerrainTile, ShaderMaterial> _previous = [];
    // Tiles with the same level and neighbors share their indices.
    private readonly Dictionary<int, uint[]> _indices = [];
    private bool _disposed;
    private long _selection;
    private (Matrix4x4 View, int Width, int Height, float Error, float Shadow)? _lastGrid;
    private bool _sameGrid;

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

    /// <summary>
    /// Make new tiles on all processors. For a loading screen or a cut, which shows many of them at once. The color and the
    /// masks of <see cref="Materials"/> have to allow calls from several threads.
    /// </summary>
    public bool Together { get; set; }

    /// <summary>
    /// Weights per terrain quad along one axis, from 1 to 4. More follow narrow paths better.
    /// <see cref="SetWeightDetail"/> changes it for single tiles.
    /// </summary>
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

    private readonly Dictionary<TerrainTile, int> _weightDetails = [];

    /// <summary>
    /// Give one tile its own number of weights per quad, from 1 to 16, for example where a narrow track crosses it. Null
    /// goes back to <see cref="WeightDetail"/>. <see cref="Terrain.TilesAlong"/> finds the tiles of a path. A tile may
    /// leave the terrain and come back. Where a neighbor has fewer, the shared edge takes the neighbor's, and no seam
    /// shows if one number is a multiple of the other. The memory grows with the square: 16 take 1.4 MB, 2 take 23 KB.
    /// </summary>
    public void SetWeightDetail(TerrainTile tile, int? detail)
    {
        if (detail is < 1 or > 16) throw new ArgumentOutOfRangeException(nameof(detail), "Expected 1 to 16 weights per quad, or null.");
        int before = DetailOf(tile);
        if (detail is { } own) _weightDetails[tile] = own;
        else _weightDetails.Remove(tile);
        if (DetailOf(tile) == before) return;
        foreach (var (x, z) in (ReadOnlySpan<(int, int)>)[(0, 0), (-1, 0), (1, 0), (0, -1), (0, 1)])
        {
            var affected = new TerrainTile(tile.X + x, tile.Z + z);
            if (Preparing == affected) CancelWeights();
            _previous.Remove(affected);
            if (_tiles.TryGetValue(affected, out var entry))
            {
                entry.Color.Key = entry.Shadow.Key = -1;
                entry.Shading = entry.Preview = null;
                entry.Instances = entry.Sunk = null;
                entry.Prefetched = null;
            }
        }
    }

    private int DetailOf(TerrainTile tile) => _weightDetails.TryGetValue(tile, out int detail) ? detail : WeightDetail;

    /// <summary>
    /// Largest height error in world units of the grids that cast shadows. They are the same wherever the camera is, so
    /// shadows hold still and the sun's maps can be reused. They lie lower by this much, so that a coarse one never darkens
    /// the ground it stands for.
    /// </summary>
    public float ShadowError
    {
        get;
        set
        {
            if (!(value >= 0 && float.IsFinite(value))) throw new ArgumentOutOfRangeException(nameof(value));
            if (field == value) return;
            field = value;
            foreach (var entry in _tiles.Values) (entry.Shadow.Key, entry.Sunk) = (-1, null);
        }
    } = .02f;

    /// <summary>
    /// How much the colors of the constructor's function count when a tile picks its grid, from 0 for not at all. A coarser
    /// grid moves the edge between two colors, for example along a painted path on level ground. At 1, an edge between black
    /// and white that moves by one unit counts as a height error of one unit, and fainter edges count less. Finer grids
    /// then reach further out, so set it only where the colors have edges worth keeping.
    /// </summary>
    public float ColorDetail
    {
        get;
        set
        {
            if (!(value >= 0 && float.IsFinite(value))) throw new ArgumentOutOfRangeException(nameof(value));
            if (field == value) return;
            field = value;
            Clear();
        }
    }

    private readonly HashSet<TerrainTile> _pinned = [];

    /// <summary>
    /// Draw a tile with its full grid at any distance, until it is unpinned. Use it under <see cref="DecalSet">decals</see>
    /// and thin meshes laid on the ground, which a coarser grid would cover or leave in the air. An edge still follows a
    /// coarser neighbor, so pin both tiles where something crosses it. A pinned tile may leave the terrain and come back.
    /// </summary>
    public void Pin(TerrainTile tile, bool pinned = true)
    {
        _lastGrid = null;
        if ((pinned ? _pinned.Add(tile) : _pinned.Remove(tile)) && _tiles.TryGetValue(tile, out var entry)) entry.Pinned = pinned;
    }

    public int CachedTiles => _tiles.Count;

    /// <summary>Drop all cached meshes and weights, for example after changing what the color function or a mask returns.</summary>
    public void Clear()
    {
        CancelWeights();
        _tiles.Clear();
        _previous.Clear();
        Waiting = 0;
    }

    public void Dispose()
    {
        _disposed = true;
        _terrain.Changed -= Invalidate;
        Clear();
    }

    private void Restyle()
    {
        CancelWeights();
        _base = null;
        _previous.Clear();
        foreach (var entry in _tiles.Values) (entry.Color.Key, entry.Shadow.Key, entry.Shading, entry.Preview) = (-1, -1, null, null);
    }

    private void Invalidate(TerrainArea area)
    {
        _lastGrid = null;
        if (!area.Edit)
        {
            var tile = TerrainTile.FromQuad(area.X0, area.Z0);
            if (Preparing == tile) CancelWeights();
            _tiles.Remove(tile);
            _previous.Remove(tile);
            return;
        }
        // Normals and weights also depend on the samples next to a changed one.
        for (int z = (area.Z0 - 1) >> 5; z <= area.Z1 >> 5; z++)
            for (int x = (area.X0 - 1) >> 5; x <= area.X1 >> 5; x++)
            {
                var tile = new TerrainTile(x, z);
                if (Preparing == tile) CancelWeights();
                // Rebuild the mesh immediately. The last complete weights still cover the new grid.
                if (_tiles.Remove(tile, out var old) && (old.Shading ?? old.Preview) is { } previous)
                    _previous[tile] = previous;
            }
    }

    /// <summary>
    /// Append the tiles that the camera or the sun sees. Set the scene's camera, lighting, live reflections and pixel error first, and
    /// pass the render size in pixels. Returns the number of triangles for the camera.
    /// </summary>
    public int AppendVisible(Scene scene, int width, int height) => AppendVisible(scene, width, height, null);

    // Leave out the tiles that something else draws in this frame.
    internal int AppendVisible(Scene scene, int width, int height, HashSet<TerrainTile>? without)
    {
        _selection++;
        _replaced = without;
        // An unmoved camera with the same neighbors can keep its four edge steps.
        var grid = (scene.ViewProjection, width, height, scene.LodPixelError, ShadowError);
        _sameGrid = without == null && _lastGrid == grid;
        _lastGrid = without == null ? grid : null;
        ArgumentNullException.ThrowIfNull(scene);
        ObjectDisposedException.ThrowIf(_disposed, this);
        var projection = LodProjection.Create(scene.ViewProjection, width, height, scene.LodPixelError);
        Waiting = 0;
        if (Together) MakeTogether(scene);
        bool live = scene.Details is { Wait: false } && Materials != null && Shading != null;
        if (live) StreamWeights(scene, without, scene.Details!, width, height);
        else CancelWeights();
        var prepared = live ? null : PrepareWeights(scene, without);
        int triangles = 0, next = 0;
        foreach (var tile in _terrain.Tiles)
        {
            if (without?.Contains(tile) == true) continue;
            var entry = Get(tile);
            var weights = prepared != null && next < prepared.Count && prepared[next].Grid.Tile == tile ? prepared[next++] : null;
            if (live ? entry.Visible : Geometry.Visible(entry.Min, entry.Max, scene.ViewProjection) || scene.Reflects(entry.Min, entry.Max))
            {
                var batch = Build(tile, entry, entry.Color, projection, weights, live);
                scene.Batches.Add(batch with { Passes = RenderPass.Color });
                triangles += batch.Mesh.IndexCount / 3;
            }
            if (live ? entry.Casting : scene.VisibleToLight(entry.Min, entry.Max))
                scene.Batches.Add(Build(tile, entry, entry.Shadow, null, weights, live) with { Passes = RenderPass.Shadow });
        }
        return triangles;
    }

    /// <summary>The grid a tile uses for a camera, from 0 for full detail to 5.</summary>
    public int Level(TerrainTile tile, in LodProjection projection)
    {
        if (!_terrain.Contains(tile)) throw new ArgumentException("The tile is not resident.", nameof(tile));
        return Step(tile, Get(tile), projection) / Steps;
    }

    private HashSet<TerrainTile>? _replaced;

    // What stands in for a tile meets the full grid of the tiles around it.
    private bool BesideReplaced(TerrainTile tile)
    {
        if (_replaced is not { Count: > 0 } replaced) return false;
        return replaced.Contains(tile) || replaced.Contains(new(tile.X - 1, tile.Z)) || replaced.Contains(new(tile.X + 1, tile.Z))
            || replaced.Contains(new(tile.X, tile.Z - 1)) || replaced.Contains(new(tile.X, tile.Z + 1));
    }

    // The grid in steps: how far the vertices have moved towards the next one is the rest. Null stands for the shadows.
    // Four neighbors need the same step. Keep each pass's selection for just this call.
    private int SelectedStep(TerrainTile tile, Entry entry, in LodProjection? projection)
    {
        var pass = projection == null ? entry.Shadow : entry.Color;
        if (pass.Selection != _selection)
        {
            pass.Step = Step(tile, entry, projection);
            pass.Selection = _selection;
        }
        return pass.Step;
    }

    private int Step(TerrainTile tile, Entry entry, in LodProjection? projection)
    {
        if (entry.Pinned || BesideReplaced(tile)) return 0;
        float allowed = projection?.AllowedError(new(entry.Min, entry.Max)) ?? ShadowError;
        int level = Levels - 1;
        var errors = projection == null ? entry.Errors : entry.Seen;
        while (level > 0 && errors[level] > allowed) level--;
        if (projection == null || level == Levels - 1) return level * Steps;
        // Moving that part of the way adds the same part of the next grid's error, which stays below the allowed one.
        float next = errors[level + 1], from = MathF.Max(next / 2, errors[level]);
        return level * Steps + Math.Clamp((int)((allowed - from) / (next - from) * Steps), 0, Steps - 1);
    }

    /// <summary>The mesh of a resident tile for a camera, with its edges matched to the resident neighbors.</summary>
    public Batch Get(TerrainTile tile, in LodProjection projection)
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        var entry = Get(tile);
        _selection++;
        _lastGrid = null;
        _sameGrid = false;
        return Build(tile, entry, entry.Color, projection);
    }

    private Batch Build(TerrainTile tile, Entry entry, Drawn drawn, in LodProjection? projection, WeightJob? weights = null, bool live = false)
    {
        if (_sameGrid && drawn.Built == _selection - 1 && drawn.Key >= 0 && (live || entry.Shading != null))
        {
            drawn.Built = _selection;
            drawn.Picture = InstanceBlocks.Pictures;
            return drawn.Batch;
        }
        int step = SelectedStep(tile, entry, projection), level = step / Steps, shape = level;
        long key = step;
        Span<int> sides = stackalloc int[4];
        bool moved = step % Steps != 0;
        float above = 0;
        for (int side = 0; side < 4; side++)
        {
            var neighbor = new TerrainTile(tile.X + (side == 0 ? -1 : side == 1 ? 1 : 0), tile.Z + (side == 2 ? -1 : side == 3 ? 1 : 0));
            // Both tiles of an edge take the same step there.
            int other = sides[side] = _terrain.Contains(neighbor) ? Math.Max(step, SelectedStep(neighbor, Get(neighbor), projection)) : step;
            if (other / Steps > level) above = MathF.Max(above, Get(neighbor).Errors[other / Steps]);
            key = key * (Levels * Steps) + other;
            shape = shape * Levels + other / Steps;
            moved |= other % Steps != 0;
        }
        if (!live && entry.Shading == null && Materials != null && Shading != null) Shade(tile, entry, weights);
        if (drawn.Key == key)
        {
            drawn.Built = _selection;
            drawn.Picture = InstanceBlocks.Pictures;
            return drawn.Batch;
        }
        if (!_indices.TryGetValue(shape, out var indices)) _indices.Add(shape, indices = Index(shape));
        var origin = new Vector3((float)((double)tile.X * _terrain.TileSize), 0, (float)((double)tile.Z * _terrain.TileSize));
        var vertices = entry.Vertices[level] ??= Vertices(tile, 1 << level);
        var shading = live ? entry.Shading ?? entry.Preview ?? BaseMaterial() : entry.Shading ?? Shading;
        if (moved)
        {
            // A walk moves some tiles in every picture, and their vertices are some of the largest arrays of a frame.
            var last = drawn.Picture < InstanceBlocks.Pictures && drawn.Moving?.Vertices is { } used && used.Length == vertices.Length ? used : null;
            Move(vertices, step, sides, last ??= new Vertex[vertices.Length]);
            vertices = last;
        }
        var mesh = moved && drawn.Moving is { } same && same.Vertices == vertices && same.Indices == indices && same.Shading == shading && same.Material == Material
            ? same : new Mesh(vertices, indices) { Material = Material, Shading = shading };
        mesh.VertexStore.Morphs = mesh.VertexStore.Still = true;
        if (moved) drawn.Moving = mesh;
        // These vertices last for a few frames. Hosts spend no time on packing or sorting ones that change.
        if (moved) mesh.MarkVerticesChanged();
        // Keep the instance array, because hosts recognize unchanged buffers by identity.
        entry.Instances ??= [new Instance(Matrix4x4.CreateTranslation(origin), Materials == null ? Vector4.One : WeightTransform(origin, DetailOf(tile)))];
        // A grid that stands above the ground in places would throw shadows on it there. Lower by its error, it never does.
        var instances = projection != null ? entry.Instances : entry.Sunk ??= [new Instance(Matrix4x4.CreateTranslation(origin - Vector3.UnitY * ShadowError), entry.Instances[0].Color)];
        drawn.Batch = new Batch(mesh, instances) { StaticTransforms = true, HeightError = projection != null ? entry.Errors[level] + above : 0 };
        drawn.Built = _selection;
        drawn.Key = key;
        drawn.Picture = InstanceBlocks.Pictures;
        return drawn.Batch;
    }

    /// <summary>What a mesh that stands in for a part of a tile needs to look like it. Its vertices are relative to the tile's corner.</summary>
    internal (ShaderMaterial? Shading, Instance[] Instances) Look(TerrainTile tile)
    {
        var entry = Get(tile);
        var origin = new Vector3((float)((double)tile.X * _terrain.TileSize), 0, (float)((double)tile.Z * _terrain.TileSize));
        entry.Instances ??= [new Instance(Matrix4x4.CreateTranslation(origin), Materials == null ? Vector4.One : WeightTransform(origin, DetailOf(tile)))];
        return (Shade(tile, entry), entry.Instances);
    }

    internal Vector4 ColorAt(Vector3 position, Vector3 normal) => _color(position, normal);
    internal Terrain Terrain => _terrain;

    // Move the vertices that the next grid does not have onto its surface. On an edge they slide along it to the vertex
    // where Index joins them once the edge changes its grid, and both tiles do the same there.
    private static void Move(Vertex[] grid, int step, ReadOnlySpan<int> sides, Vertex[] moved)
    {
        int level = step / Steps, quads = Size >> level;
        float part = (float)(step % Steps) / Steps;
        for (int z = 0; z <= quads; z++)
            for (int x = 0; x <= quads; x++)
            {
                var vertex = Edge(x, z, sides);
                if (part > 0 && x > 0 && z > 0 && x < quads && z < quads && ((x | z) & 1) != 0)
                    // The next grid splits its quads along the same diagonal, so the middle lies between two of its corners.
                    vertex = Mix(vertex, Mix(Edge(x & -2, z & -2, sides), Edge(x + 1 & -2, z + 1 & -2, sides), .5f), part);
                moved[z * (quads + 1) + x] = vertex;
            }

        Vertex Edge(int x, int z, ReadOnlySpan<int> sides)
        {
            int row = quads + 1;
            if (z != 0 && z != quads && (x == 0 || x == quads)) return Slide(x, row, z, sides[x == 0 ? 0 : 1]);
            if (x != 0 && x != quads && (z == 0 || z == quads)) return Slide(z * row, 1, x, sides[z == 0 ? 2 : 3]);
            return grid[z * row + x];
        }

        // The vertex at a place along an edge, joined like Index does and on its way to the one before it.
        Vertex Slide(int start, int stride, int at, int edge)
        {
            int span = 1 << (edge / Steps - level);
            at &= -span;
            var vertex = grid[start + at * stride];
            return (at & span) == 0 ? vertex : Mix(vertex, grid[start + (at - span) * stride], (float)(edge % Steps) / Steps);
        }
    }

    // The normal has the direction that a triangle has between its corners. A vertex that has not moved yet stays the same to the last bit, because its neighbor may read it from the grid.
    private static Vertex Mix(in Vertex a, in Vertex b, float t) => t == 0 ? a : new(Vector3.Lerp(a.Position, b.Position, t),
        Vector3.Normalize(Vector3.Lerp(a.Normal, b.Normal, t)), Vector4.Lerp(a.Color, b.Color, t), Vector2.Lerp(a.UV, b.UV, t));

    // Weights lie on the tile's edges too, at the centers of the outer texels. Neighbors compute the same values there,
    // so filtering needs no border and leaves no seam.
    private Vector4 WeightTransform(Vector3 origin, int detail)
    {
        int quads = Size * detail, side = quads + 1;
        float scale = quads / (_terrain.TileSize * side);
        return new(scale, scale, .5f / side - origin.X * scale, .5f / side - origin.Z * scale);
    }

    // The parallel loop joins before the simulation resumes, so it can borrow the tile's heights.
    // Only the calling thread touches terrain, mesh caches and vertex color callbacks.
    private readonly record struct WeightGrid(TerrainTile Tile, ReadOnlyMemory<float> Samples, float Cell,
        int Detail, int Left, int Right, int Top, int Bottom);

    private WeightGrid Grid(TerrainTile tile) => new(tile, _terrain.BorrowSamples(tile), _terrain.CellSize, DetailOf(tile),
        DetailOf(new(tile.X - 1, tile.Z)), DetailOf(new(tile.X + 1, tile.Z)),
        DetailOf(new(tile.X, tile.Z - 1)), DetailOf(new(tile.X, tile.Z + 1)));

    private sealed class WeightJob(WeightGrid grid)
    {
        public readonly WeightGrid Grid = grid;
        public TextureMap? Map;
        public Exception? Error;
    }

    private List<WeightJob>? PrepareWeights(Scene scene, HashSet<TerrainTile>? without)
    {
        if (Materials is not { ParallelMasks: true } materials || Shading == null ||
            OperatingSystem.IsBrowser() || Environment.ProcessorCount < 2) return null;
        List<WeightJob>? jobs = null;
        foreach (var tile in _terrain.Tiles)
        {
            if (without?.Contains(tile) == true || _tiles.TryGetValue(tile, out var entry) && (entry.Shading != null || entry.Prefetched != null)) continue;
            var (min, max) = entry == null ? Bounds(tile) : (entry.Min, entry.Max);
            if (Geometry.Visible(min, max, scene.ViewProjection) || scene.Reflects(min, max) || scene.VisibleToLight(min, max))
                (jobs ??= []).Add(new(Grid(tile)));
        }
        if (jobs is not { Count: > 1 }) return null;
        Compute(jobs, materials);
        return jobs;

        static void Compute(List<WeightJob> jobs, TerrainMaterials materials)
        {
            var options = new ParallelOptions { MaxDegreeOfParallelism = Math.Min(Environment.ProcessorCount, 8) };
            Parallel.For(0, jobs.Count, options, (i, loop) =>
            {
                var job = jobs[i];
                try { job.Map = MakeWeights(job.Grid, materials); }
                catch (Exception error)
                {
                    // Finish earlier tiles. Shade publishes maps and reports the first failure in draw order.
                    job.Error = error;
                    loop.Break();
                }
            });
        }
    }

    private ShaderMaterial? Shade(TerrainTile tile, Entry entry, WeightJob? weights = null)
    {
        if (Materials is not { } materials || Shading is not { } shading) return Shading;
        if (entry.Shading != null) return entry.Shading;
        if (weights?.Error is { } error) System.Runtime.ExceptionServices.ExceptionDispatchInfo.Throw(error);
        if (Preparing == tile) CancelWeights();
        var map = weights?.Map ?? entry.Prefetched ?? MakeWeights(Grid(tile), materials);
        entry.Prefetched = null;
        entry.Preview = null;
        entry.Color.Key = entry.Shadow.Key = -1;
        return entry.Shading = shading.With("weights", map);
    }

    /// <summary>Camera, reflection and shadow tiles still drawing a preview after the last live call.</summary>
    public int Waiting { get; private set; }

    private ShaderMaterial? _base;
    private ShaderMaterial BaseMaterial() => _base ??= Shading!.With("weights",
        new TextureMap(new Atlas(1, 1, [255, 0, 0, 0]), 0, ClampToEdge, ClampToEdge));

    /// <summary>Let one live weight map run across frames on a worker. Requires ParallelMasks.
    /// Mask callbacks must be safe to overlap simulation. The browser always uses the owner thread.</summary>
    public bool Background { get; init; }

    private WeightBuilder? _building;
    private Task<WeightJob>? _worker;
    private TerrainTile _working;
    private CancellationTokenSource? _stop;
    private TerrainTile? Preparing => _stop != null ? _working : _building?.Grid.Tile;
    private readonly List<(int Priority, float Distance, TerrainTile Tile)> _wanted = [];

    private void CancelWeights()
    {
        _building?.Dispose();
        _building = null;
        _stop?.Cancel();
        _stop?.Dispose();
        _stop = null;
        // Keep the slot charged until a cancelled callback returns.
        if (_worker is { IsCompleted: true }) _worker = null;
    }

    private void StartWeights(WeightGrid grid, TerrainMaterials materials)
    {
        _working = grid.Tile;
        _stop = new();
        var token = _stop.Token;
        _worker = Task.Run(() =>
        {
            var job = new WeightJob(grid);
            try
            {
                using var builder = new WeightBuilder(grid, materials);
                while (!token.IsCancellationRequested)
                {
                    int chunk = 2048;
                    if (!builder.Advance(ref chunk)) continue;
                    job.Map = builder.Finish();
                    break;
                }
            }
            catch (Exception error) { job.Error = error; }
            return job;
        });
    }

    // Only one unfinished map holds scratch space, even at detail 16. Prefer it on ties.
    private void StreamWeights(Scene scene, HashSet<TerrainTile>? without, DetailStream stream, int width, int height)
    {
        if (_worker is { IsCompleted: true } finished)
        {
            var job = finished.GetAwaiter().GetResult();
            bool publish = _stop != null;
            CancelWeights();
            if (publish)
            {
                if (job.Error != null) System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(job.Error).Throw();
                _tiles[job.Grid.Tile].Prefetched = job.Map;
            }
        }
        _wanted.Clear();
        Vector3 eye = scene.Lighting?.EyeTime.AsVector3() ?? default;
        var margin = new Vector3(stream.Ahead);
        foreach (var tile in _terrain.Tiles)
        {
            if (without?.Contains(tile) == true) continue;
            var entry = Get(tile);
            var (min, max) = (entry.Min, entry.Max);
            entry.Visible = Geometry.Visible(min, max, scene.ViewProjection) || scene.Reflects(min, max);
            entry.Casting = scene.VisibleToLight(min, max);
            if (entry.Shading != null) continue;
            int priority = entry.Visible ? 0 : entry.Casting ? 1 : 2;
            if (priority < 2) Waiting++;
            else if (entry.Prefetched != null) continue;
            else if (stream.TerrainPrefetch is not { } future ||
                !(Geometry.Visible(min, max, future.ViewProjection) || future.VisibleToLight(min, max)))
            {
                if (stream.Ahead == 0 || !Geometry.Visible(min - margin, max + margin, scene.ViewProjection)) continue;
                priority = 3;
            }
            float distance = Preparing == tile ? -1 : Vector3.DistanceSquared(eye, Vector3.Clamp(eye, min, max));
            _wanted.Add((priority, distance, tile));
        }
        if (_wanted.Count == 0) { CancelWeights(); return; }
        _wanted.Sort(static (a, b) => (a.Priority, a.Distance, a.Tile.Z, a.Tile.X).CompareTo((b.Priority, b.Distance, b.Tile.Z, b.Tile.X)));
        int samples = stream.TerrainSamples;
        long bytes = stream.TerrainUploadBytes;
        foreach (var (priority, _, tile) in _wanted)
        {
            var entry = _tiles[tile];
            if (entry.Prefetched == null)
            {
                if (samples <= 0) break;
                if (Preparing != tile) CancelWeights();
                if (_worker != null) return;
                if (_building == null)
                {
                    // Warm at most one predicted grid on the owner. Otherwise the camera cut
                    // still has to compute every vertex normal and color in the new view.
                    if (priority == 2 && stream.TerrainPrefetch is { } camera)
                    {
                        LodProjection? view = Geometry.Visible(entry.Min, entry.Max, camera.ViewProjection)
                            ? LodProjection.Create(camera.ViewProjection, width, height, camera.LodPixelError) : null;
                        int level = Step(tile, entry, view) / Steps;
                        entry.Vertices[level] ??= Vertices(tile, 1 << level);
                    }
                    var grid = Grid(tile);
                    grid = grid with { Samples = grid.Samples.ToArray() };
                    if (Background && Materials!.ParallelMasks && !OperatingSystem.IsBrowser())
                    {
                        StartWeights(grid, Materials);
                        return;
                    }
                    _building = new(grid, Materials!);
                }
                try
                {
                    if (!_building.Advance(ref samples)) return;
                    entry.Prefetched = _building.Finish();
                }
                catch { CancelWeights(); throw; }
                CancelWeights();
            }
            if (priority < 2)
            {
                int cost = entry.Prefetched.Image.Prepared!.Fallback.Data.Length;
                if (bytes < cost && bytes != stream.TerrainUploadBytes) break;
                bytes -= cost;
                Shade(tile, entry);
                Waiting--;
            }
            if (bytes <= 0 || priority >= 2) break;
        }
    }

    private static TextureMap MakeWeights(WeightGrid grid, TerrainMaterials materials)
    {
        using var builder = new WeightBuilder(grid, materials);
        int all = int.MaxValue;
        builder.Advance(ref all);
        return builder.Finish();
    }

    private sealed class WeightBuilder : IDisposable
    {
        public readonly WeightGrid Grid;
        private readonly TerrainMaterials materials;
        private readonly TerrainTile tile;
        private readonly int detail, side, count;
        private readonly Vector4[] scratch;
        private readonly byte[] pixels;
        private int row, edge, size, at;

        public WeightBuilder(WeightGrid grid, TerrainMaterials materials)
        {
            Grid = grid;
            this.materials = materials;
            tile = grid.Tile;
            detail = grid.Detail;
            size = side = Size * detail + 1;
            pixels = new byte[PreparedTexture.ChainBytes(TextureFormat.Rgba8, side, side)];
            // All levels filter the original shares. Spare space holds an edge, then the horizontal filter.
            count = side * side;
            scratch = ArrayPool<Vector4>.Shared.Rent(count + side * (side / 2));
        }

        public void Dispose() => ArrayPool<Vector4>.Shared.Return(scratch);

        public bool Advance(ref int samples)
        {
            var heights = Grid.Samples.Span;
            while (edge == 0 && row < side)
            {
                if (samples <= 0) return false;
                for (int x = 0; x < side; x++) scratch[row * side + x] = Share(heights, x, row, detail);
                samples -= side;
                row++;
            }
            while (edge < 4)
            {
                if (samples <= 0) return false;
                int fewer = edge switch { 0 => Grid.Left, 1 => Grid.Right, 2 => Grid.Top, _ => Grid.Bottom };
                if (fewer < detail) samples -= side;
                switch (edge++)
                {
                    case 0: Match(heights, Grid.Left, 0, side, along => (0, along)); break;
                    case 1: Match(heights, Grid.Right, side - 1, side, along => (Size, along)); break;
                    case 2: Match(heights, Grid.Top, 0, 1, along => (along, 0)); break;
                    case 3: Match(heights, Grid.Bottom, (side - 1) * side, 1, along => (along, Size)); break;
                }
            }
            while (size > 0)
            {
                if (samples <= 0) return false;
                int end = side + size;
                // Filtering reads existing shares, with no terrain sampling or mask callbacks.
                // Charge eight filtered texels per sample, including the horizontal pass.
                int rowCost = Math.Max(1, side / 8);
                int rows = Math.Min(end - row, Math.Max(1, samples / rowCost));
                Shrink(scratch.AsSpan(0, count), scratch.AsSpan(count), side, size, pixels.AsSpan(at), row, row + rows);
                samples -= rows * rowCost;
                row += rows;
                if (row != end) return false;
                at += size * size * 4;
                size /= 2;
                row = 0;
            }
            return true;
        }

        public TextureMap Finish()
        {
            var image = new Atlas(new PreparedTexture(side, side, TextureRole.Data, 1, [new(TextureFormat.Rgba8, side, side, pixels)]));
            return new TextureMap(image, 0, ClampToEdge, ClampToEdge, Trilinear, Linear, 4);
        }

        // The shares at a place of the tile in weights, of which a quad has a number.
        private Vector4 Share(ReadOnlySpan<float> samples, int x, int z, int detail)
        {
            int i = Math.Min(x / detail, Size - 1), j = Math.Min(z / detail, Size - 1);
            Terrain.Smooth(samples, i, j, (float)(x - i * detail) / detail, (float)(z - j * detail) / detail, Grid.Cell,
                out float height, out var gradient);
            return materials.Blend((float)((tile.X * Size + (double)x / detail) * Grid.Cell),
                (float)((tile.Z * Size + (double)z / detail) * Grid.Cell), height, gradient.Length());
        }

        private void Match(ReadOnlySpan<float> samples, int fewer, int start, int stride, Func<int, (int X, int Z)> quad)
        {
            if (fewer >= detail) return;
            var line = scratch.AsSpan(count, Size * fewer + 1);
            for (int i = 0; i < line.Length; i++)
            {
                // The side of the edge that does not run along it is a whole number of quads.
                var (x, z) = quad(i);
                line[i] = quad(0).X != quad(1).X ? Share(samples, x, z * fewer, fewer) : Share(samples, x * fewer, z, fewer);
            }
            for (int i = 0; i < side; i++)
            {
                int low = Math.Min(i * fewer / detail, line.Length - 2);
                scratch[start + i * stride] = Vector4.Lerp(line[low], line[low + 1], (float)i * fewer / detail - low);
            }
        }
    }

    // Average the weights into a smaller image. Its outer texels take only the weights on the tile's edge, which the
    // neighbor has too, so every level meets its neighbor without a seam.
    private static void Shrink(ReadOnlySpan<Vector4> shares, Span<Vector4> rows, int side, int size, Span<byte> pixels, int first, int end)
    {
        // Average along x for each row, then along z.
        if (size != side)
            for (int z = first; z < Math.Min(end, side); z++)
                for (int x = 0; x < size; x++) rows[z * size + x] = Average(shares, z * side, 1, x);
        var rgba = MemoryMarshal.Cast<byte, uint>(pixels);
        int at = Math.Max(0, first - side) * size;
        for (int z = Math.Max(0, first - side); z < end - side; z++)
            for (int x = 0; x < size; x++)
            {
                var weights = (size == side ? shares[z * size + x] : Average(rows, x, size, z)) * 255 + new Vector4(.5f);
                if (Vector128.IsHardwareAccelerated)
                {
                    // Normalized shares fit in a byte after truncation. The first four bytes hold one RGBA texel.
                    var channels = Vector128.ConvertToInt32Native(weights.AsVector128());
                    var words = Vector128.Narrow(channels, channels).AsUInt16();
                    rgba[at] = Vector128.Narrow(words, words).AsUInt32()[0];
                }
                else
                    for (int k = 0; k < 4; k++) pixels[at * 4 + k] = (byte)weights[k];
                at++;
            }

        Vector4 Average(ReadOnlySpan<Vector4> from, int start, int stride, int texel)
        {
            // An image this small has no inside.
            if (size > 2 && texel == 0) return from[start];
            if (size > 2 && texel == size - 1) return from[start + (side - 1) * stride];
            float scale = (float)side / size, low = texel * scale, high = low + scale;
            var sum = Vector4.Zero;
            for (int i = (int)low; i < side && i < high; i++)
                sum += from[start + i * stride] * (MathF.Min(high, i + 1) - MathF.Max(low, i));
            return sum / scale;
        }
    }

    private const int ClampToEdge = 33071, Linear = 9729, Trilinear = 9987;

    private (Vector3 Min, Vector3 Max) Bounds(TerrainTile tile)
    {
        var (low, high) = _terrain.Range(tile);
        float size = _terrain.TileSize, x = (float)((double)tile.X * size), z = (float)((double)tile.Z * size);
        return (new(x, low, z), new(x + size, high, z + size));
    }

    private Entry Get(TerrainTile tile)
    {
        if (_tiles.TryGetValue(tile, out var entry)) return entry;
        return Add(tile, Make(tile));
    }

    private Entry Add(TerrainTile tile, Entry entry)
    {
        if (_previous.Remove(tile, out var previous)) entry.Preview = previous;
        _tiles.Add(tile, entry);
        return entry;
    }

    // First what every tile needs, because a tile also asks its neighbors, then the weights of those in view.
    private void MakeTogether(Scene scene)
    {
        CancelWeights();
        var missing = _terrain.Tiles.Where(t => !_tiles.ContainsKey(t)).ToArray();
        var made = new Entry[missing.Length];
        Parallel.For(0, missing.Length, i => made[i] = Make(missing[i]));
        for (int i = 0; i < missing.Length; i++) Add(missing[i], made[i]);
        var bare = _terrain.Tiles.Where(t => _tiles[t] is { Shading: null } e
            && (Geometry.Visible(e.Min, e.Max, scene.ViewProjection) || scene.Reflects(e.Min, e.Max) || scene.VisibleToLight(e.Min, e.Max))).ToArray();
        if (Materials != null && Shading != null) Parallel.ForEach(bare, t => Shade(t, _tiles[t]));
    }

    private Entry Make(TerrainTile tile)
    {
        var (min, max) = Bounds(tile);
        var entry = new Entry { Pinned = _pinned.Contains(tile), Min = min, Max = max };
        Measure(_terrain.Samples(tile), entry.Errors);
        entry.Errors.CopyTo(entry.Seen, 0);
        if (ColorDetail > 0) MeasureColors(Vertices(tile, 1), entry.Seen);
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

    // How far each coarser grid moves the colors of the full one, on top of its height error.
    private void MeasureColors(Vertex[] full, float[] errors)
    {
        const int Row = Size + 1;
        var colors = new Vector4[full.Length];
        // Roughly as the eye sees them, so that a dark edge counts too.
        for (int i = 0; i < full.Length; i++) colors[i] = Vector4.SquareRoot(Vector4.Clamp(full[i].Color, Vector4.Zero, Vector4.One));
        for (int level = 1; level < Levels; level++)
        {
            int step = 1 << level;
            float most = 0;
            for (int z = 0; z <= Size; z++)
                for (int x = 0; x <= Size; x++)
                {
                    int x0 = Math.Min(x & -step, Size - step), z0 = Math.Min(z & -step, Size - step), u = x - x0, v = z - z0;
                    var low = colors[z0 * Row + x0];
                    var high = colors[(z0 + step) * Row + x0 + step];
                    var middle = u >= v ? colors[z0 * Row + x0 + step] : colors[(z0 + step) * Row + x0];
                    var here = low + (Math.Max(u, v) * (middle - low) + Math.Min(u, v) * (high - middle)) / step;
                    var off = Vector4.Abs(here - colors[z * Row + x]);
                    most = MathF.Max(most, MathF.Max(MathF.Max(off.X, off.Y), MathF.Max(off.Z, off.W)));
                }
            // An edge moves by up to half a quad.
            errors[level] = MathF.Max(errors[level - 1], MathF.Max(errors[level], ColorDetail * most * step * _terrain.CellSize / 2));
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
