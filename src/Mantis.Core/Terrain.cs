using System.Numerics;

namespace Mantis.Core;

/// <summary>Coordinates of a square of 32 × 32 terrain quads, in tiles.</summary>
public readonly record struct TerrainTile(int X, int Z)
{
    public const int Size = 32;
    /// <summary>Samples per row of a tile: one more than its quads, and one extra on both sides.</summary>
    public const int Stride = Size + 3;

    /// <summary>The tile that owns a quad. The shift rounds toward negative infinity.</summary>
    public static TerrainTile FromQuad(int x, int z) => new(x >> 5, z >> 5);
}

/// <summary>
/// A rectangle on the height lattice, in cells, whose surface changed. An edit reaches into every tile it touches.
/// Otherwise the area is one whole tile that was loaded, evicted or restored.
/// </summary>
public readonly record struct TerrainArea(int X0, int Z0, int X1, int Z1, bool Edit = false);

/// <summary>A ray hit. The normal is zero when the ray did not come from above the surface.</summary>
public readonly record struct TerrainHit(float Distance, Vector3 Position, Vector3 Normal);

/// <summary>
/// Heightmap terrain from a pure height function, kept in a bounded set of tiles with edits on top. Every quad is
/// two triangles split along the diagonal from its low to its high corner. Collision, rays, navigation and the
/// nearest detail level all use those triangles. Load, edit and query on the simulation thread.
/// </summary>
public sealed partial class Terrain
{
    private const int Stride = TerrainTile.Stride;
    /// <summary>Heights beyond this have too little float precision for contacts.</summary>
    public const float MaxHeight = 8192;
    /// <summary>The farthest sample from the origin along X and Z, in world units.</summary>
    public const float MaxExtent = 131072;

    // The extra samples around a tile let it compute its normals without a neighbor.
    private sealed class Data
    {
        public readonly float[] Heights = new float[Stride * Stride];
        public float Min, Max;

        public void Measure()
        {
            (Min, Max) = (float.PositiveInfinity, float.NegativeInfinity);
            for (int z = 0; z <= TerrainTile.Size; z++)
                foreach (float h in Heights.AsSpan((z + 1) * Stride + 1, TerrainTile.Size + 1))
                    (Min, Max) = (MathF.Min(Min, h), MathF.Max(Max, h));
        }
    }

    private readonly Func<float, float, float> _source;
    private readonly Func<TerrainTile, int>? _coarseness;
    private readonly Dictionary<TerrainTile, Data> _tiles = [];

    /// <param name="height">World height at a world XZ position. Must return the same value every time.</param>
    /// <param name="cellSize">Width of a quad, a multiple of 1/64. Tile edges are then exact.</param>
    /// <param name="capacity">Most tiles that can be resident at once.</param>
    /// <param name="editCapacity">Most samples that can differ from the height function, in all tiles together.</param>
    /// <param name="maxSlope">Steepest rise per unit that a character can walk on. One is 45°.</param>
    /// <param name="coarseness">
    /// Cells per quad in each tile: 1, 2, 4, 8, 16 or 32, the same every time. A tile with 4 reads the height function at every
    /// fourth sample and is flat between them, so it costs a sixteenth to load and draws with coarse grids from close up.
    /// The edge between two tiles follows the coarser one. Edits keep the full detail. Null gives every tile full detail.
    /// </param>
    public Terrain(Func<float, float, float> height, float cellSize = 1, int capacity = 256, int editCapacity = 65536, float maxSlope = 1,
        Func<TerrainTile, int>? coarseness = null)
    {
        ArgumentNullException.ThrowIfNull(height);
        if (!(cellSize > 0 && cellSize <= 1024) || cellSize * 64 != MathF.Floor(cellSize * 64))
            throw new ArgumentOutOfRangeException(nameof(cellSize), "Expected a multiple of 1/64 up to 1024.");
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(capacity);
        ArgumentOutOfRangeException.ThrowIfNegative(editCapacity);
        if (!(maxSlope >= 0) || !float.IsFinite(maxSlope)) throw new ArgumentOutOfRangeException(nameof(maxSlope));
        _source = height;
        _coarseness = coarseness;
        CellSize = cellSize;
        Capacity = capacity;
        EditCapacity = editCapacity;
        MaxSlope = maxSlope;
        _limit = (int)(MaxExtent / cellSize);
    }

    // The surface of loose ground, which reads its heights from there and takes no edits of its own.
    internal Terrain(LooseGround loose, float cellSize, int capacity, float maxSlope)
        : this(static (_, _) => 0, cellSize, capacity, 0, maxSlope) => Loose = loose;

