using System.Numerics;
using System.Runtime.CompilerServices;

namespace Mantis.Core;

/// <summary>What <see cref="SeededNoise.Cells(Vector2, uint, float, int)"/> finds at a place.</summary>
/// <param name="Nearest">Distance to the nearest point.</param>
/// <param name="Second">Distance to the second nearest. Second minus Nearest is zero on the border between two cells.</param>
/// <param name="Id">A random number from 0 up to but excluding 1 that belongs to the nearest point.</param>
public readonly record struct CellNoise(float Nearest, float Second, float Id);

/// <summary>
/// Seeded noise on a grid with one cell per unit. Scale the position to change its size. The same arguments give the
/// same bits on every runtime, so it can place things in a level as well as shape a texture. A <c>period</c> repeats
/// the noise after that many units, for a texture whose edges match. Zero never repeats. Positions should stay within
/// a few million units, where a float still tells neighbouring points apart.
/// </summary>
public static class SeededNoise
{
    /// <summary>32 random bits for a grid point. Neighbouring points and neighbouring seeds share nothing visible.</summary>
    public static uint Hash(int x, int y = 0, int z = 0, uint seed = 0)
    {
        // The rounds and finish of xxHash32.
        uint h = seed + 374761393u + 12;
        h = BitOperations.RotateLeft(h + (uint)x * 3266489917u, 17) * 668265263u;
        h = BitOperations.RotateLeft(h + (uint)y * 3266489917u, 17) * 668265263u;
        h = BitOperations.RotateLeft(h + (uint)z * 3266489917u, 17) * 668265263u;
        h = (h ^ (h >> 15)) * 2246822519u;
        h = (h ^ (h >> 13)) * 3266489917u;
        return h ^ (h >> 16);
    }

    /// <summary>A random number from 0 up to but excluding 1 for a grid point.</summary>
    public static float At(int x, int y = 0, int z = 0, uint seed = 0) => (Hash(x, y, z, seed) >> 8) / 16777216f;

    /// <summary>Value noise from 0 to 1: a random number at each grid point and a smooth way between them.</summary>
    public static float Value(float x, uint seed = 0, int period = 0)
    {
        var a = new Axis(x, period);
        return Mix(At(a.Low, 0, 0, seed), At(a.High, 0, 0, seed), a.Fade);
    }

    /// <inheritdoc cref="Value(float, uint, int)"/>
    public static float Value(Vector2 p, uint seed = 0, int period = 0)
    {
        Axis x = new(p.X, period), y = new(p.Y, period);
        return Mix(
            Mix(At(x.Low, y.Low, 0, seed), At(x.High, y.Low, 0, seed), x.Fade),
            Mix(At(x.Low, y.High, 0, seed), At(x.High, y.High, 0, seed), x.Fade), y.Fade);
    }

    /// <inheritdoc cref="Value(float, uint, int)"/>
    public static float Value(Vector3 p, uint seed = 0, int period = 0)
    {
        Axis x = new(p.X, period), y = new(p.Y, period), z = new(p.Z, period);
        float Layer(int k, in Axis x, in Axis y) => Mix(
            Mix(At(x.Low, y.Low, k, seed), At(x.High, y.Low, k, seed), x.Fade),
            Mix(At(x.Low, y.High, k, seed), At(x.High, y.High, k, seed), x.Fade), y.Fade);
        return Mix(Layer(z.Low, x, y), Layer(z.High, x, y), z.Fade);
    }

    /// <summary>
    /// Gradient noise from -1 to 1. It is zero at every grid point and rises or falls through it, so it has fewer
    /// flat blobs than value noise. Use it for ground, clouds, wind and shake.
    /// </summary>
    public static float Gradient(float x, uint seed = 0, int period = 0)
    {
        var a = new Axis(x, period);
        float low = (At(a.Low, 0, 0, seed) * 2 - 1) * a.Offset, high = (At(a.High, 0, 0, seed) * 2 - 1) * (a.Offset - 1);
        return Mix(low, high, a.Fade) * 2;
    }

