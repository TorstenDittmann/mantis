using Mantis.Rendering;

namespace Mantis.Cli;

/// <summary>
/// Offline mip chains. Color is averaged in linear light and weighted by alpha, so cutout edges
/// keep their color. Alpha-tested images keep the coverage of the base level at every size.
/// Normal maps average unit vectors and renormalize them. Every level halves with a 2 × 2 box.
/// </summary>
internal static class TextureMips
{
    private static readonly float[] Linear = Enumerable.Range(0, 256).Select(i =>
    {
        float x = i / 255f;
        return x <= .04045f ? x / 12.92f : MathF.Pow((x + .055f) / 1.055f, 2.4f);
    }).ToArray();

    private static readonly byte[] Encoded = Enumerable.Range(0, 4096).Select(i =>
    {
        float x = i / 4095f;
        float s = x <= .0031308f ? 12.92f * x : 1.055f * MathF.Pow(x, 1 / 2.4f) - .055f;
        return (byte)Math.Clamp(MathF.Round(s * 255), 0, 255);
    }).ToArray();

    private static byte Srgb(float linear) => Encoded[Math.Clamp((int)(linear * 4095 + .5f), 0, 4095)];

    /// <summary>
    /// Build all levels down to 1 × 1, first halving the source until neither side exceeds maxSize.
    /// A cutoff preserves alpha-test coverage. Normal levels hold X and Y with zero blue and opaque alpha.
    /// </summary>
    public static List<(int Width, int Height, byte[] Pixels)> Chain(byte[] rgba, int width, int height,
        TextureRole role, float? cutoff, int maxSize, CancellationToken token)
    {
        // The unscaled alpha of each level feeds the next. Only the published copy is rescaled.
        byte[] pixels = rgba;
        if (role == TextureRole.Normal) pixels = Normalize(rgba);
        while (Math.Max(width, height) > maxSize)
        {
            token.ThrowIfCancellationRequested();
            (pixels, width, height) = Half(pixels, width, height, role);
        }
        float coverage = cutoff is { } c ? Coverage(pixels, c, 1) : 0;
        var levels = new List<(int, int, byte[])> { (width, height, Finish(pixels, role)) };
        while (width > 1 || height > 1)
        {
            token.ThrowIfCancellationRequested();
            (pixels, width, height) = Half(pixels, width, height, role);
            var published = pixels;
            if (cutoff is { } limit) published = Scale(pixels, limit, coverage);
            levels.Add((width, height, Finish(published, role)));
        }
        return levels;
    }

    // Two-channel normal maps: the shader rebuilds Z, so every encoding stores the same values.
    private static byte[] Finish(byte[] pixels, TextureRole role)
    {
        if (role != TextureRole.Normal) return pixels;
        var copy = (byte[])pixels.Clone();
        for (int i = 0; i < copy.Length; i += 4) { copy[i + 2] = 0; copy[i + 3] = 255; }
        return copy;
    }

    private static byte[] Normalize(byte[] rgba)
    {
        var result = new byte[rgba.Length];
        Parallel.For(0, rgba.Length / 4, i => WriteNormal(result, i, Unpack(rgba[4 * i]), Unpack(rgba[4 * i + 1]), Unpack(rgba[4 * i + 2])));
        return result;
    }

    private static float Unpack(byte value) => value / 127.5f - 1;

    private static void WriteNormal(byte[] target, int i, float x, float y, float z)
    {
        float length = MathF.Sqrt(x * x + y * y + z * z);
        if (length < 1e-6f) (x, y, z, length) = (0, 0, 1, 1);
        target[4 * i] = (byte)Math.Clamp(MathF.Round((x / length + 1) * 127.5f), 0, 255);
        target[4 * i + 1] = (byte)Math.Clamp(MathF.Round((y / length + 1) * 127.5f), 0, 255);
        target[4 * i + 2] = (byte)Math.Clamp(MathF.Round((z / length + 1) * 127.5f), 0, 255);
        target[4 * i + 3] = 255;
    }

    private static (byte[], int, int) Half(byte[] source, int width, int height, TextureRole role)
    {
        int w = Math.Max(1, width / 2), h = Math.Max(1, height / 2);
        var result = new byte[w * h * 4];
        Parallel.For(0, h, y =>
        {
            int y0 = Math.Min(2 * y, height - 1), y1 = Math.Min(2 * y + 1, height - 1);
            for (int x = 0; x < w; x++)
            {
                int x0 = Math.Min(2 * x, width - 1), x1 = Math.Min(2 * x + 1, width - 1);
                Span<int> at = [(y0 * width + x0) * 4, (y0 * width + x1) * 4, (y1 * width + x0) * 4, (y1 * width + x1) * 4];
                int target = (y * w + x) * 4;
                switch (role)
                {
                    case TextureRole.Normal:
                        float nx = 0, ny = 0, nz = 0;
                        foreach (int a in at) { nx += Unpack(source[a]); ny += Unpack(source[a + 1]); nz += Unpack(source[a + 2]); }
                        WriteNormal(result, y * w + x, nx, ny, nz);
                        break;
                    case TextureRole.Color:
                        float weight = 0, r = 0, g = 0, b = 0, plainR = 0, plainG = 0, plainB = 0;
                        int alpha = 0;
                        foreach (int a in at)
                        {
                            float opacity = source[a + 3];
                            weight += opacity;
                            alpha += source[a + 3];
                            r += Linear[source[a]] * opacity; g += Linear[source[a + 1]] * opacity; b += Linear[source[a + 2]] * opacity;
                            plainR += Linear[source[a]]; plainG += Linear[source[a + 1]]; plainB += Linear[source[a + 2]];
                        }
                        // Weight by opacity so transparent texels cannot darken cutout edges.
                        if (weight > 0) { r /= weight; g /= weight; b /= weight; }
                        else { r = plainR / 4; g = plainG / 4; b = plainB / 4; }
                        result[target] = Srgb(r);
                        result[target + 1] = Srgb(g);
                        result[target + 2] = Srgb(b);
                        result[target + 3] = (byte)((alpha + 2) / 4);
                        break;
                    default:
                        for (int c = 0; c < 4; c++)
                            result[target + c] = (byte)((source[at[0] + c] + source[at[1] + c] + source[at[2] + c] + source[at[3] + c] + 2) / 4);
                        break;
                }
            }
        });
        return (result, w, h);
    }

    // Fraction of texels that pass the alpha test after scaling alpha.
    private static float Coverage(byte[] pixels, float cutoff, float scale)
    {
        long passed = 0;
        int count = pixels.Length / 4;
        for (int i = 3; i < pixels.Length; i += 4)
            if (Math.Min(255, pixels[i] * scale) >= cutoff * 255) passed++;
        return passed / (float)count;
    }

    // Find the alpha scale that restores the base coverage. A higher scale never lowers coverage.
    private static byte[] Scale(byte[] pixels, float cutoff, float coverage)
    {
        float lo = 0, hi = 64;
        for (int i = 0; i < 24; i++)
        {
            float mid = (lo + hi) / 2;
            if (Coverage(pixels, cutoff, mid) < coverage) lo = mid;
            else hi = mid;
        }
        float scale = Math.Abs(Coverage(pixels, cutoff, lo) - coverage) < Math.Abs(Coverage(pixels, cutoff, hi) - coverage) ? lo : hi;
        var result = (byte[])pixels.Clone();
        for (int i = 3; i < result.Length; i += 4) result[i] = (byte)Math.Clamp(MathF.Round(pixels[i] * scale), 0, 255);
        return result;
    }
}
