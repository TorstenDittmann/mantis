namespace MantisProject;

/// <summary>Imported models. Every node of a file is baked into one mesh per material, in metres, so that a copy is one instance.</summary>
public sealed class Props(Look look)
{
    public sealed record Part(Mesh Mesh, string Material, RenderPass Passes);
    static readonly Dictionary<string, (Part[] Parts, Vector3 Min, Vector3 Max)> Files = [];

    readonly List<(Part Part, List<Instance> At, List<Vector4> Data)> _heaps = [];
    readonly Dictionary<(string, string), int[]> _index = [];
    readonly List<(DynamicInstances? Live, Batch Batch)> _ready = [];

    internal static (Part[] Parts, Vector3 Min, Vector3 Max) File(string name)
    {
        lock (Files) if (Files.TryGetValue(name, out var done)) return done;
        if (name.EndsWith(".far") || name.EndsWith(".dot")) { bool dot = name.EndsWith(".dot"); var near = File(name[..^4] + ".2"); (Part[], Vector3, Vector3) thin = ([.. near.Parts.Where(p => !dot || p.Material.Contains("leaves")).Select(p => p.Material.Contains("leaves") ? p with { Mesh = dot ? Thin(p.Mesh, 16, 3.3f) : Thin(p.Mesh, 5, 1.9f) } : p)], near.Min, near.Max); lock (Files) return Files[name] = thin; }
        using var stream = Assets.Open(typeof(Props).Assembly, "models/" + name + ".glb") ?? throw new FileNotFoundException(name);
        var scene = Assets.ReadScene(stream);
        var groups = new Dictionary<string, (List<Vertex> V, List<uint> I, List<Vector2> U, Mesh First)>();
        Vector3 min = new(1e9f), max = new(-1e9f);
        foreach (var p in scene.Primitives)
        {
            if (!groups.TryGetValue(p.MaterialName, out var g)) groups[p.MaterialName] = g = ([], [], [], p.Mesh);
            var world = scene.Nodes[p.NodeIndex].World; Matrix4x4.Invert(world, out var inverse); var normal = Matrix4x4.Transpose(inverse);
            uint at = (uint)g.V.Count; bool mirrored = world.GetDeterminant() < 0;
            foreach (var v in p.Mesh.Vertices)
            {
                var q = Vector3.Transform(v.Position, world); if (p.MaterialName != "aerial") { min = Vector3.Min(min, q); max = Vector3.Max(max, q); }
                g.V.Add(v with { Position = q, Normal = Vector3.Normalize(Vector3.TransformNormal(v.Normal, normal)) });
            }
            g.U.AddRange(p.Mesh.Uv1 ?? p.Mesh.Vertices.Select(v => v.UV));
            var ids = p.Mesh.Indices;
            for (int i = 0; i < ids.Length; i += 3) { g.I.Add(at + ids[i]); g.I.Add(at + ids[i + (mirrored ? 2 : 1)]); g.I.Add(at + ids[i + (mirrored ? 1 : 2)]); }
        }
        // Stand every model on y = 0, centred.
        var move = new Vector3((min.X + max.X) * -.5f, -min.Y, (min.Z + max.Z) * -.5f); if (name.Contains("tree") || name.Contains("maple")) move.X = move.Z = 0;
        var parts = groups.Select(g =>
        {
            var v = g.Value.V.Select(x => x with { Position = x.Position + move }).ToArray();
            return new Part(new(v, [.. g.Value.I]) { Material = g.Value.First.Material, Maps = g.Value.First.Maps, Uv1 = [.. g.Value.U] }, g.Key, RenderPass.Both);
        }).ToArray();
        var made = (parts, min + move, max + move);
        lock (Files) return Files[name] = made;
    }

    /// <summary>One card of leaves in every few, each larger: the same crown from a distance for a fraction of the triangles.</summary>
    static Mesh Thin(Mesh full, int one, float larger)
    {
        var v = full.Vertices; var ids = full.Indices; var root = Enumerable.Range(0, v.Length).ToArray(); int Find(int i) { while (root[i] != i) i = root[i] = root[root[i]]; return i; }
        for (int i = 0; i < ids.Length; i += 3) { root[Find((int)ids[i + 1])] = Find((int)ids[i]); root[Find((int)ids[i + 2])] = Find((int)ids[i]); }
        var nv = new List<Vertex>(); var nu = new List<Vector2>(); var ni = new List<uint>(); int n = 0;
        foreach (var card in Enumerable.Range(0, ids.Length / 3).GroupBy(t => Find((int)ids[t * 3])))
        {
            if (n++ % one != 0) continue; var used = card.SelectMany(t => new[] { ids[t * 3], ids[t * 3 + 1], ids[t * 3 + 2] }).ToArray(); var middle = Vector3.Zero; var own = used.Distinct().ToArray(); foreach (uint i in own) middle += v[i].Position / own.Length;
            var map = new Dictionary<uint, uint>(); foreach (uint i in own) { map[i] = (uint)nv.Count; nv.Add(v[i] with { Position = middle + (v[i].Position - middle) * larger }); nu.Add(full.Uv1 != null ? full.Uv1[i] : v[i].UV); }
            foreach (uint i in used) ni.Add(map[i]);
        }
        return new([.. nv], [.. ni]) { Material = full.Material, Maps = full.Maps, Uv1 = [.. nu] };
    }

