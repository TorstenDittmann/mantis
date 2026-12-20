// Triangles handed to the renderer per mesh kind, pass, mesh size and cascade mask over the benchmark route,
// before the renderer's own culling, as per-frame means.
partial class Film
{
    internal void Tally()
    {
        Output = new(1920, 1080);
        var sums = new SortedDictionary<(int Kind, string Pass), (long Tris, long Batches)>();
        int frames = 0;
        for (int tick = 1501; tick <= 1740; tick += 1)
        {
            Jump(tick);
            var frame = Draw(true, 16f / 9, 0);
            frames++;
            foreach (var b in frame.Batches)
            {
                int kind = kinds.GetValueOrDefault(b.Mesh);
                string pass = b.Passes.ToString();
                var key = (kind, $"{pass} {b.Mesh.Indices.Length / 3} {(b.ShadowCascades == Batch.AllCascades ? "" : Convert.ToString(b.ShadowCascades, 2))}");
                sums.TryGetValue(key, out var s);
                sums[key] = (s.Tris + (long)b.Mesh.Indices.Length / 3 * b.Instances.Length, s.Batches + 1);
            }
        }
        foreach (var ((kind, pass), (tris, batches)) in sums)
            Console.WriteLine($"{kind,3} {pass,-40} {tris / frames,12:N0} tris {batches / (double)frames,8:0.0} batches");
    }
}
