using System.Numerics;
using Mantis.Rendering;
using MantisProject.Homes;
using static MantisProject.Exact;

namespace MantisProject.Coast;

/// <summary>The edge of the bay: rocks that have come down from its hills and lie in the water, black where it reaches them. None lie on the beach.</summary>
internal static class Strand
{
    private const float Until = 780, Reach = 185;
    // Further out the land is drawn coarse and lower than it is, and stones would hang over it.
    private static readonly Vector3 Middle = Bay.Village + Scale(Bay.Out, 48);
    private static readonly Look Rock = new("fieldstone", new Wear(.4f, .3f, .30f, .8f) { Uneven = 1, Relief = 1.5f, Tint = new(.62f, .62f, .60f, 1) }, .45f, true);

    /// <summary>Where each lies, how large it is, which of the shapes it has and how it is turned.</summary>
    public static readonly Lazy<(Vector3 At, float Size, int Kind, float Turn)[]> All = new(() =>
    {
        var all = new List<(Vector3, float, int, float)>(); int k = 0;
        for (float z = 560; z < Until; z += 2.6f) for (float x = -330; x < -50; x += 2.6f, k++)
        {
            float px = x + 2.4f * Maker.Dice(k, 951), pz = z + 2.4f * Maker.Dice(k, 952), off = Bay.Off(px, pz); if (off is < -4 or > 5 || Far(new(px, 0, pz), Bay.Village) < 84 || Far(new(px, 0, pz), Middle) > Reach || Isle.RoadOff(px, pz) < 7) continue;
            // They lie in heaps, with empty shore between them, and the largest at the edge.
            float heap = Maker.Wave(px * .045f, pz * .045f, 953) + .35f * Maker.Wave(px * .17f, pz * .17f, 954); if (Maker.Dice(k, 955) > .16f + 1.9f * Math.Max(0, heap)) continue;
            // None hangs on a cliff.
            float high = Ground.Height(px, pz); if (high > Isle.Sea + .5f && new Vector2(Ground.Height(px + 1, pz) - Ground.Height(px - 1, pz), Ground.Height(px, pz + 1) - Ground.Height(px, pz - 1)).Length() > .7f) continue;
            float d = Maker.Dice(k, 956), size = (.55f + 3.1f * d * d * d) * (1 - .10f * MathF.Abs(off + .5f)); all.Add((new(px, Ground.Height(px, pz) + .04f * size, pz), size, k % 4, Maker.Dice(k, 957) * 6.283f));
        }
        return [.. all];
    });

    private static readonly Mesh?[] Shapes = new Mesh?[4]; private static Batch[]? _all;
    private static Mesh Shape(int kind) => Shapes[kind] ??= Of(kind);
    private static Mesh Of(int kind)
    {
        // The number of a stone in its maker decides its form.
        var m = new Maker(); for (int i = 0; i < kind; i++) m.Stone(Looks.Field, default, Vector3.One, 0, 0, null, 4);
        return m.Stone(Rock, default, new(1.15f - .1f * kind, .72f + .09f * kind, .85f + .1f * (kind % 2)), kind * 2.1f, .95f, new Vector3(.95f, .95f, .93f) * (1 - .06f * kind), 22).Done()[^1];
    }

    public static void Draw(Canvas canvas)
    {
        if (Bay.Off(canvas.Eye.X, canvas.Eye.Z) > 160) return;
        _all ??= [.. Enumerable.Range(0, 4).Select(kind => new Batch(Shape(kind), [.. All.Value.Where(r => r.Kind == kind).Select(r => new Instance(Matrix4x4.CreateScale(r.Size) * Matrix4x4.CreateRotationY(r.Turn) * Matrix4x4.CreateTranslation(r.At), Vector4.One))]) { Id = "coast-rocks-" + kind, StaticTransforms = true })];
        foreach (var batch in _all) if (batch.Instances.Length > 0) canvas.Scene.Batches.Add(batch);
    }
}
