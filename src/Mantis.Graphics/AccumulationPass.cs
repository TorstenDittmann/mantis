using System.Numerics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Mantis.Rendering;
using Vertex = Mantis.Rendering.Vertex;
using static Mantis.Gpu.Api;

namespace Mantis.Graphics;

public partial class GpuHost
{
    // RenderPass.Accumulate batches add into a half-float layer the size of the main camera. The
    // project resolve function reads it with the camera depth and blends over the world. See
    // docs/accumulation.md.
    private nint _accumulation, _accumulatePipeline, _accumulationSampler;
    private (int Width, int Height) _accumulationShape;
    // What an effect with ResolveEffect.AtDistance draws, for the fog pass to blend over the world with fog of its own.
    private nint _resolved;
    // One program per prepared resolve function and world format. Unused programs are released
    // after EvictionFrames, like screen and surface programs.
    private readonly Dictionary<(ResolveShader Shader, GPUTextureFormat Format, bool Apart), (nint Handle, long Frame)> _resolvePipelines = [];
    private readonly List<(ResolveShader, GPUTextureFormat, bool)> _staleResolves = [];
    // Inverse camera, eye and time, sun, then eight parameters. Reused so a frame allocates nothing.
    private readonly Vector4[] _resolveUniforms = new Vector4[4 + 2 + ResolveShader.ParameterLimit];

    // Matches the Accumulation block in accum.vert.
    [StructLayout(LayoutKind.Sequential)]
    private struct AccumulationCamera
    {
        public Matrix4x4 ViewProjection;
        public Vector4 EyeTime;
    }

    // Matches AccumulationFrame in accum.frag.
    [StructLayout(LayoutKind.Sequential)]
    private struct AccumulationUniforms
    {
        public Matrix4x4 Inverse;
        public Vector4 EyeSoft;
    }

    /// <summary>Compiled resolve function programs currently resident.</summary>
    public int ResolvePipelines => _resolvePipelines.Count;

    /// <summary>Accumulation draws submitted in the last frame.</summary>
    public int AccumulationDraws => _stats[(int)FrameStage.Accumulate].DrawCalls;

    private long AccumulationBytes => _accumulation != 0 ? (_resolved != 0 ? 16L : 8L) * _accumulationShape.Width * _accumulationShape.Height : 0;

    private void PrepareAccumulation(RenderPlan plan, Scene scene)
    {
        bool wanted = plan.Has(FrameStage.Accumulate);
        if (_accumulation != 0 && (!wanted || _accumulationShape != (RenderWidth, RenderHeight)))
        {
            ReleaseTarget(_accumulation);
            _accumulation = 0;
            ReleaseTarget(_resolved);
            _resolved = 0;
        }
        bool apart = wanted && plan.Has(FrameStage.Atmosphere) && scene.Resolve is { DistanceLayer: not 0 };
        if (!apart && _resolved != 0)
        {
            ReleaseTarget(_resolved);
            _resolved = 0;
        }
        if (apart && _resolved == 0) _resolved = Target(RenderWidth, RenderHeight, FloatColor, SampledColor);
        if (wanted && _accumulation == 0)
        {
            _accumulation = Target(RenderWidth, RenderHeight, FloatColor, SampledColor);
            _accumulationShape = (RenderWidth, RenderHeight);
        }
        if (wanted && _accumulatePipeline == 0) _accumulatePipeline = AccumulatePipeline(null);
        if (wanted && _accumulationSampler == 0) _accumulationSampler = LinearSampler();
    }

