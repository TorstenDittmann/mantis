using System.Buffers;
using System.Numerics;

namespace Mantis.Core;

/// <summary>
/// One plant, stone or other object on the ground.
/// </summary>
/// <param name="Position">On the ground.</param>
/// <param name="Normal">Of the smooth ground.</param>
/// <param name="Turn">Rotation around the vertical axis, from 0 to 1 for a full turn.</param>
/// <param name="Scale">Size as a multiple of the mesh, for example between <see cref="TerrainScatter.MinScale"/> and
/// <see cref="TerrainScatter.MaxScale"/>.</param>
/// <param name="Rank">From 0 to 1, usually random. Keep only those above a limit to thin evenly.</param>
public readonly record struct ScatterPoint(Vector3 Position, Vector3 Normal, float Turn, float Scale, float Rank)
{
    /// <summary>Height as a multiple of <see cref="Scale"/>, which then gives the width.</summary>
    public float Stretch { get; init; } = 1;
    /// <summary>Size from front to back, along its Z axis, as a multiple of <see cref="Scale"/>, which then gives the width along X.</summary>
    public float Depth { get; init; } = 1;
    /// <summary>
    /// How it stands, for a plant that leans its own way. Takes the place of <see cref="Turn"/> and of the lean with the
    /// ground. Null keeps both.
    /// </summary>
    public Quaternion? Rotation { get; init; }
    /// <summary>Linear RGB.</summary>
    public Vector3 Tint { get; init; } = Vector3.One;
    /// <summary>A free number for the game. A vertex function reads it from drawn plants as i.transform[3].w.</summary>
    public float Value { get; init; } = 1;

    internal bool Valid => Scale > 0 && float.IsFinite(Scale) && Stretch > 0 && float.IsFinite(Scale * Stretch) &&
        Depth > 0 && float.IsFinite(Scale * Depth) && (Rotation is not { } r || r.LengthSquared() is > 1e-6f and < float.PositiveInfinity) &&
        float.IsFinite(Turn) && Rank is >= 0 and <= 1 && float.IsFinite(Value) && float.IsFinite(Tint.X + Tint.Y + Tint.Z);
}

// Public queries append to the caller's list. Rendering uses a temporary array for one tile,
// rented only when the first plant is found.
internal struct ScatterBuffer
{
    private readonly List<ScatterPoint>? _list;
    private ScatterPoint[]? _rented;
    private int _count;

    public ScatterBuffer(List<ScatterPoint> list) => _list = list;

    public readonly ReadOnlySpan<ScatterPoint> Rented => _rented.AsSpan(0, _count);

    public void Add(scoped in ScatterPoint point)
    {
        if (_list != null)
        {
            _list.Add(point);
            return;
        }
        if (_rented == null || _count == _rented.Length)
        {
            var larger = ArrayPool<ScatterPoint>.Shared.Rent(_count == 0 ? 16 : checked(_count * 2));
            if (_rented != null)
            {
                _rented.CopyTo(larger, 0);
                ArrayPool<ScatterPoint>.Shared.Return(_rented);
            }
            _rented = larger;
        }
        _rented[_count++] = point;
    }

    public void Dispose()
    {
        if (_rented != null) ArrayPool<ScatterPoint>.Shared.Return(_rented);
        this = default;
    }
}

// The next candidate to visit when a browser runs out of work for this frame.
// Keeping cell coordinates avoids rescanning earlier rows (including empty ones).
internal struct ScatterCursor
{
    public int? X, Z;
    public int Index;
    public int Remaining;

    public bool Visit(int x, int z, int index = 0)
    {
        if (Remaining > 0)
        {
            Remaining--;
            return true;
        }
        (X, Z, Index) = (x, z, index);
        return false;
    }
}

/// <summary>Objects that stand on terrain: random ones from a <see cref="TerrainScatter"/> or given ones from <see cref="PlacedPlants"/>.</summary>
public abstract class ScatterSource
{
    private protected ScatterSource() { }

    /// <summary>
    /// Append the objects whose position lies in a tile. Each object belongs to exactly one tile. Works for tiles that
    /// are not resident too, but takes longer.
    /// </summary>
    public void Collect(Terrain terrain, TerrainTile tile, List<ScatterPoint> points)
    {
        ArgumentNullException.ThrowIfNull(terrain);
        double size = terrain.TileSize;
        Checked(terrain, terrain.Samples(tile), terrain.CellSize, tile.X * size, tile.Z * size, (tile.X + 1) * size, (tile.Z + 1) * size, points, default);
    }

