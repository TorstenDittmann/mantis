using System.Numerics;
using System.Runtime.InteropServices;

namespace Mantis.Core;

/// <summary>The box that walks a mesh. Use the half size and step height of its <see cref="CharacterMotor"/>.</summary>
public readonly record struct NavBody
{
    public Vector3 HalfSize { get; }
    public float StepHeight { get; }

    public NavBody(Vector3 halfSize, float stepHeight = 0)
    {
        if (!Physics3D.Finite(halfSize) || halfSize.X <= 0 || halfSize.Y <= 0 || halfSize.Z <= 0)
            throw new ArgumentOutOfRangeException(nameof(halfSize));
        if (!(stepHeight >= 0) || !float.IsFinite(stepHeight)) throw new ArgumentOutOfRangeException(nameof(stepHeight));
        HalfSize = halfSize;
        StepHeight = stepHeight;
    }
}

/// <summary>One walkable rectangle for the feet center. Height applies at Min. Gradient is rise per unit in X and Z.</summary>
public readonly record struct NavSurface(Vector2 Min, Vector2 Max, float Height, Vector2 Gradient)
{
    /// <summary>The surface follows the terrain instead of a plane. Read heights from <see cref="Core.Terrain.Height"/>.</summary>
    public bool Terrain { get; init; }
}

/// <summary>
/// The shortest route over the XZ plane. The first of its points is the start itself, so walk toward the second one. When the goal cannot be reached,
/// Complete is false and the route ends at the reachable point closest to it. Length includes the cost of the links.
/// </summary>
public sealed record NavPath(IReadOnlyList<Vector3> Points, float Length, bool Complete)
{
    /// <summary>The links on the way, in order. Each one leads from Points[Index] to the next point.</summary>
    public IReadOnlyList<(int Index, NavLink Link)> Links { get; init; } = [];
    internal NavLeap?[]? Leaps { get; init; }
    internal NavLeap? LeapAt(int index) => Leaps?[index];
}

/// <summary>
/// Walkable surfaces for one body size, built from the boxes and ramps that the character motor collides with.
/// Solids are grown by the body's half size, so a point on the mesh is a place where the whole body fits.
/// The mesh is split into square tiles, and a change rebuilds only the tiles it touches. Results depend on the
/// current geometry and not on the order of earlier changes. Terrain, if given, is walkable where it is resident
/// and not too steep, and its tiles and edits update the mesh without further calls. Queries share scratch memory: use one thread.
/// </summary>
public sealed partial class NavMesh : IDisposable
{
    private const int MaxTiles = 1 << 20;
    private readonly Dictionary<(int X, int Z), Tile> _tiles = [];
    private readonly HashSet<(int X, int Z)> _dirty = [];
    private readonly SortedDictionary<int, PhysicsBox> _obstacles = [];
    private int _nextObstacle, _version;

    public NavBody Body { get; }
    public float TileSize { get; }

    /// <summary>Increases when the walkable surfaces change. With links, any change to the solids increases it. Plan again when it differs from the version you planned with.</summary>
    public int Version { get { Refresh(); return _version; } }

    /// <summary>Total tiles built so far, including the first build. Pending changes are applied first.</summary>
    public int TilesBuilt { get { Refresh(); return _tilesBuilt; } }
    private int _tilesBuilt;

