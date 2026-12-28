// Triangles each mesh kind submits over the benchmark route, per pass and sun cascade, as means per frame.
// Applies the renderer's own culling of instance blocks, so the totals match a benchmark's last frame.
partial class Film
{
    internal void Tally(bool meshes)
    {
        Output = new(1920, 1080);
        var sums = new SortedDictionary<(int Kind, int Triangles), long[]>(); // Four passes of triangles, then of draws.
        var draws = new long[4];
        var fitted = new CascadeBuffer();
        int frames = 0, batches = 0;
        long worst = 0;
        Jump(1500);
        // Logical payloads of the full-detail path. Packing, staging and multiple passes are separate costs.
        int stride = System.Runtime.CompilerServices.Unsafe.SizeOf<Vertex>();
        Console.WriteLine($"Dynamic vertex bytes per rebuild: cape {cape.Vertices.Length * stride}, hair {hair.Vertices.Length * stride}. " +
            $"Unexpanded guide positions: {Guides * Steps * System.Runtime.CompilerServices.Unsafe.SizeOf<Vector3>()} bytes.");
        for (int tick = 1501; tick <= 1740; tick++)
        {
            Step();
            if (tick % 12 != 0) continue;
            var frame = Draw(true, 16f / 9, 0, 1);
            fitted.Update(frame);
            frames++; batches += frame.Batches.Count;
            long all = 0;
            foreach (var b in frame.Batches)
            {
                int size = b.Mesh.Indices.Length / 3;
                var key = (kinds.GetValueOrDefault(b.Mesh, -1), meshes ? size : 0);
                if (!sums.TryGetValue(key, out var row)) sums[key] = row = new long[8];
                for (int pass = 0; pass < 4; pass++)
                {
                    bool shadow = pass < 3;
                    if ((b.Passes & (shadow ? RenderPass.Shadow : RenderPass.Color)) == 0 ||
                        shadow && (b.ShadowCascades & 1 << pass) == 0) continue;
                    var blocks = InstanceBlocks.Of(b);
                    var view = shadow ? fitted.Matrix(pass) : frame.ViewProjection;
                    bool open = false;
                    for (int i = 0; i < blocks.Count; i++)
                    {
                        bool visible = Geometry.Visible(blocks.Min(i), blocks.Max(i), view);
                        if (visible)
                        {
                            long count = (long)size * Math.Min(InstanceBlocks.Size, b.Instances.Length - i * InstanceBlocks.Size);
                            row[pass] += count;
                            // The camera depth pass draws the opaque set again.
                            all += shadow ? count : 2 * count;
                            if (!open) { draws[pass]++; row[pass + 4]++; }
                        }
                        open = visible;
                    }
                }
            }
            worst = Math.Max(worst, all);
        }
        Console.WriteLine($"{"kind",4} {"mesh",7} {"near",11} {"middle",11} {"far",11} {"camera",11}");
        foreach (var ((kind, size), row) in sums)
            Console.WriteLine($"{kind,4} {size,7} {string.Join(' ', row.Take(4).Select(n => $"{n / frames,11:N0}"))}   draws {string.Join(' ', row.Skip(4).Select(n => $"{n / frames,4}"))}");
        var total = Enumerable.Range(0, 4).Select(i => sums.Values.Sum(r => r[i]) / frames).ToArray();
        Console.WriteLine($"{"all",4} {"",7} {string.Join(' ', total.Select(n => $"{n,11:N0}"))}");
        Console.WriteLine($"{"draws",5} {"",6} {string.Join(' ', draws.Select(n => $"{n / frames,11:N0}"))}");
        Console.WriteLine($"{batches / frames:N0} batches. All passes: {total[0] + total[1] + total[2] + 2 * total[3]:N0} mean, {worst:N0} at the heaviest sampled tick");
        Console.WriteLine($"Texels: {string.Join(", ", fitted.Cascades.ToArray().Select(c => $"{c.Texel * 1000:0.0} mm"))}");
    }
}
