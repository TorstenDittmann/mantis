using System.Numerics;

namespace Mantis.Core;

/// <summary>
/// A square map of the ground under water. Waves shrink over shallow ground and the drawn shore shows foam, so both
/// the simulation and the water program read it. Heights are stored in 16 bits, exactly as the GPU gets them.
/// Beyond its edges the map continues with the heights at the edge.
/// </summary>
public sealed class WaterBed
{
    private readonly ushort[] _samples;
    private readonly double _scale, _step;

    /// <param name="corner">Lowest X and Z of the map.</param>
    /// <param name="size">Edge length in world units.</param>
    /// <param name="ground">Height of the ground at X and Z, such as <see cref="Terrain.Height"/>.</param>
    /// <param name="resolution">Samples along each edge. Spacing them by a unit or less follows a beach well.</param>
    public WaterBed(Vector2 corner, float size, Func<float, float, float> ground, int resolution = 256)
    {
        ArgumentNullException.ThrowIfNull(ground);
        if (!float.IsFinite(corner.X) || !float.IsFinite(corner.Y)) throw new ArgumentException("Expected a finite corner.", nameof(corner));
        if (!(size > 0) || !float.IsFinite(size)) throw new ArgumentOutOfRangeException(nameof(size));
        if (resolution is < 2 or > 2048) throw new ArgumentOutOfRangeException(nameof(resolution), "Expected 2 to 2048 samples.");
        (Corner, Size, Resolution) = (corner, size, resolution);
        _step = (double)size / (resolution - 1);
        var heights = new float[resolution * resolution];
        (Low, High) = (float.PositiveInfinity, float.NegativeInfinity);
        for (int z = 0; z < resolution; z++)
            for (int x = 0; x < resolution; x++)
            {
                float h = ground((float)(corner.X + x * _step), (float)(corner.Y + z * _step));
                if (!float.IsFinite(h)) throw new ArgumentException("Expected finite heights.", nameof(ground));
                heights[z * resolution + x] = h;
                (Low, High) = (MathF.Min(Low, h), MathF.Max(High, h));
            }
        if (High - Low < .01f) High = Low + .01f;
        _scale = ((double)High - Low) / 65535;
        _samples = new ushort[heights.Length];
        for (int i = 0; i < heights.Length; i++) _samples[i] = (ushort)Math.Floor((heights[i] - (double)Low) / _scale + .5);
    }

    public Vector2 Corner { get; }
    public float Size { get; }
    public int Resolution { get; }
    /// <summary>The lowest and the highest ground, which samples of 0 and 65535 stand for.</summary>
    public float Low { get; }
    public float High { get; }
    /// <summary>Rows of samples along X, from the lowest Z to the highest.</summary>
    public ReadOnlySpan<ushort> Samples => _samples;

    /// <summary>Height of the ground between the samples.</summary>
    public float Height(float x, float z) => (float)Exact(x, z);

    internal double Exact(double x, double z)
    {
        double u = Math.Clamp((x - Corner.X) / _step, 0, Resolution - 1), v = Math.Clamp((z - Corner.Y) / _step, 0, Resolution - 1);
        int i = Math.Min((int)u, Resolution - 2), j = Math.Min((int)v, Resolution - 2), at = j * Resolution + i;
        u -= i;
        v -= j;
        double near = _samples[at] + u * (_samples[at + 1] - _samples[at]);
        double far = _samples[at + Resolution] + u * (_samples[at + Resolution + 1] - _samples[at + Resolution]);
        return Low + (near + v * (far - near)) * _scale;
    }
}
