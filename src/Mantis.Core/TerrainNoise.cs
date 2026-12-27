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
    private readonly record struct Octave(double Frequency, double Amplitude, ulong Key, bool Ridged);
    private readonly Octave[] _octaves;

    // Adjacent heights and scatter points often lie in the same lattice cell. Keep its
    // four gradient hashes per octave on the sampling thread. Entries hold no terrain references.
    private struct Cell
    {
        public bool Ready;
        public ulong Key;
        public long X, Z;
        public ulong A, B, C, D;
    }

    private const int Slots = 64;
    [ThreadStatic] private static Cell[]? _cells;

    public ulong Seed { get; }
    public float BaseHeight { get; }

    public TerrainNoise(ulong seed, float baseHeight, params ReadOnlySpan<TerrainLayer> layers)
    {
        if (!float.IsFinite(baseHeight)) throw new ArgumentOutOfRangeException(nameof(baseHeight));
        int count = 0;
        foreach (var layer in layers)
        {
            if (!(layer.Wavelength > 0) || !float.IsFinite(layer.Wavelength) || !float.IsFinite(layer.Amplitude) || layer.Octaves is < 1 or > 16)
                throw new ArgumentException("Expected a positive wavelength, a finite amplitude and 1 to 16 octaves.", nameof(layers));
            count += layer.Octaves;
        }
        Seed = seed;
        BaseHeight = baseHeight;
        _octaves = new Octave[count];
        int next = 0;
        for (int i = 0; i < layers.Length; i++)
        {
            var layer = layers[i];
            double frequency = 1.0 / layer.Wavelength, amplitude = layer.Amplitude;
            for (int octave = 0; octave < layer.Octaves; octave++, frequency *= 2, amplitude *= .5)
            {
                ulong key = Mix(seed + (ulong)(i * 16 + octave + 1) * 0x9E3779B97F4A7C15);
                _octaves[next++] = new(frequency, amplitude, key, layer.Ridged);
            }
        }
    }

    /// <summary>Height at a world XZ position.</summary>
    public float Height(float x, float z)
    {
        double height = BaseHeight;
        var cells = _cells ??= new Cell[Slots];
        foreach (ref readonly var octave in _octaves.AsSpan())
        {
            // The index only chooses a slot. Check the entire key and both coordinates below.
            ref var cell = ref cells[octave.Key % Slots];
            double n = Gradient(x * octave.Frequency, z * octave.Frequency, octave.Key, ref cell);
            height += octave.Amplitude * (octave.Ridged ? (1 - Math.Abs(n)) * (1 - Math.Abs(n)) : n);
        }
        return (float)height;
    }

    // Gradient noise on the integer lattice with a quintic fade, scaled to about -1 to 1.
    private static double Gradient(double x, double z, ulong key, ref Cell cell)
    {
        double fx = Math.Floor(x), fz = Math.Floor(z);
        long ix = (long)fx, iz = (long)fz;
        x -= fx;
        z -= fz;
        double u = x * x * x * (x * (x * 6 - 15) + 10), v = z * z * z * (z * (z * 6 - 15) + 10);
        if (!cell.Ready || cell.Key != key || cell.X != ix || cell.Z != iz)
        {
            cell.Ready = true;
            cell.Key = key;
            cell.X = ix;
            cell.Z = iz;
            const ulong dx = 0x8CB92BA72F3D8DD7, dz = 0xD6E8FEB86659FD93;
            ulong origin = (ulong)ix * dx + (ulong)iz * dz;
            // Flip the top bit of each half so its signed value equals the original unsigned value minus 2^31.
            // Keep both gradients in those units and apply the exact binary scale once.
            const ulong signs = 0x8000000080000000;
            cell.A = Mix(key ^ Mix(origin)) ^ signs;
            cell.B = Mix(key ^ Mix(origin + dx)) ^ signs;
            cell.C = Mix(key ^ Mix(origin + dz)) ^ signs;
            cell.D = Mix(key ^ Mix(origin + dx + dz)) ^ signs;
        }
        double low = Dot(cell.A, x, z), high = Dot(cell.C, x, z - 1);
        low += u * (Dot(cell.B, x - 1, z) - low);
        high += u * (Dot(cell.D, x - 1, z - 1) - high);
        return (low + v * (high - low)) * (1.5 / 2147483648.0);
    }

    private static double Dot(ulong gradient, double x, double z) =>
        (int)gradient * x + (int)(gradient >> 32) * z;

    private static ulong Mix(ulong h)
    {
        h = (h ^ (h >> 30)) * 0xBF58476D1CE4E5B9;
        h = (h ^ (h >> 27)) * 0x94D049BB133111EB;
        return h ^ (h >> 31);
    }
}
