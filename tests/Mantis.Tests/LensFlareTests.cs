using System.Numerics;
using Mantis.Rendering;
using Xunit;

namespace Mantis.Tests;

public sealed class LensFlareTests
{
    private static readonly Vector3 Eye = new(0, 0, 5);
    private static readonly LocalLight Bulb = LocalLight.Point(default, new(50), 10) with { Flare = 1 };
    private static readonly FlareElement Glow = new(FlareShape.Glow, .2f, Vector3.One);

    private static Scene View(LensFlares? flares, params LocalLight[] lights) => new()
    {
        ViewProjection = Matrix4x4.CreateLookAt(Eye, Vector3.Zero, Vector3.UnitY) * Matrix4x4.CreatePerspectiveFieldOfView(1, 1.5f, .1f, 100),
        Lighting = new Lighting(Matrix4x4.Identity, new(Eye, 0), new(0, .2f, -1, 2), default, default),
        HdrExposure = 0, LensFlares = flares, LocalLights = lights
    };

    private static FlareInstance[] Collect(Scene scene, out Vector4[] sources)
    {
        var instances = new FlareInstance[LensFlares.Limit * LensFlares.ElementLimit];
        var places = new Vector4[LensFlares.Limit];
        int count = scene.LensFlares!.Collect(scene, instances, places, out int lights);
        sources = places[..lights];
        return instances[..count];
    }

    private static float Brightness(LocalLight lamp) => Collect(View(new() { Elements = [Glow] }, lamp), out _) is [var one] ? one.ColorPlace.X : 0;

    [Fact]
    public void OnlyLightsThatAskForAFlareInFrontOfTheCameraGetOne()
    {
        var two = new LensFlares { Elements = [Glow, new(FlareShape.Streak, 1, Vector3.One, 2) { Thickness = .1f }] };
        var flares = Collect(View(two, Bulb with { Flare = 0 }, Bulb with { Position = new(0, 0, 9) }, Bulb), out var sources);
        Assert.Equal(2, flares.Length);
        Assert.Equal(new Vector4(0, 0, 0, .05f), Assert.Single(sources));
        // Intensity 50 at 5 units, twice for the exposure in Lighting.
        Assert.Equal(new Vector4(4, 4, 4, 0), flares[0].ColorPlace);
        Assert.Equal(new Vector4(1, .1f, (int)FlareShape.Streak, 6), flares[1].Shape);
        Assert.Equal(2, flares[1].ColorPlace.W);
        // The sun has one only when asked.
        Assert.Single(Collect(View(two with { Sun = 1, Elements = [Glow] }), out sources));
        Assert.True(sources[0].W < 0);
        Assert.Empty(Collect(View(two with { Strength = 0, Sun = 1 }, Bulb), out _));
    }

    [Fact]
    public void AFlareTakesTheLightThatTheLampSendsToTheEye()
    {
        float full = Brightness(Bulb);
        var spot = LocalLight.Spot(default, new(50), 10, Vector3.UnitZ, .2f, .4f) with { Flare = 1 };
        Assert.Equal(full, Brightness(spot));
        Assert.Equal(0, Brightness(spot with { Direction = Vector3.UnitX }));
        Assert.Equal(full / 4, Brightness(Bulb with { Position = new(0, 0, -5), Range = 30 }), .01f);
        var half = LampPattern.FromProfile(static (down, _) => down < 1 ? 1 : .25f);
        Assert.Equal(full, Brightness(Bulb with { Pattern = half, Direction = Vector3.UnitZ }), .01f);
        Assert.Equal(full / 4, Brightness(Bulb with { Pattern = half, Direction = -Vector3.UnitZ }), .01f);
        // Fog takes a part, as on everything else behind it.
        var scene = View(new() { Elements = [Glow] }, Bulb);
        scene.Atmosphere = new Atmosphere { Density = .1f, Falloff = 0 };
        Assert.Equal(full * MathF.Exp(-.5f), Collect(scene, out _)[0].ColorPlace.X, .01f);
    }

    [Fact]
    public void TheStrongestLightsStayWhenThereAreTooMany()
    {
        var lamps = Enumerable.Range(1, LensFlares.Limit + 8).Select(i => Bulb with { Position = new(0, 0, -.1f * i), Intensity = new(i) }).ToArray();
        var flares = Collect(View(new() { Elements = [Glow] }, lamps), out var sources);
        Assert.Equal(LensFlares.Limit, flares.Length);
        Assert.Equal(LensFlares.Limit, sources.Distinct().Count());
        Assert.DoesNotContain(sources, s => s.Z > -.85f);
    }

    [Fact]
    public void ALightFindsItselfInTheLastFrame()
    {
        Vector4[] last = [new(0, 0, 0, .1f), new(3, 0, 0, .1f), new(0, .2f, -1, -.01f)];
        Vector4[] now = [new(3.2f, 0, 0, .1f), new(0, .1f, -1, -.01f), new(50, 0, 0, .1f), new(.1f, 0, 0, .1f), new(0, 0, .1f, .1f)];
        var places = new int[now.Length];
        LensFlares.Match(now, last, Eye, places);
        Assert.Equal([1, 2, -1, 0, -1], places);
    }

    [Fact]
    public void FlaresNeedHdrAndDepthAndLeaveDebugViewsAlone()
    {
        var scene = View(new());
        Assert.True(RenderGraph.DepthCoversOpaque(scene));
        var plan = RenderGraph.ForScene(scene);
        Assert.True(plan.Produces(FrameResource.SceneDepth));
        Assert.NotSame(plan, RenderGraph.ForScene(View(null)));
        var saved = RenderDebug.Apply(scene, DebugView.Normals);
        Assert.Null(scene.LensFlares);
        saved.Restore(scene);
        Assert.NotNull(scene.LensFlares);
        scene.HdrExposure = null;
        Assert.Throws<ArgumentException>(() => RenderGraph.ForScene(scene));
        foreach (var wrong in new LensFlares[] { new() { Strength = -1 }, new() { SunRadius = 0 }, new() { Elements = [Glow with { Size = 0 }] }, new() { Elements = [Glow with { Rays = 1 }] },
            new() { Elements = [Glow with { Color = new(float.NaN) }] }, new() { Elements = [.. Enumerable.Repeat(Glow, LensFlares.ElementLimit + 1)] } })
            Assert.ThrowsAny<ArgumentException>(() => RenderGraph.ForScene(View(wrong)));
        Assert.Throws<ArgumentOutOfRangeException>(() => RenderGraph.ForScene(View(new(), Bulb with { Flare = -1 })));
        Assert.Throws<ArgumentOutOfRangeException>(() => RenderGraph.ForScene(View(new(), Bulb with { FlareRadius = 0 })));
    }
}
