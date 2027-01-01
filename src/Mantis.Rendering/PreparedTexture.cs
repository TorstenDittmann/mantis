using System.Buffers.Binary;
using System.Numerics;

namespace Mantis.Rendering;

/// <summary>GPU block encodings in a prepared texture. Rgba8 is the uncompressed layout.</summary>
public enum TextureFormat : byte { Rgba8 = 0, Bc7 = 1, Bc5 = 2, Astc4x4 = 3, Etc2Rgba = 4, EacRg = 5 }

/// <summary>How preparation filtered the mip chain. Normal maps store tangent X and Y only.</summary>
public enum TextureRole : byte { Color = 0, Data = 1, Normal = 2 }

/// <summary>One complete mip chain in a single encoding. Level data is stored back to back.</summary>
public sealed class TextureChain
{
    private readonly int[] _offsets;
    private byte[]? _data;
    private DroppedImage? _dropped;

    public TextureChain(TextureFormat format, int width, int height, byte[] data)
    {
        if (!Enum.IsDefined(format)) throw new ArgumentOutOfRangeException(nameof(format));
        int levels = PreparedTexture.LevelCount(width, height);
        _offsets = new int[levels + 1];
        long offset = 0;
        for (int level = 0; level < levels; level++)
        {
            _offsets[level] = (int)offset;
            offset += PreparedTexture.LevelBytes(format, Math.Max(1, width >> level), Math.Max(1, height >> level));
            if (offset > int.MaxValue) throw new ArgumentException("Texture chain exceeds 2 GiB.");
        }
        _offsets[levels] = (int)offset;
        if (data.LongLength != offset) throw new ArgumentException($"Expected {offset} bytes for a {format} chain.");
        Format = format;
        Width = width;
        Height = height;
        _data = data;
    }

    public TextureFormat Format { get; }
    public int Width { get; }
    public int Height { get; }
    public int Levels => _offsets.Length - 1;
    /// <summary>Every level from largest to 1 × 1. Treat as immutable. After <see cref="Atlas.DropCpuCopy"/> this can load
    /// the image again.</summary>
    public byte[] Data => Volatile.Read(ref _data) ?? _dropped!.Read();
    /// <summary>The size of <see cref="Data"/>, which is known without reading it.</summary>
    public int Bytes => _offsets[^1];
    public int Offset(int level) => _offsets[level];
    public int Length(int level) => _offsets[level + 1] - _offsets[level];
    public ReadOnlySpan<byte> Level(int level) => Data.AsSpan(_offsets[level], Length(level));

    internal void Drop(Func<byte[]> reload)
    {
        if (_dropped != null) _dropped.Reload = reload;
        else _dropped = new(Bytes, reload);
    }

    internal void Release()
    {
        if (_dropped != null) Volatile.Write(ref _data, null);
    }
}

/// <summary>
/// An offline-prepared image with a complete mip chain in one or more GPU encodings, ordered by
/// preference. Hosts upload the first encoding the device supports. Otherwise they decode the
/// first encoding on the CPU and upload RGBA8, so every prepared image has an uncompressed fallback.
/// </summary>
public sealed class PreparedTexture
{
    public const int MaxSize = 8192, MaxChains = 4;
    private const uint Magic = 0x5845544d; // "MTEX"
    // Version 2 ends with the pressed form of the sharp levels.
    private const ushort Version = 1, PressedVersion = 2;
    private TextureChain? _fallback;

    public PreparedTexture(int width, int height, TextureRole role, int anisotropy, IReadOnlyList<TextureChain> chains)
    {
        if (width is < 1 or > MaxSize || height is < 1 or > MaxSize)
            throw new ArgumentOutOfRangeException(nameof(width), $"Expected dimensions from 1 to {MaxSize}.");
        if (!Enum.IsDefined(role)) throw new ArgumentOutOfRangeException(nameof(role));
        if (anisotropy is < 1 or > 16) throw new ArgumentOutOfRangeException(nameof(anisotropy));
        if (chains.Count is < 1 or > MaxChains || chains.Any(c => c.Width != width || c.Height != height)
            || chains.DistinctBy(c => c.Format).Count() != chains.Count)
            throw new ArgumentException("Expected one to four distinct chains matching the texture size.");
        if (role != TextureRole.Normal && chains.Any(c => c.Format is TextureFormat.Bc5 or TextureFormat.EacRg))
            throw new ArgumentException("Two-channel encodings are only valid for normal maps.");
        Width = width;
        Height = height;
        Role = role;
        Anisotropy = anisotropy;
        Chains = chains.ToArray();
    }

    public int Width { get; }
    public int Height { get; }
    public int Levels => Chains[0].Levels;
    public TextureRole Role { get; }
    /// <summary>Requested maximum anisotropy for mip-filtered samplers, 1 to 16.</summary>
    public int Anisotropy { get; }
    public IReadOnlyList<TextureChain> Chains { get; }
    /// <summary>
    /// The levels above a web export's preview as <see cref="TexturePress"/> wrote them from the original pixels, or null.
    /// Web exports send these instead of BC blocks. Hosts never read them, so <see cref="Load"/> leaves them out unless asked.
    /// </summary>
    public byte[]? Pressed { get; init; }

