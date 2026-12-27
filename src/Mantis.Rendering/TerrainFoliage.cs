using System.Collections.Concurrent;
using System.Numerics;
using System.Runtime.InteropServices;
using Mantis.Core;

namespace Mantis.Rendering;

/// <summary>
/// One detail level of a plant. An instance uses the last level whose error in world units, at scale 1, stays below
/// <see cref="Scene.LodPixelError"/> pixels. The first level has error 0. All meshes of a level draw together, for
/// example a trunk and its crown.
/// </summary>
public sealed record FoliageLevel(float Error, params Mesh[] Meshes);

/// <summary>One kind of plant: where it grows, how it looks and how far it is drawn.</summary>
/// <param name="Scatter">Its places: a <see cref="TerrainScatter"/> or <see cref="PlacedPlants"/>. Gameplay can read the same ones.</param>
/// <param name="Levels">One to four detail levels in order of growing error. Y points up and the root is at the origin.</param>
public sealed record FoliageLayer(ScatterSource Scatter, params FoliageLevel[] Levels)
{
    /// <summary>Distance from the eye at which the last plants disappear.</summary>
    public float Reach { get; init; } = 100;
    /// <summary>
    /// Part of the reach that keeps every plant. Beyond it, more and more disappear. Each has its own distance, which
    /// a vertex function reads as i.instance.w and can use to shrink the plant before it goes.
    /// </summary>
    public float Dense { get; init; } = .5f;
    /// <summary>
    /// Dissolve plants from one level into the next and over the last fifth of their distance. False switches at once.
    /// Plants that dissolve draw both levels for a while.
    /// </summary>
    public bool Blend { get; init; } = true;
    /// <summary>How far plants lean with the ground, from 0 for upright trees to 1 for grass.</summary>
    public float Tilt { get; init; }
    /// <summary>Largest distance in world units that a vertex function moves a vertex out of the resting mesh.</summary>
    public float Sway { get; init; }
    /// <summary>
    /// Casts the shadow of every plant on tiles within <see cref="ShadowReach"/>. Null casts none. Use a coarse mesh
    /// without a vertex function, because the sun's shadow maps then only draw again when tiles come or go.
    /// </summary>
    public Mesh? Shadow { get; init; }
    public float ShadowReach { get; init; } = 60;
    /// <summary>
    /// What moves <see cref="Shadow"/>. With <see cref="ShadowVertexMotion.Fixed"/> its vertex function may shed leaves with
    /// seasonLeaf and the sun's shadow maps still only draw again when tiles come or go or a share of the leaves does.
    /// </summary>
    public ShadowVertexMotion ShadowMotion { get; init; }
    /// <summary>
    /// Casts moving shadows into the nearest <see cref="SwayCascades"/> sun cascades in place of <see cref="Shadow"/>,
    /// which keeps the others. Lights other than the sun draw both. Use a coarse mesh whose vertex function bends it like the visible levels.
    /// </summary>
    public Mesh? SwayingShadow { get; init; }
    /// <summary>Sun cascades, nearest first, that <see cref="SwayingShadow"/> covers.</summary>
    public int SwayCascades { get; init; } = 1;
    /// <summary>
    /// The <see cref="Batch.Layers"/> of the plants and their shadows, 1 by default. A <see cref="LiveReflection"/> whose
    /// layers share no bit with them leaves them out, and so does the shadow of a light by <see cref="LocalLight.ShadowLayers"/>.
    /// </summary>
    public int Layers { get; init; } = 1;
    /// <summary>
    /// Most plants that share a draw of a level, from 64 to 65,536. More save draws where plants are dense. Each tile that
    /// comes, goes or changes then writes more plants again, because a draw keeps its plants in one buffer. Measure before
    /// raising it: fewer draws gave a dense meadow no higher frame rate.
    /// </summary>
    public int PlantsPerDraw { get; init; } = 4096;
    /// <summary>Linear RGB for each plant, or null for <see cref="ScatterPoint.Tint"/>. Surface shaders read it as i.instance.rgb.</summary>
    public Func<ScatterPoint, Vector3>? Tint { get; init; }
}

/// <summary>
/// Draws plants on the resident tiles of a <see cref="Terrain"/>, or on heights of their own. Plants near the eye are placed once and stay on the
/// GPU, which picks the visible ones and their detail level each frame. Tiles follow loading, eviction and edits.
/// </summary>
public sealed class TerrainFoliage : IDisposable
{
    // Casters that share a buffer. Those of one area stay together, so that a tile far away does not draw the sun's
    // nearest map again.
    private sealed class Group
    {
        public readonly ResidentScene Shadow = new() { RefineVertexBounds = true };
        public int Tiles;
    }

    private sealed class Patch
    {
        public required Group Group;
        public readonly List<int> Color = [], Shadow = [];
        public Batch[] Casters = [];
        public Vector3 Min, Max;
        public int Plants;
        public long Bytes;
        public bool Stale;
    }

