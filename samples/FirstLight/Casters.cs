// Sun shadow casters. Each cascade takes the coarsest level of a mesh whose error stays below about a texel
// of its map, so a level serves every camera position and static depth can stay cached.
// Set FullDetail for the reference.
partial class Film
{
    // How far a caster's surface may move in each of the scene's three cascades, in metres.
    // On the benchmark route their texels cover 6, 14 and 61 mm.
    static readonly float[] CasterErrors = [.004f, .012f, .055f];
    const RenderPass Cast = RenderPass.Shadow;

    // Neighbouring cascades that settle on the same level share a batch. The mask limits which of them to serve.
    static void AddCasters(List<Batch> into, Level[] levels, Instance[] instances, float scale, bool full, int serve = 0b111)
    {
        if (full)
        {
            into.Add(new(levels[0].Depth, instances) { Passes = Cast });
            return;
        }
        for (int i = 0; i < CasterErrors.Length;)
        {
            var mesh = Within(levels, CasterErrors[i] / scale).Depth;
            int mask = 0;
            do mask |= 1 << i++;
            while (i < CasterErrors.Length && Within(levels, CasterErrors[i] / scale).Depth == mesh);
            if ((mask &= serve) != 0) into.Add(new(mesh, instances) { Passes = Cast, ShadowCascades = mask });
        }
    }

    // Everything that stands still casts from these batches in every frame, whatever the camera sees. The low sun
    // throws shadows a long way, and a set that never changes lets the renderer keep the depth of a map that holds
    // still. The two near cascades cover little ground and take the instances by ground cell. The last one covers
    // most of the scene and takes them all at once, in blocks of 64 neighbours.
    readonly List<Batch> standing = [], standingFull = [];
    const float CasterCell = 14;
    void AddStanding(Level[] levels, Instance[] instances)
    {
        foreach (var sizes in instances.GroupBy(i => (int)Floor(Log(ScaleOf(i.Model)) / Log(2.5f))))
        {
            var sorted = sizes.OrderBy(i => Curve(i.Model.Translation)).ToArray();
            float scale = sorted.Max(i => ScaleOf(i.Model));
            AddCasters(standing, levels, sorted, scale, full: false, 0b100);
            AddCasters(standingFull, levels, sorted, scale, full: true);
            foreach (var cell in sorted.GroupBy(i => (Floor(i.Model.Translation.X / CasterCell), Floor(i.Model.Translation.Z / CasterCell))))
                AddCasters(standing, levels, cell.ToArray(), scale, full: false, 0b011);
        }
    }

    // The order of ground positions along a Z curve of 2 m squares.
    static uint Curve(Vector3 at)
    {
        uint x = (uint)Math.Clamp((at.X + 256) / 2, 0, 255), z = (uint)Math.Clamp((at.Z + 256) / 2, 0, 255), order = 0;
        for (int bit = 0; bit < 8; bit++) order |= (x >> bit & 1) << 2 * bit | (z >> bit & 1) << 2 * bit + 1;
        return order;
    }

    // Tiles serve the two near cascades. The last one covers most of the scene, so it draws them all at once.
    void AddTerrain(IEnumerable<Level[]> tiles)
    {
        var far = new List<Mesh>();
        foreach (var levels in tiles)
        {
            AddCasters(standingFull, levels, [one], 1, full: true);
            Mesh near = Within(levels, CasterErrors[0]).Depth, middle = Within(levels, CasterErrors[1]).Depth;
            if (near == middle) standing.Add(new(near, [one]) { Passes = Cast, ShadowCascades = 0b011 });
            else
            {
                standing.Add(new(near, [one]) { Passes = Cast, ShadowCascades = 0b001 });
                standing.Add(new(middle, [one]) { Passes = Cast, ShadowCascades = 0b010 });
            }
            far.Add(Within(levels, CasterErrors[2]).Depth);
        }
        List<Vertex> vertices = []; List<uint> indices = [];
        foreach (var mesh in far)
        {
            uint offset = (uint)vertices.Count;
            foreach (uint index in mesh.Indices) indices.Add(offset + index);
            vertices.AddRange(mesh.Vertices);
        }
        standing.Add(new(new(vertices.ToArray(), indices.ToArray()), [one]) { Passes = Cast, ShadowCascades = 0b100 });
    }

    // The armour is modelled at full size and its pieces only move as rigid bodies. The film never leaves the
    // knight, so the camera keeps the source and the levels serve the shadow maps alone.
    readonly Dictionary<Mesh, Level[]> armourLevels = [];
    static readonly float[] ArmourErrors = [CasterErrors[0], CasterErrors[1], CasterErrors[2] / 2];
    void PrepareArmour()
    {
        var meshes = armour.Select(a => a.mesh).Where(m => kinds[m] is 9 or 10 or 12).Distinct().ToArray();
        var reduced = Reductions(Array.ConvertAll(meshes, m => (m, ArmourErrors)));
        for (int i = 0; i < meshes.Length; i++)
            armourLevels[meshes[i]] = LevelsOf(meshes[i], reduced[i], ArmourErrors, m => m);
    }

    void AddArmour(Mesh mesh, Matrix4x4 bone)
    {
        Instance[] at = [new(bone, Vector4.One)];
        if (!armourLevels.TryGetValue(mesh, out var levels))
        {
            scene.Batches.Add(new(Dress(mesh), at));
            return;
        }
        scene.Batches.Add(new(Dress(mesh), at) { Passes = RenderPass.Color });
        AddCasters(scene.Batches, levels, at, 1, FullDetail);
    }
}
