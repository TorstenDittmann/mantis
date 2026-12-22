// Visibility for the forest and the gorge. The standard renderer draws every batch it is given in the depth,
// colour and each shadow cascade. Large meshes are cut into tiles, and the film drops the ones outside the view and
// picks a level for the rest. Repeated plants and stones stay on the GPU, which does the same for each of them.
// Small plants stay out of the shadow maps, as the original Metal viewer did.
partial class Film
{
    // A piece of ground or cliff. Scale turns model units into metres.
    sealed record Tile(Level[] Levels, Instance[] Rest, Vector3 Min, Vector3 Max, float Scale);

    // Ground cells of the forest, of the plants underfoot that a camera passes closely, and of the gorge beyond.
    static float CellSize(int kind) => kind is 3 or 16 ? 3 : kind is 15 or 18 ? 14 : 8;
    // Tiles of the forest floor and of the cliffs. A mesh below TileMinimum triangles is one tile.
    const float FloorTile = 8, CliffTile = 14;
    const int TileMinimum = 50_000;
    // The error a camera level may show, in pixels.
    const float DetailPixels = .75f;
    readonly List<Tile> cliffs = [], floor = [];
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
        var work = new List<(Batch Batch, int Kind, Mesh Source, float[] Errors, Func<Mesh, Mesh> Dress, List<Tile>? Tiles)>();
        foreach (var b in place)
        {
            int kind = kinds[b.Mesh];
            Mesh Look(Mesh m) { kinds[m] = kind; return Dress(m); }
            if (Scattered(b, kind)) work.Add((b, kind, b.Mesh, PropErrors, Look, null));
            else if (Terrain(b, kind))
                foreach (var tile in b.Mesh.Indices.Length / 3 < TileMinimum ? [b.Mesh] : Tiles(b.Mesh, CliffTile)) work.Add((b, kind, tile, GroundErrors, Look, cliffs));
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
            if (into != null)
            {
                AddTile(into, levels, batch.Instances[0]);
                terrain.Add(levels);
                continue;
            }
            AddPlants(batch.Instances.Length > ManyInstances ? Halving(levels) : levels, batch.Instances, source, kind);
            if (!Undergrowth(kind)) AddStanding(levels, batch.Instances);
        }
        AddTerrain(terrain);
    }

    static float ScaleOf(Matrix4x4 m) =>
        Max(V(m.M11, m.M12, m.M13).Length(), Max(V(m.M21, m.M22, m.M23).Length(), V(m.M31, m.M32, m.M33).Length()));

    // Every level on the GPU holds its own copy of the instances. Thousands of them only get levels that halve the last.
    const int ManyInstances = 2000;
    static Level[] Halving(Level[] levels)
    {
        List<Level> kept = [levels[0]];
        foreach (var level in levels)
            if (level.Color.Indices.Length * 2 <= kept[^1].Color.Indices.Length) kept.Add(level);
        return kept.ToArray();
    }

    // Every repeated plant and stone, at every level. The renderer picks a level for each instance and drops the ones
    // out of view on the GPU, so a frame costs one draw for each mesh and level however many cells it sees.
    readonly ResidentScene plants = new();
    readonly List<(Level[] Levels, Instance[] Instances, BatchBounds Box, int Kind)> repeated = [];
    void AddPlants(Level[] levels, Instance[] instances, Mesh source, int kind)
    {
        var (lo, hi) = Bounds(source);
        var box = new BatchBounds(lo, hi);
        repeated.Add((levels, instances, box, kind));
        var middle = (lo + hi) / 2; float reach = (hi - lo).Length() / 2, width = CellSize(kind);
        foreach (var group in instances.GroupBy(i =>
        {
            var at = Vector3.Transform(middle, i.Model) / width;
            return ((int)Floor(at.X), (int)Floor(at.Y), (int)Floor(at.Z));
        }))
        {
            var cell = group.ToArray();
            BatchBounds? bounds = null;
            if (Sways(kind))
            {
                // Art/wind.glsl shears the top of a blade by up to a fifth of its height on the GPU.
                Vector3 min = new(float.MaxValue), max = -min;
                foreach (var i in cell)
                {
                    var at = Vector3.Transform(middle, i.Model); var r = new Vector3(reach * ScaleOf(i.Model) * 1.25f);
                    min = Vector3.Min(min, at - r); max = Vector3.Max(max, at + r);
                }
                bounds = new(min, max);
            }
            for (int i = 0; i < levels.Length; i++)
                plants.Add(new(levels[i].Color, cell) { Passes = RenderPass.Color, Bounds = bounds },
                    [ResidentRange.Detail(box, levels[i].Error, i + 1 < levels.Length ? levels[i + 1].Error : float.PositiveInfinity, perInstance: true)]);
        }
    }

    static void AddTile(List<Tile> into, Level[] levels, Instance instance)
    {
        var (lo, hi) = Bounds(levels[0].Color);
        Vector3 min = new(float.MaxValue), max = -min;
        for (int i = 0; i < 8; i++)
        {
            var at = Vector3.Transform(V((i & 1) == 0 ? lo.X : hi.X, (i & 2) == 0 ? lo.Y : hi.Y, (i & 4) == 0 ? lo.Z : hi.Z), instance.Model);
            min = Vector3.Min(min, at); max = Vector3.Max(max, at);
        }
        into.Add(new(levels, [instance], min, max, ScaleOf(instance.Model)));
    }

    static (Vector3 Min, Vector3 Max) Bounds(Mesh mesh)
    {
        var lo = new Vector3(float.MaxValue); var hi = -lo;
        foreach (var v in mesh.Vertices) { lo = Vector3.Min(lo, v.Position); hi = Vector3.Max(hi, v.Position); }
        return (lo, hi);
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
    bool InView(Tile tile)
    {
        Vector3 c = (tile.Min + tile.Max) / 2, half = tile.Max - c;
        foreach (var p in planes)
            if (Vector3.Dot(p.AsVector3(), c) + p.W < -Vector3.Dot(Vector3.Abs(p.AsVector3()), half)) return false;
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
        foreach (var tile in floor)
        {
            if (!InView(tile)) continue;
            var look = LevelAt(tile, from, allowed).Color;
            scene.Batches.Add(new(new(look.Vertices, look.Indices) { Shading = Worn(look.Shading!), Maps = look.Maps, Uv1 = look.Uv1 }, tile.Rest) { Passes = RenderPass.Color });
        }
        foreach (var tile in cliffs)
            if (InView(tile)) scene.Batches.Add(new(LevelAt(tile, from, allowed).Color, tile.Rest) { Passes = RenderPass.Color });
        scene.LodPixelError = FullDetail ? 0 : DetailPixels;
        plants.AppendTo(scene);
        scene.Batches.AddRange(FullDetail ? standingFull : standing);
        AddUpcoming();
    }

    // Metres that one unit of allowed error covers, per metre of distance.
    float AllowedError() => DetailPixels * 2 * Tan(fov * PI / 360) / (Output.Height > 0 ? Output.Height : 1080);

    // Measure at the nearest point of the tile.
    Level LevelAt(Tile tile, Vector3 from, float allowed) => FullDetail ? tile.Levels[0]
        : Within(tile.Levels, allowed * Vector3.Distance(from, Vector3.Clamp(from, tile.Min, tile.Max)) / tile.Scale);

    // A cut brings a whole new set of meshes into view. Uploading them all in that frame stalls it, so the shot
    // before the cut submits a few more of them each frame at a place the camera never sees.
    static readonly float[] cuts = [10, 27];
    const float CutLead = 1.5f;
    // An instance far below the ground, for a tile the current view draws at another level.
    static readonly Instance[] unseen = [new(CreateTranslation(0, -10_000, 0), Vector4.One)];
    readonly List<(Tile Tile, Mesh Mesh)> upcoming = [];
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
        ViewPlanes(new CameraPose(eye, aim, fov * PI / 180).ViewProjection(aspect, .06f, 350));
        float allowed = AllowedError();
        foreach (var tile in floor.Concat(cliffs))
            if (InView(tile)) upcoming.Add((tile, LevelAt(tile, eye, allowed).Color));
        Direct(now);
    }

    void AddUpcoming()
    {
        if (upcoming.Count == 0) return;
        // All of them are in place a few frames before the cut.
        float done = (time - prepared.Cut + CutLead) / (CutLead - .1f);
        foreach (var (tile, mesh) in upcoming.Take((int)Ceiling(upcoming.Count * done)))
            scene.Batches.Add(new(mesh, InView(tile) ? unseen : tile.Rest) { Passes = RenderPass.Color });
    }

    // The forest is in view before the crane rises over the gorge and after it returns.
    bool Forest => time < 21 || time > 26.5f;
}
