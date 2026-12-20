using System.Buffers.Binary;
using System.Security.Cryptography;
using System.Text;

namespace Mantis.Game;

/// <summary>One file in an asset pack. Offset is from the start of the pack.</summary>
public sealed record AssetPackEntry(string Path, long Offset, long Length, byte[] Sha256)
{
    public string Hash => Convert.ToHexStringLower(Sha256);
}

/// <summary>
/// The table of a .mpak file: prepared asset files with their manifest paths, sizes and SHA-256 hashes.
/// Packs hold files verbatim, so a pack loads exactly what the embedded build would.
/// </summary>
/// <remarks>
/// Layout, little-endian: "MPAK", format version (1), entry count, table length in bytes, then the table and the data.
/// Each table entry is a UTF-8 path with a 16-bit length, a 64-bit offset, a 64-bit length and a 32-byte SHA-256.
/// </remarks>
public sealed class AssetPack
{
    public const string Extension = ".mpak";
    public const int Version = 1;
    public const int MaxEntries = 65536;
    private const int HeaderBytes = 16;
    private static ReadOnlySpan<byte> Magic => "MPAK"u8;

    private readonly Dictionary<string, AssetPackEntry> _entries;
    public IReadOnlyList<AssetPackEntry> Entries { get; }
    /// <summary>Header, table and data, which is the size of the whole pack file.</summary>
    public long Length { get; }

    private AssetPack(AssetPackEntry[] entries, long length)
    {
        Entries = entries;
        Length = length;
        _entries = entries.ToDictionary(e => e.Path, StringComparer.Ordinal);
    }

    public AssetPackEntry? Find(string path) => _entries.GetValueOrDefault(path);

    /// <summary>Read and validate the table. The stream must be seekable or positioned at the start of the pack.</summary>
    public static AssetPack ReadTable(Stream stream, long length)
    {
        Span<byte> header = stackalloc byte[HeaderBytes];
        stream.ReadExactly(header);
        if (!header[..4].SequenceEqual(Magic))
            throw new InvalidDataException("Not a Mantis asset pack.");
        int version = BinaryPrimitives.ReadInt32LittleEndian(header[4..]);
        if (version != Version) throw new InvalidDataException($"Unsupported asset pack version {version}.");
        int count = BinaryPrimitives.ReadInt32LittleEndian(header[8..]);
        int table = BinaryPrimitives.ReadInt32LittleEndian(header[12..]);
        if (count is < 0 or > MaxEntries || table < 0 || table > length - HeaderBytes || table > count * (2 + 1024 + 48))
            throw new InvalidDataException("Corrupt asset pack table.");
        var bytes = new byte[table];
        stream.ReadExactly(bytes);
        var entries = new AssetPackEntry[count];
        var seen = new HashSet<string>(StringComparer.Ordinal);
        long data = HeaderBytes + (long)table;
        int at = 0;
        for (int i = 0; i < count; i++)
        {
            if (at + 2 > table) throw new InvalidDataException("Corrupt asset pack table.");
            int size = BinaryPrimitives.ReadUInt16LittleEndian(bytes.AsSpan(at));
            at += 2;
            if (size is 0 or > 1024 || at + size + 48 > table) throw new InvalidDataException("Corrupt asset pack table.");
            string path = Encoding.UTF8.GetString(bytes, at, size);
            at += size;
            long offset = BinaryPrimitives.ReadInt64LittleEndian(bytes.AsSpan(at));
            long count64 = BinaryPrimitives.ReadInt64LittleEndian(bytes.AsSpan(at + 8));
            byte[] hash = bytes.AsSpan(at + 16, 32).ToArray();
            at += 48;
            if (!ValidPath(path) || !seen.Add(path))
                throw new InvalidDataException($"Invalid or repeated path '{path}' in asset pack.");
            if (offset < data || count64 < 0 || count64 > length - offset)
                throw new InvalidDataException($"Entry '{path}' lies outside the asset pack.");
            entries[i] = new(path, offset, count64, hash);
        }
        if (at != table) throw new InvalidDataException("Corrupt asset pack table.");
        return new(entries, length);
    }

