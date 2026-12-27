using System.Numerics;
using Mantis.Rendering;
using Xunit;

namespace Mantis.Tests;

public sealed class TemporalTests
{
    private static readonly Mesh Cube = new(Geometry.Cube.Vertices, Geometry.Cube.Indices);

    private static Scene Lit() => new() { Lighting = new Lighting(), Temporal = new TemporalAntialiasing() };

    [Fact]
    public void JitterIsCenteredOnTheResetFrameAndCyclesThroughHaltonOffsets()
    {
        Assert.Equal(Vector2.Zero, TemporalAntialiasing.Jitter(0));
        Assert.Equal(.5f, TemporalAntialiasing.Halton(1, 2));
        Assert.Equal(1 / 3f, TemporalAntialiasing.Halton(1, 3), 6);
        Assert.Equal(.25f, TemporalAntialiasing.Halton(2, 2));
        Assert.Equal(new Vector2(0, 1 / 3f - .5f), TemporalAntialiasing.Jitter(1));
        var seen = new HashSet<Vector2>();
        for (int frame = 1; frame <= TemporalAntialiasing.JitterPhases; frame++)
        {
            var jitter = TemporalAntialiasing.Jitter(frame);
            Assert.InRange(jitter.X, -.5f, .5f);
            Assert.InRange(jitter.Y, -.5f, .5f);
            Assert.True(seen.Add(jitter));
            Assert.Equal(jitter, TemporalAntialiasing.Jitter(frame + TemporalAntialiasing.JitterPhases));
        }
        var mean = seen.Aggregate(Vector2.Zero, (a, b) => a + b) / seen.Count;
        Assert.True(mean.Length() < .1f, $"Jitter mean {mean}");
        Assert.Throws<ArgumentOutOfRangeException>(() => TemporalAntialiasing.Jitter(-1));
        Assert.Throws<ArgumentOutOfRangeException>(() => TemporalAntialiasing.Halton(1, 1));
    }

    [Fact]
    public void JitterMovesEveryDepthByTheSameNumberOfPixels()
    {
        var vp = Matrix4x4.CreateLookAt(new(0, 1, 5), Vector3.Zero, Vector3.UnitY)
            * Matrix4x4.CreatePerspectiveFieldOfView(1, 2, .1f, 100);
        var jittered = TemporalAntialiasing.Jittered(vp, new(.25f, -.5f), 200, 100);
        foreach (var point in new[] { Vector3.Zero, new Vector3(1, 2, -30), new Vector3(-3, 0, 3) })
        {
            var a = Vector4.Transform(new Vector4(point, 1), vp);
            var b = Vector4.Transform(new Vector4(point, 1), jittered);
            var pixels = (new Vector2(b.X, b.Y) / b.W - new Vector2(a.X, a.Y) / a.W) * new Vector2(100, 50);
            Assert.Equal(.25f, pixels.X, 3);
            Assert.Equal(-.5f, pixels.Y, 3);
            Assert.Equal(a.Z / a.W, b.Z / b.W, 5);
        }
    }

    [Fact]
    public void TheFarBackgroundFollowsTheCameraRotationAlone()
    {
        static Matrix4x4 Camera(Vector3 eye, float yaw, Matrix4x4 projection) => Matrix4x4.CreateLookAt(eye,
            eye + new Vector3(MathF.Sin(yaw), .1f, -MathF.Cos(yaw)), Vector3.UnitY) * projection;
        var perspective = Matrix4x4.CreatePerspectiveFieldOfView(1, 1.6f, .1f, 100);
        Vector3 from = new(3, 1, -2), to = new(3.5f, 1.2f, -2.5f);
        var current = Camera(to, .3f, perspective);
        var previous = Camera(from, .2f, perspective);
        var map = TemporalAntialiasing.FarReprojection(current, previous)!.Value;
        foreach (var direction in new[] { new Vector3(.3f, .1f, -1), new Vector3(0, -.2f, -1), new Vector3(.7f, .4f, -1) })
        {
            var a = Vector4.Transform(new Vector4(direction, 0), current);
            var b = Vector4.Transform(new Vector4(direction, 0), previous);
            var mapped = Vector4.Transform(new Vector4(a.X / a.W, a.Y / a.W, 1, 0), map);
            Assert.True(mapped.Z > 0);
            Assert.Equal(b.X / b.W, mapped.X / mapped.Z, 4);
            Assert.Equal(b.Y / b.W, mapped.Y / mapped.Z, 4);
        }
        Assert.Equal(Matrix4x4.Identity, TemporalAntialiasing.FarReprojection(current, current));
        var flat = Camera(to, .3f, Matrix4x4.CreateOrthographic(8, 5, .1f, 100));
        Assert.Null(TemporalAntialiasing.FarReprojection(flat, flat));
    }