    /// <summary>
    /// Build a mesh. With <paramref name="moves"/> it also finds the jumps, climbs and drops between its surfaces.
    /// </summary>
    public NavMesh(NavBody body, ReadOnlySpan<PhysicsBox> solids, ReadOnlySpan<WalkRamp> ramps = default, float tileSize = 8,
        Terrain? terrain = null, NavMoves? moves = null)
    {
        moves?.Validate();
        (Moves, _finds) = (moves ?? NavMoves.Default, moves is not null);
        if (body.HalfSize == default) throw new ArgumentException("Initialize the body.", nameof(body));
        if (!float.IsFinite(tileSize) || tileSize < 2 * MathF.Max(body.HalfSize.X, body.HalfSize.Z))
            throw new ArgumentOutOfRangeException(nameof(tileSize), "A tile must be at least as wide as the body.");
        Body = body;
        TileSize = tileSize;
        foreach (ref readonly var solid in solids) Assign(solid, null);
        foreach (ref readonly var ramp in ramps) Assign(ramp, null);
        _dirty.UnionWith(_tiles.Keys);
        _terrain = terrain;
        if (terrain is not null)
        {
            foreach (var t in terrain.Tiles)
                MarkTerrain(new(t.X * TerrainTile.Size, t.Z * TerrainTile.Size, (t.X + 1) * TerrainTile.Size, (t.Z + 1) * TerrainTile.Size));
            terrain.Changed += MarkTerrain;
        }
        Refresh();
    }

    /// <summary>
    /// Replace the static geometry around a change, such as a broken wall. <paramref name="changed"/> must cover
    /// everything that was added or removed. The solids and ramps must include all of those, old and new, that still
    /// exist inside <see cref="UpdateBounds"/>. Others are ignored, so passing the whole level also works.
    /// </summary>
    public void Update(PhysicsBox changed, ReadOnlySpan<PhysicsBox> solids, ReadOnlySpan<WalkRamp> ramps = default)
    {
        if (_world is not null) throw new InvalidOperationException("This mesh reads its geometry from a world. Pass only the change.");
        var range = Range(Grow(changed));
        foreach (var key in range.Keys())
        {
            if (_tiles.TryGetValue(key, out var tile))
            {
                tile.Solids.Clear();
                tile.Ramps.Clear();
            }
            _dirty.Add(key);
        }
        foreach (ref readonly var solid in solids) Assign(solid, range);
        foreach (ref readonly var ramp in ramps) Assign(ramp, range);
    }

    /// <summary>The XZ area whose solids <see cref="Update"/> reads for a change, at every height.</summary>
    public (Vector2 Min, Vector2 Max) UpdateBounds(PhysicsBox changed)
    {
        var range = Range(Grow(changed));
        var margin = new Vector2(Body.HalfSize.X, Body.HalfSize.Z);
        return (new Vector2(range.X0, range.Z0) * TileSize - margin, new Vector2(range.X1 + 1f, range.Z1 + 1f) * TileSize + margin);
    }

    /// <summary>Add a solid that comes and goes, such as a closed door or a parked cart. Returns its id.</summary>
    public int AddObstacle(PhysicsBox box)
    {
        Dirty(box);
        _obstacles.Add(_nextObstacle, box);
        return _nextObstacle++;
    }

    public void MoveObstacle(int id, PhysicsBox box)
    {
        if (!_obstacles.TryGetValue(id, out var old)) throw new ArgumentOutOfRangeException(nameof(id));
        if (old == box) return;
        Dirty(box);
        Dirty(old);
        _obstacles[id] = box;
    }

    public void RemoveObstacle(int id)
    {
        if (!_obstacles.Remove(id, out var old)) throw new ArgumentOutOfRangeException(nameof(id));
        Dirty(old);
    }

    /// <summary>Every walkable rectangle, ordered by tile. Use it to draw the mesh.</summary>
    public IReadOnlyList<NavSurface> Surfaces
    {
        get
        {
            Refresh();
            return [.. _tiles.OrderBy(t => t.Key.Z).ThenBy(t => t.Key.X).SelectMany(t => t.Value.Cells).Select(c =>
                new NavSurface(new(c.X0, c.Z0), new(c.X1, c.Z1), c.Height(c.X0, c.Z0), new(c.Gx, c.Gz))
                    { Terrain = c.Patch is not null })];
        }
    }