    /// <summary>The loose ground that this is the surface of.</summary>
    internal LooseGround? Loose { get; }

    private readonly int _limit;

    public float CellSize { get; }
    /// <summary>Width of a tile in world units.</summary>
    public float TileSize => TerrainTile.Size * CellSize;
    public float MaxSlope { get; }
    public int Capacity { get; }
    public int Count => _tiles.Count;
    /// <summary>The resident tiles, in no particular order.</summary>
    public IEnumerable<TerrainTile> Tiles => _tiles.Keys;

    /// <summary>Raised after tiles load, unload or change. Handlers should only mark caches dirty.</summary>
    public event Action<TerrainArea>? Changed;

    private void Notify(TerrainArea area)
    {
        _rayBounds = null;
        Changed?.Invoke(area);
    }

    public bool Contains(TerrainTile tile) => _tiles.ContainsKey(tile);

    /// <summary>Generate a tile and apply its edits. Returns false if it was already resident.</summary>
    public bool Load(TerrainTile tile)
    {
        if (_tiles.ContainsKey(tile)) return false;
        int x0 = checked(tile.X * TerrainTile.Size), z0 = checked(tile.Z * TerrainTile.Size);
        if (!InRange(x0 - 1, z0 - 1) || !InRange(x0 + TerrainTile.Size + 1, z0 + TerrainTile.Size + 1))
            throw new ArgumentOutOfRangeException(nameof(tile), "The tile exceeds the terrain extent.");
        if (Count >= Capacity) throw new InvalidOperationException("Terrain capacity reached. Unload a tile before loading another.");
        var data = new Data();
        Fill(tile, data);
        _tiles.Add(tile, data);
        _resident.Rows.Clear();
        Notify(AreaOf(tile));
        return true;
    }

    /// <summary>Evict a tile. Its edits stay.</summary>
    public bool Unload(TerrainTile tile)
    {
        if (!_tiles.Remove(tile)) return false;
        _resident.Rows.Clear();
        Notify(AreaOf(tile));
        return true;
    }

    // A disc covers one interval of tiles per row. Comparing two complete windows costs
    // the number of rows plus the tiles that enter or leave, even when the center moves.
    private sealed class Window
    {
        public int Z0;
        public readonly List<(int Left, int Right)> Rows = [];

        // Collect this window minus the other one, in eviction order (Z, then X).
        public void Outside(Window other, List<TerrainTile> tiles)
        {
            tiles.Clear();
            for (int i = 0; i < Rows.Count; i++)
            {
                int z = Z0 + i, j = z - other.Z0;
                var (left, right) = Rows[i];
                if ((uint)j < other.Rows.Count)
                {
                    var (lo, hi) = other.Rows[j];
                    for (int x = left; x <= right && x < lo; x++) tiles.Add(new(x, z));
                    left = Math.Max(left, hi + 1);
                }
                for (int x = left; x <= right; x++) tiles.Add(new(x, z));
            }
        }
    }

    private Window _resident = new(), _requested = new();
    private readonly List<TerrainTile> _outside = [];
    private readonly List<(double Distance, int Z, int X)> _loads = [];

