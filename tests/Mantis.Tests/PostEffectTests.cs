using System.Numerics;
using Mantis.Rendering;
using Xunit;

namespace Mantis.Tests;

public sealed class PostEffectTests
{
    private static Scene Hdr() => new() { Lighting = new Lighting(), HdrExposure = 0 };

    [Fact]
    public void DebugCapturesSetTheEffectsAsideAndRestoreThem()
    {
        var scene = Hdr();
        scene.AutoExposure = new AutoExposure();
        scene.Grading = new ColorGrading(Temperature: .2f);
        scene.FlowXdog = new FlowXdog();
        scene.DepthOfField = new DepthOfField(4);
        scene.MotionBlur = new MotionBlur();
        var saved = RenderDebug.Apply(scene, DebugView.Motion);
        Assert.Null(scene.AutoExposure);
        Assert.Null(scene.Grading);
        Assert.Null(scene.FlowXdog);
        Assert.Null(scene.DepthOfField);
        Assert.Null(scene.MotionBlur);
        RenderGraph.ForScene(scene);
        saved.Restore(scene);
        Assert.Equal(new AutoExposure(), scene.AutoExposure);
        Assert.Equal(.2f, scene.Grading!.Value.Temperature);
        Assert.Equal(new FlowXdog(), scene.FlowXdog);
        Assert.Equal(4, scene.DepthOfField!.Value.FocusDistance);
        Assert.Equal(new MotionBlur(), scene.MotionBlur);
    }

    [Fact]
    public void EffectsRequireHdrAndValidateTheirSettings()
    {
        Assert.Throws<ArgumentException>(() => RenderGraph.ForScene(new Scene { Lighting = new Lighting(), AutoExposure = new AutoExposure() }));
        Assert.Throws<ArgumentException>(() => RenderGraph.ForScene(new Scene { Lighting = new Lighting(), Grading = new ColorGrading() }));
        Assert.Throws<ArgumentException>(() => RenderGraph.ForScene(new Scene { Lighting = new Lighting(), FlowXdog = new FlowXdog() }));
        Assert.Throws<ArgumentException>(() => RenderGraph.ForScene(new Scene { Lighting = new Lighting(), DepthOfField = new DepthOfField() }));
        Assert.Throws<ArgumentException>(() => RenderGraph.ForScene(new Scene { Lighting = new Lighting(), MotionBlur = new MotionBlur() }));
        foreach (var invalid in new Action<Scene>[]
        {
            s => s.AutoExposure = new AutoExposure(MinStops: 2, MaxStops: 1),
            s => s.AutoExposure = new AutoExposure(MaxStops: 13),
            s => s.AutoExposure = new AutoExposure(LightAdaptation: -1),
            s => s.Grading = new ColorGrading(Temperature: 1.5f),
            s => s.Grading = new ColorGrading(Saturation: float.NaN),
            s => s.Grading = new ColorGrading { Gamma = new(1, 0, 1) },
            s => s.Grading = new ColorGrading { Gain = new(5) },
            s => s.Grading = new ColorGrading { Lift = new(0, -2, 0) },
            s => s.Grading = new ColorGrading { DarkHue = 1.1f },
            s => s.DepthOfField = new DepthOfField(FocusDistance: 0),
            s => s.DepthOfField = new DepthOfField(FocusRange: -1),
            s => s.DepthOfField = new DepthOfField(Radius: .2f),
            s => s.MotionBlur = new MotionBlur(1.5f),
            s => s.FlowXdog = new FlowXdog(Sigma: 0),
            s => s.FlowXdog = new FlowXdog(Ratio: 4),
            s => s.FlowXdog = new FlowXdog(Sharpen: -1),
            s => s.FlowXdog = new FlowXdog(FlowSigma: 21),
            s => s.FlowXdog = new FlowXdog(Threshold: float.NaN),
            s => s.FlowXdog = new FlowXdog(Sharpness: 201),
            s => s.FlowXdog = new FlowXdog(Strength: 1.1f),
        })
        {
            var scene = Hdr();
            invalid(scene);
            Assert.Throws<ArgumentOutOfRangeException>(() => RenderGraph.ForScene(scene));
        }
    }

