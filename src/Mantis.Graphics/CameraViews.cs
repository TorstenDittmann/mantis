using System.Numerics;
using System.Runtime.InteropServices;
using Mantis.Rendering;
using static Mantis.Gpu.Api;

namespace Mantis.Graphics;

public partial class GpuHost
{
    // Writes store linear values as sRGB bytes. Materials then decode them like any color image.
    private const GPUTextureFormat SrgbColor = GPUTextureFormat.R8G8B8A8UnormSRGB;

    /// <summary>One render texture: its sampled image plus world attachments at its own size.</summary>
    private sealed class ViewTarget(LocalLightBuffer main)
    {
        public nint Image, Color, Depth, MultisampleColor, MultisampleDepth;
        // Local light clusters for this camera. The shadow maps are the main camera's.
        public readonly LocalLightBuffer Lights = new(main);
        public readonly LightTexture LightData = new();
        public readonly float[] Cascades = new float[CascadeBuffer.Floats];
        public GPUTextureFormat Format;
        public int Samples;
        public bool Cleared;
        // Draw over what the attachments hold.
        public bool Load;
    }

    private readonly Dictionary<RenderTexture, ViewTarget> _views = [];
    private readonly HashSet<RenderTexture> _neededViews = [];
    private readonly List<RenderTexture> _staleViews = [];
    private nint _lensPipeline;
    private ViewTarget? _activeView;
    private CameraView? _activeCamera;
    private int _activeResidentView = MainView;

    /// <summary>Render textures resident on the GPU. Each one drawn by a view also holds world attachments.</summary>
    public int RenderTextures => _views.Count;

    private long ViewBytes
    {
        get
        {
            long total = 0;
            foreach (var (texture, target) in _views)
            {
                long pixels = (long)texture.Width * texture.Height;
                long color = target.Format == FloatColor ? 8 : 4;
                total += pixels * 4;
                if (target.Color != 0) total += pixels * (color + 4);
                if (target.MultisampleColor != 0) total += pixels * target.Samples * (color + 4);
            }
            return total;
        }
    }

    internal static bool Samples(SurfaceMaps maps, RenderTexture texture)
    {
        for (int i = 0; i < 5; i++)
            if (ReferenceEquals(maps[i]?.Image.Feed, texture)) return true;
        return false;
    }

    // Keep every render texture that a view draws or a material samples this frame.
    // Call after PrepareFrame, which settles the world format and sample count.
    private void PrepareViews(Scene scene)
    {
        _neededViews.Clear();
        foreach (var view in scene.Views)
        {
            _neededViews.Add(view.Target);
            view.Lens?.Screen?.AddViews(_neededViews);
        }
        scene.Lens?.Screen?.AddViews(_neededViews);
        foreach (ref readonly var batch in CollectionsMarshal.AsSpan(scene.Batches))
        {
            if (batch.Instances.Length == 0 || batch.Mesh.IndexCount == 0) continue;
            if (batch.Mesh.Ui?.Feed is { } shown) _neededViews.Add(shown);
            if (batch.Mesh.Maps is not { } maps) continue;
            for (int i = 0; i < 5; i++)
                if (maps[i]?.Image.Feed is { } feed) _neededViews.Add(feed);
        }
        foreach (var texture in _views.Keys)
            if (!_neededViews.Contains(texture)) _staleViews.Add(texture);
        foreach (var texture in _staleViews)
        {
            ReleaseView(_views[texture]);
            _views.Remove(texture);
        }
        _staleViews.Clear();

        foreach (var texture in _neededViews)
        {
            if (!_views.TryGetValue(texture, out var target))
            {
                target = new ViewTarget(_localLights)
                {
                    Image = Target(texture.Width, texture.Height, SrgbColor,
                        GPUTextureUsageFlags.ColorTarget | GPUTextureUsageFlags.Sampler)
                };
                _views.Add(texture, target);
            }
        }
        if (scene.Views.Count == 0) return;

        if (_lensPipeline == 0) _lensPipeline = CreatePipeline("post", 3, post: true, format: SrgbColor);
        foreach (var view in scene.Views)
        {
            var target = _views[view.Target];
            if (target.Color != 0 && target.Format == _worldFormat && target.Samples == LitSamples) continue;
            ReleaseWorld(target);
            int width = view.Target.Width, height = view.Target.Height;
            target.Format = _worldFormat;
            target.Samples = LitSamples;
            target.Color = Target(width, height, _worldFormat, SampledColor);
            target.Depth = Target(width, height, Depth, GPUTextureUsageFlags.DepthStencilTarget);
            if (LitSamples > 1)
            {
                var samples = LitSamples == 4 ? GPUSampleCount.SampleCount4 : GPUSampleCount.SampleCount2;
                target.MultisampleColor = Target(width, height, _worldFormat, GPUTextureUsageFlags.ColorTarget, samples);
                target.MultisampleDepth = Target(width, height, Depth, GPUTextureUsageFlags.DepthStencilTarget, samples);
            }
        }
    }

