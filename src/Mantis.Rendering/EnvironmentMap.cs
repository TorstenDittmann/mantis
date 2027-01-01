using System.Buffers.Binary;
using System.Numerics;
using System.Runtime.InteropServices;
using System.Security.Cryptography;

namespace Mantis.Rendering;

/// <summary>
/// Baked linear RGBA16F atlas. Columns are +X, -X, +Y, -Y, +Z, -Z. Rows 0..5 prefilter
/// GGX reflections, row 6 stores irradiance / pi and tile (0,7) stores the split-sum BRDF.
/// Each tile has one texel of padding on all sides. Treat Pixels as immutable after loading.
/// </summary>
public sealed class EnvironmentMap
{
    private const int MaxSize = 256;
    private const ushort Version = 1;
    public int Size { get; }
    public int Width => 6 * (Size + 2);
    public int Height => 8 * (Size + 2);
    public Half[] Pixels { get; }

    private EnvironmentMap(int size)
    {
        Size = size;
        Pixels = new Half[Width * Height * 4];
    }

    /// <summary>
    /// Bake once from a top-down, linear equirectangular image. +X is the center, +Z is
    /// three quarters across and +Y is up. Input channels must be in the range [0, 65504].
    /// </summary>
    public static EnvironmentMap Bake(int width, int height, ReadOnlySpan<Vector3> radiance,
        int size = 32, int samples = 128) => Bake(width, height, radiance, size, samples, default);

    /// <summary>Prepare the same map offline with cooperative cancellation between rows.</summary>
    public static EnvironmentMap Bake(int width, int height, ReadOnlySpan<Vector3> radiance,
        int size, int samples, CancellationToken token)
    {
        token.ThrowIfCancellationRequested();
        if (size is < 1 or > MaxSize) throw new ArgumentOutOfRangeException(nameof(size));
        if (samples is < 1 or > 4096) throw new ArgumentOutOfRangeException(nameof(samples));
        if (width <= 0 || height <= 0 || (long)width * height != radiance.Length)
            throw new ArgumentException("Expected one radiance value per pixel of a nonempty image.");
        foreach (ref readonly var c in radiance)
            if (!(c.X is >= 0 and <= 65504 && c.Y is >= 0 and <= 65504 && c.Z is >= 0 and <= 65504))
                throw new ArgumentException("Expected finite nonnegative RGB values within half range.", nameof(radiance));

        var map = new EnvironmentMap(size);
        var sequence = Hammersley(samples);
        var kernel = new Vector3[samples];
        for (int row = 0; row <= 6; row++)
        {
            // For reflections V = N. A tangent-space kernel can be reused for the entire row.
            bool diffuse = row == 6;
            int count = 0;
            float weight = 0;
            if (row > 0)
            {
                foreach (var sample in sequence)
                {
                    var h = Ggx(sample, diffuse ? 1 : row * .2f);
                    // GGX at roughness 1 also gives a cosine-weighted hemisphere.
                    var l = diffuse ? h : 2 * h.Z * h - Vector3.UnitZ;
                    if (l.Z <= 0) continue;
                    kernel[count++] = l;
                    weight += diffuse ? 1 : l.Z;
                }
            }
            for (int face = 0; face < 6; face++)
                for (int y = -1; y <= size; y++)
                    for (int x = -1; x <= size; x++)
                    {
                        if (x == -1) token.ThrowIfCancellationRequested();
                        // Project the gutter past the edge of the face, into the neighboring directions.
                        var n = Direction(face, (2 * x + 1f) / size - 1, (2 * y + 1f) / size - 1);
                        Vector3 rgb;
                        if (row == 0) rgb = Sample(width, height, radiance, n);
                        else
                        {
                            var up = MathF.Abs(n.Y) > .999f ? Vector3.UnitZ : Vector3.UnitY;
                            var tangent = Vector3.Normalize(Vector3.Cross(up, n));
                            var bitangent = Vector3.Cross(n, tangent);
                            Vector3 sum = default;
                            foreach (var l in kernel.AsSpan(0, count))
                            {
                                var d = tangent * l.X + bitangent * l.Y + n * l.Z;
                                sum += Sample(width, height, radiance, d) * (diffuse ? 1 : l.Z);
                            }
                            rgb = sum / weight;
                        }
                        map.Store(face, row, x, y, rgb);
                    }
        }
        map.IntegrateBrdf(sequence, kernel, token);
        return map;
    }

