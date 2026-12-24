using System.Numerics;
using System.Runtime.InteropServices;

namespace Mantis.Rendering;

/// <summary>
/// Geometry that a compute program can trace rays through. Every mesh has a tree over its own triangles, and one more
/// tree covers the placed objects. A moved, added or removed object builds only that last tree again.
/// The arrays are laid out for storage buffers. Triangles carry their average colors, so tracing reads no textures.
/// </summary>
internal sealed class LightScene
{
    public const int TriangleLimit = 1 << 18, ObjectLimit = 1 << 12;

    /// <summary>Leave out the trees, because the graphics card builds its own. Objects then keep the order of the scene.</summary>
    public bool Hardware { get; init; }
    private int MostTriangles => Hardware ? 1 << 23 : TriangleLimit;
    private int MostObjects => Hardware ? 1 << 16 : ObjectLimit;

    public readonly record struct Entry(Batch Batch, Vector3? Albedo = null);

    /// <summary>In the mesh's space. The cross product of the edges points out of the front.</summary>
    [StructLayout(LayoutKind.Sequential)]
    public struct Triangle
    {
        public Vector3 A;
        /// <summary>See <see cref="PackColor"/>.</summary>
        public uint Base;
        public Vector3 E1;
        /// <summary>See <see cref="PackLight"/>.</summary>
        public uint Emissive;
        public Vector3 E2;
        /// <summary>One when both sides reflect light.</summary>
        public uint DoubleSided;
    }

    /// <summary>
    /// The rows of the matrix from the world to the mesh, for column vectors. A ray keeps its distances when its
    /// direction is not normalized again. Root is the first node of the mesh.
    /// </summary>
    [StructLayout(LayoutKind.Sequential)]
    public struct Placed
    {
        public Vector4 X, Y, Z;
        public Vector3 Tint;
        public int Root;
    }

    internal sealed class Part
    {
        public int FirstNode, Nodes, FirstTriangle, Triangles;
        public bool Tinted;
        public long Used;
    }

    private readonly record struct Outline(Vector3 Low, Vector3 High, Vector3 Tint, int Root);
    private readonly record struct Key(Mesh Mesh, Vector3? Albedo);
    private readonly record struct Seen(Mesh Mesh, Instance[] Instances, ulong Revision, Vector3? Albedo);

    private readonly Dictionary<Key, Part> _parts = [];
    private readonly List<Seen> _seen = [], _now = [];
    private readonly BoxTree _tree = new();
    private (Vector3 Min, Vector3 Max, Atlas? Texture) _region;
    private Placed[] _unsorted = [];
    private Vector3[] _low = [], _high = [];
    /// <summary>Per object with <see cref="Hardware"/>: its mesh and the matrix to the world.</summary>
    public Part[] ObjectParts { get; private set; } = [];
    public Matrix4x4[] Models { get; private set; } = [];
    // The objects before the last update, to tell a wall that broke from a crate that rolls.
    private Outline[] _outlines = [], _before = [];
    private int _outlined;
    private readonly Dictionary<Outline, int> _unmatched = [];
    private readonly List<Outline> _gone = [], _new = [];
    private long _update;

    /// <summary>The trees of all meshes. Children and triangles count from the start of the shared arrays.</summary>
    public BoxTree.Node[] MeshNodes { get; private set; } = [];
    public int MeshNodeCount { get; private set; }
    public Triangle[] Triangles { get; private set; } = [];
    public int TriangleCount { get; private set; }
    /// <summary>New meshes go to the end of the arrays. This counts how often earlier ones moved.</summary>
    public int Layout { get; private set; }
    /// <summary>The tree over <see cref="Objects"/>.</summary>
    public ReadOnlySpan<BoxTree.Node> ObjectNodes => _tree.Nodes.AsSpan(0, _tree.NodeCount);
    public Placed[] Objects { get; private set; } = [];
    public int ObjectCount { get; private set; }
    /// <summary>Counts the updates that changed anything.</summary>
    public int Revision { get; private set; }

    /// <summary>
    /// What the last update did. A change is sudden when something at least as large as <see cref="Notable"/> came, left
    /// or jumped.
    /// </summary>
    public LightChange Change { get; private set; }
    /// <summary>The box around what changed.</summary>
    public BatchBounds Changed { get; private set; }
    /// <summary>The area in square meters from which one object can change the light of a room.</summary>
    public float Notable { get; set; } = .5f;