    /// <summary>
    /// The same from a copy of <see cref="Terrain.Samples"/>, on any thread, while the terrain changes. The density then
    /// runs on that thread.
    /// </summary>
    /// <param name="cellSize"><see cref="Terrain.CellSize"/> of the terrain with these samples.</param>
    public void Collect(ReadOnlySpan<float> samples, TerrainTile tile, float cellSize, List<ScatterPoint> points, CancellationToken stop = default)
    {
        double size = TileSize(samples, cellSize);
        Checked(null, samples, cellSize, tile.X * size, tile.Z * size, (tile.X + 1) * size, (tile.Z + 1) * size, points, stop);
    }

    internal void Collect(ReadOnlySpan<float> samples, TerrainTile tile, float cellSize, ref ScatterBuffer points, CancellationToken stop)
    {
        double size = TileSize(samples, cellSize);
        Checked(null, samples, cellSize, tile.X * size, tile.Z * size, (tile.X + 1) * size, (tile.Z + 1) * size, ref points, stop);
    }

    private static double TileSize(ReadOnlySpan<float> samples, float cellSize)
    {
        if (samples.Length != TerrainTile.Stride * TerrainTile.Stride) throw new ArgumentException("Expected 35 × 35 samples.", nameof(samples));
        if (!(cellSize > 0) || !float.IsFinite(cellSize)) throw new ArgumentOutOfRangeException(nameof(cellSize));
        return TerrainTile.Size * (double)cellSize;
    }

    /// <summary>Append the objects from one corner up to, but not including, the other, for example around a character.</summary>
    public void Collect(Terrain terrain, Vector2 from, Vector2 to, List<ScatterPoint> points) =>
        Checked(terrain ?? throw new ArgumentNullException(nameof(terrain)), default, 0, from.X, from.Y, to.X, to.Y, points, default);

    // Reads the ground from the samples of a tile around all places, or from the terrain when there are none.
    private void Checked(Terrain? terrain, ReadOnlySpan<float> samples, float cell, double x0, double z0, double x1, double z1,
        List<ScatterPoint> points, CancellationToken stop)
    {
        ArgumentNullException.ThrowIfNull(points);
        var output = new ScatterBuffer(points);
        Checked(terrain, samples, cell, x0, z0, x1, z1, ref output, stop);
    }

    private void Checked(Terrain? terrain, ReadOnlySpan<float> samples, float cell, double x0, double z0, double x1, double z1,
        ref ScatterBuffer points, CancellationToken stop)
    {
        if (!(x0 <= x1 && z0 <= z1 && double.IsFinite(x1 - x0) && double.IsFinite(z1 - z0))) throw new ArgumentException("Expected ordered finite corners.");
        var cursor = new ScatterCursor();
        do cursor.Remaining = int.MaxValue;
        while (!Collect(terrain, samples, cell, x0, z0, x1, z1, ref points, stop, ref cursor));
    }

    internal bool Advance(ReadOnlySpan<float> samples, TerrainTile tile, float cell, ref ScatterBuffer points, ref ScatterCursor cursor)
    {
        double size = TileSize(samples, cell);
        return Collect(null, samples, cell, tile.X * size, tile.Z * size, (tile.X + 1) * size, (tile.Z + 1) * size,
            ref points, default, ref cursor);
    }

    private protected abstract bool Collect(Terrain? terrain, ReadOnlySpan<float> samples, float cell, double x0, double z0, double x1, double z1,
        ref ScatterBuffer points, CancellationToken stop, ref ScatterCursor cursor);

    private protected static void Ground(Terrain? terrain, ReadOnlySpan<float> samples, float cell, float x, float z, out float height, out Vector2 gradient)
    {
        if (samples.IsEmpty)
        {
            terrain!.Smooth(x, z, out _, out gradient);
            height = terrain.Height(x, z);
        }
        else Terrain.Surface(samples, cell, x, z, out height, out gradient);
    }

    private protected static Vector3 Normal(Vector2 gradient)
    {
        double length = 1 / Math.Sqrt((double)gradient.X * gradient.X + (double)gradient.Y * gradient.Y + 1);
        return new((float)(-gradient.X * length), (float)length, (float)(-gradient.Y * length));
    }

    // 24 bits, so the value is exact as a float and stays below 1.
    private protected static double Unit(ulong random) => (random & 0xffffff) / 16777216.0;

