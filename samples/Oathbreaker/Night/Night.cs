using System.Numerics;
using Mantis.Core;
using Mantis.Rendering;

namespace MantisProject;

/// <summary>Moon, sky, fog, exposure and grade for the whole picture. A stand-in: a plain cold light.</summary>
internal sealed class Night
{
    /// <summary>The air at a moment of the night.</summary>
    public WindField Wind(World world, double seconds) => WindField.Steady(new(-2.2f, 1.2f), .8f, seconds);

    public void Light(Scene scene, World world, in Sight sight)
    {
        scene.HdrExposure = 1.2f;
        scene.ClearColor = new(.010f, .014f, .024f, 1);
        scene.SunLight = new(.55f, .68f, 1f);
        scene.Lighting = new(Lighting.DirectionalShadow(sight.Eye + sight.Forward * 14, Layout.ToMoon, 60), new(sight.Eye, sight.Seconds), new(Layout.ToMoon, 1), default, default);
    }
}