    /// <summary>The plants of a tile before the scene has them. Any thread can make them.</summary>
    private sealed class Plan
    {
        public int Plants;
        public Vector3 Min = new(float.PositiveInfinity), Max = new(float.NegativeInfinity);
        public long Bytes;
        public readonly List<(Batch Batch, int Level, float[] Reaches)> Color = [];
        public readonly List<Batch> Casters = [];
    }

    private sealed class Job
    {
        public required CancellationTokenSource Stop;
        public required Task<Plan> Plan;
        /// <summary>The ground changed since it started.</summary>
        public bool Stale;
    }

    private sealed class Kind(FoliageLayer layer, float tileSize)
    {
        public readonly FoliageLayer Layer = layer;
        public readonly BatchBounds Box = Bounds(layer);
        public readonly bool Fades = layer.Levels.All(l => l.Meshes.All(m => m.Shading != null || m.Impostor != null));
        // The GPU picks the visible plants of a page, wherever they stand. Few plants therefore share one page and one
        // draw per level over the whole reach. A tile that comes or goes only rewrites the pages it is in.
        public readonly ResidentScene Color = new() { RefineVertexBounds = true, Slack = layer.Sway, PageLimit = layer.PlantsPerDraw };
        // Few casters per tile share buffers over a larger area, so that far trees do not cost one draw per tile.
        public readonly int GroupShift = layer.Reach > 4 * tileSize ? 2 : 1;
        public readonly Dictionary<TerrainTile, Patch> Patches = [];
        public readonly Dictionary<TerrainTile, Group> Groups = [];
        public readonly Dictionary<TerrainTile, Job> Jobs = [];
        /// <summary>Bytes of tiles that had to leave because the plants needed too much memory.</summary>
        public readonly Dictionary<TerrainTile, long> Refused = [];

        public void Cancel(TerrainTile tile)
        {
            if (Jobs.Remove(tile, out var job)) job.Stop.Cancel();
        }

        private static BatchBounds Bounds(FoliageLayer layer)
        {
            Vector3 min = new(float.PositiveInfinity), max = new(float.NegativeInfinity);
            foreach (var mesh in layer.Levels.SelectMany(l => l.Meshes))
            {
                var (low, high) = InstanceBlocks.LocalBox(mesh);
                (min, max) = (Vector3.Min(min, low), Vector3.Max(max, high));
            }
            return new(min, max);
        }
    }

    // Tiles in reach come first, then those that soon will be, each nearest first.
    private readonly record struct Want(bool Later, float Distance, int Kind, TerrainTile Tile) : IComparable<Want>
    {
        public int CompareTo(Want other) =>
            (Later, Distance, Kind, Tile.Z, Tile.X).CompareTo((other.Later, other.Distance, other.Kind, other.Tile.Z, other.Tile.X));

        /// <summary>The same order as one number, which sorts thousands of tiles in a fraction of the time. Distances are never negative.</summary>
        public ulong Key => (Later ? 1ul << 63 : 0) | (ulong)BitConverter.SingleToUInt32Bits(Distance) << 32
            | (uint)Kind << 24 | (uint)(Tile.Z & 0xfff ^ 0x800) << 12 | (uint)(Tile.X & 0xfff ^ 0x800);
    }

    private readonly Terrain _terrain;
    private readonly Kind[] _kinds;
    private readonly List<Want> _missing = [], _order = [];
    // Where the tiles were last looked through, and whether they have to be again although the eye stayed there.
    private Vector3 _scanned;
    private bool _changed = true;
    // The last job of each worker. The others of its row came before it.
    private readonly List<Task> _rows = [];
    private readonly List<ulong> _keys = [];
    private readonly List<(TerrainTile Tile, float Distance)> _around = [];
    private readonly List<TerrainTile> _remove = [];
    private bool _disposed;
    // Finished tiles of a layer that a call takes over at once.
    private const int Together = 8;
    // For plants on a height function: where its tiles were last loaded for, how far, and how many did not come yet.
    private readonly bool _own;
    private Vector2 _center = new(float.NaN);
    private float _radius;
    private int _unloaded;

    /// <summary>
    /// Plant on a height function without a terrain, for ground that something else draws or whose tiles are too large
    /// for the plants. Tiles around the eye come and go by themselves.
    /// </summary>
    /// <param name="height">World height at a world XZ position. Runs on the calling thread. Call <see cref="Invalidate(Vector2, Vector2)"/> where it changes.</param>
    /// <param name="tileSize">
    /// Width of the squares that are planted at once, a multiple of 1/2. The height is read at 33 places along each side.
    /// An eighth to a quarter of the reach is a good start.
    /// </param>
    public TerrainFoliage(Func<float, float, float> height, float tileSize, params ReadOnlySpan<FoliageLayer> layers)
        : this(Hidden(height, tileSize), layers) => _own = true;