    // Clear the layer, then add every RenderPass.Accumulate batch. Without depth attachment the
    // fragment program tests the camera depth itself, so multisampled worlds need no resolve.
    private void DrawAccumulation(nint commands, Scene scene)
    {
        ReadOnlySpan<GPUColorTargetInfo> colors = [new()
        {
            Texture = _accumulation, LoadOp = GPULoadOp.Clear, StoreOp = GPUStoreOp.Store, ClearColor = default
        }];
        var pass = Require(BeginGPURenderPass(commands, colors, 1, nint.Zero));
        try
        {
            ReadOnlySpan<GPUTextureSamplerBinding> textures = [SceneDepthBinding];
            var eye = scene.Lighting.GetValueOrDefault().EyeTime;
            Push(commands, new AccumulationCamera { ViewProjection = ReversedDepth.Of(scene.ViewProjection), EyeTime = eye });
            ReversedDepth.Inverse(scene.ViewProjection, out var inverse);
            var frame = new AccumulationUniforms { Inverse = inverse, EyeSoft = new(eye.X, eye.Y, eye.Z, -1) };
            Span<GPUBufferBinding> bindings = stackalloc GPUBufferBinding[2];
            nint bound = 0;
            foreach (ref readonly var batch in CollectionsMarshal.AsSpan(scene.Batches))
            {
                if (batch.Passes != RenderPass.Accumulate) continue;
                var (mesh, instances) = batch;
                if (instances.Length == 0 || mesh.IndexCount == 0) continue;
                if (scene.Lighting.HasValue) instances = DataInstances.Of(batch);
                // A surface's vertex function moves the vertices and sets the value they add.
                var moved = mesh.Shading;
                nint wanted = moved != null ? SurfacePipeline(moved.Shader, SurfaceProgram.Accumulate, false)
                    : _accumulatePipeline;
                if (wanted != bound)
                {
                    BindGPUGraphicsPipeline(pass, wanted);
                    BindGPUFragmentSamplers(pass, 0, textures, 1);
                    bound = wanted;
                }
                if (moved != null)
                {
                    _surfaceInputs.Z = instances != batch.Instances ? 1 : 0;
                    PushVertexSurface(commands, moved);
                    BindVertexTextures(pass, moved);
                }
                if (frame.EyeSoft.W != batch.SoftDistance)
                {
                    frame.EyeSoft.W = batch.SoftDistance;
                    var bytes = MemoryMarshal.AsBytes(MemoryMarshal.CreateReadOnlySpan(in frame, 1));
                    PushGPUFragmentUniformData(commands, 0, bytes, (uint)bytes.Length);
                }
                bindings[0] = new() { Buffer = VertexBuffer(mesh) };
                bindings[1] = new() { Buffer = _buffers[instances].Handle };
                BindGPUVertexBuffers(pass, 0, bindings, 2);
                BindGeometry(pass, mesh, mesh.IndexStore);
                DrawGPUIndexedPrimitives(pass, (uint)mesh.IndexCount, (uint)instances.Length, 0, 0, 0);
                DrawCalls++;
                Triangles += (long)(mesh.IndexCount / 3) * instances.Length;
            }
        }
        finally { EndGPURenderPass(pass); }
    }

    // One full-screen triangle blended over the world: color.rgb + world * (1 - color.a).
    private void DrawResolve(nint commands, Scene scene)
    {
        var effect = scene.Resolve!;
        ReadOnlySpan<GPUColorTargetInfo> colors = [new()
        {
            Texture = _resolved != 0 ? _resolved : _postColor != 0 ? _postColor : _color,
            LoadOp = _resolved != 0 ? GPULoadOp.DontCare : GPULoadOp.Load, StoreOp = GPUStoreOp.Store
        }];
        var pass = Require(BeginGPURenderPass(commands, colors, 1, nint.Zero));
        try
        {
            BindGPUGraphicsPipeline(pass, ResolvePipeline(effect.Shader, _resolved != 0));
            ReadOnlySpan<GPUTextureSamplerBinding> textures =
            [
                new() { Texture = _accumulation, Sampler = _accumulationSampler },
                SceneDepthBinding
            ];
            BindGPUFragmentSamplers(pass, 0, textures, 2);
            ReversedDepth.Inverse(scene.ViewProjection, out var inverse);
            var lighting = scene.Lighting.GetValueOrDefault();
            _resolveUniforms[0] = new(inverse.M11, inverse.M12, inverse.M13, inverse.M14);
            _resolveUniforms[1] = new(inverse.M21, inverse.M22, inverse.M23, inverse.M24);
            _resolveUniforms[2] = new(inverse.M31, inverse.M32, inverse.M33, inverse.M34);
            _resolveUniforms[3] = new(inverse.M41, inverse.M42, inverse.M43, inverse.M44);
            _resolveUniforms[4] = lighting.EyeTime;
            var sun = new Vector3(lighting.SunExposure.X, lighting.SunExposure.Y, lighting.SunExposure.Z);
            _resolveUniforms[5] = new(sun.LengthSquared() > 0 ? Vector3.Normalize(sun) : Vector3.UnitY, 0);
            effect.Values.CopyTo(_resolveUniforms.AsSpan(6));
            var bytes = MemoryMarshal.AsBytes(_resolveUniforms.AsSpan());
            PushGPUFragmentUniformData(commands, 0, bytes, (uint)bytes.Length);
            DrawGPUPrimitives(pass, 3, 1, 0, 0);
            DrawCalls++;
            Triangles++;
        }
        finally { EndGPURenderPass(pass); }
    }

