// Reduced levels keep their outline, follow the camera without memory and never change what casts a shadow.
partial class Film
{
    internal void CheckDetail()
    {
        Output = new(1920, 1080);
        Jump(1501);
        View(16f / 9);
        var sets = cells.Concat(floor).Select(c => c.Levels).Concat(armourLevels.Values).Distinct().ToArray();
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

        Batch[] Frame(RenderPass pass) => View(16f / 9).Batches.Where(b => b.Passes == pass).ToArray();
        long Triangles(Batch[] batches) => batches.Sum(b => (long)b.Mesh.Indices.Length / 3 * b.Instances.Length);
        // The floor wraps its mesh in a new one every frame, so compare the arrays.
        static bool Same(Batch[] a, Batch[] b) => a.Length == b.Length && a.Zip(b).All(p =>
            p.First.Mesh.Indices == p.Second.Mesh.Indices && p.First.ShadowCascades == p.Second.ShadowCascades);

        // More pixels ask for more detail. The original size brings back the same levels.
        var start = Frame(RenderPass.Color);
        Output = new(3840, 2160);
        if (Triangles(Frame(RenderPass.Color)) <= Triangles(start)) throw new Exception("Missing projected size transition");
        Output = new(1920, 1080);
        if (!Same(start, Frame(RenderPass.Color))) throw new Exception("Unstable level selection");

        var casters = Frame(RenderPass.Shadow);
        HashSet<int> printed = [];
        foreach (int tick in new[] { 300, 900, 1501, 1560, 1619, 1620, 1740, 1980 })
        {
            Jump(tick);
            ViewerOrbit = default;
            var original = Frame(RenderPass.Color);
            Instance[] Pollen() => scene.Batches.Where(b => b.Mesh == moteMesh).SelectMany(b => b.Instances).ToArray();
            var glints = Pollen();
            if (tick == 900 && (glints.Length >= pollen.Length || !glints.Any(i => i.Color.X > 0)))
                throw new Exception("Close shot needs a visible subset of the forest pollen");
            if (tick == 1501 && (glints.Length > 0 || original.Any(b => b.Mesh == leaves.Mesh)))
                throw new Exception("Forest particles followed the camera out over the gorge");
            if (tick == 1740 && !original.Any(b => b.Mesh == flock)) throw new Exception("No birds in the sunrise shot");
            foreach (var orbit in new ViewOrbit[] { default, new(.75f, 0, 0), new(-1, 0, 0), new(0, 0, 1), default })
            {
                ViewerOrbit = orbit;
                if (!Same(casters, Frame(RenderPass.Shadow))) throw new Exception("Casters followed the camera");
                var candidate = Frame(RenderPass.Color);
                if (orbit == default && !Same(original, candidate)) throw new Exception("Return trip changed detail");
                if (orbit == default && !glints.SequenceEqual(Pollen())) throw new Exception("Orbit left stale pollen");
                FullDetail = true;
                var reference = Frame(RenderPass.Color);
                FullDetail = false;
                if (reference.Length != candidate.Length || !reference.Zip(candidate).All(p => p.First.Instances.SequenceEqual(p.Second.Instances)))
                    throw new Exception("Reduced frame lost instances");
                if (printed.Add(tick))
                {
                    Console.WriteLine($"tick {tick}: {Triangles(reference):N0} to {Triangles(candidate):N0} camera triangles");
                    if (Triangles(candidate) >= Triangles(reference)) throw new Exception("No reduction");
                }
            }
        }
        Jump(60 * 52);
        if (Frame(RenderPass.Color).Any(b => b.Mesh == flock)) throw new Exception("Flock still drawn after leaving the frame");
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
            var seen = floor.Concat(cells).Where(c => InView(c.Center, c.Radius)).Select(c => c.Rest).ToHashSet();
            // Each cell in view draws once, at the level of this shot.
            if (before.Where(b => seen.Contains(b.Instances)).GroupBy(b => b.Instances).Any(g => g.Count() > 1)) throw new Exception("Doubled cell");
            int early = before.Count(b => b.Instances == unseen);
            Step();
            View(16f / 9);
            if (upcoming.Count != 0) throw new Exception("Upcoming meshes outlived the cut");
            var cellInstances = floor.Concat(cells).Select(c => c.Rest).ToHashSet();
            var after = scene.Batches.Where(b => b.Passes == RenderPass.Color && cellInstances.Contains(b.Instances)).ToArray();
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
