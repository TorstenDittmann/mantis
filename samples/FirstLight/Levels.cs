// Reduced meshes for everything that repeats or covers ground. A level is accurate to a known error, so
// Cull.cs can take the coarsest one whose error stays under a pixel, and Casters.cs the coarsest one whose
// error stays under a texel of each sun cascade.
partial class Film
{
    // Color carries the material. Depth holds the same triangles as positions alone, for the shadow maps.
    // Error is how far the surface may lie from the source mesh, in model units.
    internal readonly record struct Level(float Error, Mesh Color, Mesh Depth);

    // The errors to try. Plants and stones are about one unit tall and are scaled by their instances.
    // Ground and cliffs are in metres.
    static readonly float[] PropErrors = [.005f, .0075f, .01f, .015f, .02f, .03f, .04f, .06f, .08f, .12f, .16f, .24f],
        GroundErrors = [CasterErrors[1], CasterErrors[2]];

    // Every source mesh at every error, starting with a copy that only joins the vertices shading had split.
    static Mesh[][] Reductions((Mesh Source, float[] Errors)[] meshes)
    {
        var reduced = Array.ConvertAll(meshes, m => new Mesh[m.Errors.Length + 1]);
        var jobs = meshes.SelectMany((m, i) => Enumerable.Range(0, m.Errors.Length + 1).Select(level => (i, level)))
            .OrderByDescending(j => meshes[j.i].Source.Indices.Length).ToArray();
        Parallel.For(0, jobs.Length, n =>
        {
            var (i, level) = jobs[n];
            var (source, errors) = meshes[i];
            reduced[i][level] = level == 0 ? MeshReducer.ShadowProxy(source, 1) : MeshReducer.ShadowProxy(source, .001f, errors[level - 1]);
        });
        return reduced;
    }

    // Keep the levels worth another index buffer. dress adds the material to a reduced copy of the source.
    Level[] LevelsOf(Mesh source, Mesh[] reductions, float[] errors, Func<Mesh, Mesh> dress)
    {
        List<Level> levels = [new(0, dress(source), reductions[0])];
        for (int i = 0; i < errors.Length; i++)
        {
            var depth = reductions[i + 1];
            if (depth.Indices.Length > levels[^1].Depth.Indices.Length * .85f) continue;
            levels.Add(new(errors[i], dress(Restored(source, depth)), depth));
        }
        foreach (var level in levels) kinds[level.Depth] = kinds.GetValueOrDefault(level.Color);
        return levels.ToArray();
    }

    // The coarsest level within an error.
    static Level Within(Level[] levels, float error)
    {
        int i = levels.Length - 1;
        while (i > 0 && levels[i].Error > error) i--;
        return levels[i];
    }

    // Reduction only moves triangle corners between source positions. Give every corner the source vertex at its
    // position whose normal suits the new face best, so creases stay sharp and the material keeps its inputs.
    static Mesh Restored(Mesh source, Mesh depth)
    {
        var at = source.Vertices;
        var first = new Dictionary<Vector3, int>(at.Length);
        var next = new int[at.Length];
        for (int i = 0; i < at.Length; i++)
        {
            next[i] = first.GetValueOrDefault(at[i].Position, -1);
            first[at[i].Position] = i;
        }
        var copies = new Dictionary<int, uint>();
        var vertices = new List<Vertex>();
        var indices = new uint[depth.Indices.Length];
        for (int i = 0; i < indices.Length; i += 3)
        {
            Vector3 a = depth.Vertices[depth.Indices[i]].Position, b = depth.Vertices[depth.Indices[i + 1]].Position,
                c = depth.Vertices[depth.Indices[i + 2]].Position;
            var face = Vector3.Cross(b - a, c - a);
            for (int k = 0; k < 3; k++)
            {
                int best = -1;
                for (int j = first[depth.Vertices[depth.Indices[i + k]].Position]; j >= 0; j = next[j])
                    if (best < 0 || Vector3.Dot(at[j].Normal, face) > Vector3.Dot(at[best].Normal, face)) best = j;
                if (!copies.TryGetValue(best, out uint copy))
                {
                    copies[best] = copy = (uint)vertices.Count;
                    vertices.Add(at[best]);
                }
                indices[i + k] = copy;
            }
        }
        return new(vertices.ToArray(), indices);
    }

    // Cut a large mesh into tiles with their own vertices, so each pass can skip the ones it does not see.
    // Reduction holds the open edges of a tile still, so neighbours meet at any pair of levels.
    static Mesh[] Tiles(Mesh mesh, float size)
    {
        var tiles = new Dictionary<(int, int, int), (Dictionary<uint, uint> Copies, List<Vertex> Vertices, List<uint> Indices)>();
        for (int i = 0; i < mesh.Indices.Length; i += 3)
        {
            var c = (mesh.Vertices[mesh.Indices[i]].Position + mesh.Vertices[mesh.Indices[i + 1]].Position + mesh.Vertices[mesh.Indices[i + 2]].Position) / (3 * size);
            var key = ((int)Floor(c.X), (int)Floor(c.Y), (int)Floor(c.Z));
            if (!tiles.TryGetValue(key, out var tile)) tiles[key] = tile = ([], [], []);
            for (int k = 0; k < 3; k++)
            {
                uint index = mesh.Indices[i + k];
                if (!tile.Copies.TryGetValue(index, out uint copy))
                {
                    tile.Copies[index] = copy = (uint)tile.Vertices.Count;
                    tile.Vertices.Add(mesh.Vertices[index]);
                }
                tile.Indices.Add(copy);
            }
        }
        return tiles.Values.Select(t => new Mesh(t.Vertices.ToArray(), t.Indices.ToArray())).ToArray();
    }
}