    /// <summary>
    /// The same light with each color channel scaled. Filtering is linear, so this gives the map that Bake makes
    /// from the scaled radiance, up to rounding, at a small part of the cost. Use it for a sky that changes color
    /// but not shape, such as the steps of a sunrise. Light brighter than a half float holds is clamped.
    /// </summary>
    public EnvironmentMap Tinted(Vector3 tint)
    {
        if (!(tint.X is >= 0 and <= float.MaxValue && tint.Y is >= 0 and <= float.MaxValue && tint.Z is >= 0 and <= float.MaxValue))
            throw new ArgumentOutOfRangeException(nameof(tint), "Expected finite nonnegative factors.");
        var map = new EnvironmentMap(Size);
        Pixels.CopyTo(map.Pixels, 0);
        // The last row holds the BRDF, which does not depend on the light.
        var light = map.Pixels.AsSpan(0, 7 * (Size + 2) * Width * 4);
        for (int i = 0; i < light.Length; i += 4)
        {
            light[i] = (Half)MathF.Min((float)light[i] * tint.X, 65504);
            light[i + 1] = (Half)MathF.Min((float)light[i + 1] * tint.Y, 65504);
            light[i + 2] = (Half)MathF.Min((float)light[i + 2] * tint.Z, 65504);
        }
        return map;
    }

    /// <summary>
    /// A fixed set of samples that filters many panoramas of one size quickly, for skies that change while a game
    /// runs. It reads the nearest texel per sample, so it suits smooth radiance.
    /// </summary>
    internal sealed class Filter
    {
        private readonly int _width, _height;
        private readonly EnvironmentMap _template;
        // One run of panorama texels per output texel, in Store order, for the rows from first reflection to diffuse.
        private readonly int[][] _taps = new int[6][];
        private readonly Vector3[] _normals;
        private readonly float[][] _weights = new float[6][];

        public Filter(int size, int samples, int width, int height)
        {
            (_width, _height) = (width, height);
            // Map replaces all seven rows of radiance. Only the BRDF depends on the
            // sample sequence alone, so there is no panorama to filter here.
            _template = new EnvironmentMap(size);
            var sequence = Hammersley(samples);
            _template.IntegrateBrdf(sequence, new Vector3[samples], default);
            _normals = new Vector3[6 * (size + 2) * (size + 2)];
            for (int face = 0, i = 0; face < 6; face++)
                for (int y = -1; y <= size; y++)
                    for (int x = -1; x <= size; x++) _normals[i++] = Direction(face, (2 * x + 1f) / size - 1, (2 * y + 1f) / size - 1);
            for (int row = 1; row <= 6; row++)
            {
                bool diffuse = row == 6;
                var kernel = new List<Vector3>();
                foreach (var sample in sequence)
                {
                    var h = Ggx(sample, diffuse ? 1 : row * .2f);
                    var l = diffuse ? h : 2 * h.Z * h - Vector3.UnitZ;
                    if (l.Z > 0) kernel.Add(l);
                }
                float total = diffuse ? kernel.Count : kernel.Sum(l => l.Z);
                _weights[row - 1] = [.. kernel.Select(l => (diffuse ? 1 : l.Z) / total)];
                var taps = new int[checked(_normals.Length * kernel.Count)];
                int at = 0;
                foreach (var n in _normals)
                {
                    var up = MathF.Abs(n.Y) > .999f ? Vector3.UnitZ : Vector3.UnitY;
                    var tangent = Vector3.Normalize(Vector3.Cross(up, n));
                    var bitangent = Vector3.Cross(n, tangent);
                    foreach (var l in kernel)
                    {
                        var d = tangent * l.X + bitangent * l.Y + n * l.Z;
                        int x = (int)((.5f + MathF.Atan2(d.Z, d.X) / MathF.Tau) * width);
                        int y = (int)((.5f - MathF.Asin(Math.Clamp(d.Y, -1, 1)) / MathF.PI) * height);
                        taps[at++] = Math.Clamp(y, 0, height - 1) * width + Math.Clamp(x, 0, width - 1);
                    }
                }
                _taps[row - 1] = taps;
            }
        }

        /// <summary>Rows of filtered light: mirror reflections, five rougher ones and diffuse light.</summary>
        public const int Rows = 7;
        /// <summary>Texels in one row, padding included.</summary>
        public int Texels => _normals.Length;

        /// <summary>Filter one face of one row into an array of <see cref="Rows"/> times <see cref="Texels"/> colors.</summary>
        public void Face(ReadOnlySpan<Vector3> radiance, int row, int face, Span<Vector3> destination)
        {
            if (radiance.Length != _width * _height) throw new ArgumentException("Expected one value per panorama texel.");
            int count = Texels / 6, first = face * count;
            destination = destination.Slice(row * Texels + first, count);
            if (row == 0)
            {
                for (int i = 0; i < count; i++) destination[i] = Sample(_width, _height, radiance, _normals[first + i]);
                return;
            }
            ReadOnlySpan<float> weights = _weights[row - 1];
            ReadOnlySpan<int> taps = _taps[row - 1].AsSpan(first * weights.Length, count * weights.Length);
            for (int i = 0; i < count; i++)
            {
                Vector3 sum = default;
                for (int k = 0; k < weights.Length; k++) sum += radiance[taps[k]] * weights[k];
                taps = taps[weights.Length..];
                destination[i] = sum;
            }
        }

