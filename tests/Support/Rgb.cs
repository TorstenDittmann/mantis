using Mantis.Game;

namespace Mantis.TestSupport;

/// <summary>An 8-bit RGB image for pixel comparisons.</summary>
public sealed class Rgb(int width, int height, byte[] pixels, byte[]? alpha = null)
{
    public int Width { get; } = width;
    public int Height { get; } = height;
    /// <summary>Three bytes per pixel, row by row.</summary>
    public byte[] Pixels { get; } = pixels;
    /// <summary>One alpha byte per pixel when the image came from a PNG, otherwise null.</summary>
    public byte[]? Alpha { get; } = alpha;

    public static Rgb FromPng(byte[] png)
    {
        using var stream = new MemoryStream(png);
        var atlas = Assets.ReadPng(stream);
        var rgba = atlas.Pixels;
        var rgb = new byte[atlas.Width * atlas.Height * 3];
        var alpha = new byte[atlas.Width * atlas.Height];
        for (int i = 0, j = 0, k = 0; j < rgb.Length; i += 4, j += 3, k++)
            (rgb[j], rgb[j + 1], rgb[j + 2], alpha[k]) = (rgba[i], rgba[i + 1], rgba[i + 2], rgba[i + 3]);
        return new Rgb(atlas.Width, atlas.Height, rgb, alpha);
    }

    public static Rgb Load(string path) => FromPng(File.ReadAllBytes(path));

    /// <summary>The image as an opaque 8-bit RGBA PNG.</summary>
    public byte[] Png()
    {
        var rgba = new byte[Width * Height * 4];
        for (int i = 0, j = 0, k = 0; i < Pixels.Length; i += 3, j += 4, k++)
            (rgba[j], rgba[j + 1], rgba[j + 2], rgba[j + 3]) = (Pixels[i], Pixels[i + 1], Pixels[i + 2], Alpha?[k] ?? 255);
        return PngWriter.Encode(Width, Height, rgba);
    }

    public (byte R, byte G, byte B) Pixel(int x, int y)
    {
        var i = (y * Width + x) * 3;
        return (Pixels[i], Pixels[i + 1], Pixels[i + 2]);
    }

    /// <summary>Red, green, blue and alpha at a pixel. Alpha is 255 for an image without an alpha channel.</summary>
    public (byte R, byte G, byte B, byte A) Pixel4(int x, int y)
    {
        var (r, g, b) = Pixel(x, y);
        return (r, g, b, Alpha?[y * Width + x] ?? 255);
    }

    /// <summary>The pixels in [left, right) by [top, bottom), like Pillow's crop.</summary>
    public Rgb Crop(int left, int top, int right, int bottom)
    {
        Check.That(0 <= left && left < right && right <= Width && 0 <= top && top < bottom && bottom <= Height, (left, top, right, bottom));
        int width = right - left, height = bottom - top;
        var pixels = new byte[width * height * 3];
        for (var y = 0; y < height; y++)
            Pixels.AsSpan(((top + y) * Width + left) * 3, width * 3).CopyTo(pixels.AsSpan(y * width * 3));
        byte[]? alpha = null;
        if (Alpha is not null)
        {
            alpha = new byte[width * height];
            for (var y = 0; y < height; y++)
                Alpha.AsSpan((top + y) * Width + left, width).CopyTo(alpha.AsSpan(y * width));
        }
        return new Rgb(width, height, pixels, alpha);
    }

    /// <summary>How many pixels have each colour.</summary>
    public Dictionary<(byte R, byte G, byte B), int> Colors()
    {
        var colors = new Dictionary<(byte, byte, byte), int>();
        for (var i = 0; i < Pixels.Length; i += 3)
        {
            var key = (Pixels[i], Pixels[i + 1], Pixels[i + 2]);
            colors[key] = colors.GetValueOrDefault(key) + 1;
        }
        return colors;
    }