    /// <summary>The RGBA8 chain a host uploads when it supports none of the prepared encodings.</summary>
    public TextureChain Fallback
    {
        get
        {
            if (_fallback != null) return _fallback;
            if (Chains.FirstOrDefault(static c => c.Format == TextureFormat.Rgba8) is { } plain) return _fallback = plain;
            var decoded = Decode(Chains[0]);
            // It can always be made again, but only an image whose copy may go lets it.
            if (_drops) decoded.Drop(() => Decode(Chains[0]).Data);
            return _fallback = decoded;
        }
    }
    private bool _drops;

    // The function reads the same image again.
    internal void Drop(Func<PreparedTexture> reload)
    {
        _drops = true;
        foreach (var chain in Chains)
            chain.Drop(() => reload().Chains.FirstOrDefault(c => c.Format == chain.Format) is not { } again || again.Width != chain.Width || again.Height != chain.Height
                ? throw new InvalidOperationException($"Reloading a prepared image returned another size or no {chain.Format} levels.")
                : ReferenceEquals(again, chain) ? throw Atlas.SameImage() : again.Data);
        if (_fallback is { } decoded && !Chains.Contains(decoded)) decoded.Drop(() => Decode(Chains[0]).Data);
    }

    internal void Release()
    {
        foreach (var chain in Chains) chain.Release();
        _fallback?.Release();
    }

    public static int LevelCount(int width, int height) => 1 + BitOperations.Log2((uint)Math.Max(width, height));

    public static int LevelBytes(TextureFormat format, int width, int height) => format == TextureFormat.Rgba8
        ? checked(width * height * 4)
        : checked((width + 3) / 4 * ((height + 3) / 4) * BlockBytes(format));

    public static long ChainBytes(TextureFormat format, int width, int height)
    {
        long total = 0;
        for (int level = 0; level < LevelCount(width, height); level++)
            total += LevelBytes(format, Math.Max(1, width >> level), Math.Max(1, height >> level));
        return total;
    }

    private static int BlockBytes(TextureFormat format) => format switch
    {
        TextureFormat.Bc7 or TextureFormat.Bc5 or TextureFormat.Astc4x4 or TextureFormat.Etc2Rgba or TextureFormat.EacRg => 16,
        _ => throw new ArgumentOutOfRangeException(nameof(format))
    };

    private static TextureChain Decode(TextureChain chain)
    {
        var data = new byte[ChainBytes(TextureFormat.Rgba8, chain.Width, chain.Height)];
        int at = 0;
        for (int level = 0; level < chain.Levels; level++)
        {
            int w = Math.Max(1, chain.Width >> level), h = Math.Max(1, chain.Height >> level);
            TextureCodecs.Decode(chain.Format, chain.Level(level), w, h, data.AsSpan(at, w * h * 4));
            at += w * h * 4;
        }
        return new TextureChain(TextureFormat.Rgba8, chain.Width, chain.Height, data);
    }

    /// <summary>
    /// Restore omitted high-resolution levels for a single encoding. The preview and its mip
    /// data remain immutable. The caller verifies the identity of the downloaded prefix.
    /// </summary>
    public PreparedTexture RestoreLevels(TextureFormat format, int width, int height, ReadOnlySpan<byte> prefix)
    {
        var tail = Chains.FirstOrDefault(c => c.Format == format)
            ?? throw new InvalidDataException("Unknown texture encoding for this preview.");
        if (width < 1 || height < 1 || width > MaxSize || height > MaxSize)
            throw new InvalidDataException("Invalid detail dimensions.");
        int drop = LevelCount(width, height) - Levels;
        if (drop <= 0 || Math.Max(1, width >> drop) != Width || Math.Max(1, height >> drop) != Height ||
            prefix.Length != ChainBytes(format, width, height) - tail.Bytes)
            throw new InvalidDataException("Detail does not extend the preview mip chain.");
        byte[] bytes = new byte[checked(prefix.Length + tail.Bytes)];
        prefix.CopyTo(bytes);
        tail.Data.CopyTo(bytes, prefix.Length);
        return new PreparedTexture(width, height, Role, Anisotropy, [new TextureChain(format, width, height, bytes)]);
    }

