using System.Numerics;

namespace Mantis.Rendering;

/// <summary>Chooses the blocks of splats to draw: inside the view, and as coarse as their distance allows.</summary>
internal sealed class SplatSelection
{
    /// <summary>A block of a cloud, and the index of its instance in the scene.</summary>
    public readonly record struct Entry(int Block, int Instance);

    private readonly List<Entry> _entries = [];
    public IReadOnlyList<Entry> Entries => _entries;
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
            if (Collect(scene, eye, LodProjection.Create(scene.ViewProjection, width, height, PixelError), attempt == 24, limit)) return;
            PixelError = MathF.Max(PixelError, .5f) * 1.5f;
        }
    }

    private bool Collect(Scene scene, Vector3 eye, LodProjection lod, bool last, int limit)
    {
        _entries.Clear();
        Splats = 0;
        float near = float.PositiveInfinity, far = 0;
        for (int i = 0; i < scene.Splats.Count; i++)
        {
            var (cloud, model) = (scene.Splats[i].Cloud, scene.Splats[i].Model);
            if (scene.Splats[i].Opacity == 0) continue;
            var view = model * scene.ViewProjection;
            float scale = SplatSource.Decompose(model).Scale;
            Matrix4x4.Invert(model, out var inverse);
            var local = Vector3.Transform(eye, inverse);
            foreach (ref readonly var group in cloud.Groups.AsSpan())
            {
                var (min, max) = group.Bounds;
                if (!Geometry.Visible(min, max, view)) continue;
                float allowed = lod.LocalLimit((min + max) * .5f, (max - min) * .5f, model);
                int own = 0;
                while (own + 1 < SplatCloud.MaxLevels && group.Levels[own + 1].Blocks > 0 && group.Levels[own + 1].Error <= allowed) own++;
                var level = group.Levels[own];
                for (int b = level.First; b < level.First + level.Blocks; b++)
                {
                    var bounds = cloud.BlockBounds[b];
                    if (!Geometry.Visible(bounds.Min, bounds.Max, view)) continue;
                    if (_entries.Count == limit)
                    {
                        if (!last) return false;
                        break;
                    }
                    _entries.Add(new(b, i));
                    Splats += (int)cloud.Blocks[b * SplatCloud.BlockWords + SplatCloud.BlockWords - 1];
                    near = MathF.Min(near, scale * Vector3.Distance(local, Vector3.Clamp(local, bounds.Min, bounds.Max)));
                    far = MathF.Max(far, scale * Vector3.Max(Vector3.Abs(local - bounds.Min), Vector3.Abs(local - bounds.Max)).Length());
                }
            }
        }
        // Sixteen octaves in 16 bits still tell distances apart that differ by a six-thousandth.
        far = MathF.Max(far, 1e-6f);
        Range = (MathF.Max(near, far / 65536), far);
        return true;
    }
}
