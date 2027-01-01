// Visibility for the forest and the gorge. The standard renderer draws every batch it is given in the depth,
// colour and each shadow cascade, so the film hands it only what the frame can see: instances are grouped into
// ground cells, large meshes are cut into tiles, and those outside the view are dropped. The rest draw at the
// detail their distance needs. Small plants stay out of the shadow maps, as the original Metal viewer did.
partial class Film
{
    sealed class Cell
    {
        public required int Kind;
        public required Level[] Levels;
        public required Instance[] Rest;
        public required Vector3 Center;
        public required float Radius;
        // The largest scale of any instance, to turn model units into metres.
        public float Scale = 1;
    }

    // Ground cells of the forest, of the plants underfoot that a camera passes closely, and of the gorge beyond.
    static float CellSize(int kind) => kind is 3 or 16 ? 3 : kind is 15 or 18 ? 14 : 8;
    // Tiles of the forest floor and of the cliffs. A mesh below TileMinimum triangles is one tile.
    const float FloorTile = 8, CliffTile = 14;
    const int TileMinimum = 50_000;
    // Instances of one cell share a level, so sizes further apart than this ratio get cells of their own.
    const float SizeRatio = 4;
    // The error a camera level may show, in pixels.
    const float DetailPixels = .75f;
    readonly List<Cell> cells = [], floor = [];
    /// <summary>
    /// Draw the source meshes in every pass, for reference captures.
    /// FIRST_LIGHT_FULL_DETAIL=1 sets it for a capture or benchmark.
    /// </summary>
    public bool FullDetail { get; set; } = Environment.GetEnvironmentVariable("FIRST_LIGHT_FULL_DETAIL") == "1";

    // Grass, sorrel, flowers and litter. Their shadows are a few texels wide.
    static bool Undergrowth(int kind) => kind is 3 or 16 or 17 or 22;
    static bool Sways(int kind) => kind is 3 or 16;
    static bool Scattered(Batch b, int kind) => kind is 2 or 3 or 4 or 15 or 16 or 17 or 18 or 22 && b.Instances.Length > 1;
    static bool Terrain(Batch b, int kind) => kind == 18 && b.Instances.Length == 1;

    // Reduce every mesh together at load, so none of them stalls a later shot.
    void PrepareCells()
    {
        var work = new List<(Batch Batch, int Kind, Mesh Source, float[] Errors, Func<Mesh, Mesh> Dress, List<Cell> Cells)>();
        foreach (var b in place)
        {
            int kind = kinds[b.Mesh];
            Mesh Look(Mesh m) { kinds[m] = kind; return Dress(m); }
            if (Scattered(b, kind)) work.Add((b, kind, b.Mesh, PropErrors, Look, cells));
            else if (Terrain(b, kind))
                foreach (var tile in b.Mesh.Indices.Length / 3 < TileMinimum ? [b.Mesh] : Tiles(b.Mesh, CliffTile)) work.Add((b, kind, tile, GroundErrors, Look, cells));
            else if (kind == 1)
                foreach (var (part, dress) in FloorParts(b.Mesh))
                    foreach (var tile in Tiles(part, FloorTile)) work.Add((b, kind, tile, GroundErrors, dress, floor));
        }
        var reduced = Reductions(work.Select(w => (w.Source, w.Errors)).ToArray());
        var terrain = new List<Level[]>();
        for (int i = 0; i < reduced.Length; i++)
        {
            var (batch, kind, source, errors, dress, into) = work[i];
            var levels = LevelsOf(source, reduced[i], errors, dress);
            AddCells(into, levels, batch.Instances, source, kind);
            if (errors == GroundErrors) terrain.Add(levels);
            else if (!Undergrowth(kind)) AddStanding(levels, batch.Instances);
        }
        AddTerrain(terrain);
    }

    static float ScaleOf(Matrix4x4 m) =>
        Max(V(m.M11, m.M12, m.M13).Length(), Max(V(m.M21, m.M22, m.M23).Length(), V(m.M31, m.M32, m.M33).Length()));

