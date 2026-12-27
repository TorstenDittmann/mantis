using System.IO.Compression;
using System.Numerics;
using System.Text;
using Mantis.Rendering;
using static System.MathF;

namespace MantisProject.Great;

/// <summary>
/// One skinned part, made ahead by Art/great/bake.cs and kept in a small file, because a browser would sculpt for half a minute. Everything is a
/// whole number of 16 bits between the least and the most of its kind, stored kind by kind and as steps from one point to the next.
/// </summary>
internal sealed record Cast(string Name, Vertex[] Vertices, uint[] Indices, SkinWeights[] Weights, int[] Joints, MorphTarget[] Shapes)
{
    /// <param name="bind">Where each bone is in the bind pose.</param>
    /// <param name="map">Where a vertex lies on the maps, when that is not where it lies on the surface.</param>
    public SkinPart Part(Func<int, Matrix4x4> bind, ShaderMaterial? look, SurfaceMaps? maps, Func<Vertex, Vector2>? map = null)
    {
        var back = Joints.Select(j => { Matrix4x4.Invert(bind(j), out var m); m.M14 = m.M24 = m.M34 = 0; m.M44 = 1; return m; }).ToArray(); Vector2[]? uv = null;
        if (maps != null) { uv = new Vector2[Vertices.Length]; for (int i = 0; i < uv.Length; i++) uv[i] = map == null ? Vertices[i].UV : map(Vertices[i]); }
        return new(Name, new Mesh(Vertices, Indices) { Shading = look, Maps = maps, Uv1 = uv }, Joints, back, Weights, Shapes);
    }

    /// <summary>The same with fewer triangles. Flat places give theirs up first, and no point moves.</summary>
    public Cast Less(int triangles)
    {
        if (Indices.Length / 3 <= triangles) return this;
        var mesh = MeshReducer.Simplify(new Mesh(Vertices, Indices), triangles); var where = new Dictionary<Vertex, int>(); for (int i = 0; i < Vertices.Length; i++) where.TryAdd(Vertices[i], i);
        var kept = mesh.Vertices.ToArray().Select(v => where[v]).ToArray();
        return this with { Vertices = [.. kept.Select(i => Vertices[i])], Indices = [.. mesh.Indices], Weights = [.. kept.Select(i => Weights[i])], Shapes = [.. Shapes.Select(s => new MorphTarget(s.Name, [.. kept.Select(i => s.Positions[i])], s.Normals is { } n ? [.. kept.Select(i => n[i])] : null))] };
    }

    // ---------------------------------------------------------------- the file, packed with Deflate, because a browser has no Brotli

    public static void Save(string path, IEnumerable<Cast> parts)
    {
        using var file = File.Create(path); using var packed = new DeflateStream(file, CompressionLevel.SmallestSize); using var to = new BinaryWriter(packed, Encoding.UTF8); var all = parts.ToArray();
        to.Write(all.Length); foreach (var p in all) p.Write(to);
    }

    public static Cast[] Load(Stream file)
    {
        // Read at once: a small read through the packing costs as much as a large one.
        using var packed = new DeflateStream(file, CompressionMode.Decompress); using var whole = new MemoryStream(); packed.CopyTo(whole); var from = new Reader(whole.GetBuffer());
        var all = new Cast[from.Int()]; for (int i = 0; i < all.Length; i++) all[i] = Read(from); return all;
    }

    private void Write(BinaryWriter to)
    {
        int n = Vertices.Length; to.Write(Name); to.Write(n); to.Write(Indices.Length); to.Write(Joints.Length); foreach (int j in Joints) to.Write(j);
        Row(to, n, i => Vertices[i].Position.X); Row(to, n, i => Vertices[i].Position.Y); Row(to, n, i => Vertices[i].Position.Z);
        Row(to, n, i => Vertices[i].UV.X); Row(to, n, i => Vertices[i].UV.Y); Row(to, n, i => Vertices[i].Color.X); Row(to, n, i => Vertices[i].Color.Y); Row(to, n, i => Vertices[i].Color.Z); Row(to, n, i => Vertices[i].Color.W);
        Row(to, n, i => Vertices[i].Normal.X, 5); Row(to, n, i => Vertices[i].Normal.Y, 5); Row(to, n, i => Vertices[i].Normal.Z, 5);
        for (int k = 0; k < 4; k++) for (int i = 0; i < n; i++) { var w = Weights[i]; to.Write((byte)(k switch { 0 => w.A, 1 => w.B, 2 => w.C, _ => w.D })); }
        for (int k = 0; k < 3; k++) for (int i = 0; i < n; i++) { var w = Weights[i].Weights; to.Write((byte)Round(255 * Math.Clamp(k switch { 0 => w.Y, 1 => w.Z, _ => w.W }, 0, 1))); }
        int last = 0; foreach (uint i in Indices) { int step = (int)i - last; last = (int)i; uint z = (uint)(step << 1 ^ step >> 31); while (z > 127) { to.Write((byte)(z | 128)); z >>= 7; } to.Write((byte)z); }
        to.Write(Shapes.Length);
        foreach (var s in Shapes)
        {
            // Most points do not move in most shapes.
            var moved = Enumerable.Range(0, n).Where(i => s.Positions[i] != default || s.Normals is { } t && t[i].LengthSquared() > 1e-6f).ToArray(); int count = moved.Length; to.Write(s.Name); to.Write(count); to.Write(s.Normals != null); int was = 0; foreach (int i in moved) { to.Write7BitEncodedInt(i - was); was = i; }
            foreach (var row in s.Normals == null ? (Vector3[][])[s.Positions] : [s.Positions, s.Normals]) { Row(to, count, i => row[moved[i]].X, 3); Row(to, count, i => row[moved[i]].Y, 3); Row(to, count, i => row[moved[i]].Z, 3); }
        }
    }

