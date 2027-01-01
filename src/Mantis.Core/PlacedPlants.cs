using System.Numerics;

namespace Mantis.Core;

/// <summary>One plant, stone or other object at a point that a map gives.</summary>
public readonly record struct PlacedPlant(float X, float Z)
{
    /// <summary>World height of its root. Null stands on the ground and follows it when it is dug up.</summary>
    public float? Height { get; init; }
    /// <summary>Rotation around the vertical axis, from 0 to 1 for a full turn.</summary>
    public float Turn { get; init; }
    public float Scale { get; init; } = 1;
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
    /// <summary>
    /// From 0 to 1: plants with a low one disappear first with the distance. Null gives each its own at random, which
    /// thins evenly.
    /// </summary>
    public float? Rank { get; init; }
}

/// <summary>Objects that stand where a map puts them. Use it wherever a <see cref="TerrainScatter"/> fits.</summary>
public sealed class PlacedPlants : ScatterSource
{
    private const int Cell = 16;
    private readonly PlacedPlant[] _plants;
    // The plants of a cell, in the order of the map.
    private readonly Dictionary<(int X, int Z), List<int>> _cells = [];

    /// <param name="plants">Copied. Two may stand at the same point.</param>
    public PlacedPlants(ReadOnlySpan<PlacedPlant> plants)
    {
        _plants = plants.ToArray();
        for (int i = 0; i < _plants.Length; i++)
        {
            ref readonly var p = ref _plants[i];
            if (!(MathF.Max(MathF.Abs(p.X), MathF.Abs(p.Z)) < Terrain.MaxExtent) || p.Height is { } h && !float.IsFinite(h) || !Point(i, default, default).Valid)
                throw new ArgumentException($"Plant {i} needs a place inside the terrain extent, a positive finite size and a rank from 0 to 1.", nameof(plants));
            var key = (Key(p.X), Key(p.Z));
            if (!_cells.TryGetValue(key, out var list)) _cells.Add(key, list = []);
            list.Add(i);
        }
    }

    public int Count => _plants.Length;

    private static int Key(double value) => (int)Math.Floor(value / Cell);

    private ScatterPoint Point(int index, Vector3 position, Vector3 normal)
    {
        ref readonly var p = ref _plants[index];
        return new(position, normal, p.Turn, p.Scale, p.Rank ?? (float)Unit(Mix((ulong)index)))
            { Stretch = p.Stretch, Depth = p.Depth, Rotation = p.Rotation, Tint = p.Tint, Value = p.Value };
    }

    private protected override bool Collect(Terrain? terrain, ReadOnlySpan<float> samples, float cell, double x0, double z0, double x1, double z1,
        ref ScatterBuffer points, CancellationToken stop, ref ScatterCursor cursor)
    {
        // No plant lies beyond the extent, so a rectangle that does costs nothing.
        int cx0 = Key(Math.Max(x0, -Terrain.MaxExtent)), cx1 = Key(Math.Min(x1, Terrain.MaxExtent));
        int cz0 = Key(Math.Max(z0, -Terrain.MaxExtent)), cz1 = Key(Math.Min(z1, Terrain.MaxExtent));
        for (int cz = cursor.Z ?? cz0; cz <= cz1; cz++)
        {
            stop.ThrowIfCancellationRequested();
            for (int cx = cursor.X ?? cx0; cx <= cx1; cx++)
            {
                cursor.X = null;
                if (!_cells.TryGetValue((cx, cz), out var list))
                {
                    if (!cursor.Visit(cx, cz)) return false;
                    continue;
                }
                for (int index = cursor.Index; index < list.Count; index++)
                {
                    if (!cursor.Visit(cx, cz, index)) return false;
                    cursor.Index = 0;
                    int i = list[index];
                    ref readonly var p = ref _plants[i];
                    if (!(p.X >= x0 && p.X < x1 && p.Z >= z0 && p.Z < z1)) continue;
                    Ground(terrain, samples, cell, p.X, p.Z, out float height, out var gradient);
                    points.Add(Point(i, new(p.X, p.Height ?? height, p.Z), Normal(gradient)));
                }
            }
        }
        return true;
    }
}
