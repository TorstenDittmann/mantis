using System.Numerics; using System.Runtime.CompilerServices; using Mantis.Rendering;
namespace MantisProject;

/// <summary>
/// The last look at a picture before it is drawn, which leaves out what nobody can see. It changes no thing, only what is sent for it:
/// a large net is sent in pieces, so that every lamp and the eye get only those before them. Points closer together than a pixel become one, and for shadows
/// those closer than a shadow is sharp. What is smaller than a pixel casts none. The nets keep their points and only get other triangles over them,
/// so bones, shaders and materials work as before. MAD_THRIFT=0 switches it off, to compare.
/// </summary>
internal static class Thrift
{
    internal static bool Off { get; set; } = Environment.GetEnvironmentVariable("MAD_THRIFT") == "0";
    private const int Worth = 1500, Whole = 24000, Levels = 17; private const float Finest = .00125f;
    private sealed class Net { public required uint[] Order; public int Seen; public float Size; public Piece[]? Pieces; public Task<Piece[]>? Cutting; }
    private sealed class Piece { public required uint[] Order; public Vector3 Low, High; public readonly uint[]?[] Plain = new uint[Levels][], Dark = new uint[Levels][]; public readonly Task<uint[]>?[] Making = new Task<uint[]>[Levels * 2]; }
    private sealed class Nets { public readonly List<Net> All = []; public (int[] Same, bool[] Edge, float[] Loose)? Points; }
    private sealed class Herd { public int Seen; public Vector4[]? Data; public Vertex[]? Of; public (Instance[] At, Vector4[]? Data)[]? Groups; }
    private static readonly ConditionalWeakTable<Vertex[], Nets> Known = new(); private static readonly ConditionalWeakTable<Instance[], Herd> Herds = new();
    private static readonly List<Batch> Out = []; private static long _until; private static bool _waits;

    /// <param name="scene">Everything that is about to be drawn.</param>
    /// <param name="eye">Where it is seen from.</param>
    /// <param name="pixel">How wide a pixel is one metre away.</param>
    /// <param name="waits">A tool wants the finished picture and has time for it.</param>
    public static void Spare(Scene scene, Vector3 eye, float pixel, bool waits)
    {
        if (Off) return; _waits = waits; _until = Environment.TickCount64 + 5; Out.Clear();
        foreach (var batch in scene.Batches) if (Fits(batch)) foreach (var part in Parted(batch)) One(part, eye, pixel); else Out.Add(batch);
        scene.Batches.Clear(); scene.Batches.AddRange(Out); Out.Clear();
    }

    /// <summary>Takes triangles out of what was just added to a net, where it is flat anyway. For things that were cut finer than anybody can see. Takes about 0.1 s for 50,000.</summary>
    /// <param name="point">The first of its points.</param>
    /// <param name="corner">Where it begins in the order.</param>
    /// <param name="triangles">How many are left.</param>
    public static void Plane(List<Vertex> points, List<uint> order, int point, int corner, int triangles)
    {
        if (Off) return; var less = MeshReducer.Simplify(new([.. points.Skip(point)], [.. order.Skip(corner).Select(i => i - (uint)point)]), triangles);
        points.RemoveRange(point, points.Count - point); order.RemoveRange(corner, order.Count - corner); points.AddRange(less.Vertices); foreach (uint i in less.Indices) order.Add(i + (uint)point);
    }

    private static bool Fits(in Batch batch) => batch.Instances.Length > 0 && (batch.Passes & ~RenderPass.Both) == 0 && batch.Mesh is { Stored: null, CpuCopyDropped: false, Ui: null, Impostor: null, VertexRevision: 0 } mesh && mesh.Surface is not (Surface.Foliage or Surface.Water or Surface.Sky or Surface.Smoke) && mesh.IndexCount >= 3;

