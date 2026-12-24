using System.Numerics;

namespace Mantis.Core;

/// <summary>A save with a mark for its kind at the start and a checksum at the end.</summary>
internal static class SaveData
{
    public static byte[] Write(uint magic, Action<BinaryWriter> body)
    {
        using var stream = new MemoryStream();
        using var writer = new BinaryWriter(stream);
        writer.Write(magic);
        body(writer);
        writer.Write(Fnv.Of(stream.GetBuffer().AsSpan(0, (int)stream.Length)));
        return stream.ToArray();
    }

    /// <summary>Check a save and read it. Anything wrong with it throws <see cref="InvalidDataException"/>.</summary>
    public static T Read<T>(ReadOnlySpan<byte> save, uint magic, string name, Func<BinaryReader, T> body)
    {
        if (save.Length < 12 || BitConverter.ToUInt32(save) != magic) throw new InvalidDataException($"This is not a {name} save.");
        if (Fnv.Of(save[..^8]) != BitConverter.ToUInt64(save[^8..])) throw new InvalidDataException($"The {name} save is damaged.");
        using var stream = new MemoryStream(save[4..^8].ToArray());
        using var reader = new BinaryReader(stream);
        try
        {
            var result = body(reader);
            return stream.Position == stream.Length ? result : throw new InvalidDataException($"The {name} save is damaged.");
        }
        catch (Exception e) when (e is EndOfStreamException or ArgumentException)
        {
            throw new InvalidDataException($"The {name} save is damaged.", e);
        }
    }

    public static void Write(this BinaryWriter writer, Vector2 v)
    {
        writer.Write(v.X);
        writer.Write(v.Y);
    }

    public static void Write(this BinaryWriter writer, Vector3 v)
    {
        writer.Write(v.X);
        writer.Write(v.Y);
        writer.Write(v.Z);
    }

    public static Vector2 ReadVector2(this BinaryReader reader) => new(reader.ReadSingle(), reader.ReadSingle());
    public static Vector3 ReadVector3(this BinaryReader reader) => new(reader.ReadSingle(), reader.ReadSingle(), reader.ReadSingle());

    /// <summary>A place in a list of this length, or a smaller number down to a limit.</summary>
    public static int ReadIndex(this BinaryReader reader, int count, int least = 0)
    {
        int value = reader.ReadInt32();
        return value >= least && value < count ? value : throw new ArgumentException("A number is out of range.");
    }

    /// <summary>The length of a list whose items take at least this many bytes each.</summary>
    public static int ReadCount(this BinaryReader reader, int size) =>
        reader.ReadIndex((int)((reader.BaseStream.Length - reader.BaseStream.Position - 4) / size) + 1);
}