    private static Terrain Hidden(Func<float, float, float> height, float tileSize)
    {
        ArgumentNullException.ThrowIfNull(height);
        if (!(tileSize is > 0 and <= 32768) || tileSize * 2 != MathF.Floor(tileSize * 2))
            throw new ArgumentOutOfRangeException(nameof(tileSize), "Expected a multiple of 1/2 up to 32,768.");
        return new(height, tileSize / TerrainTile.Size, capacity: 16384);
    }

    public TerrainFoliage(Terrain terrain, params ReadOnlySpan<FoliageLayer> layers)
    {
        ArgumentNullException.ThrowIfNull(terrain);
        foreach (var layer in layers)
        {
            ArgumentNullException.ThrowIfNull(layer);
            var levels = layer.Levels;
            if (levels.Length is < 1 or > 4 || levels[0].Error != 0 || levels.Any(l => l.Meshes.Length == 0))
                throw new ArgumentException("Expected one to four levels with meshes, the first with error 0.", nameof(layers));
            for (int i = 1; i < levels.Length; i++)
                if (!(levels[i].Error > levels[i - 1].Error && float.IsFinite(levels[i].Error)))
                    throw new ArgumentException("Expected levels in order of growing error.", nameof(layers));
            if (layer.SwayingShadow != null && (layer.Shadow == null || layer.SwayCascades is < 1 or > SunShadows.MaxCascades))
                throw new ArgumentException("A swaying shadow needs a still one for the other cascades, and one to four cascades.", nameof(layers));
            if (!(layer.Reach > 0 && float.IsFinite(layer.Reach) && layer.Dense is >= 0 and <= 1 && layer.Tilt is >= 0 and <= 1 &&
                layer.Sway >= 0 && float.IsFinite(layer.Sway) && layer.ShadowReach >= 0))
                throw new ArgumentException("Expected finite foliage distances and shares from 0 to 1.", nameof(layers));
            if (layer.PlantsPerDraw is < InstanceBlocks.Size or > ResidentScene.PageCapacity)
                throw new ArgumentException("Expected 64 to 65,536 plants per draw.", nameof(layers));
            if (layer.Layers == 0 || (layer.Layers & ~LocalLight.AllLayers) != 0) throw new ArgumentException("Expected foliage layers in bits 0 to 15.", nameof(layers));
        }
        _terrain = terrain;
        _kinds = new Kind[layers.Length];
        for (int i = 0; i < layers.Length; i++) _kinds[i] = new(layers[i], terrain.TileSize);
        terrain.Changed += Invalidate;
    }

    /// <summary>Plants that are placed now, over all layers.</summary>
    public int Plants => _kinds.Sum(k => k.Patches.Values.Sum(p => p.Plants));
    /// <summary>
    /// Budgeted bytes of plant transforms and reach distances. Each level and shadow counts separately,
    /// even when the renderer can share their buffers.
    /// </summary>
    public long InstanceBytes
    {
        get
        {
            long bytes = 0;
            foreach (var kind in _kinds)
                foreach (var patch in kind.Patches.Values) bytes += patch.Bytes;
            return bytes;
        }
    }

    /// <summary>
    /// Place plants on worker threads for scenes with <see cref="Scene.Details"/>. Its Loads, Ahead and Wait apply:
    /// tiles start before they come into reach, and a frame that waits has all its plants. Densities and tints then run
    /// on several threads at once, so they must not read anything that changes. A browser build has no worker threads
    /// and places one tile per call.
    /// </summary>
    public bool Background { get; init; }

    /// <summary>
    /// Most <see cref="InstanceBytes"/>, unlimited by default. When the plants in reach need more, the farthest tiles of
    /// all layers stay empty.
    /// </summary>
    public long MaxInstanceBytes
    {
        get;
        set => field = value >= 0 ? value : throw new ArgumentOutOfRangeException(nameof(value));
    } = long.MaxValue;

    /// <summary>
    /// Tiles in reach whose plants are still on their way after the last <see cref="Append"/>, counted for each layer.
    /// For displays and loading screens only. It depends on the speed of the machine.
    /// </summary>
    public int Waiting { get; private set; }

    /// <summary>Place everything again, for example after changing what a density returns.</summary>
    public void Clear()
    {
        _changed = true;
        foreach (var kind in _kinds)
        {
            foreach (var job in kind.Jobs.Values) job.Stop.Cancel();
            kind.Jobs.Clear();
            kind.Refused.Clear();
            kind.Patches.Clear();
            kind.Groups.Clear();
            kind.Color.Clear();
        }
    }

    /// <summary>
    /// Place the plants in a rectangle again with the next <see cref="Append"/>, from one corner to the other. Call it
    /// where a density or the height function answers differently now. Edits of a <see cref="Terrain"/> need no call.
    /// </summary>
    public void Invalidate(Vector2 from, Vector2 to)
    {
        if (!(from.X <= to.X && from.Y <= to.Y && float.IsFinite((to - from).LengthSquared()))) throw new ArgumentException("Expected ordered finite corners.");
        int Cell(double at) => (int)Math.Clamp(Math.Floor(at / _terrain.CellSize), -_terrain.Limit, _terrain.Limit);
        int x0 = Cell(from.X), z0 = Cell(from.Y), x1 = Cell(to.X) + 1, z1 = Cell(to.Y) + 1;
        if (_own) _terrain.Reload(x0, z0, x1, z1);
        else Invalidate(new TerrainArea(x0 - 1, z0 - 1, x1 + 1, z1 + 1, Edit: true));
    }