    // Many heavy things that stand far apart go in groups of neighbours. Arrays that are new in every picture stay as they are.
    private static IEnumerable<Batch> Parted(Batch batch)
    {
        if (batch.Instances.Length < 2 || batch.Bounds != null || (long)batch.Mesh.IndexCount / 3 * batch.Instances.Length < Whole) return [batch];
        var herd = Herds.GetOrCreateValue(batch.Instances); if (herd.Of != null && herd.Of != batch.Mesh.Vertices || herd.Seen > 0 && herd.Data != batch.Data) return [batch];
        (herd.Of, herd.Data) = (batch.Mesh.Vertices, batch.Data); if (herd.Seen++ == 0 && !_waits) return [batch];
        if (herd.Groups == null)
        {
            var groups = new List<(Instance[], Vector4[]?)>(); float each = batch.Mesh.IndexCount / 3f; Split([.. Enumerable.Range(0, batch.Instances.Length)], 0); herd.Groups = [.. groups];
            void Split(int[] all, int deep)
            {
                Vector3 low = new(float.MaxValue), high = new(float.MinValue); foreach (int i in all) { var p = batch.Instances[i].Model.Translation; (low, high) = (Vector3.Min(low, p), Vector3.Max(high, p)); }
                var size = high - low; if (all.Length < 2 || deep >= 4 || each * all.Length < Whole / 4 || size.Length() < 5) { groups.Add(([.. all.Select(i => batch.Instances[i])], batch.Data == null ? null : [.. all.Select(i => batch.Data[i])])); return; }
                Func<int, float> way = size.X >= size.Y && size.X >= size.Z ? i => batch.Instances[i].Model.M41 : size.Z >= size.Y ? i => batch.Instances[i].Model.M43 : i => batch.Instances[i].Model.M42;
                var row = all.OrderBy(way).ToArray(); Split(row[..(row.Length / 2)], deep + 1); Split(row[(row.Length / 2)..], deep + 1);
            }
        }
        return herd.Groups.Length == 1 ? [batch] : herd.Groups.Select(g => batch with { Instances = g.At, Data = g.Data });
    }

    private static void One(in Batch batch, Vector3 eye, float pixel)
    {
        var mesh = batch.Mesh; bool darkens = (batch.Passes & RenderPass.Shadow) != 0; if (mesh.IndexCount / 3 < Worth && !darkens) { Out.Add(batch); return; }
        // How near is the nearest of them, and how large the largest?
        var blocks = InstanceBlocks.Of(batch); Vector3 low = blocks.Min(0), high = blocks.Max(0); for (int i = 1; i < blocks.Count; i++) (low, high) = (Vector3.Min(low, blocks.Min(i)), Vector3.Max(high, blocks.Max(i)));
        float far = Vector3.Distance(eye, Vector3.Clamp(eye, low, high)), scale = 0; foreach (ref readonly var at in batch.Instances.AsSpan()) scale = MathF.Max(scale, MathF.Max(Row(at.Model.M11, at.Model.M12, at.Model.M13), MathF.Max(Row(at.Model.M21, at.Model.M22, at.Model.M23), Row(at.Model.M31, at.Model.M32, at.Model.M33))));
        if (!(far < 1e6f) || scale <= 0) { Out.Add(batch); return; }
        var nets = Known.GetOrCreateValue(mesh.Vertices); Net? net = null; foreach (var one in nets.All) if (one.Order == mesh.Indices) net = one;
        if (net == null) { if (nets.All.Count > 12) { Out.Add(batch); return; } nets.All.Add(net = new() { Order = mesh.Indices, Size = Extent(mesh.Vertices) }); }
        // The host still draws what is dropped here into the picture.
        if (darkens && net.Size * scale < far * pixel * 1.5f) { if (batch.Passes == RenderPass.Shadow) return; Out.Add(batch with { Passes = RenderPass.Color }); return; }
        if (mesh.IndexCount / 3 < Worth || net.Seen++ < 2 && !_waits || mesh.Maps is { Alpha: not AlphaMode.Opaque } or { DoubleSided: true }) { Out.Add(batch); return; }

        // Whatever bends in a shader of its own may leave its box, so it goes as one piece.
        bool cuts = batch.Instances.Length == 1 && batch.Bounds == null && mesh.Skin == null && mesh.Shading?.Shader.Vertex == null && mesh.IndexCount / 3 >= Whole && net.Size * scale > 6;
        if (cuts && net.Pieces is not { Length: > 0 }) { net.Cutting ??= Ready() ? Work.Run(() => Cut(mesh.Vertices, mesh.Indices)) : null; if (net.Cutting != null && Done(net.Cutting)) net.Pieces = net.Cutting.Result; }
        if (!cuts || net.Pieces == null) { net.Pieces ??= cuts ? null : [new Piece { Order = mesh.Indices }]; if (net.Pieces == null) { Out.Add(batch); return; } }
        foreach (var piece in net.Pieces)
        {
            var part = batch; float away = far; var order = piece.Order;
            if (cuts && net.Pieces.Length > 1) { var (a, b) = Box(piece.Low, piece.High, batch.Instances[0].Model); part = batch with { Bounds = new(a, b) }; away = Vector3.Distance(eye, Vector3.Clamp(eye, a, b)); }
            uint[] plain = (batch.Passes & RenderPass.Color) == 0 ? order : Fewer(nets, piece, mesh.Vertices, away * pixel / scale, net.Size, false), dark = darkens ? Fewer(nets, piece, mesh.Vertices, (.02f + away * pixel * 4) / scale, net.Size, true) : order;
            if (darkens && dark.Length < plain.Length * .7f && (batch.Passes & RenderPass.Color) != 0) { Out.Add(part with { Mesh = Over(mesh, plain), Passes = RenderPass.Color }); Out.Add(part with { Mesh = Over(mesh, dark), Passes = RenderPass.Shadow }); }
            else Out.Add(part with { Mesh = Over(mesh, (batch.Passes & RenderPass.Color) != 0 ? plain : dark) });
        }
    }