    /// <inheritdoc cref="Gradient(float, uint, int)"/>
    public static float Gradient(Vector2 p, uint seed = 0, int period = 0)
    {
        Axis x = new(p.X, period), y = new(p.Y, period);
        float Corner(int i, int j, float dx, float dy)
        {
            const float s = .70710678f;
            return (Hash(i, j, 0, seed) >> 29) switch
            {
                0 => dx, 1 => -dx, 2 => dy, 3 => -dy,
                4 => (dx + dy) * s, 5 => (dx - dy) * s, 6 => (dy - dx) * s, _ => (-dx - dy) * s
            };
        }
        float value = Mix(
            Mix(Corner(x.Low, y.Low, x.Offset, y.Offset), Corner(x.High, y.Low, x.Offset - 1, y.Offset), x.Fade),
            Mix(Corner(x.Low, y.High, x.Offset, y.Offset - 1), Corner(x.High, y.High, x.Offset - 1, y.Offset - 1), x.Fade), y.Fade);
        return Math.Clamp(value * 1.4142135f, -1, 1);
    }

    /// <inheritdoc cref="Gradient(float, uint, int)"/>
    public static float Gradient(Vector3 p, uint seed = 0, int period = 0)
    {
        Axis x = new(p.X, period), y = new(p.Y, period), z = new(p.Z, period);
        // The twelve edges of a cube, four of them twice.
        float Corner(int i, int j, int k, float dx, float dy, float dz)
        {
            uint h = Hash(i, j, k, seed) >> 28;
            float u = h < 8 ? dx : dy, v = h < 4 ? dy : h is 12 or 14 ? dx : dz;
            return ((h & 1) == 0 ? u : -u) + ((h & 2) == 0 ? v : -v);
        }
        float Layer(int k, float dz, in Axis x, in Axis y) => Mix(
            Mix(Corner(x.Low, y.Low, k, x.Offset, y.Offset, dz), Corner(x.High, y.Low, k, x.Offset - 1, y.Offset, dz), x.Fade),
            Mix(Corner(x.Low, y.High, k, x.Offset, y.Offset - 1, dz), Corner(x.High, y.High, k, x.Offset - 1, y.Offset - 1, dz), x.Fade), y.Fade);
        return Math.Clamp(Mix(Layer(z.Low, z.Offset, x, y), Layer(z.High, z.Offset - 1, x, y), z.Fade), -1, 1);
    }

    /// <summary>
    /// Gradient noise from -1 to 1 with finer and finer detail. Each of the <paramref name="octaves"/> is half as large
    /// as the last and <paramref name="gain"/> times as strong.
    /// </summary>
    public static float Fractal(Vector2 p, int octaves, uint seed = 0, float gain = .5f, int period = 0)
    {
        Check(octaves, gain, period);
        float sum = 0, total = 0, weight = 1;
        for (int i = 0; i < octaves; i++, p *= 2, weight *= gain, period *= 2)
        {
            sum += weight * Gradient(p, seed + (uint)i, period);
            total += weight;
        }
        return sum / total;
    }

    /// <inheritdoc cref="Fractal(Vector2, int, uint, float, int)"/>
    public static float Fractal(Vector3 p, int octaves, uint seed = 0, float gain = .5f, int period = 0)
    {
        Check(octaves, gain, period);
        float sum = 0, total = 0, weight = 1;
        for (int i = 0; i < octaves; i++, p *= 2, weight *= gain, period *= 2)
        {
            sum += weight * Gradient(p, seed + (uint)i, period);
            total += weight;
        }
        return sum / total;
    }