    // Load the tiles of a height function around the eye, up to a number per call.
    private void Follow(Vector2 eye, float ahead, int loads)
    {
        float step = _terrain.TileSize / 4, radius = _kinds.Max(static k => k.Layer.Reach) + ahead + _terrain.TileSize / 2 + step;
        if (_unloaded == 0 && radius == _radius && Vector2.Distance(eye, _center) <= step) return;
        // Tiles that are still missing must not make it follow every small movement.
        if (!(Vector2.Distance(eye, _center) <= step)) _center = eye;
        _radius = radius;
        _unloaded = _terrain.Stream(_center, radius, loads);
    }

    public void Dispose()
    {
        _disposed = true;
        _terrain.Changed -= Invalidate;
        Clear();
    }

    private void Invalidate(TerrainArea area)
    {
        _changed = true;
        if (!area.Edit)
        {
            var tile = TerrainTile.FromQuad(area.X0, area.Z0);
            foreach (var kind in _kinds)
            {
                kind.Cancel(tile);
                kind.Refused.Remove(tile);
                Remove(kind, tile);
            }
            return;
        }
        for (int z = (area.Z0 - 1) >> 5; z <= area.Z1 >> 5; z++)
            for (int x = (area.X0 - 1) >> 5; x <= area.X1 >> 5; x++)
                foreach (var kind in _kinds)
                {
                    if (kind.Patches.TryGetValue(new(x, z), out var patch)) patch.Stale = true;
                    if (kind.Jobs.TryGetValue(new(x, z), out var job)) job.Stale = true;
                    kind.Refused.Remove(new(x, z));
                }
    }

