using System.IO.Compression;
using System.Numerics;
using static System.MathF;

/// <summary>Write solids small: whole numbers instead of fractions, neighbours stored as differences, each kind of number in its own run.</summary>
static class Pack
{
    public static void Write(string path, IEnumerable<(string Name, Solid[] Levels)> parts)
    {
        using var file = File.Create(path); file.Write("OATHKIT1"u8); using var zip = new ZLibStream(file, CompressionLevel.SmallestSize); using var to = new BinaryWriter(zip);
        var all = parts.ToArray(); to.Write(all.Length);
        foreach (var (name, levels) in all)
        {
            to.Write(name); to.Write((byte)levels.Length);
            foreach (var s in levels)
            {
                // Number the vertices in the order in which triangles use them.
                var map = new int[s.At.Length]; Array.Fill(map, -1); var order = new List<int>(); foreach (int i in s.Index) if (map[i] < 0) { map[i] = order.Count; order.Add(i); }
                Vector3 low = new(float.MaxValue), high = new(float.MinValue); foreach (int i in order) { low = Vector3.Min(low, s.At[i]); high = Vector3.Max(high, s.At[i]); }
                var size = Vector3.Max(high - low, new(1e-6f)); to.Write(s.Error); to.Write(order.Count); to.Write(s.Index.Length); foreach (var v in (ReadOnlySpan<Vector3>)[low, size]) { to.Write(v.X); to.Write(v.Y); to.Write(v.Z); }
                void Shorts(Func<int, float> pick) { int last = 0; var bytes = new byte[order.Count * 2]; for (int i = 0; i < order.Count; i++) { int v = (int)Round(Math.Clamp(pick(order[i]), 0, 1) * 65535); int d = v - last; last = v; d = (short)d; int z = d << 1 ^ d >> 31; bytes[i] = (byte)z; bytes[order.Count + i] = (byte)(z >> 8); } to.Write(bytes); }
                void Bytes(Func<int, float> pick) { int last = 0; foreach (int i in order) { int v = (int)Round(Math.Clamp(pick(i), 0, 1) * 255); to.Write((byte)(v - last)); last = v; } }
                for (int axis = 0; axis < 3; axis++) { int a = axis; Shorts(i => (s.At[i][a] - low[a]) / size[a]); }
                // A normal folds onto a square: two numbers instead of three.
                Vector2 Fold(int i) { var n = s.Out[i]; n /= Abs(n.X) + Abs(n.Y) + Abs(n.Z); var p = new Vector2(n.X, n.Y); if (n.Z < 0) p = new((1 - Abs(n.Y)) * (n.X >= 0 ? 1 : -1), (1 - Abs(n.X)) * (n.Y >= 0 ? 1 : -1)); return p * .5f + new Vector2(.5f); }
                Shorts(i => Fold(i).X); Shorts(i => Fold(i).Y); Bytes(i => s.Open.Length > 0 ? s.Open[i] : 1); Bytes(i => s.Edge.Length > 0 ? s.Edge[i] : .5f);
                Bytes(i => s.Id.Length > 0 ? s.Id[i] / 255f : 0); Bytes(i => s.Mix.Length > 0 ? s.Mix[i] / 255f : 0);
                // Most corners are the next new vertex or one that came shortly before.
                int seen = 0; foreach (int i in s.Index) { int back = seen - map[i]; if (back == 0) seen++; to.Write7BitEncodedInt(back); }
            }
        }
    }
}
