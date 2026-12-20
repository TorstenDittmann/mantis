// Visibility for the forest. The standard renderer draws every batch it is given in the depth,
// colour and each shadow cascade, so the film hands it only what the frame can see: instances
// are grouped into ground cells and cells outside the view are dropped. Small plants stay out
// of the shadow maps, as the original Metal viewer did.
partial class Film
{
    sealed class Cell
    {
        public required int Kind;
        public required Mesh Mesh;
        public required Instance[] Rest;
        public required Vector3 Center;
        public required float Radius;
        public Mesh? Distant;
        public float MaxScale;
    }

    const float CellSize = 8;
    // Casters beyond ShadowRange fall outside the shadow cascades.
    const float ShadowRange = 66;
    // Below this projected scale the distant index buffer replaces the full conifer.
    const float DetailPixelsPerUnit = 32;
    readonly List<Cell> cells = [];
    /// <summary>
    /// Force the original fir and frond meshes in all passes, and the original casters in the far shadow cascade,
    /// for reference captures. FIRST_LIGHT_FULL_DETAIL=1 sets it for a capture or benchmark.
    /// </summary>
    public bool FullDetail { get; set; } = Environment.GetEnvironmentVariable("FIRST_LIGHT_FULL_DETAIL") == "1";

    // Grass, sorrel, flowers and litter. Their shadows are a few texels wide.
    static bool Undergrowth(int kind) => kind is 3 or 16 or 17 or 22;
    static bool Sways(int kind) => kind is 3 or 16;

    void BuildCells(Batch b, int kind)
    {
        var mesh = Dress(b.Mesh);
        var distant = kind == 15 ? DistantConifer(mesh) : null;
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
        foreach (var list in groups.Values)
        {
            lo = new Vector3(float.MaxValue); hi = -lo;
            float maxScale = 0;
            foreach (var instance in list)
            {
                var m = instance.Model;
                float scale = Max(V(m.M11, m.M12, m.M13).Length(), Max(V(m.M21, m.M22, m.M23).Length(), V(m.M31, m.M32, m.M33).Length()));
                maxScale = Max(maxScale, scale);
                // Art/wind.glsl shears the top of a blade by up to a fifth of its height on the GPU.
                float r = reach * scale * (Sways(kind) ? 1.25f : 1);
                var c = Vector3.Transform(middle, m);
                lo = Vector3.Min(lo, c - new Vector3(r)); hi = Vector3.Max(hi, c + new Vector3(r));
            }
            cells.Add(new() { Kind = kind, Mesh = mesh, Rest = list.ToArray(), Center = (lo + hi) / 2,
                Radius = (hi - lo).Length() / 2, Distant = distant, MaxScale = maxScale });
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

    // Choose this frame's forest batches. Grass and sorrel sway in their vertex function, so every
    // batch keeps its instances where they were placed and nothing is uploaded again.
    void Cull(Vector3 from)
    {
        ViewPlanes(scene.ViewProjection);
        float focal = .5f * (Output.Height > 0 ? Output.Height : 1080) / Tan(fov * PI / 360);
        foreach (var cell in cells)
        {
            float distance = Vector3.Distance(from, cell.Center);
            bool seen = InView(cell.Center, cell.Radius);
            if (Undergrowth(cell.Kind))
            {
                if (seen) scene.Batches.Add(new(cell.Mesh, cell.Rest) { Passes = RenderPass.Color });
                continue;
            }
            // Estimate pixels per model unit using the largest instance and the near edge
            // of the cell. Use one mesh for camera depth, color and off-screen shadows.
            var mesh = cell.Mesh;
            if (!FullDetail && cell.Distant != null && focal * cell.MaxScale < DetailPixelsPerUnit * (distance - cell.Radius))
                mesh = cell.Distant;
            if (seen) scene.Batches.Add(new(mesh, cell.Rest) { Passes = RenderPass.Color });
            // Keep off-screen casters in range. The same triangles use fewer distinct vertices
            // for shadows because split normals do not affect conifer depth.
            // The far cascade takes a proxy of the distant level, whichever level the camera sees.
            if (distance - CellSize / 2 < ShadowRange)
            {
                if (!FullDetail && cell.Distant != null) mesh = coniferCasters[mesh];
                AddCaster(new(mesh, cell.Rest) { Passes = RenderPass.Shadow }, cell.Distant ?? cell.Mesh);
            }
        }
    }

    // The forest is in view before the crane rises over the gorge and after it returns.
    bool Forest => time < 21 || time > 26.5f;
}
