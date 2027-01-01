using System.Numerics;
using System.Runtime.InteropServices;

namespace Mantis.Core;

public sealed partial class World2D
{
    private const uint SaveMagic = 0x3142574D; // "MWB1"

    /// <summary>
    /// Save everything that changes over time: poses, velocities, sleep, layers, removed and disabled bodies, who is inside
    /// each trigger, gravity, the tick and contact impulses. Shapes and tiles are not included. The bytes are identical on every
    /// runtime.
    /// </summary>
    public byte[] Save()
    {
        using var stream = new MemoryStream();
        using var writer = new BinaryWriter(stream);
        writer.Write(SaveMagic);
        writer.Write(_bodies.Count);
        writer.Write(Signature(_bodies.Count));
        Transfer(new(writer, null), CollectionsMarshal.AsSpan(_bodies));
        writer.Write(Hash(stream.GetBuffer().AsSpan(0, (int)stream.Length)));
        return stream.ToArray();
    }

    /// <summary>
    /// Return to a saved state and continue bit for bit. The world must have the same settings and hold the same bodies in the
    /// same order, such as a level built again from its data. Bodies added after the save are removed. Invalid data throws and
    /// leaves the world unchanged.
    /// </summary>
    public void Restore(ReadOnlySpan<byte> save)
    {
        if (save.Length < 24 || Hash(save[..^8]) != BitConverter.ToUInt64(save[^8..])) throw new InvalidDataException("The 2D physics save is damaged.");
        using var reader = new BinaryReader(new MemoryStream(save[..^8].ToArray()));
        if (reader.ReadUInt32() != SaveMagic) throw new InvalidDataException("This is not a supported 2D physics save.");
        int count = reader.ReadInt32();
        if (count < 0 || count > _bodies.Count || reader.ReadUInt64() != Signature(count))
            throw new InvalidDataException("The save belongs to a world with other bodies or settings.");
        if (count < _bodies.Count)
        {
            int parts = _bodies[count].First;
            _bodies.RemoveRange(count, _bodies.Count - count);
            _parts.RemoveRange(parts, _parts.Count - parts);
            _order.RemoveAll(i => i >= parts);
            _grounds.RemoveAll(id => id >= count);
        }
        Transfer(new(null, reader), CollectionsMarshal.AsSpan(_bodies));
        _triggerEvents.Clear();
        _groundRevisions.Clear();
        // A trigger removed since this save is live again. Rebuild the list in pair order.
        _triggers.Clear();
        for (int i = 0; i < _bodies.Count; i++)
        {
            if (_bodies[i] is { Trigger: true, Removed: false }) _triggers.Add(i);
            PoseParts(i);
        }
    }

    private static ulong Hash(ReadOnlySpan<byte> data)
    {
        ulong hash = 14695981039346656037;
        foreach (byte b in data) hash = (hash ^ b) * 1099511628211;
        return hash;
    }

    private ulong Signature(int count)
    {
        using var stream = new MemoryStream();
        using var writer = new BinaryWriter(stream);
        foreach (float setting in (ReadOnlySpan<float>)[PixelsPerMeter, Substeps, LinearDamping, AngularDamping, SleepSeconds]) writer.Write(setting);
        for (int i = 0; i < count; i++)
        {
            var b = _bodies[i];
            writer.Write((int)b.Motion);
            writer.Write(b.Friction);
            writer.Write(b.Restitution);
            writer.Write(b.InverseInertia);
            writer.Write(b.Trigger);
            writer.Write(b.Tiles != null);
            writer.Write(b.Count);
            for (int p = b.First; p < b.First + b.Count; p++)
            {
                var shape = _parts[p].Shape;
                writer.Write((int)shape.Kind);
                writer.Write(shape.Radius);
                writer.Write(shape.Density);
                foreach (var v in shape.Points) { writer.Write(v.X); writer.Write(v.Y); }
            }
        }
        return Hash(stream.GetBuffer().AsSpan(0, (int)stream.Length));
    }

    // One field list for both directions, so a save and its restore cannot disagree.
    private readonly struct Codec(BinaryWriter? writer, BinaryReader? reader)
    {
        public bool Reading => reader != null;
        public void Value(ref float v) { if (reader != null) v = reader.ReadSingle(); else writer!.Write(v); }
        public void Value(ref int v) { if (reader != null) v = reader.ReadInt32(); else writer!.Write(v); }
        public void Value(ref long v) { if (reader != null) v = reader.ReadInt64(); else writer!.Write(v); }
        public void Value(ref ulong v) { if (reader != null) v = reader.ReadUInt64(); else writer!.Write(v); }
        public void Value(ref bool v) { if (reader != null) v = reader.ReadBoolean(); else writer!.Write(v); }
        public void Value(ref Vector2 v) { Value(ref v.X); Value(ref v.Y); }
        public void Value(ref uint v) { if (reader != null) v = reader.ReadUInt32(); else writer!.Write(v); }

        public int Size<T>(List<T> list)
        {
            int count = list.Count;
            Value(ref count);
            if (reader != null) CollectionsMarshal.SetCount(list, count);
            return count;
        }
    }

    private void Transfer(Codec codec, Span<Body> bodies)
    {
        long tick = Tick;
        codec.Value(ref tick);
        Tick = tick;
        var gravity = Gravity;
        codec.Value(ref gravity);
        Gravity = gravity;
        foreach (ref uint mask in _meets.AsSpan()) codec.Value(ref mask);
        foreach (ref var b in bodies)
        {
            codec.Value(ref b.Center);
            float cos = b.Rotation.Cos, sin = b.Rotation.Sin;
            codec.Value(ref cos);
            codec.Value(ref sin);
            b.Rotation = new(cos, sin);
            codec.Value(ref b.Velocity);
            codec.Value(ref b.AngularVelocity);
            codec.Value(ref b.SleepTime);
            codec.Value(ref b.Sleeping);
            codec.Value(ref b.Removed);
            codec.Value(ref b.Disabled);
            codec.Value(ref b.Aimed);
            codec.Value(ref b.Target);
            codec.Value(ref b.Layer);
            codec.Value(ref b.Ground);
        }
        codec.Size(_inside);
        foreach (ref ulong pair in CollectionsMarshal.AsSpan(_inside)) codec.Value(ref pair);
        codec.Size(_contacts);
        foreach (ref var c in CollectionsMarshal.AsSpan(_contacts))
        {
            var (a, b, edge) = c.Pair;
            codec.Value(ref a);
            codec.Value(ref b);
            codec.Value(ref edge);
            c.Pair = new(a, b, edge);
            codec.Value(ref c.A);
            codec.Value(ref c.B);
            codec.Value(ref c.First);
            codec.Value(ref c.Count);
            codec.Value(ref c.Normal);
            codec.Value(ref c.Friction);
            codec.Value(ref c.Restitution);
        }
        codec.Size(_knots);
        foreach (ref var k in CollectionsMarshal.AsSpan(_knots))
        {
            codec.Value(ref k.At);
            codec.Value(ref k.Separation);
            codec.Value(ref k.Normal);
            codec.Value(ref k.Tangent);
            codec.Value(ref k.Most);
            codec.Value(ref k.Id);
        }
    }
}