    /// <summary>
    /// Split off the levels whose longer side is above a size. They stay in the file that this texture was loaded from.
    /// Returns an image that holds the rest, or the whole image when there is nothing above.
    /// </summary>
    /// <param name="read">Reads from the same file that <see cref="Save"/> wrote.</param>
    /// <param name="span">World units that the whole image covers at an instance scale of one. See <see cref="StoredLevels"/>.</param>
    public Atlas Stream(ReadPart read, float span, int preview = 64, string? name = null)
    {
        ArgumentNullException.ThrowIfNull(read);
        ArgumentOutOfRangeException.ThrowIfLessThan(preview, 1);
        int skip = 0;
        while (Math.Max(Width, Height) >> skip > preview) skip++;
        if (skip == 0) return new(this);
        int width = Math.Max(1, Width >> skip), height = Math.Max(1, Height >> skip);
        var starts = new Dictionary<TextureFormat, (long At, int[] Levels)>();
        long at = 20 + 8 * Chains.Count;
        foreach (var chain in Chains)
        {
            starts.TryAdd(chain.Format, (at, [.. Enumerable.Range(0, chain.Levels + 1).Select(i => i == chain.Levels ? chain.Bytes : chain.Offset(i))]));
            at += chain.Bytes;
        }
        var small = new PreparedTexture(width, height, Role, Anisotropy,
            [.. Chains.Select(c => new TextureChain(c.Format, width, height, c.Data[c.Offset(skip)..]))]);
        return new(small, new(Width, Height, span, (format, first, count, token) =>
        {
            var (start, levels) = starts[format];
            token.ThrowIfCancellationRequested();
            var bytes = new byte[levels[first + count] - levels[first]];
            read(start + levels[first], bytes);
            return bytes;
        }, name));
    }

    public void Save(Stream destination)
    {
        Span<byte> header = stackalloc byte[20];
        BinaryPrimitives.WriteUInt32LittleEndian(header, Magic);
        BinaryPrimitives.WriteUInt16LittleEndian(header[4..], Pressed != null ? PressedVersion : Version);
        header[6] = (byte)Role;
        header[7] = (byte)Anisotropy;
        BinaryPrimitives.WriteInt32LittleEndian(header[8..], Width);
        BinaryPrimitives.WriteInt32LittleEndian(header[12..], Height);
        header[16] = (byte)Levels;
        header[17] = (byte)Chains.Count;
        destination.Write(header);
        Span<byte> entry = stackalloc byte[8];
        foreach (var chain in Chains)
        {
            entry.Clear();
            entry[0] = (byte)chain.Format;
            BinaryPrimitives.WriteInt32LittleEndian(entry[4..], chain.Bytes);
            destination.Write(entry);
        }
        foreach (var chain in Chains) destination.Write(chain.Data);
        if (Pressed is not { } pressed) return;
        BinaryPrimitives.WriteInt32LittleEndian(entry, pressed.Length);
        destination.Write(entry[..4]);
        destination.Write(pressed);
    }

    /// <summary>Read a prepared texture. The budget limits the total encoded bytes accepted.</summary>
    /// <param name="pressed">Also read <see cref="Pressed"/>, for tools that export the texture.</param>
    public static PreparedTexture Load(Stream source, long budget = 1L << 30, bool pressed = false)
    {
        Span<byte> header = stackalloc byte[20];
        source.ReadExactly(header);
        int version = BinaryPrimitives.ReadUInt16LittleEndian(header[4..]);
        if (BinaryPrimitives.ReadUInt32LittleEndian(header) != Magic || version is not (Version or PressedVersion))
            throw new InvalidDataException("Expected a version 1 or 2 Mantis texture.");
        int width = BinaryPrimitives.ReadInt32LittleEndian(header[8..]);
        int height = BinaryPrimitives.ReadInt32LittleEndian(header[12..]);
        int count = header[17];
        if (header[6] > (byte)TextureRole.Normal || header[7] is < 1 or > 16 || width is < 1 or > MaxSize
            || height is < 1 or > MaxSize || header[16] != LevelCount(width, height) || count is < 1 or > MaxChains
            || header[18] != 0 || header[19] != 0)
            throw new InvalidDataException("Invalid Mantis texture header.");
        var formats = new (TextureFormat Format, int Bytes)[count];
        Span<byte> entry = stackalloc byte[8];
        for (int i = 0; i < count; i++)
        {
            source.ReadExactly(entry);
            var format = (TextureFormat)entry[0];
            int bytes = BinaryPrimitives.ReadInt32LittleEndian(entry[4..]);
            if (!Enum.IsDefined(format) || entry[1] != 0 || entry[2] != 0 || entry[3] != 0
                || bytes != ChainBytes(format, width, height))
                throw new InvalidDataException("Invalid Mantis texture chain.");
            if ((budget -= bytes) < 0) throw new InvalidDataException("Prepared textures exceed their size budget.");
            formats[i] = (format, bytes);
        }
        var chains = new TextureChain[count];
        for (int i = 0; i < count; i++)
        {
            var data = new byte[formats[i].Bytes];
            source.ReadExactly(data);
            chains[i] = new TextureChain(formats[i].Format, width, height, data);
        }
        byte[]? press = null;
        if (version == PressedVersion && pressed)
        {
            source.ReadExactly(entry[..4]);
            int bytes = BinaryPrimitives.ReadInt32LittleEndian(entry);
            if (bytes < 1 || (budget -= bytes) < 0) throw new InvalidDataException("Invalid pressed levels in a Mantis texture.");
            press = new byte[bytes];
            source.ReadExactly(press);
        }
        if ((version == Version || pressed) && source.ReadByte() != -1) throw new InvalidDataException("Unexpected data after the Mantis texture.");
        try { return new PreparedTexture(width, height, (TextureRole)header[6], header[7], chains) { Pressed = press }; }
        catch (ArgumentException e) { throw new InvalidDataException(e.Message, e); }
    }
}
