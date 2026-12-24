using System.Buffers.Binary;
using System.Runtime.CompilerServices;
using System.Text.Json.Nodes;
using Mantis.Game;
using Xunit;

namespace Mantis.Tests;

public sealed class AudioFileTests
{
    private static string Fixture(string name, [CallerFilePath] string source = "") =>
        Path.GetFullPath(Path.Combine(Path.GetDirectoryName(source)!, "..", "fixtures", "audio", name));

    [Theory]
    [InlineData("chirp-stereo", 44_100, 2, 44_100)]
    [InlineData("tone-mono", 48_000, 1, 19_200)]
    public void VorbisMatchesLibvorbisReferencePcm(string name, int rate, int channels, int frames)
    {
        var clip = SoundClip.Load(File.ReadAllBytes(Fixture(name + ".ogg")), stream: false);
        Assert.Equal((rate, channels, frames), (clip.Rate, clip.Channels, clip.Frames));
        Assert.False(clip.IsDecoded);
        var reference = SoundClip.Load(Fixture(name + ".ref.wav"), stream: false);
        // FFmpeg's libvorbis wrapper drops the final 128 frames. The page granule keeps them.
        Assert.Equal((rate, channels, frames - 128), (reference.Rate, reference.Channels, reference.Frames));
        float[] ours = clip.Samples, expected = reference.Samples;
        Assert.True(clip.IsDecoded);
        float worst = 0;
        double energy = 0;
        for (int i = 0; i < expected.Length; i++)
        {
            worst = MathF.Max(worst, MathF.Abs(ours[i] - expected[i]));
            energy += expected[i] * expected[i];
        }
        // 16-bit references round to 1.5e-5. The decoder itself stays within about 4e-5 of libvorbis.
        Assert.True(worst < 1e-4f, $"Largest difference {worst}");
        Assert.True(energy / expected.Length > 1e-3, "The reference is silent");
    }

    [Fact]
    public void ADamagedLengthDoesNotTakeMemory()
    {
        // A page claims two billion frames, and its checksum is right.
        byte[] ogg = File.ReadAllBytes(Fixture("tone-mono.ogg"));
        int page = ogg.AsSpan().LastIndexOf("OggS"u8);
        BinaryPrimitives.WriteInt64LittleEndian(ogg.AsSpan(page + 6), int.MaxValue);
        ogg.AsSpan(page + 22, 4).Clear();
        uint crc = 0;
        foreach (byte b in ogg.AsSpan(page))
        {
            crc ^= (uint)b << 24;
            for (int i = 0; i < 8; i++) crc = (crc << 1) ^ (crc >> 31) * 0x04c11db7;
        }
        BinaryPrimitives.WriteUInt32LittleEndian(ogg.AsSpan(page + 22), crc);
        var error = Assert.ThrowsAny<Exception>(() => SoundClip.Load(ogg, stream: false));
        Assert.Contains("length", error.GetBaseException().Message);

        // A chunk of nearly four gigabytes would wrap the position of the next one.
        byte[] wave = new byte[44];
        "RIFF"u8.CopyTo(wave);
        "WAVE"u8.CopyTo(wave.AsSpan(8));
        "junk"u8.CopyTo(wave.AsSpan(12));
        BinaryPrimitives.WriteUInt32LittleEndian(wave.AsSpan(16), uint.MaxValue - 8);
        Assert.IsType<InvalidDataException>(Assert.ThrowsAny<Exception>(() => SoundClip.Load(wave, stream: false)).GetBaseException());
    }

    [Fact]
    public void VorbisCommentsSetLoopPointsAndStreamingMatchesTheFullDecode()
    {
        byte[] data = File.ReadAllBytes(Fixture("chirp-stereo.ogg"));
        var whole = SoundClip.Load(data, stream: false);
        var streamed = SoundClip.Load(data, stream: true);
        Assert.True(streamed.Streamed);
        Assert.Equal((11_025, 33_075), (whole.LoopStart, whole.LoopEnd));
        Assert.Equal((11_025, 33_075), (streamed.LoopStart, streamed.LoopEnd));
        Assert.Equal("22050", whole.Comments["LOOPLENGTH"]);
        Assert.Throws<InvalidOperationException>(() => streamed.Samples);

        var cursor = streamed.OpenStream();
        var read = new float[whole.Samples.Length];
        int frames = 0, got;
        // Odd chunk sizes cross packet boundaries.
        while ((got = cursor.Read(read.AsSpan(frames * 2), Math.Min(997, whole.Frames - frames))) > 0) frames += got;
        Assert.Equal(whole.Frames, frames);
        Assert.Equal(whole.Samples, read);

        foreach (int start in new[] { 0, 1, 1000, 20_000, 44_099 })
        {
            cursor.Seek(start);
            var part = new float[2 * 64];
            int count = cursor.Read(part, 64);
            Assert.Equal(Math.Min(64, whole.Frames - start), count);
            Assert.Equal(whole.Samples.AsSpan(2 * start, 2 * count).ToArray(), part[..(2 * count)]);
        }
    }

