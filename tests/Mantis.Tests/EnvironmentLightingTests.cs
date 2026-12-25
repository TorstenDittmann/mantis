using System.Numerics;
using Mantis.Rendering;
using Xunit;

namespace Mantis.Tests;

public sealed class EnvironmentLightingTests
{
    private static readonly EnvironmentMap Map = EnvironmentMap.Bake(1, 1, [new Vector3(4, 2, .5f)], 4, 16);
    private static readonly Lighting Sun = new(Matrix4x4.Identity, default, default, default, default);

    [Fact]
    public void InvalidEnvironmentCannotReachTheRenderer()
    {
        var scene = new Scene { Environment = new(Map) };
        Assert.Throws<ArgumentException>(() => RenderGraph.ForScene(scene));
        scene.Lighting = Sun;
        scene.Environment = default(EnvironmentLighting);
        Assert.Throws<ArgumentNullException>(() => RenderGraph.ForScene(scene));
        scene.Environment = new(Map, float.PositiveInfinity);
        Assert.Throws<ArgumentException>(() => RenderGraph.ForScene(scene));
        foreach (float value in new[] { -1, float.NaN, float.PositiveInfinity })
        {
            scene.Environment = new(Map, Intensity: value);
            Assert.Throws<ArgumentException>(() => RenderGraph.ForScene(scene));
            scene.Environment = new(Map) { Reflections = value };
            Assert.Throws<ArgumentException>(() => RenderGraph.ForScene(scene));
        }
    }

    [Fact]
    public void RotationAndIntensityAreIndependentOfLocalSourcesAndTargets()
    {
        var scene = new Scene { Lighting = Sun, HdrExposure = 0 };
        var plan = RenderGraph.ForScene(scene);
        var buffer = new LocalLightBuffer();
        buffer.Update(scene);
        Assert.Equal(-1f, buffer.Data[1]);
        scene.Environment = new(Map, MathF.PI / 2, 0);
        buffer.Update(scene);
        Assert.Equal(0f, buffer.Data[0]);
        Assert.Equal(0f, buffer.Data[1]);
        Assert.Equal(0f, buffer.Data[2], 5);
        Assert.Equal(1f, buffer.Data[3], 5);
        scene.LocalLights = [LocalLight.Point(Vector3.Zero, Vector3.One, 2, true)];
        scene.Environment = new(Map, 0, 2);
        buffer.Update(scene);
        Assert.Equal(new[] { 1f, 2f, 1f, 0f }, buffer.Data[..4]);
        Assert.Equal(6, buffer.ShadowFaces);
        Assert.Same(plan, RenderGraph.ForScene(scene));
        scene.Environment = null;
        buffer.Update(scene);
        Assert.Equal(-1f, buffer.Data[1]);
        Assert.Equal(6, buffer.ShadowFaces);
    }
}
