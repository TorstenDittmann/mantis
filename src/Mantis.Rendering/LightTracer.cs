using System.Numerics;
using System.Runtime.InteropServices;
using System.Security.Cryptography;

namespace Mantis.Rendering;

/// <summary>
/// Triangles, materials and lights of a light bake. A query's answer depends only on the content near its
/// ray, never on the order of batches or the shape of the tree, so partial rebakes match full ones.
/// </summary>
internal sealed class LightTracer
{
    /// <summary>One instance of one batch, or one light. Key hashes everything that shapes its light.</summary>
    public readonly record struct Content(UInt128 Key, Vector3 Min, Vector3 Max, bool Light = false);

    public sealed class Item
    {
        public required int Entry, Instance, FirstTriangle;
        public required Content Content;
        public required Matrix4x4 Model, NormalMatrix;
        public required Look Look;
    }

    public sealed class Look
    {
        public required Mesh Mesh;
        public Vector3 Base, Emissive;
        public float Alpha = 1, Cutoff;
        public bool DoubleSided, Mask, Fixed;
        public Atlas? Color, Glow;
        public TextureMap? ColorMap, GlowMap;
        public Vector4? Region;
        public required UInt128 Hash;
    }

    private struct Node { public Vector3 Min; public int First; public Vector3 Max; public int Count; }
    private struct Triangle { public Vector3 A, E1, E2; public int Item, Index; }

    public struct Hit { public float T, U, V; public int Triangle; public bool Back; }

    public List<Item> Items { get; } = [];
    public List<Content> Contents { get; } = [];
    public Vector3 Min { get; private set; } = new(float.PositiveInfinity);
    public Vector3 Max { get; private set; } = new(float.NegativeInfinity);
    public int TriangleCount => _triangles.Length;
    private Triangle[] _triangles = [];
    private Vector3[] _normals = [];
    private int[] _rank = [];
    private Node[] _nodes = [];
    private int _nodeCount;
    private readonly (LocalLight Light, Vector3 Axis, float Inner, float Outer)[] _lights;
    private readonly Vector3 _sun, _sunLight;
    private readonly EnvironmentLighting? _environment;
    private readonly float _sin, _cos;

    public LightTracer(LightBake bake, CancellationToken token)
    {
        _sun = bake.Sun == Vector3.Zero ? default : Vector3.Normalize(bake.Sun);
        _sunLight = bake.SunLight;
        _environment = bake.Environment;
        (_sin, _cos) = MathF.SinCos(bake.Environment?.Rotation ?? 0);

        var looks = new Dictionary<(Mesh, Vector3?), Look>();
        var hashes = new Dictionary<object, UInt128>(ReferenceEqualityComparer.Instance);
        int total = 0;
        foreach (var (batch, _, _) in bake.Entries) total = checked(total + batch.Mesh.Indices.Length / 3 * batch.Instances.Length);
        _triangles = new Triangle[total];
        _normals = new Vector3[total];
        int at = 0;
        for (int e = 0; e < bake.Entries.Count; e++)
        {
            token.ThrowIfCancellationRequested();
            var (batch, _, albedo) = bake.Entries[e];
            var mesh = batch.Mesh;
            if (mesh.Indices.Length == 0) continue;
            if (!looks.TryGetValue((mesh, albedo), out var look))
                looks.Add((mesh, albedo), look = MakeLook(bake, mesh, albedo, hashes));
            for (int i = 0; i < batch.Instances.Length; i++)
            {
                var instance = batch.Instances[i];
                var m = instance.Model;
                var normal = Matrix4x4.Invert(m, out var inverse) ? Matrix4x4.Transpose(inverse) : m;
                Vector3 low = new(float.PositiveInfinity), high = new(float.NegativeInfinity);
                int first = at;
                for (int t = 0; t < mesh.Indices.Length; t += 3)
                {
                    Vertex va = mesh.Vertices[mesh.Indices[t]], vb = mesh.Vertices[mesh.Indices[t + 1]], vc = mesh.Vertices[mesh.Indices[t + 2]];
                    Vector3 a = Vector3.Transform(va.Position, m), b = Vector3.Transform(vb.Position, m), c = Vector3.Transform(vc.Position, m);
                    if (!float.IsFinite((a + b + c).LengthSquared()))
                        throw new ArgumentException($"Light bake '{bake.Id}': an instance has a position that is not finite.");
                    low = Vector3.Min(low, Vector3.Min(a, Vector3.Min(b, c)));
                    high = Vector3.Max(high, Vector3.Max(a, Vector3.Max(b, c)));
                    var cross = Vector3.Cross(b - a, c - a);
                    float length = cross.Length();
                    var n = length > 0 ? cross / length : Vector3.Zero;
                    var shading = Vector3.TransformNormal(va.Normal + vb.Normal + vc.Normal, normal);
                    _normals[at] = Vector3.Dot(n, shading) < 0 ? -n : n;
                    _triangles[at++] = new() { A = a, E1 = b - a, E2 = c - a, Item = Items.Count, Index = t / 3 };
                }
                var content = new Content(Hash(look.Hash, MemoryMarshal.AsBytes(new ReadOnlySpan<Instance>(in instance))), low, high);
                Contents.Add(content);
                Items.Add(new()
                {
                    Entry = e, Instance = i, FirstTriangle = first, Content = content, Model = m, NormalMatrix = normal,
                    Look = Tint(look, instance.Color, mesh)
                });
                Min = Vector3.Min(Min, low);
                Max = Vector3.Max(Max, high);
            }
        }
        // Ties between coincident faces follow content, so an unrelated edit cannot flip them.
        var order = Enumerable.Range(0, Items.Count).OrderBy(i => Items[i].Content.Key).ToArray();
        _rank = new int[Items.Count];
        for (int i = 0; i < order.Length; i++) _rank[order[i]] = i;

        var lights = new List<(UInt128 Key, LocalLight Light)>();
        foreach (var light in bake.LocalLights)
        {
            if (light.Intensity == Vector3.Zero) continue;
            using var hash = new Hasher();
            hash.Add(light.Position).Add(light.Intensity).Add(light.Range).Add(light.IsSpot ? 1 : 0)
                .Add(light.Direction).Add(light.InnerAngle).Add(light.OuterAngle);
            var key = hash.Finish();
            lights.Add((key, light));
            Contents.Add(new(key, light.Position - new Vector3(light.Range), light.Position + new Vector3(light.Range), true));
        }
        lights.Sort((a, b) => a.Key.CompareTo(b.Key));
        _lights = [.. lights.Select(l => (l.Light, l.Light.IsSpot ? Vector3.Normalize(l.Light.Direction) : default,
            MathF.Cos(l.Light.InnerAngle), MathF.Cos(l.Light.OuterAngle)))];
        Build(token);
    }

