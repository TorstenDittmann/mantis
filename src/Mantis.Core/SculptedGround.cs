using System.Numerics;
using System.Runtime.InteropServices;

namespace Mantis.Core;

/// <summary>Coordinates of a cube of 16 × 16 × 16 cells of <see cref="SculptedGround"/>, in chunks.</summary>
public readonly record struct GroundChunk(int X, int Y, int Z)
{
    public const int Size = 16;

    /// <summary>The chunk that owns a sample. The shift rounds toward negative infinity.</summary>
    public static GroundChunk FromSample(int x, int y, int z) => new(x >> 4, y >> 4, z >> 4);

    internal (int, int, int) Order => (Z, Y, X);
}

/// <summary>A ray hit on the surface of the ground.</summary>
public readonly record struct SculptedHit(float Distance, Vector3 Position, Vector3 Normal, byte Material);

/// <summary>
/// Smooth ground with caves, overhangs and floating islands that players can dig and fill. A <see cref="Sculpture"/>
/// defines it everywhere. A bounded set of chunks around the player holds its samples, with the edits on top. Collision,
/// rays and the nearest detail level use the same triangles. Load, edit and query on the simulation thread.
/// </summary>
public sealed partial class SculptedGround
{
    internal const int Size = GroundChunk.Size;
    // Samples from one before the chunk to one after its far side, for normals and for the triangles across its border.
    internal const int Stride = Size + 3;
    internal const int Samples = Stride * Stride * Stride;
    // Distances are whole steps of 1/2048 cell, up to 16 cells.
    internal const int Steps = 2048;
    private const int Most = 16 * Steps - 1;
    /// <summary>The farthest sample from the origin along each axis, in world units.</summary>
    public const float MaxExtent = 131072;

    // Distances and materials of a chunk, or none when no surface comes near it.
    internal sealed class Data
    {
        public short[]? Distances;
        public byte[]? Materials;
        public bool Solid;
    }

    private readonly Dictionary<GroundChunk, Data> _chunks = [];
    private readonly int _limit;

    /// <param name="shape">What is solid. It must give the same distance for a place every time.</param>
    /// <param name="cellSize">Width of a cell, a multiple of 1/64. Details smaller than two cells disappear.</param>
    /// <param name="capacity">Most chunks that can be resident at once.</param>
    /// <param name="editCapacity">Most chunks that can hold edits, resident or not.</param>
    public SculptedGround(Sculpture shape, float cellSize = .5f, int capacity = 1024, int editCapacity = 1024)
    {
        ArgumentNullException.ThrowIfNull(shape);
        if (!(cellSize > 0 && cellSize <= 1024) || cellSize * 64 != MathF.Floor(cellSize * 64))
            throw new ArgumentOutOfRangeException(nameof(cellSize), "Expected a multiple of 1/64 up to 1024.");
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(capacity);
        ArgumentOutOfRangeException.ThrowIfNegative(editCapacity);
        (Shape, CellSize, Capacity, EditCapacity) = (shape, cellSize, capacity, editCapacity);
        _limit = (int)(MaxExtent / cellSize);
    }

    /// <summary>The ground without edits.</summary>
    public Sculpture Shape { get; }
    public float CellSize { get; }
    /// <summary>Width of a chunk in world units.</summary>
    public float ChunkSize => Size * CellSize;
    public int Capacity { get; }
    public int Count => _chunks.Count;
    /// <summary>The resident chunks, in no particular order.</summary>
    public IEnumerable<GroundChunk> Chunks => _chunks.Keys;

    /// <summary>Raised after a chunk loads, unloads or changes. Handlers should only mark caches dirty.</summary>
    public event Action<GroundChunk>? Changed;

    public bool Contains(GroundChunk chunk) => _chunks.ContainsKey(chunk);

    /// <summary>The chunk around a position.</summary>
    public GroundChunk ChunkAt(Vector3 position)
    {
        if (!Physics3D.Finite(position)) throw new ArgumentOutOfRangeException(nameof(position));
        return new(Floor(position.X), Floor(position.Y), Floor(position.Z));

        int Floor(float v) => (int)Math.Floor(v / (double)ChunkSize);
    }

    /// <summary>The box of a chunk in world units.</summary>
    public PhysicsBox BoxOf(GroundChunk chunk)
    {
        var min = Origin(chunk);
        return PhysicsBox.FromBounds(min, min + new Vector3(ChunkSize));
    }

