using System.Buffers.Binary;
using System.Security.Cryptography;
using Mantis.Game;

namespace Relay;

// Two winches pull a sled along a bounded rail. A pulse adds five units of work.
// All quantities are integers. State hashing and network transfer use the same byte order.
internal readonly record struct Sled(int Position, int Speed, int WestWork, int EastWork)
{
    public const int Disconnect = 48, Rejoin = 60, Finish = 180;
    public const int StateBytes = 20;

    public static PlayerCommand Drive(int slot, int tick) => new(
        MoveY: ((tick / 5 + slot) % 3) * .5,
        Pressed: tick % (7 + slot) == 0 ? PlayerButtons.Use : 0);

    public static Sled Step(Sled state, int tick, ReadOnlySpan<PlayerCommand> commands)
    {
        static int Pull(PlayerCommand input) => (int)(2 * input.MoveY) +
            ((input.Pressed & PlayerButtons.Use) != 0 ? 5 : 0);

        int west = Pull(commands[0]), east = Pull(commands[1]);
        int speed = Math.Clamp(state.Speed + east - west, -9, 9);
        if (tick % 4 == 0) speed -= Math.Sign(speed);
        int position = Math.Clamp(state.Position + speed, -64, 64);
        if (Math.Abs(position) == 64) speed = 0;
        return new(position, speed, state.WestWork + west, state.EastWork + east);
    }

    public void Write(Span<byte> data, int tick)
    {
        BinaryPrimitives.WriteInt32LittleEndian(data, tick);
        BinaryPrimitives.WriteInt32LittleEndian(data[4..], Position);
        BinaryPrimitives.WriteInt32LittleEndian(data[8..], Speed);
        BinaryPrimitives.WriteInt32LittleEndian(data[12..], WestWork);
        BinaryPrimitives.WriteInt32LittleEndian(data[16..], EastWork);
    }

    public string Hash(int tick)
    {
        Span<byte> data = stackalloc byte[StateBytes];
        Write(data, tick);
        return Convert.ToHexStringLower(SHA256.HashData(data));
    }
}
