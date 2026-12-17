using System.Numerics;

namespace Mantis.Rendering;

/// <summary>Top-left RGBA8 images. Base color and emissive RGB use sRGB. Alpha, OpenGL normals
/// and occlusion/roughness/metallic channels use linear values.</summary>
public readonly record struct PbrMaps(Atlas? BaseColor = null, Atlas? Normal = null,
    Atlas? Orm = null, Atlas? Emissive = null);

/// <summary>One texture of 2×2 material blocks, with a white texel at UV (0,0) for untextured draws.</summary>
public sealed class PbrAtlas
{
    private const int Side = 8192;
    private readonly record struct Block(int Index, int Width, int Height);

    private PbrAtlas(Atlas texture, Vector4[] regions)
    {
        Texture = texture;
        Regions = Array.AsReadOnly(regions);
    }

    public Atlas Texture { get; }

    /// <summary>Normalized top-left XY and full block size ZW in the caller's set order.</summary>
    public IReadOnlyList<Vector4> Regions { get; }

    /// <summary>Copy maps without conversion or resampling. Each set must have at least one map
    /// and consistent dimensions. Pack once and reuse the result across scenes.</summary>
    public static PbrAtlas Pack(params PbrMaps[] sets)
    {
        ArgumentNullException.ThrowIfNull(sets);
        if (sets.Length is < 1 or > 65536)
            throw new ArgumentException("Expected 1 to 65536 material sets.", nameof(sets));

        // Leave room for the block and UV arrays as well as the RGBA8 texture.
        int maxArea = (256 * 1024 * 1024 - 32 * sets.Length - 1024) / 4;
        var blocks = new Block[sets.Length];
        int area = 0;
        for (int i = 0; i < sets.Length; i++)
        {
            var set = sets[i];
            var image = set.BaseColor ?? set.Normal ?? set.Orm ?? set.Emissive
                ?? throw new ArgumentException($"Set {i} needs at least one map.", nameof(sets));
            int w = image.Width, h = image.Height;
            if (w is < 1 or > Side / 2 || h is < 1 or > Side / 2)
                throw new ArgumentException($"Set {i} needs dimensions from 1 to {Side / 2}.", nameof(sets));

            void Validate(Atlas? map, string name)
            {
                if (map != null && (map.Width != w || map.Height != h || map.Pixels?.Length != w * h * 4))
                    throw new ArgumentException($"Set {i} {name} needs a {w}×{h} RGBA8 image.", nameof(sets));
            }
            Validate(set.BaseColor, nameof(set.BaseColor));
            Validate(set.Normal, nameof(set.Normal));
            Validate(set.Orm, nameof(set.Orm));
            Validate(set.Emissive, nameof(set.Emissive));
            blocks[i] = new(i, 2 * w, 2 * h);
            area += 4 * w * h;
            if (area > maxArea) throw Full();
        }

        // Tallest first. Original index breaks ties even on platforms with an unstable sort.
        Array.Sort(blocks, static (a, b) =>
        {
            int byHeight = b.Height.CompareTo(a.Height);
            if (byHeight != 0) return byHeight;
            int byWidth = b.Width.CompareTo(a.Width);
            return byWidth != 0 ? byWidth : a.Index.CompareTo(b.Index);
        });

        // Reserve a row or a column for the white texel. A full-height image needs the latter.
        int width = 0, height = 0, bestLimit = 0, margin = 0;
        byte[] pixels = [];
        for (int limit = 2; limit <= Side; limit *= 2)
        {
            for (int left = 0; left <= 1; left++)
            {
                var (w, h) = Layout(limit, left, null);
                if (w == 0 || w * h > maxArea || (bestLimit != 0 && w * h >= width * height)) continue;
                (width, height, bestLimit, margin) = (w, h, limit, left);
            }
        }
        if (bestLimit == 0) throw Full();

        var regions = new Vector4[sets.Length];
        pixels = new byte[width * height * 4];
        Array.Fill(pixels, (byte)255);
        Layout(bestLimit, margin, regions);
        return new(new Atlas(width, height, pixels), regions);

        // Re-run the winning layout once to emit regions and pixels without temporary packing tables.
        (int Width, int Height) Layout(int limit, int left, Vector4[]? output)
        {
            int x = left, y = 1 - left, row = 0, used = 0;
            foreach (var block in blocks)
            {
                if (left + block.Width > limit) return default;
                if (x + block.Width > limit)
                {
                    x = left;
                    y += row;
                    row = 0;
                }
                if (y + block.Height > Side) return default;
                if (output != null)
                {
                    output[block.Index] = new((float)x / width, (float)y / height,
                        (float)block.Width / width, (float)block.Height / height);
                    var set = sets[block.Index];
                    int w = block.Width / 2, h = block.Height / 2;
                    Copy(set.BaseColor, x, y, w, h);
                    Copy(set.Normal, x + w, y, w, h, normal: true);
                    Copy(set.Orm, x, y + h, w, h);
                    Copy(set.Emissive, x + w, y + h, w, h);
                }
                x += block.Width;
                used = Math.Max(used, x);
                row = Math.Max(row, block.Height);
            }
            return (used, y + row);
        }

        void Copy(Atlas? image, int x, int y, int w, int h, bool normal = false)
        {
            if (image == null && !normal) return;
            for (int row = 0; row < h; row++)
            {
                var target = pixels.AsSpan(((y + row) * width + x) * 4, w * 4);
                if (image != null) image.Pixels.AsSpan(row * w * 4, w * 4).CopyTo(target);
                else
                    for (int p = 0; p < target.Length; p += 4)
                        target[p] = target[p + 1] = 128;
            }
        }

        static ArgumentException Full() =>
            new($"Material blocks must fit a {Side}×{Side} atlas and a 256 MiB budget.", nameof(sets));
    }
}
