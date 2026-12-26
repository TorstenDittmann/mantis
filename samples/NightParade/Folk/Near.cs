using System.IO.Compression;
using System.Numerics;
using System.Runtime.InteropServices;
using System.Text;
using Mantis.Rendering;
using static System.MathF;

namespace MantisProject.Folk;

using Bone = Mantis.Rendering.Bone;

/// <summary>
/// A head as one sees it in a talk, and the loose hair on it, in a file of a tenth of the size that a model needs. Art/folk/pack.cs writes them.
/// The triangles come in an order in which each one shares an edge with one that is already there, so a new point is guessed from its three neighbours and only the mistake is kept.
/// A hair is guessed by going straight on. Everything is a whole number of steps, and a step is smaller than anybody sees: a fiftieth of a millimetre on the skin, a twelfth in the hair.
/// </summary>
internal static class Near
{
    private const float Skin = .00002f, Lock = .00008f, Move = .00004f, Turn = 1 / 150f, Turned = 1 / 40f, Uv = 1 / 8192f, Paint = 1 / 255f;

    // ---------------------------------------------------------------- writing

    private sealed class Pen
    {
        // Low and high halves lie apart, since the high ones are nearly all nothing.
        private readonly MemoryStream _to = new(); public byte[] Done() => _to.ToArray();
        public void Byte(int b) => _to.WriteByte((byte)b);
        public void Whole(int v) { uint z = (uint)v; while (z > 127) { Byte((int)(z | 128) & 255); z >>= 7; } Byte((int)z); }
        public void Text(string s) { var b = Encoding.UTF8.GetBytes(s); Whole(b.Length); _to.Write(b); }
        public void Row(IReadOnlyList<int> steps)
        {
            uint most = 0; foreach (int s in steps) most = Math.Max(most, Zig(s)); int bytes = most == 0 ? 0 : most < 256 ? 1 : most < 65536 ? 2 : 4; Byte(bytes);
            for (int k = 0; k < bytes; k++) foreach (int s in steps) Byte((int)(Zig(s) >> 8 * k) & 255);
        }
        private static uint Zig(int s) => (uint)(s << 1 ^ s >> 31);
    }

    /// <summary>One part on its way into the file. The shapes may be null where a point does not move.</summary>
    /// <param name="Row">How many points a hair has, whose points then stay in their order. Zero is a surface.</param>
    public sealed record Piece(string Name, Vertex[] Vertices, uint[] Indices, SkinWeights[] Weights, int[] Joints, (string Name, Vector3[] By, Vector3[] Turns)[] Shapes, int Row = 0);