    public (Vector3 Min, Vector3 Max) Size(string name) { var f = File(name); return (f.Min, f.Max); }

    /// <summary>The middle of the parts made of one material, such as the lens of a lamp.</summary>
    public Vector3 Find(string name, string material)
    {
        Vector3 min = new(1e9f), max = new(-1e9f);
        foreach (var v in File(name).Parts.First(p => p.Material == material).Mesh.Vertices) { min = Vector3.Min(min, v.Position); max = Vector3.Max(max, v.Position); }
        return (min + max) * .5f;
    }

    /// <summary>Place a copy. Paint tints the parts whose material is called paint. Returns the slots to move it with.</summary>
    public (int Heap, int Slot)[] Add(string name, Matrix4x4 at, Vector3 paint, float dirt = .7f, string variant = "", float glow = 0, Func<string, bool>? keep = null, Vector4? sway = null)
    {
        var file = File(name); string key = variant + glow;
        if (!_index.TryGetValue((name, key), out var heaps))
        {
            var list = new List<int>();
            foreach (var part in file.Parts)
            {
                if (keep != null && !keep(part.Material)) continue;
                var source = part.Mesh; var factors = source.Material!.Value; string m = part.Material.ToLowerInvariant(); ShaderMaterial shading; var maps = source.Maps;
                bool leafy = sway != null, clear = name.EndsWith(".0") || file.Parts.Any(x => x.Material == "seat_fabric" || x.Material == "belt"), glass = m.Contains("glass") && !m.Contains("mirror"), painted = m.StartsWith("paint"), lens = m.Contains("light_front") || m.Contains("reflector") || m == "lamp";
                if (maps is { Alpha: AlphaMode.Blend }) maps = maps with { Alpha = leafy ? AlphaMode.Mask : AlphaMode.Opaque };
                if (maps is { Transmission: > 0 }) maps = maps with { Transmission = 0 };
                if (leafy) shading = look.Named("leaf", factors with { Roughness = Max(factors.Roughness, .5f) }).With("sway", sway!.Value);
                else
                {
                    if (glass) { factors = new(new(.016f, .020f, .020f, clear ? .62f : 1), 0, .16f); maps = new SurfaceMaps(DoubleSided: true, Alpha: clear ? AlphaMode.Blend : AlphaMode.Opaque); }
                    if (painted) factors = factors with { BaseColor = Vector4.One, Metallic = .05f, Roughness = .5f };
                    else if (!glass) factors = factors with { Roughness = Max(factors.Roughness, .34f) };
                    if (lens && glow > 0) factors = factors with { Emissive = new Vector3(1, .92f, .78f) * glow };
                    else if (m.Contains("lamp_red") && glow > 0) factors = factors with { Emissive = new Vector3(1, .03f, .02f) * glow * .16f };
                    // The lamp's own picture shows where it shines.
                    if (glow > 0 && factors.Emissive != Vector3.Zero && maps?.BaseColor != null) { maps = maps with { Emissive = maps.BaseColor }; factors = factors with { Emissive = factors.Emissive * 5 }; }
                    shading = look.Named("prop", factors).With("sort", new Vector4(painted ? 1 : glass ? 3 : 0, 1, 0, 0));
                }
                _heaps.Add((part with { Passes = glass && clear && !leafy ? RenderPass.Transparent : part.Passes, Mesh = new(source.Vertices, source.Indices) { Shading = shading, Maps = maps ?? new SurfaceMaps(), Uv1 = source.Uv1 } }, [], [])); list.Add(_heaps.Count - 1);
            }
            _index[(name, key)] = heaps = [.. list];
        }
        var where = at.Translation; float seed = Forms.Noise(where.X * 3.1f, where.Z * 2.7f, 5);
        return [.. heaps.Select(h => { _heaps[h].At.Add(new(at, new(sway != null && _heaps[h].Part.Material.ToLowerInvariant() is var m && (m.Contains("bark") || m.Contains("twig")) ? new Vector3((paint.X + paint.Y + paint.Z) * .22f) * new Vector3(1.05f, 1, .92f) : paint, dirt))); _heaps[h].Data.Add(new(seed, seed * 3.3f, where.Y, 0)); return (h, _heaps[h].At.Count - 1); })];
    }

    public void Freeze(Func<int, bool> moves)
    {
        for (int h = 0; h < _heaps.Count; h++)
        {
            var (part, at, data) = _heaps[h];
            if (moves(h)) { var live = new DynamicInstances(System.Runtime.InteropServices.CollectionsMarshal.AsSpan(at)); _ready.Add((live, live.Bind(part.Mesh, part.Passes) with { Data = [.. data] })); }
            else _ready.Add((null, new(part.Mesh, [.. at]) { Passes = part.Passes, Data = [.. data], StaticTransforms = true }));
        }
    }

    public void Set((int Heap, int Slot)[] copy, in Matrix4x4 at)
    {
        foreach (var (h, s) in copy) { var live = _ready[h].Live ?? throw new InvalidOperationException("This model was placed for good."); live[s] = live[s] with { Model = at }; }
    }

    public void Draw(Scene scene) { foreach (var (_, batch) in _ready) scene.Batches.Add(batch); }
}