        /// <summary>Texels to blend for light turned about +Y, with the shares of the next column and row.</summary>
        public (int Texel, float X, float Y)[] Turn(float angle)
        {
            var (s, c) = MathF.SinCos(angle);
            int size = _template.Size, pitch = size + 2;
            return [.. _normals.Select(n =>
            {
                float x = n.X * c + n.Z * s, y = n.Y, z = n.Z * c - n.X * s;
                float ax = MathF.Abs(x), ay = MathF.Abs(y), az = MathF.Abs(z);
                // The inverse of Direction.
                var (face, u, v) = ax >= ay && ax >= az ? (x > 0 ? 0 : 1, -z / x, -y / ax)
                    : ay >= az ? (y > 0 ? 2 : 3, x / ay, z / y)
                    : (z > 0 ? 4 : 5, x / z, -y / az);
                u = (u + 1) * size / 2 + .5f;
                v = (v + 1) * size / 2 + .5f;
                int left = Math.Min((int)u, size), top = Math.Min((int)v, size);
                return ((face * pitch + top) * pitch + left, u - left, v - top);
            })];
        }

        /// <summary>A map of filtered colors.</summary>
        public EnvironmentMap Map(ReadOnlySpan<Vector3> light)
        {
            var map = new EnvironmentMap(_template.Size);
            int pitch = map.Size + 2, at = 0;
            int brdf = Rows * pitch * map.Width * 4;
            _template.Pixels.AsSpan(brdf).CopyTo(map.Pixels.AsSpan(brdf));
            for (int row = 0; row < Rows; row++)
                for (int face = 0; face < 6; face++)
                    for (int y = -1; y <= map.Size; y++)
                    {
                        int offset = ((row * pitch + y + 1) * map.Width + face * pitch) * 4;
                        for (int x = 0; x < pitch; x++, offset += 4)
                        {
                            var color = light[at++];
                            map.Pixels[offset] = (Half)color.X;
                            map.Pixels[offset + 1] = (Half)color.Y;
                            map.Pixels[offset + 2] = (Half)color.Z;
                            map.Pixels[offset + 3] = (Half)1;
                        }
                    }
            return map;
        }
    }

    private static Vector3 Direction(int face, float s, float t) => Vector3.Normalize(face switch
    {
        0 => new(1, -t, -s), 1 => new(-1, -t, s),
        2 => new(s, 1, t), 3 => new(s, -1, -t),
        4 => new(s, -t, 1), _ => new(-s, -t, -1)
    });

    private static Vector3 Sample(int width, int height, ReadOnlySpan<Vector3> pixels, Vector3 direction)
    {
        // Bilinear at texel centers. Longitude wraps, latitude clamps at the poles.
        float x = (.5f + MathF.Atan2(direction.Z, direction.X) / MathF.Tau) * width - .5f;
        float y = (.5f - MathF.Asin(Math.Clamp(direction.Y, -1, 1)) / MathF.PI) * height - .5f;
        int floor = (int)MathF.Floor(x);
        float u = x - floor;
        int a = floor < 0 ? width - 1 : floor >= width ? 0 : floor;
        int b = a + 1 == width ? 0 : a + 1;
        int top = Math.Clamp((int)y, 0, height - 1);
        int bottom = Math.Min(top + 1, height - 1);
        return Vector3.Lerp(
            Vector3.Lerp(pixels[top * width + a], pixels[top * width + b], u),
            Vector3.Lerp(pixels[bottom * width + a], pixels[bottom * width + b], u),
            Math.Clamp(y - top, 0, 1));
    }

    // Precompute the azimuth and base-2 radical inverse for the Hammersley sequence.
    private static Vector3[] Hammersley(int samples)
    {
        var sequence = new Vector3[samples];
        for (int i = 0; i < samples; i++)
        {
            float v = 0, bit = .5f;
            for (int value = i; value != 0; value >>= 1, bit *= .5f)
                if ((value & 1) != 0) v += bit;
            var (sin, cos) = MathF.SinCos(MathF.Tau * i / samples);
            sequence[i] = new(cos, sin, v);
        }
        return sequence;
    }

    private static Vector3 Ggx(Vector3 sample, float roughness)
    {
        float alpha = roughness * roughness;
        float cos2 = (1 - sample.Z) / (1 + (alpha * alpha - 1) * sample.Z);
        float sin = MathF.Sqrt(MathF.Max(0, 1 - cos2));
        return new(sample.X * sin, sample.Y * sin, MathF.Sqrt(cos2));
    }