    private nint ResolvePipeline(ResolveShader shader, bool apart)
    {
        var key = (shader, apart ? FloatColor : _worldFormat, apart);
        if (_resolvePipelines.TryGetValue(key, out var entry))
        {
            _resolvePipelines[key] = entry with { Frame = _surfaceFrame };
            return entry.Handle;
        }
        nint handle = FullScreenPipeline(shader, apart);
        _resolvePipelines.Add(key, (handle, _surfaceFrame));
        return handle;
    }

    private void EvictResolves()
    {
        foreach (var (key, entry) in _resolvePipelines)
            if (_surfaceFrame - entry.Frame > EvictionFrames) _staleResolves.Add(key);
        foreach (var key in _staleResolves)
        {
            ReleasePipeline(_resolvePipelines[key].Handle);
            _resolvePipelines.Remove(key);
        }
        _staleResolves.Clear();
    }

    private void ReleaseAccumulation()
    {
        ReleaseTarget(_accumulation);
        ReleaseTarget(_resolved);
        _accumulation = _resolved = 0;
        if (_accumulatePipeline != 0) ReleasePipeline(_accumulatePipeline);
        if (_accumulationSampler != 0) ReleaseGPUSampler(_device, _accumulationSampler);
        _accumulatePipeline = _accumulationSampler = 0;
        foreach (var entry in _resolvePipelines.Values) ReleasePipeline(entry.Handle);
        _resolvePipelines.Clear();
    }

    private nint EngineShader(string name, GPUShaderStage stage, uint samplers, uint uniforms)
    {
        string resource = $"Mantis.Graphics.Shaders.{name}.wgsl";
        using var stream = typeof(GpuHost).Assembly.GetManifestResourceStream(resource)
            ?? throw new InvalidOperationException($"Missing shader {resource}");
        byte[] code = new byte[stream.Length];
        stream.ReadExactly(code);
        return Shader(code, stage, samplers, uniforms);
    }

    // Instanced world vertices, no depth attachment, additive half-float output. A prepared vertex
    // function's accumulate program replaces the engine vertex stage and reads its parameters too.
    private nint AccumulatePipeline(string? vertexCode, string? surface = null) =>
        Pooled(new("accumulate", VertexCode: vertexCode), () => BuildAccumulatePipeline(vertexCode, surface));

