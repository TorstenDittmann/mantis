using System.Buffers; using System.Diagnostics; using System.Numerics; using System.Runtime.CompilerServices; using System.Runtime.InteropServices; using Mantis.Rendering;
namespace MantisProject;

/// <summary>
/// The last look at a picture before it is drawn, which leaves out what nobody can see. It changes no thing, only what is sent for it:
/// a large net is sent in pieces, so that every lamp and the eye get only those before them. Points closer together than a pixel become one, and for shadows
/// those closer than a shadow is sharp. What is smaller than a pixel casts none. The nets keep their points and only get other triangles over them,
/// so bones, shaders and materials work as before. What leaves the memory of a page (<see cref="Stock.Drawn(Mesh)"/>) gets a few coarser nets before it goes. MAD_THRIFT=0 switches it off, to compare.
/// </summary>
internal static class Thrift
{
    private static readonly bool Never = Environment.GetEnvironmentVariable("MAD_THRIFT") == "0"; internal static bool Off { get; set; } = Never;
    private const int Worth = 1500, Least = 200, Whole = 24000, Levels = 17; private const float Finest = .00125f;
    // Order is null once the net has left the memory. Its pieces then have all they will ever have.
    private sealed class Net { public required object Of; public uint[]? Order; public int Seen; public float Size; public bool Leaves; public Joint? Points; public Piece[]? Pieces; public Job<Piece[]>? Cutting; }
    // Own is the net of a piece alone, and null for a piece that is the whole. A level that saves nothing is None.
    private sealed class Piece { public uint[]? Order; public int Count; public Mesh? Own; public Vector3 Low, High; public readonly Mesh?[] Plain = new Mesh[Levels], Dark = new Mesh[Levels]; public readonly Job<Mesh>?[] Making = new Job<Mesh>[Levels * 2]; public readonly (Mesh? From, Mesh? Over, Mesh? Made)[] Last = new (Mesh?, Mesh?, Mesh?)[2]; }
    private static readonly Mesh None = new([new()], []);
    private sealed class Nets { public readonly List<Net> All = []; }
    private sealed record Joint(int[] Same, bool[] Edge, bool[] Border, float[] Loose);
    private sealed class Herd { public int Seen; public Vector4[]? Data; public object? Of; public (Instance[] At, Vector4[]? Data)[]? Groups; }
    private static readonly ConditionalWeakTable<object, Nets> Known = new(); private static readonly ConditionalWeakTable<Instance[], Herd> Herds = new(); private static HashSet<Instance[]> _met = [], _before = [];
    private static readonly List<Batch> Out = []; private static readonly List<(Vector3 At, float Range)> Lamps = []; private static bool _waits; private static object? _busy; private static readonly Stopwatch Clock = new();
    /// <summary>Is the game behind its curtain, where nobody minds waiting?</summary>
    public static bool Curtain { get; set; }
    // Something that takes longer than a picture may. Another thread makes it, and with a single thread each picture does a little of one of them.
    private sealed class Job<T>(IEnumerable<T?> steps) where T : class
    {
        private Task<T>? _task; private IEnumerator<T?>? _steps;
        public T? Look()
        {
            if (!Work.Alone) { T Make() { foreach (var step in steps) if (step != null) return step; throw new InvalidOperationException(); } _task ??= _waits ? Task.Run(Make) : Work.Later(Make); if (_waits) _task.Wait(); return _task.IsCompletedSuccessfully ? _task.Result : null; }
            if (_busy != null && _busy != this && !_waits) return null; _busy = this; _steps ??= steps.GetEnumerator();
            while (_waits || Clock.ElapsedMilliseconds < 3) if (_steps.MoveNext() && _steps.Current is { } made) { _busy = null; return made; }
            return null;
        }
    }

