using System.Numerics;
using System.Runtime.CompilerServices;
using Mantis.Rendering;

namespace MantisProject;

/// <summary>
/// The sun draws four maps of shadows, each for a stretch of the way in front of the eyes. A thing casts only into those that its shadow can reach,
/// so that a sword in the hand is not drawn into the map of the far hills. A batch that already names its maps keeps its choice, and so does what stands for ever, whose shadows are kept anyway.
/// </summary>
internal static class Shades
{
    private const int Most = 256;
    private static readonly ConditionalWeakTable<Mesh, StrongBox<float>> Wide = [];

    public static void Choose(Scene scene, Vector3 eye)
    {
        if (scene.SunShadows is not { } maps || scene.Lighting is not { } light) return;
        Span<ShadowCascade> all = stackalloc ShadowCascade[SunShadows.MaxCascades]; var sun = Vector3.Normalize(light.SunExposure.AsVector3());
        int count = SunCascades.Fit(scene.ViewProjection, eye, sun, maps, all); float flat = MathF.Sqrt(sun.X * sun.X + sun.Z * sun.Z) / MathF.Max(sun.Y, .05f);
        for (int i = 0; i < scene.Batches.Count; i++)
        {
            var b = scene.Batches[i]; if ((b.Passes & RenderPass.Shadow) == 0 || b.ShadowCascades != Batch.AllCascades || b.Bounds != null || b.StaticTransforms || b.Instances.Length is 0 or > Most) continue;
            if (b.FirstPerson) { scene.Batches[i] = b with { ShadowCascades = 1 }; continue; }
            float size = Wide.GetValue(b.Mesh, Measure).Value, last = 0; if (size > 6) continue;
            foreach (ref readonly var at in b.Instances.AsSpan())
            {
                var m = at.Model; float grown = MathF.Sqrt(MathF.Max(m.M11 * m.M11 + m.M12 * m.M12 + m.M13 * m.M13, MathF.Max(m.M21 * m.M21 + m.M22 * m.M22 + m.M23 * m.M23, m.M31 * m.M31 + m.M32 * m.M32 + m.M33 * m.M33))), r = size * grown;
                // It may stand a little above the ground, and a moving body reaches further than one at rest.
                last = MathF.Max(last, Vector3.Distance(m.Translation, eye) + 1.4f * r + (2.8f * r + 1) * flat);
            }
            int reach = 1; while (reach < count && all[reach].Near < last) reach++;
            if (reach < count) scene.Batches[i] = b with { ShadowCascades = (1 << reach) - 1 };
        }
    }

    private static StrongBox<float> Measure(Mesh mesh) { float far = 0; foreach (ref readonly var v in mesh.Vertices.AsSpan()) far = MathF.Max(far, v.Position.LengthSquared()); return new(MathF.Sqrt(far)); }
}
