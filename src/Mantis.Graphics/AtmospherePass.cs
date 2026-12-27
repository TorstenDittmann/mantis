using System.Numerics;
using System.Runtime.InteropServices;
using Mantis.Rendering;
using static Mantis.Gpu.Api;

namespace Mantis.Graphics;

public partial class GpuHost
{
    private readonly AtmosphereBuffer _atmosphere = new();
    private readonly WeatherBuffer _weather = new();
    private nint _fogPipeline, _fogMarchPipeline;
    // The fog program can leave out clouds and the shadows of smoke. The other bits mean nothing to it.
    private const UnusedFeatures AllFeatures = (UnusedFeatures)((1 << 14) - 1);
    // Scattered light and transmittance of one ray for each 2 x 2 pixels. See Atmosphere.HalfResolution.
    private nint _marchedFog;
    private (int Width, int Height) _marchedShape;
    // Camera depth, the sun's depth map, the local light records, the marched rays, the depth maps of the lamps, the
    // picture of the clouds and their noise, what a resolve function drew and the layer it read.
    private const uint FogSamplers = 9;

    private long AtmosphereBytes => (_marchedFog != 0 ? 8L * _marchedShape.Width * _marchedShape.Height : 0) + CloudBytes;

    /// <summary>Samples per pixel along each view ray in the last atmosphere pass, zero without one.</summary>
    public int AtmosphereSteps => _atmosphere.Active ? (int)_atmosphere.Data[AtmosphereBuffer.StepsOffset] : 0;

    /// <summary>True when the last atmosphere pass marched one ray for each 2 x 2 pixels. See <see cref="Atmosphere.HalfResolution"/>.</summary>
    public bool AtmosphereHalfResolution => _atmosphere.Active && _marchedFog != 0;

    private void PrepareAtmosphere(Scene scene)
    {
        _atmosphere.Update(scene);
        _atmosphere.Configure(Quality, _worldFormat == FloatColor);
        PrepareMarchedFog(_atmosphere.Active && scene.Atmosphere!.HalfResolution);
        PrepareClouds();
        _weather.Update(scene);
        new Vector4(scene.SunLight, 0).CopyTo(_skyLight);
        new Vector4(scene.LiveLight != null ? Vector3.One : scene.BakedLightTint, 0).CopyTo(_skyLight, 4);
        new Vector4(scene.HazeAway, 1 - (scene.Environment?.Reflections ?? 1)).CopyTo(_skyLight, 8);
        new Vector4(scene.HazeGlow, 0).CopyTo(_skyLight, 12);
    }

    private void PrepareMarchedFog(bool wanted)
    {
        var shape = ((RenderWidth + 1) / 2, (RenderHeight + 1) / 2);
        wanted = wanted && GPUTextureSupportsFormat(_device, FloatColor, GPUTextureType.TextureType2D, SampledColor);
        if (_marchedFog != 0 && (!wanted || _marchedShape != shape)) ReleaseMarchedFog();
        if (!wanted || _marchedFog != 0) return;
        _marchedFog = Target(shape.Item1, shape.Item2, FloatColor, SampledColor);
        _marchedShape = shape;
    }

    // One full-screen triangle blended over the resolved world: dst * transmittance + scattered light.
    private void DrawAtmosphere(nint commands)
    {
        // A ray visits the distance slices of one screen tile. In a dense grid, testing every
        // lamp once can cost less than visiting the same lamp in many slices. Respect any
        // truncation of cluster lists so that fog and surface lighting agree.
        const int tiles = LocalLightBuffer.TilesX * LocalLightBuffer.TilesY;
        bool direct = _localLights.Lights <= 64 || _localLights.Overflow == 0 &&
            _localLights.Assignments > tiles * _localLights.Lights;
        _atmosphere.Data[AtmosphereBuffer.DirectLightsOffset] = direct ? 1 : 0;
        DrawClouds(commands);
        if (_fogPipeline == 0) _fogPipeline = CreatePipeline("fog", FogSamplers, post: true, fog: true, format: _worldFormat);
        if (_marchedFog != 0)
        {
            if (_fogMarchPipeline == 0) _fogMarchPipeline = CreatePipeline("fog", FogSamplers, post: true, format: FloatColor);
            if (_trace.Detailed && _gpuTiming) TraceNextGPUPass(commands, FrameTrace.FogMarch);
            DrawFogPass(commands, _fogMarchPipeline, _marchedFog, GPULoadOp.DontCare, 1);
            if (_trace.Detailed && _gpuTiming) TraceNextGPUPass(commands, FrameTrace.FogResolve);
        }
        DrawFogPass(commands, _fogPipeline, _postColor != 0 ? _postColor : _color, GPULoadOp.Load, _marchedFog != 0 ? 2 : 0);
    }

    private void DrawFogPass(nint commands, nint pipeline, nint target, GPULoadOp load, int step)
    {
        ReadOnlySpan<GPUColorTargetInfo> colors = [new() { Texture = target, LoadOp = load, StoreOp = GPUStoreOp.Store }];
        var pass = Require(BeginGPURenderPass(commands, colors, 1, nint.Zero));
        try
        {
            var unused = Specialize ? AllFeatures : UnusedFeatures.None;
            if (_atmosphere.HasClouds) unused &= ~UnusedFeatures.CloudShadows;
            if (_localLights.Smoke.Active) unused &= ~UnusedFeatures.SmokeShadows;
            _variant = new(unused, MovingSunDepth);
            BindGPUGraphicsPipeline(pass, Specialized(pipeline));
            ReadOnlySpan<GPUTextureSamplerBinding> textures =
            [
                SceneDepthBinding,
                new() { Texture = _shadowMap, Sampler = _sampler },
                LightData,
                step == 2 ? new() { Texture = _marchedFog, Sampler = _sampler } : LightData,
                new() { Texture = _localAtlas == 0 ? _shadowMap : _localAtlas, Sampler = _sampler },
                new() { Texture = CloudPicture, Sampler = CloudSampler },
                CloudNoiseBinding,
                _resolved != 0 ? new() { Texture = _resolved, Sampler = _sampler } : LightData,
                _resolved != 0 ? new() { Texture = _accumulation, Sampler = _sampler } : LightData
            ];
            BindGPUFragmentSamplers(pass, 0, textures, FogSamplers);
            var lighting = FragmentUniforms();
            PushGPUFragmentUniformData(commands, 0, lighting, (uint)lighting.Length);
            _atmosphere.Data[AtmosphereBuffer.PassOffset] = step + (_temporalActive ? AtmosphereBuffer.PhaseOf(_temporal.Frame) : 0);
            _atmosphere.Data[AtmosphereBuffer.MistOffset + 3] = MistColumn;
            var fog = MemoryMarshal.AsBytes(_atmosphere.Data.AsSpan());
            PushGPUFragmentUniformData(commands, 1, fog, (uint)fog.Length);
            DrawGPUPrimitives(pass, 3, 1, 0, 0);
            DrawCalls++;
            Triangles++;
        }
        finally { EndGPURenderPass(pass); }
    }

    private void ReleaseMarchedFog()
    {
        ReleaseTarget(_marchedFog);
        _marchedFog = 0;
        _marchedShape = default;
    }

    private void ReleaseAtmosphere()
    {
        if (_fogPipeline != 0) ReleasePipeline(_fogPipeline);
        if (_fogMarchPipeline != 0) ReleasePipeline(_fogMarchPipeline);
        _fogPipeline = _fogMarchPipeline = 0;
        ReleaseMarchedFog();
        ReleaseClouds();
    }
}
