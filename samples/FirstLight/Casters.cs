// Sun shadow casters. Each cascade takes the coarsest level of a mesh whose error stays below about a texel
// of its map, so a level serves every camera position and static depth can stay cached.
// Set FullDetail for the reference.
partial class Film
{
    // How far a caster's surface may move in each of the scene's three cascades, in metres.
    // On the benchmark route their texels cover 6, 14 and 61 mm.
    static readonly float[] CasterErrors = [.004f, .012f, .055f];
    const RenderPass Cast = RenderPass.Shadow;

    // Neighbouring cascades that settle on the same level share a batch.
    void AddCasters(Level[] levels, Instance[] instances, float scale)
    {
        if (FullDetail)
        {
            scene.Batches.Add(new(levels[0].Depth, instances) { Passes = Cast });
            return;
        }
        for (int i = 0; i < CasterErrors.Length;)
        {
            var mesh = Within(levels, CasterErrors[i] / scale).Depth;
            int mask = 0;
            do mask |= 1 << i++;
            while (i < CasterErrors.Length && Within(levels, CasterErrors[i] / scale).Depth == mesh);
            scene.Batches.Add(new(mesh, instances) { Passes = Cast, ShadowCascades = mask });
        }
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
        AddCasters(levels, at, 1);
    }
}
