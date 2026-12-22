using System.Numerics;
using Mantis.Rendering;
using Xunit;

namespace Mantis.Tests;

[Collection(nameof(AllocationTests))]
public sealed class CameraViewTests
{
    private static readonly RenderTexture Feed = new(32, 16);

    private static Scene Lit() => new() { Lighting = new Lighting() };

    private static Batch Monitor(RenderTexture texture) => new(new Mesh(Geometry.Cube.Vertices, Geometry.Cube.Indices)
    {
        Material = new PbrMaterial(new(0, 0, 0, 1), 0, 1, Vector3.One),
        Maps = new SurfaceMaps(Emissive: new TextureMap(texture.Image)),
        Uv1 = new Vector2[Geometry.Cube.Vertices.Length]
    }, [new Instance(Matrix4x4.Identity, Vector4.One)]);

    [Fact]
    public void ViewsRunAfterShadowsAndBeforeTheWorldThatSamplesThem()
    {
        var scene = Lit();
        scene.Batches.Add(Monitor(Feed));
        var without = RenderGraph.ForScene(scene);
        Assert.False(without.Has(FrameStage.Views));

        scene.Views.Add(CameraView.Look(Feed, new CameraPose(new(0, 2, 5), Vector3.Zero, 1)));
        var plan = RenderGraph.ForScene(scene);
        Assert.Equal(new[] { FrameStage.Shadow, FrameStage.Views, FrameStage.Opaque }, plan.Stages.ToArray());
        Assert.Equal(0x271, plan.PackedStages);
        var views = plan.Nodes[1];
        Assert.Equal(FrameResource.ViewColor, views.Writes);
        Assert.True(views.Reads.HasFlag(FrameResource.ShadowDepth));
        Assert.True(plan.Nodes[2].Reads.HasFlag(FrameResource.ViewColor));
        // Moving or adding cameras reuses the cached plan.
        scene.Views.Add(new CameraView(new RenderTexture(8, 8), Matrix4x4.Identity, Vector3.Zero));
        Assert.Same(plan, RenderGraph.ForScene(scene));

        scene.Lens = new Lens(4);
        scene.Batches.Add(new Batch(Geometry.Cube, [new Instance(Matrix4x4.Identity, Vector4.One)])
            { Passes = RenderPass.Transparent });
        scene.Batches.Add(new Batch(Geometry.Cube, [new Instance(Matrix4x4.Identity, Vector4.One)])
            { Passes = RenderPass.Overlay });
        Assert.Equal(0x543271, RenderGraph.ForScene(scene).PackedStages);
    }

    [Fact]
    public void LookMatchesTheTargetAspectAndLightingUsesTheViewEye()
    {
        var pose = new CameraPose(new(3, 4, 5), Vector3.Zero, 1.1f);
        var view = CameraView.Look(Feed, pose, .1f, 50);
        Assert.Equal(pose.ViewProjection(2, .1f, 50), view.ViewProjection);
        Assert.Equal(pose.Eye, view.Eye);
        var lighting = new Lighting(Matrix4x4.Identity, new(9, 9, 9, 1.5f), new(0, 1, 0, 1), default, default);
        var moved = view.LightingFor(lighting);
        Assert.Equal(new Vector4(3, 4, 5, 1.5f), moved.EyeTime);
        Assert.Equal(lighting with { EyeTime = moved.EyeTime }, moved);
    }

    [Fact]
    public void RenderTexturesStartBlackAndStayOutOfTheSceneAtlas()
    {
        var texture = new RenderTexture(3, 2);
        Assert.Same(texture, texture.Image.Feed);
        Assert.Equal(new byte[] { 0, 0, 0, 255 }, texture.Image.Pixels[..4]);
        Assert.Equal(24, texture.Image.Pixels.Length);
        Assert.Null(Atlas.White.Feed);
        Assert.Throws<ArgumentOutOfRangeException>(() => new RenderTexture(0, 4));
        Assert.Throws<ArgumentOutOfRangeException>(() => new RenderTexture(4, RenderTexture.MaxSize + 1));
        var scene = Lit();
        scene.Texture = texture.Image;
        Assert.Throws<ArgumentException>(() => RenderGraph.ForScene(scene));
    }

    [Fact]
    public void InvalidViewsAndLensesAreRejected()
    {
        static void Reject(Action<Scene> change)
        {
            var scene = Lit();
            change(scene);
            Assert.ThrowsAny<ArgumentException>(() => RenderGraph.ForScene(scene));
        }

        var view = new CameraView(Feed, Matrix4x4.Identity, Vector3.Zero);
        Reject(s => { s.Lighting = null; s.Views.Add(view); });
        Reject(s => s.Views.Add(null!));
        Reject(s => s.Views.Add(view with { Target = null! }));
        Reject(s => s.Views.Add(view with { ViewProjection = new Matrix4x4 { M11 = float.NaN } }));
        Reject(s => s.Views.Add(view with { Eye = new(float.PositiveInfinity, 0, 0) }));
        Reject(s => s.Views.Add(view with { ClearColor = new(0, float.NaN, 0, 1) }));
        Reject(s => s.Views.Add(view with { Tint = new(1.5f, 0, 0) }));
        Reject(s => s.Views.Add(view with { Lens = new Lens(65) }));
        Reject(s => { s.Views.Add(view); s.Views.Add(view with { Eye = Vector3.One }); }); // same target twice
        Reject(s =>
        {
            for (int i = 0; i <= CameraView.Limit; i++) s.Views.Add(view with { Target = new RenderTexture(1, 1) });
        });
        Reject(s => s.Lens = new Lens(-1));
        Reject(s => s.Lens = new Lens(2, Scanlines: 1.1f));
        Reject(s => s.Lens = new Lens(2, Vignette: float.NaN));

        var scene = Lit();
        scene.Lens = default(Lens); // Zero and one both disable pixelation.
        Assert.True(RenderGraph.ForScene(scene).Has(FrameStage.PostProcess));
        Assert.Equal(new Vector4(1, 0, 0, 0), default(Lens).Uniforms);
        Assert.Equal(new Vector4(8, .5f, .25f, 0), new Lens(8, .5f, .25f).Uniforms);
    }

    [Fact]
    public void PlanningScenesWithViewsUsesNoManagedAllocations()
    {
        var scene = Lit();
        scene.Batches.Add(Monitor(Feed));
        scene.Lens = new Lens(2);
        for (int i = 0; i < CameraView.Limit; i++)
            scene.Views.Add(new CameraView(i == 0 ? Feed : new RenderTexture(4, 4), Matrix4x4.Identity, Vector3.Zero)
                { Lens = new Lens(4, .5f, .5f), Tint = Vector3.One });
        RenderGraph.ForScene(scene);
        long start = GC.GetAllocatedBytesForCurrentThread();
        for (int i = 0; i < 16; i++) RenderGraph.ForScene(scene);
        Assert.Equal(0, GC.GetAllocatedBytesForCurrentThread() - start);
    }
}
