using Mantis.Cli;
using Mantis.Rendering;
using Xunit;

namespace Mantis.Tests;

public sealed class TextureCodecTests
{
    // Smooth color ramps, hard edges and a cutout pattern, all within single blocks.
    private static byte[] Image(int width, int height, bool alpha)
    {
        var rgba = new byte[width * height * 4];
        for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++)
            {
                int i = (y * width + x) * 4;
                rgba[i] = (byte)(x * 255 / Math.Max(1, width - 1));
                rgba[i + 1] = (byte)(y * 255 / Math.Max(1, height - 1));
                rgba[i + 2] = (byte)((x / 8 + y / 8) % 2 == 0 ? 40 : 200);
                rgba[i + 3] = alpha ? (byte)((x + y) % 7 < 3 ? 0 : 255) : (byte)255;
            }
        return rgba;
    }

    private static double Psnr(byte[] a, byte[] b, int channels)
    {
        double sum = 0;
        long count = 0;
        for (int i = 0; i < a.Length; i += 4)
            for (int c = 0; c < channels; c++, count++)
            {
                double d = a[i + c] - b[i + c];
                sum += d * d;
            }
        return sum == 0 ? 99 : 10 * Math.Log10(255.0 * 255 * count / sum);
    }

    [Theory]
    [InlineData(TextureFormat.Bc7, false, 4, 36)]
    [InlineData(TextureFormat.Bc7, true, 4, 30)]
    [InlineData(TextureFormat.Astc4x4, false, 4, 34)]
    [InlineData(TextureFormat.Astc4x4, true, 4, 28)]
    [InlineData(TextureFormat.Etc2Rgba, false, 3, 30)]
    [InlineData(TextureFormat.Etc2Rgba, true, 4, 28)]
    [InlineData(TextureFormat.Bc5, false, 2, 40)]
    [InlineData(TextureFormat.EacRg, false, 2, 40)]
    public void EncodersRoundTripThroughTheReferenceDecoder(TextureFormat format, bool alpha, int channels, double minimum)
    {
        foreach (var (w, h) in new[] { (64, 64), (13, 7), (1, 1), (2, 3) })
        {
            var full = Image(64, 64, alpha);
            var source = new byte[w * h * 4];
            for (int y = 0; y < h; y++) full.AsSpan(y * 256, w * 4).CopyTo(source.AsSpan(y * w * 4));
            var blocks = TextureEncoder.Encode(format, source, w, h, default);
            Assert.Equal(PreparedTexture.LevelBytes(format, w, h), blocks.Length);
            var decoded = new byte[source.Length];
            TextureCodecs.Decode(format, blocks, w, h, decoded);
            double psnr = Psnr(source, decoded, channels);
            Assert.True(psnr >= minimum, $"{format} {w}x{h} PSNR {psnr:F1} dB");
            // Deterministic regardless of scheduling.
            Assert.Equal(blocks, TextureEncoder.Encode(format, source, w, h, default));
        }
    }

    [Fact]
    public void UniformBlocksAreExactInEveryEncoding()
    {
        byte[] color = [17, 130, 244, 255];
        var source = Enumerable.Repeat(color, 16).SelectMany(c => c).ToArray();
        foreach (var format in new[] { TextureFormat.Bc7, TextureFormat.Astc4x4, TextureFormat.Etc2Rgba })
        {
            var decoded = new byte[64];
            TextureCodecs.Decode(format, TextureEncoder.Encode(format, source, 4, 4, default), 4, 4, decoded);
            for (int i = 0; i < 64; i += 4)
                for (int c = 0; c < 4; c++)
                    Assert.True(Math.Abs(decoded[i + c] - color[c]) <= (format == TextureFormat.Etc2Rgba ? 6 : 1),
                        $"{format} channel {c}: {decoded[i + c]}");
        }
    }

    [Theory]
    [InlineData(1, 6)]
    [InlineData(4, 8)]
    [InlineData(6, 6)]
    [InlineData(13, 8)]
    [InlineData(16, 6)]
    [InlineData(19, 8)]
    [InlineData(19, 6)]
    [InlineData(18, 7)]
    [InlineData(15, 5)]
    public void AstcIntegerSequencesRoundTrip(int range, int count)
    {
        var random = new Random(range * 31 + count);
        int levels = TextureCodecs.Astc.Ranges[range].Levels;
        for (int trial = 0; trial < 200; trial++)
        {
            var values = Enumerable.Range(0, count).Select(_ => random.Next(levels)).ToArray();
            var block = new byte[16];
            TextureCodecs.Astc.Encode(block, 17, range, values, false);
            var decoded = new int[count];
            TextureCodecs.Astc.Decode(block, 17, range, decoded, false);
            Assert.Equal(values, decoded);
            int end = 17 + TextureCodecs.Astc.SequenceBits(range, count);
            for (int bit = end; bit < 128; bit++) Assert.Equal(0, block[bit >> 3] >> (bit & 7) & 1);
        }
    }

    [Fact]
    public void AstcColorUnquantizationCoversTheFullRange()
    {
        for (int range = 4; range < TextureCodecs.Astc.Ranges.Length; range++)
        {
            int levels = TextureCodecs.Astc.Ranges[range].Levels;
            var values = Enumerable.Range(0, levels).Select(v => TextureCodecs.Astc.UnquantizeColor(range, v)).Order().ToArray();
            Assert.Equal(0, values[0]);
            Assert.Equal(255, values[^1]);
            Assert.Equal(levels, values.Distinct().Count());
        }
    }

    [Fact]
    public void DetailMustExtendTheMatchingMipTailWithoutMutatingOtherViews()
    {
        var format = TextureFormat.Bc7;
        byte[] chain = new byte[PreparedTexture.ChainBytes(format, 23, 13)];
        new Random(6107).NextBytes(chain);
        var full = new TextureChain(format, 23, 13, chain);
        var offset = full.Offset(2);
        var tail = new TextureChain(format, 5, 3, chain[offset..]);
        var preview = new PreparedTexture(5, 3, TextureRole.Color, 8, [tail]);
        var detail = preview.RestoreLevels(format, 23, 13, chain[..offset]);
        Assert.Equal((23, 13, 8, TextureRole.Color), (detail.Width, detail.Height, detail.Anisotropy, detail.Role));
        Assert.Equal(chain, detail.Chains.Single().Data);
        Assert.Equal(chain[offset..], preview.Chains.Single().Data);
        Assert.Throws<InvalidDataException>(() => preview.RestoreLevels(format, 23, 13, chain[..(offset-1)]));
        Assert.Throws<InvalidDataException>(() => preview.RestoreLevels(format, 24, 13, chain[..offset]));
        Assert.Throws<InvalidDataException>(() => preview.RestoreLevels(TextureFormat.Astc4x4, 23, 13, chain[..offset]));
    }

    [Fact]
    public void ContainerRoundTripsAndDecodesTheFallbackLazily()
    {
        var levels = TextureMips.Chain(Image(8, 4, true), 8, 4, TextureRole.Color, .5f, 8192, default);
        Assert.Equal(4, levels.Count);
        var chains = new[] { TextureFormat.Bc7, TextureFormat.Astc4x4 }.Select(f => new TextureChain(f, 8, 4,
            levels.SelectMany(l => TextureEncoder.Encode(f, l.Pixels, l.Width, l.Height, default)).ToArray())).ToArray();
        var texture = new PreparedTexture(8, 4, TextureRole.Color, 8, chains);
        using var stream = new MemoryStream();
        texture.Save(stream);
        stream.Position = 0;
        var loaded = PreparedTexture.Load(stream);
        Assert.Equal((8, 4, 4, 8), (loaded.Width, loaded.Height, loaded.Levels, loaded.Anisotropy));
        Assert.Equal(chains[1].Data, loaded.Chains[1].Data);
        var atlas = new Atlas(loaded);
        Assert.Equal(8 * 4 * 4, atlas.Pixels.Length);
        Assert.Equal(PreparedTexture.ChainBytes(TextureFormat.Rgba8, 8, 4), loaded.Fallback.Data.Length);
        stream.Position = 0;
        var truncated = new MemoryStream(stream.ToArray()[..^1]);
        Assert.ThrowsAny<Exception>(() => PreparedTexture.Load(truncated));
    }

    [Fact]
    public void MipsPreserveAlphaTestCoverageAndRenormalizeNormals()
    {
        // A repeating alpha ramp passes a 0.8 cutoff on a quarter of the texels.
        const int size = 64;
        var rgba = new byte[size * size * 4];
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                int i = (y * size + x) * 4;
                rgba[i] = 200;
                rgba[i + 3] = (byte)(x % 16 * 17);
            }
        var levels = TextureMips.Chain(rgba, size, size, TextureRole.Color, .8f, 8192, default);
        // Below a 4-texel period, coverage can only be 0 or 0.5, so check the representable levels.
        foreach (var (w, h, pixels) in levels.Take(3))
        {
            double coverage = Enumerable.Range(0, w * h).Count(i => pixels[4 * i + 3] >= 204) / (double)(w * h);
            Assert.Equal(.25, coverage);
            // Transparent neighbours do not darken the color.
            Assert.All(Enumerable.Range(0, w * h), i => Assert.Equal(200, pixels[4 * i]));
        }

        var normals = new byte[16 * 4];
        for (int i = 0; i < 4; i++)
        {
            // Two tilted directions average to a shorter vector that must be renormalized.
            bool left = i % 2 == 0;
            normals[4 * i] = (byte)(left ? 37 : 218);
            normals[4 * i + 1] = 128;
            normals[4 * i + 2] = 218;
            normals[4 * i + 3] = 255;
        }
        var chain = TextureMips.Chain(normals[..16], 2, 2, TextureRole.Normal, null, 8192, default);
        var top = chain[^1].Pixels;
        Assert.InRange(top[0], 126, 130);
        Assert.InRange(top[1], 126, 130);
        Assert.Equal((0, 255), (top[2], top[3]));
    }

    [Fact]
    public void OddSizesStretchToWholeBlocks()
    {
        Assert.Equal((1256, 1256), TextureMips.Whole(1254, 1254));
        Assert.Equal((2, 6), TextureMips.Whole(2, 6));
        Assert.True(TextureMips.Stretches(2508, 2508, 2048));
        Assert.False(TextureMips.Stretches(2508, 2508, 8192));
        Assert.False(TextureMips.Stretches(2048, 1024, 512));

        // Every other column is clear and black. The opaque ones keep their color.
        var rgba = new byte[6 * 5 * 4];
        for (int i = 0; i < 30; i++)
            if (i % 6 % 2 == 0) (rgba[4 * i], rgba[4 * i + 3]) = (200, 255);
        var color = TextureMips.Chain(rgba, 6, 5, TextureRole.Color, null, 8192, default, blocks: true);
        Assert.Equal([(8, 8), (4, 4), (2, 2), (1, 1)], color.Select(l => (l.Width, l.Height)));
        Assert.All(Enumerable.Range(0, 64), i => Assert.True(color[0].Pixels[4 * i + 3] == 0 || color[0].Pixels[4 * i] is >= 199 and <= 201));
        Assert.InRange(Enumerable.Range(0, 64).Average(i => color[0].Pixels[4 * i + 3]), 120, 135);
        Assert.Equal((6, 5), TextureMips.Chain(rgba, 6, 5, TextureRole.Color, null, 8192, default)[0] is var plain ? (plain.Width, plain.Height) : default);

        var ramp = Enumerable.Range(0, 100).SelectMany(i => new byte[] { (byte)(i % 10 * 20), 7, 0, 255 }).ToArray();
        var data = TextureMips.Chain(ramp, 10, 10, TextureRole.Data, null, 8192, default, blocks: true)[0].Pixels;
        for (int x = 1; x < 11; x++)
        {
            Assert.InRange(data[4 * x], (x + .5f) * 10 / 12 * 20 - 11, (x + .5f) * 10 / 12 * 20 - 9);
            Assert.Equal(7, data[4 * x + 1]);
        }
    }
}