    /// <param name="scene">Everything that is about to be drawn.</param>
    /// <param name="eye">Where it is seen from.</param>
    /// <param name="pixel">How wide a pixel is one metre away.</param>
    /// <param name="waits">A tool wants the finished picture and has time for it.</param>
    public static void Spare(Scene scene, Vector3 eye, float pixel, bool waits)
    {
        if (Off) { Kept.Clear(); return; } _waits = waits || Curtain; Clock.Restart(); Out.Clear(); long used = GC.GetAllocatedBytesForCurrentThread();
        Lamps.Clear(); foreach (ref readonly var lamp in scene.LocalLights.AsSpan()) if (lamp.Shadows) Lamps.Add((lamp.Position, lamp.Range));
        _picture++; foreach (ref readonly var given in CollectionsMarshal.AsSpan(scene.Batches)) { var batch = Rests(given); if (!Fits(batch)) Out.Add(batch); else if (Parted(batch) is { } groups) foreach (var (at, data) in groups) One(batch with { Instances = at, Data = data }, eye, pixel); else One(batch, eye, pixel); }
        scene.Batches.Clear(); scene.Batches.AddRange(Out); Out.Clear(); Kept.Clear(); (_met, _before) = (_before, _met); _met.Clear(); Took = Clock.Elapsed.TotalMilliseconds; Used = GC.GetAllocatedBytesForCurrentThread() - used;
    }
    /// <summary>How long the last picture took here, in milliseconds.</summary>
    public static double Took { get; private set; }
    /// <summary>And how many bytes it has allocated.</summary>
    public static long Used { get; private set; }

    /// <summary>Takes triangles out of what was just added to a net, where it is flat anyway. For things that were cut finer than anybody can see. Takes about 0.1 s for 50,000.</summary>
    /// <param name="point">The first of its points.</param>
    /// <param name="corner">Where it begins in the order.</param>
    /// <param name="triangles">How many are left.</param>
    public static void Plane(List<Vertex> points, List<uint> order, int point, int corner, int triangles)
    {
        if (Off) return; var less = MeshReducer.Simplify(new([.. points.Skip(point)], [.. order.Skip(corner).Select(i => i - (uint)point)]), triangles);
        points.RemoveRange(point, points.Count - point); order.RemoveRange(corner, order.Count - corner); points.AddRange(less.Vertices); foreach (uint i in less.Indices) order.Add(i + (uint)point);
    }

    // What a ResidentScene adds chooses its own details and must reach the host as it is.
    private static readonly HashSet<Instance[]> Kept = [];
    /// <summary>Leave alone what has been added since the scene had this many batches.</summary>
    public static void Keep(Scene scene, int first) { for (int i = first; i < scene.Batches.Count; i++) Kept.Add(scene.Batches[i].Instances); }

    // Most things that stand still are given with a new array for every picture. The sun would draw their shadows anew each time, so they get the array from before
    // once they have rested for a while. Things of one shape are told apart by their order.
    private sealed class Rest { public int Picture, Next; public readonly List<(Instance[] At, int Times)> Places = []; }
    private static readonly ConditionalWeakTable<object, Rest> Resting = new(); private static int _picture;
    private static Batch Rests(in Batch batch)
    {
        if (batch.Instances.Length is 0 or > 64 || batch.Mesh is not { Stored: null, Skin: null, VertexRevision: 0 } mesh || Kept.Contains(batch.Instances)) return batch;
        var rest = Resting.GetOrCreateValue(mesh.VertexIdentity); if (rest.Picture != _picture) (rest.Picture, rest.Next) = (_picture, 0); int n = rest.Next++; if (n >= 64) return batch;
        if (n == rest.Places.Count) { rest.Places.Add((batch.Instances, 0)); return batch; }
        var (at, times) = rest.Places[n]; if (at == batch.Instances) return batch; if (!at.AsSpan().SequenceEqual(batch.Instances)) { rest.Places[n] = (batch.Instances, 0); return batch; }
        rest.Places[n] = (at, times + 1); return times < 20 ? batch : batch with { Instances = at };
    }

