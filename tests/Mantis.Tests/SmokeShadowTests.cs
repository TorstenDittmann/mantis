using Xunit;
using System.Numerics;
using System.Runtime.InteropServices;
using Mantis.Rendering;

namespace Mantis.Tests;

public sealed class SmokeShadowTests
{
    private static Scene Smoky(params Puff[] puffs)
    {
        var scene = new Scene
        {
            ViewProjection = Matrix4x4.CreateLookAt(new(0, 2, 12), new(0, 2, 0), Vector3.UnitY) * Matrix4x4.CreatePerspectiveFieldOfView(1, 1, .1f, 100),
            Lighting = new Lighting(Matrix4x4.Identity, new(0, 2, 12, 3), new(0, 1, 0, 1), default, default),
            SmokeShadows = new SmokeShadows(),
        };
        if (puffs.Length == 0) return scene;
        var field = new PuffField(puffs.Length, new PuffStyle { Translucency = 0 });
        foreach (var puff in puffs) field.Add(puff);
        field.Draw(scene);
        return scene;
    }

    private static LocalLightBuffer Update(Scene scene)
    {
        RenderGraph.ForScene(scene);
        var buffer = new LocalLightBuffer();
        buffer.Update(scene);
        return buffer;
    }

    // smokePass in lit.frag.
    private static float Pass(Vector4 near, Vector4 far, float at)
    {
        at = Math.Clamp(at, 0, 8);
        int k = Math.Min((int)at, 7);
        float before = k == 0 ? 0 : k <= 4 ? near[k - 1] : far[k - 5], after = k < 4 ? near[k] : far[k - 4];
        return MathF.Exp(-float.Lerp(before, after, at - k));
    }

    // smokeSun in lit.frag, with the nearest texel.
    private static float SunAt(SmokeShadowBuffer smoke, Vector3 p)
    {
        if (!smoke.Sun) return 1;
        var rows = MemoryMarshal.Cast<float, Vector4>(smoke.Data);
        var q = new Vector4(p, 1);
        float at = Vector4.Dot(rows[2], q);
        int x = (int)MathF.Round(Vector4.Dot(rows[0], q)), y = (int)MathF.Round(Vector4.Dot(rows[1], q));
        if (at <= 0 || x < 0 || y < 0 || x >= SmokeShadowBuffer.Side || y >= SmokeShadowBuffer.Side) return 1;
        int texel = y * SmokeShadowBuffer.Columns + 2 * x;
        return Pass(smoke.Texels[texel], smoke.Texels[texel + 1], at);
    }

    // smokeLamp in lit.frag, with the nearest texel.
    private static float LampAt(SmokeShadowBuffer smoke, int map, Vector3 ray)
    {
        var (start, scale) = smoke.Span(map);
        var uv = (SmokeShadowBuffer.Octahedron(ray) * .5f + new Vector2(.5f)) * SmokeShadowBuffer.LampSide;
        int x = Math.Min((int)uv.X, SmokeShadowBuffer.LampSide - 1), y = Math.Min((int)uv.Y, SmokeShadowBuffer.LampSide - 1);
        int texel = (SmokeShadowBuffer.Side + SmokeShadowBuffer.LampSide * (map / SmokeShadowBuffer.LampsPerRow) + y) * SmokeShadowBuffer.Columns
            + 2 * (SmokeShadowBuffer.LampSide * (map % SmokeShadowBuffer.LampsPerRow) + x);
        return Pass(smoke.Texels[texel], smoke.Texels[texel + 1], (ray.Length() - start) * scale);
    }

    [Fact]
    public void SmokeDarkensWhatLiesBehindItAndNothingElse()
    {
        var smoke = Update(Smoky(new Puff(new(0, 4, 0), 2, new(.5f), .8f))).Smoke;
        Assert.Equal(1, smoke.Count);
        Assert.InRange(SunAt(smoke, new(0, 0, 0)), .18f, .27f);
        Assert.InRange(SunAt(smoke, new(0, 4, 0)), .4f, .55f);
        Assert.Equal(1, SunAt(smoke, new(0, 6, 0)));
        Assert.Equal(1, SunAt(smoke, new(1.4f, 0, 0)));
        Assert.Equal(1, SunAt(smoke, new(50, 0, 0)));
    }

