using System.Runtime.CompilerServices;
using Mantis.Rendering;
using Xunit;

namespace Mantis.Tests;

public class DroppedImageTests
{
    private static byte[] Pixels(int width, int height) => [.. Enumerable.Range(0, width * height * 4).Select(static i => (byte)(i * 7))];

    private static Atlas Picture() => new(4, 3, Pixels(4, 3));

    // Another method, so that no local of the test keeps the array.
    [MethodImpl(MethodImplOptions.NoInlining)]
    private static WeakReference Released(Atlas image)
    {
        var pixels = new WeakReference(image.Prepared?.Chains[0].Data ?? image.Pixels);
        image.Release();
        return pixels;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void Holds(Atlas image) => Assert.Equal(Pixels(4, 3), image.Pixels);

    private static bool Gone(WeakReference reference)
    {
        GC.Collect();
        return !reference.IsAlive;
    }

    [Fact]
    public void ADroppedImageLoadsItsPixelsAgainWhenSomethingReadsThem()
    {
        int loads = 0;
        var image = Picture();
        image.Release();
        Assert.False(image.Releasable);
        Holds(image);
        image.DropCpuCopy(() => { loads++; return Picture(); });
        // The bytes stay until a renderer has them.
        Assert.True(image.Releasable && image.Complete);
        Holds(image);
        Assert.Equal(0, loads);
        var before = Released(image);
        Assert.True(Gone(before));
        Assert.False(image.Releasable);
        Assert.True(image.Complete);
        Assert.Equal(Pixels(4, 3), image.Pixels);
        Assert.Same(image.Pixels, image.Pixels);
        Assert.Equal(1, loads);
        Assert.Throws<InvalidOperationException>(() => image.Update(new(0, 0, 1, 1), [1, 2, 3, 4]));
    }

    [Fact]
    public void APreparedImageDropsEveryEncodingAndTheDecodedLevels()
    {
        static PreparedTexture Prepared(int size)
        {
            var bytes = new byte[PreparedTexture.ChainBytes(TextureFormat.Bc7, size, size)];
            // Mode 6 blocks, which decode to a color.
            for (int i = 0; i < bytes.Length; i += 16) bytes[i] = 0x40;
            return new(size, size, TextureRole.Color, 1, [new(TextureFormat.Bc7, size, size, bytes)]);
        }
        int loads = 0;
        var image = new Atlas(Prepared(16));
        var chain = image.Prepared!.Chains[0];
        var (data, pixels) = (chain.Data.ToArray(), image.Pixels.ToArray());
        image.DropCpuCopy(() => { loads++; return new(Prepared(16)); });
        Assert.True(Gone(Released(image)));
        Assert.Equal(data.Length, chain.Bytes);
        Assert.Equal(0, loads);
        Assert.Equal(data, chain.Data);
        Assert.Equal(data[^16..], chain.Level(4).ToArray());
        Assert.Equal(pixels, image.Pixels);
        Assert.Equal(pixels, image.Prepared.Fallback.Level(0).ToArray());
        Assert.Equal(1, loads);

        var other = new Atlas(Prepared(16));
        other.DropCpuCopy(() => new(Prepared(8)));
        other.Release();
        Assert.Throws<InvalidOperationException>(() => other.Prepared!.Chains[0].Data);
        var plain = new Atlas(Prepared(16));
        plain.DropCpuCopy(Picture);
        plain.Release();
        Assert.Throws<InvalidOperationException>(() => plain.Prepared!.Chains[0].Data);
    }

    [Fact]
    public void AReloadMustReturnANewImageOfTheSameSize()
    {
        var size = Picture();
        size.DropCpuCopy(static () => new(3, 4, Pixels(3, 4)));
        size.Release();
        Assert.Contains("3 × 4", Assert.Throws<InvalidOperationException>(() => size.Pixels).Message);
        var same = Picture();
        same.DropCpuCopy(() => same);
        same.Release();
        Assert.Contains("must read a new one", Assert.Throws<InvalidOperationException>(() => same.Pixels).Message);
        Assert.Throws<ArgumentNullException>(() => Picture().DropCpuCopy(null!));
        Assert.Throws<InvalidOperationException>(() => Atlas.White.DropCpuCopy(Picture));
    }
}
