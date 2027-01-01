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
    /// Why the last frame drew the whole world a second time for motion vectors although the host or the scene asked for
    /// <see cref="FuseMotion"/>, with the batch that is to blame. Null when nothing stood in the way.
    /// </summary>
    public string? SeparateMotion => _motionBlocker is { } b ? b.Batch < 0 ? b.Reason : $"Batch {b.Batch} ({b.Name}) {b.Reason}" : null;
    private (int Batch, string? Name, string Reason)? _motionBlocker;

    /// <summary>
    /// Allow a single-sample full camera prepass to write motion vectors, avoiding a second
    /// geometry pass. MSAA, depth-writing skies, solid draws without a depth test and legacy vertex programs fall back,
    /// and <see cref="SeparateMotion"/> says which one did.
    /// A scene can ask for it with <see cref="TemporalAntialiasing.ShareDepth"/>.
    /// </summary>
    public bool FuseMotion { get; set; }

    private bool CanShareMotion(Scene scene, bool prepass)
    {
        _motionBlocker = null;
        if (!(FuseMotion || scene.Temporal is { ShareDepth: true }) || !_motionActive) return false;
        string? reason = _multisampleDepth != 0 ? "Multisampling needs a depth of its own."
            : !scene.Lighting.HasValue ? "The scene has no Lighting."
            : !prepass || !RenderGraph.DepthCoversOpaque(scene) ? "Nothing in the scene needs a full depth pass before the opaque one."
            : null;
        int index = -1;
        if (reason == null)
            foreach (ref readonly var batch in CollectionsMarshal.AsSpan(scene.Batches))
            {
                index++;
                if ((batch.Passes & RenderPass.Color) == 0 || batch.Instances.Length == 0 ||
                    batch.Mesh.IndexCount == 0) continue;
                // Both the camera prepass and the standalone motion pass skip these
                // draws. A colour-only sky must not force a second pass over the world.
                if (batch.Mesh.Shading is { } material && !material.State.WritesDepth(RenderPass.Color)) continue;
                reason = batch.Mesh.Surface == Surface.Sky ? "is a sky that writes depth."
                    : batch.Mesh.Ui != null ? "is an interface mesh."
                    : batch.Mesh.Shading is { State.DepthTest: false } ? "has no depth test."
                    : batch.Mesh.Shading is { Shader.Vertex.SupportsMotionDepth: false } ? "has a vertex function from an older Mantis. Prepare it again."
                    : null;
                if (reason == null) continue;
                _motionBlocker = (index, batch.Id ?? batch.Mesh.Shading?.Shader.Name ?? batch.Mesh.Surface.ToString(), reason);
                return false;
            }
        if (reason != null) _motionBlocker = (-1, null, reason);
        return reason == null;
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
                DrawCutDepth(commands, pass, scene, CutDraw.Depth, late);
            }
            finally { EndGPURenderPass(pass); }
        }
    }

    // Whether the prepass draws this opaque batch, by the rules of DrawBatches and DrawMotion. A batch that casts no
    // shadow counts only if the scene's settings put it there. A puff of smoke does too, but it comes and goes, and
    // programs should not change with it.
    private static bool InCameraDepth(in Batch batch, MaterialState state, bool coversWorld) =>
        state.DepthTest && state.WritesDepth(RenderPass.Color) && batch.Mesh.Surface is not (Surface.Smoke or Surface.Sky)
        && (coversWorld || (batch.Passes & RenderPass.Shadow) != 0 && batch.Mesh.Surface != Surface.Water);

    private static bool HasMappedWorld(Scene scene)
    {
        foreach (ref readonly var batch in CollectionsMarshal.AsSpan(scene.Batches))
            if (batch.Mesh.Maps != null && (batch.Passes & RenderPass.Color) != 0) return true;
        return false;
    }

    // Batch.FirstPerson draws take the depths from here to 1. The world reaches them only right at the near plane, so it
    // keeps the whole range and its precision, and nothing changes in a scene without such a batch.
    private const float FirstPersonDepth = .9f;
    private bool _firstPerson;
    private nint _nearResolvePipeline, _nearCopyPipeline;

    private void SetDepthRange(nint pass, bool near, ref bool current)
    {
        if (near == current) return;
        current = near;
        SetGPUViewport(pass, new GPUViewport
        {
            X = 0, Y = 0, W = RenderWidth, H = RenderHeight, MinDepth = near ? FirstPersonDepth : 0, MaxDepth = 1
        });
    }

    private static bool HasFirstPerson(Scene scene)
    {
        // Orthographic depth runs evenly, so the world would fill that part. There such a batch draws like any other.
        if (scene.ViewProjection is { M14: 0, M24: 0, M34: 0 }) return false;
        foreach (ref readonly var batch in CollectionsMarshal.AsSpan(scene.Batches))
            if (batch.FirstPerson && (batch.Passes & (RenderPass.Color | RenderPass.Transparent)) != 0 && batch.Instances.Length != 0) return true;
        return false;
    }

    // Copy a single-sample world depth, or resolve a multisampled one to its nearest sample. Every pass that
    // samples depth reads this copy, so first-person draws get the depth of where they are back here.
    private void KeepSceneDepth(nint commands) => KeepDepth(commands, _sceneDepth);

    private void KeepDepth(nint commands, nint kept)
    {
        if (kept == 0) return;
        if (_multisampleDepth == 0 && !_firstPerson)
        {
            var copier = Require(BeginGPUCopyPass(commands));
            CopyGPUTextureToTexture(copier, new GPUTextureLocation { Texture = _depth },
                new GPUTextureLocation { Texture = kept }, (uint)RenderWidth, (uint)RenderHeight, 1, false);
            EndGPUCopyPass(copier);
            return;
        }
        ref nint resolve = ref _depthResolvePipeline;
        if (_firstPerson) resolve = ref _multisampleDepth != 0 ? ref _nearResolvePipeline : ref _nearCopyPipeline;
        if (resolve == 0) resolve = CreateDepthResolve(_firstPerson, _multisampleDepth != 0);
        var target = new GPUDepthStencilTargetInfo
        {
            Texture = kept, ClearDepth = 0, LoadOp = GPULoadOp.DontCare, StoreOp = GPUStoreOp.Store,
            StencilLoadOp = GPULoadOp.DontCare, StencilStoreOp = GPUStoreOp.DontCare
        };
        var pass = Require(BeginGPURenderPass(commands, nint.Zero, 0, target));
        try
        {
            BindGPUGraphicsPipeline(pass, resolve);
            ReadOnlySpan<GPUTextureSamplerBinding> textures = [new() { Texture = _multisampleDepth != 0 ? _multisampleDepth : _depth, Sampler = _sampler }];
            BindGPUFragmentSamplers(pass, 0, textures, 1);
            DrawGPUPrimitives(pass, 3, 1, 0, 0);
        }
        finally { EndGPURenderPass(pass); }
    }

    private nint CreateDepthResolve(bool near, bool multisampled) => Pooled(
        new(!near ? "depth resolve" : multisampled ? "first-person depth resolve" : "first-person depth copy"),
        () => BuildDepthResolve(near, multisampled));

    private nint BuildDepthResolve(bool near, bool multisampled)
    {
        var vertex = Shader("depth.vert", GPUShaderStage.Vertex);
        nint fragment = 0;
        try
        {
            fragment = Shader(!near ? "depth.frag" : multisampled ? "neardepth.frag" : "neardepthcopy.frag", GPUShaderStage.Fragment, 1,
                multisampled: multisampled ? 1u : 0);
            var info = new GPUGraphicsPipelineCreateInfo
            {
                Name = near ? "first-person depth" : "depth resolve",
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
        ReleaseCulled(_prepassCulled);
    }

    private void ReleaseDepthResolve()
    {
        if (_depthResolvePipeline != 0) ReleasePipeline(_depthResolvePipeline);
        if (_nearResolvePipeline != 0) ReleasePipeline(_nearResolvePipeline);
        if (_nearCopyPipeline != 0) ReleasePipeline(_nearCopyPipeline);
        _depthResolvePipeline = _nearResolvePipeline = _nearCopyPipeline = 0;
    }
}