    [Fact]
    public void ACameraMovesOnceMostOfThePictureDoes()
    {
        var lens = Matrix4x4.CreatePerspectiveFieldOfView(1, 16 / 9f, .1f, 500);
        Matrix4x4 Look(Vector3 eye, float turn) => Matrix4x4.CreateTranslation(-eye) * Matrix4x4.CreateRotationY(turn) * lens;
        bool Moves(Vector3 step, float turn, Vector3 at = default) =>
            TemporalAntialiasing.CameraMoves(Look(at + step, .4f + turn), Look(at, .4f), 1920, 1080);
        var town = new Vector3(800, 12, -650);
        foreach (var at in new[] { default, town })
        {
            Assert.False(Moves(default, 0, at));
            // A breath, a slow walk forward, a step to the side and a turn, each in one frame.
            Assert.False(Moves(new(.0005f, .0005f, 0), 0, at));
            Assert.True(Moves(new Vector3(MathF.Sin(-.4f), 0, -MathF.Cos(.4f)) * .06f, 0, at));
            Assert.True(Moves(new(.02f, 0, 0), 0, at));
            Assert.True(Moves(default, .001f, at));
        }
        // Another lens, a flat camera and a camera that turned around.
        var wide = Matrix4x4.CreatePerspectiveFieldOfView(1.05f, 16 / 9f, .1f, 500);
        Assert.True(TemporalAntialiasing.CameraMoves(wide, lens, 1920, 1080));
        var flat = Matrix4x4.CreateOrthographic(16, 9, .1f, 100);
        Assert.False(TemporalAntialiasing.CameraMoves(Matrix4x4.CreateTranslation(.001f, 0, 0) * flat, flat, 1920, 1080));
        Assert.True(TemporalAntialiasing.CameraMoves(Matrix4x4.CreateTranslation(.01f, 0, 0) * flat, flat, 1920, 1080));
        Assert.True(Moves(default, MathF.PI));
    }

    [Fact]
    public void HistoryResetsOnStartCutResizeFormatRequestFailureAndSettings()
    {
        var scene = Lit();
        scene.ViewProjection = Matrix4x4.CreateScale(2);
        var history = new TemporalHistory();
        string? Frame(int width = 64, int height = 32, int format = 0, bool submitted = true)
        {
            int resets = history.Resets;
            var vp = history.Begin(scene, width, height, format);
            Assert.Equal(history.Reset, vp == scene.ViewProjection);
            Assert.Equal(scene.ViewProjection, history.Current);
            history.End(submitted);
            return history.Resets == resets ? null : history.LastReason;
        }

        Assert.Equal("start", Frame());
        Assert.Equal(Vector2.Zero, history.Jitter);
        Assert.Equal(history.Current, history.Previous);
        Assert.Null(Frame());
        Assert.Equal(1, history.Frame);
        Assert.Equal(TemporalAntialiasing.Jitter(1), history.Jitter);
        Assert.Equal(TemporalAntialiasing.JitterNdc(history.Jitter, 64, 32), history.JitterNdc);
        var before = scene.ViewProjection;
        scene.ViewProjection = Matrix4x4.CreateScale(3);
        history.Begin(scene, 64, 32, 0);
        Assert.Equal(before, history.Previous);
        history.End(true);
        scene.CameraShot = 1;
        Assert.Equal("cut", Frame());
        Assert.Equal("resize", Frame(width: 65));
        Assert.Equal("format", Frame(width: 65, format: 1));
        history.Invalidate();
        Assert.Equal("request", Frame(width: 65, format: 1));
        Assert.Null(Frame(width: 65, format: 1, submitted: false));
        Assert.Equal("failure", Frame(width: 65, format: 1));
        history.Stop();
        Assert.Equal("settings", Frame(width: 65, format: 1));
        Assert.Equal(7, history.Resets);

        // Half the jitter for a multisampled world.
        Frame(width: 65, format: 1);
        history.Begin(scene, 65, 32, 1, .5f);
        Assert.Equal(TemporalAntialiasing.Jitter(history.Frame) * .5f, history.Jitter);
        Assert.Throws<InvalidOperationException>(() => history.Begin(scene, 65, 32, 1));
        history.End(true);
        Assert.Throws<ArgumentOutOfRangeException>(() => history.Begin(scene, 65, 32, 1, 1.5f));
    }

