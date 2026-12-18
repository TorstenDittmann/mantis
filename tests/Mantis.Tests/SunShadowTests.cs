using System.Numerics;
using Mantis.Rendering;
using Xunit;

namespace Mantis.Tests;

public sealed class SunShadowTests
{
    private static readonly Vector3 Sunset = Vector3.Normalize(new(-.8f, .2f, .3f));

    private static Matrix4x4 Camera(Vector3 eye, Vector3 target, float aspect = 16f / 9) =>
        new CameraPose(eye, target, MathF.PI / 3).ViewProjection(aspect, .5f, 120);

    private static ShadowCascade[] Fit(Matrix4x4 camera, Vector3 eye, SunShadows settings, Vector3? sun = null)
    {
        var cascades = new ShadowCascade[SunShadows.MaxCascades];
        int count = SunCascades.Fit(camera, eye, sun ?? Sunset, settings, cascades);
        return cascades[..count];
    }

    [Fact]
    public void SplitsCoverTheShadowDistanceAndEachSliceFitsItsMap()
    {
        var eye = new Vector3(2, 3, 10);
        var camera = Camera(eye, new(0, 0, -4));
        var settings = new SunShadows { Distance = 50 };
        var cascades = Fit(camera, eye, settings);
        Assert.Equal(4, cascades.Length);
        Assert.Equal(50, cascades[^1].Far, 3);
        for (int i = 1; i < cascades.Length; i++)
        {
            Assert.True(cascades[i].Far > cascades[i - 1].Far);
            // Each cascade starts inside its predecessor's transition band.
            Assert.True(cascades[i].Near < cascades[i - 1].Far);
            Assert.True(cascades[i].Texel > cascades[i - 1].Texel);
        }
        Matrix4x4.Invert(camera, out var inverse);
        var forward = SunCascades.Forward(camera);
        foreach (var cascade in cascades)
        {
            Assert.Equal(2 * cascade.Radius / settings.Resolution, cascade.Texel, 6);
            // Every corner of the slice projects inside the map and its depth range.
            for (int corner = 0; corner < 8; corner++)
            {
                var ndc = new Vector3((corner & 1) == 0 ? -1 : 1, (corner & 2) == 0 ? -1 : 1, 0);
                var nearPoint = Unproject(inverse, ndc);
                var farPoint = Unproject(inverse, ndc with { Z = 1 });
                float nearDepth = Vector3.Dot(nearPoint - eye, forward), farDepth = Vector3.Dot(farPoint - eye, forward);
                float depth = (corner & 4) == 0 ? cascade.Near : cascade.Far;
                var p = Vector3.Lerp(nearPoint, farPoint, (depth - nearDepth) / (farDepth - nearDepth));
                var clip = Vector4.Transform(new Vector4(p, 1), cascade.ViewProjection);
                Assert.InRange(clip.X, -1.0001f, 1.0001f);
                Assert.InRange(clip.Y, -1.0001f, 1.0001f);
                Assert.InRange(clip.Z, 0, 1);
            }
            // Casters up to CasterReach toward the sun from the slice remain in front of the near plane.
            var caster = cascade.Center + (Sunset * (cascade.Radius + settings.CasterReach * .99f));
            Assert.InRange(Vector4.Transform(new Vector4(caster, 1), cascade.ViewProjection).Z, 0, 1);
        }
    }

    [Fact]
    public void StableTexelsKeepMapSizeUnderRotationAndMoveInWholeTexels()
    {
        var settings = new SunShadows();
        var eye = new Vector3(0, 4, 0);
        var first = Fit(Camera(eye, eye + new Vector3(0, -.4f, -1)), eye, settings);
        for (int step = 1; step < 64; step++)
        {
            // Turn the camera and drift it by fractions of a texel.
            float yaw = step * .1f;
            var moved = eye + new Vector3(step * .0137f, 0, step * -.0091f);
            var look = new Vector3(MathF.Sin(yaw), -.4f, -MathF.Cos(yaw));
            var cascades = Fit(Camera(moved, moved + look), moved, settings);
            for (int i = 0; i < cascades.Length; i++)
            {
                Assert.Equal(first[i].Radius, cascades[i].Radius);
                Assert.Equal(first[i].Texel, cascades[i].Texel);
                // The world origin lands on the same subtexel position in every frame.
                var origin = Vector4.Transform(new Vector4(0, 0, 0, 1), cascades[i].ViewProjection);
                float texels = origin.X * settings.Resolution / 2;
                Assert.Equal(MathF.Round(texels), texels, 2);
            }
        }
    }

