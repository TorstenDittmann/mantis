// Reduced levels keep their outline, follow the camera without memory and never change what casts a shadow.
partial class Film
{
    internal void CheckDetail()
    {
        Output = new(1920, 1080);
        Jump(1501);
        View(16f / 9);
        var sets = cliffs.Concat(floor).Select(c => c.Levels).Concat(repeated.Select(r => r.Levels)).Concat(armourLevels.Values).Distinct().ToArray();
        int reduced = 0;
        foreach (var levels in sets)
        {
            var positions = levels[0].Depth.Vertices.Select(v => v.Position).ToHashSet();
            var outline = Outline(levels[0].Depth);
            for (int i = 0; i < levels.Length; i++)
            {
                var (error, color, depth) = levels[i];
                if (i > 0 && (error <= levels[i - 1].Error || depth.Indices.Length >= levels[i - 1].Depth.Indices.Length))
                    throw new Exception("Levels out of order");
                if (!depth.Vertices.All(v => positions.Contains(v.Position))) throw new Exception("Reduction invented a position");
                // A closed plant stays closed, and a tile keeps the border it shares with the next one.
                if (!Outline(depth).SetEquals(outline)) throw new Exception("Open silhouette");
                if (armourLevels.ContainsValue(levels)) continue;
                if (color.Indices.Length != depth.Indices.Length) throw new Exception("Shadow and color levels differ");
                for (int k = 0; k < color.Indices.Length; k++)
                    if (color.Vertices[color.Indices[k]].Position != depth.Vertices[depth.Indices[k]].Position)
                        throw new Exception("Shadow and color levels differ");
                reduced += Math.Min(i, 1);
            }
        }
        Console.WriteLine($"{sets.Length} meshes and tiles with {reduced} reduced levels");

        // The renderer picks the levels of plants, so the frame always holds all their meshes. Count them apart, straight
        // after each frame because they depend on its camera.
        var plantMeshes = PlantMeshes();
        long[] Plants() => PlantLevels(scene).SelectMany(p => p.Counts).ToArray();
        Batch[] Frame(RenderPass pass)
        {
            View(16f / 9);
            return scene.Batches.Where(b => b.Passes == pass && !plantMeshes.Contains(b.Mesh)).ToArray();
        }
        long Triangles(Batch[] batches, long[] plants) => batches.Sum(b => (long)b.Mesh.Indices.Length / 3 * b.Instances.Length)
            + repeated.SelectMany(r => r.Levels).Zip(plants, (level, n) => n * level.Color.Indices.Length / 3).Sum();
        // The floor wraps its mesh in a new one every frame, so compare the arrays.
        static bool Same(Batch[] a, Batch[] b) => a.Length == b.Length && a.Zip(b).All(p =>
            p.First.Mesh.Indices == p.Second.Mesh.Indices && p.First.ShadowCascades == p.Second.ShadowCascades);

        // More pixels ask for more detail. The original size brings back the same levels.
        var start = Frame(RenderPass.Color);
        var startPlants = Plants();
        Output = new(3840, 2160);
        if (Triangles(Frame(RenderPass.Color), Plants()) <= Triangles(start, startPlants)) throw new Exception("Missing projected size transition");
        Output = new(1920, 1080);
        if (!Same(start, Frame(RenderPass.Color)) || !startPlants.SequenceEqual(Plants())) throw new Exception("Unstable level selection");

        var casters = Frame(RenderPass.Shadow);
        HashSet<int> printed = [];
        foreach (int tick in new[] { 300, 900, 1501, 1560, 1619, 1620, 1740, 1980 })
        {
            Jump(tick);
            ViewerOrbit = default;
            var original = Frame(RenderPass.Color);
            var originalPlants = Plants();
            foreach (var orbit in new ViewOrbit[] { default, new(.75f, 0, 0), new(-1, 0, 0), new(0, 0, 1), default })
            {
                ViewerOrbit = orbit;
                if (!Same(casters, Frame(RenderPass.Shadow))) throw new Exception("Casters followed the camera");
                var candidate = Frame(RenderPass.Color);
                var candidatePlants = Plants();
                if (orbit == default && (!Same(original, candidate) || !originalPlants.SequenceEqual(candidatePlants))) throw new Exception("Return trip changed detail");
                FullDetail = true;
                var reference = Frame(RenderPass.Color);
                var referencePlants = Plants();
                FullDetail = false;
                if (reference.Length != candidate.Length || !reference.Zip(candidate).All(p => p.First.Instances.SequenceEqual(p.Second.Instances)))
                    throw new Exception("Reduced frame lost instances");
                if (referencePlants.Sum() != candidatePlants.Sum()) throw new Exception("Reduced frame lost plants");
                if (printed.Add(tick))
                {
                    long full = Triangles(reference, referencePlants), fewer = Triangles(candidate, candidatePlants);
                    Console.WriteLine($"tick {tick}: {full:N0} to {fewer:N0} camera triangles");
                    if (fewer >= full) throw new Exception("No reduction");
                }
            }
        }
    }

    // The frames before a cut submit every mesh the first frame after it shows, where the camera cannot see them.
    internal void CheckCuts()
    {
        Output = new(1920, 1080);
        foreach (int cut in cuts.Select(c => (int)(c * 60)))
        {
            Jump(cut - 1);
            View(16f / 9);
            var before = scene.Batches.Where(b => b.Passes == RenderPass.Color).ToArray();
            var submitted = before.Select(b => b.Mesh.Indices).ToHashSet();
            var seen = floor.Concat(cliffs).Where(InView).Select(c => c.Rest).ToHashSet();
            // Each tile in view draws once, at the level of this shot.
            if (before.Where(b => seen.Contains(b.Instances)).GroupBy(b => b.Instances).Any(g => g.Count() > 1)) throw new Exception("Doubled tile");
            int early = before.Count(b => b.Instances == unseen);
            Step();
            View(16f / 9);
            if (upcoming.Count != 0) throw new Exception("Upcoming meshes outlived the cut");
            var tileInstances = floor.Concat(cliffs).Select(c => c.Rest).ToHashSet();
            var after = scene.Batches.Where(b => b.Passes == RenderPass.Color && tileInstances.Contains(b.Instances)).ToArray();
            int late = after.Count(b => !submitted.Contains(b.Mesh.Indices));
            Console.WriteLine($"cut at tick {cut}: {after.Length} batches in view, {early} loaded out of sight, {late} not loaded before");
            if (late != 0) throw new Exception("A cut uploads meshes");
        }
    }

    // Edges without a neighbour running the other way.
    static HashSet<(Vector3, Vector3)> Outline(Mesh mesh)
    {
        HashSet<(Vector3, Vector3)> edges = [];
        for (int i = 0; i < mesh.Indices.Length; i++)
            edges.Add((mesh.Vertices[mesh.Indices[i]].Position, mesh.Vertices[mesh.Indices[i % 3 == 2 ? i - 2 : i + 1]].Position));
        return edges.Where(e => !edges.Contains((e.Item2, e.Item1))).ToHashSet();
    }
}
