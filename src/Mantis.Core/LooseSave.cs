using System.Buffers.Binary;

namespace Mantis.Core;

// Ruts as bytes, for far blocks and for saves.
public sealed partial class LooseGround
{
    // MLG1, cell size, material count and block count. Then for each block X, Z, a hash of its untouched state, a length and the data.
    private const int SaveHeader = 16, BlockHeader = 16;

    // Five rows of whole numbers that are zero where nothing happened. A zero is followed by how many more follow it.
    private byte[] Write(Block b)
    {
        var bytes = new List<byte>(256);
        int zeros = 0;
        for (int i = 0; i < Area; i++) Put(b.Amount[i] - b.Start[i]);
        for (int i = 0; i < Area; i++) Put(b.Packed[i]);
        for (int i = 0; i < Area; i++) Put(b.Pressed[i]);
        for (int i = 0; i < Area; i++) Put(b.Loosened[i]);
        for (int i = 0; i < Size; i++) Put((int)b.Active[i]);
        Flush();
        return [.. bytes];

        void Put(int value)
        {
            if (value == 0)
            {
                zeros++;
                return;
            }
            Flush();
            Number((uint)(value << 1 ^ value >> 31));
        }

        void Flush()
        {
            if (zeros == 0) return;
            bytes.Add(0);
            Number((uint)(zeros - 1));
            zeros = 0;
        }

        void Number(uint value)
        {
            for (; value >= 0x80; value >>= 7) bytes.Add((byte)(value | 0x80));
            bytes.Add((byte)value);
        }
    }

    private Block Unpack(int x, int z, ReadOnlySpan<byte> data)
    {
        var b = Create(x, z);
        int at = 0, zeros = 0;
        for (int i = 0; i < Area; i++) b.Amount[i] = Fit(b.Start[i] + Next(data));
        for (int i = 0; i < Area; i++) b.Packed[i] = Fit(Next(data));
        for (int i = 0; i < Area; i++) b.Pressed[i] = Fit(Next(data));
        for (int i = 0; i < Area; i++) b.Loosened[i] = Next(data) is var v and >= 0 and <= 255 ? (byte)v : throw Damaged();
        for (int i = 0; i < Size; i++) b.Active[i] = (uint)Next(data);
        if (at != data.Length || zeros != 0) throw Damaged();
        for (int i = 0; i < Area; i++)
            if (b.Packed[i] > b.Amount[i]) throw Damaged();
        return b;

        int Next(ReadOnlySpan<byte> data)
        {
            if (zeros > 0)
            {
                zeros--;
                return 0;
            }
            uint value = Number(data);
            if (value == 0)
            {
                uint more = Number(data);
                if (more > 5 * Area) throw Damaged();
                zeros = (int)more;
                return 0;
            }
            return (int)(value >> 1) ^ -(int)(value & 1);
        }

        uint Number(ReadOnlySpan<byte> data)
        {
            uint value = 0;
            for (int shift = 0; shift < 35; shift += 7)
            {
                if (at >= data.Length) throw Damaged();
                byte next = data[at++];
                value |= (uint)(next & 0x7F) << shift;
                if (next < 0x80) return value;
            }
            throw Damaged();
        }
    }

    private static ushort Fit(int value) => value is >= 0 and <= ushort.MaxValue ? (ushort)value : throw Damaged();
    private static InvalidDataException Damaged() => new("The loose ground in this save is damaged.");

    // The depth and the materials that a block starts from.
    private ulong Origin(int x, int z)
    {
        var hash = new Fnv();
        for (int i = 0; i < Area; i += 33)
        {
            int sx = x * Size + (i & 31), sz = z * Size + (i >> 5);
            hash.Add(Begin(sx, sz));
            hash.Add((ulong)KindOf(sx, sz));
        }
        return hash.Value;
    }

