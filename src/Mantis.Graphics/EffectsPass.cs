using System.Numerics;
using System.Runtime.InteropServices;
using Mantis.Rendering;
using static Mantis.Gpu.Api;

namespace Mantis.Graphics;

public partial class GpuHost
{
    // Steps of effects.frag.
    private const int MeterStep = 0, AdaptStep = 1, FocusStep = 2, TileStep = 3, GatherStep = 4, RowStep = 5;
    private readonly ExposureHistory _exposureHistory = new();
    private readonly List<string> _activeEffects = [];
    private nint _effectsPipeline, _meterBlocks, _focusColor, _blurRows, _blurTiles, _blurColor;
    // The graded picture for Flow XDoG or a screen function that reads its neighbors. See ScreenShader.ReadsPicture.
    private nint _gradedColor, _gradePipeline;
    private nint _inkPipeline, _inkA, _inkB;
    // One RGBA32F row, aligned for a buffer-to-texture copy. Each workgroup writes one weighted mean.
    private const int MeterGroups = 16, MeterBytes = MeterGroups * 16;
    private nint _meterKernel, _meterBuffer, _meterMeans;
    // Two 1 x 1 exposure targets swap each frame: the previous exposure and this frame's.
    private readonly nint[] _exposure = new nint[2];
    private int _exposureIndex;
    private (int Width, int Height) _effectsSize, _blurTileShape;
    private bool _autoActive;

    /// <summary>
    /// Effects the main camera ran in the last frame, in the order they ran: temporal,
    /// depthOfField, motionBlur, autoExposure, bloom, grading and flowXdog. Empty without post-processing.
    /// </summary>
    public IReadOnlyList<string> ActiveEffects => _activeEffects;

    // Matches the Effect block in effects.frag.
    [StructLayout(LayoutKind.Sequential)]
    private unsafe struct EffectUniforms
    {
        public Vector4 Mode, Data0, Data1, Data2;
        public fixed float Taps[DepthOfField.Taps * 4];
    }

    private static int Blocks(int pixels, int block) => (pixels + block - 1) / block;

    private long EffectBytes =>
        (_meterBlocks != 0 ? 8L * Blocks(RenderWidth, AutoExposure.Block) * Blocks(RenderHeight, AutoExposure.Block) + 16 : 0)
        + (_meterMeans != 0 ? 2 * MeterBytes : 0)
        + (_focusColor != 0 ? 8L * RenderWidth * RenderHeight : 0)
        + (_gradedColor != 0 ? 8L * _effectsSize.Width * _effectsSize.Height : 0)
        + (_inkA != 0 ? 2 * 8L * _effectsSize.Width * _effectsSize.Height : 0)
        + (_blurColor != 0 ? 8L * _effectsSize.Width * _effectsSize.Height + 8L * Blocks(RenderWidth, MotionBlur.MaxPixels) * (RenderHeight + Blocks(RenderHeight, MotionBlur.MaxPixels)) : 0);