    /// <summary>
    /// Append the plants around the eye of <see cref="Scene.Lighting"/>, including those outside the view, because the
    /// GPU selects them. Places new tiles, nearest first, up to a number per call that spreads the cost over frames.
    /// Tiles with edited ground are always placed again at once. With <see cref="Background"/> the number limits how
    /// often a call takes over finished tiles, each time up to eight of one layer, because these cost one copy together.
    /// </summary>
    public void Append(Scene scene, int maxTiles = int.MaxValue)
    {
        ArgumentNullException.ThrowIfNull(scene);
        ArgumentOutOfRangeException.ThrowIfNegative(maxTiles);
        ObjectDisposedException.ThrowIf(_disposed, this);
        if (scene.Lighting is not { } lighting) throw new InvalidOperationException("Foliage needs lighting with a camera position.");
        var eye = lighting.EyeTime.AsVector3();
        float size = _terrain.TileSize;
        var details = Background ? scene.Details : null;
        bool wait = details is { Wait: true }, workers = details != null && !wait;
        float ahead = details?.Ahead ?? 0;
        if (wait) maxTiles = int.MaxValue;
        if (_own && _kinds.Length > 0) Follow(new(eye.X, eye.Z), ahead, workers ? details!.Loads : maxTiles);
        // How many of the missing tiles joined already, and the bytes that are left for others.
        int first = 0;
        long left = MaxInstanceBytes;
        bool limited = left != long.MaxValue;
        // Nothing comes or goes within half a unit until a worker is done, and thousands of tiles take a while to look through.
        if (!workers || _changed || Vector3.Distance(eye, _scanned) > .5f || _rows.Exists(static row => row.IsCompleted)) Scan();
        foreach (var kind in _kinds)
        {
            if (kind.Layer.Shadow != null)
                foreach (var patch in kind.Patches.Values) Cast(patch, eye, kind.Layer.ShadowReach);
            kind.Color.AppendTo(scene);
            foreach (var group in kind.Groups.Values) group.Shadow.AppendTo(scene);
        }

        void Take(Kind kind, TerrainTile tile, Plan plan)
        {
            if (limited) left += kind.Refused.GetValueOrDefault(tile) - plan.Bytes;
            Join(kind, tile, plan);
        }

        void Scan()
        {
            _missing.Clear();
            // The layers share their tiles, so each distance is measured once.
            _around.Clear();
            foreach (var tile in _terrain.Tiles) _around.Add((tile, Distance(tile)));
            for (int k = 0; k < _kinds.Length; k++)
            {
                var kind = _kinds[k];
                // Keep a tile a little longer than needed, so that small movements do not place it over and over.
                float reach = kind.Layer.Reach, keep = reach + ahead + size / 2;
                _remove.Clear();
                // Each tile that leaves makes its pages new, so let a row of them leave together.
                bool leave = false;
                foreach (var (tile, patch) in kind.Patches)
                    if (leave = patch.Stale || Distance(tile) > keep + size / 2) break;
                if (leave)
                    foreach (var (tile, patch) in kind.Patches)
                        if (patch.Stale || Distance(tile) > keep) _remove.Add(tile);
                foreach (var tile in _remove)
                {
                    Remove(kind, tile);
                    if (Distance(tile) <= keep) Join(kind, tile, Now(kind, tile));
                }
                _remove.Clear();
                foreach (var (tile, job) in kind.Jobs)
                    if (job.Stale || Distance(tile) > keep) _remove.Add(tile);
                foreach (var tile in _remove)
                {
                    kind.Cancel(tile);
                    // Ground that changes every tick would otherwise never show its plants.
                    if (Distance(tile) < reach) Join(kind, tile, Now(kind, tile));
                }
                foreach (var (tile, distance) in _around)
                    if ((distance < reach || workers && (distance < reach + ahead || kind.Jobs.ContainsKey(tile))) &&
                        !kind.Patches.ContainsKey(tile))
                        _missing.Add(new(distance >= reach, distance, k, tile));
            }
            _keys.Clear();
            foreach (var want in _missing) _keys.Add(want.Key);
            CollectionsMarshal.AsSpan(_keys).Sort(CollectionsMarshal.AsSpan(_missing));
            // Count each placed tile and reserve what a previously refused tile would cost. A new tile
            // only changes this balance by the difference. Distance order matters only on overflow.
            if (limited)
            {
                left -= InstanceBytes;
                foreach (var want in _missing) left -= _kinds[want.Kind].Refused.GetValueOrDefault(want.Tile);
                if (left < 0) Fit();
            }
            // Who waits for tiles gets the first of them from every processor, but they always join in distance order.
            var ready = Background && !workers && details is not { Loads: 1 } && !OperatingSystem.IsBrowser() && Math.Min(maxTiles, _missing.Count) is > 1 and var count
                ? PlaceTogether(count) : null;
            for (int i = 0; i < _missing.Count;)
            {
                var (later, _, k, tile) = _missing[i];
                var kind = _kinds[k];
                Job? job = null;
                if (kind.Jobs.Count > 0) kind.Jobs.TryGetValue(tile, out job);
                if (workers)
                {
                    // Tiles that nobody sees yet wait for each other.
                    if (job is not { Plan.IsCompleted: true } || later && kind.Jobs.Count < Together && kind.Jobs.Values.Any(static j => !j.Plan.IsCompleted))
                    {
                        i++;
                        continue;
                    }
                    if (maxTiles-- <= 0) break;
                    _missing.RemoveAt(i);
                    kind.Jobs.Remove(tile);
                    var plan = job.Plan.GetAwaiter().GetResult();
                    Take(kind, tile, plan);
                    // A tile without plants copies nothing.
                    if (plan.Plants == 0)
                    {
                        maxTiles++;
                        continue;
                    }
                    for (int j = i, others = Together - 1; j < _missing.Count && others > 0;)
                    {
                        var next = _missing[j];
                        if (next.Kind != k || !kind.Jobs.TryGetValue(next.Tile, out var other) || !other.Plan.IsCompleted)
                        {
                            j++;
                            continue;
                        }
                        others--;
                        _missing.RemoveAt(j);
                        kind.Jobs.Remove(next.Tile);
                        Take(kind, next.Tile, other.Plan.GetAwaiter().GetResult());
                    }
                    if (left < 0) Fit();
                    continue;
                }
                if (maxTiles-- <= 0) break;
                // A worker may have a hundred other tiles to do before this one.
                bool done = job is { Plan.IsCompleted: true };
                if (done) kind.Jobs.Remove(tile);
                else kind.Cancel(tile);
                if (ready?[i].Error is { } error) System.Runtime.ExceptionServices.ExceptionDispatchInfo.Throw(error);
                Take(kind, tile, (done ? job!.Plan.GetAwaiter().GetResult() : null) ?? ready?[i].Plan ?? Now(kind, tile));
                // They leave the list together, after the last of them.
                first = ++i;
                // This can take tiles after this one off the list.
                if (left < 0) Fit();
            }
            _missing.RemoveRange(0, first);
            if (workers) Start(details!.Loads);
            // A tile without heights is not in the list yet.
            Waiting = _missing.Count(static want => !want.Later) + _unloaded * _kinds.Length;
            (_changed, _scanned) = (maxTiles < 0 || _missing.Count > 0 && _rows.Count == 0, eye);
        }

        Plan Now(Kind kind, TerrainTile tile) => Place(kind.Layer, kind.Box, kind.Fades, tile, _terrain.Samples(tile), _terrain.CellSize, default);

        // Make room by dropping the farthest tiles, whether they are placed or only wanted.
        void Fit()
        {
            _order.Clear();
            for (int i = first; i < _missing.Count; i++) _order.Add(_missing[i]);
            for (int k = 0; k < _kinds.Length; k++)
                foreach (var tile in _kinds[k].Patches.Keys)
                {
                    // Tiles at the edge of the memory would otherwise replace each other over and over.
                    float distance = Distance(tile);
                    _order.Add(new(distance >= _kinds[k].Layer.Reach, wait ? distance : distance * .8f, k, tile));
                }
            _keys.Clear();
            foreach (var want in _order) _keys.Add(want.Key);
            CollectionsMarshal.AsSpan(_keys).Sort(CollectionsMarshal.AsSpan(_order));
            left = MaxInstanceBytes;
            int kept = 0;
            for (; kept < _order.Count; kept++)
            {
                var (kind, tile) = (_kinds[_order[kept].Kind], _order[kept].Tile);
                long bytes = kind.Patches.TryGetValue(tile, out var patch) ? patch.Bytes : kind.Refused.GetValueOrDefault(tile);
                if (bytes > left) break;
                left -= bytes;
            }
            int dropped = 0;
            for (int i = kept; i < _order.Count; i++)
            {
                var want = _order[i];
                var kind = _kinds[want.Kind];
                kind.Cancel(want.Tile);
                if (kind.Patches.TryGetValue(want.Tile, out var patch))
                {
                    kind.Refused[want.Tile] = patch.Bytes;
                    Remove(kind, want.Tile);
                }
                else dropped++;
            }
            // Missing tiles have the same relative order in both lists.
            _missing.RemoveRange(_missing.Count - dropped, dropped);
        }

        float Distance(TerrainTile tile)
        {
            var (low, high) = _terrain.Range(tile);
            var min = new Vector3((float)((double)tile.X * size), low, (float)((double)tile.Z * size));
            return Vector3.Distance(eye, Vector3.Clamp(eye, min, new(min.X + size, high, min.Z + size)));
        }
    }

