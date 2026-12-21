using System.Buffers.Binary;
using Mantis.Cli;
using Mantis.Game;
using Xunit;

namespace Mantis.Tests;

public sealed class GltfImageTests
{
    // Two-pixel test strips, no external files.
    private const string Rgb = "iVBORw0KGgoAAAANSUhEUgAAAAIAAAABCAIAAAB7QOjdAAAAD0lEQVR4nGNkYmFjYGACAABIABCGuvxYAAAAAElFTkSuQmCC";
    private const string Rgba = "iVBORw0KGgoAAAANSUhEUgAAAAIAAAABCAYAAAD0In+KAAAAEUlEQVR4nGNkYmHjYGBg+g8AAY0BF+z7U/0AAAAASUVORK5CYII=";
    private const string Palette = "iVBORw0KGgoAAAANSUhEUgAAAAIAAAABAQMAAADO7O3JAAAABlBMVEUEBQYLDA0NLPclAAAAAnRSTlP/AOW3MEoAAAAKSURBVHicY3AAAABCAEEpN/TvAAAAAElFTkSuQmCC";
    private const string Gray16 = "iVBORw0KGgoAAAANSUhEUgAAAAIAAAABEAAAAACB2fwVAAAADUlEQVR4nGNgaGhgAAAChQEBn+wepwAAAABJRU5ErkJggg==";
    private const string ColorKey = "iVBORw0KGgoAAAANSUhEUgAAAAIAAAABCAIAAAB7QOjdAAAABnRSTlMAAgAEAAb6DFkYAAAAD0lEQVR4nGNkYmFjYGACAABIABCGuvxYAAAAAElFTkSuQmCC";
    private const string Animation = "iVBORw0KGgoAAAANSUhEUgAAAAIAAAABCAYAAAD0In+KAAAACGFjVEwAAAACAAAAAPONk3AAAAAaZmNUTAAAAAAAAAACAAAAAQAAAAAAAAAAAAAAAQAAyBxwKAAAABFJREFUeJxjZGJh42BgYPoPAAGNARfs+1P9AAAAGmZjVEwAAAABAAAAAgAAAAEAAAAAAAAAAAAAAAEAAFNvmvwAAAAVZmRBVAAAAAJ4nGP8z8Dwn4GBgQEADQUCAA3d+qwAAAAASUVORK5CYII=";
    private const string Jpeg = "/9j/4AAQSkZJRgABAQAAAQABAAD/2wBDAAgGBgcGBQgHBwcJCQgKDBQNDAsLDBkSEw8UHRofHh0aHBwgJC4nICIsIxwcKDcpLDAxNDQ0Hyc5PTgyPC4zNDL/wAALCAABAAIBAREA/8QAFAABAAAAAAAAAAAAAAAAAAAAAv/EABQQAQAAAAAAAAAAAAAAAAAAAAD/2gAIAQEAAD8AT//Z";

    // 3x2 indexed strips. Sub on the first row, Up on the second, two alpha
    // entries for three colours. The last colour must default to opaque.
    [Fact]
    public void ReadsEightBitPaletteAfterUndoingRowFilters()
    {
        var bytes = Convert.FromBase64String("iVBORw0KGgoAAAANSUhEUgAAAAMAAAACCAMAAACqqpYoAAAACVBMVEUKFB4oMjxGUFoWrIR0AAAAAnRSTlMAfsEukQMAAAATSURBVHgBAQgA9/8BAAEBAgIA/gEnAQbldEbVAAAAAElFTkSuQmCC");
        Assert.Same(bytes, GltfImages.Normalize(bytes, "image/png"));
        using var stream = new MemoryStream(bytes, false);
        var atlas = Assets.ReadPng(stream);
        Assert.Equal((3, 2), (atlas.Width, atlas.Height));
        Assert.Equal(new byte[] {
            10, 20, 30, 0, 40, 50, 60, 126, 70, 80, 90, 255,
            70, 80, 90, 255, 40, 50, 60, 126, 10, 20, 30, 0
        }, atlas.Pixels);
    }

