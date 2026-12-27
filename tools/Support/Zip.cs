using System.Buffers.Binary;
using System.IO.Compression;
using System.Text;

namespace Mantis.Tools;

/// <summary>One central directory record, with the fields the release checks compare.</summary>
public sealed record ZipEntry(
    string Name, int CreateVersion, int CreateSystem, int ExtractVersion, int Flags, int Method, ushort Time, ushort Date,
    uint Crc, long CompressedSize, long Size, int InternalAttributes, uint ExternalAttributes, long HeaderOffset,
    byte[] Extra, byte[] Comment, bool RawNameMatches)
{
    /// <summary>The DOS date and time, like Python's ZipInfo.date_time.</summary>
    public DateTime DateTime => new(1980 + (Date >> 9), Math.Max(1, (Date >> 5) & 15), Math.Max(1, Date & 31),
        Time >> 11, (Time >> 5) & 63, Math.Min(59, (Time & 31) * 2));
}

/// <summary>
/// A minimal ZIP reader and writer that exposes the exact headers. Release checks compare and normalize package bytes,
/// so they never let a library rewrite an archive.
/// </summary>
public sealed class Zip
{
    private readonly byte[] _data;

    public Zip(byte[] data)
    {
        _data = data;
        var end = -1;
        for (var i = data.Length - 22; i >= Math.Max(0, data.Length - 22 - 65535); i--)
        {
            if (BinaryPrimitives.ReadUInt32LittleEndian(data.AsSpan(i)) == 0x06054b50)
            {
                end = i;
                break;
            }
        }
        if (end < 0)
            throw new InvalidDataException("File is not a zip file");
        var count = BinaryPrimitives.ReadUInt16LittleEndian(data.AsSpan(end + 10));
        var size = BinaryPrimitives.ReadUInt32LittleEndian(data.AsSpan(end + 12));
        var offset = BinaryPrimitives.ReadUInt32LittleEndian(data.AsSpan(end + 16));
        var commentLength = BinaryPrimitives.ReadUInt16LittleEndian(data.AsSpan(end + 20));
        if (count == 0xFFFF || size == uint.MaxValue || offset == uint.MaxValue)
            throw new InvalidDataException("ZIP64 archives are not supported");
        // Like Python's zipfile, tolerate bytes prepended to the archive.
        var concat = end - size - offset;
        if (concat < 0)
            throw new InvalidDataException("Bad central directory offset");
        StartDirectory = (int)(offset + concat);
        Comment = data.AsSpan(end + 22, Math.Min(commentLength, data.Length - end - 22)).ToArray();
        var entries = new List<ZipEntry>();
        var at = StartDirectory;
        for (var i = 0; i < count; i++)
        {
            var s = data.AsSpan(at);
            if (BinaryPrimitives.ReadUInt32LittleEndian(s) != 0x02014b50)
                throw new InvalidDataException("Bad magic number for central directory");
            int nameLength = BinaryPrimitives.ReadUInt16LittleEndian(s[28..]), extraLength = BinaryPrimitives.ReadUInt16LittleEndian(s[30..]),
                entryCommentLength = BinaryPrimitives.ReadUInt16LittleEndian(s[32..]);
            var flags = BinaryPrimitives.ReadUInt16LittleEndian(s[8..]);
            var raw = s.Slice(46, nameLength);
            var name = (flags & 0x800) != 0 ? Encoding.UTF8.GetString(raw) : Encoding.Latin1.GetString(raw);
            var cut = name.IndexOf('\0');
            var clean = cut >= 0 ? name[..cut] : name;
            entries.Add(new ZipEntry(clean, s[4], s[5], BinaryPrimitives.ReadUInt16LittleEndian(s[6..]), flags,
                BinaryPrimitives.ReadUInt16LittleEndian(s[10..]), BinaryPrimitives.ReadUInt16LittleEndian(s[12..]),
                BinaryPrimitives.ReadUInt16LittleEndian(s[14..]), BinaryPrimitives.ReadUInt32LittleEndian(s[16..]),
                BinaryPrimitives.ReadUInt32LittleEndian(s[20..]), BinaryPrimitives.ReadUInt32LittleEndian(s[24..]),
                BinaryPrimitives.ReadUInt16LittleEndian(s[36..]), BinaryPrimitives.ReadUInt32LittleEndian(s[38..]),
                BinaryPrimitives.ReadUInt32LittleEndian(s[42..]) + concat, s.Slice(46 + nameLength, extraLength).ToArray(),
                s.Slice(46 + nameLength + extraLength, entryCommentLength).ToArray(), cut < 0));
            at += 46 + nameLength + extraLength + entryCommentLength;
        }
        Entries = entries;
    }