    // Like bloom these require an RGBA16F world. Ink reads the graded result.
    private void PrepareEffects(RenderPlan plan, Scene scene)
    {
        bool active = plan.Has(FrameStage.PostProcess) && _worldFormat == FloatColor && _postColor != 0;
        bool auto = active && scene.AutoExposure.HasValue;
        bool focus = active && scene.DepthOfField.HasValue && _sceneDepth != 0;
        bool blur = active && scene.MotionBlur.HasValue && plan.Has(FrameStage.Motion);
        bool gradedPicture = active && Exposure(scene) > 0;
        bool ink = gradedPicture && scene.FlowXdog is { Strength: > 0 };
        bool grade = gradedPicture && (ink || scene.Lens?.Screen is { Shader.ReadsPicture: true });
        // Motion blur runs on the picture that temporal anti-aliasing drew larger.
        (int w, int h) = _reconstruct ? (Width, Height) : (RenderWidth, RenderHeight);
        if (_effectsSize != (w, h) || _blurColor != 0 && _blurTileShape != (RenderWidth, RenderHeight)) ReleaseEffects(keepExposure: true);
        if (_outputResized) _exposureHistory.Invalidate();
        _effectsSize = (w, h);
        if (!auto && _exposure[0] != 0)
        {
            ReleaseMeter();
            ReleaseTarget(_exposure[0]);
            ReleaseTarget(_exposure[1]);
            _exposure[0] = _exposure[1] = 0;
        }
        if (!auto) _exposureHistory.Stop();
        if (!focus && _focusColor != 0)
        {
            ReleaseTarget(_focusColor);
            _focusColor = 0;
        }
        if (!blur && _blurColor != 0)
        {
            ReleaseTarget(_blurColor);
            ReleaseTarget(_blurRows);
            ReleaseTarget(_blurTiles);
            _blurColor = _blurRows = _blurTiles = 0;
        }
        if (!grade && _gradedColor != 0)
        {
            ReleaseTarget(_gradedColor);
            _gradedColor = 0;
        }
        if (!ink && _inkA != 0) ReleaseInk();
        try
        {
            if (grade && _gradedColor == 0)
            {
                if (_gradePipeline == 0) _gradePipeline = CreatePipeline("post", PostSamplers, post: true, format: FloatColor);
                _gradedColor = Target(w, h, FloatColor, SampledColor);
            }
            if (ink && _inkA == 0)
            {
                if (_inkPipeline == 0) _inkPipeline = CreatePipeline("flowxdog", 2, post: true, format: FloatColor);
                if (_linearSampler == 0) _linearSampler = LinearSampler();
                _inkA = Target(w, h, FloatColor, SampledColor);
                _inkB = Target(w, h, FloatColor, SampledColor);
            }
            if (!auto && !focus && !blur) return;
            _effectsPipeline = _effectsPipeline != 0 ? _effectsPipeline
                : CreatePipeline("effects", 3, post: true, format: FloatColor);
            if (auto && _meterBlocks == 0)
            {
                int width = Blocks(RenderWidth, AutoExposure.Block), height = Blocks(RenderHeight, AutoExposure.Block);
                _meterBlocks = Target(width, height, FloatColor, SampledColor);
                // For small pictures the adaptation pass can read the blocks directly.
                if (width * height > 256) PrepareMeterReduction();
            }
            if (auto && _exposure[0] == 0)
            {
                _exposure[0] = Target(1, 1, FloatColor, SampledColor);
                _exposure[1] = Target(1, 1, FloatColor, SampledColor);
                // New targets hold no exposure yet.
                _exposureHistory.Invalidate();
            }
            if (focus && _focusColor == 0) _focusColor = Target(RenderWidth, RenderHeight, FloatColor, SampledColor);
            if (blur && _blurColor == 0)
            {
                _blurRows = Target(Blocks(RenderWidth, MotionBlur.MaxPixels), RenderHeight, FloatColor, SampledColor);
                _blurTiles = Target(Blocks(RenderWidth, MotionBlur.MaxPixels), Blocks(RenderHeight, MotionBlur.MaxPixels), FloatColor, SampledColor);
                _blurColor = Target(w, h, FloatColor, SampledColor);
                _blurTileShape = (RenderWidth, RenderHeight);
            }
        }
        catch (InvalidOperationException)
        {
            // The effects are optional. Draw the frame without them rather than failing.
            ReleaseEffects();
        }
    }

    private void PrepareMeterReduction()
    {
        try
        {
            if (_meterKernel == 0) _meterKernel = Kernel(ShaderText("meter.comp"), "reduce", 0, 1, false);
            _meterBuffer = Require(CreateGPUBuffer(_device, new GPUBufferCreateInfo { Size = MeterBytes, Usage = GPUBufferUsageFlags.Storage }));
            _meterMeans = Target(MeterGroups, 1, GPUTextureFormat.R32G32B32A32Float, GPUTextureUsageFlags.Sampler);
        }
        catch (InvalidOperationException)
        {
            // If the device cannot reduce in parallel, adapt from the original blocks.
            ReleaseGPUBuffer(_device, _meterBuffer);
            _meterBuffer = 0;
        }
    }

