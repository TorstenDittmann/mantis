using System.Buffers.Binary;
using System.Numerics;

namespace Mantis.Game;

/// <summary>
/// Reads the packets of the first logical bitstream in an in-memory Ogg file. Pages from other
/// streams are skipped and a chained stream ends at the first page of the next one.
/// </summary>
internal sealed class OggPackets
{
    private static readonly uint[] Crc = BuildCrc();
    private readonly byte[] _data;
    private byte[] _joined = new byte[8192];
    private int _page = -1, _segments, _segment, _body;
    private bool _ended;

    public OggPackets(byte[] data)
    {
        _data = data;
        if (data.Length < 27 || !IsPage(0)) throw new InvalidDataException("Expected an Ogg stream.");
        Serial = BinaryPrimitives.ReadUInt32LittleEndian(data.AsSpan(14));
        Seek(0);
    }

    public uint Serial { get; }

    private bool IsPage(int offset) => offset + 27 <= _data.Length && _data[offset] == 'O' && _data[offset + 1] == 'g' &&
        _data[offset + 2] == 'g' && _data[offset + 3] == 'S';

    /// <summary>Move to the page at offset and skip the tail of a packet continued from the page before.</summary>
    public void Seek(int offset)
    {
        _ended = false;
        if (!Load(offset)) return;
        if ((_data[_page + 5] & 1) != 0) SkipContinuation();
    }

    private void SkipContinuation()
    {
        while (_segment < _segments)
        {
            int size = _data[_page + 27 + _segment++];
            _body += size;
            if (size < 255) return;
        }
        // The continued packet fills this page. Start at the next one.
        Seek(_body);
    }

    // Load the page at offset, or the next page of this stream after it.
    private bool Load(int offset)
    {
        while (true)
        {
            if (!IsPage(offset))
            {
                _ended = true;
                return false;
            }
            int segments = _data[offset + 26], header = 27 + segments;
            if (offset + header > _data.Length) throw new InvalidDataException("Truncated Ogg page.");
            int size = 0;
            for (int i = 0; i < segments; i++) size += _data[offset + 27 + i];
            if (offset + header + size > _data.Length) throw new InvalidDataException("Truncated Ogg page.");
            uint serial = BinaryPrimitives.ReadUInt32LittleEndian(_data.AsSpan(offset + 14));
            if (serial != Serial)
            {
                // A new beginning of stream after ours ends the chain.
                if ((_data[offset + 5] & 2) != 0 && offset > 0)
                {
                    _ended = true;
                    return false;
                }
                offset += header + size;
                continue;
            }
            _page = offset;
            _segments = segments;
            _segment = 0;
            _body = offset + header;
            return true;
        }
    }

    public long Granule(int page) => BinaryPrimitives.ReadInt64LittleEndian(_data.AsSpan(page + 6));

    /// <summary>
    /// The granule position of the stream's last page, which is its length in samples, and how many packets it has.
    /// Reads only page headers.
    /// </summary>
    public long LastGranule(out int packets) => Walk(false, out packets);

    /// <summary>Check every page's CRC and return the granule position of the stream's last page.</summary>
    public long Verify() => Walk(true, out _);

    private long Walk(bool check, out int packets)
    {
        packets = 0;
        long last = -1;
        int offset = 0;
        while (IsPage(offset))
        {
            int segments = _data[offset + 26], header = 27 + segments;
            if (offset + header > _data.Length) throw new InvalidDataException("Truncated Ogg page.");
            int size = 0, ends = 0;
            for (int i = 0; i < segments; i++)
            {
                byte part = _data[offset + 27 + i];
                size += part;
                if (part < 255) ends++;
            }
            if (offset + header + size > _data.Length) throw new InvalidDataException("Truncated Ogg page.");
            uint stored = BinaryPrimitives.ReadUInt32LittleEndian(_data.AsSpan(offset + 22)), crc = 0;
            for (int i = 0; check && i < header + size; i++)
            {
                byte b = i is >= 22 and < 26 ? (byte)0 : _data[offset + i];
                crc = (crc << 8) ^ Crc[(crc >> 24) ^ b];
            }
            if (check && crc != stored) throw new InvalidDataException($"Ogg page at byte {offset} failed its checksum.");
            uint serial = BinaryPrimitives.ReadUInt32LittleEndian(_data.AsSpan(offset + 14));
            if (serial == Serial) packets += ends;
            if (serial == Serial && Granule(offset) >= 0) last = Granule(offset);
            else if (serial != Serial && (_data[offset + 5] & 2) != 0 && offset > 0) break;
            offset += header + size;
        }
        return last;
    }

    /// <summary>The next packet. The span stays valid until the next call.</summary>
    public bool Next(out ReadOnlySpan<byte> packet)
    {
        packet = default;
        if (_ended) return false;
        int length = 0, start = _body;
        bool joined = false;
        while (true)
        {
            if (_segment == _segments)
            {
                // Copy a packet that spans pages, then continue on the next page of this stream.
                if (length > 0 && !joined)
                {
                    Append(0, _data.AsSpan(start, length));
                    joined = true;
                }
                if (!Load(_body)) return false;
                bool continued = (_data[_page + 5] & 1) != 0;
                if (length > 0 && !continued)
                {
                    // The rest of the packet is missing. Drop it.
                    length = 0;
                    joined = false;
                }
                else if (length == 0 && continued)
                {
                    SkipContinuation();
                    if (_ended) return false;
                }
                start = _body;
                continue;
            }
            int size = _data[_page + 27 + _segment++];
            if (joined) Append(length, _data.AsSpan(_body, size));
            _body += size;
            length += size;
            if (size < 255) break;
        }
        packet = joined ? _joined.AsSpan(0, length) : _data.AsSpan(start, length);
        return true;
    }

    /// <summary>The page where the next packet begins, if it begins at the start of that page.</summary>
    public int NextPacketPage()
    {
        if (_ended) return -1;
        if (_segment == 0) return _page;
        if (_segment < _segments) return -1;
        int next = _body;
        return IsPage(next) && BinaryPrimitives.ReadUInt32LittleEndian(_data.AsSpan(next + 14)) == Serial &&
            (_data[next + 5] & 1) == 0 ? next : -1;
    }