    /// <summary>
    /// Keep exactly the tiles within a radius of a position. Evicts the others, then loads up to
    /// <paramref name="maxLoads"/> missing tiles, nearest first. Returns how many are still missing. The result
    /// depends only on the calls, so it is safe to call from a tick.
    /// </summary>
    public int Stream(Vector2 center, float radius, int maxLoads = int.MaxValue)
    {
        if (!float.IsFinite(center.X) || !float.IsFinite(center.Y)) throw new ArgumentOutOfRangeException(nameof(center));
        if (!(radius >= 0) || !float.IsFinite(radius)) throw new ArgumentOutOfRangeException(nameof(radius));
        ArgumentOutOfRangeException.ThrowIfNegative(maxLoads);
        if (Math.Max(Math.Abs(center.X), Math.Abs(center.Y)) + (double)radius > 2 * MaxExtent)
            throw new ArgumentOutOfRangeException(nameof(radius), "The window exceeds the terrain extent.");
        int x0 = Floor(center.X - (double)radius), x1 = Floor(center.X + (double)radius);
        int z0 = Floor(center.Y - (double)radius), z1 = Floor(center.Y + (double)radius);
        // A disc covers more than three quarters of its square, less the tiles it only cuts.
        if ((x1 - x0 - 1d) * (z1 - z0 - 1d) * .5 > Capacity) throw TooLarge();
        // Follow the two edges from row to row, using the same distance test as eviction.
        double square = (double)radius * radius;
        int middle = Floor(center.X), left = middle, right = middle, count = 0;
        _requested.Z0 = z0;
        _requested.Rows.Clear();
        for (int z = z0; z <= z1; z++)
        {
            while (left > x0 && Away(new(left - 1, z)) <= square) left--;
            while (left < middle && Away(new(left, z)) > square) left++;
            while (right < x1 && Away(new(right + 1, z)) <= square) right++;
            while (right > middle && Away(new(right, z)) > square) right--;
            _requested.Rows.Add((left, right));
            count += right - left + 1;
            if (count > Capacity) throw TooLarge();
        }

        _requested.Outside(_resident, _outside);
        _loads.Clear();
        foreach (var tile in _outside)
            if (!Contains(tile)) _loads.Add((Away(tile), tile.Z, tile.X));

        if (_resident.Rows.Count > 0) _resident.Outside(_requested, _outside);
        else
        {
            // A partial load or a manual change can leave holes anywhere in the disc.
            _outside.Clear();
            foreach (var tile in _tiles.Keys)
                if (Away(tile) > square) _outside.Add(tile);
            _outside.Sort(static (a, b) => (a.Z, a.X).CompareTo((b.Z, b.X)));
        }
        // A tile just touching the low edge stays if already loaded.
        foreach (var tile in _outside)
            if (Away(tile) > square) Unload(tile);

        if (maxLoads > 0) _loads.Sort();
        int loads = Math.Min(maxLoads, _loads.Count);
        for (int i = 0; i < loads; i++) Load(new(_loads[i].X, _loads[i].Z));
        int missing = _loads.Count - loads;
        if (missing == 0 && Count == count) (_resident, _requested) = (_requested, _resident);
        return missing;

        int Floor(double v) => (int)Math.Floor(v / TileSize);

        double Away(TerrainTile t)
        {
            double low = (double)t.X * TileSize - center.X, far = (double)t.Z * TileSize - center.Y;
            double dx = Math.Max(0, Math.Max(low, -low - TileSize)), dz = Math.Max(0, Math.Max(far, -far - TileSize));
            return dx * dx + dz * dz;
        }

        static ArgumentException TooLarge() => new("The requested radius needs more tiles than the terrain capacity.");
    }

    /// <summary>Height of a lattice sample, including edits. Reads the height function if its tile is not resident.</summary>
    public float Sample(int x, int z)
    {
        if (_tiles.TryGetValue(TerrainTile.FromQuad(x, z), out var data)) return data.Heights[Offset(x, z)];
        return _edits.TryGetValue((x, z), out var edit) ? edit.Height : Source(x, z);
    }

    /// <summary>Surface height at a world XZ position, whether or not its tile is resident.</summary>
    public float Height(float x, float z)
    {
        var (u, v) = Lattice(x, z);
        int ix = (int)Math.Floor(u), iz = (int)Math.Floor(v);
        return new TerrainFace(Sample(ix, iz), Sample(ix + 1, iz), Sample(ix, iz + 1), Sample(ix + 1, iz + 1),
            u - ix >= v - iz, ix, iz, CellSize).Height(u, v);
    }

    /// <summary>The surface under a position. False where no tile is resident.</summary>
    public bool FindSurface(float x, float z, out float height, out Vector3 normal)
    {
        var (u, v) = Lattice(x, z);
        int ix = (int)Math.Floor(u), iz = (int)Math.Floor(v);
        bool found = Face(ix, iz, u - ix >= v - iz, out var face);
        height = found ? face.Height(u, v) : 0;
        normal = found ? face.Normal : default;
        return found;
    }

    /// <summary>
    /// Borrow the heights of a tile until the next change: 35 × 35 samples, X fastest, starting one sample before
    /// its low corner. Empty for a tile that is not resident.
    /// </summary>
    public ReadOnlySpan<float> Samples(TerrainTile tile) => BorrowSamples(tile).Span;

    // For a parallel loop that joins before the simulation resumes. Jobs that outlive
    // the call must still copy the samples, since edits and eviction can reuse them.
    internal ReadOnlyMemory<float> BorrowSamples(TerrainTile tile) => _tiles.GetValueOrDefault(tile)?.Heights;

    /// <summary>Lowest and highest sample of a resident tile, or zeros.</summary>
    public (float Low, float High) Range(TerrainTile tile) => _tiles.TryGetValue(tile, out var data) ? (data.Min, data.Max) : default;