    [Fact]
    public void ThickerSmokeAddsUp()
    {
        float one = SunAt(Update(Smoky(new Puff(new(0, 4, 0), 2, new(.5f), .5f))).Smoke, Vector3.Zero);
        float two = SunAt(Update(Smoky(new Puff(new(0, 4, 0), 2, new(.5f), .5f), new Puff(new(0, 8, 0), 2, new(.5f), .5f))).Smoke, Vector3.Zero);
        Assert.InRange(two, one * one - .02f, one * one + .02f);
    }

    [Fact]
    public void FlamesAndWornSmokeLetLightThrough()
    {
        float smoke = SunAt(Update(Smoky(new Puff(new(0, 4, 0), 2, new(.5f), .8f))).Smoke, Vector3.Zero);
        float worn = SunAt(Update(Smoky(new Puff(new(0, 4, 0), 2, new(.5f), .8f, Wear: .9f))).Smoke, Vector3.Zero);
        Assert.True(worn > smoke + .2f, $"{worn} against {smoke}");
        Assert.False(Update(Smoky(new Puff(new(0, 4, 0), 2, new(.5f), .8f, Heat: 1))).Smoke.Sun);
    }

    [Theory]
    [InlineData(0, 3, 0)]
    [InlineData(-2, 0, 1)]
    [InlineData(1, -1, -3)]
    [InlineData(0, 0, -2)]
    public void SmokeDarkensALampOnlyBehindItself(float x, float y, float z)
    {
        var lamp = new Vector3(0, 2, 0);
        var toward = new Vector3(x, y, z);
        var scene = Smoky(new Puff(lamp + toward, 1.5f, new(.5f), .8f));
        scene.LocalLights = [LocalLight.Point(new(3, 2, 0), new(1), .5f, true), LocalLight.Point(lamp, new(5), 12, true)];
        var buffer = Update(scene);
        var smoke = buffer.Smoke;
        Assert.Equal(1, smoke.Lamps);
        Assert.Equal(-1, smoke.MapOf(0));
        Assert.Equal(0, smoke.MapOf(1));
        Assert.InRange(LampAt(smoke, 0, toward * 2), .15f, .3f);
        Assert.Equal(1, LampAt(smoke, 0, toward * .3f));
        Assert.Equal(1, LampAt(smoke, 0, -toward));

        // The light's extra texels name the map. The other light has some too and names none.
        var texels = MemoryMarshal.Cast<float, Vector4>(buffer.Texels.AsSpan());
        int more = (int)buffer.Data[7] - 6;
        Assert.Equal(-1, texels[5].W);
        Assert.Equal((0f, 1f), (texels[more].W, texels[more + 3].W));
        Assert.Equal(smoke.Span(0), (texels[more + 4].W, texels[more + 5].W));
    }

    [Fact]
    public void ALampInsideItsSmokeShinesThroughTheRestOfIt()
    {
        var scene = Smoky(new Puff(new(0, 2, 0), 2, new(.5f), .8f));
        scene.LocalLights = [LocalLight.Point(new(0, 2, 0), new(5), 12, true)];
        // Half of the ball lies in each direction, so half of its depth.
        Assert.InRange(LampAt(Update(scene).Smoke, 0, new(3, 0, 1)), .42f, .53f);
    }

    [Fact]
    public void OnlyLampsWithAShadowAndSmokeInReachGetAMapAndTheRestKeepTheirTexels()
    {
        var scene = Smoky(new Puff(new(0, 4, 0), 2, new(.5f), .8f));
        scene.LocalLights = [LocalLight.Point(new(0, 2, 0), new(5), 12), LocalLight.Point(new(0, 2, 8), new(5), 2, true)];
        var buffer = Update(scene);
        Assert.Equal(0, buffer.Smoke.Lamps);
        Assert.Equal(0, MemoryMarshal.Cast<float, Vector4>(buffer.Texels.AsSpan())[1].W);
        scene.LocalLights = [.. Enumerable.Range(0, 12).Select(i => LocalLight.Spot(new(i * .3f - 2, 8, 0), new(5 + i), 12, -Vector3.UnitY, .3f, .8f, true))];
        Assert.InRange(Update(scene).Smoke.Lamps, 4, SmokeShadows.MaxLamps);
        scene.SmokeShadows = new() { Lamps = false };
        Assert.Equal(0, Update(scene).Smoke.Lamps);
    }