    /// <summary>True when the image has more than limit distinct colours, like Pillow's getcolors(limit) returning None.</summary>
    public bool HasMoreColorsThan(int limit)
    {
        var seen = new HashSet<int>();
        for (var i = 0; i < Pixels.Length; i += 3)
            if (seen.Add(Pixels[i] << 16 | Pixels[i + 1] << 8 | Pixels[i + 2]) && seen.Count > limit)
                return true;
        return false;
    }

    /// <summary>The mean of each channel.</summary>
    public (double R, double G, double B) Mean()
    {
        long r = 0, g = 0, b = 0;
        for (var i = 0; i < Pixels.Length; i += 3)
            (r, g, b) = (r + Pixels[i], g + Pixels[i + 1], b + Pixels[i + 2]);
        double n = Width * Height;
        return (r / n, g / n, b / n);
    }

    private static byte Luma(int r, int g, int b) => (byte)((r * 19595 + g * 38470 + b * 7471 + 0x8000) >> 16);

    /// <summary>8-bit luma, matching Pillow's convert('L'): L = 0.299 R + 0.587 G + 0.114 B, rounded.</summary>
    public Gray Luma()
    {
        var luma = new byte[Width * Height];
        for (int p = 0, i = 0; p < luma.Length; p++, i += 3)
            luma[p] = Luma(Pixels[i], Pixels[i + 1], Pixels[i + 2]);
        return new Gray(Width, Height, luma);
    }

    /// <summary>The luma of the per-channel difference, matching Pillow's ImageChops.difference(a, b).convert('L').</summary>
    public Gray Difference(Rgb other)
    {
        Check.That(Width == other.Width && Height == other.Height, $"{Width}x{Height} vs {other.Width}x{other.Height}");
        var luma = new byte[Width * Height];
        for (int p = 0, i = 0; p < luma.Length; p++, i += 3)
            luma[p] = Luma(Math.Abs(Pixels[i] - other.Pixels[i]), Math.Abs(Pixels[i + 1] - other.Pixels[i + 1]),
                Math.Abs(Pixels[i + 2] - other.Pixels[i + 2]));
        return new Gray(Width, Height, luma);
    }

    /// <summary>The largest difference in any channel, like the peak of Pillow's ImageChops.difference(a, b).getextrema().</summary>
    public int MaxChannelDifference(Rgb other)
    {
        Check.That(Width == other.Width && Height == other.Height, $"{Width}x{Height} vs {other.Width}x{other.Height}");
        var peak = 0;
        for (var i = 0; i < Pixels.Length; i++)
            peak = Math.Max(peak, Math.Abs(Pixels[i] - other.Pixels[i]));
        return peak;
    }

    /// <summary>How many pixels differ from other by more than threshold in some channel.</summary>
    public int CountPixelsDifferingBy(Rgb other, int threshold)
    {
        Check.That(Width == other.Width && Height == other.Height, $"{Width}x{Height} vs {other.Width}x{other.Height}");
        var count = 0;
        for (var i = 0; i < Pixels.Length; i += 3)
            if (Math.Abs(Pixels[i] - other.Pixels[i]) > threshold || Math.Abs(Pixels[i + 1] - other.Pixels[i + 1]) > threshold
                || Math.Abs(Pixels[i + 2] - other.Pixels[i + 2]) > threshold)
                count++;
        return count;
    }

    /// <summary>The mean absolute difference over all channels, like the mean of Pillow's ImageStat over a difference.</summary>
    public double MeanDifference(Rgb other)
    {
        Check.That(Width == other.Width && Height == other.Height, $"{Width}x{Height} vs {other.Width}x{other.Height}");
        long sum = 0;
        for (var i = 0; i < Pixels.Length; i++)
            sum += Math.Abs(Pixels[i] - other.Pixels[i]);
        return (double)sum / Pixels.Length;
    }

    /// <summary>The mean absolute difference of each channel, like Pillow's ImageStat.Stat(ImageChops.difference(a, b)).mean.</summary>
    public (double R, double G, double B) ChannelMeanDifference(Rgb other)
    {
        Check.That(Width == other.Width && Height == other.Height, $"{Width}x{Height} vs {other.Width}x{other.Height}");
        long r = 0, g = 0, b = 0;
        for (var i = 0; i < Pixels.Length; i += 3)
            (r, g, b) = (r + Math.Abs(Pixels[i] - other.Pixels[i]), g + Math.Abs(Pixels[i + 1] - other.Pixels[i + 1]),
                b + Math.Abs(Pixels[i + 2] - other.Pixels[i + 2]));
        double n = Width * Height;
        return (r / n, g / n, b / n);
    }

