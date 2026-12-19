// Visibility for the forest. The standard renderer draws every batch it is given in the depth,
// colour and each shadow cascade, so the film hands it only what the frame can see: instances
// are grouped into ground cells, cells outside the view are dropped, distant undergrowth thins
// out, and small plants stay out of the shadow maps, as the original Metal viewer did.
partial class Film
{
    sealed class Cell
    {
        public required int Kind;
        public required Mesh Mesh;
        // Coarser index lists over the same vertices, for distance and for the shadow maps.
        public required Mesh Coarse, Coarsest;
        public required Instance[] Rest;
        // Half and a third of the instances, in a shuffled order, for undergrowth further away.
        public required Instance[] Half, Sparse;
        public required Vector3 Center;
        public required float Radius;
        // Undergrowth near the camera bends with the wind. Only these cells upload each frame.
        public DynamicInstances? Live;
        public bool Swaying;
    }

    const float CellSize = 8;
    // Meshes coarsen beyond Close and Near. Undergrowth is full and sways within Lush, thins out
    // beyond it and disappears beyond Far, inside the fog.
    const float Lush = 8, Close = 12, Near = 20, Far = 44, ShadowRange = 66;
    readonly List<Cell> cells = [];

    // Grass, sorrel, flowers and litter. Their shadows are a few texels wide.
    static bool Undergrowth(int kind) => kind is 3 or 16 or 17 or 22;
    static bool Sways(int kind) => kind is 3 or 16;

    void BuildCells(Batch b, int kind)
    {
        var mesh = Dress(b.Mesh);
        var lo = new Vector3(float.MaxValue); var hi = -lo;
        foreach (var v in b.Mesh.Vertices) { lo = Vector3.Min(lo, v.Position); hi = Vector3.Max(hi, v.Position); }
        var middle = (lo + hi) / 2; float reach = (hi - lo).Length() / 2;
        var groups = new Dictionary<(int, int), List<Instance>>();
        foreach (var instance in b.Instances)
        {
            var at = Vector3.Transform(middle, instance.Model);
            var key = ((int)Floor(at.X / CellSize), (int)Floor(at.Z / CellSize));
            if (!groups.TryGetValue(key, out var list)) groups[key] = list = [];
            list.Add(instance);
        }
        var shuffle = new Random(kind * 7919 + b.Instances.Length);
        var coarse = Simplify(mesh, kind, 7);
        var coarsest = Simplify(mesh, kind, 4);
        foreach (var list in groups.Values)
        {
            lo = new Vector3(float.MaxValue); hi = -lo;
            foreach (var instance in list)
            {
                var m = instance.Model;
                float scale = Max(V(m.M11, m.M12, m.M13).Length(), Max(V(m.M21, m.M22, m.M23).Length(), V(m.M31, m.M32, m.M33).Length()));
                // Sway shears the top of a blade by up to a fifth of its height.
                float r = reach * scale * (Sways(kind) ? 1.25f : 1);
                var c = Vector3.Transform(middle, m);
                lo = Vector3.Min(lo, c - new Vector3(r)); hi = Vector3.Max(hi, c + new Vector3(r));
            }
            var rest = list.ToArray();
            var order = rest.ToArray(); shuffle.Shuffle(order);
            cells.Add(new()
            {
                Kind = kind, Mesh = mesh, Coarse = coarse, Coarsest = coarsest, Rest = rest, Half = order[..Math.Max(1, order.Length / 2)], Sparse = order[..Math.Max(1, order.Length / 3)],
                Center = (lo + hi) / 2, Radius = (hi - lo).Length() / 2
            });
        }
    }

    // Side planes of the camera frustum, for row vectors as System.Numerics multiplies them.
    readonly Vector4[] planes = new Vector4[4];
    void ViewPlanes(Matrix4x4 m)
    {
        var x = new Vector4(m.M11, m.M21, m.M31, m.M41);
        var y = new Vector4(m.M12, m.M22, m.M32, m.M42);
        var w = new Vector4(m.M14, m.M24, m.M34, m.M44);
        planes[0] = w + x; planes[1] = w - x; planes[2] = w + y; planes[3] = w - y;
        for (int i = 0; i < 4; i++) planes[i] /= V(planes[i].X, planes[i].Y, planes[i].Z).Length();
    }
    bool InView(Vector3 c, float r)
    {
        foreach (var p in planes)
            if (p.X * c.X + p.Y * c.Y + p.Z * c.Z + p.W < -r) return false;
        return true;
    }