    private void Append(int at, ReadOnlySpan<byte> bytes)
    {
        if (at + bytes.Length > _joined.Length) Array.Resize(ref _joined, Math.Max(_joined.Length * 2, at + bytes.Length));
        bytes.CopyTo(_joined.AsSpan(at));
    }

    private static uint[] BuildCrc()
    {
        var table = new uint[256];
        for (uint i = 0; i < 256; i++)
        {
            uint r = i << 24;
            for (int j = 0; j < 8; j++) r = (r & 0x80000000) != 0 ? (r << 1) ^ 0x04C11DB7 : r << 1;
            table[i] = r;
        }
        return table;
    }
}

/// <summary>Reads bits least significant first, as Vorbis packs them. Reads past the end return zeros.</summary>
internal ref struct VorbisBits(ReadOnlySpan<byte> data)
{
    private readonly ReadOnlySpan<byte> _data = data;
    private long _bit;

    public readonly bool Ended => _bit > (long)_data.Length * 8;
    public readonly long Remaining => (long)_data.Length * 8 - _bit;

    public readonly uint Peek(int count)
    {
        if (count == 0) return 0;
        int index = (int)(_bit >> 3), shift = (int)(_bit & 7);
        ulong value = 0;
        if (index + 8 <= _data.Length) value = BinaryPrimitives.ReadUInt64LittleEndian(_data[index..]);
        else
            for (int i = 0; i < 8 && index + i < _data.Length; i++)
                if (index + i >= 0) value |= (ulong)_data[index + i] << (8 * i);
        value >>= shift;
        return (uint)(value & ((1UL << count) - 1));
    }

    public void Skip(int count) => _bit += count;

    public uint Read(int count)
    {
        uint value = Peek(count);
        _bit += count;
        return value;
    }

    public bool Flag() => Read(1) != 0;
}

internal sealed class VorbisCodebook
{
    private const int FastBits = 10;
    public int Dimensions, Entries;
    private byte[] _lengths = [];
    private uint[] _codes = [];
    private short[] _fast = [];
    private int[] _long = [];
    /// <summary>Entries times dimensions, or empty for a scalar-only book.</summary>
    public float[] Vectors = [];

    public static VorbisCodebook Read(ref VorbisBits bits)
    {
        if (bits.Read(24) != 0x564342) throw new InvalidDataException("Invalid Vorbis codebook.");
        var book = new VorbisCodebook { Dimensions = (int)bits.Read(16), Entries = (int)bits.Read(24) };
        if (book.Entries == 0 || book.Entries > 1 << 20) throw new InvalidDataException("Invalid Vorbis codebook size.");
        var lengths = book._lengths = new byte[book.Entries];
        if (!bits.Flag())
        {
            bool sparse = bits.Flag();
            for (int i = 0; i < book.Entries; i++)
                if (!sparse || bits.Flag()) lengths[i] = (byte)(bits.Read(5) + 1);
        }
        else
        {
            int length = (int)bits.Read(5) + 1;
            for (int entry = 0; entry < book.Entries; length++)
            {
                int count = (int)bits.Read(ILog(book.Entries - entry));
                if (length > 32 || entry + count > book.Entries) throw new InvalidDataException("Invalid Vorbis codebook lengths.");
                lengths.AsSpan(entry, count).Fill((byte)length);
                entry += count;
            }
        }
        int lookup = (int)bits.Read(4);
        if (lookup is 1 or 2)
        {
            float min = Unpack(bits.Read(32)), delta = Unpack(bits.Read(32));
            int valueBits = (int)bits.Read(4) + 1;
            bool sequence = bits.Flag();
            if (book.Dimensions == 0) throw new InvalidDataException("Invalid Vorbis codebook dimensions.");
            long count = lookup == 1 ? Lookup1(book.Entries, book.Dimensions) : (long)book.Entries * book.Dimensions;
            if (count * valueBits > bits.Remaining) throw new InvalidDataException("Truncated Vorbis codebook.");
            var multiplicands = new uint[count];
            for (int i = 0; i < count; i++) multiplicands[i] = bits.Read(valueBits);
            book.Vectors = new float[(long)book.Entries * book.Dimensions];
            for (int entry = 0; entry < book.Entries; entry++)
            {
                float last = 0;
                long divisor = 1;
                for (int d = 0; d < book.Dimensions; d++)
                {
                    long offset = lookup == 1 ? entry / divisor % count : (long)entry * book.Dimensions + d;
                    float value = multiplicands[offset] * delta + min + last;
                    if (sequence) last = value;
                    book.Vectors[(long)entry * book.Dimensions + d] = value;
                    if (lookup == 1) divisor *= count;
                }
            }
        }
        else if (lookup != 0) throw new InvalidDataException("Unsupported Vorbis codebook lookup.");
        if (bits.Ended) throw new InvalidDataException("Truncated Vorbis codebook.");
        book.BuildCodes();
        return book;
    }

    private static long Lookup1(int entries, int dimensions)
    {
        long r = (long)Math.Floor(Math.Pow(entries, 1.0 / dimensions));
        while (Math.Pow(r + 1, dimensions) <= entries) r++;
        while (r > 0 && Math.Pow(r, dimensions) > entries) r--;
        return r;
    }