    /// <summary>
    /// Move a point to the closest place on the mesh, within a distance. Feet up to a step below or a body height
    /// above a surface count as standing on it and only change height, unless the edge of another surface at
    /// their own height is within <see cref="EdgeDistance"/>.
    /// </summary>
    public bool Nearest(Vector3 point, float maxDistance, out Vector3 nearest)
    {
        Check(point);
        if (!(maxDistance >= 0) || !float.IsFinite(maxDistance)) throw new ArgumentOutOfRangeException(nameof(maxDistance));
        Refresh();
        return Stand(point, maxDistance, out nearest) is not null;
    }

    /// <summary>Whether the straight line between two points on the mesh stays on it. Touching a corner is allowed.</summary>
    public bool Walkable(Vector3 from, Vector3 to)
    {
        Check(from);
        Check(to);
        Refresh();
        return CellAt(from) is { } start && CellAt(to) is { } end && Sees(start, from, to, end);
    }

    /// <summary>
    /// Move along the mesh by a small step, sliding at its edges and following steps and ramps. A point that is
    /// off the mesh stays where it is. The displacement should be the motion of one tick.
    /// </summary>
    public Vector3 Slide(Vector3 from, Vector2 displacement)
    {
        Check(from);
        if (!float.IsFinite(displacement.X) || !float.IsFinite(displacement.Y)) throw new ArgumentOutOfRangeException(nameof(displacement));
        Refresh();
        return CellAt(from) is { } cell ? SlideFrom(cell, from, displacement) : from;
    }

    private static void Check(Vector3 point)
    {
        if (!Physics3D.Finite(point)) throw new ArgumentException("Expected a finite point.");
    }

    // ---- Tiles.

    private readonly record struct TileRange(int X0, int Z0, int X1, int Z1)
    {
        public bool Contains((int X, int Z) k) => k.X >= X0 && k.X <= X1 && k.Z >= Z0 && k.Z <= Z1;
        public Walker Keys() => new(this);
    }

    /// <summary>Visits a range row by row without allocating.</summary>
    private struct Walker(TileRange range)
    {
        private int _x = range.X0 - 1, _z = range.Z0;
        public readonly (int X, int Z) Current => (_x, _z);
        public readonly Walker GetEnumerator() => this;
        public bool MoveNext()
        {
            if (++_x > range.X1) (_x, _z) = (range.X0, _z + 1);
            return _z <= range.Z1;
        }
    }

    /// <summary>An XZ rectangle. The exact float edges are shared by neighboring cells.</summary>
    internal readonly record struct Rect(float X0, float Z0, float X1, float Z1)
    {
        public bool Empty => !(X0 < X1 && Z0 < Z1);
        public Rect Pad(float by) => new(X0 - by, Z0 - by, X1 + by, Z1 + by);
        public Rect Clip(Rect r) => new(MathF.Max(X0, r.X0), MathF.Max(Z0, r.Z0), MathF.Min(X1, r.X1), MathF.Min(Z1, r.Z1));
    }

    private sealed class Tile
    {
        public readonly List<PhysicsBox> Solids = [];
        public readonly List<WalkRamp> Ramps = [];
        public Patch? Patch;
        public Cell[] Cells = [];
        public ulong Hash;
        // What a scan of a world found, or null when it has to look again.
        public List<Spot>? Spots;
    }

    // The same expressions as the motor's sweep, so contact positions lie exactly on the edges.
    private Rect Grow(PhysicsBox box)
    {
        Vector3 min = box.Min - Body.HalfSize, max = box.Max + Body.HalfSize;
        return new(min.X, min.Z, max.X, max.Z);
    }

    private static Rect Footprint(WalkRamp ramp) => new(ramp.Min.X, ramp.Min.Y, ramp.Max.X, ramp.Max.Y);

    private TileRange Range(Rect r)
    {
        double x0 = Math.Floor((double)r.X0 / TileSize), z0 = Math.Floor((double)r.Z0 / TileSize);
        double x1 = Math.Floor((double)r.X1 / TileSize), z1 = Math.Floor((double)r.Z1 / TileSize);
        if (!((x1 - x0 + 1) * (z1 - z0 + 1) <= MaxTiles) || !(Math.Max(Math.Abs(x0), Math.Abs(z0)) < 1e8))
            throw new ArgumentException("The geometry spans too many tiles. Use a larger tile size.");
        return new((int)x0, (int)z0, (int)x1, (int)z1);
    }

