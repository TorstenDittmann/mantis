using System.Runtime.InteropServices;
using Mantis.Rendering;
using static Mantis.Gpu.Api;

namespace Mantis.Graphics;

public partial class GpuHost
{
    private readonly ReflectionBuffer _reflections = new();
    private readonly float[] _occlusionData = new float[40];
    // Raw and blurred ambient occlusion, the previous frame's world and the previous camera depth.
    private nint _occlusionRaw, _occlusion, _occlusionPipeline, _reflectionHistory, _previousSceneDepth;
    private (int Width, int Height) _occlusionShape;
    private int _occlusionStride = 1;
    private (int Width, int Height, GPUTextureFormat Format) _reflectionShape;
    private (int Width, int Height) _previousDepthShape;
    private bool _reflectionsDrawn;

    /// <summary>Ambient occlusion state of the last frame: off or active.</summary>
    public string OcclusionStatus => _occlusion != 0 ? "active" : "off";
    /// <summary>
    /// Screen-space reflection state of the last frame: off, active, or reset when the frame had no
    /// history to reflect and drew with probes and the environment alone.
    /// </summary>
    public string ReflectionStatus => !_reflections.Requested ? "off" : _reflections.Tracing ? "active" : "reset";
    /// <summary>Reflection history resets since the host started, and the reason for the most recent one.</summary>
    public int ReflectionResets => _reflections.Resets;
    public string? ReflectionResetReason => _reflections.LastReason;
    /// <summary>Reflection probes in the last frame and the layers of the environment atlas, including the scene environment.</summary>
    public int ReflectionProbes => _reflections.Probes;
    /// <summary>Depth tests per reflection ray and occlusion samples per pixel in the last frame. Zero when off.</summary>
    public int ReflectionSteps => _reflections.Requested ? (int)_reflections.Data[66] : 0;
    /// <summary>True when the last frame traced occlusion for one of each 2 x 2 pixels.</summary>
    public bool OcclusionHalfResolution => _occlusion != 0 && _occlusionStride == 2;
    public int OcclusionSamples => _occlusion != 0 ? (int)_occlusionData[34] : 0;

    private long ReflectionBytes => (_occlusion != 0 ? 4L * _occlusionShape.Width * _occlusionShape.Height
            + 4L * ((_occlusionShape.Width + _occlusionStride - 1) / _occlusionStride) * ((_occlusionShape.Height + _occlusionStride - 1) / _occlusionStride) : 0)
        + (_reflectionHistory != 0 ? (long)_reflectionShape.Width * _reflectionShape.Height
            * (_reflectionShape.Format == FloatColor ? 8 : 4) + 4L * _previousDepthShape.Width * _previousDepthShape.Height : 0);

    // After the camera, lighting and world format of this frame are known.
    private void PrepareReflections(RenderPlan plan, Scene scene)
    {
        _reflectionsDrawn = true;
        _reflections.Begin(scene, RenderWidth, RenderHeight, _worldFormat == FloatColor ? 1 : 0, Quality, _keepHistory);
        if (plan.Has(FrameStage.Occlusion))
        {
            int stride = scene.AmbientOcclusion!.Value.HalfResolution ? 2 : 1;
            if (_occlusion == 0 || _occlusionShape != (RenderWidth, RenderHeight) || _occlusionStride != stride)
            {
                ReleaseOcclusionTargets();
                _occlusionPipeline = _occlusionPipeline != 0 ? _occlusionPipeline
                    : CreatePipeline("ssao", 2, post: true, format: Rgba);
                _occlusionRaw = Target((RenderWidth + stride - 1) / stride, (RenderHeight + stride - 1) / stride, Rgba, SampledColor);
                _occlusionStride = stride;
                _occlusion = Target(RenderWidth, RenderHeight, Rgba, SampledColor);
                _occlusionShape = (RenderWidth, RenderHeight);
            }
            _reflections.Occlusion.CopyTo(_occlusionData);
        }
        else ReleaseOcclusionTargets();

        // The post stage copies the world into the history. The depth prepass alternates two images.
        bool keep = _reflections.Requested && _postColor != 0 && _sceneDepth != 0;
        var shape = (RenderWidth, RenderHeight, _worldFormat);
        // After a scale change this frame still reads the world at the old size. KeepReflectionHistory replaces it.
        bool stretch = _keepHistory && _reflections.Tracing && _reflectionShape.Format == _worldFormat;
        if (!keep || _reflectionShape != shape && !stretch) ReleaseReflectionTargets();
        if (keep && _previousSceneDepth != 0 && _previousDepthShape != (RenderWidth, RenderHeight))
        {
            // This image is two frames old, and the prepass is about to draw into it.
            ReleaseTarget(_previousSceneDepth);
            _previousSceneDepth = PreviousDepthTarget();
        }
        if (keep && _reflectionHistory == 0)
        {
            _linearSampler = _linearSampler != 0 ? _linearSampler : LinearSampler();
            _reflectionHistory = Target(RenderWidth, RenderHeight, _worldFormat, SampledColor);
            _previousSceneDepth = PreviousDepthTarget();
            _reflectionShape = shape;
            // Fresh images hold no history. Begin has already reset on a start, resize or format change.
            if (_reflections.Tracing) _reflections.Discard();
        }
    }