    // Instance color multiplies the base color, except in project surfaces, which decide for themselves.
    private static Look Tint(Look look, Vector4 color, Mesh mesh) => look.Fixed || mesh.Shading != null || color == Vector4.One ? look : new()
    {
        Mesh = look.Mesh, Base = look.Base * new Vector3(color.X, color.Y, color.Z), Alpha = look.Alpha * color.W, Emissive = look.Emissive,
        Cutoff = look.Cutoff, DoubleSided = look.DoubleSided, Mask = look.Mask, Color = look.Color, Glow = look.Glow, ColorMap = look.ColorMap,
        GlowMap = look.GlowMap, Region = look.Region, Hash = look.Hash
    };

    private static Look MakeLook(LightBake bake, Mesh mesh, Vector3? albedo, Dictionary<object, UInt128> hashes)
    {
        var material = mesh.Material;
        var maps = mesh.Maps;
        var region = material?.Region;
        using var hash = new Hasher();
        hash.Add(Of(mesh.Vertices, MemoryMarshal.AsBytes(mesh.Vertices.AsSpan()), hashes))
            .Add(Of(mesh.Indices, MemoryMarshal.AsBytes(mesh.Indices.AsSpan()), hashes))
            .Add(material?.BaseColor ?? Vector4.One).Add(material?.Emissive ?? default).Add(material == null ? 0 : 1)
            .Add(region ?? default).Add(region.HasValue ? 1 : 0).Add(albedo ?? new Vector3(-1)).Add(mesh.Shading == null ? 0 : 1);
        if (mesh.Uv1 != null) hash.Add(Of(mesh.Uv1, MemoryMarshal.AsBytes(mesh.Uv1.AsSpan()), hashes));
        // Prepared images decode to the same pixels everywhere, and hashing them once per bake is cheap next to tracing.
        if (region.HasValue || material == null) hash.Add(Of(bake.Texture, bake.Texture.Pixels, hashes)).Add(bake.Texture.Width);
        TextureMap? color = maps?.BaseColor, glow = maps?.Emissive;
        foreach (var map in new[] { color, glow })
            if (map == null) hash.Add(-1);
            else hash.Add(Of(map.Image, map.Image.Pixels, hashes)).Add(map.Image.Width).Add(map.TexCoord).Add(map.WrapS).Add(map.WrapT);
        bool foliage = material == null && mesh.Surface == Surface.Foliage;
        hash.Add(maps == null ? 0 : 1 + (int)maps.Alpha + (maps.DoubleSided ? 8 : 0)).Add(maps?.Cutoff ?? 0).Add(foliage ? 1 : 0);
        var b = material?.BaseColor ?? Vector4.One;
        return new()
        {
            Mesh = mesh, Hash = hash.Finish(), Fixed = albedo.HasValue, Region = region,
            Base = albedo ?? new Vector3(b.X, b.Y, b.Z), Alpha = b.W, Emissive = material?.Emissive ?? default,
            DoubleSided = maps?.DoubleSided == true || foliage, Mask = maps?.Alpha == AlphaMode.Mask, Cutoff = maps?.Cutoff ?? 0,
            ColorMap = color, GlowMap = glow, Color = region.HasValue || material == null ? bake.Texture : null,
            Glow = region.HasValue ? bake.Texture : null
        };
    }