    private void ReleaseMeter()
    {
        ReleaseTarget(_meterBlocks);
        ReleaseTarget(_meterMeans);
        ReleaseGPUBuffer(_device, _meterBuffer);
        _meterBlocks = _meterMeans = _meterBuffer = 0;
    }

    // The adapted exposure is one pixel at any render size, so a new size can keep it.
    private void ReleaseEffects(bool pipeline = false, bool keepExposure = false)
    {
        ReleaseMeter();
        ReleaseInk();
        foreach (var target in new[] { _focusColor, _blurRows, _blurTiles, _blurColor, _gradedColor })
            ReleaseTarget(target);
        _focusColor = _blurRows = _blurTiles = _blurColor = _gradedColor = 0;
        _autoActive = false;
        if (!keepExposure)
        {
            ReleaseTarget(_exposure[0]);
            ReleaseTarget(_exposure[1]);
            _exposure[0] = _exposure[1] = 0;
            _exposureHistory.Stop();
        }
        if (!pipeline) return;
        ReleaseGPUComputePipeline(_device, _meterKernel);
        if (_effectsPipeline != 0) ReleasePipeline(_effectsPipeline);
        if (_gradePipeline != 0) ReleasePipeline(_gradePipeline);
        if (_inkPipeline != 0) ReleasePipeline(_inkPipeline);
        _meterKernel = _effectsPipeline = _gradePipeline = _inkPipeline = 0;
    }

    // Depth of field, then motion blur, then metering. Returns the image that bloom and the
    // grade read. The automatic exposure stays in _exposure[_exposureIndex] for both.
    private nint DrawEffects(nint commands, Scene scene, nint world)
    {
        _autoActive = false;
        if (scene.DepthOfField is { } focus && _focusColor != 0)
        {
            var uniforms = new EffectUniforms
            {
                Mode = new(FocusStep, 0, 0, 0),
                Data0 = new(focus.FocusDistance, focus.FocusRange, focus.RadiusPixels(RenderHeight), 0),
                Data1 = PostEffectData.DepthRow(scene.ViewProjection)
            };
            unsafe
            {
                var taps = new Span<Vector4>(uniforms.Taps, DepthOfField.Taps);
                DepthOfField.FillTaps(taps, focus.RadiusPixels(RenderHeight));
            }
            EffectStep(commands, _focusColor, uniforms, world, _sceneDepth, world);
            world = _focusColor;
            _activeEffects.Add("depthOfField");
        }
        if (scene.MotionBlur is { } blur && _blurColor != 0 && _motion != 0)
        {
            var data = new Vector4(blur.Shutter, MotionBlur.MaxPixels, 0, 0);
            EffectStep(commands, _blurRows, new EffectUniforms { Mode = new(RowStep, 0, 0, 0), Data0 = data }, world, _motion, world);
            EffectStep(commands, _blurTiles, new EffectUniforms { Mode = new(TileStep, 0, 0, 0), Data0 = data }, world, _blurRows, world);
            EffectStep(commands, _blurColor, new EffectUniforms { Mode = new(GatherStep, 0, 0, 0), Data0 = data },
                world, _motion, _blurTiles);
            world = _blurColor;
            _activeEffects.Add("motionBlur");
        }
        if (scene.AutoExposure is { } auto && _meterBlocks != 0)
        {
            _exposureHistory.Begin(scene);
            int blocksHigh = Blocks(RenderHeight, AutoExposure.Block);
            EffectStep(commands, _meterBlocks, new EffectUniforms { Mode = new(MeterStep, blocksHigh, 0, 0) },
                world, world, world);
            if (_meterMeans != 0) ReduceMeter(commands);
            nint previous = _exposure[_exposureIndex];
            _exposureIndex ^= 1;
            EffectStep(commands, _exposure[_exposureIndex], new EffectUniforms
            {
                Mode = new(AdaptStep, 0, 0, 0),
                Data0 = new(auto.MinStops, auto.MaxStops, auto.LightAdaptation, auto.DarkAdaptation),
                Data1 = new(_exposureHistory.Step, _exposureHistory.Reset ? 1 : 0, 0, 0)
            }, world, _meterMeans != 0 ? _meterMeans : _meterBlocks, previous);
            _autoActive = true;
            _activeEffects.Add("autoExposure");
        }
        return world;
    }

