using System.Numerics;
using Mantis.Core;
using Mantis.Rendering;

namespace MantisProject;

/// <summary>
/// Sunlight under a moving sea: bright threads that wander over the ground, swaying shafts, and the surface seen from below. It works on whatever has been
/// drawn, so nothing else has to know about it. Look at it with MAD_STAGE=show:shallows.
/// </summary>
internal static class Shallows
{
    private static readonly ShaderMaterial Look = Stock.Core.Surface("sky_shallows").CreateMaterial(new PbrMaterial(Vector4.One, 0, 1), new MaterialState { Blend = MaterialBlend.Premultiplied, DepthTest = false, Cull = MaterialCull.Front, Fog = false, Order = -4 });

    /// <summary>Call it once a frame, after a scene has been emptied. It reads no clock.</summary>
    /// <param name="surface">Height of the water in metres. Whoever is above it sees nothing of this.</param>
    /// <param name="ticks">What the waves follow, 60 to a second. Fractions make it smooth.</param>
    /// <param name="strong">How bright the light is.</param>
    /// <param name="carved">1 draws the threads like cut lines, for the inside of a relief. 0 is real water.</param>
    /// <param name="hides">The share of light that is lost on a metre of water.</param>
    public static void Draw(Scene scene, in Sight sight, float surface, float ticks, float strong = 1, float carved = 0, Vector3? colour = null, float hides = .03f)
    {
        if (sight.Eye.Y >= surface || strong <= 0) return;
        scene.Batches.Add(new(new Mesh(Geometry.Cube.Vertices, Geometry.Cube.Indices) { Shading = Look.With("sea", new Vector4(surface, ticks / 60 % 3600, strong, hides)).With("hue", new Vector4(colour ?? new(.55f, .92f, 1), carved)) }, [new(Matrix4x4.CreateScale(200) * Matrix4x4.CreateTranslation(sight.Eye), Vector4.One)]) { Passes = RenderPass.Transparent, Id = "shallows" });
    }
}