    /// <summary>Generate a chunk and apply its edits. Returns false if it was already resident.</summary>
    public bool Load(GroundChunk chunk)
    {
        if (_chunks.ContainsKey(chunk)) return false;
        CheckRange(chunk);
        if (Count >= Capacity) throw new InvalidOperationException("Ground capacity reached. Unload a chunk before loading another.");
        // A body may have needed it before.
        _chunks.Add(chunk, _aside.Remove(chunk, out var data) ? data : Generate(chunk));
        Changed?.Invoke(chunk);
        return true;
    }

    /// <summary>Evict a chunk. Its edits stay.</summary>
    public bool Unload(GroundChunk chunk)
    {
        if (!_chunks.Remove(chunk)) return false;
        _surfaces.Remove(chunk);
        Changed?.Invoke(chunk);
        return true;
    }

    /// <summary>
    /// Keep exactly the chunks within a radius of a position. Evicts the others, then loads up to
    /// <paramref name="maxLoads"/> missing chunks that may hold a surface, nearest first. Chunks that are solid or empty
    /// throughout cost little and do not count. Returns how many are still missing. The result depends only on the
    /// calls, so it is safe to call from a tick.
    /// </summary>
    public int Stream(Vector3 center, float radius, int maxLoads = int.MaxValue)
    {
        if (!Physics3D.Finite(center)) throw new ArgumentOutOfRangeException(nameof(center));
        if (!(radius >= 0) || !float.IsFinite(radius)) throw new ArgumentOutOfRangeException(nameof(radius));
        ArgumentOutOfRangeException.ThrowIfNegative(maxLoads);
        double width = ChunkSize, across = 2 * (double)radius / width - 1;
        // A ball covers more than half of its cube, less the chunks that it only cuts.
        if (across > 0 && across * across * across * .5 > Capacity) throw TooLarge();
        int x0 = Floor(center.X - (double)radius), x1 = Floor(center.X + (double)radius);
        int y0 = Floor(center.Y - (double)radius), y1 = Floor(center.Y + (double)radius);
        int z0 = Floor(center.Z - (double)radius), z1 = Floor(center.Z + (double)radius);
        var wanted = new List<(double Distance, GroundChunk Chunk)>();
        int count = 0;
        for (int z = z0; z <= z1; z++)
            for (int y = y0; y <= y1; y++)
                for (int x = x0; x <= x1; x++)
                {
                    var chunk = new GroundChunk(x, y, z);
                    double d = Away(chunk);
                    if (d > (double)radius * radius || !Fits(chunk)) continue;
                    count++;
                    if (!_chunks.ContainsKey(chunk)) wanted.Add((d, chunk));
                }
        if (count > Capacity) throw TooLarge();
        foreach (var chunk in _chunks.Keys.Where(c => Away(c) > (double)radius * radius).OrderBy(c => c.Order).ToArray()) Unload(chunk);
        int missing = 0;
        wanted.Sort((a, b) => (a.Distance, a.Chunk.Order).CompareTo((b.Distance, b.Chunk.Order)));
        foreach (var (_, chunk) in wanted)
        {
            if (maxLoads == 0)
            {
                missing++;
                continue;
            }
            Load(chunk);
            if (_chunks[chunk].Distances != null) maxLoads--;
        }
        return missing;

        int Floor(double v) => (int)Math.Floor(v / width);

        double Away(GroundChunk c)
        {
            double dx = Gap(c.X, center.X), dy = Gap(c.Y, center.Y), dz = Gap(c.Z, center.Z);
            return dx * dx + dy * dy + dz * dz;
        }

        double Gap(int at, double middle)
        {
            double low = at * width - middle;
            return Math.Max(0, Math.Max(low, -low - width));
        }

        static ArgumentException TooLarge() => new("The requested radius needs more chunks than the ground capacity.");
    }

    internal Vector3 Origin(GroundChunk chunk) => new((float)(chunk.X * (double)ChunkSize), (float)(chunk.Y * (double)ChunkSize), (float)(chunk.Z * (double)ChunkSize));

    /// <summary>Where a sample of a chunk lies in its arrays, from -1 to 17 along each axis.</summary>
    internal static int Offset(int x, int y, int z) => ((z + 1) * Stride + y + 1) * Stride + x + 1;

    private bool Fits(GroundChunk c)
    {
        int most = _limit / Size - 1;
        return Math.Abs((long)c.X) < most && Math.Abs((long)c.Y) < most && Math.Abs((long)c.Z) < most;
    }

