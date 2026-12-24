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

    private WaterBed(WaterBed source, float[] heights, float low, float high)
    {
        (Corner, Size, Resolution, _step, Low, High) = (source.Corner, source.Size, source.Resolution, source._step, low, high);
        _scale = ((double)High - Low) / 65535;
        _samples = new ushort[heights.Length];
        for (int i = 0; i < heights.Length; i++) _samples[i] = (ushort)Math.Floor((heights[i] - (double)Low) / _scale + .5);
    }

    /// <summary>
    /// The bed of one lake in the hills. Ground that the lake cannot reach from a point inside it rises above its level, so
    /// that other valleys stay dry. The lake ends at the lips over which it pours, given as for <see cref="Water.PourInto"/>.
    /// </summary>
    /// <param name="inside">X and Z of a point in the lake.</param>
    /// <param name="level">The highest level that the lake may reach.</param>
    public WaterBed Basin(Vector2 inside, float level, params ReadOnlySpan<(Vector3 Left, Vector3 Right)> lips)
    {
        int n = Resolution, x0 = (int)Math.Floor((inside.X - Corner.X) / _step + .5), z0 = (int)Math.Floor((inside.Y - Corner.Y) / _step + .5);
        if (x0 < 0 || z0 < 0 || x0 >= n || z0 >= n || !(Of(z0 * n + x0) < level)) throw new ArgumentException("Expected a point under the level of the lake.", nameof(inside));
        var wet = new bool[n * n];
        var next = new Stack<int>();
        Visit(z0 * n + x0);
        while (next.TryPop(out int at))
        {
            int x = at % n, z = at / n;
            // One sample beyond a lip stays wet, so the surface reaches the whole way to it.
            if (Beyond(x, z, lips)) continue;
            if (x > 0) Visit(at - 1);
            if (x < n - 1) Visit(at + 1);
            if (z > 0) Visit(at - n);
            if (z < n - 1) Visit(at + n);
        }
        var heights = new float[n * n];
        float dry = level + 3, low = float.PositiveInfinity, high = dry;
        for (int i = 0; i < heights.Length; i++)
        {
            heights[i] = wet[i] ? Of(i) : MathF.Max(Of(i), dry);
            (low, high) = (MathF.Min(low, heights[i]), MathF.Max(high, heights[i]));
        }
        return new(this, heights, low, high);

        float Of(int i) => (float)(Low + _samples[i] * _scale);

        void Visit(int at)
        {
            if (wet[at] || !(Of(at) < level)) return;
            wet[at] = true;
            next.Push(at);
        }

        bool Beyond(int x, int z, ReadOnlySpan<(Vector3 Left, Vector3 Right)> lips)
        {
            double px = Corner.X + x * _step, pz = Corner.Y + z * _step;
            foreach (var (left, right) in lips)
            {
                double ax = (double)right.X - left.X, az = (double)right.Z - left.Z, width = Math.Sqrt(ax * ax + az * az);
                double along = ((px - left.X) * ax + (pz - left.Z) * az) / width, over = ((px - left.X) * az - (pz - left.Z) * ax) / width;
                if (over > 0 && over < 6 * _step + 2 && along > -2 * _step - 2 && along < width + 2 * _step + 2) return true;
            }
            return false;
        }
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
