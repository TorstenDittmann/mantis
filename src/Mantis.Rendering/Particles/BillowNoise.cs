using System.Numerics;

namespace Mantis.Rendering;

/// <summary>
/// The tileable noise that shapes smoke, fire and haze: two octaves of gradient noise with eight cells along each edge
/// of the volume. Red, green and blue hold its slope and alpha its value, all centered on one half.
/// </summary>
internal static class BillowNoise
{
    private const int Size = 32, Cells = 8;
    private static readonly Lazy<VolumeTexture> Lazy = new(Build);

    internal static VolumeTexture Volume => Lazy.Value;

    private static VolumeTexture Build()
    {
        var values = new float[Size * Size * Size];
        var coarse = Gradients(Cells, 5);
        var fine = Gradients(Cells * 2, 11);
        for (int z = 0, n = 0; z < Size; z++)
            for (int y = 0; y < Size; y++)
                for (int x = 0; x < Size; x++, n++)
                {
                    var p = new Vector3(x, y, z) * ((float)Cells / Size);
                    values[n] = Gradient(coarse, Cells, p) + .45f * Gradient(fine, Cells * 2, p * 2);
                }
        float At(int x, int y, int z) => values[((z & Size - 1) * Size + (y & Size - 1)) * Size + (x & Size - 1)];
        var pixels = new byte[values.Length * 4];
        for (int z = 0, n = 0; z < Size; z++)
            for (int y = 0; y < Size; y++)
                for (int x = 0; x < Size; x++, n += 4)
                {
                    pixels[n] = Byte((At(x + 1, y, z) - At(x - 1, y, z)) * .9f);
                    pixels[n + 1] = Byte((At(x, y + 1, z) - At(x, y - 1, z)) * .9f);
                    pixels[n + 2] = Byte((At(x, y, z + 1) - At(x, y, z - 1)) * .9f);
                    pixels[n + 3] = Byte(At(x, y, z) * .75f);
                }
        return new VolumeTexture(Size, Size, Size, pixels);

        static byte Byte(float v) => (byte)MathF.Round(Math.Clamp(v + .5f, 0, 1) * 255);
    }

    // One unit vector per cell corner.
    private static Vector3[] Gradients(int cells, uint seed)
    {
        var gradients = new Vector3[cells * cells * cells];
        for (int i = 0; i < gradients.Length; i++)
        {
            float z = 2 * ParticleEmitter.Unit(seed, i, 0) - 1, angle = MathF.Tau * ParticleEmitter.Unit(seed, i, 1);
            float ring = MathF.Sqrt(MathF.Max(0, 1 - z * z));
            gradients[i] = new(ring * MathF.Cos(angle), ring * MathF.Sin(angle), z);
        }
        return gradients;
    }

    private static float Gradient(Vector3[] gradients, int cells, Vector3 p)
    {
        int x = (int)p.X, y = (int)p.Y, z = (int)p.Z;
        var f = p - new Vector3(x, y, z);
        var s = f * f * f * (f * (f * 6 - new Vector3(15)) + new Vector3(10));
        float Corner(int i, int j, int k) => Vector3.Dot(f - new Vector3(i, j, k),
            gradients[((z + k) % cells * cells + (y + j) % cells) * cells + (x + i) % cells]);
        float Row(int j, int k) => float.Lerp(Corner(0, j, k), Corner(1, j, k), s.X);
        return float.Lerp(float.Lerp(Row(0, 0), Row(1, 0), s.Y), float.Lerp(Row(0, 1), Row(1, 1), s.Y), s.Z);
    }
}
