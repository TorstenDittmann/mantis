// Visibility for the forest. The standard renderer draws every batch it is given in the depth,
// colour and each shadow cascade, so the film hands it only what the frame can see: instances
// are grouped into ground cells and cells outside the view are dropped. Every visible instance
// draws its full mesh. Small plants stay out of the shadow maps, as the original Metal viewer did.
partial class Film
{
    sealed class Cell
    {
        public required int Kind;
        public required Mesh Mesh;
        public required Instance[] Rest;
        public required Vector3 Center;
        public required float Radius;
        // How far Art/wind.glsl moves any vertex of the cell's instances, for the engine's occlusion culling.
        public required float Reach;
    }

    const float CellSize = 8;
    // Casters beyond ShadowRange fall outside the shadow cascades.
    const float ShadowRange = 66;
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
        // wind.glsl adds local.y times a gust of at most |(.114 + .048, .042, .052)| times the up axis's scale.
        float tallest = Max(Abs(lo.Y), Abs(hi.Y));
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
            float sway = 0;
            foreach (var instance in list)
            {
                var m = instance.Model;
                float scale = Max(V(m.M11, m.M12, m.M13).Length(), Max(V(m.M21, m.M22, m.M23).Length(), V(m.M31, m.M32, m.M33).Length()));
                // Art/wind.glsl shears the top of a blade by up to a fifth of its height on the GPU.
                float r = reach * scale * (Sways(kind) ? 1.25f : 1);
                if (Sways(kind)) sway = Max(sway, .1752f * tallest * V(m.M21, m.M22, m.M23).Length());
                var c = Vector3.Transform(middle, m);
                lo = Vector3.Min(lo, c - new Vector3(r)); hi = Vector3.Max(hi, c + new Vector3(r));
            }
            cells.Add(new() { Kind = kind, Mesh = mesh, Rest = list.ToArray(), Center = (lo + hi) / 2, Radius = (hi - lo).Length() / 2, Reach = sway });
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
        foreach (var cell in cells)
        {
            float distance = Vector3.Distance(from, cell.Center) - CellSize / 2;
            bool seen = InView(cell.Center, cell.Radius);
            if (Undergrowth(cell.Kind))
            {
                if (seen) scene.Batches.Add(new(cell.Mesh, cell.Rest) { Passes = RenderPass.Color, VertexReach = cell.Reach });
                continue;
            }
            if (seen) scene.Batches.Add(new(cell.Mesh, cell.Rest) { Passes = RenderPass.Color });
            // Every caster within the shadow range, seen or not, so the caster set stays the same as
            // the camera turns and cached shadow cascades stay valid.
            if (distance < ShadowRange)
                scene.Batches.Add(new(cell.Mesh, cell.Rest) { Passes = RenderPass.Shadow });
        }
    }

    // The forest is in view before the crane rises over the gorge and after it returns.
    bool Forest => time < 21 || time > 26.5f;
}