    private static bool Fits(in Batch batch) => batch.Instances.Length > 0 && (Kept.Count == 0 || !Kept.Contains(batch.Instances)) && (batch.Passes & ~RenderPass.Both) == 0 && batch.Mesh is { Stored: null, Ui: null, Impostor: null, VertexRevision: 0 } mesh && mesh.Surface is not (Surface.Foliage or Surface.Water or Surface.Sky or Surface.Smoke) && mesh.IndexCount >= 3 && (!mesh.CpuCopyDropped || Find(mesh) != null);
    private static Net? Find(Mesh mesh) { if (Known.TryGetValue(mesh.VertexIdentity, out var nets)) foreach (var net in nets.All) if (net.Of == mesh.IndexIdentity) return net; return null; }

    // Many heavy things that stand far apart go in groups of neighbours. Arrays that are new in every picture stay as they are.
    private static (Instance[] At, Vector4[]? Data)[]? Parted(in Batch batch)
    {
        if (batch.Instances.Length < 2 || batch.Bounds != null || (long)batch.Mesh.IndexCount / 3 * batch.Instances.Length < Whole) return null;
        // An entry costs the collector time until the next large collection. An array that only one picture has gets none.
        if (!Herds.TryGetValue(batch.Instances, out var herd)) { if (!_waits && !_before.Contains(batch.Instances)) { _met.Add(batch.Instances); return null; } Herds.Add(batch.Instances, herd = new() { Seen = _waits ? 0 : 1, Of = batch.Mesh.VertexIdentity, Data = batch.Data }); }
        if (herd.Of != null && herd.Of != batch.Mesh.VertexIdentity || herd.Seen > 0 && herd.Data != batch.Data) return null;
        (herd.Of, herd.Data) = (batch.Mesh.VertexIdentity, batch.Data); if (herd.Seen++ == 0 && !_waits) return null;
        herd.Groups ??= Neighbours(batch.Instances, batch.Data, batch.Mesh.IndexCount / 3f); return herd.Groups.Length == 1 ? null : herd.Groups;
    }
    private static (Instance[], Vector4[]?)[] Neighbours(Instance[] them, Vector4[]? data, float each)
    {
        var groups = new List<(Instance[], Vector4[]?)>(); Split([.. Enumerable.Range(0, them.Length)], 0); return [.. groups];
        void Split(int[] all, int deep)
        {
            Vector3 low = new(float.MaxValue), high = new(float.MinValue); foreach (int i in all) { var p = them[i].Model.Translation; (low, high) = (Vector3.Min(low, p), Vector3.Max(high, p)); }
            var size = high - low; if (all.Length < 2 || deep >= 4 || each * all.Length < Whole / 4 || size.Length() < 5) { groups.Add(([.. all.Select(i => them[i])], data == null ? null : [.. all.Select(i => data[i])])); return; }
            Func<int, float> way = size.X >= size.Y && size.X >= size.Z ? i => them[i].Model.M41 : size.Z >= size.Y ? i => them[i].Model.M43 : i => them[i].Model.M42;
            var row = all.OrderBy(way).ToArray(); Split(row[..(row.Length / 2)], deep + 1); Split(row[(row.Length / 2)..], deep + 1);
        }
    }

