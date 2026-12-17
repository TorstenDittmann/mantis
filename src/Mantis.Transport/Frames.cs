using System.Buffers.Binary;
using Mantis.Game;

namespace Mantis.Transport;

internal static class Frames
{
    internal const int Header = 29;
    internal const int Request = 4 + NetworkCommand.Size;
    internal static byte[] Hello(Guid build)
    {
        byte[] bytes = new byte[22];
        "MTS1"u8.CopyTo(bytes);
        bytes[4] = NetworkCommand.Version;
        bytes[5] = Game.Game.TicksPerSecond;
        build.TryWriteBytes(bytes.AsSpan(6), bigEndian: true, out _);
        return bytes;
    }

    internal static async ValueTask WriteAsync<T>(Stream stream, TransportReply<T> reply, IStateCodec<T> codec,
        byte[] buffer, CancellationToken token) where T : struct
    {
        var frame = reply.Snapshot;
        int count = codec.Write(frame.State, buffer.AsSpan(Header));
        if (count <= 0 || count > buffer.Length - Header)
            throw new InvalidDataException("State codec exceeded the snapshot budget.");
        BinaryPrimitives.WriteInt32LittleEndian(buffer, count);
        buffer[4] = reply.Receipt is { } status ? (byte)status : byte.MaxValue;
        buffer[5] = (byte)frame.Peer.Slot;
        buffer[6] = (byte)frame.Slots;
        BinaryPrimitives.WriteUInt16LittleEndian(buffer.AsSpan(7), (ushort)frame.Window);
        BinaryPrimitives.WriteInt32LittleEndian(buffer.AsSpan(9), frame.Tick);
        frame.Peer.Connection.TryWriteBytes(buffer.AsSpan(13, 16), bigEndian: true, out _);
        await stream.WriteAsync(buffer.AsMemory(0, Header + count), token);
    }

    internal static async ValueTask<TransportReply<T>> ReadAsync<T>(Stream stream, IStateCodec<T> codec,
        byte[] buffer, CancellationToken token) where T : struct
    {
        await stream.ReadExactlyAsync(buffer.AsMemory(0, Header), token);
        int count = BinaryPrimitives.ReadInt32LittleEndian(buffer);
        CommandReceipt? status = buffer[4] == byte.MaxValue ? null : (CommandReceipt)buffer[4];
        int slot = buffer[5], slots = buffer[6];
        int window = BinaryPrimitives.ReadUInt16LittleEndian(buffer.AsSpan(7));
        int tick = BinaryPrimitives.ReadInt32LittleEndian(buffer.AsSpan(9));
        var id = new Guid(buffer.AsSpan(13, 16), bigEndian: true);
        if (count < 1 || count > buffer.Length - Header || (status.HasValue && !Enum.IsDefined(status.Value)) ||
            slots is < 1 or > NetworkLimits.MaxSlots || slot >= slots || window is < 1 or > NetworkLimits.MaxWindow ||
            tick < 0 || id == Guid.Empty)
            throw new InvalidDataException("Invalid snapshot header.");
        await stream.ReadExactlyAsync(buffer.AsMemory(Header, count), token);
        if (!codec.TryRead(buffer.AsSpan(Header, count), out var state))
            throw new InvalidDataException("Invalid snapshot payload.");
        return new(status, new(new(slot, id), slots, window, tick, state));
    }
}
