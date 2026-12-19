using Mantis.Game;

namespace Mantis.TestSupport;

/// <summary>An 8-bit RGB image for pixel comparisons.</summary>
public sealed class Rgb(int width, int height, byte[] pixels)
{
    public int Width { get; } = width;
    public int Height { get; } = height;
    /// <summary>Three bytes per pixel, row by row.</summary>
    public byte[] Pixels { get; } = pixels;

    public static Rgb FromPng(byte[] png)
    {
        using var stream = new MemoryStream(png);
        var atlas = Assets.ReadPng(stream);
        var rgba = atlas.Pixels;
        var rgb = new byte[atlas.Width * atlas.Height * 3];
        for (int i = 0, j = 0; j < rgb.Length; i += 4, j += 3)
            (rgb[j], rgb[j + 1], rgb[j + 2]) = (rgba[i], rgba[i + 1], rgba[i + 2]);
        return new Rgb(atlas.Width, atlas.Height, rgb);
    }

    public static Rgb Load(string path) => FromPng(File.ReadAllBytes(path));

    /// <summary>
    /// The per-pixel difference as 8-bit luma, matching Pillow's ImageChops.difference(a, b).convert('L'):
    /// L = (299 R + 587 G + 114 B) / 1000, rounded.
    /// </summary>
    public byte[] DifferenceLuma(Rgb other)
    {
        Check.That(Width == other.Width && Height == other.Height, $"{Width}x{Height} vs {other.Width}x{other.Height}");
        var luma = new byte[Width * Height];
        for (int p = 0, i = 0; p < luma.Length; p++, i += 3)
        {
            int r = Math.Abs(Pixels[i] - other.Pixels[i]);
            int g = Math.Abs(Pixels[i + 1] - other.Pixels[i + 1]);
            int b = Math.Abs(Pixels[i + 2] - other.Pixels[i + 2]);
            luma[p] = (byte)((r * 19595 + g * 38470 + b * 7471 + 0x8000) >> 16);
        }
        return luma;
    }

    /// <summary>How many pixels differ from other by at least threshold in luma.</summary>
    public int CountChanged(Rgb other, int threshold) => DifferenceLuma(other).Count(v => v >= threshold);

    /// <summary>True when every pixel matches exactly.</summary>
    public bool SameAs(Rgb other) => Width == other.Width && Height == other.Height && Pixels.AsSpan().SequenceEqual(other.Pixels);
}