    private static void One(in Batch batch, Vector3 eye, float pixel)
    {
        var mesh = batch.Mesh; bool darkens = (batch.Passes & RenderPass.Shadow) != 0; bool light = mesh.IndexCount / 3 < Least || (long)mesh.IndexCount / 3 * batch.Instances.Length < Worth; if (light && !darkens) { Out.Add(batch); return; }
        // How near is the nearest of them, and how large the largest?
        var blocks = InstanceBlocks.Of(batch); Vector3 low = blocks.Min(0), high = blocks.Max(0); for (int i = 1; i < blocks.Count; i++) (low, high) = (Vector3.Min(low, blocks.Min(i)), Vector3.Max(high, blocks.Max(i)));
        float far = Vector3.Distance(eye, Vector3.Clamp(eye, low, high)), scale = 0; foreach (ref readonly var at in batch.Instances.AsSpan()) scale = MathF.Max(scale, MathF.Max(Row(at.Model.M11, at.Model.M12, at.Model.M13), MathF.Max(Row(at.Model.M21, at.Model.M22, at.Model.M23), Row(at.Model.M31, at.Model.M32, at.Model.M33))));
        if (!(far < 1e6f) || scale <= 0) { Out.Add(batch); return; }
        var net = Find(mesh); if (net == null) { net = Meet(mesh, 12); if (net == null) { Out.Add(batch); return; } }
        // The host still draws what is dropped here into the picture. Close to a lamp even a cord throws a large shadow.
        if (darkens && net.Size * scale * 12 < Lamp(low, high) && net.Size * scale < far * pixel * 1.5f) { if (batch.Passes == RenderPass.Shadow) return; Out.Add(batch with { Passes = RenderPass.Color }); return; }
        if (light || net.Seen++ < 2 && !_waits || mesh.Maps is { Alpha: not AlphaMode.Opaque } or { DoubleSided: true }) { Out.Add(batch); return; }

        // Whatever bends in a shader of its own may leave its box, so it goes as one piece.
        bool cuts = batch.Instances.Length == 1 && batch.Bounds == null && mesh.Skin == null && mesh.Shading?.Shader.Vertex == null && mesh.IndexCount / 3 >= Whole && net.Size * scale > 6;
        if (cuts && !net.Leaves && !mesh.CpuCopyDropped && net.Pieces is not { Length: > 0 }) { net.Cutting ??= new(Cut(mesh.Vertices, mesh.Indices)); if (net.Cutting.Look() is { } cut) (net.Pieces, net.Cutting) = (cut, null); }
        if (!cuts || net.Pieces == null) { net.Pieces ??= cuts || net.Leaves ? null : [new Piece { Order = mesh.Indices, Count = mesh.IndexCount }]; if (net.Pieces == null) { Out.Add(batch); return; } }
        foreach (var piece in net.Pieces)
        {
            var part = batch; float away = far; var order = piece.Order; var (a, b) = (low, high);
            if (cuts && net.Pieces.Length > 1) { (a, b) = Box(piece.Low, piece.High, batch.Instances[0].Model); part = batch with { Bounds = new(a, b) }; away = Vector3.Distance(eye, Vector3.Clamp(eye, a, b)); }
            bool shows = (batch.Passes & RenderPass.Color) != 0; Mesh plain = shows ? Fewer(net, piece, mesh, away * pixel / scale, false) : mesh, dark = darkens ? Fewer(net, piece, mesh, (Math.Clamp(Lamp(a, b) * .045f, .002f, .02f) + away * pixel * 9) / scale, true) : mesh;
            if (dark.IndexCount == 0) { if (shows) Out.Add(part with { Mesh = Over(piece, mesh, plain, 0), Passes = RenderPass.Color }); }
            else if (darkens && dark.IndexCount < plain.IndexCount * .7f && shows) { Out.Add(part with { Mesh = Over(piece, mesh, plain, 0), Passes = RenderPass.Color }); Out.Add(part with { Mesh = Over(piece, mesh, dark, 1), Passes = RenderPass.Shadow }); }
            else Out.Add(part with { Mesh = Over(piece, mesh, shows ? plain : dark, 0) });
        }
    }
    private static Net? Meet(Mesh mesh, int most) { var nets = Known.GetOrCreateValue(mesh.VertexIdentity); if (nets.All.Count >= most) return null; var net = new Net { Of = mesh.IndexIdentity!, Order = mesh.Indices, Size = Extent(mesh.Vertices) }; nets.All.Add(net); return net; }

