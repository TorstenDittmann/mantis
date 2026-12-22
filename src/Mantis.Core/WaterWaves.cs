using System.Numerics;

namespace Mantis.Core;

/// <summary>
/// Ocean waves as a sum of eight Gerstner waves that travel around one direction. Crests are sharper than troughs,
/// because the water also moves sideways. The water program draws the same waves from the same numbers. Results are
/// the same bits on every runtime.
/// </summary>
public sealed class WaterWaves
{
    /// <summary>Waves in the sum.</summary>
    public const int Count = 8;

    // Kept in step with water.glsl: wavelength against the longest wave, sideways turn and phase in turns.
    private static readonly double[] Ratios = [1, .72, .53, .37, .26, .18, .125, .085];
    private static readonly double[] Turns = [0, .55, -.7, .3, -1, .9, -.45, .7];
    private static readonly double[] Phases = [0, .37, .71, .13, .59, .83, .29, .47];

    private readonly double[] _dx = new double[Count], _dz = new double[Count], _k = new double[Count], _amplitude = new double[Count],
        _frequency = new double[Count];
    private readonly double _sharpness;

    /// <param name="direction">Where the waves travel, in X and Z. The length does not matter.</param>
    /// <param name="wavelength">Distance between the crests of the longest wave.</param>
    /// <param name="height">Significant height: the mean from trough to crest of the highest third.</param>
    /// <param name="spread">How far the shorter waves turn away from the direction. Zero makes long parallel crests.</param>
    /// <param name="choppiness">From 0 for round waves to 1 for the sharpest crests that do not fold over.</param>
    public WaterWaves(Vector2 direction, float wavelength, float height, float spread = .7f, float choppiness = .6f)
    {
        double length = Math.Sqrt((double)direction.X * direction.X + (double)direction.Y * direction.Y);
        if (!(length > 0) || !double.IsFinite(length)) throw new ArgumentException("Expected a direction.", nameof(direction));
        if (!(wavelength > 0) || !float.IsFinite(wavelength)) throw new ArgumentOutOfRangeException(nameof(wavelength));
        if (!(height >= 0) || !(height <= wavelength / 7)) throw new ArgumentOutOfRangeException(nameof(height), "Waves break above a seventh of their length.");
        if (!(spread >= 0) || !(spread <= 4)) throw new ArgumentOutOfRangeException(nameof(spread));
        if (!(choppiness >= 0) || !(choppiness <= 1)) throw new ArgumentOutOfRangeException(nameof(choppiness));
        Direction = new((float)(direction.X / length), (float)(direction.Y / length));
        (Wavelength, Height, Spread, Choppiness) = (wavelength, height, spread, choppiness);

        double energy = 0, steepness = 0;
        for (int i = 0; i < Count; i++) energy += Ratios[i] * Ratios[i] * .5;
        // Four standard deviations of the surface are the significant height.
        double scale = height / (4 * Math.Sqrt(energy));
        for (int i = 0; i < Count; i++)
        {
            double x = Direction.X - Turns[i] * spread * Direction.Y, z = Direction.Y + Turns[i] * spread * Direction.X;
            double turned = Math.Sqrt(x * x + z * z);
            double wave = wavelength * Ratios[i];
            (_dx[i], _dz[i]) = (x / turned, z / turned);
            _k[i] = 1 / wave;
            _amplitude[i] = scale * Ratios[i];
            _frequency[i] = Math.Sqrt(Gravity / (2 * Math.PI * wave));
            steepness += 2 * Math.PI * _k[i] * _amplitude[i];
        }
        Amplitude = (float)scale;
        // The surface folds over where the sum of steepness times sharpness reaches one.
        _sharpness = steepness > 0 ? choppiness * Math.Min(1.6, .9 / steepness) : 0;
    }

    private const double Gravity = 9.81;

    public Vector2 Direction { get; }
    public float Wavelength { get; }
    public float Height { get; }
    public float Spread { get; }
    public float Choppiness { get; }
    /// <summary>Amplitude of the longest wave. The others follow in proportion to their wavelength.</summary>
    public float Amplitude { get; }
    /// <summary>Sideways motion against the vertical one.</summary>
    public float Sharpness => (float)_sharpness;
    /// <summary>The highest the surface can rise above the rest level.</summary>
    public float Reach { get { double sum = 0; foreach (double a in _amplitude) sum += a; return (float)sum; } }

