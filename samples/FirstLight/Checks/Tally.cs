// Triangles each mesh kind submits over the benchmark route, per pass and sun cascade, as means per frame.
// Applies the renderer's own culling of instance blocks, so the totals match a benchmark's last frame.
partial class Film
{
    internal void Tally(bool meshes, int from, int to)
    {
        Output = new(1920, 1080);
        var sums = new SortedDictionary<(int Kind, int Triangles), long[]>(); // Four passes of triangles, then of draws.
        var draws = new long[4];
        var fitted = new CascadeBuffer();
        int frames = 0, batches = 0;
        long worst = 0;
        Jump(from);
        for (int tick = from + 1; tick <= to; tick++)
        {
            Step();
            if (tick % 12 != 0) continue;
            var frame = Draw(true, 16f / 9, 0, 1);
            var plantMeshes = PlantMeshes();
            fitted.Update(frame);
            frames++; batches += frame.Batches.Count;
            long all = 0;
            foreach (var (levels, counts, kind) in PlantLevels(frame))
                for (int i = 0; i < levels.Length; i++)
                {
                    int size = levels[i].Color.Indices.Length / 3;
                    var key = (kind, meshes ? size : 0);
                    if (!sums.TryGetValue(key, out var row)) sums[key] = row = new long[8];
                    row[3] += size * counts[i];
                    row[7]++; draws[3]++;
                    all += 2 * size * counts[i];
                }
            foreach (var b in frame.Batches)
            {
                if (plantMeshes.Contains(b.Mesh)) continue;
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
        Console.WriteLine($"{repeated.Sum(r => r.Levels.Length * r.Instances.Length):N0} plant instances on the GPU, counting every level");
        Console.WriteLine($"Texels: {string.Join(", ", fitted.Cascades.ToArray().Select(c => $"{c.Texel * 1000:0.0} mm"))}");
    }

    internal HashSet<Mesh> PlantMeshes() => repeated.SelectMany(r => r.Levels).Select(l => l.Color).ToHashSet();

    // How many plants the renderer draws at each level. It decides on the GPU, so repeat its rule here: the coarsest
    // level whose error stays within the scene's budget at the nearest depth of the instance's box.
    internal IEnumerable<(Level[] Levels, long[] Counts, int Kind)> PlantLevels(Scene frame)
    {
        var lod = LodProjection.Create(frame.ViewProjection, Output.Width, Output.Height, frame.LodPixelError);
        foreach (var (levels, instances, box, kind) in repeated)
        {
            var counts = new long[levels.Length];
            Vector3 middle = (box.Min + box.Max) / 2, half = box.Max - middle;
            foreach (var i in instances)
            {
                var m = i.Model;
                var at = Vector3.Transform(middle, m);
                var reach = Vector3.Abs(V(m.M11, m.M12, m.M13)) * half.X + Vector3.Abs(V(m.M21, m.M22, m.M23)) * half.Y
                    + Vector3.Abs(V(m.M31, m.M32, m.M33)) * half.Z;
                if (!Geometry.Visible(at - reach, at + reach, frame.ViewProjection)) continue;
                counts[Array.IndexOf(levels, Within(levels, lod.AllowedError(new(at - reach, at + reach)) / ScaleOf(m)))]++;
            }
            yield return (levels, counts, kind);
        }
    }
}