    // Assign codewords in entry order, each the lowest free one of its length (Vorbis I, 3.2.1).
    private void BuildCodes()
    {
        _codes = new uint[Entries];
        var available = new uint[33];
        bool first = true;
        for (int i = 0; i < Entries; i++)
        {
            int length = _lengths[i];
            if (length == 0) continue;
            uint code;
            if (first)
            {
                first = false;
                code = 0;
                for (int k = 1; k <= length; k++) available[k] = 1u << (32 - k);
            }
            else
            {
                int z = length;
                while (z > 0 && available[z] == 0) z--;
                if (z == 0) throw new InvalidDataException("Overspecified Vorbis codebook.");
                code = available[z];
                available[z] = 0;
                for (int y = length; y > z; y--) available[y] = code + (1u << (32 - y));
            }
            // Stored most significant bit first. The packet carries them in reverse.
            _codes[i] = ReverseBits(code) & (length == 32 ? uint.MaxValue : (1u << length) - 1);
        }

        _fast = new short[1 << FastBits];
        _fast.AsSpan().Fill(-1);
        var slow = new List<int>();
        for (int i = 0; i < Entries; i++)
        {
            int length = _lengths[i];
            if (length == 0) continue;
            if (length > FastBits)
            {
                slow.Add(i);
                continue;
            }
            for (uint k = _codes[i]; k < 1 << FastBits; k += 1u << length) _fast[k] = (short)i;
        }
        _long = [.. slow.OrderBy(i => _lengths[i])];
    }

    private static uint ReverseBits(uint v)
    {
        v = ((v >> 1) & 0x55555555) | ((v & 0x55555555) << 1);
        v = ((v >> 2) & 0x33333333) | ((v & 0x33333333) << 2);
        v = ((v >> 4) & 0x0F0F0F0F) | ((v & 0x0F0F0F0F) << 4);
        v = ((v >> 8) & 0x00FF00FF) | ((v & 0x00FF00FF) << 8);
        return (v >> 16) | (v << 16);
    }

    /// <summary>Decode one entry, or -1 at the end of the packet.</summary>
    public int Decode(ref VorbisBits bits)
    {
        int entry = _fast[bits.Peek(FastBits)];
        if (entry >= 0)
        {
            int length = _lengths[entry];
            if (bits.Remaining < length) return -1;
            bits.Skip(length);
            return entry;
        }
        foreach (int candidate in _long)
        {
            int length = _lengths[candidate];
            if (bits.Peek(length) == _codes[candidate])
            {
                if (bits.Remaining < length) return -1;
                bits.Skip(length);
                return candidate;
            }
        }
        return -1;
    }

    private static float Unpack(uint x)
    {
        double mantissa = x & 0x1FFFFF;
        int exponent = (int)((x & 0x7FE00000) >> 21);
        double value = Math.ScaleB(mantissa, exponent - 788);
        return (float)((x & 0x80000000) != 0 ? -value : value);
    }

    public static int ILog(int x) => x <= 0 ? 0 : 32 - BitOperations.LeadingZeroCount((uint)x);
}

/// <summary>
/// A Vorbis I decoder for in-memory Ogg files: floor 1, residues 0 to 2, any channel coupling and
/// both block sizes. Decodes one packet at a time into planar buffers without allocating, so a
/// voice can stream it on the audio thread.
/// </summary>
internal sealed class VorbisDecoder
{
    private sealed class Floor
    {
        public int Multiplier, Values;
        public int[] PartitionClass = [], ClassDimensions = [], ClassSubclasses = [], ClassMaster = [];
        public int[][] SubclassBooks = [];
        public int[] X = [], Sorted = [], Low = [], High = [];
    }

    private sealed class Residue
    {
        public int Type, Begin, End, PartitionSize, Classifications, Classbook;
        public int[][] Books = [];
    }

    private sealed class Mapping
    {
        public int[] Magnitude = [], Angle = [], Mux = [], SubmapFloor = [], SubmapResidue = [];
    }

    private readonly record struct Mode(bool Long, int Mapping);

    private static readonly float[] InverseDb = BuildInverseDb();
    private readonly OggPackets _ogg;
    private readonly VorbisCodebook[] _books;
    private readonly Floor[] _floors;
    private readonly Residue[] _residues;
    private readonly Mapping[] _mappings;
    private readonly Mode[] _modes;
    private readonly int _modeBits;

    // Decode state.
    private float[][] _spectrum = [], _previous = [], _current = [];
    private float[] _floorCurve = [];
    private int[][] _finalY = [];
    private bool[][] _step2 = [];
    private bool[] _unused = [], _skip = [];
    private int[][] _classes = [];
    private float[] _interleaved = [];
    private readonly Fourier _short, _long;
    private readonly float[] _shortSlope, _longSlope;
    private int _previousSize;
    private bool _primed;

    public int Channels { get; }
    public int Rate { get; }
    public int ShortBlock { get; }
    public int LongBlock { get; }
    public IReadOnlyDictionary<string, string> Comments { get; }
    /// <summary>Planar output of the last packet. Each channel holds at least LongBlock / 2 samples.</summary>
    public float[][] Output { get; private set; } = [];

    /// <summary>A second decoder over the same file that shares the parsed setup, such as one per playing voice.</summary>
    public VorbisDecoder(VorbisDecoder setup, byte[] data)
    {
        _ogg = new OggPackets(data);
        _books = setup._books;
        _floors = setup._floors;
        _residues = setup._residues;
        _mappings = setup._mappings;
        _modes = setup._modes;
        _modeBits = setup._modeBits;
        Channels = setup.Channels;
        Rate = setup.Rate;
        ShortBlock = setup.ShortBlock;
        LongBlock = setup.LongBlock;
        Comments = setup.Comments;
        // Transform scratch is per decoder, so voices can decode on different threads.
        _short = new Fourier(ShortBlock);
        _long = new Fourier(LongBlock);
        _shortSlope = setup._shortSlope;
        _longSlope = setup._longSlope;
        Allocate();
        Restart();
    }

    /// <summary>Read only the identification and comment headers, without parsing the codebooks.</summary>
    public static (int Channels, int Rate, IReadOnlyDictionary<string, string> Comments) ReadInfo(byte[] data)
    {
        var ogg = new OggPackets(data);
        var (channels, rate, _, _) = ReadIdentification(ogg);
        if (!ogg.Next(out var comments)) throw new InvalidDataException("Missing Vorbis comment header.");
        return (channels, rate, ReadComments(comments));
    }