    private nint PreviousDepthTarget()
    {
        _previousDepthShape = (RenderWidth, RenderHeight);
        return Target(RenderWidth, RenderHeight, Depth, GPUTextureUsageFlags.DepthStencilTarget | GPUTextureUsageFlags.Sampler);
    }

    private void EndReflections(bool submitted)
    {
        if (!_reflectionsDrawn) return;
        _reflectionsDrawn = false;
        _reflections.End(submitted && _reflectionHistory != 0);
    }

    // Before the depth prepass overwrites the camera depth, keep last frame's as the previous depth.
    private void SwapSceneDepth()
    {
        if (_previousSceneDepth == 0 || _sceneDepth == 0) return;
        (_sceneDepth, _previousSceneDepth) = (_previousSceneDepth, _sceneDepth);
        ((_sceneWidth, _sceneHeight), _previousDepthShape) = (_previousDepthShape, (_sceneWidth, _sceneHeight));
    }

    // The world of this frame, before grading and anti-aliasing, for the next frame's reflections.
    private void KeepReflectionHistory(nint commands)
    {
        if (_reflectionHistory == 0 || _postColor == 0) return;
        if (_reflectionShape != (RenderWidth, RenderHeight, _worldFormat))
        {
            ReleaseTarget(_reflectionHistory);
            _reflectionHistory = Target(RenderWidth, RenderHeight, _worldFormat, SampledColor);
            _reflectionShape = (RenderWidth, RenderHeight, _worldFormat);
        }
        var copier = Require(BeginGPUCopyPass(commands));
        CopyGPUTextureToTexture(copier, new GPUTextureLocation { Texture = _postColor },
            new GPUTextureLocation { Texture = _reflectionHistory }, (uint)RenderWidth, (uint)RenderHeight, 1, false);
        EndGPUCopyPass(copier);
    }

    // Lit samplers after the camera depth: occlusion, reflection history and previous depth.
    private GPUTextureSamplerBinding OcclusionBinding =>
        new() { Texture = _occlusion != 0 ? _occlusion : _atlas, Sampler = _sampler };
    private GPUTextureSamplerBinding HistoryBinding => _reflectionHistory != 0
        ? new() { Texture = _reflectionHistory, Sampler = _linearSampler }
        : new() { Texture = _atlas, Sampler = _sampler };
    private GPUTextureSamplerBinding PreviousDepthBinding =>
        _previousSceneDepth != 0 ? new() { Texture = _previousSceneDepth, Sampler = _sampler } : SceneDepthBinding;

    private void DrawOcclusion(nint commands)
    {
        if (_occlusion == 0 || _sceneDepth == 0) return;
        _occlusionData[35] = 0;
        DrawOcclusionPass(commands, _occlusionRaw, _atlas);
        _occlusionData[35] = 1;
        DrawOcclusionPass(commands, _occlusion, _occlusionRaw);
    }

    private void DrawOcclusionPass(nint commands, nint target, nint raw)
    {
        ReadOnlySpan<GPUColorTargetInfo> colors = [new()
        {
            Texture = target, LoadOp = GPULoadOp.DontCare, StoreOp = GPUStoreOp.Store
        }];
        var pass = Require(BeginGPURenderPass(commands, colors, 1, nint.Zero));
        try
        {
            BindGPUGraphicsPipeline(pass, _occlusionPipeline);
            ReadOnlySpan<GPUTextureSamplerBinding> textures =
            [
                new() { Texture = _sceneDepth, Sampler = _sampler },
                new() { Texture = raw, Sampler = _sampler }
            ];
            BindGPUFragmentSamplers(pass, 0, textures, 2);
            Push(commands, new PostUniforms(default, default));
            var bytes = MemoryMarshal.AsBytes(_occlusionData.AsSpan());
            PushGPUFragmentUniformData(commands, 0, bytes, (uint)bytes.Length);
            DrawGPUPrimitives(pass, 3, 1, 0, 0);
            DrawCalls++;
            Triangles++;
        }
        finally { EndGPURenderPass(pass); }
    }

    private void ReleaseOcclusionTargets()
    {
        ReleaseTarget(_occlusionRaw);
        ReleaseTarget(_occlusion);
        _occlusionRaw = _occlusion = 0;
        _occlusionShape = default;
    }

    private void ReleaseReflectionTargets()
    {
        ReleaseTarget(_reflectionHistory);
        ReleaseTarget(_previousSceneDepth);
        _reflectionHistory = _previousSceneDepth = 0;
        _reflectionShape = default;
        _previousDepthShape = default;
    }

    private void ReleaseReflections()
    {
        ReleaseOcclusionTargets();
        ReleaseReflectionTargets();
        if (_occlusionPipeline != 0) ReleasePipeline(_occlusionPipeline);
        _occlusionPipeline = 0;
    }
}