    /// <summary>
    /// Take the objects that touch a box. Returns false when nothing changed since the last call. The caller marks
    /// moving instances through <see cref="DynamicInstances"/>. Other arrays are immutable.
    /// </summary>
    /// <param name="texture">The scene atlas, read by packed material regions and by meshes without a physical material.</param>
    public bool Update(ReadOnlySpan<Entry> entries, Atlas texture, Vector3 min, Vector3 max)
    {
        _now.Clear();
        foreach (ref readonly var entry in entries)
            if (Blocks(entry.Batch))
                _now.Add(new(entry.Batch.Mesh, entry.Batch.Instances, entry.Batch.InstanceRevision, entry.Albedo));
        Change = LightChange.None;
        if (Revision > 0 && _region == (min, max, texture) && CollectionsMarshal.AsSpan(_now).SequenceEqual(CollectionsMarshal.AsSpan(_seen))) return false;
        if (!ReferenceEquals(_region.Texture, texture)) Clear();
        _region = (min, max, texture);
        _update++;
        int count = Place();
        // Meshes that moved in the arrays give their objects new places.
        if (Compact()) count = Place();
        if (!Hardware) _tree.Build(_low.AsSpan(0, count), _high.AsSpan(0, count));
        if (Objects.Length < count) Objects = new Placed[_unsorted.Length];
        for (int i = 0; i < count; i++) Objects[i] = _unsorted[Hardware ? i : _tree.Order[i]];
        ObjectCount = count;
        Compare(count);
        _seen.Clear();
        _seen.AddRange(_now);
        Revision++;
        return true;
    }

    private void Compare(int count)
    {
        (_outlines, _before) = (_before, _outlines);
        int before = _outlined;
        _outlined = count;
        if (_outlines.Length < count) _outlines = new Outline[_unsorted.Length];
        for (int i = 0; i < count; i++) _outlines[i] = new(_low[i], _high[i], _unsorted[i].Tint, _unsorted[i].Root);
        _unmatched.Clear();
        _gone.Clear();
        _new.Clear();
        // Most objects keep their place in the list. Match the others wherever they went.
        for (int i = 0; i < before; i++)
            if (i >= count || _before[i] != _outlines[i]) CollectionsMarshal.GetValueRefOrAddDefault(_unmatched, _before[i], out _)++;
        for (int i = 0; i < count; i++)
        {
            if (i < before && _before[i] == _outlines[i]) continue;
            if (_unmatched.TryGetValue(_outlines[i], out int left) && left > 0) _unmatched[_outlines[i]] = left - 1;
            else _new.Add(_outlines[i]);
        }
        foreach (var (outline, left) in _unmatched)
            for (int i = 0; i < left; i++) _gone.Add(outline);
        if (_gone.Count + _new.Count == 0) return;
        Change = LightChange.Gradual;
        Vector3 low = new(float.PositiveInfinity), high = new(float.NegativeInfinity);
        foreach (var list in (ReadOnlySpan<List<Outline>>)[_gone, _new])
            foreach (var outline in list) (low, high) = (Vector3.Min(low, outline.Low), Vector3.Max(high, outline.High));
        Changed = new(low, high);
        foreach (var outline in _gone)
            if (Large(outline) && !Near(outline, _new)) { Change = LightChange.Sudden; return; }
        foreach (var outline in _new)
            if (Large(outline) && !Near(outline, _gone)) { Change = LightChange.Sudden; return; }

        bool Large(in Outline o)
        {
            var e = o.High - o.Low;
            return MathF.Max(e.X * e.Y, MathF.Max(e.Y * e.Z, e.Z * e.X)) >= Notable;
        }

        // Whether it only moved or turned a little.
        static bool Near(in Outline o, List<Outline> others)
        {
            var size = o.High - o.Low;
            float reach = .25f * MathF.Max(size.X, MathF.Max(size.Y, size.Z));
            foreach (ref readonly var other in CollectionsMarshal.AsSpan(others))
                if (other.Root == o.Root && other.Tint == o.Tint && Vector3.Distance(other.Low, o.Low) <= reach && Vector3.Distance(other.High, o.High) <= reach)
                    return true;
            return false;
        }
    }