    public static Zip Open(string path) => new(File.ReadAllBytes(path));

    public int StartDirectory { get; }
    public byte[] Comment { get; }
    public IReadOnlyList<ZipEntry> Entries { get; }
    public IEnumerable<string> Names => Entries.Select(e => e.Name);

    /// <summary>The last entry with this name, like Python's ZipFile.getinfo.</summary>
    public ZipEntry Get(string name) => Entries.LastOrDefault(e => e.Name == name) ?? throw new KeyNotFoundException($"There is no item named '{name}' in the archive");

    public byte[] Read(string name) => Read(Get(name));

    public byte[] Read(ZipEntry entry)
    {
        var local = _data.AsSpan((int)entry.HeaderOffset);
        if (BinaryPrimitives.ReadUInt32LittleEndian(local) != 0x04034b50)
            throw new InvalidDataException($"Bad magic number for file header of {entry.Name}");
        if ((entry.Flags & 1) != 0)
            throw new InvalidDataException($"{entry.Name} is encrypted");
        var start = (int)entry.HeaderOffset + 30 + BinaryPrimitives.ReadUInt16LittleEndian(local[26..]) + BinaryPrimitives.ReadUInt16LittleEndian(local[28..]);
        var packed = _data.AsSpan(start, (int)entry.CompressedSize);
        byte[] data;
        if (entry.Method == 0)
            data = packed.ToArray();
        else if (entry.Method == 8)
        {
            using var inflate = new DeflateStream(new MemoryStream(packed.ToArray()), CompressionMode.Decompress);
            using var output = new MemoryStream();
            inflate.CopyTo(output);
            data = output.ToArray();
        }
        else
            throw new InvalidDataException($"Unsupported compression method {entry.Method} for {entry.Name}");
        if (data.Length != entry.Size || Crc32(data) != entry.Crc)
            throw new InvalidDataException($"Bad CRC-32 for file '{entry.Name}'");
        return data;
    }

    private static readonly uint[] Table = [.. Enumerable.Range(0, 256).Select(n =>
    {
        var c = (uint)n;
        for (var k = 0; k < 8; k++)
            c = (c & 1) != 0 ? 0xEDB88320 ^ (c >> 1) : c >> 1;
        return c;
    })];

    public static uint Crc32(ReadOnlySpan<byte> data)
    {
        var crc = uint.MaxValue;
        foreach (var b in data)
            crc = Table[(crc ^ b) & 0xFF] ^ (crc >> 8);
        return ~crc;
    }

    /// <summary>DOS date of 1 January in a year, at midnight.</summary>
    public static ushort NewYear(int year) => (ushort)((year - 1980) << 9 | 1 << 5 | 1);

