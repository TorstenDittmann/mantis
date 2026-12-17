using System.Numerics;
using System.Text;
using Mantis.Cli;
using Xunit;

namespace Mantis.Tests;

public sealed class RadianceTests
{
    private const string Header = "#?RADIANCE\nFORMAT=32-bit_rle_rgbe\n\n";
    private static byte[] FileData(string resolution, byte[] pixels) =>
        [.. Encoding.ASCII.GetBytes(Header + resolution + "\n"), .. pixels];

    private static (int Width, int Height, Vector3[] Pixels) Decode(byte[] data)
    {
        using var input = new MemoryStream(data, writable: false);
        return Radiance.Read(input);
    }

    private static void Reject(byte[] data, string reason)
    {
        var error = Assert.Throws<InvalidDataException>(() => Decode(data));
        Assert.Contains(reason, error.Message, StringComparison.OrdinalIgnoreCase);
    }

    private sealed class ShortReads(byte[] bytes) : MemoryStream(bytes, writable: false)
    {
        public override bool CanSeek => false;
        public override int Read(Span<byte> buffer) => base.Read(buffer[..Math.Min(2, buffer.Length)]);
    }

    [Fact]
    public void FlatRgbeReturnsLinearValuesWithoutApplyingDisplayMetadataOrClosingInput()
    {
        byte[] header = Encoding.ASCII.GetBytes("#?RGBE\r\n# a comment\r\nEXPOSURE=2\r\nGAMMA=2.2\r\n" +
            "FORMAT=32-bit_rle_rgbe\r\n\r\n-Y 1\t+X 8\r\n");
        byte[] data =
        [
            .. header,
            2, 2, 128, 128, // High bit set, so the initial 2,2 is a flat pixel.
            255, 255, 255, 0,
            128, 64, 32, 128,
            128, 64, 32, 129,
            128, 64, 32, 132,
            255, 0, 128, 144,
            0, 128, 0, 136,
            0, 0, 0, 0
        ];
        using var stream = new ShortReads(data);
        var image = Radiance.Read(stream);
        Assert.True(stream.CanRead);
        Assert.Equal((8, 1), (image.Width, image.Height));
        Vector3[] expected =
        [
            new(2f / 256, 2f / 256, .5f), Vector3.Zero, new(.5f, .25f, .125f), new(1, .5f, .25f),
            new(8, 4, 2), new(65280, 0, 32768), new(0, 128, 0), Vector3.Zero
        ];
        Assert.Equal(expected, image.Pixels);
    }

    [Theory]
    [InlineData("-Y 2 +X 3", "123456")]
    [InlineData("-Y 2 -X 3", "321654")]
    [InlineData("+Y 2 +X 3", "456123")]
    [InlineData("+Y 2 -X 3", "654321")]
    [InlineData("+X 3 -Y 2", "142536")]
    [InlineData("+X 3 +Y 2", "415263")]
    [InlineData("-X 3 -Y 2", "362514")]
    [InlineData("-X 3 +Y 2", "635241")]
    public void EveryAxisOrderAndSignReturnsTopLeftRowMajorPixels(string resolution, string order)
    {
        var pixels = order.SelectMany(c => new byte[] { (byte)(c - '0'), 0, 0, 136 }).ToArray();
        var image = Decode(FileData(resolution, pixels));
        Assert.Equal((3, 2), (image.Width, image.Height));
        Assert.Equal(new float[] { 1, 2, 3, 4, 5, 6 }, image.Pixels.Select(p => p.X));
    }

    [Fact]
    public void ChannelRleCombinesRunsAndLiteralsOnTransposedScanlines()
    {
        byte[] left =
        [
            2, 2, 0, 8,
            131, 128, 5, 16, 32, 64, 128, 255,
            136, 64,
            8, 1, 2, 3, 4, 5, 6, 7, 8,
            132, 129, 132, 130
        ];
        byte[] right = [2, 2, 0, 8, 136, 0, 136, 128, 136, 16, 136, 129];
        using var input = new ShortReads(FileData("+X 2 +Y 8", [.. left, .. right]));
        var (width, height, pixels) = Radiance.Read(input);
        Assert.Equal((2, 8), (width, height));
        byte[] reds = [128, 128, 128, 16, 32, 64, 128, 255];
        for (int y = 0; y < 8; y++)
        {
            int source = 7 - y;
            Assert.Equal(new Vector3(reds[source], 64, source + 1) / (source < 4 ? 128 : 64), pixels[y * 2]);
            Assert.Equal(new Vector3(0, 1, .125f), pixels[y * 2 + 1]);
        }
    }