    /// <summary>
    /// Every rut and pile, near or packed away, in a fixed order. Material that is still sliding goes on after a restore. Edits of the terrain below
    /// belong to its own save.
    /// </summary>
    public byte[] Capture()
    {
        var blocks = new List<(int X, int Z, byte[] Data)>();
        foreach (var b in _blocks.Values)
            if (!b.Untouched) blocks.Add((b.X, b.Z, Write(b)));
        foreach (var (key, data) in _packed) blocks.Add((key.X, key.Z, data));
        blocks.Sort(static (a, b) => a.Z != b.Z ? a.Z.CompareTo(b.Z) : a.X.CompareTo(b.X));
        var result = new byte[SaveHeader + blocks.Sum(b => BlockHeader + 4 + b.Data.Length)];
        "MLG1"u8.CopyTo(result);
        BinaryPrimitives.WriteSingleLittleEndian(result.AsSpan(4), CellSize);
        BinaryPrimitives.WriteInt32LittleEndian(result.AsSpan(8), _materials.Length);
        BinaryPrimitives.WriteInt32LittleEndian(result.AsSpan(12), blocks.Count);
        var to = result.AsSpan(SaveHeader);
        foreach (var (x, z, data) in blocks)
        {
            BinaryPrimitives.WriteInt32LittleEndian(to, x);
            BinaryPrimitives.WriteInt32LittleEndian(to[4..], z);
            BinaryPrimitives.WriteUInt64LittleEndian(to[8..], Origin(x, z));
            BinaryPrimitives.WriteInt32LittleEndian(to[16..], data.Length);
            data.CopyTo(to[(BlockHeader + 4)..]);
            to = to[(BlockHeader + 4 + data.Length)..];
        }
        return result;
    }

    /// <summary>
    /// Replace all ruts and piles. A save from other settings or another depth function throws <see cref="InvalidDataException"/> and
    /// changes nothing. Restore the edits of the terrain below as well, in any order.
    /// </summary>
    public void Restore(ReadOnlySpan<byte> data)
    {
        if (data.Length < SaveHeader || !data.StartsWith("MLG1"u8)) throw new InvalidDataException("Expected an MLG1 save of loose ground.");
        if (BinaryPrimitives.ReadSingleLittleEndian(data[4..]) != CellSize || BinaryPrimitives.ReadInt32LittleEndian(data[8..]) != _materials.Length)
            throw new InvalidDataException("The save has another cell size or other materials.");
        int count = BinaryPrimitives.ReadInt32LittleEndian(data[12..]);
        var next = new Dictionary<(int X, int Z), byte[]>();
        var moving = new List<Block>();
        long addedUnits = 0;
        data = data[SaveHeader..];
        for (; count > 0; count--)
        {
            if (data.Length < BlockHeader + 4) throw Damaged();
            int x = BinaryPrimitives.ReadInt32LittleEndian(data), z = BinaryPrimitives.ReadInt32LittleEndian(data[4..]), length = BinaryPrimitives.ReadInt32LittleEndian(data[16..]);
            if (length < 0 || length > data.Length - BlockHeader - 4 || Math.Max(Math.Abs((long)x), Math.Abs((long)z)) > _limit / Size + 1) throw Damaged();
            if (BinaryPrimitives.ReadUInt64LittleEndian(data[8..]) != Origin(x, z)) throw new InvalidDataException($"The loose ground differs in the square ({x}, {z}).");
            var bytes = data.Slice(BlockHeader + 4, length).ToArray();
            if (!next.TryAdd((x, z), bytes)) throw Damaged();
            // Reading every block here finds damage before anything changes.
            var block = Unpack(x, z, bytes);
            for (int i = 0; i < Area; i++) addedUnits += block.Amount[i] - block.Start[i];
            if (block.Active.AsSpan().ContainsAnyExcept(0u)) moving.Add(block);
            data = data[(BlockHeader + 4 + length)..];
        }
        if (count != 0 || !data.IsEmpty) throw Damaged();
        var touched = _blocks.Keys.Concat(_packed.Keys).Concat(next.Keys).ToHashSet();
        _blocks.Clear();
        _awake.Clear();
        _stale.Clear();
        _presses.Clear();
        _pending.Clear();
        _last = null;
        _packed = next;
        _addedUnits = addedUnits;
        foreach (var block in moving)
        {
            _packed.Remove((block.X, block.Z));
            _blocks.Add((block.X, block.Z), block);
            block.Awake = true;
            _awake.Add(block);
        }
        foreach (var (x, z) in touched.OrderBy(k => (k.Z, k.X)))
        {
            Surface.Refresh(x, z);
            Stirred?.Invoke(x * Size, z * Size, x * Size + Size - 1, z * Size + Size - 1);
            Changed?.Invoke(new(x, z));
        }
    }
}
