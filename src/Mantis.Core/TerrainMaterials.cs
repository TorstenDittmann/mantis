using System.Numerics;

namespace Mantis.Core;

/// <summary>
/// A range of heights or slopes. The weight is 1 inside and falls smoothly to 0 over the fade on both sides. Leave
/// one side open with an infinite limit.
/// </summary>
public readonly record struct TerrainBand(float Min, float Max, float Fade)
{
    public static TerrainBand Above(float min, float fade) => new(min, float.PositiveInfinity, fade);
    public static TerrainBand Below(float max, float fade) => new(float.NegativeInfinity, max, fade);

    public float Weight(float value)
    {
        float outside = MathF.Max(Min - value, value - Max);
        if (outside <= 0) return 1;
        if (outside >= Fade) return 0;
        float t = 1 - outside / Fade;
        return t * t * (3 - 2 * t);
    }
}

/// <summary>
/// One ground material and where it covers the materials below it. The coverage is the product of the rules.
/// </summary>
/// <param name="Name">For gameplay, such as the sound of a step.</param>
/// <param name="Height">Heights in world units, or null for all.</param>
/// <param name="Slope">Rise over run: 1 is 45°. Null for all.</param>
/// <param name="Mask">Coverage from 0 to 1 for a world X and Z, such as <see cref="TerrainPath.Coverage"/> or noise.</param>
public sealed record TerrainMaterial(string Name, TerrainBand? Height = null, TerrainBand? Slope = null,
    Func<float, float, float>? Mask = null);

/// <summary>
/// Up to four ground materials, blended by height, slope and masks. Each material covers those before it, as layers
/// of paint do. The first one lies everywhere. Gameplay and rendering read the same weights.
/// </summary>
public sealed class TerrainMaterials
{
    public const int Limit = 4;
    private readonly TerrainMaterial[] _layers;

    public TerrainMaterials(params ReadOnlySpan<TerrainMaterial> layers)
    {
        if (layers.Length is < 1 or > Limit) throw new ArgumentException($"Expected 1 to {Limit} materials.", nameof(layers));
        foreach (var layer in layers)
        {
            ArgumentNullException.ThrowIfNull(layer);
            foreach (var band in (ReadOnlySpan<TerrainBand?>)[layer.Height, layer.Slope])
                if (band is { } b && !(b.Min <= b.Max && b.Fade >= 0 && float.IsFinite(b.Fade)))
                    throw new ArgumentException($"Expected an ordered range and a finite fade for '{layer.Name}'.", nameof(layers));
        }
        if (layers[0] is not { Height: null, Slope: null, Mask: null })
            throw new ArgumentException("The first material lies everywhere and takes no rules.", nameof(layers));
        _layers = layers.ToArray();
        Layers = Array.AsReadOnly(_layers);
        ParallelMasks = _layers.All(static layer => layer.Mask == null);
    }

    public IReadOnlyList<TerrainMaterial> Layers { get; }

    /// <summary>
    /// Allow the renderer to build several tiles' weight maps concurrently. Enable only when every mask
    /// is safe to call on worker threads and gives the same result regardless of call order. Defaults
    /// to true for materials without masks and false otherwise. Gameplay queries stay on the calling thread.
    /// </summary>
    public bool ParallelMasks { get; init; }

    /// <summary>The share of each material, in order. Shares add up to 1. Slope is rise over run.</summary>
    public Vector4 Blend(float x, float z, float height, float slope)
    {
        var weights = Vector4.UnitX;
        for (int i = 1; i < _layers.Length; i++)
        {
            var layer = _layers[i];
            float cover = 1;
            if (layer.Height is { } heights) cover = heights.Weight(height);
            if (cover > 0 && layer.Slope is { } slopes) cover *= slopes.Weight(slope);
            if (cover > 0 && layer.Mask is { } mask) cover *= Math.Clamp(mask(x, z), 0, 1);
            if (!(cover > 0)) continue;
            weights *= 1 - cover;
            weights[i] = cover;
        }
        return weights;
    }