    /// <summary>The triangle of a quad on the side of high X (lower) or high Z.</summary>
    internal bool Face(int x, int z, bool lower, out TerrainFace face)
    {
        if (!_tiles.TryGetValue(TerrainTile.FromQuad(x, z), out var data))
        {
            face = default;
            return false;
        }
        int i = Offset(x, z);
        var h = data.Heights;
        face = new(h[i], h[i + 1], h[i + Stride], h[i + Stride + 1], lower, x, z, CellSize);
        return true;
    }

    /// <summary>The same triangle whether or not its tile is resident. False only beyond the terrain extent.</summary>
    internal bool Ground(int x, int z, bool lower, out TerrainFace face)
    {
        face = default;
        if (x < -_limit || z < -_limit || x >= _limit || z >= _limit) return false;
        if (!Face(x, z, lower, out face)) face = new(Sample(x, z), Sample(x + 1, z), Sample(x, z + 1), Sample(x + 1, z + 1), lower, x, z, CellSize);
        return true;
    }

    /// <summary>Copy rows of samples inside the extent, X fastest, whether or not their tiles are resident.</summary>
    internal void Read(int x0, int z0, int width, Span<float> heights)
    {
        for (int z = z0; !heights.IsEmpty; z++, heights = heights[width..])
            for (int x = x0; x < x0 + width;)
            {
                int run = Math.Min(x0 + width - x, TerrainTile.Size - (x & 31));
                var to = heights.Slice(x - x0, run);
                if (_tiles.TryGetValue(TerrainTile.FromQuad(x, z), out var data)) data.Heights.AsSpan(Offset(x, z), run).CopyTo(to);
                else
                    for (int i = 0; i < run; i++) to[i] = Sample(x + i, z);
                x += run;
            }
    }

    /// <summary>The farthest sample from the origin, in cells.</summary>
    internal int Limit => _limit;

    internal bool Walkable(in TerrainFace face) => face.Gx * face.Gx + face.Gz * face.Gz <= (double)MaxSlope * MaxSlope;

    internal (double U, double V) Lattice(double x, double z)
    {
        double u = x / CellSize, v = z / CellSize;
        if (!(Math.Abs(u) < _limit && Math.Abs(v) < _limit)) throw new ArgumentException("Expected a position inside the terrain extent.");
        return (u, v);
    }

    internal static int Offset(int x, int z) => ((z & 31) + 1) * Stride + (x & 31) + 1;
    private static TerrainArea AreaOf(TerrainTile t) =>
        new(t.X * TerrainTile.Size, t.Z * TerrainTile.Size, (t.X + 1) * TerrainTile.Size, (t.Z + 1) * TerrainTile.Size);
    private bool InRange(int x, int z) => Math.Max(Math.Abs((long)x), Math.Abs((long)z)) <= _limit;

    private float Source(int x, int z)
    {
        if (Loose is not null)
        {
            Span<float> one = stackalloc float[1];
            Loose.Read(x, z, 1, 1, one);
            return one[0];
        }
        return _coarseness == null ? Exact(x, z) : Coarse(x, z, null);
    }

    // The height function between the samples that a coarse tile takes from it. Known holds what a fill has read already.
    private float Coarse(int x, int z, Dictionary<(int, int), float>? known)
    {
        const int Inside = TerrainTile.Size - 1;
        var tile = TerrainTile.FromQuad(x, z);
        bool edgeX = (x & Inside) == 0, edgeZ = (z & Inside) == 0;
        if (edgeX && edgeZ) return Known(x, z);
        int cells = Cells(tile);
        // Both tiles of an edge take the straight lines of the coarser one, so there is no gap between them.
        if (edgeX) cells = Math.Max(cells, Cells(new(tile.X - 1, tile.Z)));
        if (edgeZ) cells = Math.Max(cells, Cells(new(tile.X, tile.Z - 1)));
        int x0 = x & -cells, z0 = z & -cells;
        if (edgeX) return z == z0 ? Known(x, z) : Between(Known(x, z0), Known(x, z0 + cells), z - z0);
        if (edgeZ) return x == x0 ? Known(x, z) : Between(Known(x0, z), Known(x0 + cells, z), x - x0);
        if (x == x0 && z == z0) return Known(x, z);
        // A corner on the tile's edge may lie on a longer line of the neighbor.
        float low = Coarse(x0, z0, known), high = Coarse(x0 + cells, z0 + cells, known);
        int u = x - x0, v = z - z0;
        double middle = u >= v ? Coarse(x0 + cells, z0, known) : Coarse(x0, z0 + cells, known);
        return (float)(low + (Math.Max(u, v) * (middle - low) + Math.Min(u, v) * (high - middle)) / cells);

        float Between(float a, float b, int at) => (float)(a + at * ((double)b - a) / cells);

        int Cells(TerrainTile t)
        {
            int count = _coarseness!(t);
            return count is >= 1 and <= TerrainTile.Size && (count & count - 1) == 0 ? count
                : throw new InvalidDataException($"The coarseness of {t} is {count}. Expected 1, 2, 4, 8, 16 or 32.");
        }

        float Known(int x, int z)
        {
            if (known == null) return Exact(x, z);
            if (!known.TryGetValue((x, z), out float height)) known.Add((x, z), height = Exact(x, z));
            return height;
        }
    }

