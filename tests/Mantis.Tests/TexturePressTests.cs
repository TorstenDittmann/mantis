using System.Text;
using Mantis.Cli;
using Mantis.Rendering;
using Xunit;

namespace Mantis.Tests;

public sealed class TexturePressTests
{
    private static byte[] Waves(int width, int height, Func<int, int, int, double> value)
    {
        var pixels = new byte[width * height * 4];
        for (int i = 0; i < pixels.Length; i++) pixels[i] = (byte)Math.Clamp(value(i / 4 % width, i / 4 / width, i % 4), 0, 255);
        return pixels;
    }

    private static double Error(byte[] a, byte[] b) => Math.Sqrt(a.Zip(b, (x, y) => (double)(x - y) * (x - y)).Average());

    [Theory]
    [InlineData(TextureRole.Color, 4)]
    [InlineData(TextureRole.Color, 12)]
    [InlineData(TextureRole.Data, 8)]
    [InlineData(TextureRole.Normal, 8)]
    public void RestoresEveryLevelWithinItsStep(TextureRole role, int step)
    {
        // Sizes that end inside a block and halve to odd ones.
        byte[][] levels = [.. Enumerable.Range(0, 4).Select(level => Waves(140 >> level, 92 >> level, (x, y, c) => role == TextureRole.Normal && c > 1 ? (c - 2) * 255
            : 128 + 90 * Math.Sin((x << level) * .13 + c) * Math.Cos((y << level) * .09) + (x * 7 + y * 13) % 9))];
        byte[] data = TexturePress.Encode(levels, 140, 92, role, step);
        Assert.True(data.Length < levels.Sum(l => l.Length) / 4);
        Assert.Equal(data, TexturePress.Encode(levels, 140, 92, role, step));
        var (width, height, restored) = TexturePress.Decode(data);
        Assert.Equal((140, 92, 4), (width, height, restored.Length));
        for (int i = 0; i < 4; i++) Assert.InRange(Error(levels[i], restored[i]), 0, step * .5);
    }

    [Fact]
    public void ChannelsThatNeverChangeAreExactAndFree()
    {
        byte[] flat = Waves(64, 64, (_, _, c) => 40 * c + 3);
        byte[] data = TexturePress.Encode([flat], 64, 64, TextureRole.Color, 8);
        Assert.InRange(data.Length, 16, 24);
        Assert.Equal(flat, TexturePress.Decode(data).Levels[0]);
    }

    [Fact]
    public void RejectsWrongSizesAndForeignFilesAndSurvivesDamage()
    {
        byte[] image = Waves(32, 32, (x, y, c) => x * y + c);
        Assert.Throws<ArgumentException>(() => TexturePress.Encode([image], 32, 16, TextureRole.Data, 8));
        Assert.Throws<ArgumentOutOfRangeException>(() => TexturePress.Encode([image], 32, 32, TextureRole.Data, 0));
        Assert.Throws<InvalidDataException>(() => TexturePress.Decode(new byte[40]));
        byte[] data = TexturePress.Encode([image], 32, 32, TextureRole.Data, 2);
        // A cut file reads as zeros behind its end.
        Assert.Equal(image.Length, TexturePress.Decode(data.AsSpan(0, data.Length / 2)).Levels[0].Length);
        var random = new Random(5);
        for (int i = 0; i < 20; i++)
        {
            random.NextBytes(data.AsSpan(16));
            try { TexturePress.Decode(data); }
            catch (InvalidDataException) { }
        }
    }

    [Fact]
    public void APreparedTextureKeepsItsPressedLevelsForToolsOnly()
    {
        var chain = new TextureChain(TextureFormat.Rgba8, 4, 4, new byte[PreparedTexture.ChainBytes(TextureFormat.Rgba8, 4, 4)]);
        using var plain = new MemoryStream();
        new PreparedTexture(4, 4, TextureRole.Data, 1, [chain]).Save(plain);
        using var file = new MemoryStream();
        new PreparedTexture(4, 4, TextureRole.Data, 1, [chain]) { Pressed = [1, 2, 3] }.Save(file);
        Assert.Equal(plain.Length + 7, file.Length);
        file.Position = 0;
        Assert.Null(PreparedTexture.Load(file).Pressed);
        file.Position = 0;
        Assert.Equal([1, 2, 3], PreparedTexture.Load(file, pressed: true).Pressed!);
        plain.Position = 0;
        Assert.Null(PreparedTexture.Load(plain, pressed: true).Pressed);
        Assert.Throws<EndOfStreamException>(() => PreparedTexture.Load(new MemoryStream(file.ToArray()[..^1]), pressed: true));
    }

    [Fact]
    public void RoundedModelsStayCloseAndKeepTheirWeights()
    {
        float[] positions = [1.23456789f, -.7654321f, 0, .333333f, 1.9f, -1.1111f], weights = [.3333333f, .3333333f, .3333334f, 0, .1f, .2f, .3f, .4f];
        string json = """
            {"asset":{"version":"2.0"},"buffers":[{"byteLength":56}],"bufferViews":[{"buffer":0,"byteLength":24},{"buffer":0,"byteOffset":24,"byteLength":32}],
            "accessors":[{"bufferView":0,"componentType":5126,"count":2,"type":"VEC3"},{"bufferView":1,"componentType":5126,"count":2,"type":"VEC4"}],
            "meshes":[{"primitives":[{"attributes":{"POSITION":0,"WEIGHTS_0":1}}]}]}
            """;
        byte[] text = Encoding.ASCII.GetBytes(json.PadRight((json.Length + 3) & ~3));
        using var file = new MemoryStream();
        using var write = new BinaryWriter(file);
        write.Write("glTF"u8); write.Write(2); write.Write(28 + text.Length + 56);
        write.Write(text.Length); write.Write("JSON"u8); write.Write(text);
        write.Write(56); write.Write("BIN\0"u8);
        foreach (float value in positions.Concat(weights)) write.Write(value);
        byte[] source = file.ToArray(), rounded = ModelRounding.Round(source);
        int start = 28 + text.Length;
        Assert.Equal(source[..start], rounded[..start]);
        float[] numbers = [.. Enumerable.Range(0, 14).Select(i => BitConverter.ToSingle(rounded, start + 4 * i))];
        for (int i = 0; i < 14; i++) Assert.InRange(MathF.Abs(numbers[i] - positions.Concat(weights).ElementAt(i)), 0, i < 6 ? 1f / 65536 : 2f / 1024);
        Assert.Equal(1, numbers[6..10].Sum());
        Assert.Equal(1, numbers[10..14].Sum());
        // The lowest byte of every number is empty, which is what a download gains.
        Assert.All(Enumerable.Range(0, 14), i => Assert.Equal(0, rounded[start + 4 * i]));
        Assert.Equal(rounded, ModelRounding.Round(rounded));
    }
}
