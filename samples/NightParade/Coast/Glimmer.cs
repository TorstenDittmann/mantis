using System.Numerics;
using Mantis.Core;
using Mantis.Rendering;
using MantisProject.Homes;
using static System.MathF;

namespace MantisProject.Coast;

/// <summary>A lamp over dark water lies on it in pieces: short strokes, broad below the flame, thinner toward the eye and away from it.</summary>
internal static class Glimmer
{
    private const int Many = 46;
    private static readonly Mesh Stroke = Solid.Sphere(1, 6, 2).With(new PbrMaterial(new(0, 0, 0, 1), 0, 1, new(.85f, .34f, .07f)));
    /// <param name="flame">Where the light hangs.</param>
    /// <param name="level">How high the water stands.</param>
    /// <param name="bright">How strong the flame is, about one.</param>
    /// <param name="boat">The boat that the lamp hangs over, if there is one. Nothing lies on the water inside it.</param>
    public static void Draw(Canvas canvas, Vector3 flame, float level, float bright, string id, Matrix4x4? boat = null)
    {
        var way = canvas.Eye - flame; way.Y = 0; float far = way.Length(), high = Max(.2f, flame.Y - level); if (far is < .05f or > 90 || canvas.Eye.Y < level) return; way /= far; var side = new Vector3(-way.Z, 0, way.X);
        // The mirror image lies between the lamp and the eye, and every small wave pulls it longer.
        float over = Max(.3f, canvas.Eye.Y - level), mirror = far * high / (high + over), near = Min(far * .8f, mirror + 1.2f + .5f * high), back = 1.9f * high + .9f; var inside = boat is { } b && Matrix4x4.Invert(b, out var q) ? q : (Matrix4x4?)null; var all = new List<Instance>();
        for (int i = 0; i < Many; i++)
        {
            float own = SeededNoise.At(i, 7, 311), one = SeededNoise.At(i, 11, 311), t = (i + .8f * own) / Many, along = float.Lerp(-back, near, t), off = (along - Min(mirror, .5f)) / (along > Min(mirror, .5f) ? near : back + .5f);
            float beat = .55f + .45f * Sin(canvas.Time * (1.1f + 1.6f * one) + own * 40), full = Max(0, 1 - Abs(off)); if (full <= .02f || beat < .16f) continue;
            float wide = (.10f + .30f * one) * Sqrt(full) * beat * Sqrt(bright), sway = (one - .5f) * (.10f + .34f * (1 - full)) + .03f * Sin(canvas.Time * .9f + i);
            var p = (flame + way * along + side * sway) with { Y = level + .035f }; if (inside is { } hull && Vector3.Transform(p, hull) is var o && Abs(o.X) < 1.0f && Abs(o.Z) < 4.1f) continue;
            all.Add(new(Matrix4x4.CreateScale(wide, .004f, .016f + .026f * own * full) * Matrix4x4.CreateRotationY(Atan2(-side.Z, side.X) + .16f * (own - .5f)) * Matrix4x4.CreateTranslation(p), Vector4.One));
        }
        if (all.Count > 0) canvas.Scene.Batches.Add(new(Stroke, [.. all]) { Id = id, Passes = RenderPass.Color });
    }
}
