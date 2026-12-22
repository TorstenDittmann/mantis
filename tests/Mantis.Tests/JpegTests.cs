using System.Buffers.Binary;
using Mantis.Game;
using Mantis.Rendering;
using Xunit;

namespace Mantis.Tests;

public sealed class JpegTests
{
    private static byte[] Fixture(string name) => File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory, "jpeg", name));

    private static Atlas Read(byte[] bytes, int maxSize = 4096)
    {
        using var stream = new MemoryStream(bytes, false);
        return Assets.ReadJpeg(stream, maxSize);
    }

    // The PNG beside each JPEG is libjpeg's own decode.
    [Theory]
    [InlineData("baseline-420")]
    [InlineData("baseline-422-restart")]
    [InlineData("progressive-420")]
    [InlineData("progressive-444-restart")]
    [InlineData("progressive-rgb")]
    [InlineData("gray")]
    public void MatchesLibjpeg(string name)
    {
        using var png = new MemoryStream(Fixture(name + ".png"), false);
        var expected = Assets.ReadPng(png);
        using var jpeg = new MemoryStream(Fixture(name + ".jpg"), false);
        var actual = Assets.ReadJpeg(jpeg);
        Assert.True(jpeg.CanRead);
        Assert.Equal((41, 27), (actual.Width, actual.Height));
        Assert.Equal(expected.Pixels.Length, actual.Pixels.Length);
        int worst = expected.Pixels.Zip(actual.Pixels, (a, b) => Math.Abs(a - b)).Max();
        Assert.True(worst <= 3, $"Largest difference {worst} of 255.");
    }

    [Theory]
    [InlineData("baseline-422-restart")]
    [InlineData("progressive-444-restart")]
    public void RejectsEveryTruncation(string name)
    {
        var bytes = Fixture(name + ".jpg");
        for (int length = 0; length < bytes.Length; length++)
            Assert.Throws<InvalidDataException>(() => Read(bytes[..length]));
    }

    [Theory]
    [InlineData("baseline-420")]
    [InlineData("baseline-422-restart")]
    [InlineData("progressive-420")]
    [InlineData("progressive-444-restart")]
    public void DamagedFilesOnlyFailAsInvalidData(string name)
    {
        var bytes = Fixture(name + ".jpg");
        var random = new Random(1);
        for (int i = 0; i < 4000; i++)
        {
            var damaged = (byte[])bytes.Clone();
            for (int n = random.Next(1, 5); n > 0; n--) damaged[random.Next(damaged.Length)] = (byte)random.Next(256);
            try { Read(damaged, 64); }
            catch (InvalidDataException) { }
        }
    }

    [Fact]
    public void NamesWhatItCannotRead()
    {
        Assert.Contains("4 channels", Assert.Throws<InvalidDataException>(() => Read(Fixture("cmyk.jpg"))).Message);
        Assert.Contains("signature", Assert.Throws<InvalidDataException>(() => Read(Fixture("gray.png"))).Message);
        var bytes = Fixture("baseline-420.jpg");
        Assert.Contains("between 1 and 40", Assert.Throws<InvalidDataException>(() => Read(bytes, 40)).Message);
        int frame = bytes.AsSpan().IndexOf((ReadOnlySpan<byte>)[255, 0xc0]);
        BinaryPrimitives.WriteUInt16BigEndian(bytes.AsSpan(frame + 7), 4097);
        Assert.Contains("4096", Assert.Throws<InvalidDataException>(() => Read(bytes)).Message);
        bytes[frame + 1] = 0xc9;
        Assert.Contains("arithmetic", Assert.Throws<InvalidDataException>(() => Read(bytes)).Message);
        Assert.Throws<ArgumentOutOfRangeException>(() => Read(bytes, 8193));
    }
}