    private static UInt128 Of(object source, ReadOnlySpan<byte> bytes, Dictionary<object, UInt128> hashes)
    {
        if (!hashes.TryGetValue(source, out var value)) hashes.Add(source, value = Hash(0, bytes));
        return value;
    }

    public static UInt128 Hash(UInt128 seed, ReadOnlySpan<byte> bytes)
    {
        using var hash = new Hasher();
        return hash.Add(seed).Bytes(bytes).Finish();
    }

    /// <summary>Little-endian SHA-256 over values, cut to 128 bits.</summary>
    public sealed class Hasher : IDisposable
    {
        private readonly IncrementalHash _hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        public Hasher Bytes(ReadOnlySpan<byte> bytes) { _hash.AppendData(bytes); return this; }
        public Hasher Add<T>(T value) where T : unmanaged => Bytes(MemoryMarshal.AsBytes(new ReadOnlySpan<T>(in value)));
        public UInt128 Finish() => MemoryMarshal.Read<UInt128>(_hash.GetHashAndReset());
        public void Dispose() => _hash.Dispose();
    }

    // A binned surface-area tree over triangle boxes.
    private void Build(CancellationToken token)
    {
        int count = _triangles.Length;
        _nodes = new Node[Math.Max(1, 2 * count)];
        _nodeCount = 1;
        if (count == 0) return;
        var low = new Vector3[count];
        var high = new Vector3[count];
        for (int i = 0; i < count; i++)
        {
            ref var t = ref _triangles[i];
            Vector3 b = t.A + t.E1, c = t.A + t.E2;
            // Wide enough that rounding in the box test never hides a face the triangle test would hit.
            var margin = Vector3.Max(Vector3.Abs(t.A), Vector3.Max(Vector3.Abs(b), Vector3.Abs(c))) * 1e-5f + new Vector3(1e-5f);
            low[i] = Vector3.Min(t.A, Vector3.Min(b, c)) - margin;
            high[i] = Vector3.Max(t.A, Vector3.Max(b, c)) + margin;
        }
        var order = new int[count];
        for (int i = 0; i < count; i++) order[i] = i;
        var stack = new Stack<int>();
        _nodes[0] = Bound(0, count);
        stack.Push(0);
        const int bins = 12;
        Span<int> counts = stackalloc int[bins];
        Span<Vector3> mins = stackalloc Vector3[bins], maxs = stackalloc Vector3[bins];
        Span<float> right = stackalloc float[bins];
        while (stack.TryPop(out int index))
        {
            token.ThrowIfCancellationRequested();
            var node = _nodes[index];
            if (node.Count <= 4) continue;
            Vector3 cmin = new(float.PositiveInfinity), cmax = new(float.NegativeInfinity);
            for (int i = node.First; i < node.First + node.Count; i++)
            {
                var c = low[order[i]] + high[order[i]];
                cmin = Vector3.Min(cmin, c);
                cmax = Vector3.Max(cmax, c);
            }
            var extent = cmax - cmin;
            int axis = extent.X >= extent.Y && extent.X >= extent.Z ? 0 : extent.Y >= extent.Z ? 1 : 2;
            int middle = node.First + node.Count / 2;
            if (extent[axis] > 0)
            {
                float scale = bins * .9999f / extent[axis];
                counts.Clear();
                mins.Fill(new(float.PositiveInfinity));
                maxs.Fill(new(float.NegativeInfinity));
                for (int i = node.First; i < node.First + node.Count; i++)
                {
                    int id = order[i], bin = (int)((low[id][axis] + high[id][axis] - cmin[axis]) * scale);
                    counts[bin]++;
                    mins[bin] = Vector3.Min(mins[bin], low[id]);
                    maxs[bin] = Vector3.Max(maxs[bin], high[id]);
                }
                Vector3 a = new(float.PositiveInfinity), b = new(float.NegativeInfinity);
                int n = 0;
                for (int i = bins - 1; i > 0; i--)
                {
                    a = Vector3.Min(a, mins[i]);
                    b = Vector3.Max(b, maxs[i]);
                    right[i] = (n += counts[i]) * Area(a, b);
                }
                (a, b, n) = (new(float.PositiveInfinity), new(float.NegativeInfinity), 0);
                float best = float.PositiveInfinity;
                int split = -1;
                for (int i = 0; i < bins - 1; i++)
                {
                    a = Vector3.Min(a, mins[i]);
                    b = Vector3.Max(b, maxs[i]);
                    n += counts[i];
                    float cost = n * Area(a, b) + right[i + 1];
                    if (n > 0 && n < node.Count && cost < best) (best, split) = (cost, i);
                }
                if (split >= 0)
                {
                    int l = node.First, r = node.First + node.Count - 1;
                    while (l <= r)
                    {
                        int id = order[l];
                        if ((int)((low[id][axis] + high[id][axis] - cmin[axis]) * scale) <= split) l++;
                        else (order[l], order[r]) = (order[r--], order[l]);
                    }
                    middle = l;
                }
            }
            int left = _nodeCount;
            _nodeCount += 2;
            _nodes[left] = Bound(node.First, middle - node.First);
            _nodes[left + 1] = Bound(middle, node.First + node.Count - middle);
            _nodes[index].First = left;
            _nodes[index].Count = 0;
            stack.Push(left);
            stack.Push(left + 1);
        }
        var triangles = new Triangle[count];
        var normals = new Vector3[count];
        for (int i = 0; i < count; i++) (triangles[i], normals[i]) = (_triangles[order[i]], _normals[order[i]]);
        (_triangles, _normals) = (triangles, normals);

        Node Bound(int first, int n)
        {
            Vector3 a = new(float.PositiveInfinity), b = new(float.NegativeInfinity);
            for (int i = first; i < first + n; i++)
            {
                a = Vector3.Min(a, low[order[i]]);
                b = Vector3.Max(b, high[order[i]]);
            }
            return new() { Min = a, Max = b, First = first, Count = n };
        }

        static float Area(Vector3 a, Vector3 b)
        {
            var d = b - a;
            return d.X < 0 ? 0 : d.X * d.Y + d.Y * d.Z + d.Z * d.X;
        }
    }