    // The clusters depend on the camera, so each view lists its own lights per tile and slice.
    private void UploadViewLights(nint commands, Scene scene)
    {
        foreach (var view in scene.Views)
        {
            var target = _views[view.Target];
            target.Lights.Update(scene, view.ViewProjection, view.Eye);
            var sun = scene.Lighting.GetValueOrDefault().EyeTime;
            _cascades.CopyForView(target.Cascades, new Vector3(sun.X, sun.Y, sun.Z), view.Eye, view.ViewProjection);
            int bytes = UploadLights(commands, target.Lights, target.LightData);
            _viewLightBytes.Add(bytes);
            LocalLightBytes += bytes;
        }
    }

    // A new texture has undefined contents. Show black until a view draws it.
    private void ClearNewViewImages(nint commands)
    {
        foreach (var target in _views.Values)
        {
            if (target.Cleared) continue;
            ReadOnlySpan<GPUColorTargetInfo> colors = [new()
            {
                Texture = target.Image, LoadOp = GPULoadOp.Clear, StoreOp = GPUStoreOp.Store,
                ClearColor = new FColor { A = 1 }
            }];
            EndGPURenderPass(Require(BeginGPURenderPass(commands, colors, 1, nint.Zero)));
            target.Cleared = true;
        }
    }

    private void DrawViews(nint commands, Scene scene, bool transparent)
    {
        float exposure = Exposure(scene);
        try
        {
            for (int slot = 0; slot < scene.Views.Count; slot++)
            {
                var view = scene.Views[slot];
                _activeResidentView = SecondaryView(slot);
                var target = _activeView = _views[view.Target];
                _activeCamera = view;
                Render(commands, scene, RenderPass.Color, transparent);
                if (transparent) Render(commands, scene, RenderPass.Transparent);
                var lens = (view.Lens ?? new()).Uniforms with { W = 1 };
                DrawPost(commands, target.Color, target.Image, _lensPipeline,
                    new(new(view.Tint ?? Vector3.One, exposure), lens), lens: view.Lens, view: true);
            }
        }
        finally
        {
            _activeView = null;
            _activeCamera = null;
            _activeResidentView = MainView;
        }
    }

    private void ReleaseWorld(ViewTarget target)
    {
        ReleaseTarget(target.Color);
        ReleaseTarget(target.Depth);
        ReleaseTarget(target.MultisampleColor);
        ReleaseTarget(target.MultisampleDepth);
        target.Color = target.Depth = target.MultisampleColor = target.MultisampleDepth = 0;
    }

    private void ReleaseView(ViewTarget target)
    {
        ReleaseWorld(target);
        ReleaseLightData(target.LightData);
        ReleaseTarget(target.Image);
        target.Image = 0;
    }

    private void ReleaseViews()
    {
        foreach (var target in _views.Values) ReleaseView(target);
        _views.Clear();
        if (_lensPipeline != 0) ReleasePipeline(_lensPipeline);
        _lensPipeline = 0;
    }
}
