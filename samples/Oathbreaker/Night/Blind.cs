using System.Numerics;
using Mantis.Rendering;

namespace MantisProject;

/// <summary>
/// A wall that nobody sees, just outside the great hall's north wall, with holes behind its windows. The hall's mouldings stand so close to their own wall that a
/// shadow map cannot tell them from it, and the moon would glint on their backs. This wall stands far enough away to put them in the shade.
/// </summary>
internal static class Blind
{
    private const float Z = Layout.HallNorth - 1.5f, West = -Layout.HallHalf - 2, Low = -1, High = 30, Step = .125f;
    private static readonly Mesh Wall = Build();

    public static void Draw(Scene scene) => scene.Batches.Add(new(Wall, [new(Matrix4x4.Identity, Vector4.One)]) { Passes = RenderPass.Shadow });

    // Moon and sun come in from above, so the holes lie a little higher than the glass.
    private static (float Low, float High) Hole(float x)
    {
        const float round = Layout.RoseRadius + .5f; float side = MathF.Abs(MathF.Abs(x) - 11.5f);
        if (MathF.Abs(x) < round) { float half = MathF.Sqrt(round * round - x * x); return (Layout.RoseWindow.Y + .25f - half, Layout.RoseWindow.Y + .25f + half); }
        return side < 1.8f ? (6.7f, 17.9f) : (15, 15);
    }

    private static Mesh Build()
    {
        var vertices = new List<Vertex>(); var indices = new List<uint>(); int columns = (int)(-2 * West / Step);
        void Panel(float x0, float x1, float a0, float a1, float b0, float b1)
        {
            uint o = (uint)vertices.Count; foreach (var (x, y) in ((float, float)[])[(x0, a0), (x1, a1), (x1, b1), (x0, b0)]) vertices.Add(new(new(x, y, Z), Vector3.UnitZ, Vector4.One, default));
            indices.AddRange([o, o + 1, o + 2, o, o + 2, o + 3, o, o + 2, o + 1, o, o + 3, o + 2]);
        }
        for (int i = 0; i < columns; i++)
        {
            float x0 = West + i * Step, x1 = x0 + Step, middle = (x0 + x1) / 2; var (l0, h0) = Hole(x0); var (l1, h1) = Hole(x1); var (l, h) = Hole(middle);
            // Straight sides stay straight, and the circle follows its edge.
            if (MathF.Abs(l0 - l1) > 2) (l0, l1, h0, h1) = (l, l, h, h);
            Panel(x0, x1, Low, Low, l0, l1); Panel(x0, x1, h0, h1, High, High);
        }
        return new([.. vertices], [.. indices]);
    }
}