    // How much of a wave is left over ground at a depth. The longest keeps a little at the shore, as swash.
    internal static double Shoal(double depth, double k, int wave)
    {
        double q = Math.Max(depth, 0) * k * 2 * Math.PI;
        return Math.Max(1 - 1 / (1 + q + 2 * q * q), wave == 0 ? .12 : 0);
    }

    /// <summary>The surface over a point in deep water: its height above the rest level, its slope and the motion of the water.</summary>
    public void Sample(float x, float z, double seconds, out float offset, out Vector3 normal, out Vector3 velocity)
    {
        Sample(x, z, seconds, null, out double height, out normal, out velocity);
        offset = (float)height;
    }

    /// <summary>
    /// The surface over a point at a time. Offset is the height above the rest level, and velocity the motion of the
    /// water at the surface.
    /// </summary>
    /// <param name="depth">Depth of the water at rest as a function of X and Z, or null for deep water.</param>
    internal void Sample(double x, double z, double seconds, Func<double, double, double>? depth, out double offset, out Vector3 normal, out Vector3 velocity)
    {
        // Find the water that has moved here. Each step reduces the error by the steepness of the waves.
        double px = x, pz = z;
        for (int i = 0; i < 16 && _sharpness > 0; i++)
        {
            Displace(px, pz, seconds, depth, out double sx, out double sz);
            double ex = x - sx - px, ez = z - sz - pz;
            (px, pz) = (px + ex, pz + ez);
            if (ex * ex + ez * ez < 1e-8) break;
        }
        double d = depth?.Invoke(px, pz) ?? double.PositiveInfinity;
        double y = 0, xx = 1, xz = 0, zz = 1, rx = 0, rz = 0, vx = 0, vy = 0, vz = 0;
        for (int i = 0; i < Count; i++)
        {
            double a = depth == null ? _amplitude[i] : _amplitude[i] * Shoal(d, _k[i], i);
            double turns = (px * _dx[i] + pz * _dz[i]) * _k[i] - Wrap(seconds * _frequency[i]) + Phases[i];
            double sin = WaterMath.Sin(turns), cos = WaterMath.Sin(turns + .25);
            double slope = 2 * Math.PI * _k[i] * a, speed = 2 * Math.PI * _frequency[i] * a;
            y += a * sin;
            rx += _dx[i] * slope * cos;
            rz += _dz[i] * slope * cos;
            double fold = _sharpness * slope * sin;
            xx -= fold * _dx[i] * _dx[i];
            xz -= fold * _dx[i] * _dz[i];
            zz -= fold * _dz[i] * _dz[i];
            vx += _dx[i] * speed * sin;
            vz += _dz[i] * speed * sin;
            vy -= speed * cos;
        }
        // The cross product of the two directions along the surface.
        double nx = rz * xz - rx * zz, ny = xx * zz - xz * xz, nz = rx * xz - rz * xx;
        double length = Math.Sqrt(nx * nx + ny * ny + nz * nz);
        offset = y;
        normal = new((float)(nx / length), (float)(ny / length), (float)(nz / length));
        velocity = new((float)vx, (float)vy, (float)vz);
    }

    private void Displace(double x, double z, double seconds, Func<double, double, double>? depth, out double sx, out double sz)
    {
        (sx, sz) = (0, 0);
        double d = depth?.Invoke(x, z) ?? double.PositiveInfinity;
        for (int i = 0; i < Count; i++)
        {
            double a = depth == null ? _amplitude[i] : _amplitude[i] * Shoal(d, _k[i], i);
            double cos = WaterMath.Sin((x * _dx[i] + z * _dz[i]) * _k[i] - Wrap(seconds * _frequency[i]) + Phases[i] + .25);
            sx += _sharpness * a * _dx[i] * cos;
            sz += _sharpness * a * _dz[i] * cos;
        }
    }

    private static double Wrap(double turns) => turns - Math.Floor(turns);
}

internal static class WaterMath
{
    /// <summary>The sine of an angle in turns, from basic arithmetic only. Math.Sin differs between platforms.</summary>
    public static double Sin(double turns)
    {
        turns -= Math.Floor(turns + .5);
        if (turns > .25) turns = .5 - turns;
        else if (turns < -.25) turns = -.5 - turns;
        double x = turns * (2 * Math.PI), s = x * x;
        return x * (1 + s * (-1.0 / 6 + s * (1.0 / 120 + s * (-1.0 / 5040 + s * (1.0 / 362880 + s * (-1.0 / 39916800 + s / 6227020800))))));
    }
}