    // What a net gets that leaves: how coarse its nets for the eye and for shadows are, from .4 cm to 32.
    private static readonly int[] Eye = [3, 6, 8, 10, 12, 14, 16], Lamplight = [4, 6, 8, 10, 13, 16];
    /// <summary>Makes the coarser nets of a mesh that is about to leave the memory, in small steps. Nothing can be made afterwards.</summary>
    /// <param name="coarser">The new nets, which can leave the memory too.</param>
    /// <param name="drawn">The same with the skin and the material of this mesh, as they are drawn.</param>
    public static IEnumerable<bool> Leave(Mesh mesh, List<Mesh> coarser, List<Mesh> drawn)
    {
        if (Never || mesh is not { Stored: null, CpuCopyDropped: false, VertexRevision: 0, IndexCount: >= 3 }) yield break; var net = Find(mesh) ?? Meet(mesh, 64); if (net == null || net.Leaves) yield break; net.Leaves = true;
        if (mesh.IndexCount / 3 >= Least && mesh.Maps is not ({ Alpha: not AlphaMode.Opaque } or { DoubleSided: true }))
        {
            var all = mesh.Vertices; var order = mesh.Indices; Piece[]? pieces = null;
            if (mesh.Skin == null && mesh.Shading?.Shader.Vertex == null && order.Length / 3 >= Whole && net.Size > 6) foreach (var cut in Cut(all, order)) { pieces = cut; yield return true; }
            pieces ??= [new Piece { Order = order, Count = order.Length }]; net.Pieces = pieces; Joint? points = null; foreach (var step in Joined(all, net)) { points = step; yield return true; }
            foreach (var piece in pieces)
            {
                if (piece.Count / 3 >= Least) foreach (bool dark in (bool[])[false, true])
                {
                    var from = piece.Order!; foreach (int level in dark ? Lamplight : Eye)
                    {
                        float cell = Finest * MathF.Pow(2, level * .5f); if (cell > net.Size / (dark ? 8 : 14) * 1.5f) break; uint[] few = from; foreach (var step in Gather(all, from, cell, points!, dark)) { if (step != null) few = step; else yield return true; }
                        // The next one begins with these, which is much less work.
                        if (few == from) continue; from = few; (dark ? piece.Dark : piece.Plain)[level] = few.Length == 0 ? None : new Mesh(all, few); if (few.Length == 0) break;
                    }
                }
                foreach (var made in (Mesh?[])[piece.Own, .. piece.Plain, .. piece.Dark]) if (made != null && made != None) { coarser.Add(made); drawn.Add(mesh.WithTriangles(made)); }
                piece.Order = null;
            }
        }
        net.Order = null;
    }
    // How near is the nearest lamp that reaches it?
    private static float Lamp(Vector3 low, Vector3 high) { float least = 1000; foreach (var (at, range) in Lamps) { float d = Vector3.Distance(at, Vector3.Clamp(at, low, high)); if (d < range) least = MathF.Min(least, d); } return least; }
    private static float Row(float x, float y, float z) => MathF.Sqrt(x * x + y * y + z * z);
    private static Mesh Over(Piece piece, Mesh mesh, Mesh shape, int kind)
    {
        if (shape == mesh) return mesh; ref var last = ref piece.Last[kind]; if (last.From == mesh && last.Over == shape) return last.Made!; last = (mesh, shape, mesh.WithTriangles(shape)); return last.Made!;
    }
    private static float Extent(Vertex[] all) { Vector3 low = new(float.MaxValue), high = new(float.MinValue); foreach (ref readonly var v in all.AsSpan()) (low, high) = (Vector3.Min(low, v.Position), Vector3.Max(high, v.Position)); return (high - low).Length(); }
    private static (Vector3, Vector3) Box(Vector3 low, Vector3 high, in Matrix4x4 at) { Vector3 a = new(float.MaxValue), b = new(float.MinValue); for (int i = 0; i < 8; i++) { var p = Vector3.Transform(new((i & 1) == 0 ? low.X : high.X, (i & 2) == 0 ? low.Y : high.Y, (i & 4) == 0 ? low.Z : high.Z), at); (a, b) = (Vector3.Min(a, p), Vector3.Max(b, p)); } return (a, b); }