    private void CheckRange(GroundChunk chunk)
    {
        if (!Fits(chunk)) throw new ArgumentOutOfRangeException(nameof(chunk), "The chunk exceeds the ground extent.");
    }

    // Distance in steps. Zero would put a corner of the surface on a sample, where triangles collapse.
    private short Quantize(float distance)
    {
        float cells = distance / CellSize;
        if (float.IsNaN(cells)) throw new InvalidDataException("The shape of the ground returned a distance that is not a number.");
        int steps = (int)MathF.Floor(Math.Clamp(cells, -16, 16) * Steps + .5f);
        return (short)(steps == 0 ? 1 : Math.Clamp(steps, -Most, Most));
    }

    private (short Distance, byte Material) Source(Sculpture shape, int x, int y, int z)
    {
        var at = shape.At(new(x * CellSize, y * CellSize, z * CellSize));
        return (Quantize(at.Distance), at.Material);
    }

    private Data Generate(GroundChunk chunk)
    {
        int x0 = chunk.X * Size, y0 = chunk.Y * Size, z0 = chunk.Z * Size;
        // A ball around all samples, with room for rounding.
        var center = new Vector3((x0 + 8) * CellSize, (y0 + 8) * CellSize, (z0 + 8) * CellSize);
        float radius = 15.7f * CellSize;
        var (low, high) = Shape.Range(center, radius);
        bool edited = HasEdits(chunk);
        float clear = CellSize / Steps;
        if (!edited && (low > clear || high < -clear)) return new() { Solid = high < 0 };
        var near = Shape.Focus(center, radius);
        var data = new Data { Distances = new short[Samples], Materials = new byte[Samples] };
        int solid = 0;
        // Fewer parts of the shape reach each eighth of the chunk.
        for (int part = 0; part < 8; part++)
        {
            int ax = (part & 1) == 0 ? -1 : 8, ay = (part & 2) == 0 ? -1 : 8, az = (part & 4) == 0 ? -1 : 8;
            int bx = ax < 0 ? 8 : Size + 2, by = ay < 0 ? 8 : Size + 2, bz = az < 0 ? 8 : Size + 2;
            var shape = near.Focus(new((x0 + .5f * (ax + bx - 1)) * CellSize, (y0 + .5f * (ay + by - 1)) * CellSize, (z0 + .5f * (az + bz - 1)) * CellSize), 7.9f * CellSize);
            for (int z = az; z < bz; z++)
                for (int y = ay; y < by; y++)
                    for (int x = ax, i = Offset(ax, y, z); x < bx; x++, i++)
                    {
                        var (distance, material) = edited && Edited(x0 + x, y0 + y, z0 + z) is { } edit ? edit : Source(shape, x0 + x, y0 + y, z0 + z);
                        data.Distances[i] = distance;
                        data.Materials[i] = material;
                        if (distance < 0) solid++;
                    }
        }
        return solid is 0 or Samples ? new() { Solid = solid > 0 } : data;
    }

    /// <summary>Distance in steps and material of a sample with its edits, whether or not its chunk is resident.</summary>
    internal (short Distance, byte Material) Sample(int x, int y, int z)
    {
        var chunk = GroundChunk.FromSample(x, y, z);
        if (_chunks.TryGetValue(chunk, out var data) && data.Distances != null)
        {
            int i = Offset(x & 15, y & 15, z & 15);
            return (data.Distances[i], data.Materials![i]);
        }
        return Edited(x, y, z) ?? Source(Shape, x, y, z);
    }

    /// <summary>
    /// World units to the surface, negative in solid ground, with edits. It is exact near the surface and at most 16
    /// cells. It does not need a resident chunk.
    /// </summary>
    public float Distance(Vector3 position)
    {
        var (x, y, z, f) = Lattice(position);
        float sum = 0;
        for (int i = 0; i < 8; i++)
        {
            int dx = i & 1, dy = i >> 1 & 1, dz = i >> 2;
            float weight = (dx == 0 ? 1 - f.X : f.X) * (dy == 0 ? 1 - f.Y : f.Y) * (dz == 0 ? 1 - f.Z : f.Z);
            if (weight > 0) sum += weight * Sample(x + dx, y + dy, z + dz).Distance;
        }
        return sum / Steps * CellSize;
    }

    /// <summary>Whether a position lies in solid ground.</summary>
    public bool IsSolid(Vector3 position) => Distance(position) < 0;

