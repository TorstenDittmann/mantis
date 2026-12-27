using System.Runtime.InteropServices;
using Mantis.Rendering;
using static Mantis.Gpu.Api;

namespace Mantis.Graphics;

public partial class GpuHost
{
    // Edge of the noise that shapes the clouds and the slices beside each other while it is drawn, as in clouds.frag.
    private const int CloudNoiseSide = 64, CloudNoiseRow = 8;
    private const GPUTextureFormat MapColor = GPUTextureFormat.R32G32B32A32Float;
    private nint _cloudNoise, _noCloudNoise, _cloudSampler, _cloudRepeat;
    private nint _cloudNoisePipeline, _cloudMapPipeline, _cloudPipeline;
    // Optical depths toward the sun. UploadLights copies them beside the light records of each camera.
    private nint _cloudMap;
    private bool _cloudNoiseDrawn, _cloudMapDrawn;
    private readonly float[] _drawnCloudMap = new float[CloudMapKey];
    private const int CloudMapKey = 17;
    // The clouds without the world in front of them, one ray for each 2 x 2 pixels, or 4 x 4 for painted ones.
    private nint _cloudColor;
    private (int Width, int Height) _cloudShape;

    private long CloudBytes => (_cloudNoise != 0 ? 4L * CloudNoiseSide * CloudNoiseSide * CloudNoiseSide : 0)
        + (_cloudMap != 0 ? 16L * AtmosphereBuffer.CloudMapSide * AtmosphereBuffer.CloudMapSide : 0)
        + (_cloudColor != 0 ? 8L * _cloudShape.Width * _cloudShape.Height : 0);

    /// <summary>True when the last frame drew the map of cloud shadows again. It stays while neither the sky nor the sun changes.</summary>
    public bool CloudShadowsDrawn { get; private set; }

    private nint CloudSampler => _cloudSampler != 0 ? _cloudSampler : _cloudSampler = LinearSampler();
    private nint CloudPicture => _cloudColor != 0 ? _cloudColor : _refractionColor != 0 ? _refractionColor : _atlas;

    private GPUTextureSamplerBinding CloudNoiseBinding => new()
    {
        Texture = _cloudNoise != 0 ? _cloudNoise : _noCloudNoise != 0 ? _noCloudNoise : _noCloudNoise = NoiseVolume(1),
        Sampler = _cloudRepeat != 0 ? _cloudRepeat : _cloudRepeat = Require(CreateGPUSampler(_device, new GPUSamplerCreateInfo
        {
            MinFilter = GPUFilter.Linear, MagFilter = GPUFilter.Linear,
            AddressModeU = GPUSamplerAddressMode.Repeat, AddressModeV = GPUSamplerAddressMode.Repeat, AddressModeW = GPUSamplerAddressMode.Repeat
        }))
    };

    private nint NoiseVolume(int side) => Require(CreateGPUTexture(_device, new GPUTextureCreateInfo
    {
        Width = (uint)side, Height = (uint)side, LayerCountOrDepth = (uint)side, Type = GPUTextureType.TextureType3D,
        NumLevels = 1, Format = Rgba, SampleCount = GPUSampleCount.SampleCount1, Usage = GPUTextureUsageFlags.Sampler
    }));

    private void PrepareClouds()
    {
        bool clouds = _atmosphere.HasClouds;
        // clouds.frag finds out in the same way.
        int part = _atmosphere.Data[AtmosphereBuffer.CloudShapeOffset + 6] > 0 ? 4 : 2;
        var shape = ((RenderWidth + part - 1) / part, (RenderHeight + part - 1) / part);
        if (_cloudColor != 0 && (!clouds || _cloudShape != shape)) ReleaseCloudColor();
        bool shadows = _atmosphere.CloudShadow[7] > 0;
        if (!shadows && _cloudMap != 0)
        {
            ReleaseTarget(_cloudMap);
            _cloudMap = 0;
            _cloudMapDrawn = false;
        }
        if ((clouds || _atmosphere.HasMist) && _cloudNoise == 0) _cloudNoise = NoiseVolume(CloudNoiseSide);
        if (!clouds) return;
        if (shadows && _cloudMap == 0) _cloudMap = Target(AtmosphereBuffer.CloudMapSide, AtmosphereBuffer.CloudMapSide, MapColor, SampledColor);
        if (_cloudColor == 0)
        {
            _cloudColor = Target(shape.Item1, shape.Item2, FloatColor, SampledColor);
            _cloudShape = shape;
        }
        _atmosphere.Data[AtmosphereBuffer.CloudShapeOffset + 3] = 1;
    }