    private nint BuildAccumulatePipeline(string? vertexCode, string? surface)
    {
        nint vertex = vertexCode == null ? EngineShader("accum.vert", GPUShaderStage.Vertex, 0, 1)
            : VertexFunction(vertexCode), fragment = 0;
        try
        {
            fragment = EngineShader("accum.frag", GPUShaderStage.Fragment, 1, 1);
            var info = new GPUGraphicsPipelineCreateInfo
            {
                Name = ProgramName("accumulate", surface, GPUSampleCount.SampleCount1, null),
                VertexShader = vertex,
                FragmentShader = fragment,
                PrimitiveType = GPUPrimitiveType.TriangleList,
                RasterizerState = new() { CullMode = GPUCullMode.None, EnableDepthClip = true },
                MultisampleState = new() { SampleCount = GPUSampleCount.SampleCount1 },
                DepthStencilState = new() { EnableDepthTest = false, EnableDepthWrite = false },
                TargetInfo = new() { HasDepthStencilTarget = false }
            };
            GPUVertexBufferDescription[] buffers =
            [
                new() { Slot = 0, Pitch = (uint)Unsafe.SizeOf<Vertex>(), InputRate = GPUVertexInputRate.Vertex },
                new() { Slot = 1, Pitch = (uint)Unsafe.SizeOf<Instance>(), InputRate = GPUVertexInputRate.Instance }
            ];
            GPUVertexAttribute[] attributes =
            [
                Attribute(0, 0, 0, GPUVertexElementFormat.Float3),
                Attribute(1, 0, 12, GPUVertexElementFormat.Float3),
                Attribute(2, 0, 24), Attribute(3, 0, 40, GPUVertexElementFormat.Float2),
                Attribute(4, 1, 0), Attribute(5, 1, 16), Attribute(6, 1, 32), Attribute(7, 1, 48),
                Attribute(8, 1, 64)
            ];
            ReadOnlySpan<GPUColorTargetDescription> targets = [new()
            {
                Format = FloatColor,
                BlendState = new()
                {
                    EnableBlend = true,
                    SrcColorBlendFactor = GPUBlendFactor.One, DstColorBlendFactor = GPUBlendFactor.One,
                    SrcAlphaBlendFactor = GPUBlendFactor.One, DstAlphaBlendFactor = GPUBlendFactor.One,
                    ColorBlendOp = GPUBlendOp.Add, AlphaBlendOp = GPUBlendOp.Add
                }
            }];
            return Require(CreateGPUGraphicsPipeline(_device, info, buffers, attributes, targets));
        }
        finally
        {
            ReleaseGPUShader(_device, vertex);
            if (fragment != 0) ReleaseGPUShader(_device, fragment);
        }
    }

    // The atmosphere's full-screen vertex stage with a prepared resolve fragment, premultiplied over the world.
    // Apart, it replaces what its own target held.
    private nint FullScreenPipeline(ResolveShader shader, bool apart) =>
        Pooled(new(apart ? "resolveapart" : "resolve", Format: apart ? FloatColor : _worldFormat, Shader: shader), () => BuildFullScreenPipeline(shader, apart));

    private nint BuildFullScreenPipeline(ResolveShader shader, bool apart)
    {
        nint vertex = EngineShader("fog.vert", GPUShaderStage.Vertex, 0, 0), fragment = 0;
        try
        {
            byte[] code = System.Text.Encoding.UTF8.GetBytes(shader.Wgsl);
            try { fragment = Shader(code, GPUShaderStage.Fragment, 2, 1); }
            catch (InvalidOperationException e)
            {
                throw new InvalidOperationException($"Resolve shader '{shader.Name}' failed to load. {e.Message}", e);
            }
            var info = new GPUGraphicsPipelineCreateInfo
            {
                Name = ProgramName(apart ? "resolveapart" : "resolve", shader.Name, GPUSampleCount.SampleCount1, apart ? FloatColor : _worldFormat),
                VertexShader = vertex,
                FragmentShader = fragment,
                PrimitiveType = GPUPrimitiveType.TriangleList,
                RasterizerState = new() { CullMode = GPUCullMode.None, EnableDepthClip = true },
                MultisampleState = new() { SampleCount = GPUSampleCount.SampleCount1 },
                DepthStencilState = new() { EnableDepthTest = false, EnableDepthWrite = false },
                TargetInfo = new() { HasDepthStencilTarget = false }
            };
            ReadOnlySpan<GPUColorTargetDescription> targets = [new()
            {
                Format = apart ? FloatColor : _worldFormat,
                BlendState = new()
                {
                    EnableBlend = !apart,
                    SrcColorBlendFactor = GPUBlendFactor.One, DstColorBlendFactor = GPUBlendFactor.OneMinusSrcAlpha,
                    SrcAlphaBlendFactor = GPUBlendFactor.Zero, DstAlphaBlendFactor = GPUBlendFactor.One,
                    ColorBlendOp = GPUBlendOp.Add, AlphaBlendOp = GPUBlendOp.Add
                }
            }];
            return Require(CreateGPUGraphicsPipeline(_device, info, [], [], targets));
        }
        finally
        {
            ReleaseGPUShader(_device, vertex);
            if (fragment != 0) ReleaseGPUShader(_device, fragment);
        }
    }
}
