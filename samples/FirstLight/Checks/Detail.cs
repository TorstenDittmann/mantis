// Keep the same cell IDs, instance arrays, material and shadow coverage at each level.
partial class Film
{
    internal void CheckDetail()
    {
        Output = new(1920, 1080);
        Jump(1501);
        Draw(true, 16f / 9, 0);
        var levels = cells.Where(c => c.Distant != null).DistinctBy(c => c.Mesh).ToArray();
        if (levels.Length != 2) throw new Exception("Expected fir and frond reductions");
        foreach (var (color, caster) in coniferCasters)
        {
            if (color.Indices.Length != caster.Indices.Length) throw new Exception("Caster topology changed");
            for (int i = 0; i < color.Indices.Length; i++)
                if (color.Vertices[color.Indices[i]].Position != caster.Vertices[caster.Indices[i]].Position)
                    throw new Exception("Caster vertex moved");
        }
        foreach (var cell in levels)
        {
            var mesh = cell.Distant!;
            if (mesh.Indices.Length >= cell.Mesh.Indices.Length || mesh.Shading != cell.Mesh.Shading ||
                !ReferenceEquals(mesh.Vertices, cell.Mesh.Vertices)) throw new Exception("Invalid reduction");
            Console.WriteLine($"{cell.Mesh.Indices.Length / 3} to {mesh.Indices.Length / 3} triangles");
            // Shared positions can have split normals. Every edge needs an opposite on the next face.
            HashSet<(Vector3, Vector3)> edges = [];
            for (int i = 0; i < mesh.Indices.Length; i += 3)
            {
                Vector3 a = mesh.Vertices[mesh.Indices[i]].Position, b = mesh.Vertices[mesh.Indices[i + 1]].Position,
                    c = mesh.Vertices[mesh.Indices[i + 2]].Position;
                if (Vector3.Cross(b - a, c - a).LengthSquared() == 0 ||
                    !edges.Add((a, b)) || !edges.Add((b, c)) || !edges.Add((c, a)))
                    throw new Exception("Degenerate or duplicate face");
            }
            foreach (var (a, b) in edges)
                if (!edges.Contains((b, a))) throw new Exception("Open silhouette");
        }
        Batch[] Frame(bool full)
        {
            FullDetail = full;
            return Draw(true, 16f / 9, 0).Batches.ToArray();
        }
        // At a fixed camera, more pixels should move at least one cell back to full detail.
        // Returning to the original size must restore the same level without a history reset.
        var start = Frame(false);
        Output = new(3840, 2160);
        var closer = Frame(false);
        Output = new(1920, 1080);
        var back = Frame(false);
        bool switched = false;
        for (int i = 0; i < start.Length; i++)
        {
            if (kinds.GetValueOrDefault(start[i].Mesh) != 15) continue;
            if (back[i].Mesh != start[i].Mesh || closer[i].Mesh.Indices.Length < start[i].Mesh.Indices.Length)
                throw new Exception("Unstable level selection");
            switched |= closer[i].Mesh.Indices.Length > start[i].Mesh.Indices.Length;
        }
        if (!switched) throw new Exception("Missing projected size transition");
        int reduced = 0, kept = 0;
        foreach (int tick in new[] { 1501, 1560, 1619, 1620, 1740, 1980 })
        {
            Jump(tick);
            ViewerOrbit = default;
            var original = Frame(false);
            foreach (var orbit in new ViewOrbit[] { default, new(.75f, 0, 0), new(-1, 0, 0), new(0, 0, 1), default })
            {
                ViewerOrbit = orbit;
                var reference = Frame(true);
                var candidate = Frame(false);
                if (reference.Length != candidate.Length) throw new Exception("Batch order changed");
                for (int i = 0; i < reference.Length; i++)
                {
                    var a = reference[i];
                    var b = candidate[i];
                    if (kinds.GetValueOrDefault(a.Mesh) != 15) continue;
                    if (a.Instances != b.Instances || a.Passes != b.Passes || a.ShadowCascades != b.ShadowCascades)
                        throw new Exception("Cell membership changed");
                    // The far cascade's proxy keeps every instance; its own check is CheckProxies.
                    if (a.ShadowCascades == FarCascades) continue;
                    if (a.Mesh.Vertices != b.Mesh.Vertices) throw new Exception("Cell membership changed");
                    if (a.Mesh.Indices.Length == b.Mesh.Indices.Length) kept++;
                    else reduced++;
                    if (orbit == default && original[i].Mesh != b.Mesh) throw new Exception("Return trip changed detail");
                }
            }
        }
        if (kept == 0 || reduced == 0) throw new Exception("Missing detail transition");
        Console.WriteLine($"{kept} full and {reduced} distant conifer batches");
    }
}