    [Fact]
    public void AStretchedHistorySurvivesANewRenderSizeButNotACut()
    {
        var scene = Lit();
        var history = new TemporalHistory();
        void Frame(int width)
        {
            history.Begin(scene, width, 32, 0, rescaled: true);
            history.End(true);
        }
        Frame(64);
        Assert.Equal("start", history.LastReason);
        Frame(48);
        Assert.Equal((1, 1), (history.Frame, history.Resets));
        Assert.Equal(TemporalAntialiasing.JitterNdc(history.Jitter, 48, 32), history.JitterNdc);
        scene.CameraShot++;
        Frame(64);
        Assert.Equal((0, "cut"), (history.Frame, history.LastReason));
    }

    [Fact]
    public void ReplacedInstanceArraysOfTheSameShapeBecomeThePreviousTransforms()
    {
        var scene = Lit();
        var first = new[] { new Instance(Matrix4x4.Identity, Vector4.One) };
        scene.Add(Cube, first);
        var history = new TemporalHistory();
        history.Begin(scene, 8, 8, 0);
        Assert.Equal(new Instance[]?[] { null }, history.ReplacedInstances);
        history.End(true);

        var second = new[] { new Instance(Matrix4x4.CreateTranslation(1, 0, 0), Vector4.One) };
        scene.Batches[0] = new(Cube, second);
        history.Begin(scene, 8, 8, 0);
        Assert.Same(first, history.ReplacedInstances[0]);
        history.End(true);

        // Updating the same array in place leaves the host to keep the old upload.
        history.Begin(scene, 8, 8, 0);
        Assert.Null(history.ReplacedInstances[0]);
        history.End(true);

        // Another count or another mesh is not the same object.
        scene.Batches[0] = new(Cube, [.. second, .. second]);
        history.Begin(scene, 8, 8, 0);
        Assert.Null(history.ReplacedInstances[0]);
        history.End(true);
        scene.Batches[0] = new(new Mesh(Geometry.Cube.Vertices.ToArray(), Geometry.Cube.Indices), [.. second, .. second]);
        history.Begin(scene, 8, 8, 0);
        Assert.Null(history.ReplacedInstances[0]);
        history.End(true);
    }

    [Fact]
    public void LockedProjectionKeepsReprojectionAndRespectsHostScale()
    {
        var scene = Lit();
        var history = new TemporalHistory();
        scene.Temporal = new TemporalAntialiasing { JitterScale = 0 };
        history.Begin(scene, 320, 180, 0);
        history.End(true);
        scene.ViewProjection = Matrix4x4.CreateTranslation(1, 0, 0);
        Assert.Equal(scene.ViewProjection, history.Begin(scene, 320, 180, 0));
        Assert.Equal(1, history.Frame);
        Assert.Equal(Vector2.Zero, history.Jitter);
        history.End(true);
        scene.Temporal = new TemporalAntialiasing { JitterScale = .4f };
        history.Begin(scene, 320, 180, 0, .5f);
        Assert.Equal(TemporalAntialiasing.Jitter(2) * .2f, history.Jitter);
        history.End(true);
        foreach (float scale in new[] { -1f, 1.01f, float.NaN })
        {
            scene.Temporal = new TemporalAntialiasing { JitterScale = scale };
            Assert.Throws<ArgumentOutOfRangeException>(() => RenderGraph.ForScene(scene));
            scene.Temporal = new TemporalAntialiasing { Upscale = true, Detail = scale };
            Assert.Throws<ArgumentOutOfRangeException>(() => RenderGraph.ForScene(scene));
        }
    }

    [Fact]
    public void RenderGraphAddsMotionBeforePostAndRequiresLighting()
    {
        var scene = Lit();
        scene.Add(Cube, Matrix4x4.Identity, Vector4.One);
        var plan = RenderGraph.ForScene(scene);
        Assert.Equal(new[] { FrameStage.Shadow, FrameStage.Opaque, FrameStage.Motion, FrameStage.PostProcess },
            plan.Stages.ToArray());
        Assert.Equal(FrameResource.OpaqueColor | FrameResource.MotionVectors, plan.Nodes[^1].Reads);
        Assert.Equal(0x4921L, plan.PackedStages);
        Assert.Same(plan, RenderGraph.ForScene(scene));

        scene.Temporal = null;
        Assert.False(RenderGraph.ForScene(scene).Has(FrameStage.Motion));

        scene.Temporal = new TemporalAntialiasing(1);
        Assert.Throws<ArgumentOutOfRangeException>(() => RenderGraph.ForScene(scene));
        scene.Temporal = new TemporalAntialiasing(TemporalAntialiasing.MaxFeedback);
        Assert.True(RenderGraph.ForScene(scene).Has(FrameStage.Motion));
        scene.Lighting = null;
        Assert.Throws<ArgumentException>(() => RenderGraph.ForScene(scene));
    }
}
