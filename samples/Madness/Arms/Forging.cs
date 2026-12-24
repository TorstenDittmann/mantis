using System.IO.Compression;
using System.Numerics;
using Mantis.Rendering;

namespace MantisProject;

/// <summary>Reads the parts of a weapon that Art/arms/forge.cs has made. They have a file of their own, because the game's scenes share a budget of triangles.</summary>
internal static class Forging
{
    /// <summary>One moving part. Its corners are counted from the pivot, UV is ahead and up from the palm, and the colour is edge, open, place across and mask.</summary>
    public readonly record struct Part(string Name, string Stuff, Vector3 Pivot, Vertex[] Vertices, uint[] Indices);

    public static Part[] Read(string weapon)
    {
        using var file = typeof(Forging).Assembly.GetManifestResourceStream($"arms/{weapon}.arm") ?? throw new FileNotFoundException($"There is no weapon '{weapon}'."); using var read = new BinaryReader(new DeflateStream(file, CompressionMode.Decompress));
        Vector3 Three() => new(read.ReadSingle(), read.ReadSingle(), read.ReadSingle()); var parts = new Part[read.ReadByte()];
        for (int p = 0; p < parts.Length; p++)
        {
            string name = read.ReadString(), stuff = read.ReadString(); Vector3 pivot = Three(), low = Three(), size = Three(); int count = read.ReadInt32(); var indices = new uint[read.ReadInt32()]; var at = new Vector3[count]; var normal = new Vector3[count]; var color = new Vector4[count];
            for (int axis = 0; axis < 3; axis++) { ushort was = 0; for (int i = 0; i < count; i++) { was += read.ReadUInt16(); at[i][axis] = low[axis] + size[axis] * was / 65535; } }
            for (int i = 0; i < count; i++) { float x = read.ReadInt16() / 32767f, y = read.ReadInt16() / 32767f, z = 1 - MathF.Abs(x) - MathF.Abs(y), t = MathF.Max(-z, 0); normal[i] = Vector3.Normalize(new(x + (x >= 0 ? -t : t), y + (y >= 0 ? -t : t), z)); }
            foreach (int part in (ReadOnlySpan<int>)[0, 1, 3]) for (int i = 0; i < count; i++) color[i][part] = read.ReadByte() / 255f; int last = 0; for (int i = 0; i < indices.Length; i++) { int by = read.Read7BitEncodedInt(); last += by >> 1 ^ -(by & 1); indices[i] = (uint)last; }
            var vertices = new Vertex[count]; for (int i = 0; i < count; i++) { var place = at[i] + pivot; color[i].Z = Math.Clamp(.5f + place.X * 5, 0, 1); vertices[i] = new(at[i], normal[i], color[i], new(-place.Z, place.Y)); } parts[p] = new(name, stuff, pivot, vertices, indices);
        }
        return parts;
    }
}
