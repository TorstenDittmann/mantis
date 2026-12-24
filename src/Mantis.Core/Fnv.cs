namespace Mantis.Core;

/// <summary>FNV-1a with 64 bits, for digests and the checksums of saves. Every runtime gives the same result.</summary>
internal struct Fnv()
{
    public ulong Value { get; private set; } = 14695981039346656037;

    /// <summary>One step with a whole number, which also takes numbers wider than a byte.</summary>
    public void Add(ulong value) => Value = (Value ^ value) * 1099511628211;

    /// <summary>One step with all bits of a number.</summary>
    public void Add(float value) => Add(BitConverter.SingleToUInt32Bits(value));

    /// <summary>One step for each of the four bytes of a number.</summary>
    public void AddBytes(float value)
    {
        uint bits = BitConverter.SingleToUInt32Bits(value);
        for (int i = 0; i < 4; i++) Add(bits >> (8 * i) & 0xFF);
    }

    public static ulong Of(ReadOnlySpan<byte> bytes)
    {
        var hash = new Fnv();
        foreach (byte b in bytes) hash.Add(b);
        return hash.Value;
    }
}