    /// <summary>The nearest hit, or with <paramref name="any"/> some hit, before <paramref name="limit"/>.</summary>
    public bool Trace(Vector3 origin, Vector3 direction, float limit, bool any, out Hit hit)
    {
        hit = new() { T = limit, Triangle = -1 };
        if (_triangles.Length == 0) return false;
        var inverse = new Vector3(Reciprocal(direction.X), Reciprocal(direction.Y), Reciprocal(direction.Z));
        Span<(int Node, float T)> stack = stackalloc (int, float)[96];
        int depth = 0;
        int current = 0;
        if (!Box(_nodes[0], origin, inverse, limit, out _)) return false;
        while (true)
        {
            ref readonly var node = ref _nodes[current];
            if (node.Count > 0)
            {
                for (int i = node.First; i < node.First + node.Count; i++)
                    if (Test(i, origin, direction, ref hit) && any) return true;
            }
            else
            {
                bool l = Box(_nodes[node.First], origin, inverse, hit.T, out float tl);
                bool r = Box(_nodes[node.First + 1], origin, inverse, hit.T, out float tr);
                if (l && r)
                {
                    bool near = tl <= tr;
                    stack[depth++] = near ? (node.First + 1, tr) : (node.First, tl);
                    current = near ? node.First : node.First + 1;
                    continue;
                }
                if (l || r)
                {
                    current = l ? node.First : node.First + 1;
                    continue;
                }
            }
            do
            {
                if (depth == 0) return hit.Triangle >= 0;
                (current, float t) = stack[--depth];
                if (t <= Reach(hit.T)) break;
            } while (true);
        }

        static float Reciprocal(float d) => MathF.Abs(d) < 1e-20f ? 1e20f : 1 / d;
    }

    // Visit boxes slightly beyond the best hit, so equal distances always meet the tie rule.
    private static float Reach(float t) => t * 1.00001f + 1e-5f;