    // The triangles that are left when points nearer to each other than this become one.
    private static Mesh Fewer(Net net, Piece piece, Mesh mesh, float cell, bool dark)
    {
        var whole = piece.Own ?? mesh; int level = (int)MathF.Floor(MathF.Log2(MathF.Min(cell, net.Size / (dark ? 8 : 14)) / Finest) * 2); if (level < 0 || piece.Count / 3 < Least) return whole; level = Math.Min(level, Levels - 1); var made = dark ? piece.Dark : piece.Plain;
        if (made[level] == null && !net.Leaves && !mesh.CpuCopyDropped)
        {
            ref var job = ref piece.Making[level + (dark ? Levels : 0)]; job ??= new(Few(net, mesh.Vertices, piece.Order!, Finest * MathF.Pow(2, level * .5f), dark)); if (job.Look() is { } few) { made[level] = few == Same ? whole : few; job = null; }
        }
        // While it is being made, a finer one does.
        for (int l = level; l >= 0; l--) if (made[l] is { } ready) return ready; return whole;
    }

    // Whoever makes a net also puts its triangles in the order that the graphics card likes, or the picture that shows it first would have to.
    private static readonly Mesh Same = new([new()], []);
    private static IEnumerable<Mesh?> Few(Net net, Vertex[] all, uint[] order, float cell, bool dark)
    {
        if (net.Points == null) foreach (var points in Joined(all, net)) { if (points != null) net.Points = points; else yield return null; }
        foreach (var few in Gather(all, order, cell, net.Points!, dark)) if (few == null) yield return null; else { yield return null; var made = few == order ? Same : few.Length == 0 ? None : new Mesh(all, few); if (made != Same && made != None) { if (!Work.Alone) made.Prepare(); else foreach (bool _ in made.PrepareSteps()) yield return null; } yield return made; }
    }

