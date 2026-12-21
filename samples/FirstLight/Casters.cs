// Shadow proxies for the far sun cascade. Its texels are several centimetres wide, so bark, stones,
// cliffs and conifers cast from reduced, depth-only copies there that stay within about a texel of
// the original surface. The near cascades keep the meshes
// the camera sees. Set FullDetail for the reference.
partial class Film
{
    // Bits of Batch.ShadowCascades. The scene has three cascades.
    const int NearCascades = 0b011, FarCascades = Batch.AllCascades & ~NearCascades;
    // The fewest triangles a proxy keeps, as a share, and the smallest mesh worth reducing.
    const float ProxyShare = .25f;
    const int ProxyMinimum = 16;
    // The farthest a proxy surface may move, in metres: about a texel of the far cascade.
    const float ProxyDeviation = .05f;
    readonly Dictionary<Mesh, Mesh?> proxies = [];
    Dictionary<Mesh, float>? largest;

    // The largest scale any placement gives a dressed mesh, to turn metres into model units.
    float LargestScale(Mesh mesh)
    {
        if (largest == null)
        {
            largest = [];
            foreach (var b in place)
            {
                if (!kinds.TryGetValue(b.Mesh, out int kind) || kind is not (2 or 4 or 15 or 18)) continue;
                var look = Dress(b.Mesh);
                float scale = largest.GetValueOrDefault(look);
                foreach (var i in b.Instances)
                {
                    var m = i.Model;
                    scale = Max(scale, Max(V(m.M11, m.M12, m.M13).Length(), Max(V(m.M21, m.M22, m.M23).Length(), V(m.M31, m.M32, m.M33).Length())));
                }
                largest[look] = scale;
            }
        }
        // A distant conifer level shares the placements of its full mesh.
        if (largest.TryGetValue(mesh, out float found)) return found;
        var full = cells.FirstOrDefault(c => c.Distant == mesh)?.Mesh;
        return full != null ? largest.GetValueOrDefault(full, 1) : 1;
    }

    // Reduce every caster together at load, so none of them stalls a later shot.
    void PrepareProxies(List<Batch> batches)
    {
        var meshes = batches.Where(b => (b.Passes & RenderPass.Shadow) != 0).Select(b => b.Mesh)
            .Concat(cells.Where(c => !Undergrowth(c.Kind)).Select(c => c.Distant ?? c.Mesh))
            .Distinct().Where(Reducible).ToArray();
        // The scales fill a shared table on first use.
        var limits = Array.ConvertAll(meshes, ProxyLimit);
        var reduced = new Mesh[meshes.Length];
        Parallel.For(0, meshes.Length, i => reduced[i] = MeshReducer.ShadowProxy(meshes[i], ProxyShare, limits[i]));
        for (int i = 0; i < meshes.Length; i++) KeepProxy(meshes[i], reduced[i]);
    }

    bool Reducible(Mesh mesh) =>
        mesh.Shading?.Shader.Vertex == null && mesh.Indices.Length / 3 is >= ProxyMinimum and <= MeshReducer.MaxTriangles &&
        kinds.GetValueOrDefault(mesh) is 2 or 4 or 15 or 18;

    float ProxyLimit(Mesh mesh) => ProxyDeviation / Max(LargestScale(mesh), 1e-3f);

    Mesh? KeepProxy(Mesh mesh, Mesh? proxy)
    {
        if (proxy?.Indices.Length >= mesh.Indices.Length * .9f) proxy = null;
        if (proxy != null) kinds[proxy] = kinds[mesh];
        return proxies[mesh] = proxy;
    }

    // A depth-only copy, or null for meshes that move in their vertex function, cut out in their maps or are small.
    Mesh? ProxyOf(Mesh mesh)
    {
        if (proxies.TryGetValue(mesh, out var done)) return done;
        return KeepProxy(mesh, Reducible(mesh) ? MeshReducer.ShadowProxy(mesh, ProxyShare, ProxyLimit(mesh)) : null);
    }

    // Add a caster with its detailed mesh in the near cascades and its proxy in the far one.
    void AddCaster(Batch batch, Mesh? proxyFor = null)
    {
        var proxy = ProxyOf(proxyFor ?? batch.Mesh);
        if (proxy == null)
        {
            scene.Batches.Add(batch);
            return;
        }
        // The reference keeps the same batches, with the detailed mesh in the far cascade too.
        scene.Batches.Add(batch with { ShadowCascades = NearCascades });
        scene.Batches.Add(new(FullDetail ? batch.Mesh : proxy, batch.Instances) { Passes = RenderPass.Shadow, ShadowCascades = FarCascades });
    }
}
