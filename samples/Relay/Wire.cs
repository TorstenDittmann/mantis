using System.Buffers.Binary;
using System.Net.Sockets;
using Mantis.Game;

namespace Relay;

internal static class Wire
{
    public const int TimeoutMs = 45_000;
    public const int Slots = 2, Window = 32;
    private const int FrameBytes = 4 + 1 + 16 + Sled.StateBytes;

    public static NetworkStream Configure(TcpClient socket)
    {
        socket.NoDelay = true;
        socket.SendTimeout = socket.ReceiveTimeout = TimeoutMs;
        return socket.GetStream();
    }

    public static void Send(Stream stream, NetworkSnapshot<Sled> frame)
    {
        Span<byte> bytes = stackalloc byte[FrameBytes];
        "RLY1"u8.CopyTo(bytes);
        bytes[4] = (byte)frame.Peer.Slot;
        frame.Peer.Connection.TryWriteBytes(bytes[5..21], bigEndian: true, out _);
        frame.State.Write(bytes[21..], frame.Tick);
        stream.Write(bytes);
    }

    public static NetworkSnapshot<Sled> Receive(Stream stream, int slot)
    {
        Span<byte> bytes = stackalloc byte[FrameBytes];
        stream.ReadExactly(bytes);
        if (!bytes[..4].SequenceEqual("RLY1"u8) || bytes[4] != slot)
            throw new InvalidDataException("Unexpected snapshot protocol or slot.");
        var peer = new NetworkPeer(slot, new Guid(bytes[5..21], bigEndian: true));
        var state = new Sled(BinaryPrimitives.ReadInt32LittleEndian(bytes[25..]),
            BinaryPrimitives.ReadInt32LittleEndian(bytes[29..]), BinaryPrimitives.ReadInt32LittleEndian(bytes[33..]),
            BinaryPrimitives.ReadInt32LittleEndian(bytes[37..]));
        int tick = BinaryPrimitives.ReadInt32LittleEndian(bytes[21..]);
        return new(peer, Slots, Window, tick, state);
    }

    public static NetworkCommand? ReadCommand(Stream stream)
    {
        Span<byte> packet = stackalloc byte[NetworkCommand.Size];
        int count = stream.ReadAtLeast(packet, packet.Length, throwOnEndOfStream: false);
        if (count == 0) return null;
        if (!NetworkCommand.TryRead(packet[..count], out var command))
            throw new InvalidDataException("Invalid or incomplete input packet.");
        return command;
    }
}