    /// <summary>The average of each factor by factor tile, rounded, like Pillow's resize with BOX at an exact ratio.</summary>
    public Rgb Shrink(int factor)
    {
        Check.That(Width % factor == 0 && Height % factor == 0, (Width, Height, factor));
        int width = Width / factor, height = Height / factor, n = factor * factor;
        var pixels = new byte[width * height * 3];
        for (var y = 0; y < height; y++)
            for (var x = 0; x < width; x++)
                for (var c = 0; c < 3; c++)
                {
                    var sum = 0;
                    for (var dy = 0; dy < factor; dy++)
                        for (var dx = 0; dx < factor; dx++)
                            sum += Pixels[((y * factor + dy) * Width + x * factor + dx) * 3 + c];
                    pixels[(y * width + x) * 3 + c] = (byte)((sum + n / 2) / n);
                }
        return new Rgb(width, height, pixels);
    }

    /// <summary>The largest per-channel RMS of the difference, like max(ImageStat.Stat(ImageChops.difference(a, b)).rms).</summary>
    public double MaxChannelRms(Rgb other)
    {
        Check.That(Width == other.Width && Height == other.Height, $"{Width}x{Height} vs {other.Width}x{other.Height}");
        var sums = new double[3];
        for (var i = 0; i < Pixels.Length; i++)
        {
            double d = Pixels[i] - other.Pixels[i];
            sums[i % 3] += d * d;
        }
        return sums.Max(s => Math.Sqrt(s / (Width * Height)));
    }

    /// <summary>How many pixels differ from other by at least threshold in luma.</summary>
    public int CountChanged(Rgb other, int threshold) => Difference(other).CountAtLeast(threshold);

    /// <summary>True when every pixel matches exactly.</summary>
    public bool SameAs(Rgb other) => Width == other.Width && Height == other.Height && Pixels.AsSpan().SequenceEqual(other.Pixels);
}

/// <summary>An 8-bit single-channel image, such as luma or a difference.</summary>
public sealed class Gray(int width, int height, byte[] pixels)
{
    public int Width { get; } = width;
    public int Height { get; } = height;
    public byte[] Pixels { get; } = pixels;

    /// <summary>The pixels in [left, right) by [top, bottom), like Pillow's crop.</summary>
    public Gray Crop(int left, int top, int right, int bottom)
    {
        Check.That(0 <= left && left < right && right <= Width && 0 <= top && top < bottom && bottom <= Height, (left, top, right, bottom));
        int width = right - left, height = bottom - top;
        var pixels = new byte[width * height];
        for (var y = 0; y < height; y++)
            Pixels.AsSpan((top + y) * Width + left, width).CopyTo(pixels.AsSpan(y * width));
        return new Gray(width, height, pixels);
    }

    public int[] Histogram()
    {
        var histogram = new int[256];
        foreach (var value in Pixels)
            histogram[value]++;
        return histogram;
    }

    /// <summary>How many pixels have at least this value, like sum(histogram()[threshold:]).</summary>
    public int CountAtLeast(int threshold) => Pixels.Count(v => v >= threshold);

    /// <summary>How many pixels lie in [low, high), like sum(histogram()[low:high]).</summary>
    public int CountBetween(int low, int high) => Pixels.Count(v => v >= low && v < high);

    public double Mean() => Pixels.Average(v => (double)v);

    /// <summary>The median as Pillow's ImageStat computes it: the first value whose running count exceeds half.</summary>
    public int Median()
    {
        var histogram = Histogram();
        long count = 0;
        for (var value = 0; value < 256; value++)
            if ((count += histogram[value]) * 2 > Pixels.Length)
                return value;
        return 255;
    }
}
