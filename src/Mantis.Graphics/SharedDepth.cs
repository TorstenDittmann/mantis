using System.Runtime.InteropServices;
using Mantis.Rendering;
using static Mantis.Gpu.Api;

namespace Mantis.Graphics;

// The main camera draws its depth once per frame. A plan with a depth prepass draws it into the
// world depth attachment, copies it into the sampled camera depth and lets the opaque pass continue
// on the same attachment, so hidden fragments fail the depth test before shading. A plan whose depth
// readers all run after the opaque pass skips the prepass and copies the opaque pass's own depth.
public partial class GpuHost
{
    // Depth-only programs at the lit sample count, for the camera prepass. The sun and local shadow
    // maps keep their single-sample programs.
    private nint _prepassPipeline, _prepassCutoutPipeline, _depthResolvePipeline;
    // True once this frame's prepass has filled the main camera's world depth attachment.
    private bool _worldDepthReady;

    /// <summary>Whether the last frame wrote motion vectors in the camera depth prepass.</summary>
    public bool MotionInDepthPass { get; private set; }

    /// <summary>
    /// Allow a single-sample full camera prepass to write motion vectors, avoiding a second
    /// geometry pass. MSAA, depth-writing skies, material culling and legacy vertex programs fall back.
    /// A scene can ask for it with <see cref="TemporalAntialiasing.ShareDepth"/>.
    /// </summary>
    public bool FuseMotion { get; set; }

    private bool CanShareMotion(Scene scene)
    {
        if (!(FuseMotion || scene.Temporal is { ShareDepth: true }) || !_motionActive || _multisampleDepth != 0 ||
            !scene.Lighting.HasValue || !RenderGraph.DepthCoversOpaque(scene)) return false;
        foreach (ref readonly var batch in CollectionsMarshal.AsSpan(scene.Batches))
        {
            if ((batch.Passes & RenderPass.Color) == 0 || batch.Instances.Length == 0 ||
                batch.Mesh.IndexCount == 0) continue;
            // Both the camera prepass and the standalone motion pass skip these
            // draws. A colour-only sky must not force a second pass over the world.
            if (batch.Mesh.Shading is { } material && !material.State.WritesDepth(RenderPass.Color)) continue;
            if (batch.Mesh.Surface == Surface.Sky || batch.Mesh.Ui != null || batch.Mesh.Shading is
                { State.DepthTest: false } or { State.Cull: not MaterialCull.None } or
                { Shader.Vertex.SupportsMotionDepth: false }) return false;
        }
        return true;
    }

    private nint WorldDepth => _multisampleDepth != 0 ? _multisampleDepth : _depth;

    private GPUSampleCount LitSampleCount => LitSamples switch
    {
        4 => GPUSampleCount.SampleCount4,
        2 => GPUSampleCount.SampleCount2,
        _ => GPUSampleCount.SampleCount1
    };

    // The opaque pass draws every surface the prepass drew, plus any it skipped, with GreaterOrEqual.
    // Matching surfaces pass with equal depth, so each covered pixel is shaded once.
    private void DrawSceneDepth(nint commands, Scene scene)
    {
        var samples = LitSampleCount;
        if (!MotionInDepthPass && _prepassPipeline == 0) _prepassPipeline = CreatePipeline("shadow", 0, depthOnly: true, camera: true, samples: samples);
        if (!MotionInDepthPass && _prepassCutoutPipeline == 0 && HasMappedWorld(scene))
            _prepassCutoutPipeline = CreatePipeline("cutout", 1, depthOnly: true, camera: true, samples: samples);
        if (!MotionInDepthPass && _prepassImpostorPipeline == 0 && _impostors)
            _prepassImpostorPipeline = CreatePipeline("impostordepth", 2, depthOnly: true, camera: true, samples: samples);
        var depth = new GPUDepthStencilTargetInfo
        {
            Texture = WorldDepth, ClearDepth = 0, LoadOp = GPULoadOp.Clear, StoreOp = GPUStoreOp.Store,
            StencilLoadOp = GPULoadOp.DontCare, StencilStoreOp = GPUStoreOp.DontCare
        };
        DrawDepth(false);
        if (HierarchicalDepthActive)
        {
            BuildHierarchy(commands);
            CompactResidents(commands, late: true);
            depth.LoadOp = GPULoadOp.Load;
            DrawDepth(true);
        }
        _worldDepthReady = true;
        KeepSceneDepth(commands);

        void DrawDepth(bool late)
        {
            if (MotionInDepthPass)
            {
                DrawMotion(commands, scene, late);
                return;
            }
            var pass = Require(BeginGPURenderPass(commands, nint.Zero, 0, depth));
            try
            {
                BindGPUGraphicsPipeline(pass, _prepassPipeline);
                DrawBatches(commands, pass, scene, RenderPass.Shadow, _prepassPipeline, scene.ViewProjection, camera: true, late: late);
            }
            finally { EndGPURenderPass(pass); }
        }
    }