    private static float Row(float x, float y, float z) => MathF.Sqrt(x * x + y * y + z * z);
    private static bool Ready() => _waits || !Work.Alone || Environment.TickCount64 < _until;
    private static bool Done(Task task) { if (_waits) task.Wait(); return task.IsCompletedSuccessfully; }
    private static Mesh Over(Mesh mesh, uint[] order) => order == mesh.Indices ? mesh : new(mesh.Vertices, order) { Surface = mesh.Surface, Material = mesh.Shading == null ? mesh.Material : null, Shading = mesh.Shading, Maps = mesh.Maps, Uv1 = mesh.Uv1, Skin = mesh.Skin };
    private static float Extent(Vertex[] all) { Vector3 low = new(float.MaxValue), high = new(float.MinValue); foreach (ref readonly var v in all.AsSpan()) (low, high) = (Vector3.Min(low, v.Position), Vector3.Max(high, v.Position)); return (high - low).Length(); }
    private static (Vector3, Vector3) Box(Vector3 low, Vector3 high, in Matrix4x4 at) { Vector3 a = new(float.MaxValue), b = new(float.MinValue); for (int i = 0; i < 8; i++) { var p = Vector3.Transform(new((i & 1) == 0 ? low.X : high.X, (i & 2) == 0 ? low.Y : high.Y, (i & 4) == 0 ? low.Z : high.Z), at); (a, b) = (Vector3.Min(a, p), Vector3.Max(b, p)); } return (a, b); }

    // The triangles that are left when points nearer to each other than this become one.
    private static uint[] Fewer(Nets nets, Piece piece, Vertex[] all, float cell, float size, bool dark)
    {
        cell = MathF.Min(cell, size / 14); int level = (int)MathF.Floor(MathF.Log2(cell / Finest) * 2); if (level < 0 || piece.Order.Length / 3 < Worth / 2) return piece.Order; level = Math.Min(level, Levels - 1);
        var made = dark ? piece.Dark : piece.Plain;
        if (made[level] == null)
        {
            ref var task = ref piece.Making[level + (dark ? Levels : 0)]; if (task == null && Ready()) { var order = piece.Order; Net[] nearby = [.. nets.All]; task = Work.Run(() => { lock (nets) nets.Points ??= Joined(all, nearby); return Gather(all, order, Finest * MathF.Pow(2, level * .5f), nets.Points!.Value, dark); }); }
            if (task != null && Done(task)) { made[level] = task.Result; task = null; }
        }
        // While it is being made, a finer one does.
        for (int l = level; l >= 0; l--) if (made[l] is { } ready) return ready; return piece.Order;
    }

    // Points at one place are one for a shadow. For the picture those with another normal or another place on the cloth are an edge, and edges stay.
    private static (int[], bool[], float[]) Joined(Vertex[] all, Net[] nets)
    {
        var first = new Dictionary<Vector3, int>(all.Length); var same = new int[all.Length]; var edge = new bool[all.Length];
        for (int i = 0; i < all.Length; i++) { ref readonly var v = ref all[i]; if (!first.TryAdd(v.Position, i)) { int f = same[i] = first[v.Position]; if (Vector3.Dot(v.Normal, all[f].Normal) < .97f || Vector2.DistanceSquared(v.UV, all[f].UV) > 1e-6f || v.Color != all[f].Color) edge[f] = true; } else same[i] = i; }
        // So do the borders between pieces.
        foreach (var net in nets) if (net.Pieces is { Length: > 1 } pieces) { var owner = new int[all.Length]; for (int p = 0; p < pieces.Length; p++) foreach (uint i in pieces[p].Order) { int f = same[i]; if (owner[f] == 0) owner[f] = p + 1; else if (owner[f] != p + 1) edge[f] = true; } }
        // How large is what hangs together with a point? A hair or a feather is a little thing of its own, and a shadow can do without it.
        var head = new int[all.Length]; for (int i = 0; i < head.Length; i++) head[i] = same[i]; int Head(int i) { while (head[i] != i) i = head[i] = head[head[i]]; return i; }
        foreach (var net in nets) for (int t = 0; t + 2 < net.Order.Length; t += 3) { int a = Head((int)net.Order[t]), b = Head((int)net.Order[t + 1]), c = Head((int)net.Order[t + 2]); head[b] = a; head[Head(c)] = a; }
        var parts = new int[all.Length]; foreach (var net in nets) for (int t = 0; t + 2 < net.Order.Length; t += 3) parts[Head((int)net.Order[t])]++;
        var low = new Dictionary<int, (Vector3 Low, Vector3 High)>(); for (int i = 0; i < all.Length; i++) { int h = Head(i); var p = all[i].Position; low[h] = low.TryGetValue(h, out var box) ? (Vector3.Min(box.Low, p), Vector3.Max(box.High, p)) : (p, p); }
        var loose = new float[all.Length]; for (int i = 0; i < all.Length; i++) { int h = Head(i); var (a, b) = low[h]; loose[i] = Vector3.Distance(a, b) * (parts[h] <= 40 ? .3f : 1); }
        return (same, edge, loose);
    }