    private (Plan? Plan, Exception? Error)[] PlaceTogether(int count)
    {
        // Terrain is only queried on the simulation thread. Unlike Start, the workers
        // finish inside Append and can borrow the original heights without a copy.
        float cell = _terrain.CellSize;
        var samples = new ReadOnlyMemory<float>[count];
        for (int i = 0; i < samples.Length; i++) samples[i] = _terrain.BorrowSamples(_missing[i].Tile);
        var plans = new (Plan? Plan, Exception? Error)[samples.Length];
        // Neighbors in distance order can all be dense grass. Hand out one tile at a time
        // so an idle worker can take the next one even in the middle of that layer.
        var tiles = Partitioner.Create(Enumerable.Range(0, plans.Length), EnumerablePartitionerOptions.NoBuffering);
        Parallel.ForEach(tiles, (i, loop) =>
        {
            var want = _missing[i];
            var kind = _kinds[want.Kind];
            // A worker finished this one before the wait began.
            if (kind.Jobs.TryGetValue(want.Tile, out var job) && job.Plan.IsCompleted) return;
            try
            {
                plans[i].Plan = Place(kind.Layer, kind.Box, kind.Fades, want.Tile, samples[i].Span, cell, default);
            }
            catch (Exception error)
            {
                // Let nearer tiles finish so the caller sees the same first failure and placed tiles.
                plans[i].Error = error;
                loop.Break();
            }
        });
        return plans;
    }

    private void Start(int loads)
    {
        // A few finished tiles may wait for others of their layer, but they must not pile up. Most tiles have few plants of a
        // layer or none, so each worker gets a row of them, or it would wait for the next frame after every one.
        _rows.RemoveAll(static row => row.IsCompleted);
        int all = _kinds.Sum(static k => k.Jobs.Count), rows = loads - _rows.Count, at = 0;
        loads = Math.Min(rows * Together, 2 * Together * loads - all);
        if (loads <= 0) return;
        // The nearest tiles begin side by side, one for each worker.
        var last = new Task?[rows];
        foreach (var want in _missing)
        {
            if (loads <= 0) break;
            var kind = _kinds[want.Kind];
            if (kind.Jobs.ContainsKey(want.Tile)) continue;
            loads--;
            var (layer, box, fades, tile, cell) = (kind.Layer, kind.Box, kind.Fades, want.Tile, _terrain.CellSize);
            var stop = new CancellationTokenSource();
            var heights = _terrain.Samples(tile).ToArray();
            if (OperatingSystem.IsBrowser())
            {
                kind.Jobs.Add(tile, new() { Stop = stop, Plan = Task.FromResult(Place(layer, box, fades, tile, heights, cell, default)) });
                return;
            }
            Plan Make()
            {
                var plan = Place(layer, box, fades, tile, heights, cell, stop.Token);
                // The scene needs these bounds. It finds them ready then.
                foreach (var (batch, _, _) in plan.Color) InstanceBlocks.Measure(batch);
                foreach (var batch in plan.Casters) InstanceBlocks.Measure(batch);
                return plan;
            }
            ref var row = ref last[at++ % rows];
            var made = row == null ? Task.Run(Make, stop.Token) : row.ContinueWith(_ => Make(), stop.Token, TaskContinuationOptions.LazyCancellation, TaskScheduler.Default);
            kind.Jobs.Add(tile, new() { Stop = stop, Plan = made });
            row = made;
        }
        foreach (var row in last)
            if (row != null) _rows.Add(row);
    }