    private void Assign(in PhysicsBox solid, TileRange? only)
    {
        CheckBox(solid);
        foreach (var key in Range(Grow(solid)).Keys())
            if (only is not { } r || r.Contains(key)) TileAt(key).Solids.Add(solid);
    }

    private void Assign(in WalkRamp ramp, TileRange? only)
    {
        if (ramp.Normal.Y <= 0) throw new ArgumentException("Initialize the walking plane.", nameof(ramp));
        foreach (var key in Range(Footprint(ramp)).Keys())
            if (only is not { } r || r.Contains(key)) TileAt(key).Ramps.Add(ramp);
    }

    private static void CheckBox(PhysicsBox box)
    {
        if (!Physics3D.Finite(box.Min) || !Physics3D.Finite(box.Max) || box.HalfSize.X < 0 || box.HalfSize.Y < 0 || box.HalfSize.Z < 0)
            throw new ArgumentException("Expected finite boxes with positive half sizes.");
    }

    private Tile TileAt((int X, int Z) key)
    {
        ref var tile = ref CollectionsMarshal.GetValueRefOrAddDefault(_tiles, key, out _);
        return tile ??= new();
    }

    private void Dirty(PhysicsBox box)
    {
        CheckBox(box);
        foreach (var key in Range(Grow(box)).Keys()) _dirty.Add(key);
    }

    private static readonly (int X, int Z)[] Around =
        [(0, 0), (-1, 0), (1, 0), (0, -1), (0, 1), (-1, -1), (1, -1), (-1, 1), (1, 1)];

    private void Refresh()
    {
        if (_dirty.Count == 0) return;
        var relink = new HashSet<(int X, int Z)>();
        var changed = new List<(int X, int Z)>();
        foreach (var key in _dirty)
        {
            var bounds = new Rect(key.X * TileSize, key.Z * TileSize, (key.X + 1) * TileSize, (key.Z + 1) * TileSize);
            _tiles.TryGetValue(key, out var tile);
            var extra = _obstacles.Values.Where(o => !Grow(o).Clip(bounds).Empty).ToList();
            var patch = _terrain is null ? null : Patch.Read(_terrain, bounds);
            if (tile is null && (extra.Count == 0 || _world is not null) && patch is null) continue;
            tile ??= TileAt(key);
            var cells = _world is null ? Decompose(bounds, [.. tile.Solids, .. extra], tile.Ramps, patch) : Scan(tile, bounds, extra);
            ulong hash = Hash(key, tile, extra, patch);
            _content += hash - tile.Hash;
            tile.Hash = hash;
            _tilesBuilt++;
            bool same = cells.Length == tile.Cells.Length && (patch?.Same(tile.Patch) ?? tile.Patch is null);
            for (int i = 0; same && i < cells.Length; i++) same = cells[i].Matches(tile.Cells[i]);
            if (same) continue;
            tile.Patch = patch;
            tile.Cells = cells;
            changed.Add(key);
            foreach (var (x, z) in Around) relink.Add((key.X + x, key.Z + z));
        }
        foreach (var key in _dirty)
            if (_tiles.TryGetValue(key, out var tile) && tile.Solids.Count == 0 && tile.Ramps.Count == 0 && tile.Cells.Length == 0 && _world is null)
            {
                _content -= tile.Hash;
                _tiles.Remove(key);
            }
        if (Linked) ForgetLinksAround(_dirty);
        if (relink.Count > 0 || Linked)
        {
            _version++;
            if (Linked) Remember(_dirty, LinkReach * TileSize);
            else Remember(changed, 0);
        }
        _dirty.Clear();
        foreach (var key in relink)
            if (_tiles.TryGetValue(key, out var tile)) Connect(key, tile);
    }
}
