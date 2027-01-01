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

    [Theory]
    [InlineData(.05f, 500)]
    [InlineData(.035f, 1000)]
    [InlineData(.01f, 2000)]
    public void TurningWithADistantHorizonKeepsTheSameShadowGrid(float near, float far)
    {
        var settings = new SunShadows { CacheMargin = 0 };
        var eye = new Vector3(431, 12, -687);
        var grid = new float[settings.Cascades];
        for (int i = 0; i < 240; i++)
        {
            float yaw = i * .005f;
            var pose = new CameraPose(eye, eye + new Vector3(MathF.Sin(yaw), -.1f, -MathF.Cos(yaw)), 1.2f, .3f);
            var camera = pose.ViewProjection(16f / 9, near, far);
            var forward = Vector3.Normalize(pose.Target - eye);
            Assert.InRange(Vector3.Distance(forward, SunCascades.Forward(camera)), 0, 1e-5f);
            var maps = Fit(camera, eye, settings);
            for (int j = 0; j < maps.Length; j++)
            {
                var map = maps[j];
                if (i == 0) grid[j] = map.Texel;
                Assert.Equal(grid[j], map.Texel);
                var center = eye + forward * ((map.Near + map.Far) / 2);
                Assert.InRange(Vector3.Distance(map.Center, center), 0, .001f);
            }
        }
    }

    [Fact]
    public void OrthographicSlicesKeepTheirWidthAndStopAtTheFarPlane()
    {
        var eye = new Vector3(3, 4, 5);
        var camera = Matrix4x4.CreateLookAt(eye, eye - Vector3.UnitZ, Vector3.UnitY)
            * Matrix4x4.CreateOrthographicOffCenter(-2, 4, -1, 3, .5f, 20);
        var settings = new SunShadows { StableTexels = false, CacheMargin = 0 };
        var maps = Fit(camera, eye, settings);
        Assert.Equal(20, maps[^1].Far, 4);
        foreach (var map in maps)
        {
            var center = eye + new Vector3(1, 1, -(map.Near + map.Far) / 2);
            Assert.InRange(Vector3.Distance(center, map.Center), 0, 1e-5f);
            Assert.Equal(new Vector3(3, 2, (map.Far - map.Near) / 2).Length(), map.Radius, 4);
        }
    }

    [Fact]
    public void TemporalJitterOnlyMovesTheCameraMatricesInTheCascadeBuffer()
    {
        var eye = new Vector3(0, 2, 5);
        var camera = Camera(eye, Vector3.Zero);
        var scene = new Scene
        {
            ViewProjection = camera, SunShadows = new SunShadows { CacheMargin = 0 },
            Lighting = new Lighting(Matrix4x4.Identity, new(eye, 0), new(Sunset, 1), default, default)
        };
        var buffer = new CascadeBuffer();
        buffer.Update(scene);
        var first = buffer.Data.ToArray();
        scene.ViewProjection = TemporalAntialiasing.Jittered(camera, new(.25f, -.5f), 320, 180);
        buffer.Update(scene, camera);
        Assert.Equal(first[..64], buffer.Data[..64]);
        Assert.Equal(first[96..], buffer.Data[96..]);
        Assert.Equal(ReversedDepth.Of(scene.ViewProjection), buffer.Matrix(5));
        Assert.NotEqual(ReversedDepth.Of(camera), buffer.Matrix(5));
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
            new SunShadows { ContactLength = -1 }, new SunShadows { SplitBlend = 2 }, new SunShadows { CasterReach = -1 },
            new SunShadows { CacheMargin = -.1f }, new SunShadows { CacheMargin = 1.5f }
        })
        {
            scene.SunShadows = bad;
            Assert.ThrowsAny<ArgumentException>(() => RenderGraph.ForScene(scene));
        }
    }

    [Fact]
    public void MapsHoldStillWithinTheirMarginAndKeepEverySliceInside()
    {
        var settings = new SunShadows();
        var eye = new Vector3(0, 4, 0);
        var look = new Vector3(0, -.4f, -1);
        var held = Fit(Camera(eye, eye + look), eye, settings);
        Assert.Equal(1.1f * Fit(Camera(eye, eye + look), eye, settings with { CacheMargin = 0 })[0].Radius,
            held[0].Radius, 1);
        var kept = new int[held.Length];
        var refits = new int[held.Length];
        for (int step = 1; step <= 200; step++)
        {
            // Walk forward two centimeters a frame and turn slowly.
            var moved = eye + new Vector3(0, 0, -.02f * step);
            float yaw = step * .002f;
            var camera = Camera(moved, moved + new Vector3(MathF.Sin(yaw), -.4f, -MathF.Cos(yaw)));
            var next = new ShadowCascade[SunShadows.MaxCascades];
            int count = SunCascades.Fit(camera, moved, Sunset, settings, next, held);
            var fresh = Fit(camera, moved, settings);
            for (int i = 0; i < count; i++)
            {
                if (next[i].ViewProjection == held[i].ViewProjection) kept[i]++;
                else
                {
                    refits[i]++;
                    // A refit is the map a fit without history gives.
                    Assert.Equal(fresh[i].ViewProjection, next[i].ViewProjection);
                }
                Assert.Equal(fresh[i].Far, next[i].Far);
                Assert.Equal(fresh[i].Radius, next[i].Radius);
                // The slice sphere, and casters up to CasterReach toward the sun, stay inside the map.
                float slice = MathF.Ceiling(SliceRadius(camera, moved, next[i]) * 16 + .5f) / 16;
                var center = Vector4.Transform(new Vector4(next[i].Center, 1), next[i].ViewProjection);
                Assert.InRange(MathF.Abs(center.X), 0, 1 - slice / next[i].Radius + 1e-5f);
                Assert.InRange(MathF.Abs(center.Y), 0, 1 - slice / next[i].Radius + 1e-5f);
                Assert.InRange(center.Z * next[i].DepthRange, settings.CasterReach + slice - 1e-3f, next[i].DepthRange - slice + 1e-3f);
            }
            held = next[..count];
        }
        // Every map moved at some point, and each held still for most frames.
        Assert.All(refits, r => Assert.True(r > 0));
        Assert.All(kept, k => Assert.True(k > 100, $"kept {string.Join(",", kept)}"));
    }

    // Frames in which each map is fitted again, for a first-person view with a near plane at the gun and a far horizon.
    private static int[] Refits(int frames, Func<int, (Vector3 Eye, Vector3 Look, float FieldOfView)> view)
    {
        var settings = new SunShadows();
        var refits = new int[settings.Cascades];
        ShadowCascade[]? held = null;
        for (int frame = 0; frame < frames; frame++)
        {
            var (eye, look, fieldOfView) = view(frame);
            var camera = new CameraPose(eye, eye + look, fieldOfView).ViewProjection(16f / 9, .035f, 1000);
            var next = new ShadowCascade[settings.Cascades];
            SunCascades.Fit(camera, eye, Sunset, settings, next, held);
            var fresh = Fit(camera, eye, settings);
            for (int i = 0; i < next.Length; i++)
            {
                if (held != null && next[i].ViewProjection != held[i].ViewProjection) refits[i]++;
                // The slice's corners from the pose itself, because a float inverse of this projection is off by decimeters.
                var forward = Vector3.Normalize(look);
                var right = Vector3.Normalize(Vector3.Cross(forward, Vector3.UnitY));
                var up = Vector3.Cross(right, forward) * MathF.Tan(fieldOfView / 2);
                float slice = 0;
                foreach (float depth in new[] { next[i].Near, next[i].Far })
                    slice = MathF.Max(slice, Vector3.Distance(eye + depth * (forward + up + right * up.Length() * 16 / 9), next[i].Center));
                var center = Vector4.Transform(new Vector4(next[i].Center, 1), next[i].ViewProjection);
                Assert.InRange(MathF.Max(MathF.Abs(center.X), MathF.Abs(center.Y)), 0, 1 - slice / next[i].Radius + 1e-4f);
                Assert.InRange(center.Z * next[i].DepthRange, settings.CasterReach + slice - 1e-2f, next[i].DepthRange - slice + 1e-2f);
                // A kept map is at most this much coarser than a fresh one.
                Assert.InRange(next[i].Texel / fresh[i].Texel, 0, 1 / .85f + 1e-4f);
            }
            held = next;
        }
        return refits;
    }

    [Fact]
    public void MapsHoldForAFirstPersonViewFarFromTheOrigin()
    {
        var start = new Vector3(431, 12, -687);
        // Look around on the spot, then walk at four meters a second.
        var turning = Refits(240, i => (start, new(MathF.Sin(i * .005f), -.1f, -MathF.Cos(i * .005f)), 1.2f));
        var walking = Refits(240, i => (start + new Vector3(i * .02f, 0, i * -.06f), new(.3f, -.1f, -1), 1.2f));
        // The first map is 40 cm around. It moves often, but not every frame.
        Assert.True(turning[3] <= 12 && turning[2] <= 24, $"turning refits {string.Join(", ", turning)}");
        Assert.True(walking[3] <= 6 && walking[2] <= 12, $"walking refits {string.Join(", ", walking)}");
    }

    [Fact]
    public void MapsHoldWhileTheViewZooms()
    {
        var eye = new Vector3(43, 2, -68);
        // Aim: from 70 to 50 degrees and back within half a second each way.
        var zooming = Refits(60, i => (eye, new(.3f, -.1f, -1), float.Lerp(1.22f, .87f, 1 - MathF.Abs(i - 30) / 30f)));
        Assert.All(zooming, count => Assert.InRange(count, 0, 8));
    }

    [Fact]
    public void AnotherSunOrNoMarginRefitsEveryMap()
    {
        var eye = new Vector3(0, 4, 0);
        var camera = Camera(eye, eye + new Vector3(0, -.4f, -1));
        var moved = Camera(eye + new Vector3(.01f, 0, 0), eye + new Vector3(.01f, -.4f, -1));
        var settings = new SunShadows();
        var held = Fit(camera, eye, settings);
        var next = new ShadowCascade[SunShadows.MaxCascades];
        SunCascades.Fit(moved, eye + new Vector3(.01f, 0, 0), Sunset, settings, next, held);
        Assert.Equal(held[3].ViewProjection, next[3].ViewProjection);
        var none = settings with { CacheMargin = 0 };
        SunCascades.Fit(moved, eye + new Vector3(.01f, 0, 0), Sunset, none, next, Fit(camera, eye, none));
        Assert.Equal(Fit(moved, eye + new Vector3(.01f, 0, 0), none)[3].ViewProjection, next[3].ViewProjection);

        // The scene drops its held maps when the sun turns.
        var scene = new Scene
        {
            ViewProjection = camera, SunShadows = settings,
            Lighting = new Lighting(Matrix4x4.Identity, new(eye, 0), new(Sunset, 1), default, default)
        };
        var first = scene.FitSunCascades(camera).ToArray();
        Assert.Equal(first[3].ViewProjection, scene.FitSunCascades(moved).ToArray()[3].ViewProjection);
        var noon = Vector3.Normalize(new Vector3(.2f, 1, .1f));
        scene.Lighting = scene.Lighting.Value with { SunExposure = new(noon, 1) };
        var turned = scene.FitSunCascades(moved).ToArray();
        Assert.Equal(Fit(moved, eye, settings, noon)[3].ViewProjection, turned[3].ViewProjection);
    }

    [Fact]
    public void AViewOfAnotherShapeRefitsLikeANewOneAndAZoomDoesNot()
    {
        Vector3 eye = new(300, 2, 400), ahead = eye + new Vector3(.3f, -.1f, 1);
        var scene = new Scene { SunShadows = new(), Lighting = new Lighting { EyeTime = new(eye, 0), SunExposure = new(Sunset, 1) } };
        Matrix4x4 View(int width, int height, float fieldOfView = 1) =>
            new CameraPose(eye, ahead, fieldOfView).ViewProjection(width / (float)height, .035f, 1000);
        var pane = scene.FitSunCascades(View(160, 91)).ToArray();
        // A player's pane grows from a quarter to the whole window, whose shape is almost the same.
        var whole = scene.FitSunCascades(View(321, 181)).ToArray();
        Assert.Equal(Fit(View(321, 181), eye, scene.SunShadows), whole);
        Assert.NotEqual(pane[3].ViewProjection, whole[3].ViewProjection);
        // The same shape at another size, turned and zoomed a little.
        ahead = eye + new Vector3(.32f, -.1f, 1);
        Assert.Equal(whole[3].ViewProjection, scene.FitSunCascades(View(642, 362, .99f)).ToArray()[3].ViewProjection);
    }

    [Fact]
    public void StaticShadowRequiresFixedInstancesVerticesAndNoSway()
    {
        var cube = new Mesh(Geometry.Cube.Vertices.ToArray(), Geometry.Cube.Indices);
        Assert.True(new Batch(cube, [new(Matrix4x4.Identity, Vector4.One)]).StaticShadow);
        Assert.False(new DynamicInstances(1).Bind(cube).StaticShadow);
        Assert.False(new Batch(new Mesh(cube.Vertices, cube.Indices) { Surface = Surface.Foliage },
            [new(Matrix4x4.Identity, Vector4.One)]).StaticShadow);
        // Physically based foliage does not sway in the vertex program.
        Assert.True(new Batch(new Mesh(cube.Vertices, cube.Indices)
        {
            Surface = Surface.Foliage, Material = new PbrMaterial(Vector4.One, 0, 1)
        }, [new(Matrix4x4.Identity, Vector4.One)]).StaticShadow);
        cube.MarkVerticesChanged();
        Assert.False(new Batch(cube, [new(Matrix4x4.Identity, Vector4.One)]).StaticShadow);
    }

    private static float SliceRadius(Matrix4x4 camera, Vector3 eye, ShadowCascade cascade)
    {
        Matrix4x4.Invert(camera, out var inverse);
        var forward = SunCascades.Forward(camera);
        float radius = 0;
        for (int corner = 0; corner < 8; corner++)
        {
            var ndc = new Vector3((corner & 1) == 0 ? -1 : 1, (corner & 2) == 0 ? -1 : 1, 0);
            var nearPoint = Unproject(inverse, ndc);
            var farPoint = Unproject(inverse, ndc with { Z = 1 });
            float nearDepth = Vector3.Dot(nearPoint - eye, forward), farDepth = Vector3.Dot(farPoint - eye, forward);
            float depth = (corner & 4) == 0 ? cascade.Near : cascade.Far;
            var p = Vector3.Lerp(nearPoint, farPoint, (depth - nearDepth) / (farDepth - nearDepth));
            radius = MathF.Max(radius, Vector3.Distance(p, cascade.Center));
        }
        return radius;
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
        Assert.Equal(ReversedDepth.Of(scene.ViewProjection), buffer.Matrix(5));
        Assert.Equal(3, buffer.Data[111]);
        Assert.Equal(.07f, buffer.Data[113]);
        Assert.Equal(.2f, buffer.Data[114]);

        // Without cascades only the camera matrices remain, for refraction.
        scene.SunShadows = null;
        buffer.Update(scene);
        Assert.Equal(0, buffer.Count);
        Assert.Equal(ReversedDepth.Of(scene.ViewProjection), buffer.Matrix(5));
        Assert.All(buffer.Data[..64].Concat(buffer.Data[96..]), value => Assert.Equal(0, value));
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
