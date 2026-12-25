using System.Buffers.Binary;
using System.IO.Compression;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Mantis.Game;
using Mantis.Rendering;

namespace Mantis.Cli;

internal sealed partial class AssetPrep
{
    // Bump when filtering, encoders or the container layout change. Settings and sources are part of every name.
    private const string TextureFilter = "mantis.texture/1";
    private const long TextureFileLimit = 1L << 30, TextureLimit = 2L << 30;
    private static readonly string[] TextureFamilies = ["bc", "astc", "etc2", "rgba8"];

    /// <summary>Recipe textures section. Formats are families in order of host preference.</summary>
    internal sealed record TextureSettings(string[] Formats, int Anisotropy, int MaxSize)
    {
        // Left out when absent, so that the names of textures without it stay the same.
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public PressSettings? Press { get; init; }
    }

    /// <summary>Quantizer steps of the pressed form that web exports send, by role.</summary>
    internal sealed record PressSettings(int Color, int Data, int Normal);

    /// <summary>Costs of one prepared texture. Gpu bytes assume that encoding is resident with all levels.</summary>
    internal sealed record TextureFormatCost(string Format, long Bytes, long GpuBytes);
    internal sealed record TextureCost(string Scene, string Image, string Role, int[] Source, int Width, int Height, int Levels,
        int Anisotropy, long DiskBytes, long DownloadBytes, long FallbackGpuBytes, TextureFormatCost[] Formats);

    private readonly Dictionary<string, TextureCost> _textureCosts = new(StringComparer.Ordinal);
    // Download sizes are only reported, so they are measured while later textures encode.
    private readonly Dictionary<string, Task<long>> _downloads = new(StringComparer.Ordinal);
    private readonly List<string> _texturesEncoded = [];
    private long _textureBytes;

    private static TextureSettings? ReadTextures(JsonElement spec, string target)
    {
        if (!spec.TryGetProperty("textures", out var section)) return null;
        if (section.ValueKind != JsonValueKind.Object) throw Error("Expected an object in 'textures'.");
        foreach (var key in section.EnumerateObject())
            if (key.Name is not ("formats" or "anisotropy" or "maxSize" or "press"))
                throw Error($"Unknown setting 'textures.{key.Name}'.");
        // Desktop GPUs decode BC. Mobile browsers mostly decode ASTC. Others decode from the first format.
        string[] formats = DefaultTextures(target).Formats;
        if (section.TryGetProperty("formats", out var list))
        {
            if (list.ValueKind != JsonValueKind.Array || list.GetArrayLength() is < 1 or > PreparedTexture.MaxChains
                || list.EnumerateArray().Any(f => f.ValueKind != JsonValueKind.String || !TextureFamilies.Contains(f.GetString())))
                throw Error("Expected 'textures.formats' to list one to four of bc, astc, etc2 and rgba8.");
            formats = list.EnumerateArray().Select(f => f.GetString()!).ToArray();
            if (formats.Distinct().Count() != formats.Length) throw Error("Repeated format in 'textures.formats'.");
        }
        int anisotropy = Option("anisotropy", 8, 1, 16);
        int maxSize = Option("maxSize", PreparedTexture.MaxSize, 1, PreparedTexture.MaxSize);
        if (!int.IsPow2(maxSize)) throw Error("Expected a power of two for 'textures.maxSize'.");
        PressSettings? press = null;
        if (section.TryGetProperty("press", out var steps))
        {
            if (steps.ValueKind != JsonValueKind.Object || steps.EnumerateObject().Any(s => s.Name is not ("color" or "data" or "normal")))
                throw Error("Expected 'textures.press' to be an object with 'color', 'data' and 'normal'.");
            if (!formats.Contains("bc")) throw Error("'textures.press' needs the format bc, because the page turns pressed textures into BC blocks.");
            press = new(Step("color", 8), Step("data", 16), Step("normal", 10));
        }
        return new TextureSettings(formats, anisotropy, maxSize) { Press = press };

        int Step(string name, int fallback) => Integer(steps, "textures.press." + name, name, fallback, 1, TexturePress.MaxStep);
        int Option(string name, int fallback, int min, int max) => Integer(section, "textures." + name, name, fallback, min, max);
        static int Integer(JsonElement from, string path, string name, int fallback, int min, int max)
        {
            if (!from.TryGetProperty(name, out var value)) return fallback;
            if (value.ValueKind != JsonValueKind.Number || !value.TryGetInt32(out int n) || n < min || n > max)
                throw Error($"Expected integer '{path}' from {min} to {max}.");
            return n;
        }
    }