    private float Exact(int x, int z)
    {
        float h = _source(x * CellSize, z * CellSize);
        // A bad source would otherwise surface much later as a lost character.
        if (!(MathF.Abs(h) <= MaxHeight)) throw new InvalidDataException($"The height function returned {h} at sample ({x}, {z}).");
        return h;
    }

    /// <summary>Read the height function again where it changed, in cells. Only for terrain that nobody else sees.</summary>
    internal void Reload(int x0, int z0, int x1, int z1)
    {
        foreach (var (tile, data) in _tiles)
        {
            int x = tile.X * TerrainTile.Size, z = tile.Z * TerrainTile.Size;
            if (x1 >= x - 1 && z1 >= z - 1 && x0 <= x + TerrainTile.Size + 1 && z0 <= z + TerrainTile.Size + 1) Fill(tile, data);
        }
        Notify(new(x0 - 1, z0 - 1, x1 + 1, z1 + 1, Edit: true));
    }

    // A square of the loose ground changed.
    internal void Refresh(int x, int z)
    {
        Revision++;
        // The extra samples around a tile belong to its neighbors.
        for (int tz = z - 1; tz <= z + 1; tz++)
            for (int tx = x - 1; tx <= x + 1; tx++)
            {
                if (!_tiles.TryGetValue(new(tx, tz), out var data)) continue;
                Loose!.Copy(x, z, tx * TerrainTile.Size - 1, tz * TerrainTile.Size - 1, Stride, data.Heights);
                data.Measure();
            }
        int x0 = x * TerrainTile.Size, z0 = z * TerrainTile.Size;
        Notify(new(x0 - 1, z0 - 1, x0 + TerrainTile.Size, z0 + TerrainTile.Size, Edit: true));
    }

    private void Fill(TerrainTile tile, Data data)
    {
        int x0 = tile.X * TerrainTile.Size - 1, z0 = tile.Z * TerrainTile.Size - 1, i = 0;
        if (Loose is not null)
        {
            Loose.Read(x0, z0, Stride, Stride, data.Heights);
            data.Measure();
            return;
        }
        var known = _coarseness == null ? null : new Dictionary<(int, int), float>();
        for (int z = 0; z < Stride; z++)
            for (int x = 0; x < Stride; x++)
                data.Heights[i++] = _edits.Count != 0 && _edits.TryGetValue((x0 + x, z0 + z), out var edit) ? edit.Height
                    : known == null ? Exact(x0 + x, z0 + z) : Coarse(x0 + x, z0 + z, known);
        data.Measure();
    }
}

/// <summary>The plane of one terrain triangle in lattice coordinates. Gradients are world rise per world unit.</summary>
internal readonly struct TerrainFace
{
    private readonly double _u, _v, _h, _cell;
    public readonly double Gx, Gz;

    // Anchored at the corner that only this triangle has, so both triangles of a quad agree on their diagonal.
    public TerrainFace(float h00, float h10, float h01, float h11, bool lower, int x, int z, float cell)
    {
        _cell = cell;
        if (lower)
        {
            (_u, _v, _h) = (x + 1, z, h10);
            Gx = ((double)h10 - h00) / cell;
            Gz = ((double)h11 - h10) / cell;
        }
        else
        {
            (_u, _v, _h) = (x, z + 1, h01);
            Gx = ((double)h11 - h01) / cell;
            Gz = ((double)h01 - h00) / cell;
        }
    }

    public double Exact(double u, double v) => _h + ((u - _u) * Gx + (v - _v) * Gz) * _cell;
    public float Height(double u, double v) => (float)Exact(u, v);
    public double Rise(Vector3 velocity) => velocity.X * Gx + velocity.Z * Gz;
    public Vector3 Normal
    {
        get
        {
            double scale = 1 / Math.Sqrt(Gx * Gx + Gz * Gz + 1);
            return new((float)(-Gx * scale), (float)scale, (float)(-Gz * scale));
        }
    }
}