    private static (int Channels, int Rate, int Short, int Long) ReadIdentification(OggPackets ogg)
    {
        if (!ogg.Next(out var identification)) throw new InvalidDataException("Missing Vorbis identification header.");
        var bits = Header(identification, 1);
        if (bits.Read(32) != 0) throw new InvalidDataException("Unsupported Vorbis version.");
        int channels = (int)bits.Read(8);
        int rate = (int)Math.Min(bits.Read(32), int.MaxValue);
        bits.Skip(96);
        int sizes = (int)bits.Read(8);
        int small = 1 << (sizes & 15), large = 1 << (sizes >> 4);
        if (channels == 0 || rate == 0 || small < 64 || large > 8192 || small > large || !bits.Flag())
            throw new InvalidDataException("Invalid Vorbis identification header.");
        return (channels, rate, small, large);
    }

    public VorbisDecoder(byte[] data)
    {
        _ogg = new OggPackets(data);
        (Channels, Rate, ShortBlock, LongBlock) = ReadIdentification(_ogg);
        if (!_ogg.Next(out var commentPacket)) throw new InvalidDataException("Missing Vorbis comment header.");
        Comments = ReadComments(commentPacket);
        VorbisBits bits;

        if (!_ogg.Next(out var setup)) throw new InvalidDataException("Missing Vorbis setup header.");
        bits = Header(setup, 5);
        _books = new VorbisCodebook[bits.Read(8) + 1];
        for (int i = 0; i < _books.Length; i++) _books[i] = VorbisCodebook.Read(ref bits);
        int transforms = (int)bits.Read(6) + 1;
        for (int i = 0; i < transforms; i++)
            if (bits.Read(16) != 0) throw new InvalidDataException("Invalid Vorbis time transform.");
        _floors = new Floor[bits.Read(6) + 1];
        for (int i = 0; i < _floors.Length; i++) _floors[i] = ReadFloor(ref bits);
        _residues = new Residue[bits.Read(6) + 1];
        for (int i = 0; i < _residues.Length; i++) _residues[i] = ReadResidue(ref bits);
        _mappings = new Mapping[bits.Read(6) + 1];
        for (int i = 0; i < _mappings.Length; i++) _mappings[i] = ReadMapping(ref bits);
        _modes = new Mode[bits.Read(6) + 1];
        for (int i = 0; i < _modes.Length; i++)
        {
            bool blockflag = bits.Flag();
            if (bits.Read(16) != 0 || bits.Read(16) != 0) throw new InvalidDataException("Invalid Vorbis mode.");
            int mapping = (int)bits.Read(8);
            if (mapping >= _mappings.Length) throw new InvalidDataException("Invalid Vorbis mode mapping.");
            _modes[i] = new(blockflag, mapping);
        }
        if (!bits.Flag() || bits.Ended) throw new InvalidDataException("Invalid Vorbis setup header.");
        _modeBits = VorbisCodebook.ILog(_modes.Length - 1);

        _short = new Fourier(ShortBlock);
        _long = new Fourier(LongBlock);
        _shortSlope = Slope(ShortBlock / 2);
        _longSlope = Slope(LongBlock / 2);
        Allocate();
    }

    private void Allocate()
    {
        int half = LongBlock / 2;
        _spectrum = Planar(half);
        _previous = Planar(LongBlock);
        _current = Planar(LongBlock);
        Output = Planar(half);
        _floorCurve = new float[half];
        _finalY = new int[Channels][];
        _step2 = new bool[Channels][];
        for (int c = 0; c < Channels; c++)
        {
            _finalY[c] = new int[65];
            _step2[c] = new bool[65];
        }
        _unused = new bool[Channels];
        _skip = new bool[Channels];
        int maxPartitions = _residues.Max(r => r.PartitionSize == 0 ? 0 : half * Channels / r.PartitionSize + 8);
        _classes = new int[Channels][];
        for (int c = 0; c < Channels; c++) _classes[c] = new int[maxPartitions + 8];
        _interleaved = new float[half * Channels];
    }

    private float[][] Planar(int length)
    {
        var buffers = new float[Channels][];
        for (int c = 0; c < Channels; c++) buffers[c] = new float[length];
        return buffers;
    }

    private static VorbisBits Header(ReadOnlySpan<byte> packet, int type)
    {
        if (packet.Length < 7 || packet[0] != type || !packet[1..7].SequenceEqual("vorbis"u8))
            throw new InvalidDataException("Invalid Vorbis header.");
        var bits = new VorbisBits(packet);
        bits.Skip(56);
        return bits;
    }

    private static Dictionary<string, string> ReadComments(ReadOnlySpan<byte> packet)
    {
        var comments = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        if (packet.Length < 7 || packet[0] != 3 || !packet[1..7].SequenceEqual("vorbis"u8))
            throw new InvalidDataException("Invalid Vorbis comment header.");
        try
        {
            int at = 7;
            int vendor = checked((int)BinaryPrimitives.ReadUInt32LittleEndian(packet[at..]));
            at += 4 + vendor;
            int count = checked((int)BinaryPrimitives.ReadUInt32LittleEndian(packet[at..]));
            at += 4;
            for (int i = 0; i < count && at + 4 <= packet.Length; i++)
            {
                int length = checked((int)BinaryPrimitives.ReadUInt32LittleEndian(packet[at..]));
                string text = System.Text.Encoding.UTF8.GetString(packet.Slice(at + 4, length));
                at += 4 + length;
                int equals = text.IndexOf('=');
                if (equals > 0) comments.TryAdd(text[..equals], text[(equals + 1)..]);
            }
        }
        catch (Exception e) when (e is ArgumentOutOfRangeException or OverflowException)
        {
            // Comments are optional metadata. Keep what was read.
        }
        return comments;
    }

