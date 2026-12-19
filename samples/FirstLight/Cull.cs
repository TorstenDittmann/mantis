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
        // Undergrowth near the camera bends with the wind. Only these cells upload each frame.
        public DynamicInstances? Live;
        public bool Swaying;
    }

    const float CellSize = 8;
    // Undergrowth sways within Lush; farther away the motion is too small to see. Casters beyond
    // ShadowRange fall outside the shadow cascades.
    const float Lush = 12, ShadowRange = 66;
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
            cells.Add(new() { Kind = kind, Mesh = mesh, Rest = list.ToArray(), Center = (lo + hi) / 2, Radius = (hi - lo).Length() / 2 });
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
                if (!seen) continue;
                if (cell.Swaying)
                {
                    cell.Live ??= new(cell.Rest);
                    swayingNow.Add(cell);
                    scene.Batches.Add(cell.Live.Bind(cell.Mesh, RenderPass.Color));
                }
                else scene.Batches.Add(new(cell.Mesh, cell.Rest) { Passes = RenderPass.Color });
                continue;
            }
            if (seen) scene.Batches.Add(new(cell.Mesh, cell.Rest) { Passes = RenderPass.Color });
            if (distance < ShadowRange && InView(cell.Center, cell.Radius + lean))
                scene.Batches.Add(new(cell.Mesh, cell.Rest) { Passes = RenderPass.Shadow });
        }
    }

    // The forest is in view before the crane rises over the gorge and after it returns.
    bool Forest => time < 21 || time > 26.5f;
}