    /// <param name="drop">How many of the 16 bits nobody would miss.</param>
    private static void Row(BinaryWriter to, int count, Func<int, float> at, int drop = 0)
    {
        float low = float.MaxValue, high = float.MinValue; for (int i = 0; i < count; i++) { low = Min(low, at(i)); high = Max(high, at(i)); } if (count == 0) low = high = 0;
        to.Write(low); to.Write(high); int most = 65535 >> drop, last = 0; var steps = new ushort[count]; for (int i = 0; i < count; i++) { int v = high > low ? (int)Round((at(i) - low) / (high - low) * most) : 0; int step = (short)(v - last); steps[i] = (ushort)(step << 1 ^ step >> 31); last = v; }
        to.Write((byte)drop); foreach (ushort s in steps) to.Write((byte)s); foreach (ushort s in steps) to.Write((byte)(s >> 8));
    }

    private sealed class Reader(byte[] data)
    {
        private int _at;
        public byte Byte() => data[_at++];
        public int Int() { int v = BitConverter.ToInt32(data, _at); _at += 4; return v; }
        public float Float() { float v = BitConverter.ToSingle(data, _at); _at += 4; return v; }
        public int Small() { int v = 0, shift = 0; byte b; do { b = data[_at++]; v |= (b & 127) << shift; shift += 7; } while (b > 127); return v; }
        public string Text() { int n = Small(); var s = Encoding.UTF8.GetString(data, _at, n); _at += n; return s; }
        public ReadOnlySpan<byte> Bytes(int n) { var s = data.AsSpan(_at, n); _at += n; return s; }
        public float[] Row(int count)
        {
            float low = Float(), high = Float(), one = (high - low) / (65535 >> Byte()); var row = new float[count]; int last = 0; var a = Bytes(count); var b = Bytes(count);
            for (int i = 0; i < count; i++) { int z = a[i] | b[i] << 8; last = last + (z >> 1 ^ -(z & 1)) & 65535; row[i] = low + last * one; } return row;
        }
    }

    private static Cast Read(Reader from)
    {
        string name = from.Text(); int n = from.Int(), corners = from.Int(); var joints = new int[from.Int()]; for (int i = 0; i < joints.Length; i++) joints[i] = from.Int();
        float[] x = from.Row(n), y = from.Row(n), z = from.Row(n), u = from.Row(n), v = from.Row(n), r = from.Row(n), g = from.Row(n), b = from.Row(n), a = from.Row(n), nx = from.Row(n), ny = from.Row(n), nz = from.Row(n);
        var vertices = new Vertex[n]; for (int i = 0; i < n; i++) vertices[i] = new(new(x[i], y[i], z[i]), Vector3.Normalize(new(nx[i], ny[i], nz[i])), new(r[i], g[i], b[i], a[i]), new(u[i], v[i]));
        var bone = from.Bytes(n * 4); var share = from.Bytes(n * 3); var weights = new SkinWeights[n];
        for (int i = 0; i < n; i++) { float p = share[i] / 255f, q = share[n + i] / 255f, s = share[2 * n + i] / 255f, sum = p + q + s; if (sum > 1) (p, q, s, sum) = (p / sum, q / sum, s / sum, 1); weights[i] = new(bone[i], bone[n + i], bone[2 * n + i], bone[3 * n + i], new(1 - sum, p, q, s)); }
        var indices = new uint[corners]; int last = 0; for (int i = 0; i < corners; i++) { int d = from.Small(); last += (int)((uint)d >> 1) ^ -(d & 1); indices[i] = (uint)last; }
        var shapes = new MorphTarget[from.Int()];
        for (int k = 0; k < shapes.Length; k++)
        {
            string shape = from.Text(); int count = from.Int(); bool turns = from.Byte() != 0; var which = new int[count]; int was = 0; for (int i = 0; i < count; i++) which[i] = was += from.Small();
            Vector3[] Moves() { var all = new Vector3[n]; float[] p = from.Row(count), q = from.Row(count), s = from.Row(count); for (int i = 0; i < count; i++) all[which[i]] = new(p[i], q[i], s[i]); return all; }
            shapes[k] = new(shape, Moves(), turns ? Moves() : null);
        }
        return new(name, vertices, indices, weights, joints, shapes);
    }
}