    // The noise once, and the shadows whenever the clouds or the sun moved. Both come before the passes that read them.
    private void DrawCloudMap(nint commands)
    {
        CloudShadowsDrawn = false;
        // Mist takes its billows from the same noise.
        if (!_atmosphere.HasClouds && !_atmosphere.HasMist) return;
        if (!_cloudNoiseDrawn)
        {
            const int side = CloudNoiseSide * CloudNoiseRow;
            nint slices = Texture(side, side, Rgba, SampledColor);
            try
            {
                if (_cloudNoisePipeline == 0) _cloudNoisePipeline = CreatePipeline("clouds", 2, post: true, format: Rgba);
                DrawCloudPass(commands, _cloudNoisePipeline, slices, 0);
                var copier = Require(BeginGPUCopyPass(commands));
                for (uint z = 0; z < CloudNoiseSide; z++)
                    CopyGPUTextureToTexture(copier, new GPUTextureLocation
                        { Texture = slices, X = z % CloudNoiseRow * CloudNoiseSide, Y = z / CloudNoiseRow * CloudNoiseSide },
                        new GPUTextureLocation { Texture = _cloudNoise, Layer = z }, CloudNoiseSide, CloudNoiseSide, 1, false);
                EndGPUCopyPass(copier);
            }
            finally { ReleaseGPUTexture(_device, slices); }
            _cloudNoiseDrawn = !_preparing;
        }
        if (_cloudMap == 0) return;
        // Only the optical depth matters here. Shadow strength changes how surfaces
        // and fog use the map, so fading a shadow can reuse the same texels.
        Span<float> key = stackalloc float[CloudMapKey];
        _atmosphere.Data.AsSpan(36, 3).CopyTo(key);
        _atmosphere.Data.AsSpan(AtmosphereBuffer.CloudOffset, 7).CopyTo(key[3..]);
        _atmosphere.Data.AsSpan(AtmosphereBuffer.CloudShapeOffset, 2).CopyTo(key[10..]);
        _atmosphere.Data.AsSpan(AtmosphereBuffer.CloudShapeOffset + 4, 2).CopyTo(key[12..]);
        _atmosphere.Data.AsSpan(AtmosphereBuffer.CloudShapeOffset + 8, 3).CopyTo(key[14..]);
        if (_cloudMapDrawn && key.SequenceEqual(_drawnCloudMap)) return;
        if (_cloudMapPipeline == 0) _cloudMapPipeline = CreatePipeline("clouds", 2, post: true, format: MapColor);
        DrawCloudPass(commands, _cloudMapPipeline, _cloudMap, 1);
        key.CopyTo(_drawnCloudMap);
        _cloudMapDrawn = CloudShadowsDrawn = !_preparing;
    }

    private void DrawClouds(nint commands)
    {
        if (_cloudColor == 0) return;
        if (_cloudPipeline == 0) _cloudPipeline = CreatePipeline("clouds", 2, post: true, format: FloatColor);
        DrawCloudPass(commands, _cloudPipeline, _cloudColor, 2 + (_temporalActive ? AtmosphereBuffer.PhaseOf(_temporal.Frame) : 0));
    }

    private void DrawCloudPass(nint commands, nint pipeline, nint target, float step)
    {
        ReadOnlySpan<GPUColorTargetInfo> colors = [new() { Texture = target, LoadOp = GPULoadOp.DontCare, StoreOp = GPUStoreOp.Store }];
        var pass = Require(BeginGPURenderPass(commands, colors, 1, nint.Zero));
        try
        {
            BindGPUGraphicsPipeline(pass, pipeline);
            BindGPUFragmentSamplers(pass, 0, [SceneDepthBinding, CloudNoiseBinding], 2);
            _atmosphere.Data[AtmosphereBuffer.PassOffset] = step;
            var data = MemoryMarshal.AsBytes(_atmosphere.Data.AsSpan());
            PushGPUFragmentUniformData(commands, 0, data, (uint)data.Length);
            DrawGPUPrimitives(pass, 3, 1, 0, 0);
            DrawCalls++;
            Triangles++;
        }
        finally { EndGPURenderPass(pass); }
    }

    private void ReleaseCloudColor()
    {
        ReleaseTarget(_cloudColor);
        _cloudColor = 0;
        _cloudShape = default;
    }

    private void ReleaseClouds()
    {
        foreach (var pipeline in new[] { _cloudNoisePipeline, _cloudMapPipeline, _cloudPipeline })
            if (pipeline != 0) ReleasePipeline(pipeline);
        _cloudNoisePipeline = _cloudMapPipeline = _cloudPipeline = 0;
        ReleaseCloudColor();
        ReleaseTarget(_cloudMap);
        if (_cloudNoise != 0) ReleaseGPUTexture(_device, _cloudNoise);
        if (_noCloudNoise != 0) ReleaseGPUTexture(_device, _noCloudNoise);
        if (_cloudSampler != 0) ReleaseGPUSampler(_device, _cloudSampler);
        if (_cloudRepeat != 0) ReleaseGPUSampler(_device, _cloudRepeat);
        _cloudMap = _cloudNoise = _noCloudNoise = _cloudSampler = _cloudRepeat = 0;
        _cloudNoiseDrawn = _cloudMapDrawn = false;
    }
}