    [Theory]
    [InlineData(1, 8)]
    [InlineData(1, 16)]
    [InlineData(1, 24)]
    [InlineData(1, 32)]
    [InlineData(3, 32)]
    [InlineData(3, 64)]
    public void WavDecodesPcmAndFloatInMonoAndStereo(int format, int bits)
    {
        float[] values = [0, .5f, -.5f, .25f, -1, .75f];
        foreach (int channels in new[] { 1, 2 })
        {
            var clip = SoundClip.Load(Wave(values, 22_050, channels, format, bits));
            Assert.Equal((22_050, channels, values.Length / channels), (clip.Rate, clip.Channels, clip.Frames));
            float tolerance = bits == 8 ? 1 / 128f : 1e-4f;
            for (int i = 0; i < values.Length; i++) Assert.InRange(clip.Samples[i], values[i] - tolerance, values[i] + tolerance);
        }
        // The extensible header names the same formats in its subformat.
        var extensible = SoundClip.Load(Wave(values, 48_000, 2, format, bits, extensible: true));
        Assert.Equal(3, extensible.Frames);
    }

    [Fact]
    public void WavSamplerLoopsAndCleanFloats()
    {
        var clip = SoundClip.Load(Wave([float.NaN, 2, .5f, -.5f, 0, 0], 8000, 1, 3, 32, loop: (1, 3)));
        Assert.Equal([0, 1, .5f, -.5f, 0, 0], clip.Samples);
        Assert.Equal((1, 4), (clip.LoopStart, clip.LoopEnd));
        var region = clip.WithLoop(.0005f, .00075f);
        Assert.Equal((4, 6), (region.LoopStart, region.LoopEnd));
        Assert.Same(clip.Samples, region.Samples);
        Assert.Throws<ArgumentOutOfRangeException>(() => clip.WithLoop(1, 2));
    }

    [Fact]
    public void BrokenFilesAreRejectedAtLoad()
    {
        Assert.Throws<InvalidDataException>(() => SoundClip.Load([1, 2, 3, 4, 5]));
        byte[] ogg = File.ReadAllBytes(Fixture("tone-mono.ogg"));
        Assert.Throws<InvalidDataException>(() => SoundClip.Load(ogg[..40]));
        var wave = Wave([0, .5f], 44_100, 2, 1, 12);
        Assert.Throws<InvalidDataException>(() => SoundClip.Load(wave));
        Assert.Throws<InvalidDataException>(() => SoundClip.Load(Wave([0, 0, 0], 44_100, 3, 1, 16)));
        Assert.Throws<InvalidDataException>(() => SoundClip.Load(Wave([0], 4000, 1, 1, 16)));
    }

    [Fact]
    public void HundredsOfSoundAssetsLoadHeadersOnly()
    {
        string root = Directory.CreateTempSubdirectory("mantis-sounds-").FullName;
        try
        {
            byte[] ogg = File.ReadAllBytes(Fixture("tone-mono.ogg"));
            var sounds = new JsonObject();
            for (int i = 0; i < 300; i++)
            {
                File.WriteAllBytes(Path.Combine(root, $"hit{i}.ogg"), ogg);
                sounds[$"hit{i}"] = $"hit{i}.ogg";
            }
            File.Copy(Fixture("chirp-stereo.ogg"), Path.Combine(root, "theme.ogg"));
            sounds["theme"] = new JsonObject { ["path"] = "theme.ogg", ["stream"] = true, ["loopStart"] = .5, ["loopEnd"] = .75 };
            sounds["alias"] = "hit0.ogg";
            File.WriteAllText(Path.Combine(root, "manifest.json"), new JsonObject { ["sounds"] = sounds }.ToJsonString());

            long before = GC.GetAllocatedBytesForCurrentThread();
            var assets = Assets.LoadDirectory(root);
            long allocated = GC.GetAllocatedBytesForCurrentThread() - before;
            Assert.Equal(302, assets.Sounds.Count);
            Assert.All(assets.Sounds.Values, clip => Assert.False(clip.IsDecoded));
            long held = assets.Sounds.Values.Distinct().Sum(clip => clip.MemoryBytes);
            // Encoded bytes only: decoding all 300 hits would hold 300 x 19,200 floats, about 23 MB.
            Assert.True(held < 2_000_000, $"{held} bytes held");
            Assert.True(allocated < 12_000_000, $"{allocated} bytes allocated while loading");

            var theme = assets.Sound("theme");
            Assert.True(theme.Streamed);
            Assert.Equal((22_050, 33_075), (theme.LoopStart, theme.LoopEnd));
            var info = assets.Metadata.Single(m => m.Id == "theme").Sound!;
            Assert.Equal((44_100, 2, 44_100, true), (info.Rate, info.Channels, info.Frames, info.Streamed));
            Assert.Equal(19_200, assets.Sound("alias").Preload().Samples.Length);
            Assert.True(assets.Sound("alias").IsDecoded);
            Assert.False(assets.Sound("hit1").IsDecoded);
        }
        finally
        {
            Directory.Delete(root, true);
        }
    }