    /// <summary>
    /// Write stored (uncompressed) entries in order, with a DOS date and Unix attributes, as Python's zipfile does for
    /// ZipInfo members. Duplicate names are written as given. deflate names the entries to compress, and attributes
    /// gives an entry its own Unix attributes.
    /// </summary>
    public static byte[] Write(IEnumerable<(string Name, byte[] Data)> entries, ushort date = 0x21, uint externalAttributes = 0,
        Func<string, bool>? deflate = null, Func<string, uint>? attributes = null)
    {
        using var output = new MemoryStream();
        var central = new MemoryStream();
        var count = 0;
        foreach (var (name, data) in entries)
        {
            var nameBytes = Encoding.UTF8.GetBytes(name);
            var flags = (ushort)(nameBytes.Length == name.Length ? 0 : 0x800);
            var crc = Crc32(data);
            var packed = data;
            var method = (ushort)0;
            if (deflate?.Invoke(name) == true)
            {
                using var stream = new MemoryStream();
                using (var compressor = new DeflateStream(stream, CompressionLevel.SmallestSize))
                    compressor.Write(data);
                packed = stream.ToArray();
                method = 8;
            }
            var offset = (uint)output.Position;
            var header = new byte[30];
            BinaryPrimitives.WriteUInt32LittleEndian(header, 0x04034b50);
            BinaryPrimitives.WriteUInt16LittleEndian(header.AsSpan(4), 20);
            BinaryPrimitives.WriteUInt16LittleEndian(header.AsSpan(6), flags);
            BinaryPrimitives.WriteUInt16LittleEndian(header.AsSpan(8), method);
            BinaryPrimitives.WriteUInt16LittleEndian(header.AsSpan(12), date);
            BinaryPrimitives.WriteUInt32LittleEndian(header.AsSpan(14), crc);
            BinaryPrimitives.WriteUInt32LittleEndian(header.AsSpan(18), (uint)packed.Length);
            BinaryPrimitives.WriteUInt32LittleEndian(header.AsSpan(22), (uint)data.Length);
            BinaryPrimitives.WriteUInt16LittleEndian(header.AsSpan(26), (ushort)nameBytes.Length);
            output.Write(header);
            output.Write(nameBytes);
            output.Write(packed);
            var record = new byte[46];
            BinaryPrimitives.WriteUInt32LittleEndian(record, 0x02014b50);
            record[4] = 20;
            record[5] = 3; // Unix
            BinaryPrimitives.WriteUInt16LittleEndian(record.AsSpan(6), 20);
            BinaryPrimitives.WriteUInt16LittleEndian(record.AsSpan(8), flags);
            BinaryPrimitives.WriteUInt16LittleEndian(record.AsSpan(10), method);
            BinaryPrimitives.WriteUInt16LittleEndian(record.AsSpan(14), date);
            BinaryPrimitives.WriteUInt32LittleEndian(record.AsSpan(16), crc);
            BinaryPrimitives.WriteUInt32LittleEndian(record.AsSpan(20), (uint)packed.Length);
            BinaryPrimitives.WriteUInt32LittleEndian(record.AsSpan(24), (uint)data.Length);
            BinaryPrimitives.WriteUInt16LittleEndian(record.AsSpan(28), (ushort)nameBytes.Length);
            BinaryPrimitives.WriteUInt32LittleEndian(record.AsSpan(38), attributes?.Invoke(name) ?? externalAttributes);
            BinaryPrimitives.WriteUInt32LittleEndian(record.AsSpan(42), offset);
            central.Write(record);
            central.Write(nameBytes);
            count++;
        }
        var start = (uint)output.Position;
        central.Position = 0;
        central.CopyTo(output);
        var end = new byte[22];
        BinaryPrimitives.WriteUInt32LittleEndian(end, 0x06054b50);
        BinaryPrimitives.WriteUInt16LittleEndian(end.AsSpan(8), (ushort)count);
        BinaryPrimitives.WriteUInt16LittleEndian(end.AsSpan(10), (ushort)count);
        BinaryPrimitives.WriteUInt32LittleEndian(end.AsSpan(12), (uint)central.Length);
        BinaryPrimitives.WriteUInt32LittleEndian(end.AsSpan(16), start);
        output.Write(end);
        return output.ToArray();
    }
}