    [Fact]
    public void AnEmitterCastsWhereItsParticlesAre()
    {
        var effect = new ParticleEffect { Rate = 30, Capacity = 100, Look = ParticleLook.Puff, Lifetime = 2, Size = .6f, Speed = 1, Drag = .4f, Erosion = 0 };
        var emitter = new ParticleEmitter(effect, 3, new(0, 3, 0), 0);
        var scene = Smoky();
        emitter.Advance(3);
        emitter.Draw(scene);
        var smoke = Update(scene).Smoke;
        Assert.InRange(smoke.Count, emitter.Alive(3) - 3, emitter.Alive(3));
        foreach (var particle in emitter.Particles(3).Where(p => p.Opacity > .3f))
            Assert.True(SunAt(smoke, particle.Position with { Y = -5 }) < .95f);
    }

    [Fact]
    public void TheSameSceneGivesTheSameMapWhateverCameBefore()
    {
        var scene = Smoky(new Puff(new(0, 4, 0), 2, new(.5f), .8f), new Puff(new(2, 5, 1), 1, new(.5f), .4f));
        var fresh = Update(scene).Smoke;
        var used = new LocalLightBuffer();
        used.Update(Smoky(new Puff(new(9, 4, 0), 5, new(.5f), 1)));
        used.Update(scene);
        Assert.Equal(fresh.Data, used.Smoke.Data);
        Assert.True(fresh.Texels[..(SmokeShadowBuffer.Columns * SmokeShadowBuffer.Side)].SequenceEqual(used.Smoke.Texels[..(SmokeShadowBuffer.Columns * SmokeShadowBuffer.Side)]));
    }

    [Fact]
    public void DistantSmokeFadesAndNoSmokeCostsNothing()
    {
        var puff = new Puff(new(0, 2, -80), 4, new(.5f), .8f);
        var scene = Smoky(puff);
        Assert.False(Update(scene).Smoke.Sun);
        scene.SmokeShadows = new() { Distance = 100 };
        float faint = SunAt(Update(scene).Smoke, new(0, -5, -80));
        scene.SmokeShadows = new() { Distance = 400 };
        float full = SunAt(Update(scene).Smoke, new(0, -5, -80));
        Assert.True(faint > full + .2f && faint < 1, $"{faint}, {full}");
        scene.SmokeShadows = null;
        var none = Update(scene).Smoke;
        Assert.False(none.Active || none.Sun);
        Assert.Equal(0, none.Texels.Length);
    }

    [Theory]
    [InlineData(-1, 80)]
    [InlineData(5, 80)]
    [InlineData(float.NaN, 80)]
    [InlineData(1, 0)]
    public void InvalidSettingsAreRejected(float strength, float distance)
    {
        var scene = Smoky();
        scene.SmokeShadows = new() { Strength = strength, Distance = distance };
        Assert.Throws<ArgumentOutOfRangeException>(() => RenderGraph.ForScene(scene));
    }

    [Fact]
    public void SmokeShadowsNeedLightingAndCurrentSurfaces()
    {
        Assert.Throws<ArgumentException>(() => RenderGraph.ForScene(new Scene { SmokeShadows = new() }));
        var old = new SurfaceShader("old", [], [], "@fragment fn main() { drawThin drawScatter drawLayers skyLight }", "void surface(inout Surface s, SurfaceInput i) {}");
        var scene = Smoky();
        scene.Batches.Add(new(new Mesh(Geometry.Cube.Vertices, Geometry.Cube.Indices) { Shading = old.CreateMaterial(new PbrMaterial(Vector4.One, 0, 1)) },
            [new(Matrix4x4.Identity, Vector4.One)]));
        Assert.Contains("Scene.SmokeShadows", Assert.Throws<ArgumentException>(() => RenderGraph.ForScene(scene)).Message);
    }
}