    /// <summary>The way out of the ground and away from it: the direction in which <see cref="Distance"/> grows, or zero where it does not change.</summary>
    public Vector3 Outward(Vector3 position)
    {
        var (x, y, z, f) = Lattice(position);
        Span<float> d = stackalloc float[8];
        for (int i = 0; i < 8; i++) d[i] = Sample(x + (i & 1), y + (i >> 1 & 1), z + (i >> 2)).Distance;
        float Between(float a, float b, float c, float e, float s, float t) => (a * (1 - s) + b * s) * (1 - t) + (c * (1 - s) + e * s) * t;
        return RigidMath.Normalize(new Vector3(
            Between(d[1] - d[0], d[3] - d[2], d[5] - d[4], d[7] - d[6], f.Y, f.Z),
            Between(d[2] - d[0], d[3] - d[1], d[6] - d[4], d[7] - d[5], f.X, f.Z),
            Between(d[4] - d[0], d[5] - d[1], d[6] - d[2], d[7] - d[3], f.X, f.Y)));
    }

    /// <summary>The nearest sample in the air within 16 cells, or null when there is none.</summary>
    internal Vector3? NearestAir(Vector3 position)
    {
        var (x, y, z, f) = Lattice(position);
        Vector3? found = null;
        float least = 16 * 16;
        for (int cz = (z - 15) >> 4; cz <= (z + 16) >> 4; cz++)
            for (int cy = (y - 15) >> 4; cy <= (y + 16) >> 4; cy++)
                for (int cx = (x - 15) >> 4; cx <= (x + 16) >> 4; cx++)
                {
                    var chunk = new GroundChunk(cx, cy, cz);
                    if (!Fits(chunk) || Look(chunk) is not { } data || data is { Solid: true, Distances: null }) continue;
                    for (int k = Math.Max(z - 15, cz * Size); k <= Math.Min(z + 16, cz * Size + 15); k++)
                        for (int j = Math.Max(y - 15, cy * Size); j <= Math.Min(y + 16, cy * Size + 15); j++)
                            for (int i = Math.Max(x - 15, cx * Size); i <= Math.Min(x + 16, cx * Size + 15); i++)
                            {
                                if (data.Distances != null && data.Distances[Offset(i & 15, j & 15, k & 15)] < 0) continue;
                                var d = new Vector3(i - x, j - y, k - z) - f;
                                float away = RigidMath.Dot(d, d);
                                if (away < least) (least, found) = (away, new(i * CellSize, j * CellSize, k * CellSize));
                            }
                }
        return found;
    }

    /// <summary>The material of the nearest sample in solid ground, or null when none of the eight around the position is solid.</summary>
    public byte? MaterialAt(Vector3 position)
    {
        var (x, y, z, f) = Lattice(position);
        byte? found = null;
        float least = float.PositiveInfinity;
        for (int i = 0; i < 8; i++)
        {
            var (distance, material) = Sample(x + (i & 1), y + (i >> 1 & 1), z + (i >> 2));
            if (distance >= 0) continue;
            var d = new Vector3(i & 1, i >> 1 & 1, i >> 2) - f;
            if (RigidMath.Dot(d, d) is var away && away < least) (least, found) = (away, material);
        }
        return found;
    }

    private (int X, int Y, int Z, Vector3 Fraction) Lattice(Vector3 position)
    {
        double x = position.X / (double)CellSize, y = position.Y / (double)CellSize, z = position.Z / (double)CellSize;
        if (!(Math.Abs(x) < _limit - 1 && Math.Abs(y) < _limit - 1 && Math.Abs(z) < _limit - 1)) throw new ArgumentException("Expected a position inside the ground extent.");
        double x0 = Math.Floor(x), y0 = Math.Floor(y), z0 = Math.Floor(z);
        return ((int)x0, (int)y0, (int)z0, new((float)(x - x0), (float)(y - y0), (float)(z - z0)));
    }

    // ---- Surfaces.

    // Chunks that a body needed while they were not resident, and collision meshes of any.
    private readonly Dictionary<GroundChunk, Data> _aside = [];
    private readonly Dictionary<GroundChunk, TriangleMesh?> _surfaces = [];