    // Points at one place are one for a shadow. For the picture those with another normal or another place on the cloth are an edge, and edges stay.
    private static IEnumerable<Joint?> Joined(Vertex[] all, Net net)
    {
        var order = net.Order!; int count = all.Length, size = 1024; while (size < count * 2) size *= 2; var same = new int[count]; var edge = new bool[count]; var border = new bool[count]; var table = ArrayPool<int>.Shared.Rent(size);
        for (int i = 0; i < size; i += 65536) { yield return null; Array.Fill(table, -1, i, Math.Min(65536, size - i)); }
        for (int i = 0; i < count; i++) { if (i % 4096 == 0) yield return null; Same(i); }
        void Same(int i)
        {
            ref readonly var v = ref all[i]; int at = v.Position.GetHashCode() & size - 1; while (table[at] >= 0 && all[table[at]].Position != v.Position) at = at + 1 & size - 1; if (table[at] < 0) { table[at] = same[i] = i; return; }
            int f = same[i] = table[at]; if (Vector3.Dot(v.Normal, all[f].Normal) < .97f || Vector2.DistanceSquared(v.UV, all[f].UV) > 1e-6f || v.Color != all[f].Color) edge[f] = true;
        }
        // So do the borders between pieces.
        if (net.Pieces is { Length: > 1 } pieces)
        {
            Array.Clear(table, 0, count);
            for (int p = 0; p < pieces.Length; p++) { yield return null; foreach (uint i in pieces[p].Order!) { int f = same[i]; if (table[f] == 0) table[f] = p + 1; else if (table[f] != p + 1) edge[f] = border[f] = true; } }
        }
        // And so does the rim of a cloth or a plot of snow, or a gap opens to the next one. Round a point in the middle of a net every neighbour is met once on the way out and once on the way in.
        Array.Clear(table, 0, count); void Meet(int a, int b) { table[a] += b * 1640531527 ^ 0x5bd1e995; table[b] -= a * 1640531527 ^ 0x5bd1e995; }
        for (int t = 0; t + 2 < order.Length; t += 3) { if (t % 12288 == 0) yield return null; int a = same[order[t]], b = same[order[t + 1]], c = same[order[t + 2]]; if (a == b || b == c || a == c) continue; Meet(a, b); Meet(b, c); Meet(c, a); }
        for (int i = 0; i < count; i++) if (table[i] != 0) edge[i] = border[i] = true; yield return null;
        // How large is what hangs together with a point? A hair or a feather is a little thing of its own, and a shadow can do without it.
        var head = table; Array.Copy(same, head, count); int Head(int i) { while (head[i] != i) i = head[i] = head[head[i]]; return i; }
        for (int t = 0; t + 2 < order.Length; t += 3) { if (t % 12288 == 0) yield return null; int a = Head((int)order[t]), b = Head((int)order[t + 1]), c = Head((int)order[t + 2]); head[b] = a; head[Head(c)] = a; }
        yield return null; var parts = ArrayPool<int>.Shared.Rent(count); Array.Clear(parts, 0, count); var skin = ArrayPool<float>.Shared.Rent(count); Array.Clear(skin, 0, count); var low = ArrayPool<Vector3>.Shared.Rent(count); var high = ArrayPool<Vector3>.Shared.Rent(count);
        for (int t = 0; t + 2 < order.Length; t += 3) { if (t % 12288 == 0) yield return null; int h = Head((int)order[t]); parts[h]++; skin[h] += Vector3.Cross(all[order[t + 1]].Position - all[order[t]].Position, all[order[t + 2]].Position - all[order[t]].Position).Length() / 2; }
        yield return null; Array.Fill(low, new(float.MaxValue), 0, count); Array.Fill(high, new(float.MinValue), 0, count);
        for (int i = 0; i < count; i++) { if (i % 8192 == 0) yield return null; int h = Head(i); low[h] = Vector3.Min(low[h], all[i].Position); high[h] = Vector3.Max(high[h], all[i].Position); }
        var loose = new float[count]; for (int i = 0; i < count; i++) { if (i % 8192 == 0) yield return null; int h = Head(i); float wide = Vector3.Distance(low[h], high[h]); loose[i] = parts[h] <= 40 && wide > 0 ? MathF.Min(wide, skin[h] / wide * 4) : wide; }
        ArrayPool<int>.Shared.Return(table); ArrayPool<int>.Shared.Return(parts); ArrayPool<float>.Shared.Return(skin); ArrayPool<Vector3>.Shared.Return(low); ArrayPool<Vector3>.Shared.Return(high);
        yield return new(same, edge, border, loose);
    }