    [Theory]
    [InlineData("iVBORw0KGgoAAAANSUhEUgAAAAMAAAACCAMAAACqqpYoAAAAE0lEQVR4AQEIAPf/AQABAQICAP4BJwEG5XRG1QAAAABJRU5ErkJggg==", "palette")]
    [InlineData("iVBORw0KGgoAAAANSUhEUgAAAAMAAAACCAMAAACqqpYoAAAACVBMVEUKFB4oMjxGUFoWrIR0AAAAAnRSTlMAfsEukQMAAAATSURBVHgBAQgA9/8BAAECAgIA/QErAQaSQ/mkAAAAAElFTkSuQmCC", "palette")]
    [InlineData("iVBORw0KGgoAAAANSUhEUgAAAAMAAAACCAMAAACqqpYoAAAACVBMVEUKFB4oMjxGUFoWrIR0AAAABHRSTlMAAQIDGW4/lQAAABNJREFUeAEBCAD3/wEAAQECAgD+AScBBuV0RtUAAAAASUVORK5CYII=", "transparency")]
    public void RejectsMissingPaletteInvalidIndexAndExcessAlpha(string source, string detail)
    {
        using var stream = new MemoryStream(Convert.FromBase64String(source), false);
        Assert.Contains(detail, Assert.Throws<InvalidDataException>(() => Assets.ReadPng(stream)).Message);
    }

    [Theory]
    [InlineData(Rgb)]
    [InlineData(Rgba)]
    public void KeepsSupportedPngBytes(string source)
    {
        var bytes = Convert.FromBase64String(source);
        Assert.Same(bytes, GltfImages.Normalize(bytes, "image/png"));
        bytes[^1] ^= 1;
        Assert.Throws<InvalidDataException>(() => GltfImages.Normalize(bytes, "image/png"));
    }

    [Theory]
    [InlineData(Rgb, "image/jpeg")]
    [InlineData(Jpeg, "image/png")]
    [InlineData(Jpeg, "image/webp")]
    [InlineData("", "image/jpeg")]
    [InlineData(Animation, "image/png")]
    public void RejectsInvalidFormatsAndAnimationBeforeConversion(string source, string mime)
    {
        var bytes = Convert.FromBase64String(source);
        var error = Assert.Throws<InvalidDataException>(() => GltfImages.Normalize(bytes, mime));
        Assert.DoesNotContain("Pillow", error.Message);
    }

    [Fact]
    public void BoundsNonBaselinePngBeforeConversion()
    {
        var bytes = Convert.FromBase64String(Palette);
        BinaryPrimitives.WriteInt32BigEndian(bytes.AsSpan(20), 8193);
        var error = Assert.Throws<InvalidDataException>(() => GltfImages.Normalize(bytes, "image/png"));
        Assert.Contains("8192", error.Message);
    }

    [Fact]
    public void RejectsLossySixteenBitRgbKeyBeforeReducingTheColorChannels()
    {
        var bytes = Convert.FromBase64String(ColorKey);
        bytes[24] = 16;
        var error = Assert.Throws<InvalidDataException>(() => GltfImages.Normalize(bytes, "image/png"));
        Assert.Contains("RGBA", error.Message);
    }

    private sealed class PillowFactAttribute : FactAttribute
    {
        public PillowFactAttribute()
        {
            if (Environment.GetEnvironmentVariable("MANTIS_TEST_PILLOW") != "1")
                Skip = "Set MANTIS_TEST_PILLOW=1 to exercise optional Python 3 and Pillow conversion.";
        }
    }

    [PillowFact]
    public void ConvertsOfflineToOneBoundedRgbaFrame()
    {
        Check(Jpeg, "image/jpeg", [130, 130, 130, 255, 130, 130, 130, 255]);
        Check(Palette, "image/png", [4, 5, 6, 255, 11, 12, 13, 0]);
        Check(Gray16, "image/png", [0, 0, 0, 255, 128, 128, 128, 255]);
        Check(ColorKey, "image/png", [2, 4, 6, 0, 2, 4, 8, 255]);
        Assert.Throws<InvalidDataException>(() => GltfImages.Normalize([255, 216, 255], "image/jpeg"));
        var wide = Convert.FromBase64String(Jpeg);
        int frame = wide.AsSpan().IndexOf((ReadOnlySpan<byte>)[255, 192]);
        // Offline preparation accepts up to 8192 pixels on either axis, including JPEG.
        BinaryPrimitives.WriteUInt16BigEndian(wide.AsSpan(frame + 7), 8193);
        var sizeError = Assert.Throws<InvalidDataException>(() => GltfImages.Normalize(wide, "image/jpeg"));
        Assert.Contains("8192", sizeError.Message);
        var bad = Convert.FromBase64String(Palette);
        bad[^13] ^= 1; // IDAT CRC
        Assert.Throws<InvalidDataException>(() => GltfImages.Normalize(bad, "image/png"));

        static void Check(string source, string mime, byte[] expected)
        {
            var bytes = GltfImages.Normalize(Convert.FromBase64String(source), mime);
            Assert.Equal(8, bytes[24]);
            Assert.Equal(6, bytes[25]);
            using var stream = new MemoryStream(bytes, false);
            var decoded = Assets.ReadPng(stream);
            Assert.Equal((2, 1), (decoded.Width, decoded.Height));
            Assert.Equal(expected, decoded.Pixels);
        }
    }
}