    // List the objects in the box and the meshes they need.
    private int Place()
    {
        var (min, max, texture) = _region;
        int count = 0;
        foreach (var (mesh, instances, _, albedo) in _now)
        {
            var (center, radius) = InstanceBlocks.LocalBounds(mesh);
            Part? part = null;
            foreach (ref readonly var instance in instances.AsSpan())
            {
                var m = instance.Model;
                var c = Vector3.Transform(center, m);
                var r = Vector3.Abs(new(m.M11, m.M12, m.M13)) * radius.X + Vector3.Abs(new(m.M21, m.M22, m.M23)) * radius.Y
                    + Vector3.Abs(new(m.M31, m.M32, m.M33)) * radius.Z;
                r += (Vector3.Abs(c) + r) * 1e-5f + new Vector3(1e-5f);
                Vector3 low = c - r, high = c + r;
                // Written so that a position that is not finite stays out.
                if (!(low.X <= max.X && low.Y <= max.Y && low.Z <= max.Z && high.X >= min.X && high.Y >= min.Y && high.Z >= min.Z)) continue;
                if (!Matrix4x4.Invert(m, out var inverse)) continue;
                if (count == MostObjects)
                    throw new ArgumentException($"Live light traces at most {MostObjects} objects. Shrink its box or give it simpler geometry.");
                if (part == null)
                {
                    part = PartOf(new(mesh, albedo), texture!);
                    if (part.Triangles == 0) break;
                }
                if (count == _unsorted.Length)
                {
                    int size = Math.Max(64, 2 * count);
                    Array.Resize(ref _unsorted, size);
                    Array.Resize(ref _low, size);
                    Array.Resize(ref _high, size);
                    if (Hardware)
                    {
                        var (parts, models) = (ObjectParts, Models);
                        Array.Resize(ref parts, size);
                        Array.Resize(ref models, size);
                        (ObjectParts, Models) = (parts, models);
                    }
                }
                (_low[count], _high[count]) = (low, high);
                if (Hardware) (ObjectParts[count], Models[count]) = (part, m);
                _unsorted[count++] = new()
                {
                    X = new(inverse.M11, inverse.M21, inverse.M31, inverse.M41),
                    Y = new(inverse.M12, inverse.M22, inverse.M32, inverse.M42),
                    Z = new(inverse.M13, inverse.M23, inverse.M33, inverse.M43),
                    Tint = part.Tinted ? new(instance.Color.X, instance.Color.Y, instance.Color.Z) : Vector3.One,
                    Root = Hardware ? part.FirstTriangle : part.FirstNode
                };
            }
        }
        return count;
    }

    /// <summary>Opaque surfaces that cast shadows, as in a <see cref="LightBake"/>, unless their vertices change.</summary>
    public static bool Blocks(in Batch batch) =>
        (batch.Passes & RenderPass.Both) == RenderPass.Both && batch.Instances is { Length: > 0 }
        && batch.Mesh is { IndexCount: > 0, Skin: null, Ui: null, Impostor: null, VertexRevision: 0, CpuCopyReadable: true } mesh
        && mesh.Surface is not (Surface.Sky or Surface.Smoke or Surface.Water);

    private void Clear()
    {
        _parts.Clear();
        MeshNodeCount = TriangleCount = 0;
        Layout++;
    }

    // Drop the meshes that left once they hold most of the triangles.
    private bool Compact()
    {
        int live = 0;
        foreach (var part in _parts.Values)
            if (part.Used == _update) live += part.Triangles;
        if (live > MostTriangles)
            throw new ArgumentException($"Live light traces meshes with {live} triangles together, more than {MostTriangles}. " +
                "Shrink its box or give it simpler geometry.");
        if (TriangleCount - live <= Math.Max(4096, live)) return false;
        var (nodes, triangles) = (MeshNodes, Triangles);
        var kept = _parts.Where(p => p.Value.Used == _update).OrderBy(p => p.Value.FirstTriangle).ToArray();
        Clear();
        foreach (var (key, part) in kept)
        {
            // Both arrays keep their order, so parts only move toward the start.
            int nodeShift = MeshNodeCount - part.FirstNode, triangleShift = TriangleCount - part.FirstTriangle;
            triangles.AsSpan(part.FirstTriangle, part.Triangles).CopyTo(triangles.AsSpan(TriangleCount));
            for (int i = 0; i < part.Nodes; i++)
            {
                var node = nodes[part.FirstNode + i];
                node.First += node.Count > 0 ? triangleShift : nodeShift;
                nodes[MeshNodeCount + i] = node;
            }
            (part.FirstNode, part.FirstTriangle) = (MeshNodeCount, TriangleCount);
            MeshNodeCount += part.Nodes;
            TriangleCount += part.Triangles;
            _parts.Add(key, part);
        }
        return true;
    }

