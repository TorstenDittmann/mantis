using System.Numerics;

namespace Mantis.Core;

/// <summary>
/// One plant, stone or other object on the ground.
/// </summary>
/// <param name="Position">On the ground.</param>
/// <param name="Normal">Of the smooth ground.</param>
/// <param name="Turn">Rotation around the vertical axis, from 0 to 1 for a full turn.</param>
/// <param name="Scale">Between <see cref="TerrainScatter.MinScale"/> and <see cref="TerrainScatter.MaxScale"/>.</param>
/// <param name="Rank">Random from 0 to 1. Keep only those above a limit to thin evenly.</param>
public readonly record struct ScatterPoint(Vector3 Position, Vector3 Normal, float Turn, float Scale, float Rank);

/// <summary>
/// Places objects on terrain from a seed. Every cell of a world grid offers one place, and a density decides whether
/// it is used. The result depends only on the seed, the density and the ground, and not on the order in which tiles
/// load, so gameplay and rendering find the same trees.
/// </summary>
public sealed class TerrainScatter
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
    /// Append the objects whose position lies in a tile. Each object belongs to exactly one tile. Works for tiles that
    /// are not resident too, but takes longer.
    /// </summary>
    public void Collect(Terrain terrain, TerrainTile tile, List<ScatterPoint> points)
    {
        ArgumentNullException.ThrowIfNull(terrain);
        double size = terrain.TileSize;
        Collect(terrain, terrain.Samples(tile), terrain.CellSize, tile.X * size, tile.Z * size, (tile.X + 1) * size, (tile.Z + 1) * size, points, default);
    }

    /// <summary>
    /// The same from a copy of <see cref="Terrain.Samples"/>, on any thread, while the terrain changes. The density then
    /// runs on that thread.
    /// </summary>
    /// <param name="cellSize"><see cref="Terrain.CellSize"/> of the terrain with these samples.</param>
    public void Collect(ReadOnlySpan<float> samples, TerrainTile tile, float cellSize, List<ScatterPoint> points, CancellationToken stop = default)
    {
        if (samples.Length != TerrainTile.Stride * TerrainTile.Stride) throw new ArgumentException("Expected 35 × 35 samples.", nameof(samples));
        if (!(cellSize > 0) || !float.IsFinite(cellSize)) throw new ArgumentOutOfRangeException(nameof(cellSize));
        double size = TerrainTile.Size * (double)cellSize;
        Collect(null, samples, cellSize, tile.X * size, tile.Z * size, (tile.X + 1) * size, (tile.Z + 1) * size, points, stop);
    }

    /// <summary>Append the objects from one corner up to, but not including, the other, for example around a character.</summary>
    public void Collect(Terrain terrain, Vector2 from, Vector2 to, List<ScatterPoint> points) =>
        Collect(terrain ?? throw new ArgumentNullException(nameof(terrain)), default, 0, from.X, from.Y, to.X, to.Y, points, default);

    // Reads the ground from the samples of a tile around all places, or from the terrain when there are none.
    private void Collect(Terrain? terrain, ReadOnlySpan<float> samples, float cell, double x0, double z0, double x1, double z1,
        List<ScatterPoint> points, CancellationToken stop)
    {
        ArgumentNullException.ThrowIfNull(points);
        if (!(x0 <= x1 && z0 <= z1 && double.IsFinite(x1 - x0) && double.IsFinite(z1 - z0))) throw new ArgumentException("Expected ordered finite corners.");
        int cx0 = (int)Math.Floor(x0 / Spacing), cx1 = (int)Math.Floor(x1 / Spacing);
        int cz0 = (int)Math.Floor(z0 / Spacing), cz1 = (int)Math.Floor(z1 / Spacing);
        for (int cz = cz0; cz <= cz1; cz++)
        {
            stop.ThrowIfCancellationRequested();
            for (int cx = cx0; cx <= cx1; cx++)
            {
                ulong random = Mix(_seed + (uint)cx + ((ulong)(uint)cz << 32));
                float x = (float)((cx + .5 + (Unit(random) - .5) * Jitter) * Spacing);
                float z = (float)((cz + .5 + (Unit(random >> 32) - .5) * Jitter) * Spacing);
                if (!(x >= x0 && x < x1 && z >= z0 && z < z1)) continue;
                float height;
                Vector2 gradient;
                if (samples.IsEmpty)
                {
                    terrain!.Smooth(x, z, out _, out gradient);
                    height = terrain.Height(x, z);
                }
                else Terrain.Surface(samples, cell, x, z, out height, out gradient);
                var position = new Vector3(x, height, z);
                random = Mix(random);
                if (_density != null && !(Unit(random) < _density(position, gradient.Length()))) continue;
                float turn = (float)Unit(random >> 32);
                random = Mix(random);
                float scale = (float)(MinScale + Unit(random) * ((double)MaxScale - MinScale));
                double length = 1 / Math.Sqrt((double)gradient.X * gradient.X + (double)gradient.Y * gradient.Y + 1);
                points.Add(new(position, new((float)(-gradient.X * length), (float)length, (float)(-gradient.Y * length)),
                    turn, scale, (float)Unit(random >> 32)));
            }
        }
    }

    // 24 bits, so the value is exact as a float and stays below 1.
    private static double Unit(ulong random) => (random & 0xffffff) / 16777216.0;

    // The finalizer of SplitMix64.
    private static ulong Mix(ulong z)
    {
        z += 0x9e3779b97f4a7c15;
        z = (z ^ z >> 30) * 0xbf58476d1ce4e5b9;
        z = (z ^ z >> 27) * 0x94d049bb133111eb;
        return z ^ z >> 31;
    }
}