    static void AddCells(List<Cell> into, Level[] levels, Instance[] instances, Mesh source, int kind)
    {
        var lo = new Vector3(float.MaxValue); var hi = -lo;
        foreach (var v in source.Vertices) { lo = Vector3.Min(lo, v.Position); hi = Vector3.Max(hi, v.Position); }
        var middle = (lo + hi) / 2; float reach = (hi - lo).Length() / 2;
        float width = CellSize(kind);
        var groups = new Dictionary<(int, int, int), List<Instance>>();
        foreach (var instance in instances)
        {
            var at = Vector3.Transform(middle, instance.Model);
            int size = (int)Floor(Log(ScaleOf(instance.Model)) / Log(SizeRatio));
            var key = ((int)Floor(at.X / width), (int)Floor(at.Z / width), size);
            if (!groups.TryGetValue(key, out var list)) groups[key] = list = [];
            list.Add(instance);
        }
        foreach (var list in groups.Values)
        {
            lo = new Vector3(float.MaxValue); hi = -lo;
            float largest = 0;
            foreach (var instance in list)
            {
                float scale = ScaleOf(instance.Model);
                largest = Max(largest, scale);
                // Art/wind.glsl shears the top of a blade by up to a fifth of its height on the GPU.
                float r = reach * scale * (Sways(kind) ? 1.25f : 1);
                var c = Vector3.Transform(middle, instance.Model);
                lo = Vector3.Min(lo, c - new Vector3(r)); hi = Vector3.Max(hi, c + new Vector3(r));
            }
            into.Add(new() { Kind = kind, Levels = levels, Rest = list.ToArray(), Center = (lo + hi) / 2,
                Radius = (hi - lo).Length() / 2, Scale = largest });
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

    // Choose this frame's batches. Grass and sorrel sway in their vertex function, so every
    // batch keeps its instances where they were placed and nothing is uploaded again.
    void Cull(Vector3 from, float aspect)
    {
        PrepareCut(aspect);
        ViewPlanes(scene.ViewProjection);
        float allowed = AllowedError();
        // The boots darken the earth where they press into it.
        var worn = new Dictionary<ShaderMaterial, ShaderMaterial>();
        ShaderMaterial Worn(ShaderMaterial look) => worn.TryGetValue(look, out var steps) ? steps
            : worn[look] = look.With("feet", new Vector4(feet.X, feet.Z, 0, 0)).With("left", leftSole).With("right", rightSole);
        foreach (var cell in floor)
        {
            if (!InView(cell.Center, cell.Radius)) continue;
            var look = LevelAt(cell, from, allowed).Color;
            scene.Batches.Add(new(new(look.Vertices, look.Indices) { Shading = Worn(look.Shading!), Maps = look.Maps, Uv1 = look.Uv1 }, cell.Rest) { Passes = RenderPass.Color });
        }
        foreach (var cell in cells)
            if (InView(cell.Center, cell.Radius)) scene.Batches.Add(new(LevelAt(cell, from, allowed).Color, cell.Rest) { Passes = RenderPass.Color });
        scene.Batches.AddRange(FullDetail ? standingFull : standing);
        AddUpcoming();
    }

    // Metres that one unit of allowed error covers, per metre of distance.
    float AllowedError() => DetailPixels * 2 * Tan(fov * PI / 360) / (Output.Height > 0 ? Output.Height : 1080);

    // Measure at the near edge of the cell and at its largest instance.
    Level LevelAt(Cell cell, Vector3 from, float allowed) => FullDetail ? cell.Levels[0]
        : Within(cell.Levels, allowed * Max(0, Vector3.Distance(from, cell.Center) - cell.Radius) / cell.Scale);

    // A cut brings a whole new set of meshes into view. Uploading them all in that frame stalls it, so the shot
    // before the cut submits a few more of them each frame at a place the camera never sees.
    static readonly float[] cuts = [10, 27];
    const float CutLead = 1.5f;
    // An instance far below the ground, for a cell the current view draws at another level.
    static readonly Instance[] unseen = [new(CreateTranslation(0, -10_000, 0), Vector4.One)];
    readonly List<(Cell Cell, Mesh Mesh)> upcoming = [];
    (float Cut, float Aspect, OutputSize Output, bool Full) prepared;

    void PrepareCut(float aspect)
    {
        float cut = cuts.FirstOrDefault(c => time >= c - CutLead && time < c);
        var wanted = (cut, aspect, Output, FullDetail);
        if (wanted == prepared) return;
        prepared = wanted;
        upcoming.Clear();
        if (cut == 0) return;
        float now = time;
        Direct(cut);
        ViewPlanes(new CameraPose(eye, aim, FieldOfView(aspect)).ViewProjection(aspect, .06f, 350));
        float allowed = AllowedError();
        foreach (var cell in floor.Concat(cells))
            if (InView(cell.Center, cell.Radius)) upcoming.Add((cell, LevelAt(cell, eye, allowed).Color));
        Direct(now);
    }

    void AddUpcoming()
    {
        if (upcoming.Count == 0) return;
        // All of them are in place a few frames before the cut.
        float done = (time - prepared.Cut + CutLead) / (CutLead - .1f);
        foreach (var (cell, mesh) in upcoming.Take((int)Ceiling(upcoming.Count * done)))
            scene.Batches.Add(new(mesh, InView(cell.Center, cell.Radius) ? unseen : cell.Rest) { Passes = RenderPass.Color });
    }

    // The forest is in view before the crane rises over the gorge and after it returns.
    bool Forest => time < 21 || time > 26.5f;
}