    private void IntegrateBrdf(Vector3[] sequence, Vector3[] halfVectors, CancellationToken token)
    {
        // Split Schlick Fresnel into F0 * A + B. Use the lit shader's height-correlated
        // Smith visibility and divide by the GGX half-vector sampling PDF.
        for (int y = -1; y <= Size; y++)
        {
            token.ThrowIfCancellationRequested();
            float roughness = (Math.Clamp(y, 0, Size - 1) + .5f) / Size;
            float a2 = roughness * roughness * roughness * roughness;
            for (int i = 0; i < sequence.Length; i++) halfVectors[i] = Ggx(sequence[i], roughness);
            for (int x = -1; x <= Size; x++)
            {
                float nv = (Math.Clamp(x, 0, Size - 1) + .5f) / Size;
                float vx = MathF.Sqrt(1 - nv * nv);
                float lambdaV = MathF.Sqrt(nv * nv * (1 - a2) + a2);
                float a = 0, b = 0;
                foreach (var h in halfVectors)
                {
                    float vh = MathF.Min(1, vx * h.X + nv * h.Z);
                    float nl = 2 * vh * h.Z - nv;
                    if (nl <= 0) continue;
                    float smith = nl * lambdaV + nv * MathF.Sqrt(nl * nl * (1 - a2) + a2);
                    float weight = 2 * nl * vh / (h.Z * smith);
                    float f = 1 - vh;
                    float fresnel = f * f * f * f * f;
                    a += weight * (1 - fresnel);
                    b += weight * fresnel;
                }
                Store(0, 7, x, y, new Vector3(a, b, 0) / sequence.Length);
            }
        }
    }

    private void Store(int face, int row, int x, int y, Vector3 color)
    {
        int pitch = Size + 2;
        int offset = ((row * pitch + y + 1) * Width + face * pitch + x + 1) * 4;
        color = Vector3.Clamp(color, Vector3.Zero, new Vector3(65504));
        Pixels[offset] = (Half)color.X;
        Pixels[offset + 1] = (Half)color.Y;
        Pixels[offset + 2] = (Half)color.Z;
        Pixels[offset + 3] = (Half)1;
    }

    /// <summary>Write a single versioned little-endian map. The caller owns the stream.</summary>
    public void Save(Stream destination)
    {
        ArgumentNullException.ThrowIfNull(destination);
        ValidatePixels();
        Span<byte> header = stackalloc byte[8];
        "MIBL"u8.CopyTo(header);
        BinaryPrimitives.WriteUInt16LittleEndian(header[4..], Version);
        BinaryPrimitives.WriteUInt16LittleEndian(header[6..], (ushort)Size);
        destination.Write(header);
        var bytes = MemoryMarshal.AsBytes(Pixels.AsSpan());
        if (!BitConverter.IsLittleEndian)
        {
            bytes = bytes.ToArray();
            Swap(bytes);
        }
        destination.Write(bytes);
        destination.Write(SHA256.HashData(bytes));
    }

    /// <summary>Read exactly one complete map, checking its version, dimensions and payload SHA-256.</summary>
    public static EnvironmentMap Load(Stream source)
    {
        ArgumentNullException.ThrowIfNull(source);
        try
        {
            Span<byte> header = stackalloc byte[8];
            source.ReadExactly(header);
            int size = BinaryPrimitives.ReadUInt16LittleEndian(header[6..]);
            if (!header[..4].SequenceEqual("MIBL"u8) || BinaryPrimitives.ReadUInt16LittleEndian(header[4..]) != Version)
                throw new InvalidDataException("Unsupported MIBL environment map format or version.");
            if (size is < 1 or > MaxSize) throw new InvalidDataException("Invalid environment map size.");
            var map = new EnvironmentMap(size);
            var bytes = MemoryMarshal.AsBytes(map.Pixels.AsSpan());
            source.ReadExactly(bytes);
            Span<byte> digest = stackalloc byte[32];
            source.ReadExactly(digest);
            if (!digest.SequenceEqual(SHA256.HashData(bytes)) || source.ReadByte() != -1)
                throw new InvalidDataException("Environment map checksum or length mismatch.");
            if (!BitConverter.IsLittleEndian) Swap(bytes);
            map.ValidatePixels();
            return map;
        }
        catch (EndOfStreamException e) { throw new InvalidDataException("Truncated environment map.", e); }
    }

    private static void Swap(Span<byte> bytes)
    {
        var words = MemoryMarshal.Cast<byte, ushort>(bytes);
        BinaryPrimitives.ReverseEndianness(words, words);
    }

    private void ValidatePixels()
    {
        foreach (Half pixel in Pixels)
            if (!Half.IsFinite(pixel) || pixel < (Half)0)
                throw new InvalidDataException("Environment maps require nonnegative finite texels.");
    }
}
