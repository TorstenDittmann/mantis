namespace Mantis.Core;

/// <summary>
/// One band of terrain noise. Each octave halves the wavelength and the amplitude. A ridged band folds the noise
/// into sharp crests, from zero in the valleys up to about the amplitude.
/// </summary>
public readonly record struct TerrainLayer(float Wavelength, float Amplitude, int Octaves = 1, bool Ridged = false);

/// <summary>
/// Seeded height function for <see cref="Terrain"/>. The same seed and layers give the same bits on every runtime,
/// because it uses only basic arithmetic and an integer hash.
/// </summary>
public sealed class TerrainNoise
{
    private readonly TerrainLayer[] _layers;

    public ulong Seed { get; }
    public float BaseHeight { get; }

    public TerrainNoise(ulong seed, float baseHeight, params ReadOnlySpan<TerrainLayer> layers)
    {
        if (!float.IsFinite(baseHeight)) throw new ArgumentOutOfRangeException(nameof(baseHeight));
        foreach (var layer in layers)
            if (!(layer.Wavelength > 0) || !float.IsFinite(layer.Wavelength) || !float.IsFinite(layer.Amplitude) || layer.Octaves is < 1 or > 16)
                throw new ArgumentException("Expected a positive wavelength, a finite amplitude and 1 to 16 octaves.", nameof(layers));
        Seed = seed;
        BaseHeight = baseHeight;
        _layers = layers.ToArray();
    }

    /// <summary>Height at a world XZ position.</summary>
    public float Height(float x, float z)
    {
        double height = BaseHeight;
        for (int i = 0; i < _layers.Length; i++)
        {
            var layer = _layers[i];
            double frequency = 1.0 / layer.Wavelength, amplitude = layer.Amplitude;
            for (int octave = 0; octave < layer.Octaves; octave++, frequency *= 2, amplitude *= .5)
            {
                double n = Gradient(x * frequency, z * frequency, Mix(Seed + (ulong)(i * 16 + octave + 1) * 0x9E3779B97F4A7C15));
                height += amplitude * (layer.Ridged ? (1 - Math.Abs(n)) * (1 - Math.Abs(n)) : n);
            }
        }
        return (float)height;
    }

    // Gradient noise on the integer lattice with a quintic fade, scaled to about -1 to 1.
    private static double Gradient(double x, double z, ulong key)
    {
        double fx = Math.Floor(x), fz = Math.Floor(z);
        long ix = (long)fx, iz = (long)fz;
        x -= fx;
        z -= fz;
        double u = x * x * x * (x * (x * 6 - 15) + 10), v = z * z * z * (z * (z * 6 - 15) + 10);
        double low = Corner(ix, iz, x, z, key), high = Corner(ix, iz + 1, x, z - 1, key);
        low += u * (Corner(ix + 1, iz, x - 1, z, key) - low);
        high += u * (Corner(ix + 1, iz + 1, x - 1, z - 1, key) - high);
        return (low + v * (high - low)) * 1.5;
    }

    private static double Corner(long ix, long iz, double x, double z, ulong key)
    {
        ulong hash = Mix(key ^ Mix((ulong)ix * 0x8CB92BA72F3D8DD7 + (ulong)iz * 0xD6E8FEB86659FD93));
        double gx = (uint)hash / 2147483648.0 - 1, gz = (uint)(hash >> 32) / 2147483648.0 - 1;
        return gx * x + gz * z;
    }

    private static ulong Mix(ulong h)
    {
        h = (h ^ (h >> 30)) * 0xBF58476D1CE4E5B9;
        h = (h ^ (h >> 27)) * 0x94D049BB133111EB;
        return h ^ (h >> 31);
    }
}