    private static bool Box(in Node node, Vector3 origin, Vector3 inverse, float limit, out float near)
    {
        Vector3 a = (node.Min - origin) * inverse, b = (node.Max - origin) * inverse;
        Vector3 low = Vector3.Min(a, b), high = Vector3.Max(a, b);
        near = MathF.Max(0, MathF.Max(low.X, MathF.Max(low.Y, low.Z)));
        return near <= MathF.Min(high.X, MathF.Min(high.Y, high.Z)) * 1.00001f && near <= Reach(limit);
    }

    private bool Test(int i, Vector3 origin, Vector3 direction, ref Hit hit)
    {
        ref readonly var tri = ref _triangles[i];
        var p = Vector3.Cross(direction, tri.E2);
        float det = Vector3.Dot(tri.E1, p);
        if (MathF.Abs(det) < 1e-20f) return false;
        float inv = 1 / det;
        var s = origin - tri.A;
        float u = Vector3.Dot(s, p) * inv;
        if (!(u >= -1e-6f && u <= 1 + 1e-6f)) return false;
        var q = Vector3.Cross(s, tri.E1);
        float v = Vector3.Dot(direction, q) * inv;
        if (!(v >= -1e-6f && u + v <= 1 + 1e-6f)) return false;
        float t = Vector3.Dot(tri.E2, q) * inv;
        if (!(t > 1e-5f) || t > hit.T) return false;
        if (t == hit.T)
        {
            if (hit.Triangle < 0) return false;
            ref readonly var other = ref _triangles[hit.Triangle];
            int a = _rank[tri.Item], b = _rank[other.Item];
            if (a > b || a == b && tri.Index > other.Index) return false;
        }
        var look = Items[tri.Item].Look;
        if (look.Mask && Alpha(look, tri.Index, u, v) < look.Cutoff) return false;
        hit = new() { T = t, U = u, V = v, Triangle = i, Back = Vector3.Dot(_normals[i], direction) > 0 };
        return true;
    }

    private static Vector2 Uv(Look look, int index, float u, float v, int set)
    {
        var mesh = look.Mesh;
        uint a = mesh.Indices[3 * index], b = mesh.Indices[3 * index + 1], c = mesh.Indices[3 * index + 2];
        return set == 1 && mesh.Uv1 is { } uv
            ? uv[a] * (1 - u - v) + uv[b] * u + uv[c] * v
            : mesh.Vertices[a].UV * (1 - u - v) + mesh.Vertices[b].UV * u + mesh.Vertices[c].UV * v;
    }

    private static float Alpha(Look look, int index, float u, float v)
    {
        var mesh = look.Mesh;
        float a = look.Alpha * (mesh.Vertices[mesh.Indices[3 * index]].Color.W * (1 - u - v)
            + mesh.Vertices[mesh.Indices[3 * index + 1]].Color.W * u + mesh.Vertices[mesh.Indices[3 * index + 2]].Color.W * v);
        return look.ColorMap is { } map ? a * Texel(map, Uv(look, index, u, v, map.TexCoord)).W : a;
    }

    /// <summary>What a path finds at a hit. The normal faces the ray's origin on double-sided surfaces.</summary>
    public (Vector3 Albedo, Vector3 Emissive, Vector3 Normal) Shade(in Hit hit)
    {
        ref readonly var tri = ref _triangles[hit.Triangle];
        var look = Items[tri.Item].Look;
        var normal = hit.Back ? -_normals[hit.Triangle] : _normals[hit.Triangle];
        // The hidden side of a closed or single-sided surface absorbs light.
        if (hit.Back && !look.DoubleSided) return (default, default, normal);
        var color = look.Base;
        var glow = look.Emissive;
        if (!look.Fixed)
        {
            var mesh = look.Mesh;
            uint a = mesh.Indices[3 * tri.Index], b = mesh.Indices[3 * tri.Index + 1], c = mesh.Indices[3 * tri.Index + 2];
            var tint = mesh.Vertices[a].Color * (1 - hit.U - hit.V) + mesh.Vertices[b].Color * hit.U + mesh.Vertices[c].Color * hit.V;
            color *= new Vector3(tint.X, tint.Y, tint.Z);
            if (look.ColorMap is { } map) color *= Linear(Texel(map, Uv(look, tri.Index, hit.U, hit.V, map.TexCoord)));
            else if (look.Color is { } atlas) color *= Linear(Region(atlas, look.Region, Uv(look, tri.Index, hit.U, hit.V, 0), 0));
        }
        if (glow != Vector3.Zero)
        {
            if (look.GlowMap is { } map) glow *= Linear(Texel(map, Uv(look, tri.Index, hit.U, hit.V, map.TexCoord)));
            else if (look.Glow is { } atlas) glow *= Linear(Region(atlas, look.Region, Uv(look, tri.Index, hit.U, hit.V, 0), 3));
        }
        // Real surfaces keep some light. The cap also makes paths in a white room end.
        return (Vector3.Clamp(color, Vector3.Zero, new Vector3(.95f)), glow, normal);
    }

