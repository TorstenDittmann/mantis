using System.Numerics;

namespace Mantis.Core;

public sealed partial class CharacterCapsule
{
    private const uint Magic = 0x3150434D; // "MCP1"

    /// <summary>
    /// Everything that the next tick depends on. Restore it together with a save of the world from the same tick, because it
    /// refers to the bodies there.
    /// </summary>
    public byte[] Save()
    {
        using var stream = new MemoryStream();
        using (var writer = new BinaryWriter(stream))
        {
            writer.Write(Magic);
            writer.Write((int)Mode);
            writer.Write(Grounded);
            writer.Write(_ground);
            writer.Write(_stuck);
            foreach (float value in Values()) writer.Write(value);
        }
        return stream.ToArray();
    }

    /// <summary>Continue from a save. Damaged data throws and changes nothing.</summary>
    public void Restore(ReadOnlySpan<byte> save)
    {
        using var reader = new BinaryReader(new MemoryStream(save.ToArray()));
        try
        {
            if (reader.ReadUInt32() != Magic) throw new InvalidDataException("This is not a save of a character.");
            var mode = (TraversalMode)reader.ReadInt32();
            bool grounded = reader.ReadBoolean();
            int ground = reader.ReadInt32(), stuck = reader.ReadInt32();
            var v = new float[Values().Length];
            for (int i = 0; i < v.Length; i++) v[i] = reader.ReadSingle();
            // Only the place of the last load may be infinite, which means that there was none.
            for (int i = 0; i < v.Length; i++)
                if (!(float.IsFinite(v[i]) || i < 3 && float.IsPositiveInfinity(v[i]))) throw new InvalidDataException("The save of the character is damaged.");
            if (mode is not (TraversalMode.Walking or TraversalMode.Hanging or TraversalMode.Mantling) || ground < -1 || ground < 0 && (grounded || mode != TraversalMode.Walking))
                throw new InvalidDataException("The save of the character is damaged.");
            int at = 0;
            Vector3 Next() => new(v[at++], v[at++], v[at++]);
            (_loaded, Feet, Velocity, _anchor, _anchorAt, _carrier, GroundNormal, WallNormal, _hang) = (Next(), Next(), Next(), Next(), Next(), Next(), Next(), Next(), Next());
            _ledge = new(ground, Next(), Next(), Next(), Next());
            Hands = new(v[at++] != 0, Next(), Next(), Next());
            _turned = new(v[at++], v[at++], v[at++], v[at++]);
            (_held, Turned, Squeezed) = (v[at++], v[at++], v[at++]);
            (Mode, Grounded, _ground, _stuck) = (mode, grounded, ground, stuck);
        }
        catch (EndOfStreamException e)
        {
            throw new InvalidDataException("The save of the character is damaged.", e);
        }
    }

    /// <summary>FNV-1a over everything in a save.</summary>
    public ulong Digest()
    {
        ulong hash = 14695981039346656037;
        void Mix(uint bits)
        {
            for (int i = 0; i < 4; i++) hash = (hash ^ (bits >> (8 * i) & 0xFF)) * 1099511628211;
        }
        Mix((uint)Mode);
        Mix(Grounded ? 1u : 0);
        Mix((uint)_ground);
        Mix((uint)_stuck);
        foreach (float value in Values()) Mix(BitConverter.SingleToUInt32Bits(value));
        return hash;
    }

    private float[] Values()
    {
        var values = new List<float>(64);
        foreach (var p in (ReadOnlySpan<Vector3>)[_loaded, Feet, Velocity, _anchor, _anchorAt, _carrier, GroundNormal, WallNormal, _hang, _ledge.Edge, _ledge.Stand, _ledge.Wall, _ledge.Up])
            values.AddRange([p.X, p.Y, p.Z]);
        values.Add(Hands.Holding ? 1 : 0);
        foreach (var p in (ReadOnlySpan<Vector3>)[Hands.Left, Hands.Right, Hands.Normal]) values.AddRange([p.X, p.Y, p.Z]);
        values.AddRange([_turned.X, _turned.Y, _turned.Z, _turned.W, _held, Turned, Squeezed]);
        return [.. values];
    }
}