    [Fact]
    public void UnstableTexelsDriftWithTheCamera()
    {
        var settings = new SunShadows { StableTexels = false };
        var eye = new Vector3(0, 4, 0);
        var moved = eye + new Vector3(.0137f, 0, 0);
        var a = Fit(Camera(eye, eye + new Vector3(0, -.4f, -1)), eye, settings)[0];
        var b = Fit(Camera(moved, moved + new Vector3(0, -.4f, -1)), moved, settings)[0];
        float texels = Vector4.Transform(new Vector4(0, 0, 0, 1), b.ViewProjection).X * settings.Resolution / 2
            - Vector4.Transform(new Vector4(0, 0, 0, 1), a.ViewProjection).X * settings.Resolution / 2;
        Assert.True(MathF.Abs(texels - MathF.Round(texels)) > .05f, $"Drifted {texels} texels");
    }

    [Fact]
    public void SettingsAreValidatedAndContactAddsADepthPrepass()
    {
        var scene = new Scene { SunShadows = new SunShadows() };
        Assert.Throws<ArgumentException>(() => RenderGraph.ForScene(scene));
        scene.Lighting = new Lighting(Matrix4x4.Identity, new(0, 2, 5, 0), new(Sunset, 1), default, default);
        scene.ViewProjection = Camera(new(0, 2, 5), Vector3.Zero);
        scene.Add(Geometry.Cube, Matrix4x4.Identity, Vector4.One);
        var plan = RenderGraph.ForScene(scene);
        Assert.Equal(new[] { FrameStage.Shadow, FrameStage.Depth, FrameStage.Opaque }, plan.Stages.ToArray());
        Assert.True(plan.Nodes[2].Reads.HasFlag(FrameResource.SceneDepth));
        Assert.Equal(0x261, plan.PackedStages);

        scene.SunShadows = new SunShadows { ContactLength = 0 };
        plan = RenderGraph.ForScene(scene);
        Assert.Equal(new[] { FrameStage.Shadow, FrameStage.Opaque }, plan.Stages.ToArray());
        Assert.False(plan.Has(FrameStage.Depth));

        foreach (var bad in new[]
        {
            new SunShadows { Cascades = 0 }, new SunShadows { Cascades = 5 }, new SunShadows { Distance = 0 },
            new SunShadows { Resolution = 1000 }, new SunShadows { Resolution = 4096 },
            new SunShadows { Transition = .6f }, new SunShadows { Softness = float.NaN },
            new SunShadows { ContactLength = -1 }, new SunShadows { SplitBlend = 2 }, new SunShadows { CasterReach = -1 }
        })
        {
            scene.SunShadows = bad;
            Assert.ThrowsAny<ArgumentException>(() => RenderGraph.ForScene(scene));
        }
    }