    private static TextureSettings DefaultTextures(string target) =>
        new(target switch { "web" => ["bc", "astc"], "phone" => ["astc"], _ => ["bc"] }, 8, PreparedTexture.MaxSize);

    private static TextureFormat EncodingFor(string family, TextureRole role) => (family, role) switch
    {
        ("bc", TextureRole.Normal) => TextureFormat.Bc5,
        ("bc", _) => TextureFormat.Bc7,
        ("etc2", TextureRole.Normal) => TextureFormat.EacRg,
        ("etc2", _) => TextureFormat.Etc2Rgba,
        ("astc", _) => TextureFormat.Astc4x4,
        _ => TextureFormat.Rgba8
    };

    // Prepared before images were stretched to whole blocks. Hosts can only decode it.
    private static bool Uneven(TextureCost cost) =>
        cost.Formats.Any(f => f.Format != "rgba8") && TextureMips.Whole(cost.Width, cost.Height) != (cost.Width, cost.Height);

    // Called once per distinct image of a scene being packed. Returns the GLB-relative file name.
    private string PrepareTexture(string scene, byte[] png, GltfPack.ImageUse use, TextureSettings settings,
        Metadata? old, CancellationToken token)
    {
        string hash = Digest(Encode(new
        {
            TextureFilter, image = Digest(png), role = use.Role.ToString(), use.Cutoff, settings
        }));
        // GPUs take block formats only with whole blocks. The size is in the header of the PNG.
        bool blocks = settings.Formats.Any(f => f != "rgba8");
        if (blocks && TextureMips.Stretches(BinaryPrimitives.ReadInt32BigEndian(png.AsSpan(16)), BinaryPrimitives.ReadInt32BigEndian(png.AsSpan(20)), settings.MaxSize))
            hash = Digest(Encoding.UTF8.GetBytes(hash + "/whole blocks"));
        string name = $"Prepared/{hash}.mtex";
        _sources.TryAdd(name, scene);
        if (_outputs.ContainsKey(name)) return hash + ".mtex";
        if (old?.Files.ContainsKey(name) == true && old.Textures?.GetValueOrDefault(name) is { } cost)
        {
            _outputs[name] = ReadTexture(name);
            _textureCosts[name] = cost;
            return hash + ".mtex";
        }

        token.ThrowIfCancellationRequested();
        Atlas source;
        using (var stream = new MemoryStream(png, false)) source = Assets.ReadPng(stream, PreparedTexture.MaxSize);
        var levels = TextureMips.Chain(source.Pixels, source.Width, source.Height, use.Role, use.Cutoff, settings.MaxSize, token, blocks);
        int width = levels[0].Width, height = levels[0].Height;
        var chains = new List<TextureChain>();
        foreach (string family in settings.Formats)
        {
            var format = EncodingFor(family, use.Role);
            using var data = new MemoryStream();
            foreach (var (w, h, pixels) in levels)
                data.Write(TextureEncoder.Encode(format, pixels, w, h, token));
            chains.Add(new TextureChain(format, width, height, data.ToArray()));
        }
        // Pressed from the pixels, not from blocks that have already lost some of them.
        var sharp = levels.TakeWhile(l => Math.Max(l.Width, l.Height) > AssetFiles.PreviewSize).Select(l => l.Pixels).ToArray();
        byte[]? pressed = settings.Press is not { } press || sharp.Length == 0 ? null : TexturePress.Encode(sharp, width, height, use.Role,
            use.Role switch { TextureRole.Color => press.Color, TextureRole.Normal => press.Normal, _ => press.Data });
        var texture = new PreparedTexture(width, height, use.Role, settings.Anisotropy, chains) { Pressed = pressed };
        using var output = new MemoryStream();
        texture.Save(output);
        if (output.Length > TextureFileLimit) throw Error($"A prepared texture from Art/{scene} exceeds 1 GiB.");
        if ((_textureBytes += output.Length) > TextureLimit) throw Error("Prepared textures exceed 2 GiB.");
        byte[] bytes = output.ToArray();
        _outputs[name] = bytes;
        _downloads[name] = Task.Run(() => Compressed(bytes), token);
        _texturesEncoded.Add(name);
        _textureCosts[name] = new TextureCost(scene, use.Name, use.Role.ToString().ToLowerInvariant(), [source.Width, source.Height],
            width, height, texture.Levels, settings.Anisotropy, output.Length, 0,
            PreparedTexture.ChainBytes(TextureFormat.Rgba8, width, height),
            chains.Select(c => new TextureFormatCost(FormatName(c.Format), c.Data.Length, c.Data.Length)).ToArray());
        return hash + ".mtex";
    }

