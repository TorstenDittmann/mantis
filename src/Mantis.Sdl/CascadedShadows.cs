using System.Numerics;
using System.Runtime.InteropServices;
using Mantis.Rendering;
using static Mantis.Gpu.Api;

namespace Mantis.Sdl;

public sealed partial class SdlHost
{
    private readonly CascadeBuffer _cascades = new();
    private readonly StageStats[] _cascadeStats = new StageStats[SunShadows.MaxCascades];
    // Local lights followed by the cascades, the clouds and the weather, pushed as one fragment uniform block.
    // Reflection data follows them, see ReflectionBuffer.
    private readonly float[] _fragmentData = new float[LocalLightBuffer.Floats + CascadeBuffer.Floats + 8
        + WeatherBuffer.Floats + ReflectionBuffer.Floats];
    private nint _sceneDepth;
    private int _shadowWidth, _shadowHeight;

    /// <summary>Active sun cascades in the last draw. Zero means the single fitted map.</summary>
    public int ShadowCascades => _cascades.Count;
    /// <summary>Submissions to one cascade in the last draw. Cascades beyond ShadowCascades report zero.</summary>
    public StageStats CascadeStats(int cascade) => cascade is >= 0 and < SunShadows.MaxCascades
        ? _cascadeStats[cascade] : throw new ArgumentOutOfRangeException(nameof(cascade));
    /// <summary>Shadowed local lights that exceeded Scene.LocalShadowBudget in the last draw.</summary>
    public int LocalShadowsDropped => _localLights.ShadowsDropped;
    /// <summary>Edge lengths of the sun depth target: one tile per cascade, or the square single map.</summary>
    public (int Width, int Height) SunShadowSize => (_shadowWidth, _shadowHeight);

    private (int Width, int Height) WantedSunMap => _cascades.Count > 0
        ? (_cascades.Resolution * _cascades.Count, _cascades.Resolution) : (ShadowSize, ShadowSize);

    private void AllocateSunMap()
    {
        (_shadowWidth, _shadowHeight) = WantedSunMap;
        _shadowMap = Target(_shadowWidth, _shadowHeight, Depth,
            GPUTextureUsageFlags.DepthStencilTarget | GPUTextureUsageFlags.Sampler);
    }

    // A changed cascade count or resolution replaces the atlas, so a removed cascade frees its tile.
    private void PrepareSunMap(RenderPlan plan)
    {
        if (_shadowMap != 0 && WantedSunMap != (_shadowWidth, _shadowHeight))
        {
            ReleaseTarget(_shadowMap);
            _shadowMap = 0;
            AllocateSunMap();
        }
        if (!plan.Has(FrameStage.Depth) || _sceneDepth != 0 && (_sceneWidth, _sceneHeight) != (Width, Height))
        {
            ReleaseTarget(_sceneDepth);
            _sceneDepth = 0;
        }
        if (plan.Has(FrameStage.Depth) && _sceneDepth == 0)
        {
            _sceneDepth = Target(Width, Height, Depth, GPUTextureUsageFlags.DepthStencilTarget | GPUTextureUsageFlags.Sampler);
            (_sceneWidth, _sceneHeight) = (Width, Height);
        }
    }
    private int _sceneWidth, _sceneHeight;

    // A camera view brings its own light clusters and shifted cascade splits.
    // Only the main camera reads occlusion and traces reflections. Glass traces but is not occluded.
    private ReadOnlySpan<byte> FragmentUniforms(ViewTarget? view = null, RenderPass pass = RenderPass.None)
    {
        (view?.Lights ?? _localLights).Data.CopyTo(_fragmentData, 0);
        (view?.Cascades ?? _cascades.Data).CopyTo(_fragmentData, LocalLightBuffer.Floats);
        _atmosphere.Clouds.CopyTo(_fragmentData.AsSpan(LocalLightBuffer.Floats + CascadeBuffer.Floats));
        _weather.Data.CopyTo(_fragmentData, LocalLightBuffer.Floats + CascadeBuffer.Floats + 8);
        bool main = view == null && _reflectionHistory != 0;
        _reflections.SetPass(view == null && _occlusion != 0 && pass == RenderPass.Color,
            main && pass is RenderPass.Color or RenderPass.Transparent);
        _reflections.Data.CopyTo(_fragmentData, LocalLightBuffer.Floats + CascadeBuffer.Floats + 8 + WeatherBuffer.Floats);
        return MemoryMarshal.AsBytes(_fragmentData.AsSpan());
    }

    private GPUTextureSamplerBinding SceneDepthBinding =>
        new() { Texture = _sceneDepth == 0 ? _shadowMap : _sceneDepth, Sampler = _sampler };

    private void DrawCascades(nint commands, Scene scene)
    {
        var depth = new GPUDepthStencilTargetInfo
        {
            Texture = _shadowMap, ClearDepth = 1, LoadOp = GPULoadOp.Clear, StoreOp = GPUStoreOp.Store,
            StencilLoadOp = GPULoadOp.DontCare, StencilStoreOp = GPUStoreOp.DontCare
        };
        var pass = Require(BeginGPURenderPass(commands, nint.Zero, 0, depth));
        try
        {
            int size = _cascades.Resolution;
            for (int i = 0; i < _cascades.Count; i++)
            {
                int calls = DrawCalls;
                long triangles = Triangles;
                BindGPUGraphicsPipeline(pass, _shadowPipeline);
                SetGPUViewport(pass, new GPUViewport { X = i * size, Y = 0, W = size, H = size, MinDepth = 0, MaxDepth = 1 });
                DrawBatches(commands, pass, scene, RenderPass.Shadow, _shadowPipeline, _cascades.Matrix(i));
                _cascadeStats[i] = new(DrawCalls - calls, Triangles - triangles);
            }
        }
        finally { EndGPURenderPass(pass); }
    }

    // Shadow casters seen by the camera, drawn with the depth-only programs.
    private void DrawSceneDepth(nint commands, Scene scene)
    {
        var depth = new GPUDepthStencilTargetInfo
        {
            Texture = _sceneDepth, ClearDepth = 1, LoadOp = GPULoadOp.Clear, StoreOp = GPUStoreOp.Store,
            StencilLoadOp = GPULoadOp.DontCare, StencilStoreOp = GPUStoreOp.DontCare
        };
        var pass = Require(BeginGPURenderPass(commands, nint.Zero, 0, depth));
        try
        {
            BindGPUGraphicsPipeline(pass, _shadowPipeline);
            DrawBatches(commands, pass, scene, RenderPass.Shadow, _shadowPipeline, scene.ViewProjection, camera: true);
        }
        finally { EndGPURenderPass(pass); }
    }

    private void ReleaseCascadeTargets()
    {
        ReleaseTarget(_sceneDepth);
        _sceneDepth = 0;
    }

    private long SunTargetBytes => (_shadowMap != 0 ? 4L * _shadowWidth * _shadowHeight : 0)
        + (_sceneDepth != 0 ? 4L * _sceneWidth * _sceneHeight : 0);
}