    private static uint[] Gather(Vertex[] all, uint[] order, float cell, (int[] Same, bool[] Edge, float[] Loose) points, bool dark)
    {
        var (same, edge, loose) = points; var to = new Dictionary<int, int>(order.Length / 4); var cells = new Dictionary<int, (int, int, int, int)>(order.Length / 4);
        (int, int, int, int) Cell(int f)
        {
            if (cells.TryGetValue(f, out var got)) return got;
            // Both sides of something thin stay apart, or a leaf would close to nothing. One side of six is enough for that.
            ref readonly var v = ref all[f]; var n = v.Normal; var a = Vector3.Abs(n); int side = dark ? 0 : a.X >= a.Y && a.X >= a.Z ? n.X > 0 ? 0 : 1 : a.Y >= a.Z ? n.Y > 0 ? 2 : 3 : n.Z > 0 ? 4 : 5; var p = v.Position / cell; return cells[f] = ((int)MathF.Floor(p.X), (int)MathF.Floor(p.Y), (int)MathF.Floor(p.Z), side);
        }
        int Head(int f) { while (to.TryGetValue(f, out int next)) { if (to.TryGetValue(next, out int far)) to[f] = far; f = next; } return f; }
        // Only what hangs together becomes one. Folded fingers lie close too, and they open again.
        void Join(uint i, uint j) { int a = same[i], b = same[j]; if (a == b || !dark && (edge[a] || edge[b]) || Cell(a) != Cell(b)) return; a = Head(a); b = Head(b); if (a != b) to[b] = a; }
        for (int t = 0; t + 2 < order.Length; t += 3) { Join(order[t], order[t + 1]); Join(order[t + 1], order[t + 2]); Join(order[t + 2], order[t]); }
        uint To(uint i) => !dark && edge[same[i]] ? i : (uint)Head(same[i]);
        var left = new List<uint>(order.Length / 3); var had = new HashSet<(uint, uint, uint)>();
        for (int t = 0; t + 2 < order.Length; t += 3)
        {
            if (dark && loose[order[t]] < cell * 4) continue;
            uint a = To(order[t]), b = To(order[t + 1]), c = To(order[t + 2]); if (a == b || b == c || a == c) continue;
            while (a > b || a > c) (a, b, c) = (b, c, a); if (had.Add((a, b, c))) { left.Add(a); left.Add(b); left.Add(c); }
        }
        return left.Count < order.Length * .75f && left.Count > 0 ? [.. left] : order;
    }

    private static Piece[] Cut(Vertex[] all, uint[] order)
    {
        var made = new List<Piece>(); int count = order.Length / 3; var middle = new Vector3[count]; for (int t = 0; t < count; t++) middle[t] = (all[order[t * 3]].Position + all[order[t * 3 + 1]].Position + all[order[t * 3 + 2]].Position) / 3;
        Split([.. Enumerable.Range(0, count)], 0); return [.. made];
        void Split(int[] these, int deep)
        {
            Vector3 low = new(float.MaxValue), high = new(float.MinValue); foreach (int t in these) (low, high) = (Vector3.Min(low, middle[t]), Vector3.Max(high, middle[t])); var size = high - low;
            if (deep >= 6 || these.Length < Whole / 3 || size.Length() < 2)
            {
                var part = new uint[these.Length * 3]; Vector3 a = new(float.MaxValue), b = new(float.MinValue); int k = 0; Array.Sort(these);
                foreach (int t in these) for (int c = 0; c < 3; c++) { uint i = part[k++] = order[t * 3 + c]; a = Vector3.Min(a, all[i].Position); b = Vector3.Max(b, all[i].Position); }
                made.Add(new() { Order = part, Low = a, High = b }); return;
            }
            int axis = size.X >= size.Y && size.X >= size.Z ? 0 : size.Z >= size.Y ? 2 : 1; var keys = new float[these.Length]; for (int i = 0; i < keys.Length; i++) keys[i] = middle[these[i]][axis]; Array.Sort(keys, these);
            Split(these[..(these.Length / 2)], deep + 1); Split(these[(these.Length / 2)..], deep + 1);
        }
    }
}