    private Floor ReadFloor(ref VorbisBits bits)
    {
        int type = (int)bits.Read(16);
        if (type == 0) throw new InvalidDataException("Vorbis floor 0 is not supported. Re-encode with a current libvorbis.");
        if (type != 1) throw new InvalidDataException("Invalid Vorbis floor type.");
        var floor = new Floor();
        int partitions = (int)bits.Read(5), maxClass = -1;
        floor.PartitionClass = new int[partitions];
        for (int i = 0; i < partitions; i++) maxClass = Math.Max(maxClass, floor.PartitionClass[i] = (int)bits.Read(4));
        int classes = maxClass + 1;
        floor.ClassDimensions = new int[classes];
        floor.ClassSubclasses = new int[classes];
        floor.ClassMaster = new int[classes];
        floor.SubclassBooks = new int[classes][];
        for (int c = 0; c < classes; c++)
        {
            floor.ClassDimensions[c] = (int)bits.Read(3) + 1;
            floor.ClassSubclasses[c] = (int)bits.Read(2);
            if (floor.ClassSubclasses[c] != 0) floor.ClassMaster[c] = Book((int)bits.Read(8));
            floor.SubclassBooks[c] = new int[1 << floor.ClassSubclasses[c]];
            for (int s = 0; s < floor.SubclassBooks[c].Length; s++)
            {
                int book = (int)bits.Read(8) - 1;
                floor.SubclassBooks[c][s] = book < 0 ? -1 : Book(book);
            }
        }
        floor.Multiplier = (int)bits.Read(2) + 1;
        int rangeBits = (int)bits.Read(4);
        var x = new List<int> { 0, 1 << rangeBits };
        foreach (int c in floor.PartitionClass)
            for (int d = 0; d < floor.ClassDimensions[c]; d++) x.Add((int)bits.Read(rangeBits));
        if (x.Count > 65 || x.Distinct().Count() != x.Count) throw new InvalidDataException("Invalid Vorbis floor.");
        floor.X = [.. x];
        floor.Values = x.Count;
        floor.Sorted = [.. Enumerable.Range(0, x.Count).OrderBy(i => x[i])];
        floor.Low = new int[x.Count];
        floor.High = new int[x.Count];
        for (int i = 2; i < x.Count; i++)
        {
            int low = 0, high = 1;
            for (int j = 0; j < i; j++)
            {
                if (x[j] < x[i] && x[j] > x[low]) low = j;
                if (x[j] > x[i] && x[j] < x[high]) high = j;
            }
            floor.Low[i] = low;
            floor.High[i] = high;
        }
        return floor;
    }

    private Residue ReadResidue(ref VorbisBits bits)
    {
        var residue = new Residue { Type = (int)bits.Read(16) };
        if (residue.Type > 2) throw new InvalidDataException("Invalid Vorbis residue type.");
        residue.Begin = (int)bits.Read(24);
        residue.End = (int)bits.Read(24);
        residue.PartitionSize = (int)bits.Read(24) + 1;
        residue.Classifications = (int)bits.Read(6) + 1;
        residue.Classbook = Book((int)bits.Read(8));
        var cascade = new int[residue.Classifications];
        for (int i = 0; i < cascade.Length; i++)
        {
            int low = (int)bits.Read(3);
            cascade[i] = bits.Flag() ? low | (int)bits.Read(5) << 3 : low;
        }
        residue.Books = new int[residue.Classifications][];
        for (int i = 0; i < cascade.Length; i++)
        {
            residue.Books[i] = new int[8];
            for (int pass = 0; pass < 8; pass++)
                residue.Books[i][pass] = (cascade[i] & 1 << pass) != 0 ? Book((int)bits.Read(8)) : -1;
        }
        if (_books[residue.Classbook].Dimensions == 0) throw new InvalidDataException("Invalid Vorbis residue classbook.");
        return residue;
    }

    private Mapping ReadMapping(ref VorbisBits bits)
    {
        if (bits.Read(16) != 0) throw new InvalidDataException("Invalid Vorbis mapping type.");
        var mapping = new Mapping();
        int submaps = bits.Flag() ? (int)bits.Read(4) + 1 : 1;
        if (bits.Flag())
        {
            int steps = (int)bits.Read(8) + 1, width = VorbisCodebook.ILog(Channels - 1);
            mapping.Magnitude = new int[steps];
            mapping.Angle = new int[steps];
            for (int i = 0; i < steps; i++)
            {
                mapping.Magnitude[i] = (int)bits.Read(width);
                mapping.Angle[i] = (int)bits.Read(width);
                if (mapping.Magnitude[i] == mapping.Angle[i] || mapping.Magnitude[i] >= Channels || mapping.Angle[i] >= Channels)
                    throw new InvalidDataException("Invalid Vorbis channel coupling.");
            }
        }
        if (bits.Read(2) != 0) throw new InvalidDataException("Invalid Vorbis mapping.");
        mapping.Mux = new int[Channels];
        if (submaps > 1)
            for (int c = 0; c < Channels; c++)
                if ((mapping.Mux[c] = (int)bits.Read(4)) >= submaps) throw new InvalidDataException("Invalid Vorbis mapping mux.");
        mapping.SubmapFloor = new int[submaps];
        mapping.SubmapResidue = new int[submaps];
        for (int i = 0; i < submaps; i++)
        {
            bits.Skip(8);
            mapping.SubmapFloor[i] = (int)bits.Read(8);
            mapping.SubmapResidue[i] = (int)bits.Read(8);
            if (mapping.SubmapFloor[i] >= _floors.Length || mapping.SubmapResidue[i] >= _residues.Length)
                throw new InvalidDataException("Invalid Vorbis submap.");
        }
        return mapping;
    }

    private int Book(int index) => index < _books.Length ? index : throw new InvalidDataException("Invalid Vorbis codebook index.");

    /// <summary>Restart at the first audio packet. The next packet primes the overlap and returns no samples.</summary>
    public void Restart()
    {
        // Header packets are not audio, so decoding skips the three of them.
        _ogg.Seek(0);
        for (int i = 0; i < 3; i++) _ogg.Next(out _);
        _primed = false;
    }

    /// <summary>Continue from a page, such as one from <see cref="Scan"/>. The first packet primes the overlap.</summary>
    public void Resume(int page)
    {
        _ogg.Seek(page);
        _primed = false;
    }

