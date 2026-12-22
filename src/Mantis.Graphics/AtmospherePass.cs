using System.Numerics;
using System.Runtime.InteropServices;
using Mantis.Rendering;
using static Mantis.Gpu.Api;

namespace Mantis.Graphics;

public partial class GpuHost
{
    private readonly AtmosphereBuffer _atmosphere = new();
    private readonly WeatherBuffer _weather = new();
    private nint _fogPipeline;
    // Camera depth, the sun's depth map and the local light records.
    private const uint FogSamplers = 3;

    /// <summary>Samples per pixel along each view ray in the last atmosphere pass, zero without one.</summary>
    public int AtmosphereSteps => _atmosphere.Active ? (int)_atmosphere.Data[AtmosphereBuffer.StepsOffset] : 0;

    private void PrepareAtmosphere(Scene scene)
    {
        _atmosphere.Update(scene);
        _atmosphere.Configure(Quality, _worldFormat == FloatColor);
        _weather.Update(scene);
        new Vector4(scene.SunLight, 0).CopyTo(_skyLight);
        new Vector4(scene.BakedLightTint, 0).CopyTo(_skyLight, 4);
        new Vector4(scene.HazeAway, 0).CopyTo(_skyLight, 8);
        new Vector4(scene.HazeGlow, 0).CopyTo(_skyLight, 12);
    }

    // One full-screen triangle blended over the resolved world: dst * transmittance + scattered light.
    private void DrawAtmosphere(nint commands)
    {
        if (_fogPipeline == 0) _fogPipeline = CreatePipeline("fog", FogSamplers, post: true, fog: true, format: _worldFormat);
        ReadOnlySpan<GPUColorTargetInfo> colors = [new()
        {
            Texture = _postColor != 0 ? _postColor : _color, LoadOp = GPULoadOp.Load, StoreOp = GPUStoreOp.Store
        }];
        var pass = Require(BeginGPURenderPass(commands, colors, 1, nint.Zero));
        try
        {
            _variant = new(UnusedFeatures.None, MovingSunDepth);
            BindGPUGraphicsPipeline(pass, Specialized(_fogPipeline));
            ReadOnlySpan<GPUTextureSamplerBinding> textures =
            [
                SceneDepthBinding,
                new() { Texture = _shadowMap, Sampler = _sampler },
                LightData
            ];
            BindGPUFragmentSamplers(pass, 0, textures, FogSamplers);
            var lighting = FragmentUniforms();
            PushGPUFragmentUniformData(commands, 0, lighting, (uint)lighting.Length);
            var fog = MemoryMarshal.AsBytes(_atmosphere.Data.AsSpan());
            PushGPUFragmentUniformData(commands, 1, fog, (uint)fog.Length);
            DrawGPUPrimitives(pass, 3, 1, 0, 0);
            DrawCalls++;
            Triangles++;
        }
        finally { EndGPURenderPass(pass); }
    }

    private void ReleaseAtmosphere()
    {
        if (_fogPipeline != 0) ReleasePipeline(_fogPipeline);
        _fogPipeline = 0;
    }
}