    [Theory]
    [InlineData("""{"sounds":{"a":"a.mp3"}}""", "a.mp3")]
    [InlineData("""{"sounds":{"a":{"path":"a.ogg","volume":1}}}""", "volume")]
    [InlineData("""{"sounds":{"a":{"path":"a.ogg","loopStart":5}}}""", "loopStart")]
    public void InvalidSoundEntriesNameTheAsset(string manifest, string message)
    {
        var e = Assert.Throws<InvalidDataException>(() => Assets.Load(new MemoryStream(System.Text.Encoding.UTF8.GetBytes(manifest)),
            path => path == "a.ogg" ? File.OpenRead(Fixture("tone-mono.ogg")) : null));
        Assert.Contains(message, e.Message);
    }

    internal static byte[] Wave(float[] values, int rate, int channels, int format, int bits, bool extensible = false,
        (int Start, int End)? loop = null)
    {
        int block = channels * bits / 8;
        if (bits == 12) block = channels * 2;
        var data = new MemoryStream();
        var buffer = new byte[8];
        foreach (float value in values)
        {
            switch (format, bits)
            {
                case (1, 8): data.WriteByte((byte)Math.Clamp(128 + value * 128, 0, 255)); break;
                case (1, 16) or (1, 12):
                    BinaryPrimitives.WriteInt16LittleEndian(buffer, (short)Math.Clamp(value * 32768, -32768, 32767));
                    data.Write(buffer, 0, 2);
                    break;
                case (1, 24):
                    int v24 = (int)Math.Clamp(value * 8388608.0, -8388608, 8388607);
                    data.Write([(byte)v24, (byte)(v24 >> 8), (byte)(v24 >> 16)]);
                    break;
                case (1, 32):
                    BinaryPrimitives.WriteInt32LittleEndian(buffer, (int)Math.Clamp(value * 2147483648.0, int.MinValue, int.MaxValue));
                    data.Write(buffer, 0, 4);
                    break;
                case (3, 32):
                    BinaryPrimitives.WriteSingleLittleEndian(buffer, value);
                    data.Write(buffer, 0, 4);
                    break;
                default:
                    BinaryPrimitives.WriteDoubleLittleEndian(buffer, value);
                    data.Write(buffer, 0, 8);
                    break;
            }
        }
        var file = new MemoryStream();
        void Chunk(string id, byte[] body)
        {
            file.Write(System.Text.Encoding.ASCII.GetBytes(id));
            BinaryPrimitives.WriteUInt32LittleEndian(buffer, (uint)body.Length);
            file.Write(buffer, 0, 4);
            file.Write(body);
            if (body.Length % 2 == 1) file.WriteByte(0);
        }
        file.Write("RIFF\0\0\0\0WAVE"u8);
        var fmt = new byte[extensible ? 40 : 16];
        BinaryPrimitives.WriteUInt16LittleEndian(fmt, (ushort)(extensible ? 0xFFFE : format));
        BinaryPrimitives.WriteUInt16LittleEndian(fmt.AsSpan(2), (ushort)channels);
        BinaryPrimitives.WriteUInt32LittleEndian(fmt.AsSpan(4), (uint)rate);
        BinaryPrimitives.WriteUInt32LittleEndian(fmt.AsSpan(8), (uint)(rate * block));
        BinaryPrimitives.WriteUInt16LittleEndian(fmt.AsSpan(12), (ushort)block);
        BinaryPrimitives.WriteUInt16LittleEndian(fmt.AsSpan(14), (ushort)bits);
        if (extensible)
        {
            BinaryPrimitives.WriteUInt16LittleEndian(fmt.AsSpan(16), 22);
            BinaryPrimitives.WriteUInt16LittleEndian(fmt.AsSpan(24), (ushort)format);
        }
        Chunk("fmt ", fmt);
        Chunk("LIST", [1, 2, 3]);
        Chunk("data", data.ToArray());
        if (loop is { } region)
        {
            var smpl = new byte[60];
            BinaryPrimitives.WriteUInt32LittleEndian(smpl.AsSpan(28), 1);
            BinaryPrimitives.WriteUInt32LittleEndian(smpl.AsSpan(44), (uint)region.Start);
            BinaryPrimitives.WriteUInt32LittleEndian(smpl.AsSpan(48), (uint)region.End);
            Chunk("smpl", smpl);
        }
        var bytes = file.ToArray();
        BinaryPrimitives.WriteUInt32LittleEndian(bytes.AsSpan(4), (uint)(bytes.Length - 8));
        return bytes;
    }
}