    private void FinishDownloads(CancellationToken token)
    {
        foreach (var (name, size) in _downloads)
        {
            size.Wait(token);
            _textureCosts[name] = _textureCosts[name] with { DownloadBytes = size.Result };
        }
    }

    private byte[] ReadTexture(string name)
    {
        using var stream = File.OpenRead(SafePath(_assets, name));
        if (stream.Length > TextureFileLimit || (_textureBytes += stream.Length) > TextureLimit)
            throw Error("Prepared textures exceed 2 GiB.");
        var data = new byte[stream.Length];
        stream.ReadExactly(data);
        return data;
    }

    internal static string FormatName(TextureFormat format) => format switch
    {
        TextureFormat.Bc7 => "bc7", TextureFormat.Bc5 => "bc5", TextureFormat.Astc4x4 => "astc4x4",
        TextureFormat.Etc2Rgba => "etc2-rgba8", TextureFormat.EacRg => "eac-rg11", _ => "rgba8"
    };

    // Web servers usually compress responses. Estimate that transfer with a fast deflate pass.
    private static long Compressed(byte[] data)
    {
        var counter = new CountingStream();
        using (var deflate = new ZLibStream(counter, CompressionLevel.Fastest, leaveOpen: true)) deflate.Write(data);
        return counter.Length;
    }

    private sealed class CountingStream : Stream
    {
        private long _length;
        public override bool CanRead => false;
        public override bool CanSeek => false;
        public override bool CanWrite => true;
        public override long Length => _length;
        public override long Position { get => _length; set => throw new NotSupportedException(); }
        public override void Flush() { }
        public override int Read(byte[] buffer, int offset, int count) => throw new NotSupportedException();
        public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();
        public override void SetLength(long value) => throw new NotSupportedException();
        public override void Write(byte[] buffer, int offset, int count) => _length += count;
        public override void Write(ReadOnlySpan<byte> buffer) => _length += buffer.Length;
    }

    private object? TextureReport(Dictionary<string, TextureCost>? costs)
    {
        if (costs == null || costs.Count == 0) return null;
        var formats = costs.Values.SelectMany(c => c.Formats).GroupBy(f => f.Format)
            .ToDictionary(g => g.Key, g => new { bytes = g.Sum(f => f.Bytes), gpuBytes = g.Sum(f => f.GpuBytes) });
        return new
        {
            count = costs.Count,
            encoded = _texturesEncoded.Select(n => "Assets/" + n),
            diskBytes = costs.Values.Sum(c => c.DiskBytes),
            downloadBytes = costs.Values.Sum(c => c.DownloadBytes),
            fallbackGpuBytes = costs.Values.Sum(c => c.FallbackGpuBytes),
            formats,
            items = costs.OrderBy(c => c.Key, StringComparer.Ordinal).Select(c => new { path = "Assets/" + c.Key, cost = c.Value })
        };
    }
}
