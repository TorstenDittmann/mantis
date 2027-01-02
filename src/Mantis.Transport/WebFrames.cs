using System.Buffers.Binary;
using System.Net.WebSockets;
using Mantis.Game;

namespace Mantis.Transport;

/// <summary>Why an authority closed a WebSocket, as its close code. Codes from 4000 belong to applications.</summary>
public enum RoomRefusal
{
    None = 0,
    /// <summary>A malformed or oversized message.</summary>
    Protocol = 4000,
    /// <summary>Another build, command version or tick rate.</summary>
    Incompatible = 4001,
    /// <summary>The game hides part of the state from its players, and this authority would send all of it.</summary>
    NoView = 4002,
    /// <summary>An unknown ticket.</summary>
    Unauthorized = 4003,
    /// <summary>The slot still has a connection. It frees up when that one closes or times out.</summary>
    Busy = 4009,
    RateLimited = 4029
}

/// <summary>
/// One binary message holds one frame. The client opens with a hello and then sends batches of 72-byte commands. The
/// authority answers with snapshots only.
/// </summary>
internal static class WebFrames
{
    internal const int Hello = 22 + Invitation.TicketSize;
    internal const int MaxBatch = 16;
    internal const int Header = 30;
    /// <summary>The margin in a snapshot when no command arrived since the one before it.</summary>
    internal const short NoMargin = short.MaxValue;

    /// <param name="view">Ask for a room that hides what this player may not know.</param>
    internal static byte[] WriteHello(Guid build, byte[] ticket, bool view)
    {
        var bytes = new byte[Hello];
        (view ? "MWV1"u8 : "MWS1"u8).CopyTo(bytes);
        bytes[4] = NetworkCommand.Version;
        bytes[5] = Game.Game.TicksPerSecond;
        build.TryWriteBytes(bytes.AsSpan(6), bigEndian: true, out _);
        ticket.CopyTo(bytes, 22);
        return bytes;
    }

    /// <summary>Seen is the command that arrived closest to its deadline since the last snapshot, and margin how many ticks early it was.</summary>
    internal static int WriteSnapshot<T>(in NetworkSnapshot<T> frame, int seen, int margin, IStateCodec<T> codec, byte[] buffer)
        where T : struct
    {
        int count = codec.Write(frame.State, buffer.AsSpan(Header));
        if (count <= 0 || count > buffer.Length - Header)
            throw new InvalidDataException("State codec exceeded the snapshot budget.");
        buffer[0] = (byte)frame.Peer.Slot;
        buffer[1] = (byte)frame.Slots;
        BinaryPrimitives.WriteUInt16LittleEndian(buffer.AsSpan(2), (ushort)frame.Window);
        BinaryPrimitives.WriteInt32LittleEndian(buffer.AsSpan(4), frame.Tick);
        frame.Peer.Connection.TryWriteBytes(buffer.AsSpan(8, 16), bigEndian: true, out _);
        BinaryPrimitives.WriteInt32LittleEndian(buffer.AsSpan(24), seen);
        BinaryPrimitives.WriteInt16LittleEndian(buffer.AsSpan(28), (short)Math.Clamp(margin, short.MinValue, NoMargin));
        return Header + count;
    }

    internal static NetworkSnapshot<T> ReadSnapshot<T>(ReadOnlySpan<byte> bytes, IStateCodec<T> codec, out int seen, out int margin)
        where T : struct
    {
        if (bytes.Length <= Header) throw new InvalidDataException("Invalid snapshot header.");
        int slot = bytes[0], slots = bytes[1], window = BinaryPrimitives.ReadUInt16LittleEndian(bytes[2..]);
        int tick = BinaryPrimitives.ReadInt32LittleEndian(bytes[4..]);
        var id = new Guid(bytes[8..24], bigEndian: true);
        seen = BinaryPrimitives.ReadInt32LittleEndian(bytes[24..]);
        margin = BinaryPrimitives.ReadInt16LittleEndian(bytes[28..]);
        if (slots is < 1 or > NetworkLimits.MaxSlots || slot >= slots || window is < 1 or > NetworkLimits.MaxWindow ||
            tick < 0 || seen < 0 || id == Guid.Empty)
            throw new InvalidDataException("Invalid snapshot header.");
        if (!codec.TryRead(bytes[Header..], out var state)) throw new InvalidDataException("Invalid snapshot payload.");
        return new(new(slot, id), slots, window, tick, state);
    }

    /// <summary>
    /// One whole binary message, or -1 for a close, a text message or one larger than the buffer minus one byte.
    /// </summary>
    internal static async ValueTask<int> ReceiveAsync(WebSocket socket, byte[] buffer, CancellationToken token)
    {
        int count = 0;
        while (count < buffer.Length)
        {
            var part = await socket.ReceiveAsync(buffer.AsMemory(count), token).ConfigureAwait(false);
            if (part.MessageType != WebSocketMessageType.Binary) return -1;
            count += part.Count;
            if (part.EndOfMessage) return count < buffer.Length ? count : -1;
        }
        return -1;
    }
}