    private static IEnumerable<uint[]?> Gather(Vertex[] all, uint[] order, float cell, Joint points, bool dark)
    {
        var (same, edge, border, loose) = points; if (dark) edge = border; var to = ArrayPool<int>.Shared.Rent(all.Length); var cells = ArrayPool<long>.Shared.Rent(all.Length);
        for (int t = 0; t < order.Length; t++) { if (t % 8192 == 0) yield return null; int f = same[order[t]]; to[f] = f; cells[f] = Cell(f); }
        long Cell(int f)
        {
            // Both sides of something thin stay apart, or a leaf would close to nothing. One side of six is enough for that.
            ref readonly var v = ref all[f]; var n = v.Normal; var a = Vector3.Abs(n); int side = dark ? 0 : a.X >= a.Y && a.X >= a.Z ? n.X > 0 ? 0 : 1 : a.Y >= a.Z ? n.Y > 0 ? 2 : 3 : n.Z > 0 ? 4 : 5; var p = v.Position / cell;
            return (((long)MathF.Floor(p.X) & 0xfffff) << 43) | (((long)MathF.Floor(p.Y) & 0xfffff) << 23) | (((long)MathF.Floor(p.Z) & 0xfffff) << 3) | (long)side;
        }
        int Head(int f) { while (to[f] != f) f = to[f] = to[to[f]]; return f; }
        // Only what hangs together becomes one. Folded fingers lie close too, and they open again.
        void Join(uint i, uint j) { int a = same[i], b = same[j]; if (a == b || edge[a] || edge[b] || cells[a] != cells[b]) return; to[Head(b)] = Head(a); }
        for (int t = 0; t + 2 < order.Length; t += 3) { if (t % 12288 == 0) yield return null; Join(order[t], order[t + 1]); Join(order[t + 1], order[t + 2]); Join(order[t + 2], order[t]); }
        uint To(uint i) => edge[same[i]] ? dark ? (uint)same[i] : i : (uint)Head(same[i]);
        var room = ArrayPool<uint>.Shared.Rent(order.Length); int left = 0;
        for (int t = 0; t + 2 < order.Length; t += 3)
        {
            if (t % 12288 == 0) yield return null; if (dark && loose[order[t]] < cell * 4) continue;
            uint a = To(order[t]), b = To(order[t + 1]), c = To(order[t + 2]); if (a == b || b == c || a == c) continue; room[left++] = a; room[left++] = b; room[left++] = c;
        }
        var made = left < order.Length * .75f && (left > 0 || dark) ? room[..left] : order; ArrayPool<uint>.Shared.Return(room); ArrayPool<int>.Shared.Return(to); ArrayPool<long>.Shared.Return(cells); yield return made;
    }

    private static IEnumerable<Piece[]?> Cut(Vertex[] all, uint[] order)
    {
        var made = new List<Piece>(); int count = order.Length / 3; var middle = new Vector3[count]; var these = new int[count];
        for (int t = 0; t < count; t++) { if (t % 4096 == 0) yield return null; these[t] = t; middle[t] = (all[order[t * 3]].Position + all[order[t * 3 + 1]].Position + all[order[t * 3 + 2]].Position) / 3; }
        var open = new Stack<(int From, int Count, int Deep)>(); open.Push((0, count, 0));
        while (open.TryPop(out var part))
        {
            Vector3 low = new(float.MaxValue), high = new(float.MinValue), sum = default; for (int i = 0; i < part.Count; i++) { if (i % 8192 == 0) yield return null; var m = middle[these[part.From + i]]; (low, high) = (Vector3.Min(low, m), Vector3.Max(high, m)); sum += m; }
            var size = high - low; int axis = size.X >= size.Y && size.X >= size.Z ? 0 : size.Z >= size.Y ? 2 : 1, left = part.From, end = part.From + part.Count; float half = sum[axis] / part.Count;
            if (part.Deep < 8 && part.Count >= Whole / 3 && size.Length() >= 2)
            {
                // The order stays as it was on both sides, because neighbours in it share points.
                var right = new List<int>(part.Count / 2); for (int i = part.From; i < end; i++) { if (i % 8192 == 0) yield return null; int t = these[i]; if (middle[t][axis] < half) these[left++] = t; else right.Add(t); } right.CopyTo(these, left);
                if (left > part.From && left < end) { open.Push((left, end - left, part.Deep + 1)); open.Push((part.From, left - part.From, part.Deep + 1)); continue; }
            }
            var own = new uint[part.Count * 3]; Vector3 a = new(float.MaxValue), b = new(float.MinValue); int k = 0;
            for (int n = part.From; n < end; n++) { if (n % 4096 == 0) yield return null; for (int c = 0; c < 3; c++) { uint i = own[k++] = order[these[n] * 3 + c]; a = Vector3.Min(a, all[i].Position); b = Vector3.Max(b, all[i].Position); } }
            var net = new Mesh(all, own); if (!Work.Alone) net.Prepare(); made.Add(new() { Order = own, Count = own.Length, Own = net, Low = a, High = b });
        }
        yield return [.. made];
    }
}
