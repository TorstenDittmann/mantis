using System.Numerics;
using System.Runtime.Intrinsics;

namespace Mantis.Core;

public sealed partial class SoftWorld
{
    private const uint SaveMagic = 0x3157534D; // "MSW1"

    /// <summary>
    /// Save everything that changes over time: the points of each body and their velocities, materials, layers, sleep, holds, contacts and
    /// the tick. Designs are not included. The bytes are identical on every runtime. Save the rigid world beside it.
    /// </summary>
    public byte[] Save()
    {
        using var stream = new MemoryStream();
        using var writer = new BinaryWriter(stream);
        writer.Write(SaveMagic);
        writer.Write(Tick);
        writer.Write(Stats.Awake);
        writer.Write(Stats.Sleeping);
        writer.Write(Stats.Contacts);
        writer.Write(Stats.MaxPenetration);
        writer.Write(_bodies.Count);
        foreach (var b in _bodies)
        {
            writer.Write(b.Design.Hash);
            writer.Write((byte)((b.Removed ? 1 : 0) | (b.Disabled ? 2 : 0) | (b.Sleeping ? 4 : 0)));
            if (b.Removed) continue;
            foreach (float value in (ReadOnlySpan<float>)[b.Material.Density, b.Material.Firmness, b.Material.Damping, b.Material.Friction, b.Rested]) writer.Write(value);
            writer.Write(b.Layer);
            Write(writer, b.Pull);
            writer.Write(b.Ground);
            writer.Write(b.Touching.Count);
            foreach (var (id, center, turn) in b.Touching)
            {
                writer.Write(id);
                Write(writer, center);
                Write(writer, new(turn.X, turn.Y, turn.Z));
                writer.Write(turn.W);
            }
            for (int i = 0; i < b.Count; i++)
            {
                Write(writer, b.X[i].AsVector3());
                Write(writer, b.V[i].AsVector3());
                Write(writer, b.Before[i]);
            }
        }
        writer.Write(_holds.Count);
        foreach (var hold in _holds)
        {
            writer.Write(hold.Removed);
            writer.Write(hold.Body);
            writer.Write(hold.Point);
            writer.Write(hold.Rigid);
            Write(writer, hold.Anchor);
            Write(writer, hold.Next);
        }
        writer.Write(_contacts.Count);
        foreach (var c in _contacts)
        {
            writer.Write(c.Body);
            writer.Write(c.Other);
            writer.Write(c.Soft);
            Write(writer, c.Point);
            Write(writer, c.Normal);
            writer.Write(c.Impulse);
            writer.Write(c.Speed);
        }
        writer.Write(Hash(stream.GetBuffer().AsSpan(0, (int)stream.Length)));
        return stream.ToArray();
    }

    /// <summary>
    /// Return to a saved state and continue bit for bit as the original would have, once the rigid world is restored too. This world must
    /// hold bodies of the same designs in the same order. Bodies added after the save are removed. Invalid data throws
    /// <see cref="InvalidDataException"/> and changes nothing.
    /// </summary>
    public void Restore(ReadOnlySpan<byte> save)
    {
        if (save.Length < 12 || Hash(save[..^8]) != System.Buffers.Binary.BinaryPrimitives.ReadUInt64LittleEndian(save[^8..])) throw new InvalidDataException("The soft-body save is damaged.");
        using var reader = new BinaryReader(new MemoryStream(save[..^8].ToArray()));
        if (reader.ReadUInt32() != SaveMagic) throw new InvalidDataException("This is not a soft-body save.");
        long tick = reader.ReadInt64();
        var stats = new SoftStepStats(reader.ReadInt32(), reader.ReadInt32(), reader.ReadInt32(), reader.ReadSingle());
        int count = reader.ReadInt32();
        if (count < 0 || count > _bodies.Count) throw new InvalidDataException("The save belongs to a world with other soft bodies.");
        var bodies = new List<Body>(count);
        for (int id = 0; id < count; id++)
        {
            if (reader.ReadUInt64() != _bodies[id].Design.Hash) throw new InvalidDataException("The save belongs to a world with other soft bodies.");
            int state = reader.ReadByte();
            var b = new Body(_bodies[id].Design) { Removed = (state & 1) != 0, Disabled = (state & 2) != 0, Sleeping = (state & 4) != 0 };
            bodies.Add(b);
            if (b.Removed) continue;
            b.Make(new() { Density = reader.ReadSingle(), Firmness = reader.ReadSingle(), Damping = reader.ReadSingle(), Friction = reader.ReadSingle() });
            b.Rested = reader.ReadSingle();
            b.Layer = reader.ReadInt32();
            b.Pull = Vector(reader);
            b.Ground = reader.ReadUInt64();
            for (int left = reader.ReadInt32(); left > 0; left--) b.Touching.Add((reader.ReadInt32(), Vector(reader), new(Vector(reader), reader.ReadSingle())));
            for (int i = 0; i < b.Count; i++)
            {
                b.X[i] = new Vector4(Vector(reader), b.X[i].GetElement(3)).AsVector128();
                b.V[i] = new Vector4(Vector(reader), 0).AsVector128();
                b.Before[i] = Vector(reader);
            }
        }
        var holds = new List<Hold>();
        for (int left = reader.ReadInt32(); left > 0; left--)
            holds.Add(new() { Removed = reader.ReadBoolean(), Body = reader.ReadInt32(), Point = reader.ReadInt32(), Rigid = reader.ReadInt32(), Anchor = Vector(reader), Next = Vector(reader) });
        var contacts = new List<SoftContact>();
        for (int left = reader.ReadInt32(); left > 0; left--)
            contacts.Add(new(reader.ReadInt32(), reader.ReadInt32(), reader.ReadBoolean(), Vector(reader), Vector(reader), reader.ReadSingle(), reader.ReadSingle()));

        (Tick, Stats) = (tick, stats);
        Replace(_bodies, bodies);
        Replace(_holds, holds);
        Replace(_contacts, contacts);

        static void Replace<T>(List<T> old, List<T> now)
        {
            old.Clear();
            old.AddRange(now);
        }
    }

    private static void Write(BinaryWriter writer, Vector3 v)
    {
        writer.Write(v.X);
        writer.Write(v.Y);
        writer.Write(v.Z);
    }

    private static Vector3 Vector(BinaryReader reader) => new(reader.ReadSingle(), reader.ReadSingle(), reader.ReadSingle());

    private static ulong Hash(ReadOnlySpan<byte> data)
    {
        ulong hash = 14695981039346656037;
        foreach (byte b in data) hash = (hash ^ b) * 1099511628211;
        return hash;
    }
}