    // The CPU selects casting tiles, because a distance test on the GPU would redraw the sun's maps every frame.
    private static void Cast(Patch patch, Vector3 eye, float reach)
    {
        if (patch.Casters.Length == 0) return;
        float distance = Vector3.Distance(eye, Vector3.Clamp(eye, patch.Min, patch.Max));
        if (patch.Shadow.Count == 0 && distance < reach)
            foreach (var batch in patch.Casters) patch.Shadow.Add(patch.Group.Shadow.Add(batch));
        else if (patch.Shadow.Count > 0 && distance > reach * 1.1f)
        {
            foreach (int handle in patch.Shadow) patch.Group.Shadow.Remove(handle);
            patch.Shadow.Clear();
        }
    }

    private static TerrainTile GroupOf(Kind kind, TerrainTile tile) => new(tile.X >> kind.GroupShift, tile.Z >> kind.GroupShift);

    private static void Remove(Kind kind, TerrainTile tile)
    {
        if (!kind.Patches.Remove(tile, out var patch)) return;
        foreach (int handle in patch.Color) kind.Color.Remove(handle);
        foreach (int handle in patch.Shadow) patch.Group.Shadow.Remove(handle);
        if (--patch.Group.Tiles == 0) kind.Groups.Remove(GroupOf(kind, tile));
    }

    private static void Join(Kind kind, TerrainTile tile, Plan plan)
    {
        var (layer, key) = (kind.Layer, GroupOf(kind, tile));
        if (!kind.Groups.TryGetValue(key, out var group)) kind.Groups.Add(key, group = new());
        group.Tiles++;
        var patch = new Patch { Group = group, Plants = plan.Plants, Min = plan.Min, Max = plan.Max, Bytes = plan.Bytes, Casters = [.. plan.Casters] };
        kind.Patches.Add(tile, patch);
        kind.Refused.Remove(tile);
        foreach (var (batch, level, reaches) in plan.Color)
        {
            ReadOnlySpan<ResidentRange> ranges = [ResidentRange.Detail(kind.Box, layer.Levels[level].Error,
                level + 1 < layer.Levels.Length ? layer.Levels[level + 1].Error : float.PositiveInfinity, perInstance: true)
                with { Blend = layer.Blend }];
            if (layer.Levels.Length == 1) ranges = [];
            patch.Color.Add(kind.Color.Add(batch, ranges, reaches, layer.Blend));
        }
    }

    // Reads nothing that changes, so that it can run on any thread.
    private static Plan Place(FoliageLayer layer, BatchBounds mesh, bool fades, TerrainTile tile, ReadOnlySpan<float> heights, float cell, CancellationToken stop)
    {
        var buffer = new ScatterBuffer();
        try
        {
            layer.Scatter.Collect(heights, tile, cell, ref buffer, stop);
            return Arrange(layer, mesh, fades, tile, cell, buffer.Rented);
        }
        finally
        {
            buffer.Dispose();
        }
    }

