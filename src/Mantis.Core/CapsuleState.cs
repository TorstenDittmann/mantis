using System.Buffers.Binary;
using System.Numerics;

namespace Mantis.Core;

public sealed partial class CharacterCapsule
{
    private const uint Magic = 0x3150434D; // "MCP1"
    // Four words, a one-byte grounded flag, then 13 vectors, a hand flag, three more
    // vectors, a quaternion and three scalars. The two flags have different widths.
    private const int HeaderBytes = 17, ValueCount = 56, SaveBytes = HeaderBytes + ValueCount * sizeof(float);

    /// <summary>
    /// Everything that the next tick depends on. Restore it together with a save of the world from the same tick, because it
    /// refers to the bodies there.
    /// </summary>
    public byte[] Save()
    {
        var save = new byte[SaveBytes];
        BinaryPrimitives.WriteUInt32LittleEndian(save, Magic);
        BinaryPrimitives.WriteInt32LittleEndian(save.AsSpan(4), (int)Mode);
        save[8] = Grounded ? (byte)1 : (byte)0;
        BinaryPrimitives.WriteInt32LittleEndian(save.AsSpan(9), _ground);
        BinaryPrimitives.WriteInt32LittleEndian(save.AsSpan(13), _stuck);
        Span<float> values = stackalloc float[ValueCount];
        WriteValues(values);
        for (int i = 0; i < values.Length; i++)
            BinaryPrimitives.WriteSingleLittleEndian(save.AsSpan(HeaderBytes + i * sizeof(float)), values[i]);
        return save;
    }

    /// <summary>Continue from a save. Damaged data throws and changes nothing.</summary>
    public void Restore(ReadOnlySpan<byte> save)
    {
        if (save.Length != SaveBytes || BinaryPrimitives.ReadUInt32LittleEndian(save) != Magic)
            throw new InvalidDataException("This is not a save of a character.");
        var mode = (TraversalMode)BinaryPrimitives.ReadInt32LittleEndian(save[4..]);
        bool grounded = save[8] != 0;
        int ground = BinaryPrimitives.ReadInt32LittleEndian(save[9..]), stuck = BinaryPrimitives.ReadInt32LittleEndian(save[13..]);
        Span<float> v = stackalloc float[ValueCount];
        for (int i = 0; i < v.Length; i++)
        {
            v[i] = BinaryPrimitives.ReadSingleLittleEndian(save[(HeaderBytes + i * sizeof(float))..]);
            // Only the place of the last load may be infinite, which means that there was none.
            if (!(float.IsFinite(v[i]) || i < 3 && float.IsPositiveInfinity(v[i])))
                throw new InvalidDataException("The save of the character is damaged.");
        }
        if (mode is not (TraversalMode.Walking or TraversalMode.Hanging or TraversalMode.Mantling)
            || ground < -1 || ground < 0 && (grounded || mode != TraversalMode.Walking)
            || stuck < 0 || save[8] > 1 || v[39] is not (0 or 1))
            throw new InvalidDataException("The save of the character is damaged.");

        _loaded = new(v);
        Feet = new(v[3..]);
        Velocity = new(v[6..]);
        _anchor = new(v[9..]);
        _anchorAt = new(v[12..]);
        _carrier = new(v[15..]);
        GroundNormal = new(v[18..]);
        WallNormal = new(v[21..]);
        _hang = new(v[24..]);
        _ledge = new(ground, new(v[27..]), new(v[30..]), new(v[33..]), new(v[36..]));
        Hands = new(v[39] != 0, new(v[40..]), new(v[43..]), new(v[46..]));
        _turned = new(v[49], v[50], v[51], v[52]);
        (_held, Turned, Squeezed) = (v[53], v[54], v[55]);
        (Mode, Grounded, _ground, _stuck) = (mode, grounded, ground, stuck);
    }

    /// <summary>FNV-1a over the state, omitting the magic and expanding Grounded to four bytes.</summary>
    public ulong Digest()
    {
        ulong hash = 14695981039346656037;
        void Mix(uint bits)
        {
            const ulong prime = 1099511628211;
            hash = (hash ^ (byte)bits) * prime;
            hash = (hash ^ (byte)(bits >> 8)) * prime;
            hash = (hash ^ (byte)(bits >> 16)) * prime;
            hash = (hash ^ (bits >> 24)) * prime;
        }
        Mix((uint)Mode);
        Mix(Grounded ? 1u : 0);
        Mix((uint)_ground);
        Mix((uint)_stuck);
        Span<float> values = stackalloc float[ValueCount];
        WriteValues(values);
        foreach (float value in values) Mix(BitConverter.SingleToUInt32Bits(value));
        return hash;
    }

    private void WriteValues(Span<float> v)
    {
        _loaded.CopyTo(v);
        Feet.CopyTo(v[3..]);
        Velocity.CopyTo(v[6..]);
        _anchor.CopyTo(v[9..]);
        _anchorAt.CopyTo(v[12..]);
        _carrier.CopyTo(v[15..]);
        GroundNormal.CopyTo(v[18..]);
        WallNormal.CopyTo(v[21..]);
        _hang.CopyTo(v[24..]);
        _ledge.Edge.CopyTo(v[27..]);
        _ledge.Stand.CopyTo(v[30..]);
        _ledge.Wall.CopyTo(v[33..]);
        _ledge.Up.CopyTo(v[36..]);
        v[39] = Hands.Holding ? 1 : 0;
        Hands.Left.CopyTo(v[40..]);
        Hands.Right.CopyTo(v[43..]);
        Hands.Normal.CopyTo(v[46..]);
        (v[49], v[50], v[51], v[52]) = (_turned.X, _turned.Y, _turned.Z, _turned.W);
        (v[53], v[54], v[55]) = (_held, Turned, Squeezed);
    }
}