    private static Vector4 Texel(TextureMap map, Vector2 uv) =>
        Fetch(map.Image, Wrap(uv.X, map.WrapS, map.Image.Width), Wrap(uv.Y, map.WrapT, map.Image.Height));

    private static int Wrap(float x, int mode, int size)
    {
        if (mode == 33071) x = Math.Clamp(x, 0, 1);
        else if (mode == 33648) { x = MathF.Abs(x) % 2; if (x > 1) x = 2 - x; }
        else x -= MathF.Floor(x);
        return Math.Clamp((int)(x * size), 0, size - 1);
    }

    // Packed regions hold color, normal, metallic-roughness and emissive quadrants.
    private static Vector4 Region(Atlas atlas, Vector4? region, Vector2 uv, int quadrant)
    {
        uv = Vector2.Clamp(uv, Vector2.Zero, Vector2.One);
        if (region is { } r)
            uv = new Vector2(r.X, r.Y) + (new Vector2(quadrant & 1, quadrant >> 1) + uv * .9999f) * new Vector2(r.Z, r.W) * .5f;
        return Fetch(atlas, Math.Clamp((int)(uv.X * atlas.Width), 0, atlas.Width - 1), Math.Clamp((int)(uv.Y * atlas.Height), 0, atlas.Height - 1));
    }

    private static Vector4 Fetch(Atlas image, int x, int y)
    {
        var p = image.Pixels.AsSpan((y * image.Width + x) * 4, 4);
        return new Vector4(p[0], p[1], p[2], p[3]) / 255;
    }

    private static readonly float[] Decode = [.. Enumerable.Range(0, 256).Select(i =>
    {
        float c = i / 255f;
        return c <= .04045f ? c / 12.92f : MathF.Pow((c + .055f) / 1.055f, 2.4f);
    })];

    private static Vector3 Linear(Vector4 c) =>
        new(Decode[(int)(c.X * 255 + .5f)], Decode[(int)(c.Y * 255 + .5f)], Decode[(int)(c.Z * 255 + .5f)]);

    /// <summary>Radiance of the sky in a world direction, or the constant ambient light of a scene without one.</summary>
    public Vector3 Sky(Vector3 d)
    {
        if (_environment is not { } env) return new Vector3(.12f);
        // The same inverse Y rotation as environmentFace in lit.frag.
        d = new(_cos * d.X - _sin * d.Z, d.Y, _sin * d.X + _cos * d.Z);
        var a = Vector3.Abs(d);
        int face;
        float s, t, m;
        if (a.X >= a.Y && a.X >= a.Z) (face, m, s, t) = d.X > 0 ? (0, a.X, -d.Z, -d.Y) : (1, a.X, d.Z, -d.Y);
        else if (a.Y >= a.Z) (face, m, s, t) = d.Y > 0 ? (2, a.Y, d.X, d.Z) : (3, a.Y, d.X, -d.Z);
        else (face, m, s, t) = d.Z > 0 ? (4, a.Z, d.X, -d.Y) : (5, a.Z, -d.X, -d.Y);
        var map = env.Map;
        int size = map.Size, pitch = size + 2;
        // The slightly blurred second row keeps the energy and spreads small bright sources.
        float x = (s / m * .5f + .5f) * size + .5f, y = (t / m * .5f + .5f) * size + .5f;
        int ix = Math.Clamp((int)x, 0, size), iy = Math.Clamp((int)y, 0, size);
        float fx = x - ix, fy = y - iy;
        return env.Intensity * Vector3.Lerp(Vector3.Lerp(At(0, 0), At(1, 0), fx), Vector3.Lerp(At(0, 1), At(1, 1), fx), fy);

        Vector3 At(int dx, int dy)
        {
            int o = ((pitch + iy + dy) * map.Width + face * pitch + ix + dx) * 4;
            return new((float)map.Pixels[o], (float)map.Pixels[o + 1], (float)map.Pixels[o + 2]);
        }
    }