    private static Plan Arrange(FoliageLayer layer, BatchBounds mesh, bool fades, TerrainTile tile, float cell, ReadOnlySpan<ScatterPoint> points)
    {
        var plan = new Plan { Plants = points.Length };
        if (points.IsEmpty) return plan;

        // The GPU rejects blocks of 64 plants before it looks at single ones. Dense plants are therefore split into
        // quarters of the tile, and each quarter by the distance at which its plants disappear, so that whole blocks do.
        int quarters = points.Length > 4 * InstanceBlocks.Size ? 2 : 1;
        int tiers = layer.Dense < 1 ? Math.Clamp(points.Length / (quarters * quarters * InstanceBlocks.Size), 1, 4) : 1;
        float size = TerrainTile.Size * cell, half = size / quarters;
        int Bucket(in ScatterPoint point)
        {
            int x = Math.Clamp((int)((point.Position.X - tile.X * size) / half), 0, quarters - 1);
            int z = Math.Clamp((int)((point.Position.Z - tile.Z * size) / half), 0, quarters - 1);
            int tier = Math.Min((int)(point.Rank * tiers), tiers - 1);
            return (z * quarters + x) * tiers + tier;
        }

        // Count first so each page gets its final arrays directly. There are at most sixteen buckets.
        Span<(int First, int Count)> buckets = stackalloc (int, int)[quarters * quarters * tiers];
        buckets.Clear();
        foreach (ref readonly var point in points) buckets[Bucket(point)].Count++;
        var pages = new List<(Instance[] Plants, float[] Reaches)>(buckets.Length);
        foreach (ref var bucket in buckets)
        {
            bucket.First = pages.Count;
            while (bucket.Count > 0)
            {
                int count = Math.Min(bucket.Count, ResidentScene.PageCapacity);
                pages.Add((new Instance[count], new float[count]));
                bucket.Count -= count;
            }
        }
        // Fill in scatter order, including calls to the layer's tint function.
        foreach (ref readonly var point in points)
        {
            ref var bucket = ref buckets[Bucket(point)];
            int index = bucket.Count++;
            var (plants, reaches) = pages[bucket.First + index / ResidentScene.PageCapacity];
            int at = index % ResidentScene.PageCapacity;
            var tint = layer.Tint?.Invoke(point) ?? point.Tint;
            float vanish = layer.Reach * (layer.Dense + (1 - layer.Dense) * point.Rank);
            plants[at] = new(Transform(point, layer.Tilt), new(tint, fades ? vanish : 1));
            reaches[at] = vanish;
        }

        // Cards that dissolve at the end of their distance do not shrink as well.
        bool dissolve = fades && layer.Blend && layer.Levels.Any(static l => l.Meshes.Any(static m => m.Impostor != null));
        foreach (var (chunk, reaches) in pages)
        {
            var cards = dissolve ? Array.ConvertAll(chunk, static p => p with { Color = p.Color with { W = 1 } }) : chunk;
            var box = Bounds(chunk, mesh, layer.Sway);
            plan.Min = Vector3.Min(plan.Min, box.Min);
            plan.Max = Vector3.Max(plan.Max, box.Max);
            for (int level = 0; level < layer.Levels.Length; level++)
            {
                foreach (var part in layer.Levels[level].Meshes)
                {
                    // The box bounds the blocks of plants that leave their meshes. Slack does so for single plants.
                    plan.Color.Add((new Batch(part, part.Impostor != null ? cards : chunk)
                    {
                        Passes = RenderPass.Color, StaticTransforms = true, FreeValue = true, Layers = layer.Layers, Bounds = layer.Sway > 0 ? box : null,
                    }, level, reaches));
                    plan.Bytes += chunk.Length * 84L;
                }
            }
            if (layer.Shadow is not { } shadow) continue;
            int near = layer.SwayingShadow == null ? 0 : (1 << layer.SwayCascades) - 1;
            plan.Casters.Add(new Batch(shadow, chunk) { Passes = RenderPass.Shadow, StaticTransforms = true, FreeValue = true, Layers = layer.Layers, ShadowCascades = Batch.AllCascades & ~near, ShadowMotion = layer.ShadowMotion });
            plan.Bytes += chunk.Length * 80L;
            if (layer.SwayingShadow is not { } swaying) continue;
            plan.Casters.Add(new Batch(swaying, chunk)
            {
                Passes = RenderPass.Shadow, StaticTransforms = true, FreeValue = true, Layers = layer.Layers, ShadowCascades = near, Bounds = layer.Sway > 0 ? box : null,
            });
            plan.Bytes += chunk.Length * 80L;
        }
        return plan;
    }

    private static Matrix4x4 Transform(in ScatterPoint point, float tilt)
    {
        if (point.Rotation is { } rotation)
        {
            var m = Matrix4x4.CreateFromQuaternion(Quaternion.Normalize(rotation));
            return Place(new(m.M11, m.M12, m.M13), new(m.M21, m.M22, m.M23), new(m.M31, m.M32, m.M33), point);
        }
        var up = tilt == 0 ? Vector3.UnitY : Vector3.Normalize(Vector3.Lerp(Vector3.UnitY, point.Normal, tilt));
        var (sin, cos) = MathF.SinCos(point.Turn * MathF.Tau);
        var x = new Vector3(cos, 0, -sin);
        x = Vector3.Normalize(x - up * Vector3.Dot(x, up));
        return Place(x, up, Vector3.Cross(x, up), point);

        static Matrix4x4 Place(Vector3 x, Vector3 y, Vector3 z, in ScatterPoint point)
        {
            var (a, b, c, p) = (x * point.Scale, y * (point.Scale * point.Stretch), z * (point.Scale * point.Depth), point.Position);
            return new(a.X, a.Y, a.Z, 0, b.X, b.Y, b.Z, 0, c.X, c.Y, c.Z, 0, p.X, p.Y, p.Z, point.Value);
        }
    }

    private static BatchBounds Bounds(Instance[] instances, BatchBounds mesh, float pad)
    {
        Vector3 min = new(float.PositiveInfinity), max = new(float.NegativeInfinity);
        Vector3 center = (mesh.Min + mesh.Max) / 2, radius = (mesh.Max - mesh.Min) / 2;
        foreach (ref readonly var instance in instances.AsSpan())
        {
            var m = instance.Model;
            var c = Vector3.Transform(center, m);
            var r = Vector3.Abs(new(m.M11, m.M12, m.M13)) * radius.X + Vector3.Abs(new(m.M21, m.M22, m.M23)) * radius.Y +
                Vector3.Abs(new(m.M31, m.M32, m.M33)) * radius.Z;
            (min, max) = (Vector3.Min(min, c - r), Vector3.Max(max, c + r));
        }
        return new(min - new Vector3(pad), max + new Vector3(pad));
    }
}