    private static bool HasMappedWorld(Scene scene)
    {
        foreach (ref readonly var batch in CollectionsMarshal.AsSpan(scene.Batches))
            if (batch.Mesh.Maps != null && (batch.Passes & RenderPass.Color) != 0) return true;
        return false;
    }

    // Copy a single-sample world depth, or resolve a multisampled one to its nearest sample.
    private void KeepSceneDepth(nint commands) => KeepDepth(commands, _sceneDepth);

    private void KeepDepth(nint commands, nint kept)
    {
        if (kept == 0) return;
        if (_multisampleDepth == 0)
        {
            var copier = Require(BeginGPUCopyPass(commands));
            CopyGPUTextureToTexture(copier, new GPUTextureLocation { Texture = _depth },
                new GPUTextureLocation { Texture = kept }, (uint)RenderWidth, (uint)RenderHeight, 1, false);
            EndGPUCopyPass(copier);
            return;
        }
        if (_depthResolvePipeline == 0) _depthResolvePipeline = CreateDepthResolve();
        var target = new GPUDepthStencilTargetInfo
        {
            Texture = kept, ClearDepth = 0, LoadOp = GPULoadOp.DontCare, StoreOp = GPUStoreOp.Store,
            StencilLoadOp = GPULoadOp.DontCare, StencilStoreOp = GPUStoreOp.DontCare
        };
        var pass = Require(BeginGPURenderPass(commands, nint.Zero, 0, target));
        try
        {
            BindGPUGraphicsPipeline(pass, _depthResolvePipeline);
            ReadOnlySpan<GPUTextureSamplerBinding> textures = [new() { Texture = _multisampleDepth, Sampler = _sampler }];
            BindGPUFragmentSamplers(pass, 0, textures, 1);
            DrawGPUPrimitives(pass, 3, 1, 0, 0);
        }
        finally { EndGPURenderPass(pass); }
    }

    private nint CreateDepthResolve() => Pooled(new("depth resolve"), BuildDepthResolve);

    private nint BuildDepthResolve()
    {
        var vertex = Shader("depth.vert", GPUShaderStage.Vertex);
        nint fragment = 0;
        try
        {
            fragment = Shader("depth.frag", GPUShaderStage.Fragment, 1, multisampled: 1);
            var info = new GPUGraphicsPipelineCreateInfo
            {
                Name = "depth resolve",
                VertexShader = vertex,
                FragmentShader = fragment,
                PrimitiveType = GPUPrimitiveType.TriangleList,
                RasterizerState = new() { CullMode = GPUCullMode.None },
                MultisampleState = new() { SampleCount = GPUSampleCount.SampleCount1 },
                DepthStencilState = new()
                {
                    EnableDepthTest = true, EnableDepthWrite = true, CompareOp = GPUCompareOp.Always
                },
                TargetInfo = new() { HasDepthStencilTarget = true, DepthStencilFormat = Depth }
            };
            return Require(CreateGPUGraphicsPipeline(_device, info, [], [], []));
        }
        finally
        {
            ReleaseGPUShader(_device, vertex);
            if (fragment != 0) ReleaseGPUShader(_device, fragment);
        }
    }

    // The prepass programs follow the lit sample count, so they go with the lit color programs.
    private void ReleasePrepass()
    {
        if (_prepassPipeline != 0) ReleasePipeline(_prepassPipeline);
        if (_prepassCutoutPipeline != 0) ReleasePipeline(_prepassCutoutPipeline);
        if (_prepassImpostorPipeline != 0) ReleasePipeline(_prepassImpostorPipeline);
        _prepassPipeline = _prepassCutoutPipeline = _prepassImpostorPipeline = 0;
        ReleaseCulled(_prepassCutoutCulled);
    }

    private void ReleaseDepthResolve()
    {
        if (_depthResolvePipeline != 0) ReleasePipeline(_depthResolvePipeline);
        _depthResolvePipeline = 0;
    }
}
