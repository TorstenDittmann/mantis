using System.IO.Compression;
using System.Text;
using Mantis.Rendering;
using Xunit;

namespace Mantis.Tests;

public class BrotliTests
{
    private static byte[] Encode(byte[] data, int quality, int window)
    {
        var output = new byte[BrotliEncoder.GetMaxCompressedLength(data.Length)];
        Assert.True(BrotliEncoder.TryCompress(data, output, out int written, quality, window));
        return output[..written];
    }

    public static TheoryData<int, int> Settings => new() { { 0, 10 }, { 1, 16 }, { 5, 18 }, { 9, 22 }, { 11, 24 }, { 11, 16 } };

    [Theory]
    [MemberData(nameof(Settings))]
    public void ManagedDecoderMatchesTheNativeEncoder(int quality, int window)
    {
        var random = new Random(quality * 31 + window);
        var text = new StringBuilder();
        string[] words = ["The ", "of the ", "Village", " and ", "Größe", "дом ", "村庄", "\n", "<a href=\"", ".com/", "ing "];
        while (text.Length < 200_000) text.Append(words[random.Next(words.Length)]);
        var noise = new byte[30_000];
        random.NextBytes(noise);
        var runs = Enumerable.Range(0, 50_000).Select(i => (byte)(i / 997 % 7)).ToArray();
        byte[][] inputs = [[], [42], Encoding.UTF8.GetBytes(text.ToString()), noise, runs,
            [.. Encoding.UTF8.GetBytes("Uppercase THE VILLAGE, the Village. "), .. noise.AsSpan(0, 512)]];
        foreach (var input in inputs)
            Assert.Equal(input, Brotli.Decode(Encode(input, quality, window)));
    }

    [Fact]
    public void RejectsTruncatedAndOversizedStreams()
    {
        var data = Encoding.UTF8.GetBytes(string.Concat(Enumerable.Repeat("glyph outline ", 4000)));
        var encoded = Encode(data, 9, 20);
        Assert.Throws<InvalidDataException>(() => Brotli.Decode(encoded.AsSpan(0, encoded.Length / 2)));
        Assert.Throws<InvalidDataException>(() => Brotli.Decode(encoded, limit: data.Length - 1));
        Assert.Equal(data, Brotli.Decode(encoded, limit: data.Length));
    }
}