    /// <summary>
    /// Cell noise: one point in every grid cell, and the distances to the two nearest. Use it for pebbles, cracks,
    /// scales and flagstones. <paramref name="jitter"/> moves the points from the middle of their cells, at 0, to
    /// anywhere in them, at 1.
    /// </summary>
    public static CellNoise Cells(Vector2 p, uint seed = 0, float jitter = 1, int period = 0)
    {
        CheckJitter(jitter);
        Axis x = new(p.X, period), y = new(p.Y, period);
        float near = float.MaxValue, second = float.MaxValue;
        uint id = 0;
        // A point outside the rings searched so far is at least as many units away as there are rings.
        for (int ring = 0; ring == 0 || second > ring * ring; ring++)
            for (int j = -ring; j <= ring; j++)
                for (int i = -ring; i <= ring; i++)
                {
                    if (Math.Max(Math.Abs(i), Math.Abs(j)) != ring) continue;
                    uint h = Hash(Wrap(x.Cell + i, period), Wrap(y.Cell + j, period), 0, seed);
                    float dx = i + Place(h, jitter) - x.Offset, dy = j + Place(h * 2654435761u, jitter) - y.Offset;
                    Nearer(dx * dx + dy * dy, h, ref near, ref second, ref id);
                }
        return Found(near, second, id);
    }

    /// <inheritdoc cref="Cells(Vector2, uint, float, int)"/>
    public static CellNoise Cells(Vector3 p, uint seed = 0, float jitter = 1, int period = 0)
    {
        CheckJitter(jitter);
        Axis x = new(p.X, period), y = new(p.Y, period), z = new(p.Z, period);
        float near = float.MaxValue, second = float.MaxValue;
        uint id = 0;
        for (int ring = 0; ring == 0 || second > ring * ring; ring++)
            for (int k = -ring; k <= ring; k++)
                for (int j = -ring; j <= ring; j++)
                    for (int i = -ring; i <= ring; i++)
                    {
                        if (Math.Max(Math.Max(Math.Abs(i), Math.Abs(j)), Math.Abs(k)) != ring) continue;
                        uint h = Hash(Wrap(x.Cell + i, period), Wrap(y.Cell + j, period), Wrap(z.Cell + k, period), seed);
                        float dx = i + Place(h, jitter) - x.Offset, dy = j + Place(h * 2654435761u, jitter) - y.Offset,
                            dz = k + Place(h * 1597334677u, jitter) - z.Offset;
                        Nearer(dx * dx + dy * dy + dz * dz, h, ref near, ref second, ref id);
                    }
        return Found(near, second, id);
    }

    private static float Place(uint h, float jitter) => .5f + jitter * ((h >> 8) / 16777216f - .5f);

    private static void Nearer(float square, uint h, ref float near, ref float second, ref uint id)
    {
        if (square < near) (second, near, id) = (near, square, h);
        else if (square < second) second = square;
    }

    private static CellNoise Found(float near, float second, uint id) =>
        new(MathF.Sqrt(near), MathF.Sqrt(second), (id * 3812015801u >> 8) / 16777216f);

    private static void CheckJitter(float jitter)
    {
        if (!(jitter is >= 0 and <= 1)) throw new ArgumentOutOfRangeException(nameof(jitter), "Expected a jitter from 0 to 1.");
    }

    private static void Check(int octaves, float gain, int period)
    {
        if (octaves is < 1 or > 16) throw new ArgumentOutOfRangeException(nameof(octaves), "Expected 1 to 16 octaves.");
        if (!(gain is > 0 and <= 1)) throw new ArgumentOutOfRangeException(nameof(gain), "Expected a gain above 0 and up to 1.");
        if (period > int.MaxValue >> octaves) throw new ArgumentOutOfRangeException(nameof(period), "The finest octave's period is too large.");
    }

    // Not float.Lerp, which may use a fused multiply-add where the processor has one and round differently.
    private static float Mix(float a, float b, float t) => a + (b - a) * t;

    private static int Wrap(int i, int period)
    {
        if (period <= 0) return i;
        i %= period;
        return i < 0 ? i + period : i;
    }

    private readonly struct Axis
    {
        public readonly int Cell, Low, High;
        public readonly float Offset, Fade;

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        public Axis(float at, int period)
        {
            if (period < 0) throw new ArgumentOutOfRangeException(nameof(period), "Expected a period of zero or more.");
            float floor = MathF.Floor(at);
            Cell = (int)floor;
            Offset = at - floor;
            Fade = Offset * Offset * Offset * (Offset * (Offset * 6 - 15) + 10);
            Low = Wrap(Cell, period);
            High = Wrap(Cell + 1, period);
        }
    }
}