    /// <summary>The shares at a point of the ground. Works everywhere and is fastest on resident tiles.</summary>
    public Vector4 At(Terrain terrain, float x, float z)
    {
        ArgumentNullException.ThrowIfNull(terrain);
        terrain.Smooth(x, z, out float height, out var gradient);
        return Blend(x, z, height, gradient.Length());
    }

    /// <summary>The material with the largest share at a point of the ground.</summary>
    public TerrainMaterial Find(Terrain terrain, float x, float z)
    {
        var weights = At(terrain, x, z);
        int best = 0;
        for (int i = 1; i < _layers.Length; i++)
            if (weights[i] > weights[best]) best = i;
        return _layers[best];
    }
}

public sealed partial class Terrain
{
    /// <summary>
    /// The ground without its facets, for materials and plants: bilinear heights, and the rise per unit along X and
    /// Z blended between the samples. Works everywhere and is fastest on resident tiles. Collision uses
    /// <see cref="FindSurface"/>.
    /// </summary>
    public void Smooth(float x, float z, out float height, out Vector2 gradient)
    {
        var (u, v) = Lattice(x, z);
        int ix = (int)Math.Floor(u), iz = (int)Math.Floor(v);
        if (_tiles.TryGetValue(TerrainTile.FromQuad(ix, iz), out var data))
        {
            Smooth(data.Heights, ix & 31, iz & 31, (float)(u - ix), (float)(v - iz), CellSize, out height, out gradient);
            return;
        }
        Span<float> samples = stackalloc float[Stride * 4];
        for (int j = 0; j < 4; j++)
            for (int i = 0; i < 4; i++)
                if (i is 1 or 2 || j is 1 or 2) samples[j * Stride + i] = Sample(ix + i - 1, iz + j - 1);
        Smooth(samples, 0, 0, (float)(u - ix), (float)(v - iz), CellSize, out height, out gradient);
    }

    /// <summary><see cref="Height"/> and the gradient of <see cref="Smooth(float, float, out float, out Vector2)"/> from the samples of its tile.</summary>
    internal static void Surface(ReadOnlySpan<float> samples, float cell, float x, float z, out float height, out Vector2 gradient)
    {
        double u = (double)x / cell, v = (double)z / cell;
        int ix = (int)Math.Floor(u), iz = (int)Math.Floor(v), i = Offset(ix, iz);
        Smooth(samples, ix & 31, iz & 31, (float)(u - ix), (float)(v - iz), cell, out _, out gradient);
        height = new TerrainFace(samples[i], samples[i + 1], samples[i + Stride], samples[i + Stride + 1], u - ix >= v - iz, ix, iz, cell).Height(u, v);
    }

    /// <summary>The same for a position inside a quad of a tile. At a fraction of 0 or 1 only that sample counts.</summary>
    internal static void Smooth(ReadOnlySpan<float> samples, int x, int z, float fx, float fz, float cell, out float height, out Vector2 gradient)
    {
        int at = (z + 1) * Stride + x + 1;
        float a = (1 - fx) * (1 - fz), b = fx * (1 - fz), c = (1 - fx) * fz, d = fx * fz;
        height = a * samples[at] + b * samples[at + 1] + c * samples[at + Stride] + d * samples[at + Stride + 1];
        var low = samples.Slice(at - Stride, 2);
        var row = samples.Slice(at - 1, 4);
        var next = samples.Slice(at + Stride - 1, 4);
        var high = samples.Slice(at + 2 * Stride, 2);
        gradient = new Vector2(
            a * (row[2] - row[0]) + b * (row[3] - row[1]) + c * (next[2] - next[0]) + d * (next[3] - next[1]),
            a * (next[1] - low[0]) + b * (next[2] - low[1]) + c * (high[0] - row[1]) + d * (high[1] - row[2])) / (2 * cell);
    }
}