    /// <summary>
    /// Light one path collects: what the ray sees, then the direct light at each surface it visits.
    /// Marks the space it looked at.
    /// </summary>
    public Vector3 Path(Vector3 origin, Vector3 direction, int bounces, ref uint random, LightVoxels voxels, out float distance, out bool back)
    {
        Vector3 sum = default, through = Vector3.One;
        distance = float.PositiveInfinity;
        back = false;
        for (int bounce = 0; ; bounce++)
        {
            bool found = Trace(origin, direction, float.MaxValue, false, out var hit);
            voxels.Mark(origin, direction, found ? hit.T : float.PositiveInfinity);
            if (bounce == 0 && found) (distance, back) = (hit.T, hit.Back && !Items[_triangles[hit.Triangle].Item].Look.DoubleSided);
            if (!found) return sum + Limit(through * Sky(direction));
            var (albedo, emissive, normal) = Shade(hit);
            sum += Limit(through * emissive);
            through *= albedo;
            float strongest = MathF.Max(through.X, MathF.Max(through.Y, through.Z));
            if (strongest <= 0) return sum;
            var p = Offset(origin + direction * hit.T, normal);
            sum += Limit(through * Direct(p, normal, voxels));
            if (bounce + 1 >= bounces) return sum;
            if (bounce >= 1)
            {
                float keep = Math.Clamp(strongest, .05f, .95f);
                if (Next(ref random) >= keep) return sum;
                through /= keep;
            }
            origin = p;
            direction = Hemisphere(normal, Next(ref random), Next(ref random));
        }

        // A tiny, very bright patch found by one path in hundreds would leave a spot.
        static Vector3 Limit(Vector3 c)
        {
            float m = MathF.Max(c.X, MathF.Max(c.Y, c.Z));
            return m > 64 ? c * (64 / m) : c;
        }
    }

    public static Vector3 Offset(Vector3 p, Vector3 n)
    {
        var a = Vector3.Abs(p);
        return p + n * (5e-4f + 2e-6f * MathF.Max(a.X, MathF.Max(a.Y, a.Z)));
    }

    // Direct irradiance over pi, in the units of lit.frag.
    private Vector3 Direct(Vector3 p, Vector3 n, LightVoxels voxels)
    {
        Vector3 sum = default;
        float nl = Vector3.Dot(n, _sun);
        if (nl > 0)
        {
            bool blocked = Trace(p, _sun, float.MaxValue, true, out var hit);
            voxels.Mark(p, _sun, blocked ? hit.T : float.PositiveInfinity);
            if (!blocked) sum += _sunLight * nl;
        }
        foreach (ref readonly var entry in _lights.AsSpan())
        {
            ref readonly var light = ref entry.Light;
            var to = light.Position - p;
            float d2 = to.LengthSquared(), r2 = light.Range * light.Range;
            if (d2 >= r2) continue;
            float d = MathF.Sqrt(d2);
            var l = d > 0 ? to / d : n;
            nl = Vector3.Dot(n, l);
            if (nl <= 0) continue;
            float cutoff = MathF.Max(0, 1 - d2 * d2 / (r2 * r2));
            float amount = cutoff * cutoff / MathF.Max(d2, 1e-4f) * nl / MathF.PI;
            if (light.IsSpot)
            {
                float s = Math.Clamp((-Vector3.Dot(l, entry.Axis) - entry.Outer) / (entry.Inner - entry.Outer), 0, 1);
                amount *= s * s * (3 - 2 * s);
            }
            if (amount <= 0) continue;
            bool blocked = Trace(p, l, d, true, out var hit);
            voxels.Mark(p, l, blocked ? hit.T : d);
            if (!blocked) sum += light.Intensity * amount;
        }
        return sum;
    }

    /// <summary>A cosine-weighted direction around a normal from two numbers in [0,1).</summary>
    public static Vector3 Hemisphere(Vector3 n, float a, float b)
    {
        float r = MathF.Sqrt(a), z = MathF.Sqrt(1 - a);
        var (sin, cos) = MathF.SinCos(MathF.Tau * b);
        var (x, y) = Frame(n);
        return Vector3.Normalize(x * (r * cos) + y * (r * sin) + n * MathF.Max(z, 1e-3f));
    }

    private static (Vector3 X, Vector3 Y) Frame(Vector3 n)
    {
        var x = Vector3.Normalize(Vector3.Cross(MathF.Abs(n.Y) < .9f ? Vector3.UnitY : Vector3.UnitX, n));
        return (x, Vector3.Cross(n, x));
    }