    // The finalizer of SplitMix64.
    private protected static ulong Mix(ulong z)
    {
        z += 0x9e3779b97f4a7c15;
        z = (z ^ z >> 30) * 0xbf58476d1ce4e5b9;
        z = (z ^ z >> 27) * 0x94d049bb133111eb;
        return z ^ z >> 31;
    }
}

/// <summary>
/// Places objects on terrain from a seed. Every cell of a world grid offers one place, and a density decides whether
/// it is used. The result depends only on the seed, the density and the ground, and not on the order in which tiles
/// load, so gameplay and rendering find the same trees.
/// </summary>
public sealed class TerrainScatter : ScatterSource
{
    private readonly ulong _seed;
    private readonly Func<Vector3, float, float>? _density;

    /// <param name="seed">Give each kind of object its own.</param>
    /// <param name="spacing">Size of a grid cell, and so the usual distance between neighbors at full density.</param>
    /// <param name="density">
    /// Chance from 0 to 1 that a place is used, for its position and slope (rise over run). Return 0 on roads, water
    /// and building sites. It must always give the same result for the same ground. Null uses every place.
    /// </param>
    public TerrainScatter(ulong seed, float spacing, Func<Vector3, float, float>? density = null)
    {
        if (!(spacing >= 1 / 16f) || !float.IsFinite(spacing)) throw new ArgumentOutOfRangeException(nameof(spacing), "Expected at least 1/16.");
        (_seed, Spacing, _density) = (Mix(seed ^ 0x5ca77e12), spacing, density);
    }

    public float Spacing { get; }

    /// <summary>
    /// How far a place moves inside its cell, from 0 for a grid to 1. Neighbors keep at least 1 - Jitter times the
    /// spacing between them.
    /// </summary>
    public float Jitter
    {
        get;
        init => field = value is >= 0 and <= 1 ? value : throw new ArgumentOutOfRangeException(nameof(value));
    } = .8f;

    public float MinScale
    {
        get;
        init => field = value > 0 && float.IsFinite(value) ? value : throw new ArgumentOutOfRangeException(nameof(value));
    } = 1;

    public float MaxScale
    {
        get;
        init => field = value > 0 && float.IsFinite(value) ? value : throw new ArgumentOutOfRangeException(nameof(value));
    } = 1;

    /// <summary>
    /// Change the scale, stretch, depth, turn, rotation, tint, value or rank of each place that is used. Gameplay and drawing get the
    /// same result. Like the density it must always answer alike, and it cannot move the place.
    /// </summary>
    public Func<ScatterPoint, ScatterPoint>? Adjust { get; init; }

    private protected override bool Collect(Terrain? terrain, ReadOnlySpan<float> samples, float cell, double x0, double z0, double x1, double z1,
        ref ScatterBuffer points, CancellationToken stop, ref ScatterCursor cursor)
    {
        int cx0 = (int)Math.Floor(x0 / Spacing), cx1 = (int)Math.Floor(x1 / Spacing);
        int cz0 = (int)Math.Floor(z0 / Spacing), cz1 = (int)Math.Floor(z1 / Spacing);
        for (int cz = cursor.Z ?? cz0; cz <= cz1; cz++)
        {
            stop.ThrowIfCancellationRequested();
            for (int cx = cursor.X ?? cx0; cx <= cx1; cx++)
            {
                cursor.X = null;
                if (!cursor.Visit(cx, cz)) return false;
                ulong random = Mix(_seed + (uint)cx + ((ulong)(uint)cz << 32));
                float x = (float)((cx + .5 + (Unit(random) - .5) * Jitter) * Spacing);
                float z = (float)((cz + .5 + (Unit(random >> 32) - .5) * Jitter) * Spacing);
                if (!(x >= x0 && x < x1 && z >= z0 && z < z1)) continue;
                Ground(terrain, samples, cell, x, z, out float height, out var gradient);
                var position = new Vector3(x, height, z);
                random = Mix(random);
                if (_density != null && !(Unit(random) < _density(position, gradient.Length()))) continue;
                float turn = (float)Unit(random >> 32);
                random = Mix(random);
                float scale = (float)(MinScale + Unit(random) * ((double)MaxScale - MinScale));
                var point = new ScatterPoint(position, Normal(gradient), turn, scale, (float)Unit(random >> 32));
                if (Adjust != null)
                {
                    point = Adjust(point) with { Position = position, Normal = point.Normal };
                    if (!point.Valid) throw new InvalidDataException("Adjust returned a plant without a positive finite size, or with a rank outside 0 to 1.");
                }
                points.Add(point);
            }
        }
        return true;
    }
}
