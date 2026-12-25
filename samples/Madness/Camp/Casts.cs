using System.IO.Compression;
using System.Numerics;
using Mantis.Rendering;

namespace MantisProject;

/// <summary>
/// Sculptures that are made once, on the machine of whoever models them, and only read by the game. To cut one out of a field of distances takes up to ten
/// seconds, and a browser has one thread. Whoever changes a shape runs Art/camp/cast.cs again, or the game goes on showing the old one.
/// </summary>
internal static class Casts
{
    /// <summary>Where new casts are written. Only Art/camp/cast.cs and Art/deep/laid.cs set it. Then every shape is made anew.</summary>
    public static string? Folder { get; set; }
    public static List<string> Made { get; } = [];

    /// <summary>A shape by its name, white and without a look. It is made here and now when nobody has cast it yet.</summary>
    /// <param name="where">The group and the folder in which it is kept, as the "carry" of a recipe says it, such as "c10/laid". Without it the shape belongs to the camp, see Home.</param>
    public static Mesh Of(string name, Func<Mesh> shape, string? where = null)
    {
        if (Folder != null) { var made = shape(); Directory.CreateDirectory(Folder); using (var file = File.Create(System.IO.Path.Combine(Folder, name + ".cast"))) Write(file, made); Made.Add($"{name}: {made.Indices.Length / 3} triangles, {new FileInfo(System.IO.Path.Combine(Folder, name + ".cast")).Length / 1024} KB"); return made; }
        string home = Home(name), group = where?[..where.IndexOf('/')] ?? home; using var kept = Stock.Open(group, $"{(where != null ? where[(where.IndexOf('/') + 1)..] : home == "c03" ? "casts" : home)}/{name}.cast"); if (kept != null) return Read(kept); lock (Stock.Delayed) Stock.Delayed.Add($"the cast {name}, which no recipe carries"); return shape();
    }

    // Which chapters load a cast. Art/recipes/camp.json puts the files there, so a new kind of shape needs a line in both, unless all of the camp needs it.
    private static string Home(string name) => name == "treasure-slab" ? "casts-cave" : name == "mitten-cuff" ? "casts-graves" : name.Split('-')[0] switch
    {
        "bone" or "drill" or "drip" or "ice" => "casts-cave", "coat" or "cuff" or "far" or "snow" => "casts-graves", "letters" => "casts-letters", _ => "c03",
    };

    // Places in 16 bits of the box around them, each as the step from the one before it, and the other numbers alike.
    private static void Write(Stream to, Mesh mesh)
    {
        using var file = new BinaryWriter(new DeflateStream(to, CompressionLevel.SmallestSize)); var v = mesh.Vertices; file.Write(v.Length); file.Write(mesh.Indices.Length);
        foreach (var number in (Func<Vertex, float>[])[p => p.Position.X, p => p.Position.Y, p => p.Position.Z, p => p.UV.X, p => p.UV.Y])
        {
            float low = v.Min(number), size = MathF.Max(1e-9f, v.Max(number) - low); file.Write(low); file.Write(size); var all = v.Select(p => (ushort)MathF.Round((number(p) - low) / size * 65535)).ToArray(); Planes(all.Select((n, i) => (ushort)(n - (i > 0 ? all[i - 1] : 0))).ToArray());
        }
        var folded = v.Select(p => { var n = p.Normal / (MathF.Abs(p.Normal.X) + MathF.Abs(p.Normal.Y) + MathF.Abs(p.Normal.Z)); return n.Z >= 0 ? new Vector2(n.X, n.Y) : new((1 - MathF.Abs(n.Y)) * (n.X >= 0 ? 1 : -1), (1 - MathF.Abs(n.X)) * (n.Y >= 0 ? 1 : -1)); }).ToArray();
        for (int axis = 0; axis < 2; axis++) { byte was = 0; foreach (var n in folded) { byte now = (byte)MathF.Round((n[axis] * .5f + .5f) * 254); file.Write((byte)(now - was)); was = now; } }
        int last = 0; foreach (uint index in mesh.Indices) { int step = (int)index - last; last = (int)index; file.Write7BitEncodedInt(step << 1 ^ step >> 31); }
        // The high bytes hardly change, so they are kept beside each other.
        void Planes(ushort[] steps) { foreach (ushort s in steps) file.Write((byte)(s >> 8)); foreach (ushort s in steps) file.Write((byte)s); }
    }
    private static Mesh Read(Stream from)
    {
        using var all = new MemoryStream(); using (var open = new DeflateStream(from, CompressionMode.Decompress)) open.CopyTo(all); all.Position = 0; using var file = new BinaryReader(all); int count = file.ReadInt32(); var indices = new uint[file.ReadInt32()]; var numbers = new float[5][];
        for (int k = 0; k < 5; k++) { float low = file.ReadSingle(), size = file.ReadSingle(); var high = file.ReadBytes(count); var rest = file.ReadBytes(count); var line = numbers[k] = new float[count]; ushort was = 0; for (int i = 0; i < count; i++) { was += (ushort)(high[i] << 8 | rest[i]); line[i] = low + size * was / 65535; } }
        var (xs, ys) = (file.ReadBytes(count), file.ReadBytes(count)); byte a = 0, b = 0; var vertices = new Vertex[count];
        for (int i = 0; i < count; i++) { a += xs[i]; b += ys[i]; float x = a / 127f - 1, y = b / 127f - 1, z = 1 - MathF.Abs(x) - MathF.Abs(y), t = MathF.Max(-z, 0); vertices[i] = new(new(numbers[0][i], numbers[1][i], numbers[2][i]), Vector3.Normalize(new(x + (x >= 0 ? -t : t), y + (y >= 0 ? -t : t), z)), Vector4.One, new(numbers[3][i], numbers[4][i])); }
        int last = 0; for (int i = 0; i < indices.Length; i++) { int step = file.Read7BitEncodedInt(); last += step >> 1 ^ -(step & 1); indices[i] = (uint)last; } return new(vertices, indices);
    }
}