    private Part PartOf(Key key, Atlas texture)
    {
        if (_parts.TryGetValue(key, out var part))
        {
            part.Used = _update;
            return part;
        }
        var mesh = key.Mesh;
        if (mesh.IndexCount / 3 > MostTriangles)
            throw new ArgumentException($"Live light traces at most {MostTriangles} triangles, and one mesh has {mesh.IndexCount / 3}. Give it simpler geometry.");
        var (vertices, indices) = (mesh.Vertices, mesh.Indices);
        // A mesh without a CPU copy loads its arrays for each read, and averaging colors reads them often.
        if (mesh.CpuCopyDropped)
            mesh = new(vertices, indices) { Surface = mesh.Surface, Material = mesh.Shading == null ? mesh.Material : null, Shading = mesh.Shading, Maps = mesh.Maps, Uv1 = mesh.Uv1 };
        var look = LightTracer.LookOf(mesh, key.Albedo, texture);
        int total = indices.Length / 3, count = 0;
        var found = new Triangle[total];
        var (low, high) = (new Vector3[total], new Vector3[total]);
        for (int t = 0; t < total; t++)
        {
            Vertex a = vertices[indices[3 * t]], b = vertices[indices[3 * t + 1]], c = vertices[indices[3 * t + 2]];
            Vector3 e1 = b.Position - a.Position, e2 = c.Position - a.Position, normal = Vector3.Cross(e1, e2);
            if (!(normal.LengthSquared() > 0)) continue;
            if (Vector3.Dot(normal, a.Normal + b.Normal + c.Normal) < 0) (e1, e2) = (e2, e1);
            if (!Average(look, t, total, out var color, out var glow)) continue;
            BoxTree.Enclose(a.Position, b.Position, c.Position, out low[count], out high[count]);
            found[count++] = new()
            {
                A = a.Position, E1 = e1, E2 = e2, Base = PackColor(color), Emissive = PackLight(glow), DoubleSided = look.DoubleSided ? 1u : 0
            };
        }
        var tree = new BoxTree();
        if (!Hardware) tree.Build(low.AsSpan(0, count), high.AsSpan(0, count));
        part = new()
        {
            FirstNode = MeshNodeCount, Nodes = tree.NodeCount, FirstTriangle = TriangleCount, Triangles = count,
            Tinted = !look.Fixed && mesh.Shading == null, Used = _update
        };
        MeshNodes = Room(MeshNodes, MeshNodeCount, part.Nodes);
        Triangles = Room(Triangles, TriangleCount, count);
        for (int i = 0; i < part.Nodes; i++)
        {
            var node = tree.Nodes[i];
            node.First += node.Count > 0 ? part.FirstTriangle : part.FirstNode;
            MeshNodes[MeshNodeCount++] = node;
        }
        for (int i = 0; i < count; i++) Triangles[TriangleCount++] = found[Hardware ? i : tree.Order[i]];
        _parts.Add(key, part);
        return part;

        static T[] Room<T>(T[] array, int used, int more)
        {
            if (used + more > array.Length) Array.Resize(ref array, Math.Max(used + more, 2 * array.Length));
            return array;
        }
    }

    // The mean over equal parts of a triangle. False for a cutout that is mostly hole.
    private static bool Average(LightTracer.Look look, int triangle, int triangles, out Vector3 color, out Vector3 glow)
    {
        // Large models have small triangles, which need fewer samples.
        int n = look is { ColorMap: null, GlowMap: null, Color: null, Glow: null } ? 1 : triangles <= 1024 ? 16 : 4, covered = 0;
        (color, glow) = (default, default);
        for (int i = 0; i < n; i++)
            for (int j = 0; i + j < n; j++)
                for (int half = 1; half <= (i + j < n - 1 ? 2 : 1); half++)
                {
                    float u = (i + half / 3f) / n, v = (j + half / 3f) / n;
                    if (look.Mask && LightTracer.Alpha(look, triangle, u, v) < look.Cutoff) continue;
                    var (c, g) = LightTracer.Color(look, triangle, u, v);
                    color += c;
                    glow += g;
                    covered++;
                }
        if (covered * 2 < n * n) return false;
        color /= covered;
        glow /= covered;
        return true;
    }

    /// <summary>Square roots in 11, 11 and 10 bits, which keep dark colors apart.</summary>
    internal static uint PackColor(Vector3 c)
    {
        c = Vector3.SquareRoot(Vector3.Clamp(c, Vector3.Zero, Vector3.One));
        return (uint)(c.X * 2047 + .5f) | (uint)(c.Y * 2047 + .5f) << 11 | (uint)(c.Z * 1023 + .5f) << 22;
    }

    /// <summary>Nine bits for each channel and a shared exponent, as in the texture format RGB9E5.</summary>
    internal static uint PackLight(Vector3 c)
    {
        c = Vector3.Clamp(c, Vector3.Zero, new Vector3(65408));
        float most = MathF.Max(c.X, MathF.Max(c.Y, c.Z));
        if (!(most > 0)) return 0;
        int exponent = Math.Max(-16, (int)MathF.Floor(MathF.Log2(most))) + 16;
        float scale = MathF.ScaleB(1, 24 - exponent);
        if ((int)(most * scale + .5f) == 512)
        {
            exponent++;
            scale /= 2;
        }
        return (uint)(c.X * scale + .5f) | (uint)(c.Y * scale + .5f) << 9 | (uint)(c.Z * scale + .5f) << 18 | (uint)exponent << 27;
    }
}
