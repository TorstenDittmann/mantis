using System.Buffers.Binary;

namespace Mantis.Game;

/// <summary>
/// Optional codec for IDeltaRewindGame with a fixed-size byte table. Replaced blocks include
/// cleared slots and changes to generations. Games with variable-size records can use their own format.
/// </summary>
public static class CheckpointDelta
{
    private const int Block = 32;

    /// <summary>Return null when a full snapshot would be smaller or the size changed.</summary>
    public static byte[]? Encode(ReadOnlySpan<byte> basis, ReadOnlySpan<byte> current)
    {
        if (current.Length != basis.Length || current.IsEmpty) return null;
        int bytes = Write(basis, current, default);
        if (bytes < 0) return null;
        if (bytes == 0) return [];
        var delta = new byte[bytes];
        Write(basis, current, delta);
        return delta;
    }

    // Size the result first. Skip whole unchanged spans on both passes, even on a large table.
    private static int Write(ReadOnlySpan<byte> basis, ReadOnlySpan<byte> current, Span<byte> delta)
    {
        int bytes = 0;
        for (int at = 0; at < current.Length;)
        {
            int same = current[at..].CommonPrefixLength(basis[at..]);
            if (same == current.Length - at) break;
            at += same / Block * Block;
            int count = Math.Min(Block, current.Length - at);
            if (current.Length - bytes <= sizeof(int) + count) return -1;
            if (!delta.IsEmpty)
            {
                BinaryPrimitives.WriteInt32LittleEndian(delta[bytes..], at);
                current.Slice(at, count).CopyTo(delta[(bytes + sizeof(int))..]);
            }
            bytes += sizeof(int) + count;
            at += count;
        }
        return bytes;
    }

    /// <summary>Copy the base then replace the changed blocks, in ascending order.</summary>
    public static void Apply(ReadOnlySpan<byte> basis, ReadOnlySpan<byte> delta, Span<byte> result)
    {
        if (basis.Length != result.Length) throw new ArgumentException("Wrong checkpoint size.", nameof(result));
        basis.CopyTo(result);
        int next = 0;
        while (!delta.IsEmpty)
        {
            if (delta.Length < sizeof(int)) throw new InvalidDataException("Incomplete checkpoint offset.");
            int at = BinaryPrimitives.ReadInt32LittleEndian(delta);
            if (at < next || at >= result.Length || at % Block != 0) throw new InvalidDataException("Invalid checkpoint offset.");
            int count = Math.Min(Block, result.Length - at);
            delta = delta[sizeof(int)..];
            if (count > delta.Length) throw new InvalidDataException("Incomplete checkpoint block.");
            delta[..count].CopyTo(result[at..]);
            next = at + count;
            delta = delta[count..];
        }
    }
}