    // Choose this frame's forest batches. Returns the cells whose instances should sway.
    void Cull(Vector3 from, List<Cell> swayingNow)
    {
        ViewPlanes(scene.ViewProjection);
        // Shadows reach into the view from casters just outside it, toward the sun.
        float lean = 6 + 10 * S(17, 25, time);
        foreach (var cell in cells)
        {
            float distance = Vector3.Distance(from, cell.Center) - CellSize / 2;
            bool seen = InView(cell.Center, cell.Radius);
            if (Undergrowth(cell.Kind))
            {
                cell.Swaying = seen && distance < Lush && Sways(cell.Kind) && Forest;
                if (!seen || distance > Far) continue;
                if (cell.Swaying)
                {
                    cell.Live ??= new(cell.Rest);
                    swayingNow.Add(cell);
                    scene.Batches.Add(cell.Live.Bind(cell.Mesh, RenderPass.Color));
                }
                else if (distance < Lush) scene.Batches.Add(new(cell.Mesh, cell.Rest) { Passes = RenderPass.Color });
                else if (distance < Near) scene.Batches.Add(new(cell.Coarse, cell.Half) { Passes = RenderPass.Color });
                else scene.Batches.Add(new(cell.Coarsest, cell.Sparse) { Passes = RenderPass.Color });
                continue;
            }
            bool casts = distance < ShadowRange && InView(cell.Center, cell.Radius + lean);
            if (seen) scene.Batches.Add(new(distance < Close ? cell.Mesh : distance < Near ? cell.Coarse : cell.Coarsest, cell.Rest) { Passes = RenderPass.Color });
            // Shadow texels are centimetres wide at best, so casters use the coarse outline.
            if (casts) scene.Batches.Add(new(distance < Close ? cell.Coarse : cell.Coarsest, cell.Rest) { Passes = RenderPass.Shadow });
        }
    }

    // Merge the vertices that fall in each box of a grid over the mesh, keeping the first vertex
    // of each box and the triangles that still span three boxes. Faces pointing apart stay apart.
    Mesh Simplify(Mesh mesh, int kind, int boxes)
    {
        var lo = new Vector3(float.MaxValue); var hi = -lo;
        foreach (var v in mesh.Vertices) { lo = Vector3.Min(lo, v.Position); hi = Vector3.Max(hi, v.Position); }
        var size = Vector3.Max((hi - lo) / boxes, new Vector3(1e-4f));
        var first = new Dictionary<(int, int, int, int), uint>();
        var map = new uint[mesh.Vertices.Length];
        for (int i = 0; i < map.Length; i++)
        {
            var v = mesh.Vertices[i];
            var q = (v.Position - lo) / size;
            int facing = (v.Normal.X > 0 ? 1 : 0) | (v.Normal.Y > 0 ? 2 : 0) | (v.Normal.Z > 0 ? 4 : 0);
            var key = ((int)q.X, (int)q.Y, (int)q.Z, facing);
            if (!first.TryGetValue(key, out uint keep)) first[key] = keep = (uint)i;
            map[i] = keep;
        }
        var kept = new List<uint>();
        var seen = new HashSet<(uint, uint, uint)>();
        for (int i = 0; i < mesh.Indices.Length; i += 3)
        {
            uint a = map[mesh.Indices[i]], b = map[mesh.Indices[i + 1]], c = map[mesh.Indices[i + 2]];
            if (a == b || b == c || a == c) continue;
            // The same triangle in any rotation is drawn once.
            var t = a < b && a < c ? (a, b, c) : b < c ? (b, c, a) : (c, a, b);
            if (seen.Add(t)) kept.AddRange([a, b, c]);
        }
        if (kept.Count == 0) kept.AddRange(mesh.Indices[..3]);
        var lod = new Mesh(mesh.Vertices, kept.ToArray()) { Material = mesh.Material, Shading = mesh.Shading };
        kinds[lod] = kind;
        return lod;
    }

    public IEnumerable<(int Kind, int Full, int Coarse, int Coarsest)> Levels() =>
        cells.DistinctBy(c => c.Mesh).Select(c => (c.Kind, c.Mesh.Indices.Length / 3, c.Coarse.Indices.Length / 3, c.Coarsest.Indices.Length / 3));

    bool Forest => time < 21 || time > 26.5f;
}