    [Fact]
    public void CascadeBufferMatchesTheShaderLayout()
    {
        var eye = new Vector3(0, 2, 5);
        var scene = new Scene
        {
            ViewProjection = Camera(eye, Vector3.Zero),
            Lighting = new Lighting(Matrix4x4.Identity, new(eye, 0), new(Sunset, 1), default, default),
            SunShadows = new SunShadows { Cascades = 3, Softness = .07f, ContactLength = .2f }
        };
        var buffer = new CascadeBuffer();
        buffer.Update(scene);
        Assert.Equal(3, buffer.Count);
        Assert.True(buffer.Contact);
        Assert.Equal(116, buffer.Data.Length);
        for (int i = 0; i < 3; i++)
        {
            Assert.Equal(buffer.Cascades[i].ViewProjection, buffer.Matrix(i));
            Assert.Equal(buffer.Cascades[i].Far, buffer.Data[96 + i]);
            Assert.Equal(buffer.Cascades[i].Texel, buffer.Data[100 + i]);
        }
        Assert.Equal(scene.ViewProjection, buffer.Matrix(5));
        Assert.Equal(3, buffer.Data[111]);
        Assert.Equal(.07f, buffer.Data[113]);
        Assert.Equal(.2f, buffer.Data[114]);

        // Without cascades only the camera matrices remain, for refraction.
        scene.SunShadows = null;
        buffer.Update(scene);
        Assert.Equal(0, buffer.Count);
        Assert.Equal(scene.ViewProjection, buffer.Matrix(5));
        Assert.All(buffer.Data[..64].Concat(buffer.Data[96..]), value => Assert.Equal(0, value));
    }

    [Fact]
    public void LocalShadowBudgetKeepsTheNearestCastersFirst()
    {
        var eye = new Vector3(0, 6, 14);
        var scene = new Scene
        {
            Lighting = new Lighting(Matrix4x4.Identity, new(eye, 0), new(Vector3.UnitY, 1), default, default),
            LocalLights =
            [
                LocalLight.Point(new(3, 2, -10), new(1, 1, 1), 6, true),
                LocalLight.Point(new(-1, 2, 2), new(1, 1, 1), 6, true),
                LocalLight.Spot(new(0, 4, 0), new(1, 1, 1), 8, -Vector3.UnitY, .3f, .6f, true),
                LocalLight.Point(new(0, 2, 12), new(1, 1, 1), 2)
            ]
        };
        var buffer = new LocalLightBuffer();
        foreach (var (budget, faces, dropped, granted) in new[]
        {
            (24, 13, 0, new[] { 1f, 2, 3, 0 }), (7, 7, 1, new[] { 0f, 2, 3, 0 }),
            (6, 1, 2, new[] { 0f, 0, 3, 0 }), (0, 0, 3, new[] { 0f, 0, 0, 0 })
        })
        {
            scene.LocalShadowBudget = budget;
            RenderGraph.ForScene(scene);
            buffer.Update(scene);
            Assert.Equal(faces, buffer.ShadowFaces);
            Assert.Equal(dropped, buffer.ShadowsDropped);
            // Each light's settings hold its shadow slot plus one when granted and zero otherwise.
            // Slots follow the requests, so a dropped light never moves another light's row.
            Assert.Equal(granted, Enumerable.Range(0, 4).Select(i => buffer.Texels[16 * i + 13]).ToArray());
        }
        scene.LocalShadowBudget = -1;
        Assert.Throws<ArgumentOutOfRangeException>(() => RenderGraph.ForScene(scene));
    }

    [Fact]
    public void CascadesSelectCastersForStaticClusters()
    {
        var eye = new Vector3(0, 3, 10);
        var scene = new Scene
        {
            ViewProjection = Camera(eye, new(0, 0, 5)),
            // The single map covers only a small region far from the camera.
            Lighting = new Lighting(Lighting.DirectionalShadow(new(200, 0, 200), Sunset, 4), new(eye, 0),
                new(Sunset, 1), default, default)
        };
        Instance At(float z) => new(Matrix4x4.CreateTranslation(0, 1, z), Vector4.One);
        var world = new StaticGeometry([new Batch(Geometry.Cube, [At(5)]) { Passes = RenderPass.Shadow },
            new Batch(Geometry.Cube, [At(400)]) { Passes = RenderPass.Shadow }], clusterSize: 1);
        world.AppendVisible(scene);
        Assert.Empty(scene.Batches);
        scene.SunShadows = new SunShadows();
        world.AppendVisible(scene);
        Assert.Equal(5, Assert.Single(scene.Batches).Instances[0].Model.M43);
    }

    private static Vector3 Unproject(Matrix4x4 inverse, Vector3 ndc)
    {
        var p = Vector4.Transform(new Vector4(ndc, 1), inverse);
        return new Vector3(p.X, p.Y, p.Z) / p.W;
    }
}