    /// <summary>
    /// Walk every audio packet once, reading only its mode, to find the stream length and a seek point
    /// per page: the page and the sample at the center of the first packet that starts on it.
    /// </summary>
    public (long Samples, List<(int Page, long Sample)> Seeks) Scan()
    {
        var seeks = new List<(int, long)>();
        Restart();
        long position = 0;
        int previous = 0, lastPage = -1;
        while (true)
        {
            int page = _ogg.NextPacketPage();
            if (!_ogg.Next(out var packet)) break;
            var bits = new VorbisBits(packet);
            if (packet.Length == 0 || bits.Flag()) continue;
            int mode = (int)bits.Read(_modeBits);
            if (mode >= _modes.Length) continue;
            int size = _modes[mode].Long ? LongBlock : ShortBlock;
            if (previous != 0) position += previous / 4 + size / 4;
            previous = size;
            if (page >= 0 && page != lastPage)
            {
                seeks.Add((page, position));
                lastPage = page;
            }
        }
        Restart();
        return (position, seeks);
    }

    /// <summary>Decode the next audio packet into <see cref="Output"/>. Returns -1 at the end of the stream.</summary>
    public int Next()
    {
        while (_ogg.Next(out var packet))
        {
            int count = Decode(packet);
            if (count >= 0) return count;
        }
        return -1;
    }

    // Returns the samples produced, or -1 for a packet that carries no audio.
    private int Decode(ReadOnlySpan<byte> packet)
    {
        var bits = new VorbisBits(packet);
        if (packet.Length == 0 || bits.Flag()) return -1;
        int modeIndex = (int)bits.Read(_modeBits);
        if (modeIndex >= _modes.Length) return -1;
        var mode = _modes[modeIndex];
        int n = mode.Long ? LongBlock : ShortBlock, half = n / 2;
        bool previousLong = false, nextLong = false;
        if (mode.Long)
        {
            previousLong = bits.Flag();
            nextLong = bits.Flag();
        }
        if (bits.Ended) return -1;
        var mapping = _mappings[mode.Mapping];

        for (int c = 0; c < Channels; c++)
        {
            _spectrum[c].AsSpan(0, half).Clear();
            var floor = _floors[mapping.SubmapFloor[mapping.Mux[c]]];
            _unused[c] = !DecodeFloor(ref bits, floor, c, half);
        }
        Span<bool> noResidue = stackalloc bool[Channels];
        for (int c = 0; c < Channels; c++) noResidue[c] = _unused[c];
        for (int i = 0; i < mapping.Magnitude.Length; i++)
            if (!noResidue[mapping.Magnitude[i]] || !noResidue[mapping.Angle[i]])
                noResidue[mapping.Magnitude[i]] = noResidue[mapping.Angle[i]] = false;

        Span<int> members = stackalloc int[Channels];
        for (int submap = 0; submap < mapping.SubmapResidue.Length; submap++)
        {
            int count = 0;
            for (int c = 0; c < Channels; c++)
                if (mapping.Mux[c] == submap)
                {
                    members[count] = c;
                    _skip[count] = noResidue[c];
                    count++;
                }
            DecodeResidue(ref bits, _residues[mapping.SubmapResidue[submap]], members[..count], half);
        }

        for (int i = mapping.Magnitude.Length - 1; i >= 0; i--)
        {
            var magnitude = _spectrum[mapping.Magnitude[i]];
            var angle = _spectrum[mapping.Angle[i]];
            for (int j = 0; j < half; j++)
            {
                float m = magnitude[j], a = angle[j];
                if (m > 0)
                {
                    if (a > 0) angle[j] = m - a;
                    else { angle[j] = m; magnitude[j] = m + a; }
                }
                else
                {
                    if (a > 0) angle[j] = m + a;
                    else { angle[j] = m; magnitude[j] = m - a; }
                }
            }
        }

        var fourier = mode.Long ? _long : _short;
        for (int c = 0; c < Channels; c++)
        {
            var spectrum = _spectrum[c];
            var time = _current[c];
            if (_unused[c])
            {
                time.AsSpan(0, n).Clear();
                continue;
            }
            var floor = _floors[mapping.SubmapFloor[mapping.Mux[c]]];
            RenderFloor(floor, c, half);
            for (int j = 0; j < half; j++) spectrum[j] *= _floorCurve[j];
            fourier.Inverse(spectrum, time);
            Window(time, n, mode.Long, previousLong, nextLong);
        }

        int produced = 0;
        if (_primed)
        {
            int p = _previousSize, start = n / 4 - p / 4, shift = 3 * p / 4 - n / 4;
            produced = p / 4 + n / 4;
            for (int c = 0; c < Channels; c++)
            {
                var output = Output[c];
                var current = _current[c];
                var previous = _previous[c];
                for (int t = start, k = 0; k < produced; t++, k++)
                {
                    int back = t + shift;
                    output[k] = (t >= 0 ? current[t] : 0) + (back < p ? previous[back] : 0);
                }
            }
        }
        for (int c = 0; c < Channels; c++)
            (_previous[c], _current[c]) = (_current[c], _previous[c]);
        _previousSize = n;
        _primed = true;
        return produced;
    }

    private void Window(float[] time, int n, bool isLong, bool previousLong, bool nextLong)
    {
        int quarter = n / 4, shortQuarter = ShortBlock / 4;
        int leftStart, leftEnd, rightStart, rightEnd;
        float[] leftSlope, rightSlope;
        if (isLong && !previousLong)
        {
            leftStart = quarter - shortQuarter;
            leftEnd = quarter + shortQuarter;
            leftSlope = _shortSlope;
        }
        else
        {
            leftStart = 0;
            leftEnd = n / 2;
            leftSlope = isLong ? _longSlope : _shortSlope;
        }
        if (isLong && !nextLong)
        {
            rightStart = 3 * quarter - shortQuarter;
            rightEnd = 3 * quarter + shortQuarter;
            rightSlope = _shortSlope;
        }
        else
        {
            rightStart = n / 2;
            rightEnd = n;
            rightSlope = isLong ? _longSlope : _shortSlope;
        }
        time.AsSpan(0, leftStart).Clear();
        for (int i = leftStart; i < leftEnd; i++) time[i] *= leftSlope[i - leftStart];
        int width = rightEnd - rightStart;
        for (int i = rightStart; i < rightEnd; i++) time[i] *= rightSlope[width - 1 - (i - rightStart)];
        time.AsSpan(rightEnd, n - rightEnd).Clear();
    }

