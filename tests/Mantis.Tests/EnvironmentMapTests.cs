using System.Numerics;
using System.Security.Cryptography;
using Mantis.Rendering;
using Xunit;

namespace Mantis.Tests;

public sealed class EnvironmentMapTests
{
    private static EnvironmentMap Panorama(Func<Vector3, Vector3> radiance, int size, int samples)
    {
        const int width = 128, height = 64;
        var pixels = new Vector3[width * height];
        for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++)
            {
                double longitude = ((x + .5) / width - .5) * Math.Tau;
                double latitude = (.5 - (y + .5) / height) * Math.PI;
                pixels[y * width + x] = radiance(new Vector3(
                    (float)(Math.Cos(latitude) * Math.Cos(longitude)), (float)Math.Sin(latitude),
                    (float)(Math.Cos(latitude) * Math.Sin(longitude))));
            }
        return EnvironmentMap.Bake(width, height, pixels, size, samples);
    }

    private static Vector3 Pixel(EnvironmentMap map, int face, int row, int x, int y)
    {
        int pitch = map.Size + 2;
        int index = ((row * pitch + y + 1) * map.Width + face * pitch + x + 1) * 4;
        var p = map.Pixels;
        Assert.Equal((Half)1, p[index + 3]);
        return new((float)p[index], (float)p[index + 1], (float)p[index + 2]);
    }

    [Fact]
    public void ConstantHdrRadianceSurvivesEveryFilterAndGutterIncludingIrradianceOverPi()
    {
        Vector3 color = new(8, .5f, 65504);
        var map = EnvironmentMap.Bake(1, 1, [color], size: 4, samples: 32);
        Assert.Equal(4, map.Size);
        Assert.Equal(36, map.Width);
        Assert.Equal(48, map.Height);
        Assert.Equal(map.Width * map.Height * 4, map.Pixels.Length);
        for (int row = 0; row <= 6; row++)
            for (int face = 0; face < 6; face++)
                for (int y = -1; y <= map.Size; y++)
                    for (int x = -1; x <= map.Size; x++)
                        Assert.Equal(color, Pixel(map, face, row, x, y));
    }

    [Fact]
    public void DirectionGradientChecksFaceOrientationAcrossEdgesAndDiffuseNormalization()
    {
        static Vector3 Color(Vector3 direction) => Vector3.One + .5f * direction;
        var map = Panorama(Color, size: 5, samples: 256);
        Vector3[] axes = [Vector3.UnitX, -Vector3.UnitX, Vector3.UnitY, -Vector3.UnitY, Vector3.UnitZ, -Vector3.UnitZ];
        // Off-center sample s=.8, t=-.4 tests the sign of both tangent axes.
        Vector3[] corners =
        [
            new(1, .4f, -.8f), new(-1, .4f, .8f), new(.8f, 1, -.4f),
            new(.8f, -1, .4f), new(.8f, .4f, 1), new(-.8f, .4f, -1)
        ];
        for (int face = 0; face < 6; face++)
        {
            // A finite panorama's first and last rows stop just short of the poles.
            Near(Color(axes[face]), Pixel(map, face, 0, 2, 2), .014f);
            Near(Color(Vector3.Normalize(corners[face])), Pixel(map, face, 0, 4, 1), .002f);
            // Integral of direction * cos(theta) / pi over the hemisphere is 2/3 of the normal.
            Near(Color(axes[face] * (2f / 3)), Pixel(map, face, 6, 2, 2), .012f);
        }
        Near(Color(Vector3.Normalize(new(1, 0, -1.2f))), Pixel(map, 0, 0, 5, 2), .002f);
        Near(Color(Vector3.Normalize(new(0, 1.2f, 1))), Pixel(map, 4, 0, 2, -1), .002f);

        static void Near(Vector3 expected, Vector3 actual, float tolerance) =>
            Assert.InRange(Vector3.Distance(expected, actual), 0, tolerance);
    }

    [Fact]
    public void TintedLightMatchesABakeOfTheTintedRadiance()
    {
        Vector3 tint = new(.143f, .5f, 3);
        static Vector3 Color(Vector3 direction) => new(1 + .8f * direction.Y + .3f * direction.X);
        var white = Panorama(Color, size: 8, samples: 32);
        var before = white.Pixels.ToArray();
        var tinted = white.Tinted(tint);
        var baked = Panorama(d => Color(d) * tint, size: 8, samples: 32);
        for (int i = 0; i < baked.Pixels.Length; i++)
            Assert.Equal((float)baked.Pixels[i], (float)tinted.Pixels[i], 3e-3f * Math.Max(1, (float)baked.Pixels[i]));
        // The BRDF does not depend on the light, and the source stays as it was.
        int brdf = 7 * (white.Size + 2) * white.Width * 4;
        Assert.Equal(before[brdf..], tinted.Pixels[brdf..]);
        Assert.Equal(before, white.Pixels);
        Assert.Equal((Half)65504, white.Tinted(new(1e9f)).Pixels[0]);
        Assert.Throws<ArgumentOutOfRangeException>(() => white.Tinted(new(-1, 0, 0)));
        Assert.Throws<ArgumentOutOfRangeException>(() => white.Tinted(new(float.NaN, 0, 0)));
    }

    [Fact]
    public void MinusXInterpolatesTheTwoEndsOfThePanorama()
    {
        var map = EnvironmentMap.Bake(4, 1, [Vector3.UnitX, default, default, Vector3.UnitY], 1, 1);
        Assert.Equal(new Vector3(.5f, .5f, 0), Pixel(map, 1, 0, 0, 0));
        Assert.Equal(Vector3.Zero, Pixel(map, 0, 0, 0, 0));
    }

    [Fact]
    public void BrightLobeMovesWithLongitudeAndRoughnessSpreadsItsEnergy()
    {
        static EnvironmentMap Lobe(Vector3 axis) => Panorama(d =>
            new Vector3(.05f) + new Vector3(16, 8, 2) * MathF.Pow(MathF.Max(0, Vector3.Dot(d, axis)), 36), 9, 256);
        var east = Lobe(Vector3.UnitX);
        var rotated = Lobe(Vector3.UnitZ);
        float peak = Pixel(east, 0, 0, 4, 4).X;
        Assert.True(peak > 15);
        Assert.True(Pixel(rotated, 4, 0, 4, 4).X > 15);
        Assert.True(Pixel(rotated, 0, 0, 4, 4).X < .06f);
        for (int row = 1; row < 6; row++)
        {
            float rougher = Pixel(east, 0, row, 4, 4).X;
            Assert.True(rougher < peak);
            peak = rougher;
        }
        Assert.InRange(peak, .5f, 1.3f);
        Assert.True(Pixel(east, 0, 0, 0, 4).X < .07f);
        Assert.True(Pixel(east, 0, 5, 0, 4).X > .3f);
    }

    [Fact]
    public void SplitSumTracksSchlickAtLowRoughnessAndDuplicatesAllFourBorders()
    {
        const int size = 10;
        var map = EnvironmentMap.Bake(1, 1, [Vector3.Zero], size, 256);
        var grazing = Pixel(map, 0, 7, 0, 0);
        float fresnel = MathF.Pow(1 - .5f / size, 5);
        Assert.InRange(MathF.Abs(grazing.Y - fresnel), 0, .04f);
        Assert.InRange(MathF.Abs(grazing.X - (1 - fresnel)), 0, .04f);
        var smooth = Pixel(map, 0, 7, size - 1, 0);
        var rough = Pixel(map, 0, 7, size - 1, size - 1);
        Assert.InRange(smooth.X, .99f, 1.01f);
        Assert.InRange(smooth.Y, 0, .001f);
        Assert.InRange(rough.X + rough.Y, .27f, .45f);
        for (int i = -1; i <= size; i++)
        {
            int j = Math.Clamp(i, 0, size - 1);
            Assert.Equal(Pixel(map, 0, 7, j, 0), Pixel(map, 0, 7, i, -1));
            Assert.Equal(Pixel(map, 0, 7, j, size - 1), Pixel(map, 0, 7, i, size));
            Assert.Equal(Pixel(map, 0, 7, 0, j), Pixel(map, 0, 7, -1, i));
            Assert.Equal(Pixel(map, 0, 7, size - 1, j), Pixel(map, 0, 7, size, i));
        }
    }

    private static byte[] Save(EnvironmentMap map)
    {
        using var stream = new MemoryStream();
        map.Save(stream);
        Assert.True(stream.CanWrite);
        return stream.ToArray();
    }

    [Fact]
    public void BakeAndSaveAreRepeatableAndLoadReusesTheBakedValues()
    {
        static EnvironmentMap Bake() => Panorama(d => Vector3.One + d, 5, 48);
        var baked = Bake();
        var bytes = Save(baked);
        Assert.Equal(bytes, Save(Bake()));
        Assert.Equal(new byte[] { 77, 73, 66, 76, 1, 0, 5, 0 }, bytes[..8]);
        Assert.Equal(8 + baked.Pixels.Length * 2 + 32, bytes.Length);
        Assert.Equal(SHA256.HashData(bytes.AsSpan(8, bytes.Length - 40)), bytes[^32..]);
        using var input = new MemoryStream(bytes, writable: false);
        var loaded = EnvironmentMap.Load(input);
        Assert.True(input.CanRead);
        Assert.Equal(baked.Size, loaded.Size);
        Assert.Equal(baked.Pixels, loaded.Pixels);
        Assert.Equal(bytes, Save(loaded));
        var constant = Save(EnvironmentMap.Bake(1, 1, [new Vector3(8, .5f, 0)], 1, 1));
        Assert.Equal(new byte[] { 0, 72, 0, 56, 0, 0, 0, 60 }, constant[8..16]);
    }

    [Fact]
    public void RejectMalformedDimensionsSamplesAndUnrepresentableRadiance()
    {
        Assert.Throws<ArgumentException>(() => EnvironmentMap.Bake(0, 1, []));
        Assert.Throws<ArgumentException>(() => EnvironmentMap.Bake(-1, -1, [Vector3.One]));
        Assert.Throws<ArgumentException>(() => EnvironmentMap.Bake(int.MaxValue, int.MaxValue, [Vector3.One]));
        Assert.Throws<ArgumentException>(() => EnvironmentMap.Bake(2, 1, [Vector3.One]));
        foreach (int size in new[] { 0, 257 })
            Assert.Throws<ArgumentOutOfRangeException>(() => EnvironmentMap.Bake(1, 1, [Vector3.One], size));
        foreach (int samples in new[] { 0, 4097 })
            Assert.Throws<ArgumentOutOfRangeException>(() => EnvironmentMap.Bake(1, 1, [Vector3.One], 1, samples));
        foreach (float invalid in new[] { -.001f, float.NaN, float.PositiveInfinity, 65505f })
            Assert.Throws<ArgumentException>(() => EnvironmentMap.Bake(1, 1, [new Vector3(0, invalid, 0)]));
    }

    [Fact]
    public void LoadRejectsVersionSizePayloadChecksumAndLengthErrors()
    {
        var baked = EnvironmentMap.Bake(1, 1, [Vector3.One], 1, 1);
        var original = Save(baked);
        foreach (int index in new[] { 0, 4, 6, 7, 8, original.Length - 1 })
        {
            var bytes = original.ToArray();
            bytes[index] ^= 1;
            Reject(bytes);
        }
        Reject([]);
        Reject(original[..^1]);
        Reject([.. original, 0]);

        // Even a valid checksum cannot make nonfinite radiance usable.
        original[8] = 0;
        original[9] = 0x7c; // Half positive infinity.
        SHA256.HashData(original.AsSpan(8, original.Length - 40), original.AsSpan(original.Length - 32));
        Reject(original);
        baked.Pixels[0] = Half.NaN;
        Assert.Throws<InvalidDataException>(() => Save(baked));

        static void Reject(byte[] data)
        {
            using var stream = new MemoryStream(data);
            Assert.Throws<InvalidDataException>(() => EnvironmentMap.Load(stream));
        }
    }
}