    /// <summary>PCG hash steps.</summary>
    public static float Next(ref uint state)
    {
        state = state * 747796405 + 2891336453;
        uint word = ((state >> (int)((state >> 28) + 4)) ^ state) * 277803737;
        return (((word >> 22) ^ word) >> 8) * (1f / (1 << 24));
    }
}

/// <summary>
/// The coarse world cells that rays of one block crossed. The grid repeats, so a mask can name extra cells
/// but never miss one. A change outside every marked cell cannot alter the block.
/// </summary>
internal sealed class LightVoxels(float size, Vector3 min, Vector3 max)
{
    private const int X = 32, Y = 16, Z = 32;
    public const int Words = X * Y * Z / 64;
    private readonly float _inverse = 1 / size;
    public ulong[] Mask { get; } = new ulong[Words];

    /// <summary>Mark cells from the origin to a distance, ending where the ray leaves the traced space.</summary>
    public void Mark(Vector3 origin, Vector3 direction, float distance)
    {
        // Clip to the traced space. Rays can start outside it when a probe does.
        float near = 0, far = distance;
        for (int i = 0; i < 3; i++)
        {
            if (MathF.Abs(direction[i]) < 1e-12f)
            {
                if (origin[i] < min[i] || origin[i] > max[i]) return;
                continue;
            }
            float a = (min[i] - origin[i]) / direction[i], b = (max[i] - origin[i]) / direction[i];
            near = MathF.Max(near, MathF.Min(a, b));
            far = MathF.Min(far, MathF.Max(a, b));
        }
        if (!(near <= far)) return;
        var p = (origin + direction * near) * _inverse;
        var q = (origin + direction * far) * _inverse;
        int x = Floor(p.X), y = Floor(p.Y), z = Floor(p.Z);
        int ex = Floor(q.X), ey = Floor(q.Y), ez = Floor(q.Z);
        int sx = ex > x ? 1 : -1, sy = ey > y ? 1 : -1, sz = ez > z ? 1 : -1;
        var d = q - p;
        float dx = d.X != 0 ? MathF.Abs(1 / d.X) : float.PositiveInfinity, dy = d.Y != 0 ? MathF.Abs(1 / d.Y) : float.PositiveInfinity,
            dz = d.Z != 0 ? MathF.Abs(1 / d.Z) : float.PositiveInfinity;
        float tx = d.X == 0 ? float.PositiveInfinity : MathF.Abs((sx > 0 ? x + 1 - p.X : p.X - x) * dx);
        float ty = d.Y == 0 ? float.PositiveInfinity : MathF.Abs((sy > 0 ? y + 1 - p.Y : p.Y - y) * dy);
        float tz = d.Z == 0 ? float.PositiveInfinity : MathF.Abs((sz > 0 ? z + 1 - p.Z : p.Z - z) * dz);
        // Step exactly as many cells as separate the ends, so rounding cannot run past them.
        int nx = Math.Abs(ex - x), ny = Math.Abs(ey - y), nz = Math.Abs(ez - z);
        Set(x, y, z);
        while (nx + ny + nz > 0)
        {
            if (nx > 0 && (tx <= ty || ny == 0) && (tx <= tz || nz == 0)) { x += sx; tx += dx; nx--; }
            else if (ny > 0 && (ty <= tz || nz == 0)) { y += sy; ty += dy; ny--; }
            else { z += sz; tz += dz; nz--; }
            Set(x, y, z);
        }
    }

    private static int Floor(float v) => (int)MathF.Floor(v);

    private void Set(int x, int y, int z)
    {
        int bit = ((z & (Z - 1)) * Y + (y & (Y - 1))) * X + (x & (X - 1));
        Mask[bit >> 6] |= 1ul << (bit & 63);
    }

    /// <summary>Mark every cell that a changed box touches, with a margin for rounding.</summary>
    public void Mark(Vector3 low, Vector3 high)
    {
        low = Vector3.Max(low, min) * _inverse - new Vector3(.02f);
        high = Vector3.Min(high, max) * _inverse + new Vector3(.02f);
        int x0 = Floor(low.X), x1 = Math.Min(Floor(high.X), x0 + X - 1);
        int y0 = Floor(low.Y), y1 = Math.Min(Floor(high.Y), y0 + Y - 1);
        int z0 = Floor(low.Z), z1 = Math.Min(Floor(high.Z), z0 + Z - 1);
        for (int z = z0; z <= z1; z++)
            for (int y = y0; y <= y1; y++)
                for (int x = x0; x <= x1; x++) Set(x, y, z);
    }
}