    private nint ExposureMap => _autoActive ? _exposure[_exposureIndex] : 0;

    private void ReleaseInk()
    {
        ReleaseTarget(_inkA);
        ReleaseTarget(_inkB);
        _inkA = _inkB = 0;
    }

    private nint DrawFlowXdog(nint commands, Scene scene, nint graded)
    {
        if (_inkA == 0 || scene.FlowXdog is not { } ink) return graded;
        void Step(int step, nint source, nint destination, nint aux = 0)
        {
            var uniforms = new EffectUniforms
            {
                Mode = new(step, 0, 0, 0),
                Data0 = new(ink.Sigma, ink.Ratio, ink.Sharpen, ink.FlowSigma),
                Data1 = new(ink.Threshold, ink.Sharpness, ink.Strength, ink.PreserveColor ? 1 : 0)
            };
            EffectStep(commands, destination, uniforms, source, aux == 0 ? graded : aux, extra: 0, ink: true);
        }
        Step(0, graded, _inkA);         // RGB structure tensor
        Step(1, _inkA, _inkB);          // horizontal blur
        Step(2, _inkB, _inkA);          // vertical blur and minor eigenvector
        Step(3, graded, _inkB, _inkA);  // store the signed response and tangent together
        Step(4, _inkB, _inkA);          // follow the edge, threshold and composite over graded
        _activeEffects.Add("flowXdog");
        return _inkA;
    }

    private void ReduceMeter(nint commands)
    {
        var pass = Require(BeginGPUComputePass(commands, _gpuTiming && !_preparing ? (int)FrameStage.PostProcess : -1));
        try
        {
            BindGPUComputePipeline(pass, _meterKernel);
            BindDepthReduction(pass, _meterBuffer, _meterBlocks);
            DispatchGPUCompute(pass, MeterGroups, 1, 1);
        }
        finally { EndGPUComputePass(pass); }
        var copy = Require(BeginGPUCopyPass(commands));
        try { CopyGPUBufferToTexture(copy, _meterBuffer, new GPUTextureRegion { Texture = _meterMeans, W = MeterGroups, H = 1, D = 1 }); }
        finally { EndGPUCopyPass(copy); }
    }

    private void EffectStep(nint commands, nint destination, in EffectUniforms uniforms, nint source, nint aux, nint extra, bool ink = false)
    {
        ReadOnlySpan<GPUColorTargetInfo> colors = [new()
        {
            Texture = destination, LoadOp = GPULoadOp.DontCare, StoreOp = GPUStoreOp.Store
        }];
        var pass = Require(BeginGPURenderPass(commands, colors, 1, nint.Zero));
        try
        {
            BindGPUGraphicsPipeline(pass, ink ? _inkPipeline : _effectsPipeline);
            ReadOnlySpan<GPUTextureSamplerBinding> textures =
            [
                new() { Texture = source, Sampler = ink ? _linearSampler : _sampler },
                new() { Texture = aux, Sampler = _sampler },
                new() { Texture = extra, Sampler = _sampler }
            ];
            BindGPUFragmentSamplers(pass, 0, textures, ink ? 2u : 3u);
            Push(commands, new PostUniforms(default, default));
            var bytes = MemoryMarshal.AsBytes(MemoryMarshal.CreateReadOnlySpan(in uniforms, 1));
            PushGPUFragmentUniformData(commands, 0, bytes, (uint)bytes.Length);
            DrawGPUPrimitives(pass, 3, 1, 0, 0);
            DrawCalls++;
            Triangles++;
        }
        finally { EndGPURenderPass(pass); }
    }
}
