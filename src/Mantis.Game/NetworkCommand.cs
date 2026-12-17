using static System.Buffers.Binary.BinaryPrimitives;

namespace Mantis.Game;

/// <summary>A server-assigned slot and connection generation. The transport authenticates the sender.</summary>
public readonly record struct NetworkPeer(int Slot, Guid Connection)
{
    internal bool Valid(int slots) => (uint)Slot < slots && Connection != Guid.Empty;
}

/// <summary>One absolute simulation tick. Version 1 uses exactly 72 bytes, with no native struct layout.</summary>
public readonly record struct NetworkCommand(NetworkPeer Peer, int Tick, PlayerCommand Input)
{
    public const int Size = 72;
    public const byte Version = 1;

    // Version 1 fixes the button mask independently of future local controls. Comparisons
    // reject NaN and infinities without throwing on malformed datagrams.
    internal static bool Valid(PlayerCommand input) =>
        input.Text.Value == 0 && // No text channel in the fixed-size v1 packet.
        (uint)(input.Held | input.Pressed | input.Released) <= 0xfff &&
        Math.Abs(input.MoveX) <= 1 && Math.Abs(input.MoveY) <= 1 && Math.Abs(input.Lean) <= 1 &&
        Math.Abs(input.LookX) <= Math.Tau && Math.Abs(input.LookY) <= Math.Tau;

    public void Write(Span<byte> packet)
    {
        if (packet.Length != Size) throw new ArgumentException($"Expected {Size} bytes.", nameof(packet));
        if (!Peer.Valid(NetworkLimits.MaxSlots) || Tick < 1 || !Valid(Input))
            throw new InvalidDataException("Invalid network command.");
        "MNC"u8.CopyTo(packet);
        packet[3] = Version;
        packet[4] = (byte)Peer.Slot;
        packet[5] = Input.AbsoluteLook ? (byte)1 : (byte)0;
        WriteUInt16LittleEndian(packet[6..], (ushort)Input.Held);
        WriteUInt16LittleEndian(packet[8..], (ushort)Input.Pressed);
        WriteUInt16LittleEndian(packet[10..], (ushort)Input.Released);
        WriteInt32LittleEndian(packet[12..], Tick);
        Peer.Connection.TryWriteBytes(packet[16..32], bigEndian: true, out _);
        WriteDoubleLittleEndian(packet[32..], Input.MoveX);
        WriteDoubleLittleEndian(packet[40..], Input.MoveY);
        WriteDoubleLittleEndian(packet[48..], Input.LookX);
        WriteDoubleLittleEndian(packet[56..], Input.LookY);
        WriteDoubleLittleEndian(packet[64..], Input.Lean);
    }

    public static bool TryRead(ReadOnlySpan<byte> packet, out NetworkCommand command)
    {
        command = default;
        if (packet.Length != Size || !packet[..3].SequenceEqual("MNC"u8) || packet[3] != Version || packet[5] > 1)
            return false;
        var peer = new NetworkPeer(packet[4], new Guid(packet[16..32], bigEndian: true));
        int tick = ReadInt32LittleEndian(packet[12..]);
        if (!peer.Valid(NetworkLimits.MaxSlots) || tick < 1) return false;
        var input = new PlayerCommand(
            ReadDoubleLittleEndian(packet[32..]), ReadDoubleLittleEndian(packet[40..]),
            ReadDoubleLittleEndian(packet[48..]), ReadDoubleLittleEndian(packet[56..]),
            ReadDoubleLittleEndian(packet[64..]), (PlayerButtons)ReadUInt16LittleEndian(packet[6..]),
            (PlayerButtons)ReadUInt16LittleEndian(packet[8..]), (PlayerButtons)ReadUInt16LittleEndian(packet[10..]),
            packet[5] == 1);
        if (!Valid(input)) return false;
        command = new(peer, tick, input);
        return true;
    }
}