    [Fact]
    public void DepthOfFieldAddsTheDepthPrepassAndMotionBlurTheMotionStage()
    {
        var scene = Hdr();
        var plain = RenderGraph.ForScene(scene);
        Assert.False(plain.Has(FrameStage.Depth));
        Assert.False(plain.Has(FrameStage.Motion));
        scene.AutoExposure = new AutoExposure();
        scene.Grading = new ColorGrading(Contrast: 1.2f);
        Assert.Same(plain, RenderGraph.ForScene(scene));

        scene.DepthOfField = new DepthOfField();
        var focus = RenderGraph.ForScene(scene);
        // The focus blur samples the opaque pass's depth. No prepass is needed.
        Assert.False(focus.Has(FrameStage.Depth));
        var post = focus.Nodes.ToArray().Single(n => n.Stage == FrameStage.PostProcess);
        Assert.True((post.Reads & FrameResource.SceneDepth) != 0);
        var opaque = focus.Nodes.ToArray().Single(n => n.Stage == FrameStage.Opaque);
        Assert.True((opaque.Writes & FrameResource.SceneDepth) != 0);

        scene.DepthOfField = null;
        scene.MotionBlur = new MotionBlur();
        var blur = RenderGraph.ForScene(scene);
        Assert.True(blur.Has(FrameStage.Motion));
        Assert.False(blur.Has(FrameStage.Depth));
        post = blur.Nodes.ToArray().Single(n => n.Stage == FrameStage.PostProcess);
        Assert.True((post.Reads & FrameResource.MotionVectors) != 0);
        // Motion blur and anti-aliasing share the motion stage.
        scene.Temporal = new TemporalAntialiasing();
        Assert.Same(blur, RenderGraph.ForScene(scene));
    }

    [Fact]
    public void AutomaticExposureTargetsMiddleGrayAndAdaptsExponentially()
    {
        var auto = new AutoExposure(MinStops: -4, MaxStops: 6, LightAdaptation: 2, DarkAdaptation: .5f);
        Assert.Equal(0, auto.Target(MathF.Log2(.18f)), 5);
        Assert.Equal(3, auto.Target(MathF.Log2(.18f) - 3), 5);
        Assert.Equal(6, auto.Target(-20));
        Assert.Equal(-4, auto.Target(20));
        // Getting darker raises exposure at the dark rate, getting brighter lowers it at the light rate.
        Assert.Equal(4 * (1 - MathF.Exp(-.5f)), auto.Adapt(0, 4, 1), 5);
        Assert.Equal(-4 * (1 - MathF.Exp(-2f)), auto.Adapt(0, -4, 1), 5);
        Assert.Equal(1, auto.Adapt(1, 5, 0));
        // A long pause adapts by at most one second.
        Assert.Equal(auto.Adapt(0, 4, 1), auto.Adapt(0, 4, 30));
        Assert.Equal(4, new AutoExposure(DarkAdaptation: 100).Adapt(0, 4, 1), 3);
    }

    [Fact]
    public void ExposureHistoryStepsWithSceneTimeAndResetsOnCutsAndRequests()
    {
        var history = new ExposureHistory();
        var scene = Hdr();
        void At(float seconds, int shot = 0)
        {
            scene.Lighting = new Lighting(Matrix4x4.Identity, new(0, 0, 0, seconds), default, default, default);
            scene.CameraShot = shot;
            history.Begin(scene);
        }
        At(1);
        Assert.True(history.Reset);
        Assert.Equal(0, history.Step);
        At(1.25f);
        Assert.False(history.Reset);
        Assert.Equal(.25f, history.Step, 5);
        At(1.25f);
        Assert.Equal(0, history.Step);
        At(.5f);
        Assert.Equal(0, history.Step);
        At(9);
        Assert.Equal(AutoExposure.MaxStep, history.Step);
        At(9.1f, shot: 1);
        Assert.True(history.Reset);
        At(9.2f, shot: 1);
        Assert.False(history.Reset);
        history.Invalidate();
        At(9.3f, shot: 1);
        Assert.True(history.Reset);
        history.Stop();
        At(9.4f, shot: 1);
        Assert.True(history.Reset);
    }

    [Fact]
    public void WhiteBalanceIsNeutralAtZeroAndWarmsWithTemperature()
    {
        Assert.Equal(Vector3.One, new ColorGrading().Balance);
        var nearlyNeutral = new ColorGrading(Temperature: 1e-6f).Balance;
        Assert.Equal(1, nearlyNeutral.X, 4);
        Assert.Equal(1, nearlyNeutral.Z, 4);
        var warm = new ColorGrading(Temperature: .5f).Balance;
        var cool = new ColorGrading(Temperature: -.5f).Balance;
        Assert.True(warm.X > 1 && warm.Z < 1, $"{warm}");
        Assert.True(cool.X < 1 && cool.Z > 1, $"{cool}");
        Assert.Equal(1, Vector3.Dot(warm, ColorGrading.Luma), 4);
        var magenta = new ColorGrading(Tint: .5f).Balance;
        Assert.True(magenta.Y < 1 && magenta.X > 1, $"{magenta}");

        Span<float> data = stackalloc float[PostEffectData.GradeFloats];
        PostEffectData.FillGrade(data, null);
        Assert.Equal(0, data[11]);
        PostEffectData.FillGrade(data, new ColorGrading(Contrast: 1.3f, Saturation: .2f) { Lift = new(.1f, 0, 0) });
        Assert.Equal([1, 1, 1, 1.3f, .1f, 0, 0, .2f, 1, 1, 1, 1, 1, 1, 1, 0], data.ToArray());
    }