    /// <summary>Read the table of a pack held in memory.</summary>
    public static AssetPack ReadTable(ReadOnlyMemory<byte> pack)
    {
        if (pack.Length < HeaderBytes) throw new InvalidDataException("Not a Mantis asset pack.");
        int table = BinaryPrimitives.ReadInt32LittleEndian(pack.Span[12..]);
        if (table < 0 || table > pack.Length - HeaderBytes) throw new InvalidDataException("Corrupt asset pack table.");
        using var head = new MemoryStream(pack[..(HeaderBytes + table)].ToArray(), false);
        return ReadTable(head, pack.Length);
    }

    /// <summary>Copy an entry's bytes and check them against the hash in the table.</summary>
    public static byte[] Verify(AssetPackEntry entry, ReadOnlySpan<byte> bytes)
    {
        Span<byte> hash = stackalloc byte[32];
        SHA256.HashData(bytes, hash);
        if (!hash.SequenceEqual(entry.Sha256))
            throw new InvalidDataException($"Packed asset '{entry.Path}' does not match its hash. Export the game again.");
        return bytes.ToArray();
    }

    /// <summary>Write files in the given order. Paths use forward slashes relative to Assets/.</summary>
    public static IReadOnlyList<AssetPackEntry> Write(Stream output, IReadOnlyList<(string Path, string File)> files)
    {
        if (files.Count > MaxEntries) throw new InvalidDataException($"An asset pack holds at most {MaxEntries} files.");
        var names = files.Select(f => Encoding.UTF8.GetBytes(f.Path)).ToArray();
        foreach (var (path, _) in files)
            if (!ValidPath(path)) throw new InvalidDataException($"Invalid asset path '{path}'.");
        int table = names.Sum(n => 2 + n.Length + 48);
        long offset = HeaderBytes + (long)table;
        var entries = new List<AssetPackEntry>(files.Count);
        long start = output.Position;
        output.Write(new byte[HeaderBytes + table]);
        foreach (var (path, file) in files)
        {
            using var source = File.OpenRead(file);
            using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
            var buffer = new byte[1 << 16];
            long length = 0;
            for (int read; (read = source.Read(buffer)) > 0; length += read)
            {
                hash.AppendData(buffer, 0, read);
                output.Write(buffer, 0, read);
            }
            entries.Add(new(path, offset, length, hash.GetHashAndReset()));
            offset += length;
        }
        var head = new byte[HeaderBytes + table];
        Magic.CopyTo(head);
        BinaryPrimitives.WriteInt32LittleEndian(head.AsSpan(4), Version);
        BinaryPrimitives.WriteInt32LittleEndian(head.AsSpan(8), files.Count);
        BinaryPrimitives.WriteInt32LittleEndian(head.AsSpan(12), table);
        int at = HeaderBytes;
        for (int i = 0; i < entries.Count; i++)
        {
            BinaryPrimitives.WriteUInt16LittleEndian(head.AsSpan(at), (ushort)names[i].Length);
            names[i].CopyTo(head, at + 2);
            at += 2 + names[i].Length;
            BinaryPrimitives.WriteInt64LittleEndian(head.AsSpan(at), entries[i].Offset);
            BinaryPrimitives.WriteInt64LittleEndian(head.AsSpan(at + 8), entries[i].Length);
            entries[i].Sha256.CopyTo(head, at + 16);
            at += 48;
        }
        long end = output.Position;
        output.Position = start;
        output.Write(head);
        output.Position = end;
        return entries;
    }

    internal static bool ValidPath(string path) => path.Length is > 0 and <= 1024 && !path.Contains('\\') &&
        !path.Contains(':') && !path.Split('/').Any(part => part is "" or "." or "..");
}