    private static float[] Slope(int n)
    {
        var slope = new float[n];
        for (int i = 0; i < n; i++)
        {
            double s = Math.Sin((i + .5) / n * Math.PI / 2);
            slope[i] = (float)Math.Sin(Math.PI / 2 * s * s);
        }
        return slope;
    }

    private static readonly int[] Ranges = [256, 128, 86, 64];

    // Decode the floor's Y values for channel c into _finalY via step 2. Returns false when the floor is unused.
    private bool DecodeFloor(ref VorbisBits bits, Floor floor, int channel, int half)
    {
        if (!bits.Flag()) return false;
        int range = Ranges[floor.Multiplier - 1], width = VorbisCodebook.ILog(range - 1);
        Span<int> y = stackalloc int[65];
        y[0] = (int)bits.Read(width);
        y[1] = (int)bits.Read(width);
        int offset = 2;
        for (int i = 0; i < floor.PartitionClass.Length; i++)
        {
            int cls = floor.PartitionClass[i], dims = floor.ClassDimensions[cls];
            int cbits = floor.ClassSubclasses[cls], csub = (1 << cbits) - 1, cval = 0;
            if (cbits > 0)
            {
                cval = _books[floor.ClassMaster[cls]].Decode(ref bits);
                if (cval < 0) return false;
            }
            for (int j = 0; j < dims; j++)
            {
                int book = floor.SubclassBooks[cls][cval & csub];
                cval >>= cbits;
                if (book >= 0)
                {
                    int value = _books[book].Decode(ref bits);
                    if (value < 0) return false;
                    y[offset++] = value;
                }
                else y[offset++] = 0;
            }
        }
        if (bits.Ended) return false;

        // Step 2: amplitude value synthesis.
        var final = _finalY[channel];
        var step2 = _step2[channel];
        step2[0] = step2[1] = true;
        final[0] = y[0];
        final[1] = y[1];
        for (int i = 2; i < floor.Values; i++)
        {
            int low = floor.Low[i], high = floor.High[i];
            int predicted = RenderPoint(floor.X[low], final[low], floor.X[high], final[high], floor.X[i]);
            int value = y[i], highRoom = range - predicted, lowRoom = predicted;
            int room = (highRoom < lowRoom ? highRoom : lowRoom) * 2;
            if (value != 0)
            {
                step2[low] = step2[high] = step2[i] = true;
                if (value >= room)
                    final[i] = highRoom > lowRoom ? value - lowRoom + predicted : predicted - value + highRoom - 1;
                else
                    final[i] = (value & 1) != 0 ? predicted - (value + 1) / 2 : predicted + value / 2;
            }
            else
            {
                step2[i] = false;
                final[i] = predicted;
            }
        }
        return true;
    }

    private static int RenderPoint(int x0, int y0, int x1, int y1, int x)
    {
        int dy = y1 - y0, adx = x1 - x0, ady = Math.Abs(dy);
        int off = ady * (x - x0) / adx;
        return dy < 0 ? y0 - off : y0 + off;
    }

    private void RenderFloor(Floor floor, int channel, int half)
    {
        var final = _finalY[channel];
        var step2 = _step2[channel];
        int lx = 0, ly = final[0] * floor.Multiplier, hx = 0, hy = ly;
        for (int j = 1; j < floor.Values; j++)
        {
            int i = floor.Sorted[j];
            if (!step2[i]) continue;
            hy = final[i] * floor.Multiplier;
            hx = floor.X[i];
            RenderLine(lx, ly, hx, hy, half);
            lx = hx;
            ly = hy;
        }
        if (hx < half)
        {
            float value = InverseDb[Math.Clamp(hy, 0, 255)];
            for (int x = hx; x < half; x++) _floorCurve[x] = value;
        }
    }

    private void RenderLine(int x0, int y0, int x1, int y1, int limit)
    {
        int dy = y1 - y0, adx = x1 - x0, ady = Math.Abs(dy);
        if (adx <= 0) return;
        int @base = dy / adx, sy = dy < 0 ? @base - 1 : @base + 1;
        ady -= Math.Abs(@base) * adx;
        int x = x0, y = y0, err = 0;
        int end = Math.Min(x1, limit);
        if (x < end) _floorCurve[x] = InverseDb[Math.Clamp(y, 0, 255)];
        for (x = x0 + 1; x < end; x++)
        {
            err += ady;
            if (err >= adx)
            {
                err -= adx;
                y += sy;
            }
            else y += @base;
            _floorCurve[x] = InverseDb[Math.Clamp(y, 0, 255)];
        }
    }

    private void DecodeResidue(ref VorbisBits bits, Residue residue, scoped ReadOnlySpan<int> members, int half)
    {
        int channels = members.Length;
        if (channels == 0) return;
        bool all = true;
        for (int i = 0; i < channels; i++) all &= _skip[i];
        if (residue.Type == 2)
        {
            if (all) return;
            int size = half * channels;
            var vector = _interleaved.AsSpan(0, size);
            vector.Clear();
            DecodePartitions(ref bits, residue, size, 1, [false], vector, null);
            for (int i = 0; i < channels; i++)
            {
                var target = _spectrum[members[i]];
                for (int j = 0; j < half; j++) target[j] = vector[j * channels + i];
            }
            return;
        }
        Span<bool> skip = stackalloc bool[channels];
        for (int i = 0; i < channels; i++) skip[i] = _skip[i];
        DecodePartitions(ref bits, residue, half, channels, skip, default, members);
    }