    [Fact]
    public void BigEndianScanLengthAndMaximumLiteralAndRepeatSizesAreSupported()
    {
        byte[] literal = Enumerable.Range(0, 128).Select(i => (byte)i).ToArray();
        byte[] data =
        [
            2, 2, 1, 0,
            128, .. literal, 128, .. literal,
            255, 255, 255, 128, 130, 16,
            255, 8, 255, 8, 129, 8, 129, 8,
            255, 136, 255, 136, 130, 136
        ];
        var image = Decode(FileData("-Y 1 +X 256", data));
        for (int x = 0; x < 256; x++)
            Assert.Equal(new Vector3(x % 128, x < 127 ? 255 : x < 254 ? 128 : 16, 8), image.Pixels[x]);
    }

    [Theory]
    [InlineData("#?OTHER\n", "unsupported")]
    [InlineData("#?RADIANCE\n\n", "missing")]
    [InlineData("#?RADIANCE\nFORMAT=32-bit_rle_xyze\n\n", "unsupported")]
    [InlineData("#?RADIANCE\nFORMAT=32-bit_rle_rgbe\nFORMAT=32-bit_rle_rgbe\n\n", "duplicate")]
    [InlineData("#?RADIANCE\nFORMAT=32-bit_rle_rgbe", "truncated")]
    [InlineData("#?RADIANCE\n\0\n", "non-ASCII")]
    public void HeaderRejectsUnknownOrMalformedFormats(string text, string reason) =>
        Reject(Encoding.ASCII.GetBytes(text), reason);

    [Theory]
    [InlineData("Y 1 +X 1", "unsupported")]
    [InlineData("+X 5 -X 5", "unsupported")]
    [InlineData("-Y 1 +Z 2", "unsupported")]
    [InlineData("+X 10", "unsupported")]
    [InlineData("-Y 1 +X -10", "limit")]
    [InlineData("-Y 0 +X 1", "limit")]
    [InlineData("-Y 1 +X 16385", "limit")]
    [InlineData("-Y 2049 +X 4096", "limit")]
    [InlineData("-Y 2147483647 +X 2147483647", "limit")]
    public void InvalidOrExcessiveResolutionsFailBeforePixelReads(string resolution, string reason) =>
        Reject(FileData(resolution, []), reason);

    [Fact]
    public void InvalidChannelRunsCannotOverflowOrConsumeAnotherPlane()
    {
        const string resolution = "-Y 1 +X 8";
        Reject(FileData(resolution, [2, 2, 0, 9]), "wrong length");
        byte[][] runs = [[0], [137, 128], [9], [134, 128, 3], [136, 128, 136, 64, 136, 32, 137, 129]];
        foreach (var run in runs) Reject(FileData(resolution, [2, 2, 0, 8, .. run]), "run length");
        byte[][] shortRuns = [[136], [8, 1, 2, 3], [136, 128, 136, 64, 136, 32, 136]];
        foreach (var run in shortRuns) Reject(FileData(resolution, [2, 2, 0, 8, .. run]), "truncated");
    }

    [Fact]
    public void RejectsOversizedHeadersLegacyRepeatsTruncationExtraPixelsAndOutOfRangeValues()
    {
        Reject(Encoding.ASCII.GetBytes("#?RADIANCE\n#" + new string('a', 16384)), "16 KiB");
        Reject(FileData("-Y 1 +X 8", [128, 0, 0, 128, 1, 1, 1, 7]), "unsupported legacy");
        Reject(FileData("-Y 1 +X 1", [128, 64, 32]), "truncated");
        Reject(FileData("-Y 1 +X 1", [128, 64, 32, 128, 0]), "trailing");
        Reject(FileData("-Y 1 +X 1", [0, 128, 0, 145]), "RGBA16F");
        Reject(FileData("-Y 1 +X 1", [0, 0, 255, 255]), "RGBA16F");
    }
}