    [Fact]
    public void FocusBlurGrowsAwayFromTheFocusBandAndTapsFillTheDisk()
    {
        var focus = new DepthOfField(FocusDistance: 10, FocusRange: 1, Radius: .02f);
        Assert.Equal(14.4f, focus.RadiusPixels(720), 4);
        Assert.Equal(DepthOfField.MaxPixels, focus.RadiusPixels(4320));
        Assert.Equal(0, focus.Blur(10, 720));
        Assert.Equal(0, focus.Blur(10.9f, 720));
        Assert.Equal(14.4f * 4 / 15, focus.Blur(15, 720), 4);
        Assert.Equal(14.4f, focus.Blur(2, 720), 4);
        Assert.Equal(14.4f, focus.Blur(float.PositiveInfinity, 720));
        Assert.True(focus.Blur(100, 720) > focus.Blur(20, 720));

        var taps = new Vector4[DepthOfField.Taps];
        DepthOfField.FillTaps(taps, 12);
        Assert.All(taps, t => Assert.True(t.Z <= 12 && MathF.Abs(MathF.Sqrt(t.X * t.X + t.Y * t.Y) - t.Z) <= .71f, $"{t}"));
        Assert.Equal(12 * MathF.Sqrt((DepthOfField.Taps - .5f) / DepthOfField.Taps), taps[^1].Z, 4);
        // Every quadrant gets taps, so the disk is not lopsided.
        Assert.All(new[] { (1, 1), (1, -1), (-1, 1), (-1, -1) }, q =>
            Assert.True(taps.Count(t => Math.Sign(t.X) == q.Item1 && Math.Sign(t.Y) == q.Item2) >= 8));
        Assert.Throws<ArgumentException>(() => DepthOfField.FillTaps(new Vector4[4], 1));
    }

    [Fact]
    public void DiskTapsKeepTheOriginalRoundingAcrossChangingRadii()
    {
        Span<Vector4> taps = stackalloc Vector4[DepthOfField.Taps];
        foreach (float radius in new[] { 0, .5f, 1.25f, 7.2f, 10.79f, 32 })
        {
            DepthOfField.FillTaps(taps, radius);
            for (int i = 0; i < taps.Length; i++)
            {
                double r = radius * Math.Sqrt((i + .5) / taps.Length), a = i * 2.399963229728653;
                var expected = new Vector4((float)Math.Floor(Math.Cos(a) * r + .5), (float)Math.Floor(Math.Sin(a) * r + .5), (float)r, 0);
                Assert.Equal(expected, taps[i]);
            }
        }
    }

    [Fact]
    public void DepthRowRecoversViewDepth()
    {
        var vp = Matrix4x4.CreateLookAt(new(1, 2, 3), new(0, 0, -10), Vector3.UnitY)
            * Matrix4x4.CreatePerspectiveFieldOfView(1, 1.6f, .1f, 200);
        var row = PostEffectData.DepthRow(vp);
        foreach (var point in new[] { new Vector3(0, 0, -10), new Vector3(4, -1, -40), new Vector3(-2, 3, 0) })
        {
            var clip = Vector4.Transform(new Vector4(point, 1), vp);
            var ndc = new Vector4(clip.X / clip.W, clip.Y / clip.W, clip.Z / clip.W, 1);
            // The host stores 1 at the near plane and 0 at the far one.
            Assert.Equal(clip.W, 1 / Vector4.Dot(row, ndc with { Z = 1 - ndc.Z }), clip.W * 1e-3f);
        }
    }

    [Fact]
    public void MotionBlurAloneStepsTheHistoryWithoutJitter()
    {
        var scene = Hdr();
        scene.MotionBlur = new MotionBlur();
        scene.ViewProjection = Matrix4x4.CreateScale(2);
        var history = new TemporalHistory();
        for (int i = 0; i < 3; i++)
        {
            Assert.Equal(scene.ViewProjection, history.Begin(scene, 64, 32, 1, 0));
            Assert.Equal(Vector2.Zero, history.Jitter);
            history.End(true);
        }
        Assert.Equal(2, history.Frame);
        Assert.Throws<ArgumentOutOfRangeException>(() => history.Begin(scene, 64, 32, 1, -.5f));
    }
}
