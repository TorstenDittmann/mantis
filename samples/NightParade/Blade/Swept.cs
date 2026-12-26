using System.Numerics;
using Mantis.Rendering;

namespace MantisProject.Blade;

/// <summary>
/// The brush stroke that a cut leaves in the air: the way of the point, one broad arc of pale paint with a rim of ink, thin where the stroke began. It dries from its beginning toward the steel within a quarter of a second.
/// It is painted from the same curve that cuts, so it always lies where the steel has been. Only the picture knows it.
/// </summary>
internal static class Swept
{
    private const int Many = 28, Wide = 5; private const float Trails = .80f, Gone = 9;
    private static readonly Vertex[] Points = new Vertex[(Many + 1) * (Wide + 1)]; private static Mesh? _mesh;
    private static Mesh Mesh => _mesh ??= new(Points, Woven()) { Shading = Kit.Air };
    private static uint[] Woven()
    {
        var f = new List<uint>(); for (uint i = 0; i < Many; i++) for (uint k = 0; k < Wide; k++) { uint a = i * (Wide + 1) + k, b = a + Wide + 1; f.AddRange([a, b, a + 1, a + 1, b, b + 1, a, a + 1, b, a + 1, b + 1, b]); }
        return [.. f];
    }

    /// <param name="move">What breath and steps add to the sword in this picture.</param>
    public static void Draw(Canvas canvas, Hunter h, Vector3 move, in Matrix4x4 eyes)
    {
        float now = h.Along(canvas.Blend); if (now <= .12f || h.Way == Way.Thrust) return; bool runs = h.Act == Act.Recover; float since = runs ? h.Ticks - 1 + canvas.Blend : 0; if (since > Gone) return;
        // The tail runs after the head, and when the steel rests the bristles leave the paper.
        float head = MathF.Min(1.18f, now), dry = since / Gone, tail = MathF.Max(.10f, head - Trails * (1 - dry * dry)), heavy = h.Heavy ? .56f : .38f; if (head - tail < .03f) return; float way = 0; Vector3 last = default;
        for (int i = 0; i <= Many; i++)
        {
            float t = i / (float)Many; var c = Strokes.Cut(h.Way, tail + (head - tail) * t); var hilt = c.Hilt + move; var tip = hilt + c.Point * Strokes.Long; if (i > 0) way += Vector3.Distance(tip, last); last = tip;
            // Full a little behind the head, like a brush that was set down there.
            float broad = heavy * MathF.Pow(MathF.Sin(MathF.PI * (.03f + .79f * t)), .85f);
            for (int k = 0; k <= Wide; k++) { float u = k / (float)Wide; var p = Vector3.Lerp(tip, hilt, broad * (1 - u)); Points[i * (Wide + 1) + k] = new(new(p.X, p.Y, -p.Z), Vector3.UnitZ, new(1 - dry, u, t, .5f), new(u * broad * Strokes.Long, way)); }
        }
        Mesh.MarkVerticesChanged(); canvas.Scene.Batches.Add(new(Mesh, [new(eyes, Vector4.Zero)]) { FirstPerson = true, Id = "swept", Passes = RenderPass.Color });
    }
}