    /// <summary>The samples of a chunk, whether or not it is resident.</summary>
    internal Data Look(GroundChunk chunk)
    {
        if (_chunks.TryGetValue(chunk, out var data) || _aside.TryGetValue(chunk, out data)) return data;
        // Nothing depends on which ones are kept.
        if (_aside.Count >= 512)
        {
            foreach (var old in _aside.Keys) _surfaces.Remove(old);
            _aside.Clear();
        }
        CollectionsMarshal.GetValueRefOrAddDefault(_aside, chunk, out _) = data = Generate(chunk);
        return data;
    }

    /// <summary>The triangles of a chunk in world space, or null when it holds none. It does not have to be resident.</summary>
    internal TriangleMesh? Surface(GroundChunk chunk)
    {
        if (_surfaces.TryGetValue(chunk, out var mesh)) return mesh;
        if (!Fits(chunk)) return null;
        var data = Look(chunk);
        if (data.Distances != null) mesh = GroundMesher.Collision(data.Distances, Origin(chunk), CellSize);
        _surfaces[chunk] = mesh;
        return mesh;
    }

    /// <summary>
    /// Make the triangles that bodies, characters and rays meet in a chunk now, resident or not. Otherwise the first one that comes
    /// there waits for them, for some milliseconds in fine ground.
    /// </summary>
    public void Prepare(GroundChunk chunk) => Surface(chunk);

    /// <summary>
    /// Copy the triangles that bodies and characters collide with in one chunk, in world space, counter-clockwise from
    /// outside. Empty for a chunk that is not resident or has no surface.
    /// </summary>
    public (Vector3 A, Vector3 B, Vector3 C)[] Triangles(GroundChunk chunk)
    {
        if (!_chunks.ContainsKey(chunk) || Surface(chunk) is not { } mesh) return [];
        var triangles = new (Vector3, Vector3, Vector3)[mesh.TriangleCount];
        for (int i = 0; i < triangles.Length; i++) triangles[i] = mesh.Triangle(i);
        return triangles;
    }

    /// <summary>Trace a ray to the first surface that faces it in the resident chunks.</summary>
    public bool Raycast(Vector3 origin, Vector3 direction, float maxDistance, out SculptedHit hit)
    {
        hit = default;
        if (!Physics3D.Finite(origin) || !Physics3D.Finite(direction)) throw new ArgumentException("Expected a finite ray.");
        if (!(maxDistance >= 0) || !float.IsFinite(maxDistance)) throw new ArgumentOutOfRangeException(nameof(maxDistance));
        var way = RigidMath.Normalize(direction);
        if (way == Vector3.Zero) throw new ArgumentException("Expected a direction.", nameof(direction));
        if (!Cast(origin, RigidMath.Scale(way, maxDistance), true, out float t, out var normal)) return false;
        var at = origin + RigidMath.Scale(way, maxDistance * t);
        hit = new(maxDistance * t, at, normal, MaterialAt(at) ?? MaterialAt(at - RigidMath.Scale(normal, .5f * CellSize)) ?? 0);
        return true;
    }

    /// <summary>The first front face along a vector, chunk by chunk.</summary>
    internal bool Cast(Vector3 from, Vector3 along, bool resident, out float fraction, out Vector3 normal)
    {
        double width = ChunkSize;
        Span<double> next = stackalloc double[3], step = stackalloc double[3];
        Span<int> at = stackalloc int[3], way = stackalloc int[3];
        for (int i = 0; i < 3; i++)
        {
            at[i] = (int)Math.Clamp(Math.Floor(from[i] / width), int.MinValue / 2, int.MaxValue / 2);
            way[i] = along[i] > 0 ? 1 : -1;
            next[i] = along[i] == 0 ? double.PositiveInfinity : ((at[i] + (along[i] > 0 ? 1 : 0)) * width - from[i]) / along[i];
            step[i] = along[i] == 0 ? double.PositiveInfinity : width / Math.Abs((double)along[i]);
        }
        while (true)
        {
            var chunk = new GroundChunk(at[0], at[1], at[2]);
            // Triangles end exactly on the border, so a hit in this chunk comes before any in the next.
            if ((!resident || _chunks.ContainsKey(chunk)) && Surface(chunk) is { } mesh && MeshCollision.Ray(mesh, from, along, out fraction, out normal)) return true;
            int axis = next[0] <= next[1] && next[0] <= next[2] ? 0 : next[1] <= next[2] ? 1 : 2;
            if (!(next[axis] <= 1))
            {
                (fraction, normal) = (1, default);
                return false;
            }
            at[axis] += way[axis];
            next[axis] += step[axis];
        }
    }
}
