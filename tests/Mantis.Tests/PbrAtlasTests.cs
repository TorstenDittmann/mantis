using System.Numerics;
using Mantis.Rendering;
using Xunit;

namespace Mantis.Tests;

public sealed class PbrAtlasTests
{
    private static Atlas Image(int w, int h, int seed) =>
        new(w, h, Enumerable.Range(seed, w * h * 4).Select(i => (byte)(i % 256)).ToArray());

    // Sample the center of a source texel through the public whole-block UV rectangle.
    private static byte[] Pixel(PbrAtlas atlas, int set, int quadrant, int x = 0, int y = 0)
    {
        var region = atlas.Regions[set];
        var texture = atlas.Texture;
        float u = region.X + (quadrant % 2) * .5f * region.Z + (x + .5f) / texture.Width;
        float v = region.Y + (quadrant / 2) * .5f * region.W + (y + .5f) / texture.Height;
        int offset = ((int)(v * texture.Height) * texture.Width + (int)(u * texture.Width)) * 4;
        return texture.Pixels[offset..(offset + 4)];
    }

    [Fact]
    public void CopiesAllQuadrantsAndChannelsWithoutResamplingOrMutatingInputs()
    {
        Atlas[] inputs = [Image(3, 2, 0), Image(3, 2, 76), Image(3, 2, 151), Image(3, 2, 232)];
        var original = inputs.Select(image => image.Pixels.ToArray()).ToArray();
        var packed = PbrAtlas.Pack(new PbrMaps(inputs[0], inputs[1], inputs[2], inputs[3]));
        Assert.Equal(new byte[] { 255, 255, 255, 255 }, packed.Texture.Pixels[..4]);
        var region = Assert.Single(packed.Regions);
        Assert.Equal(6f / packed.Texture.Width, region.Z);
        Assert.Equal(4f / packed.Texture.Height, region.W);
        for (int q = 0; q < 4; q++)
        {
            Assert.Equal(original[q], inputs[q].Pixels);
            for (int y = 0; y < 2; y++)
                for (int x = 0; x < 3; x++)
                {
                    int i = (y * 3 + x) * 4;
                    Assert.Equal(original[q][i..(i + 4)], Pixel(packed, 0, q, x, y));
                }
        }
        inputs[0].Pixels[0] = 42;
        Assert.Equal(original[0][..4], Pixel(packed, 0, 0));
    }

    [Fact]
    public void AnyMapCanSupplyDimensionsAndMissingMapsHaveNeutralValues()
    {
        var sample = Image(2, 3, 5);
        var atlas = PbrAtlas.Pack(new(BaseColor: sample), new(Normal: sample), new(Orm: sample), new(Emissive: sample));
        byte[] white = [255, 255, 255, 255], normal = [128, 128, 255, 255];
        for (int set = 0; set < 4; set++)
            for (int q = 0; q < 4; q++)
                Assert.Equal(q == set ? sample.Pixels[^4..] : q == 1 ? normal : white, Pixel(atlas, set, q, 1, 2));
    }

    [Fact]
    public void ShelfPackingIsReproducibleAndRetainsInputOrderAcrossMixedSizes()
    {
        PbrMaps[] sets =
        [
            new(Image(3, 2, 10)), new(Image(1, 5, 20)), new(Image(3, 2, 30)),
            new(Image(8, 1, 40)), new(Image(1, 3, 50)), new(Image(5, 3, 60))
        ];
        var original = sets.ToArray();
        var a = PbrAtlas.Pack(sets);
        var b = PbrAtlas.Pack(sets);
        Assert.Equal(original, sets);
        Assert.Equal(a.Regions.ToArray(), b.Regions.ToArray());
        Assert.Equal(a.Texture.Pixels, b.Texture.Pixels);
        Assert.Equal(sets.Length, a.Regions.Count);
        var occupied = new HashSet<(int, int)> { (0, 0) };
        for (int i = 0; i < sets.Length; i++)
        {
            var map = original[i].BaseColor!;
            var dimensions = new Vector4(a.Texture.Width, a.Texture.Height, a.Texture.Width, a.Texture.Height);
            var rect = Vector4.Round(a.Regions[i] * dimensions);
            Assert.Equal(2 * map.Width, (int)rect.Z);
            Assert.Equal(2 * map.Height, (int)rect.W);
            Assert.InRange(rect.X, 0, a.Texture.Width - rect.Z);
            Assert.InRange(rect.Y, 0, a.Texture.Height - rect.W);
            for (int y = 0; y < rect.W; y++)
                for (int x = 0; x < rect.Z; x++)
                    Assert.True(occupied.Add(((int)rect.X + x, (int)rect.Y + y)));
            Assert.Equal(map.Pixels[..4], Pixel(a, i, 0));
        }
    }

    [Fact]
    public void ReservesWhiteBesideTallOrWideBlocksAndRejectsImpossibleLayouts()
    {
        var tall = new PbrMaps(Image(1, 4096, 2));
        var wide = new PbrMaps(Image(4096, 1, 8));
        foreach (var maps in new[] { tall, wide })
        {
            var atlas = PbrAtlas.Pack(maps);
            Assert.Equal(new byte[] { 255, 255, 255, 255 }, atlas.Texture.Pixels[..4]);
            var image = maps.BaseColor!;
            Assert.Equal(image.Pixels[^4..], Pixel(atlas, 0, 0, image.Width - 1, image.Height - 1));
        }
        Assert.Throws<ArgumentException>(() => PbrAtlas.Pack(tall, wide));
    }

    [Fact]
    public void RejectsEmptyMalformedMismatchedAndOverBudgetInputs()
    {
        Assert.Throws<ArgumentNullException>(() => PbrAtlas.Pack(null!));
        Assert.Throws<ArgumentException>(() => PbrAtlas.Pack());
        Assert.Throws<ArgumentException>(() => PbrAtlas.Pack(default(PbrMaps)));
        Assert.Throws<ArgumentException>(() => PbrAtlas.Pack(new PbrMaps[65537]));
        foreach (var invalid in new Atlas[]
        {
            new(-1, 1, []), new(1, 0, []), new(int.MaxValue, int.MaxValue, [1, 2, 3, 4]),
            new(1, 1, [1, 2, 3]), new(1, 1, new byte[5]), new(1, 1, null!)
        })
            Assert.Throws<ArgumentException>(() => PbrAtlas.Pack(new PbrMaps(Orm: invalid)));
        var mismatch = Assert.Throws<ArgumentException>(() =>
            PbrAtlas.Pack(new PbrMaps(Image(2, 1, 1), Emissive: Image(1, 2, 1))));
        Assert.Contains("Emissive", mismatch.Message);

        // One shared input makes this a cheap check of the actual expanded pixel budget.
        var repeated = new PbrMaps(new Atlas(512, 512, new byte[512 * 512 * 4]));
        var overflow = Assert.Throws<ArgumentException>(() => PbrAtlas.Pack(Enumerable.Repeat(repeated, 65).ToArray()));
        Assert.Contains("256 MiB", overflow.Message);
    }
}