    // Decode residue partitions. Type 2 passes one interleaved vector; types 0 and 1 use the member spectra.
    private void DecodePartitions(ref VorbisBits bits, Residue residue, int size, int vectors, scoped ReadOnlySpan<bool> skip,
        scoped Span<float> single, scoped ReadOnlySpan<int> members)
    {
        int begin = Math.Min(residue.Begin, size), end = Math.Min(residue.End, size);
        int partitions = (end - begin) / residue.PartitionSize;
        if (partitions <= 0) return;
        var classbook = _books[residue.Classbook];
        int perWord = classbook.Dimensions;
        for (int pass = 0; pass < 8; pass++)
        {
            int partition = 0;
            while (partition < partitions)
            {
                if (pass == 0)
                    for (int j = 0; j < vectors; j++)
                    {
                        if (skip[j]) continue;
                        int temp = classbook.Decode(ref bits);
                        if (temp < 0) return;
                        var classes = _classes[j];
                        for (int i = perWord - 1; i >= 0; i--)
                        {
                            if (partition + i < classes.Length) classes[partition + i] = temp % residue.Classifications;
                            temp /= residue.Classifications;
                        }
                    }
                for (int i = 0; i < perWord && partition < partitions; i++, partition++)
                    for (int j = 0; j < vectors; j++)
                    {
                        if (skip[j]) continue;
                        int book = residue.Books[_classes[j][partition]][pass];
                        if (book < 0) continue;
                        var target = members.IsEmpty ? single : _spectrum[members[j]].AsSpan(0, size);
                        int offset = begin + partition * residue.PartitionSize;
                        if (!DecodeVector(ref bits, _books[book], target.Slice(offset, residue.PartitionSize),
                            residue.Type == 0)) return;
                    }
            }
        }
    }

    private static bool DecodeVector(ref VorbisBits bits, VorbisCodebook book, scoped Span<float> target, bool interleave)
    {
        int dims = book.Dimensions, n = target.Length;
        if (book.Vectors.Length == 0 || dims == 0) return false;
        if (interleave)
        {
            int step = n / dims;
            for (int i = 0; i < step; i++)
            {
                int entry = book.Decode(ref bits);
                if (entry < 0) return false;
                int at = entry * dims;
                for (int j = 0; j < dims; j++) target[i + j * step] += book.Vectors[at + j];
            }
            return true;
        }
        for (int i = 0; i < n;)
        {
            int entry = book.Decode(ref bits);
            if (entry < 0) return false;
            int at = entry * dims;
            for (int j = 0; j < dims && i < n; j++) target[i++] += book.Vectors[at + j];
        }
        return true;
    }

    private static float[] BuildInverseDb()
    {
        // Vorbis I floor 1 table: 256 steps of 140 / 256 dB up to unity.
        var table = new float[256];
        for (int i = 0; i < 256; i++) table[i] = (float)Math.Pow(1.0649863, i - 255);
        return table;
    }

    /// <summary>Inverse MDCT of size n through a DCT-IV of n / 2 points and a complex FFT of n / 4 points.</summary>
    private sealed class Fourier
    {
        private readonly int _n;
        private readonly float[] _preCos, _preSin, _postCos, _postSin, _twiddleCos, _twiddleSin;
        private readonly int[] _reverse;
        private readonly float[] _re, _im, _u;

        public Fourier(int n)
        {
            _n = n;
            int m = n / 2, h = n / 4;
            _preCos = new float[h];
            _preSin = new float[h];
            _postCos = new float[h];
            _postSin = new float[h];
            for (int k = 0; k < h; k++)
            {
                double a = -Math.PI * (k + .25) / m, b = -Math.PI * k / m;
                _preCos[k] = (float)Math.Cos(a);
                _preSin[k] = (float)Math.Sin(a);
                _postCos[k] = (float)Math.Cos(b);
                _postSin[k] = (float)Math.Sin(b);
            }
            _twiddleCos = new float[h / 2];
            _twiddleSin = new float[h / 2];
            for (int k = 0; k < h / 2; k++)
            {
                double a = -2 * Math.PI * k / h;
                _twiddleCos[k] = (float)Math.Cos(a);
                _twiddleSin[k] = (float)Math.Sin(a);
            }
            int bitsCount = BitOperations.Log2((uint)h);
            _reverse = new int[h];
            for (int i = 0; i < h; i++)
            {
                int r = 0;
                for (int b = 0; b < bitsCount; b++) r |= (i >> b & 1) << (bitsCount - 1 - b);
                _reverse[i] = r;
            }
            _re = new float[h];
            _im = new float[h];
            _u = new float[m];
        }

        public void Inverse(float[] spectrum, float[] output)
        {
            int n = _n, m = n / 2, h = n / 4;
            for (int k = 0; k < h; k++)
            {
                float a = spectrum[2 * k], b = spectrum[m - 1 - 2 * k];
                float c = _preCos[k], s = _preSin[k];
                int r = _reverse[k];
                _re[r] = a * c - b * s;
                _im[r] = a * s + b * c;
            }
            for (int size = 2; size <= h; size <<= 1)
            {
                int halfSize = size >> 1, stride = h / size;
                for (int start = 0; start < h; start += size)
                    for (int j = 0; j < halfSize; j++)
                    {
                        float wr = _twiddleCos[j * stride], wi = _twiddleSin[j * stride];
                        int p = start + j, q = p + halfSize;
                        float tr = _re[q] * wr - _im[q] * wi, ti = _re[q] * wi + _im[q] * wr;
                        _re[q] = _re[p] - tr;
                        _im[q] = _im[p] - ti;
                        _re[p] += tr;
                        _im[p] += ti;
                    }
            }
            for (int j = 0; j < h; j++)
            {
                float c = _postCos[j], s = _postSin[j];
                float yr = _re[j] * c - _im[j] * s, yi = _re[j] * s + _im[j] * c;
                _u[2 * j] = yr;
                _u[m - 1 - 2 * j] = -yi;
            }
            int q4 = n / 4, q3 = 3 * n / 4;
            for (int i = 0; i < q4; i++) output[i] = _u[i + q4];
            for (int i = q4; i < q3; i++) output[i] = -_u[q3 - 1 - i];
            for (int i = q3; i < n; i++) output[i] = -_u[i - q3];
        }
    }
}