    public static void Save(string path, IEnumerable<Piece> pieces)
    {
        var pen = new Pen(); var all = pieces.ToArray(); pen.Whole(all.Length); foreach (var p in all) Write(pen, p);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!); using var file = File.Create(path); using var packed = new DeflateStream(file, CompressionLevel.SmallestSize); packed.Write(pen.Done());
    }

    // Not one number above the other, for both are nearly alike and the table would find them all in one place.
    private static long Edge(int a, int b) => (long)a * 1_000_003 + b;

    private static void Write(Pen to, Piece p)
    {
        int n = p.Vertices.Length; to.Text(p.Name); to.Whole(p.Row); to.Whole(p.Joints.Length); foreach (int j in p.Joints) to.Whole(j);
        int[] order; (int A, int B, int C)[] by;
        if (p.Row == 0)
        {
            var codes = new List<int>(); (order, by) = Walk(p.Indices, n, codes); n = order.Length; to.Whole(n); to.Whole(p.Indices.Length / 3); to.Whole(codes.Count); to.Row(codes);
        }
        else
        {
            order = [.. Enumerable.Range(0, n)]; by = [.. order.Select(i => Along(i, p.Row))]; to.Whole(n); to.Whole(p.Indices.Length / 3); var steps = new int[p.Indices.Length]; int last = 0; for (int i = 0; i < steps.Length; i++) { steps[i] = (int)p.Indices[i] - last; last = (int)p.Indices[i]; } to.Whole(steps.Length); to.Row(steps);
        }
        void Channel(Func<int, float> at, float step, bool flat = false)
        {
            var whole = new int[n]; for (int i = 0; i < n; i++) whole[i] = (int)Round(at(order[i]) / step); var wrong = new int[n]; for (int i = 0; i < n; i++) wrong[i] = whole[i] - Guess(whole, i, by[i], flat); to.Row(wrong);
        }
        float fine = p.Row > 0 ? Lock : Skin; var v = p.Vertices; for (int k = 0; k < 3; k++) Channel(i => v[i].Position[k], fine); for (int k = 0; k < 3; k++) Channel(i => v[i].Normal[k], p.Row > 0 ? 1 / 60f : Turn, true);
        Channel(i => v[i].UV.X, p.Row > 0 ? 1 / 1024f : Uv); Channel(i => v[i].UV.Y, p.Row > 0 ? 1 / 1024f : Uv); for (int k = 0; k < 4; k++) Channel(i => v[i].Color[k], Paint, true);
        for (int k = 0; k < 4; k++) Channel(i => p.Weights[i] is var w ? k switch { 0 => w.A, 1 => w.B, 2 => w.C, _ => w.D } : 0, 1, true); for (int k = 1; k < 4; k++) Channel(i => p.Weights[i].Weights[k], Paint, true);
        to.Whole(p.Shapes.Length);
        foreach (var (name, moves, turns) in p.Shapes)
        {
            // Most points stay where they are in most shapes.
            to.Text(name); var here = new bool[n]; for (int i = 0; i < n; i++) here[i] = moves[order[i]].LengthSquared() > 1.6e-9f; var runs = new List<int>(); bool on = false; int from = 0; for (int i = 0; i <= n; i++) if (i == n || here[i] != on) { runs.Add(i - from); from = i; on = !on; } to.Whole(runs.Count); foreach (int r in runs) to.Whole(r);
            foreach (var (row, step) in (ReadOnlySpan<(Vector3[], float)>)[(moves, Move), (turns, Turned)]) for (int k = 0; k < 3; k++)
            {
                var whole = new int[n]; var wrong = new List<int>(); for (int i = 0; i < n; i++) if (here[i]) { whole[i] = (int)Round(row[order[i]][k] / step); wrong.Add(whole[i] - Guess(whole, i, by[i], true)); } to.Row(wrong);
            }
        }
    }

    // For each new point the edge at which its triangle was added, and what lies across.
    private static (int[] Order, (int, int, int)[] By) Walk(uint[] ix, int n, List<int> codes)
    {
        var at = new Dictionary<long, List<int>>(); for (int t = 0; t < ix.Length; t += 3) for (int k = 0; k < 3; k++) { long e = Edge((int)ix[t + k], (int)ix[t + (k + 1) % 3]); if (!at.TryGetValue(e, out var list)) at[e] = list = []; list.Add(t); }
        var now = new int[n]; Array.Fill(now, -1); var order = new List<int>(); var by = new List<(int, int, int)>(); var done = new bool[ix.Length]; var gone = new HashSet<long>(); var open = new Queue<(int A, int B, int C)>();
        int Code(int i, (int, int, int) from) { if (now[i] >= 0) return order.Count - now[i]; now[i] = order.Count; order.Add(i); by.Add(from); return 0; }
        void Close(int a, int b, int c) { (a, b, c) = (now[a], now[b], now[c]); gone.Add(Edge(a, b)); gone.Add(Edge(b, c)); gone.Add(Edge(c, a)); open.Enqueue((c, b, a)); open.Enqueue((a, c, b)); open.Enqueue((b, a, c)); }
        for (int seed = 0; seed < ix.Length; seed += 3)
        {
            if (done[seed]) continue; done[seed] = true; int a = (int)ix[seed], b = (int)ix[seed + 1], c = (int)ix[seed + 2]; int last = order.Count - 1; codes.Add(Code(a, (last, last, last))); int first = now[a]; codes.Add(Code(b, (first, first, first))); int second = now[b]; codes.Add(Code(c, (first, second, first))); Close(a, b, c);
            while (open.TryDequeue(out var e))
            {
                if (gone.Contains(Edge(e.A, e.B))) continue; int found = -1, third = 0; if (at.TryGetValue(Edge(order[e.A], order[e.B]), out var list)) foreach (int t in list) if (!done[t]) { found = t; for (int k = 0; k < 3; k++) if (ix[t + k] == order[e.A] && ix[t + (k + 1) % 3] == order[e.B]) third = (int)ix[t + (k + 2) % 3]; break; }
                if (found < 0) { codes.Add(0); continue; } done[found] = true; codes.Add(1 + Code(third, (e.A, e.B, e.C))); Close(order[e.A], order[e.B], third);
            }
        }
        return ([.. order], [.. by]);
    }

    // ---------------------------------------------------------------- reading

    private sealed class Reader(byte[] data)
    {
        private int _at;
        public int Whole() { int v = 0, shift = 0; byte b; do { b = data[_at++]; v |= (b & 127) << shift; shift += 7; } while (b > 127); return v; }
        public string Text() { int n = Whole(); var s = Encoding.UTF8.GetString(data, _at, n); _at += n; return s; }
        public int[] Row(int count)
        {
            var row = new int[count]; int bytes = data[_at++]; for (int k = 0; k < bytes; k++) { var from = data.AsSpan(_at, count); _at += count; for (int i = 0; i < count; i++) row[i] |= from[i] << 8 * k; }
            if (bytes > 0) for (int i = 0; i < count; i++) row[i] = (int)((uint)row[i] >> 1) ^ -(row[i] & 1); return row;
        }
    }

    private static (int A, int B, int C) Along(int i, int row) => (i % row) switch { 0 => i < row ? (-1, -1, -1) : (i - row, i - row, i - row), 1 => (i - 1, i - 1, i - 1), _ => (i - 1, i - 1, i - 2) };
    private static int Guess(int[] whole, int i, (int A, int B, int C) by, bool flat) => by.A < 0 ? 0 : flat ? whole[by.A] + whole[by.B] >> 1 : whole[by.A] + whole[by.B] - whole[by.C];

    /// <summary>The parts of a file on these bones.</summary>
    public static SkinnedModel Load(Stream file, Bone[] bones)
    {
        // Read at once: a small read through the packing costs as much as a large one.
        using var packed = new DeflateStream(file, CompressionMode.Decompress); using var whole = new MemoryStream(); packed.CopyTo(whole); var from = new Reader(whole.GetBuffer()); var still = Worlds(bones); for (int i = 0; i < still.Length; i++) { Matrix4x4.Invert(still[i], out still[i]); still[i].M14 = still[i].M24 = still[i].M34 = 0; still[i].M44 = 1; }
        var parts = new SkinPart[from.Whole()]; for (int i = 0; i < parts.Length; i++) parts[i] = Read(from, still); return new(parts, bones, []);
    }

    private static Matrix4x4[] Worlds(Bone[] bones) { var to = new Matrix4x4[bones.Length]; for (int i = 0; i < to.Length; i++) { var b = bones[i]; var own = Matrix4x4.CreateFromQuaternion(b.Rotation) * Matrix4x4.CreateTranslation(b.Translation); to[i] = b.Parent < 0 ? own : own * to[b.Parent]; } return to; }

    private static SkinPart Read(Reader from, Matrix4x4[] still)
    {
        string name = from.Text(); int row = from.Whole(); var joints = new int[from.Whole()]; for (int i = 0; i < joints.Length; i++) joints[i] = from.Whole();
        int n = from.Whole(); var ix = new uint[from.Whole() * 3]; var codes = from.Row(from.Whole()); var by = new (int A, int B, int C)[n];
        if (row > 0) { int last = 0; for (int i = 0; i < ix.Length; i++) ix[i] = (uint)(last += codes[i]); for (int i = 0; i < n; i++) by[i] = Along(i, row); }
        else
        {
            int count = 0, next = 0, t = 0; var gone = new HashSet<long>(ix.Length); var open = new Queue<(int A, int B, int C)>();
            int Point(int code, (int, int, int) of) { if (code > 0) return count - code; by[count] = of; return count++; }
            void Close(int a, int b, int c) { ix[t++] = (uint)a; ix[t++] = (uint)b; ix[t++] = (uint)c; gone.Add(Edge(a, b)); gone.Add(Edge(b, c)); gone.Add(Edge(c, a)); open.Enqueue((c, b, a)); open.Enqueue((a, c, b)); open.Enqueue((b, a, c)); }
            while (t < ix.Length)
            {
                int last = count - 1, a = Point(codes[next++], (last, last, last)), b = Point(codes[next++], (a, a, a)), c = Point(codes[next++], (a, b, a)); Close(a, b, c);
                while (open.TryDequeue(out var e)) { if (gone.Contains(Edge(e.A, e.B))) continue; int code = codes[next++]; if (code > 0) Close(e.A, e.B, Point(code - 1, e)); }
            }
        }
        float[] Channel(float step, bool flat = false) { var w = from.Row(n); var to = new float[n]; for (int i = 0; i < n; i++) { w[i] += Guess(w, i, by[i], flat); to[i] = w[i] * step; } return to; }
        float fine = row > 0 ? Lock : Skin, turn = row > 0 ? 1 / 60f : Turn, uv = row > 0 ? 1 / 1024f : Uv; float[] x = Channel(fine), y = Channel(fine), z = Channel(fine), nx = Channel(turn, true), ny = Channel(turn, true), nz = Channel(turn, true), u = Channel(uv), v = Channel(uv), r = Channel(Paint, true), g = Channel(Paint, true), b_ = Channel(Paint, true), alpha = Channel(Paint, true);
        var at = new Vertex[n]; for (int i = 0; i < n; i++) at[i] = new(new(x[i], y[i], z[i]), Vector3.Normalize(new(nx[i], ny[i], nz[i])), new(r[i], g[i], b_[i], alpha[i]), new(u[i], v[i]));
        float[] j0 = Channel(1, true), j1 = Channel(1, true), j2 = Channel(1, true), j3 = Channel(1, true), w1 = Channel(Paint, true), w2 = Channel(Paint, true), w3 = Channel(Paint, true); var weights = new SkinWeights[n];
        for (int i = 0; i < n; i++) weights[i] = new((int)j0[i], (int)j1[i], (int)j2[i], (int)j3[i], new(Max(0, 1 - w1[i] - w2[i] - w3[i]), w1[i], w2[i], w3[i]));
        var shapes = new MorphTarget[from.Whole()]; var here = new bool[n]; var all = new int[n];
        for (int s = 0; s < shapes.Length; s++)
        {
            string shape = from.Text(); int runs = from.Whole(), i0 = 0, moved = 0; for (int k = 0; k < runs; k++) { int run = from.Whole(); bool on = k % 2 == 1; here.AsSpan(i0, run).Fill(on); if (on) moved += run; i0 += run; }
            Vector3[] Moves(float step) { var to = new Vector3[n]; for (int k = 0; k < 3; k++) { Array.Clear(all); var wrong = from.Row(moved); for (int i = 0, m = 0; i < n; i++) if (here[i]) { all[i] = wrong[m++] + Guess(all, i, by[i], true); to[i][k] = all[i] * step; } } return to; }
            shapes[s] = new(shape, Moves(Move), Moves(Turned));
        }
        return new(name, new Mesh(at, ix), joints, [.. joints.Select(j => still[j])], weights, shapes);
    }
}
