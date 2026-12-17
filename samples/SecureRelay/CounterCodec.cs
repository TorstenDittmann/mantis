using System.Buffers.Binary;
using Mantis.Transport;

internal sealed class CounterCodec : IStateCodec<int>
{
    public int Write(int state, Span<byte> target)
    {
        BinaryPrimitives.WriteInt32LittleEndian(target, state);
        return sizeof(int);
    }

    public bool TryRead(ReadOnlySpan<byte> payload, out int state)
    {
        state = 0;
        return payload.Length == sizeof(int) && BinaryPrimitives.TryReadInt32LittleEndian(payload, out state);
    }
}
