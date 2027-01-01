using System.Numerics;
using System.Runtime.InteropServices;

namespace Mantis.Rendering;

/// <summary>Chooses the blocks of splats to draw: inside the view, and as coarse as their distance allows.</summary>
internal sealed class SplatSelection
{
    /// <summary>A block of a cloud, and the index of its instance in the scene.</summary>
    public readonly record struct Entry(int Block, int Instance);

    private readonly List<Entry> _entries = [];
    // Borrow until the next Update. Upload walks this once for every visible block.
    public ReadOnlySpan<Entry> Entries => CollectionsMarshal.AsSpan(_entries);
    /// <summary>Splats in the chosen blocks.</summary>
    public int Splats { get; private set; }
    /// <summary>The error in pixels that made them fit the budget.</summary>
    public float PixelError { get; private set; }
    /// <summary>Distances from the eye to the nearest and the farthest place that a chosen splat can have.</summary>
    public (float Near, float Far) Range { get; private set; }

    /// <param name="limit">Most blocks that the buffers of the device can hold.</param>
    public void Update(Scene scene, Vector3 eye, int width, int height, int limit)
    {
        limit = Math.Min(limit, scene.SplatBudget / SplatCloud.BlockSize);
        PixelError = scene.SplatPixelError;
        // Each step makes the picture softer by half. What is still too much at the coarsest level is cut at the limit.
        for (int attempt = 0; ; attempt++)
        {
            var lod = LodProjection.Create(scene.ViewProjection, width, height, PixelError);
            // After an overflow, try the intermediate levels without building a list or measuring distances.
            // Usually the first attempt fits. The final attempt always accepts the first 'limit' visible blocks.
            if ((attempt is 0 or 24 || Collect(scene, eye, lod, false, limit, countOnly: true)) &&
                Collect(scene, eye, lod, attempt == 24, limit, countOnly: false)) return;
            PixelError = MathF.Max(PixelError, .5f) * 1.5f;
        }
    }

    private bool Collect(Scene scene, Vector3 eye, LodProjection lod, bool last, int limit, bool countOnly)
    {
        _entries.Clear();
        Splats = 0;
        int count = 0;
        float near = float.PositiveInfinity, far = 0;
        for (int i = 0; i < scene.Splats.Count; i++)
        {
            var (cloud, model) = (scene.Splats[i].Cloud, scene.Splats[i].Model);
            if (scene.Splats[i].Opacity == 0) continue;
            var view = new Geometry.ClipVolume(model * scene.ViewProjection);
            float scale = 0;
            Vector3 local = default;
            if (!countOnly)
            {
                scale = SplatSource.Decompose(model).Scale;
                Matrix4x4.Invert(model, out var inverse);
                local = Vector3.Transform(eye, inverse);
            }
            foreach (ref readonly var group in cloud.Groups.AsSpan())
            {
                var (min, max) = group.Bounds;
                if (!view.Visible(min, max)) continue;
                float allowed = lod.LocalLimit((min + max) * .5f, (max - min) * .5f, model);
                int own = 0;
                while (own + 1 < SplatCloud.MaxLevels && group.Levels[own + 1].Blocks > 0 && group.Levels[own + 1].Error <= allowed) own++;
                var level = group.Levels[own];
                // Enclose includes the reach of every block at every level, including after loading.
                bool inside = level.Blocks > 1 && view.Contains(min, max);
                if (countOnly && inside)
                {
                    count += level.Blocks;
                    if (count > limit) return false;
                    continue;
                }
                for (int b = level.First; b < level.First + level.Blocks; b++)
                {
                    var bounds = cloud.BlockBounds[b];
                    if (!inside && !view.Visible(bounds.Min, bounds.Max)) continue;
                    if (count == limit)
                    {
                        if (!last) return false;
                        goto Finished;
                    }
                    count++;
                    if (countOnly) continue;
                    _entries.Add(new(b, i));
                    Splats += (int)cloud.Blocks[b * SplatCloud.BlockWords + SplatCloud.BlockWords - 1];
                    near = MathF.Min(near, scale * Vector3.Distance(local, Vector3.Clamp(local, bounds.Min, bounds.Max)));
                    far = MathF.Max(far, scale * Vector3.Max(Vector3.Abs(local - bounds.Min), Vector3.Abs(local - bounds.Max)).Length());
                }
            }
        }
    Finished:
        if (countOnly) return true;
        // Sixteen octaves in 16 bits still tell distances apart that differ by a six-thousandth.
        far = MathF.Max(far, 1e-6f);
        Range = (MathF.Max(near, far / 65536), far);
        return true;
    }
}
